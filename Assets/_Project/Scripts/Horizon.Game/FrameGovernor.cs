using Horizon.World;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Horizon.Game
{
    /// <summary>
    /// Holds the frame rate by giving things up one at a time, and takes them back when there is room.
    ///
    /// <para>The player's preset is the most there will ever be; this only goes below it. What goes first is
    /// what is missed least: grass, then detailed plants, then some of the traffic and the bloom, and the
    /// resolution last, because that one is seen everywhere at once.</para>
    ///
    /// <para><b>It cannot see how much room there is.</b> A frame that took eight milliseconds and one that
    /// took fifteen both arrive on the screen's beat. So it tries: after a quiet while it takes one step
    /// back, and if that costs the frame rate again it waits twice as long before the next try.</para>
    ///
    /// <para><b>The resolution is written in a player and never in the editor.</b> It lives on the pipeline
    /// asset, and an asset changed in Play mode stays changed.</para>
    /// </summary>
    public sealed class FrameGovernor : MonoBehaviour
    {
        private struct Step
        {
            public float Grass, Plants, Traffic, Bloom, Scale;
        }

        // Each one gives up what the one before it did, and something more.
        private static readonly Step[] Steps =
        {
            new Step { Grass = 1f, Plants = 1f, Traffic = 1f, Bloom = 1f, Scale = 1f },
            new Step { Grass = 0.65f, Plants = 0.85f, Traffic = 1f, Bloom = 1f, Scale = 1f },
            new Step { Grass = 0.45f, Plants = 0.60f, Traffic = 1f, Bloom = 1f, Scale = 1f },
            new Step { Grass = 0.45f, Plants = 0.60f, Traffic = 0.65f, Bloom = 0f, Scale = 1f },
            new Step { Grass = 0.45f, Plants = 0.55f, Traffic = 0.65f, Bloom = 0f, Scale = 0.90f },
            new Step { Grass = 0.35f, Plants = 0.45f, Traffic = 0.55f, Bloom = 0f, Scale = 0.8125f },
        };

        private const float LateBy = 1.14f;
        private const float OnTime = 1.05f;
        private const float GiveUpAfter = 2.5f;
        private const float FirstTry = 25f;
        private const float LongestWait = 400f;

        /// <summary>A loading world and an opened menu are not a slow phone.</summary>
        private const float SettleSeconds = 6f;

        private QualityDirector quality;
        private NearFieldRenderer nearField;
        private TrafficDirector traffic;
        private PostProcessing post;

        private int applied;
        private float frame;
        private float late;
        private float calm;
        private float wait = FirstTry;
        private float sinceTry = float.MaxValue;
        private float settle = SettleSeconds;
        private float ownScale = -1f;

        /// <summary>How many steps under the preset the world is being drawn.</summary>
        public int Current { get; private set; }

        /// <summary>The frame time it judges by, in milliseconds.</summary>
        public float SmoothedMilliseconds => frame * 1000f;

        private void Awake()
        {
            quality = GetComponent<QualityDirector>();
        }

        private void OnDisable()
        {
            SetScale(1f);
        }

        private void Update()
        {
            if (quality == null || quality.TimesApplied == 0)
            {
                return;
            }

            if (applied != quality.TimesApplied)
            {
                // The preset has just been written over everything. A new one starts with all of it.
                applied = quality.TimesApplied;
                nearField = FindFirstObjectByType<NearFieldRenderer>();
                traffic = FindFirstObjectByType<TrafficDirector>();
                post = FindFirstObjectByType<PostProcessing>();
                Current = 0;
                wait = FirstTry;
                settle = SettleSeconds;
                Apply();
            }

            float delta = Time.unscaledDeltaTime;
            if (!PlayerChoices.HoldFrameRate)
            {
                if (Current != 0)
                {
                    Current = 0;
                    Apply();
                }

                return;
            }

            if (Time.timeScale <= 0f || delta > 0.25f)
            {
                settle = Mathf.Max(settle, 1f);
                late = 0f;
                return;
            }

            if (settle > 0f)
            {
                settle -= delta;
                frame = delta;
                return;
            }

            frame = Mathf.Lerp(frame, delta, 1f - Mathf.Exp(-delta * 2.5f));
            sinceTry += delta;

            float target = 1f / Mathf.Max(20, Application.targetFrameRate);
            late = frame > target * LateBy ? late + delta : Mathf.Max(0f, late - delta);
            calm = frame < target * OnTime ? calm + delta : 0f;

            if (late > GiveUpAfter && Current < Steps.Length - 1)
            {
                // Taken back too soon. Ask less often.
                if (sinceTry < 20f)
                {
                    wait = Mathf.Min(wait * 2f, LongestWait);
                }

                Move(1);
            }
            else if (calm > wait && Current > 0)
            {
                sinceTry = 0f;
                Move(-1);
            }
        }

        private void Move(int by)
        {
            Current += by;
            late = 0f;
            calm = 0f;
            settle = 1f;
            Apply();
        }

        private void Apply()
        {
            Step step = Steps[Current];
            QualityDirector.Level level = quality.LevelFor(quality.Current);

            if (nearField != null)
            {
                nearField.SetRange(
                    level.NearPlantRadius * step.Plants, level.NearGrassRadius * step.Grass, level.SunShadows);
            }

            if (traffic != null)
            {
                traffic.ActiveBudget = Mathf.RoundToInt(level.TrafficBudget * step.Traffic);
            }

            if (post != null)
            {
                post.BloomAmount = level.Bloom * step.Bloom;
            }

            SetScale(step.Scale);
        }

        private void SetScale(float share)
        {
            UniversalRenderPipelineAsset pipeline = UniversalRenderPipeline.asset;
            if (Application.isEditor || pipeline == null)
            {
                return;
            }

            if (ownScale < 0f)
            {
                ownScale = pipeline.renderScale;
            }

            float wanted = ownScale * share;
            if (!Mathf.Approximately(pipeline.renderScale, wanted))
            {
                pipeline.renderScale = wanted;
            }
        }
    }
}

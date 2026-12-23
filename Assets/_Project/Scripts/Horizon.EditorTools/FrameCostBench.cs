using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Horizon.EditorTools
{
    /// <summary>
    /// Stands at every draw-call station, on every quality preset, and measures what a frame actually
    /// costs after culling and batching.
    ///
    /// <para><b>Why this exists, when the build already prints a draw-call budget.</b> It prints an
    /// upper bound, and says so in its own log line: <i>"Upper bound — no culling, no batcher merging.
    /// Confirm on device."</i> Nothing has ever confirmed it. So the one number this whole project is
    /// built against — 60 fps on a mid-range Android — has never been measured anywhere, and the
    /// warning that fires every build (875 material slots against a threshold of 400) is a figure the
    /// build itself describes as wrong. Tuning the world down against it would be tuning against a
    /// number nobody has checked. <i>Fix the instrument before trusting the reading.</i></para>
    ///
    /// <para><b>Why it is a Play-mode bench and not a preview renderer.</b> Twenty-odd tools here
    /// photograph the world, because what goes wrong in a world is visible and silent. A frame cost is
    /// the opposite: a station that draws four hundred draw calls and one that draws eight hundred are
    /// the same photograph. <c>UnityStats</c> reports draw calls, set-pass calls and triangles for a
    /// frame that was really rendered, which only happens in Play mode — the same wall
    /// <c>HandlingBench</c> hit, and this is built on that one's shape deliberately rather than on a
    /// new one.</para>
    ///
    /// <para><b>What it cannot tell you: the GPU half.</b> Fill rate, bandwidth, tile binning and the
    /// thermal fall after ten minutes are properties of a phone and stay that way. What this answers
    /// is the half the build log leaves open — how much of that upper bound survives culling and the
    /// SRP batcher — and that is the half all three of the standing budget warnings rest on. The CPU
    /// milliseconds it prints are a desktop editor's, and are worth reading against each other rather
    /// than as a frame rate.</para>
    /// </summary>
    public static class FrameCostBench
    {
        private const string PendingKey = "Horizon.FrameCostBench.Pending";
        private const string ReturnSceneKey = "Horizon.FrameCostBench.ReturnScene";

        /// <summary>
        /// The quality level whose pipeline asset is the one Android ships, handed to the runner.
        ///
        /// <para><b>Resolved here rather than in the runner, because the runner cannot see this
        /// assembly.</b> <c>Horizon.EditorTools</c> creates the bench runners, so <c>Horizon.Bench</c>
        /// referencing it back would be a cycle — and the path to the mobile asset is already written
        /// down once in <c>PrototypeSetup</c>. A second copy in the runner would agree with it until
        /// somebody moved the asset, and then the bench would quietly measure <c>PC_RPAsset</c>: one
        /// renderer, no ambient occlusion, a render scale of 1.00 instead of 0.80, and every number in
        /// the table describing a pipeline the phone never runs. That exact mistake is what hid the
        /// ambient occlusion stain on the player's car for two commits.</para>
        /// </summary>
        private const string MobileLevelKey = "Horizon.FrameCostBench.MobileLevel";

        [MenuItem("Tools/Horizon/Measure Frame Cost", priority = 46)]
        public static void Measure()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[Horizon] Leave Play mode before running the frame-cost bench.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            Begin();
        }

        /// <summary>
        /// The same run, for <c>-executeMethod</c>.
        ///
        /// <para><b>Deliberately without <c>-quit</c>, for <c>HandlingBench</c>'s reason:</b> Play mode
        /// is entered on a later editor tick, so a batch run that asked to quit would exit before the
        /// first frame had been drawn. The runner ends the process itself.</para>
        ///
        /// <para><b>And deliberately not with <c>-nographics</c>.</b> Nothing is rendered without a
        /// graphics device, so every figure in the table would come back zero — which reads exactly
        /// like a world that costs nothing to draw. <c>FrameCostBenchRunner</c> errors per station
        /// when a station drew nothing, which is the only thing standing between that mistake and a
        /// table of confident noughts.</para>
        ///
        /// <para><b>Batch mode is the awkward path and the editor is the intended one.</b> The first
        /// version of the runner waited on <c>WaitForEndOfFrame</c>, which Unity never signals under
        /// <c>-batchmode</c> — so the run hung silently at the first station, at full CPU, looking
        /// exactly like a bench being thorough. That is fixed, but the lesson stands: the menu item
        /// is what this tool is for, and a batch run is worth trusting only once its table has
        /// non-zero rows in it.</para>
        /// </summary>
        public static void MeasureBatch()
        {
            Begin();
        }

        private static void Begin()
        {
            // Batch mode cannot answer this question, and it was tried: the run completes, every
            // station reports zero draw calls, and the runner errors on each one rather than writing a
            // table of confident noughts. UnityStats reports the *Game view's* last frame, and a
            // batch editor has no Game view — so there is nothing for it to read however much the
            // world is rendering offscreen. -nographics is the louder version of the same thing.
            //
            // Left as a refusal rather than deleted, for the reason WorldPreview_Weissjoch_8_Face is
            // left in: a missing batch entry point sends the next reader off to write one.
            if (Application.isBatchMode)
            {
                Debug.LogError("[Horizon] The frame-cost bench cannot run in batch mode. UnityStats "
                             + "reports the Game view's last frame and a batch editor has no Game "
                             + "view, so every station comes back drawing nothing. Run it from "
                             + "Tools > Horizon > Measure Frame Cost in the editor.");
                return;
            }

            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Debug.LogError("[Horizon] The frame-cost bench needs a graphics device. Run it "
                             + "without -nographics: with no device nothing is rendered and every "
                             + "number in the table is zero, which is indistinguishable from a world "
                             + "that is free to draw.");
                return;
            }

            SessionState.SetInt(MobileLevelKey, FindMobileQualityLevel());

            // Remembered so the run can put the editor back where it found it.
            Scene open = SceneManager.GetActiveScene();
            SessionState.SetString(ReturnSceneKey, open.path);

            // Bootstrap and not an empty scene, which is where this differs from the handling bench.
            // That one measures a car and wants no world at all; this one measures the world, so it
            // has to be the real launch path — GameBootstrap loading World_MountainPass additively,
            // the streamer running, the HUD composited on top. Anything assembled by hand here would
            // be a frame the game never draws.
            EditorSceneManager.OpenScene(PrototypeSetup.BootstrapScenePath, OpenSceneMode.Single);

            SessionState.SetBool(PendingKey, true);
            EditorApplication.EnterPlaymode();
        }

        /// <summary>
        /// Which quality level carries the pipeline asset Android ships.
        ///
        /// <para>Asked of the level list rather than assumed, because the editor is on
        /// <c>PC_RPAsset</c> whatever the build target says — measured, and recorded against
        /// <c>DriverPreviewRenderer</c>. Returns −1 when no level points at it, which the runner
        /// reports rather than silently measuring the wrong one.</para>
        /// </summary>
        internal static int FindMobileQualityLevel()
        {
            var mobile = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(
                PrototypeSetup.MobilePipelinePath);

            if (mobile == null)
            {
                return -1;
            }

            for (int level = 0; level < QualitySettings.names.Length; level++)
            {
                if (ReferenceEquals(QualitySettings.GetRenderPipelineAssetAt(level), mobile))
                {
                    return level;
                }
            }

            return -1;
        }

        [InitializeOnLoadMethod]
        private static void Hook()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            switch (change)
            {
                case PlayModeStateChange.EnteredPlayMode:
                    if (SessionState.GetBool(PendingKey, false))
                    {
                        // Cleared before the runner starts, so a run that throws does not arm itself
                        // again on the next Play.
                        SessionState.SetBool(PendingKey, false);

                        var host = new GameObject("FrameCostBench");
                        var runner = host.AddComponent<FrameCostBenchRunner>();
                        runner.MobileQualityLevel = SessionState.GetInt(MobileLevelKey, -1);
                    }

                    break;

                case PlayModeStateChange.EnteredEditMode:
                    string path = SessionState.GetString(ReturnSceneKey, string.Empty);
                    if (!string.IsNullOrEmpty(path))
                    {
                        SessionState.EraseString(ReturnSceneKey);
                        EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                    }

                    break;
            }
        }
    }
}

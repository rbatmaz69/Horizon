using System.Collections;
using System.Globalization;
using System.IO;
using System.Text;
using Horizon.Core;
using Horizon.Game;
using Horizon.Vehicle;
using Horizon.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Horizon.EditorTools
{
    /// <summary>
    /// Drives the camera through the woods a hand's width at a time and counts what is in one picture and in
    /// neither of its neighbours.
    ///
    /// <para><b>A still cannot show this fault and nor can a build log.</b> It is one wrong picture among
    /// sixty right ones, and it was reported from a phone. What is counted is whole blocks of the picture and
    /// not pixels: a trunk going past changes a column of pixels for good, a splinter of a tree changes
    /// hundreds of blocks and takes it back.</para>
    ///
    /// <para>The first run found twenty-nine in 360 m of wood, and none after the plants were given their trunk.
    /// Turning the sun in steps instead of every frame was measured here too, and made the shadows restless
    /// rather than calm: 209 pixels to 27 in the Talwald. It is not in the game.</para>
    ///
    /// <para>Time stands still for the whole of it, so wind, clouds and traffic change nothing and every
    /// difference is the camera's.</para>
    /// </summary>
    [DefaultExecutionOrder(1001)]
    public sealed class FlickerBenchRunner : MonoBehaviour
    {
        private const string ReportPath = "Logs/flicker.txt";
        private const string PictureFolder = "Logs/flicker";

        private const int Width = 640;
        private const int Height = 360;
        private const int Block = 8;

        /// <summary>
        /// Metres between two pictures. Small on purpose: what a thing does by moving shrinks with it, and
        /// how often a plant is caught exactly on the edge of the near field grows.
        /// </summary>
        private const float Step = 0.06f;

        private const float Stretch = 120f;

        /// <summary>How far a block's mean colour has to jump, and come back, out of 255.</summary>
        private const int Jump = 14;

        /// <summary>Blocks that jump together before a picture counts. Leaves at the lens manage a few.</summary>
        private const int BlocksForSplinter = 12;

        private const int PicturesKept = 8;
        private const float LoadPatience = 120f;

        public int MobileQualityLevel { get; set; } = -1;

        private struct Place
        {
            public string Name;
            public string Path;
            public float From;
        }

        private static readonly Place[] Places =
        {
            new Place { Name = "Talwald", Path = "RoadPath", From = 1500f },
            new Place { Name = "Kalkgratwald", Path = "KalkgratRoadPath", From = 900f },
            new Place { Name = "Weissjoch", Path = "WeissjochRoadPath", From = 5200f },
        };

        private readonly StringBuilder report = new StringBuilder();
        private RenderTexture target;
        private Texture2D[] pictures;
        private int[][] blocks;
        private int kept;

        private const int PicturesInFrame = 20;
        private static readonly int NearCentre = Shader.PropertyToID("_HorizonNearCentre");
        private readonly int[] odds = new int[PicturesInFrame];
        private NearFieldRenderer near;
        private IRoadPath road;
        private Camera eyeOf;
        private bool waiting;
        private int firstOfFrame;
        private float fromHere;

        private void Start()
        {
            StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            int levelWas = QualitySettings.GetQualityLevel();
            float volumeWas = AudioListener.volume;
            AudioListener.volume = 0f;

            VehicleController vehicle = null;
            WorldStreamer streamer = null;
            float waited = 0f;
            while (waited < LoadPatience && (vehicle == null || streamer == null))
            {
                vehicle = FindFirstObjectByType<VehicleController>();
                streamer = FindFirstObjectByType<WorldStreamer>();
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            if (vehicle == null || streamer == null)
            {
                Debug.LogError("[Horizon] Flicker bench: the world did not load.");
                Finish(levelWas, volumeWas);
                yield break;
            }

            StartScreen start = FindFirstObjectByType<StartScreen>();
            if (start != null && !start.Finished)
            {
                start.Drive();
            }

            yield return null;

            if (MobileQualityLevel >= 0)
            {
                QualitySettings.SetQualityLevel(MobileQualityLevel, true);
            }

            QualityDirector quality = FindFirstObjectByType<QualityDirector>();
            if (quality != null)
            {
                quality.Apply(QualityPreset.Balanced);
                quality.ApplyToWorld();
            }

            Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = 0;

            ChaseCamera rig = FindFirstObjectByType<ChaseCamera>();
            Camera lens = rig.GetComponent<Camera>();
            Directory.CreateDirectory(PictureFolder);
            foreach (string old in Directory.GetFiles(PictureFolder, "*.png"))
            {
                File.Delete(old);
            }

            target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
            pictures = new Texture2D[3];
            blocks = new int[3][];
            for (int i = 0; i < 3; i++)
            {
                pictures[i] = new Texture2D(Width, Height, TextureFormat.RGB24, false);
                blocks[i] = new int[Width / Block * (Height / Block) * 3];
            }

            report.AppendLine("Flicker").AppendLine("=======").AppendLine();
            report.AppendLine($"Pipeline: {GraphicsSettings.currentRenderPipeline.name}, "
                            + $"device {SystemInfo.graphicsDeviceType}");
            report.AppendLine(string.Format(CultureInfo.InvariantCulture,
                "{0} m in steps of {1} m. A splinter is {2} blocks or more of {3} x {3} pixels that differ from "
                + "both the picture before and the picture after.", Stretch, Step, BlocksForSplinter, Block));
            report.AppendLine();

            int total = 0;
            foreach (Place place in Places)
            {
                IRoadPath path = Find(place.Path);
                if (path == null)
                {
                    Debug.LogError($"[Horizon] Flicker bench: no road called {place.Path}.");
                    continue;
                }

                // The car goes first, because the world is streamed around it.
                Time.timeScale = 1f;
                rig.enabled = true;
                vehicle.Teleport(
                    path.GetPositionAtDistance(place.From + Stretch * 0.5f) + Vector3.up * 1.5f,
                    Quaternion.LookRotation(path.GetDirectionAtDistance(place.From + Stretch * 0.5f)));
                rig.SnapToTarget();

                float settled = 0f;
                int count = -1;
                while (settled < 2f)
                {
                    settled = streamer.LoadedCount != count ? 0f : settled + Time.unscaledDeltaTime;
                    count = streamer.LoadedCount;
                    yield return null;
                }

                Time.timeScale = 0f;
                rig.enabled = false;
                vehicle.gameObject.SetActive(false);
                lens.targetTexture = target;
                lens.fieldOfView = 60f;

                int found = 0;
                int worst = 0;
                int steps = Mathf.RoundToInt(Stretch / Step);
                near = FindFirstObjectByType<NearFieldRenderer>();
                road = path;
                eyeOf = lens;
                for (int i = 0; i < steps; i += PicturesInFrame)
                {
                    Stand(place.From + i * Step);
                    firstOfFrame = i;
                    fromHere = place.From;
                    waiting = true;
                    while (waiting)
                    {
                        yield return null;
                    }

                    for (int n = 0; n < PicturesInFrame; n++)
                    {
                        worst = Mathf.Max(worst, odds[n]);
                        found += odds[n] >= BlocksForSplinter ? 1 : 0;
                    }
                }

                lens.targetTexture = null;
                vehicle.gameObject.SetActive(true);
                total += found;
                report.AppendLine($"{place.Name,-14} {steps} pictures, {found} with a splinter, "
                                + $"worst {worst} blocks of {blocks[0].Length / 3}");
                Debug.Log($"[Horizon] Flicker: {place.Name} {found} of {steps}, worst {worst} blocks.");
            }

            report.AppendLine().AppendLine($"Total {total}");
            File.WriteAllText(ReportPath, report.ToString());
            Debug.Log($"[Horizon] Flicker bench finished: {total} splinters.\n{report}");
            Finish(levelWas, volumeWas);
        }

        private void Stand(float along)
        {
            Vector3 eye = road.GetPositionAtDistance(along) + Vector3.up * 2.4f;
            Vector3 ahead = road.GetPositionAtDistance(along + 25f) + Vector3.up * 2f;
            eyeOf.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(ahead - eye));
        }

        /// <summary>
        /// After <see cref="NearFieldRenderer"/>'s own, so that the detailed plants of this frame are queued and
        /// every picture taken here has them. An editor in the background runs ten frames a second, and one
        /// picture to a frame was ten minutes.
        /// </summary>
        private void LateUpdate()
        {
            if (!waiting)
            {
                return;
            }

            waiting = false;
            for (int n = 0; n < PicturesInFrame; n++)
            {
                int i = firstOfFrame + n;
                Stand(fromHere + i * Step);
                Vector3 eye = eyeOf.transform.position;
                Shader.SetGlobalVector(NearCentre, new Vector4(eye.x, eye.y, eye.z, near.Radius));
                eyeOf.Render();
                Take(i % 3);
                odds[n] = i < 4 ? 0 : Compare((i + 1) % 3, (i + 2) % 3, i % 3);
                if (odds[n] >= BlocksForSplinter)
                {
                    Keep(road is RoadPath path ? path.name : "Road", i - 1, (i + 2) % 3, odds[n]);
                }
            }
        }

        private static IRoadPath Find(string name)
        {
            foreach (RoadPath path in FindObjectsByType<RoadPath>(FindObjectsSortMode.None))
            {
                if (path.name == name)
                {
                    return path;
                }
            }

            return null;
        }

        private void Take(int slot)
        {
            RenderTexture was = RenderTexture.active;
            RenderTexture.active = target;
            pictures[slot].ReadPixels(new Rect(0f, 0f, Width, Height), 0, 0, false);
            RenderTexture.active = was;

            var raw = pictures[slot].GetRawTextureData<byte>();
            int[] sums = blocks[slot];
            System.Array.Clear(sums, 0, sums.Length);
            int across = Width / Block;
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    int block = (y / Block * across + x / Block) * 3;
                    int pixel = (y * Width + x) * 3;
                    sums[block] += raw[pixel];
                    sums[block + 1] += raw[pixel + 1];
                    sums[block + 2] += raw[pixel + 2];
                }
            }
        }

        private int Compare(int before, int here, int after)
        {
            const int jump = Jump * Block * Block;
            int odd = 0;
            for (int i = 0; i < blocks[here].Length; i += 3)
            {
                int away = 0;
                int moved = 0;
                for (int c = 0; c < 3; c++)
                {
                    int a = blocks[before][i + c];
                    int b = blocks[here][i + c];
                    int d = blocks[after][i + c];
                    away = Mathf.Max(away, Mathf.Min(Mathf.Abs(b - a), Mathf.Abs(b - d)));
                    moved = Mathf.Max(moved, Mathf.Abs(a - d));
                }

                if (away > jump && moved < away / 2)
                {
                    odd++;
                }
            }

            return odd;
        }

        private void Keep(string place, int number, int slot, int odd)
        {
            if (kept >= PicturesKept)
            {
                return;
            }

            kept++;
            File.WriteAllBytes($"{PictureFolder}/{place}_{number}_{odd}.png", pictures[slot].EncodeToPNG());
        }

        private void Finish(int level, float volume)
        {
            Time.timeScale = 1f;
            QualitySettings.SetQualityLevel(level, true);
            AudioListener.volume = volume;
            EditorApplication.ExitPlaymode();
        }
    }
}

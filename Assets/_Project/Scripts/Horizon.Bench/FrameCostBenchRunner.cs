using System.Collections;
using System.Globalization;
using System.IO;
using System.Text;
using Horizon.Core;
using Horizon.Game;
using Horizon.Vehicle;
using Horizon.World;
using Unity.Profiling;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Horizon.EditorTools
{
    /// <summary>
    /// The Play-mode half of <see cref="FrameCostBench"/>: launches the game the way the game launches,
    /// stands the car at every baked bench station on every quality preset, and records what the
    /// renderer actually did.
    ///
    /// <para><b>A MonoBehaviour in <c>Horizon.Bench</c>, the one runtime assembly that never ships.</b>
    /// Unity refuses to attach a MonoBehaviour from an Editor-only assembly in Play mode — the whole
    /// reason this assembly exists, recorded at length in CLAUDE.md after the handling bench spent its
    /// first month unable to run. <c>defineConstraints: ["UNITY_EDITOR"]</c> keeps it out of every
    /// player build.</para>
    ///
    /// <para><b>It launches through <c>GameBootstrap</c> rather than assembling a scene.</b> The
    /// handling bench builds a bare plane because the roads would make two runs differ for reasons that
    /// have nothing to do with the car. Here the roads <i>are</i> the subject, and so are the streamer,
    /// the traffic pool, the HUD composited over the top and the post stack — a frame put together by
    /// hand would be one the game never draws.</para>
    ///
    /// <para><b>The frame rate is uncapped while measuring, and that is not optional.</b>
    /// <c>QualityDirector.Apply</c> asks for 30 fps on Low and 60 elsewhere, and a bench that left
    /// those in place would report 60 fps at every station on a machine fast enough to hold it —
    /// a table of the cap, measured to three decimal places, saying nothing whatever about the
    /// world. The cap is put back in <see cref="Finish"/>.</para>
    ///
    /// <para><b>What the numbers are and are not.</b> Draw calls, set-pass calls and triangles come from
    /// <c>UnityStats</c>, which reports a frame that was really rendered — after frustum culling and
    /// after the SRP batcher, which is exactly the half the build's draw-call budget says it cannot
    /// see. The milliseconds are a desktop editor's and are worth reading against each other, never as
    /// a phone's frame rate. The GPU cost on a tile renderer is a device question and stays one.</para>
    ///
    /// <para><b>Draw calls and not batches</b>, because Unity 6000.7 removed <c>UnityStats.batches</c>
    /// and offers no profiler counter in its place. The two are not the same figure, so a report
    /// written before that change is not comparable with one written after it.</para>
    /// </summary>
    public sealed class FrameCostBenchRunner : MonoBehaviour
    {
        private const string ReportPath = "FrameCost.txt";
        private const string StationsPath = "Assets/_Project/Settings/BenchStations.asset";

        /// <summary>Frames rendered and thrown away at each station before anything is recorded.
        /// Streaming has settled by then, but the first frames after a jump still carry shader
        /// warm-up and a fresh shadow cascade.</summary>
        private const int WarmFrames = 60;

        /// <summary>Frames recorded at each station.</summary>
        private const int MeasuredFrames = 120;

        /// <summary>How long to let the streamer catch up after a teleport before warming, in
        /// unscaled seconds. The driver ticks four times a second, so this is several passes.</summary>
        private const float SettleSeconds = 2f;

        /// <summary>Longest wait for the additive world load before giving up, in seconds.</summary>
        private const float LoadPatience = 120f;

        /// <summary>
        /// Which quality level carries the pipeline asset Android ships, or −1 if nothing does.
        /// Written by <see cref="FrameCostBench"/> before this component's first frame, because the
        /// path to that asset lives in an assembly this one may not reference.
        /// </summary>
        public int MobileQualityLevel { get; set; } = -1;

        private struct Station
        {
            public Vector3 Position;
            public int SetPass;
            public int DrawCalls;
            public int Triangles;
            public float MeanMilliseconds;
            public float WorstMilliseconds;
            public long BytesPerFrame;
        }

        private float[] frameMilliseconds;

        private void Start()
        {
            StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            int levelWas = QualitySettings.GetQualityLevel();
            int frameRateWas = Application.targetFrameRate;
            int vSyncWas = QualitySettings.vSyncCount;
            float volumeWas = AudioListener.volume;

            // Silence, and it is not a courtesy.
            //
            // This bench holds Play mode for the better part of ten minutes with a car sitting at
            // idle, and EngineAudio is a synthesised harmonic stack on a one-second loop — so what it
            // produces is an unbroken drone for the whole run, out of a batch-mode process nobody
            // watched start. It was reported from the desk it was running on, as a headache, which is
            // the only instrument that was ever going to report it: every number this bench prints is
            // correct whether or not it is making a noise.
            //
            // AudioListener.volume is a runtime global and touches no asset, so there is nothing here
            // to leave modified in a working tree — unlike almost everything else this project mutes,
            // swaps or points elsewhere for the length of a measurement.
            AudioListener.volume = 0f;

            frameMilliseconds = new float[MeasuredFrames];

            var stations = AssetDatabase.LoadAssetAtPath<BenchStations>(StationsPath);
            if (stations == null || stations.Count == 0)
            {
                Debug.LogError($"[Horizon] No bench stations at {StationsPath}. Run "
                             + "Tools > Horizon > Rebuild Prototype Scene first — the build bakes the "
                             + "places this stands at, so that the bench and the draw-call report are "
                             + "about the same world.");
                Finish(levelWas, frameRateWas, vSyncWas, volumeWas);
                yield break;
            }

            // The world arrives from an additive load a frame or two after Bootstrap's own Start, and
            // on a cold asset database rather more than that.
            float waited = 0f;
            VehicleController vehicle = null;
            WorldStreamer streamer = null;

            while (waited < LoadPatience && (vehicle == null || streamer == null))
            {
                vehicle = FindFirstObjectByType<VehicleController>();
                streamer = FindFirstObjectByType<WorldStreamer>();
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            if (vehicle == null || streamer == null)
            {
                Debug.LogError("[Horizon] The world did not load. There is nothing to measure — see "
                             + "GameBootstrap, which logs its own reason when the additive load finds "
                             + "no vehicle.");
                Finish(levelWas, frameRateWas, vSyncWas, volumeWas);
                yield break;
            }

            // Dismiss the start screen, so what is being measured is the frame the game is played in
            // rather than a menu over a scrim. The HUD it leaves behind is part of the cost and is
            // meant to be in the picture.
            StartScreen start = FindFirstObjectByType<StartScreen>();
            if (start != null && !start.Finished)
            {
                start.Drive();
            }

            yield return null;

            var camera = FindFirstObjectByType<Horizon.Core.ChaseCamera>();
            QualityDirector quality = FindFirstObjectByType<QualityDirector>();
            QualityPreset presetWas = quality != null ? quality.Current : QualityPreset.Balanced;

            string pipeline = ReachMobilePipeline();

            var presets = new[] { QualityPreset.Low, QualityPreset.Balanced, QualityPreset.High };
            var table = new Station[presets.Length][];

            for (int p = 0; p < presets.Length; p++)
            {
                if (quality != null)
                {
                    quality.Apply(presets[p]);
                    quality.ApplyToWorld();
                }

                // After the director, every time: Apply is what writes the cap this has to remove.
                Uncap();

                table[p] = new Station[stations.Count];

                Debug.Log($"[Horizon] Frame cost: measuring {presets[p]} over {stations.Count} "
                        + $"stations ({p + 1} of {presets.Length}).");

                for (int s = 0; s < stations.Count; s++)
                {
                    yield return StandAt(vehicle, camera, streamer, stations.Positions[s]);
                    yield return MeasureHere(table[p], s, stations.Positions[s]);
                }
            }

            Report(presets, table, pipeline);

            if (quality != null)
            {
                quality.Apply(presetWas);
                quality.ApplyToWorld();
            }

            Finish(levelWas, frameRateWas, vSyncWas, volumeWas);
        }

        /// <summary>
        /// Switches to the quality level whose pipeline asset Android ships, and reports which asset
        /// the run is actually going through.
        ///
        /// <para><b>The name is returned so it can be stamped on the report.</b> A table that does not
        /// say which pipeline produced it is a table somebody will read as the phone's, and the editor
        /// runs <c>PC_RPAsset</c> by default — one renderer, no ambient occlusion, render scale 1.00
        /// against the mobile asset's 0.80. Measuring the wrong one and not saying so is the fault this
        /// project has already paid for twice.</para>
        /// </summary>
        private string ReachMobilePipeline()
        {
            if (MobileQualityLevel < 0)
            {
                Debug.LogWarning("[Horizon] Frame cost: no quality level points at the Android "
                               + "pipeline asset, so this run goes through whichever one the editor "
                               + "is on. The numbers are still real; they are just not the phone's. "
                               + "The report says which.");
            }
            else
            {
                QualitySettings.SetQualityLevel(MobileQualityLevel, true);
            }

            UniversalRenderPipelineAsset asset = UniversalRenderPipeline.asset;
            return asset != null ? asset.name : "no render pipeline asset";
        }

        /// <summary>Puts the car at a station and waits for the streamer to stop moving.</summary>
        private IEnumerator StandAt(
            VehicleController vehicle, Horizon.Core.ChaseCamera camera,
            WorldStreamer streamer, Vector3 position)
        {
            // Lifted clear and dropped, rather than placed on a height the bench worked out for
            // itself. The station is a plan position from the draw-call report and carries no ground
            // height with it; the suspension settles a car far more reliably than a second opinion
            // about where the road is would.
            vehicle.Teleport(position + Vector3.up * 2f, vehicle.transform.rotation);
            camera?.SnapToTarget();

            float settled = 0f;
            int lastCount = -1;

            while (settled < SettleSeconds)
            {
                if (streamer.LoadedCount != lastCount)
                {
                    // Still bringing chunks in or dropping them. Start the clock again, or a station
                    // measured mid-load reports whatever happened to be resident at the time.
                    lastCount = streamer.LoadedCount;
                    settled = 0f;
                }

                settled += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        /// <summary>Warms, then records. Nothing in the measuring loop allocates.</summary>
        private IEnumerator MeasureHere(Station[] row, int index, Vector3 position)
        {
            // A plain frame wait, and not WaitForEndOfFrame, which is what this bench hung on for
            // half an hour the first time it was run.
            //
            // WaitForEndOfFrame never resumes in batch mode. Unity signals it only from the end of
            // a rendered frame in a player loop with a screen attached, so a coroutine that yields
            // it under -batchmode simply stops: no exception, no warning, no log line, and a
            // process sitting at full CPU for ever. From outside it looks like a bench measuring
            // something very slowly, which is exactly what a bench is expected to look like. That
            // is the whole of the trap.
            //
            // A plain null resumes after Update, so UnityStats is read one frame behind what was
            // drawn. Over a hundred and twenty frames at a station where nothing moves, one frame
            // of lag is worth nothing and being able to run at all is worth a great deal. It also
            // allocates nothing, which matters here because this bench reports allocation.
            for (int i = 0; i < WarmFrames; i++)
            {
                yield return null;
            }

            // "GC Allocated In Frame" is the only figure here that is bytes rather than a count, and
            // it is the one the performance budget has asserted since its first line: no per-frame
            // allocation in driving code. Nothing has ever checked it, because a build cannot — only a
            // running frame can.
            ProfilerRecorder allocated = ProfilerRecorder.StartNew(
                ProfilerCategory.Memory, "GC Allocated In Frame");

            long setPass = 0;
            long drawCalls = 0;
            long triangles = 0;
            long bytes = 0;
            int byteSamples = 0;

            for (int i = 0; i < MeasuredFrames; i++)
            {
                yield return null;

                setPass += UnityStats.setPassCalls;
                drawCalls += UnityStats.drawCalls;
                triangles += UnityStats.triangles;

                frameMilliseconds[i] = Time.unscaledDeltaTime * 1000f;

                if (allocated.Valid && allocated.Count > 0)
                {
                    bytes += allocated.LastValue;
                    byteSamples++;
                }
            }

            allocated.Dispose();

            System.Array.Sort(frameMilliseconds);

            float total = 0f;
            for (int i = 0; i < MeasuredFrames; i++)
            {
                total += frameMilliseconds[i];
            }

            // The worst tenth rather than the single worst frame. One frame is whatever the operating
            // system was doing; a tenth of them is the shape of the cost.
            int worstFrom = Mathf.Max(0, MeasuredFrames - MeasuredFrames / 10);
            float worstTotal = 0f;
            for (int i = worstFrom; i < MeasuredFrames; i++)
            {
                worstTotal += frameMilliseconds[i];
            }

            // Nothing drawn is not the same as nothing costing anything, and the two are
            // indistinguishable in the table. A run with no renderer behind it -- -nographics, a
            // headless box, a batch mode that turns out not to draw -- would fill every column
            // with a confident zero, which is the shape of an answer. Reported per station rather
            // than once at the end, because which stations came back empty is what tells the two
            // cases apart.
            if (drawCalls == 0)
            {
                Debug.LogError(
                    $"[Horizon] Frame cost: station {index + 1} drew nothing across "
                    + $"{MeasuredFrames} frames. Nothing was rendered, so this row is not a "
                    + "measurement of a cheap world -- it is the absence of a renderer. Run the "
                    + "bench from Tools > Horizon > Measure Frame Cost in the editor.");
            }

            row[index] = new Station
            {
                Position = position,
                SetPass = Mathf.RoundToInt(setPass / (float)MeasuredFrames),
                DrawCalls = Mathf.RoundToInt(drawCalls / (float)MeasuredFrames),
                Triangles = Mathf.RoundToInt(triangles / (float)MeasuredFrames),
                MeanMilliseconds = total / MeasuredFrames,
                WorstMilliseconds = worstTotal / Mathf.Max(1, MeasuredFrames - worstFrom),
                BytesPerFrame = byteSamples > 0 ? bytes / byteSamples : -1,
            };
        }

        /// <summary>
        /// Takes the frame-rate cap off.
        ///
        /// <para>Called after every <c>QualityDirector.Apply</c>, which is what puts it back on. See
        /// the class remarks: a capped bench measures the cap.</para>
        /// </summary>
        private static void Uncap()
        {
            Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = 0;
        }

        private void Report(QualityPreset[] presets, Station[][] table, string pipeline)
        {
            var text = new StringBuilder();
            CultureInfo culture = CultureInfo.InvariantCulture;

            text.AppendLine("Frame cost");
            text.AppendLine("==========");
            text.AppendLine();
            text.AppendLine($"Pipeline: {pipeline}");
            text.AppendLine($"Device:   {SystemInfo.graphicsDeviceName}");
            text.AppendLine($"Frames:   {WarmFrames} warm, {MeasuredFrames} measured per station");
            text.AppendLine();
            text.AppendLine("Draw calls, set-pass calls and triangles are what the renderer really did:");
            text.AppendLine("after frustum culling and after the SRP batcher, which is the half the");
            text.AppendLine("build's draw-call budget says it cannot see. Milliseconds are a desktop");
            text.AppendLine("editor's and mean something against each other, not as a phone's frame");
            text.AppendLine("rate. The GPU cost on a tile renderer is a device question and stays one.");

            int worstDrawCalls = 0;
            string worstWhere = "-";
            long worstBytes = 0;

            for (int p = 0; p < presets.Length; p++)
            {
                text.AppendLine();
                text.AppendLine(presets[p].ToString());
                text.AppendLine(new string('-', presets[p].ToString().Length));
                text.AppendLine(string.Format(
                    culture,
                    "{0,3}  {1,16}{2,9}{3,9}{4,10}{5,9}{6,9}{7,11}",
                    "#", "where", "draws", "setpass", "tris k", "ms", "worst", "GC B/frame"));

                Station[] row = table[p];
                for (int s = 0; s < row.Length; s++)
                {
                    Station station = row[s];

                    text.AppendLine(string.Format(
                        culture,
                        "{0,3}  {1,16}{2,9}{3,9}{4,10}{5,9}{6,9}{7,11}",
                        s + 1,
                        $"({station.Position.x:0}, {station.Position.z:0})",
                        station.DrawCalls,
                        station.SetPass,
                        (station.Triangles / 1000f).ToString("F0", culture),
                        station.MeanMilliseconds.ToString("F2", culture),
                        station.WorstMilliseconds.ToString("F2", culture),
                        station.BytesPerFrame < 0 ? "-" : station.BytesPerFrame.ToString(culture)));

                    if (station.DrawCalls > worstDrawCalls)
                    {
                        worstDrawCalls = station.DrawCalls;
                        worstWhere = $"{presets[p]} at station {s + 1} "
                                   + $"({station.Position.x:0}, {station.Position.z:0})";
                    }

                    if (station.BytesPerFrame > worstBytes)
                    {
                        worstBytes = station.BytesPerFrame;
                    }
                }
            }

            string path = Path.Combine(Application.dataPath, "..", ReportPath);
            File.WriteAllText(Path.GetFullPath(path), text.ToString());

            Debug.Log($"[Horizon] Frame cost:\n{text}");
            Debug.Log($"[Horizon] Written to {ReportPath}");

            // The number the build has been warning about for months, measured at last. The build's
            // own figure counts material slots on everything inside the load radius with no culling
            // and no batching; this one is what the renderer was asked to do. If they are far apart,
            // the thing to change is the threshold in ReportDrawCallBudget and not the world.
            Debug.Log($"[Horizon] Frame cost: worst measured draw-call count is {worstDrawCalls}, at "
                    + $"{worstWhere}. Compare against the build's upper bound for the same station.");

            if (worstBytes > 0)
            {
                Debug.LogWarning(
                    $"[Horizon] Frame cost: up to {worstBytes} bytes are allocated per frame while "
                    + "driving. The performance budget has said 'no per-frame GC allocation in "
                    + "driving code' since its first line and nothing had ever checked it — a build "
                    + "cannot, only a running frame can. This is a finding, not a measurement error: "
                    + "on a phone it is the usual cause of stutter.");
            }
        }

        /// <summary>
        /// Puts the editor back and ends the run.
        ///
        /// <para>In an editor session that means leaving Play mode, and <see cref="FrameCostBench"/>
        /// reopens whatever scene was showing before. In a batch run the process is ended outright,
        /// because Unity is deliberately started without <c>-quit</c> for this — the play loop has to
        /// keep turning until the last station has been measured.</para>
        /// </summary>
        private void Finish(int qualityLevel, int frameRate, int vSync, float volume)
        {
            QualitySettings.SetQualityLevel(qualityLevel, true);
            Application.targetFrameRate = frameRate;
            QualitySettings.vSyncCount = vSync;
            AudioListener.volume = volume;

            if (Application.isBatchMode)
            {
                EditorApplication.Exit(0);
                return;
            }

            EditorApplication.ExitPlaymode();
        }
    }
}

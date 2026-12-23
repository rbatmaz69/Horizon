using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Horizon.Career;
using Horizon.Game;
using Horizon.Racing;
using Horizon.Vehicle;
using UnityEditor;
using UnityEditor.Profiling;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.Profiling;

namespace Horizon.EditorTools
{
    /// <summary>
    /// What a frame of a race asks for that a frame of a drive does not: memory, by who asked for it, and
    /// milliseconds. The memory is the reason it exists, since garbage is what makes a phone stutter and nothing
    /// on the screen says where it came from.
    /// </summary>
    [DefaultExecutionOrder(-15)]
    public sealed class RaceCostRunner : MonoBehaviour
    {
        private const int Frames = 240;

        private RaceDirector race;
        private RivalDriver driver;
        private SpeedProfile profile;
        private RaceSession driving;
        private readonly RoadPicture road = new RoadPicture();

        private void Start() => StartCoroutine(Run());

        private static T Get<T>() where T : Object => FindFirstObjectByType<T>(FindObjectsInactive.Include);

        private IEnumerator Run()
        {
            AudioListener.volume = 0f;
            Application.targetFrameRate = 60;
            CareerBook.Use(new CareerState());
            float end = Time.realtimeSinceStartup + 60f;
            while ((Get<StartScreen>() == null || !Get<StartScreen>().WorldReady) && Time.realtimeSinceStartup < end)
            {
                yield return null;
            }

            race = RaceDirector.Current;
            Get<MenuPanels>().Show(MenuPage.CarChoice);
            yield return null;
            Get<StarterScreen>().Pick(1);
            Get<StarterScreen>().Take();
            yield return null;
            Get<PauseMenu>().Resume();
            yield return new WaitForSecondsRealtime(4f);
            yield return Measure("free drive");
            foreach (string id in new[] { "c3.grand", "c2.quay", "c2.rush" })
            {
                EventSpec spec = EventCatalog.Find(id);
                race.Begin(spec);
                yield return new WaitForSecondsRealtime(12f);
                yield return Measure($"{spec.Id} ({spec.Mode}, {spec.Rivals} rivals)");
                race.Abandon();
                yield return new WaitForSecondsRealtime(1f);
                Get<PauseMenu>().SetPaused(false);
            }

            EditorApplication.Exit(0);
        }

        private IEnumerator Measure(string what)
        {
            ProfilerDriver.ClearAllFrames();
            ProfilerDriver.profileEditor = false;
            Profiler.maxUsedMemory = 512 * 1024 * 1024;
            ProfilerDriver.enabled = true;
            Profiler.enabled = true;
            Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = 0;
            float from = Time.realtimeSinceStartup;
            for (int i = 0; i < Frames; i++)
            {
                yield return null;
            }

            float each = (Time.realtimeSinceStartup - from) / Frames;
            Application.targetFrameRate = 60;
            Profiler.enabled = false;
            ProfilerDriver.enabled = false;
            yield return null;
            var bytes = new Dictionary<string, (double Bytes, int Frames)>();
            var children = new List<int>();
            int read = 0;
            double script = 0.0;
            for (int frame = ProfilerDriver.firstFrameIndex; frame >= 0 && frame <= ProfilerDriver.lastFrameIndex; frame++)
            {
                using HierarchyFrameDataView view = ProfilerDriver.GetHierarchyFrameDataView(
                    frame, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnTotalTime, false);
                if (view == null || !view.valid)
                {
                    continue;
                }

                read++;
                script += view.GetItemColumnDataAsDouble(view.GetRootItemID(), HierarchyFrameDataView.columnTotalTime);
                Walk(view, view.GetRootItemID(), bytes);
            }

            string list = string.Join("\n    ", bytes.OrderByDescending(b => b.Value.Bytes).Take(14)
                .Select(b => $"{b.Value.Bytes / Mathf.Max(1, read),8:0} B a frame, in {b.Value.Frames} of {read}: {b.Key}"));
            Debug.Log($"[RaceCost] {what}: {read} frames, {each * 1000f:0.0} ms apart, {script / Mathf.Max(1, read):0.0} ms on the main thread, "
                      + $"{bytes.Sum(b => b.Value.Bytes) / Mathf.Max(1, read):0} B a frame\n    {list}\n");
        }

        /// <summary>The deepest named thing that allocated, so a manager is not blamed for what it called.</summary>
        private static double Walk(HierarchyFrameDataView view, int item, Dictionary<string, (double, int)> bytes)
        {
            double whole = view.GetItemColumnDataAsDouble(item, HierarchyFrameDataView.columnGcMemory);
            if (whole <= 0.0)
            {
                return 0.0;
            }

            var children = new List<int>();
            view.GetItemChildren(item, children);
            double below = 0.0;
            foreach (int child in children)
            {
                if (view.GetItemName(child) != "GC.Alloc")
                {
                    below += Walk(view, child, bytes);
                }
            }

            if (whole - below > 0.5)
            {
                string name = view.GetItemPath(item);
                name = name.Length > 110 ? "…" + name.Substring(name.Length - 110) : name;
                bytes.TryGetValue(name, out (double Bytes, int Frames) had);
                bytes[name] = (had.Bytes + whole - below, had.Frames + 1);
            }

            return whole;
        }

        private void FixedUpdate()
        {
            VehicleController car = PlayerVehicle.Current;
            if (race == null || race.Session == null || car == null || race.Session.Phase == RacePhase.Over)
            {
                driver = null;
                return;
            }

            if (driver == null || driving != race.Session)
            {
                driving = race.Session;
                driver = new RivalDriver(new RivalStyle { Pace = 0.95f, Nerve = 0.7f, Bottle = 0.6f }, 0);
                profile = new SpeedProfile(race.Route, car.Config, 0.9f, 1f);
                car.SetInput(driver);
            }

            road.Clear();
            if (race.Session.Phase != RacePhase.Running)
            {
                driver.Rest(false);
                return;
            }

            float at = race.Route.Project(car.transform.position, race.Session.Of(0).At, 60f, out float across);
            driver.Think(Time.fixedDeltaTime, race.Route, profile, car, car.GetComponent<Rigidbody>(), car.GetComponent<NitroSystem>(), at, across, road);
        }
    }
}

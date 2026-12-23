using System.Collections.Generic;
using System.Text;
using Horizon.Career;
using Horizon.Game;
using Horizon.Racing;
using Horizon.Vehicle;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Horizon.EditorTools
{
    /// <summary>
    /// Asks of every event what no picture and no simulator can: whether its course exists in the finished world,
    /// whether what it asks for can be done there, whether it takes as long as it says, and whether everything
    /// it says is there in both languages.
    /// </summary>
    public static class CareerCheck
    {
        [MenuItem("Tools/Horizon/Validate Career")]
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/World_MountainPass.unity", OpenSceneMode.Single);
            var world = Object.FindFirstObjectByType<RaceWorld>(FindObjectsInactive.Include);
            VehicleBodySet garage = world.Rival(0).Bodies;
            var faults = new List<string>();
            var table = new StringBuilder("[Horizon] Events: name, course, minutes said and worked out, fastest place\n");
            float minutes = 0f;

            foreach (EventSpec spec in EventCatalog.All)
            {
                Known(spec.Name, faults);
                float seconds = 0f, peak = 0f;
                foreach (string name in new[] { spec.Route, spec.SecondRoute })
                {
                    if (string.IsNullOrEmpty(name))
                    {
                        continue;
                    }

                    RaceRoute route = world.Routes.Find(name);
                    if (route == null)
                    {
                        faults.Add($"{spec.Id} runs along {name}, which is not there");
                        continue;
                    }

                    VehicleConfig car = Object.Instantiate(garage.ConfigOf(0));
                    CarTuning.BringTo(car, CarClasses.CeilingOf(spec.Class) - 25);
                    var profile = new SpeedProfile(route, car, 0.915f, spec.Weather == 3 ? 0.82f : 1f);
                    seconds += profile.Seconds * (route.Loop ? spec.Laps : 1);
                    float flat = PerformanceIndex.Of(car).TopKmh / 3.6f;
                    for (float d = 0f; d < route.Length; d += 10f)
                    {
                        peak = Mathf.Max(peak, Mathf.Min(flat, profile.PaceAt(d)) * 3.6f);
                    }

                    Object.DestroyImmediate(car);
                }

                // Two runs of a duel, a getting away from the line, and somebody who is not the machine.
                float real = seconds * 1.12f / 60f * (spec.Mode == RaceMode.Touge ? 2f : 1f) + 0.1f;
                minutes += real;
                table.AppendLine($"  {spec.Id,-12} {spec.Route,-20} {spec.Class} {spec.Minutes,5:0.0} {real,5:0.0}  {peak,4:0} km/h");
                if (Mathf.Abs(real - spec.Minutes) > 0.35f + 0.25f * real)
                {
                    faults.Add($"{spec.Id} says {spec.Minutes:0.0} minutes and takes about {real:0.0}");
                }

                if (spec.Bonus == BonusKind.TopSpeed && spec.BonusValue > peak * 0.95f)
                {
                    faults.Add($"{spec.Id} asks for {spec.BonusValue} km/h where {peak:0} is the most there is");
                }

                if (spec.Rival >= 0)
                {
                    int index = PerformanceIndex.Of(garage.ConfigOf(RivalCatalog.All[spec.Rival].Car)).Value;
                    if (index > CarClasses.CeilingOf(spec.Class))
                    {
                        faults.Add($"{spec.Id}: the car of {RivalCatalog.All[spec.Rival].Name} is {index} and too good for {spec.Class}");
                    }
                }
            }

            foreach (RivalSpec rival in RivalCatalog.All)
            {
                Known(rival.Line, faults);
                foreach (string home in rival.Homes)
                {
                    if (world.Routes.Find(home) == null)
                    {
                        faults.Add($"{rival.Name} is at home on {home}, which is not there");
                    }
                }
            }

            foreach (string text in RivalMessages.Texts())
            {
                Known(text, faults);
            }

            foreach (SpotSpec spot in SpotCatalog.All)
            {
                Known(spot.Name, faults);
            }

            foreach (DriveTasks.Entry task in DriveTasks.All)
            {
                Known(task.Name, faults);
            }

            foreach (ChapterSpec chapter in ChapterTable.All)
            {
                Known(chapter.Name, faults);
                Known(chapter.Region, faults);
            }

            for (int i = 0; i < CarCatalog.All.Length; i++)
            {
                int index = PerformanceIndex.Of(garage.ConfigOf(i)).Value;
                if (Mathf.Abs(index - CarCatalog.All[i].Index) > 3 || CarClasses.Of(index) != CarCatalog.All[i].Class)
                {
                    faults.Add($"{CarCatalog.All[i].Name} is listed at {CarCatalog.All[i].Index} and measures {index}");
                }
            }

            Debug.Log(table);
            foreach (string fault in faults)
            {
                Debug.LogError("[Horizon] Career: " + fault);
            }

            Debug.Log($"[Horizon] Career: {EventCatalog.All.Count} events, {minutes:0} minutes of driving once each, "
                      + $"{SpotCatalog.All.Count} challenges, {faults.Count} faults.");
            if (Application.isBatchMode && faults.Count > 0)
            {
                EditorApplication.Exit(3);
            }
        }

        private static void Known(string english, List<string> faults)
        {
            // A person is called the same in every language.
            if (!UiText.Has(english) && !System.Array.Exists(RivalCatalog.All, rival => rival.Name == english))
            {
                faults.Add($"no German for \"{english}\"");
            }
        }
    }
}

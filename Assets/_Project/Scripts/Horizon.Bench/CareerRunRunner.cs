using System.Collections;
using System.Collections.Generic;
using Horizon.Career;
using Horizon.Game;
using Horizon.Racing;
using Horizon.Vehicle;
using UnityEditor;
using UnityEngine;

namespace Horizon.EditorTools
{
    /// <summary>
    /// Plays the game through its own pages: takes a first car, races every discipline to its result, buys a part,
    /// a car, and beats a boss. The player's car is driven by a rival's head, and everything else is the game as it
    /// ships. Each step says what it found, and a step that finds the wrong thing is an error.
    /// </summary>
    [DefaultExecutionOrder(-15)]
    public sealed class CareerRunRunner : MonoBehaviour
    {
        private RaceDirector race;
        private RivalDriver driver;
        private SpeedProfile profile;
        private RaceSession driving;
        private readonly RoadPicture road = new RoadPicture();
        private int wrong;
        private float pace = 1f;

        private void Start() => StartCoroutine(Run());

        private void Check(string what, bool good)
        {
            Debug.Log($"[Flow] {(good ? "ok  " : "WRONG")} {what}");
            wrong += good ? 0 : 1;
        }

        private static T Get<T>() where T : Object => FindFirstObjectByType<T>(FindObjectsInactive.Include);

        private IEnumerator Run()
        {
            AudioListener.volume = 0f;
            Time.maximumDeltaTime = 1f;
            CareerBook.Use(new CareerState());
            var start = Get<StartScreen>();
            var panels = Get<MenuPanels>();
            float until = Time.realtimeSinceStartup + 60f;
            while ((start == null || !start.WorldReady) && Time.realtimeSinceStartup < until)
            {
                start = Get<StartScreen>();
                yield return null;
            }

            race = RaceDirector.Current;
            Check("the world came up and there is a race director", start != null && start.WorldReady && race != null);
            panels.SetHome(MenuPage.CarChoice);
            panels.Show(MenuPage.CarChoice);
            yield return Frames(5);
            var starter = Get<StarterScreen>();
            starter.Pick(1);
            yield return Frames(2);
            starter.Take();
            yield return Frames(3);
            CareerState state = CareerBook.State;
            Check("the first car is a Saloon and is the one driven", state.Begun && state.Driving == 7 && PlayerChoices.Car == 7);
            Check("the events page is open on the first event",
                panels.Current == (int)MenuPage.Events && Get<EventsScreen>().Selected.Id == "c1.first");

            string only = BenchArguments.Value("-only");
            if (only.Length == 0 || only == "a")
            {
                yield return Drive("c1.first", true);
                Check("the race paid", state.Credits > 1500 && state.Reputation > 0);
                yield return Drive("c1.village", true);
                int before = PerformanceIndex.Of(PlayerVehicle.Current.Config).Value;
                state.Credits += 5000;
                state.Reputation = Mathf.Max(state.Reputation, LevelCurve.TotalAt(3));
                panels.Show(MenuPage.Tuning);
                yield return Frames(3);
                var tuning = Get<TuningScreen>();
                tuning.PickPart((int)PartKind.Engine);
                tuning.PickStage(1);
                tuning.Fit();
                yield return Frames(3);
                int after = PerformanceIndex.Of(PlayerVehicle.Current.Config).Value;
                Check($"an engine part took the car from {before} to {after}", after > before && state.Current.Fitted[0] == 1);
                panels.Show(MenuPage.Garage);
                yield return Frames(3);
                state.Credits = 20000;
                state.Reputation = LevelCurve.TotalAt(5);
                start.SelectCar(1);
                yield return Frames(2);
                start.TakeShownCar();
                yield return Frames(2);
                Check("an Estate was bought and is driven", state.CarOf(1) != null && state.Driving == 1);
                start.SelectCar(7);
                yield return Frames(2);
                yield return Drive("c1.strip", true);
            }

            if (only.Length == 0 || only == "b")
            {
                state.Reputation = LevelCurve.TotalAt(7);
                yield return Drive("c1.clock", false);
                yield return Drive("c1.out", false);
                yield return Drive("c1.motorway", false);
            }

            if (only.Length == 0 || only == "c")
            {
                foreach (EventSpec spec in EventCatalog.All)
                {
                    if (spec.Chapter == 1 && !spec.IsBoss)
                    {
                        state.Stars[spec.Id] = 7;
                    }
                }

                state.Reputation = LevelCurve.TotalAt(7);
                yield return Drive("c1.boss", true);
                Check("a second run was asked for", race.Report.AnotherLeg);
                Get<ResultScreen>().Next();
                yield return Follow("c1.boss, second run", true);
                bool beaten = state.Beaten("c1.boss");
                Check($"the boss gave his presents only if he was beaten ({beaten})",
                    beaten == state.UniqueParts.Contains((int)PartKind.Tyres));
                yield return Drive("c1.slide", false);
            }

            // Leaving half way, and starting over.
            race.Begin(EventCatalog.Find("c1.first"));
            yield return Seconds(8f);
            race.Restart();
            yield return Seconds(2f);
            Check("a race started over is back at its lights", race.Session != null && race.Session.Now < 1f);
            race.Abandon();
            yield return Frames(3);
            Check("a race that was left has given everything back",
                !RaceDirector.IsRacing && PlayerChoices.WeatherForNow == null && !PlayerVehicle.Current.HeldOnLine
                && Time.timeScale > 0f && Get<TrafficDirector>().Share == 1f);

            var copy = CareerState.Read(state.Write());
            Check("the career reads back as it was written",
                copy.Credits == state.Credits && copy.Reputation == state.Reputation && copy.Cars.Count == state.Cars.Count);

            Debug.Log($"[Flow] finished, {wrong} wrong");
            Time.captureDeltaTime = 0f;
            EditorApplication.Exit(wrong == 0 ? 0 : 3);
        }

        private IEnumerator Frames(int count)
        {
            Time.captureDeltaTime = 0f;
            for (int i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        private IEnumerator Seconds(float seconds)
        {
            Time.captureDeltaTime = 0.1f;
            for (float t = 0f; t < seconds; t += 0.1f)
            {
                yield return null;
            }

            Time.captureDeltaTime = 0f;
        }

        private IEnumerator Drive(string id, bool mustArrive)
        {
            EventSpec spec = EventCatalog.Find(id);
            Get<EventsScreen>().OpenOn(spec);
            yield return Frames(2);
            Get<EventsScreen>().Go();
            yield return null;
            Check($"{id} started", RaceDirector.IsRacing && race.Event == spec);
            yield return Follow(id, mustArrive);
        }

        private int heardTune = -1;

        private IEnumerator Follow(string id, bool mustArrive)
        {
            if (!RaceDirector.IsRacing)
            {
                yield break;
            }

            RaceSession session = race.Session;
            float limit = race.Route.LapLength * session.Laps / 9f + 60f;
            float real = Time.realtimeSinceStartup;
            float stuck = 0f;
            int resets = 0, voices = 0;
            var music = FindFirstObjectByType<MusicDirector>();
            var rivals = FindFirstObjectByType<RivalVoices>();
            int before = music.Underruns;
            Time.captureDeltaTime = 0.1f;
            while (RaceDirector.IsRacing && session.Now < limit)
            {
                stuck = session.Now > 5f && Mathf.Abs(PlayerVehicle.Current.ForwardSpeed) < 1.5f ? stuck + 0.1f : 0f;
                if (stuck > 3f && race.CanReset)
                {
                    race.ResetCar();
                    stuck = 0f;
                    resets++;
                }

                voices = Mathf.Max(voices, rivals.Sounding);
                heardTune = Mathf.Max(heardTune, music.RaceTune);
                yield return null;
            }

            Time.captureDeltaTime = 0f;
            RaceReport report = race.Report;
            bool home = !RaceDirector.IsRacing && report != null;
            string said = home
                ? $"place {report.Result.Place}/{report.Result.Field} in {report.Result.Seconds:0.0} s, "
                  + $"points {report.Result.Points:0}, medal {report.Result.Medal}, stars {report.StarsNow}, bonus {report.Result.BonusMet}, "
                  + $"top {race.TopKmh:0} km/h, knock {race.HardestKnock:0.0}, paid {report.Pay.Count} lines"
                : $"still at {session.Of(0).Total:0} of {race.Route.LapLength * session.Laps:0} m after {session.Now:0} s, "
                  + $"at {PlayerVehicle.Current.transform.position}";
            Check($"{id}: {said}, {resets} resets, {Time.realtimeSinceStartup - real:0} s of real time",
                home && (!mustArrive || report.Result.Finished) && Time.timeScale == 0f
                && Get<MenuPanels>().Current == (int)MenuPage.Result);
            Debug.Log($"[Flow]      heard: race tune {heardTune}, {voices} rival engines at most, {music.Underruns - before} gaps in the music");
            heardTune = -1;
            if (home && race.Medals[0] > 0f)
            {
                Debug.Log($"[Flow]      medals {race.Medals[0]:0.0} / {race.Medals[1]:0.0} / {race.Medals[2]:0.0}");
            }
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
                driver = new RivalDriver(new RivalStyle { Pace = pace, Nerve = 0.7f, Bottle = 0.6f }, 0);
                profile = new SpeedProfile(race.Route, car.Config, 0.915f, 1f);
                car.SetInput(driver);
            }

            road.Clear();
            var world = Get<RaceWorld>();
            for (int i = 0; i < race.RivalsDriving; i++)
            {
                RivalCar rival = world.Rival(i);
                road.Add(new RoadObstacle
                {
                    Position = rival.transform.position, Velocity = rival.transform.forward * rival.Speed,
                    HalfLength = 2.3f, HalfWidth = 1.05f, Racer = i + 1,
                });
            }

            Get<TrafficDirector>().Describe(road, car.transform.position, 260f);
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

using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Horizon.Career;
using Horizon.Game;
using Horizon.Racing;
using Horizon.Vehicle;
using Horizon.World;
using UnityEditor;
using UnityEngine;

namespace Horizon.EditorTools
{
    /// <summary>
    /// Lets the rivals race every course of the career by themselves, in the finished world and on real wheels,
    /// and writes down who arrived, how often anybody had to be put back on the road, and in what time.
    ///
    /// <para>The whole world is loaded for it and the clock runs as fast as the machine can step it, so an hour
    /// of racing is a few minutes. <c>-benchPart 1/3</c> takes a third of the list, <c>-only name</c> the courses
    /// whose name holds that.</para>
    /// </summary>
    public sealed class RivalBenchRunner : MonoBehaviour
    {
        private RaceWorld world;
        private readonly RoadPicture road = new RoadPicture();
        private RaceSession session;
        private RivalCar[] field;
        private readonly StringBuilder report = new StringBuilder();
        private float lastTrace;
        private bool trace;

        private struct Entry
        {
            public string Route;
            public CarClass Class;
            public RaceMode Mode;
            public int Laps;
            public float Pace;
            public bool Wet;

            /// <summary>Nobody races anybody for drift points or against the clock.</summary>
            public bool Alone;
        }

        private void Start() => StartCoroutine(Run());

        private void OnDestroy() => RivalCar.NeverOnRails = false;

        private IEnumerator Run()
        {
            AudioListener.volume = 0f;
            Time.maximumDeltaTime = 2f;
            WorldStreamingDriver.Hold = true;
            RivalCar.NeverOnRails = true;
            yield return null;
            yield return null;
            world = FindFirstObjectByType<RaceWorld>();
            if (world == null)
            {
                Debug.LogError("[Horizon] No RaceWorld in this scene: rebuild it first.");
                Finish(1);
                yield break;
            }

            foreach (WorldChunk chunk in FindObjectsByType<WorldChunk>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                chunk.gameObject.SetActive(true);
                chunk.SetLoaded(true);
                chunk.SetCollisionEnabled(true);
            }

            // The pool of traffic stands about where it was left, and its cars are solid.
            foreach (Transform part in FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (part != null && (part.name == "Traffic" || part.name == "RemoteCars"))
                {
                    part.gameObject.SetActive(false);
                }
            }

            VehicleController player = PlayerVehicle.Current;
            if (player != null)
            {
                player.gameObject.SetActive(false);
            }

            string only = BenchArguments.Value("-only");
            trace = BenchArguments.Value("-trace").Length > 0;
            var list = new List<Entry>();
            var seen = new HashSet<string>();
            foreach (EventSpec spec in EventCatalog.All)
            {
                Add(list, seen, spec, spec.Route, spec.Mode == RaceMode.Boss ? RaceMode.Sprint : spec.Mode, only);
                if (!string.IsNullOrEmpty(spec.SecondRoute))
                {
                    Add(list, seen, spec, spec.SecondRoute, spec.SecondLeg, only);
                }
            }

            BenchArguments.Range(list.Count, out int from, out int to);
            report.AppendLine("Course               Class Car          PI   Time s  km/h  Best kmh  Put back  Off road  Arrived");
            int runs = 0;
            int arrived = 0;
            int clean = 0;
            int rescues = 0;
            for (int i = from; i < to; i++)
            {
                Entry entry = list[i];
                RaceRoute route = world.Routes.Find(entry.Route);
                Begin(route, entry, out VehicleBodySet set, out int[] cars);
                float limit = route.LapLength * session.Laps / 7f + 60f;
                Time.captureDeltaTime = 1f;
                while (session.Phase != RacePhase.Over && session.Now < limit)
                {
                    yield return null;
                }

                Time.captureDeltaTime = 0f;
                for (int c = 0; c < field.Length; c++)
                {
                    RaceTracker t = session.Of(c);
                    runs++;
                    bool home = t.Finished;
                    arrived += home ? 1 : 0;
                    clean += home && field[c].Rescues == 0 ? 1 : 0;
                    rescues += field[c].Rescues;
                    report.AppendLine(
                        $"{entry.Route,-20} {entry.Class,-5} {set.NameOf(cars[c]),-12} "
                        + $"{PerformanceIndex.Of(field[c].Vehicle.Config).Value,4} {(home ? t.Time : session.Now),7:0.0} "
                        + $"{t.Furthest / Mathf.Max(1f, home ? t.Time : session.Now) * 3.6f,5:0} "
                        + $"{best[c] * 3.6f,9:0} {field[c].Rescues,9} {field[c].Excursions,9}  "
                        + (home ? "yes" : $"NO, {t.Furthest:0} of {route.LapLength * session.Laps:0} m at {field[c].transform.position}"));
                    field[c].Leave();
                }

                session = null;
                File.WriteAllText("RivalBench" + BenchArguments.Suffix + ".txt", report.ToString());
                yield return null;
            }

            report.AppendLine($"\n{runs} drives: {arrived} arrived, {clean} of them without being put back once "
                              + $"({100f * clean / Mathf.Max(1, runs):0.0} %), {rescues} rescues.");
            File.WriteAllText("RivalBench" + BenchArguments.Suffix + ".txt", report.ToString());
            Finish(0);
        }

        private float[] best;

        /// <summary>The last seconds of every car, told only when one had to be put back.</summary>
        private readonly Queue<string>[] past = new Queue<string>[8];
        private int[] told;

        private void Add(List<Entry> list, HashSet<string> seen, EventSpec spec, string route, RaceMode mode, string only)
        {
            if (world.Routes.Find(route) == null || !seen.Add(route + spec.Class)
                || only.Length > 0 && !System.Array.Exists(only.Split(','), route.Contains))
            {
                return;
            }

            list.Add(new Entry
            {
                Route = route, Class = spec.Class, Mode = mode == RaceMode.Drag ? RaceMode.Drag : RaceMode.Sprint,
                Laps = 1, Pace = 0.92f, Wet = spec.Weather == 3, Alone = !EventSpec.FieldIn(mode),
            });
        }

        private void Begin(RaceRoute route, Entry entry, out VehicleBodySet set, out int[] cars)
        {
            int count = Mathf.Min(world.RivalCount, entry.Alone ? 1 : entry.Mode == RaceMode.Drag ? 2 : 5);
            set = world.Rival(0).Bodies;
            cars = Pick(set, entry.Class, count);
            field = new RivalCar[count];
            best = new float[count];
            told = new int[count];
            session = new RaceSession(route, entry.Mode, entry.Laps, count);
            for (int i = 0; i < count; i++)
            {
                field[i] = world.Rival(i);
                route.GridSlot(i, out float at, out float across);
                var style = new RivalStyle
                {
                    Pace = RaceSession.ShareOf(entry.Pace - 0.03f * i, RaceDifficulty.Normal), Nerve = 0.4f + 0.12f * i, Slips = 0.4f,
                    Reaction = 0.15f + 0.05f * i, Bottle = 0.6f,
                };
                field[i].Enter(route, cars[i], i * 3, 0, null, style, i, at, across, entry.Wet ? 0.82f : 1f);
                if (entry.Mode == RaceMode.Drag)
                {
                    field[i].Driver.Lane = across;
                }

                session.PlaceOnGrid(i, at, across);
            }

            session.StartLights(2f);
        }

        /// <summary>Cars of the class, and the nearest ones when there are too few.</summary>
        private static int[] Pick(VehicleBodySet set, CarClass wanted, int count)
        {
            var byDistance = new List<(float Off, int Car)>();
            int floor = CarClasses.FloorOf(wanted);
            int ceiling = CarClasses.CeilingOf(wanted);
            for (int i = 0; i < set.BodyCount; i++)
            {
                int index = PerformanceIndex.Of(set.ConfigOf(i)).Value;
                float off = index < floor ? floor - index : index > ceiling ? index - ceiling : 0f;
                byDistance.Add((off * 100f + (ceiling - index) * 0.01f, i));
            }

            byDistance.Sort((a, b) => a.Off.CompareTo(b.Off));
            var picked = new int[count];
            for (int i = 0; i < count; i++)
            {
                picked[i] = byDistance[i].Car;
            }

            return picked;
        }

        private void FixedUpdate()
        {
            if (session == null || session.Phase == RacePhase.Over)
            {
                return;
            }

            float dt = Time.fixedDeltaTime;
            session.Tick(dt);
            bool racing = session.Phase == RacePhase.Running;
            road.Clear();
            for (int i = 0; i < field.Length; i++)
            {
                Rigidbody body = field[i].GetComponent<Rigidbody>();
                road.Add(new RoadObstacle
                {
                    Position = body.position, Velocity = body.linearVelocity, HalfLength = 2.4f, HalfWidth = 1.05f, Racer = i,
                });
            }

            for (int i = 0; i < field.Length; i++)
            {
                RivalCar car = field[i];
                car.Vehicle.HeldOnLine = !racing;
                car.Drive(dt, car.transform.position, road, racing, session.Of(i).Finished);
                session.Move(i, car.At, car.Across, car.Speed, dt);
                past[i] ??= new Queue<string>();
                if (trace && racing && Time.frameCount >= 0 && Mathf.FloorToInt(session.Now / 0.4f) != Mathf.FloorToInt((session.Now - dt) / 0.4f))
                {
                    past[i].Enqueue($"      {session.Now:0.0}s at {car.At:0} across {car.Across:0.0}/{session.Route.HalfAt(car.At):0.0} line "
                                    + $"{session.Route.LineAt(car.At):0.0} aside {car.Driver.Aside:0.0} v {car.Speed * 3.6f:0} bend "
                                    + $"{session.Route.BendAt(car.At) * 1000f:0} steer {car.Driver.Steer:0.00} gas {car.Driver.Throttle:0.00} "
                                    + $"brake {car.Driver.Brake:0.00} slip {car.Vehicle.SlipAngle:0} wheels {car.Vehicle.GroundedWheelCount}");
                    while (past[i].Count > 22)
                    {
                        past[i].Dequeue();
                    }
                }

                if (car.LastRescue != null && car.Rescues != told[i])
                {
                    if (trace)
                    {
                        Debug.Log("[Past]\n" + string.Join("\n", past[i]));
                    }

                    told[i] = car.Rescues;
                    Debug.Log($"[Rescue] {session.Route.Id} car {i} {session.Now:0.0}s {car.LastRescue}");
                }

                best[i] = Mathf.Max(best[i], car.Speed);
                if (racing && trace && session.Of(0).Out && i == 0 && session.Now - lastTrace > 1f)
                {
                    lastTrace = session.Now;
                    Debug.Log($"[Trace] {session.Now:0.0}s at {car.At:0} across {car.Across:0.0}/{session.Route.HalfAt(car.At):0.0} "
                              + $"line {session.Route.LineAt(car.At):0.0} aside {car.Driver.Aside:0.0} v {car.Speed * 3.6f:0} "
                              + $"steer {car.Driver.Steer:0.00} gas {car.Driver.Throttle:0.00} brake {car.Driver.Brake:0.00} "
                              + $"slip {car.Vehicle.SlipAngle:0}");
                }
                else if (!racing)
                {
                    lastTrace = 0f;
                }
            }

            session.Judge(false);
        }

        private static void Finish(int code)
        {
            Time.captureDeltaTime = 0f;
            WorldStreamingDriver.Hold = false;
            Debug.Log("[Horizon] Rival bench done.");
            EditorApplication.ExitPlaymode();
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(code);
            }
        }
    }
}

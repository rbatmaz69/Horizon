using System;
using System.Collections.Generic;
using Horizon.Atmosphere;
using Horizon.Career;
using Horizon.Core;
using Horizon.Net;
using Horizon.Racing;
using Horizon.Vehicle;
using UnityEngine;

namespace Horizon.Game
{
    /// <summary>Everything the result page has to say about a race that is over.</summary>
    public sealed class RaceReport
    {
        public EventSpec Event;
        public RaceResult Result;
        public List<PayLine> Pay = new List<PayLine>();
        public readonly List<(string Name, string Time, bool Player)> Board = new List<(string, string, bool)>();
        public int ReputationBefore;
        public int LevelBefore;
        public int StarsBefore;
        public int StarsNow;
        public bool NewBest;

        /// <summary>A boss has been met once and is met again.</summary>
        public bool AnotherLeg;
        public string LegWords;
    }

    /// <summary>
    /// Runs an event from the grid to the result: puts the cars down, holds the lights, drives the rivals,
    /// watches the rules and books what was won. The rules themselves are <see cref="RaceSession"/>'s.
    /// </summary>
    [DefaultExecutionOrder(-20)]
    public sealed partial class RaceDirector : MonoBehaviour
    {
        private const float LightsSeconds = 3.4f;
        private const float RollOutSeconds = 2.4f;
        private const float HardKnock = 3.2f;
        private const float CarLength = 4.6f;

        [SerializeField] private PauseMenu menu;
        [SerializeField] private MenuPanels panels;
        [SerializeField] private StartScreen start;
        [SerializeField] private ScreenFade fade;

        public static RaceDirector Current { get; private set; }

        /// <summary>From the grid to the result page.</summary>
        public static bool IsRacing => Current != null && Current.Session != null;

        public EventSpec Event { get; private set; }
        public RaceSession Session { get; private set; }
        public RaceRoute Route { get; private set; }
        public RaceReport Report { get; private set; }
        public bool Racing => Session != null;

        /// <summary>A menu is open over the race, whether or not the race waits for it.</summary>
        public bool UnderMenu => menu != null && menu.IsPaused;

        /// <summary>The field, player first. Names as they stand on the board.</summary>
        public IReadOnlyList<string> Names => names;
        public int RivalsDriving { get; private set; }

        public int CloseShifts { get; private set; }
        public float TopKmh { get; private set; }
        public float HardestKnock { get; private set; }
        public bool OffCourse => Session != null && Session.Phase == RacePhase.Running && Session.Of(0).Astray;
        public bool WrongWay => Session != null && Session.Phase == RacePhase.Running && Session.Of(0).WrongWay;
        public float[] Medals { get; private set; } = new float[3];

        public event Action Began;
        public event Action Left;
        public event Action<int> PlayerPassedTo;

        private readonly List<string> names = new List<string>();
        private readonly RoadPicture road = new RoadPicture();
        private readonly List<VehicleConfig> borrowed = new List<VehicleConfig>();
        private RaceWorld world;
        private VehicleController vehicle;
        private Rigidbody body;
        private NitroSystem nitro;
        private TrafficDirector traffic;
        private TimeOfDayController clock;
        private DrivingSkills skills;
        private ChaseCamera rig;
        private RivalDriver autopilot;
        private SpeedProfile ownProfile;
        private VehicleConfig freeConfig;
        private float hoursBefore;
        private float after;
        private int leg;
        private float legLead;
        private int lastPlace;
        private float stuckFor;

        public bool CanReset => Session != null && Session.Phase == RacePhase.Running;
        public bool SuggestReset => stuckFor > 2f || OffCourse || WrongWay;

        public void SetParts(PauseMenu newMenu, MenuPanels newPanels, StartScreen newStart, ScreenFade newFade)
        {
            menu = newMenu;
            panels = newPanels;
            start = newStart;
            fade = newFade;
        }

        private void Awake()
        {
            Current = this;
        }

        private void OnDestroy()
        {
            if (Current == this)
            {
                Current = null;
            }

            GiveBack();
        }

        // --- Getting there ---------------------------------------------------------------------------------

        private bool Find()
        {
            world = world != null ? world : FindFirstObjectByType<RaceWorld>();
            vehicle = PlayerVehicle.Current;
            if (world == null || vehicle == null)
            {
                return false;
            }

            body = vehicle.GetComponent<Rigidbody>();
            nitro = vehicle.GetComponent<NitroSystem>();
            traffic = traffic != null ? traffic : FindFirstObjectByType<TrafficDirector>();
            clock = clock != null ? clock : FindFirstObjectByType<TimeOfDayController>();
            skills = skills != null ? skills : FindFirstObjectByType<DrivingSkills>();
            rig = rig != null ? rig : FindFirstObjectByType<ChaseCamera>();
            return true;
        }

        public RaceRoute RouteOf(string id)
        {
            world = world != null ? world : FindFirstObjectByType<RaceWorld>();
            return world != null && world.Routes != null ? world.Routes.Find(id) : null;
        }

        public bool CanStart(EventSpec spec) => spec != null && RouteOf(spec.Route) != null;

        /// <summary>Starts an event from its first leg, wherever the player is.</summary>
        public bool Begin(EventSpec spec)
        {
            if (!Find() || !CanStart(spec) || (NetSession.Current != null && NetSession.Current.InRoom))
            {
                return false;
            }

            Event = spec;
            leg = 0;
            legLead = 0f;
            Report = null;
            StartLeg();
            return true;
        }

        public void Restart()
        {
            if (Event != null && !Shared)
            {
                Begin(Event);
            }
        }

        /// <summary>The second meeting with a boss.</summary>
        public void NextLeg()
        {
            if (Event != null)
            {
                leg = 1;
                StartLeg();
            }
        }

        /// <summary>A boss's first run is a race on whatever course it is held on; the second is what he is known for.</summary>
        private RaceMode ModeOfLeg => !Event.IsBoss ? Event.Mode
            : leg == 1 ? Event.SecondLeg
            : Route.Loop ? RaceMode.Circuit : RaceMode.Sprint;

        public static int LapsOn(EventSpec spec, RaceRoute route) =>
            !route.Loop ? 1 : !spec.IsBoss ? spec.Laps : Mathf.Clamp(Mathf.RoundToInt(5200f / route.LapLength), 1, 3);

        private void StartLeg()
        {
            GiveBack();
            FreeRoam.Current?.Release();
            Route = RouteOf(leg == 1 && !string.IsNullOrEmpty(Event.SecondRoute) ? Event.SecondRoute : Event.Route);
            RaceMode mode = ModeOfLeg;
            int rivals = Shared ? room.Race.Count - 1 : EventSpec.FieldIn(mode) ? Mathf.Min(Event.IsBoss ? 1 : Event.Rivals, FieldLimit()) : 0;
            Session = new RaceSession(Route, mode, LapsOn(Event, Route), rivals + 1);
            Session.Ended += OnEnded;
            Session.Green += OnGreen;
            RivalsDriving = Shared ? 0 : rivals;

            fade?.Cut();
            start?.EnterRace();
            hoursBefore = clock != null ? clock.TimeOfDayHours : PlayerChoices.Hours;
            PlayerChoices.WeatherForNow = (WeatherPreset)Event.Weather;
            if (clock != null)
            {
                clock.TimeOfDayHours = Event.Hours;
                clock.Running = false;
                clock.Overcast = PlayerChoices.OvercastFor(PlayerChoices.WeatherNow);
                clock.Apply();
            }

            if (traffic != null)
            {
                traffic.Share = Event.Traffic == RaceTraffic.None ? 0f : Event.Traffic == RaceTraffic.Light ? 0.45f : 1f;
            }

            float wet = Event.Weather == (int)WeatherPreset.Rain ? 0.82f : 1f;
            PlacePlayer(Shared ? room.Race.SlotOf(room.LocalPeerId) : rivals, wet);
            if (Shared)
            {
                PlaceOthers();
            }
            else
            {
                PlaceRivals(rivals, wet, mode);
            }

            SetMedals(mode, wet);

            CloseShifts = 0;
            TopKmh = 0f;
            HardestKnock = 0f;
            after = 0f;
            stuckFor = 0f;
            lastPlace = rivals + 1;
            autopilot = null;
            if (skills != null)
            {
                skills.RaceOwnsReset = true;
                skills.ManualForNow = mode == RaceMode.Drag ? true : (bool?)null;
                skills.NearMissed += OnNearMiss;
                skills.Shifted += OnShifted;
            }

            vehicle.Impacted += OnImpact;
            Session.StartLights(Shared ? Mathf.Max(0.02f, -SinceGreen()) : LightsSeconds);
            menu?.Resume();
            rig?.SnapToTarget();
            MapRoute.ShowCourse(Route);
            world.Dressing?.Dress(Route, PlayerChoices.Quality == QualityPreset.Low ? 0.2f : 0.35f + 0.13f * (int)Event.Class);
            Began?.Invoke();
        }

        /// <summary>The same field for an event on every device and in every version of the runtime.</summary>
        private static int SeedOf(string id)
        {
            int seed = 17;
            foreach (char c in id)
            {
                seed = unchecked(seed * 31 + c);
            }

            return seed & 0x3fffffff;
        }

        private static int FieldLimit() => PlayerChoices.Quality == QualityPreset.Low ? 3 : 5;

        private void PlacePlayer(int slot, float wet)
        {
            freeConfig = vehicle.Config;
            VehicleConfig used = freeConfig;
            int ceiling = CarClasses.CeilingOf(Event.Class);
            if (PerformanceIndex.Of(used).Value > ceiling)
            {
                used = Instantiate(used);
                used.hideFlags = HideFlags.DontSave;
                CarTuning.BringTo(used, ceiling);
                borrowed.Add(used);
                vehicle.SetConfig(used);
            }

            ownProfile = new SpeedProfile(Route, used, 0.88f, wet);
            Route.GridSlot(slot, out float at, out float across, Shared ? SharedRow : 5.5f);
            Put(at, across, 0f);
            Session.PlaceOnGrid(0, at, across);
            vehicle.HeldOnLine = Session.Mode != RaceMode.Drag;
            nitro?.Restart(1f);
            if (vehicle.TryGetComponent(out FuelTank tank))
            {
                tank.FillFully();
                tank.Spared = true;
            }

            names.Clear();
            names.Add(PlayerChoices.DisplayName());
        }

        private void Put(float at, float across, float speed)
        {
            Vector3 spot = Route.PointAt(at, across)
                           + Vector3.up * (VehicleController.RideHeightOf(vehicle.Config) + 0.06f);
            vehicle.PlaceRolling(spot, Quaternion.LookRotation(Route.ForwardAt(at), Vector3.up), speed);
        }

        private void PlaceRivals(int count, float wet, RaceMode mode)
        {
            var dice = new System.Random(SeedOf(Event.Id) + leg * 7919);
            VehicleBodySet garage = world.Rival(0).Bodies;
            var taken = new HashSet<int> { PlayerChoices.Car };
            int ceiling = CarClasses.CeilingOf(Event.Class);
            int floor = CarClasses.FloorOf(Event.Class);
            RaceDifficulty difficulty = PlayerChoices.Difficulty;
            int own = Mathf.Min(ceiling, PerformanceIndex.Of(vehicle.Config).Value);

            for (int i = 0; i < count; i++)
            {
                bool named = i == 0 && Event.Rival >= 0;
                RivalSpec who = RivalCatalog.All[named ? Event.Rival : dice.Next(RivalCatalog.All.Length)];
                int car = named && who.Car < garage.BodyCount ? who.Car : PickCar(garage, floor, ceiling, taken, dice);
                taken.Add(car);

                // A field is built round the class and leans towards the player's own car, so a stock car is not
                // hopeless at the bottom of a class and a finished one is not alone at the top.
                int wanted = Mathf.RoundToInt(Mathf.Lerp(own, ceiling, named ? 0.65f : 0.35f)) - i * 6;
                wanted = Mathf.Clamp(wanted, Mathf.Max(120, floor - 40), ceiling);
                VehicleConfig config = Instantiate(garage.ConfigOf(car));
                config.hideFlags = HideFlags.DontSave;
                CarTuning.BringTo(config, wanted);
                borrowed.Add(config);

                var style = new RivalStyle
                {
                    Pace = RaceSession.ShareOf(Event.Pace - 0.02f * i, difficulty),
                    Nerve = who.Nerve,
                    Slips = who.Mistakes * (difficulty == RaceDifficulty.Hard ? 0.6f : 1.4f),
                    Reaction = 0.12f + 0.3f * (float)dice.NextDouble(),
                    Bottle = who.Haste,
                };
                Route.GridSlot(i, out float at, out float across);
                RivalCar rival = world.Rival(i);
                names.Add(named ? who.Name : FieldNames[(i * 5 + dice.Next(5)) % FieldNames.Length]);
                int paint = named ? who.Paint : dice.Next(PaintCount(garage));
                rival.Enter(Route, car, Mathf.Clamp(paint, 0, garage.PaintCount - 1), 0, config, style, i + 1, at, across, wet,
                    RivalLook.Of(named ? 1000 + Event.Rival : dice.Next(), RivalLookAmount(named),
                        (named ? who.Name : names[^1]).ToUpperInvariant()));
                if (mode == RaceMode.Drag)
                {
                    rival.Driver.Lane = across;
                }

                Session.PlaceOnGrid(i + 1, at, across);
            }
        }

        private static readonly string[] FieldNames =
        {
            "Aylin", "Bruno", "Clara", "Dario", "Emre", "Fenja", "Gustav", "Hanna", "Ilja", "Jonas", "Kaan", "Livia",
            "Malik", "Nora", "Otto", "Pina", "Rasmus", "Sude", "Theo", "Umut", "Vera", "Wim", "Yara", "Zeno", "Arda",
        };

        /// <summary>How far a field has gone with its cars: the class says how far up the ladder this is.</summary>
        private float RivalLookAmount(bool named) => Mathf.Clamp01(0.18f + 0.19f * (int)Event.Class + (named ? 0.25f : 0f));

        private static int PaintCount(VehicleBodySet garage) => Mathf.Min(garage.PaintCount, 20);

        private static int PickCar(VehicleBodySet garage, int floor, int ceiling, HashSet<int> taken, System.Random dice)
        {
            var fits = new List<int>();
            int nearest = 0;
            int off = int.MaxValue;
            for (int i = 0; i < garage.BodyCount; i++)
            {
                int index = PerformanceIndex.Of(garage.ConfigOf(i)).Value;
                if (index <= ceiling && index >= floor - 130 && index > 330 && !taken.Contains(i))
                {
                    fits.Add(i);
                }

                int distance = Mathf.Abs(index - ceiling);
                if (distance < off && !taken.Contains(i))
                {
                    off = distance;
                    nearest = i;
                }
            }

            return fits.Count > 0 ? fits[dice.Next(fits.Count)] : nearest;
        }

        /// <summary>Gold, silver and bronze. Worked out from what a car of the class can do on this course.</summary>
        private void SetMedals(RaceMode mode, float wet)
        {
            Medals = MedalsFor(Event, Route, mode, wet, world.Rival(0).Bodies.ConfigOf(0));
        }

        private readonly Dictionary<string, float[]> medalsKnown = new Dictionary<string, float[]>();

        /// <summary>For the pages, before the race: what gold, silver and bronze ask for.</summary>
        public float[] MedalsOf(EventSpec spec)
        {
            if (spec.HasField || spec.IsBoss)
            {
                return null;
            }

            if (!medalsKnown.TryGetValue(spec.Id, out float[] medals))
            {
                RaceRoute route = RouteOf(spec.Route);
                if (route == null)
                {
                    return null;
                }

                float wet = spec.Weather == (int)WeatherPreset.Rain ? 0.82f : 1f;
                medals = MedalsFor(spec, route, spec.Mode, wet, world.Rival(0).Bodies.ConfigOf(0));
                medalsKnown[spec.Id] = medals;
            }

            return medals;
        }

        /// <summary>From a page of the career straight into a free drive.</summary>
        public void LeaveMenu()
        {
            if (start != null && !start.Finished)
            {
                start.Drive();
            }
            else
            {
                menu?.Resume();
            }
        }

        public static float[] MedalsFor(EventSpec spec, RaceRoute route, RaceMode mode, float wet, VehicleConfig measure)
        {
            if (spec.Gold > 0f)
            {
                return new[] { spec.Gold, spec.Silver, spec.Bronze };
            }

            if (mode == RaceMode.Drift)
            {
                float metres = route.LapLength * LapsOn(spec, route);
                return new[] { Rounded(metres * 7f, 500f), Rounded(metres * 4.2f, 500f), Rounded(metres * 2f, 500f) };
            }

            if (mode != RaceMode.TimeTrial && mode != RaceMode.Highway)
            {
                return new float[3];
            }

            VehicleConfig car = Instantiate(measure);
            CarTuning.BringTo(car, CarClasses.CeilingOf(spec.Class) - 25);
            float ideal = new SpeedProfile(route, car, 0.915f, wet).Seconds * LapsOn(spec, route);
            DestroyImmediate(car);
            float ease = mode == RaceMode.Highway ? 1.06f : 1f;
            return new[] { ideal * 1.10f * ease, ideal * 1.20f * ease, ideal * 1.36f * ease };
        }

        private static float Rounded(float value, float to) => Mathf.Round(value / to) * to;

        // --- While it runs ---------------------------------------------------------------------------------

        private void FixedUpdate()
        {
            if (Session == null || vehicle == null)
            {
                return;
            }

            float dt = Time.fixedDeltaTime;
            if (Shared)
            {
                Session.TickTo(SinceGreen());
            }
            else
            {
                Session.Tick(dt);
            }

            bool racing = Session.Phase == RacePhase.Running || Session.Phase == RacePhase.Over;
            Vector3 eye = vehicle.transform.position;
            See(eye);
            world.Dressing?.Look(eye);

            Session.Follow(0, eye, vehicle.ForwardSpeed, dt);
            RaceTracker own = Session.Of(0);
            float tow = 0f;
            for (int i = 0; i < RivalsDriving; i++)
            {
                RivalCar rival = world.Rival(i);
                RaceTracker t = Session.Of(i + 1);
                rival.Vehicle.HeldOnLine = Session.Phase == RacePhase.Lights;
                rival.Push = Session.PushFor(i + 1, PlayerChoices.Difficulty);
                rival.Drive(dt, eye, road, racing && Session.Now >= 0f, t.Finished || t.Out);
                Session.Move(i + 1, rival.At, rival.Across, rival.Speed, dt);
                tow = Mathf.Max(tow, Slipstream.Behind(
                    eye, vehicle.transform.forward, vehicle.ForwardSpeed, rival.transform.position,
                    rival.transform.forward, CarLength));
                rival.Vehicle.Slipstream = Mathf.MoveTowards(rival.Vehicle.Slipstream, Slipstream.Behind(
                    rival.transform.position, rival.transform.forward, rival.Speed, eye, vehicle.transform.forward,
                    CarLength), dt * 2f);
            }

            if (Shared)
            {
                FollowOthers(dt, eye);
            }
            else if (skills != null)
            {
                skills.RivalTow = tow;
            }

            if (Session.Phase == RacePhase.Running)
            {
                TopKmh = Mathf.Max(TopKmh, vehicle.SpeedKmh);
                Session.Drift.Step(dt, vehicle.SlipAngle, vehicle.ForwardSpeed, vehicle.GroundedWheelCount,
                    Mathf.Abs(own.Across) < Route.HalfAt(own.At) + 2.5f);
                bool standing = Mathf.Abs(vehicle.ForwardSpeed) < 1.5f && Session.Now > 4f;
                stuckFor = standing ? stuckFor + dt : 0f;
                Session.Judge(true);
                int place = Session.PlaceOf(0);
                if (place != lastPlace)
                {
                    lastPlace = place;
                    PlayerPassedTo?.Invoke(place);
                }
            }
            else if (Session.Phase == RacePhase.Over)
            {
                after += dt;
                Coast(dt, own);
                if (after > RollOutSeconds)
                {
                    ShowResult();
                }
            }
        }

        /// <summary>What the rivals have to go round: the player, one another, and the traffic near any of them.</summary>
        private void See(Vector3 eye)
        {
            road.Clear();
            road.Add(new RoadObstacle
            {
                Position = eye, Velocity = body.linearVelocity, HalfLength = CarLength * 0.5f, HalfWidth = 1.05f, Racer = 0,
            });
            for (int i = 0; i < RivalsDriving; i++)
            {
                RivalCar rival = world.Rival(i);
                road.Add(new RoadObstacle
                {
                    Position = rival.transform.position, Velocity = rival.transform.forward * rival.Speed,
                    HalfLength = 2.35f, HalfWidth = 1.05f, Racer = i + 1,
                });
            }

            if (Event.Traffic != RaceTraffic.None && traffic != null)
            {
                traffic.Describe(road, eye, 420f);
            }
        }

        /// <summary>After the flag the car drives itself and slows down. Nobody wants to brake while reading a result.</summary>
        private void Coast(float dt, RaceTracker own)
        {
            if (autopilot == null)
            {
                autopilot = new RivalDriver(new RivalStyle { Pace = 0.8f, Nerve = 0.3f }, 0);
                vehicle.SetInput(autopilot);
                if (nitro != null)
                {
                    nitro.Allowed = false;
                }
            }

            autopilot.Ceiling = Mathf.Max(8f, vehicle.ForwardSpeed - 7f);
            float at = Route.Project(vehicle.transform.position, own.At, 60f, out float across);
            autopilot.Think(dt, Route, ownProfile, vehicle, body, nitro, at, across, road);
        }

        private void Update()
        {
            LookAtRoom();
            if (CanReset && Horizon.Input.RaceKeys.ResetPressed && Time.timeScale > 0f)
            {
                ResetCar();
            }
        }

        /// <summary>Back onto the course where it was left, rolling.</summary>
        public void ResetCar()
        {
            if (!CanReset)
            {
                return;
            }

            fade?.Cut();
            float at = Session.Of(0).At;
            Put(at, Mathf.Clamp(Route.LineAt(at), -3f, 3f), 11f);
            Session.Drift.Knock();
            stuckFor = 0f;
            rig?.SnapToTarget();
        }

        public void ResetFromMenu()
        {
            menu?.Resume();
            ResetCar();
        }

        private void OnGreen()
        {
            vehicle.HeldOnLine = false;
        }

        private void OnNearMiss(float closeness, bool oncoming) => Session?.ClosePass();

        private void OnShifted(ShiftTiming timing)
        {
            if (Session != null && Session.Phase == RacePhase.Running && timing == ShiftTiming.Perfect)
            {
                CloseShifts++;
            }
        }

        private void OnImpact(float severity, Vector3 where)
        {
            if (Session == null || Session.Phase != RacePhase.Running)
            {
                return;
            }

            HardestKnock = Mathf.Max(HardestKnock, severity);
            if (severity > 1.6f)
            {
                Session.Drift.Knock();
            }
        }

        // --- When it is over -------------------------------------------------------------------------------

        private void OnEnded()
        {
            after = 0f;
        }

        private void ShowResult()
        {
            if (Shared)
            {
                GiveBack();
                Session = null;
                Shared = false;
                ShowRoom();
                return;
            }

            RaceReport report = Tell();
            Report = report;
            RaceSession over = Session;
            GiveBack();
            Session = null;
            over.Ended -= OnEnded;
            menu?.SetPaused(true);
            panels?.SetHome(MenuPage.Paused);
            panels?.Show(MenuPage.Result);
            Left?.Invoke();
        }

        private RaceReport Tell()
        {
            RaceTracker own = Session.Of(0);
            CareerState career = CareerBook.State;
            var report = new RaceReport
            {
                Event = Event, ReputationBefore = career.Reputation, LevelBefore = career.Level,
                StarsBefore = career.Stars.TryGetValue(Event.Id, out int had) ? had : 0,
            };

            bool points = Session.Mode == RaceMode.Drift;
            // Whoever is knocked out has no time: it would be the best there ever was.
            float seconds = own.Out ? 0f : Session.Mode == RaceMode.Highway ? Session.Clock : own.Time;
            var result = new RaceResult
            {
                Finished = own.Finished && !Session.FalseStart || own.Out,
                Place = Session.FalseStart ? Session.Racers : Session.PlaceOf(0),
                Field = Session.Racers,
                Seconds = seconds,
                Points = Session.Drift.Banked,
            };

            if (!EventSpec.FieldIn(Session.Mode))
            {
                float value = points ? result.Points : result.Seconds;
                result.Medal = 3;
                for (int i = 2; i >= 0; i--)
                {
                    if (points ? value >= Medals[i] : value <= Medals[i])
                    {
                        result.Medal = i;
                    }
                }
            }

            for (int place = 1; place <= Session.Racers; place++)
            {
                int racer = Session.RacerAt(place);
                RaceTracker t = Session.Of(racer);
                report.Board.Add((names[racer],
                    points ? result.Points.ToString("0") : t.Out ? UiText.Of("out") : LapTimer.Format(racer == 0 ? seconds : t.Time),
                    racer == 0));
            }

            if (Event.IsBoss)
            {
                float lead = Lead();
                if (leg == 0)
                {
                    legLead = lead;
                    report.AnotherLeg = true;
                    report.Result = result;
                    report.LegWords = string.Format(
                        UiText.Of(lead >= 0f ? "First run: {0} s in front" : "First run: {0} s behind"),
                        Mathf.Abs(lead).ToString("0.0"));
                    return report;
                }

                float both = legLead + lead;
                result.Place = both > 0f ? 1 : 2;
                report.LegWords = string.Format(
                    UiText.Of(both > 0f ? "Both runs: {0} s in front" : "Both runs: {0} s behind"),
                    Mathf.Abs(both).ToString("0.0"));
            }

            result.BonusMet = Bonus(result);
            report.Result = result;
            report.NewBest = !own.Out && (!career.Best.ContainsKey(Event.Id)
                             || (points ? result.Points > career.Best[Event.Id] : seconds < career.Best[Event.Id]));
            report.Pay = CareerRules.Book(career, Event, result);
            report.StarsNow = career.Stars[Event.Id];
            CareerBook.Commit();
            return report;
        }

        /// <summary>Seconds in front of the other car in a duel; below nought behind it.</summary>
        private float Lead()
        {
            RaceTracker own = Session.Of(0);
            RaceTracker other = Session.Racers > 1 ? Session.Of(1) : own;
            if (Session.FalseStart)
            {
                return -5f;
            }

            // Nobody drifts against the clock: a boss's drifting is worth what silver is worth.
            if (Session.Mode == RaceMode.Drift)
            {
                return Mathf.Clamp((Session.Drift.Banked / Mathf.Max(1f, Medals[1]) - 1f) * 12f, -15f, 15f);
            }

            if (Session.Mode == RaceMode.Touge && Mathf.Abs(own.Total - other.Total) > RaceSession.DuelLead * 0.98f)
            {
                return own.Total > other.Total ? 8f : -8f;
            }

            return Mathf.Clamp(other.Time - own.Time, -15f, 15f);
        }

        private bool Bonus(RaceResult result)
        {
            float value = Event.BonusValue;
            switch (Event.Bonus)
            {
                case BonusKind.Clean:
                    return HardestKnock < HardKnock;
                case BonusKind.WinBy:
                    return Session.Racers > 1 && result.Place == 1
                           && NextBehind() - Session.Of(0).Time >= value * 0.1f;
                case BonusKind.Nitro:
                    return nitro != null && nitro.Spent >= value;
                case BonusKind.NoNitro:
                    return nitro == null || nitro.Spent < 0.1f;
                case BonusKind.TopSpeed:
                    return TopKmh >= value;
                case BonusKind.DriftPoints:
                    return Session.Drift.Banked >= value;
                case BonusKind.NearMisses:
                    return Session.ClosePasses >= value;
                case BonusKind.PerfectShifts:
                    return CloseShifts >= value;
                case BonusKind.GoldTime:
                    return result.Medal == 0;
                default:
                    return false;
            }
        }

        private float NextBehind() => Session.Of(Session.RacerAt(2)).Time;

        /// <summary>Out of the race and back to a free drive from where the car stands.</summary>
        public void Abandon()
        {
            if (Session == null)
            {
                return;
            }

            if (Shared && room != null)
            {
                RaceTracker own = Session.Of(0);
                room.Race.Tell(room.LocalPeerId, RacerState.Gone, own.Total, 0f, 0u, NetSession.Clock);
            }

            GiveBack();
            Session = null;
            Shared = false;
            Left?.Invoke();
            menu?.Resume();
        }

        /// <summary>Everything the race had borrowed: the hour, the sky, the traffic, the pedals, the car as it was.</summary>
        private void GiveBack()
        {
            if (Session == null)
            {
                return;
            }

            MapRoute.Clear();
            if (world != null && world.Dressing != null)
            {
                world.Dressing.Clear();
            }

            Session.Ended -= OnEnded;
            Session.Green -= OnGreen;
            for (int i = 0; world != null && i < world.RivalCount; i++)
            {
                if (world.Rival(i) != null && world.Rival(i).gameObject.activeSelf)
                {
                    world.Rival(i).Leave();
                }
            }

            if (vehicle != null)
            {
                vehicle.HeldOnLine = false;
                vehicle.Impacted -= OnImpact;
                if (autopilot != null)
                {
                    vehicle.SetInput(null);
                    autopilot = null;
                }

                if (vehicle.TryGetComponent(out FuelTank tank))
                {
                    tank.Spared = false;
                }

                if (freeConfig != null)
                {
                    vehicle.SetConfig(freeConfig);
                }
            }

            if (nitro != null)
            {
                nitro.Allowed = true;
            }

            if (skills != null)
            {
                skills.RaceOwnsReset = false;
                skills.ManualForNow = null;
                skills.RivalTow = 0f;
                skills.NearMissed -= OnNearMiss;
                skills.Shifted -= OnShifted;
            }

            if (traffic != null)
            {
                traffic.Share = 1f;
            }

            PlayerChoices.WeatherForNow = null;
            if (clock != null)
            {
                clock.Running = true;
                clock.TimeOfDayHours = hoursBefore;
                clock.Overcast = PlayerChoices.OvercastFor(PlayerChoices.WeatherNow);
                clock.Apply();
            }

            foreach (VehicleConfig config in borrowed)
            {
                Destroy(config);
            }

            borrowed.Clear();
        }
    }
}

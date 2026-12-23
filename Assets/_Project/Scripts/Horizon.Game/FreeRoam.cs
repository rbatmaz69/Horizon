using System.Collections.Generic;
using Horizon.Career;
using Horizon.Core;
using Horizon.Input;
using Horizon.Racing;
using Horizon.Vehicle;
using UnityEngine;

namespace Horizon.Game
{
    /// <summary>
    /// What the rivals do while nobody is racing: four stand at the meeting point nearest to the player, and one
    /// is out for a drive somewhere ahead. Flash your lamps behind that one and it is a duel: whoever is four
    /// hundred metres in front has won, and so has whoever is in front when the road ends.
    ///
    /// <para>They are the same five cars a race uses, so a race takes them away first.</para>
    /// </summary>
    [DefaultExecutionOrder(-15)]
    public sealed class FreeRoam : MonoBehaviour
    {
        public const float WinningLead = 400f;

        private const float CallWithin = 55f;
        private const float MeetingSeenFrom = 420f;
        private const float MeetingReach = 26f;
        private const float LeastRoad = 1500f;
        private const float Ahead = 270f;
        private const float LostBeyond = 520f;
        private const float OffTheRoad = 90f;

        [SerializeField] private PauseMenu menu;
        [SerializeField] private MenuPanels panels;
        [SerializeField] private EventsScreen events;

        public static FreeRoam Current { get; private set; }

        /// <summary>Whoever is being raced off the leash, or null.</summary>
        public RivalSpec Duel => dueling ? RivalCatalog.All[who] : null;

        /// <summary>Metres in front of them; below nought behind.</summary>
        public float Lead { get; private set; }

        /// <summary>Whoever could be flashed at just now, or null.</summary>
        public RivalSpec InReach { get; private set; }

        /// <summary>The meeting point the car is standing at, or -1.</summary>
        public int AtMeeting { get; private set; } = -1;

        /// <summary>The meeting near enough for its music, or -1.</summary>
        public int MeetingInEarshot { get; private set; } = -1;

        /// <summary>For the checks: whether anybody is out there, and where.</summary>
        public RivalCar Roaming => roaming ? world.Rival(Roamer) : null;
        public int Parked { get; private set; } = -1;

        private const int Roamer = 4;

        private readonly RoadPicture road = new RoadPicture();
        private readonly List<VehicleConfig> borrowed = new List<VehicleConfig>();
        private RaceWorld world;
        private OpenWorld open;
        private VehicleController vehicle;
        private VehicleLights lamps;
        private Rigidbody body;
        private TrafficDirector traffic;
        private NetSession session;
        private bool roaming;
        private bool dueling;
        private bool settled;
        private int who;
        private RaceRoute route;
        private float ownAt;
        private float wait = 25f;
        private int search;
        private float answerAt = -1f;
        private float messageAt;

        public void SetParts(PauseMenu newMenu, MenuPanels newPanels, EventsScreen newEvents)
        {
            menu = newMenu;
            panels = newPanels;
            events = newEvents;
        }

        private void Awake() => Current = this;

        private void OnDestroy()
        {
            FreeConfigs();
            Current = Current == this ? null : Current;
        }

        private bool Find()
        {
            world = world != null ? world : FindFirstObjectByType<RaceWorld>();
            open = open != null ? open : FindFirstObjectByType<OpenWorld>();
            traffic = traffic != null ? traffic : FindFirstObjectByType<TrafficDirector>();
            session = session != null ? session : FindFirstObjectByType<NetSession>();
            if (vehicle == null)
            {
                vehicle = PlayerVehicle.Current;
                if (vehicle != null)
                {
                    body = vehicle.GetComponent<Rigidbody>();
                    lamps = vehicle.GetComponentInChildren<VehicleLights>();
                }
            }

            return world != null && open != null && vehicle != null && world.RivalCount > Roamer;
        }

        /// <summary>Everybody home. A race needs the cars.</summary>
        public void Release()
        {
            if (world != null && !RaceDirector.IsRacing)
            {
                for (int i = 0; i < world.RivalCount; i++)
                {
                    if (world.Rival(i).gameObject.activeSelf)
                    {
                        world.Rival(i).Leave();
                    }
                }
            }

            roaming = dueling = false;
            InReach = null;
            Parked = AtMeeting = MeetingInEarshot = -1;
            wait = 30f;
            FreeConfigs();
        }

        private void FreeConfigs()
        {
            foreach (VehicleConfig config in borrowed)
            {
                Destroy(config);
            }

            borrowed.Clear();
        }

        private void FixedUpdate()
        {
            if (RaceDirector.IsRacing)
            {
                return;
            }

            // In a room everybody's rivals would be somewhere else.
            if (!CareerBook.State.Begun || !Find() || session != null && session.InRoom)
            {
                if (roaming || Parked >= 0)
                {
                    Release();
                }

                return;
            }

            Vector3 here = vehicle.transform.position;
            Meetings(here);
            if (roaming)
            {
                Roam(here, Time.fixedDeltaTime);
            }
            else
            {
                wait -= Time.fixedDeltaTime;
                if (wait < 0f)
                {
                    wait = 0.12f;
                    LookForARoad(here);
                }
            }
        }

        private void Update()
        {
            if (Time.timeScale <= 0f || RaceDirector.IsRacing)
            {
                return;
            }

            if (RaceKeys.FlashPressed)
            {
                Act();
            }

            if (Time.time > messageAt && Notices.Quiet)
            {
                messageAt = Time.time + 5f;
                if (RivalMessages.Next(CareerBook.State, out int from, out string text))
                {
                    messageAt = Time.time + 40f;
                    Notices.Post(RivalCatalog.All[from].Name + ": " + UiText.Of(text));
                    CareerBook.Save();
                }
            }
        }

        /// <summary>The one button of a free drive: flash at whoever is there, or see what is on at the meeting.</summary>
        public void Act()
        {
            if (AtMeeting >= 0)
            {
                OpenMeeting();
                return;
            }

            if (lamps != null)
            {
                lamps.Flash();
            }

            if (InReach != null && !dueling && answerAt < 0f)
            {
                answerAt = Time.time + 0.9f;
            }
        }

        // --- Meeting points --------------------------------------------------------------------------------

        private void Meetings(Vector3 here)
        {
            int nearest = -1;
            float best = MeetingSeenFrom * MeetingSeenFrom;
            for (int i = 0; i < open.MeetingCount; i++)
            {
                float d = (open.Meeting(i).Middle - here).sqrMagnitude;
                if (d < best)
                {
                    best = d;
                    nearest = i;
                }
            }

            // Kept a little longer than it is fetched, or driving along the edge would swap them about.
            if (nearest < 0 && Parked >= 0 && (open.Meeting(Parked).Middle - here).sqrMagnitude < 520f * 520f)
            {
                nearest = Parked;
            }

            if (nearest != Parked)
            {
                Fill(nearest);
            }

            bool standing = nearest >= 0 && best < MeetingReach * MeetingReach && vehicle.SpeedKmh < 5f;
            AtMeeting = standing ? nearest : -1;
            float earshot = MeetingInEarshot >= 0 ? 130f : 90f;
            MeetingInEarshot = nearest >= 0 && best < earshot * earshot ? nearest : -1;
        }

        private void Fill(int meeting)
        {
            Parked = meeting;
            for (int i = 0; i < Roamer; i++)
            {
                RivalCar car = world.Rival(i);
                if (meeting < 0)
                {
                    if (car.gameObject.activeSelf)
                    {
                        car.Leave();
                    }

                    continue;
                }

                ref MeetingPoint point = ref open.Meeting(meeting);
                var dice = new System.Random(meeting * 101 + i * 17 + 5);
                RivalSpec owner = RivalCatalog.All[(meeting * 2 + i * 5) % RivalCatalog.All.Length];
                int bodyIndex = Mathf.Min(owner.Car, car.Bodies.BodyCount - 1);
                car.Park(point.Stands[i], point.Facing[i], bodyIndex, Mathf.Min(owner.Paint, car.Bodies.PaintCount - 1),
                    1 + dice.Next(Mathf.Max(1, car.Bodies.BodyCount - 1)),
                    RivalLook.Of(1000 + System.Array.IndexOf(RivalCatalog.All, owner), 0.45f + 0.1f * point.Chapter,
                        owner.Name.Split(' ')[0].ToUpperInvariant()));
            }
        }

        /// <summary>The events page, open on what is still to be won around here.</summary>
        public void OpenMeeting()
        {
            int chapter = AtMeeting >= 0 ? open.Meeting(AtMeeting).Chapter : 1;
            EventSpec wanted = null;
            CareerState state = CareerBook.State;
            foreach (EventSpec spec in EventCatalog.All)
            {
                if (spec.Chapter == chapter && (wanted == null
                                                || state.Beaten(wanted.Id) && !state.Beaten(spec.Id)))
                {
                    wanted = spec;
                }
            }

            menu?.SetPaused(true);
            panels?.SetHome(MenuPage.Paused);
            events?.OpenOn(wanted);
        }

        // --- Out for a drive -------------------------------------------------------------------------------

        /// <summary>One course a time: is the player on it, going its way, with enough of it left?</summary>
        private void LookForARoad(Vector3 here)
        {
            if (Parked >= 0 && (open.Meeting(Parked).Middle - here).sqrMagnitude < 150f * 150f
                || vehicle.ForwardSpeed < 6f)
            {
                return;
            }

            search++;
            int rival = search % RivalCatalog.All.Length;
            string[] homes = RivalCatalog.All[rival].Homes;
            RaceRoute found = homes.Length > 0
                ? world.Routes.Find(homes[search / RivalCatalog.All.Length % homes.Length]) : null;
            if (found == null || found.Loop)
            {
                return;
            }

            float at = found.ProjectAnywhere(here, out float across);
            if (Mathf.Abs(across) > found.HalfAt(at) + 3f || Mathf.Abs(found.CentreAt(at).y - here.y) > 5f
                || (found.CentreAt(at) - here).sqrMagnitude > 900f
                || Vector3.Dot(found.ForwardAt(at), vehicle.transform.forward) < 0.6f
                || at + Ahead + LeastRoad > found.Length)
            {
                return;
            }

            SetOut(rival, found, at);
        }

        private void SetOut(int rival, RaceRoute on, float at)
        {
            who = rival;
            route = on;
            ownAt = at;
            RivalSpec spec = RivalCatalog.All[rival];
            RivalCar car = world.Rival(Roamer);
            int bodyIndex = Mathf.Min(spec.Car, car.Bodies.BodyCount - 1);
            FreeConfigs();
            VehicleConfig config = Instantiate(car.Bodies.ConfigOf(bodyIndex));
            config.hideFlags = HideFlags.DontSave;

            // Whatever they own, they bring it to about what the player is driving.
            int own = PerformanceIndex.Of(vehicle.Config).Value;
            CarTuning.BringTo(config, Mathf.Clamp(own + 8, 250, 990));
            borrowed.Add(config);
            RaceDifficulty difficulty = PlayerChoices.Difficulty;
            var style = new RivalStyle
            {
                Pace = RaceSession.ShareOf(0.80f + 0.06f * spec.Nerve, difficulty), Nerve = spec.Nerve,
                Slips = spec.Mistakes, Bottle = spec.Haste,
            };
            float start = at + Ahead;
            car.Enter(on, bodyIndex, Mathf.Min(spec.Paint, car.Bodies.PaintCount - 1), 0, config, style, 1, start,
                on.LineAt(start), vehicle.WeatherGrip,
                RivalLook.Of(1000 + rival, 0.7f, spec.Name.Split(' ')[0].ToUpperInvariant()));
            car.Cruise = 17f;
            car.Push = 1f;
            car.Place(start, on.LineAt(start), 15f);
            roaming = true;
            dueling = settled = false;
            answerAt = -1f;
            Lead = -Ahead;
        }

        private void Roam(Vector3 here, float dt)
        {
            RivalCar car = world.Rival(Roamer);
            road.Clear();
            road.Add(new RoadObstacle
            {
                Position = here, Velocity = body.linearVelocity, HalfLength = 2.3f, HalfWidth = 1.05f, Racer = 0,
            });
            traffic?.Describe(road, car.transform.position, 160f);
            car.Drive(dt, here, road, true, false);

            ownAt = route.Project(here, ownAt, 40f, out _);
            Vector3 way = route.CentreAt(ownAt) - here;
            bool off = way.sqrMagnitude > OffTheRoad * OffTheRoad;
            float gap = Vector3.Distance(here, car.transform.position);
            Lead = ownAt - car.At;
            InReach = !dueling && !settled && gap < CallWithin && !off ? RivalCatalog.All[who] : null;

            if (answerAt > 0f && Time.time >= answerAt)
            {
                answerAt = -1f;
                dueling = true;
                car.Cruise = float.MaxValue;
                Notices.Post(string.Format(UiText.Of("{0} accepts. 400 m in front wins."), RivalCatalog.All[who].Name));
            }

            if (dueling)
            {
                bool over = route.Length - Mathf.Max(ownAt, car.At) < 60f;
                if (Lead > WinningLead || over && Lead > 0f)
                {
                    Settle(true);
                }
                else if (Lead < -WinningLead || over || off)
                {
                    Settle(false);
                }
            }
            else if (gap > (settled ? 300f : LostBeyond) || route.Length - car.At < 90f)
            {
                Go(settled ? 60f : 45f);
            }
        }

        private void Settle(bool won)
        {
            string name = RivalCatalog.All[who].Name;
            if (won)
            {
                CarClass with = CarClasses.Of(PerformanceIndex.Of(vehicle.Config).Value);
                PayLine pay = CareerRules.BookOutrun(CareerBook.State, who, with);
                Notices.Post(string.Format(UiText.Of("{0} is out of sight. +{1} reputation  ·  +{2} credits"), name,
                    pay.Reputation, CareerBook.Money(pay.Credits)));
                CareerBook.Commit();
                messageAt = Time.time + 7f;
            }
            else
            {
                Notices.Post(string.Format(UiText.Of("{0} got away"), name));
            }

            // Whoever it was drives on, and is taken off the road once nobody can see it.
            dueling = false;
            settled = true;
            world.Rival(Roamer).Cruise = 15f;
        }

        /// <summary>Gone, once nobody is looking: the next one comes along later.</summary>
        private void Go(float pause)
        {
            world.Rival(Roamer).Leave();
            roaming = false;
            InReach = null;
            wait = pause;
        }

        /// <summary>For the test drive and the pictures: somebody, now, on this course.</summary>
        public bool Send(int rival, string course, float at)
        {
            if (!Find())
            {
                return false;
            }

            RaceRoute on = world.Routes.Find(course);
            if (on == null)
            {
                return false;
            }

            SetOut(rival, on, at);
            return true;
        }
    }
}

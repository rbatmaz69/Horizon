using Horizon.Career;
using Horizon.Net;
using Horizon.Racing;
using Horizon.Vehicle;
using UnityEngine;

namespace Horizon.Game
{
    /// <summary>
    /// A race with everybody in the room. The course, the lights and the rules are those of any other race; what
    /// is different is that the rest of the field drives on other devices, that nobody can stop the clock, and
    /// that nothing is won but the race.
    /// </summary>
    public sealed partial class RaceDirector
    {
        private readonly byte[] sharedPeers = new byte[NetProtocol.MaxPeers];
        private NetSession room;
        private RemoteCarPool others;
        private byte raceBegun;

        /// <summary>The race on now is the room's.</summary>
        public bool Shared { get; private set; }

        /// <summary>A menu may be opened over it, but it does not stop for one.</summary>
        public static bool KeepsRunning => IsRacing && Current.Shared;

        /// <summary>The room's setup as an event, for the pages and for the race itself.</summary>
        public static EventSpec SpecOf(in RaceSetup setup, RaceRoute route)
        {
            (string id, string name) = SharedCourses.All[Mathf.Min(setup.Course, SharedCourses.All.Length - 1)];
            return new EventSpec
            {
                Id = "room", Name = name, Chapter = 3, Route = id,
                Mode = route != null && route.Loop ? RaceMode.Circuit : RaceMode.Sprint,
                Laps = Mathf.Clamp(setup.Laps, (byte)1, (byte)MaxSharedLaps),
                Class = (CarClass)Mathf.Min(setup.Class, (int)CarClass.S),
                Weather = Mathf.Min(setup.Weather, PlayerChoices.WeatherNames.Length - 2),
                Traffic = (RaceTraffic)Mathf.Min(setup.Traffic, (int)RaceTraffic.Normal),
                Hours = setup.Quarter % 96 * 0.25f,
            };
        }

        public const int MaxSharedLaps = 9;

        /// <summary>Once a frame: has the host called a race that this device is not in yet?</summary>
        private void LookAtRoom()
        {
            room = room != null ? room : NetSession.Current;
            if (room == null)
            {
                return;
            }

            RaceRoom race = room.Race;
            if (!room.InRoom)
            {
                raceBegun = 0;
                if (Shared)
                {
                    // The room is gone and the race with it.
                    Abandon();
                }

                return;
            }

            if (Shared && (race.Number != raceBegun || race.SlotOf(room.LocalPeerId) < 0))
            {
                Abandon();
            }

            // Only somebody still waiting for the lights: a newcomer can have been given the number of a driver who left.
            int slot = race.SlotOf(room.LocalPeerId);
            if (race.Stage == RaceStage.Called && race.Number != raceBegun && slot >= 0
                && race.At(slot).State == RacerState.Called && Find())
            {
                RaceRoute route = RouteOf(SpecOf(race.Setup, null).Route);
                raceBegun = race.Number;
                if (route != null)
                {
                    BeginShared(SpecOf(race.Setup, route));
                }
            }
        }

        /// <summary>
        /// The room is being left. Before it gives back the hour and the sky, or the race would then put the
        /// host's back over them.
        /// </summary>
        public void LeaveShared()
        {
            if (Shared)
            {
                Abandon();
            }
        }

        private void BeginShared(EventSpec spec)
        {
            GiveBack();
            Event = spec;
            leg = 0;
            Report = null;
            Shared = true;
            others = others != null ? others : FindFirstObjectByType<RemoteCarPool>();
            room.Race.Tell(room.LocalPeerId, RacerState.Called, 0f, 0f, 0u, NetSession.Clock);
            StartLeg();
        }

        /// <summary>The rest of the field onto the grid: numbers and names, for their cars bring themselves.</summary>
        private void PlaceOthers()
        {
            RaceRoom race = room.Race;
            int racer = 1;
            for (int slot = 0; slot < race.Count; slot++)
            {
                byte peer = race.At(slot).PeerId;
                if (peer == room.LocalPeerId)
                {
                    continue;
                }

                sharedPeers[racer] = peer;
                names.Add(room.PeerAt(peer).InUse ? room.PeerAt(peer).Name : NetSession.DefaultNameFor(peer));
                Route.GridSlot(slot, out float at, out float across, SharedRow);
                Session.PlaceOnGrid(racer++, at, across);
            }
        }

        /// <summary>Eight on a grid made for six. They cannot touch one another.</summary>
        private const float SharedRow = 5f;

        /// <summary>One step of it, in place of the rivals.</summary>
        private void FollowOthers(float dt, Vector3 eye)
        {
            RaceRoom race = room.Race;
            double clock = NetSession.Clock;
            float tow = 0f;
            for (int i = 1; i < Session.Racers; i++)
            {
                int slot = race.SlotOf(sharedPeers[i]);
                if (slot < 0)
                {
                    continue;
                }

                RacerRow row = race.At(slot);
                float since = Mathf.Clamp((float)(clock - row.HeardAt), 0f, 0.6f);
                Session.Hear(i, row.Metres + row.Speed * since, row.State == RacerState.Home ? row.Time * 0.001f : 0f,
                    row.State == RacerState.Gone, dt);
                RemoteCar car = others != null ? others.Find(sharedPeers[i]) : null;
                if (car != null && car.HasPose)
                {
                    tow = Mathf.Max(tow, Slipstream.Behind(eye, vehicle.transform.forward, vehicle.ForwardSpeed,
                        car.DrawnPosition, car.DrawnRotation * Vector3.forward, CarLength));
                }
            }

            if (skills != null)
            {
                skills.RivalTow = tow;
            }

            RaceTracker own = Session.Of(0);
            race.Tell(room.LocalPeerId, own.Finished ? RacerState.Home : RacerState.Driving, own.Total,
                Mathf.Max(0f, vehicle.ForwardSpeed), (uint)Mathf.RoundToInt(own.Time * 1000f), clock);
            if (race.Stage == RaceStage.Over)
            {
                Session.Stop();
            }
        }

        /// <summary>
        /// Seconds since green, by the room's clock. The steps of one frame are told apart, or a lap would be timed
        /// to a frame and not to a step.
        /// </summary>
        private float SinceGreen() =>
            (float)-room.Race.SecondsToGreen(NetSession.Clock) - (Time.time - Time.fixedTime);

        private void ShowRoom()
        {
            menu?.SetPaused(true);
            panels?.SetHome(MenuPage.Paused);
            panels?.Show(MenuPage.Room);
            Left?.Invoke();
        }
    }
}

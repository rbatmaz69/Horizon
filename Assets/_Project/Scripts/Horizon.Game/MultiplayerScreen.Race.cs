using Horizon.Career;
using Horizon.Net;
using Horizon.Racing;
using Horizon.Vehicle;
using UnityEngine;
using UnityEngine.UI;

namespace Horizon.Game
{
    /// <summary>
    /// The race half of the room page: what the host has chosen, the button that starts it, and what the list
    /// says about everybody while it runs and afterwards. A guest sees the same card and cannot turn it.
    /// </summary>
    public sealed partial class MultiplayerScreen
    {
        public const int RaceRows = 6;

        [Header("Room page, the race")]
        [SerializeField] private Text raceTitle;
        [SerializeField] private Text raceDetail;
        [SerializeField] private Text raceNote;
        [SerializeField] private Text[] raceValues = new Text[0];
        [SerializeField] private Button[] raceArrows = new Button[0];
        [SerializeField] private Button raceStart;
        [SerializeField] private Text raceStartLabel;

        private readonly string[] raceShown = new string[RaceRows + 4];
        private static RaceSetup? lastSetup;

        /// <summary>What was driven last, or a lap of the city at night in the class of the host's own car.</summary>
        private static RaceSetup FirstSetup()
        {
            if (lastSetup.HasValue)
            {
                return lastSetup.Value;
            }

            VehicleController car = PlayerVehicle.Current;
            int index = car != null && car.Config != null ? PerformanceIndex.Of(car.Config).Value : 0;
            return new RaceSetup { Laps = 2, Class = (byte)CarClasses.Of(index), Quarter = 88 };
        }

        public void Less(int row) => Turn(row, -1);

        public void More(int row) => Turn(row, 1);

        private void Turn(int row, int by)
        {
            if (session == null || session.Role != NetRole.Host || session.Race.Stage == RaceStage.Called)
            {
                return;
            }

            RaceSetup setup = session.Race.Setup;
            switch (row)
            {
                case 0:
                    setup.Course = Round(setup.Course, by, SharedCourses.All.Length);
                    break;
                case 1:
                    setup.Laps = (byte)(Round((byte)(setup.Laps - 1), by, RaceDirector.MaxSharedLaps) + 1);
                    break;
                case 2:
                    setup.Class = Round(setup.Class, by, (int)CarClass.S + 1);
                    break;
                case 3:
                    setup.Quarter = Round(setup.Quarter, by * 4, 96);
                    break;
                case 4:
                    setup.Weather = Round(setup.Weather, by, PlayerChoices.WeatherNames.Length - 1);
                    break;
                default:
                    setup.Traffic = Round(setup.Traffic, by, (int)RaceTraffic.Normal + 1);
                    break;
            }

            session.Race.Setup = setup;
            lastSetup = setup;
        }

        private static byte Round(byte value, int by, int count) => (byte)((value + by + count) % count);

        /// <summary>The host's button: starts a race, or calls one off that is still on.</summary>
        public void StartRace()
        {
            if (session == null || session.Role != NetRole.Host)
            {
                return;
            }

            if (session.Race.Stage == RaceStage.Called)
            {
                session.Race.End();
                return;
            }

            session.CallRace();
        }

        private void RefreshRace()
        {
            if (raceValues.Length < RaceRows || raceStart == null)
            {
                return;
            }

            RaceRoom race = session.Race;
            bool host = session.Role == NetRole.Host;
            bool on = race.Stage == RaceStage.Called;
            RaceRoute route = RaceDirector.Current != null
                ? RaceDirector.Current.RouteOf(RaceDirector.SpecOf(race.Setup, null).Route) : null;
            EventSpec spec = RaceDirector.SpecOf(race.Setup, route);
            bool known = host || session.Admitted;
            string none = "—";

            Set(raceTitle, ref raceShown[RaceRows], UiText.Of(on ? "The race is on" : race.Stage == RaceStage.Over ? "And another?" : "A race together"));
            Set(raceDetail, ref raceShown[RaceRows + 1], known ? EventWords.Course(spec, route) : none);
            int minutes = race.Setup.Quarter % 96 * 15;
            Value(0, known ? UiText.Of(spec.Name) : none);
            Value(1, !known || (route != null && !route.Loop) ? none : spec.Laps.ToString());
            Value(2, known ? spec.Class.ToString() : none);
            Value(3, known ? $"{minutes / 60:00}:{minutes % 60:00}" : none);
            Value(4, known ? UiText.Of(PlayerChoices.WeatherNames[spec.Weather]) : none);
            Value(5, known ? UiText.Of(EventWords.TrafficOf(spec.Traffic)) : none);

            bool turn = host && !on;
            for (int i = 0; i < raceArrows.Length; i++)
            {
                if (raceArrows[i] != null && raceArrows[i].gameObject.activeSelf != turn)
                {
                    raceArrows[i].gameObject.SetActive(turn);
                }
            }

            bool enough = session.PeerCount > 1;
            raceStart.interactable = host && (on || enough);
            Set(raceStartLabel, ref raceShown[RaceRows + 2], UiText.Of(
                !host ? on ? "The race is on" : "The host starts the race"
                : on ? "End the race" : enough ? "Start the race" : "Waiting for somebody to join"));
            Set(raceNote, ref raceShown[RaceRows + 3], UiText.Of(
                "Faster cars are held to the class. The others are ghosts: you can drive through them."));
        }

        private void Value(int row, string text) => Set(raceValues[row], ref raceShown[row], text);

        private string WaitingCaption(in PeerInfo info)
        {
            string caption = info.Name;
            if (info.Index > 0)
            {
                caption += $"  ·  {CarClasses.Of(info.Index)} {info.Index}";
            }

            return info.PeerId == NetProtocol.HostPeerId ? caption + "  ·  " + UiText.Of("hosting") : caption;
        }

        private string RacedCaption(int place, in RacerRow row)
        {
            PeerInfo info = session.PeerAt(row.PeerId);
            string name = info.InUse ? info.Name : NetSession.DefaultNameFor(row.PeerId);
            string state;
            if (row.State == RacerState.Home)
            {
                state = LapTimer.Format(row.Time * 0.001f);
            }
            else if (row.State == RacerState.Gone)
            {
                state = UiText.Of("left the race");
            }
            else if (session.Race.Stage == RaceStage.Over)
            {
                state = UiText.Of("not home in time");
            }
            else
            {
                RaceRoute route = RaceDirector.Current != null
                    ? RaceDirector.Current.RouteOf(RaceDirector.SpecOf(session.Race.Setup, null).Route) : null;
                float whole = route == null ? 1f : route.LapLength * (route.Loop ? session.Race.Setup.Laps : 1);
                state = Mathf.Clamp(Mathf.FloorToInt(100f * row.Metres / whole), 0, 99) + " %";
            }

            return $"{place + 1}   {name}  ·  {state}";
        }
    }
}

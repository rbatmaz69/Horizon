using Horizon.Career;
using Horizon.Racing;
using UnityEngine;

namespace Horizon.Game
{
    /// <summary>What an event is called and what it asks for, in words. Two pages and the race itself read it.</summary>
    public static class EventWords
    {
        private static readonly string[] Modes =
        {
            "Circuit", "Sprint", "Knockout", "Duel", "Drag race", "Drift", "Time trial", "Motorway run", "Boss",
        };

        private static readonly string[] Aims =
        {
            "First across the line wins.", "From here to there. First one wins.",
            "The last car of every lap is out.", "One against one. Pull clear or arrive first.",
            "Wait for green. Change gear in the green.", "Points for angle, speed and staying in it.",
            "Nobody but you and the clock.", "Every close pass takes time off the clock.",
            "Two runs. The time of both counts.",
        };

        public static string ModeOf(RaceMode mode) => UiText.Of(Modes[(int)mode]);

        public static string AimOf(RaceMode mode) => UiText.Of(Aims[(int)mode]);

        public static readonly Color[] ClassTints =
        {
            new Color(0.45f, 0.66f, 0.45f), new Color(0.36f, 0.62f, 0.82f), new Color(0.90f, 0.72f, 0.28f),
            new Color(0.90f, 0.45f, 0.22f), new Color(0.82f, 0.25f, 0.34f),
        };

        public static string Course(EventSpec spec, RaceRoute route)
        {
            string length = Distance(spec, route);
            return length.Length == 0 ? ModeOf(spec.Mode) : ModeOf(spec.Mode) + "  ·  " + length;
        }

        public static string Distance(EventSpec spec, RaceRoute route)
        {
            if (route == null)
            {
                return string.Empty;
            }

            int laps = RaceDirector.LapsOn(spec, route);
            float metres = route.LapLength * laps;
            string length = metres < 1900f ? Mathf.RoundToInt(metres / 10f) * 10 + " m" : (metres / 1000f).ToString("0.0") + " km";
            return laps > 1 ? string.Format(UiText.Of("{0} laps"), laps) + "  ·  " + length : length;
        }

        public static string TrafficOf(RaceTraffic traffic) =>
            traffic == RaceTraffic.None ? "Road closed" : traffic == RaceTraffic.Light ? "Light traffic" : "Busy traffic";

        public static string Conditions(EventSpec spec)
        {
            int minutes = Mathf.RoundToInt(spec.Hours * 60f) % 1440;
            return $"{minutes / 60:00}:{minutes % 60:00}  ·  " + UiText.Of(PlayerChoices.WeatherNames[spec.Weather])
                   + "  ·  " + UiText.Of(TrafficOf(spec.Traffic));
        }

        /// <summary>What the three stars are for.</summary>
        public static string Goal(EventSpec spec, int star, float[] medals)
        {
            bool field = spec.HasField;
            switch (star)
            {
                case 0:
                    return field
                        ? UiText.Of(spec.Rivals > 1 ? "Finish in the first three" : "Reach the finish")
                        : string.Format(UiText.Of("Bronze: {0}"), Mark(spec, medals, 2));
                case 1:
                    return field ? UiText.Of("Win") : string.Format(UiText.Of("Gold: {0}"), Mark(spec, medals, 0));
                default:
                    return Bonus(spec);
            }
        }

        private static string Mark(EventSpec spec, float[] medals, int medal) =>
            medals == null || medals[medal] <= 0f ? "—"
            : spec.Mode == RaceMode.Drift ? CareerBook.Money(Mathf.RoundToInt(medals[medal]))
            : LapTimer.Format(medals[medal]);

        public static string Bonus(EventSpec spec)
        {
            switch (spec.Bonus)
            {
                case BonusKind.Clean:
                    return UiText.Of("No hard knocks");
                case BonusKind.WinBy:
                    return string.Format(UiText.Of("Win by {0} seconds"), (spec.BonusValue * 0.1f).ToString("0.0"));
                case BonusKind.Nitro:
                    return string.Format(UiText.Of("Burn nitro for {0} seconds"), spec.BonusValue);
                case BonusKind.NoNitro:
                    return UiText.Of("Without nitro");
                case BonusKind.TopSpeed:
                    return string.Format(UiText.Of("Reach {0} km/h"), spec.BonusValue);
                case BonusKind.DriftPoints:
                    return string.Format(UiText.Of("{0} drift points"), CareerBook.Money(spec.BonusValue));
                case BonusKind.NearMisses:
                    return string.Format(UiText.Of("{0} close passes"), spec.BonusValue);
                case BonusKind.PerfectShifts:
                    return string.Format(UiText.Of("{0} perfect gear changes"), spec.BonusValue);
                default:
                    return UiText.Of("Gold time");
            }
        }
    }
}

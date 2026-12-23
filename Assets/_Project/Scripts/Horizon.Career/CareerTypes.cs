namespace Horizon.Career
{
    public enum CarClass
    {
        D = 0,
        C = 1,
        B = 2,
        A = 3,
        S = 4,
    }

    public static class CarClasses
    {
        public const int Count = 5;

        /// <summary>The highest index still inside each class. Set from the bench, so that the three first cars are D.</summary>
        private static readonly int[] Ceilings = { 439, 539, 649, 779, 999 };

        public static int CeilingOf(CarClass c) => Ceilings[(int)c];

        public static int FloorOf(CarClass c) => c == CarClass.D ? 100 : Ceilings[(int)c - 1] + 1;

        public static CarClass Of(int index)
        {
            for (int i = 0; i < Ceilings.Length; i++)
            {
                if (index <= Ceilings[i])
                {
                    return (CarClass)i;
                }
            }

            return CarClass.S;
        }
    }

    /// <summary>What kind of contest an event is. Saved nowhere, but the menus index by it: append only.</summary>
    public enum RaceMode
    {
        Circuit = 0,
        Sprint = 1,
        Knockout = 2,
        Touge = 3,
        Drag = 4,
        Drift = 5,
        TimeTrial = 6,
        Highway = 7,
        Boss = 8,
    }

    public enum RaceTraffic
    {
        None = 0,
        Light = 1,
        Normal = 2,
    }

    /// <summary>What the third star asks for.</summary>
    public enum BonusKind
    {
        /// <summary>No knock harder than a graze.</summary>
        Clean = 0,
        /// <summary>Win by this many tenths of a second.</summary>
        WinBy = 1,
        /// <summary>Spend this many seconds of nitro.</summary>
        Nitro = 2,
        /// <summary>Never have used nitro at all.</summary>
        NoNitro = 3,
        /// <summary>Reach this many km/h.</summary>
        TopSpeed = 4,
        /// <summary>Collect this many drift points on the way.</summary>
        DriftPoints = 5,
        /// <summary>Pass this many cars closely.</summary>
        NearMisses = 6,
        /// <summary>This many perfect shifts.</summary>
        PerfectShifts = 7,
        /// <summary>Be under the gold time.</summary>
        GoldTime = 8,
    }

    /// <summary>One event of the career. Every field is shown to the player before the start.</summary>
    public sealed class EventSpec
    {
        /// <summary>Stars are saved under this. Never rename one.</summary>
        public string Id;
        public string Name;
        public int Chapter;
        public RaceMode Mode;
        public string Route;
        public int Laps = 1;
        public CarClass Class;
        public int Level;
        public int Rivals = 5;
        public float Hours = 17.6f;

        /// <summary>A <c>WeatherPreset</c> by its number.</summary>
        public int Weather;

        public RaceTraffic Traffic;
        public BonusKind Bonus;
        public int BonusValue;

        /// <summary>0 to 1: how much of what the car can do the rivals use.</summary>
        public float Pace = 0.8f;

        /// <summary>Index into <see cref="RivalCatalog"/> of who leads the field, or -1.</summary>
        public int Rival = -1;

        /// <summary>A boss is met twice. This is what the second meeting is.</summary>
        public RaceMode SecondLeg = RaceMode.Touge;
        public string SecondRoute;

        /// <summary>
        /// Seconds for the timed modes and points for a drift, best first: gold, silver, bronze.
        /// Filled from the measured runs; nought means the route has not been measured.
        /// </summary>
        public float Gold;
        public float Silver;
        public float Bronze;

        /// <summary>About how long it takes, for the simulator and for what it pays.</summary>
        public float Minutes = 3f;

        public bool IsBoss => Mode == RaceMode.Boss;

        /// <summary>Whether a field of cars is what it is about, rather than a clock or points.</summary>
        public bool HasField => FieldIn(Mode);

        public static bool FieldIn(RaceMode mode) =>
            mode != RaceMode.TimeTrial && mode != RaceMode.Drift && mode != RaceMode.Highway;
    }

    /// <summary>What came out of one event.</summary>
    public struct RaceResult
    {
        public bool Finished;

        /// <summary>1 is the win.</summary>
        public int Place;
        public int Field;
        public float Seconds;
        public float Points;
        public bool BonusMet;

        /// <summary>0 gold, 1 silver, 2 bronze, 3 nothing. For the modes against the clock.</summary>
        public int Medal;
    }

    public readonly struct PayLine
    {
        public readonly string Label;
        public readonly int Reputation;
        public readonly int Credits;

        public PayLine(string label, int reputation, int credits)
        {
            Label = label;
            Reputation = reputation;
            Credits = credits;
        }
    }
}

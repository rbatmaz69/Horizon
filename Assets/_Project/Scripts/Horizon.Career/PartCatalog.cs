namespace Horizon.Career
{
    /// <summary>The nine things that can be tuned. Saved by index: append only.</summary>
    public enum PartKind
    {
        Engine = 0,
        Turbo = 1,
        Ecu = 2,
        Gearbox = 3,
        Tyres = 4,
        Brakes = 5,
        Suspension = 6,
        Weight = 7,
        Nitro = 8,
    }

    public static class PartCatalog
    {
        public const int Kinds = 9;

        /// <summary>Street, sport and race. The one beyond is a unique part, won and never sold.</summary>
        public const int Stages = 3;

        public const int Unique = 4;

        public static readonly string[] Names =
        {
            "Engine", "Turbo", "Engine control", "Gearbox", "Tyres", "Brakes", "Suspension", "Weight", "Nitro",
        };

        public static readonly string[] StageNames = { "Stock", "Street", "Sport", "Race", "Unique" };

        private static readonly int[] StagePrice = { 0, 900, 3600, 11000 };

        private static readonly float[] KindPrice = { 1.5f, 1.6f, 0.9f, 1.0f, 1.1f, 0.8f, 1.0f, 1.2f, 1.1f };

        private static readonly float[] ClassPrice = { 1f, 1.35f, 1.9f, 2.7f, 4f };

        private static readonly int[,] Levels =
        {
            { 2, 11, 24 }, { 6, 15, 31 }, { 4, 13, 27 }, { 5, 14, 29 }, { 2, 12, 25 },
            { 3, 11, 24 }, { 4, 14, 28 }, { 6, 16, 32 }, { 3, 13, 30 },
        };

        /// <summary>The driver level a stage is sold from.</summary>
        public static int LevelOf(PartKind kind, int stage) =>
            stage <= 0 || stage > Stages ? 0 : Levels[(int)kind, stage - 1];

        /// <summary>What it costs for a car that left the works in this class.</summary>
        public static int PriceOf(PartKind kind, int stage, CarClass stock)
        {
            if (stage <= 0 || stage > Stages)
            {
                return 0;
            }

            float price = StagePrice[stage] * KindPrice[(int)kind] * ClassPrice[(int)stock];
            return (int)(System.Math.Round(price / 50d) * 50d);
        }

        /// <summary>About what one stage adds to the index. The simulator's; the game measures the car itself.</summary>
        public static int IndexGain(PartKind kind, int stage)
        {
            int[] full = { 45, 40, 22, 20, 45, 18, 16, 34, 0 };
            return full[(int)kind] * System.Math.Min(stage, Unique) / Stages;
        }
    }
}

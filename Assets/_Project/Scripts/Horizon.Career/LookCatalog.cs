namespace Horizon.Career
{
    /// <summary>What can be put on a car to be looked at. Saved by index: append only.</summary>
    public enum LookKind
    {
        Front = 0,
        Skirts = 1,
        Rear = 2,
        Spoiler = 3,
        Bonnet = 4,
        Scoop = 5,
        Fenders = 6,
        Exhaust = 7,
        Finish = 8,
        Vinyl = 9,
        Neon = 10,
        Tint = 11,
        Lamps = 12,
        Flame = 13,
    }

    /// <summary>
    /// Parts and paintwork: how many there are of each, from which level and for how much. Nought is always
    /// what the car came with. None of it changes how a car drives; it earns style, and style earns reputation.
    /// </summary>
    public static class LookCatalog
    {
        public const int Kinds = 14;

        /// <summary>The first eight are pieces of bodywork and have a mesh for every car.</summary>
        public const int BodyKinds = 8;

        public static readonly string[] Names =
        {
            "Front bumper", "Side skirts", "Rear bumper", "Spoiler", "Bonnet", "Roof scoop", "Wide arches",
            "Exhaust", "Finish", "Vinyl", "Underglow", "Window tint", "Headlight colour", "Nitro flame",
        };

        private static readonly string[] Pieces = { "Stock", "Street", "Sport", "Race", "Track" };

        private static readonly string[][] Others =
        {
            new[] { "Gloss", "Metallic", "Matt", "Pearl", "Chrome" },
            new[]
            {
                "None", "Twin stripes", "Broad stripe", "Sill stripe", "Wedge", "Flames", "Tribal", "Splinters", "Start number",
                "Chequers", "Lightning", "Wave", "Two-tone", "Rally bars", "Halftone", "Camouflage", "Circuit board", "Claws", "Arrows",
                "Wings", "Rising sun", "Honeycomb", "Splashes", "Stars", "Champion",
            },
            new[] { "None", "Pink", "Cyan", "Blue", "Green", "Red", "Orange", "Violet", "White" },
            new[] { "Clear", "Smoked", "Dark", "Black" },
            new[] { "Stock", "Xenon", "Ice", "Amber", "Violet" },
            new[] { "Blue", "Orange", "Green", "Pink", "Violet" },
        };

        public static string NameOf(LookKind kind, int index) =>
            (int)kind < BodyKinds ? Pieces[index] : Others[(int)kind - BodyKinds][index];

        private static readonly int[][] Levels =
        {
            new[] { 0, 3, 12, 22 },
            new[] { 0, 4, 13, 23 },
            new[] { 0, 3, 14, 24 },
            new[] { 0, 2, 9, 18, 29 },
            new[] { 0, 5, 15, 26 },
            new[] { 0, 10 },
            new[] { 0, 20 },
            new[] { 0, 2, 8, 17, 27 },
            new[] { 0, 7, 11, 19, 33 },
            new[]
            {
                0, 4, 5, 6, 7, 9, 10, 12, 13, 15, 17, 19, 21, 25, 28, 32, 37, 39, 40, 41, 44, 45, 47, 48, 49,
            },
            new[] { 0, 16, 16, 18, 20, 22, 25, 30, 36 },
            new[] { 0, 6, 12, 21 },
            new[] { 0, 9, 15, 23, 35 },
            new[] { 0, 8, 16, 24, 32 },
        };

        private static readonly int[] Prices =
        {
            1400, 1100, 1300, 1000, 1600, 900, 3200, 700, 1500, 600, 1800, 400, 600, 500,
        };

        private static readonly int[] Styles = { 9, 7, 8, 8, 8, 5, 14, 5, 6, 8, 10, 3, 4, 3 };

        public static int CountOf(LookKind kind) => Levels[(int)kind].Length;

        public static int LevelOf(LookKind kind, int index)
        {
            int[] levels = Levels[(int)kind];
            return index > 0 && index < levels.Length ? levels[index] : 0;
        }

        public static int PriceOf(LookKind kind, int index)
        {
            if (index <= 0 || index >= Levels[(int)kind].Length)
            {
                return 0;
            }

            float further = kind == LookKind.Vinyl || kind == LookKind.Neon ? 0.06f : 0.55f;
            return (int)(System.Math.Round(Prices[(int)kind] * (1f + further * (index - 1)) / 50f) * 50d);
        }

        /// <summary>What it adds to how a car looks. A later one is worth more than an early one.</summary>
        public static int StyleOf(LookKind kind, int index)
        {
            int last = Levels[(int)kind].Length - 1;
            return index <= 0 || index > last
                ? 0
                : (int)System.Math.Round(Styles[(int)kind] * (0.6f + 0.4f * index / last));
        }
    }
}

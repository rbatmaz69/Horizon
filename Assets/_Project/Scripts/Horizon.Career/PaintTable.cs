namespace Horizon.Career
{
    /// <summary>From which level each paint and rim may be had. They cost nothing once they are there.</summary>
    public static class PaintTable
    {
        /// <summary>Paints from here on are the journal's gifts, and from <see cref="FirstBoss"/> the bosses'.</summary>
        public const int FirstJournal = 20;
        public const int FirstBoss = 29;
        public const int Count = 35;

        private static readonly int[] PaintLevels =
        {
            1, 1, 1, 1, 1, 2, 3, 5, 7, 8, 10, 12, 14, 17, 19, 21, 24, 27, 31, 35,
        };

        /// <summary>Nought is the car's own wheel, then one per body; 11 to 13 come out of the journal.</summary>
        private static readonly int[] RimLevels =
        {
            0, 9, 2, 3, 4, 2, 15, 13, 3, 6, 18, 0, 0, 0, 11, 22, 30, 38, 46,
        };

        public const int RimCount = 19;

        /// <summary>A hand-mixed colour, for whoever has found none of these good enough.</summary>
        public const int CustomLevel = 10;

        public static int PaintLevel(int paint) => paint >= 0 && paint < PaintLevels.Length ? PaintLevels[paint] : 0;

        public static int RimLevel(int rim) => rim >= 0 && rim < RimLevels.Length ? RimLevels[rim] : 0;

        public static bool IsJournalPaint(int paint) => paint >= FirstJournal && paint < FirstBoss;

        public static bool IsJournalRim(int rim) => rim >= 11 && rim <= 13;
    }
}

namespace Horizon.Career
{
    public sealed class ChapterSpec
    {
        public string Name;
        public string Region;
        public int FromLevel;

        /// <summary>Stars out of this chapter's own events before its boss will race.</summary>
        public int StarsForBoss;
        public string Prize;

        public GiftSpec[] Gifts = new GiftSpec[0];
    }

    public enum GiftWhat
    {
        Car = 0,
        Paint = 1,
        UniquePart = 2,
        Vinyl = 3,
        Neon = 4,
        Kit = 5,
    }

    public readonly struct GiftSpec
    {
        public readonly GiftWhat What;
        public readonly int Index;

        public GiftSpec(GiftWhat what, int index)
        {
            What = what;
            Index = index;
        }
    }

    /// <summary>The six chapters. The boss's gifts are given once and belong to every car the player owns.</summary>
    public static class ChapterTable
    {
        public const int Count = 6;

        public static readonly ChapterSpec[] All =
        {
            new ChapterSpec
            {
                Name = "First gear", Region = "Talheim and the pass", FromLevel = 1, StarsForBoss = 18,
                Prize = "Lena's paint and a unique set of tyres",
                Gifts = new[] { new GiftSpec(GiftWhat.Paint, 29), new GiftSpec(GiftWhat.UniquePart, (int)PartKind.Tyres) },
            },
            new ChapterSpec
            {
                Name = "Salt and speed", Region = "Seeburg and the motorway", FromLevel = 8, StarsForBoss = 20,
                Prize = "Ole's paint and a unique turbo",
                Gifts = new[] { new GiftSpec(GiftWhat.Paint, 30), new GiftSpec(GiftWhat.UniquePart, (int)PartKind.Turbo) },
            },
            new ChapterSpec
            {
                Name = "Neon city", Region = "Hochstadt by night", FromLevel = 16, StarsForBoss = 22,
                Prize = "Jun's paint and a unique engine control",
                Gifts = new[] { new GiftSpec(GiftWhat.Paint, 31), new GiftSpec(GiftWhat.UniquePart, (int)PartKind.Ecu) },
            },
            new ChapterSpec
            {
                Name = "High country", Region = "Ebental, Stadtfeld and Weissjoch", FromLevel = 25, StarsForBoss = 22,
                Prize = "Greta's paint and a unique suspension",
                Gifts = new[] { new GiftSpec(GiftWhat.Paint, 32), new GiftSpec(GiftWhat.UniquePart, (int)PartKind.Suspension) },
            },
            new ChapterSpec
            {
                Name = "Two shores", Region = "Meerenge, Anadolu and the airfield", FromLevel = 34, StarsForBoss = 24,
                Prize = "Deniz's paint and a unique engine",
                Gifts = new[] { new GiftSpec(GiftWhat.Paint, 33), new GiftSpec(GiftWhat.UniquePart, (int)PartKind.Engine) },
            },
            new ChapterSpec
            {
                Name = "Master", Region = "Both circuits and the whole world", FromLevel = 43, StarsForBoss = 24,
                Prize = "Ada's prototype, her paint and a unique nitro",
                Gifts = new[]
                {
                    new GiftSpec(GiftWhat.Car, 17), new GiftSpec(GiftWhat.Paint, 34),
                    new GiftSpec(GiftWhat.UniquePart, (int)PartKind.Nitro),
                },
            },
        };
    }
}

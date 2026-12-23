namespace Horizon.Career
{
    /// <summary>Somebody to race: who they are, what they drive and how they drive it.</summary>
    public sealed class RivalSpec
    {
        public string Name;
        public string Line;

        /// <summary>The courses they can be met on in a free drive.</summary>
        public string[] Homes = new string[0];

        /// <summary>Body index of the car they bring in their own class.</summary>
        public int Car;
        public int Paint;
        public int Vinyl;

        /// <summary>0 gives way, 1 never lifts.</summary>
        public float Nerve = 0.5f;

        /// <summary>How often a braking point is missed. 0 never, 1 about once a lap.</summary>
        public float Mistakes = 0.3f;

        /// <summary>0 keeps the nitro for the end, 1 spends it as soon as there is any.</summary>
        public float Haste = 0.5f;
    }

    public static class RivalCatalog
    {
        public const int Lena = 0, Timo = 1, Ole = 2, Mira = 3, Jun = 4, Viktor = 5,
            Greta = 6, Deniz = 7, Selin = 8, Rafael = 9, Ada = 10, Boris = 11;

        public static readonly RivalSpec[] All =
        {
            new RivalSpec { Name = "Lena Brandl", Car = 8, Paint = 3, Vinyl = 1, Nerve = 0.55f, Mistakes = 0.35f, Haste = 0.4f,
                Homes = new[] { "talheim_climb", "pass_down", "pass_full" },
                Line = "I learned to drive on these hairpins. You are still reading the map." },
            new RivalSpec { Name = "Timo Kranz", Car = 4, Paint = 6, Vinyl = 2, Nerve = 0.8f, Mistakes = 0.7f, Haste = 0.9f,
                Homes = new[] { "pass_down", "ebental_out" },
                Line = "Brakes only make you slower." },
            new RivalSpec { Name = "Ole Hansen", Car = 13, Paint = 9, Vinyl = 4, Nerve = 0.6f, Mistakes = 0.25f, Haste = 0.3f,
                Homes = new[] { "motorway_west", "motorway_east" },
                Line = "The harbour wakes at five. I am home from the race by then." },
            new RivalSpec { Name = "Mira Falk", Car = 12, Paint = 2, Vinyl = 3, Nerve = 0.4f, Mistakes = 0.2f, Haste = 0.5f,
                Homes = new[] { "ebental_out", "talheim_climb" },
                Line = "Smooth is fast. Watch." },
            new RivalSpec { Name = "Jun Arata", Car = 14, Paint = 12, Vinyl = 9, Nerve = 0.7f, Mistakes = 0.2f, Haste = 0.7f,
                Homes = new[] { "stadtfeld_out", "stadtfeld_in", "express_east" },
                Line = "The city belongs to whoever is still awake." },
            new RivalSpec { Name = "Viktor Stahl", Car = 0, Paint = 5, Vinyl = 6, Nerve = 0.9f, Mistakes = 0.4f, Haste = 0.8f,
                Homes = new[] { "express_east", "express_west", "motorway_east" },
                Line = "Eight cylinders. No further questions." },
            new RivalSpec { Name = "Greta Alm", Car = 11, Paint = 14, Vinyl = 11, Nerve = 0.65f, Mistakes = 0.15f, Haste = 0.4f,
                Homes = new[] { "weissjoch_low", "weissjoch_high", "weissjoch_down" },
                Line = "Snow is only another kind of road." },
            new RivalSpec { Name = "Deniz Aksoy", Car = 5, Paint = 8, Vinyl = 14, Nerve = 0.75f, Mistakes = 0.12f, Haste = 0.5f,
                Homes = new[] { "meerenge_out", "meerenge_back" },
                Line = "Two shores, one bridge, and I have never been second across it." },
            new RivalSpec { Name = "Selin Kaya", Car = 6, Paint = 11, Vinyl = 16, Nerve = 0.5f, Mistakes = 0.15f, Haste = 0.6f,
                Homes = new[] { "yalikoy_out", "yalikoy_back" },
                Line = "I will wave when I pass. It is only polite." },
            new RivalSpec { Name = "Rafael Moreau", Car = 15, Paint = 7, Vinyl = 18, Nerve = 0.6f, Mistakes = 0.1f, Haste = 0.4f,
                Homes = new[] { "nordabfahrt_down", "nordabfahrt_up" },
                Line = "The engine is behind me. So are you." },
            new RivalSpec { Name = "Ada Winter", Car = 17, Paint = 1, Vinyl = 22, Nerve = 0.8f, Mistakes = 0.04f, Haste = 0.5f,
                Homes = new[] { "weissjoch_down", "kalkgrat_out" },
                Line = "You have beaten everyone else. That is why I answered." },
            new RivalSpec { Name = "Boris Lenz", Car = 16, Paint = 13, Vinyl = 20, Nerve = 0.95f, Mistakes = 0.3f, Haste = 0.9f,
                Homes = new[] { "express_west", "motorway_west" },
                Line = "I paid a great deal for this car, and I intend to use all of it." },
        };
    }
}

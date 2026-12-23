namespace Horizon.Game
{
    /// <summary>What a task asks for.</summary>
    public enum TaskKind
    {
        /// <summary>Something is brought somewhere. A knock spoils it a little and never ends it.</summary>
        Delivery = 0,

        /// <summary>A way without touching anything and without the verge.</summary>
        Clean = 1,

        /// <summary>A region's motif, at an hour or in a weather.</summary>
        Photo = 2,

        /// <summary>The same for the front page of a magazine: the car in it has to be worth looking at.</summary>
        Cover = 3,
    }

    /// <summary>
    /// The tasks in the journal, one table like <see cref="ScenicDrives"/>. None has a clock and none can be lost:
    /// one that did not come off is there to be driven again. <b>Append, and never rename an id</b>: it is what a
    /// save holds.
    /// </summary>
    public static class DriveTasks
    {
        public readonly struct Entry
        {
            public readonly TaskKind Kind;
            public readonly string Id;
            public readonly string Name;
            public readonly string From;

            /// <summary>The ways to go by, or for a photograph the region whose motif it is.</summary>
            public readonly string[] Stops;

            /// <summary>The hour it starts at. Under nought leaves the player's own.</summary>
            public readonly float Hours;

            /// <summary>The hours a photograph has to be taken between. Both nought for any hour.</summary>
            public readonly float Earliest;
            public readonly float Latest;
            public readonly WeatherPreset? Weather;

            /// <summary>What a magazine asks of the car's style, 0 to 100.</summary>
            public readonly int Style;

            public bool IsPicture => Kind == TaskKind.Photo || Kind == TaskKind.Cover;

            public string Key => "Task." + Id;

            public Entry(TaskKind kind, string id, string name, string from, params string[] stops)
                : this(kind, id, name, from, -1f, 0f, 0f, null, stops)
            {
            }

            public Entry(TaskKind kind, string id, string name, string from, float hours, float earliest, float latest,
                WeatherPreset? weather, params string[] stops)
                : this(kind, id, name, from, 0, hours, earliest, latest, weather, stops)
            {
            }

            public Entry(TaskKind kind, string id, string name, string from, int style, float hours, float earliest,
                float latest, WeatherPreset? weather, params string[] stops)
            {
                Style = style;
                Kind = kind;
                Id = id;
                Name = name;
                From = from;
                Hours = hours;
                Earliest = earliest;
                Latest = latest;
                Weather = weather;
                Stops = stops;
            }

            /// <summary>Whether a picture taken now has what this one asks for.</summary>
            public bool Suits(float hour, WeatherPreset weather)
            {
                bool inTime = Earliest == Latest
                              || (Earliest < Latest ? hour >= Earliest && hour <= Latest : hour >= Earliest || hour <= Latest);
                return inTime && (!Weather.HasValue || Weather.Value == weather);
            }
        }

        public static readonly Entry[] All =
        {
            new Entry(TaskKind.Delivery, "Bread", "Bread for the summit", "Talheim", "Passhöhe"),
            new Entry(TaskKind.Clean, "PassDown", "Clean down the pass", "Passhöhe", "Talblick", "Talheim"),
            new Entry(TaskKind.Photo, "RainFall", "The waterfall in the rain", "Passhöhe", 14f, 0f, 0f,
                WeatherPreset.Rain, "The Pass"),
            new Entry(TaskKind.Delivery, "Apples", "Apples for the city", "Ebental", "Hochstadt"),
            new Entry(TaskKind.Delivery, "Eggs", "Eggs for the market", "Stadtfeld", "Hochstadt"),
            new Entry(TaskKind.Clean, "Ridge", "Clean over the ridge", "Kalkgrat", "Steilkanzel", "Steilbucht"),
            new Entry(TaskKind.Photo, "Needles", "The rock needles at sunrise", "Kalkgrat", 5.8f, 5f, 9f, null, "Kalkgrat"),
            new Entry(TaskKind.Delivery, "Lantern", "A lamp for the bridge", "Küstenstraße", "Boğaz Köprüsü"),
            new Entry(TaskKind.Photo, "BridgeNight", "The great bridge at night", "Boğaz Köprüsü", 21.5f, 20.5f, 4.5f,
                null, "Meerenge"),
            new Entry(TaskKind.Delivery, "Tea", "Tea for Yalıköy", "Boğaz Köprüsü", "Yalıköy"),
            new Entry(TaskKind.Clean, "Village", "Clean through the village", "Yalıköy", "Koy Bakışı"),
            new Entry(TaskKind.Delivery, "Cake", "A cake for the harbour", "Autobahn", "Seeburg"),
            new Entry(TaskKind.Photo, "LightDusk", "The lighthouse at dusk", "Seeburg", 17.4f, 17f, 21f, null, "Westmeer"),
            new Entry(TaskKind.Delivery, "Soup", "Soup for the mountain", "Weissjoch", "Waldkanzel"),
            new Entry(TaskKind.Photo, "HutGrey", "The mountain hut under cloud", "Weissjoch", 11f, 0f, 0f,
                WeatherPreset.Overcast, "Weissjoch"),
            new Entry(TaskKind.Clean, "RingLap", "A clean lap in the mountains", "Weissjochring",
                "Gratkehre", "Kesselgrund", "Weissjochring"),
            new Entry(TaskKind.Clean, "BlossomLap", "A clean lap in the blossom", "Bahçe Ring",
                "Kiraz Bahçesi", "Sekizinci Viraj", "Kiraz Bakışı", "Bahçe Ring"),
            new Entry(TaskKind.Photo, "StandMorning", "The stand in the morning", "Bahçe Ring", 7f, 6f, 11f, null, "Bahçe"),
            new Entry(TaskKind.Cover, "Cover1", "Cover: Hairpin", "Passhöhe", 15, 17.5f, 16f, 20f, null, "The Pass"),
            new Entry(TaskKind.Cover, "Cover2", "Cover: Salt and chrome", "Seeburg", 30, 6.5f, 5f, 10f, null, "Westmeer"),
            new Entry(TaskKind.Cover, "Cover3", "Cover: Golden hour", "Ebental", 45, 18f, 16.5f, 20f, null, "Ebental"),
            new Entry(TaskKind.Cover, "Cover4", "Cover: Low in the snow", "Weissjoch", 55, 12f, 8f, 16f, null, "Weissjoch"),
            new Entry(TaskKind.Cover, "Cover5", "Cover: Neon over water", "Boğaz Köprüsü", 70, 22f, 20.5f, 4.5f, null, "Meerenge"),
            new Entry(TaskKind.Cover, "Cover6", "Cover: Car of the year", "Bahçe Ring", 85, 17.5f, 15f, 20f, null, "Bahçe"),
        };
    }
}

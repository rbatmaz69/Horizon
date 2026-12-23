using System.Collections.Generic;

namespace Horizon.Career
{
    public enum SpotKind
    {
        /// <summary>A camera: how fast past it.</summary>
        Speed,

        /// <summary>Points for going sideways between two boards.</summary>
        Drift,

        /// <summary>Seconds between two boards.</summary>
        Section,

        /// <summary>Metres in the air off a ramp.</summary>
        Jump,
    }

    /// <summary>
    /// Something to do beside the road, open from the first day. Where it is and what gold asks for is worked
    /// out by the build from the road itself; this is what it is called and where to look.
    /// </summary>
    public sealed class SpotSpec
    {
        /// <summary>Stars are saved under this. Never rename one.</summary>
        public string Id;
        public string Name;
        public SpotKind Kind;
        public int Chapter;

        /// <summary>The road by the name the courses call it, and a stretch of it in metres.</summary>
        public string Road;
        public float From;
        public float To;
    }

    public static class SpotCatalog
    {
        private static readonly List<SpotSpec> list = new List<SpotSpec>();

        public static IReadOnlyList<SpotSpec> All => list;

        public static int MostStars => list.Count * 3;

        public static SpotSpec Find(string id) => list.Find(spot => spot.Id == id);

        private static void Add(SpotKind kind, string id, string name, int chapter, string road, float from, float to) =>
            list.Add(new SpotSpec
            {
                Id = "spot." + id, Name = name, Kind = kind, Chapter = chapter, Road = road, From = from, To = to,
            });

        static SpotCatalog()
        {
            // A camera stands at the fastest place of its stretch.
            const SpotKind V = SpotKind.Speed, D = SpotKind.Drift, T = SpotKind.Section, J = SpotKind.Jump;
            Add(V, "v.talheim", "Village exit", 1, "pass", 950f, 1500f);
            Add(V, "v.ebental", "Poplar avenue", 1, "ebental", 900f, 2600f);
            Add(V, "v.westmeer", "Sea wall", 2, "coast", 250f, 1000f);
            Add(V, "v.autobahn", "Third lane", 2, "westbound", 4000f, 5600f);
            Add(V, "v.lighthouse", "Sea breeze", 2, "eastbound", 1700f, 3400f);
            Add(V, "v.stadtfeld", "Over the rise", 3, "stadtfeld", 1200f, 2500f);
            Add(V, "v.express", "Outbound", 3, "express", 1500f, 3300f);
            Add(V, "v.weissjoch", "Below the snow", 4, "weissjoch", 5200f, 6700f);
            Add(V, "v.ring", "Down to the hollow", 4, "weissjochring", 2500f, 5500f);
            Add(V, "v.bridge", "Between two shores", 5, "meerenge", 2700f, 4200f);
            Add(V, "v.bahce", "Garden straight", 5, "bahcering", 3500f, 4900f);
            Add(V, "v.runway", "Take-off speed", 5, "airfield", 900f, 1350f);

            Add(D, "d.pass", "Summit swing", 1, "pass", 4350f, 5150f);
            Add(D, "d.descent", "Valley slide", 1, "pass", 5250f, 5750f);
            Add(D, "d.kalk", "Chalk dust", 2, "kalkgrat", 3700f, 4400f);
            Add(D, "d.stadtfeld", "City limits", 3, "stadtfeld", 120f, 750f);
            Add(D, "d.lower", "Forest waltz", 4, "weissjoch", 2100f, 2800f);
            Add(D, "d.upper", "Snow line", 4, "weissjoch", 9000f, 9700f);
            Add(D, "d.north", "North face", 4, "nordabfahrt", 3600f, 4500f);
            Add(D, "d.cliff", "Cliff edge", 5, "yalikoy", 3300f, 4000f);
            Add(D, "d.bahce", "Petal storm", 5, "bahcering", 900f, 1600f);
            Add(D, "d.apron", "Dry dock", 5, "apron", 10f, -10f);

            Add(T, "t.talheim", "Straight to the top", 1, "pass", 1700f, 3300f);
            Add(T, "t.ebental", "Valley sprint", 1, "ebental", 2700f, 4400f);
            Add(T, "t.coast", "Westmeer mile", 2, "eastbound", 3600f, 5600f);
            Add(T, "t.kalk", "Ridge run", 2, "kalkgrat", 600f, 2100f);
            Add(T, "t.fields", "Field path", 3, "stadtfeld", 2550f, 3500f);
            Add(T, "t.express", "Commuter", 3, "express", 3800f, 5900f);
            Add(T, "t.weissjoch", "Third stack", 4, "weissjoch", 6900f, 8700f);
            Add(T, "t.north", "Long way down", 4, "nordabfahrt", 5200f, 7600f);
            Add(T, "t.strait", "Corniche", 5, "meerenge", 300f, 2300f);
            Add(T, "t.anadolu", "Red earth", 5, "yalikoy", 4400f, 5800f);

            Add(J, "j.0", "First flight", 5, "0", 0f, 0f);
            Add(J, "j.1", "Long haul", 5, "1", 0f, 0f);
            Add(J, "j.2", "Hangar hop", 5, "2", 0f, 0f);
            Add(J, "j.3", "Touch and go", 5, "3", 0f, 0f);
            Add(J, "j.4", "Loading ramp", 3, "4", 0f, 0f);
            Add(J, "j.5", "Return to sender", 3, "5", 0f, 0f);
            Add(J, "j.6", "Paddock leap", 4, "6", 0f, 0f);
            Add(J, "j.7", "Blossom leap", 5, "7", 0f, 0f);
        }

        /// <summary>Bit 0 bronze, bit 1 silver, bit 2 gold.</summary>
        public static int StarsFor(SpotKind kind, float value, float bronze, float silver, float gold)
        {
            bool Reached(float goal) => kind == SpotKind.Section ? value > 0f && value <= goal : value >= goal;
            return (Reached(bronze) ? 1 : 0) | (Reached(silver) ? 2 : 0) | (Reached(gold) ? 4 : 0);
        }
    }
}

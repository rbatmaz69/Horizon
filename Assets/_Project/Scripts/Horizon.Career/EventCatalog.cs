using System.Collections.Generic;

namespace Horizon.Career
{
    /// <summary>
    /// Every event of the career, in the order it is met. A route is only a name here; what it runs along
    /// is <c>Horizon.Racing</c>'s business, and <c>Validate Career</c> asks whether each one exists.
    /// </summary>
    public static class EventCatalog
    {
        private static readonly List<EventSpec> list = new List<EventSpec>();
        private static readonly Dictionary<string, EventSpec> byId = new Dictionary<string, EventSpec>();

        public static IReadOnlyList<EventSpec> All => list;

        public static EventSpec Find(string id) =>
            id != null && byId.TryGetValue(id, out EventSpec spec) ? spec : null;

        /// <summary>The boss of a chapter, 1 to 6.</summary>
        public static EventSpec BossOf(int chapter)
        {
            foreach (EventSpec spec in list)
            {
                if (spec.Chapter == chapter && spec.IsBoss)
                {
                    return spec;
                }
            }

            return null;
        }

        private const RaceTraffic Off = RaceTraffic.None, Light = RaceTraffic.Light, Busy = RaceTraffic.Normal;
        private const int Clear = 0, Hazy = 1, Grey = 2, Rain = 3;

        private static EventSpec Add(
            string id, string name, int chapter, RaceMode mode, string route, int laps, CarClass c, int level,
            float hours, int weather, RaceTraffic traffic, BonusKind bonus, int value, float pace, float minutes)
        {
            var spec = new EventSpec
            {
                Id = id, Name = name, Chapter = chapter, Mode = mode, Route = route, Laps = laps, Class = c,
                Level = level, Hours = hours, Weather = weather, Traffic = traffic, Bonus = bonus,
                BonusValue = value, Pace = pace, Minutes = minutes,
                Rivals = mode == RaceMode.Touge || mode == RaceMode.Boss || mode == RaceMode.Drag ? 1
                    : mode == RaceMode.Circuit || mode == RaceMode.Sprint || mode == RaceMode.Knockout ? 5 : 0,
            };
            list.Add(spec);
            byId.Add(id, spec);
            return spec;
        }

        private static void Boss(
            string id, string name, int chapter, int rival, string route, RaceMode second, string secondRoute,
            CarClass c, int level, float hours, int weather, float pace, float minutes)
        {
            EventSpec spec = Add(id, name, chapter, RaceMode.Boss, route, 1, c, level, hours, weather, Off,
                BonusKind.Clean, 0, pace, minutes);
            spec.Rival = rival;
            spec.SecondLeg = second;
            spec.SecondRoute = secondRoute;
        }

        private static EventSpec Led(this EventSpec spec, int rival)
        {
            spec.Rival = rival;
            return spec;
        }

        private static EventSpec Field(this EventSpec spec, int rivals)
        {
            spec.Rivals = rivals;
            return spec;
        }

        static EventCatalog()
        {
            const CarClass D = CarClass.D, C = CarClass.C, B = CarClass.B, A = CarClass.A, S = CarClass.S;
            const RaceMode Lap = RaceMode.Circuit, Run = RaceMode.Sprint, Out = RaceMode.Knockout,
                Duel = RaceMode.Touge, Drag = RaceMode.Drag, Drift = RaceMode.Drift, Clock = RaceMode.TimeTrial,
                Rush = RaceMode.Highway;

            // 1. Talheim and the pass.
            Add("c1.first", "First light", 1, Run, "talheim_climb", 1, D, 1, 7.5f, Clear, Off, BonusKind.Clean, 0, 0.66f, 1.8f).Field(3);
            Add("c1.village", "Round the houses", 1, Lap, "talheim_loop", 3, D, 1, 10f, Clear, Off, BonusKind.Clean, 0, 0.68f, 2.2f).Field(3);
            Add("c1.clock", "Against the clock", 1, Clock, "talheim_climb", 1, D, 2, 14f, Clear, Off, BonusKind.GoldTime, 0, 0.7f, 1.8f);
            Add("c1.down", "The way down", 1, Run, "pass_down", 1, D, 2, 16f, Clear, Off, BonusKind.Clean, 0, 0.7f, 1.3f);
            Add("c1.slide", "Sideways school", 1, Drift, "pass_hairpins", 1, D, 2, 17f, Clear, Off, BonusKind.DriftPoints, 6000, 0.7f, 1.0f);
            Add("c1.timo", "Timo has no brakes", 1, Duel, "pass_down", 1, D, 3, 18.5f, Clear, Off, BonusKind.WinBy, 20, 0.72f, 2.4f).Led(RivalCatalog.Timo);
            Add("c1.summit", "Over the top", 1, Run, "pass_full", 1, D, 3, 12f, Hazy, Light, BonusKind.NearMisses, 3, 0.72f, 3.4f);
            Add("c1.strip", "Quarter to nine", 1, Drag, "motorway_strip", 1, D, 3, 8.75f, Clear, Off, BonusKind.PerfectShifts, 2, 0.72f, 0.8f);
            Add("c1.out", "Last one walks", 1, Out, "talheim_loop", 4, D, 4, 19f, Clear, Off, BonusKind.Clean, 0, 0.73f, 3f);
            Add("c1.valley", "Into the Ebental", 1, Run, "ebental_out", 1, D, 4, 9f, Clear, Light, BonusKind.TopSpeed, 170, 0.74f, 1.5f);
            Add("c1.rain", "Wet leaves", 1, Run, "talheim_climb", 1, D, 5, 15f, Rain, Off, BonusKind.Clean, 0, 0.74f, 2f);
            Add("c1.motorway", "Early shift", 1, Rush, "motorway_west", 1, D, 5, 7f, Hazy, Busy, BonusKind.NearMisses, 12, 0.74f, 2.8f);
            Add("c1.night", "Lights on", 1, Run, "pass_down", 1, D, 6, 22f, Clear, Light, BonusKind.NoNitro, 0, 0.75f, 1.3f).Led(RivalCatalog.Mira);
            Add("c1.corners", "Blind corners", 1, Clock, "pass_hairpins", 1, D, 6, 8f, Hazy, Off, BonusKind.GoldTime, 0, 0.75f, 1.3f);
            Boss("c1.boss", "Lena Brandl", 1, RivalCatalog.Lena, "pass_full", Duel, "pass_down", D, 7, 20f, Clear, 0.78f, 4.1f);

            // 2. The coast and the motorway.
            Add("c2.harbour", "Harbour lap", 2, Lap, "seeburg_loop", 3, D, 8, 11f, Clear, Off, BonusKind.Clean, 0, 0.74f, 2.6f);
            Add("c2.west", "Westbound", 2, Run, "motorway_west", 1, D, 8, 16f, Clear, Light, BonusKind.TopSpeed, 185, 0.75f, 2.8f);
            Add("c2.rush", "Rush hour", 2, Rush, "motorway_west", 1, D, 9, 17f, Hazy, Busy, BonusKind.NearMisses, 16, 0.75f, 2.8f);
            Add("c2.fish", "Fish market", 2, Out, "seeburg_loop", 4, D, 9, 6f, Hazy, Off, BonusKind.Clean, 0, 0.76f, 3.4f);
            Add("c2.quay", "Wet cobbles", 2, Drift, "seeburg_quay", 1, D, 10, 19f, Rain, Off, BonusKind.DriftPoints, 9000, 0.76f, 0.6f);
            Add("c2.strip", "Eight hundred metres", 2, Drag, "motorway_strip", 1, C, 10, 20f, Clear, Off, BonusKind.PerfectShifts, 3, 0.77f, 0.4f);
            Add("c2.coast", "Sea to summit", 2, Run, "coast_to_pass", 1, C, 11, 13f, Clear, Light, BonusKind.NearMisses, 4, 0.77f, 3.6f);
            Add("c2.clock", "Lighthouse time", 2, Clock, "seeburg_loop", 2, C, 11, 21f, Clear, Off, BonusKind.GoldTime, 0, 0.77f, 1.8f);
            Add("c2.mira", "Smooth is fast", 2, Duel, "talheim_climb", 1, C, 12, 18f, Clear, Off, BonusKind.WinBy, 15, 0.78f, 2.8f).Led(RivalCatalog.Mira);
            Add("c2.east", "Eastbound", 2, Run, "motorway_east", 1, C, 12, 23f, Clear, Light, BonusKind.TopSpeed, 205, 0.78f, 2.8f);
            Add("c2.fog", "Fog horn", 2, Lap, "seeburg_loop", 4, C, 13, 5.7f, Grey, Off, BonusKind.NoNitro, 0, 0.78f, 3.4f);
            Add("c2.night", "Night freight", 2, Rush, "motorway_east", 1, C, 13, 1f, Rain, Busy, BonusKind.NearMisses, 18, 0.79f, 2.8f);
            Add("c2.pass", "Back over the pass", 2, Run, "pass_full", 1, C, 14, 17.6f, Clear, Off, BonusKind.WinBy, 20, 0.79f, 3.2f).Led(RivalCatalog.Timo);
            Add("c2.mist", "Ole knows the way", 2, Duel, "coast_to_pass", 1, C, 13, 6.5f, Hazy, Off, BonusKind.WinBy, 15, 0.79f, 6.9f).Led(RivalCatalog.Ole);
            Boss("c2.boss", "Ole Hansen", 2, RivalCatalog.Ole, "motorway_east", Lap, "seeburg_loop", C, 15, 5.8f, Hazy, 0.82f, 2.8f);

            // 3. Hochstadt by night.
            Add("c3.core", "City lights", 3, Lap, "city_core", 3, C, 16, 22f, Clear, Off, BonusKind.Clean, 0, 0.78f, 3f);
            Add("c3.strip", "Boulevard", 3, Drag, "city_strip", 1, C, 16, 23f, Clear, Off, BonusKind.PerfectShifts, 3, 0.78f, 0.7f);
            Add("c3.yard", "Container ballet", 3, Drift, "freight_yard", 1, C, 17, 21f, Clear, Off, BonusKind.DriftPoints, 14000, 0.78f, 0.5f);
            Add("c3.ring", "Once around", 3, Lap, "city_ring", 2, C, 17, 0.5f, Clear, Light, BonusKind.TopSpeed, 200, 0.79f, 2.2f);
            Add("c3.out", "Lights out", 3, Out, "city_core", 4, C, 18, 23f, Rain, Off, BonusKind.Clean, 0, 0.79f, 4f);
            Add("c3.viktor", "Eight cylinders", 3, Drag, "city_strip", 1, C, 18, 1f, Clear, Off, BonusKind.WinBy, 5, 0.8f, 0.7f).Led(RivalCatalog.Viktor);
            Add("c3.clock", "Last tram", 3, Clock, "city_ring", 1, C, 19, 0f, Clear, Light, BonusKind.GoldTime, 0, 0.8f, 1.1f);
            Add("c3.west", "West side", 3, Lap, "city_west", 3, B, 19, 22f, Rain, Off, BonusKind.NoNitro, 0, 0.8f, 3f);
            Add("c3.gate", "Out of the gate", 3, Run, "stadtfeld_out", 1, B, 20, 4.5f, Clear, Light, BonusKind.WinBy, 20, 0.8f, 1.1f);
            Add("c3.rush", "Night shift", 3, Rush, "city_ring", 2, B, 20, 20f, Hazy, Busy, BonusKind.NearMisses, 22, 0.8f, 2.0f);
            Add("c3.freight", "Freight line", 3, Lap, "freight_loop", 3, B, 21, 2f, Clear, Off, BonusKind.Clean, 0, 0.81f, 3f);
            Add("c3.drift2", "Neon on wet", 3, Drift, "freight_yard", 1, B, 22, 23.5f, Rain, Off, BonusKind.DriftPoints, 20000, 0.81f, 0.5f);
            Add("c3.grand", "Grand tour of the city", 3, Lap, "city_ring", 3, B, 23, 0f, Rain, Off, BonusKind.WinBy, 20, 0.82f, 3.1f).Led(RivalCatalog.Viktor);
            Add("c3.suburb", "First bus home", 3, Run, "stadtfeld_in", 1, B, 21, 5.5f, Rain, Light, BonusKind.TopSpeed, 205, 0.81f, 1.1f);
            Boss("c3.boss", "Jun Arata", 3, RivalCatalog.Jun, "city_ring", Drift, "freight_yard", B, 24, 1f, Clear, 0.84f, 1.4f);

            // 4. The high country.
            Add("c4.gold", "Golden valley", 4, Run, "ebental_out", 1, B, 25, 17f, Clear, Off, BonusKind.TopSpeed, 215, 0.8f, 1.4f);
            Add("c4.climb", "The lower stack", 4, Run, "weissjoch_low", 1, B, 25, 10f, Clear, Off, BonusKind.Clean, 0, 0.8f, 3.6f);
            Add("c4.snow", "Above the trees", 4, Run, "weissjoch_high", 1, B, 26, 12f, Grey, Off, BonusKind.Clean, 0, 0.8f, 3.8f);
            Add("c4.fields", "Field day", 4, Run, "stadtfeld_in", 1, B, 26, 8f, Hazy, Light, BonusKind.NearMisses, 5, 0.81f, 1.1f);
            Add("c4.slide", "Hairpin waltz", 4, Drift, "weissjoch_drift", 1, B, 27, 16f, Clear, Off, BonusKind.DriftPoints, 24000, 0.81f, 1.0f);
            Add("c4.north", "North descent", 4, Run, "nordabfahrt_down", 1, B, 27, 9f, Clear, Off, BonusKind.NoNitro, 0, 0.81f, 3.0f);
            Add("c4.greta", "Another kind of road", 4, Duel, "weissjoch_down", 1, B, 28, 15f, Rain, Off, BonusKind.WinBy, 15, 0.82f, 6.5f).Led(RivalCatalog.Greta);
            Add("c4.clock", "Col time", 4, Clock, "weissjoch_high", 1, B, 28, 11f, Clear, Off, BonusKind.GoldTime, 0, 0.82f, 3.6f);
            Add("c4.ridge", "Along the ridge", 4, Run, "kalkgrat_out", 1, B, 29, 18f, Clear, Light, BonusKind.TopSpeed, 215, 0.82f, 2.6f);
            Add("c4.uphill", "North climb", 4, Duel, "nordabfahrt_up", 1, B, 30, 6.5f, Hazy, Off, BonusKind.WinBy, 20, 0.83f, 4.6f).Led(RivalCatalog.Selin);
            Add("c4.valleys", "Three valleys", 4, Run, "talheim_to_city", 1, B, 30, 13f, Clear, Light, BonusKind.NearMisses, 8, 0.83f, 3.7f);
            Add("c4.icy", "First snow", 4, Lap, "weissjochring", 1, B, 31, 9f, Rain, Off, BonusKind.Clean, 0, 0.83f, 4.3f);
            Add("c4.out", "Thin air", 4, Run, "weissjoch_down", 1, B, 32, 19f, Clear, Off, BonusKind.WinBy, 20, 0.84f, 3.6f).Led(RivalCatalog.Greta);
            Add("c4.summit", "Where it began", 4, Drift, "pass_hairpins", 1, B, 31, 18f, Clear, Off, BonusKind.DriftPoints, 18000, 0.83f, 1.4f);
            Boss("c4.boss", "Greta Alm", 4, RivalCatalog.Greta, "weissjoch_high", Duel, "nordabfahrt_down", B, 33, 16.5f, Rain, 0.86f, 8.4f);

            // 5. Two shores and the airfield.
            Add("c5.bridge", "Across the water", 5, Run, "meerenge_out", 1, A, 34, 18f, Clear, Light, BonusKind.TopSpeed, 240, 0.82f, 1.5f);
            Add("c5.strip", "Runway one", 5, Drag, "airfield_strip", 1, A, 34, 12f, Clear, Off, BonusKind.PerfectShifts, 4, 0.82f, 0.3f);
            Add("c5.village", "White houses", 5, Run, "yalikoy_out", 1, A, 35, 10f, Clear, Off, BonusKind.Clean, 0, 0.82f, 1.7f);
            Add("c5.apron", "Apron", 5, Drift, "airfield_drift", 1, A, 35, 17f, Clear, Off, BonusKind.DriftPoints, 32000, 0.82f, 0.5f);
            Add("c5.express", "Expressway", 5, Rush, "express_east", 1, A, 36, 7.5f, Hazy, Busy, BonusKind.NearMisses, 24, 0.83f, 2.6f);
            Add("c5.selin", "A polite wave", 5, Duel, "yalikoy_back", 1, A, 36, 19f, Clear, Off, BonusKind.WinBy, 15, 0.83f, 2.8f).Led(RivalCatalog.Selin);
            Add("c5.bahce", "In blossom", 5, Lap, "bahce_ring", 2, A, 37, 11f, Clear, Off, BonusKind.Clean, 0, 0.83f, 3.8f);
            Add("c5.clock", "Garden time", 5, Clock, "bahce_ring", 2, A, 37, 8f, Clear, Off, BonusKind.GoldTime, 0, 0.83f, 3.6f);
            Add("c5.west", "Homeward", 5, Run, "express_west", 1, A, 38, 20f, Clear, Light, BonusKind.TopSpeed, 255, 0.84f, 2.4f);
            Add("c5.shores", "From shore to shore", 5, Run, "kalkgrat_to_yalikoy", 1, A, 39, 16f, Hazy, Light, BonusKind.NearMisses, 10, 0.84f, 3.9f);
            Add("c5.mile", "The long mile", 5, Drag, "airfield_mile", 1, A, 39, 21f, Clear, Off, BonusKind.TopSpeed, 250, 0.84f, 0.5f).Led(RivalCatalog.Rafael);
            Add("c5.out", "Garden party", 5, Out, "bahce_ring", 4, A, 40, 14f, Grey, Off, BonusKind.Clean, 0, 0.85f, 7f);
            Add("c5.storm", "Storm over the strait", 5, Run, "meerenge_back", 1, A, 41, 23f, Rain, Light, BonusKind.WinBy, 20, 0.85f, 1.5f).Led(RivalCatalog.Rafael);
            Add("c5.deck", "Between two towers", 5, Clock, "meerenge_out", 1, A, 40, 6.5f, Clear, Light, BonusKind.GoldTime, 0, 0.84f, 1.5f);
            Boss("c5.boss", "Deniz Aksoy", 5, RivalCatalog.Deniz, "kalkgrat_to_yalikoy", Lap, "bahce_ring", A, 42, 18.5f, Clear, 0.88f, 5.5f);

            // 6. Master.
            Add("c6.city", "Return to neon", 6, Lap, "city_ring", 3, A, 43, 23f, Rain, Off, BonusKind.Clean, 0, 0.85f, 2.9f);
            Add("c6.white", "White lap", 6, Lap, "weissjochring", 1, A, 43, 10f, Clear, Off, BonusKind.WinBy, 20, 0.85f, 4.0f);
            Add("c6.mile", "Terminal speed", 6, Drag, "airfield_mile", 1, S, 44, 6.5f, Clear, Off, BonusKind.TopSpeed, 280, 0.85f, 0.9f).Led(RivalCatalog.Boris);
            Add("c6.garden", "Garden of speed", 6, Lap, "bahce_ring", 3, S, 44, 17f, Clear, Off, BonusKind.Clean, 0, 0.86f, 5f);
            Add("c6.drift", "Master of smoke", 6, Drift, "bahce_drift", 1, A, 45, 15f, Clear, Off, BonusKind.DriftPoints, 45000, 0.86f, 0.9f);
            Add("c6.night", "Red eye", 6, Rush, "express_west", 1, S, 45, 2f, Clear, Busy, BonusKind.NearMisses, 30, 0.86f, 2.3f);
            Add("c6.rafael", "Behind me", 6, Duel, "nordabfahrt_down", 1, S, 46, 18f, Clear, Off, BonusKind.WinBy, 15, 0.87f, 4.2f).Led(RivalCatalog.Rafael);
            Add("c6.clock", "Perfect lap", 6, Clock, "bahce_ring", 1, S, 46, 12f, Clear, Off, BonusKind.GoldTime, 0, 0.87f, 1.7f);
            Add("c6.joch", "All of the mountain", 6, Run, "weissjoch_full", 1, S, 47, 8f, Grey, Off, BonusKind.Clean, 0, 0.87f, 5.1f);
            Add("c6.out", "Last car standing", 6, Out, "bahce_ring", 5, S, 47, 20f, Rain, Off, BonusKind.NoNitro, 0, 0.88f, 8.4f);
            Add("c6.boris", "All of it", 6, Duel, "express_east", 1, S, 48, 22f, Clear, Light, BonusKind.WinBy, 10, 0.88f, 2.3f).Led(RivalCatalog.Boris);
            Add("c6.west", "The western ring", 6, Run, "west_ring", 1, S, 48, 9f, Clear, Light, BonusKind.NearMisses, 15, 0.88f, 12f);
            Add("c6.east", "The eastern ring", 6, Run, "east_ring", 1, S, 49, 16f, Clear, Light, BonusKind.NearMisses, 15, 0.89f, 7.7f);
            Add("c6.stack", "Twenty-eight hairpins", 6, Duel, "weissjoch_low", 1, S, 48, 7f, Clear, Off, BonusKind.WinBy, 15, 0.88f, 3.4f).Led(RivalCatalog.Greta);
            Boss("c6.boss", "Ada Winter", 6, RivalCatalog.Ada, "bahce_ring", Duel, "weissjoch_down", S, 50, 19f, Clear, 0.92f, 5.2f);
        }
    }
}

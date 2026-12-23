namespace Horizon.Game
{
    /// <summary>The courses a room can race on. A room only ever holds one build, so an index is enough.</summary>
    public static class SharedCourses
    {
        public static readonly (string Route, string Name)[] All =
        {
            ("city_ring", "Hochstadt, the ring"),
            ("city_core", "Hochstadt, the centre"),
            ("city_west", "Hochstadt, the west"),
            ("freight_loop", "Hochstadt, freight yard"),
            ("bahce_ring", "Bahçe Ring"),
            ("weissjochring", "Weissjochring"),
            ("seeburg_loop", "Seeburg, the harbour"),
            ("talheim_loop", "Talheim, the village"),
            ("talheim_climb", "Pass road, uphill"),
            ("pass_down", "Pass road, downhill"),
            ("pass_full", "Over the whole pass"),
            ("ebental_out", "Through the Ebental"),
            ("stadtfeld_out", "Stadtfeld road"),
            ("motorway_east", "Motorway, eastbound"),
            ("coast_to_pass", "From the coast to the pass"),
            ("weissjoch_low", "Weissjoch, the climb"),
            ("weissjoch_down", "Weissjoch, the descent"),
            ("nordabfahrt_down", "North descent"),
            ("kalkgrat_out", "Kalkgrat"),
            ("meerenge_out", "Across the strait"),
            ("yalikoy_out", "Yalıköy road"),
            ("express_east", "Expressway"),
            ("talheim_to_city", "From Talheim to Hochstadt"),
            ("kalkgrat_to_yalikoy", "From shore to shore"),
            ("west_ring", "The western ring"),
            ("east_ring", "The eastern ring"),
        };
    }
}

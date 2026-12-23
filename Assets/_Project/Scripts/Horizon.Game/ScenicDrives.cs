namespace Horizon.Game
{
    /// <summary>
    /// Short ways worth driving, each at the hour and under the sky it is best in.
    ///
    /// <para>There is no clock on any of them and nothing to fail. A drive is a start place and a row of names,
    /// every one of which the build looks up.</para>
    /// </summary>
    public static class ScenicDrives
    {
        public readonly struct Drive
        {
            /// <summary>What the save knows it by.</summary>
            public readonly string Id;

            public readonly string Name;
            public readonly string From;
            public readonly float Hours;
            public readonly WeatherPreset Weather;
            public readonly string[] Stops;

            public string Key => "Drive." + Id;

            public Drive(string id, string name, string from, float hours, WeatherPreset weather, params string[] stops)
            {
                Id = id;
                Name = name;
                From = from;
                Hours = hours;
                Weather = weather;
                Stops = stops;
            }
        }

        public static readonly Drive[] All =
        {
            new Drive("Pass", "Sunset over the pass", "Talheim", 17.9f, WeatherPreset.Clear, "Talblick", "Passhöhe"),
            new Drive("Autumn", "Autumn morning", "Ebental", 7.2f, WeatherPreset.Clear, "Auensee", "Ebentalblick"),
            new Drive("City", "City lights", "Autobahn", 21.5f, WeatherPreset.Clear, "Hochstadt"),
            new Drive("Rain", "Rain on the coast", "Seeburg", 16.5f, WeatherPreset.Rain, "Seeburger Bucht"),
            new Drive("Strait", "Across the strait", "Küstenstraße", 9f, WeatherPreset.Hazy,
                "Köprü Bakışı", "Yalıköy"),
            new Drive("Snow", "Down from the snow", "Weissjoch", 9f, WeatherPreset.Overcast, "Waldkanzel"),
            new Drive("Blossom", "Blossom lap", "Bahçe Ring", 10f, WeatherPreset.Clear,
                "Kiraz Bahçesi", "Sekizinci Viraj", "Kiraz Bakışı", "Bahçe Ring"),
            new Drive("Dusk", "Dusk in the fields", "Stadtfeld", 18.6f, WeatherPreset.Hazy, "Hochstadt"),
        };
    }
}

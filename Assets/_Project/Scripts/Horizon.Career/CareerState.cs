using System.Collections.Generic;

namespace Horizon.Career
{
    /// <summary>One car the player owns, with everything that has been done to it.</summary>
    public sealed class OwnedCar
    {
        public const int Setups = 3;

        /// <summary>Final drive, spring rate, ride height, brake balance, downforce, nitro character.</summary>
        public const int Sliders = 6;

        public int Body;
        public int Paint;
        public int Rim;
        public int Cabin;

        /// <summary>A colour mixed by hand, as 0xRRGGBB, or -1 for the palette's own.</summary>
        public int Custom = -1;

        /// <summary>The stage fitted of each part, and beside it the best one that has been bought.</summary>
        public readonly int[] Fitted = new int[PartCatalog.Kinds];
        public readonly int[] Bought = new int[PartCatalog.Kinds];

        public readonly int[] Look = new int[LookCatalog.Kinds];

        /// <summary>Three palette indices for the vinyl.</summary>
        public readonly int[] VinylColours = { 1, 5, 3 };

        /// <summary>What has been bought to look at, as kind * 100 + index.</summary>
        public readonly HashSet<int> LookBought = new HashSet<int>();

        public string Plate = string.Empty;

        public int Setup;

        /// <summary>Each from -1 to 1, nought being how the works sent it.</summary>
        public readonly float[,] Tune = new float[Setups, Sliders];

        public int Style
        {
            get
            {
                int style = Rim > 0 ? 4 : 0;
                style += Custom >= 0 ? 3 : 0;
                for (int i = 0; i < Look.Length; i++)
                {
                    style += LookCatalog.StyleOf((LookKind)i, Look[i]);
                }

                return System.Math.Min(100, style);
            }
        }

        public bool HasLook(LookKind kind, int index) => index == 0 || LookBought.Contains((int)kind * 100 + index);

        public Dictionary<string, object> Write()
        {
            var tune = new List<object>();
            foreach (float value in Tune)
            {
                tune.Add(value);
            }

            var looks = new List<int>(LookBought);
            looks.Sort();
            return new Dictionary<string, object>
            {
                ["body"] = Body, ["paint"] = Paint, ["rim"] = Rim, ["cabin"] = Cabin, ["custom"] = Custom,
                ["fitted"] = Fitted, ["bought"] = Bought, ["look"] = Look, ["vinylColours"] = VinylColours,
                ["looks"] = looks, ["plate"] = Plate, ["setup"] = Setup, ["tune"] = tune,
            };
        }

        public static OwnedCar Read(Dictionary<string, object> map)
        {
            int body = Json.Int(map, "body", -1);
            if (map == null || body < 0 || body >= CarCatalog.All.Length)
            {
                return null;
            }

            var car = new OwnedCar
            {
                Body = body,
                Paint = System.Math.Max(0, Json.Int(map, "paint")),
                Rim = System.Math.Max(0, Json.Int(map, "rim")),
                Cabin = System.Math.Max(0, Json.Int(map, "cabin")),
                Custom = Json.Int(map, "custom", -1),
                Plate = Json.Text(map, "plate"),
                Setup = Clamp(Json.Int(map, "setup"), 0, Setups - 1),
            };
            Fill(car.Bought, Json.List(map, "bought"), PartCatalog.Unique);
            Fill(car.Fitted, Json.List(map, "fitted"), PartCatalog.Unique);
            Fill(car.Look, Json.List(map, "look"), 99);
            Fill(car.VinylColours, Json.List(map, "vinylColours"), 99);
            for (int i = 0; i < car.Look.Length; i++)
            {
                if (car.Look[i] >= LookCatalog.CountOf((LookKind)i))
                {
                    car.Look[i] = 0;
                }
            }

            foreach (object look in Json.List(map, "looks"))
            {
                if (look is double d)
                {
                    car.LookBought.Add((int)d);
                }
            }

            List<object> tune = Json.List(map, "tune");
            for (int i = 0; i < tune.Count && i < Setups * Sliders; i++)
            {
                if (tune[i] is double d && d >= -1d && d <= 1d)
                {
                    car.Tune[i / Sliders, i % Sliders] = (float)d;
                }
            }

            return car;
        }

        private static void Fill(int[] into, List<object> from, int most)
        {
            for (int i = 0; i < into.Length && i < from.Count; i++)
            {
                if (from[i] is double d)
                {
                    into[i] = Clamp((int)d, 0, most);
                }
            }
        }

        private static int Clamp(int value, int least, int most) =>
            value < least ? least : value > most ? most : value;
    }

    /// <summary>Everything a career is. What it means is <see cref="CareerRules"/>' business.</summary>
    public sealed class CareerState
    {
        public const int CurrentVersion = 1;

        public int Reputation;
        public int Credits;

        /// <summary>False until the first car has been chosen.</summary>
        public bool Begun;

        /// <summary>Body index of the car being driven.</summary>
        public int Driving = -1;

        /// <summary>How far the first ten minutes have been shown.</summary>
        public int Lesson;

        public readonly List<OwnedCar> Cars = new List<OwnedCar>();

        /// <summary>Bit 0 reached the goal, bit 1 won, bit 2 the bonus. Per event.</summary>
        public readonly Dictionary<string, int> Stars = new Dictionary<string, int>();

        /// <summary>Best seconds, or points for a drift, per event and per spot of the open world.</summary>
        public readonly Dictionary<string, float> Best = new Dictionary<string, float>();

        /// <summary>Gifts and one-off payments already given, so nothing pays twice.</summary>
        public readonly HashSet<string> Given = new HashSet<string>();

        public readonly HashSet<int> UniqueParts = new HashSet<int>();
        public readonly HashSet<int> BossPaints = new HashSet<int>();

        public int Races;
        public int Wins;
        public int LevelShown = 1;

        public int Level => LevelCurve.LevelOf(Reputation);

        public OwnedCar CarOf(int body)
        {
            foreach (OwnedCar car in Cars)
            {
                if (car.Body == body)
                {
                    return car;
                }
            }

            return null;
        }

        public OwnedCar Current => CarOf(Driving);

        public int StarsOf(string id)
        {
            Stars.TryGetValue(id, out int bits);
            return (bits & 1) + (bits >> 1 & 1) + (bits >> 2 & 1);
        }

        public bool Beaten(string id) => Stars.TryGetValue(id, out int bits) && (bits & 2) != 0;

        public string Write()
        {
            var cars = new List<object>();
            foreach (OwnedCar car in Cars)
            {
                cars.Add(car.Write());
            }

            var stars = new Dictionary<string, object>();
            foreach (KeyValuePair<string, int> pair in Stars)
            {
                stars[pair.Key] = pair.Value;
            }

            var best = new Dictionary<string, object>();
            foreach (KeyValuePair<string, float> pair in Best)
            {
                best[pair.Key] = pair.Value;
            }

            return Json.Write(new Dictionary<string, object>
            {
                ["version"] = CurrentVersion, ["begun"] = Begun ? 1 : 0, ["reputation"] = Reputation,
                ["credits"] = Credits, ["driving"] = Driving, ["lesson"] = Lesson, ["races"] = Races,
                ["wins"] = Wins, ["levelShown"] = LevelShown, ["cars"] = cars, ["stars"] = stars,
                ["best"] = best, ["given"] = Given, ["unique"] = UniqueParts, ["bossPaints"] = BossPaints,
            });
        }

        /// <summary>Null for anything that is not a whole career, including one written by a later game.</summary>
        public static CareerState Read(string text)
        {
            Dictionary<string, object> map = Json.ReadObject(text);
            int version = Json.Int(map, "version", -1);
            if (map == null || version < 1 || version > CurrentVersion)
            {
                return null;
            }

            var state = new CareerState
            {
                Begun = Json.Int(map, "begun") != 0,
                Reputation = System.Math.Max(0, Json.Int(map, "reputation")),
                Credits = System.Math.Max(0, Json.Int(map, "credits")),
                Driving = Json.Int(map, "driving", -1),
                Lesson = Json.Int(map, "lesson"),
                Races = Json.Int(map, "races"),
                Wins = Json.Int(map, "wins"),
                LevelShown = System.Math.Max(1, Json.Int(map, "levelShown", 1)),
            };

            foreach (object item in Json.List(map, "cars"))
            {
                OwnedCar car = OwnedCar.Read(item as Dictionary<string, object>);
                if (car != null && state.CarOf(car.Body) == null)
                {
                    state.Cars.Add(car);
                }
            }

            foreach (KeyValuePair<string, object> pair in Json.Map(map, "stars"))
            {
                if (pair.Value is double d)
                {
                    state.Stars[pair.Key] = (int)d & 7;
                }
            }

            foreach (KeyValuePair<string, object> pair in Json.Map(map, "best"))
            {
                if (pair.Value is double d)
                {
                    state.Best[pair.Key] = (float)d;
                }
            }

            foreach (object item in Json.List(map, "given"))
            {
                if (item is string s)
                {
                    state.Given.Add(s);
                }
            }

            Gather(state.UniqueParts, Json.List(map, "unique"));
            Gather(state.BossPaints, Json.List(map, "bossPaints"));

            if (state.Cars.Count == 0)
            {
                state.Begun = false;
                state.Driving = -1;
            }
            else if (state.Current == null)
            {
                state.Driving = state.Cars[0].Body;
            }

            return state;
        }

        private static void Gather(HashSet<int> into, List<object> from)
        {
            foreach (object item in from)
            {
                if (item is double d)
                {
                    into.Add((int)d);
                }
            }
        }
    }
}

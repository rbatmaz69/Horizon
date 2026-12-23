using Horizon.Career;
using Horizon.Vehicle;

namespace Horizon.Racing
{
    /// <summary>
    /// What a rival has done to their car. Drawn from a seed, so the same rival turns up in the same car, and
    /// from how far up the ladder the race is: nobody in Talheim has a double-decked wing.
    /// </summary>
    public static class RivalLook
    {
        /// <param name="amount">Nought is a car from the works, one is everything there is.</param>
        public static CarLook Of(int seed, float amount, string plate)
        {
            var dice = new System.Random(seed * 7919 + 13);
            var look = new CarLook { Plate = plate };
            for (int kind = 0; kind < CarLook.Kinds; kind++)
            {
                double roll = dice.NextDouble();
                double which = dice.NextDouble();
                // Bodywork comes first, then a vinyl. What glows and what is chromed is for the few.
                float chance = kind == (int)LookKind.Finish || kind == (int)LookKind.Neon ? amount * 0.7f
                    : kind == (int)LookKind.Vinyl ? amount * 1.1f
                    : kind == (int)LookKind.Scoop ? amount * 0.35f
                    : amount * 1.25f;
                int most = LookCatalog.CountOf((LookKind)kind) - 1;
                int reach = kind == (int)LookKind.Vinyl || kind == (int)LookKind.Neon
                    ? most
                    : System.Math.Max(1, (int)System.Math.Ceiling(most * System.Math.Min(1f, amount * 1.2f)));
                look.Of[kind] = roll < chance ? 1 + (int)(which * reach) : 0;
            }

            for (int i = 0; i < look.VinylColours.Length; i++)
            {
                look.VinylColours[i] = dice.Next(CarLook.Swatches.Length);
            }

            if (look.VinylColours[1] == look.VinylColours[0])
            {
                look.VinylColours[1] = (look.VinylColours[0] + 5) % CarLook.Swatches.Length;
            }

            return look;
        }
    }
}

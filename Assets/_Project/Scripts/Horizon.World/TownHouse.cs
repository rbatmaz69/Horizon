using UnityEngine;

namespace Horizon.World
{
    /// <summary>
    /// Where on its plot a building stands and how much of it. Worked out once from the plot, and read by
    /// the mesh and by the collision box, so the wall you see is the wall you hit.
    /// </summary>
    public readonly struct BuildingFootprint
    {
        public readonly float HalfWidth;
        public readonly float HalfDepth;
        public readonly float Height;

        /// <summary>How far towards the street from the middle of the plot.</summary>
        public readonly float Forward;

        public BuildingFootprint(float halfWidth, float halfDepth, float height, float forward)
        {
            HalfWidth = halfWidth;
            HalfDepth = halfDepth;
            Height = height;
            Forward = forward;
        }

        public float Front => Forward + HalfDepth;
    }

    /// <summary>Which recipe a plot gets: the town decides the style, the plot's own width decides the rest.</summary>
    public static class TownHouse
    {
        /// <summary>
        /// Narrow frontage is an old street, where houses stand shoulder to shoulder on the pavement with
        /// a shop under them. Wide frontage is a housing street, where they stand in a garden.
        /// </summary>
        public static bool IsInTown(float plotHalfWidth) => plotHalfWidth < 6f;

        public static BuildingFootprint Measure(BuildingStyle style, TownPlotKind kind, uint seed,
            float plotHalfWidth, float plotHalfDepth)
        {
            // A stream of its own, so a recipe that draws one number more does not move its own walls.
            var random = new PlantRandom(seed ^ 0x5bd1e995u);
            float a = random.Range(0f, 1f);
            float b = random.Range(0f, 1f);
            float c = random.Range(0f, 1f);

            if (kind == TownPlotKind.Tower)
            {
                // Squared and read upwards: most towers middling and a few that own the skyline.
                float tall = 1f - a * a;
                return new BuildingFootprint(Mathf.Lerp(9.5f, 13f, b), Mathf.Lerp(9f, 11.5f, c),
                    Mathf.Round(Mathf.Lerp(8f, 26f, tall)) * CityMeshes.Storey + 6f, 0f);
            }

            if (kind == TownPlotKind.Block)
            {
                int storeys = a < 0.35f ? 6 : a < 0.7f ? 5 : 4;
                if (style == BuildingStyle.Hanse)
                {
                    storeys -= 2;
                }

                float half = style == BuildingStyle.Hanse
                    ? Mathf.Min(plotHalfWidth * 0.98f, 12f)
                    : Mathf.Lerp(12.4f, 13f, b);
                return new BuildingFootprint(half, Mathf.Lerp(7.4f, 9.2f, c), 4.4f + (storeys - 1) * CityMeshes.Storey, 0f);
            }

            bool inTown = IsInTown(plotHalfWidth);
            switch (style)
            {
                case BuildingStyle.Hanse:
                    return inTown
                        ? Forwards(plotHalfWidth * 0.99f, Mathf.Lerp(5.2f, 6.2f, b), a < 0.5f ? 6.3f : 9.1f, plotHalfDepth, 1.4f)
                        : new BuildingFootprint(Mathf.Lerp(5.4f, 6.6f, a), Mathf.Lerp(4.2f, 5f, b), 5.9f, 0f);

                case BuildingStyle.City:
                    return inTown
                        ? Forwards(plotHalfWidth * 1.06f, Mathf.Lerp(5.6f, 6.4f, b), a < 0.45f ? 11.2f : 14.4f, plotHalfDepth, 1.2f)
                        : new BuildingFootprint(Mathf.Lerp(5.2f, 6.4f, a), Mathf.Lerp(4.4f, 5.2f, b), 6.2f, 0f);

                case BuildingStyle.Aegean:
                    return inTown
                        ? Forwards(plotHalfWidth * 0.98f, Mathf.Lerp(4.8f, 5.6f, b), a < 0.6f ? 6.2f : 9.2f, plotHalfDepth, 1.4f)
                        : new BuildingFootprint(Mathf.Lerp(4.8f, 6.2f, a), Mathf.Lerp(4.2f, 5f, b), 6.2f, 0f);

                default:
                    return new BuildingFootprint(5.6f, 4.8f, 6f, 0f);
            }
        }

        private static BuildingFootprint Forwards(float w, float d, float height, float plotHalfDepth, float back)
        {
            return new BuildingFootprint(w, d, height, Mathf.Max(0f, plotHalfDepth - back - d));
        }

        public static void Add(VegetationMeshBuffer buffer, BuildingStyle style, in PlantPlacement place,
            float plotHalfWidth, float plotHalfDepth, float litChance)
        {
            BuildingFootprint foot = Measure(style, TownPlotKind.House, place.Seed, plotHalfWidth, plotHalfDepth);
            bool inTown = IsInTown(plotHalfWidth);
            switch (style)
            {
                case BuildingStyle.Chalet:
                    ChaletMeshes.AddChalet(buffer, place, litChance);
                    break;
                case BuildingStyle.Hanse:
                    if (inTown)
                    {
                        HanseMeshes.AddTownHouse(buffer, place, foot, litChance);
                    }
                    else
                    {
                        HanseMeshes.AddVilla(buffer, place, foot, litChance);
                    }

                    break;
                case BuildingStyle.City:
                    if (inTown)
                    {
                        CityMeshes.AddTownHouse(buffer, place, foot, litChance);
                    }
                    else
                    {
                        CityMeshes.AddVilla(buffer, place, foot, litChance);
                    }

                    break;
                case BuildingStyle.Aegean:
                    if (inTown)
                    {
                        AegeanMeshes.AddBayHouse(buffer, place, foot, litChance);
                    }
                    else
                    {
                        AegeanMeshes.AddCubeHouse(buffer, place, foot, litChance);
                    }

                    break;
                default:
                    BuildingMeshes.AddHouse(buffer, place, litChance);
                    break;
            }
        }
    }
}

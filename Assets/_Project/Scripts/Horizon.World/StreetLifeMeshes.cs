using UnityEngine;
using B = Horizon.World.BuildingMeshes;

namespace Horizon.World
{
    /// <summary>
    /// What stands on a pavement when people live behind it. Everything rides in the town tile's own
    /// buffer, so all of it together is triangles and never a draw call.
    ///
    /// <para>Two places to put it, and both already exist: in front of a house that stands on the street,
    /// and beside a street lamp, which knows where the footway is and which way the road lies.</para>
    /// </summary>
    public static class StreetLifeMeshes
    {
        /// <summary>
        /// How high the paving stands over the ground at the middle of its plot. The ground between a house
        /// and its street is not quite level, and at three centimetres half the paving was under the grass.
        /// </summary>
        internal const float Paving = 0.16f;

        private static readonly int[] Cloth = { B.RedSubmesh, B.GreenSubmesh, B.BlueSubmesh, B.YellowSubmesh };

        /// <summary>
        /// Paving from the house to the footway. The planner leaves a strip of a couple of metres there, and
        /// it was grass: a row of cafés stood on a lawn in the middle of the city.
        /// </summary>
        public static void AddForecourt(VegetationMeshBuffer buffer, in PlantPlacement place, float plotHalfWidth, float front,
            float plotHalfDepth, BuildingStyle style)
        {
            // A plot is 0.88 of its spacing, and the paving is one surface from house to house.
            float w = plotHalfWidth / 0.88f + 0.05f;

            // The setbacks of TownPlanner's quarter table, told apart by the spacing beside them there:
            // Commercial, OldTown and Market. A paving slab a little short of the kerb is a verge, and one
            // that is long is under the footway.
            float strip = plotHalfWidth > 6f ? 2.5f : plotHalfWidth > 5f ? 4.5f : 3f;
            float to = plotHalfDepth + strip;
            if (to - front > 0.4f)
            {
                BuildingKit.Box(buffer, place, style == BuildingStyle.City ? B.ConcreteSubmesh : B.StoneSubmesh,
                    0f, -0.9f, (front + to) * 0.5f - 0.1f, w, 0.9f + Paving, (to - front) * 0.5f + 0.1f);
            }
        }

        /// <param name="front">How far the house's own front stands from the middle of its plot.</param>
        public static void AddFrontage(VegetationMeshBuffer buffer, in PlantPlacement plot, float halfWidth, float front,
            BuildingStyle style, TownStats stats)
        {
            var place = new PlantPlacement(plot.Position + plot.Up * Paving, plot.Up,
                Mathf.Atan2(plot.Forward.x, plot.Forward.z), plot.Scale, plot.Seed);

            // Its own stream, so nothing drawn here moves anything that was drawn before.
            var random = new PlantRandom(place.Seed ^ 0x2545f491u);
            float pick = random.Range(0f, 1f);
            if (pick < 0.34f)
            {
                int cloth = Cloth[(int)((place.Seed >> 11) % 4)];
                int tables = halfWidth > 8f ? 3 : 1;
                for (int i = 0; i < tables; i++)
                {
                    float x = tables == 1 ? random.Range(-0.5f, 0.5f) * halfWidth : (i - 1) * 3f + random.Range(-0.3f, 0.3f);
                    stats.Figures += Table(buffer, place, x, front + 1.55f, cloth, i != 1, ref random);
                }

                stats.Cafes++;
            }
            else if (pick < 0.62f)
            {
                for (int i = -1; i <= 1; i += 2)
                {
                    Planter(buffer, place, i * halfWidth * 0.8f, front + 0.55f, style, ref random);
                }
            }
            else if (pick < 0.76f)
            {
                Bicycle(buffer, place, random.Range(-0.6f, 0.6f) * halfWidth, front + 0.45f, Cloth[(int)((place.Seed >> 13) % 4)]);
                Bicycle(buffer, place, random.Range(-0.6f, 0.6f) * halfWidth, front + 0.85f, B.BlackSubmesh);
            }

            // A board on the pavement, with a shape on it.
            if (random.Chance(0.3f))
            {
                float x = random.Range(-0.7f, 0.7f) * halfWidth;
                BuildingKit.Taper(buffer, place, B.BlackSubmesh, x, front + 2.3f, 0.3f, 0.24f, -0.05f, 0.3f, 0.03f, 0.95f, B.TimberSubmesh);
            }
        }

        /// <summary>A tree in its bed on one side of a lamp, and something to sit on at the other.</summary>
        public static void AddBesideLamp(VegetationMeshBuffer buffer, in PlantPlacement lamp, BuildingStyle style, TownStats stats)
        {
            if (style == BuildingStyle.Plain || style == BuildingStyle.Chalet)
            {
                return;
            }

            var random = new PlantRandom(lamp.Seed ^ 0x2545f491u);
            float side = random.Chance(0.5f) ? 1f : -1f;
            if (random.Chance(style == BuildingStyle.City ? 0.8f : 0.5f))
            {
                Tree(buffer, lamp, side * 5.2f, -0.15f, style, ref random);
                stats.StreetTrees++;
            }

            float pick = random.Range(0f, 1f);
            if (pick < 0.10f && style == BuildingStyle.City)
            {
                Shelter(buffer, lamp, -side * 4.6f, -0.55f, ref random, stats);
                stats.Shelters++;
            }
            else if (pick < 0.5f)
            {
                Bench(buffer, lamp, -side * 2.6f, -0.5f);
                Bin(buffer, lamp, -side * 4.1f, -0.45f);
                stats.Benches++;
            }
            else if (pick < 0.6f)
            {
                Post(buffer, lamp, -side * 2.4f, 0f, style);
            }
        }

        private static int Table(VegetationMeshBuffer buffer, in PlantPlacement p, float x, float z, int cloth, bool parasol,
            ref PlantRandom random)
        {
            BuildingKit.Drum(buffer, p, B.WhiteSubmesh, 8, x, z, 0.44f, 0.44f, 0.70f, 0.75f);
            BuildingKit.Box(buffer, p, B.BlackSubmesh, x, -0.1f, z, 0.035f, 0.82f, 0.035f);
            for (int i = -1; i <= 1; i += 2)
            {
                float cx = x + i * 0.78f;
                BuildingKit.Box(buffer, p, B.TimberPaleSubmesh, cx, 0.42f, z, 0.21f, 0.05f, 0.21f);
                BuildingKit.Box(buffer, p, B.TimberPaleSubmesh, cx + i * 0.2f, 0.45f, z, 0.025f, 0.46f, 0.21f);
                BuildingKit.Box(buffer, p, B.BlackSubmesh, cx - i * 0.17f, -0.1f, z, 0.02f, 0.53f, 0.18f);
                BuildingKit.Box(buffer, p, B.BlackSubmesh, cx + i * 0.19f, -0.1f, z, 0.02f, 0.53f, 0.18f);
            }

            if (parasol)
            {
                BuildingKit.Box(buffer, p, B.TimberPaleSubmesh, x, 0.7f, z, 0.03f, 1.85f, 0.03f);
                const int sides = 8;
                for (int i = 0; i < sides; i++)
                {
                    float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                    Vector3 top = p.ToWorld(x, 2.75f, z);
                    Vector3 a = p.ToWorld(x + Mathf.Cos(a0) * 1.45f, 2.25f, z + Mathf.Sin(a0) * 1.45f);
                    Vector3 b = p.ToWorld(x + Mathf.Cos(a1) * 1.45f, 2.25f, z + Mathf.Sin(a1) * 1.45f);
                    int slot = (i & 1) == 0 ? cloth : B.WhiteSubmesh;
                    buffer.AddTriangleFacing(slot, b, a, top, p.Up);
                    int mark = buffer.VertexCount;
                    buffer.AddTriangleFacing(slot, a, b, top, -p.Up);
                    buffer.Occlude(mark, 0.6f);
                }
            }

            if (!random.Chance(0.45f))
            {
                return 0;
            }

            FigureMeshes.AddFigure(buffer, p, x + random.Range(-0.5f, 0.5f), z - 0.95f, random.Range(-0.5f, 0.5f),
                Cloth[(int)random.Range(0f, 3.99f)], B.TrimSubmesh, ref random);
            return 1;
        }

        private static void Planter(VegetationMeshBuffer buffer, in PlantPlacement p, float x, float z, BuildingStyle style,
            ref PlantRandom random)
        {
            int pot = style == BuildingStyle.Aegean ? B.RoofSubmesh(0) : B.ConcreteSubmesh;
            BuildingKit.Taper(buffer, p, pot, x, z, 0.3f, 0.3f, -0.15f, 0.38f, 0.38f, 0.55f, B.TimberSubmesh);
            if (random.Chance(0.5f))
            {
                BuildingKit.Box(buffer, p, B.TimberSubmesh, x, 0.5f, z, 0.03f, 0.5f, 0.03f);
                Crown(buffer, p, x, 1.3f, z, 0.42f, ref random);
            }
            else
            {
                Crown(buffer, p, x, 0.75f, z, 0.45f, ref random);
                BuildingKit.Drum(buffer, p, B.BloomPaleSubmesh, 5, x, z, 0.3f, 0.12f, 0.98f, 1.12f);
            }
        }

        private static void Crown(VegetationMeshBuffer buffer, in PlantPlacement p, float x, float y, float z, float r, ref PlantRandom random)
        {
            float turn = random.Range(0f, 1f);
            BuildingKit.Drum(buffer, p, B.GardenSubmesh, 6, x, z, r * 0.6f, r, y - r * 0.85f, y - r * 0.1f, 0.72f, -1, turn);
            BuildingKit.Drum(buffer, p, B.GardenSubmesh, 6, x, z, r, r * 0.72f, y - r * 0.1f, y + r * 0.5f, 0.92f, -1, turn);
            BuildingKit.Drum(buffer, p, B.GardenSubmesh, 6, x, z, r * 0.72f, 0f, y + r * 0.5f, y + r * 0.95f, 1f, -1, turn);
        }

        internal static void Tree(VegetationMeshBuffer buffer, in PlantPlacement p, float x, float z, BuildingStyle style,
            ref PlantRandom random)
        {
            BuildingKit.Box(buffer, p, B.StoneSubmesh, x, -0.4f, z, 0.78f, 0.5f, 0.62f);
            BuildingKit.Box(buffer, p, B.TimberSubmesh, x, 0.05f, z, 0.68f, 0.07f, 0.52f);
            float height = random.Range(2.3f, 2.9f);
            BuildingKit.Drum(buffer, p, B.TimberSubmesh, 5, x, z, 0.15f, 0.09f, 0f, height + 0.4f);
            float r = style == BuildingStyle.Aegean ? 1.0f : random.Range(1.25f, 1.6f);
            int mark = buffer.VertexCount;
            Crown(buffer, p, x, height + r * 0.75f, z, r, ref random);
            Crown(buffer, p, x + r * 0.55f, height + r * 0.45f, z + 0.25f, r * 0.62f, ref random);
            Crown(buffer, p, x - r * 0.5f, height + r * 0.6f, z - 0.3f, r * 0.58f, ref random);
            buffer.ApplySway(mark, 0.25f);

            // The guard round a young trunk.
            for (int i = 0; i < 4; i++)
            {
                float a = (i + 0.5f) * Mathf.PI * 0.5f;
                BuildingKit.Box(buffer, p, B.BlackSubmesh, x + Mathf.Cos(a) * 0.3f, 0.1f, z + Mathf.Sin(a) * 0.3f, 0.025f, 1.35f, 0.025f);
            }

            BuildingKit.Drum(buffer, p, B.BlackSubmesh, 4, x, z, 0.32f, 0.32f, 1.38f, 1.44f);
        }

        internal static void Bench(VegetationMeshBuffer buffer, in PlantPlacement p, float x, float z)
        {
            for (int i = 0; i < 3; i++)
            {
                BuildingKit.Box(buffer, p, B.TimberPaleSubmesh, x, 0.42f, z - 0.17f + i * 0.17f, 0.85f, 0.045f, 0.07f);
            }

            BuildingKit.Box(buffer, p, B.TimberPaleSubmesh, x, 0.62f, z - 0.27f, 0.85f, 0.1f, 0.025f);
            BuildingKit.Box(buffer, p, B.TimberPaleSubmesh, x, 0.78f, z - 0.29f, 0.85f, 0.1f, 0.025f);
            for (int i = -1; i <= 1; i += 2)
            {
                BuildingKit.Box(buffer, p, B.BlackSubmesh, x + i * 0.65f, -0.05f, z, 0.03f, 0.48f, 0.22f);
                BuildingKit.Box(buffer, p, B.BlackSubmesh, x + i * 0.65f, 0.4f, z - 0.26f, 0.03f, 0.5f, 0.025f);
            }
        }

        private static void Bin(VegetationMeshBuffer buffer, in PlantPlacement p, float x, float z)
        {
            BuildingKit.Drum(buffer, p, B.GreenSubmesh, 7, x, z, 0.2f, 0.24f, -0.05f, 0.8f);
            BuildingKit.Drum(buffer, p, B.BlackSubmesh, 7, x, z, 0.27f, 0.18f, 0.8f, 0.92f);
        }

        /// <summary>A letter box in the city, a lifebelt by the sea.</summary>
        private static void Post(VegetationMeshBuffer buffer, in PlantPlacement p, float x, float z, BuildingStyle style)
        {
            if (style == BuildingStyle.City)
            {
                BuildingKit.Box(buffer, p, B.BlackSubmesh, x, -0.05f, z, 0.06f, 0.75f, 0.06f);
                BuildingKit.Box(buffer, p, B.YellowSubmesh, x, 0.65f, z, 0.3f, 0.62f, 0.2f);
                BuildingKit.Taper(buffer, p, B.YellowSubmesh, x, z, 0.32f, 0.22f, 1.27f, 0.32f, 0.03f, 1.42f);
                BuildingKit.Box(buffer, p, B.BlackSubmesh, x, 1.1f, z + 0.2f, 0.2f, 0.04f, 0.01f);
                return;
            }

            BuildingKit.Box(buffer, p, B.WhiteSubmesh, x, -0.05f, z, 0.06f, 1.7f, 0.06f);
            const int sides = 10;
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 At(in PlantPlacement q, float a, float r) => q.ToWorld(x + Mathf.Cos(a) * r, 1.25f + Mathf.Sin(a) * r, z + 0.09f);
                buffer.AddQuadFacing(i % 5 < 3 ? B.RedSubmesh : B.WhiteSubmesh, At(p, a0, 0.2f), At(p, a0, 0.36f), At(p, a1, 0.36f), At(p, a1, 0.2f), p.Forward);
            }
        }

        private static void Shelter(VegetationMeshBuffer buffer, in PlantPlacement p, float x, float z, ref PlantRandom random, TownStats stats)
        {
            BuildingKit.Box(buffer, p, B.SteelSubmesh, x, 2.3f, z + 0.25f, 1.9f, 0.1f, 0.8f);
            for (int i = -1; i <= 1; i += 2)
            {
                BuildingKit.Box(buffer, p, B.SteelSubmesh, x + i * 1.8f, -0.1f, z - 0.4f, 0.05f, 2.4f, 0.05f);
            }

            // Glass seen from both sides, and an illuminated panel at one end.
            BuildingKit.Box(buffer, p, B.WindowDarkSubmesh, x, 0.35f, z - 0.42f, 1.72f, 1.85f, 0.02f);
            BuildingKit.Box(buffer, p, B.BlackSubmesh, x + 1.85f, 0.2f, z + 0.1f, 0.09f, 1.95f, 0.5f);
            for (int side = 1; side <= 3; side += 2)
            {
                var panel = new Facade(buffer, p, side, x + 1.85f, z + 0.1f, 0.09f, 0.5f);
                panel.Pane(B.WindowLitSubmesh, -0.42f, 0.32f, 0.42f, 2.05f, 0.02f);
            }

            BuildingKit.Box(buffer, p, B.TimberPaleSubmesh, x - 0.2f, 0.42f, z - 0.2f, 1.2f, 0.06f, 0.18f);
            BuildingKit.Box(buffer, p, B.SteelSubmesh, x - 2.6f, -0.1f, z + 0.5f, 0.035f, 2.6f, 0.035f);
            BuildingKit.Box(buffer, p, B.YellowSubmesh, x - 2.6f, 2.15f, z + 0.5f, 0.3f, 0.42f, 0.03f);
            FigureMeshes.AddFigure(buffer, p, x + random.Range(-0.9f, 0.9f), z + 0.45f, random.Range(-0.6f, 0.6f),
                Cloth[(int)random.Range(0f, 3.99f)], B.TrimSubmesh, ref random);
            stats.Figures++;
        }

        private static void Bicycle(VegetationMeshBuffer buffer, in PlantPlacement p, float x, float z, int paint)
        {
            const int sides = 8;
            for (int wheel = -1; wheel <= 1; wheel += 2)
            {
                float cx = x + wheel * 0.52f;
                for (int i = 0; i < sides; i++)
                {
                    float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                    Vector3 o0 = p.ToWorld(cx + Mathf.Cos(a0) * 0.34f, 0.34f + Mathf.Sin(a0) * 0.34f, z), o1 = p.ToWorld(cx + Mathf.Cos(a1) * 0.34f, 0.34f + Mathf.Sin(a1) * 0.34f, z);
                    Vector3 n0 = p.ToWorld(cx + Mathf.Cos(a0) * 0.28f, 0.34f + Mathf.Sin(a0) * 0.28f, z), n1 = p.ToWorld(cx + Mathf.Cos(a1) * 0.28f, 0.34f + Mathf.Sin(a1) * 0.28f, z);
                    buffer.AddDoubleSided(B.BlackSubmesh, o0, o1, n1);
                    buffer.AddDoubleSided(B.BlackSubmesh, o0, n1, n0);
                }
            }

            var frame = new Facade(buffer, p, 0, x, z, 0.5f, 0.02f);
            var back = new Facade(buffer, p, 2, x, z, 0.5f, 0.02f);
            Vector2[] a = { new Vector2(-0.52f, 0.34f), new Vector2(0f, 0.32f), new Vector2(-0.16f, 0.78f), new Vector2(-0.16f, 0.78f), new Vector2(0.38f, 0.82f) };
            Vector2[] b = { new Vector2(-0.16f, 0.78f), new Vector2(-0.18f, 0.92f), new Vector2(0.38f, 0.78f), new Vector2(0f, 0.32f), new Vector2(0.52f, 0.34f) };
            for (int i = 0; i < a.Length; i++)
            {
                frame.Brace(paint, a[i], b[i], 0.025f, 0f);
                back.Brace(paint, new Vector2(-a[i].x, a[i].y), new Vector2(-b[i].x, b[i].y), 0.025f, 0f);
            }

            BuildingKit.Box(buffer, p, B.BlackSubmesh, x - 0.18f, 0.92f, z, 0.13f, 0.05f, 0.07f);
            BuildingKit.Box(buffer, p, B.BlackSubmesh, x + 0.38f, 0.96f, z, 0.03f, 0.04f, 0.26f);
        }
    }
}

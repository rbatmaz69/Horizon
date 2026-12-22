using UnityEngine;
using B = Horizon.World.BuildingMeshes;

namespace Horizon.World
{
    /// <summary>
    /// The four buildings Hochstadt is known by. A driver turning a corner should be able to say which way
    /// they are facing from one of them: the television tower over everything, the minster at the end of
    /// its square, the station at the gate, and the one skyscraper that is not like the others.
    /// </summary>
    public static class CityLandmarkMeshes
    {
        public const float TelevisionTowerHeight = 168f;
        public const float HorizonTowerHeight = 142f;

        /// <summary>A white needle, a glass basket two thirds of the way up, and a striped aerial.</summary>
        public static void AddTelevisionTower(VegetationMeshBuffer buffer, in PlantPlacement p, ref PlantRandom random)
        {
            BuildingKit.Drum(buffer, p, B.StoneSubmesh, 16, 0f, 0f, 13f, 13f, -1.5f, 0.5f);
            BuildingKit.Drum(buffer, p, B.WhiteSubmesh, 16, 0f, 0f, 10.5f, 11.5f, 4.6f, 5.4f);
            Glazed(buffer, p, 16, 9.4f, 0.5f, 4.6f, 0.9f, ref random);

            // The shaft, in four lifts that each lean in a little less than the last.
            float[] height = { 5.4f, 22f, 48f, 78f, 104f };
            float[] radius = { 5.6f, 3.9f, 3.0f, 2.5f, 2.3f };
            for (int i = 0; i < 4; i++)
            {
                BuildingKit.Drum(buffer, p, B.WhiteSubmesh, 12, 0f, 0f, radius[i], radius[i + 1], height[i], height[i + 1], i % 2 == 0 ? 1f : 0.95f);
            }

            // The basket.
            BuildingKit.Drum(buffer, p, B.SteelSubmesh, 16, 0f, 0f, 2.6f, 9.4f, 97f, 102f, 0.8f);
            Glazed(buffer, p, 16, 9.4f, 102f, 105.4f, 0.85f, ref random);
            BuildingKit.Drum(buffer, p, B.WhiteSubmesh, 16, 0f, 0f, 9.9f, 9.9f, 105.4f, 106.1f);
            Glazed(buffer, p, 16, 8.2f, 106.1f, 109.2f, 0.85f, ref random);
            BuildingKit.Drum(buffer, p, B.WhiteSubmesh, 16, 0f, 0f, 8.7f, 8.7f, 109.2f, 109.9f);
            BuildingKit.Drum(buffer, p, B.SteelSubmesh, 16, 0f, 0f, 7f, 3f, 109.9f, 113f);
            BuildingKit.Drum(buffer, p, B.WhiteSubmesh, 10, 0f, 0f, 2.1f, 1.6f, 113f, 126f);

            const int bands = 7;
            for (int i = 0; i < bands; i++)
            {
                float y0 = Mathf.Lerp(126f, TelevisionTowerHeight - 1.5f, i / (float)bands);
                float y1 = Mathf.Lerp(126f, TelevisionTowerHeight - 1.5f, (i + 1f) / bands);
                BuildingKit.Drum(buffer, p, i % 2 == 0 ? B.RedSubmesh : B.WhiteSubmesh, 6, 0f, 0f, Mathf.Lerp(1.0f, 0.25f, i / (float)bands),
                    Mathf.Lerp(1.0f, 0.25f, (i + 1f) / bands), y0, y1);
            }

            BuildingKit.Box(buffer, p, B.LampLitSubmesh, 0f, TelevisionTowerHeight - 1.5f, 0f, 0.5f, 1.1f, 0.5f);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                BuildingKit.Box(buffer, p, B.LampLitSubmesh, Mathf.Cos(a) * 9.95f, 105.5f, Mathf.Sin(a) * 9.95f, 0.22f, 0.4f, 0.22f);
            }
        }

        private static void Glazed(VegetationMeshBuffer buffer, in PlantPlacement p, int sides, float r, float y0, float y1, float litChance,
            ref PlantRandom random)
        {
            BuildingKit.Drum(buffer, p, B.BlackSubmesh, sides, 0f, 0f, r - 0.05f, r - 0.05f, y0, y1);
            float facing = Mathf.Atan2(p.Forward.x, p.Forward.z);
            float mid = Mathf.PI / sides;
            for (int i = 0; i < sides; i++)
            {
                // Drum starts a side at angle nought from the right hand; a facade looks forward.
                float angle = Mathf.PI * 0.5f - (i + 0.5f) * 2f * mid;
                var turned = new PlantPlacement(p.Position, p.Up, facing + angle, p.Scale, p.Seed);
                float a = (r - 0.05f) * Mathf.Cos(mid);
                var face = new Facade(buffer, turned, 0, 0f, 0f, a * Mathf.Tan(mid), a);
                face.Pane(B.GlassSubmesh(ref random, litChance), -face.Half + 0.1f, y0 + 0.2f, face.Half - 0.1f, y1 - 0.2f, 0.06f);
            }
        }

        /// <summary>Twin spires, a long copper roof, buttresses down both sides and a rose over the door.</summary>
        public static void AddMinster(VegetationMeshBuffer buffer, in PlantPlacement p, ref PlantRandom random)
        {
            const int stone = B.SandSubmesh;
            const float nave = 6.2f, aisle = 10.5f, back = -21f, front = 19f;
            float mid = (front + back) * 0.5f;
            float half = (front - back) * 0.5f;
            BuildingKit.Box(buffer, p, B.StoneSubmesh, 0f, -2f, mid + 0.8f, aisle + 1.2f, 2.5f, half + 2f);
            BuildingKit.Walls(buffer, p, stone, 0f, mid, aisle, half, 0.4f, 8.5f, 0.85f);
            BuildingKit.Walls(buffer, p, stone, 0f, mid, nave, half, 8.5f, 18f, 0.8f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x0 = side * (aisle + 0.4f), x1 = side * nave;
                Vector3 a = p.ToWorld(x0, 8.4f, front), b = p.ToWorld(x0, 8.4f, back), c = p.ToWorld(x1, 12f, back), d = p.ToWorld(x1, 12f, front);
                if (side > 0)
                {
                    buffer.AddQuadFacing(B.CopperSubmesh, a, b, c, d, p.Up);
                }
                else
                {
                    buffer.AddQuadFacing(B.CopperSubmesh, b, a, d, c, p.Up);
                }
            }

            BuildingKit.GableRoof(buffer, p, stone, B.CopperSubmesh, B.StoneSubmesh, 0f, mid, nave, half, 18f, 28f, 0.6f, 0.2f, true, ref random);

            // The choir, seven sides of it, at the far end.
            BuildingKit.Drum(buffer, p, stone, 10, 0f, back, nave, nave, 0f, 16f);
            BuildingKit.Drum(buffer, p, B.CopperSubmesh, 10, 0f, back, nave + 0.4f, 0.1f, 16f, 25f);

            for (int side = 1; side <= 3; side += 2)
            {
                var low = new Facade(buffer, p, side, 0f, mid, aisle, half);
                var high = new Facade(buffer, p, side, 0f, mid, nave, half);
                for (int i = 0; i < 7; i++)
                {
                    float x = Mathf.Lerp(-half + 3f, half - 6f, i / 6f);
                    x = side == 1 ? x : -x;
                    Lancet(low, x, 2.2f, 0.8f, 4.2f, ref random);
                    Lancet(high, x, 12.4f, 0.75f, 3.6f, ref random);
                    float pier = x + (side == 1 ? 2.45f : -2.45f);
                    low.Slab(stone, pier, -0.5f, 0.42f, 9.8f, 0f, 1.5f, 0.95f);
                    low.Slab(B.WhiteSubmesh, pier, 9.3f, 0.46f, 0.3f, 0f, 1.55f);

                    // The flying half of it.
                    Vector3 up = p.Up * 0.45f;
                    Vector3 foot = low.On(pier, 9.2f, 1.1f), head = high.On(pier, 15.2f, 0f);
                    Vector3 across = (low.On(pier + 0.24f, 9.2f, 0f) - low.On(pier, 9.2f, 0f));
                    buffer.AddQuadFacing(stone, foot - across + up, foot + across + up, head + across + up, head - across + up, p.Up);
                    buffer.AddQuadFacing(stone, foot + across - up, foot - across - up, head - across - up, head + across - up, -p.Up);
                    buffer.AddQuadFacing(stone, foot + across - up, head + across - up, head + across + up, foot + across + up, across);
                    buffer.AddQuadFacing(stone, head - across - up, foot - across - up, foot - across + up, head - across + up, -across);
                }
            }

            // The west front.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 7.4f;
                const float r = 3.6f;
                BuildingKit.Walls(buffer, p, stone, x, front, r, r, -1f, 34f, 0.9f);
                for (int face = 0; face < 4; face++)
                {
                    var f = new Facade(buffer, p, face, x, front, r, r);
                    for (int i = -1; i <= 1; i += 2)
                    {
                        f.Slab(stone, i * (r - 0.4f), 0f, 0.5f, 33f, 0f, 0.55f);
                    }

                    for (int level = 1; level <= 3; level++)
                    {
                        f.Slab(B.WhiteSubmesh, 0f, level * 9f - 0.3f, r + 0.1f, 0.35f, 0f, 0.65f);
                    }

                    Lancet(f, 0f, 11f, 0.95f, 5f, ref random);
                    Lancet(f, -0.95f, 20f, 0.6f, 5.4f, ref random);
                    Lancet(f, 0.95f, 20f, 0.6f, 5.4f, ref random);
                    f.Triangle(stone, new Vector2(-r, 34f), new Vector2(r, 34f), new Vector2(0f, 40f), 0.1f);
                }

                BuildingKit.Drum(buffer, p, B.CopperSubmesh, 8, x, front, r * 1.02f, 0.1f, 34f, 58f, 1f, -1, 0.5f);
                for (int i = 0; i < 4; i++)
                {
                    float cx = x + ((i & 1) == 0 ? 1f : -1f) * (r - 0.1f);
                    float cz = front + (i < 2 ? 1f : -1f) * (r - 0.1f);
                    BuildingKit.Box(buffer, p, stone, cx, 33f, cz, 0.55f, 3f, 0.55f);
                    BuildingKit.Taper(buffer, p, B.CopperSubmesh, cx, cz, 0.7f, 0.7f, 36f, 0.03f, 0.03f, 40.5f);
                }

                BuildingKit.Box(buffer, p, B.YellowSubmesh, x, 58f, front, 0.09f, 2.2f, 0.09f);
                BuildingKit.Box(buffer, p, B.YellowSubmesh, x, 59.1f, front, 0.6f, 0.17f, 0.09f);
            }

            var west = new Facade(buffer, p, 0, 0f, mid, nave, half);
            west.Slab(stone, 0f, 0f, 3.9f, 21f, 0f, 1.4f);
            for (int ring = 0; ring < 3; ring++)
            {
                float s = 2.3f - ring * 0.32f;
                float h = 6.4f - ring * 0.4f;
                int slot = ring == 2 ? B.TimberSubmesh : ring == 1 ? B.StoneSubmesh : B.WhiteSubmesh;
                west.Pane(slot, -s, 0.3f, s, h, 1.44f + ring * 0.03f);
                west.Triangle(slot, new Vector2(-s, h), new Vector2(s, h), new Vector2(0f, h + s * 1.35f), 1.44f + ring * 0.03f);
            }

            const float cy = 14.6f;
            const int petals = 12;
            for (int i = 0; i < petals; i++)
            {
                float a0 = i * Mathf.PI * 2f / petals, a1 = (i + 1) * Mathf.PI * 2f / petals;
                Vector2 At(float angle, float r) => new Vector2(Mathf.Cos(angle) * r, cy + Mathf.Sin(angle) * r);
                west.Triangle(B.WhiteSubmesh, new Vector2(0f, cy), At(a0, 3.1f), At(a1, 3.1f), 1.46f);
                float m = (a1 - a0) * 0.12f;
                Vector2 q0 = At(a0 + m, 0.7f), q1 = At(a0 + m, 2.7f), q2 = At(a1 - m, 2.7f), q3 = At(a1 - m, 0.7f);
                buffer.AddQuadFacing(B.WindowLitSubmesh, west.On(q0.x, q0.y, 1.52f), west.On(q1.x, q1.y, 1.52f), west.On(q2.x, q2.y, 1.52f),
                    west.On(q3.x, q3.y, 1.52f), p.Forward);
            }

            for (int i = 0; i < 4; i++)
            {
                BuildingKit.Box(buffer, p, B.StoneSubmesh, 0f, -1.4f, front + 1.4f + i * 0.5f, 5.2f, 1.75f - i * 0.3f, 0.6f);
            }
        }

        private static void Lancet(in Facade face, float x, float sill, float half, float height, ref PlantRandom random)
        {
            int glass = B.GlassSubmesh(ref random, 0.8f);
            face.Pane(B.WhiteSubmesh, x - half - 0.16f, sill - 0.16f, x + half + 0.16f, sill + height, 0.03f);
            face.Triangle(B.WhiteSubmesh, new Vector2(x - half - 0.16f, sill + height), new Vector2(x + half + 0.16f, sill + height),
                new Vector2(x, sill + height + half * 2.1f), 0.03f);
            face.Pane(glass, x - half, sill, x + half, sill + height, 0.06f);
            face.Triangle(B.BlackSubmesh, new Vector2(x - half, sill + height), new Vector2(x + half, sill + height),
                new Vector2(x, sill + height + half * 1.8f), 0.06f);
            face.Pane(B.WhiteSubmesh, x - 0.05f, sill, x + 0.05f, sill + height, 0.09f);
        }

        /// <summary>A brick front with three great arched windows, a clock on a tower, and the glass shed behind.</summary>
        public static void AddStation(VegetationMeshBuffer buffer, in PlantPlacement p, ref PlantRandom random)
        {
            const float w = 26f, d = 6f, z = 8f, top = 12f;
            BuildingKit.Box(buffer, p, B.StoneSubmesh, 0f, -2f, 0f, w + 0.8f, 2.4f, 15.5f);
            BuildingKit.Walls(buffer, p, B.BrickSubmesh, 0f, z, w, d, 0.3f, top - 2.5f, 0.9f);
            BuildingKit.FlatRoof(buffer, p, B.SandSubmesh, B.SlateSubmesh, 0f, z, w, d, top - 2.5f, 0.9f, 0.25f);
            BuildingKit.Walls(buffer, p, B.BrickSubmesh, 0f, z + 0.7f, 12.5f, d + 0.4f, 0.3f, top + 2f, 0.9f);
            BuildingKit.GableRoof(buffer, p, B.BrickSubmesh, B.CopperSubmesh, B.SandSubmesh, 0f, z + 0.7f, 12.5f, d + 0.4f, top + 2f, top + 7f, 0.5f,
                0.4f, true, ref random);

            var hall = new Facade(buffer, p, 0, 0f, z + 0.7f, 12.5f, d + 0.4f);
            for (int i = -1; i <= 1; i++)
            {
                Arch(hall, i * 7.6f, 0.4f, 2.9f, 7.8f, ref random);
            }

            for (int i = 0; i < 4; i++)
            {
                hall.Slab(B.SandSubmesh, -11.4f + i * 7.6f, 0f, 0.55f, top + 1.6f, 0f, 0.6f);
            }

            hall.Slab(B.SandSubmesh, 0f, top + 1.7f, 12.7f, 0.5f, 0f, 0.7f);
            hall.Slab(B.SteelSubmesh, 0f, 3.5f, 11.8f, 0.25f, 0.5f, 3.6f);
            hall.Slab(B.LampLitSubmesh, 0f, 3.38f, 11.4f, 0.12f, 1f, 3.3f);

            for (int side = -1; side <= 1; side += 2)
            {
                var wing = new Facade(buffer, p, 0, side * 19.3f, z, 6.7f, d);
                for (int i = 0; i < 4; i++)
                {
                    float x = Mathf.Lerp(-5f, 5f, i / 3f);
                    wing.Window(x, 1.2f, 0.85f, 2.6f, B.SandSubmesh, B.GlassSubmesh(ref random, 0.7f));
                    wing.Window(x, 5.4f, 0.85f, 2.4f, B.SandSubmesh, B.GlassSubmesh(ref random, 0.6f));
                }

                wing.Slab(B.SandSubmesh, 0f, 4.4f, 6.8f, 0.35f, 0f, 0.25f);
            }

            // The clock.
            const float cx = 22f;
            BuildingKit.Walls(buffer, p, B.BrickSubmesh, cx, z + 1.5f, 3.1f, 3.1f, -1f, 30f, 0.9f);
            BuildingKit.Box(buffer, p, B.SandSubmesh, cx, 21.4f, z + 1.5f, 3.4f, 0.5f, 3.4f);
            BuildingKit.Box(buffer, p, B.SandSubmesh, cx, 29.8f, z + 1.5f, 3.6f, 0.7f, 3.6f);
            BuildingKit.Taper(buffer, p, B.CopperSubmesh, cx, z + 1.5f, 3.4f, 3.4f, 30.5f, 1.5f, 1.5f, 34f);
            BuildingKit.Taper(buffer, p, B.CopperSubmesh, cx, z + 1.5f, 1.5f, 1.5f, 34f, 0.05f, 0.05f, 42f);
            for (int side = 0; side < 4; side++)
            {
                var face = new Facade(buffer, p, side, cx, z + 1.5f, 3.1f, 3.1f);
                Clock(face, 25.7f, 2.4f);
                for (int i = 0; i < 3; i++)
                {
                    face.Window(0f, 8f + i * 4.4f, 0.55f, 2.2f, B.SandSubmesh, B.GlassSubmesh(ref random, 0.4f), false);
                }

                face.Slab(B.SandSubmesh, -2.8f, 0f, 0.35f, 29.8f, 0f, 0.2f);
                face.Slab(B.SandSubmesh, 2.8f, 0f, 0.35f, 29.8f, 0f, 0.2f);
            }

            // The train shed: a vault of glass on steel ribs.
            const int arcs = 8;
            const float shedHalf = 24f, shedZ = -6.5f, span = 8.3f;
            for (int i = 0; i < arcs; i++)
            {
                float a0 = Mathf.PI * i / arcs, a1 = Mathf.PI * (i + 1) / arcs;
                float z0 = shedZ + Mathf.Cos(a0) * span, y0 = 4f + Mathf.Sin(a0) * 6.5f;
                float z1 = shedZ + Mathf.Cos(a1) * span, y1 = 4f + Mathf.Sin(a1) * 6.5f;
                Vector3 outward = p.Forward * Mathf.Cos((a0 + a1) * 0.5f) + p.Up * Mathf.Sin((a0 + a1) * 0.5f);
                buffer.AddQuadFacing(B.SteelSubmesh, p.ToWorld(-shedHalf, y0, z0), p.ToWorld(shedHalf, y0, z0), p.ToWorld(shedHalf, y1, z1),
                    p.ToWorld(-shedHalf, y1, z1), outward);
                for (int bay = 0; bay < 8; bay++)
                {
                    float x0 = Mathf.Lerp(-shedHalf, shedHalf, (bay + 0.06f) / 8f), x1 = Mathf.Lerp(-shedHalf, shedHalf, (bay + 0.94f) / 8f);
                    Vector3 lift = outward * 0.07f * p.Scale;
                    Vector3 q0 = p.ToWorld(x0, y0, z0) + lift, q1 = p.ToWorld(x1, y0, z0) + lift, q2 = p.ToWorld(x1, y1, z1) + lift, q3 = p.ToWorld(x0, y1, z1) + lift;
                    buffer.AddQuadFacing(B.GlassSubmesh(ref random, 0.75f), Vector3.Lerp(q0, q3, 0.06f), Vector3.Lerp(q1, q2, 0.06f),
                        Vector3.Lerp(q1, q2, 0.94f), Vector3.Lerp(q0, q3, 0.94f), outward);
                }

                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 hub = p.ToWorld(shedHalf * side, 4f, shedZ), r0 = p.ToWorld(shedHalf * side, y0, z0), r1 = p.ToWorld(shedHalf * side, y1, z1);
                    buffer.AddTriangleFacing(B.SpandrelSubmesh, hub, side > 0 ? r1 : r0, side > 0 ? r0 : r1, p.Right * side);
                }
            }

            BuildingKit.Walls(buffer, p, B.BrickSubmesh, 0f, shedZ, shedHalf, span, 0.3f, 4.05f, 0.9f);
        }

        private static void Arch(in Facade face, float x, float foot, float half, float height, ref PlantRandom random)
        {
            const int arcs = 8;
            face.Pane(B.SandSubmesh, x - half - 0.35f, foot, x + half + 0.35f, height, 0.05f);
            face.Pane(B.BlackSubmesh, x - half, foot, x + half, height, 0.08f);
            for (int i = 0; i < arcs; i++)
            {
                float a0 = Mathf.PI * i / arcs, a1 = Mathf.PI * (i + 1) / arcs;
                Vector2 c0 = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)), c1 = new Vector2(Mathf.Cos(a1), Mathf.Sin(a1));
                Vector2 hub = new Vector2(x, height);
                face.Triangle(B.SandSubmesh, hub, hub + c0 * (half + 0.35f), hub + c1 * (half + 0.35f), 0.05f);
                face.Triangle(B.BlackSubmesh, hub, hub + c0 * half, hub + c1 * half, 0.08f);
                Vector2 q0 = hub + c0 * half * 0.12f, q1 = hub + c0 * half * 0.93f, q2 = hub + c1 * half * 0.93f, q3 = hub + c1 * half * 0.12f;
                Vector2 m = (q0 + q1 + q2 + q3) * 0.25f;
                face.Buffer.AddQuadFacing(B.GlassSubmesh(ref random, 0.9f), On(face, q0, m), On(face, q1, m), On(face, q2, m), On(face, q3, m),
                    face.On(0f, 0f, 1f) - face.On(0f, 0f, 0f));
            }

            for (int row = 0; row < 3; row++)
            {
                for (int i = 0; i < 4; i++)
                {
                    float cell = half * 0.5f;
                    float at = x - half + cell * (i + 0.5f);
                    float y0 = Mathf.Lerp(foot, height, row / 3f) + 0.08f, y1 = Mathf.Lerp(foot, height, (row + 1) / 3f) - 0.08f;
                    face.Pane(B.GlassSubmesh(ref random, 0.9f), at - cell * 0.46f, y0, at + cell * 0.46f, y1, 0.11f);
                }
            }
        }

        private static Vector3 On(in Facade face, Vector2 at, Vector2 middle)
        {
            Vector2 q = Vector2.Lerp(at, middle, 0.08f);
            return face.On(q.x, q.y, 0.11f);
        }

        /// <summary>Always ten past ten, which is what a clock says in every picture of one.</summary>
        private static void Clock(in Facade face, float y, float r)
        {
            const int sides = 16;
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                Vector2 hub = new Vector2(0f, y);
                Vector2 c0 = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)), c1 = new Vector2(Mathf.Cos(a1), Mathf.Sin(a1));
                face.Triangle(B.BlackSubmesh, hub, hub + c0 * r, hub + c1 * r, 0.12f);
                face.Triangle(B.WhiteSubmesh, hub, hub + c0 * r * 0.88f, hub + c1 * r * 0.88f, 0.15f);
            }

            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6f;
                Vector2 c = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                face.Brace(B.BlackSubmesh, new Vector2(0f, y) + c * r * 0.68f, new Vector2(0f, y) + c * r * 0.82f, 0.08f, 0.17f);
            }

            face.Brace(B.BlackSubmesh, new Vector2(0f, y), new Vector2(-r * 0.42f, y + r * 0.25f), 0.11f, 0.19f);
            face.Brace(B.BlackSubmesh, new Vector2(0f, y), new Vector2(r * 0.62f, y + r * 0.36f), 0.07f, 0.20f);
        }

        /// <summary>
        /// The Horizontturm: a square of glass that turns as it climbs, forty floors to an eighth of a turn,
        /// with a white rib up every corner to show it doing so.
        /// </summary>
        public static void AddHorizonTower(VegetationMeshBuffer buffer, in PlantPlacement p, ref PlantRandom random)
        {
            const int floors = 36;
            const float storey = 3.55f;
            const float r0 = 12.5f, r1 = 8.2f;
            BuildingKit.Drum(buffer, p, B.StoneSubmesh, 20, 0f, 0f, 19f, 19f, -2f, 0.3f);
            BuildingKit.Drum(buffer, p, B.WhiteSubmesh, 20, 0f, 0f, 18f, 18.6f, 5.1f, 5.8f);
            Glazed(buffer, p, 20, 16.6f, 0.3f, 5.1f, 0.95f, ref random);
            PlantPlacement place = p;

            Vector3 Corner(int i, float floor, float extra)
            {
                float t = floor / floors;
                float angle = Mathf.PI * 0.25f + i * Mathf.PI * 0.5f + t * Mathf.PI * 0.5f;
                float r = (Mathf.Lerp(r0, r1, t * t * 0.55f + t * 0.45f) + extra) * 1.4142f;
                return place.ToWorld(Mathf.Cos(angle) * r, 5.8f + floor * storey, Mathf.Sin(angle) * r);
            }

            for (int f = 0; f < floors; f++)
            {
                bool dark = f % 12 == 11;
                for (int i = 0; i < 4; i++)
                {
                    Vector3 a = Corner(i + 1, f, 0f), b = Corner(i, f, 0f), c = Corner(i, f + 1f, 0f), d = Corner(i + 1, f + 1f, 0f);
                    Vector3 outward = (a + b) * 0.5f - place.ToWorld(0f, 5.8f + f * storey, 0f);
                    buffer.AddQuadFacing(B.SpandrelSubmesh, a, b, c, d, outward);
                    if (dark)
                    {
                        continue;
                    }

                    float awake = random.Chance(0.65f) ? 0.85f : 0.2f;
                    Vector3 lift = outward.normalized * 0.14f;
                    const int columns = 7;
                    for (int k = 0; k < columns; k++)
                    {
                        float u0 = (k + 0.04f) / columns * 0.94f + 0.03f, u1 = (k + 0.96f) / columns * 0.94f + 0.03f;
                        Vector3 A = Vector3.Lerp(a, b, u0), Bb = Vector3.Lerp(a, b, u1), C = Vector3.Lerp(d, c, u1), D = Vector3.Lerp(d, c, u0);
                        buffer.AddQuadFacing(B.GlassSubmesh(ref random, awake), Vector3.Lerp(A, D, 0.08f) + lift, Vector3.Lerp(Bb, C, 0.08f) + lift,
                            Vector3.Lerp(Bb, C, 0.92f) + lift, Vector3.Lerp(A, D, 0.92f) + lift, outward);
                    }
                }

                for (int i = 0; i < 4; i++)
                {
                    Vector3 hub0 = place.ToWorld(0f, 5.8f + f * storey, 0f), hub1 = place.ToWorld(0f, 5.8f + (f + 1) * storey, 0f);
                    Vector3 p0 = Corner(i, f, 0.38f), q0 = Corner(i, f + 1f, 0.38f);
                    Vector3 o0 = (p0 - hub0).normalized, o1 = (q0 - hub1).normalized;
                    Vector3 s0 = Vector3.Cross(place.Up, o0) * 0.55f, s1 = Vector3.Cross(place.Up, o1) * 0.55f;
                    Vector3 in0 = o0 * 0.9f, in1 = o1 * 0.9f;
                    buffer.AddQuadFacing(B.WhiteSubmesh, p0, p0 + s0 - in0, q0 + s1 - in1, q0, o0 + s0);
                    buffer.AddQuadFacing(B.WhiteSubmesh, p0 - s0 - in0, p0, q0, q0 - s1 - in1, o0 - s0);
                }
            }

            // The crown: the ribs carry on past the roof and the light is behind them.
            float top = 5.8f + floors * storey;
            for (int i = 0; i < 4; i++)
            {
                Vector3 hub = place.ToWorld(0f, top, 0f);
                buffer.AddTriangleFacing(B.SteelSubmesh, Corner(i + 1, floors, 0f), Corner(i, floors, 0f), hub, place.Up);
                Vector3 a = Corner(i, floors, 0.3f), b = Corner(i, floors + 2.4f, -2f);
                Vector3 s = Vector3.Cross(place.Up, (a - hub).normalized) * 0.4f;
                buffer.AddDoubleSided(B.WhiteSubmesh, a - s, a + s, b + s);
                buffer.AddDoubleSided(B.WhiteSubmesh, a - s, b + s, b - s);
            }

            BuildingKit.Drum(buffer, p, B.LampLitSubmesh, 10, 0f, 0f, 4f, 4f, top + 0.6f, top + 1.4f);
            CityMeshes.Mast(buffer, p, 0f, 0f, top + 1.4f, 13f);
        }
    }
}

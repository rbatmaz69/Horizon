using System.Collections.Generic;
using UnityEngine;
using B = Horizon.World.BuildingMeshes;

namespace Horizon.World
{
    /// <summary>
    /// What stands where things are stored, mended and flown: halls, containers, floodlights, hangars, a control
    /// tower, light aircraft, and the small courts between a city's houses.
    /// </summary>
    public static class YardMeshes
    {
        private static readonly int[] Sheets =
        {
            B.SteelSubmesh, B.SkySubmesh, B.SandSubmesh, B.SageSubmesh, B.WhiteSubmesh, B.BrickDarkSubmesh,
        };

        private static readonly int[] Paints =
        {
            B.RedSubmesh, B.BlueSubmesh, B.GreenSubmesh, B.YellowSubmesh, B.CopperSubmesh, B.WhiteSubmesh,
        };

        public static BuildingFootprint MeasureHall(uint seed, float plotHalfWidth, float plotHalfDepth)
        {
            var random = new PlantRandom(seed ^ 0x5bd1e995u);
            return new BuildingFootprint(plotHalfWidth * random.Range(0.9f, 1.0f), plotHalfDepth * random.Range(0.8f, 0.95f),
                random.Range(7f, 10.5f), 0f);
        }

        /// <summary>A hall of ribbed sheet: gates with a number of bays, a band of glass over them, one of two roofs.</summary>
        public static void AddHall(VegetationMeshBuffer buffer, in PlantPlacement place, in BuildingFootprint foot,
            float litChance)
        {
            var random = new PlantRandom(place.Seed);
            float w = foot.HalfWidth;
            float d = foot.HalfDepth;
            float top = foot.Height;
            int sheet = Sheets[(int)(place.Seed % (uint)Sheets.Length)];
            int mark = Paints[(int)((place.Seed / 7u) % (uint)Paints.Length)];

            BuildingKit.Box(buffer, place, B.ConcreteSubmesh, 0f, -1.6f, 0f, w + 0.06f, 2.5f, d + 0.06f);
            BuildingKit.Walls(buffer, place, sheet, 0f, 0f, w, d, 0.9f, top, 0.82f);

            for (int side = 0; side < 4; side++)
            {
                var face = new Facade(buffer, place, side, 0f, 0f, w, d);
                int ribs = Mathf.RoundToInt(face.Half * 2f / 1.5f);
                for (int i = 0; i <= ribs; i++)
                {
                    float x = Mathf.Lerp(-face.Half + 0.1f, face.Half - 0.1f, i / (float)ribs);
                    face.Pane(sheet, x - 0.12f, 0.95f, x + 0.12f, top, 0.05f, 0.86f);
                }

                face.Slab(mark, 0f, top - 0.95f, face.Half + 0.02f, 0.55f, 0f, 0.1f);
            }

            var front = new Facade(buffer, place, 0, 0f, 0f, w, d);
            int gates = Mathf.Clamp(Mathf.RoundToInt(w / 4.4f), 2, 4);
            float bay = w * 2f / gates;
            int office = (int)(random.NextSeed() % (uint)gates);
            for (int i = 0; i < gates; i++)
            {
                float x = -w + bay * (i + 0.5f);
                if (i == office)
                {
                    front.Door(x + bay * 0.22f, 0.1f, 0.6f, 2.2f, B.BlackSubmesh, B.WhiteSubmesh);
                    for (int f = 0; f < 2; f++)
                    {
                        front.Window(x - bay * 0.16f, 1.1f + f * 2.8f, bay * 0.18f, 1.4f, B.WhiteSubmesh,
                            B.GlassSubmesh(ref random, litChance + 0.35f), false);
                    }

                    continue;
                }

                float half = Mathf.Min(2.1f, bay * 0.4f);
                front.Slab(B.BlackSubmesh, x, 0f, half + 0.3f, 4.5f, 0f, 0.14f);
                bool open = random.Chance(0.16f);
                if (open)
                {
                    front.Pane(B.WindowLitSubmesh, x - half, 0.1f, x + half, 4.2f, 0.16f);
                    front.Slab(B.TimberPaleSubmesh, x - half * 0.35f, 0.1f, 0.6f, 1.2f, 0.17f, 0.9f);
                }
                else
                {
                    for (int s = 0; s < 6; s++)
                    {
                        front.Pane(B.WhiteSubmesh, x - half, 0.1f + s * 0.68f, x + half, 0.74f + s * 0.68f, 0.16f, s % 2 == 0 ? 0.62f : 0.7f);
                    }
                }

                for (int e = -1; e <= 1; e += 2)
                {
                    front.Slab(B.YellowSubmesh, x + e * (half + 0.18f), 0f, 0.09f, 1.1f, 0.14f, 0.4f);
                }

                if (top > 6.6f)
                {
                    front.Pane(B.GlassSubmesh(ref random, litChance), x - half, 5.1f, x + half, 5.9f, 0.08f);
                }
            }

            if (random.Chance(0.5f))
            {
                // Saw teeth, their glass to the back.
                int teeth = Mathf.Max(2, Mathf.RoundToInt(w / 4f));
                float half = w / teeth;
                for (int i = 0; i < teeth; i++)
                {
                    float x0 = -w + i * half * 2f;
                    float x1 = x0 + half * 2f;
                    Vector3 a = place.ToWorld(x0, top, d), b = place.ToWorld(x0, top, -d);
                    Vector3 c = place.ToWorld(x1, top, -d), e = place.ToWorld(x1, top, d);
                    Vector3 h0 = place.ToWorld(x1, top + 1.9f, d), h1 = place.ToWorld(x1, top + 1.9f, -d);
                    buffer.AddQuadFacing(B.SlateSubmesh, b, a, h0, h1, place.Up);
                    buffer.AddQuadFacing(B.GlassSubmesh(ref random, litChance), e, c, h1, h0, place.Right);
                    buffer.AddTriangleFacing(sheet, a, e, h0, place.Forward);
                    buffer.AddTriangleFacing(sheet, c, b, h1, -place.Forward);
                }
            }
            else
            {
                BuildingKit.FlatRoof(buffer, place, sheet, B.SlateSubmesh, 0f, 0f, w, d, top, 0.5f);
                for (int i = 0; i < 3; i++)
                {
                    BuildingKit.Box(buffer, place, B.SteelSubmesh, random.Range(-w * 0.7f, w * 0.7f), top - 0.1f,
                        random.Range(-d * 0.6f, d * 0.6f), random.Range(0.6f, 1.3f), random.Range(0.9f, 1.5f), 0.8f);
                }
            }
        }

        /// <summary>A twelve-metre box to ship things in. Origin at the middle of its foot, long side along x.</summary>
        public static void AddContainer(PropSketch s, in PlantPlacement p, float lift, int paint)
        {
            BuildingKit.Box(s.Buffer, p, paint, 0f, lift, 0f, 6.05f, 2.55f, 1.2f, 0.94f);
            for (int side = 0; side < 4; side += 2)
            {
                var face = new Facade(s.Buffer, p, side, 0f, 0f, 6.05f, 1.2f);
                for (int i = 0; i < 9; i++)
                {
                    float x = -5.2f + i * 1.3f;
                    face.Pane(paint, x - 0.3f, lift + 0.22f, x + 0.3f, lift + 2.35f, 0.03f, 0.74f);
                }
            }

            var door = new Facade(s.Buffer, p, 1, 0f, 0f, 6.05f, 1.2f);
            door.Pane(PropSketch.Steel, -0.04f, lift + 0.15f, 0.04f, lift + 2.4f, 0.04f);
            door.Pane(PropSketch.Steel, -0.62f, lift + 0.15f, -0.55f, lift + 2.4f, 0.04f);
            door.Pane(PropSketch.Steel, 0.55f, lift + 0.15f, 0.62f, lift + 2.4f, 0.04f);
        }

        /// <summary>
        /// A floodlight, and what it throws on level paving: the pool is laid at the height of the foot plus
        /// <paramref name="paving"/>, so it only belongs where the ground really is flat.
        /// </summary>
        public static void AddFloodlight(PropSketch s, in PlantPlacement p, float height, float reach, float paving,
            Color colour)
        {
            BuildingKit.Box(s.Buffer, p, PropSketch.Concrete, 0f, -0.5f, 0f, 0.45f, 1.3f, 0.45f);
            BuildingKit.Drum(s.Buffer, p, PropSketch.Steel, 6, 0f, 0f, 0.2f, 0.11f, 0.7f, height);
            BuildingKit.Box(s.Buffer, p, PropSketch.Steel, 0f, height - 0.1f, 0f, 1.6f, 0.12f, 0.1f);
            for (int i = -1; i <= 1; i++)
            {
                BuildingKit.Box(s.Buffer, p, PropSketch.Black, i * 1.1f, height - 0.55f, 0.15f, 0.4f, 0.5f, 0.12f);
                Vector3 a = p.ToWorld(i * 1.1f - 0.34f, height - 0.5f, 0.29f), b = p.ToWorld(i * 1.1f + 0.34f, height - 0.5f, 0.29f);
                Vector3 c = p.ToWorld(i * 1.1f + 0.34f, height - 0.1f, 0.29f), d = p.ToWorld(i * 1.1f - 0.34f, height - 0.1f, 0.29f);
                s.Buffer.AddNeon(B.WindowLitSubmesh, a, b, c, d, p.Forward, colour);
            }

            const int sides = 14;
            Vector3 centre = p.ToWorld(0f, paving, reach * 0.62f);
            int mark = s.Buffer.VertexCount;
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                s.Buffer.AddTriangleFacing(B.LampPoolSubmesh, centre,
                    p.ToWorld(Mathf.Cos(a0) * reach, paving, reach * 0.62f + Mathf.Sin(a0) * reach),
                    p.ToWorld(Mathf.Cos(a1) * reach, paving, reach * 0.62f + Mathf.Sin(a1) * reach), Vector3.up);
            }

            s.Buffer.Occlude(mark, (position, normal) => (position - centre).sqrMagnitude < 0.01f ? 0.85f : 0f);
            s.Solidify(p, 0f, 0f, 0.9f, 3f, 0.9f);
        }

        /// <summary>A hangar with a round roof, open to the front, and light on inside it.</summary>
        public static void AddHangar(PropSketch s, in PlantPlacement p, float w, float d, int sheet, int mark)
        {
            const int arcs = 10;
            const float eave = 4.5f;
            float rise = w * 0.38f;
            var low = new Vector3[arcs + 3];
            var high = new Vector3[arcs + 3];
            low[0] = p.ToWorld(-w, -0.4f, d);
            high[0] = p.ToWorld(-w, -0.4f, -d);
            for (int i = 0; i <= arcs; i++)
            {
                float a = Mathf.PI * (1f - i / (float)arcs);
                float x = Mathf.Cos(a) * w;
                float y = eave + Mathf.Sin(a) * rise;
                low[i + 1] = p.ToWorld(x, y, d);
                high[i + 1] = p.ToWorld(x, y, -d);
            }

            low[arcs + 2] = p.ToWorld(w, -0.4f, d);
            high[arcs + 2] = p.ToWorld(w, -0.4f, -d);
            Vector3 middle = p.ToWorld(0f, eave, 0f);
            Vector3 back = p.ToWorld(0f, 0f, -d);
            Vector3 mouth = p.ToWorld(0f, 0f, d);

            for (int i = 0; i + 1 < low.Length; i++)
            {
                Vector3 outward = Vector3.ProjectOnPlane((low[i] + high[i + 1]) * 0.5f - middle, p.Forward);
                int from = s.Buffer.VertexCount;
                s.Buffer.AddQuadFacing(sheet, low[i], high[i], high[i + 1], low[i + 1], outward);
                s.Buffer.Occlude(from, i % 2 == 0 ? 1f : 0.93f);
                int inside = s.Buffer.VertexCount;
                s.Buffer.AddQuadFacing(PropSketch.Steel, low[i], high[i], high[i + 1], low[i + 1], -outward);
                s.Buffer.Occlude(inside, 0.6f);
                s.Buffer.AddTriangleFacing(sheet, high[i], high[i + 1], back, -p.Forward);
                int wall = s.Buffer.VertexCount;
                s.Buffer.AddTriangleFacing(PropSketch.Concrete, high[i], high[i + 1], back, p.Forward);
                s.Buffer.Occlude(wall, 0.7f);

                // The hoop over the mouth, in the hangar's own colour.
                Vector3 a = low[i] + p.Forward * 0.05f, b = low[i + 1] + p.Forward * 0.05f;
                Vector3 inA = Vector3.MoveTowards(a, mouth + p.Up * eave * 0.6f, 0.9f);
                Vector3 inB = Vector3.MoveTowards(b, mouth + p.Up * eave * 0.6f, 0.9f);
                s.Buffer.AddQuadFacing(mark, a, b, inB, inA, p.Forward);
            }

            for (int i = -1; i <= 1; i++)
            {
                // Tubes under the roof, looking down.
                float y = eave + rise * 0.72f;
                s.Buffer.AddNeon(B.WindowLitSubmesh, p.ToWorld(i * w * 0.42f - 0.12f, y, -d * 0.7f), p.ToWorld(i * w * 0.42f + 0.12f, y, -d * 0.7f),
                    p.ToWorld(i * w * 0.42f + 0.12f, y, d * 0.7f), p.ToWorld(i * w * 0.42f - 0.12f, y, d * 0.7f), -p.Up, NeonMeshes.Ice);
            }

            // The doors, pushed to the sides.
            for (int e = -1; e <= 1; e += 2)
            {
                BuildingKit.Box(s.Buffer, p, mark, e * w * 0.86f, 0f, d + 0.35f, w * 0.13f, eave + 0.8f, 0.12f, 0.9f);
                s.Solidify(p, e * w, 0f, 0.8f, eave, d * 2f);
            }

            s.Solidify(p, 0f, -d, w * 2f, eave + rise, 0.8f);
        }

        public static void AddControlTower(PropSketch s, in PlantPlacement p)
        {
            BuildingKit.Box(s.Buffer, p, PropSketch.White, 0f, -0.5f, 0f, 9f, 4.3f, 5f);
            BuildingKit.Box(s.Buffer, p, PropSketch.SignBlue, 0f, 3.4f, 0f, 9.1f, 0.35f, 5.1f);
            var front = new Facade(s.Buffer, p, 0, 0f, 0f, 9f, 5f);
            for (int i = 0; i < 6; i++)
            {
                float x = -7.2f + i * 2.9f;
                if (i == 3)
                {
                    front.Door(x, 0.1f, 0.8f, 2.3f, PropSketch.SignBlue, PropSketch.Steel);
                }
                else
                {
                    front.Window(x, 1.1f, 0.95f, 1.5f, PropSketch.Steel, B.WindowLitSubmesh, false);
                }
            }

            BuildingKit.Taper(s.Buffer, p, PropSketch.White, -5f, -1f, 2.3f, 2.3f, 3.6f, 1.9f, 1.9f, 15f);
            BuildingKit.Taper(s.Buffer, p, PropSketch.Concrete, -5f, -1f, 1.9f, 1.9f, 15f, 3.2f, 3.2f, 16.2f, PropSketch.Concrete);
            BuildingKit.Taper(s.Buffer, p, B.WindowLitSubmesh, -5f, -1f, 2.7f, 2.7f, 16.2f, 3.3f, 3.3f, 18.9f);
            BuildingKit.Box(s.Buffer, p, PropSketch.SignBlue, -5f, 18.9f, -1f, 3.7f, 0.5f, 3.7f);
            BuildingKit.Box(s.Buffer, p, PropSketch.Steel, -5f, 19.4f, -1f, 0.06f, 5f, 0.06f);
            BuildingKit.Box(s.Buffer, p, PropSketch.Steel, -3.6f, 19.4f, 0.4f, 0.04f, 2.6f, 0.04f);
            Vector3 beacon = p.ToWorld(-5f, 24.5f, -1f);
            for (int side = 0; side < 4; side++)
            {
                Vector3 outward = Quaternion.AngleAxis(side * 90f, p.Up) * p.Forward;
                Vector3 across = Vector3.Cross(p.Up, outward) * 0.22f;
                Vector3 at = beacon + outward * 0.22f;
                s.Buffer.AddNeon(B.WindowLitSubmesh, at - across - p.Up * 0.2f, at + across - p.Up * 0.2f,
                    at + across + p.Up * 0.2f, at - across + p.Up * 0.2f, outward, NeonMeshes.Red);
            }

            s.Solidify(p, 0f, 0f, 18f, 4f, 10f);
            s.Solidify(p, -5f, -1f, 4.6f, 19f, 4.6f);
        }

        /// <summary>A light aircraft on its three wheels, nose along the placement's forward.</summary>
        public static void AddPlane(PropSketch s, in PlantPlacement p, int paint)
        {
            VegetationMeshBuffer b = s.Buffer;
            PlantPlacement here = p;
            Vector3 W(float x, float y, float z) => here.ToWorld(x, y, z);

            // Five hoops of a fuselage, each a box with its corners taken as they come.
            float[] z = { 3.6f, 2.9f, 0.9f, -1.2f, -4.6f };
            float[] w = { 0.28f, 0.52f, 0.62f, 0.52f, 0.10f };
            float[] low = { 1.05f, 0.85f, 0.75f, 0.85f, 1.35f };
            float[] high = { 1.55f, 1.75f, 1.9f, 1.85f, 1.65f };
            for (int i = 0; i + 1 < z.Length; i++)
            {
                int slot = i == 0 ? PropSketch.White : i == 3 ? PropSketch.White : paint;
                b.AddQuadFacing(slot, W(-w[i], high[i], z[i]), W(w[i], high[i], z[i]), W(w[i + 1], high[i + 1], z[i + 1]),
                    W(-w[i + 1], high[i + 1], z[i + 1]), p.Up);
                b.AddQuadFacing(slot, W(-w[i], low[i], z[i]), W(w[i], low[i], z[i]), W(w[i + 1], low[i + 1], z[i + 1]),
                    W(-w[i + 1], low[i + 1], z[i + 1]), -p.Up);
                for (int e = -1; e <= 1; e += 2)
                {
                    b.AddQuadFacing(slot, W(e * w[i], low[i], z[i]), W(e * w[i], high[i], z[i]), W(e * w[i + 1], high[i + 1], z[i + 1]),
                        W(e * w[i + 1], low[i + 1], z[i + 1]), p.Right * e);
                }
            }

            b.AddQuadFacing(PropSketch.Black, W(-w[0], low[0], z[0]), W(w[0], low[0], z[0]), W(w[0], high[0], z[0]), W(-w[0], high[0], z[0]), p.Forward);
            BuildingKit.Taper(b, p, B.WindowDarkSubmesh, 0f, 0.35f, 0.56f, 1.25f, 1.85f, 0.42f, 0.7f, 2.45f, PropSketch.White);
            BuildingKit.Box(b, p, PropSketch.White, 0f, 2.42f, 0.35f, 5.3f, 0.13f, 0.75f);
            for (int e = -1; e <= 1; e += 2)
            {
                BuildingKit.Box(b, p, paint, e * 4.7f, 2.41f, 0.35f, 0.62f, 0.155f, 0.76f);
                s.Beam(PropSketch.Steel, W(e * 0.6f, 0.95f, 0.5f), W(e * 2.7f, 2.45f, 0.4f), 0.04f);
                s.Beam(PropSketch.Steel, W(e * 0.4f, 0.8f, 0.2f), W(e * 1.1f, 0.25f, 0.1f), 0.05f);
                BuildingKit.Box(b, p, PropSketch.Black, e * 1.15f, 0f, 0.1f, 0.09f, 0.5f, 0.25f);
            }

            s.Beam(PropSketch.Steel, W(0f, 0.9f, 2.7f), W(0f, 0.2f, 2.8f), 0.05f);
            BuildingKit.Box(b, p, PropSketch.Black, 0f, 0f, 2.8f, 0.07f, 0.42f, 0.21f);
            BuildingKit.Box(b, p, PropSketch.White, 0f, 1.55f, -4.2f, 1.7f, 0.09f, 0.42f);
            BuildingKit.Box(b, p, paint, 0f, 1.6f, -4.35f, 0.06f, 1.35f, 0.42f);
            BuildingKit.Box(b, p, PropSketch.Black, 0f, 1.24f, 3.72f, 0.09f, 0.12f, 0.14f);
            BuildingKit.Box(b, p, PropSketch.Black, 0f, 0.35f, 3.78f, 0.07f, 1.9f, 0.02f);
            s.Solidify(p, 0f, -0.4f, 1.3f, 2f, 8.2f);
        }

        /// <summary>
        /// A court in the middle of a block: a paved round with trees and benches, a row of garages, or a
        /// playground. <paramref name="reach"/> is how much ground there is.
        /// </summary>
        public static void AddCourt(VegetationMeshBuffer buffer, in PlantPlacement p, float reach, BuildingStyle style,
            TownStats stats)
        {
            var random = new PlantRandom(p.Seed);
            int kind = CourtKind(p.Seed);
            float paved = reach * 0.62f;

            BuildingKit.Drum(buffer, p, B.StoneSubmesh, 14, 0f, 0f, paved + 0.25f, paved + 0.25f, -0.8f, 0.09f);
            BuildingKit.Drum(buffer, p, kind == 1 ? B.ConcreteSubmesh : B.SandSubmesh, 14, 0f, 0f, paved, paved, 0f, 0.12f);

            int trees = Mathf.Clamp(Mathf.RoundToInt(reach * 0.55f), 5, 9);
            float turn = random.Range(0f, Mathf.PI * 2f);
            for (int i = 0; i < trees; i++)
            {
                float a = turn + i * Mathf.PI * 2f / trees;
                if (kind == 1 && Mathf.Sin(a) < -0.2f)
                {
                    continue;
                }

                float r = reach * random.Range(0.72f, 0.88f);
                StreetLifeMeshes.Tree(buffer, p, Mathf.Cos(a) * r, Mathf.Sin(a) * r, style, ref random);
                stats.StreetTrees++;
            }

            switch (kind)
            {
                case 0:
                    BuildingKit.Drum(buffer, p, B.StoneSubmesh, 10, 0f, 0f, 1.9f, 1.7f, 0f, 0.62f);
                    BuildingKit.Drum(buffer, p, B.SkySubmesh, 10, 0f, 0f, 1.45f, 1.45f, 0.5f, 0.66f);
                    BuildingKit.Drum(buffer, p, B.StoneSubmesh, 6, 0f, 0f, 0.35f, 0.2f, 0.6f, 1.7f);
                    for (int i = 0; i < 4; i++)
                    {
                        var seat = new PlantPlacement(p.Position, p.Up,
                            Mathf.Atan2(p.Forward.x, p.Forward.z) + i * Mathf.PI * 0.5f, p.Scale, p.Seed);
                        StreetLifeMeshes.Bench(buffer, new PlantPlacement(seat.ToWorld(0f, 0.12f, -paved * 0.72f), p.Up,
                            Mathf.Atan2(seat.Forward.x, seat.Forward.z), p.Scale, p.Seed), 0f, 0f);
                        stats.Benches++;
                    }

                    break;

                case 1:
                    int doors = Mathf.Max(3, Mathf.FloorToInt(reach * 0.36f));
                    float half = doors * 1.5f;
                    float z = -reach * 0.62f;
                    BuildingKit.Box(buffer, p, B.WallSubmesh(0), 0f, -0.6f, z, half + 0.2f, 3.2f, 2.8f);
                    BuildingKit.Box(buffer, p, B.SlateSubmesh, 0f, 2.6f, z, half + 0.4f, 0.16f, 3f);
                    var wall = new Facade(buffer, p, 0, 0f, z, half + 0.2f, 2.8f);
                    for (int i = 0; i < doors; i++)
                    {
                        float x = -half + 1.5f + i * 3f;
                        int leaf = Paints[(int)((p.Seed >> i) % (uint)Paints.Length)];
                        wall.Pane(leaf, x - 1.25f, 0.12f, x + 1.25f, 2.2f, 0.05f, 0.8f);
                        wall.Pane(leaf, x - 1.25f, 0.8f, x + 1.25f, 0.86f, 0.07f, 0.5f);
                        wall.Pane(leaf, x - 1.25f, 1.5f, x + 1.25f, 1.56f, 0.07f, 0.5f);
                    }

                    break;

                default:
                    BuildingKit.Box(buffer, p, B.TimberSubmesh, -paved * 0.4f, 0f, 0f, 1.9f, 0.3f, 1.9f);
                    BuildingKit.Box(buffer, p, B.TimberPaleSubmesh, -paved * 0.4f, 0.1f, 0f, 1.75f, 0.24f, 1.75f, 1.1f);
                    Slide(buffer, p, paved * 0.35f, paved * 0.2f);
                    StreetLifeMeshes.Bench(buffer, new PlantPlacement(p.ToWorld(0f, 0.12f, -paved * 0.75f), p.Up,
                        Mathf.Atan2(p.Forward.x, p.Forward.z), p.Scale, p.Seed), 0f, 0f);
                    stats.Benches++;
                    break;
            }
        }

        public static int CourtKind(uint seed) => (int)((seed >> 5) % 3u);

        private static void Slide(VegetationMeshBuffer buffer, in PlantPlacement p, float x, float z)
        {
            for (int i = 0; i < 4; i++)
            {
                BuildingKit.Box(buffer, p, B.TimberSubmesh, x + (i % 2 == 0 ? -0.7f : 0.7f), 0f, z + (i < 2 ? -0.7f : 0.7f), 0.07f, 2.6f, 0.07f);
            }

            BuildingKit.Box(buffer, p, B.TimberPaleSubmesh, x, 1.35f, z, 0.8f, 0.08f, 0.8f);
            BuildingKit.Taper(buffer, p, B.RedSubmesh, x, z, 1f, 1f, 2.5f, 0.02f, 0.02f, 3.4f);
            Vector3 a = p.ToWorld(x + 0.8f, 1.4f, z - 0.35f), b = p.ToWorld(x + 0.8f, 1.4f, z + 0.35f);
            Vector3 c = p.ToWorld(x + 3.2f, 0.3f, z + 0.35f), d = p.ToWorld(x + 3.2f, 0.3f, z - 0.35f);
            buffer.AddQuadFacing(B.YellowSubmesh, a, b, c, d, p.Up);
            buffer.AddQuadFacing(B.YellowSubmesh, a, b, c, d, -p.Up);
        }
    
        /// <summary>A jump: two slopes, the second twice the first, with a striped lip. Its foot is at the origin.</summary>
        public static Mesh Ramp(string name, float half, float length, float high)
        {
            var buffer = new VegetationMeshBuffer(3);
            float knee = length * 0.45f, low = high * 0.29f;
            Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
            const int stripes = 6;
            for (int i = 0; i < stripes; i++)
            {
                float a = Mathf.Lerp(-half, half, i / (float)stripes), b = Mathf.Lerp(-half, half, (i + 1f) / stripes);
                float edge = length - 1.4f, up = Mathf.Lerp(low, high, (edge - knee) / (length - knee));
                buffer.AddQuadFacing(0, P(a, -0.05f, 0f), P(b, -0.05f, 0f), P(b, low, knee), P(a, low, knee), Vector3.up);
                buffer.AddQuadFacing(0, P(a, low, knee), P(b, low, knee), P(b, up, edge), P(a, up, edge), Vector3.up);
                buffer.AddQuadFacing(1 + i % 2, P(a, up, edge), P(b, up, edge), P(b, high, length), P(a, high, length), Vector3.up);
                buffer.AddQuadFacing(1 + i % 2, P(a, high, length), P(b, high, length), P(b, high - 0.5f, length),
                    P(a, high - 0.5f, length), Vector3.forward);
                buffer.AddQuadFacing(0, P(a, high - 0.5f, length), P(b, high - 0.5f, length), P(b, -0.3f, length),
                    P(a, -0.3f, length), Vector3.forward);
            }

            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * half;
                Vector3 outward = Vector3.right * side;
                buffer.AddTriangleFacing(0, P(x, -0.05f, 0f), P(x, low, knee), P(x, -0.3f, knee), outward);
                buffer.AddQuadFacing(0, P(x, -0.3f, knee), P(x, low, knee), P(x, high, length), P(x, -0.3f, length), outward);
            }

            buffer.MergeTinted(new Color?[]
            {
                new Color(0.42f, 0.33f, 0.24f), new Color(0.82f, 0.60f, 0.10f), new Color(0.10f, 0.10f, 0.11f),
            });
            return buffer.ToMesh(name, new List<int>());
        }
}
}

using UnityEngine;
using B = Horizon.World.BuildingMeshes;

namespace Horizon.World
{
    /// <summary>
    /// Hochstadt: four rings of one city. Villas outside, mansarded blocks with shops under them further
    /// in, and in the middle six kinds of tower, so that no two standing together share an outline.
    /// </summary>
    public static class CityMeshes
    {
        /// <summary>Floor to floor, metres.</summary>
        public const float Storey = 3.4f;

        private static readonly int[] Render =
        {
            B.SandSubmesh, B.WhiteSubmesh, B.RoseSubmesh, B.SageSubmesh, B.WallSubmesh(0), B.SkySubmesh, B.WallSubmesh(1),
        };

        private static readonly int[] Cloth = { B.RedSubmesh, B.GreenSubmesh, B.BlueSubmesh, B.YellowSubmesh };

        // --- Houses.

        /// <summary>Three or four floors, a cornice between each kind of floor, and a mansard on top.</summary>
        public static void AddTownHouse(VegetationMeshBuffer buffer, in PlantPlacement place,
            in BuildingFootprint foot, float litChance)
        {
            var random = new PlantRandom(place.Seed);
            float w = foot.HalfWidth;
            float d = foot.HalfDepth;
            float z = foot.Forward;
            int wall = Render[(int)(place.Seed % (uint)Render.Length)];
            Gruenderzeit(buffer, place, 0f, z, w, d, foot.Height, wall, 3, litChance, true, ref random);
        }

        private static void Gruenderzeit(VegetationMeshBuffer buffer, in PlantPlacement place, float x, float z, float w,
            float d, float top, int wall, int columns, float litChance, bool shop, ref PlantRandom random)
        {
            const float ground = 4.1f;
            int floors = Mathf.Max(1, Mathf.RoundToInt((top - ground) / Storey));
            float storey = (top - ground) / floors;
            int roof = random.Chance(0.55f) ? B.SlateSubmesh : random.Chance(0.5f) ? B.CopperSubmesh : B.RoofSubmesh(1);
            int trim = wall == B.WhiteSubmesh ? B.SandSubmesh : B.WhiteSubmesh;

            BuildingKit.Box(buffer, place, B.StoneSubmesh, x, -1.6f, z, w + 0.08f, 2.1f, d + 0.08f);
            BuildingKit.Walls(buffer, place, B.StoneSubmesh, x, z, w, d, 0.4f, ground, 0.8f);
            BuildingKit.Walls(buffer, place, wall, x, z, w, d, ground, top, 0.7f);

            var front = new Facade(buffer, place, 0, x, z, w, d);
            var back = new Facade(buffer, place, 2, x, z, w, d);
            front.Slab(trim, 0f, ground - 0.1f, w + 0.1f, 0.3f, 0f, 0.26f);
            front.Slab(trim, 0f, top - 0.32f, w + 0.12f, 0.36f, 0f, 0.5f);
            for (int i = 0; i < columns * 2; i++)
            {
                front.Slab(trim, Mathf.Lerp(-w + 0.2f, w - 0.2f, i / (columns * 2f - 1f)), top - 0.62f, 0.09f, 0.3f, 0f, 0.36f);
            }

            if (shop)
            {
                int cloth = Cloth[(int)((place.Seed >> 7) % 4)];
                int shops = Mathf.Max(1, Mathf.RoundToInt(w / 6f));
                float half = w / shops;
                for (int i = 0; i < shops; i++)
                {
                    float at = -w + half * (i * 2 + 1);
                    front.Shop(at, half * 0.92f, ground - 0.35f, random.Chance(0.6f) ? B.BlackSubmesh : B.TimberSubmesh,
                        Cloth[(int)((place.Seed >> (7 + i)) % 4)], 0.88f, ref random);
                    if (random.Chance(0.55f))
                    {
                        front.Awning(at, ground - 0.75f, half * 0.86f, 1.5f, cloth, B.WhiteSubmesh);
                    }
                }
            }
            else
            {
                front.Door(0f, 0.3f, 0.8f, 2.7f, B.GreenSubmesh, trim, B.GlassSubmesh(ref random, litChance));
                for (int i = 0; i < columns; i++)
                {
                    float at = Column(i, columns, w);
                    if (Mathf.Abs(at) > 1.5f)
                    {
                        front.Window(at, 1.2f, 0.62f, 1.9f, trim, B.GlassSubmesh(ref random, litChance));
                    }
                }
            }

            // A bay up the middle on some, balconies on others: enough that a terrace has a rhythm.
            float pick = random.Range(0f, 1f);
            for (int f = 0; f < floors; f++)
            {
                float y = ground + f * storey;
                float tall = f == 0 ? 2.15f : 1.8f;
                float half = Mathf.Min(0.62f, w / columns * 0.42f);
                for (int i = 0; i < columns; i++)
                {
                    float at = Column(i, columns, w);
                    front.Window(at, y + 0.8f, half, tall, trim, B.GlassSubmesh(ref random, litChance));
                    front.Slab(trim, at, y + 0.62f, half + 0.18f, 0.12f, 0f, 0.2f);
                    if (f == 0)
                    {
                        front.Triangle(trim, new Vector2(at - half - 0.2f, y + 0.95f + tall),
                            new Vector2(at + half + 0.2f, y + 0.95f + tall), new Vector2(at, y + 1.35f + tall), 0.08f);
                    }
                    else if (f == floors - 1)
                    {
                        front.Slab(trim, at, y + 0.9f + tall, half + 0.16f, 0.12f, 0f, 0.14f);
                    }

                    // The yard side has the panes and none of the dress.
                    back.Pane(B.GlassSubmesh(ref random, litChance * 0.6f), at - half, y + 0.8f, at + half, y + 0.8f + tall, 0.05f);
                }

                if (pick < 0.4f && f < floors - 1 && columns >= 3)
                {
                    front.Balcony(Column(columns / 2, columns, w), y + 0.66f, half + 0.75f, 1.05f, trim, B.BlackSubmesh, 9);
                }

                if (columns <= 4)
                {
                    for (int side = 1; side <= 3; side += 2)
                    {
                        var flank = new Facade(buffer, place, side, x, z, w, d);
                        flank.Window(d * 0.4f, y + 0.85f, 0.5f, tall - 0.2f, trim, B.GlassSubmesh(ref random, litChance * 0.5f), false);
                    }
                }
            }

            // The mansard, with a dormer over every other window.
            const float rise = 2.7f;
            BuildingKit.Taper(buffer, place, roof, x, z, w + 0.1f, d + 0.1f, top + 0.04f, w - 1.0f, d - 1.05f, top + rise, B.SteelSubmesh);
            BuildingKit.Box(buffer, place, trim, x, top + rise - 0.05f, z + d - 1.05f, w - 0.95f, 0.14f, 0.08f);
            for (int i = 0; i < columns; i++)
            {
                if (columns > 4 && i % 2 == 1)
                {
                    continue;
                }

                BuildingKit.Dormer(buffer, place, trim, roof, trim, x + Column(i, columns, w), top + 0.3f, z + d - 0.12f, 0.68f, 1.5f,
                    1.3f, litChance, ref random);
            }

            for (int i = -1; i <= 1; i += 2)
            {
                BuildingKit.Chimney(buffer, place, B.BrickSubmesh, x + i * (w - 0.7f), z - d * 0.25f, top + 0.4f, top + rise + 1.1f);
            }
        }

        private static float Column(int i, int columns, float half)
        {
            return -half + half * 2f * (i + 0.5f) / columns;
        }

        /// <summary>A house in its own garden, in one of four hands.</summary>
        public static void AddVilla(VegetationMeshBuffer buffer, in PlantPlacement place,
            in BuildingFootprint foot, float litChance)
        {
            var random = new PlantRandom(place.Seed);
            float w = foot.HalfWidth;
            float d = foot.HalfDepth;
            switch (place.Seed % 4)
            {
                case 0:
                    Modern(buffer, place, w, d, litChance, ref random);
                    break;
                case 1:
                    Barn(buffer, place, w, d, litChance, ref random);
                    break;
                default:
                    Classic(buffer, place, w, d, foot.Height, litChance, ref random);
                    break;
            }
        }

        /// <summary>Two white boxes pushed across each other, the upper one in timber, glass to the floor.</summary>
        private static void Modern(VegetationMeshBuffer buffer, in PlantPlacement p, float w, float d, float litChance,
            ref PlantRandom random)
        {
            float hand = random.Chance(0.5f) ? 1f : -1f;
            int upper = random.Chance(0.5f) ? B.TimberPaleSubmesh : random.Chance(0.5f) ? B.SteelSubmesh : B.WhiteSubmesh;
            float w0 = w * 0.78f;
            float x0 = -hand * (w - w0);
            float w1 = w * 0.74f;
            float x1 = hand * (w - w1);
            BuildingKit.Box(buffer, p, B.StoneSubmesh, 0f, -1.4f, 0f, w + 0.05f, 1.6f, d + 0.05f);
            BuildingKit.Walls(buffer, p, B.WhiteSubmesh, x0, -0.3f, w0, d - 0.3f, 0.15f, 3.1f, 0.8f);
            BuildingKit.FlatRoof(buffer, p, B.WhiteSubmesh, B.SteelSubmesh, x0, -0.3f, w0, d - 0.3f, 3.1f, 0.35f, 0.05f);
            BuildingKit.Box(buffer, p, B.WhiteSubmesh, x1, 3.05f, 0.35f, w1 + 0.04f, 0.2f, d - 0.31f, 0.75f);
            BuildingKit.Walls(buffer, p, upper, x1, 0.35f, w1, d - 0.35f, 3.2f, 6.1f, 0.85f);
            BuildingKit.FlatRoof(buffer, p, B.WhiteSubmesh, B.SteelSubmesh, x1, 0.35f, w1, d - 0.35f, 6.1f, 0.3f, 0.16f);

            var low = new Facade(buffer, p, 0, x0, -0.3f, w0, d - 0.3f);
            var high = new Facade(buffer, p, 0, x1, 0.35f, w1, d - 0.35f);
            for (int i = 0; i < 3; i++)
            {
                float x = -hand * w0 * 0.34f + (i - 1) * w0 * 0.36f;
                low.Pane(B.BlackSubmesh, x - w0 * 0.18f, 0.2f, x + w0 * 0.18f, 2.75f, 0.03f);
                low.Pane(B.GlassSubmesh(ref random, litChance), x - w0 * 0.165f, 0.28f, x + w0 * 0.165f, 2.66f, 0.05f);
            }

            low.Door(hand * w0 * 0.7f, 0.15f, 0.6f, 2.25f, Cloth[(int)((p.Seed >> 5) % 4)], B.BlackSubmesh);
            high.Pane(B.BlackSubmesh, -w1 * 0.72f, 3.95f, w1 * 0.72f, 5.5f, 0.03f);
            for (int i = 0; i < 4; i++)
            {
                float x = Mathf.Lerp(-w1 * 0.53f, w1 * 0.53f, i / 3f);
                high.Pane(B.GlassSubmesh(ref random, litChance), x - w1 * 0.165f, 4.02f, x + w1 * 0.165f, 5.43f, 0.05f);
            }

            for (int side = 1; side <= 3; side++)
            {
                var face = new Facade(buffer, p, side, x1, 0.35f, w1, d - 0.35f);
                face.Pane(B.BlackSubmesh, -1.3f, 4.2f, 1.3f, 5.3f, 0.03f);
                face.Pane(B.GlassSubmesh(ref random, litChance * 0.5f), -1.22f, 4.28f, 1.22f, 5.22f, 0.05f);
            }

            // The upper box stands on a post where nothing is under it.
            BuildingKit.Box(buffer, p, B.SteelSubmesh, hand * (w - 0.3f), -0.4f, d - 0.6f, 0.09f, 3.5f, 0.09f);
        }

        /// <summary>One steep plain roof to the street, black glass in a pale gable.</summary>
        private static void Barn(VegetationMeshBuffer buffer, in PlantPlacement p, float w, float d, float litChance,
            ref PlantRandom random)
        {
            float half = Mathf.Min(w, 4.4f);
            int wall = random.Chance(0.5f) ? B.WhiteSubmesh : random.Chance(0.5f) ? B.TimberPaleSubmesh : B.SandSubmesh;
            const float eave = 3.6f;
            float ridge = eave + half * 1.0f;
            float side = random.Chance(0.5f) ? 1f : -1f;
            BuildingKit.Box(buffer, p, B.StoneSubmesh, 0f, -1.4f, 0f, w + 0.05f, 1.65f, d + 0.05f);
            float x = side * (w - half);
            BuildingKit.Walls(buffer, p, wall, x, 0f, half, d, 0.2f, eave, 0.8f);
            BuildingKit.GableRoof(buffer, p, wall, B.SlateSubmesh, B.BlackSubmesh, x, 0f, half, d, eave, ridge, 0.18f, 0.35f, true, ref random);
            var front = new Facade(buffer, p, 0, x, 0f, half, d);
            for (int i = -1; i <= 1; i++)
            {
                float at = i * half * 0.42f;
                front.Pane(B.BlackSubmesh, at - half * 0.2f, 0.25f, at + half * 0.2f, 2.8f, 0.03f);
                front.Pane(B.GlassSubmesh(ref random, litChance), at - half * 0.185f, 0.32f, at + half * 0.185f, 2.72f, 0.05f);
                front.Pane(B.BlackSubmesh, at - half * 0.2f, 3.15f, at + half * 0.2f, 4.95f, 0.03f);
                front.Pane(B.GlassSubmesh(ref random, litChance), at - half * 0.185f, 3.22f, at + half * 0.185f, 4.88f, 0.05f);
            }

            front.Triangle(B.BlackSubmesh, new Vector2(-half * 0.46f, 5.1f), new Vector2(half * 0.46f, 5.1f), new Vector2(0f, 5.1f + half * 0.46f), 0.03f);
            front.Balcony(0f, 3.1f, half * 0.68f, 1.0f, B.ConcreteSubmesh, B.BlackSubmesh, 10);

            // The garage beside it, with the door that says which side is the drive.
            float gw = w - half;
            if (gw > 1.2f)
            {
                float gx = -side * half;
                BuildingKit.Walls(buffer, p, B.TimberPaleSubmesh, gx, -0.8f, gw, d - 0.8f, 0.1f, 2.8f, 0.85f);
                BuildingKit.FlatRoof(buffer, p, B.WhiteSubmesh, B.GardenSubmesh, gx, -0.8f, gw, d - 0.8f, 2.8f, 0.25f, 0.1f);
                var garage = new Facade(buffer, p, 0, gx, -0.8f, gw, d - 0.8f);
                for (int i = 0; i < 4; i++)
                {
                    garage.Pane(B.SteelSubmesh, -gw * 0.85f, 0.15f + i * 0.58f, gw * 0.85f, 0.69f + i * 0.58f, 0.04f);
                }
            }

            for (int s = 1; s <= 3; s += 2)
            {
                var flank = new Facade(buffer, p, s, x, 0f, half, d);
                for (int i = -1; i <= 1; i += 2)
                {
                    flank.Window(i * d * 0.42f, 1.0f, 0.5f, 1.4f, B.BlackSubmesh, B.GlassSubmesh(ref random, litChance * 0.5f), false);
                }
            }
        }

        /// <summary>The town villa: two floors under a hipped roof, a bay with a balcony on it, quoins.</summary>
        private static void Classic(VegetationMeshBuffer buffer, in PlantPlacement p, float w, float d, float top,
            float litChance, ref PlantRandom random)
        {
            int wall = Render[(int)((p.Seed >> 3) % (uint)Render.Length)];
            int trim = wall == B.WhiteSubmesh ? B.SandSubmesh : B.WhiteSubmesh;
            int roof = B.RoofSubmesh((int)((p.Seed >> 8) % 4));
            int shutter = random.Chance(0.5f) ? Cloth[(int)((p.Seed >> 5) % 3)] : -1;
            BuildingKit.Box(buffer, p, B.StoneSubmesh, 0f, -1.4f, 0f, w + 0.1f, 2.0f, d + 0.1f);
            BuildingKit.Walls(buffer, p, wall, 0f, 0f, w, d, 0.55f, top, 0.74f);
            BuildingKit.HipRoof(buffer, p, roof, trim, 0f, 0f, w, d, top, d * 0.72f, 0.6f);

            float bayX = (random.Chance(0.5f) ? 1f : -1f) * w * 0.46f;
            const float bay = 1.7f;
            const float reach = 1.1f;
            BuildingKit.Walls(buffer, p, wall, bayX, d + reach * 0.5f, bay, reach * 0.5f, 0f, 3.3f, 0.85f);
            BuildingKit.Box(buffer, p, trim, bayX, 3.3f, d + reach * 0.5f, bay + 0.1f, 0.18f, reach * 0.5f + 0.1f);
            var front = new Facade(buffer, p, 0, 0f, 0f, w, d);
            var bayFront = new Facade(buffer, p, 0, bayX, d + reach * 0.5f, bay, reach * 0.5f);
            for (int i = -1; i <= 1; i++)
            {
                bayFront.Window(i * bay * 0.62f, 0.95f, 0.42f, 1.75f, trim, B.GlassSubmesh(ref random, litChance));
            }

            front.Balcony(bayX, 3.48f, bay, reach, trim, B.WhiteSubmesh, 8);
            front.Window(bayX, 3.75f, 0.75f, 2.0f, trim, B.GlassSubmesh(ref random, litChance));

            float doorX = -bayX * 0.55f;
            front.Door(doorX, 0.5f, 0.55f, 2.15f, shutter >= 0 ? shutter : B.TimberSubmesh, trim, B.GlassSubmesh(ref random, litChance));
            front.Slab(roof, doorX, 2.95f, 1.05f, 0.14f, 0f, 1.05f);
            for (int i = 0; i < 3; i++)
            {
                float x = Mathf.Lerp(-w * 0.7f, w * 0.7f, i / 2f);
                if (Mathf.Abs(x - bayX) > bay + 0.4f)
                {
                    front.Window(x, 3.95f, 0.5f, 1.45f, trim, B.GlassSubmesh(ref random, litChance));
                    if (shutter >= 0)
                    {
                        front.Shutters(shutter, x, 3.95f, 0.5f, 1.45f);
                    }
                }
            }

            for (int side = 1; side <= 3; side++)
            {
                var face = new Facade(buffer, p, side, 0f, 0f, w, d);
                for (int i = -1; i <= 1; i += 2)
                {
                    face.Window(i * face.Half * 0.45f, 1.2f, 0.48f, 1.4f, trim, B.GlassSubmesh(ref random, litChance * 0.5f), false);
                    face.Window(i * face.Half * 0.45f, 3.95f, 0.48f, 1.4f, trim, B.GlassSubmesh(ref random, litChance * 0.5f), false);
                }
            }

            BuildingKit.Dormer(buffer, p, trim, roof, trim, 0f, top + 0.7f, d - 0.6f, 0.75f, 1.2f, 1.6f, litChance, ref random);
            BuildingKit.Chimney(buffer, p, B.BrickSubmesh, w * 0.4f, -d * 0.2f, top + 0.5f, top + d * 0.72f + 0.6f);
        }

        // --- Blocks.

        /// <summary>
        /// A stretch of street wall. Two blocks in three are the old city, split into the two or three
        /// houses it was really built as; the third is an office that replaced one.
        /// </summary>
        public static void AddBlock(VegetationMeshBuffer buffer, in PlantPlacement place, in BuildingFootprint foot,
            float litChance)
        {
            var random = new PlantRandom(place.Seed);
            float w = foot.HalfWidth;
            float d = foot.HalfDepth;
            if (place.Seed % 3 == 0)
            {
                Office(buffer, place, w, d, foot.Height, litChance, ref random);
                return;
            }

            int parts = random.Chance(0.5f) ? 2 : 3;
            float half = w / parts;
            for (int i = 0; i < parts; i++)
            {
                int wall = Render[(int)((place.Seed / 7u + (uint)i * 3u) % (uint)Render.Length)];
                float top = foot.Height - (random.Chance(0.4f) && foot.Height > 14f ? Storey : 0f) + random.Range(-0.35f, 0.35f);
                Gruenderzeit(buffer, place, -w + half * (i * 2 + 1), 0f, half, d, top, wall, parts == 2 ? 4 : 3, litChance, true,
                    ref random);
            }
        }

        private static void Office(VegetationMeshBuffer buffer, in PlantPlacement p, float w, float d, float top,
            float litChance, ref PlantRandom random)
        {
            int wall = random.Chance(0.4f) ? B.BrickSubmesh : random.Chance(0.5f) ? B.ConcreteSubmesh : B.SandSubmesh;
            const float ground = 4.4f;
            int floors = Mathf.Max(1, Mathf.RoundToInt((top - ground) / Storey));
            BuildingKit.Box(buffer, p, B.StoneSubmesh, 0f, -1.6f, 0f, w + 0.05f, 1.9f, d + 0.05f);
            BuildingKit.Walls(buffer, p, B.BlackSubmesh, 0f, 0f, w, d - 0.5f, 0.2f, ground, 0.8f);
            BuildingKit.Box(buffer, p, wall, 0f, ground - 0.3f, 0f, w, 0.35f, d, 0.8f);
            BuildingKit.Walls(buffer, p, wall, 0f, 0f, w, d, ground, top, 0.9f);

            var shop = new Facade(buffer, p, 0, 0f, 0f, w, d - 0.5f);
            for (int i = 0; i < 3; i++)
            {
                shop.Shop((i - 1) * w * 0.655f, w * 0.31f, ground - 0.4f, B.BlackSubmesh, Cloth[(int)((p.Seed >> (4 + i)) % 4)], 0.88f, ref random);
            }

            var front = new Facade(buffer, p, 0, 0f, 0f, w, d);
            for (int i = 0; i <= 3; i++)
            {
                front.Slab(wall, Mathf.Lerp(-w + 0.3f, w - 0.3f, i / 3f), -0.4f, 0.3f, ground + 0.2f, -0.5f, 0f);
            }

            const int columns = 7;
            float cell = w * 2f / columns;
            for (int side = 0; side <= 2; side += 2)
            {
                var face = new Facade(buffer, p, side, 0f, 0f, w, d);
                for (int f = 0; f < floors; f++)
                {
                    float y = ground + f * Storey + 0.55f;
                    for (int i = 0; i < columns; i++)
                    {
                        float x = Column(i, columns, w);
                        face.Pane(B.BlackSubmesh, x - cell * 0.38f, y, x + cell * 0.38f, y + 2.35f, 0.02f);
                        face.Pane(B.GlassSubmesh(ref random, litChance), x - cell * 0.35f, y + 0.08f, x + cell * 0.10f, y + 2.27f, 0.04f);
                        face.Pane(B.GlassSubmesh(ref random, litChance), x + cell * 0.13f, y + 0.08f, x + cell * 0.35f, y + 2.27f, 0.04f);
                        if (side == 0)
                        {
                            face.Slab(wall, x - cell * 0.42f, y - 0.1f, 0.09f, 2.55f, 0f, 0.32f);
                        }
                    }
                }
            }

            // Set back on the roof, and planted.
            BuildingKit.FlatRoof(buffer, p, wall, B.ConcreteSubmesh, 0f, 0f, w, d, top, 0.9f);
            BuildingKit.Walls(buffer, p, B.SpandrelSubmesh, 0f, -0.6f, w * 0.72f, d * 0.6f, top, top + 3.1f, 0.8f);
            BuildingKit.Box(buffer, p, B.WhiteSubmesh, 0f, top + 3.1f, -0.6f, w * 0.72f + 0.6f, 0.22f, d * 0.6f + 0.6f);
            var loft = new Facade(buffer, p, 0, 0f, -0.6f, w * 0.72f, d * 0.6f);
            for (int i = 0; i < 6; i++)
            {
                float x = Column(i, 6, w * 0.72f);
                loft.Pane(B.GlassSubmesh(ref random, litChance), x - w * 0.11f, top + 0.3f, x + w * 0.11f, top + 2.8f, 0.04f);
            }

            for (int i = 0; i < 5; i++)
            {
                float x = Mathf.Lerp(-w * 0.85f, w * 0.85f, i / 4f) + random.Range(-0.6f, 0.6f);
                BuildingKit.Drum(buffer, p, B.GardenSubmesh, 6, x, d - 0.9f, 0.6f, 0.75f, top + 0.4f, top + 1.2f);
                BuildingKit.Drum(buffer, p, B.GardenSubmesh, 6, x, d - 0.9f, 0.75f, 0.15f, top + 1.2f, top + 1.75f);
            }
        }

        // --- Towers.

        public static void AddTower(VegetationMeshBuffer buffer, in PlantPlacement place, in BuildingFootprint foot,
            float litChance)
        {
            var random = new PlantRandom(place.Seed);
            float w = foot.HalfWidth;
            float d = foot.HalfDepth;
            int floors = Mathf.Max(6, Mathf.RoundToInt((foot.Height - 6f) / Storey));
            BuildingKit.Box(buffer, place, B.StoneSubmesh, 0f, -2f, 0f, w + 0.6f, 2.25f, d + 0.6f);

            switch (place.Seed % 6)
            {
                case 0:
                    Slab(buffer, place, w, d, floors, litChance, ref random);
                    break;
                case 1:
                    Stepped(buffer, place, w, d, floors, litChance, ref random);
                    break;
                case 2:
                    Prism(buffer, place, Mathf.Min(w, d) * 1.05f, floors, litChance, ref random);
                    break;
                case 3:
                    Wedge(buffer, place, w, d, floors, litChance, ref random);
                    break;
                case 4:
                    Homes(buffer, place, w, d, floors, litChance, ref random);
                    break;
                default:
                    Shifted(buffer, place, w, d, floors, litChance, ref random);
                    break;
            }
        }

        /// <summary>The lobby: double height, lit all night, with a roof over the way in.</summary>
        private static void Lobby(VegetationMeshBuffer buffer, in PlantPlacement p, float w, float d, int frame, ref PlantRandom random)
        {
            BuildingKit.Walls(buffer, p, B.BlackSubmesh, 0f, 0f, w, d, 0.2f, 6f, 0.7f);
            for (int side = 0; side < 4; side++)
            {
                var face = new Facade(buffer, p, side, 0f, 0f, w, d);
                int bays = Mathf.RoundToInt(face.Half / 1.6f);
                for (int i = 0; i < bays; i++)
                {
                    float x = Column(i, bays, face.Half);
                    float cell = face.Half / bays;
                    face.Pane(B.GlassSubmesh(ref random, 0.85f), x - cell * 0.92f, 0.4f, x + cell * 0.92f, 5.2f, 0.04f);
                }
            }

            var front = new Facade(buffer, p, 0, 0f, 0f, w, d);
            front.Slab(frame, 0f, 3.6f, 3.4f, 0.22f, 0f, 2.6f);
            for (int i = -1; i <= 1; i += 2)
            {
                front.Slab(frame, i * 3.1f, -0.5f, 0.09f, 4.1f, 2.3f, 2.48f);
                BuildingKit.Box(buffer, p, B.ConcreteSubmesh, i * 5.2f, -0.4f, d + 2f, 1.3f, 0.95f, 0.6f);
                BuildingKit.Box(buffer, p, B.GardenSubmesh, i * 5.2f, 0.5f, d + 2f, 1.15f, 0.5f, 0.45f);
            }
        }

        /// <summary>
        /// Glass from floor to floor, a pane to a column. Which floors are awake is rolled by floor, so a
        /// tower at night is bands of light with gaps in them and not noise.
        /// </summary>
        private static void Curtain(in Facade face, float y, int floors, int columns, float gap, float height, float litChance,
            ref PlantRandom random)
        {
            float cell = face.Half * 2f / columns;
            for (int f = 0; f < floors; f++)
            {
                float awake = random.Chance(litChance) ? 0.82f : 0.16f;
                float y0 = y + f * Storey + (Storey - height) * 0.5f;
                for (int i = 0; i < columns; i++)
                {
                    float x = Column(i, columns, face.Half);
                    face.Pane(B.GlassSubmesh(ref random, awake), x - cell * 0.5f + gap, y0, x + cell * 0.5f - gap, y0 + height, 0.05f);
                }
            }
        }

        private static void Body(VegetationMeshBuffer buffer, in PlantPlacement p, int wall, float x, float z, float w, float d,
            float y, int floors, float gap, float height, float litChance, ref PlantRandom random)
        {
            BuildingKit.Walls(buffer, p, wall, x, z, w, d, y, y + floors * Storey, 0.9f);
            for (int side = 0; side < 4; side++)
            {
                var face = new Facade(buffer, p, side, x, z, w, d);
                Curtain(face, y, floors, Mathf.Max(3, Mathf.RoundToInt(face.Half * 2f / 2.7f)), gap, height, litChance, ref random);
            }
        }

        /// <summary>Two thin slabs of glass either side of a concrete spine that outgrows them both.</summary>
        private static void Slab(VegetationMeshBuffer buffer, in PlantPlacement p, float w, float d, int floors, float litChance,
            ref PlantRandom random)
        {
            Lobby(buffer, p, w, d, B.WhiteSubmesh, ref random);
            float half = d * 0.40f;
            int lower = Mathf.RoundToInt(floors * 0.82f);
            Body(buffer, p, B.SpandrelSubmesh, 0f, d - half, w, half, 6f, floors, 0.06f, 2.7f, litChance, ref random);
            Body(buffer, p, B.SpandrelSubmesh, 0f, -d + half, w * 0.94f, half, 6f, lower, 0.06f, 2.7f, litChance, ref random);
            float top = 6f + floors * Storey;
            BuildingKit.Box(buffer, p, B.WhiteSubmesh, 0f, 5.8f, 0f, w * 0.88f, top - 1.8f, d - half * 2f + 0.2f);
            BuildingKit.FlatRoof(buffer, p, B.WhiteSubmesh, B.SteelSubmesh, 0f, d - half, w, half, top, 1.5f, 0.12f);
            BuildingKit.FlatRoof(buffer, p, B.WhiteSubmesh, B.SteelSubmesh, 0f, -d + half, w * 0.94f, half, 6f + lower * Storey, 1.2f, 0.12f);
            var front = new Facade(buffer, p, 0, 0f, d - half, w, half);
            for (int i = 0; i <= 8; i++)
            {
                front.Slab(B.WhiteSubmesh, Mathf.Lerp(-w + 0.08f, w - 0.08f, i / 8f), 6f, 0.07f, top - 6f, 0f, 0.42f);
            }

            Mast(buffer, p, 0f, 0f, top + 4f, random.Range(8f, 14f));
        }

        /// <summary>The old skyscraper: stone piers, three setbacks and a copper crown.</summary>
        private static void Stepped(VegetationMeshBuffer buffer, in PlantPlacement p, float w, float d, int floors, float litChance,
            ref PlantRandom random)
        {
            int stone = random.Chance(0.5f) ? B.SandSubmesh : B.BrickSubmesh;
            Lobby(buffer, p, w, d, B.CopperSubmesh, ref random);
            float y = 6f;
            float shrink = 1f;
            int left = floors + 2;
            for (int tier = 0; tier < 3; tier++)
            {
                int n = tier == 2 ? left : Mathf.Max(3, Mathf.RoundToInt(left * (tier == 0 ? 0.42f : 0.55f)));
                left -= n;
                float tw = w * shrink;
                float td = d * shrink;
                Body(buffer, p, B.SpandrelSubmesh, 0f, 0f, tw, td, y, n, 0.42f, 2.1f, litChance, ref random);
                float top = y + n * Storey;
                for (int side = 0; side < 4; side++)
                {
                    var face = new Facade(buffer, p, side, 0f, 0f, tw, td);
                    int columns = Mathf.Max(3, Mathf.RoundToInt(face.Half * 2f / 2.7f));
                    for (int i = 0; i <= columns; i++)
                    {
                        float x = Mathf.Lerp(-face.Half + 0.3f, face.Half - 0.3f, i / (float)columns);
                        face.Slab(stone, x, y - 0.2f, i == 0 || i == columns ? 0.62f : 0.34f, top - y + (i % 2 == 0 ? 1.5f : 0.7f), 0f, 0.3f);
                    }
                }

                BuildingKit.Box(buffer, p, stone, 0f, top - 0.1f, 0f, tw + 0.1f, 0.5f, td + 0.1f);
                y = top + 0.3f;
                shrink *= 0.76f;
            }

            float r = shrink / 0.76f;
            BuildingKit.Taper(buffer, p, B.CopperSubmesh, 0f, 0f, w * r * 0.9f, d * r * 0.9f, y, w * r * 0.5f, d * r * 0.5f, y + 4.5f);
            BuildingKit.Taper(buffer, p, B.CopperSubmesh, 0f, 0f, w * r * 0.5f, d * r * 0.5f, y + 4.5f, 0.1f, 0.1f, y + 13f);
            Mast(buffer, p, 0f, 0f, y + 12.5f, 7f);
        }

        /// <summary>Eight sides of glass that lean in towards the top and end in a cut crown.</summary>
        private static void Prism(VegetationMeshBuffer buffer, in PlantPlacement p, float r, int floors, float litChance,
            ref PlantRandom random)
        {
            Lobby(buffer, p, r, r, B.WhiteSubmesh, ref random);
            float facing = Mathf.Atan2(p.Forward.x, p.Forward.z);
            float edge = Mathf.Tan(Mathf.PI / 8f);
            int tiers = 3;
            int per = Mathf.Max(3, (floors + 2) / tiers);
            float y = 6f;
            for (int t = 0; t < tiers; t++)
            {
                float a = r * (1f - t * 0.09f);
                BuildingKit.Drum(buffer, p, B.SteelSubmesh, 8, 0f, 0f, (a + 0.3f) / Mathf.Cos(Mathf.PI / 8f), (a + 0.3f) / Mathf.Cos(Mathf.PI / 8f),
                    y - 0.35f, y, 1f, -1, 0.5f);
                for (int i = 0; i < 8; i++)
                {
                    var turned = new PlantPlacement(p.Position, p.Up, facing + i * Mathf.PI / 4f, p.Scale, p.Seed);
                    var face = new Facade(buffer, turned, 0, 0f, 0f, a * edge, a);
                    face.Pane(B.SpandrelSubmesh, -face.Half, y, face.Half, y + per * Storey, 0f);
                    Curtain(face, y, per, 3, 0.05f, 2.9f, litChance, ref random);
                    face.Slab(B.WhiteSubmesh, face.Half, y, 0.13f, per * Storey, -0.2f, 0.16f);
                }

                y += per * Storey;
            }

            float top = r * (1f - (tiers - 1) * 0.09f) / Mathf.Cos(Mathf.PI / 8f);
            BuildingKit.Drum(buffer, p, B.SteelSubmesh, 8, 0f, 0f, top, top, y, y + 0.4f, 1f, -1, 0.5f);
            BuildingKit.Drum(buffer, p, B.SpandrelSubmesh, 8, 0f, 0f, top * 0.8f, top * 0.5f, y + 0.4f, y + 5f, 1f, B.WhiteSubmesh, 0.5f);
            Mast(buffer, p, 0f, 0f, y + 5f, random.Range(10f, 18f));
        }

        /// <summary>One face stands straight and the roof runs down from it like a sail.</summary>
        private static void Wedge(VegetationMeshBuffer buffer, in PlantPlacement p, float w, float d, int floors, float litChance,
            ref PlantRandom random)
        {
            Lobby(buffer, p, w, d, B.SteelSubmesh, ref random);
            Body(buffer, p, B.SpandrelSubmesh, 0f, 0f, w, d, 6f, floors, 0.05f, 2.95f, litChance, ref random);
            float y = 6f + floors * Storey;
            float hand = random.Chance(0.5f) ? 1f : -1f;
            float rise = w * 1.05f;
            Vector3 a = p.ToWorld(-w * hand, y, d), b = p.ToWorld(w * hand, y, d), c = p.ToWorld(w * hand, y + rise, d);
            Vector3 a1 = p.ToWorld(-w * hand, y, -d), b1 = p.ToWorld(w * hand, y, -d), c1 = p.ToWorld(w * hand, y + rise, -d);
            if (hand > 0f)
            {
                buffer.AddTriangleFacing(B.WhiteSubmesh, a, b, c, p.Forward);
                buffer.AddTriangleFacing(B.WhiteSubmesh, b1, a1, c1, -p.Forward);
                buffer.AddQuadFacing(B.WhiteSubmesh, b, b1, c1, c, p.Right);
                buffer.AddQuadFacing(B.SpandrelSubmesh, a, c, c1, a1, p.Up);
            }
            else
            {
                buffer.AddTriangleFacing(B.WhiteSubmesh, b, a, c, p.Forward);
                buffer.AddTriangleFacing(B.WhiteSubmesh, a1, b1, c1, -p.Forward);
                buffer.AddQuadFacing(B.WhiteSubmesh, b1, b, c, c1, -p.Right);
                buffer.AddQuadFacing(B.SpandrelSubmesh, c, a, a1, c1, p.Up);
            }

            // Glass on the slope, in strips, which is where the evening ends up.
            for (int i = 0; i < 6; i++)
            {
                float t0 = (i + 0.08f) / 6f;
                float t1 = (i + 0.92f) / 6f;
                Vector3 lift = p.Up * 0.09f * p.Scale;
                Vector3 q0 = Vector3.Lerp(a, c, t0) + lift, q1 = Vector3.Lerp(a, c, t1) + lift;
                Vector3 q2 = Vector3.Lerp(a1, c1, t1) + lift, q3 = Vector3.Lerp(a1, c1, t0) + lift;
                int slot = B.GlassSubmesh(ref random, 0.4f);
                if (hand > 0f)
                {
                    buffer.AddQuadFacing(slot, q0, q1, q2, q3, p.Up);
                }
                else
                {
                    buffer.AddQuadFacing(slot, q1, q0, q3, q2, p.Up);
                }
            }

            for (int side = 0; side <= 2; side += 2)
            {
                var face = new Facade(buffer, p, side, 0f, 0f, w, d);
                for (int i = -1; i <= 1; i += 2)
                {
                    face.Slab(B.WhiteSubmesh, i * (w - 0.3f), 6f, 0.35f, floors * Storey, 0f, 0.3f);
                }
            }
        }

        /// <summary>Flats: a balcony on every floor, stepping from side to side as they go up, with plants on them.</summary>
        private static void Homes(VegetationMeshBuffer buffer, in PlantPlacement p, float w, float d, int floors, float litChance,
            ref PlantRandom random)
        {
            int wall = random.Chance(0.5f) ? B.WhiteSubmesh : B.SandSubmesh;
            int warm = random.Chance(0.5f) ? B.TimberPaleSubmesh : B.RoseSubmesh;
            Lobby(buffer, p, w * 0.86f, d * 0.86f, B.WhiteSubmesh, ref random);
            float bw = w * 0.86f;
            float bd = d * 0.86f;
            float top = 6f + floors * Storey;
            BuildingKit.Walls(buffer, p, wall, 0f, 0f, bw, bd, 6f, top, 0.85f);
            for (int f = 0; f < floors; f++)
            {
                float y = 6f + f * Storey;
                BuildingKit.Box(buffer, p, B.WhiteSubmesh, 0f, y - 0.14f, 0f, bw + 0.35f, 0.24f, bd + 0.35f, 0.94f);
                for (int side = 0; side < 4; side++)
                {
                    var face = new Facade(buffer, p, side, 0f, 0f, bw, bd);
                    float shift = ((f + side) % 3 - 1) * face.Half * 0.3f;
                    for (int i = 0; i < 4; i++)
                    {
                        float x = Column(i, 4, face.Half);
                        face.Pane(i % 2 == (f & 1) ? warm : B.SteelSubmesh, x - face.Half * 0.21f, y + 0.2f, x + face.Half * 0.21f, y + 2.75f, 0.03f);
                        face.Pane(B.GlassSubmesh(ref random, litChance * 0.8f), x - face.Half * 0.16f, y + 0.25f, x + face.Half * 0.16f, y + 2.65f, 0.06f);
                    }

                    float half = face.Half * 0.56f;
                    face.Slab(B.WhiteSubmesh, shift, y - 0.16f, half, 0.22f, 0.3f, 1.7f);
                    face.Slab(B.SteelSubmesh, shift, y + 0.06f, half, 0.85f, 1.62f, 1.68f);
                    if (random.Chance(0.45f))
                    {
                        face.Slab(B.GardenSubmesh, shift + random.Range(-0.5f, 0.5f) * half, y + 0.7f, half * 0.4f, 0.55f, 1.3f, 1.82f);
                    }
                }
            }

            BuildingKit.FlatRoof(buffer, p, wall, B.ConcreteSubmesh, 0f, 0f, bw, bd, top, 1.1f, 0.3f);
            BuildingKit.Walls(buffer, p, warm, 0f, 0f, bw * 0.5f, bd * 0.5f, top, top + 3.4f, 0.8f);
            BuildingKit.Box(buffer, p, B.WhiteSubmesh, 0f, top + 3.4f, 0f, bw * 0.72f, 0.25f, bd * 0.72f);
            for (int i = 0; i < 6; i++)
            {
                float x = random.Range(-0.85f, 0.85f) * bw;
                float z = (i % 2 == 0 ? 1f : -1f) * bd * 0.8f;
                BuildingKit.Drum(buffer, p, B.GardenSubmesh, 6, x, z, 0.9f, 1.1f, top + 0.6f, top + 2f);
                BuildingKit.Drum(buffer, p, B.GardenSubmesh, 6, x, z, 1.1f, 0.2f, top + 2f, top + 3.1f);
            }
        }

        /// <summary>Boxes of glass set down on each other a little out of true, a dark floor between each.</summary>
        private static void Shifted(VegetationMeshBuffer buffer, in PlantPlacement p, float w, float d, int floors, float litChance,
            ref PlantRandom random)
        {
            int frame = random.Chance(0.5f) ? B.WhiteSubmesh : B.TimberPaleSubmesh;
            Lobby(buffer, p, w * 0.9f, d * 0.9f, frame, ref random);
            const int boxes = 4;
            int per = Mathf.Max(2, floors / boxes);
            float y = 6f;
            float bw = w * 0.84f;
            float bd = d * 0.84f;
            for (int i = 0; i < boxes; i++)
            {
                float x = (i % 2 == 0 ? 1f : -1f) * w * 0.13f;
                float z = (i % 4 < 2 ? 1f : -1f) * d * 0.11f;
                BuildingKit.Box(buffer, p, B.BlackSubmesh, 0f, y - 0.05f, 0f, bw * 0.84f, 1.3f, bd * 0.84f);
                y += 1.2f;
                BuildingKit.Box(buffer, p, frame, x, y, z, bw + 0.25f, 0.35f, bd + 0.25f);
                Body(buffer, p, B.SpandrelSubmesh, x, z, bw, bd, y + 0.3f, per, 0.07f, 2.75f, litChance, ref random);
                float top = y + 0.3f + per * Storey;
                for (int side = 0; side < 4; side++)
                {
                    var face = new Facade(buffer, p, side, x, z, bw, bd);
                    face.Slab(frame, -face.Half + 0.1f, y + 0.3f, 0.3f, per * Storey, 0f, 0.25f);
                    face.Slab(frame, face.Half - 0.1f, y + 0.3f, 0.3f, per * Storey, 0f, 0.25f);
                }

                BuildingKit.Box(buffer, p, frame, x, top, z, bw + 0.25f, 0.4f, bd + 0.25f);
                y = top + 0.4f;
            }

            BuildingKit.Box(buffer, p, B.SteelSubmesh, 0f, y, 0f, bw * 0.4f, 2.4f, bd * 0.4f);
            Mast(buffer, p, bw * 0.2f, 0f, y + 2.4f, 6f);
        }

        /// <summary>A mast with a red lamp on it. It is on the lamps' own material, so it comes on with them.</summary>
        internal static void Mast(VegetationMeshBuffer buffer, in PlantPlacement p, float x, float z, float y, float height)
        {
            BuildingKit.Drum(buffer, p, B.SteelSubmesh, 5, x, z, 0.32f, 0.10f, y, y + height);
            BuildingKit.Box(buffer, p, B.RedSubmesh, x, y + height * 0.45f, z, 0.42f, 0.5f, 0.42f);
            BuildingKit.Box(buffer, p, B.LampLitSubmesh, x, y + height, z, 0.26f, 0.42f, 0.26f);
        }
    }
}

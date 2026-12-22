using UnityEngine;
using B = Horizon.World.BuildingMeshes;

namespace Horizon.World
{
    /// <summary>
    /// Seeburg: a trading port on a cold sea. Steep gables stand on the street, half of them stepped
    /// brick and half dark timber over pale plaster, each floor a hand further out than the one below.
    /// </summary>
    public static class HanseMeshes
    {
        private const float Ground = 3.3f;
        private const float Upper = 2.9f;

        private static readonly int[] Plaster = { B.WhiteSubmesh, B.SandSubmesh, B.WallSubmesh(0), B.SageSubmesh, B.RoseSubmesh };
        private static readonly int[] Shops = { B.GreenSubmesh, B.RedSubmesh, B.BlueSubmesh, B.BlackSubmesh };

        public static void AddTownHouse(VegetationMeshBuffer buffer, in PlantPlacement place,
            in BuildingFootprint foot, float litChance)
        {
            var random = new PlantRandom(place.Seed);
            float w = foot.HalfWidth;
            float d = foot.HalfDepth;
            float z = foot.Forward;
            float eave = foot.Height;
            int floors = eave > 8f ? 2 : 1;
            float ridge = eave + w * random.Range(1.12f, 1.32f);
            bool brick = place.Seed % 2 == 0;
            bool shop = random.Chance(0.62f);
            int shopColour = Shops[(int)((place.Seed >> 5) % 4)];

            if (brick)
            {
                Brick(buffer, place, foot, w, d, z, eave, ridge, floors, litChance, shop, ref random);
            }
            else
            {
                Timber(buffer, place, foot, w, d, z, eave, ridge, floors, litChance, shop, ref random);
            }

            var front = new Facade(buffer, place, 0, 0f, z, w, d);
            if (shop)
            {
                front.Shop(0f, w * 0.9f, Ground - 0.12f, B.BlackSubmesh, shopColour, 0.85f, ref random);
                if (random.Chance(0.6f))
                {
                    front.Awning(0f, Ground - 0.55f, w * 0.86f, 1.5f, shopColour, B.WhiteSubmesh);
                }
            }
            else
            {
                float doorX = w * 0.5f * (random.Chance(0.5f) ? 1f : -1f);
                front.Door(doorX, 0.05f, 0.55f, 2.2f, shopColour, B.FrameSubmesh,
                    B.GlassSubmesh(ref random, litChance));
                for (int i = 0; i < 2; i++)
                {
                    float x = -Mathf.Sign(doorX) * w * (0.12f + i * 0.5f);
                    front.Window(x, 0.95f, 0.5f, 1.45f, B.FrameSubmesh, B.GlassSubmesh(ref random, litChance));
                    front.FlowerBox(x, 0.85f, 0.5f, B.BloomSubmesh);
                }
            }

            BuildingKit.Chimney(buffer, place, B.BrickDarkSubmesh, w * 0.35f, z - d * 0.4f, eave, ridge + 0.5f);
        }

        private static void Brick(VegetationMeshBuffer buffer, in PlantPlacement place, in BuildingFootprint foot,
            float w, float d, float z, float eave, float ridge, int floors, float litChance, bool shop,
            ref PlantRandom random)
        {
            int wall = random.Chance(0.75f) ? B.BrickSubmesh : B.BrickDarkSubmesh;
            int roof = random.Chance(0.7f) ? B.RoofSubmesh((int)(place.Seed >> 4) % 2) : B.SlateSubmesh;

            BuildingKit.Box(buffer, place, B.StoneSubmesh, 0f, -1.6f, z, w + 0.06f, 1.9f, d + 0.06f);
            BuildingKit.Walls(buffer, place, wall, 0f, z, w, d, 0.25f, eave, 0.92f);
            BuildingKit.GableRoof(buffer, place, wall, roof, B.TimberSubmesh, 0f, z, w, d, eave, ridge, 0.12f, -0.1f,
                true, ref random);

            // The steps, in front of the roof and over it, each with its stone cap.
            var front = new Facade(buffer, place, 0, 0f, z, w, d);
            const int steps = 5;
            float rise = (ridge - eave + 0.5f) / steps;
            for (int i = 0; i < steps; i++)
            {
                float half = w * (1f - i / (float)steps) + 0.04f;
                front.Slab(wall, 0f, eave - (i == 0 ? 0.35f : 0f) + rise * i, half, rise + (i == 0 ? 0.35f : 0f), -0.3f, 0.09f);
                front.Slab(B.WhiteSubmesh, 0f, eave + rise * (i + 1), half + 0.05f, 0.1f, -0.36f, 0.16f);
            }

            for (int f = 0; f < floors; f++)
            {
                float y = Ground + f * Upper;
                front.Slab(B.WhiteSubmesh, 0f, y - 0.06f, w, 0.13f, 0f, 0.1f);
                Row(front, y + 0.75f, w, 3, 0.48f, 1.5f, litChance, ref random);
                Sides(buffer, place, z, w, d, y + 0.75f, 1.3f, litChance, ref random);
            }

            // Up in the gable, one floor of windows and a loading door under its beam.
            float loft = eave + rise * 0.25f;
            for (int i = -1; i <= 1; i += 2)
            {
                Arched(front, i * w * 0.42f, loft + 0.2f, 0.36f, 1.05f, litChance * 0.7f, ref random);
            }

            float hatch = eave + rise * 1.7f;
            front.Slab(B.WhiteSubmesh, 0f, hatch - 0.1f, 0.62f, 1.55f, 0f, 0.12f);
            front.Pane(B.GreenSubmesh, -0.5f, hatch, 0.5f, hatch + 1.35f, 0.15f);
            front.Slab(B.TimberSubmesh, 0f, hatch + 1.75f, 0.08f, 0.16f, 0f, 1.1f);
            front.Slab(B.BlackSubmesh, 0f, hatch + 1.35f, 0.02f, 0.4f, 0.95f, 0.99f);
        }

        private static void Timber(VegetationMeshBuffer buffer, in PlantPlacement place, in BuildingFootprint foot,
            float w, float d, float z, float eave, float ridge, int floors, float litChance, bool shop,
            ref PlantRandom random)
        {
            int plaster = Plaster[(int)((place.Seed >> 3) % (uint)Plaster.Length)];
            int wood = B.TimberSubmesh;
            int roof = B.RoofSubmesh((int)((place.Seed >> 4) % 4));

            // Each floor oversails the one under it, which is most of what makes a street of these a street.
            const float jetty = 0.24f;
            float w0 = w - jetty * 0.5f * floors;
            BuildingKit.Box(buffer, place, B.StoneSubmesh, 0f, -1.6f, z, w0 + 0.08f, 2.0f, d + 0.06f);
            BuildingKit.Walls(buffer, place, random.Chance(0.4f) ? B.BrickSubmesh : plaster, 0f, z, w0, d, 0.35f, Ground, 0.7f);

            float front = d;
            for (int f = 0; f < floors; f++)
            {
                float y = Ground + f * Upper;
                front += jetty;
                float half = (d + front) * 0.5f;
                float centre = z + (front - d) * 0.5f;
                float wide = w0 + jetty * 0.5f * (f + 1);
                float top = f == floors - 1 ? eave : y + Upper;
                BuildingKit.Box(buffer, place, wood, 0f, y - 0.12f, centre, wide + 0.04f, 0.26f, half + 0.04f, 0.8f);
                BuildingKit.Walls(buffer, place, plaster, 0f, centre, wide, half, y + 0.1f, top, 0.78f);

                var face = new Facade(buffer, place, 0, 0f, centre, wide, half);
                Frame(face, y + 0.14f, top, wide, wood);
                Row(face, y + 0.85f, wide, 3, 0.44f, 1.2f, litChance, ref random);
                if (random.Chance(0.6f))
                {
                    int bloom = random.Chance(0.6f) ? B.BloomSubmesh : B.BloomPaleSubmesh;
                    for (int i = -1; i <= 1; i++)
                    {
                        face.FlowerBox(i * wide * 0.62f, y + 0.8f, 0.46f, bloom);
                    }
                }

                for (int side = 1; side <= 3; side += 2)
                {
                    var flank = new Facade(buffer, place, side, 0f, centre, wide, half);
                    for (int i = -2; i <= 2; i++)
                    {
                        flank.Pane(wood, i * half * 0.48f - 0.09f, y + 0.14f, i * half * 0.48f + 0.09f, top, 0.03f);
                    }

                    flank.Window(half * 0.24f, y + 0.85f, 0.4f, 1.1f, B.FrameSubmesh,
                        B.GlassSubmesh(ref random, litChance * 0.5f), false);
                }
            }

            float deep = (d + front) * 0.5f;
            float middle = z + (front - d) * 0.5f;
            BuildingKit.GableRoof(buffer, place, plaster, roof, wood, 0f, middle, w, deep, eave, ridge, 0.42f, 0.34f, true,
                ref random);

            // The gable: a king post, two collars and the braces between them.
            var gable = new Facade(buffer, place, 0, 0f, middle, w, deep);
            float span = ridge - eave;
            gable.Slab(wood, 0f, eave - 0.1f, w, 0.24f, 0f, 0.1f);
            for (int i = 1; i <= 2; i++)
            {
                float y = eave + span * i * 0.32f;
                float half = w * (1f - i * 0.32f) - 0.05f;
                gable.Pane(wood, -half, y - 0.09f, half, y + 0.09f, 0.04f);
            }

            for (int i = -1; i <= 1; i += 2)
            {
                gable.Brace(wood, new Vector2(i * w * 0.9f, eave + 0.12f), new Vector2(i * w * 0.06f, ridge - 0.3f), 0.1f, 0.04f);
                gable.Brace(wood, new Vector2(i * w * 0.62f, eave + 0.1f), new Vector2(i * w * 0.36f, eave + span * 0.32f), 0.08f, 0.04f);
                gable.Window(i * w * 0.26f, eave + 0.45f, 0.38f, 0.95f, B.FrameSubmesh,
                    B.GlassSubmesh(ref random, litChance * 0.7f));
            }

            gable.Pane(wood, -0.09f, eave + span * 0.32f, 0.09f, ridge - 0.2f, 0.045f);
        }

        /// <summary>Posts, rails and the two crossed braces that everybody draws first.</summary>
        private static void Frame(in Facade face, float from, float to, float half, int wood)
        {
            float sill = from + 0.62f;
            for (int i = 0; i <= 6; i++)
            {
                float x = Mathf.Lerp(-half + 0.1f, half - 0.1f, i / 6f);
                face.Pane(wood, x - 0.085f, from, x + 0.085f, to, 0.02f);
            }

            face.Pane(wood, -half, sill - 0.08f, half, sill + 0.08f, 0.025f);
            face.Pane(wood, -half, to - 0.2f, half, to, 0.025f);
            float bay = (half * 2f - 0.2f) / 6f;
            for (int i = -1; i <= 1; i += 2)
            {
                face.Brace(wood, new Vector2(i * (half - 0.1f), from), new Vector2(i * (half - 0.1f - bay), sill), 0.07f, 0.03f);
                face.Brace(wood, new Vector2(i * (half - 0.1f - bay), from), new Vector2(i * (half - 0.1f), sill), 0.07f, 0.032f);
                face.Brace(wood, new Vector2(i * 0.02f, from), new Vector2(i * bay, sill), 0.07f, 0.03f);
            }
        }

        private static void Row(in Facade face, float sill, float half, int count, float windowHalf, float height,
            float litChance, ref PlantRandom random)
        {
            for (int i = 0; i < count; i++)
            {
                float x = count == 1 ? 0f : Mathf.Lerp(-half * 0.62f, half * 0.62f, i / (float)(count - 1));
                face.Window(x, sill, windowHalf, height, B.FrameSubmesh, B.GlassSubmesh(ref random, litChance));
            }
        }

        private static void Sides(VegetationMeshBuffer buffer, in PlantPlacement place, float z, float w, float d,
            float sill, float height, float litChance, ref PlantRandom random)
        {
            for (int side = 1; side <= 3; side++)
            {
                var face = new Facade(buffer, place, side, 0f, z, w, d);
                face.Window(-face.Half * 0.45f, sill, 0.42f, height, B.FrameSubmesh,
                    B.GlassSubmesh(ref random, litChance * 0.5f), false);
                face.Window(face.Half * 0.45f, sill, 0.42f, height, B.FrameSubmesh,
                    B.GlassSubmesh(ref random, litChance * 0.5f), false);
            }
        }

        private static void Arched(in Facade face, float x, float sill, float half, float height, float litChance,
            ref PlantRandom random)
        {
            face.Window(x, sill, half, height, B.FrameSubmesh, B.GlassSubmesh(ref random, litChance), false);
            face.Triangle(B.WhiteSubmesh, new Vector2(x - half - 0.1f, sill + height + 0.08f),
                new Vector2(x + half + 0.1f, sill + height + 0.08f), new Vector2(x, sill + height + 0.42f), 0.05f);
        }

        /// <summary>
        /// The house up the hill: brick to the first floor, a tall tiled roof with its eave to the street,
        /// and a timbered gable breaking through it over the door.
        /// </summary>
        public static void AddVilla(VegetationMeshBuffer buffer, in PlantPlacement place,
            in BuildingFootprint foot, float litChance)
        {
            var random = new PlantRandom(place.Seed);
            float w = foot.HalfWidth;
            float d = foot.HalfDepth;
            int variant = (int)(place.Seed % 3);
            int wall = variant == 0 ? B.BrickSubmesh : Plaster[(int)((place.Seed >> 3) % (uint)Plaster.Length)];
            int roof = B.RoofSubmesh((int)((place.Seed >> 6) % 4));
            int door = Shops[(int)((place.Seed >> 5) % 4)];
            bool two = random.Chance(0.55f);
            float eave = two ? 5.7f : 3.1f;
            float ridge = eave + d * random.Range(0.95f, 1.15f);

            BuildingKit.Box(buffer, place, B.StoneSubmesh, 0f, -1.4f, 0f, w + 0.1f, 1.75f, d + 0.1f);
            BuildingKit.Walls(buffer, place, wall, 0f, 0f, w, d, 0.3f, eave, 0.76f);
            if (variant == 1)
            {
                BuildingKit.HipRoof(buffer, place, roof, B.FrameSubmesh, 0f, 0f, w, d, eave, d * 0.95f, 0.5f);
            }
            else
            {
                BuildingKit.GableRoof(buffer, place, variant == 0 ? B.BrickDarkSubmesh : wall, roof, B.FrameSubmesh, 0f, 0f,
                    w, d, eave, ridge, 0.45f, 0.35f, false, ref random);
            }

            // The gable over the door.
            float bayX = random.Range(-0.35f, 0.35f) * w;
            const float bayHalf = 1.95f;
            float bayTop = Mathf.Max(eave, 4.6f);
            float reach = 0.7f;
            BuildingKit.Walls(buffer, place, wall, bayX, d * 0.5f + reach * 0.5f, bayHalf, d * 0.5f + reach * 0.5f, 0f, bayTop, 0.8f);
            BuildingKit.GableRoof(buffer, place, B.WhiteSubmesh, roof, B.TimberSubmesh, bayX, d * 0.5f + reach * 0.5f, bayHalf,
                d * 0.5f + reach * 0.5f, bayTop, bayTop + bayHalf * 1.05f, 0.34f, 0.3f, true, ref random);
            var bay = new Facade(buffer, place, 0, bayX, d * 0.5f + reach * 0.5f, bayHalf, d * 0.5f + reach * 0.5f);
            bay.Door(0f, 0.3f, 0.55f, 2.1f, door, B.FrameSubmesh, B.GlassSubmesh(ref random, litChance));
            bay.Slab(roof, 0f, 2.65f, 1.05f, 0.12f, 0f, 1f);
            bay.Window(0f, 3.25f, 0.62f, 1.15f, B.FrameSubmesh, B.GlassSubmesh(ref random, litChance));
            bay.Pane(B.TimberSubmesh, -bayHalf, bayTop - 0.08f, bayHalf, bayTop + 0.1f, 0.03f);
            bay.Pane(B.TimberSubmesh, -0.08f, bayTop, 0.08f, bayTop + bayHalf * 0.95f, 0.035f);
            for (int i = -1; i <= 1; i += 2)
            {
                bay.Brace(B.TimberSubmesh, new Vector2(i * bayHalf * 0.8f, bayTop), new Vector2(i * 0.05f, bayTop + bayHalf * 0.75f), 0.07f, 0.03f);
            }

            var front = new Facade(buffer, place, 0, 0f, 0f, w, d);
            for (int storey = 0; storey < (two ? 2 : 1); storey++)
            {
                float sill = 1.05f + storey * 2.7f;
                for (int i = -1; i <= 1; i += 2)
                {
                    float edge = bayX + i * bayHalf;
                    float room = w - i * edge;
                    if (room < 1.9f)
                    {
                        continue;
                    }

                    float x = edge + i * room * 0.52f;
                    front.Window(x, sill, Mathf.Min(0.7f, room * 0.24f), 1.3f, B.FrameSubmesh, B.GlassSubmesh(ref random, litChance));
                    if (storey == 0 && random.Chance(0.6f))
                    {
                        front.FlowerBox(x, sill - 0.1f, 0.62f, B.BloomPaleSubmesh);
                    }
                    else if (storey == 1)
                    {
                        front.Shutters(door, x, sill, Mathf.Min(0.7f, room * 0.24f), 1.3f);
                    }
                }

                Sides(buffer, place, 0f, w, d, sill, 1.2f, litChance, ref random);
            }

            BuildingKit.Chimney(buffer, place, B.BrickSubmesh, -Mathf.Sign(bayX + 0.01f) * w * 0.5f, -d * 0.3f, eave, ridge + 0.6f);
        }

        /// <summary>
        /// The Speicher: a brick warehouse on the quay, five floors of small arched windows and a column
        /// of loading doors up the middle of every gable.
        /// </summary>
        public static void AddWarehouse(VegetationMeshBuffer buffer, in PlantPlacement place,
            in BuildingFootprint foot, float litChance)
        {
            var random = new PlantRandom(place.Seed);
            float w = foot.HalfWidth;
            float d = foot.HalfDepth;
            float eave = foot.Height;
            int gables = Mathf.Max(1, Mathf.RoundToInt(w / 5.5f));
            float half = w / gables;
            int floors = Mathf.Max(1, Mathf.RoundToInt((eave - 0.6f) / 3.1f));
            float storey = (eave - 0.6f) / floors;

            BuildingKit.Box(buffer, place, B.StoneSubmesh, 0f, -1.6f, 0f, w + 0.12f, 2.3f, d + 0.12f);

            for (int g = 0; g < gables; g++)
            {
                float x = -w + half * (g * 2 + 1);
                int wall = ((place.Seed >> g) & 1) == 0 ? B.BrickSubmesh : B.BrickDarkSubmesh;
                float ridge = eave + half * 0.95f;
                BuildingKit.Walls(buffer, place, wall, x, 0f, half, d, 0.6f, eave, 0.92f);
                BuildingKit.GableRoof(buffer, place, wall, random.Chance(0.5f) ? B.CopperSubmesh : B.SlateSubmesh, wall,
                    x, 0f, half, d, eave, ridge, 0.02f, 0.1f, true, ref random);

                for (int side = 0; side <= 2; side += 2)
                {
                    var face = new Facade(buffer, place, side, x, 0f, half, d);
                    face.Slab(wall, -half + 0.3f, 0.6f, 0.3f, eave - 0.3f, 0f, 0.16f);
                    face.Slab(wall, half - 0.3f, 0.6f, 0.3f, eave - 0.3f, 0f, 0.16f);
                    face.Slab(B.WhiteSubmesh, 0f, eave - 0.05f, half, 0.16f, 0f, 0.2f);

                    for (int f = 0; f < floors; f++)
                    {
                        float y = 0.6f + f * storey;
                        face.Pane(B.CopperSubmesh, -0.62f, y + 0.12f, 0.62f, y + 2.2f, 0.06f, 0.75f);
                        face.Slab(B.StoneSubmesh, 0f, y, 0.85f, 0.12f, 0f, 0.3f);
                        for (int i = -1; i <= 1; i += 2)
                        {
                            face.Pane(B.WhiteSubmesh, i * half * 0.54f - 0.52f, y + 0.78f, i * half * 0.54f + 0.52f, y + 0.9f, 0.05f);
                            Arched(face, i * half * 0.54f, y + 0.95f, 0.42f, 1.05f, litChance, ref random);
                        }
                    }

                    face.Pane(B.CopperSubmesh, -0.55f, eave + 0.35f, 0.55f, eave + 1.7f, 0.06f, 0.75f);
                    face.Slab(B.TimberSubmesh, 0f, eave + half * 0.62f, 0.1f, 0.2f, 0f, 1.5f);
                    face.Slab(B.BlackSubmesh, 0f, eave - 1.2f, 0.025f, 1.2f + half * 0.62f, 1.3f, 1.35f);
                }
            }

            for (int side = 1; side <= 3; side += 2)
            {
                var flank = new Facade(buffer, place, side, 0f, 0f, w, d);
                for (int f = 0; f < floors; f++)
                {
                    for (int i = -1; i <= 1; i++)
                    {
                        Arched(flank, i * d * 0.55f, 0.6f + f * storey + 0.95f, 0.42f, 1.05f, litChance, ref random);
                    }
                }
            }
        }
    }
}

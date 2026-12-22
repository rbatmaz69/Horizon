using UnityEngine;
using B = Horizon.World.BuildingMeshes;

namespace Horizon.World
{
    /// <summary>
    /// Yalıköy: whitewashed boxes stacked up a hillside, with everything that is not white painted blue.
    /// Down at the harbour they grow a second floor, and it leans out over the street in timber.
    /// </summary>
    public static class AegeanMeshes
    {
        private static int Paint(uint seed) => (seed >> 4) % 5 == 0 ? B.GreenSubmesh : (seed >> 4) % 5 == 1 ? B.CopperSubmesh : B.BlueSubmesh;

        /// <summary>Two boxes, a stair up the outside, a shaded terrace and a wall in flower.</summary>
        public static void AddCubeHouse(VegetationMeshBuffer buffer, in PlantPlacement place,
            in BuildingFootprint foot, float litChance)
        {
            var random = new PlantRandom(place.Seed);
            float w = foot.HalfWidth;
            float d = foot.HalfDepth;
            int paint = Paint(place.Seed);
            float hand = random.Chance(0.5f) ? 1f : -1f;
            const float low = 3.15f;

            BuildingKit.Box(buffer, place, B.StoneSubmesh, 0f, -1.6f, 0f, w + 0.1f, 1.85f, d + 0.1f);
            BuildingKit.Walls(buffer, place, B.WhiteSubmesh, 0f, 0f, w, d, 0.2f, low, 0.96f);
            BuildingKit.FlatRoof(buffer, place, B.WhiteSubmesh, B.SandSubmesh, 0f, 0f, w, d, low, 0.7f);

            // Upstairs, over one half of the house.
            float w1 = w * random.Range(0.5f, 0.62f);
            float d1 = d * random.Range(0.72f, 0.95f);
            float x1 = hand * (w - w1);
            float z1 = -(d - d1);
            const float high = 6.05f;
            bool tiled = random.Chance(0.35f);
            BuildingKit.Walls(buffer, place, B.WhiteSubmesh, x1, z1, w1, d1, low, high, tiled ? 0.78f : 0.96f);
            if (tiled)
            {
                BuildingKit.HipRoof(buffer, place, B.RoofSubmesh((int)(place.Seed >> 7) % 2), B.WhiteSubmesh, x1, z1, w1, d1, high, 1.25f, 0.4f);
            }
            else
            {
                BuildingKit.FlatRoof(buffer, place, B.WhiteSubmesh, B.SandSubmesh, x1, z1, w1, d1, high, 0.45f);
                // The tank and its panel, which every roof on this coast has.
                float tx = x1 - hand * w1 * 0.3f;
                BuildingKit.Box(buffer, place, B.SteelSubmesh, tx, high + 0.25f, z1 - d1 * 0.4f, 0.08f, 0.6f, 0.08f);
                BuildingKit.Box(buffer, place, B.WhiteSubmesh, tx, high + 0.8f, z1 - d1 * 0.4f, 0.75f, 0.55f, 0.3f);
                buffer.AddQuadFacing(B.SpandrelSubmesh, place.ToWorld(tx - 0.8f, high + 0.2f, z1 + 0.4f),
                    place.ToWorld(tx + 0.8f, high + 0.2f, z1 + 0.4f), place.ToWorld(tx + 0.8f, high + 0.95f, z1 - d1 * 0.4f + 0.3f),
                    place.ToWorld(tx - 0.8f, high + 0.95f, z1 - d1 * 0.4f + 0.3f), place.Up);
            }

            // Ground floor front.
            var front = new Facade(buffer, place, 0, 0f, 0f, w, d);
            float doorX = -hand * w * 0.18f;
            front.Door(doorX, 0.25f, 0.55f, 2.15f, paint, B.WhiteSubmesh);
            float winX = hand * w * 0.55f;
            Blue(front, winX, 1.05f, 0.55f, 1.25f, paint, litChance, ref random);
            front.FlowerBox(winX, 0.95f, 0.55f, B.BloomSubmesh);

            var above = new Facade(buffer, place, 0, x1, z1, w1, d1);
            Blue(above, -w1 * 0.45f, low + 0.8f, 0.5f, 1.35f, paint, litChance, ref random);
            Blue(above, w1 * 0.45f, low + 0.8f, 0.5f, 1.35f, paint, litChance, ref random);
            above.Door(0f, low + 0.05f, 0.42f, 2f, paint, B.WhiteSubmesh);

            for (int side = 1; side <= 3; side++)
            {
                var face = new Facade(buffer, place, side, 0f, 0f, w, d);
                Blue(face, -face.Half * 0.4f, 1.1f, 0.42f, 1.1f, paint, litChance * 0.5f, ref random);
                var face1 = new Facade(buffer, place, side, x1, z1, w1, d1);
                Blue(face1, face1.Half * 0.2f, low + 0.9f, 0.42f, 1.1f, paint, litChance * 0.5f, ref random);
            }

            // The stair, solid under every tread, up the open side.
            const int treads = 8;
            float stairX = -hand * (w + 0.55f);
            for (int i = 0; i < treads; i++)
            {
                float top = low * (i + 1) / treads;
                BuildingKit.Box(buffer, place, B.WhiteSubmesh, stairX, -0.8f, d * 0.85f - i * 0.62f, 0.55f, top + 0.8f, 0.31f,
                    Mathf.Lerp(0.88f, 1f, (i & 1)));
            }

            // Shade over the terrace: posts, laths and something growing along them.
            float px = -hand * w * 0.52f;
            float pw = w * 0.44f;
            for (int i = -1; i <= 1; i += 2)
            {
                BuildingKit.Box(buffer, place, B.TimberPaleSubmesh, px + i * pw * 0.9f, low + 0.1f, d * 0.7f, 0.07f, 2.35f, 0.07f);
                BuildingKit.Box(buffer, place, B.TimberPaleSubmesh, px + i * pw * 0.9f, low + 0.1f, -d * 0.5f, 0.07f, 2.35f, 0.07f);
            }

            for (int i = 0; i < 6; i++)
            {
                BuildingKit.Box(buffer, place, B.TimberPaleSubmesh, px, low + 2.45f, Mathf.Lerp(-d * 0.55f, d * 0.78f, i / 5f), pw, 0.08f, 0.06f);
            }

            int bloom = random.Chance(0.7f) ? B.BloomPaleSubmesh : B.BloomSubmesh;
            for (int i = 0; i < 6; i++)
            {
                Clump(buffer, place, i % 2 == 0 ? bloom : B.GardenSubmesh,
                    px + random.Range(-pw, pw) * 0.9f, low + 2.62f, random.Range(-d * 0.3f, d * 0.8f), random.Range(0.35f, 0.62f));
            }

            // And down the wall by the door.
            for (int i = 0; i < 8; i++)
            {
                Clump(buffer, place, i % 3 == 1 ? B.GardenSubmesh : bloom, doorX - hand * (0.98f + i * 0.07f + random.Range(-0.14f, 0.14f)),
                    0.35f + i * 0.42f, d + 0.05f, random.Range(0.36f, 0.56f));
            }

            Pots(buffer, place, doorX + hand * 1.05f, d + 0.45f, bloom, ref random);
        }

        /// <summary>The harbour house: stone or white below, a timber bay on brackets above, tiles on top.</summary>
        public static void AddBayHouse(VegetationMeshBuffer buffer, in PlantPlacement place,
            in BuildingFootprint foot, float litChance)
        {
            var random = new PlantRandom(place.Seed);
            float w = foot.HalfWidth;
            float d = foot.HalfDepth;
            float z = foot.Forward;
            float top = foot.Height;
            int paint = Paint(place.Seed);
            int wall = (place.Seed >> 9) % 4 == 0 ? B.SandSubmesh : (place.Seed >> 9) % 4 == 1 ? B.RoseSubmesh : B.WhiteSubmesh;
            const float ground = 3.2f;
            int floors = top > 8f ? 2 : 1;

            BuildingKit.Box(buffer, place, B.StoneSubmesh, 0f, -1.6f, z, w + 0.08f, 1.85f, d + 0.08f);
            BuildingKit.Walls(buffer, place, random.Chance(0.3f) ? B.StoneSubmesh : wall, 0f, z, w, d, 0.2f, ground, 0.8f);
            BuildingKit.Walls(buffer, place, wall, 0f, z, w, d, ground, top, 0.72f);
            bool tiled = random.Chance(0.6f);
            if (tiled)
            {
                BuildingKit.HipRoof(buffer, place, B.RoofSubmesh((int)((place.Seed >> 7) % 2)), B.TimberPaleSubmesh, 0f, z, w, d, top, 1.7f, 0.6f);
            }
            else
            {
                BuildingKit.FlatRoof(buffer, place, wall, B.SandSubmesh, 0f, z, w, d, top, 0.8f);
            }

            var front = new Facade(buffer, place, 0, 0f, z, w, d);
            bool shop = random.Chance(0.65f);
            if (shop)
            {
                front.Shop(0f, w * 0.88f, ground - 0.15f, B.TimberSubmesh, paint, 0.85f, ref random);
                front.Awning(0f, ground - 0.5f, w * 0.84f, 1.7f, random.Chance(0.5f) ? paint : B.RedSubmesh, B.WhiteSubmesh);
            }
            else
            {
                front.Door(-w * 0.45f, 0.25f, 0.6f, 2.2f, paint, B.StoneSubmesh);
                Blue(front, w * 0.3f, 1.1f, 0.6f, 1.35f, paint, litChance, ref random);
            }

            // The cumba. It hangs over the street on its brackets, and it is all window.
            const float reach = 1.05f;
            float bay = w * random.Range(0.42f, 0.55f);
            float bayX = random.Range(-0.3f, 0.3f) * w;
            int wood = random.Chance(0.5f) ? B.TimberPaleSubmesh : B.WhiteSubmesh;
            float bz = z + d + reach * 0.5f;
            BuildingKit.Box(buffer, place, B.TimberSubmesh, bayX, ground + 0.02f, bz, bay + 0.05f, 0.18f, reach * 0.5f + 0.05f, 0.8f);
            BuildingKit.Walls(buffer, place, wood, bayX, bz, bay, reach * 0.5f, ground + 0.2f, top - 0.25f, 0.8f);
            BuildingKit.Taper(buffer, place, tiled ? B.RoofSubmesh((int)((place.Seed >> 7) % 2)) : paint, bayX, bz, bay + 0.25f, reach * 0.5f + 0.2f,
                top - 0.25f, bay * 0.9f, 0.1f, top + 0.25f, B.TimberSubmesh);
            for (int i = -1; i <= 1; i++)
            {
                float x = bayX + i * bay * 0.85f;
                front.Brace(B.TimberSubmesh, new Vector2(x, ground - 0.75f), new Vector2(x, ground + 0.05f), 0.07f, 0.06f);
                buffer.AddQuadFacing(B.TimberSubmesh, front.On(x - 0.07f, ground - 0.7f, 0.05f), front.On(x + 0.07f, ground - 0.7f, 0.05f),
                    front.On(x + 0.07f, ground + 0.05f, reach * 0.85f), front.On(x - 0.07f, ground + 0.05f, reach * 0.85f), -place.Up);
            }

            var bayFront = new Facade(buffer, place, 0, bayX, bz, bay, reach * 0.5f);
            var bayRight = new Facade(buffer, place, 1, bayX, bz, bay, reach * 0.5f);
            var bayLeft = new Facade(buffer, place, 3, bayX, bz, bay, reach * 0.5f);
            for (int f = 0; f < floors; f++)
            {
                float sill = ground + 1.0f + f * 3f;
                for (int i = -1; i <= 1; i++)
                {
                    bayFront.Window(i * bay * 0.62f, sill, bay * 0.22f, 1.45f, wood == B.WhiteSubmesh ? paint : B.WhiteSubmesh,
                        B.GlassSubmesh(ref random, litChance));
                }

                bayFront.Slab(B.TimberSubmesh, 0f, sill - 0.22f, bay + 0.03f, 0.1f, 0f, 0.05f);
                bayRight.Window(0f, sill, 0.26f, 1.45f, B.WhiteSubmesh, B.GlassSubmesh(ref random, litChance), false);
                bayLeft.Window(0f, sill, 0.26f, 1.45f, B.WhiteSubmesh, B.GlassSubmesh(ref random, litChance), false);

                for (int i = -1; i <= 1; i += 2)
                {
                    float edge = bayX + i * bay;
                    float room = w - i * edge;
                    if (room > 1.6f)
                    {
                        Blue(front, edge + i * room * 0.5f, sill - 0.1f, 0.42f, 1.4f, paint, litChance, ref random);
                    }
                }

                for (int side = 1; side <= 3; side++)
                {
                    var face = new Facade(buffer, place, side, 0f, z, w, d);
                    Blue(face, -face.Half * 0.42f, sill, 0.42f, 1.25f, paint, litChance * 0.5f, ref random);
                    Blue(face, face.Half * 0.42f, sill, 0.42f, 1.25f, paint, litChance * 0.5f, ref random);
                }
            }

            Pots(buffer, place, w * 0.82f, z + d + 0.4f, B.BloomSubmesh, ref random);
        }

        /// <summary>A long white store with a barrel roof: olives, nets, and what is left of a boat.</summary>
        public static void AddStore(VegetationMeshBuffer buffer, in PlantPlacement place, float litChance)
        {
            var random = new PlantRandom(place.Seed);
            int paint = Paint(place.Seed);
            const float w = 7.4f, d = 5.2f, eave = 3.4f;
            BuildingKit.Box(buffer, place, B.StoneSubmesh, 0f, -1.4f, 0f, w + 0.1f, 2.1f, d + 0.1f);
            BuildingKit.Walls(buffer, place, B.WhiteSubmesh, 0f, 0f, w, d, 0.6f, eave, 0.9f);
            const int arcs = 8;
            for (int i = 0; i < arcs; i++)
            {
                float a0 = Mathf.PI * i / arcs;
                float a1 = Mathf.PI * (i + 1) / arcs;
                float z0 = Mathf.Cos(a0) * d, y0 = eave + Mathf.Sin(a0) * 2.3f;
                float z1 = Mathf.Cos(a1) * d, y1 = eave + Mathf.Sin(a1) * 2.3f;
                buffer.AddQuadFacing(B.WhiteSubmesh, place.ToWorld(-w, y0, z0), place.ToWorld(w, y0, z0), place.ToWorld(w, y1, z1),
                    place.ToWorld(-w, y1, z1), place.Forward * (z0 + z1) * 0.1f + place.Up * (y0 + y1 - eave * 2f + 0.05f));
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 p0 = place.ToWorld(w * side, y0, z0);
                    Vector3 p1 = place.ToWorld(w * side, y1, z1);
                    Vector3 hub = place.ToWorld(w * side, eave, 0f);
                    buffer.AddTriangleFacing(B.WhiteSubmesh, hub, side > 0 ? p1 : p0, side > 0 ? p0 : p1, place.Right * side);
                }
            }

            var front = new Facade(buffer, place, 0, 0f, 0f, w, d);
            for (int i = -1; i <= 1; i++)
            {
                front.Door(i * w * 0.6f, 0.1f, 1.15f, 2.6f, paint, B.StoneSubmesh);
                front.Pane(B.WhiteSubmesh, i * w * 0.6f - 0.03f, 0.1f, i * w * 0.6f + 0.03f, 2.7f, 0.09f);
            }

            for (int side = 1; side <= 3; side += 2)
            {
                var face = new Facade(buffer, place, side, 0f, 0f, w, d);
                Blue(face, 0f, eave + 0.3f, 0.5f, 0.9f, paint, litChance, ref random);
            }

            Pots(buffer, place, w * 0.3f, d + 0.6f, B.GardenSubmesh, ref random);
        }

        private static void Blue(in Facade face, float x, float sill, float half, float height, int paint, float litChance,
            ref PlantRandom random)
        {
            face.Window(x, sill, half, height, paint, B.GlassSubmesh(ref random, litChance), false);
            face.Shutters(paint, x, sill, half, height);
        }

        private static void Clump(VegetationMeshBuffer buffer, in PlantPlacement p, int slot, float x, float y, float z, float size)
        {
            BuildingKit.Drum(buffer, p, slot, 5, x, z, size * 0.7f, size, y - size * 0.4f, y + size * 0.1f, 0.85f);
            BuildingKit.Drum(buffer, p, slot, 5, x, z, size, size * 0.35f, y + size * 0.1f, y + size * 0.55f);
        }

        private static void Pots(VegetationMeshBuffer buffer, in PlantPlacement p, float x, float z, int bloom, ref PlantRandom random)
        {
            for (int i = 0; i < 2; i++)
            {
                float at = x + i * 0.55f;
                float size = random.Range(0.2f, 0.3f);
                BuildingKit.Drum(buffer, p, B.RoofSubmesh(0), 6, at, z, size * 0.7f, size, -0.1f, 0.46f);
                Clump(buffer, p, i == 0 ? bloom : B.GardenSubmesh, at, 0.62f, z, size * 1.5f);
            }
        }
    }
}

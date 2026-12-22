using UnityEngine;

namespace Horizon.World
{
    /// <summary>
    /// The alpine house: Talheim's own, so the village at the foot of the pass is a village in the
    /// mountains rather than houses that happen to stand there.
    ///
    /// <para>Three things say so from a moving car, and everything else is detail under them. The
    /// <b>gable faces the street</b>, under a low roof that reaches a metre past the wall. The house
    /// <b>changes material halfway up</b>, plaster below and dark boards above. And a <b>balcony with
    /// flowers on it</b> runs the whole width of the front.</para>
    ///
    /// <para>Stands on the same plot as <see cref="BuildingMeshes.AddHouse"/> and inside the same
    /// collision box. Only the eaves reach past it, and those are over a car's roof.</para>
    /// </summary>
    public static class ChaletMeshes
    {
        private const float GroundStorey = 2.75f;

        public static void AddChalet(VegetationMeshBuffer buffer, in PlantPlacement place, float litChance)
        {
            var random = new PlantRandom(place.Seed);

            int plaster = BuildingMeshes.WallSubmesh((int)(place.Seed % 2));
            int roof = (place.Seed >> 8) % 3 == 0
                ? BuildingMeshes.TimberSubmesh
                : BuildingMeshes.RoofSubmesh((int)((place.Seed >> 9) % BuildingMeshes.RoofVariants));
            int timber = random.Chance(0.3f) ? BuildingMeshes.TimberPaleSubmesh : BuildingMeshes.TimberSubmesh;
            int shutter = random.Chance(0.5f) ? BuildingMeshes.AccentSubmesh : BuildingMeshes.TimberSubmesh;

            float w = random.Range(3.9f, 5.1f);
            float d = random.Range(3.5f, 4.5f);
            bool upper = random.Chance(0.6f);
            float eave = upper ? GroundStorey + random.Range(2.1f, 2.4f) : GroundStorey + 0.5f;
            float ridge = eave + w * random.Range(0.50f, 0.60f);
            float tone = random.Range(0.78f, 1f);

            // --- Walls.
            int mark = buffer.VertexCount;
            Box(buffer, place, BuildingMeshes.StoneSubmesh, 0f, -0.6f, 0f, w + 0.12f, 1.1f, d + 0.12f);
            Walls(buffer, place, plaster, w, d, 0.3f, GroundStorey, 0.72f, 0.80f, 1f);
            Walls(buffer, place, timber, w + 0.12f, d + 0.12f, GroundStorey, eave, 0.86f, 0.56f, tone);
            Gable(buffer, place, timber, w + 0.12f, d + 0.12f, eave, ridge, tone);

            // The boards. A shadow line is all a board is at this distance.
            for (float y = GroundStorey + 0.42f; y < ridge - 0.5f; y += 0.42f)
            {
                float half = y < eave ? w + 0.12f : (w + 0.12f) * (ridge - y) / (ridge - eave);
                Line(buffer, place, timber, half, y, d + 0.135f, 0.05f, tone * 0.5f);
            }

            // --- Roof.
            Roof(buffer, place, roof, w, d, eave, ridge, ref random);

            // Purlins: the beam ends that hold a roof this far out from the wall.
            for (int i = -1; i <= 1; i++)
            {
                float x = i * w * 0.96f;
                float y = Mathf.Lerp(ridge, eave, Mathf.Abs(x) / (w + 0.12f)) - 0.34f;
                Box(buffer, place, BuildingMeshes.TimberSubmesh, x, y, d + 0.55f, 0.11f, 0.24f, 0.55f, 0.75f);
            }

            // --- The front.
            float doorX = random.Range(-0.35f, 0.35f) * w;
            Door(buffer, place, doorX, d);

            for (int i = -1; i <= 1; i++)
            {
                float x = i * w * 0.64f;
                if (Mathf.Abs(x - doorX) > 1.65f)
                {
                    Window(buffer, place, x, 0.95f, d, 0.5f, 1.15f, 0, shutter, litChance, ref random);
                }
            }

            float front = d + 0.12f;
            float deck = GroundStorey + 0.02f;

            if (upper)
            {
                Window(buffer, place, 0f, deck + 0.16f, front, 0.48f, 1.75f, 0, -1, litChance, ref random);
                Window(buffer, place, -w * 0.58f, deck + 0.75f, front, 0.46f, 1.05f, 0, shutter, litChance,
                    ref random);
                Window(buffer, place, w * 0.58f, deck + 0.75f, front, 0.46f, 1.05f, 0, shutter, litChance,
                    ref random);
                Window(buffer, place, 0f, eave + 0.42f, front, 0.38f, 0.75f, 0, -1, litChance * 0.4f,
                    ref random);
                Balcony(buffer, place, w * 0.97f, front, deck, timber, ref random);
            }
            else
            {
                Window(buffer, place, 0f, eave + 0.25f, front, 0.48f, 1.05f, 0, shutter, litChance * 0.6f,
                    ref random);
                Balcony(buffer, place, w * 0.5f, front, deck + 0.35f, timber, ref random);
            }

            // --- The flanks.
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = -1; i <= 1; i += 2)
                {
                    Window(buffer, place, i * d * 0.45f, 0.95f, w, 0.42f, 1.05f, side, shutter,
                        litChance * 0.5f, ref random);
                    if (upper)
                    {
                        Window(buffer, place, i * d * 0.45f, deck + 0.75f, w + 0.12f, 0.42f, 0.95f, side, -1,
                            litChance * 0.5f, ref random);
                    }
                }
            }

            // --- What people leave outside.
            float chimneyX = w * random.Range(0.25f, 0.5f) * (random.Chance(0.5f) ? 1f : -1f);
            float chimneyZ = -d * random.Range(0.1f, 0.5f);
            Box(buffer, place, BuildingMeshes.StoneSubmesh, chimneyX, eave, chimneyZ, 0.36f, ridge - eave + 0.75f, 0.36f);
            Box(buffer, place, BuildingMeshes.TrimSubmesh, chimneyX, ridge + 0.75f, chimneyZ, 0.46f, 0.12f, 0.46f);

            if (random.Chance(0.55f))
            {
                WoodPile(buffer, place, random.Chance(0.5f) ? 1f : -1f, w, ref random);
            }

            float benchX = doorX > 0f ? doorX - 1.45f : doorX + 1.45f;
            Box(buffer, place, BuildingMeshes.TimberPaleSubmesh, benchX, 0.36f, d + 0.42f, 0.62f, 0.07f, 0.2f);
            Box(buffer, place, BuildingMeshes.TimberSubmesh, benchX - 0.5f, 0f, d + 0.42f, 0.05f, 0.36f, 0.16f);
            Box(buffer, place, BuildingMeshes.TimberSubmesh, benchX + 0.5f, 0f, d + 0.42f, 0.05f, 0.36f, 0.16f);

            // Nothing under the eaves sees the sky.
            float under = eave;
            PlantPlacement at = place;
            buffer.Occlude(mark, (position, normal) =>
                Vector3.Dot(normal, at.Up) < -0.5f && Vector3.Dot(position - at.Position, at.Up) > under * 0.8f
                    ? 0.62f
                    : 1f);
        }

        private static void Box(
            VegetationMeshBuffer buffer, in PlantPlacement place, int submesh, float x, float y, float z,
            float halfWidth, float height, float halfDepth, float light = 1f)
        {
            int mark = buffer.VertexCount;
            BuildingMeshes.AddBox(buffer, place, submesh, x, y, z, halfWidth, height, halfDepth);
            buffer.Occlude(mark, light);
        }

        /// <summary>
        /// Four walls with their light painted on: less at the foot, where the ground takes it, and less
        /// again at the top, where the roof does.
        /// </summary>
        private static void Walls(
            VegetationMeshBuffer buffer, in PlantPlacement place, int submesh, float w, float d,
            float from, float to, float footLight, float topLight, float tone)
        {
            float low = Mathf.Lerp(from, to, 0.28f);
            float high = Mathf.Lerp(from, to, 0.62f);
            float[] y = { from, low, high, to };
            float[] light = { footLight, 1f, 1f, topLight };

            for (int i = 0; i < 3; i++)
            {
                WallBand(buffer, place, submesh, new Vector2(-w, d), new Vector2(w, d), y[i], y[i + 1],
                    light[i] * tone, light[i + 1] * tone, place.Forward);
                WallBand(buffer, place, submesh, new Vector2(w, d), new Vector2(w, -d), y[i], y[i + 1],
                    light[i] * tone, light[i + 1] * tone, place.Right);
                WallBand(buffer, place, submesh, new Vector2(w, -d), new Vector2(-w, -d), y[i], y[i + 1],
                    light[i] * tone, light[i + 1] * tone, -place.Forward);
                WallBand(buffer, place, submesh, new Vector2(-w, -d), new Vector2(-w, d), y[i], y[i + 1],
                    light[i] * tone, light[i + 1] * tone, -place.Right);
            }
        }

        private static void WallBand(
            VegetationMeshBuffer buffer, in PlantPlacement place, int submesh, Vector2 from, Vector2 to,
            float y0, float y1, float light0, float light1, Vector3 outward)
        {
            int mark = buffer.VertexCount;
            buffer.AddQuadFacing(submesh,
                place.ToWorld(from.x, y0, from.y), place.ToWorld(to.x, y0, to.y),
                place.ToWorld(to.x, y1, to.y), place.ToWorld(from.x, y1, from.y), outward);

            Vector3 foot = place.Position;
            Vector3 up = place.Up;
            float middle = (y0 + y1) * 0.5f * place.Scale;
            buffer.Occlude(mark, (position, normal) =>
                Vector3.Dot(position - foot, up) < middle ? light0 : light1);
        }

        private static void Gable(
            VegetationMeshBuffer buffer, in PlantPlacement place, int submesh, float w, float d,
            float eave, float ridge, float tone)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                int mark = buffer.VertexCount;
                Vector3 left = place.ToWorld(-w * side, eave, d * side);
                Vector3 right = place.ToWorld(w * side, eave, d * side);
                Vector3 top = place.ToWorld(0f, ridge, d * side);
                buffer.AddTriangleFacing(submesh, left, right, top, place.Forward * side);
                buffer.Occlude(mark, tone * 0.66f);
            }
        }

        /// <summary>A dark horizontal line on the front and the back wall.</summary>
        private static void Line(
            VegetationMeshBuffer buffer, in PlantPlacement place, int submesh, float half, float y, float z,
            float height, float light)
        {
            int mark = buffer.VertexCount;
            for (int side = -1; side <= 1; side += 2)
            {
                buffer.AddQuadFacing(submesh,
                    place.ToWorld(-half * side, y, z * side), place.ToWorld(half * side, y, z * side),
                    place.ToWorld(half * side, y + height, z * side), place.ToWorld(-half * side, y + height, z * side),
                    place.Forward * side);
            }

            buffer.Occlude(mark, light);
        }

        private static void Roof(
            VegetationMeshBuffer buffer, in PlantPlacement place, int submesh, float w, float d,
            float eave, float ridge, ref PlantRandom random)
        {
            const float front = 1.15f;
            const float back = 0.6f;
            const float sides = 0.85f;
            const float thick = 0.2f;
            const int courses = 5;

            float slope = (ridge - eave) / (w + 0.12f);
            float reach = w + 0.12f + sides;
            float zFront = d + front;
            float zBack = -d - back;

            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 outward = place.Up;

                for (int i = 0; i < courses; i++)
                {
                    // Each course stands a little over the one below it, which draws the line for free.
                    float x0 = reach * i / courses;
                    float x1 = reach * (i + 1) / courses;
                    float y0 = ridge - slope * x0 + thick;
                    float y1 = ridge - slope * x1 + thick + 0.05f;
                    int mark = buffer.VertexCount;
                    buffer.AddMirroredQuad(submesh,
                        place.ToWorld(x0 * side, y0, zFront), place.ToWorld(x1 * side, y1, zFront),
                        place.ToWorld(x1 * side, y1, zBack), place.ToWorld(x0 * side, y0, zBack), outward);
                    buffer.Occlude(mark, random.Range(0.84f, 1f));

                    mark = buffer.VertexCount;
                    buffer.AddMirroredQuad(submesh,
                        place.ToWorld(x1 * side, y1, zFront), place.ToWorld(x1 * side, y1 - 0.06f, zFront),
                        place.ToWorld(x1 * side, y1 - 0.06f, zBack), place.ToWorld(x1 * side, y1, zBack),
                        place.Right * side);
                    buffer.Occlude(mark, 0.5f);
                }

                float yEdge = ridge - slope * reach;

                // Boarded underneath.
                buffer.AddMirroredQuad(BuildingMeshes.TimberPaleSubmesh,
                    place.ToWorld(0f, ridge, zFront), place.ToWorld(reach * side, yEdge, zFront),
                    place.ToWorld(reach * side, yEdge, zBack), place.ToWorld(0f, ridge, zBack), -place.Up);

                // The barge boards, front and back, and the gutter board along the eave.
                for (int end = -1; end <= 1; end += 2)
                {
                    float z = end > 0 ? zFront : zBack;
                    buffer.AddMirroredQuad(BuildingMeshes.TimberPaleSubmesh,
                        place.ToWorld(0f, ridge - 0.1f, z), place.ToWorld(reach * side, yEdge - 0.1f, z),
                        place.ToWorld(reach * side, yEdge + thick + 0.05f, z),
                        place.ToWorld(0f, ridge + thick + 0.03f, z), place.Forward * end);
                    buffer.AddMirroredQuad(BuildingMeshes.TimberPaleSubmesh,
                        place.ToWorld(0f, ridge - 0.1f, z), place.ToWorld(reach * side, yEdge - 0.1f, z),
                        place.ToWorld(reach * side, yEdge, z - end * 0.02f),
                        place.ToWorld(0f, ridge, z - end * 0.02f), -place.Forward * end);
                }

                buffer.AddMirroredQuad(BuildingMeshes.TimberSubmesh,
                    place.ToWorld(reach * side, yEdge - 0.04f, zFront), place.ToWorld(reach * side, yEdge - 0.04f, zBack),
                    place.ToWorld(reach * side, yEdge + thick, zBack), place.ToWorld(reach * side, yEdge + thick, zFront),
                    place.Right * side);
            }

            Box(buffer, place, submesh, 0f, ridge + thick - 0.04f, (zFront + zBack) * 0.5f, 0.16f, 0.12f,
                (zFront - zBack) * 0.5f, 0.8f);
        }

        private static void Door(VegetationMeshBuffer buffer, in PlantPlacement place, float x, float z)
        {
            Box(buffer, place, BuildingMeshes.StoneSubmesh, x, -0.3f, z + 0.42f, 0.95f, 0.36f, 0.42f);
            Box(buffer, place, BuildingMeshes.FrameSubmesh, x, 0.06f, z + 0.03f, 0.66f, 2.16f, 0.07f, 0.9f);
            Box(buffer, place, BuildingMeshes.TimberSubmesh, x, 0.06f, z + 0.06f, 0.52f, 2.04f, 0.07f, 0.9f);
            Box(buffer, place, BuildingMeshes.WindowDarkSubmesh, x, 1.38f, z + 0.08f, 0.26f, 0.42f, 0.07f);
        }

        /// <param name="side">0 for the front, ±1 for a flank.</param>
        /// <param name="shutter">The shutters' submesh, or −1 for none.</param>
        private static void Window(
            VegetationMeshBuffer buffer, in PlantPlacement place, float across, float sill, float wall,
            float half, float height, int side, int shutter, float litChance, ref PlantRandom random)
        {
            BuildingMeshes.AddFramedWindow(
                buffer, place, across, sill, wall, half, height, side, BuildingMeshes.FrameSubmesh,
                BuildingMeshes.GlassSubmesh(ref random, litChance));

            if (shutter < 0)
            {
                return;
            }

            for (int i = -1; i <= 1; i += 2)
            {
                float at = across + i * (half * 1.5f + 0.12f);
                if (side == 0)
                {
                    Box(buffer, place, shutter, at, sill - 0.02f, wall + 0.04f, half * 0.48f, height + 0.04f, 0.035f);
                }
                else
                {
                    Box(buffer, place, shutter, side * (wall + 0.04f), sill - 0.02f, at, 0.035f, height + 0.04f,
                        half * 0.48f);
                }
            }
        }

        private static void Balcony(
            VegetationMeshBuffer buffer, in PlantPlacement place, float half, float wall, float deck,
            int timber, ref PlantRandom random)
        {
            const float depth = 1.02f;
            float rail = wall + depth;

            Box(buffer, place, BuildingMeshes.TimberSubmesh, 0f, deck - 0.14f, wall + depth * 0.5f, half, 0.14f,
                depth * 0.5f);

            // The balusters: flat boards with sky between them, seen from both sides.
            int boards = Mathf.Max(5, Mathf.RoundToInt(half * 2f / 0.42f));
            for (int i = 0; i <= boards; i++)
            {
                float x = Mathf.Lerp(-half + 0.08f, half - 0.08f, i / (float)boards);
                Vector3 a = place.ToWorld(x - 0.13f, deck + 0.06f, rail - 0.05f);
                Vector3 b = place.ToWorld(x + 0.13f, deck + 0.06f, rail - 0.05f);
                Vector3 c = place.ToWorld(x + 0.13f, deck + 0.84f, rail - 0.05f);
                Vector3 e = place.ToWorld(x - 0.13f, deck + 0.84f, rail - 0.05f);
                buffer.AddQuadFacing(BuildingMeshes.TimberPaleSubmesh, a, b, c, e, place.Forward);
                buffer.AddQuadFacing(BuildingMeshes.TimberPaleSubmesh, b, a, e, c, -place.Forward);
            }

            Box(buffer, place, BuildingMeshes.TimberSubmesh, 0f, deck + 0.84f, rail - 0.05f, half, 0.1f, 0.08f);

            for (int side = -1; side <= 1; side += 2)
            {
                Box(buffer, place, BuildingMeshes.TimberPaleSubmesh, side * (half - 0.04f), deck, wall + depth * 0.5f,
                    0.04f, 0.88f, depth * 0.5f);
                Box(buffer, place, BuildingMeshes.TimberSubmesh, side * (half - 0.1f), deck - 0.62f, wall + 0.28f,
                    0.07f, 0.5f, 0.28f);
            }

            // Geraniums. The one saturated red in the valley, and the thing everybody photographs.
            Box(buffer, place, BuildingMeshes.TimberSubmesh, 0f, deck + 0.62f, rail + 0.12f, half * 0.94f, 0.2f, 0.11f);
            int bloom = random.Chance(0.7f) ? BuildingMeshes.BloomSubmesh : BuildingMeshes.BloomPaleSubmesh;
            int heads = Mathf.Max(4, Mathf.RoundToInt(half * 2f / 0.5f));
            for (int i = 0; i < heads; i++)
            {
                float x = Mathf.Lerp(-half * 0.88f, half * 0.88f, heads == 1 ? 0.5f : i / (float)(heads - 1))
                          + random.Range(-0.06f, 0.06f);
                float size = random.Range(0.13f, 0.2f);
                Box(buffer, place, BuildingMeshes.GardenSubmesh, x, deck + 0.74f, rail + 0.13f, size * 1.15f, 0.14f, 0.15f,
                    0.8f);
                Box(buffer, place, bloom, x, deck + 0.86f, rail + 0.14f, size, random.Range(0.1f, 0.18f), 0.13f,
                    random.Range(0.8f, 1f));
            }
        }

        private static void WoodPile(
            VegetationMeshBuffer buffer, in PlantPlacement place, float side, float w, ref PlantRandom random)
        {
            float x = side * (w + 0.34f);
            for (int row = 0; row < 3; row++)
            {
                Box(buffer, place, row % 2 == 0 ? BuildingMeshes.TimberPaleSubmesh : BuildingMeshes.TimberSubmesh,
                    x, 0.02f + row * 0.36f, 0f, 0.3f, 0.34f, 1.15f - row * 0.06f, random.Range(0.7f, 0.95f));
            }
        }
    }
}

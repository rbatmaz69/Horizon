using UnityEngine;

namespace Horizon.World
{
    /// <summary>
    /// One wall of a building, and everything that can be hung on a wall.
    ///
    /// <para>A part is drawn once, in the wall's own metres, across from its middle and up from the
    /// ground, and fits any side of any box. <c>Along × Up = Out</c> on every side, so a part that is
    /// wound right on one is wound right on all four.</para>
    /// </summary>
    public readonly struct Facade
    {
        public readonly VegetationMeshBuffer Buffer;
        private readonly Vector3 origin;
        private readonly Vector3 along;
        private readonly Vector3 up;
        private readonly Vector3 outward;
        private readonly float scale;

        /// <summary>Half the wall's width, metres.</summary>
        public readonly float Half;

        /// <param name="side">0 the street, 1 the right flank, 2 the back, 3 the left flank.</param>
        public Facade(VegetationMeshBuffer buffer, in PlantPlacement place, int side,
            float x, float z, float halfWidth, float halfDepth)
        {
            Buffer = buffer;
            up = place.Up;
            scale = place.Scale;
            bool flank = (side & 1) == 1;
            Half = flank ? halfDepth : halfWidth;

            switch (side)
            {
                case 0:
                    outward = place.Forward;
                    along = place.Right;
                    break;
                case 1:
                    outward = place.Right;
                    along = -place.Forward;
                    break;
                case 2:
                    outward = -place.Forward;
                    along = -place.Right;
                    break;
                default:
                    outward = -place.Right;
                    along = place.Forward;
                    break;
            }

            origin = place.ToWorld(x, 0f, z) + outward * ((flank ? halfWidth : halfDepth) * scale);
        }

        public Vector3 On(float x, float y, float proud)
        {
            return origin + (along * x + up * y + outward * proud) * scale;
        }

        /// <summary>A flat rectangle on the wall.</summary>
        public void Pane(int slot, float x0, float y0, float x1, float y1, float proud, float light = 1f)
        {
            int mark = Buffer.VertexCount;
            Buffer.AddQuadFacing(slot, On(x0, y0, proud), On(x1, y0, proud), On(x1, y1, proud),
                On(x0, y1, proud), outward);
            Buffer.Occlude(mark, light);
        }

        /// <summary>A flat shape on the wall, its corners given anticlockwise as the street sees it.</summary>
        public void Triangle(int slot, Vector2 a, Vector2 b, Vector2 c, float proud, float light = 1f)
        {
            int mark = Buffer.VertexCount;
            Buffer.AddTriangleFacing(slot, On(a.x, a.y, proud), On(b.x, b.y, proud), On(c.x, c.y, proud), outward);
            Buffer.Occlude(mark, light);
        }

        /// <summary>A block standing out of the wall: five faces, because the sixth is in it.</summary>
        public void Slab(int slot, float x, float y, float half, float height, float from, float to, float light = 1f)
        {
            int mark = Buffer.VertexCount;
            float x0 = x - half;
            float x1 = x + half;
            float y1 = y + height;
            Buffer.AddQuadFacing(slot, On(x0, y, to), On(x1, y, to), On(x1, y1, to), On(x0, y1, to), outward);
            Buffer.AddQuadFacing(slot, On(x1, y, to), On(x1, y, from), On(x1, y1, from), On(x1, y1, to), along);
            Buffer.AddQuadFacing(slot, On(x0, y, from), On(x0, y, to), On(x0, y1, to), On(x0, y1, from), -along);
            Buffer.AddQuadFacing(slot, On(x0, y1, to), On(x1, y1, to), On(x1, y1, from), On(x0, y1, from), up);
            int under = Buffer.VertexCount;
            Buffer.AddQuadFacing(slot, On(x0, y, from), On(x1, y, from), On(x1, y, to), On(x0, y, to), -up);
            Buffer.Occlude(under, 0.6f);
            Buffer.Occlude(mark, light);
        }

        /// <summary>A beam laid flat on the wall between two points of it.</summary>
        public void Brace(int slot, Vector2 a, Vector2 b, float half, float proud)
        {
            Vector2 side = (b - a).normalized * half;
            side = new Vector2(-side.y, side.x);
            Vector2 p0 = a - side;
            Vector2 p1 = b - side;
            Vector2 p2 = b + side;
            Vector2 p3 = a + side;
            Buffer.AddQuadFacing(slot, On(p0.x, p0.y, proud), On(p1.x, p1.y, proud), On(p2.x, p2.y, proud),
                On(p3.x, p3.y, proud), outward);
        }

        /// <summary>A pane in a frame with a bar down it, standing on the wall. Eight triangles.</summary>
        public void Window(float x, float sill, float half, float height, int frame, int glass, bool transom = true)
        {
            Pane(frame, x - half - 0.08f, sill - 0.08f, x + half + 0.08f, sill + height + 0.08f, 0.03f);
            Pane(glass, x - half, sill, x + half, sill + height, 0.05f);
            Pane(frame, x - 0.03f, sill, x + 0.03f, sill + height, 0.07f);
            if (transom)
            {
                Pane(frame, x - half, sill + height * 0.66f, x + half, sill + height * 0.66f + 0.055f, 0.07f);
            }
        }

        public void Shutters(int slot, float x, float sill, float half, float height)
        {
            for (int i = -1; i <= 1; i += 2)
            {
                float at = x + i * (half * 1.5f + 0.1f);
                Slab(slot, at, sill - 0.03f, half * 0.46f, height + 0.06f, 0f, 0.07f);
            }
        }

        public void Door(float x, float foot, float half, float height, int leaf, int frame, int glass = -1)
        {
            Slab(frame, x, foot, half + 0.14f, height + 0.14f, 0f, 0.05f);
            Pane(leaf, x - half, foot, x + half, foot + height, 0.07f, 0.95f);
            if (glass >= 0)
            {
                Pane(glass, x - half * 0.6f, foot + height * 0.55f, x + half * 0.6f, foot + height * 0.9f, 0.09f);
            }

            Slab(BuildingMeshes.StoneSubmesh, x, foot - 0.3f, half + 0.35f, 0.32f, 0f, 0.55f);
        }

        /// <summary>
        /// A shop: a dark front, tall glass between slim posts, a fascia where a name would be, and
        /// coloured shapes on it instead of one, because there is no text in this world.
        /// </summary>
        public void Shop(float x, float half, float height, int front, int accent, float litChance,
            ref PlantRandom random)
        {
            Slab(front, x, -0.4f, half, height + 0.4f, 0f, 0.10f);
            float glassTop = height - 0.72f;
            int bays = Mathf.Max(2, Mathf.RoundToInt(half * 2f / 1.7f));
            int door = Mathf.Min(bays - 1, Mathf.FloorToInt(random.Range(0f, bays)));
            float bay = (half - 0.12f) * 2f / bays;
            for (int i = 0; i < bays; i++)
            {
                float at = x - half + 0.12f + bay * (i + 0.5f);
                float foot = i == door ? 0.06f : 0.52f;
                int glass = BuildingMeshes.GlassSubmesh(ref random, litChance);
                int mark = Buffer.VertexCount;
                Pane(glass, at - bay * 0.5f + 0.07f, foot, at + bay * 0.5f - 0.07f, glassTop, 0.13f);

                // The lamps in a shop hang over the counter, so the floor of the window is the dim end.
                Vector3 lift = up;
                float middle = Vector3.Dot(On(at, (foot + glassTop) * 0.5f, 0f), up);
                Buffer.Occlude(mark, (position, normal) => Vector3.Dot(position, lift) > middle ? 1f : 0.55f);
                if (i == door)
                {
                    Pane(accent, at - bay * 0.5f + 0.07f, foot, at + bay * 0.5f - 0.07f, 0.4f, 0.14f);
                    Pane(BuildingMeshes.FrameSubmesh, at + bay * 0.3f, 0.95f, at + bay * 0.3f + 0.06f, 1.3f, 0.15f);
                }
            }

            Slab(accent, x, height - 0.6f, half - 0.06f, 0.46f, 0.10f, 0.20f);
            Emblem(x, height - 0.37f, 0.16f, 0.22f, ref random);
        }

        /// <summary>What a shop sells, as a shape.</summary>
        private void Emblem(float x, float y, float size, float proud, ref PlantRandom random)
        {
            int slot = BuildingMeshes.FrameSubmesh;
            float kind = random.Range(0f, 3f);
            if (kind < 1f)
            {
                for (int i = -2; i <= 2; i++)
                {
                    float s = i == 0 ? size : size * 0.45f;
                    Triangle(slot, new Vector2(x + i * 0.4f - s, y), new Vector2(x + i * 0.4f, y - s),
                        new Vector2(x + i * 0.4f + s, y), proud);
                    Triangle(slot, new Vector2(x + i * 0.4f - s, y), new Vector2(x + i * 0.4f + s, y),
                        new Vector2(x + i * 0.4f, y + s), proud);
                }
            }
            else if (kind < 2f)
            {
                Pane(slot, x - 0.9f, y - size * 0.35f, x + 0.5f, y + size * 0.35f, proud);
                Pane(slot, x + 0.65f, y - size * 0.35f, x + 0.9f, y + size * 0.35f, proud);
            }
            else
            {
                Pane(slot, x - 1.0f, y + size * 0.3f, x + 1.0f, y + size * 0.55f, proud);
                Pane(slot, x - 0.6f, y - size * 0.55f, x + 0.6f, y - size * 0.3f, proud);
            }
        }

        /// <summary>A sloping cloth over a shop, in stripes, with a scalloped edge hanging off it.</summary>
        public void Awning(float x, float y, float half, float reach, int cloth, int stripe)
        {
            int bands = Mathf.Max(4, Mathf.RoundToInt(half * 2f / 0.55f));
            float drop = reach * 0.42f;
            for (int i = 0; i < bands; i++)
            {
                float x0 = x - half + half * 2f * i / bands;
                float x1 = x - half + half * 2f * (i + 1) / bands;
                int slot = (i & 1) == 0 ? cloth : stripe;
                Vector3 a = On(x0, y - drop, reach);
                Vector3 b = On(x1, y - drop, reach);
                Vector3 c = On(x1, y, 0.1f);
                Vector3 d = On(x0, y, 0.1f);
                Buffer.AddQuadFacing(slot, a, b, c, d, up);
                int mark = Buffer.VertexCount;
                Buffer.AddQuadFacing(slot, b, a, d, c, -up);
                Buffer.Occlude(mark, 0.55f);
                Pane(slot, x0, y - drop - 0.22f, x1, y - drop, reach);
            }
        }

        /// <summary>A balcony with an open rail of slim uprights.</summary>
        public void Balcony(float x, float deck, float half, float reach, int slab, int rail, int posts)
        {
            Slab(slab, x, deck - 0.16f, half, 0.16f, 0f, reach);
            Slab(rail, x, deck + 0.92f, half, 0.06f, reach - 0.08f, reach);
            for (int i = 0; i <= posts; i++)
            {
                float at = Mathf.Lerp(x - half + 0.03f, x + half - 0.03f, i / (float)posts);
                Pane(rail, at - 0.028f, deck, at + 0.028f, deck + 0.92f, reach - 0.02f);
            }

            for (int i = -1; i <= 1; i += 2)
            {
                Slab(rail, x + i * (half - 0.03f), deck + 0.92f, 0.03f, 0.06f, 0f, reach);
                Slab(rail, x + i * (half - 0.03f), deck + 0.42f, 0.03f, 0.05f, 0f, reach);
            }
        }

        /// <summary>A window box in flower.</summary>
        public void FlowerBox(float x, float y, float half, int bloom)
        {
            Slab(BuildingMeshes.TimberSubmesh, x, y - 0.24f, half, 0.18f, 0f, 0.22f);
            Slab(BuildingMeshes.GardenSubmesh, x, y - 0.08f, half * 0.95f, 0.12f, 0.02f, 0.24f);
            Slab(bloom, x, y + 0.02f, half * 0.82f, 0.13f, 0.04f, 0.26f);
        }
    }

    /// <summary>The solid half of the kit: bodies, roofs and what stands on them.</summary>
    public static class BuildingKit
    {
        /// <summary>Four walls, no lid and no floor, darker where the roof hangs over them.</summary>
        public static void Walls(VegetationMeshBuffer buffer, in PlantPlacement p, int slot,
            float x, float z, float w, float d, float from, float to, float topLight = 0.8f)
        {
            float shade = Mathf.Max(from + (to - from) * 0.4f, to - 1.2f);
            for (int side = 0; side < 4; side++)
            {
                var face = new Facade(buffer, p, side, x, z, w, d);
                face.Pane(slot, -face.Half, from, face.Half, shade, 0f);
                int mark = buffer.VertexCount;
                face.Pane(slot, -face.Half, shade, face.Half, to, 0f);
                Vector3 up = p.Up;
                float middle = Vector3.Dot(face.On(0f, (shade + to) * 0.5f, 0f), up);
                buffer.Occlude(mark, (position, normal) => Vector3.Dot(position, up) > middle ? topLight : 1f);
            }
        }

        public static void Box(VegetationMeshBuffer buffer, in PlantPlacement p, int slot,
            float x, float y, float z, float w, float h, float d, float light = 1f)
        {
            int mark = buffer.VertexCount;
            BuildingMeshes.AddBox(buffer, p, slot, x, y, z, w, h, d);
            buffer.Occlude(mark, light);
        }

        /// <summary>
        /// Four sloping faces from one rectangle to a smaller one above it: a hipped roof when the upper
        /// one is a line, a mansard when it is not, a spire when it is a point.
        /// </summary>
        public static void Taper(VegetationMeshBuffer buffer, in PlantPlacement p, int slot, float x, float z,
            float w0, float d0, float y0, float w1, float d1, float y1, int lid = -1, float light = 1f)
        {
            int mark = buffer.VertexCount;
            Vector3 a0 = p.ToWorld(x - w0, y0, z + d0), b0 = p.ToWorld(x + w0, y0, z + d0);
            Vector3 c0 = p.ToWorld(x + w0, y0, z - d0), e0 = p.ToWorld(x - w0, y0, z - d0);
            Vector3 a1 = p.ToWorld(x - w1, y1, z + d1), b1 = p.ToWorld(x + w1, y1, z + d1);
            Vector3 c1 = p.ToWorld(x + w1, y1, z - d1), e1 = p.ToWorld(x - w1, y1, z - d1);
            Vector3 lift = p.Up * 0.01f;
            buffer.AddQuadFacing(slot, a0, b0, b1, a1, p.Forward + lift);
            buffer.AddQuadFacing(slot, b0, c0, c1, b1, p.Right + lift);
            buffer.AddQuadFacing(slot, c0, e0, e1, c1, -p.Forward + lift);
            buffer.AddQuadFacing(slot, e0, a0, a1, e1, -p.Right + lift);
            if (lid >= 0)
            {
                buffer.AddQuadFacing(lid, a1, b1, c1, e1, p.Up);
            }

            buffer.Occlude(mark, light);
        }

        /// <summary>A hipped roof with eaves you can see under.</summary>
        public static void HipRoof(VegetationMeshBuffer buffer, in PlantPlacement p, int slot, int soffit,
            float x, float z, float w, float d, float eave, float rise, float over)
        {
            float w0 = w + over;
            float d0 = d + over;
            float ridge = Mathf.Max(0.05f, w0 - d0);
            float side = Mathf.Max(0.05f, d0 - w0);
            Box(buffer, p, soffit, x, eave - 0.05f, z, w0, 0.17f, d0, 0.9f);
            Taper(buffer, p, slot, x, z, w0, d0, eave + 0.12f, ridge, side, eave + rise);
            Box(buffer, p, slot, x, eave + rise - 0.06f, z, ridge + 0.08f, 0.13f, side + 0.08f, 0.8f);
        }

        /// <summary>
        /// A pitched roof in three courses with thickness, bargeboards and closed gables.
        /// </summary>
        /// <param name="toStreet">True puts the gable on the street, false puts the eave there.</param>
        public static void GableRoof(VegetationMeshBuffer buffer, in PlantPlacement p, int wall, int roof, int edge,
            float x, float z, float w, float d, float eave, float ridge, float over, float gableOver, bool toStreet,
            ref PlantRandom random)
        {
            // Half the span across the slope, and half the length along the ridge.
            float span = toStreet ? w : d;
            float run = toStreet ? d : w;
            PlantPlacement place = p;

            Vector3 At(float across, float y, float down) =>
                toStreet ? place.ToWorld(x + across, y, z + down) : place.ToWorld(x + down, y, z - across);

            Vector3 acrossDir = toStreet ? p.Right : -p.Forward;
            Vector3 runDir = toStreet ? p.Forward : p.Right;
            float slope = (ridge - eave) / span;
            float reach = span + over;
            float length = run + gableOver;
            const float thick = 0.2f;

            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 outward = acrossDir * side;
                int mark = buffer.VertexCount;
                Vector3 g0 = At(-span * side, eave, run * side);
                Vector3 g1 = At(span * side, eave, run * side);
                Vector3 g2 = At(0f, ridge, run * side);
                buffer.AddTriangleFacing(wall, g0, g1, g2, runDir * side);
                buffer.Occlude(mark, 0.86f);

                const int courses = 3;
                for (int i = 0; i < courses; i++)
                {
                    float a = reach * i / courses;
                    float b = reach * (i + 1) / courses;
                    float ya = ridge - slope * a + thick;
                    float yb = ridge - slope * b + thick + 0.05f;
                    mark = buffer.VertexCount;
                    Quad(buffer, roof, At(a * side, ya, length), At(b * side, yb, length),
                        At(b * side, yb, -length), At(a * side, ya, -length), p.Up, side < 0);
                    buffer.Occlude(mark, random.Range(0.86f, 1f));
                }

                float low = ridge - slope * reach;
                mark = buffer.VertexCount;
                Quad(buffer, edge, At(0f, ridge, length), At(reach * side, low, length),
                    At(reach * side, low, -length), At(0f, ridge, -length), -p.Up, side > 0);
                buffer.Occlude(mark, 0.6f);

                Quad(buffer, edge, At(reach * side, low, length), At(reach * side, low, -length),
                    At(reach * side, low + thick + 0.05f, -length), At(reach * side, low + thick + 0.05f, length),
                    outward, side < 0);

                for (int end = -1; end <= 1; end += 2)
                {
                    Quad(buffer, edge, At(0f, ridge - 0.02f, length * end), At(reach * side, low - 0.02f, length * end),
                        At(reach * side, low + thick + 0.05f, length * end), At(0f, ridge + thick + 0.02f, length * end),
                        runDir * end, side * end < 0);
                }
            }

            Vector3 capFrom = At(0f, ridge + thick - 0.04f, 0f);
            float halfAlong = length;
            buffer.AddBox(roof, capFrom, runDir, acrossDir, halfAlong * p.Scale, 0.14f * p.Scale, 0.12f * p.Scale);
        }

        /// <summary>Written mirrored on one side of a building rather than turned round after the fact.</summary>
        private static void Quad(VegetationMeshBuffer buffer, int slot, Vector3 a, Vector3 b, Vector3 c, Vector3 d,
            Vector3 outward, bool mirrored)
        {
            if (mirrored)
            {
                buffer.AddQuadFacing(slot, b, a, d, c, outward);
            }
            else
            {
                buffer.AddQuadFacing(slot, a, b, c, d, outward);
            }
        }

        /// <summary>A flat roof behind its own low wall.</summary>
        public static void FlatRoof(VegetationMeshBuffer buffer, in PlantPlacement p, int wall, int floor,
            float x, float z, float w, float d, float y, float parapet, float over = 0f)
        {
            const float t = 0.22f;
            float w1 = w + over;
            float d1 = d + over;
            Box(buffer, p, wall, x, y - 0.02f, z + d1 - t, w1, parapet, t);
            Box(buffer, p, wall, x, y - 0.02f, z - d1 + t, w1, parapet, t);
            Box(buffer, p, wall, x + w1 - t, y - 0.02f, z, t, parapet, d1 - t * 2f);
            Box(buffer, p, wall, x - w1 + t, y - 0.02f, z, t, parapet, d1 - t * 2f);
            int mark = buffer.VertexCount;
            buffer.AddQuadFacing(floor, p.ToWorld(x - w, y, z + d), p.ToWorld(x + w, y, z + d),
                p.ToWorld(x + w, y, z - d), p.ToWorld(x - w, y, z - d), p.Up);
            buffer.Occlude(mark, 0.8f);
        }

        /// <summary>A dormer standing on a street-side roof slope.</summary>
        public static void Dormer(VegetationMeshBuffer buffer, in PlantPlacement p, int wall, int roof, int frame,
            float x, float y, float z, float half, float height, float depth, float litChance, ref PlantRandom random)
        {
            Walls(buffer, p, wall, x, z - depth * 0.5f, half, depth * 0.5f, y, y + height, 0.9f);
            var face = new Facade(buffer, p, 0, x, z - depth * 0.5f, half, depth * 0.5f);
            face.Window(0f, y + 0.22f, half * 0.62f, height - 0.42f, frame, BuildingMeshes.GlassSubmesh(ref random, litChance),
                false);
            Taper(buffer, p, roof, x, z - depth * 0.5f, half + 0.16f, depth * 0.5f + 0.16f, y + height, 0.05f,
                depth * 0.5f + 0.1f, y + height + half * 0.7f);
        }

        public static void Chimney(VegetationMeshBuffer buffer, in PlantPlacement p, int slot, float x, float z,
            float from, float to)
        {
            Box(buffer, p, slot, x, from, z, 0.36f, to - from, 0.36f);
            Box(buffer, p, BuildingMeshes.StoneSubmesh, x, to, z, 0.46f, 0.12f, 0.46f);
            Box(buffer, p, BuildingMeshes.RoofSubmesh(0), x - 0.12f, to + 0.12f, z, 0.1f, 0.3f, 0.1f);
            Box(buffer, p, BuildingMeshes.RoofSubmesh(0), x + 0.14f, to + 0.12f, z, 0.1f, 0.24f, 0.1f);
        }

        /// <summary>An upright prism with any number of sides, or a cone when its top is nought.</summary>
        public static void Drum(VegetationMeshBuffer buffer, in PlantPlacement p, int slot, int sides, float x, float z,
            float low, float high, float y0, float y1, float light = 1f, int lid = -1, float turn = 0f)
        {
            int mark = buffer.VertexCount;
            for (int i = 0; i < sides; i++)
            {
                float a0 = (i + turn) * Mathf.PI * 2f / sides;
                float a1 = (i + 1 + turn) * Mathf.PI * 2f / sides;
                float c0 = Mathf.Cos(a0), s0 = Mathf.Sin(a0), c1 = Mathf.Cos(a1), s1 = Mathf.Sin(a1);
                Vector3 l0 = p.ToWorld(x + c0 * low, y0, z + s0 * low);
                Vector3 l1 = p.ToWorld(x + c1 * low, y0, z + s1 * low);
                Vector3 h0 = p.ToWorld(x + c0 * high, y1, z + s0 * high);
                Vector3 h1 = p.ToWorld(x + c1 * high, y1, z + s1 * high);
                Vector3 outward = p.ToWorld(c0 + c1, 0f, s0 + s1) - p.ToWorld(0f, 0f, 0f);
                buffer.AddQuadFacing(slot, l1, l0, h0, h1, outward + p.Up * (low > high ? 0.01f : -0.01f));
                if (high > 0.02f)
                {
                    buffer.AddTriangleFacing(lid >= 0 ? lid : slot, h1, h0, p.ToWorld(x, y1, z), p.Up);
                }

                if (high > low + 0.02f)
                {
                    buffer.AddTriangleFacing(slot, l0, l1, p.ToWorld(x, y0, z), -p.Up);
                }
            }

            buffer.Occlude(mark, light);
        }
    }
}

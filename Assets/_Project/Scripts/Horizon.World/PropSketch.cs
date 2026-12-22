using System;
using System.Collections.Generic;
using UnityEngine;

namespace Horizon.World
{
    /// <summary>
    /// One group of roadside things being drawn: its buffer, the ground it stands on, and what of it is solid.
    ///
    /// <para>The slots are <see cref="BuildingMeshes"/>' with more colours after them, so the houses and barns
    /// that already exist can be drawn into the same buffer. Everything but the lit windows folds into one
    /// material, so a group is one draw call by day and two at night.</para>
    /// </summary>
    public sealed class PropSketch
    {
        private const int First = BuildingMeshes.SubmeshCount;

        public const int Snow = First, PaleRock = First + 1, DarkRock = First + 2, Steel = First + 3,
            Black = First + 4, SignBlue = First + 5, White = First + 6, Red = First + 7, Yellow = First + 8,
            VineGold = First + 9, VineGreen = First + 10, Olive = First + 11, OliveDark = First + 12,
            Bark = First + 13, Concrete = First + 14, Pink = First + 15, Teal = First + 16, Hide = First + 17,
            Sky = First + 18, Marble = First + 19;

        public const int SlotCount = First + 20;

        /// <summary>A solid box: middle of its foot, its yaw in degrees, its full size.</summary>
        public readonly struct Solid
        {
            public readonly Vector3 Foot;
            public readonly float Yaw;
            public readonly Vector3 Size;

            public Solid(Vector3 foot, float yaw, Vector3 size)
            {
                Foot = foot;
                Yaw = yaw;
                Size = size;
            }
        }

        public readonly VegetationMeshBuffer Buffer = new VegetationMeshBuffer(SlotCount);
        public readonly List<Solid> Solids = new List<Solid>();
        private readonly Func<float, float, Vector3> ground;

        public PropSketch(Func<float, float, Vector3> ground)
        {
            this.ground = ground;
        }

        public static Color?[] Tints()
        {
            var tints = new Color?[SlotCount];
            BuildingMeshes.OpaqueTints().CopyTo(tints, 0);
            tints[Snow] = new Color(0.86f, 0.91f, 0.97f);
            tints[PaleRock] = new Color(0.68f, 0.63f, 0.52f);
            tints[DarkRock] = new Color(0.27f, 0.26f, 0.24f);
            tints[Steel] = new Color(0.46f, 0.48f, 0.50f);
            tints[Black] = new Color(0.055f, 0.055f, 0.06f);
            tints[SignBlue] = new Color(0.02f, 0.10f, 0.38f);
            tints[White] = new Color(0.90f, 0.89f, 0.85f);
            tints[Red] = new Color(0.60f, 0.05f, 0.04f);
            tints[Yellow] = new Color(0.82f, 0.50f, 0.06f);
            tints[VineGold] = new Color(0.58f, 0.36f, 0.06f);
            tints[VineGreen] = new Color(0.27f, 0.33f, 0.08f);
            tints[Olive] = new Color(0.36f, 0.42f, 0.28f);
            tints[OliveDark] = new Color(0.24f, 0.31f, 0.18f);
            tints[Bark] = new Color(0.20f, 0.15f, 0.10f);
            tints[Concrete] = new Color(0.44f, 0.43f, 0.40f);
            tints[Pink] = new Color(0.82f, 0.30f, 0.42f);
            tints[Teal] = new Color(0.05f, 0.33f, 0.36f);
            tints[Hide] = new Color(0.30f, 0.14f, 0.06f);
            tints[Sky] = new Color(0.10f, 0.32f, 0.56f);
            tints[Marble] = new Color(0.80f, 0.76f, 0.66f);
            return tints;
        }

        public Vector3 Ground(Vector3 at) => ground(at.x, at.z);

        /// <summary>A frame standing upright on the ground at a place measured in another frame.</summary>
        public PlantPlacement Stand(in PlantPlacement from, float x, float z, float turn, uint seed)
        {
            Vector3 at = Ground(from.ToWorld(x, 0f, z));
            float yaw = Mathf.Atan2(from.Forward.x, from.Forward.z) + turn;
            return new PlantPlacement(at, Vector3.up, yaw, 1f, seed);
        }

        public void Solidify(in PlantPlacement place, float x, float z, float width, float height, float depth)
        {
            float yaw = Mathf.Atan2(place.Forward.x, place.Forward.z) * Mathf.Rad2Deg;
            Solids.Add(new Solid(place.ToWorld(x, -0.5f, z), yaw, new Vector3(width, height + 0.5f, depth)));
        }

        // --- The four shapes everything here is made of.

        /// <summary>Middle of the foot, half width, height, half depth.</summary>
        public void Box(in PlantPlacement p, int slot, float x, float y, float z, float w, float h, float d)
        {
            BuildingMeshes.AddBox(Buffer, p, slot, x, y, z, w, h, d);
        }

        public void Beam(int slot, Vector3 a, Vector3 b, float half)
        {
            Vector3 along = (b - a).normalized;
            Vector3 side = Vector3.Cross(along, Mathf.Abs(along.y) > 0.9f ? Vector3.forward : Vector3.up).normalized;
            Vector3 up = Vector3.Cross(side, along) * half;
            side *= half;
            Buffer.AddQuadFacing(slot, a + up - side, b + up - side, b + up + side, a + up + side, up);
            Buffer.AddQuadFacing(slot, a - up - side, b - up - side, b - up + side, a - up + side, -up);
            Buffer.AddQuadFacing(slot, a + side - up, b + side - up, b + side + up, a + side + up, side);
            Buffer.AddQuadFacing(slot, a - side - up, b - side - up, b - side + up, a - side + up, -side);
        }

        /// <summary>A round thing that tapers, with a lid.</summary>
        public void Drum(in PlantPlacement p, int slot, int sides, float x, float z,
            float low, float high, float y0, float y1)
        {
            Vector3 top = p.ToWorld(x, y1, z);
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides;
                float a1 = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 h0 = p.ToWorld(x + Mathf.Cos(a0) * high, y1, z + Mathf.Sin(a0) * high);
                Vector3 h1 = p.ToWorld(x + Mathf.Cos(a1) * high, y1, z + Mathf.Sin(a1) * high);
                Vector3 l0 = p.ToWorld(x + Mathf.Cos(a0) * low, y0, z + Mathf.Sin(a0) * low);
                Vector3 l1 = p.ToWorld(x + Mathf.Cos(a1) * low, y0, z + Mathf.Sin(a1) * low);
                Vector3 outward = Vector3.ProjectOnPlane((l0 + l1) * 0.5f - p.ToWorld(x, y0, z), p.Up) + p.Up * 0.01f;
                Buffer.AddQuadFacing(slot, l0, l1, h1, h0, outward);
                if (high > 0.01f)
                {
                    Buffer.AddTriangleFacing(slot, h0, h1, top, p.Up);
                }
            }
        }

        /// <summary>A crown or a boulder: two rings of six and two ends, every corner pushed about.</summary>
        public void Blob(int slot, Vector3 centre, float wide, float tall, ref PlantRandom random)
        {
            const int Sides = 6;
            var ring = new Vector3[2, Sides];
            for (int r = 0; r < 2; r++)
            {
                for (int i = 0; i < Sides; i++)
                {
                    float angle = (i + r * 0.5f) * Mathf.PI * 2f / Sides;
                    float reach = wide * random.Range(0.80f, 1.12f);
                    ring[r, i] = centre + new Vector3(Mathf.Cos(angle) * reach,
                        tall * (r == 0 ? -0.38f : 0.36f) + tall * random.Range(-0.10f, 0.10f), Mathf.Sin(angle) * reach);
                }
            }

            Vector3 top = centre + Vector3.up * tall * random.Range(0.9f, 1.1f);
            Vector3 bottom = centre - Vector3.up * tall * 0.85f;
            for (int i = 0; i < Sides; i++)
            {
                int n = (i + 1) % Sides;
                Facing(slot, ring[0, i], ring[0, n], ring[1, i], centre);
                Facing(slot, ring[0, n], ring[1, n], ring[1, i], centre);
                Facing(slot, ring[1, i], ring[1, n], top, centre);
                Facing(slot, ring[0, i], ring[0, n], bottom, centre);
            }
        }

        private void Facing(int slot, Vector3 a, Vector3 b, Vector3 c, Vector3 middle)
        {
            Buffer.AddTriangleFacing(slot, a, b, c, (a + b + c) / 3f - middle);
        }

        /// <summary>
        /// A pillar of bedded rock: a stack of ledges, none quite over the one below. It goes well under the
        /// ground it stands on, so it can be put against a slope.
        /// </summary>
        public void Pillar(in PlantPlacement p, int slot, float x, float z, float radius, float height,
            ref PlantRandom random)
        {
            const int Sides = 7;
            int beds = Mathf.Max(3, Mathf.RoundToInt(height / 1.7f));
            var low = new Vector2[Sides];
            var angles = new float[Sides];
            for (int i = 0; i < Sides; i++)
            {
                angles[i] = (i + random.Range(-0.28f, 0.28f)) * Mathf.PI * 2f / Sides;
                low[i] = Corner(angles[i], radius * random.Range(0.92f, 1.2f));
            }

            int mark = Buffer.VertexCount;
            float y = -5f;
            var high = new Vector2[Sides];
            for (int bed = 0; bed < beds; bed++)
            {
                float up = bed == 0 ? height / beds : y + height / beds * random.Range(0.8f, 1.2f);
                float narrow = Mathf.Lerp(1.05f, 0.62f, (bed + 1f) / beds) * random.Range(0.9f, 1.12f);
                for (int i = 0; i < Sides; i++)
                {
                    high[i] = Corner(angles[i], radius * narrow * random.Range(0.90f, 1.12f));
                }

                for (int i = 0; i < Sides; i++)
                {
                    int n = (i + 1) % Sides;
                    Vector3 l0 = p.ToWorld(x + low[i].x, y, z + low[i].y);
                    Vector3 l1 = p.ToWorld(x + low[n].x, y, z + low[n].y);
                    Vector3 h0 = p.ToWorld(x + high[i].x, up, z + high[i].y);
                    Vector3 h1 = p.ToWorld(x + high[n].x, up, z + high[n].y);
                    Vector3 outward = (l0 + l1 + h0 + h1) * 0.25f - p.ToWorld(x, (y + up) * 0.5f, z);
                    int face = Buffer.VertexCount;
                    Buffer.AddQuadFacing(slot, l0, l1, h1, h0, outward);
                    Buffer.Occlude(face, random.Range(0.82f, 1f));

                    // The ledge: in a hand's breadth, so the next bed starts back from this one's lip.
                    Vector2 i0 = high[i] * 0.88f;
                    Vector2 i1 = high[n] * 0.88f;
                    Buffer.AddQuadFacing(slot, h0, h1, p.ToWorld(x + i1.x, up - 0.05f, z + i1.y),
                        p.ToWorld(x + i0.x, up - 0.05f, z + i0.y), p.Up);
                }

                for (int i = 0; i < Sides; i++)
                {
                    low[i] = high[i] * 0.88f;
                }

                y = up - 0.05f;
            }

            Vector3 crown = p.ToWorld(x, y + 0.25f, z);
            for (int i = 0; i < Sides; i++)
            {
                int n = (i + 1) % Sides;
                Buffer.AddTriangleFacing(slot, p.ToWorld(x + low[i].x, y, z + low[i].y),
                    p.ToWorld(x + low[n].x, y, z + low[n].y), crown, p.Up);
            }

            float foot = p.Position.y;
            Buffer.Occlude(mark, (at, normal) => Mathf.Lerp(0.62f, 1f, (at.y - foot) / 3f));
        }

        private static Vector2 Corner(float angle, float reach) =>
            new Vector2(Mathf.Cos(angle) * reach, Mathf.Sin(angle) * reach);

        /// <summary>Posts and two rails between places on the ground.</summary>
        public void Fence(int slot, params Vector3[] corners)
        {
            for (int i = 0; i + 1 < corners.Length; i++)
            {
                int spans = Mathf.Max(1, Mathf.RoundToInt((corners[i + 1] - corners[i]).magnitude / 2.6f));
                for (int s = 0; s < spans; s++)
                {
                    Vector3 a = Ground(Vector3.Lerp(corners[i], corners[i + 1], s / (float)spans));
                    Vector3 b = Ground(Vector3.Lerp(corners[i], corners[i + 1], (s + 1f) / spans));
                    Beam(slot, a - Vector3.up * 0.3f, a + Vector3.up * 1.15f, 0.07f);
                    Beam(slot, a + Vector3.up * 0.95f, b + Vector3.up * 0.95f, 0.045f);
                    Beam(slot, a + Vector3.up * 0.55f, b + Vector3.up * 0.55f, 0.045f);
                }
            }
        }
    }
}

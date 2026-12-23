using UnityEngine;

namespace Horizon.World
{
    /// <summary>
    /// The forty small things that stand beside the roads for no reason at all.
    ///
    /// <para>Each is a shape somebody recognises at forty metres and half a minute's work to draw: it has to be
    /// noticed from a moving car, and nothing else is asked of it. Forward is towards the road, as everywhere in
    /// <see cref="RegionPropMeshes"/>. <c>Box</c> takes half widths and a whole height.</para>
    /// </summary>
    public static class DiscoveryMeshes
    {
        private const int Wood = BuildingMeshes.TimberSubmesh;
        private const int Pale = BuildingMeshes.TimberPaleSubmesh;
        private const int Stone = BuildingMeshes.StoneSubmesh;

        /// <summary>The same facing, moved by a few metres of its own frame.</summary>
        private static PlantPlacement At(this PlantPlacement p, float x, float y, float z) =>
            new PlantPlacement(p.ToWorld(x, y, z), p.Up, Mathf.Atan2(p.Forward.x, p.Forward.z), 1f, p.Seed);

        private static PlantPlacement Turned(this PlantPlacement p, float turn) =>
            new PlantPlacement(p.Position, p.Up, Mathf.Atan2(p.Forward.x, p.Forward.z) + turn, 1f, p.Seed);

        /// <summary>An old camper that stopped here one summer and never left.</summary>
        public static void Camper(PropSketch s, PlantPlacement p, ref PlantRandom random)
        {
            PlantPlacement van = s.Stand(p, 0f, -1.2f, Mathf.PI * 0.5f + 0.25f, 1);
            s.Box(van, PropSketch.Teal, 0f, 0.45f, 0f, 1.0f, 0.95f, 2.3f);
            s.Box(van, PropSketch.White, 0f, 1.4f, -0.1f, 0.96f, 0.95f, 2.1f);
            s.Box(van, PropSketch.White, 0f, 2.35f, -0.4f, 0.8f, 0.16f, 1.3f);
            for (int side = -1; side <= 1; side += 2)
            {
                s.Box(van, PropSketch.Black, side * 0.97f, 1.55f, 0.2f, 0.02f, 0.55f, 1.6f);
                for (int end = -1; end <= 1; end += 2)
                {
                    s.Box(van, PropSketch.Black, side * 0.93f, 0.0f, end * 1.45f, 0.12f, 0.66f, 0.34f);
                }

                s.Box(van, PropSketch.Yellow, side * 0.6f, 0.85f, 2.31f, 0.16f, 0.28f, 0.03f);
            }

            s.Box(van, PropSketch.Black, 0f, 1.5f, 2.02f, 0.8f, 0.65f, 0.03f);

            // An awning on two poles, a table and a chair nobody has folded up.
            Vector3 a = p.ToWorld(-1.8f, 2.2f, -0.1f), b = p.ToWorld(1.6f, 2.2f, 0.7f);
            Vector3 c = p.ToWorld(1.9f, 1.8f, 2.6f), d = p.ToWorld(-2.1f, 1.8f, 2.0f);
            s.Buffer.AddDoubleSided(PropSketch.Red, a, b, c, d);
            s.Beam(PropSketch.Steel, c, p.ToWorld(1.9f, -0.2f, 2.6f), 0.03f);
            s.Beam(PropSketch.Steel, d, p.ToWorld(-2.1f, -0.2f, 2.0f), 0.03f);
            Table(s, s.Stand(p, 0.2f, 1.9f, 0.2f, 2), 0.55f);
            s.Solidify(van, 0f, 0f, 2.1f, 2.4f, 4.7f);
        }

        /// <summary>Nine stones on end, in a ring that was here before the road.</summary>
        public static void StoneCircle(PropSketch s, PlantPlacement p, bool pale, ref PlantRandom random)
        {
            int slot = pale ? PropSketch.PaleRock : PropSketch.DarkRock;
            for (int i = 0; i < 9; i++)
            {
                float angle = i * Mathf.PI * 2f / 9f;
                PlantPlacement at = s.Stand(p, Mathf.Cos(angle) * 4.4f, Mathf.Sin(angle) * 4.4f, angle, random.NextSeed());
                float tall = random.Range(1.7f, 3.1f);
                s.Drum(at, slot, 5, 0f, 0f, random.Range(0.55f, 0.72f), random.Range(0.28f, 0.42f), -0.6f, tall);
                s.Solidify(at, 0f, 0f, 1f, tall, 1f);
            }

            s.Box(p, slot, 0f, -0.3f, 0f, 1.3f, 0.75f, 0.7f);
        }

        /// <summary>A bear with a fish, cut out of one trunk with a chain saw.</summary>
        public static void Bear(PropSketch s, PlantPlacement p, int slot, ref PlantRandom random)
        {
            s.Drum(p, Wood, 9, 0f, 0f, 1.05f, 0.95f, -0.5f, 0.55f);
            s.Drum(p, slot, 8, 0f, 0f, 0.80f, 0.86f, 0.55f, 1.5f);
            s.Drum(p, slot, 8, 0f, 0f, 0.86f, 0.50f, 1.5f, 2.6f);
            s.Drum(p, slot, 8, 0f, 0.05f, 0.42f, 0.36f, 2.5f, 3.2f);
            s.Box(p, Pale, 0f, 2.62f, 0.46f, 0.19f, 0.24f, 0.18f);
            s.Box(p, PropSketch.Black, 0f, 2.80f, 0.65f, 0.07f, 0.07f, 0.02f);
            for (int side = -1; side <= 1; side += 2)
            {
                s.Drum(p, slot, 6, side * 0.30f, 0f, 0.15f, 0.08f, 3.08f, 3.42f);
                s.Box(p, PropSketch.Black, side * 0.15f, 2.98f, 0.40f, 0.045f, 0.07f, 0.03f);
                s.Beam(slot, p.ToWorld(side * 0.62f, 2.1f, 0.15f), p.ToWorld(side * 0.28f, 1.55f, 0.95f), 0.17f);
            }

            s.Box(p, PropSketch.Steel, 0f, 1.42f, 1.02f, 0.62f, 0.26f, 0.09f);
            s.Buffer.AddDoubleSided(PropSketch.Steel, p.ToWorld(0.6f, 1.55f, 1.02f), p.ToWorld(1.0f, 1.85f, 1.02f),
                p.ToWorld(0.9f, 1.55f, 1.02f), p.ToWorld(1.0f, 1.25f, 1.02f));
            s.Solidify(p, 0f, 0f, 1.9f, 3f, 1.9f);
        }

        /// <summary>A tent, a ring of stones and a kettle over it.</summary>
        public static void Camp(PropSketch s, PlantPlacement p, int cloth, ref PlantRandom random)
        {
            PlantPlacement tent = s.Stand(p, -1.4f, -1.6f, 0.35f, 1);
            Vector3 l0 = tent.ToWorld(-1.5f, 0f, -1.7f), r0 = tent.ToWorld(1.5f, 0f, -1.7f), t0 = tent.ToWorld(0f, 1.9f, -1.5f);
            Vector3 l1 = tent.ToWorld(-1.5f, 0f, 1.7f), r1 = tent.ToWorld(1.5f, 0f, 1.7f), t1 = tent.ToWorld(0f, 1.9f, 1.5f);
            s.Buffer.AddDoubleSided(cloth, l0, l1, t1, t0);
            s.Buffer.AddDoubleSided(cloth, r0, r1, t1, t0);
            s.Buffer.AddTriangleFacing(cloth, l0, r0, t0, -tent.Forward);
            s.Buffer.AddTriangleFacing(PropSketch.Black, l1, r1, t1, tent.Forward);
            Vector3 flap = tent.ToWorld(0.25f, 0.02f, 1.75f);
            s.Buffer.AddTriangleFacing(cloth, l1 + tent.Forward * 0.03f, flap, t1 + tent.Forward * 0.03f, tent.Forward);
            s.Solidify(tent, 0f, 0f, 2.6f, 1.5f, 3.2f);

            PlantPlacement fire = s.Stand(p, 1.9f, 1.4f, 0f, 2);
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4f;
                s.Box(fire, PropSketch.DarkRock, Mathf.Cos(angle) * 0.7f, -0.1f, Mathf.Sin(angle) * 0.7f, 0.17f, 0.34f, 0.17f);
            }

            for (int i = 0; i < 3; i++)
            {
                float angle = i * Mathf.PI * 2f / 3f;
                Vector3 foot = fire.ToWorld(Mathf.Cos(angle) * 0.95f, 0f, Mathf.Sin(angle) * 0.95f);
                s.Beam(Wood, foot, fire.ToWorld(0f, 1.65f, 0f), 0.04f);
                s.Beam(PropSketch.Bark, fire.ToWorld(Mathf.Cos(angle) * 0.4f, 0.05f, Mathf.Sin(angle) * 0.4f),
                    fire.ToWorld(-Mathf.Cos(angle) * 0.3f, 0.3f, -Mathf.Sin(angle) * 0.3f), 0.08f);
            }

            s.Drum(fire, PropSketch.Red, 8, 0f, 0f, 0.02f, 0.02f, 1.0f, 1.65f);
            s.Drum(fire, PropSketch.Red, 8, 0f, 0f, 0.20f, 0.16f, 0.72f, 1.0f);
            s.Drum(fire, PropSketch.Yellow, 6, 0f, 0f, 0.24f, 0.0f, 0.1f, 0.62f);
            PlantPlacement log = s.Stand(p, 3.2f, 0.4f, 1.2f, 3);
            s.Beam(PropSketch.Bark, log.ToWorld(-1f, 0.2f, 0f), log.ToWorld(1f, 0.2f, 0f), 0.24f);
        }

        /// <summary>A chair four metres to the seat. Somebody's art, and nobody has taken it away.</summary>
        public static void GiantChair(PropSketch s, PlantPlacement p, int slot)
        {
            const float Half = 1.35f, Seat = 3.6f;
            for (int x = -1; x <= 1; x += 2)
            {
                s.Box(p, slot, x * Half, -0.6f, Half, 0.17f, Seat + 0.6f, 0.17f);
                s.Box(p, slot, x * Half, -0.6f, -Half, 0.17f, 8.1f, 0.17f);
                s.Box(p, slot, x * Half, 1.5f, 0f, 0.09f, 0.22f, Half);
                s.Solidify(p, x * Half, Half, 0.4f, Seat, 0.4f);
                s.Solidify(p, x * Half, -Half, 0.4f, 7f, 0.4f);
            }

            s.Box(p, slot, 0f, Seat, 0f, Half + 0.25f, 0.26f, Half + 0.25f);
            for (int i = 0; i < 3; i++)
            {
                s.Box(p, slot, 0f, 4.9f + i * 0.95f, -Half, Half, 0.42f, 0.09f);
            }

            s.Box(p, slot, 0f, 1.9f, Half, Half, 0.2f, 0.08f);
        }

        /// <summary>An upright piano, a stool and nobody to play it.</summary>
        public static void Piano(PropSketch s, PlantPlacement p, int slot)
        {
            s.Box(p, slot, 0f, -0.1f, -0.3f, 1.15f, 1.75f, 0.34f);
            s.Box(p, slot, 0f, 0.86f, 0.24f, 1.15f, 0.12f, 0.30f);
            s.Box(p, PropSketch.White, 0f, 0.98f, 0.28f, 1.02f, 0.035f, 0.20f);
            for (int i = 0; i < 12; i++)
            {
                if (i % 7 != 2 && i % 7 != 6)
                {
                    s.Box(p, PropSketch.Black, -0.93f + i * 0.17f, 1.01f, 0.21f, 0.035f, 0.04f, 0.12f);
                }
            }

            for (int side = -1; side <= 1; side += 2)
            {
                s.Box(p, slot, side * 1.07f, -0.1f, 0.42f, 0.07f, 1.0f, 0.08f);
            }

            s.Box(p, PropSketch.White, 0f, 1.25f, 0.06f, 0.35f, 0.42f, 0.02f);
            s.Drum(p, PropSketch.Red, 10, 0.1f, 1.25f, 0.34f, 0.34f, 0.52f, 0.66f);
            s.Drum(p, PropSketch.Black, 6, 0.1f, 1.25f, 0.22f, 0.06f, -0.1f, 0.52f);

            // A candle on the lid.
            s.Drum(p, PropSketch.Yellow, 6, 0.75f, -0.3f, 0.05f, 0.05f, 1.65f, 1.95f);
            s.Solidify(p, 0f, -0.1f, 2.3f, 1.6f, 1.0f);
        }

        /// <summary>A hot-air balloon on its rope, a few metres up.</summary>
        public static void Balloon(PropSketch s, PlantPlacement p, int main, int stripe)
        {
            const float Lift = 4.4f;
            const int Gores = 12;
            var radius = new[] { 0.7f, 1.7f, 2.75f, 3.15f, 2.7f, 1.5f, 0.0f };
            var height = new[] { 3.0f, 4.0f, 5.5f, 7.2f, 8.9f, 10.1f, 10.6f };
            Vector3 middle = p.ToWorld(0f, Lift + 7f, 0f);
            for (int r = 0; r + 1 < radius.Length; r++)
            {
                for (int i = 0; i < Gores; i++)
                {
                    float a0 = i * Mathf.PI * 2f / Gores, a1 = (i + 1) * Mathf.PI * 2f / Gores;
                    Vector3 At(int ring, float angle) => p.ToWorld(
                        Mathf.Cos(angle) * radius[ring], Lift + height[ring], Mathf.Sin(angle) * radius[ring]);
                    Vector3 l0 = At(r, a0), l1 = At(r, a1), h0 = At(r + 1, a0), h1 = At(r + 1, a1);
                    int slot = r == 3 ? PropSketch.White : i % 2 == 0 ? main : stripe;
                    if (r + 2 == radius.Length)
                    {
                        s.Buffer.AddTriangleFacing(slot, l0, l1, h0, (l0 + l1 + h0) / 3f - middle);
                    }
                    else
                    {
                        s.Buffer.AddQuadFacing(slot, l0, l1, h1, h0, (l0 + l1 + h0 + h1) / 4f - middle);
                    }
                }
            }

            s.Box(p, Pale, 0f, Lift, 0f, 0.62f, 0.85f, 0.62f);
            s.Box(p, Wood, 0f, Lift + 0.85f, 0f, 0.67f, 0.09f, 0.67f);
            for (int i = 0; i < 4; i++)
            {
                float x = (i & 1) == 0 ? -0.6f : 0.6f, z = (i & 2) == 0 ? -0.6f : 0.6f;
                s.Beam(PropSketch.Black, p.ToWorld(x, Lift + 0.9f, z), p.ToWorld(x * 0.9f, Lift + 3.05f, z * 0.9f), 0.025f);
                Vector3 peg = s.Ground(p.ToWorld(x * 5f, 0f, z * 5f));
                s.Beam(PropSketch.Black, p.ToWorld(x, Lift + 0.1f, z), peg, 0.02f);
                s.Beam(Wood, peg - Vector3.up * 0.2f, peg + Vector3.up * 0.4f, 0.06f);
            }

            s.Drum(p, PropSketch.Steel, 6, 0f, 0f, 0.16f, 0.12f, Lift + 1.9f, Lift + 2.3f);
        }

        /// <summary>A hut in an oak, with a ladder up to it.</summary>
        public static void TreeHouse(PropSketch s, PlantPlacement p, ref PlantRandom random)
        {
            s.Drum(p, PropSketch.Bark, 8, 0f, -0.6f, 0.95f, 0.55f, -0.6f, 4.8f);
            s.Beam(PropSketch.Bark, p.ToWorld(0f, 3.4f, -0.6f), p.ToWorld(-2.6f, 6.4f, -1.4f), 0.26f);
            s.Beam(PropSketch.Bark, p.ToWorld(0f, 4.2f, -0.6f), p.ToWorld(2.2f, 7.2f, -1.6f), 0.24f);
            s.Blob(PropSketch.VineGreen, p.ToWorld(-2.7f, 7.2f, -1.6f), 2.3f, 1.7f, ref random);
            s.Blob(PropSketch.VineGreen, p.ToWorld(2.4f, 7.9f, -1.9f), 2.6f, 1.9f, ref random);
            s.Blob(PropSketch.OliveDark, p.ToWorld(0f, 8.8f, -1.2f), 2.7f, 2.0f, ref random);
            s.Box(p, Pale, 0.1f, 3.4f, 0.4f, 1.7f, 0.14f, 1.5f);
            s.Box(p, Wood, 0.1f, 3.54f, 0.1f, 1.25f, 1.9f, 1.05f);
            s.Box(p, PropSketch.Black, 0.45f, 3.54f, 1.16f, 0.36f, 1.35f, 0.02f);
            s.Box(p, PropSketch.Yellow, -0.55f, 4.3f, 1.16f, 0.30f, 0.5f, 0.02f);
            BuildingMeshes.AddGableRoof(s.Buffer, p.At(0.1f, 0f, 0.1f), Wood, PropSketch.Red, 1.25f, 1.05f, 5.44f, 6.5f, 0.3f);
            for (int side = -1; side <= 1; side += 2)
            {
                s.Beam(Pale, p.ToWorld(0.45f + side * 0.28f, -0.2f, 2.9f), p.ToWorld(0.45f + side * 0.28f, 3.6f, 1.85f), 0.05f);
            }

            for (int i = 0; i < 9; i++)
            {
                float t = (i + 0.6f) / 9.5f;
                float y = Mathf.Lerp(-0.2f, 3.6f, t), z = Mathf.Lerp(2.9f, 1.85f, t);
                s.Beam(Pale, p.ToWorld(0.17f, y, z), p.ToWorld(0.73f, y, z), 0.035f);
            }

            s.Solidify(p, 0f, -0.6f, 1.7f, 6f, 1.7f);
        }

        /// <summary>The rocket every playground had once.</summary>
        public static void Rocket(PropSketch s, PlantPlacement p)
        {
            s.Drum(p, PropSketch.Concrete, 12, 0f, 0f, 2.2f, 2.2f, -0.6f, 0.12f);
            s.Drum(p, PropSketch.Red, 10, 0f, 0f, 0.75f, 1.0f, 0.7f, 2.0f);
            s.Drum(p, PropSketch.White, 10, 0f, 0f, 1.0f, 1.0f, 2.0f, 4.6f);
            s.Drum(p, PropSketch.Sky, 10, 0f, 0f, 1.03f, 1.03f, 3.0f, 3.35f);
            s.Drum(p, PropSketch.White, 10, 0f, 0f, 1.0f, 0.75f, 4.6f, 5.6f);
            s.Drum(p, PropSketch.Red, 10, 0f, 0f, 0.75f, 0f, 5.6f, 7.3f);
            s.Drum(p, PropSketch.Black, 8, 0f, 0f, 0.5f, 0.38f, 0.3f, 0.8f);
            for (int i = 0; i < 3; i++)
            {
                float angle = i * Mathf.PI * 2f / 3f + 0.5f;
                Vector3 Fin(float reach, float y) => p.ToWorld(Mathf.Cos(angle) * reach, y, Mathf.Sin(angle) * reach);
                s.Buffer.AddDoubleSided(PropSketch.Red, Fin(0.8f, 1.2f), Fin(2.0f, 0.1f), Fin(1.9f, 1.4f), Fin(0.95f, 2.9f));
            }

            s.Box(p, PropSketch.Black, 0f, 3.75f, 0.97f, 0.32f, 0.6f, 0.05f);

            // A slide out of the side.
            s.Buffer.AddDoubleSided(PropSketch.Yellow, p.ToWorld(0.95f, 2.4f, -0.35f), p.ToWorld(0.95f, 2.4f, 0.35f),
                p.ToWorld(3.7f, 0.25f, 0.35f), p.ToWorld(3.7f, 0.25f, -0.35f));
            for (int side = -1; side <= 1; side += 2)
            {
                s.Beam(PropSketch.Yellow, p.ToWorld(0.95f, 2.55f, side * 0.35f), p.ToWorld(3.7f, 0.4f, side * 0.35f), 0.06f);
            }

            s.Beam(PropSketch.Steel, p.ToWorld(3.3f, 0.5f, 0f), p.ToWorld(3.3f, -0.4f, 0f), 0.06f);
            s.Solidify(p, 0f, 0f, 2f, 5.5f, 2f);
        }

        /// <summary>One pump with a glass globe, from before there were filling stations.</summary>
        public static void OldPump(PropSketch s, PlantPlacement p, int slot)
        {
            s.Box(p, PropSketch.Concrete, 0f, -0.6f, 0f, 1.5f, 0.75f, 0.8f);
            s.Box(p, slot, -0.5f, 0.15f, 0f, 0.36f, 1.55f, 0.27f);
            s.Box(p, PropSketch.White, -0.5f, 1.05f, 0.275f, 0.25f, 0.45f, 0.01f);
            s.Box(p, PropSketch.Black, -0.5f, 1.27f, 0.29f, 0.15f, 0.05f, 0.01f);
            s.Drum(p, slot, 8, -0.5f, 0f, 0.30f, 0.16f, 1.7f, 2.0f);
            s.Drum(p, PropSketch.White, 10, -0.5f, 0f, 0.20f, 0.34f, 2.0f, 2.3f);
            s.Drum(p, PropSketch.White, 10, -0.5f, 0f, 0.34f, 0.15f, 2.3f, 2.62f);
            s.Beam(PropSketch.Black, p.ToWorld(-0.12f, 1.3f, 0.1f), p.ToWorld(0.08f, 0.65f, 0.2f), 0.04f);
            s.Beam(PropSketch.Black, p.ToWorld(0.08f, 0.65f, 0.2f), p.ToWorld(-0.1f, 0.5f, 0.24f), 0.04f);
            for (int i = 0; i < 2; i++)
            {
                s.Drum(p, i == 0 ? PropSketch.Red : PropSketch.Sky, 10, 0.75f, -0.2f + i * 0.02f, 0.33f, 0.33f, 0.15f + i * 0.5f, 0.63f + i * 0.5f);
            }

            s.Solidify(p, 0f, 0f, 3f, 1.6f, 1.6f);
        }

        /// <summary>A red telephone box in a field, with its lamp on.</summary>
        public static void PhoneBox(PropSketch s, PlantPlacement p)
        {
            s.Box(p, PropSketch.Concrete, 0f, -0.6f, 0f, 0.62f, 0.7f, 0.62f);
            s.Box(p, PropSketch.Red, 0f, 0.1f, 0f, 0.50f, 2.25f, 0.50f);
            s.Box(p, PropSketch.Red, 0f, 2.35f, 0f, 0.56f, 0.16f, 0.56f);
            s.Drum(p, PropSketch.Red, 8, 0f, 0f, 0.56f, 0.2f, 2.5f, 2.72f);
            for (int side = 0; side < 4; side++)
            {
                PlantPlacement face = p.Turned(side * Mathf.PI * 0.5f);
                s.Box(face, BuildingMeshes.WindowLitSubmesh, 0f, 0.55f, 0.505f, 0.38f, 1.6f, 0.006f);
                s.Box(face, PropSketch.White, 0f, 2.18f, 0.505f, 0.40f, 0.13f, 0.012f);
                s.Box(face, PropSketch.Red, 0f, 0.55f, 0.515f, 0.02f, 1.6f, 0.012f);
                for (int bar = 1; bar < 5; bar++)
                {
                    s.Box(face, PropSketch.Red, 0f, 0.55f + bar * 0.32f, 0.515f, 0.38f, 0.035f, 0.012f);
                }
            }

            s.Solidify(p, 0f, 0f, 1.05f, 2.4f, 1.05f);
        }

        /// <summary>A bath duck the size of a van.</summary>
        public static void Duck(PropSketch s, PlantPlacement p, int slot)
        {
            void Round(float x, float y, float z, float wide, float tall, float deep, int colour)
            {
                const int Rings = 5, Sides = 10;
                Vector3 middle = p.ToWorld(x, y, z);
                for (int r = 0; r < Rings; r++)
                {
                    for (int i = 0; i < Sides; i++)
                    {
                        Vector3 At(int ring, int side)
                        {
                            float up = -Mathf.PI * 0.5f + Mathf.PI * ring / Rings;
                            float round = side * Mathf.PI * 2f / Sides;
                            return p.ToWorld(x + Mathf.Cos(up) * Mathf.Cos(round) * wide, y + Mathf.Sin(up) * tall,
                                z + Mathf.Cos(up) * Mathf.Sin(round) * deep);
                        }

                        Vector3 a = At(r, i), b = At(r, i + 1), c = At(r + 1, i + 1), d = At(r + 1, i);
                        Vector3 outward = (a + b + c + d) * 0.25f - middle;
                        if (r == 0)
                        {
                            s.Buffer.AddTriangleFacing(colour, a, c, d, outward);
                        }
                        else if (r == Rings - 1)
                        {
                            s.Buffer.AddTriangleFacing(colour, a, b, c, outward);
                        }
                        else
                        {
                            s.Buffer.AddQuadFacing(colour, a, b, c, d, outward);
                        }
                    }
                }
            }

            // Side on to the road, looking up it.
            Round(0f, 1.25f, 0f, 2.1f, 1.45f, 1.6f, slot);
            Round(1.25f, 3.35f, 0f, 1.12f, 1.12f, 1.05f, slot);
            for (int side = -1; side <= 1; side += 2)
            {
                Round(-0.4f, 1.6f, side * 1.42f, 1.0f, 0.62f, 0.32f, slot);
                Round(1.85f, 3.65f, side * 0.72f, 0.18f, 0.22f, 0.14f, PropSketch.Black);
            }

            s.Buffer.AddTriangleFacing(slot, p.ToWorld(-1.7f, 1.7f, -0.7f), p.ToWorld(-1.7f, 1.7f, 0.7f), p.ToWorld(-2.7f, 2.7f, 0f), p.Up);
            s.Buffer.AddTriangleFacing(slot, p.ToWorld(-1.7f, 1.0f, -0.7f), p.ToWorld(-1.7f, 1.7f, -0.7f), p.ToWorld(-2.7f, 2.7f, 0f), -p.Forward);
            s.Buffer.AddTriangleFacing(slot, p.ToWorld(-1.7f, 1.0f, 0.7f), p.ToWorld(-1.7f, 1.7f, 0.7f), p.ToWorld(-2.7f, 2.7f, 0f), p.Forward);
            Round(2.45f, 3.15f, 0f, 0.62f, 0.17f, 0.45f, PropSketch.Red);
            s.Solidify(p, 0f, 0f, 4f, 3.5f, 3f);
        }

        /// <summary>A white dome with a slit in it and a telescope looking out.</summary>
        public static void Observatory(PropSketch s, PlantPlacement p)
        {
            const int Sides = 12;
            s.Drum(p, Stone, Sides, 0f, 0f, 2.6f, 2.5f, -1f, 0.5f);
            s.Drum(p, PropSketch.White, Sides, 0f, 0f, 2.3f, 2.3f, 0.5f, 2.6f);
            var radius = new[] { 2.4f, 2.2f, 1.5f, 0.45f };
            var height = new[] { 2.6f, 3.5f, 4.5f, 5.0f };
            Vector3 middle = p.ToWorld(0f, 2.6f, 0f);
            for (int r = 0; r < 3; r++)
            {
                for (int i = 0; i < Sides; i++)
                {
                    float a0 = (i - 0.5f) * Mathf.PI * 2f / Sides, a1 = (i + 0.5f) * Mathf.PI * 2f / Sides;
                    Vector3 At(int ring, float angle) =>
                        p.ToWorld(Mathf.Cos(angle) * radius[ring], height[ring], Mathf.Sin(angle) * radius[ring]);
                    Vector3 l0 = At(r, a0), l1 = At(r, a1), h1 = At(r + 1, a1), h0 = At(r + 1, a0);
                    s.Buffer.AddQuadFacing(i == 3 ? PropSketch.Black : PropSketch.Steel, l0, l1, h1, h0,
                        (l0 + l1 + h0 + h1) * 0.25f - middle);
                }
            }

            s.Drum(p, PropSketch.Steel, Sides, 0f, 0f, 0.45f, 0f, 5.0f, 5.1f);
            s.Beam(PropSketch.White, p.ToWorld(0f, 3.2f, 0.8f), p.ToWorld(0f, 4.6f, 2.9f), 0.30f);
            s.Beam(PropSketch.Black, p.ToWorld(0f, 4.5f, 2.75f), p.ToWorld(0f, 4.68f, 3.02f), 0.33f);
            s.Box(p, Wood, 1.25f, 0.4f, 1.95f, 0.42f, 1.7f, 0.12f);
            s.Solidify(p, 0f, 0f, 4.6f, 5f, 4.6f);
        }

        /// <summary>A frame strung with wires for the wind.</summary>
        public static void WindHarp(PropSketch s, PlantPlacement p)
        {
            s.Beam(Wood, p.ToWorld(-2.2f, -0.6f, 0f), p.ToWorld(-1.6f, 6.6f, 0f), 0.2f);
            s.Beam(Wood, p.ToWorld(2.2f, -0.6f, 0f), p.ToWorld(1.6f, 4.6f, 0f), 0.2f);
            s.Beam(Wood, p.ToWorld(-1.9f, 6.5f, 0f), p.ToWorld(1.9f, 4.4f, 0f), 0.2f);
            s.Beam(Pale, p.ToWorld(-2.1f, 0.6f, 0f), p.ToWorld(2.1f, 0.6f, 0f), 0.24f);
            for (int i = 0; i < 11; i++)
            {
                float t = (i + 1f) / 12f;
                s.Beam(i % 3 == 0 ? PropSketch.Yellow : PropSketch.Steel, p.ToWorld(Mathf.Lerp(-2f, 2f, t), 0.8f, 0f),
                    p.ToWorld(Mathf.Lerp(-1.6f, 1.6f, t), Mathf.Lerp(6.3f, 4.5f, t), 0f), 0.022f);
            }

            s.Solidify(p, 0f, 0f, 4.4f, 5f, 0.6f);
        }

        /// <summary>A rowing boat a long way from any water.</summary>
        public static void RowBoat(PropSketch s, PlantPlacement p, int slot)
        {
            PlantPlacement boat = s.Stand(p, 0f, 0f, Mathf.PI * 0.5f - 0.35f, 1);
            var z = new[] { -2.1f, -1.2f, 0f, 1.2f, 2.3f };
            var wide = new[] { 0.62f, 0.86f, 0.95f, 0.76f, 0.05f };
            var rim = new[] { 1.0f, 0.88f, 0.84f, 0.95f, 1.3f };
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 outward = Vector3.Cross(Vector3.up, boat.Forward) * side;
                for (int i = 0; i < 4; i++)
                {
                    Vector3 k0 = boat.ToWorld(side * wide[i] * 0.45f, 0.12f, z[i]);
                    Vector3 k1 = boat.ToWorld(side * wide[i + 1] * 0.45f, i == 3 ? 0.5f : 0.12f, z[i + 1]);
                    Vector3 t0 = boat.ToWorld(side * wide[i], rim[i], z[i]);
                    Vector3 t1 = boat.ToWorld(side * wide[i + 1], rim[i + 1], z[i + 1]);
                    s.Buffer.AddQuadFacing(slot, k0, k1, t1, t0, outward);
                    s.Buffer.AddQuadFacing(Pale, k0 - outward * 0.05f, k1 - outward * 0.02f, t1 - outward * 0.05f, t0 - outward * 0.05f, -outward);
                    s.Beam(PropSketch.White, t0, t1, 0.05f);
                }
            }

            s.Buffer.AddDoubleSided(slot, boat.ToWorld(-0.28f, 0.12f, -2.1f), boat.ToWorld(0.28f, 0.12f, -2.1f),
                boat.ToWorld(0.62f, 1.0f, -2.1f), boat.ToWorld(-0.62f, 1.0f, -2.1f));
            s.Box(boat, Pale, 0f, 0.06f, -0.2f, 0.36f, 0.08f, 1.8f);
            s.Box(boat, Pale, 0f, 0.55f, -0.8f, 0.78f, 0.07f, 0.16f);
            s.Box(boat, Pale, 0f, 0.55f, 0.5f, 0.78f, 0.07f, 0.16f);
            s.Beam(Pale, boat.ToWorld(-1.5f, 0.02f, -1.4f), boat.ToWorld(0.9f, 1.05f, 0.9f), 0.04f);
            s.Box(boat.At(-1.65f, 0f, -1.55f), Pale, 0f, 0f, 0f, 0.13f, 0.06f, 0.3f);
            s.Solidify(boat, 0f, 0f, 1.7f, 1f, 4.2f);
        }

        /// <summary>A bottle with a letter in it. The letter is for whoever finds it.</summary>
        public static void Bottle(PropSketch s, PlantPlacement p)
        {
            // Leaning out of the ground, so it is drawn along a slope of its own.
            Vector3 foot = p.ToWorld(-1.6f, 0.25f, 0f), along = (p.ToWorld(1.9f, 2.7f, 0.2f) - foot).normalized;
            Vector3 side = Vector3.Cross(along, p.Forward).normalized, up = Vector3.Cross(side, along);
            var at = new[] { 0f, 0.15f, 2.7f, 3.3f, 4.2f, 4.25f, 4.45f };
            var r = new[] { 0.6f, 0.75f, 0.75f, 0.28f, 0.24f, 0.31f, 0.31f };
            for (int i = 0; i + 1 < at.Length; i++)
            {
                for (int k = 0; k < 10; k++)
                {
                    Vector3 Edge(int ring, int step)
                    {
                        float angle = step * Mathf.PI * 0.2f;
                        return foot + along * at[ring] + (side * Mathf.Cos(angle) + up * Mathf.Sin(angle)) * r[ring];
                    }

                    Vector3 a = Edge(i, k), b = Edge(i, k + 1), c = Edge(i + 1, k + 1), d = Edge(i + 1, k);
                    s.Buffer.AddQuadFacing(PropSketch.Teal, a, b, c, d, (a + c) * 0.5f - foot - along * (at[i] + at[i + 1]) * 0.5f);
                }
            }

            s.Beam(Pale, foot + along * 4.3f, foot + along * 4.8f, 0.22f);
            s.Beam(PropSketch.White, foot + along * 0.7f + up * 0.55f, foot + along * 2.3f + up * 0.55f, 0.28f);
            s.Beam(PropSketch.Red, foot + along * 1.42f + up * 0.56f, foot + along * 1.58f + up * 0.56f, 0.30f);
            s.Solidify(p, 0f, 0f, 3.6f, 1.8f, 1.6f);
        }

        private static void Table(PropSketch s, PlantPlacement p, float half)
        {
            s.Box(p, Pale, 0f, 0.72f, 0f, half, 0.06f, 0.4f);
            for (int side = -1; side <= 1; side += 2)
            {
                s.Box(p, Wood, side * (half - 0.1f), -0.2f, 0f, 0.04f, 0.92f, 0.32f);
            }
        }

        /// <summary>A long table with a white cloth, laid, under a string of lanterns.</summary>
        public static void LaidTable(PropSketch s, PlantPlacement p, int cloth, int lantern)
        {
            s.Box(p, cloth, 0f, 0.35f, 0f, 2.1f, 0.5f, 0.5f);
            for (int i = -1; i <= 1; i += 2)
            {
                s.Box(p, Wood, i * 1.9f, -0.2f, 0f, 0.05f, 0.6f, 0.4f);
                s.Box(p, Pale, 0f, 0.42f, i * 0.95f, 1.9f, 0.07f, 0.19f);
                s.Box(p, Wood, -1.5f, -0.2f, i * 0.95f, 0.06f, 0.62f, 0.15f);
                s.Box(p, Wood, 1.5f, -0.2f, i * 0.95f, 0.06f, 0.62f, 0.15f);
                s.Beam(Wood, p.ToWorld(i * 2.8f, -0.4f, -0.8f), p.ToWorld(i * 2.8f, 3.2f, -0.8f), 0.08f);
            }

            for (int i = 0; i < 5; i++)
            {
                float x = -1.6f + i * 0.8f;
                s.Drum(p, PropSketch.Sky, 6, x, 0.22f, 0.07f, 0.09f, 0.85f, 1.0f);
                s.Drum(p, PropSketch.White, 8, x + 0.3f, -0.18f, 0.17f, 0.2f, 0.85f, 0.88f);
            }

            s.Drum(p, PropSketch.Red, 8, 0f, 0f, 0.2f, 0.15f, 0.85f, 1.15f);
            Vector3 last = p.ToWorld(-2.8f, 3.1f, -0.8f);
            for (int i = 1; i <= 7; i++)
            {
                float t = i / 7f;
                Vector3 next = p.ToWorld(Mathf.Lerp(-2.8f, 2.8f, t), 3.1f - Mathf.Sin(t * Mathf.PI) * 0.55f, -0.8f);
                s.Beam(PropSketch.Black, last, next, 0.015f);
                if (i < 7)
                {
                    PlantPlacement drop = new PlantPlacement(next, Vector3.up, 0f, 1f, 1);
                    s.Drum(drop, i % 2 == 0 ? lantern : PropSketch.White, 6, 0f, 0f, 0.09f, 0.16f, -0.42f, -0.24f);
                    s.Drum(drop, i % 2 == 0 ? lantern : PropSketch.White, 6, 0f, 0f, 0.16f, 0.07f, -0.24f, -0.06f);
                }

                last = next;
            }

            s.Solidify(p, 0f, 0f, 4.2f, 1f, 2.2f);
        }

        /// <summary>An anchor on end, taller than whoever finds it.</summary>
        public static void Anchor(PropSketch s, PlantPlacement p)
        {
            s.Box(p, Stone, 0f, -0.6f, 0f, 1.4f, 0.9f, 0.7f);
            s.Beam(PropSketch.Black, p.ToWorld(0f, 0.3f, 0f), p.ToWorld(0f, 4.4f, 0f), 0.17f);
            s.Beam(Wood, p.ToWorld(-1.2f, 3.7f, 0f), p.ToWorld(1.2f, 3.7f, 0f), 0.15f);
            Vector3 last = p.ToWorld(-1.75f, 1.85f, 0f);
            for (int i = 1; i <= 8; i++)
            {
                float angle = Mathf.Lerp(-1.25f, 1.25f, i / 8f);
                Vector3 next = p.ToWorld(Mathf.Sin(angle) * 1.85f, 2.4f - Mathf.Cos(angle) * 1.85f, 0f);
                s.Beam(PropSketch.Black, last, next, 0.17f);
                last = next;
            }

            for (int side = -1; side <= 1; side += 2)
            {
                s.Buffer.AddDoubleSided(PropSketch.Black, p.ToWorld(side * 1.35f, 1.7f, 0f), p.ToWorld(side * 1.75f, 2.65f, 0f),
                    p.ToWorld(side * 2.15f, 1.7f, 0f), p.ToWorld(side * 1.75f, 1.6f, 0f));
            }

            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f, b = (i + 1) * Mathf.PI / 3f;
                s.Beam(PropSketch.Black, p.ToWorld(Mathf.Cos(a) * 0.38f, 4.75f + Mathf.Sin(a) * 0.38f, 0f),
                    p.ToWorld(Mathf.Cos(b) * 0.38f, 4.75f + Mathf.Sin(b) * 0.38f, 0f), 0.07f);
            }

            s.Solidify(p, 0f, 0f, 2.8f, 4f, 1.4f);
        }

        /// <summary>A door in its frame, and nothing on either side of it. It is ajar.</summary>
        public static void Door(PropSketch s, PlantPlacement p, int slot)
        {
            s.Box(p, PropSketch.Marble, 0f, -0.6f, 0.15f, 1.5f, 0.75f, 0.9f);
            for (int side = -1; side <= 1; side += 2)
            {
                s.Box(p, PropSketch.White, side * 0.95f, 0.15f, 0f, 0.2f, 2.9f, 0.24f);
                s.Drum(p, PropSketch.Red, 8, side * 1.2f, 0.75f, 0.17f, 0.24f, 0.15f, 0.5f);
                s.Box(p, PropSketch.VineGreen, side * 1.2f, 0.5f, 0.75f, 0.2f, 0.45f, 0.2f);
            }

            s.Box(p, PropSketch.White, 0f, 3.05f, 0f, 1.25f, 0.3f, 0.3f);
            PlantPlacement leaf = p.At(-0.75f, 0f, 0.05f).Turned(-0.75f);
            s.Box(leaf, slot, 0.74f, 0.18f, 0f, 0.74f, 2.82f, 0.05f);
            for (int i = 0; i < 4; i++)
            {
                s.Box(leaf, PropSketch.Sky, (i & 1) == 0 ? 0.40f : 1.08f, (i & 2) == 0 ? 0.42f : 1.75f, 0.05f, 0.26f, 1.05f, 0.012f);
            }

            s.Drum(leaf, PropSketch.Yellow, 6, 1.36f, 0.1f, 0.05f, 0.05f, 1.45f, 1.56f);
            s.Solidify(p, 0f, 0f, 2.4f, 3f, 0.6f);
        }

        /// <summary>A wall, a spout and a trough. The water is painted, and always there.</summary>
        public static void Spring(PropSketch s, PlantPlacement p, int arch)
        {
            s.Box(p, PropSketch.Marble, 0f, -0.8f, -0.4f, 1.7f, 3.5f, 0.35f);
            s.Box(p, PropSketch.PaleRock, 0f, 2.7f, -0.4f, 1.9f, 0.22f, 0.45f);
            s.Box(p, arch, 0f, 0.5f, -0.04f, 0.85f, 1.45f, 0.02f);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 8f, b = (i + 1) * Mathf.PI / 8f;
                s.Buffer.AddTriangleFacing(arch, p.ToWorld(0f, 1.95f, -0.02f),
                    p.ToWorld(Mathf.Cos(a) * 0.85f, 1.95f + Mathf.Sin(a) * 0.55f, -0.02f),
                    p.ToWorld(Mathf.Cos(b) * 0.85f, 1.95f + Mathf.Sin(b) * 0.55f, -0.02f), p.Forward);
            }

            s.Box(p, PropSketch.Marble, 0f, -0.6f, 0.65f, 1.4f, 1.15f, 0.62f);
            s.Box(p, PropSketch.Sky, 0f, 0.55f, 0.65f, 1.22f, 0.02f, 0.46f);
            s.Beam(PropSketch.Yellow, p.ToWorld(0f, 1.25f, -0.05f), p.ToWorld(0f, 1.2f, 0.4f), 0.06f);
            s.Beam(PropSketch.White, p.ToWorld(0f, 1.2f, 0.42f), p.ToWorld(0f, 0.55f, 0.52f), 0.035f);
            s.Solidify(p, 0f, 0.2f, 3.4f, 2.6f, 2.1f);
        }

        /// <summary>A swing under one tree.</summary>
        public static void Swing(PropSketch s, PlantPlacement p, int leaves, int lighter, ref PlantRandom random)
        {
            s.Drum(p, PropSketch.Bark, 7, -1.9f, -0.6f, 0.75f, 0.42f, -0.6f, 4.6f);
            s.Beam(PropSketch.Bark, p.ToWorld(-1.9f, 4.0f, -0.6f), p.ToWorld(2.4f, 5.0f, 0.1f), 0.22f);
            s.Beam(PropSketch.Bark, p.ToWorld(-1.9f, 4.2f, -0.6f), p.ToWorld(-3.4f, 6.2f, -1.2f), 0.2f);
            s.Blob(leaves, p.ToWorld(-3.3f, 6.6f, -1.2f), 2.1f, 1.5f, ref random);
            s.Blob(lighter, p.ToWorld(-1.0f, 7.4f, -0.8f), 2.7f, 1.8f, ref random);
            s.Blob(leaves, p.ToWorld(1.9f, 6.4f, -0.2f), 2.3f, 1.5f, ref random);
            for (int side = -1; side <= 1; side += 2)
            {
                s.Beam(Pale, p.ToWorld(1.2f + side * 0.38f, 4.75f, 0f), p.ToWorld(1.2f + side * 0.38f, 0.72f, 0.7f), 0.025f);
            }

            s.Box(p, PropSketch.Red, 1.2f, 0.66f, 0.7f, 0.5f, 0.07f, 0.2f);
            s.Solidify(p, -1.9f, -0.6f, 1.3f, 4.5f, 1.3f);
        }

        /// <summary>A striped hut on legs, from a beach with bathing machines.</summary>
        public static void BeachHut(PropSketch s, PlantPlacement p)
        {
            for (int i = 0; i < 4; i++)
            {
                s.Box(p, Wood, (i & 1) == 0 ? -1.1f : 1.1f, -0.6f, (i & 2) == 0 ? -1.3f : 1.1f, 0.1f, 1.2f, 0.1f);
            }

            s.Box(p, Pale, 0f, 0.55f, 0.2f, 1.45f, 0.12f, 1.75f);
            for (int i = 0; i < 9; i++)
            {
                s.Box(p, i % 2 == 0 ? PropSketch.White : PropSketch.Sky, -1.2f + i * 0.3f, 0.67f, -0.2f, 0.15f, 2.1f, 1.2f);
            }

            BuildingMeshes.AddGableRoof(s.Buffer, p.At(0f, 0f, -0.2f), PropSketch.White, PropSketch.Red, 1.35f, 1.2f, 2.77f, 3.8f, 0.25f);
            s.Box(p, PropSketch.Red, 0f, 0.67f, 1.01f, 0.45f, 1.7f, 0.03f);
            s.Drum(p, PropSketch.Yellow, 6, 0.3f, 1.06f, 0.05f, 0.05f, 1.4f, 1.5f);
            for (int i = 0; i < 3; i++)
            {
                s.Box(p, Pale, 0f, -0.35f + i * 0.3f, 2.75f - i * 0.3f, 0.6f, 0.12f, 0.17f);
            }

            s.Solidify(p, 0f, -0.1f, 2.9f, 3f, 2.8f);
        }

        /// <summary>Taller than the car, with a scarf.</summary>
        public static void Snowman(PropSketch s, PlantPlacement p, ref PlantRandom random)
        {
            s.Blob(PropSketch.Snow, p.ToWorld(0f, 0.9f, 0f), 1.45f, 1.2f, ref random);
            s.Blob(PropSketch.Snow, p.ToWorld(0f, 2.6f, 0f), 1.05f, 0.95f, ref random);
            s.Blob(PropSketch.Snow, p.ToWorld(0f, 4.0f, 0f), 0.72f, 0.70f, ref random);
            s.Drum(p, PropSketch.Red, 8, 0f, 0f, 0.75f, 0.70f, 3.2f, 3.48f);
            s.Buffer.AddDoubleSided(PropSketch.Red, p.ToWorld(0.35f, 3.3f, 0.75f), p.ToWorld(0.7f, 3.3f, 0.7f),
                p.ToWorld(0.8f, 2.1f, 1.1f), p.ToWorld(0.4f, 2.1f, 1.15f));
            s.Drum(p, PropSketch.Black, 10, 0f, 0f, 0.80f, 0.80f, 4.45f, 4.55f);
            s.Drum(p, PropSketch.Black, 10, 0f, 0f, 0.50f, 0.55f, 4.55f, 5.4f);
            s.Drum(p, PropSketch.Red, 10, 0f, 0f, 0.53f, 0.54f, 4.58f, 4.75f);
            s.Beam(PropSketch.Yellow, p.ToWorld(0f, 4.0f, 0.5f), p.ToWorld(0f, 3.92f, 1.35f), 0.09f);
            for (int side = -1; side <= 1; side += 2)
            {
                s.Box(p, PropSketch.Black, side * 0.24f, 4.12f, 0.66f, 0.07f, 0.14f, 0.06f);
                s.Beam(PropSketch.Bark, p.ToWorld(side * 0.8f, 2.7f, 0f), p.ToWorld(side * 2.1f, 3.5f, 0.3f), 0.06f);
                s.Beam(PropSketch.Bark, p.ToWorld(side * 1.75f, 3.28f, 0.22f), p.ToWorld(side * 2.0f, 3.9f, 0.2f), 0.04f);
            }

            for (int i = 0; i < 3; i++)
            {
                s.Box(p, PropSketch.Black, 0f, 2.15f + i * 0.35f, 1.0f, 0.07f, 0.13f, 0.06f);
            }

            s.Solidify(p, 0f, 0f, 2.2f, 4.5f, 2.2f);
        }

        /// <summary>A sledge with presents still on it.</summary>
        public static void Sledge(PropSketch s, PlantPlacement p)
        {
            PlantPlacement at = s.Stand(p, 0f, 0f, Mathf.PI * 0.5f - 0.3f, 1);
            for (int side = -1; side <= 1; side += 2)
            {
                s.Beam(PropSketch.Red, at.ToWorld(side * 0.7f, 0.1f, -1.9f), at.ToWorld(side * 0.7f, 0.1f, 1.7f), 0.07f);
                s.Beam(PropSketch.Red, at.ToWorld(side * 0.7f, 0.1f, 1.7f), at.ToWorld(side * 0.7f, 0.55f, 2.3f), 0.07f);
                s.Beam(PropSketch.Red, at.ToWorld(side * 0.7f, 0.55f, 2.3f), at.ToWorld(side * 0.7f, 1.05f, 2.2f), 0.07f);
                for (int i = -1; i <= 1; i++)
                {
                    s.Beam(Wood, at.ToWorld(side * 0.7f, 0.1f, i * 1.3f), at.ToWorld(side * 0.6f, 0.65f, i * 1.3f), 0.05f);
                }
            }

            for (int i = 0; i < 5; i++)
            {
                s.Box(at, Pale, -0.62f + i * 0.31f, 0.65f, -0.1f, 0.13f, 0.07f, 1.8f);
            }

            Present(-0.25f, -1.0f, 0.5f, 0.8f, PropSketch.Sky, PropSketch.White, 0.72f);
            Present(0.2f, 0.15f, 0.42f, 0.6f, PropSketch.Pink, PropSketch.Yellow, 0.72f);
            Present(-0.15f, 1.1f, 0.38f, 0.95f, PropSketch.VineGreen, PropSketch.Red, 0.72f);
            Present(-0.2f, -0.9f, 0.32f, 0.5f, PropSketch.Red, PropSketch.White, 1.52f);
            s.Solidify(at, 0f, 0f, 1.5f, 1.5f, 3.8f);

            void Present(float x, float z, float half, float tall, int paper, int ribbon, float y)
            {
                s.Box(at, paper, x, y, z, half, tall, half);
                s.Box(at, ribbon, x, y, z, half + 0.012f, tall + 0.012f, 0.07f);
                s.Box(at, ribbon, x, y, z, 0.07f, tall + 0.012f, half + 0.012f);
                s.Box(at, ribbon, x, y + tall, z, 0.15f, 0.14f, 0.05f);
            }
        }

        /// <summary>A cup for nobody in particular.</summary>
        public static void Cup(PropSketch s, PlantPlacement p)
        {
            s.Box(p, PropSketch.Marble, 0f, -0.6f, 0f, 1.1f, 1.3f, 1.1f);
            s.Box(p, PropSketch.Black, 0f, 0.7f, 0f, 0.85f, 0.5f, 0.85f);
            s.Drum(p, PropSketch.Yellow, 10, 0f, 0f, 0.62f, 0.2f, 1.2f, 1.6f);
            s.Drum(p, PropSketch.Yellow, 10, 0f, 0f, 0.2f, 0.18f, 1.6f, 2.1f);
            s.Drum(p, PropSketch.Yellow, 10, 0f, 0f, 0.3f, 0.95f, 2.1f, 2.9f);
            s.Drum(p, PropSketch.Yellow, 10, 0f, 0f, 0.95f, 1.15f, 2.9f, 4.1f);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 last = p.ToWorld(side * 1.05f, 3.9f, 0f);
                for (int i = 1; i <= 5; i++)
                {
                    float angle = i * Mathf.PI / 5f;
                    Vector3 next = p.ToWorld(side * (0.98f + Mathf.Sin(angle) * 0.7f), 3.35f + Mathf.Cos(angle) * 0.55f, 0f);
                    s.Beam(PropSketch.Yellow, last, next, 0.08f);
                    last = next;
                }
            }

            s.Solidify(p, 0f, 0f, 2.2f, 4f, 2.2f);
        }

        /// <summary>A stack of tyres that has got out of hand, with a flag on it.</summary>
        public static void TyreTower(PropSketch s, PlantPlacement p, ref PlantRandom random)
        {
            float y = -0.2f;
            for (int i = 0; i < 11; i++)
            {
                float reach = Mathf.Lerp(1.25f, 0.6f, i / 10f);
                float x = random.Range(-0.1f, 0.1f), z = random.Range(-0.1f, 0.1f);
                int slot = i % 4 == 1 ? PropSketch.White : i % 4 == 3 ? PropSketch.Red : PropSketch.Black;
                s.Drum(p, slot, 12, x, z, reach * 0.86f, reach, y, y + 0.17f);
                s.Drum(p, slot, 12, x, z, reach, reach * 0.86f, y + 0.17f, y + 0.46f);
                y += 0.46f;
            }

            RegionPropMeshes.Flag(s, p.At(0f, y - 0.1f, 0f), PropSketch.Yellow, 2.6f);
            s.Solidify(p, 0f, 0f, 2f, 5f, 2f);
        }

        /// <summary>A round gate through a white wall.</summary>
        public static void MoonGate(PropSketch s, PlantPlacement p, int wall, ref PlantRandom random)
        {
            const float Radius = 1.75f, Middle = 1.9f, Half = 0.25f;
            const int Steps = 20;
            for (int i = 0; i < Steps; i++)
            {
                float a0 = i * Mathf.PI * 2f / Steps, a1 = (i + 1) * Mathf.PI * 2f / Steps;
                Vector2 Inner(float a) => new Vector2(Mathf.Cos(a) * Radius, Middle + Mathf.Sin(a) * Radius);
                Vector2 Outer(float a)
                {
                    float reach = Mathf.Min(3.3f / Mathf.Max(0.01f, Mathf.Abs(Mathf.Cos(a))), 2.5f / Mathf.Max(0.01f, Mathf.Abs(Mathf.Sin(a))));
                    return new Vector2(Mathf.Cos(a) * reach, Middle + Mathf.Sin(a) * reach);
                }

                Vector2 i0 = Inner(a0), i1 = Inner(a1), o0 = Outer(a0), o1 = Outer(a1);
                Vector3 At(Vector2 v, float z) => p.ToWorld(v.x, v.y, z);
                for (int side = -1; side <= 1; side += 2)
                {
                    s.Buffer.AddQuadFacing(wall, At(i0, side * Half), At(i1, side * Half), At(o1, side * Half), At(o0, side * Half), p.Forward * side);
                }

                Vector2 inward = new Vector2(0f, Middle) - (i0 + i1) * 0.5f;
                Vector3 toMiddle = p.ToWorld(inward.x, inward.y, 0f) - p.ToWorld(0f, 0f, 0f);
                s.Buffer.AddQuadFacing(PropSketch.PaleRock, At(i0, -Half), At(i1, -Half), At(i1, Half), At(i0, Half), toMiddle);
                s.Buffer.AddQuadFacing(wall, At(o0, -Half), At(o1, -Half), At(o1, Half), At(o0, Half), -toMiddle);
            }

            s.Box(p, PropSketch.Teal, 0f, 4.35f, 0f, 3.5f, 0.2f, 0.5f);
            for (int side = -1; side <= 1; side += 2)
            {
                s.Blob(PropSketch.Pink, p.ToWorld(side * 3.3f, 0.8f, 0.7f), 0.85f, 0.7f, ref random);
                s.Solidify(p, side * 2.6f, 0f, 1.6f, 4f, 0.6f);
            }
        }

        /// <summary>An easel with the view on it, half finished.</summary>
        public static void Easel(PropSketch s, PlantPlacement p)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                s.Beam(Pale, p.ToWorld(side * 0.9f, -0.1f, 0.5f), p.ToWorld(side * 0.12f, 3.3f, -0.15f), 0.06f);
            }

            s.Beam(Pale, p.ToWorld(0f, -0.1f, -1.1f), p.ToWorld(0f, 3.2f, -0.15f), 0.06f);
            s.Box(p, Pale, 0f, 1.05f, 0.42f, 1.05f, 0.08f, 0.12f);
            s.Box(p, PropSketch.White, 0f, 1.13f, 0.34f, 1.0f, 1.5f, 0.04f);
            s.Box(p, PropSketch.Sky, 0f, 1.75f, 0.385f, 0.9f, 0.78f, 0.01f);
            s.Box(p, PropSketch.VineGreen, 0f, 1.22f, 0.385f, 0.9f, 0.54f, 0.012f);
            s.Buffer.AddTriangleFacing(PropSketch.DarkRock, p.ToWorld(-0.8f, 1.74f, 0.41f), p.ToWorld(0.1f, 1.74f, 0.41f),
                p.ToWorld(-0.3f, 2.3f, 0.41f), p.Forward);
            s.Buffer.AddTriangleFacing(PropSketch.Pink, p.ToWorld(0.25f, 1.6f, 0.42f), p.ToWorld(0.75f, 1.6f, 0.42f),
                p.ToWorld(0.5f, 2.0f, 0.42f), p.Forward);
            s.Drum(p, PropSketch.Red, 8, 1.3f, 1.1f, 0.3f, 0.3f, 0.45f, 0.55f);
            s.Drum(p, Wood, 6, 1.3f, 1.1f, 0.2f, 0.07f, -0.1f, 0.45f);
            s.Drum(p, PropSketch.Teal, 6, -1.2f, 0.8f, 0.13f, 0.16f, -0.05f, 0.28f);
            s.Solidify(p, 0f, 0f, 1.9f, 2.6f, 1.2f);
        }

        /// <summary>A telescope on a stand, pointed at whatever is best from here.</summary>
        public static void Telescope(PropSketch s, PlantPlacement p)
        {
            s.Box(p, Pale, 0f, -0.5f, 0f, 1.6f, 0.75f, 1.6f);
            for (int i = 0; i < 3; i++)
            {
                float angle = i * Mathf.PI * 2f / 3f + 0.5f;
                s.Beam(Wood, p.ToWorld(Mathf.Cos(angle) * 0.9f, 0.2f, Mathf.Sin(angle) * 0.9f), p.ToWorld(0f, 2.1f, 0f), 0.07f);
            }

            s.Beam(PropSketch.Red, p.ToWorld(-1.0f, 1.75f, -0.4f), p.ToWorld(0.9f, 2.9f, 0.4f), 0.2f);
            s.Beam(PropSketch.White, p.ToWorld(0.85f, 2.87f, 0.38f), p.ToWorld(1.5f, 3.27f, 0.65f), 0.27f);
            s.Beam(PropSketch.Black, p.ToWorld(-1.3f, 1.56f, -0.53f), p.ToWorld(-0.98f, 1.76f, -0.4f), 0.1f);
            s.Solidify(p, 0f, 0f, 3.2f, 1.8f, 3.2f);
        }
    }
}

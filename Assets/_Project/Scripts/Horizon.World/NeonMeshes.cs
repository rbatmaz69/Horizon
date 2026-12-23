using UnityEngine;
using B = Horizon.World.BuildingMeshes;

namespace Horizon.World
{
    /// <summary>
    /// Signs that burn in a colour: what a city street is at night.
    ///
    /// <para>They are drawn into the window glass's own slot and marked on their vertices, so a street of them
    /// costs no draw call at all. See <see cref="VegetationMeshBuffer.AddNeon"/> and Horizon/Glass. There is no
    /// text in this world, so every sign is a shape.</para>
    /// </summary>
    public static class NeonMeshes
    {
        public static readonly Color Pink = new Color(1f, 0.07f, 0.42f);
        public static readonly Color Cyan = new Color(0.05f, 0.72f, 1f);
        public static readonly Color Amber = new Color(1f, 0.42f, 0.05f);
        public static readonly Color Lime = new Color(0.22f, 1f, 0.30f);
        public static readonly Color Violet = new Color(0.46f, 0.14f, 1f);
        public static readonly Color Red = new Color(1f, 0.06f, 0.05f);
        public static readonly Color Ice = new Color(0.82f, 0.92f, 1f);

        private static readonly Color[] Tubes = { Pink, Cyan, Amber, Lime, Violet, Red, Ice };

        /// <summary>A flat thing to draw on: a place, and the two directions across it.</summary>
        private readonly struct Board
        {
            private readonly VegetationMeshBuffer buffer;
            private readonly Vector3 at;
            private readonly Vector3 along;
            private readonly Vector3 up;
            private readonly Vector3 outward;

            public Board(VegetationMeshBuffer buffer, Vector3 at, Vector3 along, Vector3 up, Vector3 outward)
            {
                this.buffer = buffer;
                this.at = at;
                this.along = along;
                this.up = up;
                this.outward = outward;
            }

            private Vector3 On(Vector2 p) => at + along * p.x + up * p.y;

            public void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color colour)
            {
                buffer.AddNeon(B.WindowLitSubmesh, On(a), On(b), On(c), On(d), outward, colour);
            }

            public void Bar(float x0, float y0, float x1, float y1, Color colour)
            {
                Quad(new Vector2(x0, y0), new Vector2(x1, y0), new Vector2(x1, y1), new Vector2(x0, y1), colour);
            }

            public void Line(Vector2 a, Vector2 b, float half, Color colour)
            {
                Vector2 side = (b - a).normalized * half;
                side = new Vector2(-side.y, side.x);
                Quad(a - side, b - side, b + side, a + side, colour);
            }

            /// <summary>A disc of six corners, as two pieces.</summary>
            public void Disc(float x, float y, float r, Color colour)
            {
                var c = new Vector2[6];
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.PI / 3f;
                    c[i] = new Vector2(x + Mathf.Cos(a) * r, y + Mathf.Sin(a) * r);
                }

                Quad(c[0], c[1], c[2], c[3], colour);
                Quad(c[3], c[4], c[5], c[0], colour);
            }

            public void Glyph(int kind, float x, float y, float s, Color colour)
            {
                float t = s * 0.16f;
                switch (kind % 6)
                {
                    case 0:
                        Disc(x, y, s * 0.8f, colour);
                        break;
                    case 1:
                        Line(new Vector2(x - s * 0.7f, y + s * 0.4f), new Vector2(x, y - s * 0.4f), t, colour);
                        Line(new Vector2(x, y - s * 0.4f), new Vector2(x + s * 0.7f, y + s * 0.4f), t, colour);
                        break;
                    case 2:
                        for (int i = 0; i < 6; i++)
                        {
                            float a = i * Mathf.PI / 3f, b = (i + 1) * Mathf.PI / 3f;
                            Line(new Vector2(x + Mathf.Cos(a) * s * 0.75f, y + Mathf.Sin(a) * s * 0.75f),
                                new Vector2(x + Mathf.Cos(b) * s * 0.75f, y + Mathf.Sin(b) * s * 0.75f), t, colour);
                        }

                        break;
                    case 3:
                        Bar(x - s * 0.7f, y + s * 0.3f, x + s * 0.7f, y + s * 0.6f, colour);
                        Bar(x - s * 0.7f, y - s * 0.15f, x + s * 0.7f, y + s * 0.15f, colour);
                        Bar(x - s * 0.7f, y - s * 0.6f, x + s * 0.7f, y - s * 0.3f, colour);
                        break;
                    case 4:
                        Quad(new Vector2(x, y - s * 0.8f), new Vector2(x + s * 0.6f, y), new Vector2(x, y + s * 0.8f),
                            new Vector2(x - s * 0.6f, y), colour);
                        break;
                    default:
                        Line(new Vector2(x + s * 0.3f, y + s * 0.8f), new Vector2(x - s * 0.35f, y), t, colour);
                        Line(new Vector2(x - s * 0.35f, y), new Vector2(x + s * 0.35f, y), t, colour);
                        Line(new Vector2(x + s * 0.35f, y), new Vector2(x - s * 0.3f, y - s * 0.8f), t, colour);
                        break;
                }
            }
        }

        /// <summary>
        /// What a building in the city wears after dark. Its dice are its own, so nothing about the house under
        /// it moves. Returns how many signs it put up.
        /// </summary>
        public static int AddTo(VegetationMeshBuffer buffer, in PlantPlacement place, in BuildingFootprint foot,
            float chance, bool flatRoof)
        {
            var random = new PlantRandom(place.Seed ^ 0x6e656f6eu);
            int count = 0;
            var front = new Facade(buffer, place, 0, 0f, foot.Forward, foot.HalfWidth, foot.HalfDepth);

            if (random.Chance(chance))
            {
                float x = (random.Chance(0.5f) ? 1f : -1f) * (foot.HalfWidth - random.Range(0.6f, 1.6f));
                Blade(buffer, front, x, random.Range(4.7f, 5.4f), random.Range(3.2f, Mathf.Clamp(foot.Height - 7f, 3.4f, 7.5f)),
                    ref random, out Color frame);
                Glow(x, frame);
                count++;
            }

            if (random.Chance(chance * 0.8f))
            {
                // Two tubes along the top of the shops.
                Color colour = Pick(ref random);
                Board wall = OnWall(buffer, front, 0.32f);
                wall.Bar(-foot.HalfWidth + 0.3f, 4.02f, foot.HalfWidth - 0.3f, 4.16f, colour);
                wall.Bar(-foot.HalfWidth + 0.3f, 4.28f, foot.HalfWidth - 0.3f, 4.37f, random.Chance(0.5f) ? colour : Pick(ref random));
                Glow(-foot.HalfWidth * 0.5f, colour);
                Glow(foot.HalfWidth * 0.5f, colour);
                count++;
            }

            if (flatRoof && random.Chance(0.42f))
            {
                Billboard(buffer, place, 0f, foot.Height + 0.4f, foot.Forward + foot.HalfDepth - 1.6f, 0f,
                    random.Range(4.2f, 5.6f), ref random);
                count++;
            }

            return count;

            // What the sign throws on the paving under it.
            void Glow(float x, Color colour)
            {
                Vector3 on = front.On(x, StreetLifeMeshes.Paving + 0.03f, 1.9f);
                buffer.AddGlow(B.LampPoolSubmesh, on, (front.On(x + 1f, 0f, 0f) - front.On(x, 0f, 0f)) * 4.5f,
                    (front.On(x, 0f, 1f) - front.On(x, 0f, 0f)) * 1.85f, colour);
            }
        }

        private static Color Pick(ref PlantRandom random) => Tubes[(int)(random.NextSeed() % (uint)Tubes.Length)];

        private static Board OnWall(VegetationMeshBuffer buffer, in Facade wall, float proud)
        {
            Vector3 at = wall.On(0f, 0f, proud);
            Vector3 along = wall.On(1f, 0f, proud) - at;
            Vector3 up = wall.On(0f, 1f, proud) - at;
            return new Board(buffer, at, along, up, wall.On(0f, 0f, proud + 1f) - at);
        }

        /// <summary>A tall sign standing out over the pavement, the same on both sides.</summary>
        private static void Blade(VegetationMeshBuffer buffer, in Facade wall, float x, float from, float height,
            ref PlantRandom random, out Color frame)
        {
            const float near = 0.25f;
            const float far = 1.75f;
            wall.Slab(B.BlackSubmesh, x, from, 0.13f, height, near, far);
            wall.Slab(B.SteelSubmesh, x, from + 0.5f, 0.05f, 0.08f, 0f, near);
            wall.Slab(B.SteelSubmesh, x, from + height - 0.6f, 0.05f, 0.08f, 0f, near);

            frame = Pick(ref random);
            Color ink = Pick(ref random);
            int glyph = (int)(random.NextSeed() % 6u);
            int step = random.Chance(0.5f) ? 0 : 1;
            int cells = Mathf.Max(2, Mathf.FloorToInt((height - 0.5f) / 1.05f));
            float cell = (height - 0.5f) / cells;

            Vector3 origin = wall.On(x, from, (near + far) * 0.5f);
            Vector3 across = (wall.On(x, from, far) - wall.On(x, from, near)).normalized;
            Vector3 along = (wall.On(x + 1f, from, near) - wall.On(x, from, near)).normalized;
            Vector3 up = (wall.On(x, from + 1f, near) - wall.On(x, from, near)).normalized;
            const float half = (far - near) * 0.5f - 0.09f;

            for (int side = -1; side <= 1; side += 2)
            {
                var board = new Board(buffer, origin + along * (side * 0.15f), across, up, along * side);
                board.Bar(-half, 0.08f, -half + 0.1f, height - 0.08f, frame);
                board.Bar(half - 0.1f, 0.08f, half, height - 0.08f, frame);
                board.Bar(-half, 0.08f, half, 0.15f, frame);
                board.Bar(-half, height - 0.15f, half, height - 0.08f, frame);
                for (int i = 0; i < cells; i++)
                {
                    board.Glyph(glyph + i * step, 0f, 0.25f + cell * (i + 0.5f), Mathf.Min(0.52f, cell * 0.46f), ink);
                }
            }
        }

        /// <summary>
        /// A picture on a frame: a sunset, a car, an arrow or a mountain. The colours are kept low, because it is
        /// forty square metres of light and not a tube.
        /// </summary>
        public static void Billboard(VegetationMeshBuffer buffer, in PlantPlacement place, float x, float y, float z,
            float turn, float half, ref PlantRandom random)
        {
            float yaw = Mathf.Atan2(place.Forward.x, place.Forward.z) + turn;
            var p = new PlantPlacement(place.ToWorld(x, y, z), place.Up, yaw, 1f, place.Seed);
            float tall = half * 0.95f;
            const float lift = 1.5f;

            for (int i = -1; i <= 1; i++)
            {
                BuildingKit.Box(buffer, p, B.SteelSubmesh, i * half * 0.8f, -1.2f, -0.25f, 0.09f, lift + tall + 1f, 0.09f);
                BuildingKit.Box(buffer, p, B.SteelSubmesh, i * half * 0.8f, -1.2f, -1.6f, 0.07f, lift + 1f, 0.07f);
            }

            BuildingKit.Box(buffer, p, B.BlackSubmesh, 0f, lift, 0f, half + 0.18f, tall + 0.3f, 0.14f);
            var board = new Board(buffer, p.ToWorld(0f, lift + 0.15f, 0.16f), p.Right, p.Up, p.Forward);

            switch (random.NextSeed() % 4u)
            {
                case 0:
                    for (int i = 0; i < 5; i++)
                    {
                        Color band = Color.Lerp(new Color(0.42f, 0.10f, 0.02f), new Color(0.05f, 0.02f, 0.16f), i / 4f);
                        board.Bar(-half, tall * i / 5f, half, tall * (i + 1f) / 5f, band);
                    }

                    board = Raised(buffer, p, lift, 0.18f);
                    board.Disc(0f, tall * 0.42f, tall * 0.28f, new Color(0.9f, 0.36f, 0.06f));
                    board = Raised(buffer, p, lift, 0.20f);
                    board.Bar(-half, 0f, half, tall * 0.26f, new Color(0.03f, 0.02f, 0.07f));
                    break;

                case 1:
                    board.Bar(-half, 0f, half, tall, new Color(0.02f, 0.05f, 0.10f));
                    board = Raised(buffer, p, lift, 0.18f);
                    CarShape(board, half * 0.72f, tall * 0.34f, Pink * 0.8f, new Color(0.02f, 0.05f, 0.10f));
                    for (int i = 0; i < 4; i++)
                    {
                        float at = tall * (0.62f + i * 0.09f);
                        board.Bar(-half * (0.9f - i * 0.16f), at, half * (0.1f + i * 0.2f), at + 0.09f, Cyan * 0.7f);
                    }

                    break;

                case 2:
                    board.Bar(-half, 0f, half, tall, new Color(0.10f, 0.06f, 0.01f));
                    board = Raised(buffer, p, lift, 0.18f);
                    for (int i = 0; i < 4; i++)
                    {
                        float at = Mathf.Lerp(-half * 0.75f, half * 0.5f, i / 3f);
                        board.Line(new Vector2(at, tall * 0.16f), new Vector2(at + tall * 0.34f, tall * 0.5f), 0.26f, Amber * (0.5f + i * 0.15f));
                        board.Line(new Vector2(at + tall * 0.34f, tall * 0.5f), new Vector2(at, tall * 0.84f), 0.26f, Amber * (0.5f + i * 0.15f));
                    }

                    break;

                default:
                    board.Bar(-half, 0f, half, tall, new Color(0.02f, 0.10f, 0.14f));
                    board = Raised(buffer, p, lift, 0.18f);
                    board.Disc(half * 0.5f, tall * 0.72f, tall * 0.12f, Ice * 0.8f);
                    board.Quad(new Vector2(-half, 0f), new Vector2(half * 0.3f, 0f), new Vector2(-half * 0.3f, tall * 0.82f),
                        new Vector2(-half * 0.36f, tall * 0.82f), new Color(0.10f, 0.34f, 0.40f));
                    board = Raised(buffer, p, lift, 0.20f);
                    board.Quad(new Vector2(-half * 0.3f, 0f), new Vector2(half, 0f), new Vector2(half * 0.42f, tall * 0.5f),
                        new Vector2(half * 0.36f, tall * 0.5f), new Color(0.05f, 0.20f, 0.26f));
                    break;
            }
        }

        private static Board Raised(VegetationMeshBuffer buffer, in PlantPlacement p, float lift, float proud) =>
            new Board(buffer, p.ToWorld(0f, lift + 0.15f, proud), p.Right, p.Up, p.Forward);

        /// <summary>A low car from the side, two wheels knocked out of it.</summary>
        private static void CarShape(in Board board, float half, float y, Color paint, Color ground)
        {
            float h = half * 0.24f;
            board.Quad(new Vector2(-half, y), new Vector2(half, y), new Vector2(half * 0.96f, y + h), new Vector2(-half, y + h), paint);
            board.Quad(new Vector2(-half * 0.62f, y + h), new Vector2(half * 0.42f, y + h),
                new Vector2(half * 0.06f, y + h * 2f), new Vector2(-half * 0.34f, y + h * 2f), paint);
            for (int i = -1; i <= 1; i += 2)
            {
                board.Disc(i * half * 0.6f, y, h * 0.7f, ground);
                board.Disc(i * half * 0.6f, y, h * 0.42f, paint);
            }
        }
    }
}

using System;
using UnityEngine;

namespace Horizon.EditorTools
{
    /// <summary>
    /// The vinyls, each one a few lines of arithmetic. A picture is the car from the side in its upper half and
    /// from above in its lower half, tail at the left. Red, green and blue say where the three colours go, and
    /// alpha is a number, which the shader turns round on the car's left so that it can be read.
    ///
    /// <para>Measured in half-metres of a car 4.8 long: along runs from 0 at the tail to 9.6 at the nose, up from 0 at
    /// the sill to 3 at the roof, across from -2 to 2. So a circle is a circle.</para>
    /// </summary>
    internal static class VinylPainter
    {
        internal const int Count = 24;
        private const int Size = 512;
        private const float Long = 9.6f;
        private const float High = 3f;
        private const float Wide = 2f;

        private struct Ink
        {
            public bool First;
            public bool Second;
            public bool Third;
            public bool Number;
        }

        internal static Texture2D Paint(int index)
        {
            const int fine = 3;
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                bool side = y >= Size / 2;
                for (int x = 0; x < Size; x++)
                {
                    int r = 0, g = 0, b = 0, a = 0;
                    for (int s = 0; s < fine * fine; s++)
                    {
                        float u = (x + (s % fine + 0.5f) / fine) / Size * Long;
                        float v = (y % (Size / 2) + (s / fine + 0.5f) / fine) / (Size / 2);
                        Ink ink = side ? Side(index, u, v * High) : Plan(index, u, (v * 2f - 1f) * Wide);
                        r += ink.First ? 1 : 0;
                        g += ink.Second ? 1 : 0;
                        b += ink.Third ? 1 : 0;
                        a += ink.Number ? 1 : 0;
                    }

                    const int all = fine * fine;
                    pixels[y * Size + x] = new Color32((byte)(r * 255 / all), (byte)(g * 255 / all), (byte)(b * 255 / all), (byte)(a * 255 / all));
                }
            }

            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, true, true)
            {
                name = $"Vinyl{index + 1:00}", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 2,
            };
            texture.SetPixels32(pixels);
            texture.Apply(true);
            UnityEditor.EditorUtility.CompressTexture(texture, TextureFormat.ASTC_5x5, UnityEditor.TextureCompressionQuality.Best);
            texture.Apply(false, true);
            return texture;
        }

        // --- Shapes ------------------------------------------------------------------------------------------

        private static bool Band(float at, float middle, float half) => Mathf.Abs(at - middle) < half;

        private static float Hash(int n) => Mathf.Repeat(Mathf.Sin(n * 127.1f + 11.7f) * 43758.547f, 1f);

        private static float Cloud(float x, float y) =>
            Mathf.PerlinNoise(x + 37.1f, y + 11.3f) * 0.65f + Mathf.PerlinNoise(x * 2.3f + 5.7f, y * 2.3f + 71.9f) * 0.35f;

        /// <summary>A blade along a curve: thickest near one end, and gone at the other.</summary>
        private static bool Blade(float x, float y, float from, float to, float y0, float y1, float bend, float thick)
        {
            float t = (x - from) / (to - from);
            if (t < 0f || t > 1f)
            {
                return false;
            }

            float middle = Mathf.Lerp(y0, y1, t) + bend * Mathf.Sin(t * Mathf.PI);
            float half = thick * Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.55f));
            return Mathf.Abs(y - middle) < half;
        }

        private static bool Star(float x, float y, float size)
        {
            float a = Mathf.Repeat(Mathf.Atan2(x, y) / (2f * Mathf.PI) * 5f, 1f) - 0.5f;
            float r = Mathf.Sqrt(x * x + y * y);
            return r < size * Mathf.Lerp(0.42f, 1f, Mathf.Pow(Mathf.Abs(a) * 2f, 1.25f));
        }

        private static bool Hexagon(float x, float y, float size)
        {
            x = Mathf.Abs(x);
            y = Mathf.Abs(y);
            return Mathf.Max(x * 0.866f + y * 0.5f, y) < size;
        }

        /// <summary>One licking tongue after another, from the nose back.</summary>
        private static float Tongue(float y, float pitch, int seed)
        {
            float at = y / pitch + seed * 0.37f;
            int n = Mathf.FloorToInt(at);
            float f = at - n;
            return (0.55f + 0.9f * Hash(n + seed * 31)) * Mathf.Pow(1f - Mathf.Abs(f * 2f - 1f), 0.62f);
        }

        private static bool Figure(string text, float x, float y, float height)
        {
            float unit = height / 6f;
            float left = -Horizon.Core.StrokeFont.Width(text) * unit * 0.5f;
            var bars = Bars;
            foreach (char letter in text)
            {
                Horizon.Core.StrokeFont.Bars(letter, bars);
                foreach ((Vector2 from, Vector2 to) in bars)
                {
                    Vector2 a = new Vector2(left + from.x * unit, (from.y - 3f) * unit);
                    Vector2 b = new Vector2(left + to.x * unit, (to.y - 3f) * unit);
                    Vector2 p = new Vector2(x, y) - a;
                    Vector2 d = b - a;
                    float t = Mathf.Clamp01(Vector2.Dot(p, d) / Mathf.Max(1e-5f, d.sqrMagnitude));
                    if ((p - d * t).magnitude < unit * 0.72f)
                    {
                        return true;
                    }
                }

                left += (Horizon.Core.StrokeFont.Wide(letter) + Horizon.Core.StrokeFont.Gap) * unit;
            }

            return false;
        }

        private static readonly System.Collections.Generic.List<(Vector2 From, Vector2 To)> Bars =
            new System.Collections.Generic.List<(Vector2, Vector2)>();

        // --- From the side -----------------------------------------------------------------------------------

        private static Ink Side(int index, float x, float y)
        {
            var ink = new Ink();
            float slant = x + (y - 1f) * 0.75f;
            switch (index)
            {
                case 0: // Racing stripes: over the top, so nothing here but a line at the sill.
                    ink.First = Band(y, 0.50f, 0.055f);
                    break;
                case 1: // One broad stripe and a fine one beside it.
                    ink.Second = Band(y, 0.52f, 0.07f);
                    break;
                case 2: // Sill stripe, the kind with three lines.
                    ink.First = Band(y, 0.62f, 0.11f);
                    ink.Second = Band(y, 0.42f, 0.045f) || Band(y, 0.81f, 0.03f);
                    break;
                case 3: // Wedge: a colour that comes up out of the sill towards the tail.
                    ink.First = y < 0.35f + Mathf.Pow(1f - x / Long, 1.4f) * 2.1f;
                    ink.Second = Band(y, 0.35f + Mathf.Pow(1f - x / Long, 1.4f) * 2.1f + 0.10f, 0.05f);
                    break;
                case 4: // Flames
                {
                    float reach = x - (9.9f - 3.4f * Tongue(y, 0.62f, 3) - 1.6f);
                    ink.First = reach > 0f;
                    ink.Second = Mathf.Abs(reach) < 0.09f;
                    ink.Third = x - (10.2f - 2.3f * Tongue(y + 0.05f, 0.62f, 3) - 1.1f) > 0f;
                    break;
                }

                case 5: // Tribal
                    ink.First = Blade(x, y, 1.0f, 6.4f, 0.75f, 1.35f, 0.38f, 0.17f) || Blade(x, y, 2.2f, 7.6f, 1.45f, 1.1f, -0.42f, 0.13f)
                                || Blade(x, y, 3.4f, 8.8f, 1.0f, 1.25f, 0.45f, 0.10f) || Blade(x, y, 0.4f, 3.6f, 1.5f, 1.15f, -0.25f, 0.10f)
                                || Blade(x, y, 4.6f, 7.0f, 0.55f, 0.95f, -0.12f, 0.10f);
                    ink.Second = Blade(x, y, 1.6f, 5.4f, 0.62f, 0.90f, 0.10f, 0.045f) || Blade(x, y, 4.2f, 8.2f, 1.55f, 1.35f, 0.10f, 0.04f);
                    break;
                case 6: // Splinters
                {
                    int n = Mathf.FloorToInt(slant / 0.8f);
                    float f = slant / 0.8f - n;
                    float edge = 0.5f + 1.5f * Hash(n) * (1f - x / Long * 0.6f);
                    ink.First = x < 6.6f && y < edge && f > 0.1f + 0.5f * y / Mathf.Max(0.3f, edge);
                    ink.Second = x < 7.4f && y < edge * 0.55f && f < 0.45f - 0.4f * y;
                    break;
                }

                case 7: // Start number in a disc
                    ink.First = new Vector2(x - 4.8f, y - 1.02f).magnitude < 0.68f;
                    ink.Number = Figure("23", x - 4.8f, y - 1.02f, 0.78f);
                    ink.Third = Band(y, 0.40f, 0.06f) && (x < 3.9f || x > 5.7f);
                    break;
                case 8: // Chequers towards the tail
                {
                    bool square = (Mathf.FloorToInt(x / 0.32f) + Mathf.FloorToInt(y / 0.32f)) % 2 == 0;
                    float gone = Hash(Mathf.FloorToInt(x / 0.32f) * 13 + Mathf.FloorToInt(y / 0.32f) * 71);
                    ink.First = y < 1.62f && x < 3.4f;
                    ink.Second = square && y < 1.62f && gone > (x - 1.6f) / 3.6f;
                    ink.First |= y < 1.62f && x < 5.4f && gone > (x - 1.4f) / 3.8f && !square;
                    break;
                }

                case 9: // Lightning
                {
                    float zig = Mathf.Abs(Mathf.Repeat(x / 1.5f, 2f) - 1f) * 0.62f;
                    float middle = 0.62f + zig + x * 0.03f;
                    ink.Second = Band(y, middle, 0.19f * (1.15f - x / Long * 0.7f));
                    ink.First = Band(y, middle, 0.12f * (1.15f - x / Long * 0.7f));
                    break;
                }

                case 10: // Wave
                    ink.First = y < 0.72f + 0.34f * Mathf.Sin(x * 0.72f + 0.6f);
                    ink.Second = Band(y, 0.86f + 0.34f * Mathf.Sin(x * 0.72f + 0.3f), 0.06f);
                    ink.Third = Band(y, 1.04f + 0.34f * Mathf.Sin(x * 0.72f), 0.035f);
                    break;
                case 11: // Two-tone below the shoulder
                    ink.First = y < 1.02f;
                    ink.Second = Band(y, 1.05f, 0.04f);
                    break;
                case 12: // Rally: three slanted bars over the back wheel
                    ink.First = slant > 0.6f && slant < 1.9f && y < 1.72f;
                    ink.Second = slant > 2.1f && slant < 2.75f && y < 1.72f;
                    ink.Third = slant > 2.95f && slant < 3.3f && y < 1.72f;
                    ink.First |= new Vector2(x - 4.8f, y - 1.05f).magnitude < 0.56f;
                    ink.Number = Figure("7", x - 4.8f, y - 1.05f, 0.68f);
                    break;
                case 13: // Dots that thin out forwards
                {
                    float px = x / 0.27f;
                    float py = y / 0.27f + (Mathf.FloorToInt(px) % 2 == 0 ? 0f : 0.5f);
                    float d = new Vector2(px - Mathf.Floor(px) - 0.5f, py - Mathf.Floor(py) - 0.5f).magnitude;
                    ink.First = d < 0.62f * Mathf.Clamp01(1.05f - x / 6.8f) && y < 1.75f;
                    break;
                }

                case 14: // Camouflage
                    ink.First = Cloud(x * 0.85f, y * 0.95f) > 0.54f;
                    ink.Second = Cloud(x * 0.9f + 40f, y + 9f) > 0.60f;
                    ink.Third = Cloud(x + 90f, y * 1.1f + 23f) > 0.65f;
                    break;
                case 15: // Circuit board
                {
                    int row = Mathf.FloorToInt(y / 0.17f);
                    float start = Hash(row) * 3.6f, end = start + 1.6f + Hash(row + 50) * 4.6f;
                    float middle = (row + 0.5f) * 0.17f;
                    ink.First = y < 1.65f && row % 2 == 0 && x > start && x < end && Band(y, middle, 0.034f);
                    ink.Second = y < 1.65f && row % 2 == 0 && (new Vector2(x - start, y - middle).magnitude < 0.085f || new Vector2(x - end, y - middle).magnitude < 0.085f);
                    break;
                }

                case 16: // Claws
                    for (int i = 0; i < 4; i++)
                    {
                        float shift = i * 0.62f;
                        ink.First |= Blade(slant - shift, y, 2.6f, 5.6f, 0.35f + i * 0.03f, 1.75f, 0.1f, 0.12f - i * 0.012f);
                    }

                    break;
                case 17: // Arrows
                {
                    float at = x + Mathf.Abs(y - 1f) * 0.9f;
                    float f = Mathf.Repeat(at / 0.72f, 1f);
                    float size = Mathf.Clamp01((x - 0.6f) / 6.5f);
                    bool inside = Mathf.Abs(y - 1f) < 0.62f && x > 0.8f && x < 8.6f;
                    ink.First = inside && f < 0.18f + 0.42f * size;
                    break;
                }

                case 18: // Wings
                    for (int i = 0; i < 5; i++)
                    {
                        ink.First |= Blade(x, y, 0.5f + i * 0.45f, 5.6f - i * 0.12f, 1.72f - i * 0.25f, 0.92f - i * 0.05f, -0.10f, 0.085f);
                    }

                    ink.Second = Blade(x, y, 4.4f, 7.6f, 0.92f, 1.02f, 0.05f, 0.14f);
                    break;
                case 19: // Rising sun, out of the front wheel
                {
                    float angle = Mathf.Atan2(y - 0.45f, 7.4f - x);
                    ink.First = Mathf.Repeat(angle / (Mathf.PI / 9f), 1f) < 0.5f && x < 7.4f && y > 0.45f && y < 2f;
                    ink.Second = new Vector2(x - 7.4f, y - 0.45f).magnitude < 0.75f;
                    break;
                }

                case 20: // Honeycomb
                {
                    float hy = y / 0.40f;
                    int row = Mathf.FloorToInt(hy);
                    float hx = x / 0.46f + (row % 2 == 0 ? 0f : 0.5f);
                    int column = Mathf.FloorToInt(hx);
                    bool cell = Hexagon((hy - row - 0.5f) * 0.40f, (hx - column - 0.5f) * 0.46f, 0.185f);
                    float chance = Hash(row * 17 + column * 5);
                    ink.First = cell && y < 1.7f && chance > x / 7.5f - 0.12f;
                    ink.Third = ink.First && Hash(row * 29 + column * 7) > 0.82f;
                    break;
                }

                case 21: // Thrown paint
                {
                    float d = Cloud(x * 1.4f + 7f, y * 1.4f + 3f) + 0.55f * (1f - x / 6.2f) - Mathf.Abs(y - 0.9f) * 0.22f;
                    ink.First = d > 0.68f;
                    float e = Cloud(x * 1.8f + 70f, y * 1.8f + 31f) + 0.45f * (1f - x / 5.2f) - Mathf.Abs(y - 0.7f) * 0.25f;
                    ink.Second = e > 0.76f;
                    break;
                }

                case 22: // Stars
                    ink.First = Band(y, 0.50f, 0.10f);
                    ink.Second = Band(y, 0.72f, 0.05f);
                    for (int i = 0; i < 6; i++)
                    {
                        ink.Third |= Star(x - 1.3f - i * 1.15f, y - 1.18f, 0.36f - i * 0.034f);
                    }

                    break;
                case 23: // Champion: laurels, a one, and gold along the sill
                    ink.First = y < 0.50f || Band(y, 0.62f, 0.03f);
                    ink.Third = new Vector2(x - 4.8f, y - 1.15f).magnitude < 0.60f;
                    ink.Number = Figure("1", x - 4.72f, y - 1.15f, 0.76f);
                    for (int i = 0; i < 6; i++)
                    {
                        float angle = -0.9f + i * 0.36f;
                        for (int sign = -1; sign <= 1; sign += 2)
                        {
                            var leaf = new Vector2(x - 4.8f - sign * Mathf.Cos(angle) * 0.82f, y - 1.15f - Mathf.Sin(angle) * 0.82f);
                            float turn = sign * (angle + 1.2f);
                            var own = new Vector2(leaf.x * Mathf.Cos(turn) + leaf.y * Mathf.Sin(turn), leaf.y * Mathf.Cos(turn) - leaf.x * Mathf.Sin(turn));
                            ink.First |= own.x * own.x / 0.026f + own.y * own.y / 0.005f < 1f;
                        }
                    }

                    break;
            }

            return ink;
        }

        // --- From above --------------------------------------------------------------------------------------

        private static Ink Plan(int index, float x, float w)
        {
            var ink = new Ink();
            float m = Mathf.Abs(w);
            switch (index)
            {
                case 0:
                    ink.First = Band(m, 0.42f, 0.25f);
                    ink.Second = Band(m, 0.76f, 0.03f);
                    break;
                case 1:
                    ink.First = Band(w, 0.25f, 0.50f);
                    ink.Second = Band(w, -0.40f, 0.055f) || Band(w, 0.88f, 0.055f);
                    break;
                case 3:
                    ink.First = x < 1.6f + m * 0.5f;
                    ink.Second = Band(x, 1.75f + m * 0.5f, 0.06f);
                    break;
                case 4:
                {
                    float reach = x - (9.7f - 2.3f * Tongue(w + 2f, 0.5f, 5) - 0.9f);
                    ink.First = reach > 0f;
                    ink.Second = Mathf.Abs(reach) < 0.09f;
                    ink.Third = x - (9.9f - 1.5f * Tongue(w + 2.02f, 0.5f, 5) - 0.6f) > 0f;
                    break;
                }

                case 5:
                    ink.First = Blade(x, m, 6.2f, 9.3f, 0.16f, 0.62f, 0.22f, 0.12f) || Blade(x, m, 6.8f, 9.0f, 0.75f, 0.30f, -0.18f, 0.09f)
                                || Blade(x, m, 2.8f, 6.0f, 0.55f, 0.10f, 0.10f, 0.10f);
                    ink.Second = Blade(x, m, 5.8f, 8.4f, 0.95f, 1.05f, 0.08f, 0.04f);
                    break;
                case 6:
                {
                    float f = Mathf.Repeat((x + m * 1.4f) / 0.8f, 1f);
                    ink.First = x < 2.2f && f > 0.3f + m * 0.2f;
                    ink.First |= Blade(x, m, 6.0f, 9.4f, 0.05f, 0.95f, 0f, 0.14f);
                    ink.Second = Blade(x, m, 6.6f, 9.4f, 0.45f, 1.25f, 0f, 0.08f);
                    break;
                }

                case 7:
                    ink.First = new Vector2(x - 7.5f, w).magnitude < 0.62f;
                    ink.Third = Band(m, 1.15f, 0.05f);
                    break;
                case 8:
                {
                    bool square = (Mathf.FloorToInt(x / 0.32f) + Mathf.FloorToInt((w + 4f) / 0.32f)) % 2 == 0;
                    bool there = m < 0.64f;
                    ink.First = there && !square;
                    ink.Second = there && square;
                    break;
                }

                case 9:
                {
                    float zig = Mathf.Abs(Mathf.Repeat(x / 1.1f, 2f) - 1f) * 0.8f - 0.4f;
                    ink.Second = Band(w, zig, 0.26f);
                    ink.First = Band(w, zig, 0.17f);
                    break;
                }

                case 10:
                    ink.First = m > 1.25f + 0.22f * Mathf.Sin(x * 0.9f);
                    ink.Second = Band(m, 1.12f + 0.22f * Mathf.Sin(x * 0.9f), 0.05f);
                    break;
                case 11:
                    ink.First = x > 6.2f && m < 0.8f + (x - 6.2f) * 0.1f;
                    ink.Second = x > 6.2f && Band(m, 0.84f + (x - 6.2f) * 0.1f, 0.04f);
                    break;
                case 12:
                    ink.First = x + m * 0.5f > 7.0f && x + m * 0.5f < 7.9f;
                    ink.Second = x + m * 0.5f > 8.05f && x + m * 0.5f < 8.5f;
                    ink.Third = x + m * 0.5f > 8.62f && x + m * 0.5f < 8.85f;
                    break;
                case 13:
                {
                    float px = x / 0.27f;
                    float py = (w + 4f) / 0.27f + (Mathf.FloorToInt(px) % 2 == 0 ? 0f : 0.5f);
                    float d = new Vector2(px - Mathf.Floor(px) - 0.5f, py - Mathf.Floor(py) - 0.5f).magnitude;
                    ink.First = d < 0.62f * Mathf.Clamp01(1.05f - x / 6.8f);
                    break;
                }

                case 14:
                    ink.First = Cloud(x * 0.85f, w + 13f) > 0.54f;
                    ink.Second = Cloud(x * 0.9f + 40f, w + 29f) > 0.60f;
                    ink.Third = Cloud(x + 90f, w * 1.1f + 43f) > 0.65f;
                    break;
                case 15:
                {
                    int row = Mathf.FloorToInt((w + 4f) / 0.17f);
                    float start = 5.8f + Hash(row + 9) * 1.6f, end = start + 0.7f + Hash(row + 70) * 2.2f;
                    float middle = (row + 0.5f) * 0.17f - 4f;
                    ink.First = row % 2 == 0 && m < 1.3f && x > start && x < end && Band(w, middle, 0.034f);
                    ink.Second = row % 2 == 0 && m < 1.3f && (new Vector2(x - start, w - middle).magnitude < 0.085f || new Vector2(x - end, w - middle).magnitude < 0.085f);
                    break;
                }

                case 16:
                    for (int i = 0; i < 4; i++)
                    {
                        ink.First |= Blade(x - i * 0.35f, w, 5.8f, 8.6f, -0.9f + i * 0.42f, -0.2f + i * 0.42f, 0.1f, 0.11f);
                    }

                    break;
                case 17:
                {
                    float f = Mathf.Repeat((x + m * 0.9f) / 0.72f, 1f);
                    ink.First = x > 5.9f && m < 0.75f && f < 0.45f;
                    break;
                }

                case 18:
                    for (int i = 0; i < 4; i++)
                    {
                        ink.First |= Blade(x, m, 6.0f + i * 0.35f, 9.2f, 1.25f - i * 0.18f, 0.18f + i * 0.02f, 0.08f, 0.07f);
                    }

                    break;
                case 19:
                {
                    float angle = Mathf.Atan2(w, 9.5f - x);
                    ink.First = x > 5.6f && Mathf.Repeat(angle / (Mathf.PI / 9f) + 0.25f, 1f) < 0.5f;
                    ink.Second = new Vector2(x - 9.5f, w).magnitude < 0.85f;
                    break;
                }

                case 20:
                {
                    float hy = (w + 4f) / 0.40f;
                    int row = Mathf.FloorToInt(hy);
                    float hx = x / 0.46f + (row % 2 == 0 ? 0f : 0.5f);
                    int column = Mathf.FloorToInt(hx);
                    bool cell = Hexagon((hy - row - 0.5f) * 0.40f, (hx - column - 0.5f) * 0.46f, 0.185f);
                    ink.First = cell && (Hash(row * 17 + column * 5) > x / 6f || (x > 6.4f && m < 0.9f));
                    break;
                }

                case 21:
                    ink.First = Cloud(x * 1.4f + 17f, w * 1.4f + 43f) + 0.5f * (1f - x / 5.5f) > 0.78f;
                    ink.Second = Cloud(x * 1.8f + 80f, w * 1.8f + 61f) + 0.4f * (1f - x / 4.6f) > 0.84f;
                    break;
                case 22:
                    ink.Third = Star(x - 7.6f, w, 0.72f);
                    ink.First = Band(m, 1.12f, 0.09f);
                    ink.Second = Band(m, 0.95f, 0.045f);
                    break;
                case 23:
                    ink.First = Band(m, 0.40f, 0.20f);
                    ink.Third = Band(m, 0.66f, 0.03f) || Band(m, 0.14f, 0.03f);
                    break;
            }

            return ink;
        }
    }
}

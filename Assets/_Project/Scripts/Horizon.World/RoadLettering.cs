using System.Collections.Generic;
using Horizon.Core;
using UnityEngine;

namespace Horizon.World
{
    /// <summary>
    /// Capital letters as strokes, for the boards at a fork. A letter is a handful of flat bars in the sign's
    /// own mesh, so a place name costs no texture, no font and no draw call.
    /// </summary>
    public static class RoadLettering
    {
        /// <summary>Half the thickness of a stroke, where a letter is six units high.</summary>
        private const float Half = 0.46f;

        /// <summary>How wide a word comes out, metres, at a given letter height.</summary>
        public static float Width(string word, float height)
        {
            return StrokeFont.Width(word) * height / 6f;
        }

        /// <summary>Writes a word. <paramref name="at"/> is the foot of its first letter.</summary>
        public static void Add(VegetationMeshBuffer buffer, int submesh, string word, Vector3 at, Vector3 right,
            Vector3 up, Vector3 towards, float height, Color? burning = null)
        {
            float unit = height / 6f;
            float x = 0f;
            var bars = new List<(Vector2 From, Vector2 To)>();
            foreach (char letter in word)
            {
                char plain = letter switch { 'Ö' => 'O', 'Ü' => 'U', 'Ä' => 'A', 'Ç' => 'C', _ => letter };
                StrokeFont.Bars(plain, bars);
                foreach ((Vector2 from, Vector2 to) in bars)
                {
                    Bar(from, to);
                }

                if (letter == 'Ö' || letter == 'Ü' || letter == 'Ä')
                {
                    Bar(new Vector2(0.9f, 7.5f), new Vector2(1.1f, 7.5f));
                    Bar(new Vector2(2.9f, 7.5f), new Vector2(3.1f, 7.5f));
                }
                else if (letter == 'Ç')
                {
                    Bar(new Vector2(2f, -0.5f), new Vector2(1.7f, -1.2f));
                }

                x += StrokeFont.Wide(letter) + StrokeFont.Gap;
            }

            void Bar(Vector2 a, Vector2 b)
            {
                Vector2 along = (b - a).normalized * Half;
                Vector2 side = new Vector2(-along.y, along.x);
                a -= along;
                b += along;
                if (burning.HasValue)
                {
                    buffer.AddNeon(submesh, On(a - side), On(b - side), On(b + side), On(a + side), towards, burning.Value);
                    return;
                }

                buffer.AddQuadFacing(submesh, On(a - side), On(b - side), On(b + side), On(a + side), towards);
            }

            Vector3 On(Vector2 p) => at + right * ((x + p.x) * unit) + up * (p.y * unit);
        }
    }
}

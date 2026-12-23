using System.Collections.Generic;
using UnityEngine;

namespace Horizon.Core
{
    /// <summary>
    /// Capital letters and figures as strokes, on a grid of four by six. A sign at a fork and the plate on a car
    /// are both written with it, out of flat bars, so neither costs a font or a texture.
    /// </summary>
    public static class StrokeFont
    {
        /// <summary>Points as two digits, strokes parted by a bar.</summary>
        private static readonly Dictionary<char, string> Strokes = new Dictionary<char, string>
        {
            ['A'] = "00 26 40|12 32", ['B'] = "33 42 41 30 00 06 36 45 44 33 03", ['C'] = "41 30 10 01 05 16 36 45",
            ['D'] = "00 06 26 44 42 20 00", ['E'] = "40 00 06 46|03 33", ['F'] = "00 06 46|03 33",
            ['G'] = "45 36 16 05 01 10 30 41 43 23", ['H'] = "00 06|40 46|03 43", ['I'] = "00 06",
            ['J'] = "36 31 20 10 01", ['K'] = "00 06|46 03 40", ['L'] = "06 00 40", ['M'] = "00 06 23 46 40",
            ['N'] = "00 06 40 46", ['O'] = "10 30 41 45 36 16 05 01 10", ['P'] = "00 06 36 45 44 33 03",
            ['Q'] = "10 30 41 45 36 16 05 01 10|22 40", ['R'] = "00 06 36 45 44 33 03|23 40",
            ['S'] = "45 36 16 05 04 13 33 42 41 30 10 01", ['T'] = "20 26|06 46", ['U'] = "06 01 10 30 41 46",
            ['V'] = "06 20 46", ['W'] = "06 10 24 30 46", ['X'] = "00 46|06 40", ['Y'] = "06 23 46|23 20",
            ['Z'] = "06 46 00 40",
            ['0'] = "10 30 41 45 36 16 05 01 10", ['1'] = "15 26 20", ['2'] = "05 16 36 45 44 00 40",
            ['3'] = "05 16 36 45 44 33 42 41 30 10 01|23 33", ['4'] = "30 36 02 42", ['5'] = "46 06 03 33 42 41 30 10 01",
            ['6'] = "45 36 16 05 01 10 30 41 42 33 03", ['7'] = "06 46 10", ['8'] = "13 04 05 16 36 45 44 33 13 02 01 10 30 41 42 33",
            ['9'] = "01 10 30 41 45 36 16 05 04 13 43", ['-'] = "13 33",
        };

        public const float Gap = 1.7f;

        public static bool Knows(char letter) => letter == ' ' || Strokes.ContainsKey(letter);

        public static float Wide(char letter) =>
            letter == 'I' ? 0f : letter == '1' ? 2f : letter == 'J' ? 3f : letter == ' ' ? 1.5f : 4f;

        /// <summary>How wide a word comes out, in units of which a letter is six high.</summary>
        public static float Width(string word)
        {
            float units = 0f;
            foreach (char letter in word)
            {
                units += Wide(letter) + Gap;
            }

            return units - Gap;
        }

        /// <summary>Every bar of a letter, from where to where.</summary>
        public static void Bars(char letter, List<(Vector2 From, Vector2 To)> into)
        {
            into.Clear();
            if (!Strokes.TryGetValue(letter, out string strokes))
            {
                return;
            }

            foreach (string stroke in strokes.Split('|'))
            {
                string[] points = stroke.Split(' ');
                for (int i = 1; i < points.Length; i++)
                {
                    into.Add((Point(points[i - 1]), Point(points[i])));
                }
            }

            static Vector2 Point(string digits) => new Vector2(digits[0] - '0', digits[1] - '0');
        }
    }
}

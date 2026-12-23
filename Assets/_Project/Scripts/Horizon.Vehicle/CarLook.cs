using System;
using UnityEngine;

namespace Horizon.Vehicle
{
    /// <summary>
    /// How one car is dressed: what is bolted on, how it is painted and what glows. Plain numbers, in the order
    /// of <c>Horizon.Career.LookCatalog</c>, so that a rival or somebody else's car can be handed one as well.
    /// Nought is always what the car came with.
    /// </summary>
    public sealed class CarLook
    {
        public const int BodyKinds = 8;
        public const int Kinds = 14;

        public const int Spoiler = 3;
        public const int Scoop = 5;
        public const int Finish = 8;
        public const int Vinyl = 9;
        public const int Neon = 10;
        public const int Tint = 11;
        public const int Lamps = 12;
        public const int Flame = 13;

        public readonly int[] Of = new int[Kinds];

        /// <summary>The three colours of a vinyl, out of <see cref="Swatches"/>.</summary>
        public readonly int[] VinylColours = { 1, 5, 3 };

        /// <summary>A paint of the owner's own, as 0xRRGGBB, or -1.</summary>
        public int Custom = -1;

        public string Plate = string.Empty;

        /// <summary>Whether it is the car as it left the works, which costs nothing to draw.</summary>
        public bool Plain => Custom < 0 && string.IsNullOrEmpty(Plate) && Array.TrueForAll(Of, i => i == 0);

        /// <summary>Whether anything is bolted on or written on it that has to be in a mesh.</summary>
        public bool HasParts
        {
            get
            {
                for (int i = 0; i < BodyKinds; i++)
                {
                    if (Of[i] > 0)
                    {
                        return true;
                    }
                }

                return !string.IsNullOrEmpty(Plate);
            }
        }

        public CarLook Copy()
        {
            var copy = new CarLook { Custom = Custom, Plate = Plate };
            Array.Copy(Of, copy.Of, Kinds);
            Array.Copy(VinylColours, copy.VinylColours, VinylColours.Length);
            return copy;
        }

        public static Color Unpack(int rgb) =>
            new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        public static int Pack(Color colour)
        {
            Color32 c = colour;
            return (c.r << 16) | (c.g << 8) | c.b;
        }

        /// <summary>What a vinyl can be cut from. Saved by index: append only.</summary>
        public static readonly Color[] Swatches =
        {
            Hex(0xF2F1EC), Hex(0x131417), Hex(0x9AA0A6), Hex(0xC8201C), Hex(0xE8641B), Hex(0xF2B81C), Hex(0x9BC62A),
            Hex(0x1F8A4C), Hex(0x16939A), Hex(0x35B7E6), Hex(0x2257C4), Hex(0x15224F), Hex(0x6A35B0), Hex(0xC02C8E),
            Hex(0xEE7FA8), Hex(0xB98A3C),
        };

        public static readonly Color[] NeonColours =
        {
            Color.black, new Color(1f, 0.10f, 0.62f), new Color(0.05f, 0.85f, 1f), new Color(0.12f, 0.25f, 1f), new Color(0.15f, 1f, 0.25f),
            new Color(1f, 0.08f, 0.05f), new Color(1f, 0.48f, 0.05f), new Color(0.58f, 0.15f, 1f), new Color(0.95f, 0.95f, 1f),
        };

        /// <summary>What the lamps are filled with: works, xenon, ice, amber, violet.</summary>
        public static readonly Color[] LampColours =
        {
            new Color(1f, 0.96f, 0.84f), new Color(0.86f, 0.94f, 1f), new Color(0.52f, 0.76f, 1f), new Color(1f, 0.80f, 0.30f), new Color(0.78f, 0.52f, 1f),
        };

        public static readonly Color[] FlameColours =
        {
            new Color(0.35f, 0.62f, 1f), new Color(1f, 0.45f, 0.12f), new Color(0.35f, 1f, 0.45f), new Color(1f, 0.28f, 0.75f), new Color(0.68f, 0.38f, 1f),
        };

        /// <summary>How dark a window is, as the alpha of its glass.</summary>
        public static readonly float[] Tints = { 0.52f, 0.72f, 0.86f, 0.965f };

        private static Color Hex(int rgb) => Unpack(rgb);
    }
}

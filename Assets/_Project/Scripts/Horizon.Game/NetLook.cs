using Horizon.Core;
using Horizon.Career;
using Horizon.Net;
using Horizon.Vehicle;
using UnityEngine;

namespace Horizon.Game
{
    /// <summary>How a car is dressed, as bytes and back. The wire carries it without knowing what it means.</summary>
    public static class NetLook
    {
        private const int PlateLetters = 8;

        public static void Pack(byte[] into, int rim, CarLook look)
        {
            System.Array.Clear(into, 0, NetProtocol.LookBytes);
            into[0] = (byte)Mathf.Clamp(rim, 0, 255);
            if (look == null)
            {
                // No colour of its own is -1, and nought would be black.
                into[18] = into[19] = into[20] = into[21] = 255;
                return;
            }

            for (int i = 0; i < CarLook.Kinds; i++)
            {
                into[1 + i] = (byte)look.Of[i];
            }

            for (int i = 0; i < 3; i++)
            {
                into[15 + i] = (byte)look.VinylColours[i];
            }

            for (int i = 0; i < 4; i++)
            {
                into[18 + i] = (byte)(look.Custom >> (8 * i));
            }

            for (int i = 0; i < PlateLetters && i < look.Plate.Length; i++)
            {
                into[22 + i] = (byte)look.Plate[i];
            }
        }

        /// <summary>Everything is held to what this build knows: these bytes come from somebody else's device.</summary>
        public static CarLook Unpack(byte[] from, out int rim)
        {
            rim = from[0];
            var look = new CarLook();
            for (int i = 0; i < CarLook.Kinds; i++)
            {
                look.Of[i] = Mathf.Min(from[1 + i], LookCatalog.CountOf((LookKind)i) - 1);
            }

            for (int i = 0; i < 3; i++)
            {
                look.VinylColours[i] = Mathf.Min(from[15 + i], CarLook.Swatches.Length - 1);
            }

            int custom = from[18] | from[19] << 8 | from[20] << 16 | from[21] << 24;
            look.Custom = custom < 0 ? -1 : custom & 0xFFFFFF;
            var plate = new System.Text.StringBuilder(PlateLetters);
            for (int i = 0; i < PlateLetters; i++)
            {
                var letter = (char)from[22 + i];
                if (letter != 0 && StrokeFont.Knows(letter))
                {
                    plate.Append(letter);
                }
            }

            look.Plate = plate.ToString();
            return look;
        }
    }
}

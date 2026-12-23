using System;
using UnityEngine;

namespace Horizon.Vehicle
{
    /// <summary>
    /// Everything a car can be dressed in, for every car: built by the setup tool out of
    /// <c>Tools/Blender/cars/parts.py</c>, and shared by the player's car and its rivals.
    /// </summary>
    [PreferBinarySerialization]
    public sealed class LookParts : ScriptableObject
    {
        /// <summary>How many of each kind there are beside what the car came with, in the order of the kinds.</summary>
        public static readonly int[] Counts = { 3, 3, 3, 4, 3, 1, 1, 4 };

        public const int PerBody = 22;

        public const int PaintSlot = 0;
        public const int TrimSlot = 1;
        public const int ChromeSlot = 2;
        public const int Slots = 3;

        [Serializable]
        public struct Plate
        {
            public Vector3 Centre;
            public Vector3 Normal;
            public float Width;
            public float Height;
        }

        [Serializable]
        public struct Body
        {
            public string Name;

            [Tooltip("All its parts, kind after kind. Empty where this car cannot have one.")]
            public Mesh[] Parts;

            [Tooltip("The body without the wing the works gave it. Empty where it has none.")]
            public Mesh WithoutWing;

            [Tooltip("The same for the lighter body its rivals and other players wear.")]
            public Mesh RemoteWithoutWing;

            public Bounds Frame;

            public Plate Front;
            public Plate Rear;
        }

        public Body[] Bodies = new Body[0];
        public Texture2D[] Vinyls = new Texture2D[0];
        public Material Trim;
        public Material Chrome;
        public Material Glow;

        [Tooltip("What this was built from, so a rebuild that changes no part does not build them again.")]
        public string Stamp;

        public Mesh Find(int body, int kind, int index)
        {
            if (body < 0 || body >= Bodies.Length || index <= 0 || index > Counts[kind])
            {
                return null;
            }

            int at = index - 1;
            for (int i = 0; i < kind; i++)
            {
                at += Counts[i];
            }

            Mesh[] parts = Bodies[body].Parts;
            return parts != null && at < parts.Length ? parts[at] : null;
        }
    }
}

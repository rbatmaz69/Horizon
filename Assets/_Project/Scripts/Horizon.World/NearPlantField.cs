using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Horizon.World
{
    /// <summary>What a detailed plant is a detailed version <i>of</i>. The order is the prototype table's.</summary>
    public enum PlantKind : byte
    {
        Spruce,
        Fir,
        Broadleaf,
        Spire,
        Blossom,
        Fruit,
        Shrub,
        Tuft,
        Flower,
        Boulder,
    }

    /// <summary>
    /// One plant, as the near field draws it: 24 bytes against the kilobytes its baked triangles cost.
    ///
    /// <para>The size is measured off the plant the far mesh carries rather than drawn again from its
    /// seed. Two copies of a random sequence agree until one of them is retuned, and what shows then is
    /// a tree that changes height as you drive up to it.</para>
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct NearPlantRecord
    {
        public const int KindCount = 10;

        /// <summary>How many different meshes each kind has.</summary>
        public const int Variants = 3;

        public Vector3 Position;
        public sbyte RotationX;
        public sbyte RotationY;
        public sbyte RotationZ;
        public sbyte RotationW;

        /// <summary>Centimetres.</summary>
        public ushort Height;

        /// <summary>Centimetres.</summary>
        public ushort Radius;

        public byte Kind;
        public byte Variant;

        /// <summary>Index into <see cref="PlantMeshes.FoliageTints"/>.</summary>
        public byte Tint;

        /// <summary>A small lightness of its own, 128 being none.</summary>
        public byte Shade;

        public Quaternion Rotation => new Quaternion(
            RotationX / 127f, RotationY / 127f, RotationZ / 127f, RotationW / 127f).normalized;

        public static NearPlantRecord Create(
            Vector3 position, Quaternion rotation, float height, float radius,
            PlantKind kind, int tint, uint seed)
        {
            return new NearPlantRecord
            {
                Position = position,
                RotationX = (sbyte)Mathf.RoundToInt(rotation.x * 127f),
                RotationY = (sbyte)Mathf.RoundToInt(rotation.y * 127f),
                RotationZ = (sbyte)Mathf.RoundToInt(rotation.z * 127f),
                RotationW = (sbyte)Mathf.RoundToInt(rotation.w * 127f),
                Height = (ushort)Mathf.Clamp(Mathf.RoundToInt(height * 100f), 1, ushort.MaxValue),
                Radius = (ushort)Mathf.Clamp(Mathf.RoundToInt(radius * 100f), 1, ushort.MaxValue),
                Kind = (byte)kind,
                Variant = (byte)((seed >> 5) % Variants),
                Tint = (byte)tint,
                Shade = (byte)((seed >> 11) & 0xFF),
            };
        }
    }

    /// <summary>
    /// Every plant in the world, by terrain tile.
    ///
    /// <para>The records are one byte array because a serialized struct array is a YAML mapping per plant,
    /// and there are several hundred thousand of them. They are read back in place, so nothing is decoded
    /// and nothing is allocated.</para>
    /// </summary>
    public sealed class NearPlantField : ScriptableObject
    {
        [Serializable]
        public struct Tile
        {
            public float MinX;
            public float MinZ;
            public float MaxX;
            public float MaxZ;
            public int Start;
            public int Count;
        }

        [SerializeField] private Tile[] tiles = new Tile[0];
        [SerializeField] private byte[] records = new byte[0];

        public Tile[] Tiles => tiles;

        public int Count => records.Length / Marshal.SizeOf<NearPlantRecord>();

        public int ByteCount => records.Length;

        public ReadOnlySpan<NearPlantRecord> Records =>
            MemoryMarshal.Cast<byte, NearPlantRecord>(new ReadOnlySpan<byte>(records));

        public void Set(List<Tile> tileList, List<NearPlantRecord> plants)
        {
            tiles = tileList.ToArray();
            records = MemoryMarshal.AsBytes(new ReadOnlySpan<NearPlantRecord>(plants.ToArray())).ToArray();
        }
    }
}

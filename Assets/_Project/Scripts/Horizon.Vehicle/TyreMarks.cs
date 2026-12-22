using System.Runtime.InteropServices;
using Horizon.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Horizon.Vehicle
{
    /// <summary>
    /// What the tyres leave behind: rubber where one slides on tarmac, ruts where one rolls on open ground.
    ///
    /// <para>One mesh, one material, one draw call for all four wheels. The mesh is a ring of quads in world
    /// space, written once each and never touched again: a mark carries the moment it was made and the
    /// shader fades it, so standing marks cost no upload. Drawn with <c>Graphics.RenderMesh</c>, because it
    /// belongs to the road and a child of the car would have to be moved back every frame.</para>
    /// </summary>
    public sealed class TyreMarks : MonoBehaviour
    {
        [SerializeField] private VehicleController vehicle;
        [SerializeField] private Material material;

        [Tooltip("Slip in m/s at which rubber starts to come off, and at which the mark is at its darkest. "
               + "The first is TyreSmoke's own, so a mark and its smoke arrive together.")]
        [SerializeField] private Vector2 slipRange = new Vector2(1.8f, 7f);

        [Tooltip("Half the width of a mark, as a share of the wheel's radius.")]
        [SerializeField] private float halfWidth = 0.30f;

        private const int Capacity = 720;
        private const int VerticesPerQuad = 4;

        /// <summary>Metres between two cuts. A rut or a slide bends no tighter than this can follow.</summary>
        private const float Spacing = 0.4f;

        /// <summary>Further than this between two cuts, the car was placed and did not drive.</summary>
        private const float LongestQuad = 4f;

        /// <summary>Seconds a mark lasts. The shader reads the same number off the material.</summary>
        private const float Life = 45f;

        /// <summary>Over the camber of the ribbon and under the paint of a start box.</summary>
        private const float Lift = 0.014f;

        private static readonly int NowId = Shader.PropertyToID("_HorizonMarkTime");
        private static readonly int LifeId = Shader.PropertyToID("_HorizonMarkLife");

        private static readonly Color32 Rubber = new Color32(38, 36, 38, 255);
        private static readonly Color32 Rut = new Color32(128, 112, 92, 255);
        private static readonly Color32 Gravel = new Color32(150, 138, 122, 255);

        [StructLayout(LayoutKind.Sequential)]
        private struct Vertex
        {
            public Vector3 Position;
            public Color32 Colour;
            public Vector2 AcrossAndBirth;
        }

        private struct Track
        {
            public bool Laying;
            public Vector3 Centre;
            public Vector3 Left;
            public Vector3 Right;
            public float Strength;
        }

        private readonly Vertex[] quad = new Vertex[VerticesPerQuad];
        private readonly Track[] tracks = new Track[4];

        private Mesh mesh;
        private RenderParams parameters;
        private int next;
        private int laid;
        private float lastLaid = -Life;

        /// <summary>Quads laid since the scene began, for the overlay and the play test.</summary>
        public int Laid => laid;

        private void Awake()
        {
            if (vehicle == null)
            {
                vehicle = GetComponentInParent<VehicleController>();
            }

            mesh = new Mesh { name = "TyreMarks" };
            mesh.MarkDynamic();
            mesh.SetVertexBufferParams(
                Capacity * VerticesPerQuad,
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2));

            mesh.SetVertexBufferData(new Vertex[Capacity * VerticesPerQuad], 0, 0, Capacity * VerticesPerQuad);

            var indices = new ushort[Capacity * 6];
            for (int i = 0; i < Capacity; i++)
            {
                int v = i * VerticesPerQuad;
                int t = i * 6;
                indices[t] = (ushort)v;
                indices[t + 1] = (ushort)(v + 2);
                indices[t + 2] = (ushort)(v + 1);
                indices[t + 3] = (ushort)(v + 1);
                indices[t + 4] = (ushort)(v + 2);
                indices[t + 5] = (ushort)(v + 3);
            }

            mesh.SetIndexBufferParams(indices.Length, IndexFormat.UInt16);
            mesh.SetIndexBufferData(indices, 0, 0, indices.Length);
            mesh.SetSubMesh(0, new SubMeshDescriptor(0, indices.Length), MeshUpdateFlags.DontRecalculateBounds);

            parameters = new RenderParams(material)
            {
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false,
            };
        }

        private void OnDestroy()
        {
            if (mesh != null)
            {
                Destroy(mesh);
            }
        }

        private void LateUpdate()
        {
            if (vehicle == null || vehicle.Config == null || material == null)
            {
                return;
            }

            float now = Time.timeSinceLevelLoad;

            for (int i = 0; i < tracks.Length; i++)
            {
                Follow(ref tracks[i], i, now);
            }

            if (laid == 0 || now - lastLaid > Life)
            {
                return;
            }

            Shader.SetGlobalFloat(NowId, now);
            Shader.SetGlobalFloat(LifeId, Life);

            parameters.worldBounds = new Bounds(vehicle.transform.position, new Vector3(900f, 400f, 900f));
            Graphics.RenderMesh(parameters, mesh, 0, Matrix4x4.identity);
        }

        private void Follow(ref Track track, int wheel, float now)
        {
            if (!vehicle.TryGetWheelContact(wheel, out VehicleController.WheelContact contact))
            {
                track.Laying = false;
                return;
            }

            float strength = StrengthOf(contact, out Color32 colour);
            if (strength <= 0.02f && (!track.Laying || track.Strength <= 0.02f))
            {
                track.Laying = false;
                return;
            }

            Vector3 centre = contact.Point + contact.Normal * Lift;
            if (!track.Laying)
            {
                // The first cut has no direction yet. It takes the car's, and fades in from nothing.
                Cut(centre, vehicle.transform.forward, contact.Normal, out track.Left, out track.Right);
                track.Centre = centre;
                track.Strength = 0f;
                track.Laying = true;
                return;
            }

            Vector3 along = centre - track.Centre;
            float distance = along.magnitude;
            if (distance < Spacing)
            {
                return;
            }

            if (distance > LongestQuad)
            {
                track.Laying = false;
                return;
            }

            Cut(centre, along / distance, contact.Normal, out Vector3 left, out Vector3 right);
            Lay(track, left, right, strength, colour, now);

            track.Centre = centre;
            track.Left = left;
            track.Right = right;
            track.Strength = strength;
        }

        private float StrengthOf(in VehicleController.WheelContact contact, out Color32 colour)
        {
            float slide = Mathf.InverseLerp(slipRange.x, slipRange.y, contact.SlipSpeed);

            switch (contact.Surface)
            {
                case SurfaceKind.Ground:
                    colour = Rut;
                    return 0.38f + 0.4f * slide;

                case SurfaceKind.Shoulder:
                    colour = Gravel;
                    return 0.30f + 0.4f * slide;

                default:
                    // Water keeps the rubber on the tyre.
                    colour = Rubber;
                    return slide * 0.8f * (1f - 0.8f * vehicle.RoadWetness);
            }
        }

        private void Cut(Vector3 centre, Vector3 along, Vector3 normal, out Vector3 left, out Vector3 right)
        {
            Vector3 across = Vector3.Cross(normal, along).normalized
                             * (halfWidth * vehicle.Config.WheelRadius);
            left = centre - across;
            right = centre + across;
        }

        private void Lay(
            in Track from, Vector3 left, Vector3 right, float strength, Color32 colour, float now)
        {
            Color32 start = colour;
            start.a = (byte)(from.Strength * 255f);
            colour.a = (byte)(strength * 255f);

            quad[0] = new Vertex { Position = from.Left, Colour = start, AcrossAndBirth = new Vector2(-1f, now) };
            quad[1] = new Vertex { Position = from.Right, Colour = start, AcrossAndBirth = new Vector2(1f, now) };
            quad[2] = new Vertex { Position = left, Colour = colour, AcrossAndBirth = new Vector2(-1f, now) };
            quad[3] = new Vertex { Position = right, Colour = colour, AcrossAndBirth = new Vector2(1f, now) };

            mesh.SetVertexBufferData(
                quad, 0, next * VerticesPerQuad, VerticesPerQuad, 0,
                MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices);

            next = (next + 1) % Capacity;
            laid++;
            lastLaid = now;
        }
    }
}

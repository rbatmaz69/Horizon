using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Horizon.World
{
    /// <summary>
    /// Draws the detailed plants around the camera, instanced, while the baked ones there stand aside.
    ///
    /// <para><b>One circle decides both halves.</b> Every baked plant knows how far each of its vertices is
    /// from its own trunk, so the shared shader can ask whether that trunk is inside
    /// <c>_HorizonNearCentre</c> and fold the plant away. This asks the same question of the same trunk
    /// before drawing the detailed one. The swap is therefore per plant and exact: no tile ever pops, and
    /// no tree is drawn twice or not at all.</para>
    ///
    /// <para>Nothing here allocates once it is running. The batches are fixed arrays and the records are
    /// read in place.</para>
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public sealed class NearFieldRenderer : MonoBehaviour
    {
        private const int BatchSize = 511;

        /// <summary>How much wider a clump stands than the four baked blades it is recorded from.</summary>
        private const float GrassSpread = 2.1f;

        private static readonly int NearCentreId = Shader.PropertyToID("_HorizonNearCentre");
        private static readonly int TintId = Shader.PropertyToID("_PlantTint");
        private static readonly int BaseId = Shader.PropertyToID("_PlantBase");

        [SerializeField] private NearPlantField field;

        [Tooltip("PlantKind x NearPlantRecord.Variants, in that order.")]
        [SerializeField] private Mesh[] prototypes = new Mesh[0];

        [SerializeField] private Material solid;

        [Tooltip("The same shader with both faces drawn, for blades and petals.")]
        [SerializeField] private Material blades;

        [Tooltip("Metres. Plants closer than this are detailed.")]
        [SerializeField] private float radius = 90f;

        [Tooltip("Metres. Grass and flowers are drawn only this far out; there is no baked version.")]
        [SerializeField] private float grassRadius = 60f;

        [SerializeField] private bool shadows = true;

        private Batch[] batches;
        private Vector4[] tints;
        private Vector4[] bases;
        private readonly Plane[] frustum = new Plane[6];
        private Transform viewer;
        private Camera viewerCamera;

        /// <summary>How many plants the last frame drew, for the debug overlay and the benches.</summary>
        public int LastDrawn { get; private set; }

        public float Radius => radius;

        private sealed class Batch
        {
            public readonly Matrix4x4[] Matrices = new Matrix4x4[BatchSize];
            public readonly Vector4[] Tints = new Vector4[BatchSize];
            public readonly MaterialPropertyBlock Block = new MaterialPropertyBlock();
            public int Count;
        }

        public void SetRange(float plants, float grass, bool castShadows)
        {
            radius = Mathf.Max(0f, plants);
            grassRadius = Mathf.Max(0f, grass);
            shadows = castShadows;
        }

        private void OnEnable()
        {
            Prepare();
        }

        private void OnDisable()
        {
            // The baked plants come back at once. Left standing, the circle would be a hole in the wood.
            Shader.SetGlobalVector(NearCentreId, Vector4.zero);
        }

        private void LateUpdate()
        {
            if (viewer == null)
            {
                viewerCamera = Camera.main;
                if (viewerCamera == null)
                {
                    return;
                }

                viewer = viewerCamera.transform;
            }

            Vector3 eye = viewer.position;
            GeometryUtility.CalculateFrustumPlanes(viewerCamera, frustum);
            Shader.SetGlobalVector(NearCentreId, new Vector4(eye.x, eye.y, eye.z, radius));
            Collect(eye, null);
        }

        private bool Prepare()
        {
            if (field == null || solid == null || blades == null
                || prototypes.Length != NearPlantRecord.KindCount * NearPlantRecord.Variants)
            {
                return false;
            }

            if (batches != null)
            {
                return true;
            }

            batches = new Batch[prototypes.Length];
            for (int i = 0; i < batches.Length; i++)
            {
                batches[i] = new Batch();
            }

            Color?[] palette = PlantMeshes.FoliageTints();
            tints = new Vector4[palette.Length];
            for (int i = 0; i < palette.Length; i++)
            {
                tints[i] = palette[i] ?? Color.white;
            }

            bases = new Vector4[NearPlantRecord.KindCount];
            for (int kind = 0; kind < bases.Length; kind++)
            {
                bases[kind] = tints[BaseSubmesh((PlantKind)kind)];
            }

            return true;
        }

        /// <summary>The colour of whatever part of a plant is not its leaves.</summary>
        private static int BaseSubmesh(PlantKind kind)
        {
            switch (kind)
            {
                case PlantKind.Shrub:
                case PlantKind.Boulder:
                    return PlantMeshes.UndergrowthDeepSubmesh;
                case PlantKind.Tuft:
                case PlantKind.Flower:
                    return PlantMeshes.MeadowSubmesh;
                default:
                    return PlantMeshes.BarkSubmesh;
            }
        }

        private static bool IsGrass(int kind)
        {
            return kind == (int)PlantKind.Tuft || kind == (int)PlantKind.Flower;
        }

        private void Collect(Vector3 eye, Transform still)
        {
            LastDrawn = 0;

            if (!Prepare())
            {
                return;
            }

            ReadOnlySpan<NearPlantRecord> records = field.Records;
            NearPlantField.Tile[] tiles = field.Tiles;
            float reach = Mathf.Max(radius, grassRadius);
            float reachSquared = reach * reach;
            float plantSquared = radius * radius;
            float grassSquared = grassRadius * grassRadius;

            for (int t = 0; t < tiles.Length; t++)
            {
                NearPlantField.Tile tile = tiles[t];
                float dx = eye.x - Mathf.Clamp(eye.x, tile.MinX, tile.MaxX);
                float dz = eye.z - Mathf.Clamp(eye.z, tile.MinZ, tile.MaxZ);
                if (dx * dx + dz * dz > reachSquared)
                {
                    continue;
                }

                for (int i = tile.Start; i < tile.Start + tile.Count; i++)
                {
                    ref readonly NearPlantRecord plant = ref records[i];
                    float x = plant.Position.x - eye.x;
                    float z = plant.Position.z - eye.z;
                    float squared = x * x + z * z;
                    bool grass = IsGrass(plant.Kind);

                    if (squared >= (grass ? grassSquared : plantSquared))
                    {
                        continue;
                    }

                    float height = plant.Height * 0.01f;
                    float width = plant.Radius * 0.01f;

                    // A tree behind the camera still throws its shadow into the picture, so what is
                    // tested is generous for anything that casts one and tight for grass.
                    if (still == null && !InView(plant.Position, height, grass ? 1f : width + height))
                    {
                        continue;
                    }

                    // Grass shrinks into the ground over its last stretch, because nothing takes over.
                    if (grass)
                    {
                        float left = 1f - squared / grassSquared;
                        height *= Mathf.Clamp01(left * 3f);
                        width *= GrassSpread;
                    }

                    int slot = plant.Kind * NearPlantRecord.Variants + plant.Variant;
                    Batch batch = batches[slot];
                    float shade = 0.88f + plant.Shade * (0.24f / 255f);
                    Vector4 tint = tints[plant.Tint] * shade;
                    var matrix = Matrix4x4.TRS(
                        plant.Position, plant.Rotation, new Vector3(width, height, width));

                    LastDrawn++;

                    if (still != null)
                    {
                        Stand(still, slot, plant.Kind, plant, new Vector3(width, height, width), tint);
                        continue;
                    }

                    batch.Matrices[batch.Count] = matrix;
                    batch.Tints[batch.Count] = tint;
                    batch.Count++;

                    if (batch.Count == BatchSize)
                    {
                        Flush(slot);
                    }
                }
            }

            if (still != null)
            {
                return;
            }

            for (int slot = 0; slot < batches.Length; slot++)
            {
                Flush(slot);
            }
        }

        private bool InView(Vector3 foot, float height, float margin)
        {
            foot.y += height * 0.5f;

            // The far plane is skipped: everything here is inside a hundred metres.
            for (int i = 0; i < 5; i++)
            {
                if (frustum[i].GetDistanceToPoint(foot) < -margin)
                {
                    return false;
                }
            }

            return true;
        }

        private void Flush(int slot)
        {
            Batch batch = batches[slot];
            if (batch.Count == 0)
            {
                return;
            }

            int kind = slot / NearPlantRecord.Variants;
            bool grass = IsGrass(kind);

            batch.Block.SetVectorArray(TintId, batch.Tints);
            batch.Block.SetVector(BaseId, bases[kind]);

            var parameters = new RenderParams(grass ? blades : solid)
            {
                matProps = batch.Block,
                shadowCastingMode = shadows && !grass ? ShadowCastingMode.On : ShadowCastingMode.Off,
                receiveShadows = true,
                lightProbeUsage = LightProbeUsage.Off,
            };

            Graphics.RenderMeshInstanced(parameters, prototypes[slot], 0, batch.Matrices, batch.Count);
            batch.Count = 0;
        }

        private void Stand(
            Transform root, int slot, int kind, in NearPlantRecord plant, Vector3 scale, Vector4 tint)
        {
            var one = new GameObject("NearPlant") { hideFlags = HideFlags.HideAndDontSave };
            one.transform.SetParent(root, false);
            one.transform.SetPositionAndRotation(plant.Position, plant.Rotation);
            one.transform.localScale = scale;
            one.AddComponent<MeshFilter>().sharedMesh = prototypes[slot];

            MeshRenderer renderer = one.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = IsGrass(kind) ? blades : solid;
            renderer.shadowCastingMode = shadows && !IsGrass(kind)
                ? ShadowCastingMode.On
                : ShadowCastingMode.Off;

            var block = new MaterialPropertyBlock();
            block.SetVector(TintId, tint);
            block.SetVector(BaseId, bases[kind]);
            renderer.SetPropertyBlock(block);
        }

        /// <summary>
        /// The same plants as ordinary objects, for one picture taken outside Play mode, and the circle
        /// set to match. Destroy what comes back and call <see cref="EndStill"/>.
        ///
        /// <para>An instanced draw queued at edit time stays queued for every other camera rendered in the
        /// same editor frame, and the preview tools take a dozen pictures in one. Which plants stand, how
        /// big and in what colour is still decided by the code the game runs.</para>
        /// </summary>
        public static GameObject BuildStill(Vector3 eye)
        {
            var renderer = FindFirstObjectByType<NearFieldRenderer>(FindObjectsInactive.Include);
            if (renderer == null || !renderer.Prepare())
            {
                return null;
            }

            var root = new GameObject("NearFieldStill") { hideFlags = HideFlags.HideAndDontSave };
            renderer.Collect(eye, root.transform);
            Shader.SetGlobalVector(NearCentreId, new Vector4(eye.x, eye.y, eye.z, renderer.radius));
            return root;
        }

        public static void EndStill()
        {
            Shader.SetGlobalVector(NearCentreId, Vector4.zero);
        }
    }
}

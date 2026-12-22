using System.IO;
using Horizon.World;
using UnityEditor;
using UnityEngine;

namespace Horizon.EditorTools
{
    /// <summary>
    /// Photographs every near-field plant on bare ground: the trees in a row, and what stands under them
    /// close up. Needs no world, so a change to <see cref="NearPlantMeshes"/> can be looked at in a
    /// second rather than after a rebuild.
    /// </summary>
    public static class PlantPreviewRenderer
    {
        private static readonly int[] Tint =
        {
            PlantMeshes.ConiferDarkSubmesh, PlantMeshes.ConiferSubmesh, PlantMeshes.BroadleafSubmesh,
            PlantMeshes.PoplarSubmesh, PlantMeshes.BlossomSubmesh, PlantMeshes.OrchardSubmesh,
            PlantMeshes.UndergrowthSubmesh, PlantMeshes.MeadowSubmesh, PlantMeshes.FlowerSubmesh,
            PlantMeshes.RockSubmesh,
        };

        private static readonly Vector2[] Size =
        {
            new Vector2(1.8f, 13f), new Vector2(2f, 9f), new Vector2(2.8f, 7.5f), new Vector2(1.7f, 19f),
            new Vector2(3f, 6f), new Vector2(1.7f, 3.8f), new Vector2(0.8f, 1.5f), new Vector2(0.7f, 0.6f),
            new Vector2(0.6f, 0.5f), new Vector2(1.8f, 1.8f),
        };

        [MenuItem("Tools/Horizon/Render Plant Preview", priority = 41)]
        public static void Render()
        {
            Shader shader = Shader.Find("Horizon/Plant");
            var solid = new Material(shader);
            var blades = new Material(shader);
            blades.SetFloat("_Cull", 0f);
            var soil = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            soil.SetColor("_BaseColor", new Color(0.56f, 0.60f, 0.40f));

            var root = new GameObject("PlantPreview") { hideFlags = HideFlags.DontSave };
            root.transform.position = new Vector3(0f, 5000f, 0f);

            try
            {
                GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
                ground.transform.SetParent(root.transform, false);
                ground.transform.localScale = Vector3.one * 20f;
                ground.GetComponent<MeshRenderer>().sharedMaterial = soil;

                Color?[] palette = PlantMeshes.FoliageTints();

                void Put(int kind, int variant, float x, float z)
                {
                    var one = new GameObject(((PlantKind)kind).ToString());
                    one.transform.SetParent(root.transform, false);
                    one.transform.localPosition = new Vector3(x, 0f, z);
                    one.transform.localRotation = Quaternion.Euler(0f, x * 97f, 0f);
                    one.transform.localScale = new Vector3(Size[kind].x, Size[kind].y, Size[kind].x);
                    one.AddComponent<MeshFilter>().sharedMesh = NearPlantMeshes.Build((PlantKind)kind, variant);

                    bool grass = kind == (int)PlantKind.Tuft || kind == (int)PlantKind.Flower;
                    int under = grass ? PlantMeshes.MeadowSubmesh
                        : kind == (int)PlantKind.Shrub || kind == (int)PlantKind.Boulder
                            ? PlantMeshes.UndergrowthDeepSubmesh
                            : PlantMeshes.BarkSubmesh;

                    MeshRenderer renderer = one.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = grass ? blades : solid;
                    var block = new MaterialPropertyBlock();
                    block.SetVector("_PlantTint", palette[Tint[kind]].Value);
                    block.SetVector("_PlantBase", palette[under].Value);
                    renderer.SetPropertyBlock(block);
                }

                for (int kind = 0; kind < 6; kind++)
                {
                    for (int variant = 0; variant < NearPlantRecord.Variants; variant++)
                    {
                        Put(kind, variant, -36f + kind * 13f + variant * 4.6f, variant * 2f);
                    }
                }

                for (int variant = 0; variant < NearPlantRecord.Variants; variant++)
                {
                    Put((int)PlantKind.Shrub, variant, -7f + variant * 2f, -28f);
                    Put((int)PlantKind.Boulder, variant, 1.5f + variant * 4.2f, -27f);
                }

                for (int i = 0; i < 160; i++)
                {
                    Put((int)(i % 7 == 0 ? PlantKind.Flower : PlantKind.Tuft), i % 3,
                        -8f + (i % 32) * 0.52f, -30f - (i / 32) * 0.55f);
                }

                Camera camera = new GameObject("Camera").AddComponent<Camera>();
                camera.transform.SetParent(root.transform, false);
                camera.enabled = false;
                camera.farClipPlane = 300f;
                camera.clearFlags = CameraClearFlags.Skybox;
                camera.fieldOfView = 40f;

                string directory = Directory.GetParent(Application.dataPath).FullName;
                camera.transform.localPosition = new Vector3(0f, 8f, -58f);
                camera.transform.LookAt(root.transform.position + new Vector3(0f, 8f, 0f));
                PreviewCapture.Shoot(camera, 1920, 900, Path.Combine(directory, "PlantPreview_1_Trees.png"),
                    fog: false);

                camera.transform.localPosition = new Vector3(0f, 2.2f, -38f);
                camera.transform.LookAt(root.transform.position + new Vector3(0f, 0.6f, -28f));
                PreviewCapture.Shoot(camera, 1920, 900, Path.Combine(directory, "PlantPreview_2_Verge.png"),
                    fog: false);
            }
            finally
            {
                foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>())
                {
                    if (!AssetDatabase.Contains(filter.sharedMesh) && filter.sharedMesh.name.StartsWith("Near"))
                    {
                        Object.DestroyImmediate(filter.sharedMesh);
                    }
                }

                Object.DestroyImmediate(root);
                Object.DestroyImmediate(solid);
                Object.DestroyImmediate(blades);
                Object.DestroyImmediate(soil);
            }
        }
    }
}

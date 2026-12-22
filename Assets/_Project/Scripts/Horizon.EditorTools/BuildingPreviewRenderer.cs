using System.Collections.Generic;
using System.IO;
using Horizon.World;
using UnityEditor;
using UnityEngine;

namespace Horizon.EditorTools
{
    /// <summary>
    /// Photographs a street of every <see cref="BuildingStyle"/> on bare ground, by day and with its
    /// windows lit. Needs no world, so a house can be looked at a second after it was changed.
    /// </summary>
    public static class BuildingPreviewRenderer
    {
        [MenuItem("Tools/Horizon/Render Building Preview", priority = 42)]
        public static void Render()
        {
            const string folder = "Assets/_Project/Art/Materials/";
            Material tint = AssetDatabase.LoadAssetAtPath<Material>(folder + "M_BuildingTint.mat");
            Material litGlass = AssetDatabase.LoadAssetAtPath<Material>(folder + "M_WindowNight.mat");
            Material darkGlass = AssetDatabase.LoadAssetAtPath<Material>(folder + "M_WindowDay.mat");

            if (tint == null)
            {
                Debug.LogError("[Horizon] M_BuildingTint is missing, so no house was photographed. Run "
                               + "Rebuild Prototype Scene first.");
                return;
            }

            string directory = Directory.GetParent(Application.dataPath).FullName;
            var soil = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            soil.SetColor("_BaseColor", new Color(0.52f, 0.58f, 0.36f));

            foreach (BuildingStyle style in System.Enum.GetValues(typeof(BuildingStyle)))
            {
                var root = new GameObject("BuildingPreview") { hideFlags = HideFlags.DontSave };
                root.transform.position = new Vector3(0f, 5000f, 0f);
                Mesh mesh = null;

                try
                {
                    GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
                    ground.transform.SetParent(root.transform, false);
                    ground.transform.localScale = Vector3.one * 20f;
                    ground.GetComponent<MeshRenderer>().sharedMaterial = soil;

                    var buffer = new VegetationMeshBuffer(BuildingMeshes.SubmeshCount);
                    const int houses = 5;
                    for (int i = 0; i < houses; i++)
                    {
                        // Turned to face the camera, a little either way, as a street does.
                        var place = new PlantPlacement(new Vector3((i - 2) * 14f, 0f, 0f), Vector3.up,
                            Mathf.PI + (i - 2) * -0.22f, 1f, (uint)(48271 * (i + 3)));

                        if (style == BuildingStyle.Chalet)
                        {
                            ChaletMeshes.AddChalet(buffer, place, 0.5f);
                        }
                        else
                        {
                            BuildingMeshes.AddHouse(buffer, place, 0.5f);
                        }
                    }

                    int triangles = buffer.TriangleCount / houses;
                    int flips = buffer.FlipCount;
                    buffer.MergeTinted(BuildingMeshes.OpaqueTints());
                    var used = new List<int>();
                    mesh = buffer.ToMesh("BuildingPreview", used);

                    var street = new GameObject("Street");
                    street.transform.SetParent(root.transform, false);
                    street.AddComponent<MeshFilter>().sharedMesh = mesh;
                    MeshRenderer renderer = street.AddComponent<MeshRenderer>();

                    Material[] Materials(Material glass)
                    {
                        var list = new Material[used.Count];
                        for (int i = 0; i < list.Length; i++)
                        {
                            list[i] = used[i] == BuildingMeshes.WindowLitSubmesh && glass != null ? glass : tint;
                        }

                        return list;
                    }

                    Camera camera = new GameObject("Camera").AddComponent<Camera>();
                    camera.transform.SetParent(root.transform, false);
                    camera.enabled = false;
                    camera.farClipPlane = 300f;
                    camera.clearFlags = CameraClearFlags.Skybox;
                    camera.fieldOfView = 40f;

                    renderer.sharedMaterials = Materials(darkGlass);
                    camera.transform.localPosition = new Vector3(0f, 3.2f, -40f);
                    camera.transform.LookAt(root.transform.position + new Vector3(0f, 3.6f, 0f));
                    PreviewCapture.Shoot(camera, 1920, 900,
                        Path.Combine(directory, $"BuildingPreview_{style}_1_Street.png"), fog: false);

                    renderer.sharedMaterials = Materials(litGlass);
                    camera.transform.localPosition = new Vector3(-8f, 1.8f, -15f);
                    camera.transform.LookAt(root.transform.position + new Vector3(0f, 3.4f, 0f));
                    PreviewCapture.Shoot(camera, 1920, 1080,
                        Path.Combine(directory, $"BuildingPreview_{style}_2_Close.png"), fog: false);

                    Debug.Log($"[Horizon] Building style {style}: {triangles} triangles a house, "
                              + $"{flips} faces wound backwards.");
                }
                finally
                {
                    Object.DestroyImmediate(root);
                    Object.DestroyImmediate(mesh);
                }
            }

            Object.DestroyImmediate(soil);
        }
    }
}

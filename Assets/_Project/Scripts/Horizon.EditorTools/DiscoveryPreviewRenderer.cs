using System.Collections.Generic;
using System.IO;
using Horizon.Atmosphere;
using Horizon.World;
using UnityEditor;
using UnityEngine;

namespace Horizon.EditorTools
{
    /// <summary>
    /// Every find, eight to a picture, in the frame a driver has it in and without a world round it.
    ///
    /// <para>They are drawn from the same list the world is built from, so one added there is in here.</para>
    /// </summary>
    public static class DiscoveryPreviewRenderer
    {
        [MenuItem("Tools/Horizon/Render Discovery Preview", priority = 43)]
        public static void Render()
        {
            Material tint = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/M_BuildingTint.mat");
            string directory = Directory.GetParent(Application.dataPath).FullName;
            var glass = new Material(Shader.Find("Horizon/Glass"));
            var soil = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            soil.SetColor("_BaseColor", new Color(0.36f, 0.42f, 0.27f));
            TimeOfDayController clock = Object.FindFirstObjectByType<TimeOfDayController>();
            float hour = clock != null ? clock.TimeOfDayHours : 0f;

            var root = new GameObject("DiscoveryPreview") { hideFlags = HideFlags.DontSave };
            root.transform.position = new Vector3(0f, 5000f, 0f);
            var meshes = new List<Mesh>();
            try
            {
                if (clock != null)
                {
                    clock.TimeOfDayHours = 10f;
                    clock.Apply();
                }

                GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
                ground.transform.SetParent(root.transform, false);
                ground.transform.localScale = Vector3.one * 60f;
                ground.GetComponent<MeshRenderer>().sharedMaterial = soil;

                Camera camera = new GameObject("Camera").AddComponent<Camera>();
                camera.transform.SetParent(root.transform, false);
                camera.enabled = false;
                camera.farClipPlane = 900f;
                camera.clearFlags = CameraClearFlags.Skybox;
                camera.fieldOfView = 38f;

                int most = 0;
                var finds = PrototypeSetup.FindsForPreview();
                for (int page = 0; page * 8 < finds.Count; page++)
                {
                    var made = new List<GameObject>();
                    for (int i = page * 8; i < Mathf.Min(page * 8 + 8, finds.Count); i++)
                    {
                        var sketch = new PropSketch((x, z) => new Vector3(x, 0f, z));
                        int column = i % 8 % 4, row = i % 8 / 4;
                        var at = new Vector3((column - 1.5f) * 11.5f, 0f, row * 17f);
                        var place = new PlantPlacement(at, Vector3.up, Mathf.PI + 0.35f, 1f, (uint)(i * 7919 + 40503));
                        finds[i].Draw(sketch, place, new PlantRandom(place.Seed));
                        most = Mathf.Max(most, sketch.Buffer.TriangleCount);
                        sketch.Buffer.Glaze(BuildingMeshes.WindowDarkSubmesh, BuildingMeshes.WindowLitSubmesh);
                        sketch.Buffer.MergeTinted(PropSketch.Tints());
                        var used = new List<int>();
                        Mesh mesh = sketch.Buffer.ToMesh("Find", used);
                        meshes.Add(mesh);
                        var thing = new GameObject(finds[i].Name);
                        thing.transform.SetParent(root.transform, false);
                        thing.AddComponent<MeshFilter>().sharedMesh = mesh;
                        thing.AddComponent<MeshRenderer>().sharedMaterials =
                            used.ConvertAll(s => s == BuildingMeshes.WindowLitSubmesh ? glass : tint).ToArray();
                        made.Add(thing);
                    }

                    camera.transform.localPosition = new Vector3(0f, 9.5f, -38f);
                    camera.transform.LookAt(root.transform.position + new Vector3(0f, 2.5f, 8f));
                    PreviewCapture.Shoot(camera, 1920, 1000,
                        Path.Combine(directory, $"DiscoveryPreview_{page + 1}.png"), fog: false);
                    made.ForEach(Object.DestroyImmediate);
                }

                Debug.Log($"[Horizon] {finds.Count} finds photographed, the heaviest of {most} triangles.");
            }
            finally
            {
                if (clock != null)
                {
                    clock.TimeOfDayHours = hour;
                    clock.Apply();
                }

                Object.DestroyImmediate(root);
                Object.DestroyImmediate(glass);
                Object.DestroyImmediate(soil);
                meshes.ForEach(Object.DestroyImmediate);
            }
        }
    }
}

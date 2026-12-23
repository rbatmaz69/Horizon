using System.Collections.Generic;
using System.IO;
using Horizon.Atmosphere;
using Horizon.World;
using UnityEditor;
using UnityEngine;

namespace Horizon.EditorTools
{
    /// <summary>
    /// Photographs every <see cref="BuildingStyle"/> on bare ground, by day and with its windows lit: a
    /// street of town houses, a street of houses in gardens, and Hochstadt's blocks, towers and
    /// landmarks. Needs no rebuild, so a house can be looked at a second after it was changed.
    /// </summary>
    public static class BuildingPreviewRenderer
    {
        private delegate void Draw(VegetationMeshBuffer buffer, PlantPlacement place, int index);

        [MenuItem("Tools/Horizon/Render Building Preview", priority = 42)]
        public static void Render()
        {
            const string folder = "Assets/_Project/Art/Materials/";
            Material tint = AssetDatabase.LoadAssetAtPath<Material>(folder + "M_BuildingTint.mat");
            Material lamp = AssetDatabase.LoadAssetAtPath<Material>(folder + "M_LampNight.mat");
            Shader glass = Shader.Find("Horizon/Glass");
            if (tint == null || glass == null)
            {
                Debug.LogError("[Horizon] M_BuildingTint or Horizon/Glass is missing, so no house was "
                               + "photographed. Run Rebuild Prototype Scene first.");
                return;
            }

            // Its own two panes, so the frame shows the shader as it is and not as the last build left it.
            var day = new Material(glass);
            var night = new Material(glass);
            night.SetFloat("_Lit", 1f);
            night.SetColor("_BaseColor", new Color(1.12f, 1.05f, 0.92f));
            var soil = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            soil.SetColor("_BaseColor", new Color(0.40f, 0.42f, 0.36f));

            TimeOfDayController clock = Object.FindFirstObjectByType<TimeOfDayController>();
            float hour = clock != null ? clock.TimeOfDayHours : 0f;

            try
            {
                foreach (BuildingStyle style in System.Enum.GetValues(typeof(BuildingStyle)))
                {
                    BuildingStyle s = style;
                    if (s != BuildingStyle.Plain && s != BuildingStyle.Chalet)
                    {
                        Row(clock, tint, day, night, lamp, soil, $"{s}_Town", 7, 11.5f, 34f, 4.6f, 20f, (b, p, i) =>
                        {
                            TownHouse.Add(b, s, p, 5.1f, 8f, 0.5f);
                            BuildingFootprint foot = TownHouse.Measure(s, TownPlotKind.House, p.Seed, 5.1f, 8f);
                            StreetLifeMeshes.AddForecourt(b, p, 5.1f, foot.Front, 8f, s);
                            StreetLifeMeshes.AddFrontage(b, p, foot.HalfWidth, foot.Front, s, new TownStats());
                            StreetLifeMeshes.AddBesideLamp(b, new PlantPlacement(p.ToWorld(0f, 0f, 12.5f), Vector3.up,
                                Mathf.Atan2(p.Forward.x, p.Forward.z), 1f, p.Seed), s, new TownStats());
                        });
                    }

                    Row(clock, tint, day, night, lamp, soil, $"{s}_Garden", 5, 17f, 36f, 3.4f, 19f,
                        (b, p, i) => TownHouse.Add(b, s, p, 7.9f, 10f, 0.5f));
                }

                Row(clock, tint, day, night, lamp, soil, "City_Block", 4, 26f, 58f, 10f, 34f, (b, p, i) =>
                {
                    BuildingFootprint foot = TownHouse.Measure(BuildingStyle.City, TownPlotKind.Block, p.Seed, 11.4f, 11f);
                    CityMeshes.AddBlock(b, p, foot, 0.5f);
                    StreetLifeMeshes.AddForecourt(b, p, 11.4f, foot.Front, 11f, BuildingStyle.City);
                    StreetLifeMeshes.AddFrontage(b, p, foot.HalfWidth, foot.Front, BuildingStyle.City, new TownStats());
                });
                Row(clock, tint, day, night, lamp, soil, "Hanse_Warehouse", 3, 26f, 44f, 7f, 30f, (b, p, i) =>
                    HanseMeshes.AddWarehouse(b, p, i == 1
                        ? new BuildingFootprint(7.5f, 5.5f, 6.8f, 0f)
                        : TownHouse.Measure(BuildingStyle.Hanse, TownPlotKind.Block, p.Seed, 12.3f, 12f), 0.4f));
                Row(clock, tint, day, night, lamp, soil, "Aegean_Store", 2, 20f, 28f, 3f, 20f,
                    (b, p, i) => AegeanMeshes.AddStore(b, p, 0.4f));

                Row(clock, tint, day, night, lamp, soil, "City_Hall", 4, 32f, 62f, 9f, 34f, (b, p, i) =>
                {
                    BuildingFootprint hall = YardMeshes.MeasureHall(p.Seed, 13.2f, 13f);
                    YardMeshes.AddHall(b, p, hall, 0.3f);
                    NeonMeshes.AddTo(b, p, hall, 0.6f, false);
                });
                Row(clock, tint, day, night, lamp, soil, "City_Neon", 4, 28f, 52f, 9f, 34f, (b, p, i) =>
                {
                    var office = new PlantPlacement(p.Position, p.Up, Mathf.Atan2(p.Forward.x, p.Forward.z), 1f,
                        p.Seed - p.Seed % 3u + (uint)(i % 2));
                    BuildingFootprint foot = TownHouse.Measure(BuildingStyle.City, TownPlotKind.Block, office.Seed, 11.4f, 11f);
                    CityMeshes.AddBlock(b, office, foot, 0.5f);
                    NeonMeshes.AddTo(b, office, foot, 1f, office.Seed % 3 == 0);
                });
                Row(clock, tint, day, night, lamp, soil, "City_Court", 3, 36f, 58f, 24f, 34f, (b, p, i) =>
                    YardMeshes.AddCourt(b, new PlantPlacement(p.Position, p.Up, Mathf.Atan2(p.Forward.x, p.Forward.z), 1f,
                        (uint)(i * 32 + 5)), 15f, BuildingStyle.City, new TownStats()));

                // One of each, whatever the seeds would have rolled.
                Row(clock, tint, day, night, lamp, soil, "City_Tower", 6, 34f, 165f, 42f, 80f, (b, p, i) =>
                {
                    var one = new PlantPlacement(p.Position, p.Up, Mathf.Atan2(p.Forward.x, p.Forward.z), 1f,
                        p.Seed - p.Seed % 6u + (uint)i);
                    CityMeshes.AddTower(b, one, TownHouse.Measure(BuildingStyle.City, TownPlotKind.Tower, one.Seed, 19f, 20f), 0.62f);
                });
                Row(clock, tint, day, night, lamp, soil, "City_Landmark", 4, 62f, 190f, 58f, 90f, (b, p, i) =>
                {
                    var random = new PlantRandom(p.Seed);
                    switch (i)
                    {
                        case 0:
                            CityLandmarkMeshes.AddTelevisionTower(b, p, ref random);
                            break;
                        case 1:
                            CityLandmarkMeshes.AddMinster(b, p, ref random);
                            break;
                        case 2:
                            CityLandmarkMeshes.AddStation(b, p, ref random);
                            break;
                        default:
                            CityLandmarkMeshes.AddHorizonTower(b, p, ref random);
                            break;
                    }
                });
            }
            finally
            {
                if (clock != null)
                {
                    clock.TimeOfDayHours = hour;
                    clock.Apply();
                }

                Object.DestroyImmediate(day);
                Object.DestroyImmediate(night);
                Object.DestroyImmediate(soil);
            }
        }

        private static void Row(TimeOfDayController clock, Material tint, Material day, Material night, Material lamp, Material soil,
            string name, int count, float spacing, float back, float height, float near, Draw draw)
        {
            string directory = Directory.GetParent(Application.dataPath).FullName;
            var root = new GameObject("BuildingPreview") { hideFlags = HideFlags.DontSave };
            root.transform.position = new Vector3(0f, 5000f, 0f);
            Mesh mesh = null;
            try
            {
                GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
                ground.transform.SetParent(root.transform, false);
                ground.transform.localScale = Vector3.one * 60f;
                ground.GetComponent<MeshRenderer>().sharedMaterial = soil;

                var buffer = new VegetationMeshBuffer(BuildingMeshes.SubmeshCount);
                for (int i = 0; i < count; i++)
                {
                    float at = i - (count - 1) * 0.5f;
                    draw(buffer, new PlantPlacement(new Vector3(at * spacing, 0f, 0f), Vector3.up, Mathf.PI, 1f,
                        (uint)(i * 7919 + 40503) * 2246822519u >> 3), i);
                }

                int triangles = buffer.TriangleCount / count;
                int flips = buffer.FlipCount;
                string where = "";
                for (int i = 0; i < buffer.FlipCountBySubmesh.Length; i++)
                {
                    where += buffer.FlipCountBySubmesh[i] > 0 ? $" {i}:{buffer.FlipCountBySubmesh[i]}" : "";
                }

                buffer.Glaze(BuildingMeshes.WindowDarkSubmesh, BuildingMeshes.WindowLitSubmesh);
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
                        list[i] = used[i] == BuildingMeshes.WindowLitSubmesh ? glass
                            : used[i] == BuildingMeshes.LampLitSubmesh && lamp != null ? lamp : tint;
                    }

                    return list;
                }

                Camera camera = new GameObject("Camera").AddComponent<Camera>();
                camera.transform.SetParent(root.transform, false);
                camera.enabled = false;
                camera.farClipPlane = 900f;
                camera.clearFlags = CameraClearFlags.Skybox;
                camera.fieldOfView = 45f;

                void Shoot(string suffix, float hour, Material glass, Vector3 eye, Vector3 look)
                {
                    if (clock != null)
                    {
                        clock.TimeOfDayHours = hour;
                        clock.Apply();
                    }

                    renderer.sharedMaterials = Materials(glass);
                    camera.transform.localPosition = eye;
                    camera.transform.LookAt(root.transform.position + look);
                    PreviewCapture.Shoot(camera, 1920, 900,
                        Path.Combine(directory, $"BuildingPreview_{name}_{suffix}.png"), fog: false);
                }

                Shoot("1_Street", 10f, day, new Vector3(0f, height * 0.8f, -back), new Vector3(0f, height, 0f));
                Shoot("2_Close", 15.5f, day, new Vector3(-near * 0.75f, 1.7f, -near), new Vector3(near * 0.15f, height * 1.05f, 0f));
                Shoot("3_Night", 21f, night, new Vector3(near * 0.8f, 1.7f, -near), new Vector3(-near * 0.1f, height * 1.05f, 0f));

                Debug.Log($"[Horizon] Building preview {name}: {triangles} triangles each, {flips} faces wound "
                          + $"backwards{where}.");
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(mesh);
            }
        }
    }
}

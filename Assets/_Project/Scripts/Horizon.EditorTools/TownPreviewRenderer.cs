using System.Collections.Generic;
using System.IO;
using Horizon.Atmosphere;
using Horizon.World;
using UnityEditor;
using UnityEngine;

namespace Horizon.EditorTools
{
    /// <summary>
    /// Photographs the towns from the lanes a car drives on, by day and by night, and each of them once
    /// from the air.
    ///
    /// <para>The streets are taken from the traffic network and picked by how much stands beside them, so
    /// a retuned layout keeps its pictures. Before this the only frame inside Hochstadt was one of a
    /// traffic light.</para>
    /// </summary>
    public static class TownPreviewRenderer
    {
        private const int PerTown = 5;

        [MenuItem("Tools/Horizon/Render Town Preview", priority = 43)]
        public static void Render()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                "Assets/_Project/Scenes/World_MountainPass.unity",
                UnityEditor.SceneManagement.OpenSceneMode.Additive);

            var clock = Object.FindFirstObjectByType<TimeOfDayController>();
            var lights = Object.FindFirstObjectByType<TownLights>();
            string[] found = AssetDatabase.FindAssets("t:TrafficNetwork");
            if (clock == null || lights == null || found.Length == 0)
            {
                Debug.LogError("[Horizon] No clock, no TownLights or no traffic network. Rebuild the world first.");
                return;
            }

            var network = AssetDatabase.LoadAssetAtPath<TrafficNetwork>(AssetDatabase.GUIDToAssetPath(found[0]));
            float hour = clock.TimeOfDayHours;
            string folder = Directory.GetParent(Application.dataPath).FullName;
            var cameraObject = new GameObject("TownPreviewCamera");
            int shots = 0;
            try
            {
                Camera camera = cameraObject.AddComponent<Camera>();
                camera.clearFlags = CameraClearFlags.Skybox;
                camera.fieldOfView = 60f;
                camera.nearClipPlane = 0.3f;
                camera.farClipPlane = BackdropBuilder.MinimumFarPlane;
                camera.enabled = false;

                foreach (string town in new[] { "Talheim", "Hochstadt", "Seeburg", "Yalıköy" })
                {
                    List<MeshRenderer> tiles = Tiles(town);
                    if (tiles.Count == 0)
                    {
                        Debug.LogError($"[Horizon] {town} has no building tiles in the world scene.");
                        continue;
                    }

                    var eyes = new List<Pose>();
                    foreach (MeshRenderer tile in tiles)
                    {
                        if (eyes.Count < PerTown && TryStreet(network, tile.bounds, out Pose eye)
                            && !eyes.Exists(e => (e.position - eye.position).sqrMagnitude < 3600f))
                        {
                            eyes.Add(eye);
                        }
                    }

                    Bounds all = tiles[0].bounds;
                    for (int i = 1; i < Mathf.Min(tiles.Count, 9); i++)
                    {
                        all.Encapsulate(tiles[i].bounds);
                    }

                    var ground = new Vector3(all.center.x, all.min.y, all.center.z);
                    Vector3 from = ground + new Vector3(-190f, 95f, -240f);
                    eyes.Add(new Pose(from, Quaternion.LookRotation(ground + Vector3.up * 25f - from)));

                    foreach (float time in new[] { 10.5f, 21.5f })
                    {
                        clock.TimeOfDayHours = time;
                        clock.Apply();
                        TownLights.RefreshAll();
                        Object.FindFirstObjectByType<TrafficSignals>()?.Refresh();
                        for (int i = 0; i < eyes.Count; i++)
                        {
                            camera.transform.SetPositionAndRotation(eyes[i].position, eyes[i].rotation);
                            string name = i == eyes.Count - 1 ? "Air" : (i + 1).ToString();
                            PreviewCapture.Shoot(camera, 1280, 720,
                                $"{folder}/TownPreview_{town}_{name}_{(time < 12f ? "Day" : "Night")}.png");
                            shots++;
                        }
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(cameraObject);
                clock.TimeOfDayHours = hour;
                clock.Apply();
                TownLights.RefreshAll();
            }

            Debug.Log($"[Horizon] {shots} town previews written to {folder}");
        }

        /// <summary>A town's building tiles, the fullest first.</summary>
        private static List<MeshRenderer> Tiles(string town)
        {
            var tiles = new List<MeshRenderer>();
            foreach (MeshRenderer renderer in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
            {
                if (renderer.name.StartsWith("Terrain_") && renderer.name.EndsWith("_" + town))
                {
                    tiles.Add(renderer);
                }
            }

            tiles.Sort((a, b) => Weight(b).CompareTo(Weight(a)));
            return tiles;
        }

        private static int Weight(MeshRenderer tile)
        {
            Mesh mesh = tile.GetComponent<MeshFilter>().sharedMesh;
            return mesh != null ? mesh.vertexCount : 0;
        }

        /// <summary>The longest street lane whose middle is inside the tile, seen from a fifth of the way along.</summary>
        private static bool TryStreet(TrafficNetwork network, Bounds tile, out Pose eye)
        {
            eye = default;
            float longest = 40f;
            for (int lane = 0; lane < network.LaneCount; lane++)
            {
                float length = network.LengthOf(lane);
                TrafficLaneKind kind = network.KindOf(lane);
                if (length <= longest || (kind != TrafficLaneKind.Street && kind != TrafficLaneKind.Trunk))
                {
                    continue;
                }

                // A trunk road is far longer than a tile, so it is asked about every forty metres.
                for (float at = length * 0.5f % 40f; at < length; at += 40f)
                {
                    network.GetLane(lane, at, out Vector3 middle, out _);
                    if (middle.x < tile.min.x || middle.x > tile.max.x || middle.z < tile.min.z || middle.z > tile.max.z)
                    {
                        continue;
                    }

                    network.GetLane(lane, Mathf.Max(0f, at - 45f), out Vector3 position, out Vector3 direction);
                    eye = new Pose(position + Vector3.up * 1.9f, Quaternion.LookRotation(direction + Vector3.up * 0.06f));
                    longest = kind == TrafficLaneKind.Trunk ? 90f : length;
                    break;
                }
            }

            return longest > 40f;
        }
    }
}

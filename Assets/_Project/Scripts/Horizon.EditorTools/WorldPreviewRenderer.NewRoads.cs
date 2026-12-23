using System.IO;
using Horizon.Atmosphere;
using Horizon.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Horizon.EditorTools
{
    public static partial class WorldPreviewRenderer
    {
        /// <summary>
        /// The roads that close the two rings, the city's ring, the freight yard and the airfield. Every mouth
        /// gets its four frames, and every place gets one by day and one by night.
        /// </summary>
        [MenuItem("Tools/Horizon/Render New Roads Preview", priority = 58)]
        public static void RenderNewRoads()
        {
            Scene scene = SceneManager.GetSceneByPath(WorldScenePath);
            bool openedHere = !scene.isLoaded;
            if (openedHere)
            {
                scene = EditorSceneManager.OpenScene(WorldScenePath, OpenSceneMode.Additive);
            }

            RoadPath north = Named("NordabfahrtRoadPath");
            RoadPath express = Named("ExpressRoadPath");
            RoadPath runway = Named("RunwayRoadPath");
            RoadPath field = Named("AirfieldRoadRoadPath");
            RoadPath ebental = FindEbentalRoad();
            RoadPath ringAccess = Named("WeissjochringAccessPath");
            RoadPath bahceAccess = Named("BahceRingAccessPath");
            RoadPath yard = Named(DriftCourse.YardPath);
            RoadPath arterial = Named("ArterialPath");

            var clock = Object.FindFirstObjectByType<TimeOfDayController>();
            var lights = Object.FindFirstObjectByType<TownLights>();
            float hoursWere = clock != null ? clock.TimeOfDayHours : 0f;
            bool runningWas = clock != null && clock.Running;
            string directory = Directory.GetParent(Application.dataPath).FullName;
            var cameraObject = new GameObject("NewRoadsPreviewCamera");

            try
            {
                Camera camera = cameraObject.AddComponent<Camera>();
                camera.clearFlags = CameraClearFlags.Skybox;
                camera.enabled = false;

                for (int pass = 0; pass < 2; pass++)
                {
                    bool night = pass == 1;
                    string suffix = night ? "_Night" : string.Empty;
                    if (clock != null)
                    {
                        clock.Running = false;
                        clock.TimeOfDayHours = night ? NightHours : 15.5f;
                        clock.Apply();
                    }

                    if (lights != null)
                    {
                        TownLights.RefreshAll();
                    }

                    if (!night)
                    {
                        Fork(camera, directory, suffix, "N1_Top", north, ringAccess, WeissjochringCourse.NorthForkPoint);
                        Fork(camera, directory, suffix, "N2_Bottom", north, ebental, EbentalCourse.NorthForkPoint);
                        Fork(camera, directory, suffix, "N3_Bahce", express, bahceAccess, BahceRingCourse.ExpressForkPoint);
                        Fork(camera, directory, suffix, "N4_Airfield", field, express, ExpressCourse.AirfieldForkPoint);
                        Fork(camera, directory, suffix, "N5_Runway", field, runway, AirfieldCourse.At(90f, 0f));
                    }

                    for (int i = 0; i < 7; i++)
                    {
                        Along(north, $"North_{i}", 350f + i * 1500f);
                        Along(express, $"Express_{i}", 60f + i * 1180f);
                    }

                    Along(runway, "Field_1_Runway", 30f);
                    From(AirfieldCourse.At(640f, 40f), AirfieldCourse.At(800f, 190f), "Field_2_Apron");
                    From(AirfieldCourse.At(740f, 150f), AirfieldCourse.At(690f, 200f), "Field_3_Hangar");
                    From(AirfieldCourse.At(560f, -60f) + Vector3.up * 45f, AirfieldCourse.At(860f, 110f), "Field_4_Above");

                    // Round the ring and through the yards, from the town's own coordinates.
                    TownShape town = TownShape.Hochstadt;
                    Vector3 T(float along, float across) => TownShape.ToWorld(arterial, town, along, across);
                    From(T(850f, 436f), T(650f, 443f), "City_1_SouthRing");
                    From(T(400f, 432f), T(255f, 350f), "City_2_Corner");
                    From(T(196f, 230f), T(204f, 100f), "City_3_WestRing");
                    From(T(470f, -436f), T(650f, -446f), "City_4_NorthRing");
                    From(T(1004f, 250f), T(996f, 430f), "City_5_ToTheGate");
                    From(T(1005f, 470f), T(995f, 600f), "City_6_IntoTheYards");
                    From(T(620f, 640f), T(860f, 705f), "City_7_Yard");
                    From(T(420f, 604f), T(560f, 600f), "City_8_Halls");
                    From(T(300f, 4f), T(480f, -2f), "City_9_Boulevard");
                    From(T(440f, 124f), T(330f, 118f), "City_10_Street");
                    From(T(100f, 700f) + Vector3.up * 190f, T(640f, 300f), "City_11_Above");
                    From(T(800f, 960f) + Vector3.up * 70f, T(800f, 690f), "City_12_YardAbove");
                    From(T(300f, -200f) + Vector3.up * 60f, T(300f, -190f), "City_13_CourtAbove");

                    void Along(RoadPath road, string name, float at)
                    {
                        Shot(camera, directory, suffix, "NewRoads_" + name, road, Mathf.Clamp(at, 0f, road.Length - 60f),
                            1f, 1.6f, -0.04f);
                    }

                    void From(Vector3 eye, Vector3 look, string name)
                    {
                        camera.fieldOfView = 60f;
                        camera.nearClipPlane = 0.3f;
                        camera.farClipPlane = Mathf.Max(900f, BackdropBuilder.MinimumFarPlane);
                        camera.transform.position = eye + Vector3.up * 1.7f;
                        camera.transform.rotation = Quaternion.LookRotation(look + Vector3.up * 1.9f - camera.transform.position);
                        Capture(camera, Path.Combine(directory, $"NewRoads_{name}{suffix}.png"));
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(cameraObject);
                if (clock != null)
                {
                    clock.TimeOfDayHours = hoursWere;
                    clock.Running = runningWas;
                    clock.Apply();
                }

                if (lights != null)
                {
                    TownLights.RefreshAll();
                }

                if (openedHere)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }

            static RoadPath Named(string name)
            {
                foreach (RoadPath path in Object.FindObjectsByType<RoadPath>(FindObjectsInactive.Include))
                {
                    if (path.name == name)
                    {
                        return path;
                    }
                }

                Debug.LogError($"[Horizon] New roads preview: there is no road called {name} in the world.");
                return null;
            }
        }
    }
}

using System.IO;
using Horizon.Atmosphere;
using Horizon.Core;
using Horizon.Game;
using Horizon.Vehicle;
using Horizon.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Horizon.EditorTools
{
    /// <summary>
    /// The pictures a release is shown with: eight of the game and the wide one a store puts on top. They come
    /// out of the finished world, so a picture can never show something the game does not have.
    /// </summary>
    public static class StorePictureRenderer
    {
        private const string BootstrapPath = "Assets/_Project/Scenes/Bootstrap.unity";
        private const string WorldPath = "Assets/_Project/Scenes/World_MountainPass.unity";
        private const string Folder = "Store";

        /// <summary>A car in the picture: which, in what paint, how much has been done to it and where it stands.</summary>
        private readonly struct Stander
        {
            public readonly string Body;
            public readonly int Paint;

            /// <summary>Metres in front of the first car, and to the right of the middle of the road.</summary>
            public readonly float Ahead;
            public readonly float Across;

            /// <summary>Nought is a car from the works.</summary>
            public readonly int Seed;
            public readonly int Neon;

            public Stander(string body, int paint, float ahead = 0f, float across = 0f, int seed = 0, int neon = 0)
            {
                Body = body;
                Paint = paint;
                Ahead = ahead;
                Across = across;
                Seed = seed;
                Neon = neon;
            }
        }

        private sealed class Shot
        {
            public string Name;

            /// <summary>A start place, or a course and how far along it.</summary>
            public int Place;
            public string Route;
            public float At;
            public float Hours;
            public Stander[] Cars;

            /// <summary>Where the camera stands, in lengths of the first car and from its middle. Height in metres.</summary>
            public Vector3 From;

            /// <summary>How far the car stands off the middle of the picture, in metres to the camera's right.</summary>
            public float Aside;

            public float Lens = 54f;
        }

        private static readonly Vector3 Front = new Vector3(-0.50f, 0.95f, 1.05f);
        private static readonly Vector3 Rear = new Vector3(-0.40f, 1.55f, -1.25f);

        private static readonly Shot[] Shots =
        {
            new Shot
            {
                Name = "1_Ebental", Place = 5, Hours = 17.4f, From = Rear, Aside = 1.3f,
                Cars = new[] { new Stander("Fastback", 0) },
            },
            new Shot
            {
                Name = "2_BahceRing", Route = "bahce_ring", At = -14f, Hours = 11f, From = new Vector3(-1.15f, 2.7f, 1.25f), Aside = -0.9f, Lens = 56f,
                Cars = new[]
                {
                    new Stander("Compact", 3, 0f, -2.6f, 4), new Stander("Rotary", 10, -5.5f, 2.6f, 9), new Stander("Rally", 4, -11f, -2.6f, 6),
                    new Stander("Boxer", 8, -16.5f, 2.6f, 15), new Stander("Liftback", 12, -22f, -2.6f, 21), new Stander("Coupe", 5, -27.5f, 2.6f, 2),
                },
            },
            new Shot
            {
                Name = "3_Hochstadt", Route = "city_core", At = 40f, Hours = 21f, From = Rear, Aside = 1.1f,
                Cars = new[] { new Stander("Rotary", 12, 0f, 2.2f, 11, 2), new Stander("Compact", 4, 12f, -2.4f, 7, 1), new Stander("Coupe", 3, 22f, 1.6f, 3, 6) },
            },
            new Shot
            {
                Name = "4_Weissjoch", Route = "nordabfahrt_down", At = 900f, Hours = 10.5f, From = Rear, Aside = 1.3f,
                Cars = new[] { new Stander("Rally", 3, 0f, 1.8f, 5), new Stander("Offroader", 5, 14f, -1.6f) },
            },
            new Shot
            {
                Name = "5_Bogaz", Place = 12, Hours = 17.4f, From = Rear, Aside = 1.3f, Lens = 56f,
                Cars = new[] { new Stander("Supersport", 8, 0f, 0f, 14), new Stander("Liftback", 4, 16f, -3.4f, 8) },
            },
            new Shot
            {
                Name = "6_Airfield", Route = "airfield_mile", At = 0f, Hours = 18.2f, From = new Vector3(-0.75f, 1.1f, 1.15f), Aside = 0.6f, Lens = 58f,
                Cars = new[] { new Stander("Prototype", 4, 0f, -3f), new Stander("Boxer", 0, 0f, 3f, 17) },
            },
            new Shot
            {
                Name = "7_Yalikoy", Place = 13, Hours = 13f, From = Front, Aside = 0.8f,
                Cars = new[] { new Stander("Roadster", 8) },
            },
            new Shot
            {
                Name = "8_Seeburg", Place = 4, Hours = 15.5f, From = Front, Aside = 0.8f,
                Cars = new[] { new Stander("Camper", 9) },
            },
        };

        [MenuItem("Tools/Horizon/Render Store Pictures", priority = 54)]
        public static void Render()
        {
            Scene world = Open(WorldPath, out bool worldHere);
            Scene bootstrap = Open(BootstrapPath, out bool bootstrapHere);

            // The sun and the sky belong to whichever scene is active, and in the game it is this one. With
            // another there is no sun to go down, and a city at night has not one lit window.
            Scene active = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(bootstrap);

            var menu = Object.FindFirstObjectByType<PauseMenu>(FindObjectsInactive.Include);
            var vehicle = PlayerVehicle.Find(FindObjectsInactive.Include);
            var clock = Object.FindFirstObjectByType<TimeOfDayController>();
            var lights = Object.FindFirstObjectByType<TownLights>();
            VehicleBodySet bodies = vehicle.GetComponentInChildren<VehicleBodySet>(true);
            Transform car = vehicle.transform;

            Vector3 positionWas = car.position;
            Quaternion rotationWas = car.rotation;
            bool activeWas = vehicle.gameObject.activeSelf;
            float hoursWere = clock.TimeOfDayHours;
            int bodyWas = Mathf.Max(bodies.ActiveBody, 0);
            int paintWas = Mathf.Max(bodies.ActivePaint, 0);

            string directory = Path.Combine(Directory.GetParent(Application.dataPath).FullName, Folder);
            Directory.CreateDirectory(directory);
            var cameraObject = new GameObject("StoreCamera");
            var races = Object.FindFirstObjectByType<Horizon.Racing.RaceWorld>(FindObjectsInactive.Include);
            var others = new System.Collections.Generic.List<GameObject>();

            // Or the first picture is taken with half its materials still missing.
            bool waits = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            try
            {
                Camera camera = cameraObject.AddComponent<Camera>();
                camera.enabled = false;
                camera.nearClipPlane = 0.2f;
                camera.farClipPlane = Mathf.Max(900f, BackdropBuilder.MinimumFarPlane);
                vehicle.gameObject.SetActive(true);

                foreach (Shot shot in Shots)
                {
                    Horizon.Racing.RaceRoute route = shot.Route != null ? races.Routes.Find(shot.Route) : null;
                    float at = 0f;
                    Vector3 from;
                    Quaternion facing;
                    if (route != null)
                    {
                        at = route.Wrap(route.StartAt + shot.At);
                        from = route.CentreAt(at);
                        facing = Quaternion.LookRotation(route.ForwardAt(at));
                    }
                    else
                    {
                        from = menu.SpawnPoints[shot.Place].Position;
                        facing = menu.SpawnPoints[shot.Place].Rotation;
                    }

                    // The first car last: the others are copies of it as it stood dressed for them.
                    for (int i = shot.Cars.Length - 1; i >= 0; i--)
                    {
                        Stander one = shot.Cars[i];
                        Vector3 on = from + facing * new Vector3(one.Across, 0f, one.Ahead);
                        Quaternion way = facing;
                        if (route != null)
                        {
                            float there = route.Wrap(at + one.Ahead);
                            way = Quaternion.LookRotation(route.ForwardAt(there));
                            on = route.PointAt(there, one.Across);
                        }

                        Stand(one, on, way, bodies, car);
                        LightLamps(bodies, shot.Hours > 19f);
                        if (i > 0)
                        {
                            GameObject copy = Object.Instantiate(car.gameObject);
                            foreach (Collider solid in copy.GetComponentsInChildren<Collider>(true))
                            {
                                solid.enabled = false;
                            }

                            Keep(copy);
                            others.Add(copy);
                        }
                    }

                    Aim(shot, bodies, car, camera);
                    clock.TimeOfDayHours = shot.Hours;
                    clock.Apply();
                    if (lights != null)
                    {
                        TownLights.RefreshAll();
                    }

                    // Once for nothing: what chrome mirrors is only drawn after the first picture under a new sky.
                    PreviewCapture.Shoot(camera, 480, 270, Path.Combine(directory, "Horizon_Warm.png"));
                    PreviewCapture.Shoot(camera, 1920, 1080, Path.Combine(directory, $"Horizon_{shot.Name}.png"));
                    if (shot.Name == Shots[0].Name)
                    {
                        PreviewCapture.Shoot(camera, 1024, 500, Path.Combine(directory, "Horizon_Feature.png"));
                    }

                    foreach (GameObject copy in others)
                    {
                        Object.DestroyImmediate(copy);
                    }

                    others.Clear();
                }

                Debug.Log($"[Horizon] {Shots.Length} store pictures and the feature graphic written to {directory}.");
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = waits;
                File.Delete(Path.Combine(directory, "Horizon_Warm.png"));
                Object.DestroyImmediate(cameraObject);
                foreach (GameObject copy in others)
                {
                    Object.DestroyImmediate(copy);
                }

                bodies.Dresser?.Take(null);
                bodies.SelectAppearance(bodyWas, paintWas);
                car.SetPositionAndRotation(positionWas, rotationWas);
                vehicle.gameObject.SetActive(activeWas);
                clock.TimeOfDayHours = hoursWere;
                clock.Apply();
                if (lights != null)
                {
                    TownLights.RefreshAll();
                }

                SceneManager.SetActiveScene(active);
                if (bootstrapHere)
                {
                    EditorSceneManager.CloseScene(bootstrap, true);
                }

                if (worldHere)
                {
                    EditorSceneManager.CloseScene(world, true);
                }
            }
        }

        private static void Stand(in Stander one, Vector3 at, Quaternion facing, VehicleBodySet bodies, Transform car)
        {
            string body = one.Body;
            int index = System.Array.FindIndex(CarMeshBuilder.PlayerProfiles, profile => profile.Name == body);
            CarLook look = one.Seed > 0 ? Horizon.Racing.RivalLook.Of(one.Seed, 0.75f, "HZ " + (100 + one.Seed * 7)) : null;
            if (look != null)
            {
                look.Of[CarLook.Neon] = one.Neon;
            }

            bodies.Dresser?.Take(look);
            bodies.SelectAppearance(index, one.Paint);

            // The ground is asked for: a start place is a little over the road, for the springs to settle from.
            Vector3 forward = facing * Vector3.forward;
            car.position = new Vector3(0f, -5000f, 0f);
            Physics.SyncTransforms();
            Vector3 ground = Physics.Raycast(at + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 12f) ? hit.point : at;
            Vector3 up = hit.collider != null ? hit.normal : Vector3.up;
            car.SetPositionAndRotation(
                ground + up * CarMeshBuilder.PlayerProfiles[index].RideHeight,
                Quaternion.LookRotation(Vector3.ProjectOnPlane(forward, up), up));
        }

        /// <summary>Paint and bolted-on parts are made anew for each look, so a copy needs its own of both.</summary>
        private static void Keep(GameObject copy)
        {
            foreach (MeshRenderer renderer in copy.GetComponentsInChildren<MeshRenderer>())
            {
                Material[] own = renderer.sharedMaterials;
                for (int i = 0; i < own.Length; i++)
                {
                    own[i] = own[i] != null && !AssetDatabase.Contains(own[i]) ? new Material(own[i]) : own[i];
                }

                renderer.sharedMaterials = own;
                if (renderer.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null
                    && !AssetDatabase.Contains(filter.sharedMesh))
                {
                    filter.sharedMesh = Object.Instantiate(filter.sharedMesh);
                }
            }
        }

        private static void Aim(Shot shot, VehicleBodySet bodies, Transform car, Camera camera)
        {
            Vector3 ground = car.position - car.up * CarMeshBuilder.PlayerProfiles[bodies.ActiveBody].RideHeight;
            float length = bodies.ActiveHull.size.z;
            Vector3 from = ground + car.right * (shot.From.x * length) + car.forward * (shot.From.z * length)
                + Vector3.up * shot.From.y;
            camera.fieldOfView = shot.Lens;
            camera.transform.position = from;
            camera.transform.LookAt(ground + Vector3.up * 1.35f);
            camera.transform.position -= camera.transform.right * shot.Aside;
        }

        private static void LightLamps(VehicleBodySet bodies, bool night)
        {
            if (night)
            {
                MeshRenderer shell = bodies.ActiveRenderer;
                Material[] lit = shell.sharedMaterials;
                lit[CarMeshBuilder.TaillightSubmesh] = Lamp("M_TailNight");
                lit[CarMeshBuilder.HeadlightSubmesh] = Lamp("M_HeadLampLit");
                shell.sharedMaterials = lit;
            }
        }

        private static Material Lamp(string name) =>
            AssetDatabase.LoadAssetAtPath<Material>($"Assets/_Project/Art/Materials/{name}.mat");

        private static Scene Open(string path, out bool openedHere)
        {
            Scene scene = SceneManager.GetSceneByPath(path);
            openedHere = !scene.isLoaded;
            return openedHere ? EditorSceneManager.OpenScene(path, OpenSceneMode.Additive) : scene;
        }
    }
}

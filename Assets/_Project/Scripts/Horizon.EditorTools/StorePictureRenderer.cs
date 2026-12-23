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

        private readonly struct Shot
        {
            public readonly string Name;
            public readonly int Place;
            public readonly float Ahead;
            public readonly float Hours;
            public readonly string Body;
            public readonly int Paint;

            /// <summary>Where the camera stands, in lengths of the car and from its middle. Height in metres.</summary>
            public readonly Vector3 From;

            /// <summary>How far the car stands off the middle of the picture, in metres to the camera's right.</summary>
            public readonly float Aside;

            public readonly float Lens;

            public Shot(string name, int place, float ahead, float hours, string body, int paint, Vector3 from,
                float aside, float lens)
            {
                Name = name;
                Place = place;
                Ahead = ahead;
                Hours = hours;
                Body = body;
                Paint = paint;
                From = from;
                Aside = aside;
                Lens = lens;
            }
        }

        private static readonly Vector3 Front = new Vector3(-0.50f, 0.95f, 1.05f);
        private static readonly Vector3 Rear = new Vector3(-0.40f, 1.55f, -1.25f);

        private static readonly Shot[] Shots =
        {
            new Shot("1_Ebental", 5, 0f, 17.4f, "Fastback", 0, Rear, 1.3f, 54f),
            new Shot("2_Talheim", 0, 0f, 16.5f, "Estate", 6, Front, 0.8f, 54f),
            new Shot("3_Weissjoch", 7, 0f, 10.5f, "Offroader", 5, Rear, 1.3f, 54f),
            new Shot("4_Hochstadt", 3, 0f, 21f, "Coupe", 12, Rear, 1.1f, 54f),
            new Shot("5_Bogaz", 12, 0f, 17.4f, "Liftback", 4, Rear, 1.3f, 56f),
            new Shot("6_Yalikoy", 13, 0f, 13f, "Roadster", 8, Front, 0.8f, 54f),
            new Shot("7_BahceRing", 9, 0f, 11f, "Rally", 3, Rear, 1.1f, 54f),
            new Shot("8_Seeburg", 4, 0f, 15.5f, "Camper", 9, Front, 0.8f, 54f),
        };

        [MenuItem("Tools/Horizon/Render Store Pictures", priority = 54)]
        public static void Render()
        {
            Scene world = Open(WorldPath, out bool worldHere);
            Scene bootstrap = Open(BootstrapPath, out bool bootstrapHere);

            var menu = Object.FindFirstObjectByType<PauseMenu>(FindObjectsInactive.Include);
            var vehicle = Object.FindFirstObjectByType<VehicleController>(FindObjectsInactive.Include);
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

            try
            {
                Camera camera = cameraObject.AddComponent<Camera>();
                camera.enabled = false;
                camera.nearClipPlane = 0.2f;
                camera.farClipPlane = Mathf.Max(900f, BackdropBuilder.MinimumFarPlane);
                vehicle.gameObject.SetActive(true);

                foreach (Shot shot in Shots)
                {
                    Stand(shot, menu.SpawnPoints[shot.Place], bodies, car, camera);
                    clock.TimeOfDayHours = shot.Hours;
                    clock.Apply();
                    if (lights != null)
                    {
                        lights.Refresh();
                    }

                    MeshRenderer shell = bodies.ActiveRenderer;
                    Material[] dark = shell.sharedMaterials;
                    if (shot.Hours > 19f)
                    {
                        Material[] lit = shell.sharedMaterials;
                        lit[CarMeshBuilder.TaillightSubmesh] = Lamp("M_TailNight");
                        lit[CarMeshBuilder.HeadlightSubmesh] = Lamp("M_HeadLampLit");
                        shell.sharedMaterials = lit;
                    }

                    PreviewCapture.Shoot(camera, 1920, 1080, Path.Combine(directory, $"Horizon_{shot.Name}.png"));
                    if (shot.Name == Shots[0].Name)
                    {
                        PreviewCapture.Shoot(camera, 1024, 500, Path.Combine(directory, "Horizon_Feature.png"));
                    }

                    shell.sharedMaterials = dark;
                }

                Debug.Log($"[Horizon] {Shots.Length} store pictures and the feature graphic written to {directory}.");
            }
            finally
            {
                Object.DestroyImmediate(cameraObject);
                bodies.SelectAppearance(bodyWas, paintWas);
                car.SetPositionAndRotation(positionWas, rotationWas);
                vehicle.gameObject.SetActive(activeWas);
                clock.TimeOfDayHours = hoursWere;
                clock.Apply();
                if (lights != null)
                {
                    lights.Refresh();
                }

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

        private static void Stand(in Shot shot, SpawnPoint place, VehicleBodySet bodies, Transform car, Camera camera)
        {
            string body = shot.Body;
            int index = System.Array.FindIndex(CarMeshBuilder.PlayerProfiles, profile => profile.Name == body);
            bodies.SelectAppearance(index, shot.Paint);

            // The ground is asked for: a start place is a little over the road, for the springs to settle from.
            Vector3 forward = place.Rotation * Vector3.forward;
            Vector3 over = place.Position + forward * shot.Ahead + Vector3.up * 3f;
            car.position = new Vector3(0f, -5000f, 0f);
            Physics.SyncTransforms();
            Vector3 ground = Physics.Raycast(over, Vector3.down, out RaycastHit hit, 12f)
                ? hit.point
                : place.Position;
            Vector3 up = hit.collider != null ? hit.normal : Vector3.up;
            car.SetPositionAndRotation(
                ground + up * CarMeshBuilder.PlayerProfiles[index].RideHeight,
                Quaternion.LookRotation(Vector3.ProjectOnPlane(forward, up), up));

            float length = bodies.ActiveHull.size.z;
            Vector3 from = ground + car.right * (shot.From.x * length) + car.forward * (shot.From.z * length)
                + Vector3.up * shot.From.y;
            camera.fieldOfView = shot.Lens;
            camera.transform.position = from;
            camera.transform.LookAt(ground + Vector3.up * 1.35f);
            camera.transform.position -= camera.transform.right * shot.Aside;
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

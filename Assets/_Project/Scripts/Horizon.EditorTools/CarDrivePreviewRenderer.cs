using System.IO;
using Horizon.Core;
using Horizon.Game;
using Horizon.Vehicle;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Horizon.EditorTools
{
    /// <summary>
    /// Every car in the garage, photographed from the chase camera's own resting pose, in the world,
    /// through the post stack the player gets.
    ///
    /// <para><b>This is the frame the cars are judged in and it did not exist.</b>
    /// <see cref="CarPreviewRenderer"/> is a studio: a turntable five kilometres above the world against
    /// a flat colour, with no sky, no fog, no tone map and a key light placed to flatter. A studio
    /// flatters exactly the thing that was wrong — a smooth-shaded body reads as a soft gradient there
    /// and as a soap bar under a low sun — and it has no skybox, which is what every above-half
    /// smoothness material in this project actually reflects, there being no reflection probes in the
    /// world. So the paint could not be judged either.</para>
    ///
    /// <para><see cref="DriverPreviewRenderer"/> takes this frame already and takes it correctly, but of
    /// one car and for a different question: it is a shadow-acne hunt, four variants of the default
    /// fastback differing by one render setting each. What was missing is the other axis — ten bodies,
    /// one setting.</para>
    ///
    /// <para><b>One paint for all ten, and it is the default.</b> These frames are compared with each
    /// other, so the body has to be the only thing that changes between them; ten cars in ten colours is
    /// ten pictures with two variables in them. The paint the player actually starts in is the honest
    /// choice of the one.</para>
    ///
    /// <para><b>A menu item and deliberately not part of <c>Rebuild</c>.</b>
    /// <see cref="VehicleBodySet.Select"/> writes to the world scene — it resizes a collider, swaps four
    /// wheel meshes and pushes a config into a live <c>VehicleController</c> — so a rebuild that ended by
    /// running this would hand the author a modified scene for having looked at its cars. That is the
    /// working-tree hazard <c>Backdrop</c> refuses <c>[ExecuteAlways]</c> over and
    /// <c>QualityDirector</c>, <c>TownLights</c> and <c>WetSurfaces</c> each document. The scene is
    /// closed without saving when this tool opened it, exactly as the driver preview does.</para>
    /// </summary>
    public static class CarDrivePreviewRenderer
    {
        private const string WorldScenePath = "Assets/_Project/Scenes/World_MountainPass.unity";

        /// <summary>
        /// 1920 × 1080, matching <see cref="DriverPreviewRenderer"/> and not the studio's 900 × 600,
        /// for the reason that tool gives at length: every fault this frame exists to catch is measured
        /// in pixels against a fixed world size, so shooting it small makes it look better than it ships.
        /// </summary>
        private const int Width = 1920;

        private const int Height = 1080;

        /// <summary>
        /// Every paint on one of the cars, then every car in the first two-tone, out in the world. Paint
        /// here is mostly what it reflects, so the studio, which has no sky, cannot be asked.
        /// </summary>
        [MenuItem("Tools/Horizon/Render Paint Preview", priority = 42)]
        public static void RenderPaints()
        {
            Scene scene = SceneManager.GetSceneByPath(WorldScenePath);
            bool openedHere = !scene.isLoaded;
            if (openedHere)
            {
                scene = EditorSceneManager.OpenScene(WorldScenePath, OpenSceneMode.Additive);
            }

            var vehicle = Object.FindFirstObjectByType<VehicleController>(FindObjectsInactive.Include);
            VehicleBodySet bodies = vehicle.GetComponentInChildren<VehicleBodySet>(true);
            string directory = Directory.GetParent(Application.dataPath).FullName;
            var cameraObject = new GameObject("PaintPreviewCamera");
            int bodyWas = bodies.ActiveBody;
            int paintWas = bodies.ActivePaint;

            // Early afternoon: the scene is saved at dusk, when a blue car is a purple one.
            var clock = Object.FindFirstObjectByType<Horizon.Atmosphere.TimeOfDayController>();
            float hoursWere = clock.TimeOfDayHours;
            clock.TimeOfDayHours = 14f;
            clock.Apply();

            try
            {
                Camera camera = cameraObject.AddComponent<Camera>();
                camera.enabled = false;
                camera.fieldOfView = 34f;
                camera.nearClipPlane = 0.3f;
                camera.farClipPlane = Mathf.Max(900f, Horizon.World.BackdropBuilder.MinimumFarPlane);

                void Shoot(int body, int paint, Vector3 from, string name)
                {
                    bodies.SelectAppearance(body, paint);
                    Transform car = vehicle.transform;
                    Vector3 middle = car.TransformPoint(bodies.ActiveHull.center);
                    camera.transform.position =
                        middle + car.rotation * from.normalized * (bodies.ActiveHull.size.magnitude * 1.75f);
                    camera.transform.LookAt(middle);
                    PreviewCapture.Shoot(camera, 960, 540, Path.Combine(directory, $"CarPreview_{name}.png"));
                }

                CarPaintPalette.Paint[] paints = CarPaintPalette.All;
                int two = System.Array.FindIndex(paints, paint => paint.TwoTone);

                for (int i = 0; i < paints.Length; i++)
                {
                    string file = Path.GetFileNameWithoutExtension(paints[i].AssetPath).Replace("M_CarPaint_", "");
                    Shoot(i % bodies.BodyCount, i, new Vector3(0.62f, 0.24f, 0.8f), $"Paint_{i:00}_{file}");
                }

                for (int i = 0; i < bodies.BodyCount; i++)
                {
                    Shoot(i, two, new Vector3(-0.66f, 0.34f, -0.76f), $"TwoTone_{bodies.NameOf(i)}");
                }

                Debug.Log($"[Horizon] {paints.Length} paints and {bodies.BodyCount} two-tone cars written to "
                          + $"{directory}/CarPreview_Paint_*.png and CarPreview_TwoTone_*.png.");
            }
            finally
            {
                bodies.SelectAppearance(Mathf.Max(bodyWas, 0), Mathf.Max(paintWas, 0));
                clock.TimeOfDayHours = hoursWere;
                clock.Apply();
                Object.DestroyImmediate(cameraObject);
                if (openedHere)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        [MenuItem("Tools/Horizon/Render Car Drive Preview", priority = 41)]
        public static void Render()
        {
            Scene scene = SceneManager.GetSceneByPath(WorldScenePath);
            bool openedHere = !scene.isLoaded;

            if (openedHere)
            {
                scene = EditorSceneManager.OpenScene(WorldScenePath, OpenSceneMode.Additive);
            }

            // Inactive included, for the reason DriverPreviewRenderer records: the car in a saved world
            // scene is switched off until GameBootstrap wakes it, and a search that misses it reports
            // "no car" against a scene that has one.
            var vehicle = Object.FindFirstObjectByType<VehicleController>(FindObjectsInactive.Include);
            var chase = Object.FindFirstObjectByType<ChaseCamera>(FindObjectsInactive.Include);
            
            // Off the car itself: every remote car in Bootstrap carries a VehicleBodySet too, and a search
            // that finds one of those photographs the parked default ten times over.
            VehicleBodySet bodies = vehicle != null ? vehicle.GetComponentInChildren<VehicleBodySet>(true) : null;

            string directory = Directory.GetParent(Application.dataPath).FullName;
            var cameraObject = new GameObject("CarDrivePreviewCamera");

            int bodyWas = bodies != null ? bodies.ActiveBody : -1;
            int paintWas = bodies != null ? bodies.ActivePaint : -1;

            try
            {
                if (vehicle == null || chase == null || bodies == null)
                {
                    Debug.LogError("[Horizon] No car, no ChaseCamera or no VehicleBodySet in the world "
                                   + "scene, so the drive views were not photographed. Run Rebuild "
                                   + "Prototype Scene first.");
                    return;
                }

                Camera camera = cameraObject.AddComponent<Camera>();
                camera.enabled = false;
                camera.clearFlags = CameraClearFlags.Skybox;
                camera.nearClipPlane = 0.3f;
                camera.farClipPlane = Mathf.Max(900f, Horizon.World.BackdropBuilder.MinimumFarPlane);

                int count = bodies.BodyCount;
                if (count == 0)
                {
                    Debug.LogError("[Horizon] The VehicleBodySet has no bodies in it, so the drive "
                                   + "views were not photographed.");
                    return;
                }

                for (int i = 0; i < count; i++)
                {
                    // Appearance only. Select would also resize the hull and push a config into the
                    // controller, whose per-wheel spring array Awake builds — and no Awake has run in a
                    // saved scene, so that path throws. Nothing it does affects a still frame.
                    bodies.SelectAppearance(i, 0);

                    // The rig frames each body by its own tail and roof, and StartScreen tells it which
                    // body after every swap. A preview that skipped this would photograph all ten at the
                    // default car's framing, which is the one the game no longer uses for nine of them.
                    Bounds hull = bodies.ActiveHull;
                    chase.SetBodyExtent(-hull.min.z, hull.max.y, hull.size.y);

                    // Asked of the rig rather than worked out here, and asked again per body: a taller
                    // car rests the camera higher, so a pose taken once and reused would frame nine of
                    // the ten wrong.
                    PlaceLikeTheRig(chase, vehicle, camera);

                    string name = bodies.NameOf(i);
                    PreviewCapture.Shoot(camera, Width, Height,
                        Path.Combine(directory, $"CarPreview_Drive_{name}.png"));

                    ShootTheOtherViews(chase, vehicle, bodies, camera, directory, name);
                }

                Debug.Log($"[Horizon] Drive views: {count} frames at {Width}x{Height} from the chase "
                          + "camera's own resting pose, one per body, all in the default paint — "
                          + $"{directory}/CarPreview_Drive_<body>.png.");
            }
            finally
            {
                if (bodies != null && bodyWas >= 0)
                {
                    bodies.SelectAppearance(bodyWas, Mathf.Max(paintWas, 0));

                    if (chase != null)
                    {
                        Bounds hull = bodies.ActiveHull;
                        chase.SetBodyExtent(-hull.min.z, hull.max.y, hull.size.y);
                    }
                }

                Object.DestroyImmediate(cameraObject);

                if (openedHere)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        /// <summary>
        /// The far view, the two fixed ones, the look back, and the shell leaning as far as it goes.
        ///
        /// <para>At half size: what these are asked is whether a lens is inside a dashboard and whether a
        /// tyre comes through its arch, and both are plain at that.</para>
        /// </summary>
        private static void ShootTheOtherViews(
            ChaseCamera chase, VehicleController vehicle, VehicleBodySet bodies, Camera camera,
            string directory, string name)
        {
            chase.SetMounts(bodies.ActiveBonnetView, bodies.ActiveDriverView);
            float near = camera.nearClipPlane;

            try
            {
                foreach (CameraView view in new[] { CameraView.Far, CameraView.Bonnet, CameraView.Driver })
                {
                    chase.View = view;
                    Shoot(chase, vehicle, camera, directory, $"CarPreview_View_{name}_{view}.png");
                }

                ShootTheCabin(chase, vehicle, bodies, camera, directory, name);

                chase.View = CameraView.Near;
                chase.LookBack = true;
                Shoot(chase, vehicle, camera, directory, $"CarPreview_View_{name}_Back.png");
                chase.LookBack = false;

                var motion = vehicle.GetComponent<BodyMotion>();
                if (motion != null)
                {
                    motion.Apply(new Vector3(-1f, 2.8f, 0f));
                    Shoot(chase, vehicle, camera, directory, $"CarPreview_View_{name}_Lean.png");
                    motion.Apply(Vector3.zero);
                }
            }
            finally
            {
                chase.LookBack = false;
                chase.View = CameraView.Near;
                camera.nearClipPlane = near;
            }
        }

        /// <summary>
        /// From behind the wheel by day, at night and in the rain, the first also as wide as a modern phone is.
        ///
        /// <para>The hands, the wipers and the drops are put where they would be by the component that puts them
        /// there in the game. No Update has run in this scene.</para>
        /// </summary>
        private static void ShootTheCabin(
            ChaseCamera chase, VehicleController vehicle, VehicleBodySet bodies, Camera camera,
            string directory, string name)
        {
            Cockpit cockpit = bodies.ActiveRoot.GetComponent<Cockpit>();
            var clock = Object.FindFirstObjectByType<Horizon.Atmosphere.TimeOfDayController>();
            if (cockpit == null || clock == null)
            {
                return;
            }

            float hours = clock.TimeOfDayHours;
            float overcast = clock.Overcast;
            chase.View = CameraView.Driver;
            cockpit.Driven = true;

            try
            {
                void At(float hour, float cloud, float rain, float strokes, string suffix, int width)
                {
                    clock.TimeOfDayHours = hour;
                    clock.Overcast = cloud;
                    clock.Apply();
                    Shader.SetGlobalFloat("_HorizonHeadlights", hour > 19f || hour < 6f ? 1f : 0f);
                    cockpit.Rain = rain;
                    cockpit.Pose(0.42f, 0.55f, 0.7f, strokes);
                    PlaceLikeTheRig(chase, vehicle, camera);
                    camera.nearClipPlane = chase.GetComponent<Camera>().nearClipPlane;
                    PreviewCapture.Shoot(camera, width, Height, Path.Combine(directory, $"CarPreview_Cabin_{name}_{suffix}.png"));
                }

                At(14f, 0.1f, 0f, 0f, "Day", Width);
                At(14f, 0.1f, 0f, 0f, "Wide", Height * 20 / 9);
                At(22.5f, 0.1f, 0f, 0f, "Night", Width);
                At(15f, 0.8f, 1f, 0.33f, "Rain", Width);
            }
            finally
            {
                cockpit.Rain = 0f;
                cockpit.Driven = false;
                cockpit.Pose(0f, 0.08f, 1f, 0f);
                clock.TimeOfDayHours = hours;
                clock.Overcast = overcast;
                clock.Apply();
                Shader.SetGlobalFloat("_HorizonHeadlights", 0f);
            }
        }

        private static void Shoot(
            ChaseCamera chase, VehicleController vehicle, Camera camera, string directory, string file)
        {
            PlaceLikeTheRig(chase, vehicle, camera);
            camera.nearClipPlane = chase.GetComponent<Camera>().nearClipPlane;
            PreviewCapture.Shoot(camera, Width / 2, Height / 2, Path.Combine(directory, file));
        }

        /// <summary>
        /// Puts the preview camera where the rig would rest behind this car.
        ///
        /// <para>The same three lines <see cref="DriverPreviewRenderer"/> uses, and for the same reason:
        /// <c>SnapToTarget</c> is the code that places the chase camera after a respawn, so it is the one
        /// expression of where that camera belongs. A tool carrying its own distance, height and
        /// look-ahead photographs a framing the game does not use.</para>
        /// </summary>
        private static void PlaceLikeTheRig(ChaseCamera chase, VehicleController vehicle, Camera camera)
        {
            chase.SetTarget(vehicle.transform, vehicle.GetComponent<Rigidbody>());
            chase.SnapToTarget();

            Transform rig = chase.transform;
            camera.transform.SetPositionAndRotation(rig.position, rig.rotation);

            var rigCamera = chase.GetComponent<Camera>();
            camera.fieldOfView = rigCamera != null ? rigCamera.fieldOfView : 60f;
        }
    }
}

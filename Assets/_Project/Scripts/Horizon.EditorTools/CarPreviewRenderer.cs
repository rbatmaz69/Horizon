using System.IO;
using UnityEditor;
using UnityEngine;

namespace Horizon.EditorTools
{
    /// <summary>
    /// Renders the vehicle prefab to PNGs next to the project folder, so the car can be reviewed
    /// without hunting for a camera angle in the scene view.
    ///
    /// Deliberately does not switch scenes: the rig is built far above the world, rendered, and torn
    /// down again, leaving whatever you had open untouched. Output goes outside <c>Assets/</c> so it
    /// never becomes an imported asset.
    /// </summary>
    public static class CarPreviewRenderer
    {
        private const string PrefabPath = "Assets/_Project/Prefabs/Vehicles/Vehicle_Prototype.prefab";
        private const int Width = 900;
        private const int Height = 600;

        /// <summary>Where the menu's car thumbnails live, alongside the generated control sprites.</summary>
        private const string UiFolder = "Assets/_Project/Art/UI";

        /// <summary>
        /// Thumbnail size. Two to one, because a car seen from the side is, and a power of two in both
        /// axes so the importer never has to rescale it.
        /// </summary>
        private const int ThumbWidth = 512;

        private const int ThumbHeight = 256;

        /// <summary>Somewhere nothing else exists, so the render only contains the car.</summary>
        private static readonly Vector3 StagePosition = new Vector3(0f, 5000f, 0f);

        [MenuItem("Tools/Horizon/Render Car Preview", priority = 40)]
        public static void Render()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
            {
                Debug.LogError($"[Horizon] No vehicle prefab at {PrefabPath}. Run Rebuild Prototype Scene first.");
                return;
            }

            GameObject car = Object.Instantiate(prefab, StagePosition, Quaternion.identity);
            var lightObject = new GameObject("PreviewLight");
            var cameraObject = new GameObject("PreviewCamera");

            try
            {
                Light light = lightObject.AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 1.15f;
                light.color = new Color(1f, 0.97f, 0.90f);
                lightObject.transform.rotation = Quaternion.Euler(38f, 145f, 0f);

                Camera camera = cameraObject.AddComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.16f, 0.17f, 0.20f);
                camera.fieldOfView = 34f;
                camera.nearClipPlane = 0.1f;
                camera.farClipPlane = 100f;
                camera.enabled = false;

                string directory = Directory.GetParent(Application.dataPath).FullName;

                // Front three-quarter and rear three-quarter show the hood, the windscreen rake, the
                // roofline and both sets of lights. The side view is the one that actually exposes
                // proportion — stance, wheel arches, where the roof sits over the wheelbase.
                RenderFrom(camera, car.transform, new Vector3(5.2f, 2.3f, 5.8f),
                    Path.Combine(directory, "CarPreview_Front.png"));
                RenderFrom(camera, car.transform, new Vector3(-5.0f, 2.1f, -5.9f),
                    Path.Combine(directory, "CarPreview_Rear.png"));
                RenderFrom(camera, car.transform, new Vector3(9.5f, 0.6f, 0f),
                    Path.Combine(directory, "CarPreview_Side.png"));

                RenderSideProfiles(camera, light, car, directory);
                RenderTrafficProfiles(camera, car, directory);
                RenderEndViews(camera, car, directory);

                Debug.Log($"[Horizon] Car preview written to {directory}/CarPreview_Front.png, _Rear.png, "
                          + "_Side.png, a _Side_<body>.png, _Front_<body>.png, _Rear_<body>.png and "
                          + "_Tail_<body>_Reverse.png per player body, and a _Traffic_<body>_Front.png and _Rear.png per "
                          + "ambient one.");
            }
            finally
            {
                Object.DestroyImmediate(cameraObject);
                Object.DestroyImmediate(lightObject);
                Object.DestroyImmediate(car);
            }
        }

        /// <summary>
        /// A side elevation of every body the player can actually drive, at full detail and on its own
        /// wheels.
        ///
        /// <para><b>This frame did not exist.</b> The ten files named for it were
        /// <see cref="RenderTrafficProfiles"/>'s reduced ambient bodies.
        /// So the one view proportion lives in had never once been taken of the car that sits in the
        /// chase camera, which is most of why a smooth flank with no shoulder line on it went
        /// unremarked for the life of the project.</para>
        ///
        /// <para><b>It carries its own light, and that is not a preference.</b> The stage light stands
        /// at <c>Euler(38, 145, 0)</c>, whose direction is roughly <c>(0.45, -0.62, -0.65)</c> — it
        /// travels towards +X, so it arrives from behind the flank this camera is looking at, and every
        /// side elevation this tool has ever written came back very nearly black. Brightened three
        /// stops the old files are perfectly legible, which is the tell: what was missing from them was
        /// never the geometry. A profile lit from the far side cannot show a crease, a shoulder or an
        /// arch lip, which are the three things it is taken for. The light is put back in the
        /// <c>finally</c>, so the front, rear and ambient frames stay pixel-identical.</para>
        ///
        /// <para><b>And it carries a second light, which is the half that is easy to leave out.</b> A
        /// flat-shaded body under one directional light has exactly two values on it — lit and ambient —
        /// so a crease that turns a normal by twenty degrees turns it from one of those to the other and
        /// then stops saying anything. Every edge this tool exists to photograph is a small change of
        /// normal on a surface that is already facing the light, and a single key cannot resolve one. A
        /// dim cool fill from the opposite quarter is what gives the flank a gradient for an edge to
        /// interrupt.</para>
        ///
        /// <para>Same camera station as the ambient profiles, so the reduced body and the full one can
        /// be compared by flicking between two files — which is the only way to see what the reduction
        /// actually costs.</para>
        /// </summary>
        private static void RenderSideProfiles(
            Camera camera, Light light, GameObject car, string directory)
        {
            Material[] shared = PlayerMaterials();
            Material[] wheelMaterials = WheelMaterials();

            Quaternion lightWas = light.transform.rotation;

            // Front-right and above: the flank the camera stands on is lit, the nose keeps enough to
            // stay a nose, and the pitch is shallower than the stage's 38 degrees because a side
            // elevation wants the light on the side rather than on the roof.
            light.transform.rotation = Quaternion.Euler(30f, 215f, 0f);

            var fillObject = new GameObject("PreviewFill");
            Light fill = fillObject.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.intensity = 0.35f;
            fill.color = new Color(0.78f, 0.84f, 1f);
            fillObject.transform.rotation = Quaternion.Euler(12f, 35f, 0f);

            car.SetActive(false);

            try
            {
                foreach (CarMeshBuilder.CarProfile profile in CarMeshBuilder.PlayerProfiles)
                {
                    Mesh mesh = CarModels.Body(profile, $"Side_{profile.Name}");
                    Mesh wheelMesh = CarModels.Wheel(profile, $"SideWheel_{profile.Name}");

                    var stand = new GameObject($"Side_{profile.Name}");

                    try
                    {
                        stand.transform.position = StagePosition + Vector3.up * profile.RideHeight;
                        stand.AddComponent<MeshFilter>().sharedMesh = mesh;

                        MeshRenderer standRenderer = stand.AddComponent<MeshRenderer>();
                        if (shared != null)
                        {
                            standRenderer.sharedMaterials = CarModels.Materials(profile, shared[0]);
                        }

                        AddThumbnailWheels(stand.transform, profile, wheelMesh, wheelMaterials);
                        CabinModels.Build(stand.transform, profile, null);

                        RenderFrom(camera, stand.transform, new Vector3(11f, 0.5f, 0f),
                            Path.Combine(directory, $"CarPreview_Side_{profile.Name}.png"));
                    }
                    finally
                    {
                        Object.DestroyImmediate(stand);
                        Object.DestroyImmediate(mesh);
                        Object.DestroyImmediate(wheelMesh);
                    }
                }
            }
            finally
            {
                car.SetActive(true);
                light.transform.rotation = lightWas;
                Object.DestroyImmediate(fillObject);
            }
        }

        /// <summary>
        /// Every ambient body twice: from in front after dark and indicating left, and from behind by day,
        /// braking and indicating right.
        ///
        /// <para>The lamps are the point. They are lit by a number on the renderer and a global, neither of
        /// which exists outside a running game, so every other picture this project takes shows them out.
        /// Taken through <c>CarModels</c> rather than from the saved assets, so a model that was just rebuilt
        /// can be looked at without rebuilding the world.</para>
        /// </summary>
        private static void RenderTrafficProfiles(Camera camera, GameObject car, string directory)
        {
            var paint = new Material(CarModels.TrafficShader);
            paint.SetColor("_BaseColor", new Color(0.22f, 0.27f, 0.36f));
            int headlights = Shader.PropertyToID("_HorizonHeadlights");
            float before = Shader.GetGlobalFloat(headlights);
            car.SetActive(false);

            try
            {
                foreach (CarModels.TrafficShape shape in CarModels.Traffic)
                {
                    Mesh mesh = CarModels.TrafficBody(shape, out float _);
                    var stand = new GameObject($"Preview_{shape.Name}");

                    try
                    {
                        stand.transform.position = StagePosition;
                        stand.AddComponent<MeshFilter>().sharedMesh = mesh;
                        MeshRenderer renderer = stand.AddComponent<MeshRenderer>();
                        renderer.sharedMaterial = paint;

                        // Far enough back for its own length: a bus is twice a hatchback.
                        float away = mesh.bounds.size.z * 1.05f + 2.6f;

                        Shader.SetGlobalFloat(headlights, 1f);
                        renderer.SetShaderUserValue((1u << 13) | 300u);
                        RenderFrom(camera, stand.transform, new Vector3(0.62f, 0.26f, 0.80f) * away,
                            Path.Combine(directory, $"CarPreview_Traffic_{shape.Name}_Front.png"));

                        Shader.SetGlobalFloat(headlights, 0f);
                        renderer.SetShaderUserValue((1u << 12) | (1u << 14));
                        RenderFrom(camera, stand.transform, new Vector3(-0.60f, 0.28f, -0.80f) * away,
                            Path.Combine(directory, $"CarPreview_Traffic_{shape.Name}_Rear.png"));
                    }
                    finally
                    {
                        Object.DestroyImmediate(stand);
                        Object.DestroyImmediate(mesh);
                    }
                }
            }
            finally
            {
                Shader.SetGlobalFloat(headlights, before);
                Object.DestroyImmediate(paint);
                car.SetActive(true);
            }
        }

        /// <summary>
        /// Three-quarter front and rear views of every body at <i>full</i> detail, which is where the
        /// lamps, the grille, the tailpipes and the tailgate glass live.
        ///
        /// <para>The reduced traffic body has none of those — it is a model a tenth the
        /// size — so these are built with <c>BuildBody</c> and wear the player's materials, and
        /// they are the only render in the project that shows what either end of a car actually looks
        /// like. <see cref="RenderSideProfiles"/>'s elevations own proportion; these own the furniture,
        /// and the two questions genuinely need different pictures.</para>
        ///
        /// <para>Three-quarter rather than straight-on: a flat elevation of a flat panel hides which of
        /// the lamps stand proud of it and where the pipes sit under the bumper.</para>
        /// </summary>
        private static void RenderEndViews(Camera camera, GameObject car, string directory)
        {
            Material[] shared = PlayerMaterials();
            Material[] wheelMaterials = WheelMaterials();

            car.SetActive(false);

            try
            {
                foreach (CarMeshBuilder.CarProfile profile in CarMeshBuilder.PlayerProfiles)
                {
                    Mesh mesh = CarModels.Body(profile, $"Ends_{profile.Name}");
                    Mesh wheelMesh = CarModels.Wheel(profile, $"EndsWheel_{profile.Name}");

                    var stand = new GameObject($"Ends_{profile.Name}");

                    try
                    {
                        stand.transform.position = StagePosition + Vector3.up * profile.RideHeight;
                        stand.AddComponent<MeshFilter>().sharedMesh = mesh;

                        MeshRenderer standRenderer = stand.AddComponent<MeshRenderer>();
                        if (shared != null)
                        {
                            standRenderer.sharedMaterials = CarModels.Materials(profile, shared[0]);
                        }

                        AddThumbnailWheels(stand.transform, profile, wheelMesh, wheelMaterials);
                        CabinModels.Build(stand.transform, profile, null);

                        // High enough to look into an open load bed, low enough that the tail panel is
                        // still a panel rather than a sliver. This is the only render in the project
                        // that can show either, and the pickup's bed needs it as much as the lamps do.
                        RenderFrom(camera, stand.transform, new Vector3(4.2f, 3.0f, -9.0f),
                            Path.Combine(directory, $"CarPreview_Rear_{profile.Name}.png"));
                        RenderFrom(camera, stand.transform, new Vector3(4.6f, 1.9f, 9.4f),
                            Path.Combine(directory, $"CarPreview_Front_{profile.Name}.png"));

                        RenderReversing(camera, stand.transform, standRenderer, standRenderer.sharedMaterials,
                            directory,
                            profile.Name);
                    }
                    finally
                    {
                        Object.DestroyImmediate(stand);
                        Object.DestroyImmediate(mesh);
                        Object.DestroyImmediate(wheelMesh);
                    }
                }
            }
            finally
            {
                car.SetActive(true);
            }
        }

        /// <summary>
        /// The tail with the reversing lens lit, which no frame in this project could show before.
        ///
        /// <para><see cref="VehicleLights"/> lights that lens off <c>IsReversing</c>, which needs a car
        /// in Play mode going backwards — so every picture taken of it was of the lamp switched off, and
        /// a lamp that can only ever be judged unlit is judged wrong. This swaps the two lamp slots to the
        /// lit materials the game itself swaps to, <c>M_TailNight</c> and <c>M_HeadLampLit</c>, for one
        /// frame: what a driver behind the car sees when it backs out at dusk. No new material, and the
        /// renderer's own array is put back before the stand is torn down.</para>
        ///
        /// <para>Close and nearly straight behind, because the subject is a lens a few centimetres
        /// across inside a cluster. From the three-quarter rear station it is a handful of pixels, and a
        /// frame that cannot resolve its subject looks exactly like an answer.</para>
        /// </summary>
        private static void RenderReversing(
            Camera camera, Transform stand, MeshRenderer renderer, Material[] shared, string directory,
            string name)
        {
            const string folder = "Assets/_Project/Art/Materials";

            Material tailLit = AssetDatabase.LoadAssetAtPath<Material>($"{folder}/M_TailNight.mat");
            Material reverseLit = AssetDatabase.LoadAssetAtPath<Material>($"{folder}/M_HeadLampLit.mat");

            if (shared == null || tailLit == null || reverseLit == null
                || shared.Length <= CarMeshBuilder.ReverseSubmesh)
            {
                return;
            }

            var lit = (Material[])shared.Clone();
            lit[CarMeshBuilder.TaillightSubmesh] = tailLit;
            lit[CarMeshBuilder.ReverseSubmesh] = reverseLit;

            renderer.sharedMaterials = lit;

            try
            {
                RenderFrom(camera, stand, new Vector3(1.4f, 0.9f, -6.8f),
                    Path.Combine(directory, $"CarPreview_Tail_{name}_Reverse.png"));
            }
            finally
            {
                renderer.sharedMaterials = shared;
            }
        }

        /// <summary>
        /// Renders one side-on thumbnail per body into <c>Assets/_Project/Art/UI</c>, for the garage
        /// page to put next to each car's name.
        ///
        /// <para><b>Full detail, not the traffic bodies</b> that <see cref="RenderTrafficProfiles"/>
        /// shoots. These are what the player is about to drive, and the reduced bodies have no grille,
        /// no recessed lamps and no exhausts — a picture of a different car.</para>
        ///
        /// <para><b>Called before the prefab is built, not after.</b> It needs no prefab, only
        /// <see cref="CarMeshBuilder"/>, and <c>TouchUiSetup</c> needs the finished sprites <i>during</i>
        /// the Bootstrap scene build. The existing <see cref="Render"/> keeps its place at the end of the
        /// rebuild, where it is a look at the car rather than an input to it.</para>
        ///
        /// <para>Transparent background, so a thumbnail sits on the menu's own panel rather than in a
        /// grey box of its own. That is the reason for the RGBA formats and for clearing to a colour
        /// with no alpha.</para>
        /// </summary>
        public static void RenderUiThumbnails()
        {
            HorizonAssetUtility.EnsureFolder(UiFolder);

            Material[] shared = PlayerMaterials();
            var lightObject = new GameObject("ThumbnailLight");
            var cameraObject = new GameObject("ThumbnailCamera");

            try
            {
                Light light = lightObject.AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 1.15f;
                light.color = new Color(1f, 0.97f, 0.90f);
                lightObject.transform.rotation = Quaternion.Euler(38f, 145f, 0f);

                Camera camera = cameraObject.AddComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
                camera.fieldOfView = 30f;
                camera.nearClipPlane = 0.1f;
                camera.farClipPlane = 100f;
                camera.enabled = false;

                // A wheel per body, hung four times under it. The player's shell carries no wheels —
                // they are separate objects on the prefab, hung off the suspension — so a thumbnail of
                // the shell alone is a car up on blocks. Built here rather than loaded from the
                // generated asset because this runs before the prefab does, and per body rather than
                // once because the ten no longer share a tyre.
                Material[] wheelMaterials = WheelMaterials();

                foreach (CarMeshBuilder.CarProfile profile in CarMeshBuilder.PlayerProfiles)
                {
                    Mesh mesh = CarModels.Body(profile, $"Thumb_{profile.Name}");
                    Mesh wheelMesh = CarModels.Wheel(profile, $"ThumbWheel_{profile.Name}");

                    var stand = new GameObject($"Thumb_{profile.Name}");

                    try
                    {
                        // Lifted so the wheels stand where the road would be. Its own ride height, not
                        // one shared number: framed on its origin every body is framed on a different
                        // part of itself, and an off-roader lifted by a fastback's 0.74 stands with its
                        // tyres twelve centimetres into the tarmac.
                        stand.transform.position = StagePosition + Vector3.up * profile.RideHeight;

                        stand.AddComponent<MeshFilter>().sharedMesh = mesh;

                        MeshRenderer renderer = stand.AddComponent<MeshRenderer>();
                        if (shared != null)
                        {
                            renderer.sharedMaterials = CarModels.Materials(profile, shared[0]);
                        }

                        AddThumbnailWheels(stand.transform, profile, wheelMesh, wheelMaterials);
                        CabinModels.Build(stand.transform, profile, null);

                        RenderThumbnail(camera, stand.transform,
                            $"{UiFolder}/CarThumb_{profile.Name}.png");
                    }
                    finally
                    {
                        Object.DestroyImmediate(stand);
                        Object.DestroyImmediate(mesh);
                        Object.DestroyImmediate(wheelMesh);
                    }
                }

                Debug.Log($"[Horizon] {CarMeshBuilder.PlayerProfiles.Length} car thumbnails written to "
                          + $"{UiFolder}/CarThumb_<body>.png.");
            }
            finally
            {
                Object.DestroyImmediate(lightObject);
                Object.DestroyImmediate(cameraObject);
            }
        }

        /// <summary>
        /// The car on the app icon: the first one there is, from the front and low, with its lamps on and
        /// nothing behind it. <c>HorizonAssetUtility.LoadOrCreateAppIcon</c> puts it on its road.
        /// </summary>
        public static byte[] RenderIconCar(int size)
        {
            CarMeshBuilder.CarProfile profile = CarMeshBuilder.PlayerProfiles[0];
            Mesh mesh = CarModels.Body(profile, "IconCar");
            Mesh wheelMesh = CarModels.Wheel(profile, "IconWheel");
            var stand = new GameObject("IconCar");
            var lightObject = new GameObject("IconLight");
            var cameraObject = new GameObject("IconCamera");
            var target = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
            {
                antiAliasing = 8,
            };
            var picture = new Texture2D(size, size, TextureFormat.RGBA32, false);

            try
            {
                Light light = lightObject.AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 2.3f;
                light.color = new Color(1f, 0.90f, 0.74f);
                lightObject.transform.rotation = Quaternion.Euler(34f, 205f, 0f);

                stand.transform.position = StagePosition + Vector3.up * profile.RideHeight;
                stand.AddComponent<MeshFilter>().sharedMesh = mesh;
                Material[] painted = CarModels.Materials(profile, PlayerMaterials()[0]);
                painted[CarMeshBuilder.HeadlightSubmesh] = AssetDatabase.LoadAssetAtPath<Material>(
                    "Assets/_Project/Art/Materials/M_HeadLampLit.mat");
                stand.AddComponent<MeshRenderer>().sharedMaterials = painted;
                AddThumbnailWheels(stand.transform, profile, wheelMesh, WheelMaterials());
                CabinModels.Build(stand.transform, profile, null);

                Camera camera = cameraObject.AddComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.clear;
                camera.fieldOfView = 40f;
                camera.nearClipPlane = 0.1f;
                camera.farClipPlane = 100f;
                camera.enabled = false;
                camera.targetTexture = target;
                camera.transform.position = StagePosition + new Vector3(2.9f, 1.25f, 7.6f);
                camera.transform.LookAt(StagePosition + new Vector3(-0.35f, 0.75f, 1.6f));
                camera.Render();

                RenderTexture.active = target;
                picture.ReadPixels(new Rect(0f, 0f, size, size), 0, 0);
                return picture.EncodeToPNG();
            }
            finally
            {
                RenderTexture.active = null;
                Object.DestroyImmediate(cameraObject);
                Object.DestroyImmediate(lightObject);
                Object.DestroyImmediate(stand);
                Object.DestroyImmediate(mesh);
                Object.DestroyImmediate(wheelMesh);
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(picture);
            }
        }

        /// <summary>
        /// Hangs the four wheels where the prefab hangs them: at the track and wheelbase the arches were
        /// carved for, dropped by the suspension rest length so the tyres sit in the openings rather
        /// than beside them.
        ///
        /// <para>The drop comes off the profile rather than off the loaded <c>VehicleConfig</c>, and
        /// that is not a shortcut: this runs before the configs exist, and the profile is where the
        /// number is authored anyway — <c>VehicleConfigPresets</c> copies it out of here into the asset,
        /// not the other way round.</para>
        /// </summary>
        private static void AddThumbnailWheels(
            Transform parent, in CarMeshBuilder.CarProfile profile, Mesh mesh, Material[] materials)
        {
            float restLength = profile.SuspensionRestLength;

            for (int i = 0; i < 4; i++)
            {
                // (i & 2) == 0 is the rear axle here, as in CarMeshBuilder's traffic wheels.
                bool frontAxle = (i & 2) != 0;
                float x = (i & 1) == 0 ? -profile.TrackHalf(frontAxle) : profile.TrackHalf(frontAxle);
                float z = profile.AxleZ(frontAxle);

                var wheel = new GameObject($"Wheel{i}");
                wheel.transform.SetParent(parent, false);
                wheel.transform.localPosition = new Vector3(x, -restLength, z);

                wheel.AddComponent<MeshFilter>().sharedMesh = mesh;

                MeshRenderer renderer = wheel.AddComponent<MeshRenderer>();
                if (materials != null)
                {
                    renderer.sharedMaterials = materials;
                }
            }
        }

        /// <summary>Tyre and rim, in <c>CarMeshBuilder</c>'s wheel submesh order.</summary>
        private static Material[] WheelMaterials()
        {
            const string folder = "Assets/_Project/Art/Materials";

            Material tyre = AssetDatabase.LoadAssetAtPath<Material>($"{folder}/M_Tyre.mat");
            Material rim = AssetDatabase.LoadAssetAtPath<Material>($"{folder}/M_CarRim.mat");

            return tyre != null && rim != null ? new[] { tyre, rim } : null;
        }

        /// <summary>
        /// The player car's seven slots, in <c>CarMeshBuilder</c>'s constant order. Loaded by path
        /// because <c>PrototypeMaterials</c> is private to the setup tool; missing assets give an
        /// untextured but still readable silhouette.
        /// </summary>
        private static Material[] PlayerMaterials()
        {
            const string folder = "Assets/_Project/Art/Materials";

            Material body = AssetDatabase.LoadAssetAtPath<Material>($"{folder}/M_CarBody.mat");
            Material glass = AssetDatabase.LoadAssetAtPath<Material>($"{folder}/M_CarGlass.mat");
            Material front = AssetDatabase.LoadAssetAtPath<Material>($"{folder}/M_LightFront.mat");
            Material rear = AssetDatabase.LoadAssetAtPath<Material>($"{folder}/M_LightRear.mat");
            Material rim = AssetDatabase.LoadAssetAtPath<Material>($"{folder}/M_CarRim.mat");

            // The plate falls back to the headlight's off-white rather than failing the whole set. The
            // thumbnails are rendered before PrototypeMaterials has run on a rebuild, so on the first one
            // after the plate slot arrived this asset does not exist yet — and returning null here would
            // have drawn all ten garage thumbnails untextured for want of one panel.
            Material plate = AssetDatabase.LoadAssetAtPath<Material>($"{folder}/M_CarPlate.mat");

            if (body == null || glass == null || front == null || rear == null || rim == null)
            {
                Debug.LogWarning("[Horizon] Car thumbnails: the car materials are missing, so the bodies "
                                 + "are rendered untextured. They will be correct on the next rebuild.");
                return null;
            }

            return new[] { body, glass, front, rear, rim, front, plate != null ? plate : front };
        }

        /// <summary>
        /// One side-on shot, straight to a sprite asset with an alpha channel.
        ///
        /// <para>Separate from <see cref="RenderFrom"/> because that one writes an opaque RGB24 PNG to a
        /// path outside the project, for looking at. This writes RGBA into <c>Assets</c> and imports it
        /// as a sprite, and the two differences are not worth a pile of parameters on one method.</para>
        ///
        /// <para><b>It is also the one preview here that deliberately does not run post</b>, which is why
        /// it does not go through <see cref="PreviewCapture"/>. Post-processing on a camera clearing to
        /// alpha zero does not preserve that alpha, and the thumbnail needs it. That is the right answer
        /// on its own terms too: this is drawn on the menu's <c>ScreenSpaceOverlay</c> canvas, which URP
        /// composites after the post stack, so a tone-mapped thumbnail would carry the tone map twice
        /// where the world it depicts carries it once.</para>
        /// </summary>
        private static void RenderThumbnail(Camera camera, Transform target, string assetPath)
        {
            Vector3 focus = target.position + new Vector3(0f, 0.15f, 0f);
            camera.transform.position = focus + new Vector3(12f, 1.2f, 0f);
            camera.transform.rotation =
                Quaternion.LookRotation(focus - camera.transform.position, Vector3.up);

            var renderTexture = new RenderTexture(ThumbWidth, ThumbHeight, 24, RenderTextureFormat.ARGB32)
            {
                antiAliasing = 4,
            };

            var texture = new Texture2D(ThumbWidth, ThumbHeight, TextureFormat.RGBA32, false);
            RenderTexture previous = RenderTexture.active;

            try
            {
                camera.targetTexture = renderTexture;
                camera.Render();

                RenderTexture.active = renderTexture;
                texture.ReadPixels(new Rect(0f, 0f, ThumbWidth, ThumbHeight), 0, 0);

                // SaveSpriteTexture applies, encodes, writes and reimports synchronously — the last of
                // those being what stops the sprite coming back null when the UI asks for it later in
                // this same run.
                HorizonAssetUtility.SaveSpriteTexture(texture, assetPath);
                texture = null;
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = previous;

                if (texture != null)
                {
                    Object.DestroyImmediate(texture);
                }

                renderTexture.Release();
                Object.DestroyImmediate(renderTexture);
            }
        }

        /// <summary>
        /// A studio shot of one body, for a human to judge the mesh by.
        ///
        /// <para>Post is on: these are looked at to decide whether a car reads well, and the car the
        /// player sees is tone mapped. Judging a shell through an untone-mapped frame would be tuning
        /// against a picture the game never draws.</para>
        /// </summary>
        private static void RenderFrom(Camera camera, Transform target, Vector3 offset, string filePath)
        {
            Vector3 focus = target.position + new Vector3(0f, 0.35f, 0f);
            camera.transform.position = focus + offset;
            camera.transform.rotation = Quaternion.LookRotation(focus - camera.transform.position, Vector3.up);

            PreviewCapture.Shoot(camera, Width, Height, filePath, fog: false);
        }
    }
}

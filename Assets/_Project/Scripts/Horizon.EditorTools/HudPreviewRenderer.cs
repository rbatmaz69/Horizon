using System.Collections.Generic;
using System.IO;
using Horizon.Game;
using Horizon.Vehicle;
using Horizon.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Horizon.EditorTools
{
    /// <summary>
    /// Photographs the driving HUD as the player sees it: the canvas, at the canvas's own reference
    /// resolution, with the instruments up.
    ///
    /// <para><b>Nothing had ever taken this picture.</b> <c>TouchUiSetup</c> places every control by
    /// arithmetic against a screen corner, and the arithmetic has been argued about in comments — the
    /// two-column grid exists because a handbrake and a slider overlapped by 120 × 100 units and took
    /// each other's taps. That was found by driving. Everything about a corner is decided at build time
    /// and can be looked at at build time, so this looks at it.</para>
    ///
    /// <para>It runs on whatever scenes are open, which is why <c>Rebuild</c> calls it at the very end —
    /// after it has reopened Bootstrap. Run on its own with the world scene open too, it gives the same
    /// frame.</para>
    /// </summary>
    public static class HudPreviewRenderer
    {
        /// <summary>The canvas's own reference resolution, so a unit in the builders is a pixel here.</summary>
        private const int Width = 1920;

        private const int Height = 1080;

        /// <summary>
        /// Samples for these two frames.
        ///
        /// <para>Under test. The minimap is clipped by a stencil <c>Mask</c>, and a stencil that is not
        /// honoured shows up as a map drawn past its own rim — which is exactly what this tool has been
        /// reporting. Multisampled offscreen targets are the remaining suspect.</para>
        /// </summary>
        private const int Msaa = 1;

        [MenuItem("Tools/Horizon/Render HUD Preview", priority = 48)]
        public static void Render()
        {
            Canvas canvas = FindCanvas();

            if (canvas == null)
            {
                // Additively, never Single: run from the menu with work open, this must not be the tool
                // that closed somebody's scene to take a photograph.
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                    "Assets/_Project/Scenes/Bootstrap.unity",
                    UnityEditor.SceneManagement.OpenSceneMode.Additive);

                canvas = FindCanvas();
            }

            if (canvas == null)
            {
                Debug.LogWarning("[Horizon] No canvas to photograph. Run Rebuild Prototype Scene first.");
                return;
            }

            string directory = Directory.GetParent(Application.dataPath).FullName;

            // The canvas is saved as a Screen Space - Overlay, which no camera can photograph: an
            // overlay is composited after every camera has finished. Borrowed for the shot and handed
            // back in the finally, and the scene is never saved from here.
            RenderMode wasMode = canvas.renderMode;
            Camera wasCamera = canvas.worldCamera;

            var cameraObject = new GameObject("HudPreviewCamera");

            try
            {
                Camera camera = cameraObject.AddComponent<Camera>();
                camera.orthographic = true;
                camera.clearFlags = CameraClearFlags.SolidColor;

                // A mid grey rather than black: half of this HUD is white at 30 % alpha, and on black
                // that reads far heavier than it does over a road.
                camera.backgroundColor = new Color(0.32f, 0.34f, 0.30f, 1f);
                camera.enabled = false;
                camera.nearClipPlane = 0.1f;
                camera.farClipPlane = 200f;

                // Well above the world. A Screen Space - Camera canvas hangs at planeDistance in front
                // of its camera, so anything standing between the two is drawn over the HUD: left at the
                // origin, this photographed a hillside through the middle of the minimap and the rev
                // counter, which looks exactly like a clipping fault in the UI and is not one.
                cameraObject.transform.position = new Vector3(0f, 20000f, 0f);

                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 20f;

                // --- Driving.
                AimTheMinimap(canvas);
                LayOutTheDials(canvas);
                ShowOneScheme(canvas);

                Canvas.ForceUpdateCanvases();
                MapPreviewRenderer.Shoot(camera, Width, Height, Path.Combine(directory, DrivingShot), Msaa);

                Restore();

                // --- The fade, half down over the driving HUD.
                //
                // It has to be driven by hand: the sheet is serialized clear and ScreenFade covers it in
                // Awake, which never runs here. Half rather than full, because a picture of a fully
                // opaque sheet is a picture of a rectangle and says nothing about what it is covering —
                // at half it shows the tint, that it reaches past the safe area into the notch, and that
                // it is over the instruments rather than under them.
                AimTheMinimap(canvas);
                LayOutTheDials(canvas);
                ShowOneScheme(canvas);
                ShowTheFade(canvas, 0.5f);

                Canvas.ForceUpdateCanvases();
                MapPreviewRenderer.Shoot(camera, Width, Height, Path.Combine(directory, FadeShot), Msaa);

                ShowTheFade(canvas, 0f);
                Restore();

                // --- The full-screen map, which is the only way to see the key.
                ShowTheMap(canvas);

                Canvas.ForceUpdateCanvases();
                MapPreviewRenderer.Shoot(camera, Width, Height, Path.Combine(directory, MapShot), Msaa);

                Restore();

                // --- Hosting and joining, and the room once you are in one.
                ShowMenuPage(canvas, "MultiplayerPanel");

                Canvas.ForceUpdateCanvases();
                MapPreviewRenderer.Shoot(
                    camera, Width, Height, Path.Combine(directory, MultiplayerShot), Msaa);

                Restore();

                ShowMenuPage(canvas, "RoomPanel");

                Canvas.ForceUpdateCanvases();
                MapPreviewRenderer.Shoot(camera, Width, Height, Path.Combine(directory, RoomShot), Msaa);

                Restore();

                // --- The photo page's control strip. Over nothing, because this is a saved scene with
                // no world in it — which is exactly the frame that says whether the strip stands on its
                // own against whatever is behind it.
                ShowMenuPage(canvas, "PhotoPanel");

                Canvas.ForceUpdateCanvases();
                MapPreviewRenderer.Shoot(camera, Width, Height, Path.Combine(directory, PhotoShot), Msaa);

                Restore();

                ShowMenuPage(canvas, "GaragePanel");

                Canvas.ForceUpdateCanvases();
                MapPreviewRenderer.Shoot(camera, Width, Height, Path.Combine(directory, GarageShot), Msaa);

                Restore();

                ShowMenuPage(canvas, "PaintPanel");

                Canvas.ForceUpdateCanvases();
                MapPreviewRenderer.Shoot(camera, Width, Height, Path.Combine(directory, PaintShot), Msaa);

                Restore();

                CaptureAudio(canvas, camera, directory);

                CaptureJourney(canvas, camera, directory);

                CaptureStart(canvas, camera, directory);

                Debug.Log($"[Horizon] HUD preview written to {directory}: {DrivingShot}, {MapShot}, "
                          + $"{FadeShot}, {MultiplayerShot}, {RoomShot}, {PhotoShot}, {GarageShot}, {PaintShot}, "
                          + $"{AudioShot}, "
                          + $"{JourneyShot} and {StartShot}");
            }
            finally
            {
                canvas.renderMode = wasMode;
                canvas.worldCamera = wasCamera;

                Restore();
                Object.DestroyImmediate(cameraObject);
            }
        }

        private const string DrivingShot = "HudPreview_Driving.png";

        private const string MapShot = "HudPreview_Map.png";

        /// <summary>
        /// The transition, half down over the driving HUD.
        ///
        /// <para><b>The only picture anywhere of a thing that is by nature never still.</b> A fade is
        /// a third of a second long and every other frame this project takes is of a saved scene in
        /// which no <c>Update</c> has ever run — so left to itself the sheet appears in no picture at
        /// all, which is precisely the failure the boost gauge's own notes are about. What it answers:
        /// is the tint the world's own warm dark rather than black, and is the sheet over the
        /// instruments rather than under them — at half opacity the wheel, the pedals and the minimap
        /// come out visibly dimmed, and if the sheet were under the safe area they would not.</para>
        ///
        /// <para><b>What it cannot answer is the notch.</b> A preview is 1920 x 1080 with no cut-out in
        /// it and <c>SafeAreaPanel</c> insets nothing at this aspect, so whether the sheet reaches into
        /// a phone's bezel is settled by where it is parented and by nothing here. Said rather than
        /// left to be assumed from a frame that looks like an answer.</para>
        /// </summary>
        private const string FadeShot = "HudPreview_Fade.png";

        /// <summary>
        /// The two room pages.
        ///
        /// <para>They carry the first text entry anywhere in this project, and a uGUI
        /// <c>InputField</c> whose <c>textComponent</c> or placeholder is missing accepts typing and
        /// draws none of it — which is indistinguishable, on a phone, from a field that is not
        /// receiving taps at all. The build reports nothing about either; only a picture does.</para>
        /// </summary>
        private const string MultiplayerShot = "HudPreview_Multiplayer.png";

        private const string RoomShot = "HudPreview_Room.png";

        /// <summary>
        /// The photo page.
        ///
        /// <para>It is the one page here whose panel is deliberately not a panel — a transparent drag
        /// surface over the whole screen with the controls in a strip down one edge — so the only thing
        /// a picture can say about it is whether that strip laid out, fits and reads. Which is the whole
        /// question: a stack of five sliders and two buttons is the tallest thing in this menu and it is
        /// also the one page <c>ValidatePageHeights</c> is told to skip.</para>
        /// </summary>
        private const string PhotoShot = "HudPreview_Photo.png";

        /// <summary>
        /// The garage.
        ///
        /// <para>The one page in this menu that has ever been over the height limit, and the only one
        /// whose list now scrolls — so it is the one that most wants a picture. A viewport sized from
        /// the wrong row height shows two and a half cars, which is a fault no count can report.</para>
        /// </summary>
        private const string GarageShot = "HudPreview_Garage.png";

        /// <summary>The paint page: whether a two-tone swatch says which of its colours is the roof.</summary>
        private const string PaintShot = "HudPreview_Paint.png";

        /// <summary>
        /// The sound page.
        ///
        /// <para><b>The one page in this menu that no frame could otherwise show at all</b>, and
        /// it is also the one whose subject is invisible by nature: a volume makes no pixel. What
        /// the picture can answer is whether three sliders, a vibration row and a Back button lay
        /// out inside the panel and inside the screen — which is exactly what <c>ValidatePageHeights</c>
        /// counts and cannot look at.</para>
        /// </summary>
        private const string AudioShot = "HudPreview_Audio.png";

        /// <summary>
        /// The start screen, over the world.
        ///
        /// <para><b>The one frame here that is not taken against a flat colour, and it has to be.</b>
        /// Every other shot in this tool is composited over a grey by an orthographic camera twenty
        /// kilometres above the world, which is right for judging a HUD and useless for judging a
        /// backdrop that is now translucent: what is behind the menu <i>is</i> the change. This one uses
        /// a perspective camera standing where the showcase orbit stands, asked for by
        /// <c>PhotoMode.ShowcaseAt</c> rather than worked out here.</para>
        /// </summary>
        private const string StartShot = "HudPreview_Start.png";

        /// <summary>
        /// The start page and its backdrop, over the parked car.
        ///
        /// <para>The world scene is opened additively if it is not already loaded — never Single, for
        /// the reason this tool's own entry point gives about closing somebody's work. The camera is
        /// turned perspective for this one shot and put back by the caller's finally.</para>
        ///
        /// <para><b>The backdrop is switched on by hand.</b> <c>StartScreen.Awake</c> is what enables it
        /// in a running game and nothing runs here — so a frame that did not would photograph the start
        /// page floating over the world with no scrim at all, which is a state the game never has.</para>
        /// </summary>
        private static void CaptureStart(Canvas canvas, Camera camera, string directory)
        {
            Scene world = SceneManager.GetSceneByPath(WorldScenePath);
            bool openedHere = !world.isLoaded;

            if (openedHere)
            {
                world = EditorSceneManager.OpenScene(WorldScenePath, OpenSceneMode.Additive);
            }

            // Inactive included, because the car in a saved world scene is switched off until
            // GameBootstrap wakes it — and a search that misses it reports "no car" on a scene that has
            // one, which is what this frame did on its first run.
            var showcase = Object.FindFirstObjectByType<PhotoMode>(FindObjectsInactive.Include);
            var vehicle = Object.FindFirstObjectByType<VehicleController>(FindObjectsInactive.Include);

            try
            {
                if (showcase == null || vehicle == null)
                {
                    Debug.LogWarning("[Horizon] No car or no PhotoMode in the scenes, so the start "
                                     + "screen was not photographed over the world.");
                    return;
                }

                camera.orthographic = false;
                camera.clearFlags = CameraClearFlags.Skybox;
                camera.nearClipPlane = 0.3f;
                camera.farClipPlane = Mathf.Max(900f, Horizon.World.BackdropBuilder.MinimumFarPlane);

                // A quarter turn round from behind, which is where the orbit spends most of its time and
                // the angle a car reads best from.
                showcase.ShowcaseAt(camera, vehicle.transform, vehicle.transform.eulerAngles.y + 55f);

                // The canvas hangs at planeDistance in front of the camera, so it has to be nearer than
                // anything in the world — a metre, against a car ten metres away.
                canvas.planeDistance = 1f;

                ShowMenuPage(canvas, "StartPanel");
                ShowByName(canvas, "Backdrop");

                Canvas.ForceUpdateCanvases();
                MapPreviewRenderer.Shoot(camera, Width, Height, Path.Combine(directory, StartShot), Msaa);
            }
            finally
            {
                Restore();

                if (openedHere)
                {
                    EditorSceneManager.CloseScene(world, true);
                }
            }
        }

        /// <summary>
        /// What the player has done, with the collection half finished.
        ///
        /// <para><b>Both halves of this page are states no picture here could otherwise reach.</b>
        /// <c>PlayerChoices.Load</c> has never run at edit time, so every viewpoint comes out unreached
        /// and the half a player earns would ship unphotographed — which is the failure the boost
        /// gauge's notes are about, and the one <c>MapPreviewRenderer</c> already solves with
        /// <c>SeedVisited</c>. Every third place is seeded rather than all of them, so the reached tint
        /// and the unreached one are in the same frame: two frames that each show one state cannot say
        /// whether they differ enough to read.</para>
        ///
        /// <para><b>And the circuits need the world open.</b> A best lap is keyed by the name
        /// <c>LapTiming</c> carries, and those components live in the world scene — so without it the
        /// lap rows hide themselves, correctly, and half the page is a frame of nothing. Opened
        /// additively and closed again, never Single, for the reason this tool's entry point gives.</para>
        /// </summary>
        private const string JourneyShot = "HudPreview_Journey.png";

        private static void CaptureJourney(Canvas canvas, Camera camera, string directory)
        {
            Scene world = SceneManager.GetSceneByPath(WorldScenePath);
            bool openedHere = !world.isLoaded;

            if (openedHere)
            {
                world = EditorSceneManager.OpenScene(WorldScenePath, OpenSceneMode.Additive);
            }

            var map = AssetDatabase.LoadAssetAtPath<WorldMap>(PrototypeSetup.WorldMapPath);

            PlayerChoices.ClearVisited();

            if (map != null)
            {
                int seen = 0;

                for (int i = 0; i < map.MarkerCount; i++)
                {
                    if (map.MarkerKindOf(i) != MapMarkerKind.Viewpoint)
                    {
                        continue;
                    }

                    if (seen % 3 == 0)
                    {
                        PlayerChoices.SeedVisited(map.MarkerNameOf(i));
                    }

                    seen++;
                }
            }

            try
            {
                ShowMenuPage(canvas, "JourneyPanel");

                // By hand, because OnEnable does not run in the editor — the same reason MapScreen.Open
                // and the gauges' LayOutFace are public. Without it the page photographs as twenty empty
                // rows, which is a picture of nothing that looks like a picture of a fault.
                var screen = Object.FindFirstObjectByType<JourneyScreen>(FindObjectsInactive.Include);

                if (screen == null)
                {
                    Debug.LogWarning(
                        "[Horizon] No JourneyScreen on the canvas, so the journey page was not filled in "
                        + "and the frame shows empty rows. MenuUiSetup.BuildJourneyPage puts it there.");
                }
                else
                {
                    screen.Open();
                }

                Canvas.ForceUpdateCanvases();
                MapPreviewRenderer.Shoot(
                    camera, Width, Height, Path.Combine(directory, JourneyShot), Msaa);
            }
            finally
            {
                PlayerChoices.ClearVisited();
                Restore();

                if (openedHere)
                {
                    EditorSceneManager.CloseScene(world, true);
                }
            }
        }

        /// <summary>Where the world lives, for the two shots here that need it.</summary>
        private const string WorldScenePath = "Assets/_Project/Scenes/World_MountainPass.unity";

        /// <summary>What a shot switched off or on, and puts back.</summary>
        private static readonly List<GameObject> Hidden = new List<GameObject>();

        private static readonly List<GameObject> Shown = new List<GameObject>();

        private static void Restore()
        {
            for (int i = 0; i < Hidden.Count; i++)
            {
                if (Hidden[i] != null)
                {
                    Hidden[i].SetActive(true);
                }
            }

            for (int i = 0; i < Shown.Count; i++)
            {
                if (Shown[i] != null)
                {
                    Shown[i].SetActive(false);
                }
            }

            Hidden.Clear();
            Shown.Clear();
        }


        /// <summary>
        /// Drives the fade sheet to an opacity, because nothing else here will.
        ///
        /// <para><c>ScreenFade</c> covers the screen in <c>Awake</c> and clears it over the following
        /// third of a second, and a saved scene has run neither. The sheet is serialized clear and
        /// disabled on purpose — see <c>MenuUiSetup.BuildFade</c> — so without this the one frame that
        /// exists to show a transition would show no transition, and would go on showing none after the
        /// fade had broken. A frame that cannot fail is not a check.</para>
        /// </summary>
        private static void ShowTheFade(Canvas canvas, float opacity)
        {
            Transform sheet = null;
            Transform[] all = canvas.GetComponentsInChildren<Transform>(true);

            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name == "ScreenFade" && all[i].GetComponent<Image>() != null)
                {
                    sheet = all[i];
                    break;
                }
            }

            if (sheet == null)
            {
                Debug.LogWarning(
                    "[Horizon] No ScreenFade on the canvas, so the transition cannot be photographed. "
                    + "MenuUiSetup.BuildFade is what puts it there.");
                return;
            }

            var image = sheet.GetComponent<Image>();
            if (image == null)
            {
                return;
            }

            Color colour = image.color;
            colour.a = opacity;
            image.color = colour;
            image.enabled = opacity > 0f;
        }

        /// <summary>
        /// Puts the map page up, with the driving controls out of the way.
        ///
        /// <para><c>MapScreen.Open</c> is called by hand because <c>OnEnable</c> does not run in the
        /// editor — see the note there.</para>
        /// </summary>
        private static void ShowTheMap(Canvas canvas)
        {
            Hide(canvas, "Wheel");
            Hide(canvas, "Arrows");
            Hide(canvas, "Pedals");
            Hide(canvas, "AutoPedals");
            Hide(canvas, "Slider");
            Hide(canvas, "Handbrake");
            Hide(canvas, "PauseButton");
            Hide(canvas, "Instruments");
            Hide(canvas, "MinimapRim");
            Hide(canvas, "Backdrop");

            Transform[] all = canvas.GetComponentsInChildren<Transform>(true);

            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name != "MapPanel")
                {
                    continue;
                }

                all[i].gameObject.SetActive(true);
                Shown.Add(all[i].gameObject);

                MapScreen screen = all[i].GetComponent<MapScreen>();
                if (screen != null)
                {
                    screen.Open();
                }
            }
        }

        /// <summary>
        /// Puts one menu page up over an empty screen, with the driving controls out of the way.
        ///
        /// <para>The generalisation of <see cref="ShowTheMap"/>, which had the page it shows written
        /// into it. A page is a named panel under the canvas, so a shot of one is a name.</para>
        ///
        /// <para><b>Rows the page hides at run time stay hidden here.</b> The two room pages build a
        /// list of discovered hosts and a list of players and switch the unused rows off on their first
        /// frame, and there is no first frame in a saved scene — so the tool leaves whatever the
        /// builder left, which is the state a player sees before anything has been found. That is the
        /// honest picture: the interesting question is whether the page reads with nothing in those
        /// lists, because that is what everybody sees first.</para>
        /// </summary>
        /// <summary>
        /// The sound page, with its sliders put somewhere worth photographing.
        ///
        /// <para><b>Three different positions rather than the built default.</b> The page is
        /// built with all three sliders at 1 and <c>PauseMenu.RefreshAudio</c> — which would put
        /// the player's own saved values on them — has never run in a saved scene, so left alone
        /// the frame comes back as three identical full bars. That is a legitimate state and it
        /// answers nothing: it cannot show where a handle sits at a middling value, which is the
        /// only thing about a slider a picture can check. Driven here rather than serialized, for
        /// the reason <c>PlayerChoices.SeedVisited</c> gives about the viewpoint marks — a tool
        /// that wrote a developer's preferences to take a photograph would be the working-tree
        /// hazard moved somewhere git cannot see it.</para>
        /// </summary>
        private static void CaptureAudio(Canvas canvas, Camera camera, string directory)
        {
            ShowMenuPage(canvas, "AudioPanel");

            SetSlider(canvas, "Master", 0.85f);
            SetSlider(canvas, "Vehicle", 0.4f);
            SetSlider(canvas, "Interface", 0.65f);

            Canvas.ForceUpdateCanvases();
            MapPreviewRenderer.Shoot(camera, Width, Height, Path.Combine(directory, AudioShot), Msaa);

            Restore();
        }

        private static void SetSlider(Canvas canvas, string sliderName, float value)
        {
            UnityEngine.UI.Slider[] sliders =
                canvas.GetComponentsInChildren<UnityEngine.UI.Slider>(true);

            for (int i = 0; i < sliders.Length; i++)
            {
                if (sliders[i].name == sliderName)
                {
                    sliders[i].SetValueWithoutNotify(value);
                    return;
                }
            }
        }

        private static void ShowMenuPage(Canvas canvas, string panelName)
        {
            Hide(canvas, "Wheel");
            Hide(canvas, "Arrows");
            Hide(canvas, "Pedals");
            Hide(canvas, "AutoPedals");
            Hide(canvas, "Slider");
            Hide(canvas, "Handbrake");
            Hide(canvas, "PauseButton");
            Hide(canvas, "Instruments");
            Hide(canvas, "MinimapRim");

            Transform[] all = canvas.GetComponentsInChildren<Transform>(true);

            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name != panelName)
                {
                    continue;
                }

                all[i].gameObject.SetActive(true);
                Shown.Add(all[i].gameObject);
            }
        }

        /// <summary>Switches one named object on and remembers to put it back.</summary>
        private static void ShowByName(Canvas canvas, string objectName)
        {
            Transform[] all = canvas.GetComponentsInChildren<Transform>(true);

            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name == objectName)
                {
                    all[i].gameObject.SetActive(true);
                    Shown.Add(all[i].gameObject);
                }
            }
        }

        /// <summary>
        /// Leaves one set of controls up.
        ///
        /// <para><c>TouchControlsHud</c> shows the wheel or the arrows, and the pedals or the slider,
        /// according to the scheme the player chose — but it decides that in <c>Update</c>, and there is
        /// no <c>Update</c> here. The saved scene has every alternative active at once, which the first
        /// frame of this tool duly photographed: a slider through a brake pedal, and arrows across the
        /// steering wheel. A preview that shows a layout nobody will ever see is worse than none, since
        /// it invents overlaps to go and fix.</para>
        ///
        /// <para>Wheel and pedals, because that is the pairing the other two are alternatives to. The
        /// backdrop goes too — it belongs to the start screen and is opaque, and this is the driving
        /// screen.</para>
        /// </summary>
        private static void ShowOneScheme(Canvas canvas)
        {
            Hide(canvas, "Arrows");
            Hide(canvas, "AutoPedals");
            Hide(canvas, "Slider");
            Hide(canvas, "Backdrop");
        }

        private static void Hide(Canvas canvas, string name)
        {
            Transform[] all = canvas.GetComponentsInChildren<Transform>(true);

            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name != name || !all[i].gameObject.activeSelf)
                {
                    continue;
                }

                all[i].gameObject.SetActive(false);
                Hidden.Add(all[i].gameObject);
            }
        }

        private static Canvas FindCanvas()
        {
            Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);

            for (int i = 0; i < canvases.Length; i++)
            {
                // The root one. A Mask puts a nested Canvas on things at run time, and a child canvas
                // has no render mode of its own worth borrowing.
                if (canvases[i].isRootCanvas)
                {
                    return canvases[i];
                }
            }

            return null;
        }

        /// <summary>
        /// Puts the marks on the two small dials.
        ///
        /// <para><b>The same argument <see cref="AimTheMinimap"/> makes.</b> Both gauges place their
        /// own marks on the first frame they get, and there is no frame here — so every mark
        /// photographed stacked at the centre of its dial, under the needle's hub, and both faces came
        /// out as a bare ring with a needle across it. That went unnoticed for several builds because
        /// the dials are correct in the running game, which is exactly the kind of thing this tool
        /// exists to stop being taken on trust.</para>
        ///
        /// <para><b>Not the rev counter, and that is not an oversight.</b> Its face is built from the
        /// car — full scale off the redline, the numbers written from that, the red zone at the real
        /// redline — and there is no car in this scene. A tacho with no marks in a frame with no engine
        /// is honest; laying one out here would mean choosing a redline, and a picture that invents its
        /// subject is worse than one that admits it has none.</para>
        /// </summary>
        private static void LayOutTheDials(Canvas canvas)
        {
            FuelGauge[] fuel = canvas.GetComponentsInChildren<FuelGauge>(true);
            for (int i = 0; i < fuel.Length; i++)
            {
                fuel[i].LayOutFace();
            }

            BoostGauge[] boost = canvas.GetComponentsInChildren<BoostGauge>(true);
            for (int i = 0; i < boost.Length; i++)
            {
                boost[i].LayOutFace();
            }
        }

        /// <summary>
        /// Gives the minimap something to draw.
        ///
        /// <para><c>Minimap</c> reads the car every frame, and there is no car and no frame here — the
        /// widget would otherwise photograph as an empty disc, which is exactly the fault this picture
        /// exists to rule out. The pass is the view worth checking: it is the tightest geometry in the
        /// world and the one the driver reads at speed.</para>
        /// </summary>
        private static void AimTheMinimap(Canvas canvas)
        {
            MapGraphic[] graphics = canvas.GetComponentsInChildren<MapGraphic>(true);

            for (int i = 0; i < graphics.Length; i++)
            {
                MapGraphic graphic = graphics[i];

                if (graphic.Map == null)
                {
                    Debug.LogWarning($"[Horizon] '{graphic.name}' has no world map. "
                                     + "Run Rebuild Prototype Scene.");
                    continue;
                }

                // The minimap's own rect is 300 units; the map page's fills the screen. Only the small
                // one is on screen while driving.
                var rect = (RectTransform)graphic.transform;
                if (rect.rect.width > 400f)
                {
                    continue;
                }

                // Span and forward bias both taken from the component that drives this widget in the
                // game rather than typed again here — a preview with its own copy of either is a
                // preview of a HUD nobody ships. The car sprite is fixed geometry below the middle, so
                // the view has to run ahead by the same amount or the marker sits beside the road.
                var minimap = rect.GetComponentInParent<Minimap>();
                float across = minimap != null ? minimap.MetresAcross : 440f;
                float metres = across / Mathf.Max(1f, rect.rect.width);

                Vector2 centre = Hairpins(graphic);
                float radians = 35f * Mathf.Deg2Rad;
                var ahead = new Vector2(Mathf.Sin(radians), Mathf.Cos(radians));

                graphic.SetView(
                    centre + ahead * (rect.rect.height * 0.5f * Minimap.ForwardBias * metres),
                    metres,
                    35f);
            }
        }

        /// <summary>Somewhere on the pass, taken from the map rather than typed.</summary>
        private static Vector2 Hairpins(MapGraphic graphic)
        {
            WorldMap map = graphic.Map;

            for (int line = 0; line < map.LineCount; line++)
            {
                if (map.KindOf(line) != MapLineKind.Trunk)
                {
                    continue;
                }

                int from = map.LineStartAt(line);
                int to = map.LineEndAt(line);

                return map.PointAt(Mathf.Clamp(from + (to - from) * 42 / 100, from, to - 1));
            }

            return map.PlanCentre;
        }
    }
}

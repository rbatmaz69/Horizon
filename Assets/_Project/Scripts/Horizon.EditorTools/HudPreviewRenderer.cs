using System.Collections.Generic;
using System.IO;
using Horizon.Atmosphere;
using Horizon.Career;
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
                Take(camera, directory, "Driving");

                // Half, because a full one says nothing about what is under it.
                ShowTheFade(canvas, 0.5f);
                Take(camera, directory, "Fade");
                ShowTheFade(canvas, 0f);
                Restore();

                ShowTheMap(canvas);
                Take(camera, directory, "Map");
                Restore();

                CareerBook.Use(SampleCareer());
                CaptureRace(canvas, camera, directory);
                Page(canvas, camera, directory, "MultiplayerPanel", "Multiplayer");
                FillRoom(canvas);
                Page(canvas, camera, directory, "RoomPanel", "Room");
                Say(canvas, UiLanguage.German);
                FillRoom(canvas);
                Page(canvas, camera, directory, "RoomPanel", "Room_German");
                Say(canvas, UiLanguage.English);
                Page(canvas, camera, directory, "PhotoPanel", "Photo");
                CaptureJourney(canvas, camera, directory);
                CaptureOverTheWorld(canvas, camera, directory);

                Debug.Log($"[Horizon] HUD preview written to {directory}: HudPreview_*.png");
            }
            finally
            {
                CareerBook.Use(null);
                Say(canvas, UiLanguage.English);
                canvas.renderMode = wasMode;
                canvas.worldCamera = wasCamera;

                Restore();
                Object.DestroyImmediate(cameraObject);
            }
        }

        /// <summary>A career about a third of the way up, so that every state a page can be in is in the picture.</summary>
        private static CareerState SampleCareer()
        {
            var state = new CareerState();
            CareerRules.Begin(state, CarCatalog.Starters[0]);
            state.Reputation = LevelCurve.TotalAt(10) + 700;
            state.LevelShown = 10;
            state.Credits = 18450;
            int bits = 0;
            foreach (EventSpec spec in EventCatalog.All)
            {
                if (spec.Chapter == 1 || spec.Chapter == 2 && spec.Level < 10)
                {
                    state.Stars[spec.Id] = bits % 3 == 0 ? 7 : bits % 3 == 1 ? 3 : 2;
                    bits++;
                }
            }

            state.Best["c2.harbour"] = 163.4f;
            state.Current.Bought[(int)PartKind.Engine] = 1;
            state.Current.Fitted[(int)PartKind.Engine] = 1;
            state.Current.Bought[(int)PartKind.Tyres] = state.Current.Fitted[(int)PartKind.Tyres] = 1;
            state.UniqueParts.Add((int)PartKind.Tyres);
            return state;
        }

        private static void RefreshHeaders(Canvas canvas)
        {
            foreach (CareerHeader header in canvas.GetComponentsInChildren<CareerHeader>(true))
            {
                header.Show();
            }
        }

        private static void CaptureCareer(Canvas canvas, Camera camera, string directory, string suffix)
        {
            RefreshHeaders(canvas);
            EventsScreen events = canvas.GetComponentInChildren<EventsScreen>(true);
            ShowMenuPage(canvas, "EventsPanel");
            events.Select(EventCatalog.Find("c2.coast"));
            Take(camera, directory, "Events" + suffix);
            events.Select(EventCatalog.BossOf(2));
            Take(camera, directory, "EventsBoss" + suffix);
            Restore();
            ShowMenuPage(canvas, "LadderPanel");
            canvas.GetComponentInChildren<LadderScreen>(true).Show();
            Take(camera, directory, "Ladder" + suffix);
            Restore();
            ShowMenuPage(canvas, "ResultPanel");
            canvas.GetComponentInChildren<ResultScreen>(true).Show(SampleReport());
            Take(camera, directory, "Result" + suffix);
            Restore();
            Page(canvas, camera, directory, "RacePausedPanel", "RacePaused" + suffix);
        }

        private static RaceReport SampleReport()
        {
            var report = new RaceReport
            {
                Event = EventCatalog.Find("c2.harbour"),
                Result = new RaceResult { Finished = true, Place = 1, Field = 6, Seconds = 161.2f, BonusMet = true },
                StarsBefore = 1, StarsNow = 7, LevelBefore = 9, NewBest = true,
            };
            report.Pay.Add(new PayLine("Result", 400, 1580));
            report.Pay.Add(new PayLine("First win", 200, 790));
            report.Pay.Add(new PayLine("New stars", 200, 630));
            string[] names = { "Driver", "Clara", "Emre", "Theo", "Vera", "Otto" };
            for (int i = 0; i < names.Length; i++)
            {
                report.Board.Add((names[i], LapTimer.Format(161.2f + i * 1.7f), i == 0));
            }

            return report;
        }

        private static void CaptureRace(Canvas canvas, Camera camera, string directory)
        {
            RaceHud race = canvas.GetComponentInChildren<RaceHud>(true);
            race.Pretend("Wrong way");
            Take(camera, directory, "Race");
            race.StopPretending();
            FreeHud free = canvas.GetComponentInChildren<FreeHud>(true);
            free.Pose(UiText.Of("Summit swing"), "3.450", UiText.Of("Next star") + "  5.600", 3, false, null);
            Take(camera, directory, "Challenge");
            free.Pose("Mira", "+215 m", UiText.Of("400 m in front wins"), 0, true, UiText.Of("Challenge"));
            Take(camera, directory, "Duel");
            free.Pose(string.Empty, string.Empty, string.Empty, 0, false, null);
            free.transform.GetChild(0).gameObject.SetActive(false);
        }

        private static void Take(Camera camera, string directory, string name)
        {
            Canvas.ForceUpdateCanvases();
            MapPreviewRenderer.Shoot(
                camera, Width, Height, Path.Combine(directory, $"HudPreview_{name}.png"), Msaa);
        }

        /// <summary>A race that is on, in the longest words there are: nobody is in a room at edit time.</summary>
        private static void FillRoom(Canvas canvas)
        {
            var screen = new SerializedObject(canvas.GetComponentInChildren<MultiplayerScreen>(true));
            void Write(string field, string text) =>
                ((UnityEngine.UI.Text)screen.FindProperty(field).objectReferenceValue).text = text;

            Write("roomStatus", UiText.Of("In a game.  {0} of {1}.").Replace("{0}", "8").Replace("{1}", "8"));
            Write("raceTitle", UiText.Of("The race is on"));
            Write("raceDetail", "2 × 4.0 km  ·  8.0 km");
            Write("raceNote", UiText.Of("Faster cars are held to the class. The others are ghosts: you can drive through them."));
            Write("raceStartLabel", UiText.Of("Waiting for somebody to join"));
            string[] values = { UiText.Of("From Talheim to Hochstadt"), "2", "A", "22:00", UiText.Of("Overcast"), UiText.Of("Light traffic") };
            SerializedProperty shown = screen.FindProperty("raceValues");
            for (int i = 0; i < values.Length; i++)
            {
                ((UnityEngine.UI.Text)shown.GetArrayElementAtIndex(i).objectReferenceValue).text = values[i];
            }

            SerializedProperty rows = screen.FindProperty("playerRows");
            SerializedProperty labels = screen.FindProperty("playerLabels");
            for (int i = 0; i < rows.arraySize; i++)
            {
                ((Component)rows.GetArrayElementAtIndex(i).objectReferenceValue).gameObject.SetActive(true);
                ((UnityEngine.UI.Text)labels.GetArrayElementAtIndex(i).objectReferenceValue).text =
                    $"{i + 1}   Sechzehn Zeichen  ·  {(i < 6 ? $"3:4{i}.27" : UiText.Of("not home in time"))}";
            }
        }

        private static void Page(Canvas canvas, Camera camera, string directory, string panel, string name)
        {
            ShowMenuPage(canvas, panel);
            Take(camera, directory, name);
            Restore();
        }

        private static void Say(Canvas canvas, UiLanguage language)
        {
            UiText.Use(language);
            canvas.GetComponent<UiLocalizer>()?.Apply();
        }

        /// <summary>
        /// The pages whose whole design is what shows through them: the start screen, the garage and the ones
        /// opened over a stopped drive.
        ///
        /// <para>The canvas is composited after the post stack in the game, so the picture behind it is taken
        /// first, with the stack, and then laid under the canvas as an image. One camera drawing both would
        /// grade the menu along with the world.</para>
        /// </summary>
        private static void CaptureOverTheWorld(Canvas canvas, Camera camera, string directory)
        {
            Scene world = SceneManager.GetSceneByPath(WorldScenePath);
            bool openedHere = !world.isLoaded;

            if (openedHere)
            {
                world = EditorSceneManager.OpenScene(WorldScenePath, OpenSceneMode.Additive);
            }

            var showcase = Object.FindFirstObjectByType<PhotoMode>(FindObjectsInactive.Include);
            var vehicle = PlayerVehicle.Find(FindObjectsInactive.Include);
            var stage = Object.FindFirstObjectByType<GarageStage>(FindObjectsInactive.Include);
            var clock = Object.FindFirstObjectByType<TimeOfDayController>(FindObjectsInactive.Include);
            var start = canvas.GetComponent<StartScreen>();

            // A copy, because choosing a body on the saved car would leave the scene changed.
            GameObject stand = vehicle != null ? Object.Instantiate(vehicle.gameObject) : null;
            var bodies = stand != null ? stand.GetComponent<VehicleBodySet>() : null;
            bodies?.SelectAppearance(0, 0);
            if (stand != null)
            {
                stand.SetActive(false);
            }


            var eyeObject = new GameObject("HudPreviewEye");
            Texture2D behind = null;
            GameObject sheet = null;

            try
            {
                if (showcase == null || vehicle == null || stage == null || clock == null || bodies == null)
                {
                    Debug.LogWarning("[Horizon] No car, stage or clock in the scenes, so the menu was not "
                                     + "photographed over the world.");
                    return;
                }

                Camera eye = eyeObject.AddComponent<Camera>();
                eye.enabled = false;
                eye.nearClipPlane = 0.3f;
                eye.farClipPlane = Mathf.Max(900f, BackdropBuilder.MinimumFarPlane);

                start.ShowFor(bodies);
                RefreshHeaders(canvas);

                showcase.ShowcaseAt(eye, vehicle.transform, vehicle.transform.eulerAngles.y + 55f);
                behind = Behind(eye, directory, canvas, out sheet);
                Page(canvas, camera, directory, "StartPanel", "Start");
                Page(canvas, camera, directory, "TripPanel", "Trip");
                Page(canvas, camera, directory, "PausedPanel", "Paused");
                SetSlider(canvas, "Master", 0.85f);
                SetSlider(canvas, "Vehicle", 0.4f);
                SetSlider(canvas, "Interface", 0.65f);
                SetSlider(canvas, "Music", 0.55f);
                Tabbed(canvas, camera, directory, "SettingsPanel", "Controls", "Display", "Seat", "Sound");
                CaptureHands(canvas, camera, directory);

                CaptureCareer(canvas, camera, directory, string.Empty);
                Say(canvas, UiLanguage.German);
                CaptureCareer(canvas, camera, directory, "_German");
                RefreshHeaders(canvas);
                Page(canvas, camera, directory, "StartPanel", "Start_German");
                Page(canvas, camera, directory, "PausedPanel", "Paused_German");
                Tabbed(canvas, camera, directory, "SettingsPanel", "Controls_German", "Display_German");
                Say(canvas, UiLanguage.English);

                var traffic = Object.FindFirstObjectByType<TrafficDirector>(FindObjectsInactive.Include);
                bool way = MapRoute.Find(traffic != null ? traffic.Network : null, vehicle.transform.position,
                    vehicle.transform.forward, new Vector2(11247f, 4456f));
                Debug.Log($"[Horizon] Way from the start to Yalikoy: {way}, {MapRoute.Points.Count} points, "
                          + $"{MapRoute.Metres / 1000f:0.0} km.");
                ShowTheMap(canvas);
                canvas.GetComponentInChildren<MapScreen>(true).Fit();
                Take(camera, directory, "MapRaces");
                Restore();
                MapRoute.Clear();

                Object.DestroyImmediate(sheet);
                Object.DestroyImmediate(behind);

                stage.gameObject.SetActive(true);
                Backdrop.SetShown(false);
                clock.Studio = true;
                stage.Show(bodies);
                stage.Place(eye);
                behind = Behind(eye, directory, canvas, out sheet);
                Tabbed(canvas, camera, directory, "GaragePanel", "Garage", "Paint", "Wheels", "Seats");
                CareerState career = CareerBook.State;
                canvas.GetComponentInChildren<TuningScreen>(true).Show(career, career.Current, bodies.ConfigOf(career.Driving));
                Tabbed(canvas, camera, directory, "TuningPanel", "Tuning", "Setup");
                LookScreen looks = canvas.GetComponentInChildren<LookScreen>(true);
                looks.ShowKind(career, career.Current, 3);
                Tabbed(canvas, camera, directory, "LookPanel", "LookBody");
                looks.ShowKind(career, career.Current, 9);
                Tabbed(canvas, camera, directory, "LookPanel", string.Empty, "LookPaint", "LookExtras");
                canvas.GetComponentInChildren<StarterScreen>(true).Show();
                Page(canvas, camera, directory, "StarterPanel", "Starter");
            }
            finally
            {
                Restore();
                if (sheet != null)
                {
                    Object.DestroyImmediate(sheet);
                }

                if (behind != null)
                {
                    Object.DestroyImmediate(behind);
                }

                if (stage != null)
                {
                    stage.Clear();
                    stage.gameObject.SetActive(false);
                }

                if (clock != null)
                {
                    clock.Studio = false;
                }

                Backdrop.SetShown(true);
Object.DestroyImmediate(eyeObject);
                Object.DestroyImmediate(stand);
                if (openedHere)
                {
                    EditorSceneManager.CloseScene(world, true);
                }
            }
        }

        private static Texture2D Behind(Camera eye, string directory, Canvas canvas, out GameObject sheet)
        {
            string path = Path.Combine(directory, "HudPreview_Behind.png");
            PreviewCapture.Shoot(eye, Width, Height, path);
            var picture = new Texture2D(2, 2);
            picture.LoadImage(File.ReadAllBytes(path));
            File.Delete(path);

            sheet = new GameObject("PreviewBehind", typeof(RectTransform));
            sheet.transform.SetParent(canvas.transform, false);
            TouchUiSetup.Stretch((RectTransform)sheet.transform);
            sheet.AddComponent<RawImage>().texture = picture;
            sheet.transform.SetAsFirstSibling();
            return picture;
        }

        /// <summary>One picture a tab. The page is left on the tab it opens on.</summary>
        private static void Tabbed(
            Canvas canvas, Camera camera, string directory, string panel, params string[] names)
        {
            MenuTabs tabs = null;
            foreach (MenuTabs found in canvas.GetComponentsInChildren<MenuTabs>(true))
            {
                if (found.transform.parent.name == panel)
                {
                    tabs = found;
                }
            }

            for (int i = 0; i < names.Length; i++)
            {
                if (names[i].Length == 0)
                {
                    continue;
                }

                ShowMenuPage(canvas, panel);
                tabs?.Show(i);
                Take(camera, directory, names[i]);
                Restore();
            }

            tabs?.Show(0);
        }

        /// <summary>The controls for the other hand, the page that moves them, and a hint over the drive.</summary>
        private static void CaptureHands(Canvas canvas, Camera camera, string directory)
        {
            HudLayout layout = canvas.GetComponentInChildren<HudLayout>(true);
            if (layout == null)
            {
                return;
            }

            bool was = PlayerChoices.LeftHanded;
            PlayerChoices.LeftHanded = true;
            layout.Apply();
            AimTheMinimap(canvas);
            LayOutTheDials(canvas);
            ShowOneScheme(canvas);
            ShowByName(canvas, "DriveHint");
            foreach (Text text in canvas.GetComponentsInChildren<Text>(true))
            {
                if (text.transform.parent.name == "Text" && text.transform.parent.parent.name == "DriveHint")
                {
                    text.text = "The lever is the handbrake. It lets the back slide round a bend.";
                }
            }

            Take(camera, directory, "LeftHanded");
            Restore();

            PlayerChoices.LeftHanded = was;
            layout.Apply();
            ShowOneScheme(canvas);
            ShowByName(canvas, "LayoutPanel");
            Take(camera, directory, "Layout");
            Restore();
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
                for (int i = 0; i < map.StopCount; i++)
                {
                    if (i % 3 == 0)
                    {
                        PlayerChoices.SeedVisited(map.StopKeyOf(i));
                    }
                }

                for (int i = 0; i < ScenicDrives.All.Length; i += 3)
                {
                    PlayerChoices.SeedVisited(ScenicDrives.All[i].Key);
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

                Restore();
                Tabbed(canvas, camera, directory, "JourneyPanel", "Journey", "Drives", "Tasks", "Album", "Records");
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
            Hide(canvas, "ViewButtons");
            Hide(canvas, "Nitro");
            Hide(canvas, "Instruments");
            Hide(canvas, "MinimapRim");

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
            Hide(canvas, "ViewButtons");
            Hide(canvas, "Nitro");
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

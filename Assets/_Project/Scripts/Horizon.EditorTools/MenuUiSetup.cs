using System.Collections.Generic;
using Horizon.Game;
using Horizon.Input;
using Horizon.Net;
using Horizon.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Horizon.EditorTools
{
    /// <summary>
    /// Builds every menu page: the start screen, the garage, the paint shop, the places, the
    /// conditions, the controls, the quality setting and the pause menu.
    ///
    /// <para><b>Pages are registered in order and the order is checked.</b> Which page a button opens is
    /// baked into its saved UnityEvent as a bare integer (see <c>MenuPage</c>), so <see cref="Register"/>
    /// asserts that the array <c>MenuPanels</c> holds and that enum agree.</para>
    ///
    /// <para><b>A page is a column down the left edge and the world to the right of it.</b> Its title stands in
    /// the same place on every page and so does the way back, which is why the column hangs from the top and
    /// Back is not part of it. Nothing inside a column carries a coordinate.</para>
    /// </summary>
    public static partial class MenuUiSetup
    {
        private const string SpriteFolder = "Assets/_Project/Art/UI";

        /// <summary>Width of the column every page is written in.</summary>
        private const float ColumnWidth = 720f;

        private const float ColumnLeft = 70f;
        private const float ColumnTop = 48f;

        /// <summary>What is left for a column between its top and the Back button.</summary>
        private const float ColumnHeight = 880f;

        private const float CarRowHeight = 100f;
        private const float TightRow = 60f;
        private const float SettingRow = 70f;

        /// <summary>
        /// Builds the whole menu and wires it. Returns the components the scene builder still has to
        /// finish off — the spawn table, the quality levels and the bootstrap references.
        /// </summary>
        public static TouchUiSetup.UiParts Build(
            Canvas canvas,
            RectTransform safe,
            Sprite box,
            DriveInputRouter router,
            TouchControlsHud hud,
            HudLayout layout,
            GarageStage stage,
            GameObject pauseButton,
            Button minimapButton,
            IReadOnlyList<string> spawnNames,
            WorldMap map)
        {
            var panelList = new List<GameObject>();
            BackButtons.Clear();
            Sprite arrow = HorizonAssetUtility.LoadOrCreateGlyphSprite($"{SpriteFolder}/UI_Right.png", "right");

            Image dip = BuildDip(canvas);
            PauseMenu menu = canvas.gameObject.AddComponent<PauseMenu>();
            MenuPanels panels = canvas.gameObject.AddComponent<MenuPanels>();
            StartScreen start = canvas.gameObject.AddComponent<StartScreen>();
            UpdateScreen updates = canvas.gameObject.AddComponent<UpdateScreen>();
            MultiplayerScreen together = canvas.gameObject.AddComponent<MultiplayerScreen>();
            RaceDirector race = canvas.gameObject.AddComponent<RaceDirector>();
            DriveHints hints = BuildHints(canvas, safe, box, router, start);

            StartPage startPage = BuildStartPage(safe, box);
            Register(panelList, MenuPage.Start, startPage.Panel);
            GaragePage garage = BuildGaragePage(safe, box, stage, start);
            Register(panelList, MenuPage.Garage, garage.Panel);
            TripPage trip = BuildTripPage(safe, box, spawnNames);
            Register(panelList, MenuPage.Trip, trip.Panel);
            SettingsPage settings = BuildSettingsPage(safe, box);
            Register(panelList, MenuPage.Settings, settings.Panel);
            PausedPage paused = BuildPausedPage(safe, box);
            Register(panelList, MenuPage.Paused, paused.Panel);
            UpdatePage update = BuildUpdatePage(safe, box);
            Register(panelList, MenuPage.Update, update.Panel);
            MapPage mapPage = BuildMapPage(safe, box, map);
            Register(panelList, MenuPage.Map, mapPage.Panel);
            MultiplayerPage multiplayer = BuildMultiplayerPage(safe, box);
            Register(panelList, MenuPage.Multiplayer, multiplayer.Panel);
            RoomPage room = BuildRoomPage(safe, box);
            Register(panelList, MenuPage.Room, room.Panel);
            PhotoPage photo = BuildPhotoPage(safe, box, map);
            Register(panelList, MenuPage.Photo, photo.Panel);
            JourneyPage journey = BuildJourneyPage(safe, box, arrow, map);
            Register(panelList, MenuPage.Journey, journey.Panel);
            LayoutPage arrange = BuildLayoutPage(safe, box, layout, hud);
            Register(panelList, MenuPage.Layout, arrange.Panel);

            StarterScreen starter = BuildStarterPage(safe, box, stage, start, panels, panelList);
            BuildLadderPage(safe, box, panels, panelList);
            EventsScreen events = BuildEventsPage(safe, box, panels, panelList);
            Wire(starter, ("events", events));
            Wire(mapPage.Screen, ("events", events));
            BuildResultPage(safe, box, events, panels, panelList);
            BuildRacePausedPage(safe, box, menu, race, panelList);
            BuildTuningPage(safe, box, stage, start, panels, panelList);
            BuildLookPage(safe, box, stage, start, panels, panelList);
            RaceHudSetup.Build(safe, box, race, safe.Find("ViewButtons").Find("Signals").gameObject);
            FreeHudSetup.Build(safe, box, Star, hud, menu, panels, events);

            HorizonAssetUtility.Configure(panels, serialized =>
                HorizonAssetUtility.SetObjectArray(serialized, "panels", panelList.ToArray()));
            ValidatePageHeights(panelList);

            HorizonAssetUtility.Configure(menu, serialized =>
            {
                serialized.FindProperty("router").objectReferenceValue = router;
                serialized.FindProperty("hud").objectReferenceValue = hud;
                serialized.FindProperty("layout").objectReferenceValue = layout;
                serialized.FindProperty("panels").objectReferenceValue = panels;
                serialized.FindProperty("pauseButton").objectReferenceValue = pauseButton;
                serialized.FindProperty("startScreen").objectReferenceValue = start;
                serialized.FindProperty("steeringLabel").objectReferenceValue = settings.SteeringValue;
                serialized.FindProperty("pedalLabel").objectReferenceValue = settings.PedalValue;
                serialized.FindProperty("leftHandedLabel").objectReferenceValue = settings.LeftHandedValue;
                serialized.FindProperty("quietHudLabel").objectReferenceValue = settings.QuietValue;
                serialized.FindProperty("languageLabel").objectReferenceValue = settings.LanguageValue;
                serialized.FindProperty("driftHelpLabel").objectReferenceValue = settings.DriftValue;
                serialized.FindProperty("gearboxLabel").objectReferenceValue = settings.GearsValue;
                serialized.FindProperty("raceMusicLabel").objectReferenceValue = settings.RaceMusicValue;
                serialized.FindProperty("hapticsLabel").objectReferenceValue = settings.HapticsValue;
                serialized.FindProperty("ghostLabel").objectReferenceValue = settings.GhostValue;
                serialized.FindProperty("frameRateLabel").objectReferenceValue = settings.FrameRateValue;
                serialized.FindProperty("seatHeightSlider").objectReferenceValue = settings.SeatHeight;
                serialized.FindProperty("seatLensSlider").objectReferenceValue = settings.SeatLens;
                serialized.FindProperty("sensitivitySlider").objectReferenceValue = settings.Sensitivity;
                serialized.FindProperty("recalibrateButton").objectReferenceValue = settings.Recalibrate.gameObject;
                serialized.FindProperty("masterVolumeSlider").objectReferenceValue = settings.Master;
                serialized.FindProperty("vehicleVolumeSlider").objectReferenceValue = settings.Vehicle;
                serialized.FindProperty("interfaceVolumeSlider").objectReferenceValue = settings.Interface;
                serialized.FindProperty("musicVolumeSlider").objectReferenceValue = settings.Music;
                serialized.FindProperty("timeSlider").objectReferenceValue = trip.TimeSlider;
                serialized.FindProperty("timeLabel").objectReferenceValue = trip.TimeLabel;
                serialized.FindProperty("weatherHeading").objectReferenceValue = trip.WeatherHeading;
                serialized.FindProperty("photo").objectReferenceValue = photo.Mode;
                HorizonAssetUtility.SetObjectArray(serialized, "weatherButtons", trip.Weather);
            });

            HorizonAssetUtility.Configure(start, serialized =>
            {
                serialized.FindProperty("pauseMenu").objectReferenceValue = menu;
                serialized.FindProperty("panels").objectReferenceValue = panels;
                serialized.FindProperty("showcase").objectReferenceValue = photo.Mode;
                serialized.FindProperty("garage").objectReferenceValue = garage.Screen;
                serialized.FindProperty("selectedTint").colorValue = TouchUiSetup.AccentTint;
                serialized.FindProperty("unselectedTint").colorValue = TouchUiSetup.MenuTint;
                HorizonAssetUtility.SetObjectArray(serialized, "carRows", Backgrounds(garage.Cars));
                HorizonAssetUtility.SetObjectArray(serialized, "paintSwatches", Backgrounds(garage.Swatches));
                HorizonAssetUtility.SetObjectArray(serialized, "cabinRows", Backgrounds(garage.Cabins));
                HorizonAssetUtility.SetObjectArray(serialized, "placeRows", Backgrounds(trip.Places));
                HorizonAssetUtility.SetObjectArray(serialized, "weatherRows", Backgrounds(trip.Weather));
                HorizonAssetUtility.SetObjectArray(serialized, "qualityRows", Backgrounds(settings.Quality));

                string[] paintNames = CarPaintPalette.Names;
                SerializedProperty names = serialized.FindProperty("paintNames");
                names.arraySize = paintNames.Length;
                for (int i = 0; i < paintNames.Length; i++)
                {
                    names.GetArrayElementAtIndex(i).stringValue = paintNames[i];
                }

                serialized.FindProperty("carLabel").objectReferenceValue = startPage.CarLabel;
                serialized.FindProperty("placeLabel").objectReferenceValue = startPage.PlaceLabel;
                serialized.FindProperty("paintLabel").objectReferenceValue = garage.PaintLabel;
            });

            HorizonAssetUtility.Configure(updates, serialized =>
            {
                serialized.FindProperty("summaryLabel").objectReferenceValue = startPage.UpdateLabel;
                serialized.FindProperty("statusLabel").objectReferenceValue = update.Status;
                serialized.FindProperty("notesLabel").objectReferenceValue = update.Notes;
                serialized.FindProperty("downloadButton").objectReferenceValue = update.Download;
                serialized.FindProperty("downloadLabel").objectReferenceValue = update.DownloadLabel;
            });

            HorizonAssetUtility.Configure(photo.Mode, serialized =>
                serialized.FindProperty("dip").objectReferenceValue = dip);

            WireStartPage(startPage, start, menu, panels, together, events);
            WireJourney(journey, menu, start, map, canvas);
            WireGarage(garage, start, panels);
            WireTrip(trip, start, menu, panels);
            WireSettings(settings, start, menu, panels, hints);
            WirePaused(paused, menu, panels, pauseButton, together, events);
            WireLayout(arrange, panels);
            BindBack(journey.Back, panels);
            Bind(photo.Shutter, photo.Mode, nameof(PhotoMode.Shoot));
            Bind(photo.Back, menu, nameof(PauseMenu.ClosePhoto));
            GoesBack(photo.Back);
            WireUpdate(update, updates, panels);
            WireMap(mapPage, menu, panels, minimapButton);
            WireMultiplayer(multiplayer, room, together, panels);

            // The session is a Bootstrap object and is wired by the scene builder.
            together.SetParts(
                null, panels, start, menu, multiplayer.Status, multiplayer.Name, multiplayer.Hosts,
                multiplayer.HostLabels, multiplayer.Address, room.Status, room.Name, room.Players,
                room.PlayerLabels);
            BuildSharedRaceCard(room.Panel, box, together);
            EditorUtility.SetDirty(together);

            ScreenFade fade = BuildFade(canvas);
            HorizonAssetUtility.Configure(menu, serialized =>
                serialized.FindProperty("fade").objectReferenceValue = fade);
            HorizonAssetUtility.Configure(start, serialized =>
                serialized.FindProperty("fade").objectReferenceValue = fade);

            race.SetParts(menu, panels, start, fade);
            EditorUtility.SetDirty(race);
            WireSounds(canvas, BuildAudio(canvas));
            BuildLocalizer(canvas, spawnNames);

            for (int i = 0; i < panelList.Count; i++)
            {
                panelList[i].SetActive(false);
            }

            return new TouchUiSetup.UiParts
            {
                Hud = hud,
                Menu = menu,
                Panels = panels,
                StartScreen = start,
                Multiplayer = together,
                Fade = fade,
            };
        }

        // ------------------------------------------------------------------ the column

        /// <summary>
        /// A page: the shade down the left of the screen, and the column written on it. Returns the column; the page
        /// itself is its parent, and that is what <see cref="Register"/> takes.
        /// </summary>
        private static RectTransform Page(RectTransform parent, string name, string title)
        {
            var root = new GameObject(name, typeof(RectTransform));
            root.transform.SetParent(parent, false);
            var rect = (RectTransform)root.transform;
            TouchUiSetup.Stretch(rect);

            // Past the safe area on every side, or a notch leaves a bright strip beside the shade.
            var shadeObject = new GameObject("Shade", typeof(RectTransform));
            shadeObject.transform.SetParent(rect, false);
            var shadeRect = (RectTransform)shadeObject.transform;
            TouchUiSetup.Stretch(shadeRect);
            shadeRect.offsetMin = new Vector2(-240f, -120f);
            shadeRect.offsetMax = new Vector2(240f, 120f);
            GradientGraphic shade = shadeObject.AddComponent<GradientGraphic>();
            Color tint = TouchUiSetup.PanelTint;
            shade.color = new Color(tint.r, tint.g, tint.b, 0.93f);
            shade.Set(0.30f, false);

            var columnObject = new GameObject("Column", typeof(RectTransform));
            columnObject.transform.SetParent(rect, false);
            var column = (RectTransform)columnObject.transform;
            column.anchorMin = column.anchorMax = new Vector2(0f, 1f);
            column.pivot = new Vector2(0f, 1f);
            column.sizeDelta = new Vector2(ColumnWidth, 0f);
            column.anchoredPosition = new Vector2(ColumnLeft, -ColumnTop);
            Stack(columnObject, true);

            Text heading = TouchUiSetup.MenuLabel(column, title, 50, 64f);
            heading.font = TouchUiSetup.BoldFont();
            heading.color = TouchUiSetup.GlyphTint;
            return column;
        }

        /// <summary>Moves a scrolling list, which is handed out by its content, to the end of a column.</summary>
        private static void ToTheFoot(RectTransform column, RectTransform list)
        {
            Transform row = list;
            while (row.parent != column)
            {
                row = row.parent;
            }

            row.SetAsLastSibling();
        }

        private static void Gap(RectTransform parent, float height)
        {
            var go = new GameObject("Gap", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            TouchUiSetup.Row(go, height);
        }

        private static void Stack(GameObject go, bool fits)
        {
            var layout = go.AddComponent<VerticalLayoutGroup>();
            layout.spacing = TouchUiSetup.MenuRowSpacing;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            if (fits)
            {
                var fitter = go.AddComponent<ContentSizeFitter>();
                fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            }
        }

        /// <summary>The way back, in the bottom left corner of every page that has one.</summary>
        private static Button BackButton(RectTransform column, Sprite box, string caption = "Back")
        {
            RectTransform rect = TouchUiSetup.Panel(column.parent, "Back", box, TouchUiSetup.MenuTint,
                Vector2.zero, Vector2.zero, new Vector2(260f, 80f), new Vector2(ColumnLeft + 130f, 88f));
            TouchUiSetup.Label(rect, caption, 30);
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            return button;
        }

        /// <summary>A second button at the foot of the page, right of the way back.</summary>
        private static Button Beside(RectTransform column, Sprite box, string name, string caption, int half = -1)
        {
            float width = half < 0 ? 446f : 216f;
            RectTransform rect = TouchUiSetup.Panel(column.parent, name, box, TouchUiSetup.MenuTint, Vector2.zero, Vector2.zero,
                new Vector2(width, 80f), new Vector2(ColumnLeft + 274f + width * 0.5f + (half > 0 ? 230f : 0f), 88f));
            Text text = TouchUiSetup.Label(rect, caption, 28);
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 17;
            text.resizeTextMaxSize = 28;
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            return button;
        }

        /// <summary>Tabs, and one stack of rows for each. The first is the one a page opens on.</summary>
        private static RectTransform[] Tabs(RectTransform column, Sprite box, params string[] captions)
        {
            var pairs = new string[captions.Length * 2];
            for (int i = 0; i < captions.Length; i++)
            {
                pairs[i * 2] = "Tab" + captions[i];
                pairs[i * 2 + 1] = captions[i];
            }

            Gap(column, 2f);
            Button[] buttons = ButtonRow(column, box, 64f, pairs);
            Gap(column, 2f);
            var contents = new RectTransform[captions.Length];
            var pages = new GameObject[captions.Length];
            for (int i = 0; i < captions.Length; i++)
            {
                pages[i] = new GameObject("Page" + captions[i], typeof(RectTransform));
                pages[i].transform.SetParent(column, false);
                Stack(pages[i], false);
                contents[i] = (RectTransform)pages[i].transform;
            }

            MenuTabs tabs = column.gameObject.AddComponent<MenuTabs>();
            tabs.SetParts(pages, Backgrounds(buttons), TouchUiSetup.AccentTint, TouchUiSetup.MenuTint);
            EditorUtility.SetDirty(tabs);
            for (int i = 0; i < buttons.Length; i++)
            {
                BindInt(buttons[i], tabs.Show, i);
            }

            return contents;
        }

        private static Image[] Backgrounds(Button[] buttons)
        {
            var images = new Image[buttons.Length];
            for (int i = 0; i < buttons.Length; i++)
            {
                images[i] = buttons[i].GetComponent<Image>();
            }

            return images;
        }

        private static Text Heading(RectTransform parent, string caption)
        {
            Text text = TouchUiSetup.MenuLabel(parent, caption, 26, 34f);
            text.color = new Color(1f, 1f, 1f, 0.66f);
            return text;
        }

        private sealed class JourneyPage
        {
            public RectTransform Panel;
            public JourneyScreen Screen;
            public Button[] Regions;
            public Button[] Drives;
            public Button[] Tasks;
            public Button Back;
        }

        /// <summary>How tall one viewpoint row is. Shorter than a menu row: nothing on it is pressed.</summary>
        private const float JourneyRowHeight = 42f;

        /// <summary>
        /// The journal. Regions and what is in them, the scenic drives, the photographs and the records; over all
        /// four stands how far it is to the next gift.
        /// </summary>
        private static JourneyPage BuildJourneyPage(RectTransform parent, Sprite box, Sprite arrow, WorldMap map)
        {
            var page = new JourneyPage();
            page.Panel = Page(parent, "JourneyPanel", "JOURNEY");

            Text heading = TouchUiSetup.MenuLabel(page.Panel, string.Empty, 28, 34f);
            heading.color = TouchUiSetup.GlyphTint;
            RectTransform track = TouchUiSetup.Panel(page.Panel, "Track", box, new Color(1f, 1f, 1f, 0.12f),
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 14f), Vector2.zero);
            track.GetComponent<Image>().raycastTarget = false;
            TouchUiSetup.Row(track.gameObject, 14f);
            RectTransform bar = TouchUiSetup.Panel(track, "Bar", box, TouchUiSetup.AccentTint,
                Vector2.zero, new Vector2(0.4f, 1f), Vector2.zero, Vector2.zero);
            bar.GetComponent<Image>().raycastTarget = false;
            Text next = Heading(page.Panel, string.Empty);

            RectTransform[] tabs = Tabs(page.Panel, box, "Regions", "Drives", "Tasks", "Photos", "Records");

            int regions = map != null ? map.RegionCount : 0;
            page.Regions = new Button[regions];
            var regionNames = new Text[regions];
            var regionCounts = new Text[regions];
            for (int from = 0; from < regions; from += 2)
            {
                RectTransform line = Line(tabs[0], $"Regions{from}", SettingRow);
                for (int i = from; i < Mathf.Min(from + 2, regions); i++)
                {
                    page.Regions[i] = SummaryRow(line, box, $"Region{i}", SettingRow, out regionCounts[i]);
                    regionNames[i] = page.Regions[i].GetComponentInChildren<Text>();
                    regionNames[i].text = string.Empty;
                    regionNames[i].fontSize = 25;
                    regionCounts[i].fontSize = 25;
                }

                if (from + 1 == regions)
                {
                    FillRow(line, box, 1);
                }
            }

            // What is in the chosen region, over the world and not in the column.
            RectTransform card = TouchUiSetup.Panel(tabs[0], "Card", box, TouchUiSetup.PanelTint,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(720f, 860f), Vector2.zero);
            card.pivot = new Vector2(0f, 1f);
            card.anchoredPosition = new Vector2(ColumnWidth + 90f, 250f);
            card.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            card.GetComponent<Image>().raycastTarget = false;
            var cardStack = card.gameObject.AddComponent<VerticalLayoutGroup>();
            cardStack.padding = new RectOffset(36, 36, 26, 26);
            cardStack.spacing = 8f;
            cardStack.childControlWidth = cardStack.childControlHeight = true;
            cardStack.childForceExpandWidth = true;
            cardStack.childForceExpandHeight = false;
            Text cardTitle = TouchUiSetup.MenuLabel(card, string.Empty, 38, 52f);
            cardTitle.font = TouchUiSetup.BoldFont();
            RawImage picture = PictureFrame(card, box, 365f, out Text empty);
            Text motif = TouchUiSetup.MenuLabel(card, string.Empty, 25, 40f);
            motif.color = new Color(1f, 1f, 1f, 0.8f);

            var marks = new Image[StopRows];
            var names = new Text[StopRows];
            for (int i = 0; i < StopRows; i++)
            {
                JourneyRow(card, arrow, $"Stop{i}", out marks[i], out names[i]);
                SetHeight(marks[i].transform.parent.gameObject, 36f);
            }

            int drives = ScenicDrives.All.Length;
            page.Drives = new Button[drives];
            var driveNames = new Text[drives];
            var driveWays = new Text[drives];
            var driveMarks = new Image[drives];
            JourneyCards(tabs[1], box, "Drive", DriveRowHeight, page.Drives, driveNames, driveWays, driveMarks);

            int tasks = DriveTasks.All.Length;
            page.Tasks = new Button[tasks];
            Heading(tabs[2], "No clock and no way to lose. Drag the list for more.");
            var taskNames = new Text[tasks];
            var taskWays = new Text[tasks];
            var taskMarks = new Image[tasks];
            JourneyCards(TouchUiSetup.ScrollList(tabs[2], "Tasks", (tasks + 1) / 2, DriveRowHeight), box, "Task",
                DriveRowHeight, page.Tasks, taskNames, taskWays, taskMarks);

            var pictures = new RawImage[regions];
            var pictureNames = new Text[regions];
            for (int from = 0; from < regions; from += 3)
            {
                RectTransform line = Line(tabs[3], $"Pictures{from}", PictureRowHeight);
                for (int i = from; i < from + 3; i++)
                {
                    if (i >= regions)
                    {
                        FillRow(line, box, 1);
                        continue;
                    }

                    pictures[i] = PictureFrame(line, box, PictureRowHeight, out Text caption);
                    pictureNames[i] = caption;
                    caption.text = string.Empty;
                    caption.fontSize = 21;
                    caption.alignment = TextAnchor.LowerCenter;
                    ((RectTransform)caption.transform).offsetMin = new Vector2(4f, 5f);
                    caption.gameObject.AddComponent<Outline>().effectColor = new Color(0.05f, 0.05f, 0.07f, 0.85f);
                }
            }

            var recordNames = new Text[RecordRows];
            var recordValues = new Text[RecordRows];
            for (int i = 0; i < RecordRows; i++)
            {
                ValueRow(tabs[4], $"Record{i}", out recordNames[i], out recordValues[i]);
            }

            page.Screen = page.Panel.gameObject.AddComponent<JourneyScreen>();
            HorizonAssetUtility.Configure(page.Screen, serialized =>
            {
                serialized.FindProperty("map").objectReferenceValue = map;
                serialized.FindProperty("tabs").objectReferenceValue = page.Panel.GetComponent<MenuTabs>();
                serialized.FindProperty("heading").objectReferenceValue = heading;
                serialized.FindProperty("bar").objectReferenceValue = bar;
                serialized.FindProperty("nextGift").objectReferenceValue = next;
                serialized.FindProperty("cardTitle").objectReferenceValue = cardTitle;
                serialized.FindProperty("cardPicture").objectReferenceValue = picture;
                serialized.FindProperty("cardEmpty").objectReferenceValue = empty;
                serialized.FindProperty("cardMotif").objectReferenceValue = motif;
                serialized.FindProperty("viewMark").objectReferenceValue = arrow;
                serialized.FindProperty("findMark").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/UI_Disc.png");
                serialized.FindProperty("chosenTint").colorValue = TouchUiSetup.AccentTint;
                serialized.FindProperty("otherTint").colorValue = TouchUiSetup.MenuTint;
                HorizonAssetUtility.SetObjectArray(serialized, "regionRows", Backgrounds(page.Regions));
                HorizonAssetUtility.SetObjectArray(serialized, "regionNames", regionNames);
                HorizonAssetUtility.SetObjectArray(serialized, "regionCounts", regionCounts);
                HorizonAssetUtility.SetObjectArray(serialized, "stopMarks", marks);
                HorizonAssetUtility.SetObjectArray(serialized, "stopNames", names);
                HorizonAssetUtility.SetObjectArray(serialized, "driveNames", driveNames);
                HorizonAssetUtility.SetObjectArray(serialized, "driveWays", driveWays);
                HorizonAssetUtility.SetObjectArray(serialized, "driveMarks", driveMarks);
                HorizonAssetUtility.SetObjectArray(serialized, "taskNames", taskNames);
                HorizonAssetUtility.SetObjectArray(serialized, "taskWays", taskWays);
                HorizonAssetUtility.SetObjectArray(serialized, "taskMarks", taskMarks);
                HorizonAssetUtility.SetObjectArray(serialized, "pictures", pictures);
                HorizonAssetUtility.SetObjectArray(serialized, "pictureNames", pictureNames);
                HorizonAssetUtility.SetObjectArray(serialized, "recordNames", recordNames);
                HorizonAssetUtility.SetObjectArray(serialized, "recordValues", recordValues);
            });

            page.Back = BackButton(page.Panel, box);
            return page;
        }

        /// <summary>The most stops any one region has, and one to spare.</summary>
        private const int StopRows = 8;

        private const int RecordRows = 9;
        private const float DriveRowHeight = 118f;
        private const float PictureRowHeight = 122f;

        /// <summary>A dark plate with a picture on it, and something to read while there is none.</summary>
        private static RawImage PictureFrame(RectTransform parent, Sprite box, float height, out Text empty)
        {
            RectTransform frame = TouchUiSetup.Panel(parent, "Picture", box, new Color(0f, 0f, 0f, 0.38f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            frame.GetComponent<Image>().raycastTarget = false;
            TouchUiSetup.Row(frame.gameObject, height);

            var go = new GameObject("Image", typeof(RectTransform));
            go.transform.SetParent(frame, false);
            TouchUiSetup.Stretch((RectTransform)go.transform);
            RawImage image = go.AddComponent<RawImage>();
            image.raycastTarget = false;
            image.enabled = false;

            empty = TouchUiSetup.Label(frame, "No picture yet", 25);
            empty.color = new Color(1f, 1f, 1f, 0.5f);
            return image;
        }

        /// <summary>Two to a row: a name, a line or two under it, and a disc that says whether it is done.</summary>
        private static void JourneyCards(RectTransform parent, Sprite box, string called, float height,
            Button[] cards, Text[] names, Text[] ways, Image[] marks)
        {
            for (int from = 0; from < cards.Length; from += 2)
            {
                RectTransform line = Line(parent, $"{called}s{from}", height);
                for (int i = from; i < Mathf.Min(from + 2, cards.Length); i++)
                {
                    cards[i] = TouchUiSetup.MenuButton(line, $"{called}{i}", box, string.Empty);
                    names[i] = cards[i].GetComponentInChildren<Text>();
                    names[i].fontSize = 25;
                    names[i].alignment = TextAnchor.UpperLeft;
                    var nameRect = (RectTransform)names[i].transform;
                    nameRect.offsetMin = new Vector2(20f, 0f);
                    nameRect.offsetMax = new Vector2(-34f, -12f);
                    ways[i] = TouchUiSetup.Label(
                        TouchUiSetup.StretchChild((RectTransform)cards[i].transform, "Way", 20f, 0f), string.Empty, 21);
                    ways[i].alignment = TextAnchor.LowerLeft;
                    ways[i].color = new Color(1f, 1f, 1f, 0.7f);
                    ((RectTransform)ways[i].transform.parent).offsetMin = new Vector2(20f, 10f);
                    RectTransform mark = TouchUiSetup.Panel(cards[i].transform, "Mark",
                        AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/UI_Disc.png"), Color.white,
                        Vector2.one, Vector2.one, new Vector2(16f, 16f), new Vector2(-20f, -22f));
                    marks[i] = mark.GetComponent<Image>();
                    marks[i].type = Image.Type.Simple;
                    marks[i].raycastTarget = false;
                }
            }
        }

        private static void WireJourney(
            JourneyPage page, PauseMenu menu, StartScreen start, WorldMap map, Canvas canvas)
        {
            ScenicDriveDirector director = canvas.gameObject.AddComponent<ScenicDriveDirector>();
            director.SetParts(map, menu, start);
            EditorUtility.SetDirty(director);

            LapGhost ghost = canvas.gameObject.AddComponent<LapGhost>();
            ghost.SetMaterial(PrototypeSetup.GhostMaterial());
            EditorUtility.SetDirty(ghost);

            for (int i = 0; i < page.Regions.Length; i++)
            {
                BindInt(page.Regions[i], page.Screen.SelectRegion, i);
            }

            for (int i = 0; i < page.Drives.Length; i++)
            {
                BindInt(page.Drives[i], director.Begin, i);
            }

            TaskDirector tasks = canvas.gameObject.AddComponent<TaskDirector>();
            tasks.SetParts(director);
            EditorUtility.SetDirty(tasks);
            for (int i = 0; i < page.Tasks.Length; i++)
            {
                BindInt(page.Tasks[i], tasks.Begin, i);
            }
        }

        /// <summary>
        /// One viewpoint: the map's own triangle, and the name beside it.
        ///
        /// <para>The same shape the map draws for a viewpoint, for the reason its key gives — a mark
        /// that is not the one on the map is a second symbol for one thing. Filled or dim rather than
        /// present or absent, because a place you have not been to is still a place, and a row with
        /// nothing on it reads as a fault.</para>
        /// </summary>
        private static void JourneyRow(
            RectTransform parent, Sprite arrow, string name, out Image mark, out Text label)
        {
            var rowObject = new GameObject(name, typeof(RectTransform));
            rowObject.transform.SetParent(parent, false);
            TouchUiSetup.Row(rowObject, JourneyRowHeight);

            var row = (RectTransform)rowObject.transform;

            RectTransform swatch = TouchUiSetup.Panel(row, "Mark", arrow, Color.white,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(20f, 20f),
                new Vector2(26f, 0f));

            swatch.localRotation = Quaternion.Euler(0f, 0f, 90f);

            mark = swatch.GetComponent<Image>();
            mark.type = Image.Type.Simple;
            mark.raycastTarget = false;

            label = TouchUiSetup.Label(
                TouchUiSetup.StretchChild(row, "Name", 62f, 0f), string.Empty, 24);
            label.alignment = TextAnchor.MiddleLeft;
        }

        /// <summary>
        /// A caption on the left and a number on the right. Not a button: nothing to press.
        ///
        /// <para>Hands back the <b>row</b> and not just its two labels, because the row is what has to
        /// be switched off when there is nothing to put in it. <c>TouchUiSetup.Label</c> parents a child
        /// of its own, so the obvious <c>label.transform.parent</c> is one level short of the row and
        /// hiding it leaves an empty forty-two units standing in the layout — which is exactly what the
        /// first version did, and what the first frame of this page showed as a gap above DRIVEN.</para>
        /// </summary>
        private static GameObject ValueRow(
            RectTransform parent, string name, out Text caption, out Text value)
        {
            var rowObject = new GameObject(name, typeof(RectTransform));
            rowObject.transform.SetParent(parent, false);
            TouchUiSetup.Row(rowObject, JourneyRowHeight);

            var row = (RectTransform)rowObject.transform;

            caption = TouchUiSetup.Label(
                TouchUiSetup.StretchChild(row, "Caption", 26f, 0f), string.Empty, 24);
            caption.alignment = TextAnchor.MiddleLeft;
            caption.color = new Color(1f, 1f, 1f, 0.82f);

            value = TouchUiSetup.Label(
                TouchUiSetup.StretchChild(row, "Value", 26f, 0f), string.Empty, 24);
            value.alignment = TextAnchor.MiddleRight;
            value.color = TouchUiSetup.AccentTint;

            return rowObject;
        }

        private sealed class MultiplayerPage
        {
            public RectTransform Panel;
            public Text Status;
            public InputField Name;
            public Button Host;
            public Button[] Hosts;
            public Text[] HostLabels;
            public InputField Address;
            public Button Join;
            public Button Back;
        }

        private sealed class RoomPage
        {
            public RectTransform Panel;
            public Text Status;
            public Button[] Players;
            public Text[] PlayerLabels;
            public Button Leave;
            public Button Back;
            public Button Drive;
            public InputField Name;
        }

        /// <summary>
        /// Hosting a game on this network, or joining one.
        ///
        /// <para><b>The discovered-host list is two rows tall and holds six.</b> That is the page-height
        /// budget rather than a guess about how many friends anybody has: a thousand units of usable
        /// canvas, ninety-two of padding and seven rows leaves 776 for the rows themselves, and a
        /// three-row list puts it 24 over. It scrolls, which is what <c>TouchUiSetup.ScrollList</c> is
        /// for and what the place page already does with ten.</para>
        ///
        /// <para><b>The typed address is not a fallback nobody finds.</b> Two things routinely stop a
        /// broadcast arriving — client isolation, which most routers and every public network have on,
        /// and Android's Wi-Fi power saving, which drops broadcast frames unless something holds a
        /// multicast lock — and in both cases the list stays empty with no error anywhere. A field
        /// beside the list is the only thing that turns "it does not work" into "type this in".</para>
        /// </summary>
        private static MultiplayerPage BuildMultiplayerPage(RectTransform parent, Sprite box)
        {
            var page = new MultiplayerPage();
            page.Panel = Page(parent, "MultiplayerPanel", "PLAY TOGETHER");

            // Two lines. Every state but the first says something about the network and something about
            // what to do next, and a row sized for one line would clip the second.
            page.Status = TouchUiSetup.MenuLabel(page.Panel, "Host a game, or join one.", 24, 56f);
            page.Status.color = new Color(1f, 1f, 1f, 0.72f);
            page.Status.horizontalOverflow = HorizontalWrapMode.Wrap;

            page.Name = TextField(page.Panel, box, "Name", "Your name");

            page.Host = TouchUiSetup.MenuButton(page.Panel, "Host", box, "Host a game");
            Accent(page.Host);

            RectTransform list = TouchUiSetup.ScrollList(page.Panel, "Hosts", 3);
            page.Hosts = new Button[FoundHostRows];
            page.HostLabels = new Text[FoundHostRows];

            for (int i = 0; i < FoundHostRows; i++)
            {
                page.Hosts[i] = TouchUiSetup.MenuButton(list, $"Host{i}", box, string.Empty);
                page.HostLabels[i] = page.Hosts[i].GetComponentInChildren<Text>();

                // Off until a host has actually been found, the way the full-screen map's own name
                // labels are. Left on, the preview came back showing two blank grey slabs where the
                // list is — which is what a player would see for the first second of every visit, and
                // reads as two broken buttons rather than as an empty list.
                page.Hosts[i].gameObject.SetActive(false);
            }

            page.Join = FieldWithButton(
                page.Panel, box, "Address", "or type an address", "Join", out page.Address);

            // Under everything that is always there, or an empty list is a hole in the middle of the page.
            Heading(page.Panel, "Games nearby");
            ToTheFoot(page.Panel, list);
            page.Back = BackButton(page.Panel, box);
            return page;
        }

        /// <summary>Six rows in the list, which scrolls. Seven guests can be in a room; six fit a list.</summary>
        private const int FoundHostRows = 6;

        /// <summary>
        /// Who is in the room.
        ///
        /// <para>Separate from the page above because the two together do not fit — see
        /// <c>MenuPage.Room</c>. The split is also the better menu: the way out of a room and the way
        /// into one are different questions, and a page that answered both would have half its rows
        /// greyed out at any moment.</para>
        /// </summary>
        private const float PlayerRowHeight = 48f;

        private static RoomPage BuildRoomPage(RectTransform parent, Sprite box)
        {
            var page = new RoomPage();
            page.Panel = Page(parent, "RoomPanel", "ROOM");

            page.Status = TouchUiSetup.MenuLabel(page.Panel, "Not in a game.", 24, 56f);
            page.Status.color = new Color(1f, 1f, 1f, 0.72f);
            page.Status.horizontalOverflow = HorizontalWrapMode.Wrap;

            // Low rows, because after a race this is the table and all eight have to be seen at once.
            RectTransform list = TouchUiSetup.ScrollList(page.Panel, "Players", 5);
            list.GetComponent<VerticalLayoutGroup>().spacing = 6f;
            page.Players = new Button[NetProtocol.MaxPeers];
            page.PlayerLabels = new Text[NetProtocol.MaxPeers];

            for (int i = 0; i < NetProtocol.MaxPeers; i++)
            {
                page.Players[i] = TouchUiSetup.MenuButton(list, $"Player{i}", box, string.Empty);
                page.PlayerLabels[i] = page.Players[i].GetComponentInChildren<Text>();

                // A row in this list names somebody; it does nothing when tapped. Left as a Button so
                // it is the same shape, the same height and the same tint as every other row in this
                // menu — a Text on a panel would be the one row on any page that looked different.
                page.Players[i].interactable = false;
                SetHeight(page.Players[i].gameObject, PlayerRowHeight);
                page.PlayerLabels[i].fontSize = 26;

                // And off until there is somebody to name. Same finding as the host list above.
                page.Players[i].gameObject.SetActive(false);
            }

            // Here as well as on the page before it, because once you are in a room that page is
            // unreachable — MultiplayerScreen.Open sends you straight here — and a nickname you cannot
            // change after joining is a nickname almost nobody sets, since the moment you want one is
            // when you see everybody else's. The two fields are kept in step by the screen.
            page.Name = TextField(page.Panel, box, "Name", "Your name");

            // The point of being in a room, and it is the accent button for that reason. It was not
            // here at first and the way out was Back and then Drive from the front page — two people
            // sat in a room they could both see and neither could start.
            Button[] ways = ButtonRow(page.Panel, box, TouchUiSetup.MenuRowHeight, "Drive", "Drive", "Leave", "Leave the game");
            page.Drive = ways[0];
            Accent(page.Drive);
            page.Leave = ways[1];
            Heading(page.Panel, "In this room");
            ToTheFoot(page.Panel, list);
            page.Back = BackButton(page.Panel, box);

            return page;
        }

        /// <summary>
        /// A one-row text field.
        ///
        /// <para>The first text entry anywhere in this project, and it is deliberately a plain uGUI
        /// <c>InputField</c> rather than anything cleverer: on Android that raises the system keyboard,
        /// which is the keyboard the player already knows how to use.</para>
        /// </summary>
        private static InputField TextField(
            RectTransform parent, Sprite box, string name, string placeholder)
        {
            RectTransform row = TouchUiSetup.Panel(
                parent, name, box, TouchUiSetup.MenuTint,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(560f, TouchUiSetup.MenuRowHeight), Vector2.zero);

            TouchUiSetup.Row(row.gameObject, TouchUiSetup.MenuRowHeight);
            return FillField(row, placeholder);
        }

        /// <summary>
        /// A text field with a button beside it, both on one row.
        ///
        /// <para>One row rather than two, and that is the page-height budget again: the field and its
        /// Join button as separate rows put the multiplayer page over the thousand units
        /// <c>ValidatePageHeights</c> allows.</para>
        /// </summary>
        private static Button FieldWithButton(
            RectTransform parent, Sprite box, string name, string placeholder, string caption,
            out InputField field)
        {
            var lineObject = new GameObject($"{name}Row", typeof(RectTransform));
            lineObject.transform.SetParent(parent, false);
            TouchUiSetup.Row(lineObject, TouchUiSetup.MenuRowHeight);

            var line = lineObject.AddComponent<HorizontalLayoutGroup>();
            line.spacing = 20f;
            line.childAlignment = TextAnchor.MiddleCenter;
            line.childControlWidth = true;
            line.childControlHeight = true;
            line.childForceExpandWidth = true;
            line.childForceExpandHeight = true;

            var row = (RectTransform)lineObject.transform;

            RectTransform fieldRect = TouchUiSetup.Panel(
                row, name, box, TouchUiSetup.MenuTint,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(360f, TouchUiSetup.MenuRowHeight), Vector2.zero);

            // Two to one in favour of the field: an address is fourteen characters and "Join" is four.
            var fieldElement = fieldRect.gameObject.AddComponent<LayoutElement>();
            fieldElement.flexibleWidth = 2f;

            field = FillField(fieldRect, placeholder);

            Button button = TouchUiSetup.MenuButton(row, $"{name}Go", box, caption);
            var buttonElement = button.gameObject.AddComponent<LayoutElement>();
            buttonElement.flexibleWidth = 1f;

            return button;
        }

        /// <summary>
        /// Puts the text, the placeholder and the caret of an <c>InputField</c> into a panel that
        /// already exists.
        ///
        /// <para>An <c>InputField</c> with no <c>textComponent</c> silently accepts input and draws
        /// none of it, which looks exactly like a field that is not receiving taps — so both children
        /// are built here rather than left to a caller to remember.</para>
        /// </summary>
        private static InputField FillField(RectTransform panel, string placeholder)
        {
            RectTransform textRect = TouchUiSetup.StretchChild(panel, "Text", 26f, 12f);
            Text text = TouchUiSetup.Label(textRect, string.Empty, 30);
            text.alignment = TextAnchor.MiddleLeft;
            text.supportRichText = false;

            RectTransform hintRect = TouchUiSetup.StretchChild(panel, "Placeholder", 26f, 12f);
            Text hint = TouchUiSetup.Label(hintRect, placeholder, 30);
            hint.alignment = TextAnchor.MiddleLeft;
            hint.color = new Color(1f, 1f, 1f, 0.40f);

            InputField field = panel.gameObject.AddComponent<InputField>();
            field.textComponent = text;
            field.placeholder = hint;
            field.lineType = InputField.LineType.SingleLine;
            field.targetGraphic = panel.GetComponent<Image>();

            return field;
        }

        /// <summary>
        /// Adds a page and checks it landed at the index its enum value says it should.
        ///
        /// <para>The one thing that cannot be allowed to drift silently. Every navigation button in this
        /// file bakes an integer into a saved event; if the array and the enum disagree by one, every
        /// button in the menu opens the page next to the one it names, and nothing anywhere reports an
        /// error.</para>
        /// </summary>
        /// <summary>
        /// Measures every page against the canvas it has to fit on, and says so.
        ///
        /// <para><b>The one thing about a menu that nothing else can see.</b> A page is as tall as its
        /// rows and the canvas is 1080 units, so a page grows past the screen the moment somebody adds
        /// the eighth thing to it — and what that looks like is not a broken layout but a page whose
        /// first and last rows are missing, on a screen with no scroll bar to suggest otherwise. The
        /// place page reached 1450 units at ten start points and the build reported a clean world.</para>
        ///
        /// <para>Against a margin rather than against 1080 exactly: the canvas scales to the screen, but
        /// a phone's safe area is inset from it, and a page that fits with nothing to spare on a
        /// reference canvas is a page that does not fit on a device with a notch.</para>
        /// </summary>
        private static void ValidatePageHeights(List<GameObject> panels)
        {
            float tallest = 0f;
            var tallestPage = MenuPage.Start;

            for (int i = 0; i < panels.Count; i++)
            {
                // The map, the photo page and the layout page have no column: they are the whole screen.
                Transform column = panels[i].transform.Find("Column");
                if (column == null)
                {
                    continue;
                }

                // Every tab in turn. They are never on together, so the page is as tall as its tallest.
                float height = 0f;
                MenuTabs tabs = column.GetComponent<MenuTabs>();
                for (int tab = 0; tab < (tabs != null ? tabs.Count : 1); tab++)
                {
                    tabs?.Show(tab);
                    LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)column);
                    height = Mathf.Max(height, ((RectTransform)column).rect.height);
                }

                tabs?.Show(0);

                if (height > tallest)
                {
                    tallest = height;
                    tallestPage = (MenuPage)i;
                }

                if (height > ColumnHeight)
                {
                    Debug.LogWarning(
                        $"[Horizon] Menu page '{(MenuPage)i}' is {height:0} units tall against the "
                        + $"{ColumnHeight:0} there are over its Back button. Its last rows will lie on it. Take "
                        + "rows out, or put the list part of it inside TouchUiSetup.ScrollList.");
                }
            }

            Debug.Log($"[Horizon] Menu: {panels.Count} pages, tallest is '{tallestPage}' at "
                      + $"{tallest:0} units of {ColumnHeight:0}.");
        }

        private sealed class PhotoPage
        {
            public RectTransform Panel;
            public PhotoMode Mode;
            public Button Shutter;
            public Button Back;
        }

        /// <summary>
        /// The photo page: a transparent drag surface over the whole screen, and a strip of controls
        /// down one side of it.
        ///
        /// <para><b>No background image, unlike every other page here.</b> The world <i>is</i> the page —
        /// a panel across the middle of it would hide the only thing anybody opened this to look at. The
        /// drag surface is a fully transparent <c>Image</c> rather than nothing at all, because uGUI
        /// delivers a drag to a <c>Graphic</c> and there has to be one to hit.</para>
        ///
        /// <para><b>The strip is anchored right and the surface is the first child</b>, which between
        /// them are the whole layout: uGUI raycasts front to back, so the buttons drawn after the
        /// surface win every touch that lands on one and the surface gets the rest.</para>
        /// </summary>
        private static PhotoPage BuildPhotoPage(RectTransform parent, Sprite box, WorldMap map)
        {
            var page = new PhotoPage();

            var panelObject = new GameObject("PhotoPanel", typeof(RectTransform));
            panelObject.transform.SetParent(parent, false);

            page.Panel = (RectTransform)panelObject.transform;
            TouchUiSetup.Stretch(page.Panel);

            // <b>On the canvas, not on the panel it belongs to.</b> MenuPanels switches a page off when
            // another is shown, and a MonoBehaviour on a disabled object stops being updated — so put
            // here, the start screen's slow orbit would never have run a single frame and the photo
            // page's would have started only when the page was opened. It is the same rule
            // BuildNoticeLine records for the same reason, and the preview tool found it: the frame that
            // photographs the start screen looks the component up and could not see it.
            Canvas owner = parent.GetComponentInParent<Canvas>();
            page.Mode = owner.gameObject.AddComponent<PhotoMode>();

            // Fully transparent and still a raycast target, which is the one combination that catches a
            // drag without putting a pane of colour over the subject.
            var surfaceObject = new GameObject("DragSurface", typeof(RectTransform));
            surfaceObject.transform.SetParent(page.Panel, false);
            TouchUiSetup.Stretch((RectTransform)surfaceObject.transform);

            Image surface = surfaceObject.AddComponent<Image>();
            surface.color = new Color(0f, 0f, 0f, 0f);
            surface.raycastTarget = true;

            PhotoDragArea drag = surfaceObject.AddComponent<PhotoDragArea>();
            drag.SetPhotoMode(page.Mode);
            EditorUtility.SetDirty(drag);

            RectTransform strip = TouchUiSetup.StackPanel(page.Panel, "PhotoControls", box, 480f);
            strip.anchorMin = new Vector2(1f, 0.5f);
            strip.anchorMax = new Vector2(1f, 0.5f);
            strip.pivot = new Vector2(1f, 0.5f);
            strip.anchoredPosition = new Vector2(-40f, 0f);

            TouchUiSetup.MenuLabel(strip, "PHOTO", 40, 54f);

            TouchUiSetup.MenuLabel(strip, "Distance", 24, 32f);
            Slider distance = TouchUiSetup.BuildTrackedSlider(strip, box, "Distance");
            distance.minValue = 3f;
            distance.maxValue = 22f;
            distance.value = 8f;

            TouchUiSetup.MenuLabel(strip, "Height", 24, 32f);
            Slider height = TouchUiSetup.BuildTrackedSlider(strip, box, "Height");
            height.minValue = -0.4f;
            height.maxValue = 6f;
            height.value = 1.4f;

            TouchUiSetup.MenuLabel(strip, "Lens", 24, 32f);
            Slider lens = TouchUiSetup.BuildTrackedSlider(strip, box, "Lens");

            // 24 to 80 degrees, which is a wide-angle to a short telephoto. Past 80 the car bends and
            // past 20 the horizon does; neither is a picture anybody wanted.
            lens.minValue = 24f;
            lens.maxValue = 80f;
            lens.value = 55f;

            TouchUiSetup.MenuLabel(strip, "Hour", 24, 32f);
            Text hour = TouchUiSetup.MenuLabel(strip, "--:--", 30, 38f);
            Slider clock = TouchUiSetup.BuildTrackedSlider(strip, box, "Hour");
            clock.minValue = 0f;
            clock.maxValue = 24f;
            clock.value = 18f;

            TouchUiSetup.MenuLabel(strip, "Blur behind the car", 24, 32f);
            Slider aperture = TouchUiSetup.BuildTrackedSlider(strip, box, "Aperture");
            aperture.minValue = 0f;
            aperture.maxValue = 1f;
            aperture.value = 0f;

            Text saved = TouchUiSetup.MenuLabel(strip, string.Empty, 22, 30f);

            var filterObject = new GameObject("Filters", typeof(RectTransform));
            filterObject.transform.SetParent(page.Panel, false);
            var filters = (RectTransform)filterObject.transform;
            // Up to the strip whatever the screen's shape is: at a fixed width it ran under it on a tablet.
            filters.anchorMin = filters.pivot = Vector2.zero;
            filters.anchorMax = new Vector2(1f, 0f);
            filters.offsetMin = new Vector2(ColumnLeft, 48f);
            filters.offsetMax = new Vector2(-560f, 48f + SettingRow);
            Stack(filterObject, false);
            var filterPairs = new string[PhotoMode.FilterNames.Length * 2];
            for (int i = 0; i < PhotoMode.FilterNames.Length; i++)
            {
                filterPairs[i * 2] = $"Filter{i}";
                filterPairs[i * 2 + 1] = PhotoMode.FilterNames[i];
            }

            Button[] looks = ButtonRow(filters, box, SettingRow, filterPairs);
            for (int i = 0; i < looks.Length; i++)
            {
                BindInt(looks[i], page.Mode.SelectFilter, i);
                looks[i].GetComponentInChildren<Text>().fontSize = 25;
            }

            Backgrounds(looks)[0].color = TouchUiSetup.AccentTint;

            page.Shutter = TouchUiSetup.MenuButton(strip, "Shutter", box, "Take the picture");
            page.Back = TouchUiSetup.MenuButton(strip, "Back", box, "Back");

            HorizonAssetUtility.Configure(page.Mode, serialized =>
            {
                serialized.FindProperty("distanceSlider").objectReferenceValue = distance;
                serialized.FindProperty("heightSlider").objectReferenceValue = height;
                serialized.FindProperty("fieldOfViewSlider").objectReferenceValue = lens;
                serialized.FindProperty("hourSlider").objectReferenceValue = clock;
                serialized.FindProperty("hourLabel").objectReferenceValue = hour;
                serialized.FindProperty("shotLabel").objectReferenceValue = saved;
                serialized.FindProperty("apertureSlider").objectReferenceValue = aperture;
                serialized.FindProperty("photoProfile").objectReferenceValue = PrototypeSetup.PhotoProfile();
                serialized.FindProperty("map").objectReferenceValue = map;
                serialized.FindProperty("chosenTint").colorValue = TouchUiSetup.AccentTint;
                serialized.FindProperty("otherTint").colorValue = TouchUiSetup.MenuTint;
                HorizonAssetUtility.SetObjectArray(serialized, "filterRows", Backgrounds(looks));
                serialized.FindProperty("canvas").objectReferenceValue = owner;
            });

            HorizonAssetUtility.AssertReferenceAssigned(page.Mode, "canvas");
            HorizonAssetUtility.AssertReferenceAssigned(page.Mode, "hourSlider");

            return page;
        }

        private sealed class MapPage
        {
            public RectTransform Panel;
            public Button ZoomIn;
            public Button ZoomOut;
            public Button Car;
            public Button World;
            public Button Clear;
            public Button Filter;
            public Button Back;
            public MapScreen Screen;
        }

        /// <summary>How many names the full-screen map can show at once.</summary>
        private const int MapLabels = 48;

        /// <summary>
        /// The full-screen map.
        ///
        /// <para><b>The one page that is not a <c>StackPanel</c>.</b> Every other page is a list of rows
        /// whose height is whatever the rows come to; this one is a picture, and a picture wants the
        /// screen. So it stretches, its controls float over it in a corner, and
        /// <see cref="ValidatePageHeights"/> is told to leave it alone — a stretched page measures the
        /// whole canvas and would otherwise be reported as too tall forever, which is exactly the kind
        /// of check that gets read once and then ignored.</para>
        ///
        /// <para><b>Opaque, not translucent.</b> The pause menu shows its panel over the frozen world,
        /// which is right for six buttons and wrong for a map: pale roads over a mountainside are pale
        /// roads nobody can follow.</para>
        /// </summary>
        private static MapPage BuildMapPage(RectTransform parent, Sprite box, WorldMap map)
        {
            var page = new MapPage();

            var panelObject = new GameObject("MapPanel", typeof(RectTransform));
            panelObject.transform.SetParent(parent, false);

            page.Panel = (RectTransform)panelObject.transform;
            TouchUiSetup.Stretch(page.Panel);

            Image ground = panelObject.AddComponent<Image>();
            ground.color = new Color(0.07f, 0.08f, 0.10f, 1f);

            // The drag surface. MapGraphic takes itself out of the raycast, so every finger that is not
            // on a button lands here, which is where MapScreen listens.
            ground.raycastTarget = true;

            var viewObject = new GameObject("View", typeof(RectTransform));
            viewObject.transform.SetParent(page.Panel, false);

            var view = (RectTransform)viewObject.transform;
            TouchUiSetup.Stretch(view);

            MapGraphic graphic = viewObject.AddComponent<MapGraphic>();
            graphic.raycastTarget = false;

            HorizonAssetUtility.Configure(graphic, serialized =>
                serialized.FindProperty("map").objectReferenceValue = map);

            // The labels and the car are children of the view, and centre-anchored, because that is
            // what makes MapGraphic.LocalPointOf an anchoredPosition with nothing to convert.
            var labels = new Text[MapLabels];

            for (int i = 0; i < MapLabels; i++)
            {
                var labelObject = new GameObject($"Label{i}", typeof(RectTransform));
                labelObject.transform.SetParent(view, false);

                var rect = (RectTransform)labelObject.transform;
                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(300f, 28f);

                labels[i] = TouchUiSetup.Label(rect, string.Empty, 22);
                labels[i].color = new Color(1f, 1f, 1f, 0.88f);

                // The label and not its holder: MapScreen switches labels. This switched off the holder for as long as
                // the page has existed, and no place on the full map ever had its name.
                labels[i].gameObject.SetActive(false);
            }

            // Races under the car and the pin, over the names.
            var badges = new Image[60];
            var letters = new Text[badges.Length];
            for (int i = 0; i < badges.Length; i++)
            {
                RectTransform badge = TouchUiSetup.Panel(view, $"Race{i}", box, Color.white,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(38f, 38f), Vector2.zero);
                badges[i] = badge.GetComponent<Image>();
                badges[i].raycastTarget = false;
                badge.gameObject.AddComponent<Outline>().effectColor = new Color(0.05f, 0.05f, 0.07f, 0.9f);
                letters[i] = TouchUiSetup.Label(badge, "D", 25);
                letters[i].font = TouchUiSetup.BoldFont();
                badge.gameObject.SetActive(false);
            }

            // The arrows' own triangle, still used by the key below.
            Sprite arrow = HorizonAssetUtility.LoadOrCreateGlyphSprite(
                $"{SpriteFolder}/UI_Right.png", "right");

            // The car marker is the minimap's sprite, not that glyph — and the reason is a bug rather
            // than a preference. This rect used to be built with a 90° rest rotation, because the glyph
            // points right and the marker has to point up. But MapScreen assigns localRotation outright
            // every frame to carry the heading, so the rest rotation was overwritten on the first
            // update and the arrow spent the whole time pointing ninety degrees off the car's actual
            // bearing. On a north-up map that is not a cosmetic fault: the one thing the marker is for
            // is which way you are facing, and it was reliably wrong.
            //
            // The proper sprite points up already, so nothing has to be added afterwards for MapScreen
            // to overwrite. Bigger than the minimap's, too: this view is zoomed out far enough that the
            // car is a speck among the roads.
            var regions = new Text[map != null ? map.RegionCount : 0];
            for (int i = 0; i < regions.Length; i++)
            {
                var regionObject = new GameObject($"Region{i}", typeof(RectTransform));
                regionObject.transform.SetParent(view, false);
                var regionRect = (RectTransform)regionObject.transform;
                regionRect.sizeDelta = new Vector2(420f, 50f);
                regions[i] = TouchUiSetup.Label(regionRect, string.Empty, 26);
                regions[i].font = TouchUiSetup.BoldFont();
                regions[i].color = new Color(1f, 0.93f, 0.85f, 0.92f);
                regions[i].gameObject.AddComponent<Outline>().effectColor = new Color(0.05f, 0.05f, 0.07f, 0.9f);
                regions[i].gameObject.SetActive(false);
            }

            Sprite pinSprite = HorizonAssetUtility.LoadOrCreateGlyphSprite($"{SpriteFolder}/UI_Pin.png", "pin");
            RectTransform pin = TouchUiSetup.Panel(view, "Destination", pinSprite, Destination.Tint,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(64f, 64f), Vector2.zero);
            pin.pivot = new Vector2(0.5f, 0.05f);
            pin.GetComponent<Image>().type = Image.Type.Simple;
            pin.GetComponent<Image>().raycastTarget = false;
            pin.gameObject.SetActive(false);

            Sprite carSprite = HorizonAssetUtility.LoadOrCreateCarMarkerSprite(
                $"{SpriteFolder}/UI_CarMarker.png");

            RectTransform car = TouchUiSetup.Panel(view, "Car", carSprite, TouchUiSetup.AccentTint,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(36f, 46f), Vector2.zero);

            Image carImage = car.GetComponent<Image>();
            carImage.type = Image.Type.Simple;
            carImage.raycastTarget = false;

            // No rest rotation on purpose. MapScreen turns this to the car's heading, which the
            // north-up view leaves as an honest bearing — and anything set here is overwritten by it.

            // The other players, on the same sprite in a cooler colour, and children of the view for
            // exactly the reason the labels above are: LocalPointOf hands back an anchoredPosition with
            // nothing to convert. No clip radius — this map is a rectangle.
            var remoteMarkers = new RectTransform[RemoteMapMarkers.MarkerCount];

            for (int i = 0; i < remoteMarkers.Length; i++)
            {
                remoteMarkers[i] = TouchUiSetup.Panel(
                    view, $"Remote{i}", carSprite, RemoteMapMarkers.MarkerTint,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(32f, 40f), Vector2.zero);

                Image markerImage = remoteMarkers[i].GetComponent<Image>();
                markerImage.type = Image.Type.Simple;
                markerImage.raycastTarget = false;

                // Off, the way the full-screen map's own name labels are, and for the same reason: a
                // marker exists because somebody is in the room, and in a saved scene nobody ever is.
                // Left on, all seven sit stacked at the centre of the map — which is what the HUD
                // preview came back showing, a friend on a road with nobody on it.
                remoteMarkers[i].gameObject.SetActive(false);
            }

            RemoteMapMarkers remotes = viewObject.AddComponent<RemoteMapMarkers>();
            remotes.SetParts(graphic, remoteMarkers, 0f);
            EditorUtility.SetDirty(remotes);

            page.ZoomIn = MapButton(page.Panel, box, "ZoomIn", "+", new Vector2(-125f, 420f));
            page.ZoomOut = MapButton(page.Panel, box, "ZoomOut", "\u2212", new Vector2(-125f, 312f));
            page.Car = MapButton(page.Panel, box, "Car", "Me", new Vector2(-125f, 204f));
            page.World = MapButton(page.Panel, box, "World", "All", new Vector2(-125f, 96f));

            RectTransform filter = TouchUiSetup.Panel(page.Panel, "Filter", box, TouchUiSetup.MenuTint,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(300f, 72f), new Vector2(-200f, 526f));
            Text filterLabel = TouchUiSetup.Label(filter, "Races: open", 26);
            page.Filter = filter.gameObject.AddComponent<Button>();
            page.Filter.targetGraphic = filter.GetComponent<Image>();

            RectTransform footer = TouchUiSetup.Panel(page.Panel, "Footer", box, TouchUiSetup.PanelTint,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(760f, 80f), new Vector2(60f, 88f));
            footer.GetComponent<Image>().raycastTarget = false;
            Text destination = TouchUiSetup.Label(
                TouchUiSetup.StretchChild(footer, "Text", 28f, 0f), string.Empty, 28);

            RectTransform clear = TouchUiSetup.Panel(page.Panel, "Clear", box, TouchUiSetup.MenuTint,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(330f, 70f), new Vector2(60f, 176f));
            TouchUiSetup.Label(clear, "Remove destination", 26);
            page.Clear = clear.gameObject.AddComponent<Button>();
            page.Clear.targetGraphic = clear.GetComponent<Image>();
            clear.gameObject.SetActive(false);

            BuildLegend(page.Panel, box, graphic, arrow);

            RectTransform back = TouchUiSetup.Panel(page.Panel, "Back", box, TouchUiSetup.MenuTint,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(260f, 80f),
                new Vector2(ColumnLeft + 130f, 88f));

            TouchUiSetup.Label(back, "Back", 32);
            page.Back = back.gameObject.AddComponent<Button>();
            page.Back.targetGraphic = back.GetComponent<Image>();

            MapScreen screen = panelObject.AddComponent<MapScreen>();

            HorizonAssetUtility.Configure(screen, serialized =>
            {
                serialized.FindProperty("graphic").objectReferenceValue = graphic;
                serialized.FindProperty("carMarker").objectReferenceValue = car;

                serialized.FindProperty("destinationPin").objectReferenceValue = pin;
                serialized.FindProperty("footer").objectReferenceValue = destination;
                serialized.FindProperty("clearButton").objectReferenceValue = clear.gameObject;
                HorizonAssetUtility.SetObjectArray(serialized, "labels", labels);
                HorizonAssetUtility.SetObjectArray(serialized, "regionLabels", regions);
                HorizonAssetUtility.SetObjectArray(serialized, "badges", badges);
                HorizonAssetUtility.SetObjectArray(serialized, "badgeLetters", letters);
                serialized.FindProperty("filterLabel").objectReferenceValue = filterLabel;
            });

            HorizonAssetUtility.AssertReferenceAssigned(screen, "graphic");
            HorizonAssetUtility.AssertReferenceAssigned(screen, "carMarker");
            HorizonAssetUtility.AssertReferenceAssigned(graphic, "map");

            page.Screen = screen;
            return page;
        }

        /// <summary>Height of one row of the key.</summary>
        private const float LegendRowHeight = 34f;

        /// <summary>
        /// The key: what every colour and every mark on the map means.
        ///
        /// <para><b>A map with symbols on it and no key is a map you have to have been told about.</b>
        /// Nine of the things drawn here are colour-coded and none of them is labelled in the picture —
        /// an orange line and an orange diamond are a motorway and a filling station, and nothing on
        /// screen said so.</para>
        ///
        /// <para>Every swatch is read off the <see cref="MapGraphic"/> that will draw the map beside it,
        /// never typed. See <c>MapGraphic.ColourOf</c> for why that is the whole point of the method
        /// being public.</para>
        ///
        /// <para>Bottom left, stacked over the Back button: the zoom controls own the right-hand edge,
        /// and the middle of the screen is the map.</para>
        /// </summary>
        private static void BuildLegend(
            RectTransform parent, Sprite box, MapGraphic graphic, Sprite arrow)
        {
            RectTransform panel = TouchUiSetup.StackPanel(parent, "Legend", box, 380f);

            // StackPanel centres itself; this one is pinned to the corner above Back.
            panel.anchorMin = new Vector2(0f, 0f);
            panel.anchorMax = new Vector2(0f, 0f);
            panel.pivot = new Vector2(0f, 0f);
            panel.anchoredPosition = new Vector2(ColumnLeft, 150f);

            Text title = TouchUiSetup.MenuLabel(panel, "MAP KEY", 24, 34f);
            title.color = TouchUiSetup.AccentTint;

            // A hard accent rule under the title. The one borrowed gesture: it is what makes a stack of
            // rows read as an instrument panel rather than as a list of settings.
            RectTransform rule = TouchUiSetup.Panel(panel, "Rule", box, TouchUiSetup.AccentTint,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 3f), Vector2.zero);

            rule.GetComponent<Image>().raycastTarget = false;
            TouchUiSetup.Row(rule.gameObject, 3f);

            LegendRow(panel, box, graphic.ColourOf(MapLineKind.Motorway), "MOTORWAY", LegendMark.Line);
            LegendRow(panel, box, graphic.ColourOf(MapLineKind.Trunk), "ROAD", LegendMark.Line);
            LegendRow(panel, box, graphic.ColourOf(MapLineKind.Circuit), "CIRCUIT", LegendMark.Line);
            LegendRow(panel, box, graphic.ColourOf(MapLineKind.Street), "TOWN STREET", LegendMark.Line);
            LegendRow(panel, box, graphic.ColourOf(MapLineKind.River), "WATER", LegendMark.Block);
            LegendRow(panel, box, graphic.TownColour, "BUILT UP", LegendMark.Block);

            LegendRow(panel, box, graphic.ColourOf(MapMarkerKind.Place), "START PLACE", LegendMark.Diamond);
            // The shapes match what MapGraphic.AddMarker actually draws, kind for kind. They are shapes
            // rather than four colours of the same diamond because a silhouette needs no legend to be
            // told apart and survives being four pixels across, which is the size a mark is read at on
            // the minimap — and because a key that shows a shape the map does not draw is worse than no
            // key at all.
            LegendRow(panel, box, graphic.ColourOf(MapMarkerKind.FuelStation), "FUEL", LegendMark.Square);
            LegendRow(panel, arrow, graphic.ColourOf(MapMarkerKind.Viewpoint), "VIEWPOINT",
                LegendMark.Triangle);
            LegendRow(panel, AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/UI_Disc.png"),
                graphic.ColourOf(MapMarkerKind.Find), "FOUND", LegendMark.Pin);
            LegendRow(panel, box, graphic.ColourOf(MapMarkerKind.Tunnel), "TUNNEL, BRIDGE", LegendMark.Diamond);

            LegendRow(panel, box, EventWords.ClassTints[1], "RACE, BY CLASS", LegendMark.Square);
            LegendRow(panel, arrow, TouchUiSetup.AccentTint, "YOU", LegendMark.Arrow);

            // The one thing on this map that is not baked into the WorldMap asset, and therefore the
            // one row here that does not come off MapGraphic.ColourOf. It reads the same constant the
            // marker itself is tinted with, which is the rule this key already follows: a swatch with
            // its own copy of a colour agrees until the first retune and then quietly lies.
            LegendRow(panel, arrow, RemoteMapMarkers.MarkerTint, "FRIENDS", LegendMark.Arrow);
            LegendRow(panel, HorizonAssetUtility.LoadOrCreateGlyphSprite($"{SpriteFolder}/UI_Pin.png", "pin"),
                Destination.Tint, "DESTINATION", LegendMark.Pin);
        }

        /// <summary>How one row of the key draws its sample.</summary>
        private enum LegendMark
        {
            /// <summary>A stroke, for the things drawn as lines.</summary>
            Line,

            /// <summary>A filled patch, for the things drawn as areas.</summary>
            Block,

            /// <summary>The marker shape, which is a square stood on its corner.</summary>
            Diamond,

            /// <summary>A square stood square, which is what a filling station is drawn as.</summary>
            Square,

            /// <summary>A triangle on its base, which is what a viewpoint is drawn as.</summary>
            Triangle,

            /// <summary>The car, which is the arrows' triangle stood on end.</summary>
            Arrow,
            Pin,
        }

        private static void LegendRow(
            RectTransform parent, Sprite sprite, Color colour, string caption, LegendMark mark)
        {
            var rowObject = new GameObject(caption, typeof(RectTransform));
            rowObject.transform.SetParent(parent, false);

            var row = (RectTransform)rowObject.transform;
            row.anchorMin = new Vector2(0f, 0.5f);
            row.anchorMax = new Vector2(1f, 0.5f);

            TouchUiSetup.Row(rowObject, LegendRowHeight);

            Vector2 size;
            switch (mark)
            {
                case LegendMark.Line:
                    size = new Vector2(46f, 6f);
                    break;
                case LegendMark.Block:
                    size = new Vector2(30f, 18f);
                    break;
                default:
                    size = new Vector2(18f, 18f);
                    break;
            }

            RectTransform swatch = TouchUiSetup.Panel(row, "Swatch", sprite, colour,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), size, new Vector2(30f, 0f));

            Image image = swatch.GetComponent<Image>();

            // Simple for the diamond and the arrow: both are drawn from the middle of their own square,
            // and a nine-slice would stretch a border that is not there.
            // Simple for every mark drawn from the middle of its own square: a nine-slice would
            // stretch a border that is not there.
            image.type = mark == LegendMark.Line || mark == LegendMark.Block
                ? Image.Type.Sliced
                : Image.Type.Simple;

            image.raycastTarget = false;

            if (mark == LegendMark.Diamond)
            {
                swatch.localRotation = Quaternion.Euler(0f, 0f, 45f);
            }
            else if (mark == LegendMark.Arrow || mark == LegendMark.Triangle)
            {
                swatch.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }

            Text text = TouchUiSetup.Label(TouchUiSetup.StretchChild(row, "Caption", 68f, 0f), caption, 20);
            text.alignment = TextAnchor.MiddleLeft;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.color = new Color(1f, 1f, 1f, 0.82f);
        }

        /// <summary>One of the square controls down the right-hand edge of the map.</summary>
        private static Button MapButton(
            RectTransform parent, Sprite box, string name, string caption, Vector2 position)
        {
            RectTransform rect = TouchUiSetup.Panel(parent, name, box, TouchUiSetup.MenuTint,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(150f, 92f), position);

            TouchUiSetup.Label(rect, caption, 32);

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            return button;
        }

        private static void WireMap(MapPage page, PauseMenu menu, MenuPanels panels, Button minimap)
        {
            // The minimap does not merely open a page: it has to stop the world first, which is why it
            // is bound to the menu rather than to MenuPanels.Show like every other navigation button.
            Bind(minimap, menu, nameof(PauseMenu.OpenMap));

            Bind(page.ZoomIn, page.Screen, nameof(MapScreen.ZoomIn));
            Bind(page.ZoomOut, page.Screen, nameof(MapScreen.ZoomOut));
            Bind(page.Car, page.Screen, nameof(MapScreen.CentreOnCar));
            Bind(page.World, page.Screen, nameof(MapScreen.Fit));
            Bind(page.Filter, page.Screen, nameof(MapScreen.CycleFilter));
            Bind(page.Clear, page.Screen, nameof(MapScreen.ClearDestination));

            Bind(page.Back, menu, nameof(PauseMenu.CloseSettings));
            GoesBack(page.Back);
        }

        private static void Register(List<GameObject> panels, MenuPage page, RectTransform panel)
        {
            if (panels.Count != (int)page)
            {
                Debug.LogError($"[Horizon] Menu page '{page}' is being registered at index "
                               + $"{panels.Count} but its enum value is {(int)page}. The pages must be "
                               + "built in MenuPage order, or every navigation button opens the wrong "
                               + "screen.");
            }

            // A column is written on a page, and the page is what is shown and hidden.
            panels.Add(panel.name == "Column" ? panel.parent.gameObject : panel.gameObject);
        }

        /// <summary>
        /// The sheet that covers a teleport, and the component that clears it.
        ///
        /// <para><b>Built last and parented to the canvas rather than to the safe area.</b> Last because
        /// it has to be over every page, the notice line and the driving controls alike — and this
        /// method runs after all of them. Outside the safe area because a phone's notch is part of the
        /// screen: a sheet inset from it leaves a bright strip of world down one edge of every
        /// transition, which reads as the fade being broken rather than as a fade.</para>
        ///
        /// <para><b>It starts clear and takes no raycast.</b> Clear, because a preview frame is rendered
        /// from a saved scene in which no <c>Awake</c> has run, so whatever is serialized here is what
        /// every picture of this HUD would show — and a sheet serialized opaque is a set of previews of
        /// a black rectangle. No raycast, because a full-screen graphic that takes one is a menu in
        /// which nothing can be pressed, and an invisible one is that with no explanation.</para>
        /// </summary>
        private static ScreenFade BuildFade(Canvas canvas)
        {
            var go = new GameObject("ScreenFade", typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);

            TouchUiSetup.Stretch((RectTransform)go.transform);

            Image image = go.AddComponent<Image>();
            image.color = new Color(
                TouchUiSetup.PanelTint.r, TouchUiSetup.PanelTint.g, TouchUiSetup.PanelTint.b, 0f);
            image.raycastTarget = false;
            image.enabled = false;

            go.transform.SetAsLastSibling();

            ScreenFade fade = canvas.gameObject.AddComponent<ScreenFade>();
            HorizonAssetUtility.Configure(fade, serialized =>
                serialized.FindProperty("sheet").objectReferenceValue = image);

            return fade;
        }

        /// <summary>The sheet between two shots of the start screen's camera. Behind every page.</summary>
        private static Image BuildDip(Canvas canvas)
        {
            var go = new GameObject("Dip", typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);
            TouchUiSetup.Stretch((RectTransform)go.transform);
            Image image = go.AddComponent<Image>();
            Color tint = TouchUiSetup.PanelTint;
            image.color = new Color(tint.r, tint.g, tint.b, 0f);
            image.raycastTarget = false;
            image.enabled = false;
            go.transform.SetAsFirstSibling();
            return image;
        }

        private static DriveHints BuildHints(
            Canvas canvas, RectTransform safe, Sprite box, DriveInputRouter router, StartScreen start)
        {
            RectTransform card = TouchUiSetup.Panel(safe, "DriveHint", box, TouchUiSetup.PanelTint,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(800f, 112f), new Vector2(0f, DriveHints.OnItsOwn));
            card.GetComponent<Image>().raycastTarget = false;

            Text text = TouchUiSetup.Label(TouchUiSetup.StretchChild(card, "Text", 32f, 12f), string.Empty, 29);
            text.alignment = TextAnchor.MiddleLeft;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            ((RectTransform)text.transform.parent).offsetMax = new Vector2(-232f, -12f);

            RectTransform skip = TouchUiSetup.Panel(card, "Skip", box, TouchUiSetup.MenuTint,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(190f, 72f), new Vector2(-117f, 2f));
            TouchUiSetup.Label(skip, "Skip", 26);
            Button button = skip.gameObject.AddComponent<Button>();
            button.targetGraphic = skip.GetComponent<Image>();

            RectTransform bar = TouchUiSetup.Panel(card, "Progress", box, TouchUiSetup.AccentTint,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(-40f, 5f), new Vector2(0f, 6f));
            Image progress = bar.GetComponent<Image>();
            progress.type = Image.Type.Filled;
            progress.fillMethod = Image.FillMethod.Horizontal;
            progress.fillAmount = 0.3f;
            progress.raycastTarget = false;

            DriveHints hints = canvas.gameObject.AddComponent<DriveHints>();
            hints.SetParts(router, start, card.gameObject, text, progress);
            EditorUtility.SetDirty(hints);
            Bind(button, hints, nameof(DriveHints.Skip));
            card.gameObject.SetActive(false);
            return hints;
        }

        // ------------------------------------------------------------------ start

        private sealed class StartPage
        {
            public RectTransform Panel;
            public Button Drive;
            public Button Garage;
            public Button Trip;
            public Button Settings;
            public Button Journey;
            public Button Career;
            public Button Ladder;
            public Button Map;
            public Button Together;
            public Button Update;
            public Text CarLabel;
            public Text PlaceLabel;
            public Text UpdateLabel;
        }

        private static StartPage BuildStartPage(RectTransform parent, Sprite box)
        {
            var page = new StartPage();
            page.Panel = Page(parent, "StartPanel", "HORIZON");

            Text title = page.Panel.GetChild(0).GetComponent<Text>();
            title.fontSize = 104;
            SetHeight(title.gameObject, 150f);

            BuildCareerHeader(page.Panel, box);
            page.Career = TouchUiSetup.MenuButton(page.Panel, "Career", box, "Career");
            Accent(page.Career);
            SetHeight(page.Career.gameObject, 112f);
            Text career = page.Career.GetComponentInChildren<Text>();
            career.font = TouchUiSetup.BoldFont();
            career.fontSize = 44;

            page.Drive = SummaryRow(page.Panel, box, "Free drive", 76f, out page.PlaceLabel);
            page.Garage = SummaryRow(page.Panel, box, "Garage", 76f, out page.CarLabel);
            Button[] first = ButtonRow(page.Panel, box, 76f, "Ladder", "The ladder", "Map", "Map");
            page.Ladder = first[0];
            page.Map = first[1];
            Button[] pair = ButtonRow(page.Panel, box, 76f, "Journey", "Journey", "Together", "Together");
            page.Journey = pair[0];
            page.Together = pair[1];
            Button[] last = ButtonRow(page.Panel, box, 76f, "Trip", "Where to", "Settings", "Settings");
            page.Trip = last[0];
            page.Settings = last[1];

            // Small and at the foot of the screen: it matters on one start in fifty.
            page.Update = BackButton(page.Panel, box, "Version");
            // It stands where the way back does and is not one. See MenuPanels.PressBack.
            page.Update.name = "Version";
            page.Update.name = "Update";
            page.UpdateLabel = page.Update.GetComponentInChildren<Text>();
            page.UpdateLabel.fontSize = 24;
            var rect = (RectTransform)page.Update.transform;
            rect.sizeDelta = new Vector2(300f, 60f);
            rect.anchoredPosition = new Vector2(ColumnLeft + 150f, 78f);
            return page;
        }

        // ------------------------------------------------------------------ garage

        private sealed class GaragePage
        {
            public RectTransform Panel;
            public GarageScreen Screen;
            public Button[] Cars;
            public Button[] Swatches;
            public Button[] Rims;
            public Button[] Cabins;
            public int[] RimOf;
            public Text PaintLabel;
            public Button Back;
            public Button Buy;
            public Button Tune;
            public Button Looks;
        }

        /// <summary>
        /// The wheels by name, and the car each comes off. Two of the ten share one, so there are nine and the
        /// car's own.
        /// </summary>
        private static readonly string[,] RimTable =
        {
            { "Original", "" }, { "Star", "Fastback" }, { "Five-spoke", "Hatchback" }, { "Six-spoke", "Liftback" },
            { "Ten-spoke", "Coupe" }, { "Turbine", "Estate" }, { "Mesh", "Notchback" }, { "Disc", "Saloon" },
            { "Steel", "Van" }, { "Off-road", "Offroader" }, { "Moon", "Camper" }, { "Eight-spoke", "Rally" },
            { "Wire", "Roadster" }, { "Three-spoke", "Compact" }, { "Blade", "Rotary" }, { "Petal", "Boxer" },
            { "Y-spoke", "Supersport" }, { "Centre-lock", "Prototype" },
        };

        private static GaragePage BuildGaragePage(
            RectTransform parent, Sprite box, GarageStage stage, StartScreen start)
        {
            var page = new GaragePage();
            page.Panel = Page(parent, "GaragePanel", "Garage");
            Text title = page.Panel.GetChild(0).GetComponent<Text>();
            Text detail = Heading(page.Panel, string.Empty);

            var values = new Text[4];
            var bars = new RectTransform[4];
            string[] figures = { "Power", "Top speed", "Pull", "Weight" };
            for (int i = 0; i < figures.Length; i++)
            {
                FigureRow(page.Panel, box, figures[i], out values[i], out bars[i]);
            }

            RectTransform[] tabs = Tabs(page.Panel, box, "Car", "Paint", "Wheels", "Seats");

            CarMeshBuilder.CarProfile[] profiles = CarMeshBuilder.PlayerProfiles;
            page.Cars = new Button[profiles.Length];
            RectTransform cars = TouchUiSetup.ScrollList(tabs[0], "Cars", (profiles.Length + 1) / 2, CarRowHeight);
            for (int from = 0; from < profiles.Length; from += 2)
            {
                RectTransform line = Line(cars, $"Cars{from}", CarRowHeight);
                for (int i = from; i < Mathf.Min(from + 2, profiles.Length); i++)
                {
                    Sprite thumb = AssetDatabase.LoadAssetAtPath<Sprite>(
                        $"{SpriteFolder}/CarThumb_{profiles[i].Name}.png");
                    page.Cars[i] = CarRow(line, box, thumb, profiles[i].Name, $"Car{i}");
                }
            }

            CarPaintPalette.Paint[] colours = CarPaintPalette.All;
            page.Swatches = new Button[colours.Length];
            for (int from = 0; from < colours.Length; from += SwatchesAcross)
            {
                SwatchRow(tabs[1], box, colours, from, Mathf.Min(SwatchesAcross, colours.Length - from))
                    .CopyTo(page.Swatches, from);
            }

            page.PaintLabel = Heading(tabs[1], string.Empty);
            page.PaintLabel.color = TouchUiSetup.GlyphTint;
            Heading(tabs[3], "Seats and doors, seen from the driver's view");
            page.Cabins = ButtonRow(tabs[3], box, SettingRow,
                "Cabin0", "Original", "Cabin1", "Cognac", "Cabin2", "Cream");

            int rims = RimTable.GetLength(0);
            page.Rims = new Button[rims];
            page.RimOf = new int[rims];
            RectTransform wheels = TouchUiSetup.ScrollList(tabs[2], "Rims", (rims + 2) / 3, SettingRow);
            for (int from = 0; from < rims; from += 3)
            {
                int across = Mathf.Min(3, rims - from);
                var pairs = new string[across * 2];
                for (int i = 0; i < across; i++)
                {
                    pairs[i * 2] = $"Rim{from + i}";
                    pairs[i * 2 + 1] = RimTable[from + i, 0];
                }

                Button[] line = ButtonRow(wheels, box, SettingRow, pairs);
                line.CopyTo(page.Rims, from);
                FillRow((RectTransform)line[0].transform.parent, box, 3 - across);
            }

            // What is still to be earned is dimmed through these.
            foreach (Button[] row in new[] { page.Cars, page.Swatches, page.Rims, page.Cabins })
            {
                foreach (Button button in row)
                {
                    button.gameObject.AddComponent<CanvasGroup>();
                }
            }

            for (int i = 0; i < rims; i++)
            {
                page.RimOf[i] = 1 + System.Array.FindIndex(profiles, p => p.Name == RimTable[i, 1]);
            }

            page.Back = BackButton(page.Panel, box, "Done");
            page.Tune = Beside(page.Panel, box, "Tune", "Workshop", 0);
            page.Looks = Beside(page.Panel, box, "Looks", "Body shop", 1);
            page.Buy = Beside(page.Panel, box, "Buy", "Buy");
            Accent(page.Buy);
            page.Buy.gameObject.SetActive(false);

            var hintObject = new GameObject("Hint", typeof(RectTransform));
            hintObject.transform.SetParent(page.Panel.parent, false);
            var hint = (RectTransform)hintObject.transform;
            hint.anchorMin = hint.anchorMax = new Vector2(1f, 0f);
            hint.sizeDelta = new Vector2(1000f, 40f);
            hint.anchoredPosition = new Vector2(-560f, 62f);
            TouchUiSetup.Label(hint, "Drag to turn the car", 24).color = new Color(1f, 1f, 1f, 0.5f);

            // On the page and not on its column, because the page is what fills the screen a finger drags on.
            page.Screen = page.Panel.parent.gameObject.AddComponent<GarageScreen>();
            HorizonAssetUtility.Configure(page.Screen, serialized =>
            {
                serialized.FindProperty("stage").objectReferenceValue = stage;
                serialized.FindProperty("start").objectReferenceValue = start;
                serialized.FindProperty("title").objectReferenceValue = title;
                serialized.FindProperty("buy").objectReferenceValue = page.Buy;
                serialized.FindProperty("buyLabel").objectReferenceValue = page.Buy.GetComponentInChildren<Text>();
                serialized.FindProperty("tune").objectReferenceValue = page.Tune;
                serialized.FindProperty("looks").objectReferenceValue = page.Looks;
                serialized.FindProperty("detail").objectReferenceValue = detail;
                serialized.FindProperty("chosenTint").colorValue = TouchUiSetup.AccentTint;
                serialized.FindProperty("otherTint").colorValue = TouchUiSetup.MenuTint;
                HorizonAssetUtility.SetObjectArray(serialized, "values", values);
                HorizonAssetUtility.SetObjectArray(serialized, "bars", bars);
                HorizonAssetUtility.SetObjectArray(serialized, "rimRows", Backgrounds(page.Rims));
                SerializedProperty from = serialized.FindProperty("rimOf");
                from.arraySize = rims;
                for (int i = 0; i < rims; i++)
                {
                    from.GetArrayElementAtIndex(i).intValue = page.RimOf[i];
                }
            });
            HorizonAssetUtility.AssertReferenceAssigned(page.Screen, "stage");
            return page;
        }

        private static void FigureRow(
            RectTransform parent, Sprite box, string caption, out Text value, out RectTransform bar)
        {
            var go = new GameObject(caption, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            TouchUiSetup.Row(go, 34f);
            var row = (RectTransform)go.transform;

            Text name = TouchUiSetup.Label(row, caption, 26);
            name.alignment = TextAnchor.MiddleLeft;
            name.color = new Color(1f, 1f, 1f, 0.72f);

            RectTransform track = TouchUiSetup.Panel(row, "Track", box, new Color(1f, 1f, 1f, 0.10f),
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-370f, 12f), new Vector2(20f, 0f));
            track.GetComponent<Image>().raycastTarget = false;
            bar = TouchUiSetup.Panel(track, "Bar", box, TouchUiSetup.AccentTint,
                Vector2.zero, new Vector2(0.6f, 1f), Vector2.zero, Vector2.zero);
            bar.GetComponent<Image>().raycastTarget = false;

            value = TouchUiSetup.Label(row, "—", 26);
            value.alignment = TextAnchor.MiddleRight;
        }

        // ------------------------------------------------------------------ trip

        private sealed class TripPage
        {
            public RectTransform Panel;
            public Button[] Places;
            public Slider TimeSlider;
            public Text TimeLabel;
            public Text WeatherHeading;
            public Button[] Weather;
            public Button Back;
        }

        private static TripPage BuildTripPage(RectTransform parent, Sprite box, IReadOnlyList<string> spawnNames)
        {
            var page = new TripPage();
            page.Panel = Page(parent, "TripPanel", "WHERE TO");
            page.Places = new Button[spawnNames.Count];

            // Two to a line, so all fourteen are on the screen at once and nothing has to be scrolled for.
            for (int from = 0; from < spawnNames.Count; from += 2)
            {
                RectTransform line = Line(page.Panel, $"Places{from}", TightRow);
                for (int i = from; i < Mathf.Min(from + 2, spawnNames.Count); i++)
                {
                    page.Places[i] = TouchUiSetup.MenuButton(line, $"Place{i}", box, spawnNames[i]);
                    page.Places[i].GetComponentInChildren<Text>().fontSize = 27;
                    SetHeight(page.Places[i].gameObject, TightRow);
                }
            }

            page.TimeLabel = ValueHeading(page.Panel, "Time of day");
            page.TimeSlider = TouchUiSetup.BuildTrackedSlider(page.Panel, box, "TimeOfDay");
            page.TimeSlider.minValue = 0f;
            page.TimeSlider.maxValue = 24f;
            page.TimeSlider.wholeNumbers = true;
            page.TimeSlider.value = 18f;

            page.WeatherHeading = Heading(page.Panel, "Weather");
            string[] names = PlayerChoices.WeatherNames;
            var pairs = new string[names.Length * 2];
            for (int i = 0; i < names.Length; i++)
            {
                pairs[i * 2] = $"Weather{i}";
                pairs[i * 2 + 1] = names[i];
            }

            page.Weather = ButtonRow(page.Panel, box, SettingRow, pairs);
            page.Back = BackButton(page.Panel, box, "Done");
            return page;
        }

        // ------------------------------------------------------------------ settings

        private sealed class SettingsPage
        {
            public RectTransform Panel;
            public Button Steering;
            public Button Pedals;
            public Button Drift;
            public Button LeftHanded;
            public Button Arrange;
            public Button Recalibrate;
            public Button Quiet;
            public Button Language;
            public Button Hints;
            public Button Haptics;
            public Button RaceMusic;
            public Button Ghost;
            public Button[] Quality;
            public Text SteeringValue;
            public Text PedalValue;
            public Text DriftValue;
            public Button Gears;
            public Text GearsValue;
            public Text LeftHandedValue;
            public Text QuietValue;
            public Text LanguageValue;
            public Text HapticsValue;
            public Text RaceMusicValue;
            public Text GhostValue;
            public Button FrameRate;
            public Text FrameRateValue;
            public Slider SeatHeight;
            public Slider SeatLens;
            public Slider Sensitivity;
            public Slider Master;
            public Slider Vehicle;
            public Slider Interface;
            public Slider Music;
            public Button Back;
        }

        private static SettingsPage BuildSettingsPage(RectTransform parent, Sprite box)
        {
            var page = new SettingsPage();
            page.Panel = Page(parent, "SettingsPanel", "SETTINGS");
            RectTransform[] tabs = Tabs(page.Panel, box, "Controls", "Display", "Seat", "Sound");

            page.Steering = SummaryRow(tabs[0], box, "Steering", SettingRow, out page.SteeringValue);
            page.Pedals = SummaryRow(tabs[0], box, "Throttle", SettingRow, out page.PedalValue);
            Heading(tabs[0], "Steering sensitivity");
            page.Sensitivity = TouchUiSetup.BuildTrackedSlider(tabs[0], box, "Sensitivity");
            page.Sensitivity.minValue = 0f;
            page.Sensitivity.maxValue = 1f;
            page.Sensitivity.value = TouchControlState.DefaultSensitivity;
            page.Drift = SummaryRow(tabs[0], box, "Drift help", SettingRow, out page.DriftValue);
            page.Gears = SummaryRow(tabs[0], box, "Gearbox", SettingRow, out page.GearsValue);
            page.LeftHanded = SummaryRow(tabs[0], box, "Left-handed", SettingRow, out page.LeftHandedValue);
            page.Arrange = SummaryRow(tabs[0], box, "Move the controls", SettingRow, out Text arrange);
            arrange.text = "›";
            page.Recalibrate = SummaryRow(tabs[0], box, "Recalibrate tilt", SettingRow, out Text recalibrate);
            recalibrate.text = string.Empty;

            Heading(tabs[1], "Picture quality");
            string[] names = PlayerChoices.QualityNames;
            var pairs = new string[names.Length * 2];
            for (int i = 0; i < names.Length; i++)
            {
                pairs[i * 2] = $"Quality{i}";
                pairs[i * 2 + 1] = names[i];
            }

            page.Quality = ButtonRow(tabs[1], box, SettingRow, pairs);
            page.FrameRate = SummaryRow(tabs[1], box, "Hold the frame rate", SettingRow, out page.FrameRateValue);
            page.Quiet = SummaryRow(tabs[1], box, "Quiet instruments", SettingRow, out page.QuietValue);
            page.Ghost = SummaryRow(tabs[1], box, "Best lap drives along", SettingRow, out page.GhostValue);
            page.Language = SummaryRow(tabs[1], box, "Language", SettingRow, out page.LanguageValue);
            page.Hints = SummaryRow(tabs[1], box, "Driving hints", SettingRow, out Text again);
            again.text = "Show again";

            Heading(tabs[2], "Seat height");
            page.SeatHeight = BuildVolumeSlider(tabs[2], box, "SeatHeight");
            page.SeatHeight.value = 0.5f;
            Heading(tabs[2], "Width of view");
            page.SeatLens = BuildVolumeSlider(tabs[2], box, "SeatLens");
            page.SeatLens.value = 0.5f;

            Heading(tabs[3], "Overall");
            page.Master = BuildVolumeSlider(tabs[3], box, "Master");
            Heading(tabs[3], "Car");
            page.Vehicle = BuildVolumeSlider(tabs[3], box, "Vehicle");
            Heading(tabs[3], "Music");
            page.Music = BuildVolumeSlider(tabs[3], box, "Music");
            page.Music.value = PlayerChoices.DefaultMusicVolume;
            page.RaceMusic = SummaryRow(tabs[3], box, "Race music", SettingRow, out page.RaceMusicValue);
            Heading(tabs[3], "Menu");
            page.Interface = BuildVolumeSlider(tabs[3], box, "Interface");
            page.Haptics = SummaryRow(tabs[3], box, "Vibration", SettingRow, out page.HapticsValue);

            page.Back = BackButton(page.Panel, box);
            return page;
        }

        private static Slider BuildVolumeSlider(RectTransform parent, Sprite box, string name)
        {
            Slider slider = TouchUiSetup.BuildTrackedSlider(parent, box, name);
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            return slider;
        }

        // ------------------------------------------------------------------ layout

        private sealed class LayoutPage
        {
            public RectTransform Panel;
            public HudLayoutEditor Editor;
            public Button Smaller;
            public Button Larger;
            public Button Reset;
            public Button Back;
        }

        private static LayoutPage BuildLayoutPage(
            RectTransform parent, Sprite box, HudLayout layout, TouchControlsHud hud)
        {
            var page = new LayoutPage();
            var go = new GameObject("LayoutPanel", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            page.Panel = (RectTransform)go.transform;
            TouchUiSetup.Stretch(page.Panel);
            Image sheet = go.AddComponent<Image>();
            sheet.color = new Color(0f, 0f, 0f, 0.30f);

            RectTransform frame = TouchUiSetup.Panel(page.Panel, "Frame", box,
                new Color(TouchUiSetup.AccentTint.r, TouchUiSetup.AccentTint.g, TouchUiSetup.AccentTint.b, 0.20f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(200f, 200f), Vector2.zero);
            frame.GetComponent<Image>().raycastTarget = false;
            frame.gameObject.SetActive(false);

            RectTransform bar = TouchUiSetup.Panel(page.Panel, "Bar", box, TouchUiSetup.PanelTint,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(800f, 180f), new Vector2(0f, -120f));
            RectTransform caption = TouchUiSetup.Panel(bar, "Caption", box, Color.clear,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(740f, 60f), new Vector2(0f, -44f));
            caption.GetComponent<Image>().raycastTarget = false;
            TouchUiSetup.Label(caption, "Drag a control to where you want it", 28);

            var holder = new GameObject("Buttons", typeof(RectTransform));
            holder.transform.SetParent(bar, false);
            var rect = (RectTransform)holder.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.sizeDelta = new Vector2(740f, SettingRow);
            rect.anchoredPosition = new Vector2(0f, 58f);
            Stack(holder, false);
            Button[] buttons = ButtonRow(rect, box, SettingRow,
                "Smaller", "Smaller", "Larger", "Larger", "Reset", "Reset", "Done", "Done");
            page.Smaller = buttons[0];
            page.Larger = buttons[1];
            page.Reset = buttons[2];
            page.Back = buttons[3];
            Accent(page.Back);

            page.Editor = go.AddComponent<HudLayoutEditor>();
            page.Editor.SetParts(layout, hud, frame, new[] { page.Smaller, page.Larger });
            EditorUtility.SetDirty(page.Editor);
            return page;
        }

        // ------------------------------------------------------------------ paused

        private sealed class PausedPage
        {
            public RectTransform Panel;
            public Button Resume;
            public Button Garage;
            public Button Trip;
            public Button Settings;
            public Button Respawn;
            public Button Map;
            public Button Career;
            public Button Ladder;
            public Button Journey;
            public Button Photo;
            public Button Together;
        }

        private static PausedPage BuildPausedPage(RectTransform parent, Sprite box)
        {
            var page = new PausedPage();
            page.Panel = Page(parent, "PausedPanel", "PAUSED");
            page.Resume = TouchUiSetup.MenuButton(page.Panel, "Resume", box, "Resume");
            Accent(page.Resume);
            SetHeight(page.Resume.gameObject, 120f);
            Text resume = page.Resume.GetComponentInChildren<Text>();
            resume.font = TouchUiSetup.BoldFont();
            resume.fontSize = 42;

            BuildCareerHeader(page.Panel, box);
            Button[] career = ButtonRow(page.Panel, box, 84f, "Career", "Career", "Ladder", "The ladder");
            page.Career = career[0];
            page.Ladder = career[1];
            Button[] first = ButtonRow(page.Panel, box, 84f, "Map", "Map", "Photo", "Photo");
            page.Map = first[0];
            page.Photo = first[1];
            Button[] second = ButtonRow(page.Panel, box, 84f, "Journey", "Journey", "Together", "Together");
            page.Journey = second[0];
            page.Together = second[1];
            Button[] third = ButtonRow(page.Panel, box, 84f, "Garage", "Garage", "Trip", "Where to");
            page.Garage = third[0];
            page.Trip = third[1];
            page.Settings = Plain(page.Panel, box, "Settings");
            page.Respawn = Plain(page.Panel, box, "Put the car back on the road");
            SetHeight(page.Settings.gameObject, 80f);
            SetHeight(page.Respawn.gameObject, 80f);
            return page;
        }

        private static Button Plain(RectTransform parent, Sprite box, string caption)
        {
            Button button = SummaryRow(parent, box, caption, 88f, out Text value);
            value.text = string.Empty;
            return button;
        }

        // ------------------------------------------------------------------ wiring

        private static void WireStartPage(
            StartPage page, StartScreen start, PauseMenu menu, MenuPanels panels, MultiplayerScreen together,
            EventsScreen events)
        {
            Bind(page.Career, events, nameof(EventsScreen.OpenNext));
            BindPage(page.Ladder, panels, MenuPage.Ladder);
            BindPage(page.Map, panels, MenuPage.Map);
            Bind(page.Drive, start, nameof(StartScreen.Drive));
            BindPage(page.Garage, panels, MenuPage.Garage);
            Bind(page.Trip, menu, nameof(PauseMenu.OpenStart));
            Bind(page.Settings, menu, nameof(PauseMenu.OpenSettings));
            BindPage(page.Journey, panels, MenuPage.Journey);
            BindPage(page.Update, panels, MenuPage.Update);
            BindPage(page.Together, panels, MenuPage.Multiplayer);
            Bind(page.Together, together, nameof(MultiplayerScreen.Open));
        }

        private static void WireGarage(GaragePage page, StartScreen start, MenuPanels panels)
        {
            Bind(page.Buy, start, nameof(StartScreen.TakeShownCar));
            BindPage(page.Tune, panels, MenuPage.Tuning);
            BindPage(page.Looks, panels, MenuPage.Looks);
            for (int i = 0; i < page.Cars.Length; i++)
            {
                BindInt(page.Cars[i], start.SelectCar, i);
            }

            for (int i = 0; i < page.Swatches.Length; i++)
            {
                BindInt(page.Swatches[i], start.SelectPaint, i);
            }

            for (int i = 0; i < page.Rims.Length; i++)
            {
                BindInt(page.Rims[i], start.SelectRim, page.RimOf[i]);
            }

            for (int i = 0; i < page.Cabins.Length; i++)
            {
                BindInt(page.Cabins[i], start.SelectCabin, i);
            }

            BindBack(page.Back, panels);
        }

        private static void WireTrip(TripPage page, StartScreen start, PauseMenu menu, MenuPanels panels)
        {
            for (int i = 0; i < page.Places.Length; i++)
            {
                BindInt(page.Places[i], start.SelectPlace, i);
            }

            UnityEditor.Events.UnityEventTools.AddPersistentListener(
                page.TimeSlider.onValueChanged,
                new UnityEngine.Events.UnityAction<float>(menu.OnTimeOfDayChanged));

            for (int i = 0; i < page.Weather.Length; i++)
            {
                BindInt(page.Weather[i], start.SelectWeather, i);
            }

            BindBack(page.Back, panels);
        }

        private static void WireSettings(
            SettingsPage page, StartScreen start, PauseMenu menu, MenuPanels panels, DriveHints hints)
        {
            Bind(page.Steering, menu, nameof(PauseMenu.CycleSteering));
            Bind(page.Pedals, menu, nameof(PauseMenu.CyclePedals));
            Bind(page.Drift, menu, nameof(PauseMenu.ToggleDriftHelp));
            Bind(page.Gears, menu, nameof(PauseMenu.ToggleGearbox));
            Bind(page.LeftHanded, menu, nameof(PauseMenu.ToggleLeftHanded));
            BindPage(page.Arrange, panels, MenuPage.Layout);
            Bind(page.Recalibrate, menu, nameof(PauseMenu.RecalibrateTilt));
            Bind(page.Quiet, menu, nameof(PauseMenu.ToggleQuietHud));
            Bind(page.Language, menu, nameof(PauseMenu.CycleLanguage));
            Bind(page.Hints, hints, nameof(DriveHints.Again));
            Bind(page.RaceMusic, menu, nameof(PauseMenu.ToggleRaceMusic));
            Bind(page.Haptics, menu, nameof(PauseMenu.ToggleHaptics));
            Bind(page.Ghost, menu, nameof(PauseMenu.ToggleGhost));
            Bind(page.FrameRate, menu, nameof(PauseMenu.ToggleHoldFrameRate));
            OnSlide(page.SeatHeight, menu.OnSeatHeightChanged);
            OnSlide(page.SeatLens, menu.OnSeatLensChanged);

            for (int i = 0; i < page.Quality.Length; i++)
            {
                BindInt(page.Quality[i], start.SelectQuality, i);
            }

            OnSlide(page.Sensitivity, menu.OnSteerSensitivityChanged);
            OnSlide(page.Master, menu.OnMasterVolumeChanged);
            OnSlide(page.Vehicle, menu.OnVehicleVolumeChanged);
            OnSlide(page.Interface, menu.OnInterfaceVolumeChanged);
            OnSlide(page.Music, menu.OnMusicVolumeChanged);
            BindBack(page.Back, panels);
        }

        private static void OnSlide(Slider slider, UnityEngine.Events.UnityAction<float> call)
        {
            UnityEditor.Events.UnityEventTools.AddPersistentListener(slider.onValueChanged, call);
        }

        private static void WireLayout(LayoutPage page, MenuPanels panels)
        {
            Bind(page.Smaller, page.Editor, nameof(HudLayoutEditor.Smaller));
            Bind(page.Larger, page.Editor, nameof(HudLayoutEditor.Larger));
            Bind(page.Reset, page.Editor, nameof(HudLayoutEditor.ResetLayout));
            BindBack(page.Back, panels);
        }

        private static void WirePaused(
            PausedPage page, PauseMenu menu, MenuPanels panels, GameObject pauseButton, MultiplayerScreen together,
            EventsScreen events)
        {
            Bind(page.Career, events, nameof(EventsScreen.OpenNext));
            BindPage(page.Ladder, panels, MenuPage.Ladder);
            Bind(pauseButton.GetComponent<Button>(), menu, nameof(PauseMenu.Toggle));
            Bind(page.Resume, menu, nameof(PauseMenu.Resume));
            Bind(page.Respawn, menu, nameof(PauseMenu.Respawn));
            Bind(page.Photo, menu, nameof(PauseMenu.OpenPhoto));
            Bind(page.Trip, menu, nameof(PauseMenu.OpenStart));
            Bind(page.Settings, menu, nameof(PauseMenu.OpenSettings));
            BindPage(page.Garage, panels, MenuPage.Garage);
            BindPage(page.Map, panels, MenuPage.Map);
            BindPage(page.Journey, panels, MenuPage.Journey);
            BindPage(page.Together, panels, MenuPage.Multiplayer);
            Bind(page.Together, together, nameof(MultiplayerScreen.Open));
        }

        /// <summary>
        /// Hands every fixed label to the localiser, and names the ones nobody has translated. Place names are not
        /// translated and are left out of the complaint.
        /// </summary>
        private static void BuildLocalizer(Canvas canvas, IReadOnlyList<string> places)
        {
            var labels = new List<Text>();
            var keys = new List<string>();
            var missing = new List<string>();

            foreach (Text text in canvas.GetComponentsInChildren<Text>(true))
            {
                string caption = text.text;
                if (UiText.Has(caption))
                {
                    labels.Add(text);
                    keys.Add(caption);
                    continue;
                }

                bool wordy = System.Text.RegularExpressions.Regex.IsMatch(caption, "[A-Za-z]{3,}");
                bool place = false;
                for (int i = 0; i < places.Count; i++)
                {
                    place |= places[i] == caption;
                }

                if (wordy && !place && caption != "HORIZON" && caption != "Version")
                {
                    missing.Add(caption);
                }
            }

            UiLocalizer localizer = canvas.gameObject.AddComponent<UiLocalizer>();
            localizer.SetLabels(labels.ToArray(), keys.ToArray());
            EditorUtility.SetDirty(localizer);

            Debug.Log($"[Horizon] Languages: {labels.Count} fixed labels in English and German.");
            if (missing.Count > 0)
            {
                Debug.LogWarning("[Horizon] These labels have no German text in UiText and will stay English: "
                                 + string.Join(" | ", missing));
            }
        }

        private static void SetHeight(GameObject row, float height)
        {
            LayoutElement element = row.GetComponent<LayoutElement>();
            element.preferredHeight = height;
            element.minHeight = height;
        }

        private static RectTransform Line(RectTransform parent, string name, float height)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            TouchUiSetup.Row(go, height);
            var line = go.AddComponent<HorizontalLayoutGroup>();
            line.spacing = TouchUiSetup.MenuRowSpacing;
            line.childAlignment = TextAnchor.MiddleCenter;
            line.childControlWidth = true;
            line.childControlHeight = true;
            line.childForceExpandWidth = true;
            line.childForceExpandHeight = true;
            return (RectTransform)go.transform;
        }

        /// <summary>A heading with a figure at its right-hand end.</summary>
        private static Text ValueHeading(RectTransform parent, string caption)
        {
            Text heading = Heading(parent, caption);
            Text value = TouchUiSetup.Label((RectTransform)heading.transform, "18:00", 30);
            value.alignment = TextAnchor.MiddleRight;
            return value;
        }

        private sealed class UpdatePage
        {
            public RectTransform Panel;
            public Text Status;
            public Text Notes;
            public Button Download;
            public Text DownloadLabel;
            public Button Back;
        }

        /// <summary>
        /// Which version is running, and the newer one if there is one.
        ///
        /// <para>The page is built for both outcomes and <c>UpdateScreen</c> decides which one it is
        /// showing: the notes and the download button are switched off unless GitHub actually answered
        /// with something newer. Building it the other way — a page that only exists when an update
        /// does — would mean generating scene content at run time, which is the one thing the rest of
        /// this file exists to avoid.</para>
        /// </summary>
        private static UpdatePage BuildUpdatePage(RectTransform parent, Sprite box)
        {
            var page = new UpdatePage();
            page.Panel = Page(parent, "UpdatePanel", "UPDATE");

            // Two lines' worth of height: every state but the first says something about the running
            // version and something about GitHub, and a row sized for one line would clip the second.
            page.Status = TouchUiSetup.MenuLabel(page.Panel, "Checking for updates...", 28, 84f);

            page.Notes = TouchUiSetup.MenuLabel(page.Panel, string.Empty, 22, 160f);
            page.Notes.alignment = TextAnchor.UpperLeft;
            page.Notes.color = new Color(1f, 1f, 1f, 0.72f);
            page.Notes.horizontalOverflow = HorizontalWrapMode.Wrap;
            page.Notes.verticalOverflow = VerticalWrapMode.Truncate;

            page.Download = TouchUiSetup.MenuButton(page.Panel, "Download", box, "Download");
            Accent(page.Download);
            page.DownloadLabel = page.Download.GetComponentInChildren<Text>();

            page.Back = BackButton(page.Panel, box);
            return page;
        }

        private static void WireUpdate(UpdatePage page, UpdateScreen updates, MenuPanels panels)
        {
            Bind(page.Download, updates, nameof(UpdateScreen.Download));
            BindBack(page.Back, panels);
        }

        /// <summary>
        /// Wires the two rooms pages.
        ///
        /// <para><b>The six host rows get six differently named methods rather than one taking an
        /// index.</b> A persistent listener can carry an int, which is how every other list in this
        /// file works — but those lists are fixed and this one changes while the page is open, so the
        /// row a listener was bound to is not the host it is showing by the time it is tapped. The
        /// index is read at the moment of the tap instead, off what is on screen.</para>
        ///
        /// <para>Opening and closing are bound <i>beside</i> the page navigation rather than instead of
        /// it, which is the arrangement the place page already uses to scroll itself to the chosen
        /// row. Here it is what starts and stops listening for hosts — and therefore what takes and
        /// gives back Android's Wi-Fi multicast lock.</para>
        /// </summary>
        private static void WireMultiplayer(
            MultiplayerPage page, RoomPage room, MultiplayerScreen screen, MenuPanels panels)
        {
            Bind(page.Host, screen, nameof(MultiplayerScreen.HostGame));
            Bind(page.Join, screen, nameof(MultiplayerScreen.JoinTyped));

            string[] rowMethods =
            {
                nameof(MultiplayerScreen.JoinRow0),
                nameof(MultiplayerScreen.JoinRow1),
                nameof(MultiplayerScreen.JoinRow2),
                nameof(MultiplayerScreen.JoinRow3),
                nameof(MultiplayerScreen.JoinRow4),
                nameof(MultiplayerScreen.JoinRow5),
            };

            for (int i = 0; i < page.Hosts.Length && i < rowMethods.Length; i++)
            {
                Bind(page.Hosts[i], screen, rowMethods[i]);
            }

            BindBack(page.Back, panels);
            Bind(page.Back, screen, nameof(MultiplayerScreen.Close));

            Bind(room.Drive, screen, nameof(MultiplayerScreen.Drive));
            Bind(room.Leave, screen, nameof(MultiplayerScreen.LeaveRoom));
            BindBack(room.Back, panels);
        }

        /// <summary>
        /// Every button whose job is to go back, recorded as it is wired.
        ///
        /// <para>Static, so it is cleared at the top of <see cref="Build"/> — a static list in an editor
        /// tool lives for the whole session and a second rebuild would otherwise be wiring sounds to
        /// buttons destroyed by the first.</para>
        /// </summary>
        private static readonly List<Button> BackButtons = new List<Button>();

        /// <summary>
        /// Records that a button's job is to go back, whatever it happens to be wired to.
        ///
        /// <para>Called from <see cref="BindBack"/>, which is most of them, and by hand from the two
        /// that close a page through <c>PauseMenu</c> rather than through <c>MenuPanels</c>. The
        /// alternative is matching on the name "Back", which would be a rule about a string where this
        /// is a rule about what the button does — and the two would agree until somebody renamed
        /// one.</para>
        /// </summary>
        private static void GoesBack(Button button)
        {
            if (button != null)
            {
                BackButtons.Add(button);
            }
        }

        /// <summary>
        /// The source and the component that owns the two menu clips.
        ///
        /// <para>On the canvas object itself, beside <c>PauseMenu</c> and the rest, so the fallback in
        /// <c>UiAudio.Awake</c> finds it. 2D — <c>spatialBlend</c> zero — because a button is not
        /// anywhere, and the only <c>AudioListener</c> in this game is on the chase camera out in the
        /// world.</para>
        /// </summary>
        private static UiAudio BuildAudio(Canvas canvas)
        {
            AudioSource source = canvas.gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.dopplerLevel = 0f;
            source.bypassReverbZones = true;

            UiAudio audio = canvas.gameObject.AddComponent<UiAudio>();

            HorizonAssetUtility.Configure(audio, serialized =>
                serialized.FindProperty("source").objectReferenceValue = source);

            return audio;
        }

        /// <summary>
        /// Gives every button on the canvas a sound.
        ///
        /// <para><b>Swept rather than wired one at a time.</b> There are sixty-odd of them across
        /// fourteen pages and they are built by a dozen different helpers; a call beside each is a
        /// dozen places to forget one, and what that produces is a single silent button nobody can
        /// account for. The sweep takes every <c>Button</c> under the canvas, so a page added later is
        /// covered by having been built.</para>
        ///
        /// <para><b>No picture can check this</b>, so it is a count and a warning at nought — the same
        /// argument the wind, the forks and the tagged surfaces each make for their own. A menu that has
        /// gone silent looks exactly like one that has not.</para>
        /// </summary>
        private static void WireSounds(Canvas canvas, UiAudio audio)
        {
            Button[] buttons = canvas.GetComponentsInChildren<Button>(true);
            int forward = 0;

            for (int i = 0; i < buttons.Length; i++)
            {
                if (BackButtons.Contains(buttons[i]))
                {
                    continue;
                }

                Bind(buttons[i], audio, nameof(UiAudio.Tap));
                forward++;
            }

            for (int i = 0; i < BackButtons.Count; i++)
            {
                Bind(BackButtons[i], audio, nameof(UiAudio.Back));
            }

            if (buttons.Length == 0)
            {
                Debug.LogWarning(
                    "[Horizon] No buttons on the canvas took a sound. A silent menu is indistinguishable "
                    + "from one that works, so this is a count rather than something a picture could "
                    + "say. MenuUiSetup.WireSounds is the sweep.");
                return;
            }

            Debug.Log($"[Horizon] Menu sounds: {forward} buttons tap, {BackButtons.Count} go back, "
                      + "both clips synthesised at load.");
        }

        private static void Bind(Button button, MonoBehaviour target, string method)
        {
            var call = System.Delegate.CreateDelegate(
                typeof(UnityEngine.Events.UnityAction), target, method) as UnityEngine.Events.UnityAction;

            UnityEditor.Events.UnityEventTools.AddPersistentListener(button.onClick, call);
        }

        /// <summary>
        /// Wires a button to an int-taking method with the index baked into the saved event.
        ///
        /// <para>The pattern the spawn buttons have always used, now doing most of the work in this
        /// file: car, paint, place, weather, quality and page navigation are all "one method, an index
        /// per button". The alternative is a method per row and a rebuild every time a row is added.</para>
        /// </summary>
        private static void BindInt(
            Button button, UnityEngine.Events.UnityAction<int> method, int index)
        {
            UnityEditor.Events.UnityEventTools.AddIntPersistentListener(button.onClick, method, index);
        }

        private static void BindPage(Button button, MenuPanels panels, MenuPage page)
        {
            // Show(int), explicitly. MenuPanels also has a Show(MenuPage) overload for callers holding
            // the enum, but a persistent listener can only serialize an int argument.
            BindInt(button, panels.Show, (int)page);
        }

        private static void BindBack(Button button, MenuPanels panels)
        {
            Bind(button, panels, nameof(MenuPanels.Back));
            GoesBack(button);
        }

        // --- Row builders.

        /// <summary>
        /// A summary row on the front page: what the setting is called on the left, what it is currently
        /// set to on the right, and the whole row a button into that page.
        /// </summary>
        private static Button SummaryRow(
            RectTransform parent, Sprite box, string caption, float height, out Text value)
        {
            RectTransform rect = TouchUiSetup.Panel(parent, caption, box, TouchUiSetup.MenuTint,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(560f, height), Vector2.zero);

            TouchUiSetup.Row(rect.gameObject, height);

            Text name = TouchUiSetup.Label(rect, caption, 30);
            name.alignment = TextAnchor.MiddleLeft;
            ((RectTransform)name.transform).offsetMin = new Vector2(34f, 0f);

            value = TouchUiSetup.Label(rect, "—", 30);
            value.alignment = TextAnchor.MiddleRight;
            value.color = new Color(1f, 1f, 1f, 0.72f);
            ((RectTransform)value.transform).offsetMax = new Vector2(-34f, 0f);

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            return button;
        }

        /// <summary>
        /// A car row: a rendered side view on the left, the body's name on the right.
        ///
        /// <para>Taller than an ordinary menu row, because the point of it is the picture. A car at 96
        /// units is a dark smudge; at <see cref="CarRowHeight"/> the difference between a fastback and a
        /// pickup is the thing you notice first, which is the only reason to show it at all.</para>
        ///
        /// <para>The 590 is a hint, not a width: these sit inside a <c>HorizontalLayoutGroup</c> that
        /// controls and expands its children, so the pair share the panel between them. The thumbnail's
        /// inset is what actually has to be right, and it is half the picture's width plus a margin.</para>
        /// </summary>
        private static Button CarRow(
            RectTransform parent, Sprite box, Sprite thumbnail, string caption, string name)
        {
            const float thumbWidth = 178f;

            RectTransform rect = TouchUiSetup.Panel(parent, name, box, TouchUiSetup.MenuTint,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(590f, CarRowHeight), Vector2.zero);

            TouchUiSetup.Row(rect.gameObject, CarRowHeight);

            if (thumbnail != null)
            {
                // Height tied to the row rather than written out: preserveAspect fits the 2:1 sprite
                // inside whichever of the two is binding, and a slot taller than its row would have the
                // picture spilling over the panel edge instead of being letterboxed inside it.
                RectTransform art = TouchUiSetup.Panel(rect, "Thumb", thumbnail, Color.white,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(thumbWidth, CarRowHeight), new Vector2(thumbWidth * 0.5f + 8f, 0f));

                Image image = art.GetComponent<Image>();

                // Simple, not Sliced: a photograph of a car has no nine-slice borders, and stretching one
                // as though it did is how a preview stops resembling what it previews.
                image.type = Image.Type.Simple;
                image.preserveAspect = true;
                image.raycastTarget = false;
            }

            Text label = TouchUiSetup.Label(rect, caption, 25);
            label.alignment = TextAnchor.MiddleRight;
            ((RectTransform)label.transform).offsetMax = new Vector2(-18f, 0f);

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            return button;
        }

        private const int SwatchesAcross = 8;

        /// <summary>
        /// Clear panels where a last row runs out, so that what is in it stays as wide as in the rows above.
        /// An empty object would not do: a layout gives a panel with a picture on it a little more.
        /// </summary>
        private static void FillRow(RectTransform row, Sprite box, int count)
        {
            for (int i = 0; i < count; i++)
            {
                TouchUiSetup.Panel(row, "Empty", box, Color.clear, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(150f, 84f), Vector2.zero).GetComponent<Image>().raycastTarget = false;
            }
        }

        /// <summary>
        /// One row of colour swatches.
        ///
        /// <para>Each swatch carries its own colour, so it cannot be tinted to show that it is selected —
        /// that would repaint it. It gets an outline child instead, inactive until chosen, which
        /// <c>StartScreen.RefreshAll</c> switches. That child being at index 0 is the contract between
        /// the two, so a two-tone paint's roof is parented after it.</para>
        /// </summary>
        private static Button[] SwatchRow(
            RectTransform parent, Sprite box, CarPaintPalette.Paint[] colours, int start, int count)
        {
            const float height = 84f;

            var rowObject = new GameObject($"Swatches{start}", typeof(RectTransform));
            rowObject.transform.SetParent(parent, false);

            var row = (RectTransform)rowObject.transform;
            TouchUiSetup.Row(rowObject, height);

            var layout = rowObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 16f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;

            var buttons = new Button[count];

            for (int i = 0; i < count; i++)
            {
                CarPaintPalette.Paint paint = colours[start + i];
                Color colour = paint.Colour;

                RectTransform swatch = TouchUiSetup.Panel(row, $"Paint{start + i}", box,
                    new Color(colour.r, colour.g, colour.b, 1f),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(150f, height), Vector2.zero);

                // Child 0, whatever else is parented here — see the note above.
                RectTransform tick = TouchUiSetup.Panel(swatch, "Selected", box, TouchUiSetup.GlyphTint,
                    new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(56f, 8f), new Vector2(0f, 14f));

                tick.GetComponent<Image>().raycastTarget = false;
                tick.gameObject.SetActive(false);

                if (paint.TwoTone)
                {
                    RectTransform roof = TouchUiSetup.Panel(swatch, "Roof", box, paint.Roof,
                        new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                        new Vector2(64f, 24f), new Vector2(0f, -22f));
                    roof.GetComponent<Image>().raycastTarget = false;
                }

                buttons[i] = swatch.gameObject.AddComponent<Button>();
                buttons[i].targetGraphic = swatch.GetComponent<Image>();
            }

            FillRow(row, box, SwatchesAcross - count);
            return buttons;
        }

        /// <summary>Several buttons on one line. A long caption shrinks into its button.</summary>
        private static Button[] ButtonRow(RectTransform parent, Sprite box, float height, params string[] pairs)
        {
            RectTransform line = Line(parent, $"{pairs[0]}Row", height);
            var buttons = new Button[pairs.Length / 2];
            for (int i = 0; i < buttons.Length; i++)
            {
                buttons[i] = TouchUiSetup.MenuButton(line, pairs[i * 2], box, pairs[i * 2 + 1]);
                SetHeight(buttons[i].gameObject, height);
                Text text = buttons[i].GetComponentInChildren<Text>();
                text.resizeTextForBestFit = true;
                text.resizeTextMinSize = 18;
                text.resizeTextMaxSize = 29;
                ((RectTransform)text.transform).offsetMin = new Vector2(12f, 0f);
                ((RectTransform)text.transform).offsetMax = new Vector2(-12f, 0f);
            }

            return buttons;
        }

        /// <summary>Paints a button in the accent colour. For the one button on a page that is the point.</summary>
        private static void Accent(Button button)
        {
            Image image = button.GetComponent<Image>();
            if (image != null)
            {
                image.color = TouchUiSetup.AccentTint;
            }
        }
    }
}

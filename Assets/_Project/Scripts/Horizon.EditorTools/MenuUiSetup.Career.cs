using System.Collections.Generic;
using Horizon.Career;
using Horizon.Game;
using Horizon.Vehicle;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Horizon.EditorTools
{
    /// <summary>The pages the career and the races are run from.</summary>
    public static partial class MenuUiSetup
    {
        private const float CardWidth = 860f;
        private const float EventRow = 74f;

        private static Sprite Star => HorizonAssetUtility.LoadOrCreateGlyphSprite($"{SpriteFolder}/UI_Star.png", "star");
        private static Sprite Coin => HorizonAssetUtility.LoadOrCreateGlyphSprite($"{SpriteFolder}/UI_Coin.png", "coin");
        private static Sprite Spanner => HorizonAssetUtility.LoadOrCreateGlyphSprite($"{SpriteFolder}/UI_Spanner.png", "spanner");
        private static Sprite Flag => HorizonAssetUtility.LoadOrCreateGlyphSprite($"{SpriteFolder}/UI_Flag.png", "flag");

        /// <summary>Hands a component its parts by the names of its fields: one object, or an array of them.</summary>
        private static void Wire(Object target, params (string Field, object Value)[] parts)
        {
            HorizonAssetUtility.Configure(target, serialized =>
            {
                foreach ((string field, object value) in parts)
                {
                    SerializedProperty property = serialized.FindProperty(field);
                    if (property == null)
                    {
                        Debug.LogError($"[Horizon] {target.GetType().Name} has no field '{field}'.");
                    }
                    else if (value is Color colour)
                    {
                        property.colorValue = colour;
                    }
                    else if (value is Object[] many)
                    {
                        HorizonAssetUtility.SetObjectArray(serialized, field, many);
                    }
                    else
                    {
                        property.objectReferenceValue = (Object)value;
                        if (value == null || (Object)value == null)
                        {
                            Debug.LogError($"[Horizon] {target.GetType().Name}.{field} was given nothing.");
                        }
                    }
                }
            });
        }

        /// <summary>A card on the right half of a page, with a column of rows on it.</summary>
        private static RectTransform Card(RectTransform column, Sprite box, string name, float height, float width = CardWidth)
        {
            RectTransform card = TouchUiSetup.Panel(column.parent, name, box, TouchUiSetup.PanelTint,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(width, height),
                new Vector2(-70f - width * 0.5f, -ColumnTop - height * 0.5f));
            var inner = new GameObject("Rows", typeof(RectTransform));
            inner.transform.SetParent(card, false);
            var rect = (RectTransform)inner.transform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(-72f, 0f);
            rect.anchoredPosition = new Vector2(0f, -30f);
            Stack(inner, true);
            return rect;
        }

        private static Text Words(RectTransform parent, int size, float height, Color colour, bool bold = false)
        {
            Text text = TouchUiSetup.MenuLabel(parent, string.Empty, size, height);
            text.color = colour;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Mathf.Min(18, size);
            text.resizeTextMaxSize = size;
            if (bold)
            {
                text.font = TouchUiSetup.BoldFont();
            }

            return text;
        }

        private static readonly Color Soft = new Color(1f, 1f, 1f, 0.72f);

        private static RectTransform Bare(RectTransform parent, string name, float height)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            TouchUiSetup.Row(go, height);
            return (RectTransform)go.transform;
        }

        private static Image Icon(RectTransform parent, string name, Sprite sprite, Color tint, float size, Vector2 anchor, float x)
        {
            Image image = TouchUiSetup.Panel(parent, name, sprite, tint, anchor, anchor,
                new Vector2(size, size), new Vector2(x, 0f)).GetComponent<Image>();
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>Level, purse and what comes next. Two lines and a bar.</summary>
        private static CareerHeader BuildCareerHeader(RectTransform parent, Sprite box)
        {
            RectTransform row = Bare(parent, "CareerHeader", 78f);
            Text level = TouchUiSetup.Label(row, string.Empty, 28);
            level.alignment = TextAnchor.UpperLeft;
            level.font = TouchUiSetup.BoldFont();
            Text credits = TouchUiSetup.Label(row, string.Empty, 28);
            credits.alignment = TextAnchor.UpperRight;
            RectTransform track = TouchUiSetup.Panel(row, "Track", box, new Color(1f, 1f, 1f, 0.12f),
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 10f), new Vector2(0f, -4f));
            track.GetComponent<Image>().raycastTarget = false;
            RectTransform bar = TouchUiSetup.Panel(track, "Bar", box, TouchUiSetup.AccentTint,
                Vector2.zero, new Vector2(0.3f, 1f), Vector2.zero, Vector2.zero);
            bar.GetComponent<Image>().raycastTarget = false;
            Text next = TouchUiSetup.Label(row, string.Empty, 22);
            next.alignment = TextAnchor.LowerLeft;
            next.color = Soft;
            CareerHeader header = row.gameObject.AddComponent<CareerHeader>();
            header.SetParts(level, credits, next, bar);
            EditorUtility.SetDirty(header);
            return header;
        }

        // --- The first car -------------------------------------------------------------------------------

        private static StarterScreen BuildStarterPage(
            RectTransform parent, Sprite box, GarageStage stage, StartScreen start, MenuPanels panels, List<GameObject> list)
        {
            RectTransform column = Page(parent, "StarterPanel", "Your first car");
            Heading(column, "One of these is yours. All others are earned on the road.");
            Gap(column, 10f);
            StarterScreen screen = column.parent.gameObject.AddComponent<StarterScreen>();
            int[] starters = CarCatalog.Starters;
            var rows = new Button[starters.Length];
            for (int i = 0; i < starters.Length; i++)
            {
                string name = CarCatalog.All[starters[i]].Name;
                Sprite thumb = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/CarThumb_{name}.png");
                rows[i] = CarRow(column, box, thumb, name, $"Starter{i}");
                SetHeight(rows[i].gameObject, 128f);
                rows[i].GetComponentInChildren<Text>().fontSize = 32;
                BindInt(rows[i], screen.Pick, i);
            }

            Gap(column, 6f);
            Text detail = Words(column, 27, 40f, Soft);
            Gap(column, 10f);
            Button take = TouchUiSetup.MenuButton(column, "Take", box, "Take this one");
            Accent(take);
            SetHeight(take.gameObject, 112f);
            Bind(take, screen, nameof(StarterScreen.Take));
            Wire(screen, ("stage", stage), ("start", start), ("panels", panels), ("rows", Backgrounds(rows)),
                ("detail", detail), ("chosen", TouchUiSetup.AccentTint), ("other", TouchUiSetup.MenuTint));
            Register(list, MenuPage.CarChoice, column);
            return screen;
        }

        // --- The ladder -----------------------------------------------------------------------------------

        private static void BuildLadderPage(RectTransform parent, Sprite box, MenuPanels panels, List<GameObject> list)
        {
            RectTransform column = Page(parent, "LadderPanel", "The ladder");
            column.sizeDelta = new Vector2(1780f, 0f);
            Shade(column, 0.97f);
            BuildCareerHeader(column, box);
            const float RowTall = 118f;
            RectTransform content = TouchUiSetup.ScrollList(column, "Levels", 50, RowTall);
            var viewport = (RectTransform)content.parent;
            SetHeight(viewport.gameObject, 660f);

            var rows = new Image[LevelCurve.MaxLevel];
            var groups = new CanvasGroup[rows.Length];
            var states = new Text[rows.Length];
            var names = new List<Text>();
            var levels = new List<int>();
            var rungsOf = new List<int>();
            CarPaintPalette.Paint[] paints = CarPaintPalette.All;
            for (int i = 0; i < rows.Length; i++)
            {
                int level = i + 1;
                RectTransform row = TouchUiSetup.Panel(content, $"Level{level}", box, TouchUiSetup.MenuTint,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(1780f, RowTall), Vector2.zero);
                TouchUiSetup.Row(row.gameObject, RowTall);
                rows[i] = row.GetComponent<Image>();
                groups[i] = row.gameObject.AddComponent<CanvasGroup>();
                Text number = TouchUiSetup.Label(row, level.ToString(), 50);
                number.font = TouchUiSetup.BoldFont();
                number.alignment = TextAnchor.UpperLeft;
                ((RectTransform)number.transform).offsetMin = new Vector2(28f, 0f);
                ((RectTransform)number.transform).offsetMax = new Vector2(0f, -10f);
                states[i] = TouchUiSetup.Label(row, string.Empty, 20);
                states[i].alignment = TextAnchor.LowerLeft;
                states[i].color = Soft;
                ((RectTransform)states[i].transform).offsetMin = new Vector2(28f, 12f);

                List<Rung> rungs = CareerRules.RungsAt(level);
                float wide = Mathf.Min(300f, 1560f / Mathf.Max(1, rungs.Count));
                for (int r = 0; r < rungs.Count; r++)
                {
                    RectTransform chip = TouchUiSetup.Panel(row, $"Rung{r}", box, new Color(0f, 0f, 0f, 0.18f),
                        new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(wide - 10f, RowTall - 16f),
                        new Vector2(200f + wide * (r + 0.5f), 0f));
                    chip.GetComponent<Image>().raycastTarget = false;
                    Rung rung = rungs[r];
                    RungPicture(chip, box, rung, paints);
                    Text name = TouchUiSetup.Label(chip, string.Empty, 20);
                    name.alignment = TextAnchor.LowerCenter;
                    name.resizeTextForBestFit = true;
                    name.resizeTextMinSize = 13;
                    name.resizeTextMaxSize = 20;
                    ((RectTransform)name.transform).offsetMin = new Vector2(6f, 6f);
                    ((RectTransform)name.transform).offsetMax = new Vector2(-6f, -66f);
                    names.Add(name);
                    levels.Add(level);
                    rungsOf.Add(r);
                }
            }

            LadderScreen screen = column.parent.gameObject.AddComponent<LadderScreen>();
            screen.SetParts(rows, groups, states, names.ToArray(), levels.ToArray(), rungsOf.ToArray(),
                viewport.GetComponent<ScrollRect>(), new Color(0.45f, 0.70f, 0.45f, 0.20f), TouchUiSetup.MenuTint,
                new Color(0.86f, 0.36f, 0.17f, 0.42f));
            EditorUtility.SetDirty(screen);
            BindBack(BackButton(column, box), panels);
            Register(list, MenuPage.Ladder, column);
            Debug.Log($"[Horizon] Ladder: {rows.Length} levels with {names.Count} things on them.");
        }

        private static void Shade(RectTransform column, float alpha)
        {
            GradientGraphic shade = column.parent.GetComponentInChildren<GradientGraphic>();
            Color tint = TouchUiSetup.PanelTint;
            shade.color = new Color(tint.r, tint.g, tint.b, alpha);
            shade.Set(0.96f, false);
        }

        private static void RungPicture(RectTransform chip, Sprite box, Rung rung, CarPaintPalette.Paint[] paints)
        {
            var top = new Vector2(0.5f, 1f);
            Sprite sprite = rung.Kind == RungKind.Credits ? Coin
                : rung.Kind == RungKind.Chapter ? Flag
                : rung.Kind == RungKind.Rim ? HorizonAssetUtility.LoadOrCreateWheelSprite($"{SpriteFolder}/UI_Wheel.png")
                : rung.Kind == RungKind.Car ? AssetDatabase.LoadAssetAtPath<Sprite>(
                    $"{SpriteFolder}/CarThumb_{CarCatalog.All[rung.Index].Name}.png")
                : Spanner;
            if (sprite == null)
            {
                sprite = Flag;
            }

            var size = new Vector2(rung.Kind == RungKind.Car ? 132f : 54f, rung.Kind == RungKind.Car ? 66f : 54f);
            Color tint = rung.Kind == RungKind.Credits ? new Color(0.95f, 0.76f, 0.34f)
                : rung.Kind == RungKind.Chapter ? new Color(0.98f, 0.45f, 0.20f)
                : rung.Kind == RungKind.Look ? new Color(0.62f, 0.78f, 0.95f) : Color.white;
            if (rung.Kind == RungKind.Paint || rung.Kind == RungKind.Colour)
            {
                sprite = box;
                size = new Vector2(74f, 46f);
                tint = rung.Kind == RungKind.Paint && rung.Index < paints.Length
                    ? paints[rung.Index].Colour : new Color(0.80f, 0.40f, 0.75f);
                tint.a = 1f;
            }

            RectTransform art = TouchUiSetup.Panel(chip, "Art", sprite, tint, top, top, size, new Vector2(0f, -36f));
            Image image = art.GetComponent<Image>();
            image.raycastTarget = false;
            if (sprite != box)
            {
                image.type = Image.Type.Simple;
                image.preserveAspect = true;
            }

            if (rung.Kind == RungKind.Paint && rung.Index < paints.Length && paints[rung.Index].TwoTone)
            {
                TouchUiSetup.Panel(art, "Roof", box, paints[rung.Index].Roof, top, top, new Vector2(50f, 16f),
                    new Vector2(0f, -10f)).GetComponent<Image>().raycastTarget = false;
            }
        }

        // --- Events ----------------------------------------------------------------------------------------

        private static EventsScreen BuildEventsPage(
            RectTransform parent, Sprite box, MenuPanels panels, List<GameObject> list)
        {
            RectTransform column = Page(parent, "EventsPanel", "Events");
            EventsScreen screen = column.parent.gameObject.AddComponent<EventsScreen>();
            BuildCareerHeader(column, box);
            Button[] chapters = ButtonRow(column, box, 60f,
                "Chapter1", "1", "Chapter2", "2", "Chapter3", "3", "Chapter4", "4", "Chapter5", "5", "Chapter6", "6");
            for (int i = 0; i < chapters.Length; i++)
            {
                BindInt(chapters[i], screen.ShowChapter, i);
            }

            Text chapterName = Words(column, 28, 36f, Color.white, true);
            Text chapterDetail = Words(column, 24, 30f, Soft);
            RectTransform content = TouchUiSetup.ScrollList(column, "EventList", EventsScreen.Rows, EventRow);
            SetHeight(content.parent.gameObject, 500f);

            var rows = new Image[EventsScreen.Rows];
            var names = new Text[rows.Length];
            var infos = new Text[rows.Length];
            var stars = new Image[rows.Length * 3];
            for (int i = 0; i < rows.Length; i++)
            {
                RectTransform row = TouchUiSetup.Panel(content, $"Event{i}", box, TouchUiSetup.MenuTint,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(ColumnWidth, EventRow), Vector2.zero);
                TouchUiSetup.Row(row.gameObject, EventRow);
                rows[i] = row.GetComponent<Image>();
                names[i] = TouchUiSetup.Label(row, string.Empty, 28);
                names[i].alignment = TextAnchor.UpperLeft;
                Inset(names[i], 26f, 0f, 150f, 8f);
                infos[i] = TouchUiSetup.Label(row, string.Empty, 21);
                infos[i].alignment = TextAnchor.LowerLeft;
                infos[i].color = Soft;
                Inset(infos[i], 26f, 9f, 150f, 0f);
                for (int star = 0; star < 3; star++)
                {
                    stars[i * 3 + star] = Icon(row, "Star", Star, Color.white, 34f, new Vector2(1f, 0.5f), -112f + 40f * star);
                }

                Button button = row.gameObject.AddComponent<Button>();
                button.targetGraphic = rows[i];
                BindInt(button, screen.SelectRow, i);
            }

            RectTransform card = Card(column, box, "EventCard", 930f);
            Text title = Words(card, 46, 58f, Color.white, true);
            RectTransform badge = TouchUiSetup.Panel(card.parent, "ClassBadge", box, Color.white, Vector2.one, Vector2.one,
                new Vector2(86f, 72f), new Vector2(-78f, -62f));
            Text letter = TouchUiSetup.Label(badge, "D", 46);
            letter.font = TouchUiSetup.BoldFont();
            Text course = Words(card, 28, 36f, Color.white);
            Text conditions = Words(card, 26, 34f, Soft);
            Text aim = Words(card, 26, 64f, Soft);
            aim.horizontalOverflow = HorizontalWrapMode.Wrap;
            var goalStars = new Image[3];
            var goals = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                RectTransform row = Bare(card, $"Goal{i}", 44f);
                goalStars[i] = Icon(row, "Star", Star, Color.white, 36f, new Vector2(0f, 0.5f), 20f);
                goals[i] = TouchUiSetup.Label(row, string.Empty, 28);
                goals[i].alignment = TextAnchor.MiddleLeft;
                Inset(goals[i], 58f, 0f, 0f, 0f);
            }

            Text reward = Words(card, 28, 72f, new Color(0.95f, 0.76f, 0.34f), true);
            Text best = Words(card, 24, 32f, Soft);
            Text yourCar = Words(card, 24, 32f, Soft);
            Button difficulty = SummaryRow(card, box, "Rivals", 64f, out Text level);
            Bind(difficulty, screen, nameof(EventsScreen.CycleDifficulty));
            Button there = SummaryRow(card, box, "Drive to the start line", 64f, out Text none);
            none.text = "›";
            Bind(there, screen, nameof(EventsScreen.DriveThere));
            Button go = TouchUiSetup.MenuButton(card, "Go", box, "Start");
            Accent(go);
            SetHeight(go.gameObject, 104f);
            Bind(go, screen, nameof(EventsScreen.Go));
            Text goLabel = go.GetComponentInChildren<Text>();
            goLabel.font = TouchUiSetup.BoldFont();
            goLabel.fontSize = 38;
            goLabel.resizeTextForBestFit = true;
            goLabel.resizeTextMaxSize = 38;
            goLabel.resizeTextMinSize = 20;

            BindBack(BackButton(column, box), panels);
            Wire(screen, ("chapters", Backgrounds(chapters)), ("chapterName", chapterName),
                ("chapterDetail", chapterDetail), ("rows", rows), ("names", names), ("infos", infos), ("stars", stars),
                ("list", content.parent.GetComponent<ScrollRect>()), ("title", title), ("course", course),
                ("conditions", conditions), ("aim", aim), ("goalStars", goalStars), ("goals", goals),
                ("reward", reward), ("best", best), ("yourCar", yourCar), ("classBadge", badge.GetComponent<Image>()),
                ("classLetter", letter), ("go", go), ("goLabel", goLabel), ("difficulty", level), ("panels", panels),
                ("chosen", TouchUiSetup.AccentTint), ("other", TouchUiSetup.MenuTint));
            Register(list, MenuPage.Events, column);
            return screen;
        }

        private static void Inset(Text text, float left, float bottom, float right, float top)
        {
            var rect = (RectTransform)text.transform;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        // --- The result --------------------------------------------------------------------------------------

        private static void BuildResultPage(
            RectTransform parent, Sprite box, EventsScreen events, MenuPanels panels, List<GameObject> list)
        {
            RectTransform column = Page(parent, "ResultPanel", "Result");
            ResultScreen screen = column.parent.gameObject.AddComponent<ResultScreen>();
            Text title = column.GetChild(0).GetComponent<Text>();
            Text headline = Words(column, 84, 100f, Color.white, true);
            Text detail = Words(column, 28, 36f, Soft);
            var stars = new Image[3];
            var goals = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                RectTransform row = Bare(column, $"Goal{i}", 44f);
                stars[i] = Icon(row, "Star", Star, Color.white, 38f, new Vector2(0f, 0.5f), 20f);
                goals[i] = TouchUiSetup.Label(row, string.Empty, 27);
                goals[i].alignment = TextAnchor.MiddleLeft;
                Inset(goals[i], 58f, 0f, 0f, 0f);
            }

            Gap(column, 8f);
            Button next = TouchUiSetup.MenuButton(column, "Next", box, "On to the next");
            Accent(next);
            SetHeight(next.gameObject, 100f);
            Bind(next, screen, nameof(ResultScreen.Next));
            Button[] pair = ButtonRow(column, box, 84f, "Again", "Once more", "DriveOn", "Drive on");
            Bind(pair[0], screen, nameof(ResultScreen.Again));
            Bind(pair[1], screen, nameof(ResultScreen.DriveOn));
            BuildCareerHeader(column, box);

            RectTransform card = Card(column, box, "PayCard", 790f);
            var boardRows = new GameObject[ResultScreen.BoardRows];
            var boardNames = new Text[boardRows.Length];
            var boardTimes = new Text[boardRows.Length];
            for (int i = 0; i < boardRows.Length; i++)
            {
                RectTransform row = Bare(card, $"Board{i}", 44f);
                boardRows[i] = row.gameObject;
                boardNames[i] = TouchUiSetup.Label(row, string.Empty, 29);
                boardNames[i].alignment = TextAnchor.MiddleLeft;
                boardTimes[i] = TouchUiSetup.Label(row, string.Empty, 29);
                boardTimes[i].alignment = TextAnchor.MiddleRight;
            }

            Text earned = Heading(card, "What it earned:  reputation  ·  credits");
            earned.color = Soft;
            var payNames = new Text[ResultScreen.PayRows];
            var payValues = new Text[payNames.Length];
            for (int i = 0; i < payNames.Length; i++)
            {
                RectTransform row = Bare(card, $"Pay{i}", 38f);
                payNames[i] = TouchUiSetup.Label(row, string.Empty, 26);
                payNames[i].alignment = TextAnchor.MiddleLeft;
                payValues[i] = TouchUiSetup.Label(row, string.Empty, 26);
                payValues[i].alignment = TextAnchor.MiddleRight;
            }

            Text total = Words(card, 34, 48f, new Color(0.95f, 0.76f, 0.34f), true);
            Text levelUp = Words(card, 28, 44f, new Color(0.98f, 0.45f, 0.20f), true);

            Wire(screen, ("title", title), ("headline", headline), ("detail", detail), ("stars", stars), ("goals", goals),
                ("payNames", payNames), ("payValues", payValues), ("total", total), ("levelUp", levelUp),
                ("boardRows", boardRows), ("boardNames", boardNames), ("boardTimes", boardTimes), ("next", next),
                ("nextLabel", next.GetComponentInChildren<Text>()), ("again", pair[0].gameObject), ("events", events));
            Register(list, MenuPage.Result, column);
        }

        // --- Paused in a race --------------------------------------------------------------------------------

        private static void BuildRacePausedPage(
            RectTransform parent, Sprite box, PauseMenu menu, RaceDirector race, List<GameObject> list)
        {
            RectTransform column = Page(parent, "RacePausedPanel", "PAUSED");
            Button resume = TouchUiSetup.MenuButton(column, "Resume", box, "Resume");
            Accent(resume);
            SetHeight(resume.gameObject, 120f);
            Bind(resume, menu, nameof(PauseMenu.Resume));
            Button again = Plain(column, box, "Start over");
            Bind(again, race, nameof(RaceDirector.Restart));
            Wire(menu, ("startOver", again));
            Button back = Plain(column, box, "Back onto the course");
            Bind(back, race, nameof(RaceDirector.ResetFromMenu));
            Button settings = Plain(column, box, "Settings");
            Bind(settings, menu, nameof(PauseMenu.OpenSettings));
            Button leave = Plain(column, box, "Leave the race");
            Bind(leave, race, nameof(RaceDirector.Abandon));
            Register(list, MenuPage.RacePaused, column);
        }

        // --- A race with the room ----------------------------------------------------------------------------

        private static void BuildSharedRaceCard(RectTransform column, Sprite box, MultiplayerScreen screen)
        {
            RectTransform card = Card(column, box, "RaceCard", 880f);
            Text title = Words(card, 42, 54f, Color.white, true);
            Text detail = Words(card, 26, 34f, Soft);
            string[] rows = { "Course", "Laps", "Class", "Hour", "Weather", "Traffic" };
            var values = new Text[rows.Length];
            var arrows = new Button[rows.Length * 2];
            for (int i = 0; i < rows.Length; i++)
            {
                RectTransform row = TouchUiSetup.Panel(card, rows[i], box, TouchUiSetup.MenuTint,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(560f, 76f), Vector2.zero);
                TouchUiSetup.Row(row.gameObject, 76f);
                Text name = TouchUiSetup.Label(row, rows[i], 28);
                name.alignment = TextAnchor.MiddleLeft;
                Inset(name, 34f, 0f, 0f, 0f);
                values[i] = TouchUiSetup.Label(row, "—", 28);
                values[i].alignment = TextAnchor.MiddleCenter;
                Inset(values[i], 330f, 0f, 104f, 0f);
                values[i].resizeTextForBestFit = true;
                values[i].resizeTextMinSize = 20;
                values[i].resizeTextMaxSize = 28;
                arrows[i * 2] = Arrow(row, box, "Less", "‹", new Vector2(0f, 0.5f), 280f);
                arrows[i * 2 + 1] = Arrow(row, box, "More", "›", new Vector2(1f, 0.5f), -52f);
                BindInt(arrows[i * 2], screen.Less, i);
                BindInt(arrows[i * 2 + 1], screen.More, i);
            }

            Text note = Words(card, 23, 62f, Soft);
            note.horizontalOverflow = HorizontalWrapMode.Wrap;
            Button start = TouchUiSetup.MenuButton(card, "StartRace", box, "Start the race");
            Accent(start);
            SetHeight(start.gameObject, 100f);
            Bind(start, screen, nameof(MultiplayerScreen.StartRace));
            Wire(screen, ("raceTitle", title), ("raceDetail", detail), ("raceNote", note), ("raceValues", values),
                ("raceArrows", arrows), ("raceStart", start), ("raceStartLabel", start.GetComponentInChildren<Text>()));
        }

        private static Button Arrow(RectTransform row, Sprite box, string name, string caption, Vector2 anchor, float x)
        {
            RectTransform rect = TouchUiSetup.Panel(row, name, box, TouchUiSetup.MenuTint, anchor, anchor,
                new Vector2(92f, 72f), new Vector2(x, 0f));
            TouchUiSetup.Label(rect, caption, 40);
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            return button;
        }

        // --- The workshop -------------------------------------------------------------------------------------

        private static void BuildTuningPage(
            RectTransform parent, Sprite box, GarageStage stage, StartScreen start, MenuPanels panels, List<GameObject> list)
        {
            RectTransform column = Page(parent, "TuningPanel", "Workshop");
            TuningScreen screen = column.parent.gameObject.AddComponent<TuningScreen>();
            Text title = column.GetChild(0).GetComponent<Text>();
            BuildCareerHeader(column, box);
            var values = new Text[TuningScreen.Figures];
            var bars = new RectTransform[values.Length];
            var gains = new RectTransform[values.Length];
            string[] figures = { "Power", "Top speed", "0–100 km/h", "Grip", "Index" };
            for (int i = 0; i < figures.Length; i++)
            {
                FigureRow(column, box, figures[i], out values[i], out bars[i]);
                gains[i] = TouchUiSetup.Panel(bars[i].parent, "Gain", box, Color.green,
                    Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                gains[i].GetComponent<Image>().raycastTarget = false;
            }

            RectTransform[] tabs = Tabs(column, box, "Parts", "Set-up");
            var parts = new Button[PartCatalog.Kinds];
            var partStages = new Text[parts.Length];
            for (int from = 0; from < parts.Length; from += 3)
            {
                RectTransform line = Line(tabs[0], $"Parts{from}", 68f);
                for (int i = from; i < from + 3; i++)
                {
                    parts[i] = TouchUiSetup.MenuButton(line, $"Part{i}", box, PartCatalog.Names[i]);
                    SetHeight(parts[i].gameObject, 68f);
                    Text name = parts[i].GetComponentInChildren<Text>();
                    name.fontSize = 24;
                    name.alignment = TextAnchor.UpperCenter;
                    Inset(name, 4f, 0f, 4f, 8f);
                    partStages[i] = TouchUiSetup.Label((RectTransform)parts[i].transform, string.Empty, 19);
                    partStages[i].alignment = TextAnchor.LowerCenter;
                    partStages[i].color = Soft;
                    Inset(partStages[i], 4f, 8f, 4f, 0f);
                    BindInt(parts[i], screen.PickPart, i);
                }
            }

            // Under the car, where the hand goes once a part is chosen on the left.
            RectTransform card = TouchUiSetup.Panel(column.parent, "StageCard", box, TouchUiSetup.PanelTint,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(960f, 292f), new Vector2(-550f, 194f));
            MenuTabs turns = column.GetComponentInChildren<MenuTabs>(true);
            turns.SetBeside(0, card.gameObject);
            EditorUtility.SetDirty(turns);
            var rows = new GameObject("Rows", typeof(RectTransform));
            rows.transform.SetParent(card, false);
            var inner = (RectTransform)rows.transform;
            TouchUiSetup.Stretch(inner);
            inner.offsetMin = new Vector2(30f, 20f);
            inner.offsetMax = new Vector2(-30f, -18f);
            Stack(rows, false);
            Text partName = Words(inner, 32, 40f, Color.white, true);
            Text partDetail = Words(inner, 24, 32f, Soft);
            RectTransform stageLine = Line(inner, "Stages", 78f);
            var stages = new Button[PartCatalog.Stages + 2];
            var prices = new Text[stages.Length];
            for (int i = 0; i < stages.Length; i++)
            {
                stages[i] = TouchUiSetup.MenuButton(stageLine, $"Stage{i}", box, PartCatalog.StageNames[i]);
                SetHeight(stages[i].gameObject, 74f);
                Text name = stages[i].GetComponentInChildren<Text>();
                name.fontSize = 23;
                name.alignment = TextAnchor.UpperCenter;
                Inset(name, 2f, 0f, 2f, 9f);
                prices[i] = TouchUiSetup.Label((RectTransform)stages[i].transform, string.Empty, 18);
                prices[i].alignment = TextAnchor.LowerCenter;
                prices[i].color = Soft;
                prices[i].resizeTextForBestFit = true;
                prices[i].resizeTextMinSize = 12;
                prices[i].resizeTextMaxSize = 18;
                Inset(prices[i], 4f, 9f, 4f, 38f);
                BindInt(stages[i], screen.PickStage, i);
            }

            Button fit = TouchUiSetup.MenuButton(inner, "Fit", box, "Fit it");
            Accent(fit);
            SetHeight(fit.gameObject, 76f);
            Bind(fit, screen, nameof(TuningScreen.Fit));

            Button[] setups = ButtonRow(tabs[1], box, 58f, "Setup0", "Set-up 1", "Setup1", "Set-up 2", "Setup2", "Set-up 3");
            for (int i = 0; i < setups.Length; i++)
            {
                BindInt(setups[i], screen.PickSetup, i);
            }

            string[,] ends =
            {
                { "Short gears", "Long gears" }, { "Soft", "Hard springs" }, { "Low", "High" }, { "Steady", "Tail-happy" },
                { "Little wing", "Much wing" }, { "Long nitro", "Hard nitro" },
            };
            var sliders = new Slider[OwnedCar.Sliders];
            RectTransform pair = null;
            for (int i = 0; i < sliders.Length; i++)
            {
                if (i % 2 == 0)
                {
                    pair = Line(tabs[1], $"Pair{i}", 70f);
                    pair.GetComponent<HorizontalLayoutGroup>().spacing = 34f;
                }

                var half = new GameObject($"Half{i}", typeof(RectTransform));
                half.transform.SetParent(pair, false);
                Stack(half, false);
                half.GetComponent<VerticalLayoutGroup>().spacing = 8f;
                RectTransform words = Bare((RectTransform)half.transform, $"Ends{i}", 24f);
                Text low = TouchUiSetup.Label(words, ends[i, 0], 20);
                low.alignment = TextAnchor.LowerLeft;
                Text high = TouchUiSetup.Label(words, ends[i, 1], 20);
                high.alignment = TextAnchor.LowerRight;
                low.color = high.color = Soft;
                sliders[i] = TouchUiSetup.BuildTrackedSlider((RectTransform)half.transform, box, $"Tune{i}");
                sliders[i].minValue = -1f;
                sliders[i].maxValue = 1f;
                sliders[i].value = 0f;
                SetHeight(sliders[i].gameObject, 36f);
                OnSlide(sliders[i], screen.OnSlid);
            }

            BindBack(BackButton(column, box, "Done"), panels);
            Wire(screen, ("stage", stage), ("start", start), ("title", title), ("parts", Backgrounds(parts)),
                ("partStages", partStages), ("stages", Backgrounds(stages)), ("stagePrices", prices),
                ("partName", partName), ("partDetail", partDetail), ("values", values), ("bars", bars), ("gains", gains),
                ("fit", fit), ("fitLabel", fit.GetComponentInChildren<Text>()), ("sliders", sliders),
                ("setups", Backgrounds(setups)), ("chosen", TouchUiSetup.AccentTint), ("other", TouchUiSetup.MenuTint));
            Register(list, MenuPage.Tuning, column);
        }

        // --- The body shop ------------------------------------------------------------------------------------

        private static void BuildLookPage(
            RectTransform parent, Sprite box, GarageStage stage, StartScreen start, MenuPanels panels, List<GameObject> list)
        {
            RectTransform column = Page(parent, "LookPanel", "Body shop");
            LookScreen screen = column.parent.gameObject.AddComponent<LookScreen>();
            Text title = column.GetChild(0).GetComponent<Text>();
            BuildCareerHeader(column, box);
            RectTransform[] tabs = Tabs(column, box, "Bodywork", "Paintwork", "Extras");
            var kinds = new Button[LookCatalog.Kinds];
            var now = new Text[kinds.Length];
            KindRow(tabs[0], 0, 1);
            KindRow(tabs[0], 2, 3);
            KindRow(tabs[0], 4, 5);
            KindRow(tabs[0], 6, 7);
            KindRow(tabs[1], 8, 9);
            KindRow(tabs[2], 10, 11);
            KindRow(tabs[2], 12, 13);

            Button[] layers = ButtonRow(tabs[1], box, 52f, "Layer0", "Colour 1", "Layer1", "Colour 2", "Layer2", "Colour 3");
            var paints = new CarPaintPalette.Paint[CarLook.Swatches.Length];
            for (int i = 0; i < paints.Length; i++)
            {
                paints[i] = new CarPaintPalette.Paint($"Vinyl{i}", string.Empty, CarLook.Swatches[i], 0.5f, 0f);
            }

            var swatches = new Button[paints.Length];
            for (int from = 0; from < paints.Length; from += 8)
            {
                Button[] row = SwatchRow(tabs[1], box, paints, from, 8);
                row.CopyTo(swatches, from);
                SetHeight(row[0].transform.parent.gameObject, 58f);
            }

            for (int i = 0; i < layers.Length; i++)
            {
                BindInt(layers[i], screen.PickLayer, i);
            }

            for (int i = 0; i < swatches.Length; i++)
            {
                BindInt(swatches[i], screen.PickSwatch, i);
            }

            var own = new GameObject("Own", typeof(RectTransform), typeof(CanvasGroup));
            own.transform.SetParent(tabs[1], false);
            Stack(own, false);
            own.GetComponent<VerticalLayoutGroup>().spacing = 10f;
            var mixer = (RectTransform)own.transform;
            Text mixLabel = Words(mixer, 22, 30f, Soft);
            string[] parts = { "Hue", "Saturation", "Brightness" };
            var mix = new Slider[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                RectTransform line = Line(mixer, parts[i], 44f);
                Text name = TouchUiSetup.MenuLabel(line, parts[i], 21, 44f);
                name.alignment = TextAnchor.MiddleLeft;
                name.color = Soft;
                name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 0.35f;
                mix[i] = TouchUiSetup.BuildTrackedSlider(line, box, $"Mix{i}");
                mix[i].gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                OnSlide(mix[i], screen.OnMix);
            }

            Button[] clear = ButtonRow(mixer, box, 50f, "Clear", "Back to the paint underneath");
            Bind(clear[0], screen, nameof(LookScreen.ClearMix));

            Heading(tabs[2], "Number plate");
            InputField plate = TextField(tabs[2], box, "Plate", "HZ 100");
            plate.characterLimit = 8;
            UnityEditor.Events.UnityEventTools.AddPersistentListener(plate.onEndEdit, screen.OnPlate);

            // Under the car, as in the workshop.
            RectTransform card = TouchUiSetup.Panel(column.parent, "ChoiceCard", box, TouchUiSetup.PanelTint,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(960f, 292f), new Vector2(-550f, 194f));
            var rows = new GameObject("Rows", typeof(RectTransform));
            rows.transform.SetParent(card, false);
            var inner = (RectTransform)rows.transform;
            TouchUiSetup.Stretch(inner);
            inner.offsetMin = new Vector2(30f, 20f);
            inner.offsetMax = new Vector2(-30f, -18f);
            Stack(rows, false);
            Text kindName = Words(inner, 32, 40f, Color.white, true);
            Text style = Words(inner, 24, 32f, Soft);
            RectTransform choiceLine = Line(inner, "Choices", 78f);
            Button earlier = Turner("Earlier", "<");
            var choices = new Button[LookScreen.Shown];
            var names = new Text[choices.Length];
            var prices = new Text[choices.Length];
            for (int i = 0; i < choices.Length; i++)
            {
                choices[i] = TwoLines(choiceLine, box, $"Choice{i}", string.Empty, 74f, out names[i], out prices[i]);
                BindInt(choices[i], screen.PickChoice, i);
            }

            Button later = Turner("Later", ">");
            Bind(earlier, screen, nameof(LookScreen.Earlier));
            Bind(later, screen, nameof(LookScreen.Later));
            Button fit = TouchUiSetup.MenuButton(inner, "Fit", box, "Fit it");
            Accent(fit);
            SetHeight(fit.gameObject, 76f);
            Bind(fit, screen, nameof(LookScreen.Fit));

            BindBack(BackButton(column, box, "Done"), panels);
            Wire(screen, ("stage", stage), ("start", start), ("title", title), ("kinds", Backgrounds(kinds)), ("kindNow", now),
                ("kindName", kindName), ("style", style), ("choices", Backgrounds(choices)), ("names", names), ("prices", prices),
                ("earlier", earlier), ("later", later), ("fit", fit), ("fitLabel", fit.GetComponentInChildren<Text>()),
                ("layers", Backgrounds(layers)), ("swatches", Backgrounds(swatches)), ("mix", mix),
                ("mixing", own.GetComponent<CanvasGroup>()), ("mixLabel", mixLabel), ("plate", plate),
                ("chosen", TouchUiSetup.AccentTint), ("other", TouchUiSetup.MenuTint));
            Register(list, MenuPage.Looks, column);

            void KindRow(RectTransform tab, params int[] these)
            {
                RectTransform line = Line(tab, $"Kinds{these[0]}", 74f);
                foreach (int i in these)
                {
                    kinds[i] = TwoLines(line, box, $"Kind{i}", LookCatalog.Names[i], 74f, out Text _, out now[i]);
                    BindInt(kinds[i], screen.PickKind, i);
                }
            }

            Button Turner(string name, string caption)
            {
                Button button = TouchUiSetup.MenuButton(choiceLine, name, box, caption);
                SetHeight(button.gameObject, 74f);
                LayoutElement element = button.GetComponent<LayoutElement>();
                element = element != null ? element : button.gameObject.AddComponent<LayoutElement>();
                element.flexibleWidth = 0.3f;
                return button;
            }
        }

        /// <summary>A button with what it is above and what it costs, or what is fitted, below.</summary>
        private static Button TwoLines(
            RectTransform line, Sprite box, string name, string caption, float height, out Text above, out Text below)
        {
            Button button = TouchUiSetup.MenuButton(line, name, box, caption);
            SetHeight(button.gameObject, height);
            LayoutElement element = button.GetComponent<LayoutElement>();
            element = element != null ? element : button.gameObject.AddComponent<LayoutElement>();
            element.flexibleWidth = 1f;
            above = button.GetComponentInChildren<Text>();
            above.fontSize = 23;
            above.alignment = TextAnchor.UpperCenter;
            above.resizeTextForBestFit = true;
            above.resizeTextMinSize = 14;
            above.resizeTextMaxSize = 23;
            above.verticalOverflow = VerticalWrapMode.Truncate;
            Inset(above, 4f, 34f, 4f, 9f);
            below = TouchUiSetup.Label((RectTransform)button.transform, string.Empty, 18);
            below.alignment = TextAnchor.LowerCenter;
            below.color = Soft;
            below.resizeTextForBestFit = true;
            below.resizeTextMinSize = 12;
            below.resizeTextMaxSize = 18;
            Inset(below, 4f, 9f, 4f, 38f);
            return button;
        }
    }
}

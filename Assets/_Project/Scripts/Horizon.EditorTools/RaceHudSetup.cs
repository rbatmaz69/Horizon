using Horizon.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Horizon.EditorTools
{
    /// <summary>
    /// Draws what a race puts over the road. It stands at the top in the middle, where nothing else is while
    /// driving, and leaves the road itself free.
    /// </summary>
    public static class RaceHudSetup
    {
        private static readonly Vector2 Top = new Vector2(0.5f, 1f);
        private static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);

        public static void Build(RectTransform safe, Sprite box, RaceDirector director, params GameObject[] hiddenInRace)
        {
            var root = new GameObject("RaceHud", typeof(RectTransform));
            root.transform.SetParent(safe, false);
            var rect = (RectTransform)root.transform;
            TouchUiSetup.Stretch(rect);
            CanvasGroup through = root.AddComponent<CanvasGroup>();
            through.interactable = true;

            RectTransform board = Panel(rect, "RaceBoard", box, TouchUiSetup.PanelTint, Top, new Vector2(620f, 132f), new Vector2(0f, -82f));
            board.GetComponent<Image>().color = new Color(0.11f, 0.085f, 0.075f, 0.62f);

            Text place = Label(board, "Place", 78, new Vector2(110f, 100f), new Vector2(-244f, 12f), TextAnchor.MiddleRight, true);
            Text field = Label(board, "Field", 32, new Vector2(80f, 60f), new Vector2(-142f, -10f), TextAnchor.MiddleLeft);
            Text clock = Label(board, "Clock", 42, new Vector2(210f, 50f), new Vector2(0f, 32f), TextAnchor.MiddleCenter, true);
            Text lap = Label(board, "Lap", 25, new Vector2(260f, 34f), new Vector2(0f, -8f), TextAnchor.MiddleCenter);
            Text front = Label(board, "Front", 27, new Vector2(110f, 36f), new Vector2(232f, 28f), TextAnchor.MiddleRight);
            Text back = Label(board, "Back", 27, new Vector2(110f, 36f), new Vector2(232f, -8f), TextAnchor.MiddleRight);
            Sprite arrow = HorizonAssetUtility.LoadOrCreateGlyphSprite("Assets/_Project/Art/UI/UI_Right.png", "right");
            Arrow(front, arrow, 90f);
            Arrow(back, arrow, -90f);

            RectTransform track = Panel(board, "Track", box, new Color(1f, 1f, 1f, 0.20f), new Vector2(0.5f, 0f),
                new Vector2(560f, 6f), new Vector2(0f, 16f));
            var marks = new RectTransform[8];
            Sprite disc = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/UI_Disc.png");
            // The player last, or a rival alongside covers them.
            for (int i = marks.Length - 1; i >= 0; i--)
            {
                float size = i == 0 ? 24f : 15f;
                marks[i] = Panel(track, $"Mark{i}", disc != null ? disc : box,
                    i == 0 ? Destination.Tint : new Color(1f, 1f, 1f, 0.85f), Middle, new Vector2(size, size), Vector2.zero);
                marks[i].GetComponent<Image>().type = Image.Type.Simple;
            }

            Text big = Label(rect, "Big", 230, new Vector2(700f, 280f), new Vector2(0f, 120f), TextAnchor.MiddleCenter, true);
            CanvasGroup bigGroup = big.gameObject.AddComponent<CanvasGroup>();
            bigGroup.blocksRaycasts = false;

            RectTransform bannerPanel = Panel(rect, "Banner", box, new Color(0.11f, 0.085f, 0.075f, 0.62f), Top,
                new Vector2(560f, 58f), new Vector2(0f, -188f));
            Text banner = Label(bannerPanel, "Words", 31, new Vector2(540f, 56f), Vector2.zero, TextAnchor.MiddleCenter, true);

            var driftObject = new GameObject("DriftBoard", typeof(RectTransform));
            driftObject.transform.SetParent(rect, false);
            TouchUiSetup.Stretch((RectTransform)driftObject.transform);
            Text total = Label((RectTransform)driftObject.transform, "Total", 58, new Vector2(500f, 70f), Vector2.zero, TextAnchor.MiddleCenter, true);
            Text chain = Label((RectTransform)driftObject.transform, "Chain", 38, new Vector2(500f, 50f), Vector2.zero, TextAnchor.MiddleCenter);
            Pin(total, new Vector2(0f, -262f));
            Pin(chain, new Vector2(0f, -316f));
            chain.color = Destination.Tint;

            RectTransform shift = Panel(rect, "ShiftBar", box, new Color(0.11f, 0.085f, 0.075f, 0.72f), new Vector2(0.5f, 0f),
                new Vector2(560f, 40f), new Vector2(0f, 330f));
            RectTransform green = Panel(shift, "Green", box, new Color(0.40f, 0.82f, 0.46f, 0.9f), Middle, Vector2.zero, Vector2.zero);
            green.anchorMin = new Vector2(0.7f, 0f);
            green.anchorMax = new Vector2(0.95f, 1f);
            green.sizeDelta = Vector2.zero;
            RectTransform needle = Panel(shift, "Needle", box, Color.white, Middle, new Vector2(10f, 18f), Vector2.zero);
            needle.anchorMin = new Vector2(0.5f, 0f);
            needle.anchorMax = new Vector2(0.5f, 1f);

            RectTransform reset = Panel(rect, "RaceReset", box, TouchUiSetup.AccentTint, new Vector2(0.5f, 0f),
                new Vector2(440f, 92f), new Vector2(0f, 190f));
            reset.GetComponent<Image>().raycastTarget = true;
            Label(reset, "Words", 30, new Vector2(420f, 80f), Vector2.zero, TextAnchor.MiddleCenter, true).text = "Back onto the course";
            Button button = reset.gameObject.AddComponent<Button>();
            button.targetGraphic = reset.GetComponent<Image>();
            UnityEditor.Events.UnityEventTools.AddPersistentListener(button.onClick, director.ResetCar);

            RaceHud hud = root.AddComponent<RaceHud>();
            HorizonAssetUtility.Configure(hud, serialized =>
            {
                void Set(string field, Object value) => serialized.FindProperty(field).objectReferenceValue = value;
                Set("board", board.gameObject);
                Set("place", place);
                Set("field", field);
                Set("lap", lap);
                Set("clock", clock);
                Set("front", front);
                Set("back", back);
                Set("track", track);
                Set("big", big);
                Set("bigGroup", bigGroup);
                Set("whole", root.AddComponent<CanvasGroup>());
                Set("banner", banner);
                Set("bannerPanel", bannerPanel.gameObject);
                Set("drift", driftObject);
                Set("driftTotal", total);
                Set("driftChain", chain);
                Set("shift", shift.gameObject);
                Set("shiftNeedle", needle);
                Set("shiftGreen", green);
                Set("reset", reset.gameObject);
                HorizonAssetUtility.SetObjectArray(serialized, "marks", marks);
                HorizonAssetUtility.SetObjectArray(serialized, "hiddenInRace", hiddenInRace);
            });

            foreach (GameObject part in new[]
                     {
                         board.gameObject, big.gameObject, bannerPanel.gameObject, driftObject, shift.gameObject,
                         reset.gameObject,
                     })
            {
                part.SetActive(false);
            }
        }

        private static void Arrow(Text beside, Sprite sprite, float turn)
        {
            RectTransform arrow = Panel((RectTransform)beside.transform, "Arrow", sprite, new Color(1f, 1f, 1f, 0.6f),
                new Vector2(0f, 0.5f), new Vector2(20f, 20f), new Vector2(14f, 0f));
            arrow.GetComponent<Image>().type = Image.Type.Simple;
            arrow.localRotation = Quaternion.Euler(0f, 0f, turn);
        }

        private static void Pin(Text text, Vector2 at)
        {
            text.rectTransform.anchorMin = text.rectTransform.anchorMax = Top;
            text.rectTransform.anchoredPosition = at;
        }

        private static RectTransform Panel(
            RectTransform parent, string name, Sprite sprite, Color tint, Vector2 anchor, Vector2 size, Vector2 at)
        {
            RectTransform rect = TouchUiSetup.Panel(parent, name, sprite, tint, anchor, anchor, size, at);
            rect.GetComponent<Image>().raycastTarget = false;
            return rect;
        }

        private static Text Label(
            RectTransform parent, string name, int size, Vector2 box, Vector2 at, TextAnchor align, bool bold = false)
        {
            Text text = TouchUiSetup.Label(parent, string.Empty, size);
            text.name = name;
            text.alignment = align;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            if (bold)
            {
                text.font = TouchUiSetup.BoldFont();
            }

            text.rectTransform.anchorMin = text.rectTransform.anchorMax = Middle;
            text.rectTransform.sizeDelta = box;
            text.rectTransform.anchoredPosition = at;
            return text;
        }
    }
}

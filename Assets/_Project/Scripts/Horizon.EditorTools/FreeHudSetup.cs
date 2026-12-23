using Horizon.Game;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

namespace Horizon.EditorTools
{
    /// <summary>Draws what a free drive puts on the screen. Under the line for notices, which it must not cover.</summary>
    public static class FreeHudSetup
    {
        private static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);

        /// <summary>The button for whoever is near. Built with the other controls, so it can be moved like them.</summary>
        public static GameObject BuildCall(Transform safe, Sprite box)
        {
            var group = new GameObject("Call", typeof(RectTransform));
            group.transform.SetParent(safe, false);
            TouchUiSetup.Stretch((RectTransform)group.transform);
            RectTransform button = TouchUiSetup.Panel(group.transform, "CallButton", box, TouchUiSetup.AccentTint,
                Vector2.zero, Vector2.zero, new Vector2(280f, 96f), new Vector2(190f, 610f));
            Text words = TouchUiSetup.Label(button, "Challenge", 30);
            words.name = "Words";
            words.font = TouchUiSetup.BoldFont();
            button.gameObject.AddComponent<Button>().targetGraphic = button.GetComponent<Image>();
            return group;
        }

        public static void Build(
            RectTransform safe, Sprite box, Sprite star, TouchControlsHud controls, PauseMenu menu, MenuPanels panels,
            EventsScreen events)
        {
            GameObject canvas = menu.gameObject;
            FreeRoam roam = canvas.AddComponent<FreeRoam>();
            roam.SetParts(menu, panels, events);
            SpotDirector spots = canvas.AddComponent<SpotDirector>();
            canvas.AddComponent<WeatherDrift>();

            var root = new GameObject("FreeHud", typeof(RectTransform));
            root.transform.SetParent(safe, false);
            var rect = (RectTransform)root.transform;
            TouchUiSetup.Stretch(rect);

            var top = new Vector2(0.5f, 1f);
            RectTransform board = Panel(rect, "SpotBoard", box, new Color(0.11f, 0.085f, 0.075f, 0.66f), top,
                new Vector2(520f, 142f), new Vector2(0f, -172f));
            Text title = Label(board, "Title", 27, new Vector2(500f, 34f), new Vector2(0f, 46f), false);
            Text value = Label(board, "Value", 54, new Vector2(330f, 62f), new Vector2(0f, 3f), true);
            Text note = Label(board, "Note", 24, new Vector2(500f, 32f), new Vector2(0f, -46f), false);
            var stars = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                RectTransform one = Panel(board, "Star" + i, star, Color.white, Middle, new Vector2(34f, 34f),
                    new Vector2(142f + i * 38f, 3f));
                stars[i] = one.GetComponent<Image>();
                stars[i].type = Image.Type.Simple;
            }

            RectTransform gap = Panel(board, "Gap", box, new Color(1f, 1f, 1f, 0.25f), new Vector2(0.5f, 0f),
                new Vector2(460f, 6f), new Vector2(0f, 4f));
            Panel(gap, "Zero", box, new Color(1f, 1f, 1f, 0.6f), Middle, new Vector2(4f, 18f), Vector2.zero);
            RectTransform mark = Panel(gap, "Mark", box, Destination.Tint, Middle, new Vector2(16f, 22f), Vector2.zero);

            GameObject call = safe.Find("Call").gameObject;
            FreeHud hud = root.AddComponent<FreeHud>();
            HorizonAssetUtility.Configure(hud, serialized =>
            {
                void Set(string field, Object thing) => serialized.FindProperty(field).objectReferenceValue = thing;
                Set("roam", roam);
                Set("spots", spots);
                Set("controls", controls);
                Set("board", board.gameObject);
                Set("title", title);
                Set("value", value);
                Set("note", note);
                Set("gap", gap);
                Set("gapMark", mark);
                Set("call", call);
                Set("callWords", call.GetComponentInChildren<Text>(true));
                HorizonAssetUtility.SetObjectArray(serialized, "stars", stars);
            });
            UnityEventTools.AddPersistentListener(call.GetComponentInChildren<Button>(true).onClick, hud.Press);
            board.gameObject.SetActive(false);
            call.SetActive(false);
        }

        private static RectTransform Panel(
            RectTransform parent, string name, Sprite sprite, Color tint, Vector2 anchor, Vector2 size, Vector2 at)
        {
            RectTransform rect = TouchUiSetup.Panel(parent, name, sprite, tint, anchor, anchor, size, at);
            rect.GetComponent<Image>().raycastTarget = false;
            return rect;
        }

        private static Text Label(RectTransform parent, string name, int size, Vector2 box, Vector2 at, bool bold)
        {
            Text text = TouchUiSetup.Label(parent, string.Empty, size);
            text.name = name;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.font = bold ? TouchUiSetup.BoldFont() : text.font;
            text.rectTransform.anchorMin = text.rectTransform.anchorMax = Middle;
            text.rectTransform.sizeDelta = box;
            text.rectTransform.anchoredPosition = at;
            return text;
        }
    }
}

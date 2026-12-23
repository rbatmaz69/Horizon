using System;
using UnityEngine;

namespace Horizon.Game
{
    /// <summary>
    /// Where the driving controls sit: as built, mirrored for a left-handed driver, and then wherever the
    /// player has dragged them.
    ///
    /// <para>What is stored is how far a control was moved, not where it ended up, so a later change of the
    /// built layout carries everybody's own arrangement with it.</para>
    /// </summary>
    public sealed class HudLayout : MonoBehaviour
    {
        [Serializable]
        public struct Unit
        {
            public string Id;
            public RectTransform Rect;

            [Tooltip("Middle of the control from its corner of the screen, canvas units.")]
            public Vector2 Home;

            [Tooltip("Which side it is anchored to when nothing is mirrored: 0 left, 1 right.")]
            public float Side;

            [Tooltip("Whether what is inside swaps sides as well. A pair of pedals does, so the throttle "
                   + "stays outermost; two arrows do not, because left is left.")]
            public bool MirrorsInside;
        }

        [SerializeField] private Unit[] units = new Unit[0];
        [Tooltip("The children of a mirrored unit, and the x each was built at.")]
        [SerializeField] private RectTransform[] inner = new RectTransform[0];
        [SerializeField] private float[] innerX = new float[0];

        public const float SmallestScale = 0.7f;
        public const float LargestScale = 1.5f;

        private Vector2 area;

        public int Count => units.Length;
        public RectTransform RectOf(int unit) => units[unit].Rect;

        private void OnEnable()
        {
            Apply();
        }

        private void Update()
        {
            // The safe area arrives a frame late and changes when the phone is turned over.
            if (((RectTransform)transform).rect.size != area)
            {
                Apply();
            }
        }

        public void Apply()
        {
            area = ((RectTransform)transform).rect.size;
            bool mirrored = PlayerChoices.LeftHanded;

            for (int i = 0; i < units.Length; i++)
            {
                Unit unit = units[i];
                if (unit.Rect == null)
                {
                    continue;
                }

                float side = mirrored ? 1f - unit.Side : unit.Side;
                float scale = ScaleOf(i);
                Vector2 half = unit.Rect.sizeDelta * (0.5f * scale);

                var home = new Vector2(side < 0.5f ? unit.Home.x : area.x - unit.Home.x, unit.Home.y);
                Vector2 at = home + new Vector2(
                    PlayerPrefs.GetFloat(Key(i, "x"), 0f), PlayerPrefs.GetFloat(Key(i, "y"), 0f));

                if (area.x > half.x * 2f && area.y > half.y * 2f)
                {
                    at.x = Mathf.Clamp(at.x, half.x, area.x - half.x);
                    at.y = Mathf.Clamp(at.y, half.y, area.y - half.y);
                }

                unit.Rect.anchorMin = unit.Rect.anchorMax = Vector2.zero;
                unit.Rect.pivot = new Vector2(0.5f, 0.5f);
                unit.Rect.anchoredPosition = at;
                unit.Rect.localScale = new Vector3(scale, scale, 1f);
            }

            for (int i = 0; i < inner.Length; i++)
            {
                if (inner[i] != null)
                {
                    inner[i].anchoredPosition =
                        new Vector2(mirrored ? -innerX[i] : innerX[i], inner[i].anchoredPosition.y);
                }
            }
        }

        public void Move(int unit, Vector2 by)
        {
            // From where it stands and not from the stored figure: that one keeps growing past the edge
            // of the screen, and the control then sticks there on the way back.
            Unit moved = units[unit];
            float side = PlayerChoices.LeftHanded ? 1f - moved.Side : moved.Side;
            var home = new Vector2(side < 0.5f ? moved.Home.x : area.x - moved.Home.x, moved.Home.y);
            Vector2 offset = moved.Rect.anchoredPosition + by - home;
            PlayerPrefs.SetFloat(Key(unit, "x"), offset.x);
            PlayerPrefs.SetFloat(Key(unit, "y"), offset.y);
            Apply();
        }

        public void Resize(int unit, float by)
        {
            PlayerPrefs.SetFloat(Key(unit, "s"), Mathf.Clamp(ScaleOf(unit) + by, SmallestScale, LargestScale));
            Apply();
        }

        public void ResetAll()
        {
            for (int i = 0; i < units.Length; i++)
            {
                PlayerPrefs.DeleteKey(Key(i, "x"));
                PlayerPrefs.DeleteKey(Key(i, "y"));
                PlayerPrefs.DeleteKey(Key(i, "s"));
            }

            Apply();
        }

        private float ScaleOf(int unit) =>
            Mathf.Clamp(PlayerPrefs.GetFloat(Key(unit, "s"), 1f), SmallestScale, LargestScale);

        /// <summary>Left and right hand each keep their own arrangement.</summary>
        private string Key(int unit, string what) =>
            "Horizon.Hud." + (PlayerChoices.LeftHanded ? "L." : "R.") + units[unit].Id + "." + what;

        public void SetUnits(Unit[] built, RectTransform[] mirroredChildren)
        {
            units = built;
            inner = mirroredChildren;
            innerX = new float[inner.Length];
            for (int i = 0; i < inner.Length; i++)
            {
                innerX[i] = inner[i].anchoredPosition.x;
            }
        }
    }
}

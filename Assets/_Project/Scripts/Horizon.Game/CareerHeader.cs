using Horizon.Career;
using UnityEngine;
using UnityEngine.UI;

namespace Horizon.Game
{
    /// <summary>The line that says where the player stands: level, how far to the next, and what is in the purse.</summary>
    public sealed class CareerHeader : MonoBehaviour
    {
        [SerializeField] private Text level;
        [SerializeField] private Text credits;
        [SerializeField] private Text next;
        [SerializeField] private RectTransform bar;

        public void SetParts(Text newLevel, Text newCredits, Text newNext, RectTransform newBar)
        {
            level = newLevel;
            credits = newCredits;
            next = newNext;
            bar = newBar;
        }

        private void OnEnable()
        {
            CareerBook.Changed += Show;
            Show();
        }

        private void OnDisable()
        {
            CareerBook.Changed -= Show;
        }

        public void Show()
        {
            CareerState state = CareerBook.State;
            level.text = string.Format(UiText.Of("Level {0}"), state.Level);
            credits.text = string.Format(UiText.Of("{0} credits"), CareerBook.Money(state.Credits));
            bar.anchorMax = new Vector2(Mathf.Clamp(LevelCurve.Progress(state.Reputation), 0.012f, 1f), 1f);
            if (next != null)
            {
                next.text = NextWords(state);
            }
        }

        /// <summary>The nearest thing worth driving for.</summary>
        public static string NextWords(CareerState state)
        {
            if (state.Level >= LevelCurve.MaxLevel)
            {
                return UiText.Of("The top of the ladder");
            }

            int left = LevelCurve.TotalAt(state.Level + 1) - state.Reputation;
            foreach (Rung rung in CareerRules.RungsAt(state.Level + 1))
            {
                if (rung.Kind != RungKind.Credits)
                {
                    return string.Format(UiText.Of("{0} reputation to: {1}"), CareerBook.Money(left), LadderScreen.NameOf(rung));
                }
            }

            return string.Format(UiText.Of("{0} reputation to level {1}"), CareerBook.Money(left), state.Level + 1);
        }
    }
}

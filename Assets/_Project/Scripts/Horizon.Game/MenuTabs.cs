using UnityEngine;
using UnityEngine.UI;

namespace Horizon.Game
{
    /// <summary>One row of tabs over pages that take turns in the same place.</summary>
    public sealed class MenuTabs : MonoBehaviour
    {
        [SerializeField] private GameObject[] pages = new GameObject[0];
        [SerializeField] private Image[] tabs = new Image[0];
        [SerializeField] private Color shownTint = Color.white;
        [SerializeField] private Color restingTint = Color.white;

        public int Count => pages.Length;

        public void SetParts(GameObject[] contents, Image[] buttons, Color shown, Color resting)
        {
            pages = contents;
            tabs = buttons;
            shownTint = shown;
            restingTint = resting;
            Show(0);
        }

        public void Show(int index)
        {
            for (int i = 0; i < pages.Length; i++)
            {
                if (pages[i] != null)
                {
                    pages[i].SetActive(i == index);
                }

                if (i < tabs.Length && tabs[i] != null)
                {
                    tabs[i].color = i == index ? shownTint : restingTint;
                }
            }
        }
    }
}

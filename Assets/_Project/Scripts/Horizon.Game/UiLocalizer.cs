using UnityEngine;
using UnityEngine.UI;

namespace Horizon.Game
{
    /// <summary>
    /// Puts the chosen language onto every label that never changes while the game runs.
    ///
    /// <para>The labels are swept up when the canvas is built, like the button sounds, so a page added later
    /// is translated by having been built. Labels a screen writes for itself are written again by that screen,
    /// after this, in one place.</para>
    /// </summary>
    public sealed class UiLocalizer : MonoBehaviour
    {
        [SerializeField] private Text[] labels = new Text[0];
        [SerializeField] private string[] keys = new string[0];

        private void Start()
        {
            Apply();
        }

        public void Apply()
        {
            for (int i = 0; i < labels.Length && i < keys.Length; i++)
            {
                if (labels[i] != null)
                {
                    labels[i].text = UiText.Of(keys[i]);
                }
            }

            GetComponent<StartScreen>()?.RefreshAll();
            GetComponent<PauseMenu>()?.RefreshSettings();
            GetComponent<UpdateScreen>()?.Render();
        }

        public void SetLabels(Text[] texts, string[] english)
        {
            labels = texts;
            keys = english;
        }
    }
}

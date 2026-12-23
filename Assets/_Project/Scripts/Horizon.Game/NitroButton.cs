using Horizon.Vehicle;
using UnityEngine;
using UnityEngine.UI;

namespace Horizon.Game
{
    /// <summary>
    /// How full the bottle is, drawn inside the button that opens it: the thumb and the eye go to one place.
    /// The rim lights up in somebody's slipstream, which is where the next bottle comes from.
    /// </summary>
    public sealed class NitroButton : MonoBehaviour
    {
        [SerializeField] private RectTransform fill;
        [SerializeField] private Image fillImage;
        [SerializeField] private CanvasGroup tow;
        [SerializeField] private GameObject gears;

        [SerializeField] private Color resting = new Color(0.30f, 0.56f, 0.95f, 0.50f);
        [SerializeField] private Color open = new Color(0.45f, 0.78f, 1f, 0.95f);

        private VehicleController vehicle;
        private NitroSystem nitro;
        private float shown = -1f;
        private bool wasOpen;

        private void Update()
        {
            if (vehicle == null)
            {
                vehicle = PlayerVehicle.Current;
                nitro = null;
            }

            if (vehicle == null || (nitro == null && !vehicle.TryGetComponent(out nitro)))
            {
                return;
            }

            // A step in the picture only where one can be seen, so the canvas is not rebuilt for nothing.
            float level = Mathf.Round(nitro.Charge * 100f) / 100f;
            if (level != shown)
            {
                shown = level;
                Show(level);
            }

            if (nitro.Active != wasOpen)
            {
                wasOpen = nitro.Active;
                fillImage.color = wasOpen ? open : resting;
            }

            float want = Mathf.Round(vehicle.Slipstream * 20f) / 20f;
            if (tow != null && tow.alpha != want)
            {
                tow.alpha = want;
            }

            if (gears != null && gears.activeSelf != vehicle.ManualGears)
            {
                gears.SetActive(vehicle.ManualGears);
            }
        }

        /// <summary>For the previews too, where no frame has ever run.</summary>
        public void Show(float level)
        {
            fill.anchorMax = new Vector2(1f, Mathf.Clamp01(level));
        }
    }
}

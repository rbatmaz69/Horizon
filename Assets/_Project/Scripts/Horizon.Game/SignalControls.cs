using Horizon.Input;
using Horizon.Vehicle;
using UnityEngine;
using UnityEngine.UI;

namespace Horizon.Game
{
    /// <summary>
    /// The two indicator buttons and the horn, for the thumb and for a keyboard, and what the traffic makes of it.
    /// </summary>
    public sealed class SignalControls : MonoBehaviour
    {
        [SerializeField] private Image left;
        [SerializeField] private Image right;
        [SerializeField] private Color lit = new Color(1f, 0.66f, 0.12f, 0.85f);

        private VehicleSignals signals;
        private TrafficDirector traffic;
        private Color resting;
        private float nextSearch;

        private void Awake()
        {
            resting = left != null ? left.color : Color.clear;
        }

        public void Left() => signals?.Indicate(-1);

        public void Right() => signals?.Indicate(1);

        private void Update()
        {
            if (signals == null)
            {
                if (Time.unscaledTime < nextSearch)
                {
                    return;
                }

                nextSearch = Time.unscaledTime + 0.5f;
                signals = FindFirstObjectByType<VehicleSignals>();
                traffic = FindFirstObjectByType<TrafficDirector>();
                if (signals == null)
                {
                    return;
                }
            }

            bool driving = Time.timeScale > 0f;
            if (driving && SignalKeys.LeftPressed)
            {
                Left();
            }

            if (driving && SignalKeys.RightPressed)
            {
                Right();
            }

            signals.Horn = driving && (TouchControlState.Horn || SignalKeys.HornHeld);
            if (signals.Horn && traffic != null)
            {
                traffic.Honk(signals.transform.position, signals.transform.forward);
            }

            Tint(left, signals.Indicating < 0 && signals.Lit);
            Tint(right, signals.Indicating > 0 && signals.Lit);
        }

        private void Tint(Image image, bool on)
        {
            Color wanted = on ? lit : resting;
            if (image != null && image.color != wanted)
            {
                image.color = wanted;
            }
        }
    }
}

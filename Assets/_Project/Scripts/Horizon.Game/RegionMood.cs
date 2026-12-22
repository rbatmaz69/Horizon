using Horizon.Atmosphere;
using Horizon.World;
using UnityEngine;

namespace Horizon.Game
{
    /// <summary>
    /// Tells the clock what colour the evenings are where the camera is.
    ///
    /// <para>The place knows its colour and the atmosphere knows the hour, and neither module may see the
    /// other.</para>
    /// </summary>
    public sealed class RegionMood : MonoBehaviour
    {
        private TimeOfDayController clock;
        private Backdrop backdrop;

        private void Start()
        {
            clock = FindFirstObjectByType<TimeOfDayController>();
            backdrop = FindFirstObjectByType<Backdrop>();
        }

        private void Update()
        {
            Camera viewer = Camera.main;
            if (clock != null && backdrop != null && viewer != null)
            {
                clock.Mood = backdrop.MoodAt(viewer.transform.position);
            }
        }

        /// <summary>For the preview tools, whose cameras no Update ever follows.</summary>
        public static void ApplyFor(Camera camera)
        {
            var clock = FindFirstObjectByType<TimeOfDayController>();
            var backdrop = FindFirstObjectByType<Backdrop>();
            if (clock != null && backdrop != null)
            {
                clock.Mood = backdrop.MoodAt(camera.transform.position);
                clock.Apply();
            }
        }
    }
}

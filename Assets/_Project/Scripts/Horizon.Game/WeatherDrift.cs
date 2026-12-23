using Horizon.Atmosphere;
using UnityEngine;

namespace Horizon.Game
{
    /// <summary>
    /// Lets the weather change by itself when the player has asked for that: a step at a time, so it clouds over
    /// before it rains, and slowly enough that nobody sees it happen.
    /// </summary>
    public sealed class WeatherDrift : MonoBehaviour
    {
        private const float Shortest = 90f;
        private const float Longest = 230f;
        private const float PerSecond = 0.012f;

        private TimeOfDayController clock;
        private float left = Shortest;

        private void Update()
        {
            if (!PlayerChoices.WeatherChanges || PlayerChoices.WeatherForNow != null || RaceDirector.IsRacing
                || Time.timeScale <= 0f)
            {
                return;
            }

            if (clock == null)
            {
                clock = FindFirstObjectByType<TimeOfDayController>();
                if (clock == null)
                {
                    return;
                }
            }

            clock.Overcast = Mathf.MoveTowards(clock.Overcast, PlayerChoices.OvercastFor(PlayerChoices.WeatherNow),
                PerSecond * Time.deltaTime);
            left -= Time.deltaTime;
            if (left > 0f)
            {
                return;
            }

            left = Random.Range(Shortest, Longest);
            PlayerChoices.WeatherPassing = Next(PlayerChoices.WeatherPassing, Random.value);
        }

        /// <summary>One step along from clear to rain or back. More often towards clear than not.</summary>
        public static WeatherPreset Next(WeatherPreset now, float dice)
        {
            int step = now == WeatherPreset.Clear ? 1 : now == WeatherPreset.Rain ? -1 : dice < 0.55f ? -1 : 1;
            return (WeatherPreset)Mathf.Clamp((int)now + step, (int)WeatherPreset.Clear, (int)WeatherPreset.Rain);
        }
    }
}

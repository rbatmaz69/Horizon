using Horizon.World;
using UnityEngine;

namespace Horizon.Game
{
    /// <summary>
    /// Takes the player along a scenic drive by setting one destination after another.
    ///
    /// <para>The pin on the map is all it does while driving. Somebody who takes the pin away, or puts it
    /// somewhere else, has gone their own way, and that ends it without a word.</para>
    /// </summary>
    public sealed class ScenicDriveDirector : MonoBehaviour
    {
        [SerializeField] private WorldMap map;
        [SerializeField] private PauseMenu pauseMenu;
        [SerializeField] private StartScreen start;

        private string[] stops;
        private System.Action finished;
        private int stop;
        private Vector2 at;
        private float setAt;

        public void SetParts(WorldMap world, PauseMenu menu, StartScreen screen)
        {
            map = world;
            pauseMenu = menu;
            start = screen;
        }

        public void Begin(int index)
        {
            if (index < 0 || index >= ScenicDrives.All.Length || !start.WorldReady)
            {
                return;
            }

            ScenicDrives.Drive chosen = ScenicDrives.All[index];
            Follow(chosen.From, chosen.Hours, chosen.Weather, chosen.Stops, () =>
            {
                if (!Rewards.Found(chosen.Key, "Drive finished: {0}", chosen.Name))
                {
                    Notices.Post(string.Format(UiText.Of("Drive finished: {0}"), UiText.Of(chosen.Name)));
                }
            });
        }

        /// <summary>Whether a way is being followed. Taking the pin off the map ends one.</summary>
        public bool Following => stops != null;

        /// <summary>
        /// Puts the car at a start place and sets one stop after another. An hour or a weather left out is the
        /// player's own. <paramref name="done"/> is called at the last one, and not when the way is given up.
        /// </summary>
        public bool Follow(string from, float? hours, WeatherPreset? weather, string[] way, System.Action done)
        {
            if (!SetOff(from, hours, weather))
            {
                return false;
            }

            stops = way;
            finished = done;
            stop = 0;
            SetStop();
            return stops != null;
        }

        /// <summary>The same for a motif, which is somewhere to look at and not somewhere to arrive.</summary>
        public bool GoToMotif(string from, float? hours, WeatherPreset? weather, string region, string name)
        {
            for (int i = 0; i < map.MotifCount; i++)
            {
                if (map.RegionNameOf(i) == region && SetOff(from, hours, weather))
                {
                    stops = null;
                    Vector3 motif = map.MotifAt(i);
                    Destination.Set(new Vector2(motif.x, motif.z), UiText.Of(name));
                    return true;
                }
            }

            return false;
        }

        private bool SetOff(string from, float? hours, WeatherPreset? weather)
        {
            int place = start.WorldReady ? PlaceCalled(from) : -1;
            if (place < 0)
            {
                return false;
            }

            // In somebody else's room the sky is theirs. The way is still worth driving.
            bool sky = !pauseMenu.ConditionsLocked;
            start.DriveFrom(place, sky ? hours : null, sky ? weather : null);
            return true;
        }

        private void Update()
        {
            if (stops == null || (Destination.Active && Destination.At == at))
            {
                return;
            }

            // Somewhere else has been chosen, or the pin has been taken away.
            if (Destination.Active || Destination.ReachedAt < setAt)
            {
                stops = null;
                return;
            }

            stop++;
            if (stop < stops.Length)
            {
                SetStop();
                return;
            }

            stops = null;
            finished?.Invoke();
        }

        private void SetStop()
        {
            string name = stops[stop];
            if (!TryFind(name, out at))
            {
                stops = null;
                return;
            }

            setAt = Time.unscaledTime;
            Destination.Set(at, name);
            Notices.Post(string.Format(UiText.Of("Next: {0}"), name));
        }

        private bool TryFind(string name, out Vector2 where)
        {
            if (map.TryStop(name, out where))
            {
                return true;
            }

            int place = PlaceCalled(name);
            if (place < 0)
            {
                return false;
            }

            Vector3 position = pauseMenu.SpawnPoints[place].Position;
            where = new Vector2(position.x, position.z);
            return true;
        }

        private int PlaceCalled(string name)
        {
            for (int i = 0; pauseMenu.SpawnPoints != null && i < pauseMenu.SpawnPoints.Count; i++)
            {
                if (pauseMenu.SpawnPoints[i].Name == name)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}

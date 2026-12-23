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

        private int drive = -1;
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
            int from = PlaceCalled(chosen.From);
            if (from < 0)
            {
                return;
            }

            // In somebody else's room the sky is theirs. The way is still worth driving.
            bool sky = !pauseMenu.ConditionsLocked;
            start.DriveFrom(from, sky ? chosen.Hours : (float?)null, sky ? chosen.Weather : (WeatherPreset?)null);

            drive = index;
            stop = 0;
            SetStop();
        }

        private void Update()
        {
            if (drive < 0 || (Destination.Active && Destination.At == at))
            {
                return;
            }

            ScenicDrives.Drive current = ScenicDrives.All[drive];
            if (Destination.Active || Destination.ReachedAt < setAt)
            {
                drive = -1;
                return;
            }

            stop++;
            if (stop < current.Stops.Length)
            {
                SetStop();
                return;
            }

            drive = -1;
            if (!Rewards.Found(current.Key, "Drive finished: {0}", current.Name))
            {
                Notices.Post(string.Format(UiText.Of("Drive finished: {0}"), UiText.Of(current.Name)));
            }
        }

        private void SetStop()
        {
            string name = ScenicDrives.All[drive].Stops[stop];
            if (!TryFind(name, out at))
            {
                drive = -1;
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

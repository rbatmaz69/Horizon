using UnityEngine;

namespace Horizon.World
{
    /// <summary>
    /// Which tune belongs where: points along every road and the number of the tune that is played there.
    ///
    /// <para>Points along roads and not one per region, because a region here is a road, and the nearest
    /// single point to the top of a thirteen-kilometre climb is the one in the next valley.</para>
    /// </summary>
    public sealed class MusicPlaces : MonoBehaviour
    {
        [SerializeField, Tooltip("x and z in the world, and the tune: Horizon.Music.MusicPlace as a number.")]
        private Vector3[] points = new Vector3[0];

        /// <summary>How much nearer another tune's road has to be before it takes over, metres.</summary>
        private const float Hold = 150f;

        public int Count => points.Length;

        public void SetPoints(Vector3[] baked)
        {
            points = baked;
        }

        /// <summary>The tune here, given the one that is on. Minus one where nothing was baked.</summary>
        public int TuneAt(Vector3 at, int current)
        {
            float nearest = float.MaxValue;
            float own = float.MaxValue;
            int found = -1;

            for (int i = 0; i < points.Length; i++)
            {
                float dx = points[i].x - at.x;
                float dz = points[i].y - at.z;
                float square = dx * dx + dz * dz;
                int tune = (int)points[i].z;

                if (tune == current && square < own)
                {
                    own = square;
                }

                if (square < nearest)
                {
                    nearest = square;
                    found = tune;
                }
            }

            return own < float.MaxValue && Mathf.Sqrt(own) < Mathf.Sqrt(nearest) + Hold ? current : found;
        }
    }
}

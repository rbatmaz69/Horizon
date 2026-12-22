using UnityEngine;

namespace Horizon.World
{
    /// <summary>
    /// A boat going round a long oval on open water, for as long as anybody looks at it.
    ///
    /// <para>No physics and no wake. The oval is laid where the build has measured water along all of it.</para>
    /// </summary>
    public sealed class Cruiser : MonoBehaviour
    {
        [SerializeField, Tooltip("Middle of the oval, at the water's surface.")]
        private Vector3 centre;

        [SerializeField, Tooltip("Half its length and half its width, metres, and the way it points, degrees.")]
        private Vector3 oval = new Vector3(200f, 60f, 0f);

        [SerializeField] private float metresPerSecond = 4f;

        [SerializeField, Tooltip("How far it leans and how far it rises. A ferry hardly does either.")]
        private Vector2 swell = new Vector2(3f, 0.15f);

        [SerializeField, Range(0f, 1f)] private float start;

        private float angle;

        private void Awake()
        {
            angle = start * Mathf.PI * 2f;
        }

        private void Update()
        {
            // The parameter of an ellipse is not its length, so the step is divided by the speed it has here.
            float pace = Mathf.Sqrt(Square(oval.x * Mathf.Sin(angle)) + Square(oval.y * Mathf.Cos(angle)));
            angle += metresPerSecond * Time.deltaTime / Mathf.Max(1f, pace);
            if (angle > Mathf.PI * 2f)
            {
                angle -= Mathf.PI * 2f;
            }

            Place(angle, Time.time);
        }

        /// <summary>Public for the build, which stands the boat where it will start.</summary>
        public void PlaceAtStart()
        {
            Place(start * Mathf.PI * 2f, 0f);
        }

        private void Place(float at, float time)
        {
            Quaternion turn = Quaternion.Euler(0f, oval.z, 0f);
            Vector3 offset = turn * new Vector3(Mathf.Sin(at) * oval.y, 0f, Mathf.Cos(at) * oval.x);
            Vector3 heading = turn * new Vector3(Mathf.Cos(at) * oval.y, 0f, -Mathf.Sin(at) * oval.x);
            offset.y = Mathf.Sin(time * 0.9f + start * 20f) * swell.y;
            transform.SetPositionAndRotation(centre + offset, Quaternion.LookRotation(heading, Vector3.up)
                * Quaternion.Euler(Mathf.Sin(time * 0.7f) * swell.x * 0.4f, 0f, Mathf.Sin(time * 1.1f + start * 9f) * swell.x));
        }

        private static float Square(float value) => value * value;
    }
}

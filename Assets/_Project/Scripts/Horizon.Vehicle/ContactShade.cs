using UnityEngine;

namespace Horizon.Vehicle
{
    /// <summary>
    /// Lays the dark patch under a car on the plane its four tyres stand on. Off the wheels and not off a ray of
    /// its own, so a remote car, which has no springs, gets the same one.
    /// </summary>
    public sealed class ContactShade : MonoBehaviour
    {
        /// <summary>How far the patch reaches past the wheels, as a multiple of track and wheelbase.</summary>
        private const float Wide = 1.62f;
        private const float Long = 1.95f;

        /// <summary>Over the road, in metres. The shader's depth offset does the rest.</summary>
        private const float Lift = 0.035f;

        [SerializeField] private Transform patch;
        [SerializeField] private VehicleBodySet bodies;

        [Tooltip("The car's own controller. Empty on a remote car, whose wheels are always on the ground.")]
        [SerializeField] private VehicleController controller;

        [Tooltip("Front left, front right, rear left, rear right: the controller's order.")]
        [SerializeField] private Transform[] wheels = new Transform[0];

        private bool shown = true;

        private void LateUpdate()
        {
            // A car in the air takes its wheels with it, and a shadow flying along under it is worse than none.
            // A remote car outside the streamed world is hidden through its renderer, and this goes with it.
            MeshRenderer shell = bodies.ActiveRenderer;
            bool down = shell != null && shell.enabled
                && (controller == null || controller.GroundedWheelCount >= 2);
            if (down != shown)
            {
                shown = down;
                patch.gameObject.SetActive(down);
            }

            if (down)
            {
                Place();
            }
        }

        /// <summary>The same patch under a copy of the car that stands on a level floor, <paramref name="floor"/>.</summary>
        public void LayUnder(Transform copy, Transform floor, VehicleConfig config)
        {
            Vector3 front = config.WheelAnchorLocal(0);
            Vector3 rear = config.WheelAnchorLocal(2);
            GameObject laid = Instantiate(patch.gameObject, copy);
            laid.SetActive(true);
            Vector3 middle = copy.TransformPoint(new Vector3(0f, 0f, (front.z + rear.z) * 0.5f));
            middle.y = floor.position.y + Lift;
            laid.transform.SetPositionAndRotation(middle, copy.rotation);
            laid.transform.localScale = new Vector3(Mathf.Abs(front.x) * 2f * Wide, 1f, (front.z - rear.z) * Long);
        }

        /// <summary>Public for the previews: nothing here ticks in a saved scene.</summary>
        public void Place()
        {
            if (patch == null || wheels.Length < 4)
            {
                return;
            }

            Vector3 front = (wheels[0].position + wheels[1].position) * 0.5f;
            Vector3 rear = (wheels[2].position + wheels[3].position) * 0.5f;
            Vector3 left = (wheels[0].position + wheels[2].position) * 0.5f;
            Vector3 right = (wheels[1].position + wheels[3].position) * 0.5f;
            Vector3 along = front - rear;
            Vector3 across = right - left;
            Vector3 up = Vector3.Cross(along, across);
            if (up.sqrMagnitude < 0.01f)
            {
                return;
            }

            up.Normalize();
            patch.SetPositionAndRotation(
                (front + rear) * 0.5f - up * (bodies.ActiveWheelRadius - Lift), Quaternion.LookRotation(along, up));
            patch.localScale = new Vector3(across.magnitude * Wide, 1f, along.magnitude * Long);
        }
    }
}

using UnityEngine;

namespace Horizon.Vehicle
{
    /// <summary>
    /// Turns the wheel in the cabin with the front wheels. One on each shell, so only the one being driven
    /// is ever updated.
    /// </summary>
    public sealed class SteeringWheel : MonoBehaviour
    {
        [SerializeField] private VehicleController vehicle;

        [Tooltip("Degrees of wheel per degree of front wheel. A real rack is nearer fifteen, and at speed "
               + "fifteen of these cars' angles is a blur of spokes.")]
        [SerializeField] private float ratio = 4.5f;

        [SerializeField] private float furthest = 150f;

        private Quaternion straight;

        private void Awake()
        {
            straight = transform.localRotation;

            if (vehicle == null)
            {
                vehicle = GetComponentInParent<VehicleController>();
            }
        }

        private void LateUpdate()
        {
            if (vehicle != null)
            {
                float turned = Mathf.Clamp(vehicle.SteerAngle * ratio, -furthest, furthest);
                transform.localRotation = straight * Quaternion.Euler(0f, 0f, -turned);
            }
        }
    }
}

using UnityEngine;

namespace Horizon.Vehicle
{
    /// <summary>
    /// Leans the visible shell further than the physics does: roll in a corner, dive and squat, and the
    /// shiver of a loose surface.
    ///
    /// <para><b>Nothing here reaches the handling.</b> The rigidbody already rolls and pitches on its
    /// springs, by an amount tuned for grip, and from seven metres behind that amount is a couple of
    /// pixels. This turns the object holding the ten shells inside the chassis. The wheels hang off the
    /// chassis, so they stay on the road while the arches move over them, which is what is read as a
    /// spring being compressed.</para>
    ///
    /// <para>The shell is on a spring of its own, slightly underdamped, so it settles after a corner
    /// instead of tracking it.</para>
    /// </summary>
    public sealed class BodyMotion : MonoBehaviour
    {
        [SerializeField] private VehicleController vehicle;

        [Tooltip("The parent of the ten shells. Everything under it moves: lamps, beams and tailpipes too.")]
        [SerializeField] private Transform shell;

        [Tooltip("Degrees of extra roll at one g. These cars corner at up to two and a half, and the arches "
               + "have about nine centimetres of air over the tyre.")]
        [SerializeField] private float rollPerG = 1.05f;

        [Tooltip("Degrees of extra dive at one g of braking.")]
        [SerializeField] private float divePerG = 1.7f;

        [Tooltip("Degrees of extra squat at one g of acceleration.")]
        [SerializeField] private float squatPerG = 1.9f;

        [Tooltip("Metres the shell sinks at one g of upward acceleration: a compression, a landing.")]
        [SerializeField] private float heavePerG = 0.03f;

        [Tooltip("Metres of shiver on open ground at speed.")]
        [SerializeField] private float roughHeave = 0.008f;

        [Tooltip("Natural frequency of the shell, Hz.")]
        [SerializeField] private float frequency = 1.7f;

        [Range(0.1f, 1f)]
        [SerializeField] private float damping = 0.5f;

        /// <summary>Height the shell turns about, metres from the chassis origin: roughly the axles.</summary>
        private const float PivotHeight = -0.25f;

        /// <summary>Static spring sag of the default car, metres. A softer car leans more.</summary>
        private const float ReferenceSag = 0.073f;

        /// <summary>A change of speed no tyre can make in one step is the car having been placed.</summary>
        private const float PlacedDeltaV = 6f;

        private const float LargestStep = 1f / 60f;

        private Rigidbody body;
        private Vector3 previousVelocity;
        private Vector3 acceleration;

        private Vector3 position;
        private Vector3 speed;

        /// <summary>Pitch and roll of the shell in degrees and its heave in metres, for the overlay.</summary>
        public Vector3 Pose => position;

        private void Awake()
        {
            if (vehicle == null)
            {
                vehicle = GetComponent<VehicleController>();
            }

            body = GetComponent<Rigidbody>();
        }

        private void FixedUpdate()
        {
            Vector3 velocity = body.linearVelocity;
            Vector3 change = velocity - previousVelocity;
            previousVelocity = velocity;

            if (change.sqrMagnitude > PlacedDeltaV * PlacedDeltaV)
            {
                return;
            }

            Vector3 local = transform.InverseTransformDirection(change)
                            / (Time.fixedDeltaTime * Physics.gravity.magnitude);

            acceleration = Vector3.Lerp(acceleration, local, 1f - Mathf.Exp(-14f * Time.fixedDeltaTime));
        }

        private void LateUpdate()
        {
            float deltaTime = Time.deltaTime;
            if (shell == null || vehicle == null || vehicle.Config == null || deltaTime <= 0f)
            {
                return;
            }

            VehicleConfig config = vehicle.Config;
            float sag = config.Mass * Physics.gravity.magnitude / (4f * Mathf.Max(1f, config.SuspensionStiffness));
            float soft = Mathf.Clamp(sag / ReferenceSag, 0.7f, 1.35f);

            float ahead = Mathf.Clamp(acceleration.z, -1.4f, 1.2f);
            var wanted = new Vector3(
                -ahead * (ahead > 0f ? squatPerG : divePerG) * soft,
                Mathf.Clamp(acceleration.x, -2.3f, 2.3f) * rollPerG * soft,
                -Mathf.Clamp(acceleration.y, -1f, 1f) * heavePerG * soft);

            float pace = Mathf.Clamp01(Mathf.Abs(vehicle.ForwardSpeed) / 18f);
            float shiver = vehicle.SurfaceRoughness * pace;
            if (shiver > 0.001f)
            {
                float t = Time.time * 13f;
                wanted.z += (Mathf.PerlinNoise(t, 3f) - 0.5f) * 2f * roughHeave * shiver;
                wanted.x += (Mathf.PerlinNoise(t, 47f) - 0.5f) * 1.2f * shiver;
                wanted.y += (Mathf.PerlinNoise(t, 91f) - 0.5f) * 1.6f * shiver;
            }

            // Sub-stepped, because a spring integrated over a streaming hitch throws the shell off the car.
            float rate = 2f * Mathf.PI * frequency;
            float left = Mathf.Min(deltaTime, 0.1f);
            while (left > 0f)
            {
                float step = Mathf.Min(left, LargestStep);
                speed += ((wanted - position) * (rate * rate) - speed * (2f * damping * rate)) * step;
                position += speed * step;
                left -= step;
            }

            Apply(position);
        }

        /// <summary>
        /// Puts the shell at a pitch and roll in degrees and a heave in metres. Public for the preview, which
        /// photographs a car in a corner without driving one.
        /// </summary>
        public void Apply(Vector3 pose)
        {
            Quaternion turn = Quaternion.Euler(pose.x, 0f, pose.y);
            var pivot = new Vector3(0f, PivotHeight, 0f);

            shell.localRotation = turn;
            shell.localPosition = pivot - turn * pivot + new Vector3(0f, pose.z, 0f);
        }
    }
}

using Horizon.Core;
using UnityEngine;

namespace Horizon.Vehicle
{
    /// <summary>
    /// Dust off a loose surface and spray off a wet one. Two emitters for four wheels, fed by hand at the
    /// contact patches for the reasons <see cref="TyreSmoke"/> gives.
    ///
    /// <para>Driven by rolling rather than by slip, which is what separates it from the smoke: a tyre that
    /// grips perfectly on gravel still throws gravel. It is most of what tells speed from behind the car,
    /// because it is the one thing near the camera that is left where it was made.</para>
    /// </summary>
    public sealed class WheelSpray : MonoBehaviour
    {
        [SerializeField] private VehicleController vehicle;
        [SerializeField] private ParticleSystem dust;
        [SerializeField] private ParticleSystem spray;

        [Tooltip("Particles per second from one wheel at speed.")]
        [SerializeField] private float dustRate = 34f;
        [SerializeField] private float sprayRate = 80f;

        [Tooltip("Speed in m/s at which dust starts and at which it is full.")]
        [SerializeField] private Vector2 dustSpeed = new Vector2(3f, 22f);

        [Tooltip("The same for water. Later than dust: under forty a wet road only shines.")]
        [SerializeField] private Vector2 spraySpeed = new Vector2(9f, 34f);

        [Tooltip("Above these heights the ground is snow, and what comes off it is white.")]
        [SerializeField] private Vector2 snowLine = new Vector2(560f, 640f);

        private const int LargestBurst = 8;

        private static readonly Color Stone = new Color(0.74f, 0.68f, 0.58f);
        private static readonly Color Earth = new Color(0.62f, 0.54f, 0.41f);
        private static readonly Color Snow = new Color(0.94f, 0.96f, 1f);
        private static readonly Color Water = new Color(0.86f, 0.90f, 0.95f);

        private readonly float[] owed = new float[4];

        private Rigidbody body;

        /// <summary>Share of the full count to draw, 0 to 1. Set by the quality level.</summary>
        public float Share { get; set; } = 1f;

        /// <summary>Particles thrown since the scene began, for the play test.</summary>
        public int Thrown { get; private set; }

        private void Awake()
        {
            if (vehicle == null)
            {
                vehicle = GetComponentInParent<VehicleController>();
            }

            body = vehicle != null ? vehicle.GetComponent<Rigidbody>() : null;
        }

        private void LateUpdate()
        {
            float deltaTime = Time.deltaTime;
            if (vehicle == null || body == null || deltaTime <= 0f || Share <= 0f)
            {
                return;
            }

            float speed = body.linearVelocity.magnitude;
            if (speed < dustSpeed.x)
            {
                return;
            }

            Color air = AirLight();

            for (int i = 0; i < owed.Length; i++)
            {
                if (!vehicle.TryGetWheelContact(i, out VehicleController.WheelContact contact))
                {
                    owed[i] = 0f;
                    continue;
                }

                bool loose = contact.Surface != SurfaceKind.Asphalt;
                float wet = vehicle.RoadWetness;

                // A soaked verge throws water too, but it holds most of it.
                float amount = loose
                    ? Mathf.InverseLerp(dustSpeed.x, dustSpeed.y, speed) * (1f - 0.75f * wet)
                    : Mathf.InverseLerp(spraySpeed.x, spraySpeed.y, speed) * wet;

                if (amount <= 0f)
                {
                    owed[i] = 0f;
                    continue;
                }

                // The back wheels run in what the front ones have already thrown up.
                float axle = i < 2 ? 0.45f : 1f;
                owed[i] += (loose ? dustRate : sprayRate) * amount * axle * Share * deltaTime;

                int count = Mathf.Min((int)owed[i], LargestBurst);
                if (count == 0)
                {
                    continue;
                }

                owed[i] -= count;
                Throw(loose ? dust : spray, contact, amount, count, loose, air);
            }
        }

        private void Throw(
            ParticleSystem system, in VehicleController.WheelContact contact,
            float amount, int count, bool loose, Color air)
        {
            if (system == null)
            {
                return;
            }

            float size = loose ? Mathf.Lerp(0.4f, 1.0f, amount) : Mathf.Lerp(0.40f, 1.0f, amount);

            Color colour = Water;
            if (loose)
            {
                float cold = Mathf.InverseLerp(snowLine.x, snowLine.y, contact.Point.y);
                colour = contact.Surface == SurfaceKind.Shoulder ? Stone : Earth;
                colour = Color.Lerp(colour, Snow, cold);
            }

            colour *= air;
            colour.a = loose ? Mathf.Lerp(0.30f, 0.62f, amount) : Mathf.Lerp(0.10f, 0.24f, amount);

            // Dragged along behind the car for a moment, then left standing.
            Vector3 carried = body.linearVelocity * (loose ? 0.22f : 0.38f);

            var parameters = new ParticleSystem.EmitParams
            {
                position = contact.Point + contact.Normal * (size * 0.3f),
                startSize = size,
                startColor = colour,
                velocity = carried + contact.Normal * ((loose ? 1.1f : 2.0f) * (0.4f + amount)),
                applyShapeToPosition = false,
            };

            // Along the ground covered since the last frame, or at speed they are beads on a string.
            Vector3 covered = body.linearVelocity * Time.deltaTime;
            for (int i = 0; i < count; i++)
            {
                parameters.position = contact.Point + contact.Normal * (size * 0.3f) - covered * Random.value;
                parameters.startSize = size * Random.Range(0.6f, 1.25f);
                system.Emit(parameters, 1);
            }

            Thrown += count;
        }

        /// <summary>
        /// How bright a puff is at this hour. The particle shader is unlit, so without it smoke glows at
        /// midnight. The air's own colour is the answer, because hanging in it is all a puff does.
        /// </summary>
        public static Color AirLight()
        {
            Color fog = RenderSettings.fogColor;
            float level = Mathf.Max(fog.r, Mathf.Max(fog.g, fog.b));
            Color hue = level > 0.001f ? fog / level : Color.white;

            Color light = Color.Lerp(Color.white, hue, 0.45f) * Mathf.Clamp(level * 1.25f, 0.10f, 1f);
            light.a = 1f;
            return light;
        }
    }
}

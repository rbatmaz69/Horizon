using UnityEngine;

namespace Horizon.Vehicle
{
    /// <summary>
    /// What moves in a cabin besides the steering wheel: the three hands, the wipers, and the rain on the
    /// glass. One on each shell, so only the car being driven is ever updated.
    ///
    /// <para>It does not know which camera is looking or what the weather is. <c>CockpitDirector</c> in
    /// <c>Horizon.Game</c> tells it both.</para>
    /// </summary>
    public sealed class Cockpit : MonoBehaviour
    {
        [SerializeField] private Transform speedHand;
        [SerializeField] private Transform revHand;
        [SerializeField] private Transform fuelHand;
        [SerializeField] private float dialTilt = 18f;

        [SerializeField] private Transform[] wipers = new Transform[0];
        [SerializeField] private Vector3 glassFoot;
        [SerializeField] private Vector3 glassUp = Vector3.up;
        [SerializeField] private float wiperLength = 0.5f;

        [Tooltip("The windscreen with the drops on it. Drawn from the driver's seat only.")]
        [SerializeField] private MeshRenderer rain;

        [SerializeField] private bool open;

        private const float WiperFrom = 3f;
        private const float WiperTo = 122f;
        private const float StrokeSeconds = 1.35f;
        private const float HandResponse = 12f;

        private static readonly int WiperId = Shader.PropertyToID("_HorizonWiper");
        private static readonly int WiperAtId = Shader.PropertyToID("_HorizonWiperAt");

        private VehicleController vehicle;
        private FuelTank tank;
        private VehicleConfig face;
        private float fullRevs = 1000f;
        private float fullSpeed = 100f;
        private float shownRevs;
        private float shownSpeed;
        private float shownFuel = -1f;
        private float stroke;

        /// <summary>Whether somebody is looking out of this car rather than at it.</summary>
        public bool Driven { get; set; }

        /// <summary>What the cloth and the doors can be covered in, after the car's own.</summary>
        private static readonly Color[] Covers =
        {
            new Color(0f, 0f, 0f, 0f), new Color(0.62f, 0.30f, 0.13f, 1f), new Color(0.86f, 0.79f, 0.65f, 1f),
        };

        /// <summary>A global and no property of the material, which every car's cabin shares and git keeps.</summary>
        public static void Cover(int index)
        {
            Shader.SetGlobalColor("_HorizonCabinTint", Covers[Mathf.Clamp(index, 0, Covers.Length - 1)].linear.a > 0.5f
                ? Covers[index] : Color.clear);
        }

        /// <summary>How much rain reaches the glass, 0..1.</summary>
        public float Rain { get; set; }

        /// <summary>A car without a roof lets the sound of itself in.</summary>
        public bool Open => open;

        /// <summary>
        /// Puts the hands and wipers where these numbers want them. Public for the preview tools: no Update
        /// has run in a saved scene, and hands that have never moved lie across their dials.
        /// </summary>
        public void Pose(float speed01, float revs01, float fuel01, float strokes)
        {
            Turn(speedHand, speed01);
            Turn(revHand, revs01);
            Turn(fuelHand, fuel01);

            float swing = Mathf.Lerp(WiperFrom, WiperTo, 0.5f - 0.5f * Mathf.Cos(strokes * Mathf.PI * 2f));
            Vector3 outward = Vector3.Cross(glassUp, Vector3.right);
            Quaternion onGlass = Quaternion.LookRotation(outward.z >= 0f ? outward : -outward, glassUp);
            for (int i = 0; i < wipers.Length; i++)
            {
                wipers[i].localRotation = onGlass * Quaternion.Euler(0f, 0f, swing);
            }

            bool running = Rain > 0.03f || strokes > 0f;
            Shader.SetGlobalVector(WiperId, new Vector4(strokes, running ? 1f : 0f, Rain, wiperLength));
            if (wipers.Length > 1)
            {
                Shader.SetGlobalVector(WiperAtId, new Vector4(
                    wipers[0].localPosition.x, wipers[1].localPosition.x, 0.02f, WiperTo * Mathf.Deg2Rad));
            }

            if (rain != null && rain.enabled != (Driven && Rain > 0.01f))
            {
                rain.enabled = !rain.enabled;
            }
        }

        private void Turn(Transform hand, float share)
        {
            if (hand != null)
            {
                hand.localRotation = Quaternion.Euler(dialTilt, 0f, 0f)
                                     * Quaternion.Euler(0f, 0f, 135f - 270f * Mathf.Clamp01(share));
            }
        }

        private void Awake()
        {
            vehicle = GetComponentInParent<VehicleController>();
            tank = vehicle != null ? vehicle.GetComponentInChildren<FuelTank>() : null;
        }

        private void LateUpdate()
        {
            if (vehicle == null || vehicle.Config == null)
            {
                return;
            }

            if (!ReferenceEquals(vehicle.Config, face))
            {
                // The rev counter in the corner of the screen rounds up to the next thousand. So does this one.
                face = vehicle.Config;
                fullRevs = Mathf.Max(1f, Mathf.Ceil(face.RedlineRpm / 1000f)) * 1000f;
                fullSpeed = Mathf.Ceil(face.TopSpeed * 3.6f / 20f) * 20f;
            }

            // A stroke that has begun is finished, and the blades lie down where they started.
            if (Rain > 0.03f || stroke > 0f)
            {
                stroke += Time.deltaTime / StrokeSeconds;
                if (stroke >= 1f)
                {
                    stroke = Rain > 0.03f ? stroke - 1f : 0f;
                }
            }

            float follow = 1f - Mathf.Exp(-HandResponse * Time.deltaTime);
            shownRevs = Mathf.Lerp(shownRevs, vehicle.EngineRpm / fullRevs, follow);
            shownSpeed = Mathf.Lerp(shownSpeed, Mathf.Abs(vehicle.SpeedKmh) / fullSpeed, follow);
            float fuel = tank != null ? tank.Fraction01 : 1f;
            shownFuel = shownFuel < 0f ? fuel : Mathf.Lerp(shownFuel, fuel, follow * 0.1f);

            Pose(shownSpeed, shownRevs, shownFuel, stroke);
        }
    }
}

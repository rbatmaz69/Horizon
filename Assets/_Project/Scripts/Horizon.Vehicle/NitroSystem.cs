using UnityEngine;

namespace Horizon.Vehicle
{
    /// <summary>
    /// The bottle: how much is in it, whether it is open, and what that does to the car.
    ///
    /// <para>Every car has one, the rivals' too. It is filled by driving well and never by waiting: a slide, a
    /// hole in the air behind somebody, a close pass. A trickle comes back by itself, so nobody is without
    /// one for good.</para>
    ///
    /// <para>Most of the push is torque, and so goes through the tyres and their grip like everything else.
    /// The rest is a straight shove, which is what makes it felt in the top gear, where torque alone is
    /// eaten by the limiter.</para>
    /// </summary>
    [RequireComponent(typeof(VehicleController))]
    [DefaultExecutionOrder(-20)]
    public sealed class NitroSystem : MonoBehaviour
    {
        /// <summary>Seconds a full stock bottle lasts.</summary>
        public const float StockSeconds = 4f;

        private const float StockTorque = 0.32f;

        /// <summary>The shove, in metres per second squared.</summary>
        private const float StockThrust = 1.5f;

        private const float DriftFill = 0.10f;
        private const float SlipstreamFill = 0.07f;
        private const float Trickle = 0.012f;

        /// <summary>Under this it does not open, so a held button does not stutter at the bottom.</summary>
        private const float LeastToOpen = 0.08f;

        private VehicleController vehicle;
        private Rigidbody body;

        /// <summary>0 to 1.</summary>
        public float Charge { get; private set; } = 1f;

        public bool Active { get; private set; }

        /// <summary>Eased, for whatever shows it: the lens, the flame and the sound open and shut together.</summary>
        public float Level { get; private set; }

        /// <summary>The button. Whoever drives the car writes it.</summary>
        public bool Wanted { get; set; }

        /// <summary>Off for a race that forbids it.</summary>
        public bool Allowed { get; set; } = true;

        /// <summary>1 for the stock bottle. Tuning makes it larger and stronger.</summary>
        public float Size { get; set; } = 1f;
        public float Strength { get; set; } = 1f;

        /// <summary>Seconds it has been open since <see cref="Restart"/>.</summary>
        public float Spent { get; private set; }

        private void Awake()
        {
            vehicle = GetComponent<VehicleController>();
            body = GetComponent<Rigidbody>();
        }

        public void Restart(float charge)
        {
            Charge = Mathf.Clamp01(charge);
            Spent = 0f;
            Wanted = false;
            Shut();
            Level = 0f;
        }

        public void Give(float share)
        {
            Charge = Mathf.Clamp01(Charge + Mathf.Max(0f, share) / Mathf.Max(0.5f, Size));
        }

        private void OnDisable() => Shut();

        private void Shut()
        {
            Active = false;
            if (vehicle != null)
            {
                vehicle.NitroTorque = 0f;
                vehicle.NitroThrust = 0f;
            }
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            bool can = Allowed && Wanted && !vehicle.HeldOnLine && !vehicle.IsReversing && !vehicle.IsOutOfFuel
                       && vehicle.ForwardSpeed > 3f && vehicle.BrakeInput < 0.1f;
            Active = can && Charge > (Active ? 0f : LeastToOpen);

            if (Active)
            {
                Charge = Mathf.Max(0f, Charge - dt / (StockSeconds * Mathf.Max(0.5f, Size)));
                Spent += dt;
                vehicle.NitroTorque = StockTorque * Strength;

                // The shove is not geared, so past the car's own top speed it has to end by itself.
                float top = vehicle.Config != null ? vehicle.Config.TopSpeed : 60f;
                vehicle.NitroThrust = StockThrust * Strength * body.mass
                                      * (1f - Mathf.InverseLerp(top * 1.02f, top * 1.12f, vehicle.ForwardSpeed));
            }
            else
            {
                Shut();
                float fill = Trickle;
                if (vehicle.IsDrifting && vehicle.ForwardSpeed > 9f)
                {
                    fill += DriftFill * Mathf.InverseLerp(9f, 22f, vehicle.ForwardSpeed);
                }

                fill += SlipstreamFill * vehicle.Slipstream;
                if (vehicle.ForwardSpeed > 5f)
                {
                    Give(fill * dt);
                }
            }

            Level = Mathf.MoveTowards(Level, Active ? 1f : 0f, dt * (Active ? 6f : 3f));
        }
    }
}

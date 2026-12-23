using UnityEngine;

namespace Horizon.Vehicle
{
    /// <summary>
    /// One number for how fast a car is, 100 to 999, worked out from its configuration as it stands: tuned,
    /// restricted or stock. The class it races in follows from it.
    ///
    /// <para>It drives the car down a straight in arithmetic, gear by gear, and reads its grip off the tyre
    /// curve. The handling bench prints both beside what the real car did, so the two cannot come apart
    /// unseen.</para>
    /// </summary>
    public readonly struct PerformanceIndex
    {
        public readonly int Value;

        /// <summary>Seconds from rest to 100 km/h.</summary>
        public readonly float ToHundred;

        public readonly float TopKmh;

        /// <summary>What it corners at on a flat circle, g.</summary>
        public readonly float Grip;

        public readonly float PowerPs;

        private PerformanceIndex(int value, float toHundred, float topKmh, float grip, float powerPs)
        {
            Value = value;
            ToHundred = toHundred;
            TopKmh = topKmh;
            Grip = grip;
            PowerPs = powerPs;
        }

        private const float Hundred = 100f / 3.6f;
        private const float Step = 0.04f;

        /// <summary>Weight that comes off the axle that does not drive, as a share, at one g of push.</summary>
        private const float Shift = 0.16f;

        /// <summary>The share of the tyre curve a whole car gets out of it on a circle.</summary>
        private const float CircleShare = 0.807f;

        public static PerformanceIndex Of(VehicleConfig config)
        {
            if (config == null)
            {
                return default;
            }

            float gravity = Physics.gravity.magnitude;
            float speed = 0f;
            float time = 0f;
            float hundredAt = 0f;
            float pause = 0f;
            int gear = 0;
            float driven = config.DrivenAxle == DrivenAxle.All ? 1f : 0.5f;
            float roll = 2f * Mathf.PI * config.WheelRadius;
            float last = 0f;

            while (time < 70f)
            {
                float ratio = config.RatioForGear(gear) * config.FinalDrive;
                float rpm = speed / roll * 60f * ratio;
                if (rpm >= config.UpshiftRpm && gear < config.ForwardGearCount - 1)
                {
                    gear++;
                    pause = config.ShiftTime;
                    continue;
                }

                float push = 0f;
                if (pause > 0f)
                {
                    pause -= Step;
                }
                else if (rpm < config.RedlineRpm)
                {
                    float turning = Mathf.Max(rpm, Mathf.Lerp(config.RedlineRpm * 0.55f, config.IdleRpm, speed / 3.5f));
                    float torque = config.MaxTorqueNm * Mathf.Max(0f, config.TorqueByRpm.Evaluate(
                        turning / config.RedlineRpm));
                    push = torque * ratio * config.DrivetrainEfficiency / config.WheelRadius;

                    float share = config.DrivenAxle == DrivenAxle.Rear ? driven + Shift
                        : config.DrivenAxle == DrivenAxle.Front ? driven - Shift * 0.5f : driven;
                    float hold = config.LateralGrip.Evaluate(1f) * (config.Mass * gravity + config.Downforce * speed * speed)
                                 * share * 0.9f;
                    push = Mathf.Min(push, hold);
                }

                float drag = config.AeroDrag * speed * speed + config.RollingResistanceN * 4f;
                float acceleration = (push - drag) / config.Mass;
                speed = Mathf.Max(0f, speed + acceleration * Step);
                time += Step;
                if (hundredAt <= 0f && speed >= Hundred)
                {
                    hundredAt = time;
                }

                if (time > 20f && pause <= 0f && Mathf.Abs(speed - last) < 0.0002f)
                {
                    break;
                }

                last = speed;
            }

            float grip = config.LateralGrip.Evaluate(1f) * 0.5f * (1f + config.RearGripBias) * CircleShare;
            // The arithmetic loses no time to a tyre finding its slip or a box finding its gear. The bench says how
            // much that is, and it is nearly the same for every car.
            float hundred = hundredAt > 0f ? hundredAt * 1.04f + 0.5f : 70f;
            float top = speed * 3.6f;
            float index = 100f + 900f * (0.40f * Mathf.InverseLerp(1.8f, 11f, Hundred / hundred)
                                         + 0.25f * Mathf.InverseLerp(150f, 360f, top)
                                         + 0.35f * Mathf.InverseLerp(1.9f, 3.4f, grip));

            float best = 0f;
            for (int i = 0; i <= 40; i++)
            {
                float at = i / 40f;
                float rpm = Mathf.Lerp(config.IdleRpm, config.RedlineRpm, at);
                best = Mathf.Max(best, config.MaxTorqueNm * config.TorqueByRpm.Evaluate(rpm / config.RedlineRpm) * rpm * (2f * Mathf.PI / 60f));
            }

            return new PerformanceIndex(
                Mathf.Clamp(Mathf.RoundToInt(index), 100, 999), hundred, top, grip, best / 735.5f);
        }
    }
}

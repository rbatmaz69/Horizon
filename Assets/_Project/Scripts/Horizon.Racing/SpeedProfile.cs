using Horizon.Vehicle;
using UnityEngine;

namespace Horizon.Racing
{
    /// <summary>
    /// How fast one particular car can be at every point of a course: what its tyres hold in the bend there,
    /// and no more than it can still brake from or have reached by then.
    /// </summary>
    public sealed class SpeedProfile
    {
        private const float Gravity = 9.81f;

        /// <summary>The share of the brakes and of the engine that is planned on.</summary>
        private const float BrakeShare = 0.72f;

        private readonly RaceRoute route;
        private readonly float[] speed;

        /// <summary>Seconds from the start to the finish, once round on a circuit, from a flying start.</summary>
        public float Seconds { get; private set; }

        public SpeedProfile(RaceRoute route, VehicleConfig config, float grip01, float wetGrip = 1f)
        {
            this.route = route;
            int n = route.Count;
            speed = new float[n];
            PerformanceIndex index = PerformanceIndex.Of(config);
            float mu = index.Grip * grip01 * wetGrip;
            float lift = mu * config.Downforce / config.Mass;
            float top = index.TopKmh / 3.6f * 0.995f;

            for (int i = 0; i < n; i++)
            {
                float bend = Mathf.Abs(route.Bend[i]);

                // On a crest the car is lighter by its own speed squared, in a dip heavier.
                float need = bend - lift - mu * Mathf.Clamp(route.Crest[i], -0.02f, 0.006f);
                float most = need > 1e-5f ? Mathf.Sqrt(mu * Gravity / need) : top;

                // Over the top of a rise with a bend behind it the wheels have to be on the road to turn at all.
                float crest = 0f, turn = 0f;
                for (int k = -3; k <= 12; k++)
                {
                    int j = route.Loop ? (i + k + n) % n : Mathf.Clamp(i + k, 0, n - 1);
                    crest = k <= 3 ? Mathf.Max(crest, -route.Crest[j]) : crest;
                    turn = Mathf.Max(turn, Mathf.Abs(route.Bend[j]));
                }

                if (turn > 0.0015f && crest > 0.0008f)
                {
                    most = Mathf.Min(most, Mathf.Sqrt(0.72f * Gravity / crest));
                }

                speed[i] = Mathf.Min(top, most);
            }

            float brakes = Mathf.Min(mu * Gravity, config.BrakeForce / config.Mass) * BrakeShare;
            int rounds = route.Loop ? 2 : 1;
            for (int j = rounds * n - 1; j >= 0; j--)
            {
                int i = j % n;
                int next = i + 1;
                if (next >= n)
                {
                    if (!route.Loop)
                    {
                        continue;
                    }

                    next = 0;
                }

                float used = UsedByBend(speed[next], i, mu, lift);
                float climb = Gravity * (route.Centre[next].y - route.Centre[i].y) / route.Step;
                float slow = Mathf.Max(1.5f, brakes * used + climb);
                speed[i] = Mathf.Min(speed[i], Mathf.Sqrt(speed[next] * speed[next] + 2f * slow * route.Step));
            }

            reachable = (float[])speed.Clone();
            float power = index.PowerPs * 735.5f * config.DrivetrainEfficiency * 0.88f;
            float push = mu * Gravity * (config.DrivenAxle == DrivenAxle.All ? 0.85f : 0.55f);
            for (int j = 0; j < rounds * n; j++)
            {
                int i = j % n;
                int before = i - 1;
                if (before < 0)
                {
                    if (!route.Loop)
                    {
                        continue;
                    }

                    before = n - 1;
                }

                float v = Mathf.Max(4f, reachable[before]);
                float climb = Gravity * (route.Centre[i].y - route.Centre[before].y) / route.Step;
                float gain = Mathf.Min(power / (config.Mass * v), push * UsedByBend(v, before, mu, lift))
                             - config.AeroDrag * v * v / config.Mass - climb;
                reachable[i] = Mathf.Min(reachable[i], Mathf.Sqrt(Mathf.Max(16f, v * v + 2f * gain * route.Step)));
            }

            Seconds = 0f;
            for (int i = 0; i < n; i++)
            {
                float d = i * route.Step;
                if (route.Loop || (d >= route.StartAt && d < route.FinishAt))
                {
                    Seconds += route.Step / Mathf.Max(3f, reachable[i]);
                }
            }
        }

        /// <summary>The speed with acceleration counted as well: what a lap is timed with, and what a car on
        /// rails drives.</summary>
        private readonly float[] reachable;

        /// <summary>What is left for braking or pushing while the tyre is also holding a bend.</summary>
        private float UsedByBend(float v, int i, float mu, float lift)
        {
            float held = mu * Gravity + lift * v * v;
            float share = Mathf.Clamp01(v * v * Mathf.Abs(route.Bend[i]) / Mathf.Max(1f, held));
            return Mathf.Max(0.12f, Mathf.Sqrt(1f - share * share));
        }

        /// <summary>The most the car may be doing here.</summary>
        public float LimitAt(float distance) => Read(speed, distance);

        /// <summary>What it would be doing here if it had come round flat out.</summary>
        public float PaceAt(float distance) => Read(reachable, distance);

        private float Read(float[] values, float distance)
        {
            float at = route.Wrap(distance) / route.Step;
            int from = Mathf.Min((int)at, values.Length - 1);
            int to = route.Loop ? (from + 1) % values.Length : Mathf.Min(from + 1, values.Length - 1);
            return Mathf.Lerp(values[from], values[to], at - from);
        }
    }
}

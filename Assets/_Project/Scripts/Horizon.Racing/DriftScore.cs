using UnityEngine;

namespace Horizon.Racing
{
    /// <summary>
    /// Points for going sideways: the angle, the speed and how long it is held. Slides that follow each other
    /// closely are one chain and each is worth more; a knock takes what the chain had gathered.
    /// </summary>
    public sealed class DriftScore
    {
        private const float LeastAngle = 11f;
        private const float LeastSpeed = 8f;
        private const float Patience = 1.6f;

        private float idle;
        private float held;

        public float Banked { get; private set; }

        /// <summary>What the running chain is worth so far, before its multiplier.</summary>
        public float Chain { get; private set; }

        public int Multiplier { get; private set; } = 1;
        public bool Drifting { get; private set; }
        public float Angle { get; private set; }
        public float Total => Banked + Chain * Multiplier;

        public void Restart()
        {
            Banked = Chain = idle = held = Angle = 0f;
            Multiplier = 1;
            Drifting = false;
        }

        public void Step(float dt, float slipDegrees, float speed, int wheelsDown, bool onRoad)
        {
            float angle = Mathf.Abs(slipDegrees);
            bool now = angle > LeastAngle && angle < 100f && speed > LeastSpeed && wheelsDown >= 2 && onRoad;
            Angle = now ? angle : 0f;
            if (now)
            {
                if (!Drifting && idle > 0.35f && Chain > 0f)
                {
                    Multiplier = Mathf.Min(8, Multiplier + 1);
                    held = 0f;
                }

                idle = 0f;
                held += dt;
                float worth = Mathf.Min(angle, 60f) / 30f * (speed / 14f) * 100f;
                Chain += worth * Mathf.Clamp(0.6f + held * 0.4f, 0.6f, 1.8f) * dt;
            }
            else if (Chain > 0f)
            {
                idle += dt;
                if (idle > Patience || speed < 4f)
                {
                    Bank();
                }
            }

            Drifting = now;
        }

        public void Bank()
        {
            Banked += Chain * Multiplier;
            Chain = 0f;
            Multiplier = 1;
            idle = held = 0f;
        }

        /// <summary>A knock: the chain is gone.</summary>
        public void Knock()
        {
            Chain = 0f;
            Multiplier = 1;
            idle = held = 0f;
        }
    }
}

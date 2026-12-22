using UnityEngine;

namespace Horizon.Input
{
    /// <summary>
    /// How much steering a given amount of control asks for.
    ///
    /// <para>Bent for the controls that have a middle: the wheel, the tilt and a stick. Around the centre
    /// the first tenth of travel is what holds a straight on a motorway, and a straight line gives it as
    /// much authority as the last. Full travel is still full lock. The arrows and the keys ramp by
    /// themselves and pass through unbent: a button has no first tenth.</para>
    /// </summary>
    public static class SteerCurve
    {
        /// <summary>Share of the cubic in the answer. At a third, half travel asks for 0.38.</summary>
        private const float WheelBend = 0.32f;
        private const float TiltBend = 0.26f;
        private const float StickBend = 0.45f;

        public static float Wheel(float travel) => Bend(travel, WheelBend);

        public static float Tilt(float travel) => Bend(travel, TiltBend);

        public static float Stick(float travel) => Bend(travel, StickBend);

        /// <summary>Cuts a dead middle out and spreads what is left, so there is no step at its edge.</summary>
        public static float Deadzone(float travel, float dead)
        {
            float size = Mathf.Abs(travel);
            return size <= dead ? 0f : Mathf.Sign(travel) * (size - dead) / (1f - dead);
        }

        private static float Bend(float travel, float bend)
        {
            travel = Mathf.Clamp(travel, -1f, 1f);
            return travel * (1f - bend + bend * travel * travel);
        }
    }
}

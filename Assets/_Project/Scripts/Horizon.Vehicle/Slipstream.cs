using UnityEngine;

namespace Horizon.Vehicle
{
    /// <summary>
    /// The hole in the air behind a car. Asked by whoever knows the other cars, and written to
    /// <see cref="VehicleController.Slipstream"/>.
    /// </summary>
    public static class Slipstream
    {
        private const float Reach = 32f;
        private const float SideReach = 2.2f;
        private const float SpeedFrom = 18f;
        private const float SpeedFull = 38f;

        /// <summary>0 to 1: how much of it is had at <paramref name="me"/> from a car at <paramref name="other"/>.</summary>
        /// <param name="lengths">Half of each car's length, added up.</param>
        public static float Behind(
            Vector3 me, Vector3 forward, float speed, Vector3 other, Vector3 otherForward, float lengths)
        {
            if (speed < SpeedFrom || Vector3.Dot(forward, otherForward) < 0.8f)
            {
                return 0f;
            }

            Vector3 offset = other - me;
            float along = Vector3.Dot(offset, forward) - lengths;
            if (along < 0f || along > Reach)
            {
                return 0f;
            }

            float side = Mathf.Abs(offset.x * forward.z - offset.z * forward.x);
            return (1f - Mathf.InverseLerp(8f, Reach, along))
                   * (1f - Mathf.InverseLerp(SideReach * 0.5f, SideReach, side))
                   * Mathf.InverseLerp(SpeedFrom, SpeedFull, speed);
        }
    }
}

using System;
using UnityEngine;

namespace Horizon.World
{
    /// <summary>
    /// The line a drift is judged along on a paved yard: a long swing, two hairpins and a run out. It is no road
    /// and paves nothing. The same shape stands in the freight yard and, a fifth larger, on the airfield's apron.
    /// </summary>
    public static class DriftCourse
    {
        public const string YardPath = "FreightYardLine";

        public const string ApronPath = "ApronLine";

        /// <summary>Half the width that counts, metres.</summary>
        public const float HalfWidth = 9f;

        /// <summary>
        /// Laid about the middle of a yard. The long side runs along the heading, and the course needs
        /// 370 m by 140 at a size of one.
        /// </summary>
        public static Vector3[] Build(Vector3 middle, float heading, float size, Func<Vector3, float> height)
        {
            Quaternion turn = Quaternion.Euler(0f, heading, 0f);
            var builder = new RoadCourseBuilder(middle + turn * new Vector3(-36f, 0f, -168f) * size, heading);

            builder.Leg(140f * size, 45f * size, -14f, 0f);
            builder.Leg(140f * size, 45f * size, 14f, 0f);
            builder.Turn(27f * size, 180f, 0f);
            builder.Leg(75f * size, 40f * size, -12f, 0f);
            builder.Leg(75f * size, 40f * size, 12f, 0f);
            builder.Turn(24f * size, -180f, 0f);
            builder.Leg(85f * size, 45f * size, 10f, 0f);
            builder.Leg(85f * size, 45f * size, -10f, 0f);

            RoadCourse course = builder.Build();
            var points = new Vector3[course.ControlPoints.Count];
            for (int i = 0; i < points.Length; i++)
            {
                points[i] = course.ControlPoints[i];
                points[i].y = height(points[i]);
            }

            return points;
        }
    }
}

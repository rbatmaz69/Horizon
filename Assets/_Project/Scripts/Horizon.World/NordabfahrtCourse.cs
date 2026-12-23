using UnityEngine;

namespace Horizon.World
{
    /// <summary>
    /// The long way down from the Weissjochring to the Ebental: ten kilometres and eight hundred and thirty
    /// metres of height, and the road that makes a ring of the whole western half.
    ///
    /// <para><b>It is a stack turned on its side.</b> The Weissjoch climbs in hairpins of thirty metres with
    /// legs of three hundred, which is a road for one car at a time. Here the legs are over a kilometre, stand
    /// two hundred and thirty metres apart and meet in turns of sixty-five to ninety-five metres, so they can
    /// be raced. There is a bend in the middle of every leg because a straight that long at nine per cent is
    /// only a speed.</para>
    ///
    /// <para>The table was drawn against every other road in the world before it was written here. Neighbouring
    /// legs differ by up to a hundred and seventeen metres in height, and the slope between them is that over
    /// their distance: bring two legs nearer and it is a cliff.</para>
    /// </summary>
    public static class NordabfahrtCourse
    {
        public const string RoadName = "Nordabfahrt";

        /// <summary>What both ends are called on the two roads they leave.</summary>
        public const string TopName = "Abzweig Nordabfahrt";

        public const string BottomName = "Ebental, Nordabfahrt";

        /// <summary>
        /// The angle both ends leave at. At the bottom it is counted to the left of the Ebental road, so that
        /// somebody coming up from the pass turns off and does not turn round.
        /// </summary>
        public const float ForkDeflection = 32f;

        private const float Fall = -9f;

        private const float TurnFall = -6.4f;

        private const float ConnectLimit = 1000f;

        public static RoadCourse Build()
        {
            var builder = new RoadCourseBuilder(
                WeissjochringCourse.NorthForkPoint, WeissjochringCourse.NorthForkHeading + ForkDeflection);

            builder.AddJunction(TopName);

            // Out over the shoulder, and round to face down the mountain.
            builder.Straight(110f, -6.75f);
            builder.Turn(150f, 58f, -7f);
            builder.Straight(120f, -8f);
            builder.AddViewpoint("Nordblick");
            builder.Turn(95f, 90f, -6f);

            Bend(builder, 760f, 170f, -30f, 60f, 0.5f);
            builder.Turn(75f, -180f, TurnFall);

            Bend(builder, 1080f, 130f, 34f, 40f, 0.35f);
            builder.Turn(80f, 180f, TurnFall);

            Bend(builder, 1080f, 220f, -26f, 80f, 0.6f);
            builder.Turn(65f, -180f, TurnFall);

            Bend(builder, 1060f, 150f, 32f, 50f, 0.62f);
            builder.Turn(85f, 180f, TurnFall);

            Bend(builder, 1080f, 110f, -38f, 40f, 0.4f);
            builder.Turn(75f, -180f, TurnFall);

            // The last leg is the longest, and runs out of the trees into the top of the valley.
            Bend(builder, 1460f, 240f, 24f, 90f, 0.5f);
            builder.Turn(110f, 138f, TurnFall);
            builder.Straight(160f, Fall);
            builder.Turn(170f, -62f, -8f);
            builder.Straight(180f, Fall);
            builder.Turn(200f, 50f, -8f);

            float before = builder.Distance;
            float arrival = EbentalCourse.NorthForkHeading + 180f - ForkDeflection;

            // The last stretch lies in the Ebental's own plane. Two roads forty metres apart share one shelf, and
            // one that came down on it at seven per cent stood on a plinth.
            float level = -EbentalCourse.NorthForkGrade * Mathf.Cos(ForkDeflection * Mathf.Deg2Rad);
            Vector3 way = Quaternion.Euler(0f, arrival, 0f) * Vector3.forward;
            builder.ConnectTo(EbentalCourse.NorthForkPoint - (way + Vector3.up * (level * 0.01f)) * RunIn, arrival, 200f);
            builder.Straight(RunIn, level);

            if (builder.Distance - before > ConnectLimit)
            {
                Debug.LogError($"[Horizon] The Nordabfahrt's last solve came out {builder.Distance - before:0} m "
                               + $"long against a {ConnectLimit:0} m limit, so there is a circle in it.");
            }

            builder.AddJunction(BottomName);
            return builder.Build();
        }

        private const float RunIn = 95f;

        /// <summary>One leg with a bend in it that ends up facing the way it began.</summary>
        private static void Bend(RoadCourseBuilder builder, float length, float radius, float angle, float between,
            float share)
        {
            float free = length - 2f * radius * Mathf.Abs(angle) * Mathf.Deg2Rad - between;
            builder.Straight(free * share, Fall);
            builder.Turn(radius, angle, Fall);
            builder.Straight(between, Fall);
            builder.Turn(radius, -angle, Fall);
            builder.Straight(free * (1f - share), Fall);
        }
    }
}

using UnityEngine;

namespace Horizon.World
{
    /// <summary>
    /// The Ostschnellstraße: seven and a half kilometres of four lanes from Hochstadt's south-east gate to the
    /// road above the Bahçe Ring, and what makes a ring of the eastern half.
    ///
    /// <para><b>One carriageway for both ways, and that is what tells it from the motorway.</b> The motorway is
    /// two roads with a rail between them that never meet; here the traffic coming the other way is a painted
    /// line away. Nothing on it is tighter than three hundred and eighty metres.</para>
    ///
    /// <para>Two kilometres of it are dead level. The airfield is beside those, and a runway has to be laid at
    /// one height.</para>
    /// </summary>
    public static class ExpressCourse
    {
        public const string RoadName = "Ostschnellstraße";

        public const string BridgeName = "Grundbachbrücke";

        public const string TunnelName = "Osttunnel";

        public const string FuelName = "Flugplatz Tankstelle";

        public const string AirfieldName = "Flugfeld Ost";

        public const string EndName = "Bahçe Ayrımı";

        /// <summary>To the west of the road it meets, so that it opens for somebody coming from Yalıköy.</summary>
        public const float ForkDeflection = 32f;

        private const float ConnectLimit = 1700f;

        static ExpressCourse()
        {
            Append(new RoadCourseBuilder(HochstadtCourse.SouthEastGatePoint, HochstadtCourse.EastGateHeading));
        }

        /// <summary>Where the airfield's road leaves, on the level.</summary>
        public static Vector3 AirfieldForkPoint { get; private set; }

        public static float AirfieldForkHeading { get; private set; }

        public static RoadCourse Build()
        {
            var builder = new RoadCourseBuilder(HochstadtCourse.SouthEastGatePoint, HochstadtCourse.EastGateHeading);
            Append(builder);
            return builder.Build();
        }

        private static void Append(RoadCourseBuilder builder)
        {
            builder.Straight(260f, HochstadtCourse.Grade);
            builder.Turn(420f, 38f, 0f);
            builder.Straight(240f, 2.5f);

            float bridge = builder.Distance;
            builder.Straight(320f, 1.2f);
            builder.AddFeature(RoadFeatureKind.Bridge, bridge + 30f, builder.Distance - 30f, BridgeName);

            builder.Turn(520f, -52f, 2.2f);
            builder.Straight(180f, 3f);
            builder.Turn(600f, 33f, 3.5f);
            builder.Straight(150f, 2f);

            builder.Straight(320f, 0f);
            AirfieldForkPoint = builder.Position;
            AirfieldForkHeading = builder.HeadingDegrees;
            builder.AddJunction(AirfieldName);

            builder.Straight(700f, 0f);
            builder.AddFuelStation(FuelName, -1f);
            builder.Straight(880f, 0f);

            builder.Turn(450f, -64f, 3f);
            builder.Straight(140f, 3.5f);

            float tunnel = builder.Distance;
            builder.Straight(360f, 2.5f);
            builder.AddFeature(RoadFeatureKind.Tunnel, tunnel + 40f, builder.Distance - 40f, TunnelName);

            builder.Turn(380f, 72f, 2f);
            builder.Straight(200f, 1f);
            builder.AddViewpoint("Doğu Manzarası");
            builder.Turn(480f, -40f, -1f);

            float before = builder.Distance;
            builder.ConnectTo(BahceRingCourse.ExpressForkPoint,
                BahceRingCourse.ExpressForkHeading + ForkDeflection + 180f, 420f);

            if (builder.Distance - before > ConnectLimit)
            {
                Debug.LogError($"[Horizon] The Ostschnellstraße's last solve came out {builder.Distance - before:0} m "
                               + $"long against a {ConnectLimit:0} m limit, so there is a circle in it.");
            }

            builder.AddJunction(EndName);
        }
    }

    /// <summary>
    /// The airfield beside the Ostschnellstraße: two kilometres of runway, a short road to it and an apron.
    ///
    /// <para>Everything here is at one height, which is the height of the level stretch of the road it leaves.
    /// The apron is laid flush against the runway, so a car can go from one to the other anywhere.</para>
    /// </summary>
    public static class AirfieldCourse
    {
        public const string RunwayName = "Startbahn 09";

        public const string RoadName = "Flugplatzstraße";

        public const float RunwayLength = 2000f;

        /// <summary>How far the runway stands from the road it is reached from, metres.</summary>
        private const float Aside = 320f;

        private const float ForkDeflection = 32f;

        /// <summary>Along the runway to the place its road comes in at.</summary>
        private const float RoadComesInAt = 90f;

        /// <summary>The apron, measured along the runway and away from its edge on the far side of the road.</summary>
        public const float ApronFrom = 620f;

        public const float ApronTo = 1080f;

        public const float ApronDepth = 180f;

        public static float Heading => ExpressCourse.AirfieldForkHeading;

        public static Vector3 Forward => Quaternion.Euler(0f, Heading, 0f) * Vector3.forward;

        public static Vector3 Right => Quaternion.Euler(0f, Heading, 0f) * Vector3.right;

        /// <summary>Where the runway begins. The road there leaves at the fork's angle and is a straight line.</summary>
        public static Vector3 RunwayStart
        {
            get
            {
                float along = Aside / Mathf.Tan(ForkDeflection * Mathf.Deg2Rad);
                return ExpressCourse.AirfieldForkPoint + Right * Aside + Forward * (along - RoadComesInAt);
            }
        }

        public static RoadCourse BuildRunway()
        {
            var builder = new RoadCourseBuilder(RunwayStart, Heading);
            builder.Straight(RoadComesInAt, 0f);
            builder.AddJunction(RoadName);
            builder.Straight(RunwayLength - RoadComesInAt, 0f);
            return builder.Build();
        }

        public static RoadCourse BuildRoad()
        {
            var builder = new RoadCourseBuilder(ExpressCourse.AirfieldForkPoint, Heading + ForkDeflection);
            builder.AddJunction(ExpressCourse.AirfieldName);
            builder.Straight(Aside / Mathf.Sin(ForkDeflection * Mathf.Deg2Rad), 0f);
            builder.AddJunction(RunwayName);
            return builder.Build();
        }

        /// <summary>A place on the field: along the runway and to the right of its middle.</summary>
        public static Vector3 At(float along, float across) => RunwayStart + Forward * along + Right * across;
    }
}

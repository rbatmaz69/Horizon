using Horizon.Input;
using Horizon.Vehicle;
using UnityEngine;

namespace Horizon.Racing
{
    /// <summary>What sort of driver somebody is. One is nobody in particular.</summary>
    [System.Serializable]
    public struct RivalStyle
    {
        /// <summary>Share of the car's own best that is driven, about 0.8 to 1.</summary>
        public float Pace;

        /// <summary>0 waits for room, 1 makes it.</summary>
        public float Nerve;

        /// <summary>Mistakes per minute, roughly.</summary>
        public float Slips;

        /// <summary>Seconds between the green light and the throttle.</summary>
        public float Reaction;

        /// <summary>How readily the bottle is opened.</summary>
        public float Bottle;
    }

    /// <summary>
    /// Drives one rival's car through the same pedals the player has. It aims at a point on the racing line,
    /// keeps to the speed the car can hold there, and moves over for whatever is in the way.
    /// </summary>
    public sealed class RivalDriver : IDriveInput
    {
        public float Steer { get; private set; }
        public float Throttle { get; private set; }
        public float Brake { get; private set; }
        public bool Handbrake => false;

        /// <summary>Off the racing line by choice, metres.</summary>
        public float Aside { get; private set; }

        /// <summary>For the start of a drag race: stay in this lane and forget the line. NaN for none.</summary>
        public float Lane { get; set; } = float.NaN;

        /// <summary>A little faster or slower than its own pace, for as long as the race wants it.</summary>
        public float Push { get; set; } = 1f;

        /// <summary>Never faster than this just now, m/s. How a car is brought to rest once it is home.</summary>
        public float Ceiling { get; set; } = float.MaxValue;

        private readonly RivalStyle style;
        private readonly int racer;
        private uint dice;
        private float slip;
        private float slipLeft;
        private float wide;

        /// <summary>The rate it is trying to turn at, radians a second.</summary>
        public float Turning { get; private set; }

        public RivalDriver(RivalStyle style, int racer)
        {
            this.style = style;
            this.racer = racer;
            dice = (uint)(racer * 7919 + 104729);
        }

        private float Roll()
        {
            dice ^= dice << 13;
            dice ^= dice >> 17;
            dice ^= dice << 5;
            return dice / (float)uint.MaxValue;
        }

        public void Rest(bool rev)
        {
            Steer = 0f;
            Throttle = rev ? 0.55f + 0.45f * Mathf.Sin(Time.time * (3f + racer)) : 0f;
            Brake = 0f;
        }

        public void Think(
            float dt, RaceRoute route, SpeedProfile profile, VehicleController car, Rigidbody body, NitroSystem nitro,
            float at, float across, RoadPicture road)
        {
            float speed = Mathf.Max(0f, car.ForwardSpeed);
            Mistake(dt);
            GiveWay(dt, route, car, at, across, speed, road, out float mostSpeed);

            float ahead = Mathf.Clamp(5.5f + 0.38f * speed, 7f, 34f);
            Vector3 position = car.transform.position;
            Vector3 aim = Target(route, at + ahead, ahead);
            Vector3 forward = car.transform.forward;
            Vector3 to = aim - position;
            to.y = 0f;
            forward.y = 0f;
            forward.Normalize();
            float reach = Mathf.Max(3f, to.magnitude);
            float side = (forward.z * to.x - forward.x * to.z) / reach;
            float bend = 2f * side / reach;

            // The bend asked for as a wheel angle, and then what the car is short of turning as it should.
            float angle = Mathf.Atan(bend * car.Config.Wheelbase) * Mathf.Rad2Deg;
            float missing = speed * bend - Vector3.Dot(body.angularVelocity, Vector3.up);
            angle += missing * Mathf.Rad2Deg * Mathf.Clamp(car.Config.Wheelbase / Mathf.Max(6f, speed), 0.04f, 0.4f) * 0.9f;

            // A tail that has stepped out is met before anything else.
            float slide = car.SlipAngle;
            if (speed > 8f && Mathf.Abs(slide) > 5f)
            {
                angle += Mathf.Clamp(slide, -35f, 35f) * 0.55f;
            }

            Steer = Mathf.Clamp(angle / Mathf.Max(1f, car.SteerLimitDegrees), -1f, 1f);
            Turning = speed * bend;
            float yaw = Vector3.Dot(body.angularVelocity, Vector3.up);

            // Full lock and still running wide: the front has let go, and only going slower brings it back.
            float lacking = speed > 14f && Mathf.Abs(slide) < 7f && Mathf.Abs(Steer) > 0.96f
                ? Mathf.Abs(Turning) - Mathf.Max(0f, yaw * Mathf.Sign(Turning)) * 1.08f : 0f;
            wide = Mathf.MoveTowards(wide, lacking > 0.02f ? 1f : 0f, dt * (lacking > 0.02f ? 5f : 3f));

            float pace = style.Pace * Push * (1f - slip * 0.10f);
            float limit = Mathf.Min(
                profile.LimitAt(at + 2f + speed * 0.12f), profile.LimitAt(at + speed * 0.30f)) * pace;
            limit *= 1f - 0.05f * Mathf.InverseLerp(0.7f, 1.2f, Mathf.Abs(across) / Mathf.Max(3f, route.HalfAt(at)));

            // On the grass nothing is won by holding on. Slow down and come back in.
            limit *= 1f - 0.45f * Mathf.InverseLerp(0.5f, 6f, Mathf.Abs(across) - route.HalfAt(at));
            limit = Mathf.Min(limit, Mathf.Min(mostSpeed, Ceiling));

            float over = speed - limit;
            Brake = over > 0.8f ? Mathf.Clamp01(0.25f + over * 0.22f) : 0f;
            Throttle = over < -0.6f ? 1f : over < 0.3f ? 0.45f : 0f;
            if (wide > 0.3f)
            {
                Throttle = Mathf.Min(Throttle, 0.25f);
                Brake = Mathf.Max(Brake, 0.4f * Mathf.InverseLerp(0.6f, 1f, wide));
            }

            if (Mathf.Abs(slide) > 7f)
            {
                Throttle *= speed > 22f ? 0.1f : 0.45f;
                Brake *= speed > 22f ? 0.4f : 1f;
            }

            bool straight = Mathf.Abs(route.BendAt(at + speed * 0.6f)) < 0.004f
                            && Mathf.Abs(route.BendAt(at + speed * 1.4f)) < 0.006f;
            nitro.Wanted = straight && Throttle > 0.9f && over < -4f && speed > 14f
                           && nitro.Charge > (nitro.Active ? 0f : 1f - 0.65f * style.Bottle);
        }

        /// <summary>The point to drive at. On a tight bend it is nearer than on a straight, by the bend itself.</summary>
        private Vector3 Target(RaceRoute route, float at, float ahead)
        {
            float offset = float.IsNaN(Lane) ? route.LineAt(at) + Aside : Lane;
            float room = Mathf.Max(0f, route.HalfAt(at) - 1.3f);
            return route.PointAt(at, Mathf.Clamp(offset, -room, room));
        }

        /// <summary>Nobody drives every corner alike. Now and then one is taken too gently and a little wide.</summary>
        private void Mistake(float dt)
        {
            if (slipLeft > 0f)
            {
                slipLeft -= dt;
                if (slipLeft <= 0f)
                {
                    slip = 0f;
                }
            }
            else if (Roll() < style.Slips * dt / 60f)
            {
                slip = 0.5f + Roll();
                slipLeft = 1.2f + 1.5f * Roll();
            }
        }

        private void GiveWay(
            float dt, RaceRoute route, VehicleController car, float at, float across, float speed, RoadPicture road,
            out float mostSpeed)
        {
            mostSpeed = float.MaxValue;
            float wanted = 0f;
            float line = route.LineAt(at + 10f);
            Vector3 forward = route.ForwardAt(at);
            Vector3 right = RaceRoute.RightOf(forward);
            Vector3 me = car.transform.position;
            float room = Mathf.Max(0f, route.HalfAt(at + 12f) - 1.4f);
            float soonest = float.MaxValue;

            for (int i = 0; road != null && i < road.Count; i++)
            {
                ref RoadObstacle other = ref road.Items[i];
                if (other.Racer == racer)
                {
                    continue;
                }

                Vector3 offset = other.Position - me;
                float gap = offset.x * forward.x + offset.z * forward.z;
                if (gap < -4.5f || gap > 90f || Mathf.Abs(offset.y) > 5f)
                {
                    continue;
                }

                float theirs = Vector3.Dot(other.Velocity, forward);
                float closing = speed - theirs;
                float clear = gap - other.HalfLength - 2.4f;
                float reach = Mathf.Max(6f, closing * 2.2f);
                if (clear > reach)
                {
                    continue;
                }

                // Where it stands across the road, measured where it is: the road may have turned by then.
                float otherAcross = gap < 14f
                    ? across + offset.x * right.x + offset.z * right.z
                    : AcrossAt(route, at + gap, other.Position);
                float need = other.HalfWidth + 1.25f + 0.35f;
                if (gap < 1f && Mathf.Abs(otherAcross - across) > need)
                {
                    // Beside us: only keep the door between.
                    float push = need + 0.3f - Mathf.Abs(otherAcross - across);
                    if (push > 0f)
                    {
                        wanted += Mathf.Sign(across - otherAcross) * push;
                    }

                    continue;
                }

                if (Mathf.Abs(otherAcross - (line + Aside)) > need && Mathf.Abs(otherAcross - across) > need)
                {
                    continue;
                }

                if (clear > soonest)
                {
                    continue;
                }

                soonest = clear;
                float leftRoom = otherAcross - need + room;
                float rightRoom = room - (otherAcross + need);
                bool left = leftRoom > 0f && (rightRoom <= 0f
                    || Mathf.Abs(otherAcross - need - across) < Mathf.Abs(otherAcross + need - across));
                bool possible = leftRoom > 0f || rightRoom > 0f;
                float spot = left ? otherAcross - need : otherAcross + need;
                wanted = possible ? spot - line : wanted;

                bool alreadyClear = Mathf.Abs(otherAcross - across) > need - 0.25f;
                if (gap > 0f && !alreadyClear && clear < Mathf.Max(3f, closing * (1.25f - 0.55f * style.Nerve)))
                {
                    // Not past it yet and running out of road: match its speed rather than its boot lid.
                    // Nose against its tail is worse than slow: a car that is being pushed cannot steer.
                    float gapSpeed = theirs + (clear > 1.2f ? (clear - 1.2f) * 1.3f : speed > 25f ? (clear - 1.2f) * 2f : 0f);
                    mostSpeed = Mathf.Min(mostSpeed, Mathf.Max(theirs > 0f ? theirs * 0.88f : 0f, gapSpeed));

                    // Two that have stopped against one another would wait for each other for ever.
                    mostSpeed = Mathf.Max(mostSpeed, 3.5f);
                }
            }

            float rate = Mathf.Abs(wanted) > Mathf.Abs(Aside) ? 7f : 2.2f;
            Aside = Mathf.MoveTowards(Aside, Mathf.Clamp(wanted, -2f * room, 2f * room), rate * dt);
        }

        private static float AcrossAt(RaceRoute route, float at, Vector3 point)
        {
            Vector3 centre = route.CentreAt(at);
            Vector3 right = RaceRoute.RightOf(route.ForwardAt(at));
            return (point.x - centre.x) * right.x + (point.z - centre.z) * right.z;
        }
    }
}

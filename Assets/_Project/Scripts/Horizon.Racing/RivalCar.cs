using Horizon.Vehicle;
using UnityEngine;

namespace Horizon.Racing
{
    /// <summary>
    /// A rival's car. Near the player it is a car like the player's own, on the same tyres and springs; far
    /// away, where there may be no road loaded under it, it runs along the racing line on rails at the pace it
    /// was driving. Nobody can see the difference from a hundred and fifty metres.
    /// </summary>
    public sealed class RivalCar : MonoBehaviour
    {
        [SerializeField] private VehicleController vehicle;
        [SerializeField] private VehicleBodySet bodies;
        [SerializeField] private NitroSystem nitro;
        [SerializeField] private Rigidbody body;
        [SerializeField] private BoxCollider hull;

        /// <summary>For the bench, which keeps the whole world under its cars: nobody goes on rails.</summary>
        public static bool NeverOnRails { get; set; }

        /// <summary>Beyond this it goes on rails, and nearer than the second it comes off them.</summary>
        private const float RailsBeyond = 170f;
        private const float WheelsWithin = 140f;

        /// <summary>A car on rails does not brake late. This is what it is slower by, from the bench.</summary>
        private const float RailShare = 0.965f;

        private RaceRoute route;
        private SpeedProfile profile;
        private RivalDriver driver;
        private RivalStyle style;
        private float waited;
        private float rideHeight;
        private float stuck;
        private float railSpeed;
        private float railSide;

        public VehicleController Vehicle => vehicle;
        public VehicleBodySet Bodies => bodies;
        public NitroSystem Nitro => nitro;
        public RivalDriver Driver => driver;
        public bool OnRails { get; private set; }

        /// <summary>Metres along the course, and to the right of its centre.</summary>
        public float At { get; private set; }
        public float Across { get; private set; }

        public float Speed => OnRails ? railSpeed : vehicle.ForwardSpeed;

        /// <summary>How often it had to be put back on the road since the start.</summary>
        public int Rescues { get; private set; }

        /// <summary>Where and why the last time was. For the bench.</summary>
        public string LastRescue { get; private set; }

        /// <summary>How often it left the tarmac by more than a car's width.</summary>
        public int Excursions { get; private set; }

        private bool outside;

        /// <summary>Everybody on the road, each at the place it keeps.</summary>
        private static readonly RivalCar[] Field = new RivalCar[16];

        private readonly float[] leaning = new float[16];
        private readonly bool[] through = new bool[16];
        private int place = -1;

        private void OnEnable()
        {
            for (int i = 0; i < Field.Length && place < 0; i++)
            {
                if (Field[i] == null)
                {
                    Field[i] = this;
                    place = i;
                }
            }
        }

        private void OnDisable()
        {
            if (place >= 0)
            {
                ForgetPairs();
                Field[place] = null;
                place = -1;
            }
        }

        private void ForgetPairs()
        {
            for (int i = 0; i < Field.Length; i++)
            {
                leaning[i] = 0f;
                if (through[i] && Field[i] != null)
                {
                    Physics.IgnoreCollision(hull, Field[i].hull, false);
                }

                through[i] = false;
                if (Field[i] != null && place >= 0)
                {
                    Field[i].leaning[place] = 0f;
                    Field[i].through[place] = false;
                }
            }
        }

        /// <summary>
        /// Two rivals that hang on one another for longer than a knock takes are let through each other until they
        /// are apart. One with its nose at the other's tail takes its steering away, and both leave the road. The
        /// player's car is never let through anything.
        /// </summary>
        private void Untangle(float dt)
        {
            for (int i = 0; i < place; i++)
            {
                RivalCar other = Field[i];
                if (other == null)
                {
                    continue;
                }

                Vector3 to = transform.InverseTransformPoint(other.transform.position);
                float wide = (hull.size.x + other.hull.size.x) * 0.5f;
                float deep = (hull.size.z + other.hull.size.z) * 0.5f;
                bool near = Mathf.Abs(to.x) < wide + 0.25f && Mathf.Abs(to.z) < deep + 0.25f && Mathf.Abs(to.y) < 2f;
                leaning[i] = near ? Mathf.Min(0.6f, leaning[i] + dt) : Mathf.Max(0f, leaning[i] - dt);
                bool let = through[i] ? leaning[i] > 0.2f : leaning[i] > 0.45f;
                if (let != through[i] && hull.enabled && other.hull.enabled)
                {
                    through[i] = let;
                    Physics.IgnoreCollision(hull, other.hull, let);
                }
            }
        }

        public void SetParts(
            VehicleController newVehicle, VehicleBodySet newBodies, NitroSystem newNitro, Rigidbody newBody,
            BoxCollider newHull)
        {
            vehicle = newVehicle;
            bodies = newBodies;
            nitro = newNitro;
            body = newBody;
            hull = newHull;
        }

        /// <summary>Brings the car to its place on the grid. <paramref name="config"/> is the car as it races.</summary>
        public void Enter(
            RaceRoute newRoute, int bodyIndex, int paint, int rim, VehicleConfig config, RivalStyle newStyle, int racer,
            float at, float across, float wetGrip, CarLook look = null)
        {
            gameObject.SetActive(true);
            Parked = false;
            Cruise = float.MaxValue;
            route = newRoute;
            style = newStyle;
            waited = 0f;
            driver = new RivalDriver(style, racer);
            vehicle.IsRival = true;
            bodies.Dresser?.Take(look);
            bodies.Select(bodyIndex, paint);
            bodies.SetRim(rim);
            VehicleConfig used = config != null ? config : bodies.ConfigOf(bodyIndex);
            vehicle.SetConfig(used);
            vehicle.SetInput(driver);
            vehicle.WeatherGrip = wetGrip;
            // Left over when a race is given up under the lights.
            vehicle.HeldOnLine = false;
            vehicle.Slipstream = 0f;
            vehicle.DriftHelp = 0.7f;
            profile = new SpeedProfile(route, used, 0.915f, wetGrip);
            rideHeight = VehicleController.RideHeightOf(used);
            Rescues = Excursions = 0;
            LastRescue = null;
            stuck = 0f;
            outside = false;
            SetRails(false);
            Place(at, across, 0f);
            nitro.Restart(1f);
        }

        /// <summary>Stands it somewhere to be looked at: solid, and nobody in it.</summary>
        public void Park(
            Vector3 ground, Vector3 facing, int bodyIndex, int paint, int rim, CarLook look)
        {
            gameObject.SetActive(true);
            vehicle.IsRival = true;
            bodies.Dresser?.Take(look);
            bodies.Select(bodyIndex, paint);
            bodies.SetRim(rim);
            VehicleConfig used = bodies.ConfigOf(bodyIndex);
            vehicle.SetConfig(used);
            rideHeight = VehicleController.RideHeightOf(used);
            Vector3 spot = ground + Vector3.up * rideHeight;
            vehicle.PlaceRolling(spot, Quaternion.LookRotation(facing, Vector3.up), 0f);
            vehicle.PoseWheels();
            SetRails(true);
            hull.enabled = true;
            Parked = true;
        }

        public bool Parked { get; private set; }

        /// <summary>Never faster than this for now, m/s: somebody out for a drive and not in a race.</summary>
        public float Cruise { get; set; } = float.MaxValue;

        public void Leave()
        {
            Parked = false;
            Cruise = float.MaxValue;
            vehicle.SetInput(null);
            gameObject.SetActive(false);
        }

        public void Place(float at, float across, float speed)
        {
            At = route.Wrap(at);
            Across = across;
            Vector3 forward = route.ForwardAt(At);
            Vector3 spot = route.PointAt(At, across) + Vector3.up * (rideHeight + 0.12f);
            var facing = Quaternion.LookRotation(forward, Vector3.up);
            if (OnRails)
            {
                transform.SetPositionAndRotation(spot, facing);
                body.position = spot;
                body.rotation = facing;
                railSpeed = speed;
                railSide = across;
            }
            else
            {
                vehicle.PlaceRolling(spot, facing, speed);
            }
        }

        private void SetRails(bool on)
        {
            OnRails = on;
            ForgetPairs();
            hull.enabled = !on;
            if (on)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }

            body.isKinematic = on;
            vehicle.enabled = !on;
        }

        /// <summary>One physics step. <paramref name="eye"/> is where the player is.</summary>
        public void Drive(float dt, Vector3 eye, RoadPicture road, bool racing, bool finished)
        {
            Vector3 offset = transform.position - eye;
            float far = offset.sqrMagnitude;
            if (!OnRails && !NeverOnRails && far > RailsBeyond * RailsBeyond && racing)
            {
                float speed = Mathf.Max(0f, vehicle.ForwardSpeed);
                float side = Across;
                SetRails(true);
                Place(At, side, speed);
            }
            else if (OnRails && far < WheelsWithin * WheelsWithin && HasRoad())
            {
                float speed = railSpeed;
                float side = railSide;
                SetRails(false);
                Place(At, side, speed);
            }

            if (!racing)
            {
                driver.Rest(true);
                return;
            }

            if (OnRails)
            {
                Ride(dt, finished);
                return;
            }

            if (waited < style.Reaction)
            {
                waited += dt;
                driver.Rest(true);
                return;
            }

            At = route.Project(transform.position, At, 45f, out float across);
            Across = across;
            bool nowOutside = Mathf.Abs(across) > route.HalfAt(At) + 1.5f;
            if (nowOutside && !outside)
            {
                Excursions++;
            }

            outside = nowOutside;
            driver.Push = Push;
            driver.Ceiling = finished ? RollOut() : Cruise;
            driver.Think(dt, route, profile, vehicle, body, nitro, At, across, road);
            Steady();
            Untangle(dt);

            bool lost = Mathf.Abs(across) > route.HalfAt(At) + 14f
                        || Vector3.Dot(transform.up, Vector3.up) < 0.35f
                        || transform.position.y < route.CentreAt(At).y - 9f;
            if (finished)
            {
                // Home. Wherever it comes to rest is where it stands.
                stuck = 0f;
                return;
            }

            stuck = Mathf.Abs(vehicle.ForwardSpeed) < 1.6f || lost ? stuck + dt : Mathf.Max(0f, stuck - 2f * dt);
            if (stuck > (lost ? 1.2f : 3f))
            {
                stuck = 0f;
                Rescues++;
                LastRescue = $"{Touching()} {(lost ? "lost" : "stuck")} at {At:0} m, {across:0.0} across, {transform.position}, "
                             + $"up {Vector3.Dot(transform.up, Vector3.up):0.00}";
                Place(At + 6f, Mathf.Clamp(route.LineAt(At + 6f), -4f, 4f), 9f);
            }
        }

        /// <summary>
        /// A tail that is coming round is held back by a hand the player does not have. A person feels a slide in
        /// the seat before it can be seen; this driver only has numbers, and at two hundred they come too late.
        /// </summary>
        private void Steady()
        {
            float slide = Mathf.Abs(vehicle.SlipAngle);
            if (slide < 3f || vehicle.ForwardSpeed < 12f || vehicle.GroundedWheelCount < 2)
            {
                return;
            }

            float over = driver.Turning - Vector3.Dot(body.angularVelocity, transform.up);
            float hand = Mathf.InverseLerp(3f, 12f, slide);
            body.AddTorque(transform.up * (Mathf.Clamp(over * 5f, -4f, 4f) * hand), ForceMode.Acceleration);
        }

        /// <summary>The race's own hand on the pace: a little more behind the player, a little less in front.</summary>
        public float Push { get; set; } = 1f;

        /// <summary>What it may still do after the flag: enough to roll out, and nothing at the end of the course.</summary>
        private float RollOut() =>
            route.Loop ? 22f : Mathf.Sqrt(Mathf.Max(0f, 2f * 9f * (route.Length - 6f - At)));

        private void Ride(float dt, bool finished)
        {
            float want = profile.PaceAt(At) * style.Pace * Push * RailShare;
            want = Mathf.Min(want, finished ? RollOut() : Cruise);
            railSpeed = Mathf.MoveTowards(railSpeed, want, dt * (want > railSpeed ? 6f : 14f));
            At = route.Wrap(At + railSpeed * dt);
            railSide = Mathf.MoveTowards(railSide, route.LineAt(At), 2.5f * dt);
            Across = railSide;
            Vector3 spot = route.PointAt(At, railSide) + Vector3.up * rideHeight;
            Quaternion facing = Quaternion.LookRotation(route.ForwardAt(At), Vector3.up);
            body.MovePosition(spot);
            body.MoveRotation(facing);
        }

        private string Touching()
        {
            string names = string.Empty;
            foreach (Collider other in Physics.OverlapBox(
                         transform.TransformPoint(hull.center), hull.size * 0.5f + Vector3.one * 0.15f, transform.rotation))
            {
                if (other != hull)
                {
                    names += other.name + " of " + (other.transform.parent != null ? other.transform.parent.name : "-") + ", ";
                }
            }

            return names;
        }

        private bool HasRoad() =>
            Physics.Raycast(transform.position + Vector3.up * 2f, Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore);
    }
}

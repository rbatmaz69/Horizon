using System;
using Horizon.Career;
using Horizon.Racing;
using Horizon.Vehicle;
using UnityEngine;

namespace Horizon.Game
{
    /// <summary>
    /// Watches the cameras, drift zones, timed stretches and ramps of the open world while nobody is racing.
    /// Nothing has to be accepted: driving through is taking part.
    /// </summary>
    public sealed class SpotDirector : MonoBehaviour
    {
        private const float FlightStartsWithin = 14f;

        public static SpotDirector Current { get; private set; }

        /// <summary>The one being driven just now, or null.</summary>
        public SpotSpec Running { get; private set; }

        /// <summary>Seconds, points or metres so far.</summary>
        public float Value { get; private set; }

        /// <summary>The last one finished, for as long as it is shown.</summary>
        public SpotSpec Done { get; private set; }
        public float DoneValue { get; private set; }
        public int DoneStars { get; private set; }
        public bool DoneBest { get; private set; }
        public PayLine DonePay { get; private set; }
        public float DoneAt { get; private set; } = -100f;

        /// <summary>What is asked for next at the one running or done: bronze, silver, then gold.</summary>
        public float Goal { get; private set; }

        public event Action<SpotSpec, int> Finished;

        private readonly DriftScore drift = new DriftScore();
        private OpenWorld world;
        private VehicleController vehicle;
        private SpotSpec[] specs = new SpotSpec[0];
        private int scan;
        private int near = -1;
        private float at;
        private int way;
        private bool flying;
        private Vector3 lip;
        private Vector3 lastPosition;

        private void Awake() => Current = this;

        private void OnDestroy()
        {
            if (vehicle != null)
            {
                vehicle.Impacted -= OnImpact;
            }

            Current = Current == this ? null : Current;
        }

        private bool Find()
        {
            if (vehicle == null)
            {
                vehicle = PlayerVehicle.Current;
                if (vehicle != null)
                {
                    vehicle.Impacted += OnImpact;
                }
            }

            if (world == null)
            {
                world = FindFirstObjectByType<OpenWorld>();
                if (world == null)
                {
                    return false;
                }

                specs = new SpotSpec[world.SpotCount];
                for (int i = 0; i < specs.Length; i++)
                {
                    specs[i] = SpotCatalog.Find(world.Spot(i).Id);
                }
            }

            return vehicle != null && specs.Length > 0;
        }

        private void OnImpact(float severity, Vector3 where)
        {
            if (severity > 1.6f)
            {
                drift.Knock();
            }
        }

        private void FixedUpdate()
        {
            if (RaceDirector.IsRacing || !CareerBook.State.Begun || !Find())
            {
                Drop();
                near = -1;
                return;
            }

            Vector3 here = vehicle.transform.position;
            if ((here - lastPosition).sqrMagnitude > 400f)
            {
                // Put somewhere, not driven there.
                Drop();
                near = -1;
            }

            lastPosition = here;
            if (Running == null)
            {
                Scan(here);
            }

            if (near < 0)
            {
                return;
            }

            if (specs[near].Kind == SpotKind.Jump)
            {
                Fly(here);
            }
            else
            {
                Follow(here);
            }
        }

        private void Scan(Vector3 here)
        {
            for (int k = 0; k < 2; k++)
            {
                scan = (scan + 1) % specs.Length;
                ref WorldSpot spot = ref world.Spot(scan);
                if (specs[scan] == null || (spot.Middle - here).sqrMagnitude > (spot.Reach + 40f) * (spot.Reach + 40f))
                {
                    if (near == scan)
                    {
                        near = -1;
                    }

                    continue;
                }

                if (near == scan)
                {
                    continue;
                }

                if (specs[scan].Kind == SpotKind.Jump)
                {
                    near = scan;
                    continue;
                }

                float along = spot.Way.ProjectAnywhere(here, out float across);
                Vector3 centre = spot.Way.CentreAt(along);
                if (Mathf.Abs(across) < spot.Way.HalfAt(along) + 8f && Mathf.Abs(centre.y - here.y) < 6f
                    && (centre - here).sqrMagnitude < 900f)
                {
                    near = scan;
                    at = along;
                }
            }
        }

        private void Follow(Vector3 here)
        {
            RaceRoute route = world.Spot(near).Way;
            SpotSpec spec = specs[near];
            float before = at;
            at = route.Project(here, at, 25f, out float across);
            Vector3 centre = route.CentreAt(at);
            bool on = Mathf.Abs(across) < route.HalfAt(at) + 7f && Mathf.Abs(centre.y - here.y) < 7f
                      && (centre - here).sqrMagnitude < 700f;
            if (!on)
            {
                Drop();
                return;
            }

            if (spec.Kind == SpotKind.Speed)
            {
                float gate = (route.StartAt + route.FinishAt) * 0.5f;
                if ((before < gate) != (at < gate) && Mathf.Abs(vehicle.ForwardSpeed) > 8f)
                {
                    Finish(spec, vehicle.SpeedKmh);
                }

                return;
            }

            if (Running == null)
            {
                bool forward = before < route.StartAt && at >= route.StartAt;
                bool back = before > route.FinishAt && at <= route.FinishAt;
                if ((forward || back) && vehicle.ForwardSpeed > 5f)
                {
                    Running = spec;
                    way = forward ? 1 : -1;
                    Value = 0f;
                    drift.Restart();
                    Goal = NextGoal(near, spec);
                }

                return;
            }

            float dt = Time.fixedDeltaTime;
            if (spec.Kind == SpotKind.Section)
            {
                Value += dt;
            }
            else
            {
                drift.Step(dt, vehicle.SlipAngle, vehicle.ForwardSpeed, vehicle.GroundedWheelCount,
                    Mathf.Abs(across) < route.HalfAt(at) + 2.5f);
                Value = drift.Total;
            }

            bool home = way > 0 ? at >= route.FinishAt : at <= route.StartAt;
            bool turned = way > 0 ? at < route.StartAt - 6f : at > route.FinishAt + 6f;
            if (home)
            {
                Finish(spec, spec.Kind == SpotKind.Section ? Value : drift.Total);
            }
            else if (turned || Value > 240f && spec.Kind == SpotKind.Section)
            {
                Drop();
            }
        }

        private void Fly(Vector3 here)
        {
            ref WorldSpot spot = ref world.Spot(near);
            Vector3 off = here - spot.Middle;
            if (!flying)
            {
                float along = Vector3.Dot(off, spot.Forward);
                float across = Vector3.Dot(off, RaceRoute.RightOf(spot.Forward));
                if (vehicle.GroundedWheelCount == 0 && along > -2f && along < FlightStartsWithin
                    && Mathf.Abs(across) < 4.5f && Vector3.Dot(vehicle.transform.forward, spot.Forward) > 0.6f)
                {
                    flying = true;
                    lip = spot.Middle;
                    Running = specs[near];
                    Goal = NextGoal(near, Running);
                }

                return;
            }

            Vector3 flown = here - lip;
            flown.y = 0f;
            Value = flown.magnitude;
            if (vehicle.GroundedWheelCount >= 2)
            {
                SpotSpec spec = Running;
                if (Vector3.Dot(vehicle.transform.up, Vector3.up) > 0.5f && Value > 4f)
                {
                    Finish(spec, Value);
                }
                else
                {
                    Drop();
                }
            }
        }

        private float NextGoal(int index, SpotSpec spec)
        {
            ref WorldSpot spot = ref world.Spot(index);
            int has = CareerBook.State.Stars.TryGetValue(spec.Id, out int bits) ? bits : 0;
            return (has & 1) == 0 ? spot.Bronze : (has & 2) == 0 ? spot.Silver : spot.Gold;
        }

        private void Drop()
        {
            Running = null;
            flying = false;
            Value = 0f;
        }

        private void Finish(SpotSpec spec, float value)
        {
            ref WorldSpot spot = ref world.Spot(near);
            Goal = NextGoal(near, spec);
            Drop();
            int stars = SpotCatalog.StarsFor(spec.Kind, value, spot.Bronze, spot.Silver, spot.Gold);
            CareerState career = CareerBook.State;
            DoneBest = CareerRules.BookSpot(career, spec, value, stars, out PayLine pay);
            Done = spec;
            DoneValue = value;
            DonePay = pay;
            DoneStars = career.Stars.TryGetValue(spec.Id, out int bits) ? bits : 0;
            DoneAt = Time.time;
            if (DoneBest || pay.Reputation > 0)
            {
                CareerBook.Commit();
            }

            Finished?.Invoke(spec, stars);
        }

        /// <summary>How a value of this kind is written.</summary>
        public static string Words(SpotKind kind, float value)
        {
            switch (kind)
            {
                case SpotKind.Speed: return Mathf.RoundToInt(value) + " km/h";
                case SpotKind.Drift: return CareerBook.Money(Mathf.RoundToInt(value / 10f) * 10);
                case SpotKind.Jump: return value.ToString("0.0") + " m";
                default: return LapTimer.Format(value);
            }
        }
    }
}

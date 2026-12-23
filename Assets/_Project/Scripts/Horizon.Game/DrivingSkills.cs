using System;
using Horizon.Input;
using Horizon.Vehicle;
using UnityEngine;

namespace Horizon.Game
{
    /// <summary>
    /// Between the player's thumb and what racing adds to the car: it opens the bottle, changes the gear, and
    /// tells the car what the others on the road are doing for it. A close pass and a tow fill the bottle.
    /// </summary>
    public sealed class DrivingSkills : MonoBehaviour
    {
        private const float NearMissFill = 0.07f;
        private const float OncomingFill = 0.12f;
        private const float SearchInterval = 0.5f;

        private VehicleController vehicle;
        private NitroSystem nitro;
        private TrafficDirector traffic;
        private float nextSearch;

        /// <summary>A pass within a hand's width: how close (0 to 1), and whether it came towards the player.</summary>
        public event Action<float, bool> NearMissed;

        /// <summary>A gear by hand, and how it was timed.</summary>
        public event Action<ShiftTiming> Shifted;

        /// <summary>What the rivals' cars add to the tow. The race writes it every step.</summary>
        public float RivalTow { get; set; }

        /// <summary>The race decides who changes gear, for as long as it runs. Null leaves it to the setting.</summary>
        public bool? ManualForNow { get; set; }

        /// <summary>In a race the way back is the race's to choose.</summary>
        public bool RaceOwnsReset { get; set; }

        private PauseMenu menu;

        public NitroSystem Nitro => nitro;

        private void Update()
        {
            if (vehicle == null || traffic == null)
            {
                Find();
                if (vehicle == null)
                {
                    return;
                }
            }

            bool running = Time.timeScale > 0f;
            vehicle.ManualGears = ManualForNow ?? PlayerChoices.ManualGears;
            nitro.Wanted = running && RaceKeys.NitroHeld;

            if (running && RaceKeys.ResetPressed && !RaceOwnsReset)
            {
                if (menu == null)
                {
                    menu = FindFirstObjectByType<PauseMenu>();
                }

                menu?.Respawn();
            }

            if (running && RaceKeys.ShiftUpPressed)
            {
                vehicle.Shift(1);
            }
            else if (running && RaceKeys.ShiftDownPressed)
            {
                vehicle.Shift(-1);
            }

            float tow = Mathf.Max(RivalTow, traffic != null ? traffic.TowBehind() : 0f);
            vehicle.Slipstream = Mathf.MoveTowards(vehicle.Slipstream, tow, Time.deltaTime * 2.5f);
        }

        private void Find()
        {
            if (Time.unscaledTime < nextSearch)
            {
                return;
            }

            nextSearch = Time.unscaledTime + SearchInterval;
            if (vehicle == null)
            {
                vehicle = PlayerVehicle.Current;
                if (vehicle != null)
                {
                    nitro = vehicle.GetComponent<NitroSystem>();
                    vehicle.ShiftedByHand += OnShifted;
                    if (nitro == null)
                    {
                        nitro = vehicle.gameObject.AddComponent<NitroSystem>();
                    }
                }
            }

            if (traffic == null)
            {
                traffic = FindFirstObjectByType<TrafficDirector>();
                if (traffic != null)
                {
                    traffic.NearMissed += OnNearMiss;
                }
            }
        }

        private void OnDestroy()
        {
            if (traffic != null)
            {
                traffic.NearMissed -= OnNearMiss;
            }

            if (vehicle != null)
            {
                vehicle.ShiftedByHand -= OnShifted;
            }
        }

        private void OnShifted(int gear, ShiftTiming timing) => Shifted?.Invoke(timing);

        private void OnNearMiss(float closeness, bool oncoming)
        {
            nitro.Give((oncoming ? OncomingFill : NearMissFill) * Mathf.Lerp(0.6f, 1f, closeness));
            NearMissed?.Invoke(closeness, oncoming);
        }
    }
}

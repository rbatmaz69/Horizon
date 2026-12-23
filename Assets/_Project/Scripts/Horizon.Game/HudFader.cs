using Horizon.Input;
using Horizon.Vehicle;
using UnityEngine;

namespace Horizon.Game
{
    /// <summary>
    /// Lets the controls and dials nobody needs just now step back.
    ///
    /// <para>They step back and never disappear: a pedal has to be findable by a thumb, and a gauge that is not
    /// there reads as a gauge that is broken. The rev counter and the map stay as they are, because those
    /// two are what a driver looks up for.</para>
    /// </summary>
    public sealed class HudFader : MonoBehaviour
    {
        [SerializeField] private CanvasGroup[] steering = new CanvasGroup[0];
        [SerializeField] private CanvasGroup[] pedals = new CanvasGroup[0];
        [SerializeField] private CanvasGroup buttons;
        [SerializeField] private CanvasGroup fuel;
        [SerializeField] private CanvasGroup boost;

        private const float RestAfter = 4f;
        private const float RestingControls = 0.42f;
        private const float RestingDial = 0.30f;
        private const float PlentyOfFuel = 0.35f;

        private VehicleController vehicle;
        private FuelTank tank;
        private EngineAudio engine;
        private float steerIdle;
        private float pedalIdle;
        private float buttonIdle;
        private float boostIdle;
        private float fuelIdle;
        private float lastFuel;

        private void OnEnable()
        {
            steerIdle = pedalIdle = buttonIdle = boostIdle = fuelIdle = 0f;
        }

        private void Update()
        {
            if (vehicle == null)
            {
                vehicle = PlayerVehicle.Current;
                if (vehicle == null)
                {
                    return;
                }

                tank = vehicle.GetComponent<FuelTank>();
                engine = vehicle.GetComponent<EngineAudio>();
            }

            float step = Time.unscaledDeltaTime;
            bool quiet = PlayerChoices.QuietHud && Time.timeScale > 0f && vehicle.SpeedKmh > 8f;

            bool steers = TouchControlState.SteerLeftHeld || TouchControlState.SteerRightHeld
                          || Mathf.Abs(TouchControlState.Steer) > 0.02f;
            bool pushes = TouchControlState.Throttle > 0f || TouchControlState.Brake > 0f
                          || TouchControlState.Handbrake;
            float level = tank != null ? tank.Fraction01 : 1f;
            bool drinks = level > lastFuel + 0.0001f;
            lastFuel = level;

            steerIdle = steers ? 0f : steerIdle + step;
            pedalIdle = pushes ? 0f : pedalIdle + step;
            buttonIdle = TouchControlState.LookBack || TouchControlState.Horn || TouchControlState.Nitro ? 0f : buttonIdle + step;
            boostIdle = engine != null && engine.Boost01 > 0.08f ? 0f : boostIdle + step;
            fuelIdle = drinks || level < PlentyOfFuel ? 0f : fuelIdle + step;

            Fade(steering, quiet && steerIdle > RestAfter ? RestingControls : 1f, step);
            Fade(pedals, quiet && pedalIdle > RestAfter ? RestingControls : 1f, step);
            Fade(buttons, quiet && buttonIdle > RestAfter ? RestingControls : 1f, step);
            Fade(boost, quiet && boostIdle > RestAfter ? RestingDial : 1f, step);
            Fade(fuel, quiet && fuelIdle > RestAfter * 2f ? RestingDial : 1f, step);
        }

        private static void Fade(CanvasGroup[] groups, float to, float step)
        {
            for (int i = 0; i < groups.Length; i++)
            {
                Fade(groups[i], to, step);
            }
        }

        private static void Fade(CanvasGroup group, float to, float step)
        {
            if (group != null && !Mathf.Approximately(group.alpha, to))
            {
                // Back at once, away slowly: the thumb is already there when it is wanted.
                group.alpha = Mathf.MoveTowards(group.alpha, to, step * (to > group.alpha ? 6f : 0.7f));
            }
        }

        public void SetParts(
            CanvasGroup[] steeringGroups, CanvasGroup[] pedalGroups, CanvasGroup viewButtons,
            CanvasGroup fuelDial, CanvasGroup boostDial)
        {
            steering = steeringGroups;
            pedals = pedalGroups;
            buttons = viewButtons;
            fuel = fuelDial;
            boost = boostDial;
        }
    }
}

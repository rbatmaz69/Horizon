using Horizon.Input;
using Horizon.Vehicle;
using UnityEngine;
using UnityEngine.UI;

namespace Horizon.Game
{
    /// <summary>
    /// Eight lines over the first drive, one at a time, each gone as soon as the player has done what it says.
    ///
    /// <para>It never stops the car and never waits: every line also leaves on its own. A line about something
    /// the player already did is not shown at all.</para>
    /// </summary>
    public sealed class DriveHints : MonoBehaviour
    {
        [SerializeField] private DriveInputRouter router;
        [SerializeField] private StartScreen start;
        [SerializeField] private GameObject panel;
        [SerializeField] private Text label;
        [SerializeField] private Image progress;

        private enum Step { Throttle, Steer, Brake, Handbrake, Nitro, Camera, Map, Farewell, Done }

        public const float OnItsOwn = -166f;
        private const float UnderTheRace = -286f;

        private const float Shortest = 2.5f;
        private const float Longest = 14f;
        private const float DoneSeconds = 0.6f;

        private VehicleController vehicle;
        private Step step;
        private float shownFor;
        private float doneFor;
        private int viewAtStart;
        private bool acted;
        private bool visible;

        private void OnEnable()
        {
            Show(false);
        }

        private void Update()
        {
            if (PlayerChoices.TutorialDone || start == null || !start.Finished || router == null)
            {
                Show(false);
                return;
            }

            if (Time.timeScale <= 0f)
            {
                // Hidden and not finished. Opening the map is the thing one of these asks for.
                if (step == Step.Map && visible)
                {
                    acted = true;
                }

                Show(false);
                return;
            }

            if (step >= Step.Map && RaceDirector.IsRacing)
            {
                // The map is for afterwards.
                Show(false);
                return;
            }

            if (vehicle == null)
            {
                vehicle = PlayerVehicle.Current;
                if (vehicle == null)
                {
                    return;
                }
            }

            if (!visible)
            {
                Show(true);
                Write();
            }

            Settle();

            float delta = Time.unscaledDeltaTime;
            shownFor += delta;
            acted |= Acted();
            doneFor = acted && shownFor > Shortest ? doneFor + delta : 0f;

            if (progress != null)
            {
                progress.fillAmount = ((int)step + Mathf.Clamp01(shownFor / Longest)) / (int)Step.Done;
            }

            if (doneFor > DoneSeconds || shownFor > (step == Step.Farewell ? 5f : Longest))
            {
                Next();
            }
        }

        /// <summary>Under the race's own board while there is one. The first drive of all is a race.</summary>
        private void Settle()
        {
            var rect = (RectTransform)panel.transform;
            float y = RaceDirector.IsRacing ? UnderTheRace : OnItsOwn;
            if (!Mathf.Approximately(rect.anchoredPosition.y, y))
            {
                rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y);
            }
        }

        public void Skip()
        {
            Finish();
        }

        /// <summary>From the settings: the whole set again, on the next metre driven.</summary>
        public void Again()
        {
            PlayerChoices.TutorialDone = false;
            PlayerChoices.Save();
            step = Step.Throttle;
            Begin();
        }

        private void Next()
        {
            step++;
            if (step == Step.Done)
            {
                Finish();
                return;
            }

            Begin();
            Write();
        }

        private void Begin()
        {
            shownFor = 0f;
            doneFor = 0f;
            acted = false;
            viewAtStart = (int)PlayerChoices.View;
        }

        private void Finish()
        {
            PlayerChoices.TutorialDone = true;
            PlayerChoices.Save();
            step = Step.Throttle;
            Begin();
            Show(false);
        }

        private bool Acted()
        {
            switch (step)
            {
                case Step.Throttle:
                    return vehicle.SpeedKmh > 20f;
                case Step.Steer:
                    return Mathf.Abs(router.Steer) > 0.25f;
                case Step.Brake:
                    return router.Brake > 0.4f;
                case Step.Handbrake:
                    return router.Handbrake;
                case Step.Nitro:
                    return vehicle.TryGetComponent(out NitroSystem nitro) && nitro.Active;
                case Step.Camera:
                    return (int)PlayerChoices.View != viewAtStart;
                default:
                    return false;
            }
        }

        private void Write()
        {
            if (label != null)
            {
                label.text = UiText.Of(TextFor(step, router.Steering, router.Pedals));
            }
        }

        private static string TextFor(Step step, SteeringMethod steering, PedalMethod pedals)
        {
            switch (step)
            {
                case Step.Throttle:
                    return pedals == PedalMethod.Pedals ? "Hold the throttle and drive off."
                        : pedals == PedalMethod.Slider ? "Push the slider up to drive off."
                        : pedals == PedalMethod.Auto ? "The car drives off by itself. Just steer."
                        : "Hold W, or the right trigger, to drive off.";
                case Step.Steer:
                    return steering == SteeringMethod.Wheel ? "Turn the wheel with your thumb to steer."
                        : steering == SteeringMethod.Arrows ? "Hold an arrow to steer."
                        : steering == SteeringMethod.Tilt ? "Tilt the phone to steer."
                        : "Steer with A and D, or the left stick.";
                case Step.Brake:
                    return pedals == PedalMethod.Pedals ? "Brake with the pedal beside it. Standing still, it is reverse."
                        : pedals == PedalMethod.Slider ? "Pull the slider down to brake. Standing still, it is reverse."
                        : pedals == PedalMethod.Auto ? "Brake with the pedal. Standing still, it is reverse."
                        : "Brake with S, or the left trigger. Standing still, it is reverse.";
                case Step.Handbrake:
                    return pedals == PedalMethod.KeyboardGamepad
                        ? "Space is the handbrake. It lets the back slide round a bend."
                        : "The lever is the handbrake. It lets the back slide round a bend.";
                case Step.Nitro:
                    return pedals == PedalMethod.KeyboardGamepad
                        ? "Left Shift is nitro. Drifts and slipstream fill the bottle."
                        : "The blue button is nitro. Drifts and slipstream fill the bottle.";
                case Step.Camera:
                    return "The camera button changes the view.";
                case Step.Map:
                    return "Tap the small map, then a place, and it shows you the way.";
                default:
                    return "That is all of it. Race when you like, or just drive.";
            }
        }

        private void Show(bool value)
        {
            visible = value;
            if (panel != null && panel.activeSelf != value)
            {
                panel.SetActive(value);
            }
        }

        public void SetParts(DriveInputRouter input, StartScreen screen, GameObject card, Text text, Image bar)
        {
            router = input;
            start = screen;
            panel = card;
            label = text;
            progress = bar;
        }
    }
}

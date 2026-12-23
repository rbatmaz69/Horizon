using Horizon.Career;
using Horizon.Vehicle;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Horizon.Game
{
    /// <summary>
    /// The garage page: opens the room when the page is shown, and writes what the car can do beside it.
    ///
    /// <para>Every figure comes out of the car's own config, so a retuned car is described as it drives. The bars
    /// run from the weakest car in the garage to the strongest, because a bar that starts at nought shows
    /// ten cars nine tenths full.</para>
    /// </summary>
    public sealed class GarageScreen : MonoBehaviour, IDragHandler
    {
        [SerializeField] private GarageStage stage;
        [SerializeField] private StartScreen start;
        [SerializeField] private Text title;
        [SerializeField] private Text detail;
        [SerializeField] private Text[] values = new Text[0];
        [SerializeField] private RectTransform[] bars = new RectTransform[0];
        [SerializeField] private Image[] rimRows = new Image[0];
        [Tooltip("Which body each entry on the wheels page takes its wheel from, plus one. Nought is the car's own.")]
        [SerializeField] private int[] rimOf = new int[0];
        [SerializeField] private Color chosenTint = Color.white;
        [SerializeField] private Color otherTint = Color.white;

        [SerializeField] private Button buy;
        [SerializeField] private Text buyLabel;
        [SerializeField] private Button tune;
        [SerializeField] private Button looks;

        private CanvasScaler scaler;

        private void OnEnable()
        {
            start?.OpenGarage(stage);
        }

        private void OnDisable()
        {
            start?.CloseGarage(stage);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (scaler == null)
            {
                scaler = GetComponentInParent<CanvasScaler>();
            }

            float scale = scaler != null && Screen.height > 0
                ? scaler.referenceResolution.y / Screen.height
                : 1f;
            stage?.Drag(eventData.delta * scale);
        }

        public void Describe(VehicleBodySet set)
        {
            if (set == null || set.ActiveConfig == null)
            {
                return;
            }

            VehicleConfig config = set.ActiveConfig;
            int index = PerformanceIndex.Of(config).Value;
            title.text = UiText.Of(set.NameOf(set.ActiveBody)) + "   " + CarClasses.Of(index) + " " + index;

            string axle = config.DrivenAxle == DrivenAxle.All ? "All-wheel drive"
                : config.DrivenAxle == DrivenAxle.Rear ? "Rear-wheel drive" : "Front-wheel drive";
            string turbo = config.IsTurbocharged ? "  ·  " + UiText.Of("turbo") : string.Empty;
            detail.text = UiText.Of(axle) + "  ·  "
                          + string.Format(UiText.Of("{0} gears"), config.ForwardGearCount) + turbo;

            for (int figure = 0; figure < values.Length && figure < bars.Length; figure++)
            {
                float low = float.MaxValue;
                float high = float.MinValue;
                for (int i = 0; i < set.BodyCount; i++)
                {
                    float other = Figure(set.ConfigOf(i), figure);
                    low = Mathf.Min(low, other);
                    high = Mathf.Max(high, other);
                }

                float value = Figure(config, figure);
                values[figure].text = Written(value, figure);
                bars[figure].anchorMax = new Vector2(
                    Mathf.Lerp(0.12f, 1f, Mathf.InverseLerp(low, high, value)), 1f);
            }

            for (int i = 0; i < rimRows.Length; i++)
            {
                rimRows[i].color = rimOf[i] == set.ActiveRim ? chosenTint : otherTint;
                if (rimRows[i].TryGetComponent(out CanvasGroup group))
                {
                    group.alpha = !CareerBook.IsOpen(GiftKind.Rim, rimOf[i]) ? 0.4f : 1f;
                }
            }
        }

        /// <summary>What a thing that is only being tried on asks for, and the button that buys a car.</summary>
        public void ShowLock(Lock closed, bool aCar)
        {
            bool shut = !closed.Open;
            detail.color = shut ? Destination.Tint : new Color(1f, 1f, 1f, 0.66f);
            if (buy != null)
            {
                buy.gameObject.SetActive(aCar);
                tune.gameObject.SetActive(!aCar);
                looks.gameObject.SetActive(!aCar);
            }

            if (!shut)
            {
                return;
            }

            bool forSale = aCar && closed.Level == 0 && closed.Boss == 0 && closed.Finds == 0;
            bool gift = forSale && closed.Credits <= 1;
            int missing = closed.Credits - CareerBook.State.Credits;
            if (!forSale)
            {
                detail.text = UiText.Of("Locked") + "  ·  " + CareerBook.Words(closed);
            }

            if (!aCar || buy == null)
            {
                return;
            }

            bool affordable = forSale && (gift || missing <= 0);
            buy.interactable = affordable;
            buyLabel.text = gift ? UiText.Of("Take it: a gift from your journal")
                : !forSale ? UiText.Of("Not for sale yet")
                : affordable ? string.Format(UiText.Of("Buy for {0} credits"), CareerBook.Money(closed.Credits))
                : string.Format(UiText.Of("{0} credits  ·  {1} short"), CareerBook.Money(closed.Credits),
                    CareerBook.Money(missing));
        }

        private static float Figure(VehicleConfig config, int figure)
        {
            if (config == null)
            {
                return 0f;
            }

            switch (figure)
            {
                case 0:
                    return Horsepower(config);
                case 1:
                    return config.TopSpeed * 3.6f;
                case 2:
                    return Horsepower(config) / config.Mass * 1000f;
                default:
                    return config.Mass;
            }
        }

        private static string Written(float value, int figure)
        {
            switch (figure)
            {
                case 0:
                    return string.Format(UiText.Of("{0} hp"), Mathf.RoundToInt(value));
                case 1:
                    return Mathf.RoundToInt(value) + " km/h";
                case 2:
                    return string.Format(UiText.Of("{0} hp"), Mathf.RoundToInt(value)) + "/t";
                default:
                    return Mathf.RoundToInt(value) + " kg";
            }
        }

        private static float Horsepower(VehicleConfig config)
        {
            float best = 0f;
            for (int i = 0; i <= 24; i++)
            {
                float share = i / 24f;
                best = Mathf.Max(best, config.MaxTorqueNm * config.TorqueByRpm.Evaluate(share) * share * config.RedlineRpm);
            }

            return best * Mathf.PI / 30f / 735.5f;
        }
    }
}

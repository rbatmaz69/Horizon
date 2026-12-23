using Horizon.Career;
using Horizon.Vehicle;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Horizon.Game
{
    /// <summary>
    /// The workshop: nine parts in four stages, and six settings. What a part would do is shown on the bars before
    /// it is paid for, measured on the car it would make.
    /// </summary>
    public sealed class TuningScreen : MonoBehaviour, IDragHandler
    {
        public const int Figures = 5;

        [SerializeField] private GarageStage stage;
        [SerializeField] private StartScreen start;
        [SerializeField] private Text title;
        [SerializeField] private Image[] parts = new Image[0];
        [SerializeField] private Text[] partStages = new Text[0];
        [SerializeField] private Image[] stages = new Image[0];
        [SerializeField] private Text[] stagePrices = new Text[0];
        [SerializeField] private Text partName;
        [SerializeField] private Text partDetail;
        [SerializeField] private Text[] values = new Text[0];
        [SerializeField] private RectTransform[] bars = new RectTransform[0];
        [SerializeField] private RectTransform[] gains = new RectTransform[0];
        [SerializeField] private Button fit;
        [SerializeField] private Text fitLabel;
        [SerializeField] private Slider[] sliders = new Slider[0];
        [SerializeField] private Image[] setups = new Image[0];
        [SerializeField] private Color chosen = Color.white;
        [SerializeField] private Color other = Color.white;

        private static readonly string[] Does =
        {
            "More power everywhere.", "A shove once it is on song.", "A little power and higher revs.",
            "Shorter pauses between gears.", "Holds on for longer in every bend.", "Stops in less road.",
            "Less lean, quicker to turn.", "Less to push, stop and turn.", "A larger bottle that pushes harder.",
        };

        private int part;
        private int wanted;
        private CanvasScaler scaler;
        private bool writing;

        private OwnedCar Car => CareerBook.State.Current;

        private void OnEnable()
        {
            start?.OpenGarage(stage);
            wanted = NextStage();
            Refresh();
        }

        private void OnDisable()
        {
            CareerBook.Save();
            start?.CloseGarage(stage);
        }

        public void OnDrag(PointerEventData eventData)
        {
            scaler = scaler != null ? scaler : GetComponentInParent<CanvasScaler>();
            stage?.Drag(eventData.delta * (scaler != null && Screen.height > 0 ? scaler.referenceResolution.y / Screen.height : 1f));
        }

        private int NextStage() => Car == null ? 0 : Mathf.Min(PartCatalog.Stages, Car.Bought[part] + 1);

        public void PickPart(int index)
        {
            part = index;
            wanted = NextStage();
            Refresh();
        }

        public void PickStage(int index)
        {
            wanted = index;
            Refresh();
        }

        public void Fit()
        {
            if (Car == null || !CareerRules.FitPart(CareerBook.State, Car, (PartKind)part, wanted))
            {
                return;
            }

            CareerBook.Forget();
            CareerBook.Commit();
            start.Refit();
            Refresh();
        }

        public void PickSetup(int index)
        {
            Car.Setup = Mathf.Clamp(index, 0, OwnedCar.Setups - 1);
            Rebuild();
        }

        /// <summary>Every slider calls this. Which one moved does not matter.</summary>
        public void OnSlid(float _)
        {
            if (writing || Car == null)
            {
                return;
            }

            for (int i = 0; i < sliders.Length; i++)
            {
                Car.Tune[Car.Setup, i] = Mathf.Round(sliders[i].value * 10f) / 10f;
            }

            Rebuild();
        }

        private void Rebuild()
        {
            CareerBook.Forget();
            start.Refit();
            Refresh();
        }

        public void Refresh()
        {
            CareerState state = CareerBook.State;
            OwnedCar car = Car;
            VehicleController player = PlayerVehicle.Current;
            if (car == null || player == null || !player.TryGetComponent(out VehicleBodySet set))
            {
                return;
            }

            Show(state, car, set.ConfigOf(car.Body));
        }

        /// <summary>For the page and for its picture, which has no player's car to ask.</summary>
        public void Show(CareerState state, OwnedCar car, VehicleConfig stock)
        {
            CarClass works = CarCatalog.All[car.Body].Class;
            float[] settings = CareerBook.SettingsOf(car);
            VehicleConfig now = CarTuning.Build(stock, car.Fitted, settings);
            int was = car.Fitted[part];
            car.Fitted[part] = wanted;
            VehicleConfig then = CarTuning.Build(stock, car.Fitted, settings);
            car.Fitted[part] = was;
            PerformanceIndex before = PerformanceIndex.Of(now);
            PerformanceIndex after = PerformanceIndex.Of(then);
            title.text = UiText.Of(CarCatalog.All[car.Body].Name) + "   " + CarClasses.Of(before.Value) + " " + before.Value;

            for (int i = 0; i < parts.Length; i++)
            {
                parts[i].color = i == part ? chosen : other;
                partStages[i].text = UiText.Of(PartCatalog.StageNames[car.Fitted[i]]);
            }

            partName.text = UiText.Of(PartCatalog.Names[part]);
            partDetail.text = UiText.Of(Does[part]);
            for (int i = 0; i < stages.Length; i++)
            {
                Lock closed = CareerRules.LockOfPart(state, car, (PartKind)part, i);
                stages[i].color = i == wanted ? chosen : other;
                bool owned = i <= PartCatalog.Stages ? i <= car.Bought[part] : state.UniqueParts.Contains(part);
                bool never = i == PartCatalog.Unique && !owned && closed.Boss == 0;
                stagePrices[i].text = i == car.Fitted[part] ? UiText.Of("Fitted")
                    : owned ? UiText.Of("Yours")
                    : never ? "—"
                    : closed.Level > 0 || closed.Boss > 0 ? CareerBook.Words(new Lock { Level = closed.Level, Boss = closed.Boss })
                    : CareerBook.Money(PartCatalog.PriceOf((PartKind)part, i, works));
            }

            Figure(0, before.PowerPs, after.PowerPs, 60f, 700f, "0", " " + UiText.Of("hp"));
            Figure(1, before.TopKmh, after.TopKmh, 120f, 380f, "0", " km/h");
            Figure(2, -before.ToHundred, -after.ToHundred, -14f, -2f, "0.0", " s");
            Figure(3, before.Grip, after.Grip, 1.6f, 3.6f, "0.00", " g");
            Figure(4, before.Value, after.Value, 100f, 999f, "0", "  " + CarClasses.Of(after.Value));

            Lock shut = CareerRules.LockOfPart(state, car, (PartKind)part, wanted);
            bool same = wanted == car.Fitted[part];
            bool have = wanted <= PartCatalog.Stages ? wanted <= car.Bought[part] : state.UniqueParts.Contains(part);
            bool open = !same && (have || shut.Open && wanted != PartCatalog.Unique);
            fit.interactable = open;
            fitLabel.text = same ? UiText.Of("Fitted")
                : have ? UiText.Of("Fit it")
                : open ? string.Format(UiText.Of("Buy for {0} credits"),
                    CareerBook.Money(PartCatalog.PriceOf((PartKind)part, wanted, works)))
                : shut.Open ? UiText.Of("Not made for this") : CareerBook.Words(shut);

            writing = true;
            for (int i = 0; i < sliders.Length; i++)
            {
                sliders[i].SetValueWithoutNotify(car.Tune[car.Setup, i]);
            }

            for (int i = 0; i < setups.Length; i++)
            {
                setups[i].color = i == car.Setup ? chosen : other;
            }

            writing = false;
            Throw(now);
            Throw(then);
        }

        private static void Throw(Object config)
        {
            if (Application.isPlaying)
            {
                Destroy(config);
            }
            else
            {
                DestroyImmediate(config);
            }
        }

        private void Figure(int at, float before, float after, float low, float high, string shape, string unit)
        {
            float from = Mathf.Clamp(Mathf.InverseLerp(low, high, before), 0.02f, 1f);
            float to = Mathf.Clamp(Mathf.InverseLerp(low, high, after), 0.02f, 1f);
            bars[at].anchorMax = new Vector2(Mathf.Min(from, to), 1f);
            gains[at].anchorMin = new Vector2(Mathf.Min(from, to), 0f);
            gains[at].anchorMax = new Vector2(Mathf.Max(from, to), 1f);
            gains[at].GetComponent<Image>().color =
                to >= from ? new Color(0.45f, 0.80f, 0.50f, 0.95f) : new Color(0.80f, 0.30f, 0.30f, 0.95f);
            values[at].text = Mathf.Abs(after).ToString(shape) + unit;
        }
    }
}

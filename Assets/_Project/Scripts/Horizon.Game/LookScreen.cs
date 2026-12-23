using Horizon.Career;
using Horizon.Core;
using Horizon.Vehicle;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Horizon.Game
{
    /// <summary>
    /// The body shop. Whatever is picked is on the car at once, and paid for only when it is wanted. Colours are
    /// free: a vinyl is bought once and cut again as often as somebody likes.
    /// </summary>
    public sealed class LookScreen : MonoBehaviour, IDragHandler
    {
        /// <summary>How many of a kind are on the card at a time.</summary>
        public const int Shown = 5;

        [SerializeField] private GarageStage stage;
        [SerializeField] private StartScreen start;
        [SerializeField] private Text title;
        [SerializeField] private Image[] kinds = new Image[0];
        [SerializeField] private Text[] kindNow = new Text[0];
        [SerializeField] private Text kindName;
        [SerializeField] private Text style;
        [SerializeField] private Image[] choices = new Image[0];
        [SerializeField] private Text[] names = new Text[0];
        [SerializeField] private Text[] prices = new Text[0];
        [SerializeField] private Button earlier;
        [SerializeField] private Button later;
        [SerializeField] private Button fit;
        [SerializeField] private Text fitLabel;
        [SerializeField] private Image[] layers = new Image[0];
        [SerializeField] private Image[] swatches = new Image[0];
        [SerializeField] private Slider[] mix = new Slider[0];
        [SerializeField] private CanvasGroup mixing;
        [SerializeField] private Text mixLabel;
        [SerializeField] private InputField plate;
        [SerializeField] private Color chosen = Color.white;
        [SerializeField] private Color other = Color.white;

        private int kind;
        private int wanted;
        private int first;
        private int layer;
        private CanvasScaler scaler;

        private static OwnedCar Car => CareerBook.State.Current;

        private void OnEnable()
        {
            start?.OpenGarage(stage);
            if (Car == null)
            {
                return;
            }

            wanted = Car.Look[kind];
            Turn();
            plate.SetTextWithoutNotify(Car.Plate);
            Color.RGBToHSV(Car.Custom >= 0 ? CarLook.Unpack(Car.Custom) : new Color(0.15f, 0.40f, 0.75f), out float h, out float s, out float v);
            mix[0].SetValueWithoutNotify(h);
            mix[1].SetValueWithoutNotify(s);
            mix[2].SetValueWithoutNotify(v);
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

        public void PickKind(int index)
        {
            kind = index;
            wanted = Car.Look[kind];
            Turn();
            Try();
        }

        public void PickChoice(int slot)
        {
            wanted = first + slot;
            Try();
        }

        public void Earlier()
        {
            first = Mathf.Max(0, first - Shown);
            Refresh();
        }

        public void Later()
        {
            first += Shown;
            Refresh();
        }

        public void Fit()
        {
            if (Car == null || !CareerRules.FitLook(CareerBook.State, Car, (LookKind)kind, wanted))
            {
                return;
            }

            CareerBook.Commit();
            start.TryLook(null);
            start.Refit();
            Refresh();
        }

        public void PickLayer(int index)
        {
            layer = index;
            Refresh();
        }

        public void PickSwatch(int index)
        {
            Car.VinylColours[layer] = index;
            Try();
        }

        public void OnMix(float _)
        {
            if (CareerBook.State.Level < PaintTable.CustomLevel)
            {
                return;
            }

            Car.Custom = CarLook.Pack(Color.HSVToRGB(mix[0].value, mix[1].value, Mathf.Lerp(0.06f, 1f, mix[2].value)));
            Try();
        }

        public void ClearMix()
        {
            Car.Custom = -1;
            Try();
        }

        /// <summary>Capitals, figures and hyphens. Anything else could not be written on the car.</summary>
        public void OnPlate(string text)
        {
            var kept = new System.Text.StringBuilder(8);
            foreach (char letter in text.ToUpperInvariant())
            {
                if (StrokeFont.Knows(letter) && kept.Length < 8)
                {
                    kept.Append(letter);
                }
            }

            Car.Plate = kept.ToString().Trim();
            plate.SetTextWithoutNotify(Car.Plate);
            Try();
        }

        private void Turn() => first = wanted / Shown * Shown;

        private void Try()
        {
            CarLook look = CareerBook.LookOf(Car);
            look.Of[kind] = wanted;
            start.TryLook(look);
            Refresh();
        }

        public void Refresh()
        {
            if (Car != null)
            {
                Show(CareerBook.State, Car);
            }
        }

        /// <summary>For the preview, which has nobody to press a button.</summary>
        public void ShowKind(CareerState state, OwnedCar car, int index)
        {
            kind = index;
            wanted = car.Look[index];
            Turn();
            Show(state, car);
        }

        private void Show(CareerState state, OwnedCar car)
        {
            var of = (LookKind)kind;
            title.text = UiText.Of(CarCatalog.All[car.Body].Name) + "   " + string.Format(UiText.Of("Style {0}"), car.Style);
            for (int i = 0; i < kinds.Length; i++)
            {
                kinds[i].color = i == kind ? chosen : other;
                kindNow[i].text = UiText.Of(LookCatalog.NameOf((LookKind)i, car.Look[i]));
            }

            int was = car.Look[kind];
            int before = car.Style;
            car.Look[kind] = wanted;
            int gained = car.Style - before;
            car.Look[kind] = was;
            kindName.text = UiText.Of(LookCatalog.Names[kind]) + "   " + UiText.Of(LookCatalog.NameOf(of, wanted));
            style.text = gained == 0 ? UiText.Of("Style earns extra reputation.")
                : string.Format(UiText.Of("Style {0}"), (gained > 0 ? "+" : "−") + Mathf.Abs(gained));

            int count = LookCatalog.CountOf(of);
            earlier.interactable = first > 0;
            later.interactable = first + Shown < count;
            for (int i = 0; i < choices.Length; i++)
            {
                int index = first + i;
                bool there = index < count;
                choices[i].gameObject.SetActive(there);
                if (!there)
                {
                    continue;
                }

                Lock closed = CareerRules.LockOfLook(state, car, of, index);
                choices[i].color = index == wanted ? chosen : other;
                names[i].text = UiText.Of(LookCatalog.NameOf(of, index));
                prices[i].text = index == car.Look[kind] ? UiText.Of("Fitted")
                    : car.HasLook(of, index) ? UiText.Of("Yours")
                    : closed.Level > 0 ? CareerBook.Words(new Lock { Level = closed.Level })
                    : CareerBook.Money(LookCatalog.PriceOf(of, index));
            }

            Lock shut = CareerRules.LockOfLook(state, car, of, wanted);
            bool same = wanted == car.Look[kind];
            fit.interactable = !same && shut.Open;
            fitLabel.text = same ? UiText.Of("Fitted")
                : !shut.Open ? CareerBook.Words(shut)
                : car.HasLook(of, wanted) ? UiText.Of("Fit it")
                : string.Format(UiText.Of("Buy for {0} credits"), CareerBook.Money(LookCatalog.PriceOf(of, wanted)));

            for (int i = 0; i < layers.Length; i++)
            {
                layers[i].color = i == layer ? chosen : other;
            }

            for (int i = 0; i < swatches.Length; i++)
            {
                swatches[i].transform.GetChild(0).gameObject.SetActive(car.VinylColours[layer] == i);
            }

            bool may = state.Level >= PaintTable.CustomLevel;
            mixing.alpha = may ? 1f : 0.4f;
            mixing.interactable = may;
            mixLabel.text = may
                ? UiText.Of(car.Custom >= 0 ? "Your own colour" : "Move a slider to mix a colour of your own")
                : UiText.Of("Your own colour") + "  ·  " + CareerBook.Words(new Lock { Level = PaintTable.CustomLevel });
        }
    }
}

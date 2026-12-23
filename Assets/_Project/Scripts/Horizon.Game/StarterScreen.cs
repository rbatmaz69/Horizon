using Horizon.Career;
using Horizon.Vehicle;
using UnityEngine;
using UnityEngine.UI;

namespace Horizon.Game
{
    /// <summary>The first page of a career: three cars, and one of them is a gift.</summary>
    public sealed class StarterScreen : MonoBehaviour
    {
        [SerializeField] private GarageStage stage;
        [SerializeField] private StartScreen start;
        [SerializeField] private EventsScreen events;
        [SerializeField] private MenuPanels panels;
        [SerializeField] private Image[] rows = new Image[0];
        [SerializeField] private Text detail;
        [SerializeField] private Color chosen = Color.white;
        [SerializeField] private Color other = Color.white;

        private static readonly string[] Characters =
        {
            "Light on its feet and easy to place. Forgives nearly everything.",
            "Calm, straight and steady. The one for long roads.",
            "The quickest of the three, and the first to step sideways.",
        };

        private int picked = -1;
        private bool open;

        private void OnEnable()
        {
            picked = 0;
            open = false;
            Show();
        }

        private void OnDisable()
        {
            start?.CloseGarage(stage);
        }

        private void Update()
        {
            // The car arrives with the world, a moment after this page.
            if (!open && start != null && start.WorldReady)
            {
                open = true;
                start.OpenGarage(stage);
                start.LookAt(CarCatalog.Starters[picked]);
            }
        }

        public void Pick(int index)
        {
            picked = index;
            Show();
            if (open)
            {
                start.LookAt(CarCatalog.Starters[picked]);
            }
        }

        public void Show()
        {
            picked = Mathf.Max(0, picked);
            for (int i = 0; i < rows.Length; i++)
            {
                rows[i].color = i == picked ? chosen : other;
            }

            detail.text = UiText.Of(Characters[picked]);
        }

        public void Take()
        {
            if (!start.WorldReady || !CareerRules.Begin(CareerBook.State, CarCatalog.Starters[picked]))
            {
                return;
            }

            CareerBook.Commit();
            CareerBook.Drive(CarCatalog.Starters[picked]);
            panels.SetHome(MenuPage.Start);
            start.CloseGarage(stage);
            events.OpenNext();
        }
    }
}

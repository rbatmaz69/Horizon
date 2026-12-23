using Horizon.Vehicle;
using UnityEngine;
using UnityEngine.UI;

namespace Horizon.Game
{
    /// <summary>
    /// The pin on the minimap. Off the edge of the map it stays on the rim, in the direction to drive, with how
    /// far it still is under the dial.
    /// </summary>
    public sealed class DestinationGuide : MonoBehaviour
    {
        [SerializeField] private MapGraphic graphic;
        [SerializeField] private RectTransform pin;
        [SerializeField] private GameObject readout;
        [SerializeField] private Text distance;
        [SerializeField] private float rim = 112f;

        private VehicleController vehicle;
        private int shownStep = -1;
        private bool shown = true;

        private void LateUpdate()
        {
            if (vehicle == null)
            {
                vehicle = FindFirstObjectByType<VehicleController>();
            }

            bool wanted = Destination.Active && vehicle != null && graphic != null;
            if (wanted != shown)
            {
                shown = wanted;
                shownStep = -1;
                pin.gameObject.SetActive(wanted);
                readout.SetActive(wanted);
            }

            if (!wanted)
            {
                return;
            }

            Vector3 position = vehicle.transform.position;
            float metres = (Destination.At - new Vector2(position.x, position.z)).magnitude;
            if (metres < Destination.ArrivalMetres)
            {
                Destination.Reach();
                return;
            }

            pin.anchoredPosition = Vector2.ClampMagnitude(graphic.LocalPointOf(Destination.At), rim);

            // Ten-metre steps near it and hundreds away from it, so a string is made a few times a minute.
            int step = metres < 1000f ? Mathf.RoundToInt(metres / 10f) : 1000 + Mathf.RoundToInt(metres / 100f);
            if (step != shownStep)
            {
                shownStep = step;
                distance.text = Written(metres);
            }
        }

        public static string Written(float metres)
        {
            return metres < 1000f
                ? Mathf.RoundToInt(metres / 10f) * 10 + " m"
                : (Mathf.RoundToInt(metres / 100f) / 10f).ToString("0.0") + " km";
        }

        public void SetParts(MapGraphic map, RectTransform marker, GameObject panel, Text label)
        {
            graphic = map;
            pin = marker;
            readout = panel;
            distance = label;
        }
    }
}

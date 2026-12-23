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
        private TrafficDirector traffic;
        private Vector2 routedTo;
        private bool routed;
        private float nextSearch;

        private void LateUpdate()
        {
            if (vehicle == null)
            {
                vehicle = PlayerVehicle.Current;
            }

            Route();
            bool wanted = !RaceDirector.IsRacing && Destination.Active && vehicle != null && graphic != null;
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
            float driven = MapRoute.Points.Count > 1 ? Mathf.Max(metres, MapRoute.Metres) : metres;
            if (metres < Destination.ArrivalMetres)
            {
                Destination.Reach();
                return;
            }

            pin.anchoredPosition = Vector2.ClampMagnitude(graphic.LocalPointOf(Destination.At), rim);

            // Ten-metre steps near it and hundreds away from it, so a string is made a few times a minute.
            int step = driven < 1000f ? Mathf.RoundToInt(driven / 10f) : 1000 + Mathf.RoundToInt(driven / 100f);
            if (step != shownStep)
            {
                shownStep = step;
                distance.text = Written(driven);
            }
        }

        /// <summary>Keeps the line in step with the car and the pin. A race puts its own line there.</summary>
        private void Route()
        {
            if (RaceDirector.IsRacing)
            {
                routed = false;
                return;
            }

            if (!Destination.Active || vehicle == null)
            {
                if (MapRoute.Points.Count > 0)
                {
                    MapRoute.Clear();
                }

                routed = false;
                return;
            }

            Vector3 car = vehicle.transform.position;
            float away = routed ? MapRoute.Follow(new Vector2(car.x, car.z)) : 0f;
            bool another = !routed || routedTo != Destination.At;
            bool lost = away >= 60f || MapRoute.Points.Count < 2;
            if (!another && (!lost || Time.unscaledTime < nextSearch))
            {
                return;
            }

            Search(car);
        }

        private void Search(Vector3 car)
        {
            if (traffic == null)
            {
                traffic = FindFirstObjectByType<TrafficDirector>();
            }

            routed = true;
            routedTo = Destination.At;
            nextSearch = Time.unscaledTime + 3f;
            MapRoute.Find(traffic != null ? traffic.Network : null, car, vehicle.transform.forward, Destination.At);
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

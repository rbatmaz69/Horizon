using System.Collections.Generic;
using Horizon.Career;
using Horizon.Racing;
using Horizon.Vehicle;
using Horizon.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Horizon.Game
{
    /// <summary>
    /// The full-screen map: the whole world, north up, with the towns and the places named.
    ///
    /// <para><b>North-up here, and heading-up on the minimap, and the difference is the point.</b> The
    /// minimap answers "which way does the next corner go", which only heading-up answers. This one
    /// answers "where am I and what else is there", and a world that spins under the reader answers
    /// that badly. The car keeps an arrow of its own so its heading is still on the page.</para>
    ///
    /// <para><b>A menu page, so the world stops.</b> Everything else about it follows from that:
    /// <c>MenuPanels</c> makes it exclusive, <c>PauseMenu.SetPaused</c> has already frozen the car and
    /// cleared whatever a thumb was holding, and Back lands on the pause menu. A live map over a moving
    /// car would be a map read while rolling down a mountainside.</para>
    ///
    /// <para><b>Drag to pan, buttons to zoom.</b> Not pinch: a pinch means tracking a second pointer id
    /// through the drag stream for one gesture, and every other page in this menu is worked with one
    /// thumb.</para>
    /// </summary>
    public sealed class MapScreen : MonoBehaviour, IDragHandler, IPointerClickHandler
    {
        [SerializeField] private MapGraphic graphic;

        [Tooltip("Found at run time — the car arrives with the additive world load, so it cannot be "
               + "wired when the scene is built.")]
        [SerializeField] private VehicleController vehicle;

        [Tooltip("The arrow showing where the car is and which way it faces.")]
        [SerializeField] private RectTransform carMarker;

        [Tooltip("A fixed pool, filled from the top on every view change and hidden from wherever it "
               + "runs out. Text allocates when it is written, so these are written only when the view "
               + "actually moves — never per frame.")]
        [SerializeField] private Text[] labels = new Text[0];

        /// <summary>
        /// Past this many metres to the unit, only the towns and the start places keep their names.
        ///
        /// <para>Forty of the markers are tunnels, viewpoints and pumps. Named all at once on a view of
        /// the whole world they are not labels but a hedge.</para>
        /// </summary>
        [SerializeField] private float featureLabelLimit = 9f;

        /// <summary>Closest the map will zoom, metres to the unit. Below this a street is a corridor.</summary>
        [SerializeField] private float closestZoom = 1.2f;

        /// <summary>What one press of a zoom button does.</summary>
        [SerializeField] private float zoomStep = 1.45f;

        [SerializeField] private float labelOffset = 15f;

        [Tooltip("Names of whole regions, shown while the view is too far out for anything smaller.")]
        [SerializeField] private Text[] regionLabels = new Text[0];

        [Tooltip("Past this many metres to the unit the regions are named and the places are not.")]
        [SerializeField] private float regionZoom = 8f;

        [SerializeField] private RectTransform destinationPin;
        [SerializeField] private Text footer;
        [SerializeField] private GameObject clearButton;

        [Header("Races")]
        [SerializeField] private Image[] badges = new Image[0];
        [SerializeField] private Text[] badgeLetters = new Text[0];
        [SerializeField] private EventsScreen events;
        [SerializeField] private Text filterLabel;

        private static readonly string[] Filters = { "Races: open", "Races: all", "Challenges", "Races: none" };

        /// <summary>One start line, and the event that is offered there.</summary>
        private struct Gate
        {
            public Vector2 At;
            public EventSpec Event;
            public SpotSpec Spot;
            public string Meeting;
            public bool Open;
            public int Count;
        }

        private readonly List<Gate> gates = new List<Gate>();
        private int filter;

        private const float TapReach = 46f;
        private const float LetterWidth = 11.5f;
        private const float KeyWidth = 460f;
        private const float ButtonWidth = 220f;

        private float scaleFactor = 1f;

        private void OnEnable()
        {
            Open();
        }

        /// <summary>
        /// Everything showing this page has to do: find the canvas, find the car, aim the view.
        ///
        /// <para>Split out of <see cref="OnEnable"/> so a tool can put the page in front of a camera.
        /// <c>OnEnable</c> does not run in the editor for a plain <c>MonoBehaviour</c>, so a preview that
        /// merely switched the panel on would photograph a map aimed at the world origin with no labels —
        /// a picture of nothing that looks like a picture of a fault.</para>
        /// </summary>
        public void Open()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            scaleFactor = canvas != null ? Mathf.Max(0.01f, canvas.scaleFactor) : 1f;

            if (vehicle == null)
            {
                vehicle = PlayerVehicle.Current;
            }

            // Opened on the car rather than on the whole world. Somebody who taps a minimap is asking
            // about where they are; the Fit button is one press away for the other question.
            FindGates();
            CentreOnCar();
        }

        public void CycleFilter()
        {
            filter = (filter + 1) % Filters.Length;
            FindGates();
            Refresh();
        }

        /// <summary>One badge to a start line. The first race there that is still to be won is the one it stands for.</summary>
        private void FindGates()
        {
            gates.Clear();
            if (filterLabel != null)
            {
                filterLabel.text = UiText.Of(Filters[filter]);
            }

            var world = FindFirstObjectByType<RaceWorld>(FindObjectsInactive.Include);
            if (world == null || filter == Filters.Length - 1)
            {
                return;
            }

            CareerState state = CareerBook.State;
            FindSpots(state);
            if (filter == 2)
            {
                return;
            }

            foreach (EventSpec spec in EventCatalog.All)
            {
                RaceRoute route = world.Routes.Find(spec.Route);
                bool open = CareerRules.LockOf(state, spec).Open;
                if (route == null || (filter == 0 && !open))
                {
                    continue;
                }

                Vector3 line = route.CentreAt(route.StartAt);
                var at = new Vector2(line.x, line.z);
                bool fresh = !state.Beaten(spec.Id);
                int same = gates.FindIndex(g => g.Event != null && (g.At - at).sqrMagnitude < 90f * 90f);
                if (same < 0)
                {
                    gates.Add(new Gate { At = at, Event = spec, Open = open, Count = 1 });
                    continue;
                }

                Gate gate = gates[same];
                gate.Count++;
                bool better = (open && fresh) && !(gate.Open && !state.Beaten(gate.Event.Id));
                if (better || (open && !gate.Open))
                {
                    gate.Event = spec;
                    gate.Open = open;
                }

                gates[same] = gate;
            }
        }

        /// <summary>The meeting points always, and the challenges when they are what is asked for.</summary>
        private void FindSpots(CareerState state)
        {
            var open = FindFirstObjectByType<OpenWorld>(FindObjectsInactive.Include);
            if (open == null)
            {
                return;
            }

            for (int i = 0; filter == 2 && i < open.SpotCount; i++)
            {
                Vector3 at = open.Spot(i).Middle;
                SpotSpec spec = SpotCatalog.Find(open.Spot(i).Id);
                gates.Add(new Gate
                {
                    At = new Vector2(at.x, at.z), Spot = spec, Open = state.StarsOf(spec.Id) < 3,
                });
            }

            for (int i = 0; i < open.MeetingCount; i++)
            {
                Vector3 at = open.Meeting(i).Middle;
                gates.Add(new Gate { At = new Vector2(at.x, at.z), Meeting = open.Meeting(i).Name, Open = true });
            }
        }

        private static readonly Color[] SpotTints =
        {
            new Color(0.86f, 0.22f, 0.18f), new Color(0.86f, 0.36f, 0.62f), new Color(0.24f, 0.52f, 0.90f),
            new Color(0.92f, 0.68f, 0.18f),
        };

        private static readonly string[] SpotLetters = { "S", "D", "T", "J" };

        private void PlaceGates()
        {
            Rect page = ((RectTransform)graphic.transform).rect;
            int used = 0;
            for (int i = 0; i < gates.Count && used < badges.Length; i++)
            {
                Vector2 at = graphic.LocalPointOf(gates[i].At);
                if (!page.Contains(at))
                {
                    continue;
                }

                Gate gate = gates[i];
                Color tint = gate.Spot != null ? SpotTints[(int)gate.Spot.Kind]
                    : gate.Meeting != null ? new Color(0.50f, 0.34f, 0.80f) : EventWords.ClassTints[(int)gate.Event.Class];
                tint.a = gates[i].Open ? 1f : 0.4f;
                badges[used].color = tint;
                badges[used].rectTransform.anchoredPosition = at;
                badgeLetters[used].text = gate.Spot != null ? SpotLetters[(int)gate.Spot.Kind]
                    : gate.Meeting != null ? "M" : gates[i].Event.IsBoss ? "!" : gates[i].Event.Class.ToString();
                badges[used].gameObject.SetActive(true);
                used++;
            }

            for (; used < badges.Length; used++)
            {
                badges[used].gameObject.SetActive(false);
            }
        }

        private bool TapGate(Vector2 tap)
        {
            int found = -1;
            float best = 34f;
            for (int i = 0; i < gates.Count; i++)
            {
                float away = (graphic.LocalPointOf(gates[i].At) - tap).magnitude;
                if (away < best)
                {
                    best = away;
                    found = i;
                }
            }

            if (found < 0 || events == null || RaceDirector.IsRacing)
            {
                return false;
            }

            if (gates[found].Event == null)
            {
                Gate gate = gates[found];
                Destination.Set(gate.At, gate.Spot != null
                    ? $"{UiText.Of(gate.Spot.Name)}  {CareerBook.State.StarsOf(gate.Spot.Id)}/3"
                    : string.Format(UiText.Of("Street meet {0}"), UiText.Of(gate.Meeting)));
                Refresh();
                return true;
            }

            events.OpenOn(gates[found].Event);
            return true;
        }


        /// <summary>Wired to the map page's own buttons, so each is one baked call.</summary>
        public void ZoomIn()
        {
            Rescale(1f / zoomStep);
        }

        public void ZoomOut()
        {
            Rescale(zoomStep);
        }

        public void Fit()
        {
            if (graphic == null || graphic.Map == null)
            {
                return;
            }

            float scale = WholeScale();
            graphic.SetView(
                graphic.Map.PlanCentre - new Vector2((KeyWidth - ButtonWidth) * 0.5f * scale, 0f), scale, 0f);
            Refresh();
        }

        /// <summary>The whole world, in what the key on the left and the buttons on the right leave free.</summary>
        private float WholeScale()
        {
            float free = Mathf.Max(400f, ((RectTransform)graphic.transform).rect.width - KeyWidth - ButtonWidth);
            return Mathf.Max(
                graphic.FitScale(), (graphic.Map.PlanMax.x - graphic.Map.PlanMin.x) / free * 1.04f);
        }

        public void CentreOnCar()
        {
            if (graphic == null || graphic.Map == null)
            {
                return;
            }

            if (vehicle == null)
            {
                Fit();
                return;
            }

            Vector3 position = vehicle.transform.position;

            // Half the fitted scale: near enough to read the roads around the car, far enough that the
            // next town is usually on the page.
            float scale = Mathf.Clamp(graphic.FitScale() * 0.5f, closestZoom, WholeScale());

            graphic.SetView(new Vector2(position.x, position.z), scale, 0f);
            Refresh();
        }

        /// <summary>
        /// Sets the destination. Tapping near a name means the place, and tapping near a road means that spot on
        /// it; a tap on empty hillside does nothing, because nothing can be driven to there.
        /// </summary>
        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.dragging || graphic == null || graphic.Map == null
                || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    (RectTransform)graphic.transform, eventData.position, eventData.pressEventCamera, out Vector2 tap))
            {
                return;
            }

            if (TapGate(tap))
            {
                return;
            }

            WorldMap map = graphic.Map;
            float best = TapReach;
            Vector2 at = Vector2.zero;
            string name = null;

            for (int i = 0; i < map.MarkerCount; i++)
            {
                if (graphic.MetresPerUnit > featureLabelLimit && map.MarkerKindOf(i) != MapMarkerKind.Place)
                {
                    continue;
                }

                Consider(map.MarkerAt(i), map.MarkerNameOf(i), tap, ref best, ref at, ref name);
            }

            for (int i = 0; i < map.StopCount; i++)
            {
                if (map.StopKindOf(i) == MapStopKind.Find && PlayerChoices.HasVisited(map.StopKeyOf(i)))
                {
                    Consider(map.StopAt(i), UiText.Of(map.StopNameOf(i)), tap, ref best, ref at, ref name);
                }
            }

            if (name == null)
            {
                for (int line = 0; line < map.LineCount; line++)
                {
                    if (map.KindOf(line) == MapLineKind.River)
                    {
                        continue;
                    }

                    for (int p = map.LineStartAt(line); p < map.LineEndAt(line); p++)
                    {
                        Consider(map.PointAt(p), "a road", tap, ref best, ref at, ref name);
                    }
                }
            }

            if (name != null)
            {
                Destination.Set(at, name);
                Refresh();
            }
        }

        private void Consider(
            Vector2 world, string called, Vector2 tap, ref float best, ref Vector2 at, ref string name)
        {
            float away = (graphic.LocalPointOf(world) - tap).magnitude;
            if (away < best)
            {
                best = away;
                at = world;
                name = called;
            }
        }

        public void ClearDestination()
        {
            Destination.Clear();
            Refresh();
        }

        private void PlaceDestination()
        {
            bool set = Destination.Active;
            if (destinationPin != null)
            {
                Vector2 at = graphic.LocalPointOf(Destination.At);
                bool inside = set && ((RectTransform)graphic.transform).rect.Contains(at);
                destinationPin.gameObject.SetActive(inside);
                destinationPin.anchoredPosition = at;
            }

            if (clearButton != null)
            {
                clearButton.SetActive(set);
            }

            if (footer == null)
            {
                return;
            }

            if (!set)
            {
                footer.text = UiText.Of("Tap a place to drive there");
                return;
            }

            footer.text = UiText.Of(Destination.Name);
            if (vehicle != null)
            {
                Vector3 car = vehicle.transform.position;
                footer.text += "  ·  "
                    + DestinationGuide.Written((Destination.At - new Vector2(car.x, car.z)).magnitude);
            }
        }

        private void PlaceRegions(WorldMap map, bool wanted)
        {
            for (int i = 0; i < regionLabels.Length; i++)
            {
                Vector2 at = i < map.RegionCount ? graphic.LocalPointOf(map.RegionAt(i)) : Vector2.zero;
                bool shown = wanted && i < map.RegionCount
                             && ((RectTransform)graphic.transform).rect.Contains(at);
                regionLabels[i].gameObject.SetActive(shown);
                if (shown)
                {
                    regionLabels[i].text = UiText.Of(map.RegionNameOf(i));
                    regionLabels[i].rectTransform.anchoredPosition = at + new Vector2(0f, labelOffset + 8f);
                }
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (graphic == null || graphic.Map == null)
            {
                return;
            }

            // Screen pixels to canvas units to metres. The view is north-up, so there is no rotation to
            // undo between the finger and the world.
            Vector2 moved = eventData.delta / scaleFactor * graphic.MetresPerUnit;

            SetCentre(graphic.Centre - moved, graphic.MetresPerUnit);
        }

        private void Rescale(float factor)
        {
            if (graphic == null || graphic.Map == null)
            {
                return;
            }

            float scale = Mathf.Clamp(graphic.MetresPerUnit * factor, closestZoom, WholeScale());
            SetCentre(graphic.Centre, scale);
        }

        /// <summary>
        /// Moves the view, keeping it over the world.
        ///
        /// <para>Clamped to the world's own bounds rather than left free: a map dragged off the edge is
        /// an empty rectangle with no way to tell which way is back.</para>
        /// </summary>
        private void SetCentre(Vector2 centre, float scale)
        {
            Vector2 min = graphic.Map.PlanMin;
            Vector2 max = graphic.Map.PlanMax;

            centre.x = Mathf.Clamp(centre.x, min.x, max.x);
            centre.y = Mathf.Clamp(centre.y, min.y, max.y);

            graphic.SetView(centre, scale, 0f);
            Refresh();
        }

        /// <summary>
        /// Places the car arrow and as many labels as there are slots for.
        ///
        /// <para>Called on a view change, never per frame. The world is stopped while this page is up,
        /// so there is nothing to follow.</para>
        /// </summary>
        private void Refresh()
        {
            WorldMap map = graphic.Map;
            int used = 0;
            bool far = graphic.MetresPerUnit > regionZoom && map.RegionCount > 0;
            PlaceRegions(map, far);

            // Towns first, so they never lose their slot to a viewpoint.
            for (int area = 0; !far && area < map.AreaCount && used < labels.Length; area++)
            {
                if (map.AreaKindOf(area) != MapAreaKind.Town)
                {
                    continue;
                }

                string name = map.AreaNameOf(area);
                if (string.IsNullOrEmpty(name))
                {
                    continue;
                }

                used = Place(used, name, Centroid(map, area));
            }

            bool features = graphic.MetresPerUnit <= featureLabelLimit;

            // Start places before the rest, because a name that would lie on another is left out.
            for (int pass = 0; !far && pass < (features ? 2 : 1); pass++)
            {
                for (int i = 0; i < map.MarkerCount && used < labels.Length; i++)
                {
                    if ((map.MarkerKindOf(i) == MapMarkerKind.Place) == (pass == 0))
                    {
                        used = Place(used, map.MarkerNameOf(i), map.MarkerAt(i));
                    }
                }
            }

            for (int i = 0; !far && features && i < map.StopCount && used < labels.Length; i++)
            {
                if (map.StopKindOf(i) == MapStopKind.Find && PlayerChoices.HasVisited(map.StopKeyOf(i)))
                {
                    used = Place(used, UiText.Of(map.StopNameOf(i)), map.StopAt(i));
                }
            }

            for (int i = used; i < labels.Length; i++)
            {
                if (labels[i] != null && labels[i].gameObject.activeSelf)
                {
                    labels[i].gameObject.SetActive(false);
                }
            }

            PlaceGates();
            PlaceCar();
            PlaceDestination();
        }

        /// <summary>Writes one label, or skips the slot if the point is off the page.</summary>
        private int Place(int slot, string name, Vector2 world)
        {
            Text label = labels[slot];
            if (label == null)
            {
                return slot + 1;
            }

            Vector2 at = graphic.LocalPointOf(world);
            Rect area = ((RectTransform)graphic.transform).rect;

            if (!area.Contains(at) || Covered(slot, name, at))
            {
                if (label.gameObject.activeSelf)
                {
                    label.gameObject.SetActive(false);
                }

                return slot;
            }

            if (!label.gameObject.activeSelf)
            {
                label.gameObject.SetActive(true);
            }

            if (label.text != name)
            {
                label.text = name;
            }

            label.rectTransform.anchoredPosition = at + new Vector2(0f, labelOffset);
            return slot + 1;
        }

        /// <summary>Whether a name here would lie on one that is already written.</summary>
        private bool Covered(int written, string name, Vector2 at)
        {
            at.y += labelOffset;
            for (int i = 0; i < written; i++)
            {
                if (labels[i] == null)
                {
                    continue;
                }

                Vector2 away = labels[i].rectTransform.anchoredPosition - at;
                float reach = (labels[i].text.Length + name.Length) * LetterWidth * 0.5f + 6f;
                if (Mathf.Abs(away.y) < 23f && Mathf.Abs(away.x) < reach)
                {
                    return true;
                }
            }

            return false;
        }

        private void PlaceCar()
        {
            if (carMarker == null)
            {
                return;
            }

            if (vehicle == null)
            {
                carMarker.gameObject.SetActive(false);
                return;
            }

            if (!carMarker.gameObject.activeSelf)
            {
                carMarker.gameObject.SetActive(true);
            }

            Vector3 position = vehicle.transform.position;
            Vector3 forward = vehicle.transform.forward;

            carMarker.anchoredPosition = graphic.LocalPointOf(new Vector2(position.x, position.z));

            // The view is north-up, so the arrow carries the heading itself. A rect's own up vector is
            // (-sin, cos) of its z rotation, which lands on the car's forward at minus the heading.
            float heading = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
            carMarker.localRotation = Quaternion.Euler(0f, 0f, -heading);
        }

        private static Vector2 Centroid(WorldMap map, int area)
        {
            int from = map.AreaStartAt(area);
            int to = map.AreaEndAt(area);

            var sum = Vector2.zero;
            for (int p = from; p < to; p++)
            {
                sum += map.AreaPointAt(p);
            }

            return to > from ? sum / (to - from) : sum;
        }
    }
}

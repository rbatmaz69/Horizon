using System.Collections.Generic;
using Horizon.Career;
using Horizon.Racing;
using Horizon.Vehicle;
using UnityEngine;
using UnityEngine.UI;

namespace Horizon.Game
{
    /// <summary>A chapter's events on the left, and everything about the chosen one on the right before it is driven.</summary>
    public sealed class EventsScreen : MonoBehaviour
    {
        public const int Rows = 16;

        [SerializeField] private Image[] chapters = new Image[0];
        [SerializeField] private Text chapterName;
        [SerializeField] private Text chapterDetail;
        [SerializeField] private Image[] rows = new Image[0];
        [SerializeField] private Text[] names = new Text[0];
        [SerializeField] private Text[] infos = new Text[0];
        [SerializeField] private Image[] stars = new Image[0];
        [SerializeField] private ScrollRect list;

        [SerializeField] private Text title;
        [SerializeField] private Text course;
        [SerializeField] private Text conditions;
        [SerializeField] private Text aim;
        [SerializeField] private Image[] goalStars = new Image[0];
        [SerializeField] private Text[] goals = new Text[0];
        [SerializeField] private Text reward;
        [SerializeField] private Text best;
        [SerializeField] private Text yourCar;
        [SerializeField] private Image classBadge;
        [SerializeField] private Text classLetter;
        [SerializeField] private Button go;
        [SerializeField] private Text goLabel;
        [SerializeField] private Text difficulty;
        [SerializeField] private MenuPanels panels;

        [SerializeField] private Color chosen = Color.white;
        [SerializeField] private Color other = Color.white;

        private readonly List<EventSpec> shown = new List<EventSpec>();
        private int chapter;
        private EventSpec selected;
        private EventSpec asked;

        public EventSpec Selected => selected;

        private void OnEnable()
        {
            CareerBook.Changed += Refresh;
            EventSpec first = asked ?? selected ?? CareerRules.NextEvent(CareerBook.State);
            asked = null;
            Select(first);
        }

        private void OnDisable()
        {
            CareerBook.Changed -= Refresh;
        }

        /// <summary>Opens the page on what comes next in the career.</summary>
        public void OpenNext()
        {
            asked = CareerRules.NextEvent(CareerBook.State);
            Open();
        }

        public void OpenOn(EventSpec spec)
        {
            asked = spec;
            Open();
        }

        private void Open()
        {
            EventSpec wanted = asked;
            panels?.Show(MenuPage.Events);
            if (wanted != null)
            {
                Select(wanted);
            }
        }

        public void ShowChapter(int index)
        {
            EventSpec first = null;
            foreach (EventSpec spec in EventCatalog.All)
            {
                if (spec.Chapter == index + 1)
                {
                    first = first ?? spec;
                    if (!CareerBook.State.Beaten(spec.Id))
                    {
                        first = spec;
                        break;
                    }
                }
            }

            Select(first);
        }

        public void SelectRow(int row)
        {
            if (row < shown.Count)
            {
                Select(shown[row], false);
            }
        }

        public void Select(EventSpec spec) => Select(spec, true);

        private void Select(EventSpec spec, bool bringIntoView)
        {
            if (spec == null)
            {
                return;
            }

            selected = spec;
            if (chapter != spec.Chapter || shown.Count == 0)
            {
                chapter = spec.Chapter;
                shown.Clear();
                foreach (EventSpec item in EventCatalog.All)
                {
                    if (item.Chapter == chapter && shown.Count < rows.Length)
                    {
                        shown.Add(item);
                    }
                }
            }

            Refresh();
            if (bringIntoView && list != null)
            {
                Canvas.ForceUpdateCanvases();
                list.verticalNormalizedPosition =
                    1f - Mathf.Clamp01((shown.IndexOf(spec) - 1f) / Mathf.Max(1f, shown.Count - 5f));
            }
        }

        public void Refresh()
        {
            if (selected == null)
            {
                return;
            }

            CareerState state = CareerBook.State;
            ChapterSpec about = ChapterTable.All[chapter - 1];
            for (int i = 0; i < chapters.Length; i++)
            {
                chapters[i].color = i == chapter - 1 ? chosen : other;
            }

            chapterName.text = UiText.Of(about.Name) + "  ·  " + UiText.Of(about.Region);
            EventSpec boss = EventCatalog.BossOf(chapter);
            chapterDetail.text = state.Beaten(boss.Id)
                ? string.Format(UiText.Of("{0} is beaten"), CareerBook.BossName(chapter))
                : string.Format(UiText.Of("{0} of {1} stars to race {2}"), CareerRules.StarsIn(state, chapter),
                    about.StarsForBoss, CareerBook.BossName(chapter));

            for (int i = 0; i < rows.Length; i++)
            {
                bool used = i < shown.Count;
                rows[i].gameObject.SetActive(used);
                if (!used)
                {
                    continue;
                }

                EventSpec spec = shown[i];
                Lock closed = CareerRules.LockOf(state, spec);
                rows[i].color = spec == selected ? chosen : other;
                names[i].text = UiText.Of(spec.Name);
                names[i].color = new Color(1f, 1f, 1f, closed.Open ? 1f : 0.5f);
                infos[i].text = closed.Open
                    ? EventWords.ModeOf(spec.Mode) + "  ·  " + spec.Class
                    : CareerBook.Words(closed);
                state.Stars.TryGetValue(spec.Id, out int bits);
                for (int star = 0; star < 3; star++)
                {
                    Light(stars[i * 3 + star], (bits & 1 << star) != 0);
                }
            }

            Detail(state);
        }

        private static void Light(Image star, bool won) =>
            star.color = won ? Destination.Tint : new Color(1f, 1f, 1f, 0.16f);

        private void Detail(CareerState state)
        {
            EventSpec spec = selected;
            RaceDirector director = RaceDirector.Current;
            RaceRoute route = director != null ? director.RouteOf(spec.Route) : null;
            title.text = UiText.Of(spec.Name);
            course.text = EventWords.Course(spec, route);
            conditions.text = EventWords.Conditions(spec);
            aim.text = spec.Rival >= 0
                ? RivalCatalog.All[spec.Rival].Name + ": “" + UiText.Of(RivalCatalog.All[spec.Rival].Line) + "”"
                : EventWords.AimOf(spec.Mode);
            classLetter.text = spec.Class.ToString();
            classBadge.color = EventWords.ClassTints[(int)spec.Class];

            state.Stars.TryGetValue(spec.Id, out int bits);
            float[] medals = director != null ? director.MedalsOf(spec) : null;
            for (int i = 0; i < 3; i++)
            {
                Light(goalStars[i], (bits & 1 << i) != 0);
                goals[i].text = EventWords.Goal(spec, i, medals);
            }

            reward.text = string.Format(UiText.Of("{0} credits  ·  {1} reputation"),
                CareerBook.Money(CareerRules.CreditsFor(spec)), CareerBook.Money(CareerRules.ReputationFor(spec)));
            if (spec.IsBoss)
            {
                reward.text += "\n" + UiText.Of(ChapterTable.All[spec.Chapter - 1].Prize);
            }

            best.text = state.Best.TryGetValue(spec.Id, out float value)
                ? string.Format(UiText.Of("Your best: {0}"),
                    spec.Mode == RaceMode.Drift ? CareerBook.Money(Mathf.RoundToInt(value)) : LapTimer.Format(value))
                : UiText.Of("Not driven yet");

            yourCar.text = CarWords(spec);
            Lock closed = CareerRules.LockOf(state, spec);
            bool ready = closed.Open && director != null && director.CanStart(spec);
            bool shared = NetSession.Current != null && NetSession.Current.InRoom;
            go.interactable = ready && !shared;
            goLabel.text = shared ? UiText.Of("Leave the shared game first") : ready ? UiText.Of("Start") : closed.Open ? UiText.Of("The road is closed") : CareerBook.Words(closed);
            difficulty.text = UiText.Of(PlayerChoices.DifficultyNames[(int)PlayerChoices.Difficulty]);
        }

        private static string CarWords(EventSpec spec)
        {
            VehicleController car = PlayerVehicle.Current;
            if (car == null || car.Config == null)
            {
                return string.Empty;
            }

            int index = PerformanceIndex.Of(car.Config).Value;
            string name = UiText.Of(CarCatalog.All[Mathf.Clamp(PlayerChoices.Car, 0, CarCatalog.All.Length - 1)].Name)
                          + "  " + CarClasses.Of(index) + " " + index;
            if (index > CarClasses.CeilingOf(spec.Class))
            {
                return name + "  ·  " + string.Format(UiText.Of("held to class {0} for this race"), spec.Class);
            }

            return index < CarClasses.FloorOf(spec.Class) - 40
                ? name + "  ·  " + UiText.Of("slow for this class")
                : name;
        }

        public void CycleDifficulty()
        {
            PlayerChoices.Difficulty = (RaceDifficulty)(((int)PlayerChoices.Difficulty + 1) % 3);
            PlayerChoices.Save();
            Refresh();
        }

        public void Go()
        {
            if (selected != null && CareerRules.LockOf(CareerBook.State, selected).Open)
            {
                RaceDirector.Current?.Begin(selected);
            }
        }

        /// <summary>Puts the pin on the start line and leaves the way there to the player.</summary>
        public void DriveThere()
        {
            RaceRoute route = selected != null ? RaceDirector.Current?.RouteOf(selected.Route) : null;
            if (route == null)
            {
                return;
            }

            Vector3 line = route.CentreAt(route.StartAt);
            Destination.Set(new Vector2(line.x, line.z), UiText.Of(selected.Name));
            RaceDirector.Current.LeaveMenu();
        }
    }
}

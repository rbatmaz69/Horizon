using Horizon.Career;
using UnityEngine;
using UnityEngine.UI;

namespace Horizon.Game
{
    /// <summary>What a race came to: the place, the stars, the board, and every line that was paid for it.</summary>
    public sealed class ResultScreen : MonoBehaviour
    {
        public const int PayRows = 5;
        public const int BoardRows = 6;

        [SerializeField] private Text title;
        [SerializeField] private Text headline;
        [SerializeField] private Text detail;
        [SerializeField] private Image[] stars = new Image[0];
        [SerializeField] private Text[] goals = new Text[0];
        [SerializeField] private Text[] payNames = new Text[0];
        [SerializeField] private Text[] payValues = new Text[0];
        [SerializeField] private Text total;
        [SerializeField] private Text levelUp;
        [SerializeField] private GameObject[] boardRows = new GameObject[0];
        [SerializeField] private Text[] boardNames = new Text[0];
        [SerializeField] private Text[] boardTimes = new Text[0];
        [SerializeField] private Button next;
        [SerializeField] private Text nextLabel;
        [SerializeField] private GameObject again;
        [SerializeField] private EventsScreen events;

        private void OnEnable() => Show(RaceDirector.Current != null ? RaceDirector.Current.Report : null);

        public void Show(RaceReport report)
        {
            if (report == null)
            {
                return;
            }

            EventSpec spec = report.Event;
            RaceResult result = report.Result;
            bool field = result.Field > 1;
            title.text = UiText.Of(spec.Name);
            headline.text = !result.Finished ? UiText.Of("Not finished")
                : report.AnotherLeg ? UiText.Of("One more run")
                : field ? string.Format(UiText.Of(result.Place == 1 ? "Won" : "Place {0}"), result.Place)
                : UiText.Of(result.Medal == 0 ? "Gold" : result.Medal == 1 ? "Silver" : result.Medal == 2 ? "Bronze" : "No medal");
            bool good = result.Finished && (field ? result.Place == 1 : result.Medal == 0);
            headline.color = good ? Destination.Tint : Color.white;

            string run = spec.Mode == RaceMode.Drift
                ? string.Format(UiText.Of("{0} drift points"), CareerBook.Money(Mathf.RoundToInt(result.Points)))
                : LapTimer.Format(result.Seconds);
            detail.text = report.LegWords ?? (report.NewBest && result.Finished ? run + "  ·  " + UiText.Of("your best yet") : run);

            float[] medals = RaceDirector.Current != null ? RaceDirector.Current.MedalsOf(spec) : null;
            for (int i = 0; i < stars.Length; i++)
            {
                bool won = (report.StarsNow & 1 << i) != 0;
                bool fresh = won && (report.StarsBefore & 1 << i) == 0;
                stars[i].color = won ? Destination.Tint : new Color(1f, 1f, 1f, 0.16f);
                goals[i].text = EventWords.Goal(spec, i, medals) + (fresh ? "  ·  " + UiText.Of("new") : string.Empty);
            }

            int reputation = 0;
            int credits = 0;
            for (int i = 0; i < payNames.Length; i++)
            {
                bool used = i < report.Pay.Count;
                payNames[i].text = used ? UiText.Of(report.Pay[i].Label) : string.Empty;
                payValues[i].text = used
                    ? $"+{CareerBook.Money(report.Pay[i].Reputation)}   ·   +{CareerBook.Money(report.Pay[i].Credits)}"
                    : string.Empty;
                payNames[i].transform.parent.gameObject.SetActive(used);
                reputation += used ? report.Pay[i].Reputation : 0;
                credits += used ? report.Pay[i].Credits : 0;
            }

            total.text = report.AnotherLeg ? string.Empty
                : string.Format(UiText.Of("{0} reputation  ·  {1} credits"), CareerBook.Money(reputation), CareerBook.Money(credits));
            int level = CareerBook.State.Level;
            levelUp.text = level > report.LevelBefore
                ? string.Format(UiText.Of("Driver level {0}"), level) + "  ·  " + Brings(report.LevelBefore + 1, level)
                : CareerHeader.NextWords(CareerBook.State);

            for (int i = 0; i < boardRows.Length; i++)
            {
                bool used = field && i < report.Board.Count;
                boardRows[i].SetActive(used);
                if (used)
                {
                    boardNames[i].text = $"{i + 1}   {report.Board[i].Name}";
                    boardTimes[i].text = report.Board[i].Time;
                    boardNames[i].color = report.Board[i].Player ? Destination.Tint : Color.white;
                }
            }

            nextLabel.text = UiText.Of(report.AnotherLeg ? "Second run" : "On to the next");
            again.SetActive(!report.AnotherLeg);
        }

        private static string Brings(int from, int to)
        {
            for (int level = to; level >= from; level--)
            {
                foreach (Rung rung in CareerRules.RungsAt(level))
                {
                    if (rung.Kind != RungKind.Credits)
                    {
                        return LadderScreen.NameOf(rung);
                    }
                }
            }

            return string.Empty;
        }

        public void Next()
        {
            RaceDirector director = RaceDirector.Current;
            if (director != null && director.Report != null && director.Report.AnotherLeg)
            {
                director.NextLeg();
                return;
            }

            events.OpenNext();
        }

        public void Again() => RaceDirector.Current?.Restart();

        public void DriveOn() => RaceDirector.Current?.LeaveMenu();
    }
}

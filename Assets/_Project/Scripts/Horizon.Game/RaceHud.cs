using System.Collections.Generic;
using Horizon.Career;
using Horizon.Racing;
using Horizon.Vehicle;
using UnityEngine;
using UnityEngine.UI;

namespace Horizon.Game
{
    /// <summary>
    /// What a race puts on the screen: the place, the lap, the clock, who is in front and behind and by how much,
    /// the lights, and whatever the discipline counts. Every number comes out of a table, so nothing is allocated.
    /// </summary>
    public sealed class RaceHud : MonoBehaviour
    {
        [SerializeField] private GameObject board;
        [SerializeField] private Text place;
        [SerializeField] private Text field;
        [SerializeField] private Text lap;
        [SerializeField] private Text clock;
        [SerializeField] private Text front;
        [SerializeField] private Text back;
        [SerializeField] private RectTransform track;
        [SerializeField] private RectTransform[] marks = new RectTransform[0];
        [SerializeField] private Text big;
        [SerializeField] private Text banner;
        [SerializeField] private GameObject bannerPanel;
        [SerializeField] private GameObject drift;
        [SerializeField] private Text driftTotal;
        [SerializeField] private Text driftChain;
        [SerializeField] private GameObject shift;
        [SerializeField] private RectTransform shiftNeedle;
        [SerializeField] private RectTransform shiftGreen;
        [SerializeField] private GameObject reset;
        [SerializeField] private GameObject[] hiddenInRace = new GameObject[0];
        [SerializeField] private CanvasGroup bigGroup;
        [SerializeField] private CanvasGroup whole;

        private static string[] numbers;
        private static string[] tenths;
        private static readonly string[] Count = { "", "1", "2", "3" };

        private RaceDirector director;
        private bool shown;
        private int placeShown = -1;
        private int lapShown = -1;
        private int clockShown = -1;
        private int frontShown = int.MinValue;
        private int backShown = int.MinValue;
        private int pointsShown = -1;
        private int chainShown = -1;
        private float bannerFor;
        private float bigFor;
        private int countShown;
        private readonly List<string> lapText = new List<string>();
        private string points;

        private void Update()
        {
            director = director != null ? director : RaceDirector.Current;
            bool racing = RaceDirector.IsRacing;
            if (racing != shown)
            {
                shown = racing;
                if (racing)
                {
                    Begin();
                }

                Switch(racing);
            }

            if (racing)
            {
                bool covered = director.UnderMenu;
                if (whole.blocksRaycasts == covered)
                {
                    whole.alpha = covered ? 0f : 1f;
                    whole.blocksRaycasts = !covered;
                }

                Show(Time.deltaTime);
            }
        }

        private void Switch(bool racing)
        {
            board.SetActive(racing);
            foreach (GameObject item in hiddenInRace)
            {
                item.SetActive(!racing);
            }

            if (!racing)
            {
                bannerPanel.SetActive(false);
                drift.SetActive(false);
                shift.SetActive(false);
                reset.SetActive(false);
                big.gameObject.SetActive(false);
            }
        }

        private void OnEnable()
        {
            if (numbers == null)
            {
                numbers = new string[1000];
                for (int i = 0; i < numbers.Length; i++)
                {
                    numbers[i] = i.ToString();
                }

                tenths = new string[600];
                for (int i = 0; i < tenths.Length; i++)
                {
                    tenths[i] = (i * 0.1f).ToString("0.0");
                }
            }
        }

        private RaceSession of;

        private void Begin()
        {
            of = director.Session;
            RaceSession session = of;
            lapText.Clear();
            for (int i = 0; i <= session.Laps; i++)
            {
                lapText.Add(string.Format(UiText.Of("Lap {0} of {1}"), Mathf.Min(session.Laps, i + 1), session.Laps));
            }

            placeShown = lapShown = clockShown = pointsShown = chainShown = -1;
            frontShown = backShown = int.MinValue;
            countShown = 0;
            bannerFor = 0f;
            bool several = session.Racers > 1;
            place.gameObject.SetActive(several);
            field.gameObject.SetActive(several);
            field.text = "/ " + session.Racers;
            lap.gameObject.SetActive(session.Laps > 1);
            front.gameObject.SetActive(several);
            back.gameObject.SetActive(several);
            drift.SetActive(session.Mode == RaceMode.Drift);
            shift.SetActive(session.Mode == RaceMode.Drag);
            points = null;
            session.KnockedOut += OnKnockedOut;
            session.PlayerLap += OnLap;
            session.Green += OnGreen;
            for (int i = 0; i < marks.Length; i++)
            {
                marks[i].gameObject.SetActive(i < session.Racers);
            }
        }

        private void Show(float dt)
        {
            RaceSession session = director.Session;
            if (session != of)
            {
                // Started over without a page between.
                Begin();
            }

            RaceTracker own = session.Of(0);
            int now = session.PlaceOf(0);
            if (now != placeShown)
            {
                placeShown = now;
                place.text = numbers[now];
            }

            int laps = Mathf.Min(own.LapsDone, lapText.Count - 1);
            if (laps != lapShown)
            {
                lapShown = laps;
                lap.text = lapText[laps];
            }

            float seconds = own.Finished ? own.Time : session.Clock;
            int tenth = Mathf.FloorToInt(seconds * 10f);
            if (tenth != clockShown)
            {
                clockShown = tenth;
                clock.text = LapTimer.Format(Mathf.Max(0.05f, seconds));
            }

            if (session.Racers > 1)
            {
                Gap(front, now > 1 ? session.GapBehind(session.RacerAt(now - 1), 0) : -1f, now > 1, ref frontShown);
                Gap(back, now < session.Racers ? session.GapBehind(0, session.RacerAt(now + 1)) : -1f,
                    now < session.Racers, ref backShown);
            }

            float whole = director.Route.LapLength * session.Laps;
            for (int i = 0; i < marks.Length && i < session.Racers; i++)
            {
                float at = Mathf.Clamp01(session.Of(i).Total / whole);
                marks[i].anchorMin = marks[i].anchorMax = new Vector2(at, 0.5f);
            }

            Lights(session, dt);
            Extras(session);

            bannerFor -= dt;
            bool wrong = director.WrongWay;
            bool off = !wrong && director.OffCourse;
            bool help = wrong || off;
            if (help)
            {
                Say(wrong ? "Wrong way" : "Back to the course", 0.2f);
            }

            if (bannerPanel.activeSelf != bannerFor > 0f)
            {
                bannerPanel.SetActive(bannerFor > 0f);
            }

            bool offer = director.CanReset && director.SuggestReset;
            if (reset.activeSelf != offer)
            {
                reset.SetActive(offer);
            }
        }

        private static void Gap(Text label, float seconds, bool there, ref int was)
        {
            int now = !there ? -2 : seconds < 0f ? -1 : Mathf.Min(tenths.Length - 1, Mathf.FloorToInt(seconds * 10f));
            if (now != was)
            {
                was = now;
                label.text = now == -2 ? string.Empty : now == -1 ? "–" : tenths[now];
            }
        }

        private void Lights(RaceSession session, float dt)
        {
            int count = session.Count;
            if (count != countShown)
            {
                countShown = count;
                if (count > 0)
                {
                    big.text = Count[Mathf.Min(3, count)];
                    big.color = Color.white;
                    bigFor = 1f;
                }
            }

            bigFor -= dt;
            bool on = bigFor > 0f;
            if (big.gameObject.activeSelf != on)
            {
                big.gameObject.SetActive(on);
            }

            if (on)
            {
                bigGroup.alpha = Mathf.Clamp01(bigFor * 2.2f);
                big.rectTransform.localScale = Vector3.one * (1f + 0.35f * Mathf.Clamp01(bigFor));
            }
        }

        private void Extras(RaceSession session)
        {
            if (session.Mode == RaceMode.Drift)
            {
                int total = Mathf.RoundToInt(session.Drift.Banked / 10f);
                if (total != pointsShown)
                {
                    pointsShown = total;
                    points = CareerBook.Money(total * 10);
                    driftTotal.text = points;
                }

                int chain = session.Drift.Chain > 1f
                    ? Mathf.Min(999, Mathf.RoundToInt(session.Drift.Chain / 10f)) * 10 + session.Drift.Multiplier : -1;
                if (chain != chainShown)
                {
                    chainShown = chain;
                    driftChain.text = chain < 0 ? string.Empty
                        : "+" + numbers[Mathf.Clamp(chain / 10, 0, 999)] + "0  ×" + numbers[session.Drift.Multiplier];
                }
            }

            VehicleController car = PlayerVehicle.Current;
            if (session.Mode == RaceMode.Drag && car != null && car.Config != null)
            {
                float red = car.Config.RedlineRpm;
                float low = red * 0.45f;
                shiftGreen.anchorMin = new Vector2(Mathf.InverseLerp(low, red, car.PerfectShiftFrom), 0f);
                shiftGreen.anchorMax = new Vector2(Mathf.InverseLerp(low, red, car.PerfectShiftTo), 1f);
                float at = Mathf.InverseLerp(low, red, car.EngineRpm);
                shiftNeedle.anchorMin = new Vector2(at, 0f);
                shiftNeedle.anchorMax = new Vector2(at, 1f);
            }
        }

        private void OnGreen()
        {
            big.text = UiText.Of("GO");
            big.color = new Color(0.45f, 0.90f, 0.50f);
            bigFor = 1f;
        }

        private void OnKnockedOut(int racer) =>
            Say(racer == 0 ? "You are out" : string.Format(UiText.Of("{0} is out"), director.Names[racer]), 2.6f);

        private void OnLap(float seconds) => Say(LapTimer.Format(seconds), 2.2f);

        private void Say(string text, float seconds)
        {
            string words = UiText.Of(text);
            if (!ReferenceEquals(banner.text, words))
            {
                banner.text = words;
            }

            bannerFor = seconds;
        }

        /// <summary>For the picture of it: a race in the middle, with nobody driving.</summary>
        public void Pretend(string words)
        {
            Switch(true);
            place.text = "2";
            field.text = "/ 6";
            lap.text = string.Format(UiText.Of("Lap {0} of {1}"), 2, 3);
            clock.text = "1:42.7";
            front.text = "1.2";
            back.text = "0.4";
            for (int i = 0; i < marks.Length; i++)
            {
                marks[i].gameObject.SetActive(true);
                marks[i].anchorMin = marks[i].anchorMax = new Vector2(0.52f - 0.035f * (i == 0 ? 1.2f : i), 0.5f);
            }

            banner.text = UiText.Of(words);
            bannerPanel.SetActive(true);
            reset.SetActive(true);
            drift.SetActive(true);
            driftTotal.text = CareerBook.Money(12480);
            driftChain.text = "+860  ×3";
            shift.SetActive(true);
        }

        public void StopPretending() => Switch(false);
    }
}

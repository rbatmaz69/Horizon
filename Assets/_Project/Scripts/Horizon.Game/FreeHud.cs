using Horizon.Career;
using Horizon.Racing;
using UnityEngine;
using UnityEngine.UI;

namespace Horizon.Game
{
    /// <summary>
    /// What a free drive puts on the screen: the challenge being driven and how it went, the gap in a duel, and
    /// the one button for whoever is near.
    /// </summary>
    public sealed class FreeHud : MonoBehaviour
    {
        [SerializeField] private FreeRoam roam;
        [SerializeField] private SpotDirector spots;
        [SerializeField] private TouchControlsHud controls;
        [SerializeField] private GameObject board;
        [SerializeField] private Text title;
        [SerializeField] private Text value;
        [SerializeField] private Text note;
        [SerializeField] private Image[] stars = new Image[0];
        [SerializeField] private RectTransform gap;
        [SerializeField] private RectTransform gapMark;
        [SerializeField] private GameObject call;
        [SerializeField] private Text callWords;

        private const float ShownFor = 5.5f;

        private float nextWrite;
        private object shown;
        private string calling;

        private void Update()
        {
            bool driving = Time.timeScale > 0f && !RaceDirector.IsRacing;
            ShowCall(driving);

            object subject = !driving ? null
                : roam.Duel != null ? roam.Duel
                : spots.Running != null ? spots.Running
                : Time.time < spots.DoneAt + ShownFor ? (object)spots.Done : null;
            if (board.activeSelf != (subject != null))
            {
                board.SetActive(subject != null);
            }

            if (subject == null)
            {
                shown = null;
                return;
            }

            // Written ten times a second and not every frame: a number nobody can read is not worth its letters.
            if (subject == shown && Time.time < nextWrite)
            {
                return;
            }

            bool fresh = subject != shown;
            shown = subject;
            nextWrite = Time.time + 0.1f;
            if (roam.Duel != null)
            {
                ShowDuel(fresh);
            }
            else if (spots.Running != null)
            {
                ShowRunning(fresh);
            }
            else
            {
                ShowDone();
            }
        }

        public void Press() => roam.Act();

        private void ShowCall(bool driving)
        {
            string words = !driving ? null : roam.AtMeeting >= 0 ? "Events here"
                : roam.InReach != null ? "Challenge" : null;
            bool sample = controls != null && controls.Arranging;
            if (sample)
            {
                words = "Challenge";
            }

            if (call.activeSelf != (words != null))
            {
                call.SetActive(words != null);
            }

            if (words != null && words != calling)
            {
                calling = words;
                callWords.text = UiText.Of(words);
            }
        }

        private void ShowDuel(bool fresh)
        {
            if (fresh)
            {
                title.text = roam.Duel.Name;
                note.text = UiText.Of("400 m in front wins");
                Stars(-1);
                gap.gameObject.SetActive(true);
            }

            int lead = Mathf.RoundToInt(roam.Lead / 5f) * 5;
            value.text = (lead > 0 ? "+" : string.Empty) + lead + " m";
            float at = Mathf.Clamp(roam.Lead / FreeRoam.WinningLead, -1f, 1f);
            gapMark.anchorMin = gapMark.anchorMax = new Vector2(0.5f + at * 0.5f, 0.5f);
        }

        private void ShowRunning(bool fresh)
        {
            SpotSpec spec = spots.Running;
            if (fresh)
            {
                title.text = UiText.Of(spec.Name);
                note.text = UiText.Of("Next star") + "  " + SpotDirector.Words(spec.Kind, spots.Goal);
                Stars(CareerBook.State.Stars.TryGetValue(spec.Id, out int had) ? had : 0);
                gap.gameObject.SetActive(false);
            }

            value.text = SpotDirector.Words(spec.Kind, spots.Value);
        }

        private void ShowDone()
        {
            SpotSpec spec = spots.Done;
            title.text = UiText.Of(spec.Name) + (spots.DoneBest ? "  ·  " + UiText.Of("new best") : string.Empty);
            value.text = SpotDirector.Words(spec.Kind, spots.DoneValue);
            PayLine pay = spots.DonePay;
            note.text = pay.Reputation > 0
                ? string.Format(UiText.Of("+{0} reputation  ·  +{1} credits"), pay.Reputation, CareerBook.Money(pay.Credits))
                : spots.DoneStars == 7 ? UiText.Of("All stars won")
                : UiText.Of("Next star") + "  " + SpotDirector.Words(spec.Kind, spots.Goal);
            Stars(spots.DoneStars);
            gap.gameObject.SetActive(false);
        }

        private void Stars(int bits)
        {
            for (int i = 0; i < stars.Length; i++)
            {
                stars[i].gameObject.SetActive(bits >= 0);
                stars[i].color = bits >= 0 && (bits & 1 << i) != 0 ? Destination.Tint : new Color(1f, 1f, 1f, 0.22f);
            }
        }

        /// <summary>For the pictures, where nothing has ever run.</summary>
        public void Pose(string heading, string number, string below, int bits, bool duel, string button)
        {
            board.SetActive(true);
            title.text = heading;
            value.text = number;
            note.text = below;
            Stars(duel ? -1 : bits);
            gap.gameObject.SetActive(duel);
            gapMark.anchorMin = gapMark.anchorMax = new Vector2(0.72f, 0.5f);
            call.SetActive(button != null);
            callWords.text = button ?? string.Empty;
        }
    }
}

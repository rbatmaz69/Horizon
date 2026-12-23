using Horizon.Core;
using Horizon.Racing;
using UnityEngine;

namespace Horizon.Game
{
    /// <summary>
    /// The short sounds round a race and round the career: the lights, a place won or lost, the last lap, the
    /// flag, a gear changed just right, something bought, a level reached.
    ///
    /// <para>It looks and is not told. Everything it plays for is a number somebody else already keeps, so there
    /// is no call to forget and nothing in the race knows that it makes a noise.</para>
    ///
    /// <para>Told apart by shape. The lights are one level note, what is gained goes up and what is lost goes
    /// down, and only the two things that are worth stopping for are a chord.</para>
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class RaceAudio : MonoBehaviour
    {
        private const int SampleRate = 32000;

        public enum Cue
        {
            Light = 0,
            Green = 1,
            PlaceWon = 2,
            PlaceLost = 3,
            LastLap = 4,
            Won = 5,
            Finished = 6,
            GoodShift = 7,
            Bought = 8,
            LevelUp = 9,
            Lap = 10,
        }

        public const int CueCount = 11;

        [Tooltip("Against the engine. These have to be heard over a car at the redline.")]
        [SerializeField] private float level = 0.5f;

        private readonly AudioClip[] clips = new AudioClip[CueCount];
        private AudioSource source;

        private RaceSession session;
        private RacePhase phase;
        private int count;
        private int place;
        private int lap;
        private int shifts;
        private float placeHeld;
        private int credits = -1;
        private int reached = -1;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.bypassReverbZones = true;
            source.bypassListenerEffects = true;
            // A purchase and a new level both happen on a paused page.
            source.ignoreListenerPause = true;
            for (int i = 0; i < CueCount; i++)
            {
                float[] samples = Build((Cue)i);
                clips[i] = AudioClip.Create(((Cue)i).ToString(), samples.Length, 1, SampleRate, false);
                clips[i].SetData(samples, 0);
            }

            CareerBook.Changed += OnCareer;
        }

        private void OnDestroy()
        {
            CareerBook.Changed -= OnCareer;
        }

        private void Play(Cue cue, float share = 1f)
        {
            source.PlayOneShot(clips[(int)cue], level * share * AudioLevels.Interface);
        }

        private void OnCareer()
        {
            int now = CareerBook.State.Credits;
            int height = CareerBook.State.Level;
            if (reached >= 0 && height > reached)
            {
                Play(Cue.LevelUp);
            }
            else if (credits >= 0 && now < credits)
            {
                Play(Cue.Bought);
            }

            credits = now;
            reached = height;
        }

        private void Update()
        {
            if (credits < 0)
            {
                credits = CareerBook.State.Credits;
                reached = CareerBook.State.Level;
            }

            RaceDirector race = RaceDirector.Current;
            RaceSession now = race != null ? race.Session : null;
            if (now != session)
            {
                session = now;
                count = 0;
                shifts = 0;
                lap = 1;
                place = 0;
                phase = RacePhase.Lights;
            }

            if (session == null)
            {
                return;
            }

            if (session.Count != count)
            {
                count = session.Count;
                if (count > 0)
                {
                    Play(Cue.Light);
                }
            }

            RaceTracker own = session.Of(0);
            if (session.Phase != phase)
            {
                phase = session.Phase;
                if (phase == RacePhase.Running)
                {
                    Play(Cue.Green);
                    place = session.PlaceOf(0);
                }
                else if (phase == RacePhase.Over)
                {
                    Play(own.Finished && session.PlaceOf(0) == 1 && session.Racers > 1 ? Cue.Won : Cue.Finished);
                }
            }

            if (phase != RacePhase.Running)
            {
                return;
            }

            // Two cars side by side change places ten times a second, and only the one that lasts is news.
            placeHeld = session.PlaceOf(0) != place ? placeHeld + Time.deltaTime : 0f;
            if (placeHeld > 0.6f && session.Now > 3f)
            {
                Play(session.PlaceOf(0) < place ? Cue.PlaceWon : Cue.PlaceLost, 0.7f);
                place = session.PlaceOf(0);
            }

            int driven = own.LapsDone + 1;
            if (driven > lap && driven <= session.Laps)
            {
                lap = driven;
                Play(lap == session.Laps ? Cue.LastLap : Cue.Lap, 0.8f);
            }

            if (race.CloseShifts > shifts)
            {
                Play(Cue.GoodShift, 0.7f);
            }

            shifts = race.CloseShifts;
        }

        // --- How they are made -------------------------------------------------------------------------------

        /// <summary>One cue, worked out. Public for the tool that writes them down and measures them.</summary>
        public static float[] Build(Cue cue)
        {
            switch (cue)
            {
                case Cue.Light:
                    return Notes(0.30f, 0f, 76f, 0.10f);
                case Cue.Green:
                    return Notes(0.75f, 0f, 88f, 0.32f, 0f, 95f, 0.32f);
                case Cue.PlaceWon:
                    return Notes(0.35f, 0f, 81f, 0.05f, 0.07f, 88f, 0.10f);
                case Cue.PlaceLost:
                    return Notes(0.35f, 0f, 76f, 0.05f, 0.07f, 69f, 0.10f);
                case Cue.Lap:
                    return Notes(0.40f, 0f, 83f, 0.12f);
                case Cue.LastLap:
                    return Notes(0.75f, 0f, 83f, 0.07f, 0.12f, 83f, 0.07f, 0.24f, 90f, 0.22f);
                case Cue.Finished:
                    return Notes(1.2f, 0f, 72f, 0.3f, 0.12f, 76f, 0.3f, 0.24f, 79f, 0.4f);
                case Cue.Won:
                    return Notes(1.9f, 0f, 72f, 0.12f, 0.11f, 76f, 0.12f, 0.22f, 79f, 0.12f, 0.36f, 84f, 0.6f,
                        0.36f, 79f, 0.6f, 0.36f, 76f, 0.6f);
                case Cue.GoodShift:
                    return Notes(0.22f, 0f, 93f, 0.05f);
                case Cue.Bought:
                    return Notes(0.55f, 0f, 86f, 0.05f, 0.06f, 91f, 0.16f);
                default:
                    return Notes(2.0f, 0f, 67f, 0.15f, 0.10f, 72f, 0.15f, 0.20f, 76f, 0.15f, 0.30f, 79f, 0.2f,
                        0.44f, 84f, 0.7f, 0.44f, 88f, 0.7f, 0.44f, 72f, 0.7f);
            }
        }

        /// <summary>Struck notes: when, which, and how long until each has fallen to a third.</summary>
        private static float[] Notes(float seconds, params float[] notes)
        {
            var samples = new float[(int)(seconds * SampleRate)];
            float loudest = 1e-4f;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)SampleRate;
                float sum = 0f;
                for (int n = 0; n < notes.Length; n += 3)
                {
                    float since = t - notes[n];
                    if (since < 0f)
                    {
                        continue;
                    }

                    float turn = since * 440f * Mathf.Pow(2f, (notes[n + 1] - 69f) / 12f) * Mathf.PI * 2f;
                    float fall = Mathf.Exp(-since / notes[n + 2]);
                    sum += Mathf.Min(1f, since * 400f) * fall
                           * (Mathf.Sin(turn) + 0.35f * fall * Mathf.Sin(turn * 2f) + 0.18f * fall * fall * Mathf.Sin(turn * 3f));
                }

                // To silence by its own end, or it ends in a click.
                samples[i] = sum * Mathf.Min(1f, (samples.Length - i) / (0.03f * SampleRate));
                loudest = Mathf.Max(loudest, Mathf.Abs(samples[i]));
            }

            for (int i = 0; i < samples.Length; i++)
            {
                samples[i] *= 0.8f / loudest;
            }

            return samples;
        }
    }
}

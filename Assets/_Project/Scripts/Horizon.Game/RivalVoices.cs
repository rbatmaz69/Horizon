using System.Threading;
using Horizon.Core;
using Horizon.Racing;
using Horizon.Vehicle;
using UnityEngine;

namespace Horizon.Game
{
    /// <summary>
    /// The engines of the two nearest rivals, one voice each where the player's own has six.
    ///
    /// <para>They come from where the cars are, so somebody alongside is heard before being seen, which is what
    /// this is for. Only in a race: on an ordinary drive the player's car is the only one with anything to say.</para>
    /// </summary>
    public sealed class RivalVoices : MonoBehaviour
    {
        private const int Voices = 2;
        private const float Reach = 75f;

        [Tooltip("At arm's length, against the player's own engine.")]
        [SerializeField] private float level = 0.34f;

        private readonly AudioSource[] sources = new AudioSource[Voices];
        private readonly RivalCar[] heard = new RivalCar[Voices];
        private readonly int[] heardBody = new int[Voices];
        private readonly float[] faded = new float[Voices];

        // One clip per kind of car, worked out the first time one of them is in a race.
        private readonly AudioClip[] clips = new AudioClip[32];
        private readonly EngineVoiceSpec[] specs = new EngineVoiceSpec[32];
        private Job job;
        private float nextLook;
        private RaceWorld world;

        private sealed class Job
        {
            public int Body;
            public EngineVoiceSpec Spec;
            public float[] Samples;
            public volatile bool Done;
        }

        /// <summary>How many are sounding. For the bench: no picture says so.</summary>
        public int Sounding { get; private set; }

        private void Awake()
        {
            for (int i = 0; i < Voices; i++)
            {
                var made = new GameObject("RivalVoice" + i);
                made.transform.SetParent(transform, false);
                AudioSource source = made.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = true;
                source.spatialBlend = 1f;
                source.rolloffMode = AudioRolloffMode.Logarithmic;
                source.minDistance = 6f;
                source.maxDistance = Reach * 1.5f;
                source.dopplerLevel = 0.5f;
                source.spread = 40f;
                source.priority = 160;
                source.volume = 0f;
                sources[i] = source;
                heardBody[i] = -1;
            }
        }

        private void OnDestroy()
        {
            for (int i = 0; i < clips.Length; i++)
            {
                if (clips[i] != null)
                {
                    Destroy(clips[i]);
                }
            }
        }

        private void Update()
        {
            TakeClip();
            RaceDirector race = RaceDirector.Current;
            bool on = race != null && race.Racing && Time.timeScale > 0f && AudioLevels.Vehicle > 0.001f;
            nextLook -= Time.unscaledDeltaTime;
            if (on && nextLook <= 0f)
            {
                nextLook = 0.25f;
                Choose(race);
            }

            Sounding = 0;
            for (int i = 0; i < Voices; i++)
            {
                Play(i, on);
            }
        }

        private void Choose(RaceDirector race)
        {
            if (world == null)
            {
                world = FindFirstObjectByType<RaceWorld>();
            }

            VehicleController own = PlayerVehicle.Current;
            if (world == null || own == null)
            {
                return;
            }

            Vector3 here = own.transform.position;
            for (int slot = 0; slot < Voices; slot++)
            {
                RivalCar best = null;
                float nearest = Reach * Reach;
                for (int i = 0; i < race.RivalsDriving; i++)
                {
                    RivalCar rival = world.Rival(i);
                    if (rival.OnRails || (slot > 0 && rival == heard[0]))
                    {
                        continue;
                    }

                    // Whoever is being listened to has to be passed by a good bit, or two abreast would flicker.
                    float d = (rival.transform.position - here).sqrMagnitude * (rival == heard[slot] ? 0.6f : 1f);
                    if (d < nearest)
                    {
                        nearest = d;
                        best = rival;
                    }

                    Ready(rival);
                }

                if (best != heard[slot])
                {
                    heard[slot] = best;
                    faded[slot] = 0f;
                }
            }
        }

        private void Ready(RivalCar rival)
        {
            int body = rival.Bodies.ActiveBody;
            if (job != null || body < 0 || body >= clips.Length || clips[body] != null)
            {
                return;
            }

            job = new Job { Body = body, Spec = EngineAudio.SpecOf(rival.Vehicle.Config) };
            ThreadPool.QueueUserWorkItem(Work, job);
        }

        private static void Work(object state)
        {
            var work = (Job)state;
            work.Samples = EngineSynth.Build(work.Spec, EngineSynth.Voice.Exhaust, true);
            work.Done = true;
        }

        private void TakeClip()
        {
            if (job == null || !job.Done)
            {
                return;
            }

            AudioClip clip = AudioClip.Create("Rival", EngineSynth.Length, 1, EngineSynth.SampleRate, false);
            clip.SetData(job.Samples, 0);
            clips[job.Body] = clip;
            specs[job.Body] = job.Spec;
            job = null;
        }

        private void Play(int slot, bool on)
        {
            AudioSource source = sources[slot];
            RivalCar rival = heard[slot];
            int body = rival != null && rival.isActiveAndEnabled && !rival.OnRails ? rival.Bodies.ActiveBody : -1;
            if (!on || body < 0 || clips[body] == null)
            {
                if (source.isPlaying)
                {
                    source.Stop();
                    heardBody[slot] = -1;
                }

                return;
            }

            if (heardBody[slot] != body)
            {
                heardBody[slot] = body;
                source.clip = clips[body];
                source.Play();
            }

            VehicleController car = rival.Vehicle;
            float span = Mathf.Max(1f, car.Config.RedlineRpm - car.Config.IdleRpm);
            float revs = Mathf.Clamp01((car.EngineRpm - car.Config.IdleRpm) / span);
            faded[slot] = Mathf.MoveTowards(faded[slot], 1f, Time.deltaTime * 4f);
            source.transform.position = rival.transform.position;
            source.pitch = EngineSynth.FiringAt(specs[body], revs) / EngineSynth.ClipFiring(specs[body], true);
            float work = 0.45f + 0.55f * rival.Driver.Throttle * (0.4f + 0.6f * revs);
            AudioLevels.SetVehicleVolume(source, level * faded[slot] * work * (car.IsShifting ? 0.5f : 1f));
            Sounding++;
        }
    }
}

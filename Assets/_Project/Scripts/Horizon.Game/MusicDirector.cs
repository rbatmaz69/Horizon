using System;
using System.Threading;
using Horizon.Atmosphere;
using Horizon.Career;
using Horizon.Music;
using Horizon.Vehicle;
using Horizon.World;
using UnityEngine;

namespace Horizon.Game
{
    /// <summary>
    /// Tells the music where the car is and what time it is, and gets what it plays to the speaker.
    ///
    /// <para><b>The notes are worked out while they are played</b>, on a thread of their own that keeps a few
    /// seconds ahead of the speaker. It costs no megabyte of app and a few per cent of one core; at nought on
    /// the slider it costs nothing.</para>
    ///
    /// <para><b>This is the one sound here that is not the car</b>, and the rules it lives by are what the wind
    /// and the birds were taken out for: it steps back while the engine is working, it stops between two
    /// tunes, and there is a slider that ends it.</para>
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class MusicDirector : MonoBehaviour
    {
        [Tooltip("How much of the music is left with the engine flat out.")]
        [Range(0f, 1f)] [SerializeField] private float underLoad = 0.55f;

        [Tooltip("The same in a race, where the music has a beat to keep.")]
        [Range(0f, 1f)] [SerializeField] private float underRace = 0.8f;

        [Tooltip("Seconds a new place has to last before its music comes.")]
        [SerializeField] private float settle = 6f;

        private const int Channels = 2;

        /// <summary>Four seconds of stereo, near enough. A power of two, so that wrapping is a mask.</summary>
        private const int RingSize = 1 << 18;

        private const int RingMask = RingSize - 1;
        private const int Chunk = 2048;

        /// <summary>Kept free in the ring, so that a race's tune can be begun while the old one is still in it.</summary>
        private const int Cushion = 1 << 16;

        private AudioSource source;
        private EngineAudio engine;
        private VehicleController vehicle;
        private TimeOfDayController clock;
        private MusicPlaces places;

        private MusicPlayer player;
        private readonly float[] ring = new float[RingSize];

        // One writes and the other reads, so neither needs a lock. They only ever grow, and wrap together.
        private int written;
        private int read;

        private Thread worker;
        private volatile bool working;
        private volatile bool wanted;

        /// <summary>Where the reader has to jump to when a race cuts in. What was rendered before is not played.</summary>
        private int jump;

        private int raceTune = -1;
        private volatile bool racing;

        private int tune = -1;
        private int nextTune = -1;
        private float nextFor;
        private float nextLook;
        private float level;
        private int hungry;

        /// <summary>What it was last told to play. Minus one before there is a world.</summary>
        public int Tune => tune;

        /// <summary>The race tune playing now, or -1.</summary>
        public int RaceTune => raceTune;

        public static MusicHour HourOf(float hour) =>
            hour < 5f || hour >= 21f ? MusicHour.Night
            : hour < 10f ? MusicHour.Morning
            : hour < 17f ? MusicHour.Day : MusicHour.Evening;

        /// <summary>How often the speaker asked for more than there was. Anything but nought is audible.</summary>
        public int Underruns => hungry;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.bypassListenerEffects = true;
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = 0f;

            // Music does not drive through tunnels.
            source.bypassReverbZones = true;
        }

        private void OnEnable()
        {
            player = new MusicPlayer((uint)Environment.TickCount);
            written = 0;
            read = 0;
            working = true;
            worker = new Thread(Work) { IsBackground = true, Name = "Horizon Music", Priority = System.Threading.ThreadPriority.BelowNormal };
            worker.Start();
        }

        private void OnDisable()
        {
            working = false;
            worker?.Join(500);
            worker = null;
            source.Stop();
            if (source.clip != null)
            {
                Destroy(source.clip);
                source.clip = null;
            }
        }

        private void Update()
        {
            float deltaTime = Mathf.Min(0.1f, Time.unscaledDeltaTime);
            bool on = PlayerChoices.MusicVolume > 0.001f;

            bool race = RaceDirector.IsRacing && PlayerChoices.RaceMusic;
            if (race != racing)
            {
                racing = race;
                nextLook = 0f;
                raceTune = -1;
            }

            nextLook -= deltaTime;
            if (nextLook <= 0f)
            {
                nextLook = 0.5f;
                Look();
            }

            wanted = on && tune >= 0;

            // Straight from the slider, which is dragged by ear. Only stepping back for the engine is slow.
            float back = engine != null && Time.timeScale > 0f
                ? Mathf.Lerp(1f, raceTune >= 0 ? underRace : underLoad, engine.Load) : 1f;
            level = Mathf.Lerp(level, back, 1f - Mathf.Exp(-0.9f * deltaTime));
            source.volume = PlayerChoices.MusicVolume * level * (raceTune >= 0 && !racing ? 0.55f : 1f);

            if (!wanted)
            {
                if (source.isPlaying)
                {
                    source.Pause();
                }
            }
            else if (!source.isPlaying && Volatile.Read(ref written) - Volatile.Read(ref read) >= RingSize / 4)
            {
                if (source.clip == null)
                {
                    source.clip = AudioClip.Create("Music", MusicPlayer.SampleRate * 4, Channels,
                        MusicPlayer.SampleRate, true, Read);
                }

                source.Play();
            }
        }

        private void Look()
        {
            if (vehicle == null)
            {
                vehicle = PlayerVehicle.Current;
                engine = vehicle != null ? vehicle.GetComponent<EngineAudio>() : null;
            }

            if (clock == null)
            {
                clock = FindFirstObjectByType<TimeOfDayController>();
            }

            if (places == null)
            {
                places = FindFirstObjectByType<MusicPlaces>();
            }

            if (vehicle == null || clock == null || places == null)
            {
                return;
            }

            if (PlayerChoices.RaceMusic && Fast(out int fast))
            {
                raceTune = fast;
                player.Ask((MusicPlace)fast, MusicHour.Day);
                tune = Mathf.Max(0, tune);
                return;
            }

            raceTune = -1;

            // The car and not the camera, which spends its time in the garage four kilometres down.
            int here = places.TuneAt(vehicle.transform.position, tune);
            if (here != nextTune)
            {
                nextTune = here;
                nextFor = 0f;
            }

            nextFor += 0.5f;
            if (tune < 0 || nextFor >= settle)
            {
                tune = nextTune;
            }

            if (tune >= 0)
            {
                player.Ask((MusicPlace)tune, HourOf(clock.TimeOfDayHours));
            }
        }

        /// <summary>
        /// The tune for a race, or for a meeting that is being driven past, where it comes out of somebody's boot.
        /// The same event has the same tune every time.
        /// </summary>
        private bool Fast(out int which)
        {
            which = raceTune;
            if (racing)
            {
                RaceDirector race = RaceDirector.Current;
                if (raceTune < 0 && race != null && race.Event != null)
                {
                    which = MusicTheme.FirstRace + TuneOf(race.Event);
                }

                return which >= 0;
            }

            FreeRoam roam = FreeRoam.Current;
            if (roam == null || roam.MeetingInEarshot < 0)
            {
                return false;
            }

            which = MusicTheme.FirstRace + roam.MeetingInEarshot % MusicTheme.RaceCount;
            return true;
        }

        private static int TuneOf(EventSpec spec)
        {
            // Bosses of the last chapter have the last tune to themselves.
            if (spec.Chapter >= 6 && spec.IsBoss)
            {
                return MusicTheme.RaceCount - 1;
            }

            int sum = spec.Chapter * 3;
            foreach (char c in spec.Id)
            {
                sum += c;
            }

            return sum % (MusicTheme.RaceCount - 1);
        }

        private void Work()
        {
            var chunk = new float[Chunk];
            int cutAt = 0;
            bool cutting = false;
            while (working)
            {
                if (wanted && racing && player.TakeCut())
                {
                    cutAt = written;
                    cutting = true;
                }

                // Half a second of it first, or it would begin in pieces.
                if (cutting && written - cutAt >= Cushion / 2)
                {
                    cutting = false;
                    Volatile.Write(ref jump, cutAt);
                }

                int filled = Volatile.Read(ref written) - Volatile.Read(ref read);
                if (!wanted || filled > RingSize - Chunk - (cutting ? 0 : Cushion))
                {
                    Thread.Sleep(30);
                    continue;
                }

                player.Render(chunk, 0, Chunk / Channels);
                int at = written;
                for (int i = 0; i < Chunk; i++)
                {
                    ring[(at + i) & RingMask] = chunk[i];
                }

                Volatile.Write(ref written, at + Chunk);
            }
        }

        /// <summary>Called by the audio thread. Silence where there is nothing yet.</summary>
        private void Read(float[] data)
        {
            int at = read;
            int to = Volatile.Read(ref jump);
            if (to - at > 0)
            {
                at = to;
            }

            int there = Math.Min(data.Length, Volatile.Read(ref written) - at);
            for (int i = 0; i < there; i++)
            {
                data[i] = ring[(at + i) & RingMask];
            }

            for (int i = there; i < data.Length; i++)
            {
                data[i] = 0f;
            }

            if (there < data.Length)
            {
                hungry++;
            }

            Volatile.Write(ref read, at + there);
        }
    }
}

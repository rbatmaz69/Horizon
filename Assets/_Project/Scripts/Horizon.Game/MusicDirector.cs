using System;
using System.Threading;
using Horizon.Atmosphere;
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

        [Tooltip("Seconds a new place has to last before its music comes.")]
        [SerializeField] private float settle = 6f;

        private const int Channels = 2;

        /// <summary>Four seconds of stereo, near enough. A power of two, so that wrapping is a mask.</summary>
        private const int RingSize = 1 << 18;

        private const int RingMask = RingSize - 1;
        private const int Chunk = 2048;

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

        private int tune = -1;
        private int nextTune = -1;
        private float nextFor;
        private float nextLook;
        private float level;
        private int hungry;

        /// <summary>What it was last told to play. Minus one before there is a world.</summary>
        public int Tune => tune;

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

            nextLook -= deltaTime;
            if (nextLook <= 0f)
            {
                nextLook = 0.5f;
                Look();
            }

            wanted = on && tune >= 0;

            // Straight from the slider, which is dragged by ear. Only stepping back for the engine is slow.
            float back = engine != null && Time.timeScale > 0f ? Mathf.Lerp(1f, underLoad, engine.Load) : 1f;
            level = Mathf.Lerp(level, back, 1f - Mathf.Exp(-0.9f * deltaTime));
            source.volume = PlayerChoices.MusicVolume * level;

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
                vehicle = FindFirstObjectByType<VehicleController>();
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

        private void Work()
        {
            var chunk = new float[Chunk];
            while (working)
            {
                int filled = Volatile.Read(ref written) - Volatile.Read(ref read);
                if (!wanted || filled > RingSize - Chunk)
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

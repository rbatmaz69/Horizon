using Horizon.Core;
using UnityEngine;

namespace Horizon.Vehicle
{
    /// <summary>
    /// The indicators and the horn: what they are doing, and what they sound like.
    ///
    /// <para>An indicator goes off by itself once the car has turned that way and come straight again, which is
    /// what the stalk of a real one does. Read off the car's own heading and not off the steering, so it is the
    /// same with a thumb, a tilt and a stick.</para>
    /// </summary>
    public sealed class VehicleSignals : MonoBehaviour
    {
        private const int SampleRate = 44100;
        private const float BlinksPerSecond = 1.45f;
        private const float TurnedDegrees = 24f;
        private const float StraightDegreesPerSecond = 5f;
        private const float ForgottenAfterMetres = 400f;

        [SerializeField] private AudioSource tickSource;
        [SerializeField] private AudioSource hornSource;
        [SerializeField] private float tickVolume = 0.16f;
        [SerializeField] private float hornVolume = 0.42f;

        private VehicleController controller;
        private AudioClip tick;
        private AudioClip tock;
        private float phase;
        private float turned;
        private float driven;
        private float heading;
        private float hornLevel;

        /// <summary>-1 for left, 1 for right and 0 for neither.</summary>
        public int Indicating { get; private set; }

        /// <summary>Whether the lamp of the side that is indicating is lit at this moment.</summary>
        public bool Lit { get; private set; }

        /// <summary>Held down by whoever is driving.</summary>
        public bool Horn { get; set; }

        /// <summary>Switches one side on, or off again if it was on.</summary>
        public void Indicate(int side)
        {
            Indicating = side == Indicating ? 0 : side;
            phase = 0f;
            turned = 0f;
            driven = 0f;
            heading = transform.eulerAngles.y;
            Lit = false;
        }

        private void Awake()
        {
            controller = GetComponent<VehicleController>();
            tick = Click("SignalTick", 2300f);
            tock = Click("SignalTock", 1750f);

            if (hornSource != null)
            {
                hornSource.clip = HornClip();
                hornSource.loop = true;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            Blink(dt);
            Sound(dt);
        }

        private void Blink(float dt)
        {
            if (Indicating == 0 || dt <= 0f)
            {
                Lit = Indicating != 0 && Lit;
                return;
            }

            float now = transform.eulerAngles.y;
            float step = Mathf.DeltaAngle(heading, now);
            heading = now;
            turned += step * Indicating;
            driven += controller != null ? Mathf.Abs(controller.SpeedKmh) / 3.6f * dt : 0f;

            if ((turned > TurnedDegrees && step * Indicating / dt < StraightDegreesPerSecond)
                || driven > ForgottenAfterMetres)
            {
                Indicate(Indicating);
                return;
            }

            phase += dt * BlinksPerSecond;
            bool lit = Mathf.Repeat(phase, 1f) < 0.5f;
            if (lit != Lit)
            {
                Lit = lit;
                AudioLevels.PlayVehicleOneShot(tickSource, lit ? tick : tock, tickVolume);
            }
        }

        private void Sound(float dt)
        {
            if (hornSource == null)
            {
                return;
            }

            hornLevel = Mathf.MoveTowards(hornLevel, Horn && dt > 0f ? 1f : 0f, Time.unscaledDeltaTime * 22f);
            if (hornLevel > 0f && !hornSource.isPlaying)
            {
                // A small car has a small horn.
                float mass = controller != null && controller.Config != null ? controller.Config.Mass : 1400f;
                hornSource.pitch = Mathf.Lerp(1.22f, 0.72f, Mathf.InverseLerp(900f, 2400f, mass));
                hornSource.Play();
            }
            else if (hornLevel <= 0f && hornSource.isPlaying)
            {
                hornSource.Stop();
            }

            AudioLevels.SetVehicleVolume(hornSource, hornLevel * hornVolume);
        }

        private static AudioClip Click(string name, float pitch)
        {
            var samples = new float[(int)(SampleRate * 0.03f)];
            var random = new System.Random(5);
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)SampleRate;
                float body = Mathf.Sin(2f * Mathf.PI * pitch * t) * Mathf.Exp(-t * 260f);
                float edge = (float)(random.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 900f);
                float end = Mathf.Clamp01((samples.Length - i) / 200f);
                samples[i] = (body * 0.7f + edge * 0.5f) * end;
            }

            return Make(name, samples);
        }

        /// <summary>Two reeds a third apart. Whole numbers of cycles in half a second, so the loop closes.</summary>
        private static AudioClip HornClip()
        {
            var samples = new float[SampleRate / 2];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)SampleRate;
                float sum = 0f;
                for (int k = 1; k <= 9; k++)
                {
                    // A diaphragm hitting its stop: strong in the middle of the row, where a phone can play it.
                    float share = k == 1 ? 0.7f : k <= 5 ? 1f / Mathf.Sqrt(k) : 0.8f / k;
                    sum += share * (Mathf.Sin(2f * Mathf.PI * 400f * k * t)
                                    + 0.9f * Mathf.Sin(2f * Mathf.PI * 500f * k * t + k));
                }

                samples[i] = (float)System.Math.Tanh(sum * 0.42f) * 0.8f;
            }

            return Make("Horn", samples);
        }

        private static AudioClip Make(string name, float[] samples)
        {
            AudioClip clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}

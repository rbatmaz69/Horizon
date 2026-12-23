using System;

namespace Horizon.Vehicle
{
    /// <summary>
    /// Everything about an engine that its sound is built from, copied off the config so that the
    /// synthesis can run on a thread that may not touch a Unity object.
    /// </summary>
    public struct EngineVoiceSpec
    {
        /// <summary>How often it fires at idle and at the redline, as it is heard.</summary>
        public float IdleHz;

        public float RedlineHz;
        public int Cylinders;
        public FiringLayout Layout;
        public float PitchHz;
        public float ClatterHz;
        public float Ring;
        public float Rasp;
        public float Boom;
        public float Noise;
        public float Drive;
        public float IntakeHz;
        public float IntakeLevel;
    }

    /// <summary>
    /// Firing pulses down one or two pipes, and the engine breathing in at the other end.
    ///
    /// <para><b>Pulses through resonators and not a stack of harmonics</b>, because a stack is what an
    /// engine's spectrum looks like and this is how it is made. The rumble of a cross-plane V8 comes out of
    /// its crank angles; nothing here sets it.</para>
    ///
    /// <para><b>Every voice is built twice, for low revs and for high.</b> A clip played faster moves its
    /// whole spectrum up, the pipe included, and a pipe does not get shorter when the engine turns faster:
    /// that slide is what made a revving car sound like a sped-up recording of one. Each clip is true at the
    /// revs it is for, where it is played at a pitch of one, and <c>EngineAudio</c> crossfades the pair.</para>
    ///
    /// <para><b>The loop closes because it is filtered round a circle.</b> No two firings are alike, which a
    /// single repeated cycle cannot give; the filters are run in over the end of the same buffer, so its
    /// first sample follows its last.</para>
    ///
    /// <para>No Unity type is used here on purpose: it runs off the main thread, and it can be measured
    /// without an editor.</para>
    /// </summary>
    public static class EngineSynth
    {
        public const int SampleRate = 44100;

        /// <summary>Two seconds, so a repeat is not a rhythm.</summary>
        public const int Length = SampleRate * 2;

        public enum Voice
        {
            /// <summary>The engine cruising or trailing.</summary>
            OffLoad,

            /// <summary>The engine being worked: rougher, and drawing breath.</summary>
            OnLoad,

            /// <summary>The pipe on its own.</summary>
            Exhaust,
        }

        /// <summary>Where along the revs, 0 to 1, the low and the high clip are true.</summary>
        private const float LowAnchor = 0.18f;

        private const float HighAnchor = 0.80f;

        /// <summary>How often the engine is heard to fire at these revs.</summary>
        public static float FiringAt(in EngineVoiceSpec spec, float revs) =>
            spec.IdleHz + (spec.RedlineHz - spec.IdleHz) * revs;

        /// <summary>
        /// How often a clip fires, played as it is. A whole number of cycles in it, so that it closes.
        /// </summary>
        public static float ClipFiring(in EngineVoiceSpec spec, bool high) =>
            Cycles(spec, high) * spec.Cylinders * 0.5f * SampleRate / Length;

        private static int Cycles(in EngineVoiceSpec spec, bool high)
        {
            float firing = FiringAt(spec, high ? HighAnchor : LowAnchor);
            return Math.Max(1, (int)Math.Round(firing / (spec.Cylinders * 0.5f) * Length / SampleRate));
        }

        /// <summary>How much of the high clip is heard at these revs.</summary>
        public static float HighShare(float revs)
        {
            float t = Math.Min(1f, Math.Max(0f, (revs - LowAnchor) / (HighAnchor - LowAnchor)));
            return t * t * (3f - 2f * t);
        }

        public static float[] Build(in EngineVoiceSpec spec, Voice voice, bool high)
        {
            float[][] banks = BanksFor(spec.Layout, spec.Cylinders);
            int cycles = Cycles(spec, high);

            float noise = spec.Noise * (voice == Voice.Exhaust ? 0.55f : voice == Voice.OnLoad ? 1.5f : 1f);
            float drive = spec.Drive * (voice == Voice.OnLoad ? 1.6f : voice == Voice.Exhaust ? 2f : 0.6f);

            uint state = 0x9E3779B9u + (uint)voice * 7919u;
            var samples = new float[Length];
            var breath = new float[Length];

            for (int bank = 0; bank < banks.Length; bank++)
            {
                float[] firings = BuildFirings(banks[bank], cycles, noise, breath, ref state);

                // Two pipes are never quite the same length, and that is what lets the banks beat.
                AddPipe(samples, firings, spec, voice, high, bank == 0 ? 1f : 1.035f);
            }

            if (voice != Voice.Exhaust && spec.IntakeLevel > 0f)
            {
                AddIntake(samples, breath, spec, voice);
            }

            Normalize(samples, 1f);
            for (int i = 0; i < samples.Length; i++)
            {
                samples[i] = samples[i] / (1f + Math.Abs(samples[i] * drive));
            }

            RemoveOffset(samples);
            Balance(samples);
            return samples;
        }

        private static float[][] BanksFor(FiringLayout layout, int cylinders)
        {
            switch (layout)
            {
                case FiringLayout.CrossPlaneV8:
                    return new[] { new[] { 0f, 270f, 450f, 540f }, new[] { 90f, 180f, 360f, 630f } };

                case FiringLayout.FlatPlaneV8:
                    return new[] { new[] { 0f, 180f, 360f, 540f }, new[] { 90f, 270f, 450f, 630f } };

                default:
                    var inline = new float[cylinders];
                    for (int i = 0; i < cylinders; i++)
                    {
                        inline[i] = i * 720f / cylinders;
                    }

                    return new[] { inline };
            }
        }

        /// <summary>
        /// One bank's bursts over the whole clip.
        ///
        /// <para>What a cylinder is worth is drawn once and kept; what one firing differs by is a third of
        /// that. More of it smears the firing order: an inline six then rumbles like a V8.</para>
        /// </summary>
        private static float[] BuildFirings(
            float[] angles, int cycles, float noise, float[] breath, ref uint state)
        {
            var line = new float[Length];
            double period = Length / (double)cycles;

            // A burst lasts as long as it lasts, whatever the revs.
            int width = Math.Max(8, (int)Math.Round(SampleRate * 0.0014f));

            var worth = new float[angles.Length];
            for (int c = 0; c < angles.Length; c++)
            {
                worth[c] = 0.97f + 0.06f * Next(ref state);
            }

            for (int cycle = 0; cycle < cycles; cycle++)
            {
                for (int c = 0; c < angles.Length; c++)
                {
                    float gain = worth[c] * (0.99f + 0.02f * Next(ref state));
                    int at = (int)Math.Round((cycle + angles[c] / 720.0) * period);
                    float rough = 0f;

                    for (int k = 0; k < width; k++)
                    {
                        float shape = 0.5f - 0.5f * (float)Math.Cos(2.0 * Math.PI * k / width);
                        rough += (Next(ref state) * 2f - 1f - rough) * 0.35f;
                        line[(at + k) % Length] += shape * gain * (1f + rough * noise);
                    }

                    // The intake stroke, a half turn after the bang and as long as a quarter of the cycle.
                    int gulp = Math.Max(8, (int)(period * 0.25));
                    int from = at + (int)(period * 0.5);
                    for (int k = 0; k < gulp; k++)
                    {
                        float shape = (float)Math.Sin(Math.PI * k / gulp);
                        breath[(from + k) % Length] += shape * shape;
                    }
                }
            }

            return line;
        }

        private static void AddPipe(
            float[] samples, float[] firings, in EngineVoiceSpec spec, Voice voice, bool high, float detune)
        {
            // Hot gas carries sound faster, so the pipe does sing a little higher when it is worked hard.
            float warm = high ? 1.25f : 1f;
            float pitch = spec.PitchHz * detune * warm;
            float clatter = spec.ClatterHz * detune * warm;
            float rasp = spec.Rasp;

            // In cycles of each resonance's own frequency. A fixed time instead leaves a low pipe dead
            // before its first swing.
            float q = Lerp(2.5f, 10f, spec.Ring);
            bool pipe = voice == Voice.Exhaust;

            // The first sits on the firing order, which is the engine, and moves with the revs like it.
            AddLane(samples, firings, ClipFiring(spec, high) * (detune > 1f ? 1.01f : 1f), q * 1.2f, spec.Boom * (pipe ? 1.15f : 1f));
            AddLane(samples, firings, pitch, q, Lerp(1.00f, 0.72f, rasp));
            AddLane(samples, firings, pitch * 2.5f, q * 0.35f, Lerp(0.48f, 0.70f, rasp) * (pipe ? 0.75f : 1.5f));

            if (!pipe)
            {
                AddLane(samples, firings, clatter, q * 0.18f, Lerp(0.20f, 0.50f, rasp)
                    * (voice == Voice.OnLoad && high ? 2.1f : 1.5f));
            }
        }

        /// <summary>
        /// Air through the intake: noise let through as each cylinder draws, in the airbox's own note.
        ///
        /// <para>It pulses with the firing and goes with the load, which is what keeps it from being the
        /// speed-driven whoosh this project has already deleted.</para>
        /// </summary>
        private static void AddIntake(
            float[] samples, float[] breath, in EngineVoiceSpec spec, Voice voice)
        {
            uint state = 0x2C1B3C6Du;
            var air = new float[Length];
            float low = 0f;

            for (int i = 0; i < Length; i++)
            {
                low += (Next(ref state) * 2f - 1f - low) * 0.30f;
                air[i] = breath[i] * (low + 0.35f);
            }

            float level = spec.IntakeLevel * (voice == Voice.OnLoad ? 1f : 0.22f);
            AddLane(samples, air, spec.IntakeHz, 2.2f, level);
            AddLane(samples, air, spec.IntakeHz * 2.7f, 1.6f, level * 0.45f);
        }

        /// <summary>
        /// One resonance, brought to its level by its own energy and not by its peak: at equal Q a low narrow
        /// one is many times louder than a high broad one, and the levels would be labels.
        /// </summary>
        private static void AddLane(float[] samples, float[] source, float hz, float q, float gain)
        {
            if (gain <= 0f)
            {
                return;
            }

            float at = Math.Min(SampleRate * 0.45f, Math.Max(18f, hz));
            float r = 1f - at / Math.Max(0.5f, q) / SampleRate;
            float a1 = -2f * r * (float)Math.Cos(2.0 * Math.PI * at / SampleRate);
            float a2 = r * r;
            float y1 = 0f;
            float y2 = 0f;

            var heard = new float[Length];
            int runIn = SampleRate;
            for (int i = -runIn; i < Length; i++)
            {
                float y = source[i < 0 ? i + Length : i] - a1 * y1 - a2 * y2;
                y2 = y1;
                y1 = y;

                if (i >= 0)
                {
                    heard[i] = y;
                }
            }

            // Every burst pushes the same way, and that standing push would be counted as loudness here and
            // squash one half of the wave in the shaping afterwards.
            RemoveOffset(heard);
            double energy = 0.0;
            for (int i = 0; i < Length; i++)
            {
                energy += heard[i] * (double)heard[i];
            }

            float scale = gain / (float)Math.Max(1e-9, Math.Sqrt(energy / Length));
            for (int i = 0; i < Length; i++)
            {
                samples[i] += heard[i] * scale;
            }
        }

        private static void RemoveOffset(float[] samples)
        {
            double sum = 0.0;
            for (int i = 0; i < samples.Length; i++)
            {
                sum += samples[i];
            }

            float mean = (float)(sum / samples.Length);
            for (int i = 0; i < samples.Length; i++)
            {
                samples[i] -= mean;
            }
        }

        /// <summary>To one loudness and not to one peak, or the crossfades would be a swell.</summary>
        private static void Balance(float[] samples)
        {
            const float loudness = 0.30f;
            double energy = 0.0;
            float loudest = 1e-6f;
            for (int i = 0; i < samples.Length; i++)
            {
                energy += samples[i] * (double)samples[i];
                loudest = Math.Max(loudest, Math.Abs(samples[i]));
            }

            float scale = loudness / (float)Math.Max(1e-6, Math.Sqrt(energy / samples.Length));
            Normalize(samples, Math.Min(0.97f, scale * loudest));
        }

        private static void Normalize(float[] samples, float peak)
        {
            float loudest = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                loudest = Math.Max(loudest, Math.Abs(samples[i]));
            }

            if (loudest <= 0.0001f)
            {
                return;
            }

            for (int i = 0; i < samples.Length; i++)
            {
                samples[i] *= peak / loudest;
            }
        }

        private static float Lerp(float a, float b, float t) => a + (b - a) * t;

        private static float Next(ref uint state)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return state / (float)uint.MaxValue;
        }
    }
}

using System;

namespace Horizon.Music
{
    /// <summary>
    /// The instruments and the room they stand in. A fixed number of voices, nothing allocated once built.
    /// </summary>
    internal sealed class MusicVoices
    {
        private const int VoiceCount = 48;
        private const int StringLength = 1024;
        private const int TableSize = 2048;
        private const int TableMask = TableSize - 1;

        private readonly float rate;
        private readonly Voice[] voices = new Voice[VoiceCount];
        private readonly float[] sine = new float[TableSize];
        private readonly float[] warm = new float[TableSize];
        private readonly float[] bright = new float[TableSize];
        private readonly Room room;
        private uint noise = 0x6D2B79F5u;

        /// <summary>The kick pushes the chords and the bass out of its way, and they swell back. That is the pulse.</summary>
        private float ducked = 1f;

        public MusicVoices(int sampleRate)
        {
            rate = sampleRate;
            room = new Room(sampleRate);

            for (int i = 0; i < VoiceCount; i++)
            {
                voices[i].String = new float[StringLength];
            }

            for (int i = 0; i < TableSize; i++)
            {
                double at = 2.0 * Math.PI * i / TableSize;
                sine[i] = (float)Math.Sin(at);
                for (int n = 1; n <= 10; n++)
                {
                    float part = (float)Math.Sin(at * n);
                    warm[i] += part / (n * n) * 0.8f;
                    bright[i] += part / n * 0.55f * (float)Math.Exp(-n * 0.12);
                }
            }
        }

        private struct Voice
        {
            public bool Live;
            public Instrument Kind;
            public float Hz;
            public float Level;
            public float Left;
            public float Right;
            public float Wet;

            /// <summary>Samples until it starts, then samples played.</summary>
            public int Delay;
            public int Age;
            public int Held;

            public float Envelope;
            public float Attack;
            public float Release;
            public float Decay;
            public float Phase;
            public float Phase2;
            public float Step;
            public float Step2;
            public float Bend;
            public float Low;
            public float Low2;
            public float Cut;

            public float[] String;
            public float Period;
            public int Write;
            public float Damp;
            public float Loss;
        }

        public void Silence()
        {
            for (int i = 0; i < VoiceCount; i++)
            {
                voices[i].Live = false;
            }

            room.Clear();
            ducked = 1f;
        }

        public void Start(Instrument kind, float midi, float level, float pan, int delay, int held)
        {
            int slot = 0;
            float weakest = float.MaxValue;
            for (int i = 0; i < VoiceCount; i++)
            {
                if (!voices[i].Live)
                {
                    slot = i;
                    break;
                }

                float weight = voices[i].Envelope * voices[i].Level + (voices[i].Delay > 0 ? 10f : 0f);
                if (weight < weakest)
                {
                    weakest = weight;
                    slot = i;
                }
            }

            ref Voice v = ref voices[slot];
            float[] line = v.String;
            v = default;
            v.String = line;
            v.Live = true;
            v.Kind = kind;
            v.Hz = 440f * (float)Math.Pow(2.0, (midi - 69f) / 12.0);
            v.Step = v.Hz / rate * TableSize;
            v.Delay = Math.Max(0, delay);
            v.Held = Math.Max(1, held);
            v.Phase = Next() * TableSize;
            float angle = (0.5f + pan * 0.5f) * (float)Math.PI * 0.5f;
            v.Left = (float)Math.Cos(angle);
            v.Right = (float)Math.Sin(angle);
            v.Wet = 0.30f;

            // Low notes ring for longer than high ones, on everything that is struck or plucked.
            float ring = (float)Math.Pow(2.0, (60f - midi) / 24.0);

            switch (kind)
            {
                case Instrument.Pad:
                    Swell(ref v, 1.6f, 2.4f);
                    v.Step2 = v.Step * 1.0035f;
                    v.Cut = Pole(1100f);
                    v.Level = level * 0.10f;
                    v.Step *= 0.99825f;
                    v.Wet = 0.55f;
                    break;
                case Instrument.Horn:
                    Swell(ref v, 0.22f, 0.7f);
                    v.Step2 = v.Step * 1.002f;
                    v.Cut = Pole(900f);
                    v.Level = level * 0.30f;
                    v.Wet = 0.50f;
                    break;
                case Instrument.Flute:
                    Swell(ref v, 0.09f, 0.28f);
                    v.Cut = Pole(v.Hz * 1.5f);
                    v.Level = level * 0.26f;
                    v.Wet = 0.50f;
                    break;
                case Instrument.Synth:
                    Swell(ref v, 0.012f, 0.35f);
                    v.Decay = Falling(0.55f * ring);
                    v.Step2 = v.Step * 1.004f;
                    v.Cut = Pole(3000f);
                    v.Level = level * 0.30f;
                    break;
                case Instrument.Bass:
                    Swell(ref v, 0.03f, 0.25f);
                    v.Decay = Falling(2.2f);
                    v.Level = level * 0.20f;
                    v.Wet = 0.06f;
                    break;
                case Instrument.Piano:
                    Swell(ref v, 0.004f, 0.45f);
                    v.Decay = Falling(1.7f * ring);
                    v.Step2 = v.Step * 1.0009f;
                    v.Cut = Pole(700f + v.Hz * 2.2f);
                    v.Level = level * 0.42f;
                    break;
                case Instrument.ElectricPiano:
                    Swell(ref v, 0.003f, 0.35f);
                    v.Decay = Falling(1.5f * ring);
                    v.Bend = Falling(0.35f);
                    v.Step2 = v.Step * 14f;
                    v.Level = level * 0.36f;
                    break;
                case Instrument.Bell:
                    Swell(ref v, 0.002f, 1.6f);
                    v.Decay = Falling(1.8f * ring);
                    v.Bend = Falling(0.5f);
                    v.Step2 = v.Step * 2.756f;
                    v.Level = level * 0.24f;
                    v.Wet = 0.55f;
                    break;
                case Instrument.Thump:
                    Swell(ref v, 0.004f, 0.1f);
                    v.Decay = Falling(0.11f);
                    v.Level = level * 0.40f;
                    v.Wet = 0.05f;
                    break;
                case Instrument.Brush:
                    Swell(ref v, 0.006f, 0.05f);
                    v.Decay = Falling(0.045f);
                    v.Level = level * 0.07f;
                    v.Wet = 0.25f;
                    break;
                case Instrument.Kick:
                    Swell(ref v, 0.001f, 0.1f);
                    v.Decay = Falling(0.15f);
                    v.Level = level * 0.62f;
                    v.Wet = 0f;
                    v.Phase = 0f;
                    break;
                case Instrument.Snare:
                    Swell(ref v, 0.001f, 0.1f);
                    v.Decay = Falling(0.085f);
                    v.Level = level * 0.52f;
                    v.Wet = 0.14f;
                    break;
                case Instrument.Hat:
                case Instrument.OpenHat:
                    Swell(ref v, 0.001f, 0.05f);
                    v.Decay = Falling(kind == Instrument.Hat ? 0.022f : 0.10f);
                    v.Level = level * 0.18f;
                    v.Wet = 0.03f;
                    break;
                case Instrument.Growl:
                    Swell(ref v, 0.004f, 0.06f);
                    v.Decay = Falling(0.34f);
                    v.Step2 = v.Step * 1.006f;
                    v.Cut = Pole(1500f);
                    v.Level = level * 0.34f;
                    v.Wet = 0.02f;
                    break;
                case Instrument.Saw:
                    Swell(ref v, 0.010f, 0.22f);
                    v.Decay = Falling(1.6f);
                    v.Step2 = v.Step * 1.007f;
                    v.Cut = Pole(4200f);
                    v.Level = level * 0.28f;
                    v.Wet = 0.24f;
                    break;
                default:
                    Pluck(ref v, kind, level, ring);
                    break;
            }
        }

        private void Swell(ref Voice v, float attack, float release)
        {
            v.Attack = 1f / (attack * rate);
            v.Release = Falling(release * 0.35f);
            v.Decay = 1f;
        }

        /// <summary>What to multiply by each sample for a fall to 1/e in this long.</summary>
        private float Falling(float seconds) => (float)Math.Exp(-1.0 / (Math.Max(0.005f, seconds) * rate));

        private float Pole(float hz) => 1f - (float)Math.Exp(-2.0 * Math.PI * Math.Min(hz, rate * 0.4f) / rate);

        /// <summary>
        /// A string: a burst of noise going round a loop as long as the note, losing its top on every lap.
        /// </summary>
        private void Pluck(ref Voice v, Instrument kind, float level, float ring)
        {
            float softness;
            float seconds;
            switch (kind)
            {
                case Instrument.Saz:
                    softness = 0.62f;
                    seconds = 1.5f;
                    v.Level = level * 0.40f;
                    v.Damp = 0.22f;
                    break;
                case Instrument.Koto:
                    softness = 0.50f;
                    seconds = 1.8f;
                    v.Level = level * 0.48f;
                    v.Damp = 0.24f;
                    break;
                case Instrument.Harp:
                    softness = 0.26f;
                    seconds = 2.6f;
                    v.Level = level * 0.50f;
                    v.Damp = 0.30f;
                    v.Wet = 0.45f;
                    break;
                default:
                    softness = 0.30f;
                    seconds = 1.6f;
                    v.Level = level * 0.52f;
                    v.Damp = 0.40f;
                    break;
            }

            v.Attack = 1f / (0.001f * rate);
            v.Release = Falling(kind == Instrument.Nylon ? 0.30f : 0.7f);
            v.Decay = 1f;

            // The averaging in the loop is itself a delay, and leaving it out plays every note flat.
            v.Period = rate / v.Hz - v.Damp / (1f - v.Damp);
            int length = Math.Min(StringLength - 2, (int)v.Period + 2);
            v.Loss = (float)Math.Pow(0.001, 1.0 / (v.Hz * seconds * 2.2f * ring));

            float smooth = 0f;
            float mean = 0f;
            float loud = 1e-6f;
            for (int i = 0; i < StringLength; i++)
            {
                smooth += (Next() * 2f - 1f - smooth) * softness;
                v.String[i] = i < length ? smooth : 0f;
                if (i < length)
                {
                    mean += smooth;
                }
            }

            mean /= length;
            for (int i = 0; i < length; i++)
            {
                v.String[i] -= mean;
                loud += v.String[i] * v.String[i];
            }

            // By its energy, or two notes on one string are as loud as the dice say.
            float scale = 0.42f / (float)Math.Sqrt(loud / length);
            for (int i = 0; i < length; i++)
            {
                v.String[i] *= scale;
            }

            v.Write = length;
        }

        /// <summary>Adds everything sounding into interleaved stereo, over what the buffer holds.</summary>
        public void Render(float[] buffer, int offset, int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                float left = 0f;
                float right = 0f;
                float sendLeft = 0f;
                float sendRight = 0f;
                ducked += (1f - ducked) * 0.00028f;

                for (int n = 0; n < VoiceCount; n++)
                {
                    if (!voices[n].Live)
                    {
                        continue;
                    }

                    ref Voice v = ref voices[n];
                    if (v.Delay > 0)
                    {
                        v.Delay--;
                        continue;
                    }

                    float dry = Step(ref v) * v.Envelope * v.Level;
                    if (v.Kind == Instrument.Kick)
                    {
                        ducked = v.Age == 0 ? Math.Min(ducked, 1f - 0.62f * Math.Min(1f, v.Level / 0.55f)) : ducked;
                    }
                    else if (v.Kind == Instrument.Pad || v.Kind == Instrument.Synth || v.Kind == Instrument.Growl)
                    {
                        dry *= ducked;
                    }

                    float l = dry * v.Left;
                    float r = dry * v.Right;
                    left += l;
                    right += r;
                    sendLeft += l * v.Wet;
                    sendRight += r * v.Wet;

                    v.Age++;
                    if (v.Age * v.Attack < 1f)
                    {
                        float rise = v.Age * v.Attack;
                        v.Envelope = rise * rise * (3f - 2f * rise);
                    }
                    else
                    {
                        v.Envelope *= v.Age < v.Held ? v.Decay : v.Release * v.Decay;
                        if (v.Envelope < 0.0004f)
                        {
                            v.Live = false;
                        }
                    }
                }

                room.Step(sendLeft, sendRight, out float wetLeft, out float wetRight);
                buffer[offset + i * 2] = left + wetLeft;
                buffer[offset + i * 2 + 1] = right + wetRight;
            }
        }

        private float Step(ref Voice v)
        {
            switch (v.Kind)
            {
                case Instrument.Pad:
                case Instrument.Horn:
                {
                    float raw = Read(warm, ref v.Phase, v.Step) + Read(warm, ref v.Phase2, v.Step2);
                    v.Low += (raw - v.Low) * v.Cut;
                    return v.Low * 0.6f;
                }

                case Instrument.Synth:
                {
                    float raw = Read(bright, ref v.Phase, v.Step) + Read(bright, ref v.Phase2, v.Step2);
                    float cut = v.Cut * (0.25f + 0.75f * v.Envelope);
                    v.Low += (raw - v.Low) * cut;
                    v.Low2 += (v.Low - v.Low2) * cut;
                    return v.Low2 * 0.8f;
                }

                case Instrument.Flute:
                {
                    // The vibrato comes in once the note is standing, as a player's does.
                    float seconds = v.Age / rate;
                    float sway = Math.Min(1f, Math.Max(0f, (seconds - 0.35f) * 2f));
                    float shake = sine[(int)(seconds * 5.1f * TableSize) & TableMask] * sway;
                    float tone = Read(sine, ref v.Phase, v.Step * (1f + shake * 0.0045f));
                    float second = sine[(int)(v.Phase * 2f) & TableMask];
                    v.Low += (Next() * 2f - 1f - v.Low) * v.Cut;
                    v.Low2 += (v.Low - v.Low2) * v.Cut;
                    return tone * (0.85f + shake * 0.08f) + second * 0.13f + (v.Low - v.Low2) * 0.10f;
                }

                case Instrument.Bass:
                {
                    float tone = Read(sine, ref v.Phase, v.Step);
                    float second = sine[(int)(v.Phase * 2f) & TableMask];
                    float third = sine[(int)(v.Phase * 3f) & TableMask];
                    return tone + second * 0.35f + third * 0.12f;
                }

                case Instrument.Piano:
                {
                    // Felt over the hammers: the top is gone almost at once.
                    float raw = Read(bright, ref v.Phase, v.Step) + Read(bright, ref v.Phase2, v.Step2);
                    float cut = v.Cut * (0.12f + 0.88f * v.Envelope * v.Envelope);
                    v.Low += (raw - v.Low) * cut;
                    v.Low2 += (v.Low - v.Low2) * cut;
                    return v.Low2 * 0.62f;
                }

                case Instrument.ElectricPiano:
                {
                    float struck = v.Age == 0 ? 1f : v.Low * v.Bend;
                    v.Low = struck;
                    float tine = Read(sine, ref v.Phase2, v.Step2) * struck * struck * 0.05f;
                    v.Phase = Wrap(v.Phase + v.Step);
                    float push = sine[(int)v.Phase & TableMask] * (0.25f + 0.9f * struck) * (TableSize / 6.2832f);
                    return sine[(int)(v.Phase + push + TableSize * 4) & TableMask] * 0.85f + tine;
                }

                case Instrument.Bell:
                {
                    float struck = v.Age == 0 ? 1f : v.Low * v.Bend;
                    v.Low = struck;
                    float tone = Read(sine, ref v.Phase, v.Step);
                    float high = Read(sine, ref v.Phase2, v.Step2);
                    return tone * 0.8f + high * 0.32f * struck + sine[(int)(v.Phase * 2f) & TableMask] * 0.10f * struck;
                }

                case Instrument.Thump:
                {
                    float hz = 52f + 60f * (float)Math.Exp(-v.Age / (0.02f * rate));
                    return Read(sine, ref v.Phase, hz / rate * TableSize) * Math.Min(1f, v.Age * 0.01f);
                }

                case Instrument.Kick:
                {
                    // Two octaves of fall and a click: the click and the fall are all a phone can play of it.
                    float seconds = v.Age / rate;
                    float hz = 48f + 210f * (float)Math.Exp(-seconds / 0.022f);
                    float body = Read(sine, ref v.Phase, hz / rate * TableSize);
                    body = Math.Max(-0.8f, Math.Min(0.8f, body * 1.5f));
                    return body + (Next() - 0.5f) * (float)Math.Exp(-seconds / 0.0025f);
                }

                case Instrument.Snare:
                {
                    float white = Next() * 2f - 1f;
                    v.Low += (white - v.Low) * 0.18f;
                    float skin = sine[(int)(v.Age / rate * 188f * TableSize) & TableMask];
                    return (white - v.Low) * 0.62f + skin * (float)Math.Exp(-v.Age / (0.05f * rate)) * 0.8f;
                }

                case Instrument.Hat:
                case Instrument.OpenHat:
                {
                    float white = Next() * 2f - 1f;
                    v.Low += (white - v.Low) * 0.72f;
                    v.Low2 += (white - v.Low - v.Low2) * 0.35f;
                    return (white - v.Low - v.Low2) * 1.6f;
                }

                case Instrument.Growl:
                {
                    float raw = Read(bright, ref v.Phase, v.Step) + Read(bright, ref v.Phase2, v.Step2);
                    float cut = v.Cut * (0.10f + 0.90f * v.Envelope * v.Envelope);
                    v.Low += (raw * 1.3f - v.Low) * cut;
                    v.Low2 += (v.Low - v.Low2) * cut;
                    float x = v.Low2 * 1.4f;
                    return x / (1f + Math.Abs(x) * 0.6f);
                }

                case Instrument.Saw:
                {
                    float seconds = v.Age / rate;
                    float sway = Math.Min(1f, Math.Max(0f, (seconds - 0.25f) * 3f));
                    float bend = 1f + sine[(int)(seconds * 5.6f * TableSize) & TableMask] * sway * 0.005f;
                    float raw = Read(bright, ref v.Phase, v.Step * bend) + Read(bright, ref v.Phase2, v.Step2 * bend);
                    v.Low += (raw - v.Low) * v.Cut;
                    return v.Low * 0.8f;
                }

                case Instrument.Brush:
                {
                    float white = Next() * 2f - 1f;
                    v.Low += (white - v.Low) * 0.55f;
                    v.Low2 += (v.Low - v.Low2) * 0.30f;
                    return v.Low - v.Low2;
                }

                default:
                {
                    float from = v.Write - v.Period;
                    if (from < 0f)
                    {
                        from += StringLength;
                    }

                    int a = (int)from;
                    float part = from - a;
                    float now = v.String[a & (StringLength - 1)];
                    float next = v.String[(a + 1) & (StringLength - 1)];
                    float at = now + (next - now) * part;
                    v.Low += (at - v.Low) * (1f - v.Damp);
                    v.String[v.Write] = v.Low * v.Loss;
                    v.Write = (v.Write + 1) & (StringLength - 1);
                    return at;
                }
            }
        }

        private static float Wrap(float phase) => phase >= TableSize ? phase - TableSize : phase;

        private static float Read(float[] table, ref float phase, float step)
        {
            phase = Wrap(phase + step);
            int at = (int)phase;
            float part = phase - at;
            float now = table[at & TableMask];
            return now + (table[(at + 1) & TableMask] - now) * part;
        }

        private float Next()
        {
            noise ^= noise << 13;
            noise ^= noise >> 17;
            noise ^= noise << 5;
            return (noise >> 8) * (1f / 16777216f);
        }

        /// <summary>Eight delays feeding one another. A hall, and darker the longer it rings.</summary>
        private sealed class Room
        {
            private static readonly float[] Seconds =
            {
                0.0437f, 0.0531f, 0.0613f, 0.0709f, 0.0823f, 0.0937f, 0.1069f, 0.1213f,
            };

            private readonly float[][] lines = new float[8][];
            private readonly int[] at = new int[8];
            private readonly float[] damped = new float[8];
            private readonly float[] heard = new float[8];
            private readonly float[] keep = new float[8];

            public Room(int rate)
            {
                for (int i = 0; i < 8; i++)
                {
                    lines[i] = new float[(int)(Seconds[i] * rate) | 1];
                    keep[i] = (float)Math.Pow(0.001, Seconds[i] / 3.4);
                }
            }

            public void Clear()
            {
                for (int i = 0; i < 8; i++)
                {
                    Array.Clear(lines[i], 0, lines[i].Length);
                    damped[i] = 0f;
                }
            }

            public void Step(float left, float right, out float wetLeft, out float wetRight)
            {
                float sum = 0f;
                for (int i = 0; i < 8; i++)
                {
                    damped[i] += (lines[i][at[i]] - damped[i]) * 0.45f;
                    heard[i] = damped[i] * keep[i];
                    sum += heard[i];
                }

                sum *= 0.25f;
                for (int i = 0; i < 8; i++)
                {
                    lines[i][at[i]] = (i & 1) == 0 ? left + heard[i] - sum : right + heard[i] - sum;
                    if (++at[i] >= lines[i].Length)
                    {
                        at[i] = 0;
                    }
                }

                wetLeft = (heard[0] - heard[2] + heard[4] - heard[6]) * 0.34f;
                wetRight = (heard[1] - heard[3] + heard[5] - heard[7]) * 0.34f;
            }
        }
    }
}

using System;

namespace Horizon.Music
{
    /// <summary>
    /// Plays the tunes: one after another, with a silence in between, for as long as it is asked to.
    ///
    /// <para><b>The silence is part of it.</b> Music that never stops turns into a noise the car has to be
    /// heard over, and that is what has been taken out of this game twice.</para>
    ///
    /// <para><b>The same tune is never played the same way twice.</b> How often a phrase comes, who plays it
    /// and what stands under it is drawn afresh; the notes of the phrases are written down in
    /// <see cref="MusicTheme"/>, because dice do not write tunes.</para>
    ///
    /// <para>A new place fades the old one out. A new hour waits for the tune to end.</para>
    ///
    /// <para><see cref="Render"/> is called from one thread and allocates nothing. <see cref="Ask"/> may be
    /// called from another.</para>
    /// </summary>
    public sealed class MusicPlayer
    {
        public const int SampleRate = 32000;

        private const float FadeSeconds = 4f;
        private const float BreakSeconds = 1.5f;
        private const float ShortestSilence = 18f;
        private const float LongestSilence = 40f;

        /// <summary>Four bars each. The last is a chord left to ring.</summary>
        private const int MostSections = 9;

        private readonly MusicVoices voices = new MusicVoices(SampleRate);
        private readonly int[] chord = new int[5];
        private readonly int[] lastChord = new int[5];

        private volatile int asked = -1;
        private uint dice;

        private int playing = -1;
        private MusicTheme theme;
        private MusicHour hour;
        private int section;
        private int sections;
        private int bar;
        private float toNextBar;
        private float silence;
        private float fade = 1f;
        private bool fading;
        private bool ringing;

        private Instrument lead;
        private bool answering;
        private int turn;

        private int raceSection;

        private float highLeft;
        private float highRight;

        public MusicPlayer(uint seed)
        {
            dice = seed == 0 ? 0x9E3779B9u : seed;
        }

        /// <summary>What is being played, or was last. Minus one before the first.</summary>
        public int Playing => playing;

        /// <summary>Whether a tune is sounding rather than the pause after one.</summary>
        public bool IsSounding => theme != null;

        public void Ask(MusicPlace place, MusicHour at)
        {
            asked = (int)place * 16 + (int)at;
        }

        /// <summary>Drops the tune and begins at once with whatever is asked for next.</summary>
        public void Restart()
        {
            raceSection = 0;
            voices.Silence();
            theme = null;
            playing = -1;
            silence = 0f;
            fade = 1f;
            fading = false;
        }

        /// <summary>
        /// Whether the tune that is wanted has to begin now and not after the old one's fade and the pause: a race
        /// does not wait for a waltz to end. Called from the thread that renders.
        /// </summary>
        public bool TakeCut()
        {
            int wanted = asked;
            if (wanted < 0 || !MusicTheme.For((MusicPlace)(wanted / 16)).IsRace || (playing >= 0 && playing / 16 == wanted / 16))
            {
                return false;
            }

            Restart();
            return true;
        }

        /// <summary>Fills interleaved stereo.</summary>
        public void Render(float[] buffer, int offset, int frames)
        {
            const int block = 256;
            while (frames > 0)
            {
                int now = Math.Min(block, frames);
                Advance(now);
                voices.Render(buffer, offset, now);
                Finish(buffer, offset, now);
                offset += now * 2;
                frames -= now;
            }
        }

        private void Advance(int frames)
        {
            int wanted = asked;
            if (wanted < 0)
            {
                return;
            }

            float seconds = frames / (float)SampleRate;

            if (playing >= 0 && wanted / 16 != playing / 16 && !fading)
            {
                fading = true;
            }

            if (fading)
            {
                fade -= seconds / FadeSeconds;
                if (fade > 0f)
                {
                    return;
                }

                Restart();
                silence = BreakSeconds;
                return;
            }

            if (theme == null)
            {
                silence -= seconds;
                if (silence <= 0f)
                {
                    Begin(wanted);
                }

                return;
            }

            toNextBar -= frames;
            if (toNextBar > 0f)
            {
                return;
            }

            if (ringing)
            {
                theme = null;
                ringing = false;
                silence = ShortestSilence + (LongestSilence - ShortestSilence) * Next();
                return;
            }

            PlayBar();
        }

        private void Begin(int wanted)
        {
            // A place that is asked for again is not a new one: only its own pause was in the way.
            playing = wanted;
            theme = MusicTheme.For((MusicPlace)(wanted / 16));
            hour = theme.IsRace ? MusicHour.Day : (MusicHour)(wanted % 16);
            section = 0;
            bar = 0;
            sections = hour == MusicHour.Night ? 6 : 7 + (int)(Next() * 2.99f);
            sections = Math.Min(MostSections, sections);
            turn = Next() < 0.5f ? 0 : 1;
            lead = hour == MusicHour.Night ? theme.NightLead : theme.Lead;
            answering = false;
            toNextBar = 0f;
            Array.Clear(lastChord, 0, lastChord.Length);
            PlayBar();
        }

        private float EighthLength()
        {
            float pace = hour == MusicHour.Night ? 0.84f : hour == MusicHour.Evening ? 0.92f
                : hour == MusicHour.Morning ? 0.96f : 1f;
            return 60f / (theme.BeatsPerMinute * pace) * 0.5f * SampleRate;
        }

        private void PlayBar()
        {
            if (theme.IsRace)
            {
                PlayRaceBar();
                return;
            }

            float eighth = EighthLength();
            int length = theme.Bar;
            bool last = section == sections - 1;
            bool first = section == 0;

            // A, A, B, A and round again, with the opening and the close left to the chords.
            int part = first || last ? -1 : (section - 1 + turn * 2) % 4;
            bool second = part == 2;
            if (bar == 0)
            {
                answering = part >= 0 && Next() < (hour == MusicHour.Day ? 0.7f : 0.4f);
                if (part >= 0 && hour != MusicHour.Night)
                {
                    lead = part == 2 && Next() < 0.6f ? theme.Answer : theme.Lead;
                }
            }

            int[] progression = second ? theme.ChordsB
                : hour == MusicHour.Night && part < 0 ? theme.ChordsNight : theme.ChordsA;
            int root = last && bar > 0 ? 1 : progression[bar];
            Voicing(root);

            float barLength = eighth * length;
            bool close = last && bar == 1;
            float standing = close ? barLength * 1.6f : barLength * 1.02f;

            PlayPad(standing);
            PlayBass(root, standing, eighth, part, close);
            if (close)
            {
                Ring(eighth, barLength);
                return;
            }

            PlayFigure(eighth, part, first);
            if (part >= 0)
            {
                PlayPhrase(second ? theme.PhraseB : theme.PhraseA, eighth);
                if (answering && lead != theme.Answer)
                {
                    PlayAnswer(eighth);
                }

                if (theme.Beat && hour != MusicHour.Morning)
                {
                    PlayBeat(eighth);
                }
            }

            toNextBar += barLength;
            if (++bar == 4)
            {
                bar = 0;
                section++;
            }
        }

        /// <summary>
        /// A bar of a race tune: an opening of drums and bass, the tune, the other half of it, a stretch where the
        /// drums drop out, and round again for as long as the race is.
        /// </summary>
        private void PlayRaceBar()
        {
            float eighth = EighthLength();
            float barLength = eighth * theme.Bar;
            bool opening = raceSection == 0;
            int part = opening ? -1 : (raceSection - 1) % 8;
            bool second = part == 2 || part == 5 || part == 6;
            bool dropped = part == 3;
            int[] progression = second ? theme.ChordsB : theme.ChordsA;
            int root = progression[bar];
            Voicing(root);

            if (!opening || bar >= 2)
            {
                for (int i = 0; i < theme.Voices; i++)
                {
                    voices.Start(Instrument.Pad, chord[i], dropped ? 1.1f : 0.62f,
                        -0.7f + 1.4f * i / Math.Max(1, theme.Voices - 1), 0, (int)barLength);
                }
            }

            for (int i = 0; i < theme.Bar; i++)
            {
                int which = theme.FigurePattern[i];
                if (which >= 0 && !(opening && bar < 2) && (part < 0 || dropped || second || i % 2 == 1 || Next() < 0.7f))
                {
                    voices.Start(theme.Figure, chord[which % theme.Voices] + (which >= theme.Voices ? 12 : 0),
                        (dropped ? 0.75f : 0.5f) * (0.85f + 0.3f * Next()), i % 2 == 0 ? -0.45f : 0.45f,
                        (int)(i * eighth), (int)(eighth * 0.9f));
                }
            }

            if (part >= 0 && (!dropped || bar >= 2))
            {
                if (bar == 0)
                {
                    lead = part == 4 && Next() < 0.6f ? theme.Answer : theme.Lead;
                }

                PlayPhrase(second ? theme.PhraseB : theme.PhraseA, eighth);
            }

            PlayBand(root, eighth * 0.5f, dropped);

            toNextBar += barLength;
            if (++bar == 4)
            {
                bar = 0;
                raceSection = raceSection >= 8 ? 1 : raceSection + 1;
            }
        }

        private void PlayBand(int root, float step, bool dropped)
        {
            int low = Note(root);
            while (low > 47)
            {
                low -= 12;
            }

            while (low < 36)
            {
                low += 12;
            }

            bool fill = bar == 3;
            for (int i = 0; i < 16; i++)
            {
                int at = (int)(i * step);

                // Out of the quiet stretch on a roll that gets louder.
                bool roll = fill && (dropped ? i >= 4 : i >= 12);
                char snare = roll ? 'x' : theme.Snare[i];
                if (snare != '.' && (!dropped || roll))
                {
                    voices.Start(Instrument.Snare, 60, roll ? 0.35f + 0.6f * i / 15f : snare == 'x' ? 1f : 0.38f, 0.05f, at, 4000);
                }

                if (dropped && !(fill && i >= 12))
                {
                    continue;
                }

                if (theme.Kick[i] != '.' && !(roll && dropped))
                {
                    voices.Start(Instrument.Kick, 36, 1f, 0f, at, 6000);
                }

                char hat = theme.Hat[i];
                if (hat != '.')
                {
                    voices.Start(hat == 'O' ? Instrument.OpenHat : Instrument.Hat, 60,
                        (hat == 'o' ? 0.55f : 1f) * (0.85f + 0.3f * Next()), 0.3f, at, hat == 'O' ? 5000 : 1200);
                }

                char bass = theme.BassLine[i];
                if (bass != '.')
                {
                    int up = bass == '8' ? 12 : bass == '7' ? 10 : bass == '5' ? 7 : 0;
                    voices.Start(Instrument.Growl, low + up, bass == 'r' ? 1f : 0.85f, 0f, at, (int)(step * 1.7f));
                }
            }
        }

        /// <summary>The last chord, spread upwards, and long enough for the hall to empty.</summary>
        private void Ring(float eighth, float barLength)
        {
            for (int i = 0; i < theme.Voices; i++)
            {
                voices.Start(Struck(theme.Figure), chord[i] + (i == theme.Voices - 1 ? 12 : 0), 0.55f - i * 0.05f,
                    -0.3f + i * 0.2f, (int)(i * eighth * 0.35f), (int)(barLength * 2f));
            }

            toNextBar += barLength * 1.6f + SampleRate * 4f;
            ringing = true;
        }

        private static Instrument Struck(Instrument kind) =>
            kind == Instrument.Synth ? Instrument.ElectricPiano : kind;

        /// <summary>
        /// Stacks a chord on a step of the scale and lays each of its notes as near as it can to where the
        /// last chord's was, which is what makes four chords a progression instead of four chords.
        /// </summary>
        private void Voicing(int root)
        {
            bool from = lastChord[0] != 0;
            for (int i = 0; i < theme.Voices; i++)
            {
                int step = theme.Voices == 2 ? root + i * 4 : root + i * 2;
                int note = Note(step) % 12;
                float centre = from ? lastChord[i] : 55 + i * (theme.Voices == 2 ? 7 : 4);
                centre += ((theme.Voices == 2 ? 57 : 53) + i * 4 - centre) * 0.25f;
                int best = note + 48;
                for (int octave = 36; octave <= 84; octave += 12)
                {
                    if (Math.Abs(note + octave - centre) < Math.Abs(best - centre))
                    {
                        best = note + octave;
                    }
                }

                chord[i] = best;
            }

            // Kept from bottom to top, and no two on one key.
            for (int i = 1; i < theme.Voices; i++)
            {
                for (int k = i; k > 0 && chord[k] < chord[k - 1]; k--)
                {
                    int held = chord[k];
                    chord[k] = chord[k - 1];
                    chord[k - 1] = held;
                }
            }

            for (int i = 1; i < theme.Voices; i++)
            {
                if (chord[i] == chord[i - 1])
                {
                    chord[i] += 12;
                }
            }

            Array.Copy(chord, lastChord, chord.Length);
        }

        private int Note(int step)
        {
            int at = step - 1;
            int octave = (int)Math.Floor(at / 7.0);
            return theme.Tonic + octave * 12 + theme.Scale[at - octave * 7];
        }

        private void PlayPad(float standing)
        {
            float level = hour == MusicHour.Night ? 1f : hour == MusicHour.Day ? 0.80f : 0.92f;
            for (int i = 0; i < theme.Voices; i++)
            {
                voices.Start(Instrument.Pad, chord[i], level * (0.9f + 0.2f * Next()),
                    -0.6f + 1.2f * i / Math.Max(1, theme.Voices - 1), 0, (int)standing);
            }
        }

        private void PlayBass(int root, float standing, float eighth, int part, bool close)
        {
            int note = Note(root);
            while (note > 50)
            {
                note -= 12;
            }

            while (note < 38)
            {
                note += 12;
            }

            float level = part < 0 ? 0.55f : 0.75f;
            bool moves = part >= 0 && hour == MusicHour.Day && !close;
            voices.Start(Instrument.Bass, note, level, 0f, 0, (int)(moves ? eighth * (theme.Bar - 3) : standing));
            if (moves)
            {
                voices.Start(Instrument.Bass, note, level * 0.6f, 0f, (int)(eighth * (theme.Bar - 2)), (int)(eighth * 1.7f));
            }
        }

        private void PlayFigure(float eighth, int part, bool first)
        {
            // Nothing but the chords for the first two bars, and at night hardly more than that.
            if (first && bar < 2)
            {
                return;
            }

            float often = hour == MusicHour.Night ? 0.45f : hour == MusicHour.Morning ? 0.75f : 0.95f;
            float level = part < 0 ? 0.55f : 0.42f;
            for (int i = 0; i < theme.Bar; i++)
            {
                int which = theme.FigurePattern[i];
                if (which < 0 || (i > 0 && Next() > often))
                {
                    continue;
                }

                int note = chord[which % theme.Voices] + (which >= theme.Voices ? 12 : 0);
                voices.Start(theme.Figure, note, level * (i % 4 == 0 ? 1.1f : 0.75f + 0.25f * Next()),
                    -0.35f + 0.1f * which, Loose(i * eighth), (int)(eighth * 2.4f));
            }
        }

        private void PlayPhrase(int[] phrase, float eighth)
        {
            int from = bar * theme.Bar;
            int at = 0;
            int up = Lift(lead);

            for (int i = 0; i + 1 < phrase.Length; i += 2)
            {
                int step = phrase[i];
                int length = phrase[i + 1];
                int within = at - from;
                at += length;

                if (within < 0 || within >= theme.Bar || step == MusicTheme.Rest)
                {
                    continue;
                }

                // After dark the passing notes are left out.
                if (hour == MusicHour.Night && length == 1 && Next() < 0.6f)
                {
                    continue;
                }

                float level = (length > 2 ? 0.95f : 0.78f) + 0.12f * Next();
                if (hour == MusicHour.Night || hour == MusicHour.Morning)
                {
                    level *= 0.85f;
                }

                voices.Start(lead, Note(step) + up, level, 0.18f, Loose(within * eighth), (int)(eighth * length * 0.98f));
            }
        }

        /// <summary>Which octave an instrument sings in, so that a bell is not played as a cello.</summary>
        private int Lift(Instrument kind)
        {
            int up = theme.Tonic < 60 ? 12 : 0;
            if (kind == Instrument.Bell)
            {
                return up + 12;
            }

            if (kind == Instrument.Horn)
            {
                return up - 12;
            }

            return up;
        }

        /// <summary>One long note from the chord, under the second half of the bar.</summary>
        private void PlayAnswer(float eighth)
        {
            if (Next() < 0.35f)
            {
                return;
            }

            int half = theme.Bar / 2;
            int note = chord[theme.Voices - 1] + (theme.Answer == Instrument.Horn ? 0 : 12);
            voices.Start(theme.Answer, note, 0.45f, -0.4f, Loose(half * eighth), (int)(eighth * (half - 0.3f)));
        }

        private void PlayBeat(float eighth)
        {
            float level = hour == MusicHour.Night ? 0.6f : 0.9f;
            voices.Start(Instrument.Thump, 36, level, 0f, 0, SampleRate / 4);
            voices.Start(Instrument.Thump, 36, level * 0.7f, 0f, (int)(eighth * 5f), SampleRate / 4);
            for (int i = 0; i < 8; i++)
            {
                bool off = i == 2 || i == 6;
                voices.Start(Instrument.Brush, 60, off ? 1f : 0.35f + 0.2f * Next(), 0.25f,
                    Loose(i * eighth), SampleRate / 8);
            }
        }

        /// <summary>Nobody plays exactly on the beat.</summary>
        private int Loose(float at) => (int)Math.Max(0f, at + (Next() - 0.3f) * 0.014f * SampleRate);

        private void Finish(float[] buffer, int offset, int frames)
        {
            // What a phone cannot play is taken out rather than left to the limiter.
            const float cut = 0.0098f;
            float level = 0.72f * Math.Max(0f, fade);

            for (int i = 0; i < frames; i++)
            {
                float left = buffer[offset + i * 2];
                float right = buffer[offset + i * 2 + 1];
                highLeft += (left - highLeft) * cut;
                highRight += (right - highRight) * cut;
                buffer[offset + i * 2] = Soft((left - highLeft) * level);
                buffer[offset + i * 2 + 1] = Soft((right - highRight) * level);
            }
        }

        private static float Soft(float x)
        {
            float a = Math.Abs(x);
            return a < 0.5f ? x : Math.Sign(x) * (0.5f + 0.5f * (float)Math.Tanh((a - 0.5f) * 2f));
        }

        private float Next()
        {
            dice ^= dice << 13;
            dice ^= dice >> 17;
            dice ^= dice << 5;
            return (dice >> 8) * (1f / 16777216f);
        }
    }
}

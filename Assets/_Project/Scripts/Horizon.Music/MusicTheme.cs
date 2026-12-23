namespace Horizon.Music
{
    /// <summary>Which country's tune. The order is what <c>MusicPlaces</c> is baked with: append only.</summary>
    public enum MusicPlace
    {
        Pass = 0,
        Ebental = 1,
        Stadtfeld = 2,
        Kalkgrat = 3,
        Meerenge = 4,
        Anadolu = 5,
        Westmeer = 6,
        Weissjoch = 7,
        Weissjochring = 8,
        Bahce = 9,
        Autobahn = 10,
        Hochstadt = 11,

        // Six for racing. No road is marked with them; MusicDirector asks for them by hand.
        RaceNeon = 12,
        RaceTouge = 13,
        RaceCoast = 14,
        RaceYard = 15,
        RaceBazaar = 16,
        RaceFinal = 17,
    }

    public enum MusicHour
    {
        Morning = 0,
        Day = 1,
        Evening = 2,
        Night = 3,
    }

    public enum Instrument
    {
        Pad,
        Piano,
        ElectricPiano,
        Nylon,
        Harp,
        Koto,
        Saz,
        Bell,
        Flute,
        Horn,
        Synth,
        Bass,
        Thump,
        Brush,

        // The race band.
        Kick,
        Snare,
        Hat,
        OpenHat,
        Growl,
        Saw,
    }

    /// <summary>
    /// One tune, as somebody would write it down: a key, two progressions and two four-bar phrases.
    ///
    /// <para>A phrase is pairs of a step and a length in eighths. Steps count up the scale from the tonic
    /// at 1, so 8 is the octave and 0 is the note under the tonic; <see cref="Rest"/> is silence. Everything
    /// that varies from one playing to the next is <see cref="MusicPlayer"/>'s business.</para>
    /// </summary>
    public sealed class MusicTheme
    {
        public const int Rest = 99;

        /// <summary>The tonic the tune is written on, as a MIDI number.</summary>
        public int Tonic;

        public int[] Scale;
        public float BeatsPerMinute;

        /// <summary>Eighths in a bar: eight, or six for a waltz.</summary>
        public int Bar = 8;

        public int[] ChordsA;
        public int[] ChordsB;

        /// <summary>What the first phrase stands on after dark.</summary>
        public int[] ChordsNight;

        public int[] PhraseA;
        public int[] PhraseB;

        public Instrument Lead;
        public Instrument NightLead;
        public Instrument Answer;
        public Instrument Figure;

        /// <summary>Which note of the chord is played on each eighth, -1 for none.</summary>
        public int[] FigurePattern;

        /// <summary>Notes stacked in a chord. Two leaves the third out, which is a drone and not a chord.</summary>
        public int Voices = 4;

        /// <summary>A soft beat under it, for the places that have one.</summary>
        public bool Beat;

        /// <summary>
        /// Sixteen steps of a drum kit and a bass. Set only on the race tunes, which play without a pause,
        /// without an hour of the day and without an end.
        ///
        /// <para>Drums: x hard, o soft, and on the hat O for an open one. Bass: r the root, 8 its octave,
        /// 5 the fifth, 7 the note under the octave.</para>
        /// </summary>
        public string Kick;
        public string Snare;
        public string Hat;
        public string BassLine;

        public bool IsRace => Kick != null;

        public const int FirstRace = (int)MusicPlace.RaceNeon;

        public static int RaceCount => All.Length - FirstRace;

        private const int R = Rest;

        private static readonly int[] Major = { 0, 2, 4, 5, 7, 9, 11 };
        private static readonly int[] Minor = { 0, 2, 3, 5, 7, 8, 10 };
        private static readonly int[] Dorian = { 0, 2, 3, 5, 7, 9, 10 };
        private static readonly int[] Hijaz = { 0, 1, 4, 5, 7, 8, 10 };

        public static MusicTheme For(MusicPlace place) => All[(int)place];

        public static int Count => All.Length;

        private static readonly MusicTheme[] All =
        {
            // The Pass. Wide steps, because the road goes up.
            new MusicTheme
            {
                Tonic = 62, Scale = Major, BeatsPerMinute = 72f,
                ChordsA = new[] { 1, 5, 6, 4 }, ChordsB = new[] { 4, 5, 3, 6 }, ChordsNight = new[] { 6, 4, 1, 5 },
                PhraseA = new[] { 5, 3, 8, 1, 7, 4, 5, 6, R, 2, 6, 3, 8, 1, 10, 4, 9, 2, 8, 2, 6, 4 },
                PhraseB = new[] { 6, 2, 8, 2, 10, 4, 9, 6, 5, 2, 7, 3, 8, 1, 7, 2, 5, 2, 6, 8 },
                Lead = Instrument.Piano, NightLead = Instrument.Piano, Answer = Instrument.Horn,
                Figure = Instrument.Nylon, FigurePattern = new[] { 0, -1, 2, 1, 3, -1, 2, -1 },
            },

            // Ebental. A waltz for a farmed valley.
            new MusicTheme
            {
                Tonic = 67, Scale = Major, BeatsPerMinute = 92f, Bar = 6,
                ChordsA = new[] { 1, 4, 1, 5 }, ChordsB = new[] { 6, 4, 1, 5 }, ChordsNight = new[] { 6, 4, 1, 1 },
                PhraseA = new[] { 3, 2, 5, 2, 8, 2, 6, 4, 5, 2, 3, 3, 2, 1, 1, 2, 2, 6 },
                PhraseB = new[] { 8, 3, 7, 1, 6, 2, 6, 4, 8, 2, 5, 3, 6, 1, 5, 2, 2, 4, R, 2 },
                Lead = Instrument.Flute, NightLead = Instrument.Nylon, Answer = Instrument.Nylon,
                Figure = Instrument.Nylon, FigurePattern = new[] { 0, -1, 1, 2, 3, 2 },
            },

            // Stadtfeld. Nothing much happens on it, pleasantly.
            new MusicTheme
            {
                Tonic = 65, Scale = Major, BeatsPerMinute = 84f,
                ChordsA = new[] { 1, 6, 4, 5 }, ChordsB = new[] { 2, 5, 3, 6 }, ChordsNight = new[] { 4, 1, 2, 6 },
                PhraseA = new[] { 3, 2, 5, 2, 6, 1, 5, 3, 3, 3, 1, 1, R, 4, 4, 2, 6, 2, 8, 1, 6, 3, 5, 6, R, 2 },
                PhraseB = new[] { 6, 3, 5, 1, 4, 4, 5, 3, 4, 1, 2, 4, 3, 2, 5, 2, 7, 4, 8, 6, R, 2 },
                Lead = Instrument.ElectricPiano, NightLead = Instrument.ElectricPiano, Answer = Instrument.Flute,
                Figure = Instrument.Nylon, FigurePattern = new[] { 0, -1, -1, 2, 1, -1, 3, -1 },
            },

            // Kalkgrat. Bare rock.
            new MusicTheme
            {
                Tonic = 64, Scale = Dorian, BeatsPerMinute = 64f,
                ChordsA = new[] { 1, 4, 1, 7 }, ChordsB = new[] { 3, 7, 4, 1 }, ChordsNight = new[] { 1, 1, 4, 1 },
                PhraseA = new[] { 5, 4, 8, 4, 6, 3, 5, 1, 4, 4, 3, 3, 2, 1, 1, 4, 2, 8 },
                PhraseB = new[] { 5, 2, 7, 2, 10, 4, 9, 4, 7, 4, 8, 3, 6, 1, 4, 4, 5, 8 },
                Lead = Instrument.Harp, NightLead = Instrument.Harp, Answer = Instrument.Flute,
                Figure = Instrument.Harp, FigurePattern = new[] { 0, 1, 2, 3, -1, -1, -1, -1 },
            },

            // Meerenge. Long lines over water.
            new MusicTheme
            {
                Tonic = 57, Scale = Minor, BeatsPerMinute = 70f,
                ChordsA = new[] { 1, 6, 3, 7 }, ChordsB = new[] { 4, 1, 6, 7 }, ChordsNight = new[] { 6, 3, 4, 1 },
                PhraseA = new[] { 5, 3, 8, 1, 10, 4, 8, 3, 10, 1, 8, 4, 7, 3, 5, 1, 3, 4, 2, 6, R, 2 },
                PhraseB = new[] { 11, 3, 10, 1, 8, 4, 10, 3, 9, 1, 8, 4, 6, 2, 8, 2, 10, 4, 9, 6, R, 2 },
                Lead = Instrument.ElectricPiano, NightLead = Instrument.Piano, Answer = Instrument.Nylon,
                Figure = Instrument.Nylon, FigurePattern = new[] { 0, 2, 1, 3, 2, -1, 1, -1 },
            },

            // Anadolu. The one scale here with a gap in it, over a drone.
            new MusicTheme
            {
                Tonic = 62, Scale = Hijaz, BeatsPerMinute = 80f, Voices = 2,
                ChordsA = new[] { 1, 1, 7, 1 }, ChordsB = new[] { 4, 4, 7, 1 }, ChordsNight = new[] { 1, 4, 7, 1 },
                PhraseA = new[]
                {
                    1, 2, 2, 1, 3, 1, 4, 2, 3, 2, 3, 1, 2, 1, 1, 6,
                    5, 2, 4, 1, 3, 1, 4, 1, 3, 1, 2, 2, 1, 6, R, 2,
                },
                PhraseB = new[]
                {
                    8, 3, 7, 1, 6, 1, 5, 3, 6, 1, 5, 1, 4, 2, 5, 4,
                    4, 1, 3, 1, 2, 2, 4, 1, 3, 1, 2, 2, 1, 6, R, 2,
                },
                Lead = Instrument.Saz, NightLead = Instrument.Flute, Answer = Instrument.Flute,
                Figure = Instrument.Saz, FigurePattern = new[] { 0, -1, 1, 0, -1, 0, 1, -1 },
            },

            // Westmeer. Something rocking at a mooring.
            new MusicTheme
            {
                Tonic = 58, Scale = Major, BeatsPerMinute = 70f, Bar = 6,
                ChordsA = new[] { 1, 5, 4, 1 }, ChordsB = new[] { 6, 3, 4, 5 }, ChordsNight = new[] { 6, 3, 4, 1 },
                PhraseA = new[] { 5, 4, 3, 2, 2, 6, 6, 4, 4, 2, 3, 6 },
                PhraseB = new[] { 8, 4, 10, 2, 7, 6, 6, 2, 8, 2, 6, 2, 9, 6 },
                Lead = Instrument.Piano, NightLead = Instrument.Bell, Answer = Instrument.Horn,
                Figure = Instrument.Harp, FigurePattern = new[] { 0, 1, 2, 3, 2, 1 },
            },

            // Weissjoch. Cold and very still.
            new MusicTheme
            {
                Tonic = 59, Scale = Minor, BeatsPerMinute = 60f,
                ChordsA = new[] { 1, 6, 4, 1 }, ChordsB = new[] { 3, 7, 6, 5 }, ChordsNight = new[] { 6, 1, 6, 4 },
                PhraseA = new[] { 5, 2, 8, 2, 7, 4, 10, 4, 8, 4, 4, 3, 6, 1, 8, 4, 5, 8 },
                PhraseB = new[] { 5, 4, 7, 4, 9, 8, 8, 4, 6, 4, 9, 4, 5, 4 },
                Lead = Instrument.Bell, NightLead = Instrument.Bell, Answer = Instrument.Flute,
                Figure = Instrument.Harp, FigurePattern = new[] { 0, -1, 2, -1, 3, -1, -1, -1 },
            },

            // Weissjochring. It leans forward, and still does not hurry anybody.
            new MusicTheme
            {
                Tonic = 64, Scale = Dorian, BeatsPerMinute = 96f, Beat = true,
                ChordsA = new[] { 1, 3, 4, 7 }, ChordsB = new[] { 7, 3, 4, 1 }, ChordsNight = new[] { 1, 7, 4, 1 },
                PhraseA = new[] { R, 2, 5, 1, 7, 1, 8, 4, R, 2, 7, 1, 5, 1, 3, 4, R, 2, 4, 1, 6, 1, 8, 4, 9, 3, 7, 1, R, 4 },
                PhraseB = new[] { 7, 3, 9, 1, 11, 4, 10, 4, 7, 4, 8, 3, 6, 1, 4, 4, 5, 8 },
                Lead = Instrument.ElectricPiano, NightLead = Instrument.ElectricPiano, Answer = Instrument.Synth,
                Figure = Instrument.Synth, FigurePattern = new[] { 0, 2, 3, 2, 1, 2, 3, 2 },
            },

            // Bahçe. Five notes of the seven, for a valley in blossom.
            new MusicTheme
            {
                Tonic = 62, Scale = Major, BeatsPerMinute = 70f,
                ChordsA = new[] { 1, 6, 4, 5 }, ChordsB = new[] { 4, 1, 2, 5 }, ChordsNight = new[] { 6, 4, 6, 1 },
                PhraseA = new[] { 3, 1, 5, 1, 6, 2, 5, 4, 3, 1, 2, 1, 1, 6, 6, 2, 8, 1, 6, 1, 5, 4, 2, 6, R, 2 },
                PhraseB = new[] { 8, 3, 9, 1, 8, 4, 10, 2, 9, 1, 8, 1, 5, 4, 6, 2, 5, 1, 3, 1, 2, 4, 5, 8 },
                Lead = Instrument.Koto, NightLead = Instrument.Bell, Answer = Instrument.Flute,
                Figure = Instrument.Harp, FigurePattern = new[] { 0, -1, 2, -1, 3, -1, 1, -1 },
            },

            // Autobahn. The figure is the tune.
            new MusicTheme
            {
                Tonic = 57, Scale = Major, BeatsPerMinute = 98f, Beat = true,
                ChordsA = new[] { 6, 4, 1, 5 }, ChordsB = new[] { 4, 5, 6, 1 }, ChordsNight = new[] { 6, 3, 4, 1 },
                PhraseA = new[] { R, 4, 8, 4, 6, 8, 5, 6, 3, 2, 2, 8 },
                PhraseB = new[] { 6, 4, 8, 4, 9, 6, 7, 2, 8, 8, 5, 8 },
                Lead = Instrument.Synth, NightLead = Instrument.ElectricPiano, Answer = Instrument.Horn,
                Figure = Instrument.Synth, FigurePattern = new[] { 0, 1, 2, 3, 1, 2, 3, 2 },
            },

            // Hochstadt. Late, with the windows lit.
            new MusicTheme
            {
                Tonic = 63, Scale = Major, BeatsPerMinute = 76f, Beat = true, Voices = 5,
                ChordsA = new[] { 2, 5, 1, 6 }, ChordsB = new[] { 4, 3, 2, 5 }, ChordsNight = new[] { 2, 5, 3, 6 },
                PhraseA = new[] { 6, 2, 4, 1, 6, 3, 8, 2, 7, 3, 5, 1, R, 4, 3, 1, 5, 2, 7, 5, 6, 6, R, 2 },
                PhraseB = new[] { 8, 3, 6, 1, 5, 4, 7, 3, 5, 1, 3, 4, 4, 2, 6, 2, 8, 4, 9, 3, 7, 1, 5, 4 },
                Lead = Instrument.ElectricPiano, NightLead = Instrument.ElectricPiano, Answer = Instrument.Nylon,
                Figure = Instrument.ElectricPiano, FigurePattern = new[] { -1, -1, 1, 3, -1, -1, 2, -1 },
            },

            // Neon. Four on the floor through a wet city.
            new MusicTheme
            {
                Tonic = 57, Scale = Minor, BeatsPerMinute = 128f,
                ChordsA = new[] { 1, 6, 3, 7 }, ChordsB = new[] { 4, 6, 1, 7 }, ChordsNight = new[] { 1, 6, 3, 7 },
                PhraseA = new[] { 5, 1, 5, 1, 8, 2, 7, 1, 5, 3, 6, 1, 5, 1, 3, 2, 5, 4, 5, 1, 7, 1, 8, 2, 10, 1, 9, 3, 7, 2, 8, 2, 9, 4 },
                PhraseB = new[] { 11, 2, 10, 1, 8, 5, 10, 2, 8, 1, 6, 5, 8, 1, 8, 1, 10, 2, 8, 1, 12, 3, 11, 2, 9, 2, 7, 4 },
                Lead = Instrument.Saw, NightLead = Instrument.Saw, Answer = Instrument.Synth,
                Figure = Instrument.Synth, FigurePattern = new[] { 0, 2, 3, 2, 1, 3, 2, 3 },
                Kick = "x...x...x...x...", Snare = "....x.......x...", Hat = "o.x.o.x.o.x.o.O.", BassLine = "..r...r...r.8.r.",
            },

            // Touge. Broken beat, quick as the corners.
            new MusicTheme
            {
                Tonic = 62, Scale = Minor, BeatsPerMinute = 168f,
                ChordsA = new[] { 1, 1, 6, 7 }, ChordsB = new[] { 4, 5, 6, 7 }, ChordsNight = new[] { 1, 1, 6, 7 },
                PhraseA = new[] { 5, 3, 8, 3, 7, 2, 5, 6, 4, 1, 3, 1, 6, 3, 8, 3, 9, 2, 7, 6, R, 2 },
                PhraseB = new[] { 8, 3, 6, 3, 8, 2, 9, 3, 7, 3, 9, 2, 10, 3, 8, 3, 6, 2, 9, 4, 11, 4 },
                Lead = Instrument.Saw, NightLead = Instrument.Saw, Answer = Instrument.Synth,
                Figure = Instrument.Koto, FigurePattern = new[] { 0, -1, 2, 3, -1, 2, 1, -1 },
                Kick = "x.........x.....", Snare = "....x..o.o..x...", Hat = "x.o.x.o.x.o.x.o.", BassLine = "r.....r.r...8.7.",
            },

            // Coast. The long straight with the sun on it.
            new MusicTheme
            {
                Tonic = 65, Scale = Major, BeatsPerMinute = 118f,
                ChordsA = new[] { 6, 4, 1, 5 }, ChordsB = new[] { 4, 5, 3, 6 }, ChordsNight = new[] { 6, 4, 1, 5 },
                PhraseA = new[] { 3, 3, 5, 1, 8, 4, 6, 3, 5, 1, 4, 4, 3, 3, 5, 1, 10, 3, 9, 1, 9, 4, 7, 4 },
                PhraseB = new[] { 8, 2, 6, 2, 8, 2, 10, 2, 9, 3, 7, 5, 7, 2, 5, 2, 7, 2, 9, 2, 8, 6, R, 2 },
                Lead = Instrument.Saw, NightLead = Instrument.Saw, Answer = Instrument.ElectricPiano,
                Figure = Instrument.Synth, FigurePattern = new[] { 0, 1, 2, 3, 2, 1, 2, 3 },
                Kick = "x.....x.x.......", Snare = "....x.......x..o", Hat = "x.o.x.o.x.o.x.O.", BassLine = "r.r.r.r.r.r.r.8.",
            },

            // Yard. Containers, dust and a beat that leans back.
            new MusicTheme
            {
                Tonic = 64, Scale = Dorian, BeatsPerMinute = 104f,
                ChordsA = new[] { 1, 1, 4, 1 }, ChordsB = new[] { 3, 7, 4, 1 }, ChordsNight = new[] { 1, 1, 4, 1 },
                PhraseA = new[] { 1, 1, 3, 1, 4, 1, 5, 3, R, 2, 8, 1, 7, 1, 5, 2, 4, 1, 3, 3, 6, 1, 4, 1, 6, 1, 8, 3, 7, 2, 5, 1, 4, 1, 3, 1, 1, 5 },
                PhraseB = new[] { 10, 2, 8, 1, 7, 5, 9, 2, 7, 1, 5, 5, 8, 2, 6, 1, 4, 3, 6, 2, 5, 8 },
                Lead = Instrument.Synth, NightLead = Instrument.Synth, Answer = Instrument.Saw,
                Figure = Instrument.ElectricPiano, FigurePattern = new[] { -1, 1, -1, 2, -1, 3, 1, -1 },
                Kick = "x..x..x...x.....", Snare = "....x.......x...", Hat = "xoxoxoxoxoxoxOxo", BassLine = "r..r..8...r.7.5.",
            },

            // Bazaar. The far shore, plugged in.
            new MusicTheme
            {
                Tonic = 62, Scale = Hijaz, BeatsPerMinute = 132f, Voices = 2,
                ChordsA = new[] { 1, 1, 7, 1 }, ChordsB = new[] { 4, 4, 7, 1 }, ChordsNight = new[] { 1, 1, 7, 1 },
                PhraseA = new[] { 5, 1, 4, 1, 3, 1, 4, 1, 5, 2, 3, 2, 4, 1, 3, 1, 2, 1, 3, 1, 4, 4, 3, 1, 2, 1, 1, 1, 2, 1, 3, 2, 2, 2, 1, 6, R, 2 },
                PhraseB = new[] { 8, 2, 7, 1, 6, 1, 7, 2, 8, 2, 6, 1, 5, 1, 4, 2, 5, 4, 4, 1, 5, 1, 6, 1, 5, 1, 4, 2, 3, 2, 1, 6, R, 2 },
                Lead = Instrument.Saz, NightLead = Instrument.Saz, Answer = Instrument.Saw,
                Figure = Instrument.Saz, FigurePattern = new[] { 0, -1, 0, 1, 0, -1, 1, 0 },
                Kick = "x..x....x..x....", Snare = "....x.....o.x...", Hat = "x.ox.ox.x.ox.oO.", BassLine = "r..r..r.8..r..5.",
            },

            // Final. Everything at once.
            new MusicTheme
            {
                Tonic = 60, Scale = Minor, BeatsPerMinute = 146f, Voices = 5,
                ChordsA = new[] { 1, 7, 6, 5 }, ChordsB = new[] { 6, 7, 1, 3 }, ChordsNight = new[] { 1, 7, 6, 5 },
                PhraseA = new[] { 8, 3, 7, 1, 8, 2, 10, 2, 9, 3, 7, 1, 5, 4, 8, 3, 6, 1, 8, 2, 10, 2, 9, 4, 7, 4 },
                PhraseB = new[] { 10, 3, 8, 3, 13, 2, 11, 3, 9, 3, 11, 2, 12, 3, 10, 3, 8, 2, 10, 6, R, 2 },
                Lead = Instrument.Saw, NightLead = Instrument.Saw, Answer = Instrument.Horn,
                Figure = Instrument.Synth, FigurePattern = new[] { 0, 3, 2, 3, 1, 3, 2, 4 },
                Kick = "x...x...x...x.x.", Snare = "....x.......x..o", Hat = "o.O.o.O.o.O.o.O.", BassLine = "r.rrr.rrr.rr8.7r",
            },
        };
    }
}

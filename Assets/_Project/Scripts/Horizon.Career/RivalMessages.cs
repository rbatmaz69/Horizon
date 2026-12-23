using System.Collections.Generic;

namespace Horizon.Career
{
    /// <summary>
    /// What the rivals write. Each line is sent once, when what it is about has happened, and only the newest of
    /// a chapter that has already been left: nobody congratulates on last month.
    /// </summary>
    public static class RivalMessages
    {
        private enum When
        {
            /// <summary>The chapter has been opened.</summary>
            Chapter,

            /// <summary>Its boss will race.</summary>
            BossReady,

            /// <summary>Its boss has been beaten.</summary>
            BossBeaten,

            /// <summary>An event has been won.</summary>
            Won,

            /// <summary>The writer has been shaken off in a free drive.</summary>
            Outrun,
        }

        private readonly struct Message
        {
            public readonly int Rival;
            public readonly When On;
            public readonly int Number;
            public readonly string Event;
            public readonly string Text;

            public Message(int rival, When on, int number, string about, string text)
            {
                Rival = rival;
                On = on;
                Number = number;
                Event = about;
                Text = text;
            }

            public string Key => $"Msg.{Rival}.{On}.{Number}{Event}";
        }

        private static readonly Message[] All =
        {
            new Message(RivalCatalog.Lena, When.Chapter, 1, null, "New here? The pass will explain itself."),
            new Message(RivalCatalog.Lena, When.BossReady, 1, null, "All right. Over the summit, both ways. Tonight."),
            new Message(RivalCatalog.Lena, When.BossBeaten, 1, null, "You read the map after all. Keep the paint."),
            new Message(RivalCatalog.Timo, When.Won, 0, "c1.timo", "I would have stopped in time. Probably."),
            new Message(RivalCatalog.Ole, When.Chapter, 2, null, "The road by the sea is free before six."),
            new Message(RivalCatalog.Ole, When.BossReady, 2, null, "I have ten minutes before the boats come in."),
            new Message(RivalCatalog.Ole, When.BossBeaten, 2, null, "Good. Now I can sleep in for once."),
            new Message(RivalCatalog.Mira, When.Won, 0, "c2.mira", "That was smooth. I was watching."),
            new Message(RivalCatalog.Jun, When.Chapter, 3, null, "Heard you left the coast. The city never closes."),
            new Message(RivalCatalog.Jun, When.BossReady, 3, null, "One ring, one yard. Come after midnight."),
            new Message(RivalCatalog.Jun, When.BossBeaten, 3, null, "The lights look different from second place."),
            new Message(RivalCatalog.Viktor, When.Won, 0, "c3.viktor", "Seven of them were asleep."),
            new Message(RivalCatalog.Greta, When.Chapter, 4, null, "Bring a jacket. And better tyres."),
            new Message(RivalCatalog.Greta, When.BossReady, 4, null, "The col is white. Just how I like it."),
            new Message(RivalCatalog.Greta, When.BossBeaten, 4, null, "You can stay up here if you want."),
            new Message(RivalCatalog.Deniz, When.Chapter, 5, null, "Welcome to the other side of the water."),
            new Message(RivalCatalog.Deniz, When.BossReady, 5, null, "From shore to shore, and then my garden."),
            new Message(RivalCatalog.Deniz, When.BossBeaten, 5, null, "Second across my own bridge. There is a first time."),
            new Message(RivalCatalog.Selin, When.Won, 0, "c5.selin", "I did wave. You were too far ahead to see it."),
            new Message(RivalCatalog.Rafael, When.Won, 0, "c6.rafael", "So that is what my engine sounds like from behind."),
            new Message(RivalCatalog.Boris, When.Chapter, 6, null, "Whatever you paid for that car, I paid more."),
            new Message(RivalCatalog.Boris, When.Won, 0, "c6.boris", "I want my money back."),
            new Message(RivalCatalog.Ada, When.BossReady, 6, null, "Now I have a reason to get up early."),
            new Message(RivalCatalog.Ada, When.BossBeaten, 6, null, "Take the car. It wants to be driven, not kept."),
            new Message(RivalCatalog.Lena, When.Outrun, 0, null, "You know my road better than I do."),
            new Message(RivalCatalog.Timo, When.Outrun, 0, null, "I missed the corner. All of them."),
            new Message(RivalCatalog.Ole, When.Outrun, 0, null, "I had fish in the boot. It counts."),
            new Message(RivalCatalog.Mira, When.Outrun, 0, null, "Nicely done. Mirror, signal, gone."),
            new Message(RivalCatalog.Jun, When.Outrun, 0, null, "Next time without traffic."),
            new Message(RivalCatalog.Viktor, When.Outrun, 0, null, "Fuel. It was the fuel."),
            new Message(RivalCatalog.Greta, When.Outrun, 0, null, "Try that again when it snows."),
            new Message(RivalCatalog.Deniz, When.Outrun, 0, null, "Tell nobody at the harbour."),
            new Message(RivalCatalog.Selin, When.Outrun, 0, null, "Bye, then!"),
            new Message(RivalCatalog.Rafael, When.Outrun, 0, null, "Interesting. Do it twice."),
            new Message(RivalCatalog.Ada, When.Outrun, 0, null, "I was only looking at the view. You were not."),
            new Message(RivalCatalog.Boris, When.Outrun, 0, null, "I shall buy a faster one."),
        };

        /// <summary>For the check that every line exists in both languages.</summary>
        public static IEnumerable<string> Texts()
        {
            foreach (Message message in All)
            {
                yield return message.Text;
            }
        }

        /// <summary>The next line somebody has to say, or false. Whatever is out of date is ticked off in silence.</summary>
        public static bool Next(CareerState state, out int rival, out string text)
        {
            rival = -1;
            text = null;
            if (!state.Begun)
            {
                return false;
            }

            int chapter = CareerRules.ChapterOf(state);
            foreach (Message message in All)
            {
                if (state.Given.Contains(message.Key) || !Due(state, message, chapter))
                {
                    continue;
                }

                state.Given.Add(message.Key);
                bool stale = message.On == When.Chapter && message.Number < chapter
                             || message.On == When.BossReady && message.Number < chapter
                             || message.On == When.BossBeaten && message.Number < chapter - 1;
                if (!stale)
                {
                    rival = message.Rival;
                    text = message.Text;
                    return true;
                }
            }

            return false;
        }

        private static bool Due(CareerState state, in Message message, int chapter)
        {
            switch (message.On)
            {
                case When.Chapter:
                    return chapter >= message.Number && state.Races > 0;
                case When.BossReady:
                    return chapter >= message.Number
                           && CareerRules.LockOf(state, EventCatalog.BossOf(message.Number)).Open;
                case When.BossBeaten:
                    return state.Beaten(EventCatalog.BossOf(message.Number).Id);
                case When.Won:
                    return state.Beaten(message.Event);
                default:
                    return state.Given.Contains("Outrun." + message.Rival);
            }
        }
    }
}

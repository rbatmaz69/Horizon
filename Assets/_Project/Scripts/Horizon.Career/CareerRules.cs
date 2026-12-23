using System.Collections.Generic;

namespace Horizon.Career
{
    /// <summary>Why something cannot be had yet. The menus turn it into a sentence.</summary>
    public struct Lock
    {
        public int Level;
        public int Credits;
        public int Finds;
        public int Stars;

        /// <summary>Chapter whose boss has to be beaten, or 0.</summary>
        public int Boss;

        public bool Open => Level == 0 && Credits == 0 && Finds == 0 && Stars == 0 && Boss == 0;
    }

    public enum RungKind
    {
        Credits,
        Car,
        Part,
        Look,
        Paint,
        Rim,
        Colour,
        Chapter,
    }

    /// <summary>One thing a driver level brings.</summary>
    public readonly struct Rung
    {
        public readonly RungKind Kind;
        public readonly int Index;
        public readonly int Second;

        public Rung(RungKind kind, int index, int second = 0)
        {
            Kind = kind;
            Index = index;
            Second = second;
        }
    }

    /// <summary>What the career allows, what it costs and what it pays. No state of its own.</summary>
    public static class CareerRules
    {
        // --- What an event pays -----------------------------------------------------------------------

        private static readonly int[] ClassCredits = { 1500, 3000, 5500, 9000, 14000 };
        private static readonly int[] ClassReputation = { 380, 600, 900, 1300, 1800 };

        private static float Length(EventSpec spec) =>
            0.65f + 0.35f * System.Math.Min(4f, System.Math.Max(0.6f, spec.Minutes / 2.5f));

        /// <summary>What winning it once pays, before anything extra. This is the number shown up front.</summary>
        public static int CreditsFor(EventSpec spec) =>
            Round(ClassCredits[(int)spec.Class] * Length(spec) * (spec.IsBoss ? 2f : 1f), 50);

        public static int ReputationFor(EventSpec spec) =>
            Round(ClassReputation[(int)spec.Class] * Length(spec) * (spec.IsBoss ? 2.5f : 1f), 10);

        private static float Share(EventSpec spec, RaceResult result)
        {
            if (!result.Finished)
            {
                return 0.2f;
            }

            int rank = spec.HasField ? result.Place - 1 : result.Medal;
            return rank <= 0 ? 1f : rank == 1 && result.Field != 2 ? 0.7f : rank == 2 ? 0.55f : 0.35f;
        }

        public static bool Won(EventSpec spec, RaceResult result) =>
            result.Finished && (spec.HasField ? result.Place == 1 : result.Medal == 0);

        /// <summary>The first star: on the podium of a field, home in a duel, or a medal of any colour.</summary>
        public static bool Placed(EventSpec spec, RaceResult result) =>
            result.Finished && (spec.HasField ? result.Place <= 3 : result.Medal <= 2);

        public static int StarBits(EventSpec spec, RaceResult result) =>
            (Placed(spec, result) ? 1 : 0) | (Won(spec, result) ? 2 : 0) | (result.Finished && result.BonusMet ? 4 : 0);

        /// <summary>Books a result and says, line by line, what it paid.</summary>
        public static List<PayLine> Book(CareerState state, EventSpec spec, RaceResult result)
        {
            var lines = new List<PayLine>();
            int credits = CreditsFor(spec);
            int reputation = ReputationFor(spec);
            float share = Share(spec, result);
            bool won = Won(spec, result);
            bool again = state.Beaten(spec.Id);

            // A race already won is worth driving again and not worth living off.
            float worth = again ? 0.6f : 1f;
            Pay(lines, result.Finished ? "Result" : "For trying", reputation * share * worth, credits * share * worth);

            if (won && !again)
            {
                Pay(lines, "First win", reputation * 0.5f, credits * 0.5f);
            }

            state.Stars.TryGetValue(spec.Id, out int had);
            int now = had | StarBits(spec, result);
            int fresh = Bits(now) - Bits(had);
            if (fresh > 0)
            {
                Pay(lines, "New stars", reputation * 0.25f * fresh, credits * 0.2f * fresh);
            }

            OwnedCar car = state.Current;
            if (car != null && car.Style > 0 && result.Finished)
            {
                Pay(lines, "Style", reputation * share * worth * 0.10f * car.Style / 100f, 0f);
            }

            state.Stars[spec.Id] = now;
            state.Races++;
            state.Wins += won ? 1 : 0;
            KeepBest(state, spec, result);
            foreach (PayLine line in lines)
            {
                state.Reputation += line.Reputation;
                state.Credits += line.Credits;
            }

            if (won && spec.IsBoss)
            {
                GiveBossGifts(state, spec.Chapter);
            }

            return lines;
        }

        private static void KeepBest(CareerState state, EventSpec spec, RaceResult result)
        {
            bool points = spec.Mode == RaceMode.Drift;
            float value = points ? result.Points : result.Seconds;
            if (!result.Finished || value <= 0f)
            {
                return;
            }

            bool had = state.Best.TryGetValue(spec.Id, out float best);
            if (!had || (points ? value > best : value < best))
            {
                state.Best[spec.Id] = value;
            }
        }

        /// <summary>Pays for something outside an event. Returns false when this one has been paid already.</summary>
        public static bool PayOnce(CareerState state, string key, int reputation, int credits)
        {
            if (!state.Given.Add(key))
            {
                return false;
            }

            state.Reputation += reputation;
            state.Credits += credits;
            return true;
        }

        // --- The open world ------------------------------------------------------------------------------

        private static readonly int[] SpotReputation = { 60, 100, 160 };
        private static readonly int[] SpotCredits = { 250, 500, 900 };

        public static int SpotStars(CareerState state)
        {
            int stars = 0;
            foreach (SpotSpec spot in SpotCatalog.All)
            {
                stars += state.StarsOf(spot.Id);
            }

            return stars;
        }

        /// <summary>Books what was done at a spot. Each star is paid once; the pay is nought when none was new.</summary>
        public static bool BookSpot(CareerState state, SpotSpec spot, float value, int stars, out PayLine pay)
        {
            state.Stars.TryGetValue(spot.Id, out int had);
            float worth = 1f + 0.35f * (spot.Chapter - 1);
            float reputation = 0f, credits = 0f;
            for (int i = 0; i < 3; i++)
            {
                if ((stars & 1 << i) != 0 && (had & 1 << i) == 0)
                {
                    reputation += SpotReputation[i] * worth;
                    credits += SpotCredits[i] * worth;
                }
            }

            pay = new PayLine(spot.Name, Round(reputation, 10), Round(credits, 50));
            state.Reputation += pay.Reputation;
            state.Credits += pay.Credits;
            if ((had | stars) != 0)
            {
                state.Stars[spot.Id] = had | stars;
            }

            bool best = !state.Best.TryGetValue(spot.Id, out float before)
                        || (spot.Kind == SpotKind.Section ? value < before : value > before);
            if (best)
            {
                state.Best[spot.Id] = value;
            }

            return best;
        }

        /// <summary>What shaking off a rival in a free drive pays: more for the first time with each of them.</summary>
        public static PayLine BookOutrun(CareerState state, int rival, CarClass with)
        {
            bool first = state.Given.Add("Outrun." + rival);
            float share = first ? 1f : 0.4f;
            var pay = new PayLine("Outrun", Round(ClassReputation[(int)with] * share, 10),
                Round(ClassCredits[(int)with] * share, 50));
            state.Reputation += pay.Reputation;
            state.Credits += pay.Credits;
            return pay;
        }

        private static void GiveBossGifts(CareerState state, int chapter)
        {
            if (!state.Given.Add("Boss." + chapter))
            {
                return;
            }

            foreach (GiftSpec gift in ChapterTable.All[chapter - 1].Gifts)
            {
                switch (gift.What)
                {
                    case GiftWhat.Paint:
                        state.BossPaints.Add(gift.Index);
                        break;
                    case GiftWhat.UniquePart:
                        state.UniqueParts.Add(gift.Index);
                        break;
                    case GiftWhat.Car:
                        GiveCar(state, gift.Index);
                        break;
                }
            }
        }

        private static void Pay(List<PayLine> lines, string label, float reputation, float credits) =>
            lines.Add(new PayLine(label, Round(reputation, 10), Round(credits, 10)));

        private static int Bits(int stars) => (stars & 1) + (stars >> 1 & 1) + (stars >> 2 & 1);

        private static int Round(float value, int to) => (int)System.Math.Round(value / to) * to;

        // --- Chapters and events ------------------------------------------------------------------------

        public static int StarsIn(CareerState state, int chapter)
        {
            int stars = 0;
            foreach (EventSpec spec in EventCatalog.All)
            {
                if (spec.Chapter == chapter && !spec.IsBoss)
                {
                    stars += state.StarsOf(spec.Id);
                }
            }

            return stars;
        }

        public static Lock LockOf(CareerState state, EventSpec spec)
        {
            var closed = new Lock();
            if (spec.Chapter > 1 && !state.Beaten(EventCatalog.BossOf(spec.Chapter - 1).Id))
            {
                closed.Boss = spec.Chapter - 1;
            }

            if (state.Level < spec.Level)
            {
                closed.Level = spec.Level;
            }

            if (spec.IsBoss)
            {
                int missing = ChapterTable.All[spec.Chapter - 1].StarsForBoss - StarsIn(state, spec.Chapter);
                closed.Stars = System.Math.Max(0, missing);
            }

            return closed;
        }

        /// <summary>The chapter being driven: the first whose boss still stands, or the last.</summary>
        public static int ChapterOf(CareerState state)
        {
            for (int chapter = 1; chapter < ChapterTable.Count; chapter++)
            {
                if (!state.Beaten(EventCatalog.BossOf(chapter).Id))
                {
                    return chapter;
                }
            }

            return ChapterTable.Count;
        }

        /// <summary>What to drive next: an open event not won yet, the boss as soon as he will race.</summary>
        public static EventSpec NextEvent(CareerState state)
        {
            int chapter = ChapterOf(state);
            EventSpec boss = EventCatalog.BossOf(chapter);
            if (boss != null && LockOf(state, boss).Open && !state.Beaten(boss.Id))
            {
                return boss;
            }

            EventSpec fewest = null;
            foreach (EventSpec spec in EventCatalog.All)
            {
                if (spec.Chapter != chapter || spec.IsBoss || !LockOf(state, spec).Open)
                {
                    continue;
                }

                if (!state.Beaten(spec.Id))
                {
                    return spec;
                }

                if (fewest == null || state.StarsOf(spec.Id) < state.StarsOf(fewest.Id))
                {
                    fewest = spec;
                }
            }

            return fewest;
        }

        // --- Cars -----------------------------------------------------------------------------------------

        public static Lock LockOfCar(CareerState state, int body, int finds)
        {
            CarOffer offer = CarCatalog.All[body];
            var closed = new Lock();
            if (state.CarOf(body) != null)
            {
                return closed;
            }

            if (state.Level < offer.Level)
            {
                closed.Level = offer.Level;
            }

            switch (offer.Source)
            {
                case CarSource.Boss:
                    closed.Boss = ChapterTable.Count;
                    break;
                case CarSource.Journal:
                    closed.Finds = finds < offer.Finds ? offer.Finds : 0;
                    break;
                default:
                    closed.Credits = state.Credits < offer.Price ? offer.Price : 0;
                    break;
            }

            return closed;
        }

        /// <summary>Buys a car, or takes one the journal owes. False, and nothing happens, when it may not.</summary>
        public static bool TakeCar(CareerState state, int body, int finds)
        {
            if (body < 0 || body >= CarCatalog.All.Length || state.CarOf(body) != null
                || !LockOfCar(state, body, finds).Open)
            {
                return false;
            }

            state.Credits -= CarCatalog.All[body].Price;
            GiveCar(state, body);
            return true;
        }

        public static bool Begin(CareerState state, int starter)
        {
            if (state.Begun || !CarCatalog.IsStarter(starter))
            {
                return false;
            }

            GiveCar(state, starter);
            state.Driving = starter;
            state.Credits = 1500;
            state.Begun = true;
            return true;
        }

        private static void GiveCar(CareerState state, int body)
        {
            if (state.CarOf(body) == null)
            {
                state.Cars.Add(new OwnedCar { Body = body, Paint = body % 5 });
            }
        }

        // --- Parts and looks -----------------------------------------------------------------------------

        public static Lock LockOfPart(CareerState state, OwnedCar car, PartKind kind, int stage)
        {
            var closed = new Lock();
            if (stage <= 0 || car.Bought[(int)kind] >= stage && stage <= PartCatalog.Stages)
            {
                return closed;
            }

            if (stage == PartCatalog.Unique)
            {
                if (!state.UniqueParts.Contains((int)kind))
                {
                    closed.Boss = BossWith(GiftWhat.UniquePart, (int)kind);
                }

                return closed;
            }

            int level = PartCatalog.LevelOf(kind, stage);
            closed.Level = state.Level < level ? level : 0;
            int price = PartCatalog.PriceOf(kind, stage, CarCatalog.All[car.Body].Class);
            closed.Credits = state.Credits < price ? price : 0;
            return closed;
        }

        /// <summary>Which chapter's boss gives this away; the last when none does.</summary>
        public static int BossWith(GiftWhat what, int index)
        {
            for (int i = 0; i < ChapterTable.All.Length; i++)
            {
                foreach (GiftSpec gift in ChapterTable.All[i].Gifts)
                {
                    if (gift.What == what && gift.Index == index)
                    {
                        return i + 1;
                    }
                }
            }

            return 0;
        }

        /// <summary>Fits a stage, buying it first when it has not been. Going back down is always free.</summary>
        public static bool FitPart(CareerState state, OwnedCar car, PartKind kind, int stage)
        {
            if (stage < 0 || stage > PartCatalog.Unique || !LockOfPart(state, car, kind, stage).Open)
            {
                return false;
            }

            if (stage == PartCatalog.Unique)
            {
                // Without a boss who gives one there is no such part, and a lock that says nought would be open.
                if (!state.UniqueParts.Contains((int)kind))
                {
                    return false;
                }
            }
            else if (stage > car.Bought[(int)kind])
            {
                state.Credits -= PartCatalog.PriceOf(kind, stage, CarCatalog.All[car.Body].Class);
                car.Bought[(int)kind] = stage;
            }

            car.Fitted[(int)kind] = stage;
            return true;
        }

        public static Lock LockOfLook(CareerState state, OwnedCar car, LookKind kind, int index)
        {
            var closed = new Lock();
            if (car.HasLook(kind, index))
            {
                return closed;
            }

            int level = LookCatalog.LevelOf(kind, index);
            closed.Level = state.Level < level ? level : 0;
            int price = LookCatalog.PriceOf(kind, index);
            closed.Credits = state.Credits < price ? price : 0;
            return closed;
        }

        public static bool FitLook(CareerState state, OwnedCar car, LookKind kind, int index)
        {
            if (index < 0 || index >= LookCatalog.CountOf(kind) || !LockOfLook(state, car, kind, index).Open)
            {
                return false;
            }

            if (!car.HasLook(kind, index))
            {
                state.Credits -= LookCatalog.PriceOf(kind, index);
                car.LookBought.Add((int)kind * 100 + index);
            }

            car.Look[(int)kind] = index;
            return true;
        }

        /// <param name="findsNeeded">Discoveries still asked for by the journal, nought when it asks for none.</param>
        public static Lock LockOfPaint(CareerState state, int paint, int findsNeeded)
        {
            var closed = new Lock();
            if (paint >= PaintTable.FirstBoss)
            {
                closed.Boss = state.BossPaints.Contains(paint) ? 0 : BossWith(GiftWhat.Paint, paint);
                return closed;
            }

            closed.Finds = findsNeeded;
            int level = PaintTable.PaintLevel(paint);
            closed.Level = state.Level < level ? level : 0;
            return closed;
        }

        public static Lock LockOfRim(CareerState state, int rim, int findsNeeded)
        {
            int level = PaintTable.RimLevel(rim);
            return new Lock { Finds = findsNeeded, Level = state.Level < level ? level : 0 };
        }

        // --- The ladder ------------------------------------------------------------------------------------

        public static int LevelCredits(int level) => level <= 1 ? 0 : 400 + level * 120;

        /// <summary>Everything a level brings, in the order the ladder shows it.</summary>
        public static List<Rung> RungsAt(int level)
        {
            var rungs = new List<Rung>();
            for (int i = 0; i < ChapterTable.All.Length; i++)
            {
                if (ChapterTable.All[i].FromLevel == level)
                {
                    rungs.Add(new Rung(RungKind.Chapter, i + 1));
                }
            }

            for (int i = 0; i < CarCatalog.All.Length; i++)
            {
                if (CarCatalog.All[i].Level == level)
                {
                    rungs.Add(new Rung(RungKind.Car, i));
                }
            }

            for (int kind = 0; kind < PartCatalog.Kinds; kind++)
            {
                for (int stage = 1; stage <= PartCatalog.Stages; stage++)
                {
                    if (PartCatalog.LevelOf((PartKind)kind, stage) == level)
                    {
                        rungs.Add(new Rung(RungKind.Part, kind, stage));
                    }
                }
            }

            for (int kind = 0; kind < LookCatalog.Kinds; kind++)
            {
                for (int i = 1; i < LookCatalog.CountOf((LookKind)kind); i++)
                {
                    if (LookCatalog.LevelOf((LookKind)kind, i) == level)
                    {
                        rungs.Add(new Rung(RungKind.Look, kind, i));
                    }
                }
            }

            for (int i = 0; i < PaintTable.FirstJournal; i++)
            {
                if (PaintTable.PaintLevel(i) == level && level > 1)
                {
                    rungs.Add(new Rung(RungKind.Paint, i));
                }
            }

            for (int i = 1; i < PaintTable.RimCount; i++)
            {
                if (PaintTable.RimLevel(i) == level)
                {
                    rungs.Add(new Rung(RungKind.Rim, i));
                }
            }

            if (level == PaintTable.CustomLevel)
            {
                rungs.Add(new Rung(RungKind.Colour, 0));
            }

            if (LevelCredits(level) > 0)
            {
                rungs.Add(new Rung(RungKind.Credits, LevelCredits(level)));
            }

            return rungs;
        }

        /// <summary>Pays the credits of every level reached since the last time, and says from which to which.</summary>
        public static bool TakeLevels(CareerState state, out int from, out int to)
        {
            from = state.LevelShown;
            to = state.Level;
            if (to <= from)
            {
                return false;
            }

            for (int level = from + 1; level <= to; level++)
            {
                state.Credits += LevelCredits(level);
            }

            state.LevelShown = to;
            return true;
        }
    }
}

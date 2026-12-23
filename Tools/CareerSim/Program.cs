using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Horizon.Career;

/// <summary>
/// Plays the career a thousand times without the game: dotnet run --project Tools/CareerSim
///
/// It cannot say whether a race is fun. It says whether anybody gets stuck, how long the way to the last boss
/// is, and how often somebody has to drive a race again only because money or level is missing.
/// </summary>
internal static class Program
{
    private static int faults;

    private static int Main()
    {
        CheckTables();
        CheckStore();
        Simulate();
        Console.WriteLine(faults == 0 ? "OK" : $"{faults} FAULTS");
        return faults == 0 ? 0 : 1;
    }

    private static void Fault(string text)
    {
        faults++;
        Console.WriteLine("FAULT: " + text);
    }

    private static void CheckTables()
    {
        for (int level = 1; level <= LevelCurve.MaxLevel; level++)
        {
            if (level > 1 && CareerRules.RungsAt(level).Count < 2)
            {
                Fault($"Level {level} brings nothing but credits.");
            }

            if (LevelCurve.LevelOf(LevelCurve.TotalAt(level)) != level)
            {
                Fault($"The level curve does not close at {level}.");
            }
        }

        for (int chapter = 1; chapter <= ChapterTable.Count; chapter++)
        {
            EventSpec boss = EventCatalog.BossOf(chapter);
            int stars = 3 * EventCatalog.All.Count(e => e.Chapter == chapter && !e.IsBoss);
            if (boss == null || ChapterTable.All[chapter - 1].StarsForBoss > stars * 2 / 3)
            {
                Fault($"Chapter {chapter}: no boss, or he asks for more than two thirds of the {stars} stars.");
            }
        }

        Console.WriteLine($"{EventCatalog.All.Count} events, {EventCatalog.All.Sum(e => e.Minutes):0} minutes of them once each, "
            + $"{LevelCurve.TotalAt(50)} reputation to level 50.");
    }

    private static void CheckStore()
    {
        string folder = Path.Combine(Path.GetTempPath(), "horizon-career-" + Guid.NewGuid());
        Directory.CreateDirectory(folder);
        var store = new CareerStore(folder);
        CareerState state = store.Load();
        CareerRules.Begin(state, 4);
        state.Reputation = 5000;
        state.Credits = 90000;
        state.Current.Plate = "A \"quote\" ü";
        state.Current.Tune[1, 2] = -0.25f;
        CareerRules.FitPart(state, state.Current, PartKind.Engine, 1);
        CareerRules.FitLook(state, state.Current, LookKind.Spoiler, 1);
        state.Stars["c1.first"] = 5;
        store.Save(state);
        string first = state.Write();
        if (store.Load().Write() != first)
        {
            Fault("A career does not come back as it was written.");
        }

        state.Credits = 1;
        store.Save(state);
        string file = Path.Combine(folder, CareerStore.FileName);
        string whole = File.ReadAllText(file);
        for (int cut = 0; cut < whole.Length; cut += 7)
        {
            File.WriteAllText(file, whole.Substring(0, cut));
            if (store.Load().Write() != first)
            {
                Fault($"Cut off after {cut} characters the copy was not used.");
                break;
            }
        }

        File.Delete(file);
        if (store.Load().Credits != 90000 - PartCatalog.PriceOf(PartKind.Engine, 1, CarClass.D) - LookCatalog.PriceOf(LookKind.Spoiler, 1))
        {
            Fault("With the file gone the copy was not used.");
        }

        Directory.Delete(folder, true);
        Console.WriteLine("Save file: round trip, cut off anywhere and missing all come back.");
    }

    private sealed class Outcome
    {
        public double Hours;
        public int Grind;
        public int WorstGrind;
        public int Level;
        public int Cars;
        public bool Done;
        public string StuckAt;
        public double[] BossAt = new double[7];
    }

    private static void Simulate()
    {
        foreach ((string name, double skill) in new[] { ("weak", 0.25), ("ordinary", 0.5), ("strong", 0.8) })
        {
            var all = new List<Outcome>();
            for (int seed = 0; seed < 334; seed++)
            {
                all.Add(Play(new Random(seed * 7919 + (int)(skill * 100)), skill));
            }

            int stuck = all.Count(o => !o.Done);
            if (stuck > 0)
            {
                Fault($"{name}: {stuck} of {all.Count} never finished, for example at {all.First(o => !o.Done).StuckAt}.");
            }

            double hours = all.Average(o => o.Hours);
            Console.WriteLine($"{name,-9} {hours,5:0.0} h ({all.Min(o => o.Hours):0.0} to {all.Max(o => o.Hours):0.0}), "
                + $"{all.Average(o => o.Grind),5:0.0} races again for level or money, {all.Max(o => o.WorstGrind)} in a row at worst, "
                + $"{all.Average(o => o.Cars):0.0} cars, level {all.Average(o => o.Level):0}; bosses at "
                + string.Join(" ", Enumerable.Range(1, 6).Select(c => all.Average(o => o.BossAt[c]).ToString("0.0"))) + " h");
            if (all.Max(o => o.WorstGrind) > 3)
            {
                Fault($"{name}: more than three races in a row that nobody would have wanted.");
            }

            if (name == "ordinary" && (hours < 12 || hours > 15))
            {
                Fault($"An ordinary driver needs {hours:0.0} hours and not twelve to fifteen.");
            }
        }

        foreach (CarOffer offer in CarCatalog.All)
        {
            if (offer.Level > LevelCurve.MaxLevel)
            {
                Fault($"{offer.Name} can never be had.");
            }
        }
    }

    private static int IndexOf(OwnedCar car)
    {
        int index = CarCatalog.All[car.Body].Index;
        for (int i = 0; i < PartCatalog.Kinds; i++)
        {
            index += PartCatalog.IndexGain((PartKind)i, car.Fitted[i]);
        }

        return index;
    }

    /// <summary>Races, spends, explores a little between races, and goes on until the last boss is beaten.</summary>
    private static Outcome Play(Random random, double skill)
    {
        var state = new CareerState();
        CareerRules.Begin(state, CarCatalog.Starters[random.Next(3)]);
        var outcome = new Outcome();
        double minutes = 6;
        int finds = 0;
        int spots = 0;
        int row = 0;
        for (int race = 0; race < 1500; race++)
        {
            // About one race in three somebody drives there instead of starting from the list, and finds something.
            if (random.NextDouble() < 0.33)
            {
                minutes += 4;
                if (finds < 96 && random.NextDouble() < 0.8)
                {
                    finds++;
                    CareerRules.PayOnce(state, "Find." + finds, CareerPay.FindReputation, CareerPay.FindCredits);
                }

                if (spots < 80 && random.NextDouble() < 0.8)
                {
                    // Nobody gets three stars at the first go: one, and with some luck the next.
                    CareerRules.BookSpot(state, SpotCatalog.All[spots % SpotCatalog.All.Count], 1f,
                        random.NextDouble() < skill ? 3 : 1, out _);
                    spots++;
                }

                if (random.NextDouble() < 0.12 * skill && state.Current != null)
                {
                    CareerRules.BookOutrun(state, random.Next(RivalCatalog.All.Length), CarCatalog.All[state.Driving].Class);
                }
            }

            Spend(state, finds);
            EventSpec next = Choose(state, out bool again);
            if (next == null)
            {
                outcome.StuckAt = $"chapter {CareerRules.ChapterOf(state)}, level {state.Level}, {state.Credits} credits";
                break;
            }

            OwnedCar car = CarFor(state, next.Class);
            row = again ? row + 1 : 0;
            outcome.Grind += again ? 1 : 0;
            outcome.WorstGrind = Math.Max(outcome.WorstGrind, row);
            state.Driving = car.Body;

            double strength = (Math.Min(IndexOf(car), CarClasses.CeilingOf(next.Class)) - CarClasses.FloorOf(next.Class))
                              / (double)(CarClasses.CeilingOf(next.Class) - CarClasses.FloorOf(next.Class));
            if (next.Class == CarClass.D || next.Class == CarClass.S)
            {
                strength = Math.Clamp((IndexOf(car) - CarClasses.CeilingOf(next.Class) + 100) / 100d, 0, 1);
            }

            double edge = 0.42 + 0.5 * skill + 0.25 * (strength - 0.5) - 0.9 * (next.Pace - 0.75) + (random.NextDouble() - 0.5) * 0.5;
            int place = edge > 0.5 ? 1 : edge > 0.38 ? 2 : edge > 0.25 ? 3 : 5;
            var result = new RaceResult
            {
                Finished = random.NextDouble() < 0.97, Place = next.Rivals == 1 ? Math.Min(2, place) : place,
                Field = next.Rivals + 1, Seconds = next.Minutes * 60f, Points = 1000f, Medal = Math.Min(3, place - 1),
                BonusMet = random.NextDouble() < 0.25 + 0.4 * skill,
            };
            CareerRules.Book(state, next, result);
            CareerRules.TakeLevels(state, out _, out _);

            // Loading, the grid, the result and a look at the garage.
            minutes += next.Minutes + 1.6;
            if (next.IsBoss && CareerRules.Won(next, result) && outcome.BossAt[next.Chapter] == 0)
            {
                outcome.BossAt[next.Chapter] = minutes / 60;
                if (next.Chapter == ChapterTable.Count)
                {
                    outcome.Done = true;
                    break;
                }
            }
        }

        outcome.Hours = minutes / 60;
        outcome.Level = state.Level;
        outcome.Cars = state.Cars.Count;
        return outcome;
    }

    private static OwnedCar CarFor(CareerState state, CarClass c) =>
        state.Cars.OrderBy(car => IndexOf(car) >= CarClasses.FloorOf(c) ? 0 : 1)
            .ThenByDescending(car => Math.Min(IndexOf(car), CarClasses.CeilingOf(c)))
            .First();

    private static EventSpec Choose(CareerState state, out bool again)
    {
        again = false;
        int chapter = CareerRules.ChapterOf(state);
        EventSpec boss = EventCatalog.BossOf(chapter);
        if (CareerRules.LockOf(state, boss).Open && Fits(state, boss))
        {
            return boss;
        }

        EventSpec open = EventCatalog.All.FirstOrDefault(e =>
            !e.IsBoss && !state.Beaten(e.Id) && CareerRules.LockOf(state, e).Open && Fits(state, e));
        if (open != null)
        {
            return open;
        }

        // Missing stars are something to go for; only a race with nothing left in it is one too many.
        EventSpec stars = EventCatalog.All.Where(e => !e.IsBoss && CareerRules.LockOf(state, e).Open
                                                      && state.StarsOf(e.Id) < 3 && Fits(state, e))
            .OrderByDescending(CareerRules.ReputationFor).FirstOrDefault();
        if (stars != null)
        {
            return stars;
        }

        again = true;
        return EventCatalog.All.Where(e => CareerRules.LockOf(state, e).Open && Fits(state, e))
            .OrderByDescending(CareerRules.CreditsFor).FirstOrDefault();
    }

    /// <summary>A car well below the class can start and will not win. Nobody would choose that.</summary>
    private static bool Fits(CareerState state, EventSpec spec) =>
        state.Cars.Any(car => IndexOf(car) >= CarClasses.FloorOf(spec.Class) - 25);

    private static void Spend(CareerState state, int finds)
    {
        for (int body = 0; body < CarCatalog.All.Length; body++)
        {
            if (CarCatalog.All[body].Source == CarSource.Journal)
            {
                CareerRules.TakeCar(state, body, finds);
            }
        }

        // A better car first, as soon as the class being driven asks for more than there is.
        int chapter = CareerRules.ChapterOf(state);
        CarClass wanted = EventCatalog.BossOf(chapter).Class;
        OwnedCar best = CarFor(state, wanted);
        int short_ = CarClasses.FloorOf(wanted) + 40 - IndexOf(best);
        if (short_ > 0)
        {
            foreach (int body in Enumerable.Range(0, CarCatalog.All.Length)
                         .Where(b => CarCatalog.All[b].Source == CarSource.Dealer && state.CarOf(b) == null
                                     && CarCatalog.All[b].Index > IndexOf(best) - 60 && CarCatalog.All[b].Index <= CarClasses.CeilingOf(wanted))
                         .OrderByDescending(b => CarCatalog.All[b].Index))
            {
                if (CareerRules.TakeCar(state, body, finds))
                {
                    break;
                }
            }
        }

        foreach (OwnedCar car in state.Cars.OrderByDescending(IndexOf).Take(2))
        {
            for (int kind = 0; kind < PartCatalog.Kinds; kind++)
            {
                int stage = car.Fitted[kind] + 1;
                if (stage <= PartCatalog.Stages && IndexOf(car) < CarClasses.CeilingOf(wanted)
                    && PartCatalog.PriceOf((PartKind)kind, stage, CarCatalog.All[car.Body].Class) < state.Credits * 0.4)
                {
                    CareerRules.FitPart(state, car, (PartKind)kind, stage);
                }
            }
        }
    }
}

using System;
using System.Collections.Generic;
using Horizon.Career;
using Horizon.Vehicle;
using UnityEngine;

namespace Horizon.Game
{
    /// <summary>
    /// The career as the running game holds it: loaded once, written whenever something was earned or bought,
    /// and asked by everything that has to know what is open.
    /// </summary>
    public static class CareerBook
    {
        private static CareerState state;
        private static CareerStore store;
        private static readonly Dictionary<int, VehicleConfig> built = new Dictionary<int, VehicleConfig>();

        /// <summary>Something was earned, bought, fitted or chosen.</summary>
        public static event Action Changed;

        public static CareerState State
        {
            get
            {
                if (state == null)
                {
                    store = new CareerStore(Application.persistentDataPath);
                    state = store.Load();
                    if (store.Problem != null)
                    {
                        Debug.LogWarning("[Horizon] " + store.Problem);
                    }
                }

                return state;
            }
        }

        /// <summary>A career to show or to test with. It is never written to the disk.</summary>
        public static void Use(CareerState borrowed)
        {
            state = borrowed;
            store = null;
            Forget();
            Changed?.Invoke();
        }

        public static void Save()
        {
            if (store != null && !store.Save(State))
            {
                Debug.LogWarning("[Horizon] The career could not be saved: " + store.Problem);
            }
        }

        /// <summary>Takes note of a change: levels are paid out, the file is written, the pages are told.</summary>
        public static void Commit()
        {
            if (CareerRules.TakeLevels(State, out _, out int to))
            {
                Notices.Post(string.Format(UiText.Of("Driver level {0}"), to));
            }

            Save();
            Changed?.Invoke();
        }

        private static readonly List<VehicleConfig> stale = new List<VehicleConfig>();

        /// <summary>
        /// Builds every car afresh the next time it is asked for. The old ones are kept until the time after,
        /// because one of them is under the player just now.
        /// </summary>
        public static void Forget()
        {
            foreach (VehicleConfig config in stale)
            {
                if (config != null && Application.isPlaying)
                {
                    UnityEngine.Object.Destroy(config);
                }
            }

            stale.Clear();
            stale.AddRange(built.Values);
            built.Clear();
        }

        /// <summary>Reputation and credits for something outside an event, once each.</summary>
        public static bool PayOnce(string key, int reputation, int credits)
        {
            if (!State.Begun || !CareerRules.PayOnce(State, key, reputation, credits))
            {
                return false;
            }

            Notices.Post(string.Format(UiText.Of("+{0} reputation  ·  +{1} credits"), reputation, Money(credits)));
            Commit();
            return true;
        }

        public static string Money(int credits) =>
            credits.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture)
                .Replace(",", UiText.Current == UiLanguage.German ? "." : ",");

        // --- The car being driven ------------------------------------------------------------------------

        public static OwnedCar CarOf(int body) => State.CarOf(body);

        /// <summary>The configuration of a car as its owner has built it; the works' own for one not owned.</summary>
        public static VehicleConfig ConfigOf(int body, VehicleConfig stock)
        {
            OwnedCar car = State.CarOf(body);
            if (car == null || stock == null)
            {
                return stock;
            }

            if (!built.TryGetValue(body, out VehicleConfig config) || config == null)
            {
                config = CarTuning.Build(stock, car.Fitted, SettingsOf(car));
                built[body] = config;
            }

            return config;
        }

        /// <summary>How a car of the player's own is dressed.</summary>
        public static CarLook LookOf(OwnedCar car)
        {
            if (car == null)
            {
                return null;
            }

            var look = new CarLook { Custom = car.Custom, Plate = car.Plate };
            Array.Copy(car.Look, look.Of, CarLook.Kinds);
            Array.Copy(car.VinylColours, look.VinylColours, look.VinylColours.Length);
            return look;
        }

        public static float[] SettingsOf(OwnedCar car)
        {
            var settings = new float[OwnedCar.Sliders];
            for (int i = 0; i < settings.Length; i++)
            {
                settings[i] = car.Tune[car.Setup, i];
            }

            return settings;
        }

        /// <summary>Makes an owned car the one that is driven, with its own paint and wheels.</summary>
        public static void Drive(int body)
        {
            OwnedCar car = State.CarOf(body);
            if (car == null)
            {
                return;
            }

            State.Driving = body;
            PlayerChoices.Car = body;
            PlayerChoices.Paint = car.Paint;
            PlayerChoices.Rim = car.Rim;
            PlayerChoices.Cabin = car.Cabin;
            PlayerChoices.Save();
            Save();
            Changed?.Invoke();
        }

        /// <summary>Remembers a paint, a wheel or a cabin on the car that wears it.</summary>
        public static void Wear(GiftKind kind, int index)
        {
            OwnedCar car = State.Current;
            if (car == null)
            {
                return;
            }

            switch (kind)
            {
                case GiftKind.Paint:
                    car.Paint = index;
                    car.Custom = -1;
                    break;
                case GiftKind.Rim:
                    car.Rim = index;
                    break;
                case GiftKind.Cabin:
                    car.Cabin = index;
                    break;
            }

            Save();
        }

        /// <summary>Puts the player into the car the career says they drive, whatever the settings remember.</summary>
        public static void Settle()
        {
            OwnedCar car = State.Current;
            PlayerChoices.Car = car != null ? car.Body : CarCatalog.Starters[0];
            PlayerChoices.Paint = car != null ? car.Paint : 0;
            PlayerChoices.Rim = car != null ? car.Rim : 0;
            PlayerChoices.Cabin = car != null ? car.Cabin : 0;
        }

        // --- What is open ----------------------------------------------------------------------------------

        public static Lock LockOf(GiftKind kind, int index)
        {
            int finds = Rewards.Missing(kind, index);
            switch (kind)
            {
                case GiftKind.Car:
                    if (State.CarOf(index) != null)
                    {
                        return default;
                    }

                    Lock car = CareerRules.LockOfCar(State, index, PlayerChoices.VisitedCount);
                    if (car.Open)
                    {
                        // To be had, and not yet taken: from the dealer, like every other car.
                        car.Credits = CarCatalog.All[index].Price > 0 ? CarCatalog.All[index].Price : 1;
                    }

                    return car;
                case GiftKind.Paint:
                    return CareerRules.LockOfPaint(State, index, finds);
                case GiftKind.Rim:
                    return CareerRules.LockOfRim(State, index, finds);
                default:
                    return new Lock { Finds = finds };
            }
        }

        public static bool IsOpen(GiftKind kind, int index) => LockOf(kind, index).Open;

        /// <summary>What a lock asks for, in words. Empty for one that is open.</summary>
        public static string Words(Lock closed)
        {
            var parts = new List<string>();
            if (closed.Boss > 0)
            {
                parts.Add(string.Format(UiText.Of("Beat {0}"), BossName(closed.Boss)));
            }

            if (closed.Level > 0)
            {
                parts.Add(string.Format(UiText.Of("Level {0}"), closed.Level));
            }

            if (closed.Stars > 0)
            {
                parts.Add(string.Format(UiText.Of("{0} more stars"), closed.Stars));
            }

            if (closed.Finds > 0)
            {
                parts.Add(string.Format(UiText.Of("{0} more discoveries"), closed.Finds));
            }

            if (closed.Credits > 1)
            {
                parts.Add(string.Format(UiText.Of("{0} credits"), Money(closed.Credits)));
            }

            return string.Join("  ·  ", parts);
        }

        public static string BossName(int chapter)
        {
            EventSpec boss = EventCatalog.BossOf(chapter);
            return boss != null && boss.Rival >= 0 ? RivalCatalog.All[boss.Rival].Name : "?";
        }
    }
}

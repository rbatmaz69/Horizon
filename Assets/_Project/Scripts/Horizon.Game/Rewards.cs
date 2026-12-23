using Horizon.World;

namespace Horizon.Game
{
    public enum GiftKind
    {
        Car = 0,
        Paint = 1,
        Rim = 2,
        Cabin = 3,
    }

    /// <summary>
    /// What the journey gives back: a paint, a rim or a car every few discoveries.
    ///
    /// <para>Everything counts the same, a view, a find, a photograph or a drive, so nobody has to do the part
    /// they do not care for. Only things that came with the journal are gifts. What was free before stays
    /// free, or an update would take a car away from somebody who was driving it.</para>
    /// </summary>
    public static class Rewards
    {
        public readonly struct Gift
        {
            public readonly int At;
            public readonly GiftKind Kind;

            /// <summary>As the save has it: a body, a paint, or a body plus one for its rim.</summary>
            public readonly int Index;

            public readonly string Name;

            public Gift(int at, GiftKind kind, int index, string name)
            {
                At = at;
                Kind = kind;
                Index = index;
                Name = name;
            }
        }

        public static readonly Gift[] All =
        {
            new Gift(3, GiftKind.Paint, 20, "Glacier"),
            new Gift(6, GiftKind.Rim, 11, "Moon"),
            new Gift(10, GiftKind.Car, 10, "Camper"),
            new Gift(14, GiftKind.Paint, 21, "Terracotta"),
            new Gift(18, GiftKind.Rim, 12, "Eight-spoke"),
            new Gift(23, GiftKind.Car, 11, "Rally"),
            new Gift(28, GiftKind.Paint, 22, "Blossom"),
            new Gift(34, GiftKind.Rim, 13, "Wire"),
            new Gift(40, GiftKind.Car, 12, "Roadster"),
            new Gift(47, GiftKind.Paint, 23, "Sea & Sand"),
            new Gift(55, GiftKind.Paint, 24, "Night & Gold"),
            new Gift(64, GiftKind.Paint, 25, "Sunset"),
            new Gift(69, GiftKind.Cabin, 1, "Cognac"),
            new Gift(74, GiftKind.Paint, 26, "Olive Grove"),
            new Gift(79, GiftKind.Cabin, 2, "Cream"),
            new Gift(84, GiftKind.Paint, 27, "Harbour Fog"),
            new Gift(90, GiftKind.Paint, 28, "Winter Light"),
        };

        public static int Last => All[All.Length - 1].At;

        /// <summary>How many things there are to do in this world.</summary>
        public static int TotalOf(WorldMap map) =>
            (map != null ? map.StopCount + map.MotifCount : 0) + ScenicDrives.All.Length + DriveTasks.All.Length;

        /// <summary>How many more discoveries until this may be used. Nought for everything that is free.</summary>
        public static int Missing(GiftKind kind, int index)
        {
            for (int i = 0; i < All.Length; i++)
            {
                if (All[i].Kind == kind && All[i].Index == index)
                {
                    int left = All[i].At - PlayerChoices.VisitedCount;
                    return left > 0 ? left : 0;
                }
            }

            return 0;
        }

        /// <summary>The next one to come, or false when every one of them has.</summary>
        public static bool TryNext(out Gift gift)
        {
            for (int i = 0; i < All.Length; i++)
            {
                if (All[i].At > PlayerChoices.VisitedCount)
                {
                    gift = All[i];
                    return true;
                }
            }

            gift = default;
            return false;
        }

        /// <summary>
        /// Writes a discovery down and says so, with whatever it brought. False if it was known already.
        /// </summary>
        public static bool Found(string key, string message, string name)
        {
            if (!PlayerChoices.MarkVisited(key))
            {
                return false;
            }

            if (message != null)
            {
                Notices.Post(string.Format(UiText.Of(message), UiText.Of(name)));
            }

            bool drive = key.StartsWith("Drive.", System.StringComparison.Ordinal);
            bool task = key.StartsWith("Task.", System.StringComparison.Ordinal);
            if (key.StartsWith("Task.Cover", System.StringComparison.Ordinal))
            {
                CareerBook.PayOnce("Found." + key, Horizon.Career.CareerPay.CoverReputation, Horizon.Career.CareerPay.CoverCredits);
            }

            CareerBook.PayOnce("Found." + key,
                drive ? Horizon.Career.CareerPay.DriveReputation : task ? Horizon.Career.CareerPay.TaskReputation
                    : Horizon.Career.CareerPay.FindReputation,
                drive ? Horizon.Career.CareerPay.DriveCredits : task ? Horizon.Career.CareerPay.TaskCredits
                    : Horizon.Career.CareerPay.FindCredits);

            for (int i = 0; i < All.Length; i++)
            {
                if (All[i].At == PlayerChoices.VisitedCount)
                {
                    Notices.Post(string.Format(UiText.Of("Your journal has earned you: {0}"), UiText.Of(All[i].Name)));
                }
            }

            return true;
        }
    }
}

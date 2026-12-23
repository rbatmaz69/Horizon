namespace Horizon.Career
{
    /// <summary>How much reputation stands behind each driver level.</summary>
    public static class LevelCurve
    {
        public const int MaxLevel = 50;

        /// <summary>What going from this level to the next one takes.</summary>
        public static int StepFrom(int level)
        {
            if (level >= MaxLevel)
            {
                return 0;
            }

            double step = 300d + 92d * System.Math.Pow(level, 1.22d);
            return (int)(System.Math.Round(step / 50d) * 50d);
        }

        /// <summary>All of the reputation a driver of this level has collected at the least.</summary>
        public static int TotalAt(int level)
        {
            int total = 0;
            for (int i = 1; i < level && i < MaxLevel; i++)
            {
                total += StepFrom(i);
            }

            return total;
        }

        public static int LevelOf(int reputation)
        {
            int level = 1;
            int left = reputation;
            while (level < MaxLevel && left >= StepFrom(level))
            {
                left -= StepFrom(level);
                level++;
            }

            return level;
        }

        /// <summary>How far into the present level, 0 to 1. The last level is always full.</summary>
        public static float Progress(int reputation)
        {
            int level = LevelOf(reputation);
            return level >= MaxLevel ? 1f : (reputation - TotalAt(level)) / (float)StepFrom(level);
        }
    }
}

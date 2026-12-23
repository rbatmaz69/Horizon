using System;

namespace Horizon.EditorTools
{
    /// <summary>
    /// Lets a batch run measure a part of its list, so several copies of the project can share a long
    /// measurement: <c>-benchPart 1/3</c> is the first third.
    /// </summary>
    internal static class BenchArguments
    {
        public static string Suffix { get; private set; } = string.Empty;

        public static void Range(int count, out int from, out int to)
        {
            from = 0;
            to = count;
            Suffix = string.Empty;
            string part = Value("-benchPart");
            string[] halves = part.Split('/');
            if (halves.Length == 2 && int.TryParse(halves[0], out int which)
                && int.TryParse(halves[1], out int parts) && parts > 0 && which > 0 && which <= parts)
            {
                from = count * (which - 1) / parts;
                to = count * which / parts;
                Suffix = "_" + which;
            }
        }

        public static string Value(string name)
        {
            string[] arguments = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(arguments, name);
            return at >= 0 && at + 1 < arguments.Length ? arguments[at + 1] : string.Empty;
        }
    }
}

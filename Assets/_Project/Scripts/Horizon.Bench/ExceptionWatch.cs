using UnityEngine;

namespace Horizon.EditorTools
{
    /// <summary>
    /// Counts what the game throws while a run plays it. An exception in one component stops nothing but that
    /// component, so a race is driven to its end under a display that died in the first frame.
    /// </summary>
    internal static class ExceptionWatch
    {
        private static string first;

        public static int Count { get; private set; }

        public static void Begin()
        {
            Count = 0;
            first = null;
            Application.logMessageReceived -= OnLog;
            Application.logMessageReceived += OnLog;
        }

        /// <summary>How many there were, with the first of them written out.</summary>
        public static int End()
        {
            Application.logMessageReceived -= OnLog;
            if (Count > 0)
            {
                Debug.LogWarning($"[Flow] WRONG {Count} exceptions, the first: {first}");
            }

            return Count > 0 ? 1 : 0;
        }

        private static void OnLog(string message, string trace, LogType type)
        {
            // The editor's own search throws while it indexes, and that is none of ours.
            if (type == LogType.Exception && trace.Contains("Horizon."))
            {
                first ??= message + "\n" + trace;
                Count++;
            }
        }
    }
}

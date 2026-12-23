using System.Collections.Generic;
using UnityEngine;

namespace Horizon.Game
{
    /// <summary>
    /// Things worth saying once, in the order they happened. <see cref="NoticeLine"/> is who says them.
    ///
    /// <para>On the game's own clock, so what is earned on a paused page is still there to be read after it.</para>
    /// </summary>
    public static class Notices
    {
        private const float Seconds = 4.5f;

        private static readonly Queue<string> waiting = new Queue<string>();
        private static string current;
        private static float until;

        /// <summary>Nothing on the line and nothing waiting.</summary>
        public static bool Quiet => waiting.Count == 0 && (current == null || Time.time >= until);

        public static void Post(string text)
        {
            waiting.Enqueue(text);
        }

        /// <summary>What to show now, or null.</summary>
        public static string Current
        {
            get
            {
                if (current != null && Time.time < until)
                {
                    return current;
                }

                current = waiting.Count > 0 ? waiting.Dequeue() : null;
                until = Time.time + (current != null && current.Length > 48 ? Seconds * 1.4f : Seconds);
                return current;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget()
        {
            waiting.Clear();
            current = null;
            until = 0f;
        }
    }
}

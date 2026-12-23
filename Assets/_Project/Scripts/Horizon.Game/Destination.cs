using UnityEngine;

namespace Horizon.Game
{
    /// <summary>
    /// The one place the player has asked to be shown the way to. A direction and a distance, never a route:
    /// which road to take is the drive. Not saved, because it belongs to a trip and not to a player.
    /// </summary>
    public static class Destination
    {
        public const float ArrivalMetres = 45f;

        public static readonly Color Tint = new Color(0.98f, 0.45f, 0.20f, 1f);

        public static bool Active { get; private set; }

        /// <summary>World XZ.</summary>
        public static Vector2 At { get; private set; }

        public static string Name { get; private set; }

        /// <summary>When the last one was reached, in unscaled seconds.</summary>
        public static float ReachedAt { get; private set; } = float.NegativeInfinity;

        public static void Set(Vector2 at, string name)
        {
            At = at;
            Name = name;
            Active = true;
        }

        public static void Clear()
        {
            Active = false;
            Name = null;
        }

        public static void Reach()
        {
            Clear();
            ReachedAt = Time.unscaledTime;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget()
        {
            Clear();
            ReachedAt = float.NegativeInfinity;
        }
    }
}

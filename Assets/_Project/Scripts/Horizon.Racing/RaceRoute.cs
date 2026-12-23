using System;
using UnityEngine;

namespace Horizon.Racing
{
    /// <summary>
    /// One course to race on: a centreline through the world with the width of the tarmac under it, and the
    /// line a fast car takes. Points stand at one even spacing, so a distance is an index and nothing is
    /// searched for.
    /// </summary>
    [Serializable]
    public sealed class RaceRoute
    {
        public string Id;
        public bool Loop;
        public float Step;

        /// <summary>Where the clock starts and where it stops, metres along. The same place on a circuit.</summary>
        public float StartAt;
        public float FinishAt;

        public Vector3[] Centre;

        /// <summary>Half the tarmac at each point, metres.</summary>
        public float[] Half;

        /// <summary>The racing line, metres to the right of the centre.</summary>
        public float[] Line;

        /// <summary>How sharply that line turns, one over metres, right positive.</summary>
        public float[] Bend;

        /// <summary>How the road curves up (a dip) or down (a crest), one over metres.</summary>
        public float[] Crest;

        public int Count => Centre != null ? Centre.Length : 0;

        public float Length => Loop ? Count * Step : (Count - 1) * Step;

        /// <summary>Metres raced in one go from start to finish.</summary>
        public float LapLength => Loop ? Length : FinishAt - StartAt;

        public float Wrap(float distance) =>
            Loop ? Mathf.Repeat(distance, Length) : Mathf.Clamp(distance, 0f, Length);

        private void Locate(float distance, out int from, out int to, out float share)
        {
            float at = Wrap(distance) / Step;
            from = Mathf.Min((int)at, Count - 1);
            to = Loop ? (from + 1) % Count : Mathf.Min(from + 1, Count - 1);
            share = at - from;
        }

        private static float Mix(float[] values, int from, int to, float share) =>
            values[from] + (values[to] - values[from]) * share;

        public float HalfAt(float distance)
        {
            Locate(distance, out int from, out int to, out float share);
            return Mix(Half, from, to, share);
        }

        public float LineAt(float distance)
        {
            Locate(distance, out int from, out int to, out float share);
            return Mix(Line, from, to, share);
        }

        public float BendAt(float distance)
        {
            Locate(distance, out int from, out int to, out float share);
            return Mix(Bend, from, to, share);
        }

        public Vector3 CentreAt(float distance)
        {
            Locate(distance, out int from, out int to, out float share);
            return Vector3.LerpUnclamped(Centre[from], Centre[to], share);
        }

        public Vector3 ForwardAt(float distance)
        {
            Locate(distance, out int from, out int to, out float share);
            int before = Loop ? (from - 1 + Count) % Count : Mathf.Max(0, from - 1);
            int after = Loop ? (to + 1) % Count : Mathf.Min(Count - 1, to + 1);
            Vector3 way = Vector3.LerpUnclamped(Centre[to] - Centre[before], Centre[after] - Centre[from], share);
            return way.sqrMagnitude > 1e-6f ? way.normalized : Vector3.forward;
        }

        public static Vector3 RightOf(Vector3 forward)
        {
            var right = new Vector3(forward.z, 0f, -forward.x);
            return right.sqrMagnitude > 1e-6f ? right.normalized : Vector3.right;
        }

        /// <summary>The point <paramref name="across"/> metres right of the centre.</summary>
        public Vector3 PointAt(float distance, float across) =>
            CentreAt(distance) + RightOf(ForwardAt(distance)) * across;

        /// <summary>
        /// Where along the course a point is, looked for near <paramref name="hint"/> only: a course that
        /// doubles back passes close to itself, and the nearest point of all is then on the wrong leg.
        /// </summary>
        public float Project(Vector3 point, float hint, float reach, out float across)
        {
            int middle = Mathf.RoundToInt(Wrap(hint) / Step);
            int span = Mathf.CeilToInt(reach / Step);
            float best = float.MaxValue;
            int nearest = Mathf.Clamp(middle, 0, Count - 1);
            for (int i = -span; i <= span; i++)
            {
                int at = middle + i;
                if (Loop)
                {
                    at = ((at % Count) + Count) % Count;
                }
                else if (at < 0 || at >= Count)
                {
                    continue;
                }

                float dx = Centre[at].x - point.x;
                float dz = Centre[at].z - point.z;
                float dy = (Centre[at].y - point.y) * 2f;
                float d = dx * dx + dz * dz + dy * dy;
                if (d < best)
                {
                    best = d;
                    nearest = at;
                }
            }

            Vector3 forward = ForwardAt(nearest * Step);
            Vector3 offset = point - Centre[nearest];
            float along = offset.x * forward.x + offset.z * forward.z;
            Vector3 right = RightOf(forward);
            across = offset.x * right.x + offset.z * right.z;
            return Wrap(nearest * Step + Mathf.Clamp(along, -Step, Step));
        }

        /// <summary>The nearest point of the whole course, for a car nobody knows anything about.</summary>
        public float ProjectAnywhere(Vector3 point, out float across) =>
            Project(point, Length * 0.5f, Length * 0.5f + Step, out across);

        /// <summary>From <paramref name="from"/> forward to <paramref name="to"/>, the short way on a loop.</summary>
        public float Delta(float from, float to)
        {
            float d = to - from;
            if (!Loop)
            {
                return d;
            }

            return Mathf.Repeat(d + Length * 0.5f, Length) - Length * 0.5f;
        }

        /// <summary>Where the car in <paramref name="slot"/> waits: two abreast, staggered by half a row.</summary>
        public void GridSlot(int slot, out float distance, out float across, float row = 5.5f)
        {
            distance = StartAt - 7f - slot * row;
            float half = HalfAt(distance);
            across = (slot % 2 == 0 ? -1f : 1f) * Mathf.Min(half * 0.45f, 3.4f);
        }
    }
}

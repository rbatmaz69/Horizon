using System.Collections.Generic;
using Horizon.Racing;
using Horizon.World;
using UnityEngine;

namespace Horizon.Game
{
    /// <summary>
    /// The line both maps draw over the roads: the way to the destination, found along the traffic's own lanes, or
    /// the course while a race is on.
    ///
    /// <para>It is only searched for when something asks for it, never every frame. A search looks at some fourteen
    /// hundred lanes and takes a millisecond or two.</para>
    /// </summary>
    public static class MapRoute
    {
        /// <summary>World XZ, from the car to the place.</summary>
        public static readonly List<Vector2> Points = new List<Vector2>(1024);

        /// <summary>The first point still ahead of the car.</summary>
        public static int From { get; private set; }

        /// <summary>Goes up whenever the line is another one, so that a map knows to draw again.</summary>
        public static int Version { get; private set; }

        /// <summary>Metres along the road from the car to the end of the line.</summary>
        public static float Metres { get; private set; }

        public static bool IsCourse { get; private set; }

        /// <summary>A place further than this from any lane is reached by a straight last piece.</summary>
        private const float OnTheRoad = 25f;

        private const float LaneChange = 12f;

        private static float[] cost;
        private static int[] cameFrom;
        private static bool[] done;
        private static readonly List<(float Cost, int Lane)> heap = new List<(float, int)>(512);
        private static readonly List<int> lanes = new List<int>(256);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear()
        {
            Points.Clear();
            From = 0;
            Metres = 0f;
            IsCourse = false;
            Version++;
        }

        public static void ShowCourse(RaceRoute route)
        {
            Clear();
            IsCourse = true;
            const float Every = 8f;
            float from = route.Loop ? 0f : route.StartAt;
            int count = Mathf.CeilToInt(route.LapLength / Every);
            for (int i = 0; i <= count; i++)
            {
                Vector3 at = route.CentreAt(from + Mathf.Min(route.LapLength, i * Every));
                Points.Add(new Vector2(at.x, at.z));
            }

            Metres = route.LapLength;
        }

        /// <summary>Finds the way. False when the roads do not lead there, and then there is no line.</summary>
        public static bool Find(TrafficNetwork network, Vector3 car, Vector3 forward, Vector2 to)
        {
            Clear();
            if (network == null || network.LaneCount == 0)
            {
                return false;
            }

            int first = Nearest(network, new Vector2(car.x, car.z), forward, out int firstAt, out _);
            int last = Nearest(network, to, Vector3.zero, out int lastAt, out float lastAway);
            if (first < 0 || last < 0 || !Search(network, first, firstAt, last, lastAt))
            {
                return false;
            }

            Points.Add(new Vector2(car.x, car.z));
            for (int i = 0; i < lanes.Count; i++)
            {
                int begin = i == 0 ? firstAt : 0;
                int end = i == lanes.Count - 1 ? lastAt : network.SampleCount(lanes[i]) - 1;
                for (int p = begin; p <= end; p++)
                {
                    Vector3 at = network.SampleAt(lanes[i], p);
                    var flat = new Vector2(at.x, at.z);
                    if ((Points[Points.Count - 1] - flat).sqrMagnitude > 25f)
                    {
                        Points.Add(flat);
                    }
                }
            }

            if (lastAway > OnTheRoad)
            {
                Points.Add(to);
            }

            Measure();
            Version++;
            return true;
        }

        /// <summary>Forgets what has been driven. Says how far the car is from the line.</summary>
        public static float Follow(Vector2 car)
        {
            if (IsCourse || Points.Count < 2)
            {
                return 0f;
            }

            float best = float.MaxValue;
            int at = From;
            int until = Mathf.Min(Points.Count - 1, From + 40);
            for (int i = From; i < until; i++)
            {
                Vector2 a = Points[i];
                Vector2 b = Points[i + 1];
                Vector2 along = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(car - a, along) / Mathf.Max(0.01f, along.sqrMagnitude));
                float away = (a + along * t - car).sqrMagnitude;
                if (away < best)
                {
                    best = away;
                    at = i;
                }
            }

            if (at != From)
            {
                for (int i = From; i < at; i++)
                {
                    Metres -= (Points[i + 1] - Points[i]).magnitude;
                }

                From = at;
                Version++;
            }

            return Mathf.Sqrt(best);
        }

        private static void Measure()
        {
            Metres = 0f;
            for (int i = 1; i < Points.Count; i++)
            {
                Metres += (Points[i] - Points[i - 1]).magnitude;
            }
        }

        private static int Nearest(TrafficNetwork network, Vector2 to, Vector3 forward, out int sample, out float away)
        {
            float best = float.MaxValue;
            int found = -1;
            sample = 0;
            away = float.MaxValue;
            for (int lane = 0; lane < network.LaneCount; lane++)
            {
                if (network.KindOf(lane) == TrafficLaneKind.Connector)
                {
                    continue;
                }

                int count = network.SampleCount(lane);
                for (int p = 0; p < count; p++)
                {
                    Vector3 at = network.SampleAt(lane, p);
                    float x = at.x - to.x;
                    float z = at.z - to.y;
                    float square = x * x + z * z;
                    if (square >= best + 400f)
                    {
                        // Samples stand far apart against how near the road can be. Nothing on the next few is nearer.
                        continue;
                    }

                    if (forward != Vector3.zero)
                    {
                        Vector3 along = network.SampleAt(lane, Mathf.Min(count - 1, p + 1))
                                        - network.SampleAt(lane, Mathf.Max(0, p - 1));
                        // The lane that goes the way the car is pointing, unless that one is far off.
                        square += along.x * forward.x + along.z * forward.z < 0f ? 900f : 0f;
                    }

                    if (square < best)
                    {
                        best = square;
                        found = lane;
                        sample = p;
                        away = Mathf.Sqrt(x * x + z * z);
                    }
                }
            }

            return found;
        }

        private static bool Search(TrafficNetwork network, int first, int firstAt, int last, int lastAt)
        {
            int count = network.LaneCount;
            if (cost == null || cost.Length != count)
            {
                cost = new float[count];
                cameFrom = new int[count];
                done = new bool[count];
            }

            lanes.Clear();
            if (first == last && firstAt <= lastAt)
            {
                lanes.Add(first);
                return true;
            }

            for (int i = 0; i < count; i++)
            {
                cost[i] = float.MaxValue;
                cameFrom[i] = -1;
                done[i] = false;
            }

            heap.Clear();
            // The cost of a lane is what it takes to reach its end.
            float left = network.LengthOf(first) * (1f - firstAt / (float)Mathf.Max(1, network.SampleCount(first) - 1));
            cost[first] = left;
            Push(left, first);
            while (heap.Count > 0)
            {
                int lane = Pop();
                if (done[lane])
                {
                    continue;
                }

                done[lane] = true;
                for (int e = 0; e < network.ExitCount(lane); e++)
                {
                    int next = network.ExitAt(lane, e);
                    float reached = cost[lane] + LaneChange * 0.1f + network.LengthOf(next);
                    if (next == last && (cameFrom[last] < 0 || reached < cost[last]))
                    {
                        cameFrom[last] = lane;
                        cost[last] = reached;
                        lanes.Add(last);
                        for (int at = lane; at >= 0; at = at == first ? -1 : cameFrom[at])
                        {
                            lanes.Add(at);
                        }

                        lanes.Reverse();
                        return true;
                    }

                    if (!done[next] && reached < cost[next])
                    {
                        cost[next] = reached;
                        cameFrom[next] = lane;
                        Push(reached, next);
                    }
                }
            }

            return false;
        }

        private static void Push(float value, int lane)
        {
            heap.Add((value, lane));
            int at = heap.Count - 1;
            while (at > 0 && heap[(at - 1) / 2].Cost > heap[at].Cost)
            {
                (heap[at], heap[(at - 1) / 2]) = (heap[(at - 1) / 2], heap[at]);
                at = (at - 1) / 2;
            }
        }

        private static int Pop()
        {
            int lane = heap[0].Lane;
            int end = heap.Count - 1;
            heap[0] = heap[end];
            heap.RemoveAt(end);
            for (int at = 0; ;)
            {
                int child = at * 2 + 1;
                if (child >= end)
                {
                    break;
                }

                if (child + 1 < end && heap[child + 1].Cost < heap[child].Cost)
                {
                    child++;
                }

                if (heap[at].Cost <= heap[child].Cost)
                {
                    break;
                }

                (heap[at], heap[child]) = (heap[child], heap[at]);
                at = child;
            }

            return lane;
        }
    }
}

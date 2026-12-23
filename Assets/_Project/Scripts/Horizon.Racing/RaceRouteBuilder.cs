using System.Collections.Generic;
using Horizon.World;
using UnityEngine;

namespace Horizon.Racing
{
    /// <summary>
    /// Puts a course together from stretches of the roads that are there, and finds the fast line through it.
    ///
    /// <para>Two stretches that do not meet are joined by a curve that leaves the one and enters the other in
    /// their own directions, which is what a corner in a city is.</para>
    /// </summary>
    public sealed class RaceRouteBuilder
    {
        private const float WantedStep = 5f;

        /// <summary>From the middle of a car to the edge of the tarmac, metres, that the line keeps.</summary>
        private const float Margin = 1.75f;

        private readonly List<Vector3> points = new List<Vector3>();
        private readonly List<float> halves = new List<float>();

        /// <summary>Adds a road from one distance to another, backwards if the second is the smaller.</summary>
        public RaceRouteBuilder Along(IRoadPath path, float from, float to, float half)
        {
            float length = Mathf.Abs(to - from);
            int steps = Mathf.Max(1, Mathf.CeilToInt(length / WantedStep));
            var leg = new List<Vector3>(steps + 1);
            for (int i = 0; i <= steps; i++)
            {
                leg.Add(path.GetPositionAtDistance(path.NormalizeDistance(Mathf.Lerp(from, to, i / (float)steps))));
            }

            Join(leg, half);
            return this;
        }

        private void Join(List<Vector3> leg, float half)
        {
            if (points.Count > 1)
            {
                Vector3 from = points[points.Count - 1];
                Vector3 fromWay = (from - points[points.Count - 2]).normalized;
                Vector3 to = leg[0];
                Vector3 toWay = (leg[1] - leg[0]).normalized;
                float gap = Vector3.Distance(from, to);
                if (gap > 1f)
                {
                    float reach = gap * 0.42f;
                    int steps = Mathf.Max(2, Mathf.CeilToInt(gap * 1.1f / WantedStep));
                    float before = halves[halves.Count - 1];
                    for (int i = 1; i < steps; i++)
                    {
                        float t = i / (float)steps;
                        float u = 1f - t;
                        points.Add(u * u * u * from + 3f * u * u * t * (from + fromWay * reach)
                                   + 3f * u * t * t * (to - toWay * reach) + t * t * t * to);
                        halves.Add(Mathf.Min(before, half));
                    }
                }
                else
                {
                    leg.RemoveAt(0);
                }
            }

            for (int i = 0; i < leg.Count; i++)
            {
                points.Add(leg[i]);
                halves.Add(half);
            }
        }

        /// <summary>
        /// Finishes it. <paramref name="start"/> and <paramref name="end"/> are metres from either end on an
        /// open course; on a loop only the start counts.
        /// </summary>
        public RaceRoute Build(string id, bool loop, float start, float end)
        {
            if (loop)
            {
                // The join back to the first point is one more gap to close.
                var first = new List<Vector3> { points[0], points[1] };
                Join(first, halves[0]);
                points.RemoveRange(points.Count - 2, 2);
                halves.RemoveRange(halves.Count - 2, 2);
                if (points.Count > 2 && Vector3.Distance(points[points.Count - 1], points[0]) < 1.5f)
                {
                    points.RemoveAt(points.Count - 1);
                    halves.RemoveAt(halves.Count - 1);
                }
            }

            Resample(loop, out Vector3[] centre, out float[] half, out float step);
            var route = new RaceRoute
            {
                Id = id,
                Loop = loop,
                Step = step,
                Centre = centre,
                Half = half,
                Line = new float[centre.Length],
                Bend = new float[centre.Length],
                Crest = new float[centre.Length],
            };
            route.StartAt = start;
            route.FinishAt = loop ? start : route.Length - end;
            FindLine(route);
            Measure(route);
            return route;
        }

        private void Resample(bool loop, out Vector3[] centre, out float[] half, out float step)
        {
            int n = points.Count;
            int spans = loop ? n : n - 1;
            var at = new float[spans + 1];
            for (int i = 0; i < spans; i++)
            {
                at[i + 1] = at[i] + Vector3.Distance(points[i], points[(i + 1) % n]);
            }

            float length = at[spans];
            int count = Mathf.Max(4, Mathf.RoundToInt(length / WantedStep));
            step = length / count;
            int kept = loop ? count : count + 1;
            centre = new Vector3[kept];
            half = new float[kept];
            int span = 0;
            for (int i = 0; i < kept; i++)
            {
                float d = Mathf.Min(i * step, length);
                while (span < spans - 1 && at[span + 1] < d)
                {
                    span++;
                }

                float t = Mathf.InverseLerp(at[span], at[span + 1], d);
                centre[i] = Vector3.Lerp(points[span], points[(span + 1) % n], t);
                half[i] = Mathf.Lerp(halves[span], halves[(span + 1) % n], t);
            }
        }

        /// <summary>
        /// The line that bends as little as the road allows. Each point is asked to lie where the curve
        /// through its neighbours would be smoothest, first over long strides and then over short ones, and is
        /// pushed back whenever that would take it off the tarmac.
        /// </summary>
        private static void FindLine(RaceRoute route)
        {
            int n = route.Count;
            var right = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                right[i] = RaceRoute.RightOf(route.ForwardAt(i * route.Step));
            }

            var spot = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                spot[i] = route.Centre[i];
                spot[i].y = 0f;
            }

            int At(int i) => route.Loop ? ((i % n) + n) % n : Mathf.Clamp(i, 0, n - 1);

            int[] strides = { 16, 11, 8, 5, 3, 2, 1 };
            foreach (int k in strides)
            {
                int rounds = k == 1 ? 40 : 90;
                for (int round = 0; round < rounds; round++)
                {
                    for (int j = 0; j < n; j++)
                    {
                        int i = (round & 1) == 0 ? j : n - 1 - j;
                        if (!route.Loop && (i < 2 * k && i < 4 || i > n - 5))
                        {
                            continue;
                        }

                        Vector3 want = (-spot[At(i - 2 * k)] + 4f * spot[At(i - k)]
                                        + 4f * spot[At(i + k)] - spot[At(i + 2 * k)]) / 6f;
                        Vector3 off = want - spot[i];
                        float room = Mathf.Max(0f, route.Half[i] - Margin);
                        float next = Mathf.Clamp(
                            route.Line[i] + 0.7f * (off.x * right[i].x + off.z * right[i].z), -room, room);
                        spot[i] += right[i] * (next - route.Line[i]);
                        route.Line[i] = next;
                    }
                }
            }
        }

        private static void Measure(RaceRoute route)
        {
            int n = route.Count;
            int At(int i) => route.Loop ? ((i % n) + n) % n : Mathf.Clamp(i, 0, n - 1);
            Vector3 Spot(int i)
            {
                int at = At(i);
                Vector3 p = route.Centre[at]
                            + RaceRoute.RightOf(route.ForwardAt(at * route.Step)) * route.Line[at];
                return p;
            }

            var bend = new float[n];
            var crest = new float[n];
            for (int i = 0; i < n; i++)
            {
                Vector3 a = Spot(i - 2), b = Spot(i), c = Spot(i + 2);
                Vector3 ab = b - a, bc = c - b;
                float rise = 0f;
                float runs = 0.5f * (new Vector2(ab.x, ab.z).magnitude + new Vector2(bc.x, bc.z).magnitude);
                if (At(i - 2) != i && At(i + 2) != i && runs > 0.1f)
                {
                    float cross = ab.z * bc.x - ab.x * bc.z;
                    float dot = ab.x * bc.x + ab.z * bc.z;
                    bend[i] = Mathf.Atan2(cross, dot) / runs;
                    rise = (bc.y / Mathf.Max(0.1f, new Vector2(bc.x, bc.z).magnitude)
                            - ab.y / Mathf.Max(0.1f, new Vector2(ab.x, ab.z).magnitude)) / runs;
                }

                crest[i] = rise;
            }

            for (int i = 0; i < n; i++)
            {
                route.Bend[i] = (bend[At(i - 1)] + 2f * bend[i] + bend[At(i + 1)]) * 0.25f;
                route.Crest[i] = (crest[At(i - 1)] + 2f * crest[i] + crest[At(i + 1)]) * 0.25f;
            }
        }
    }
}

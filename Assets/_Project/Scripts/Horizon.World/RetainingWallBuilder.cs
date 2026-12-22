using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Horizon.World
{
    /// <summary>
    /// A dry-stone wall at the foot of every bank that comes down to the verge.
    ///
    /// <para>The mirror of <see cref="GuardRailBuilder"/> and built from the same question asked the other
    /// way: that one looks a few metres past the verge for ground that has fallen away, this one for
    /// ground that has risen. So a hairpin is walled on the inside and railed on the outside, and moving
    /// the road moves both.</para>
    ///
    /// <para>The texture coordinates are metres along and metres up, which is what lets
    /// <c>Horizon/Ground</c> lay courses along a road that climbs.</para>
    /// </summary>
    public static class RetainingWallBuilder
    {
        private const float Step = 4f;

        /// <summary>
        /// How far past the verge the bank is measured, metres.
        ///
        /// <para>Past the shelf rather than at its edge. <c>MountainField</c> levels the ground for a good
        /// way beside every road, so at five metres there was no bank anywhere: 24 m of wall came out of
        /// the whole pass.</para>
        /// </summary>
        private const float ProbeDistance = 17f;

        /// <summary>How much higher than the verge it has to be there, metres.</summary>
        private const float RiseThreshold = 3.2f;

        private const float LowestWall = 0.65f;
        private const float HighestWall = 1.7f;

        /// <summary>
        /// And at its highest where a bake stands behind it, metres. The board starts at 1.02 m and is the
        /// one thing on a hairpin that says which way it goes.
        /// </summary>
        private const float BehindBake = 0.8f;

        /// <summary>Gap between the edge of the verge and the foot, metres.</summary>
        private const float Standoff = 0.45f;

        private const float Thickness = 0.5f;
        private const float Batter = 0.16f;
        private const float CopingHeight = 0.16f;
        private const float CopingOverhang = 0.07f;
        private const float Buried = 0.7f;

        /// <summary>Fewest steps worth a wall. Shorter than this it reads as rubble somebody left.</summary>
        private const int ShortestRun = 5;

        // The clearances GuardRailBuilder keeps, for the reasons it gives.
        private const float PortalClearance = 16f;
        private const float BridgeClearance = 12f;
        private const float ForecourtClearance = 48f;
        private const float JunctionClearance = 60f;

        public static Mesh Build(
            IRoadPath path,
            in RoadShape roadShape,
            MountainField field,
            RoadCourse course,
            float ceiling,
            out float metres)
        {
            metres = 0f;
            float length = path.Length;
            int steps = Mathf.Max(2, Mathf.CeilToInt(length / Step) + 1);

            var heights = new float[steps];
            var feet = new Vector3[steps];
            var outs = new Vector3[steps];
            var sketch = new Sketch();

            for (int side = -1; side <= 1; side += 2)
            {
                for (int step = 0; step < steps; step++)
                {
                    float distance = length * step / (steps - 1);
                    Vector3 centre = path.GetPositionAtDistance(distance);
                    Vector3 right = path.GetBankedRightAtDistance(
                        distance, roadShape.MaxBankDegrees, roadShape.FullBankRadius);
                    Vector3 up = Vector3.Cross(path.GetDirectionAtDistance(distance), right).normalized;
                    if (up.y < 0f)
                    {
                        up = -up;
                    }

                    feet[step] = centre + right * ((roadShape.OuterHalfWidth + Standoff) * side)
                                        - up * roadShape.ShoulderDrop;
                    outs[step] = Vector3.ProjectOnPlane(right * side, Vector3.up).normalized;
                    heights[step] = 0f;

                    if (centre.y > ceiling)
                    {
                        continue;
                    }

                    if (course != null
                        && (course.IsCoveredOrNear(distance, PortalClearance)
                            || course.IsBridged(distance, BridgeClearance)
                            || course.IsForecourt(distance, ForecourtClearance)
                            || course.IsJunction(distance, JunctionClearance)))
                    {
                        continue;
                    }

                    Vector3 probe = feet[step] + outs[step] * ProbeDistance;
                    float rise = field.HeightAt(probe.x, probe.z) - feet[step].y;
                    if (rise > RiseThreshold)
                    {
                        bool marked = path.GetRadiusAtDistance(distance, RoadSignBuilder.RadiusWindow)
                                          < RoadSignBuilder.BakeRadius * 1.4f
                                      && RoadSignBuilder.TurnSign(path, distance) == -side;
                        heights[step] = Mathf.Clamp(rise * 0.2f, LowestWall, marked ? BehindBake : HighestWall);
                    }
                }

                CloseGaps(heights);

                int from = 0;
                while (from < steps)
                {
                    if (heights[from] <= 0f)
                    {
                        from++;
                        continue;
                    }

                    int to = from;
                    while (to + 1 < steps && heights[to + 1] > 0f)
                    {
                        to++;
                    }

                    if (to - from + 1 >= ShortestRun)
                    {
                        Sweep(sketch, feet, outs, heights, from, to);
                        metres += (to - from) * Step;
                    }

                    from = to + 1;
                }
            }

            return sketch.ToMesh("RetainingWallMesh");
        }

        /// <summary>One or two steps without a bank in the middle of one is not a gap worth leaving.</summary>
        private static void CloseGaps(float[] heights)
        {
            for (int i = 1; i < heights.Length - 2; i++)
            {
                if (heights[i] <= 0f && heights[i - 1] > 0f && (heights[i + 1] > 0f || heights[i + 2] > 0f))
                {
                    heights[i] = LowestWall;
                }
            }
        }

        private static void Sweep(
            Sketch sketch, Vector3[] feet, Vector3[] outs, float[] heights, int from, int to)
        {
            for (int step = from; step < to; step++)
            {
                Section(step, out Vector3 foot0, out Vector3 lip0, out Vector3 back0, out float tall0);
                Section(step + 1, out Vector3 foot1, out Vector3 lip1, out Vector3 back1, out float tall1);

                float along0 = (step - from) * Step;
                float along1 = along0 + Step;
                Vector3 toRoad = -(outs[step] + outs[step + 1]).normalized;
                Vector3 rise = Vector3.up * CopingHeight;
                Vector3 over = toRoad * CopingOverhang;

                // Face, then the coping: its edge, its top, and the strip of shadow under its lip.
                sketch.Quad(foot0, foot1, lip0, lip1, toRoad + Vector3.up * 0.1f,
                    along0, along1, -Buried, -Buried, tall0, tall1);
                sketch.Quad(lip0 + over, lip1 + over, lip0 + over + rise, lip1 + over + rise, toRoad,
                    along0, along1, 0.02f, 0.02f, 0.18f, 0.18f);
                sketch.Quad(lip0 + over + rise, lip1 + over + rise, back0 + rise, back1 + rise, Vector3.up,
                    along0, along1, 0.02f, 0.02f, 0.36f, 0.36f);
                sketch.Quad(lip0, lip1, lip0 + over, lip1 + over, Vector3.down,
                    along0, along1, 0.02f, 0.02f, 0.05f, 0.05f);

                // And a back, for the lengths where the bank dips behind it.
                sketch.Quad(back0 + rise, back1 + rise, back0 - Vector3.up * (tall0 + Buried),
                    back1 - Vector3.up * (tall1 + Buried), -toRoad, along0, along1, tall0, tall1, 0f, 0f);

                if (step == from)
                {
                    End(foot0, lip0, back0, tall0, outs[step], outs[step + 1], feet[step] - feet[step + 1]);
                }

                if (step + 1 == to)
                {
                    End(foot1, lip1, back1, tall1, outs[step + 1], outs[step], feet[step + 1] - feet[step]);
                }
            }

            void Section(int step, out Vector3 foot, out Vector3 lip, out Vector3 back, out float tall)
            {
                // Smoothed over its neighbours and brought down at both ends, or the coping is a saw.
                float sum = 0f;
                float weight = 0f;
                for (int k = -3; k <= 3; k++)
                {
                    int at = Mathf.Clamp(step + k, from, to);
                    sum += heights[at] * (4 - Mathf.Abs(k));
                    weight += 4 - Mathf.Abs(k);
                }

                float ends = Mathf.Clamp01((Mathf.Min(step - from, to - step) + 0.4f) / 3f);
                tall = Mathf.Max(0.35f, sum / weight * Mathf.SmoothStep(0f, 1f, ends));

                foot = feet[step] - Vector3.up * Buried;
                lip = feet[step] + outs[step] * (Batter * tall) + Vector3.up * tall;
                back = lip + outs[step] * Thickness;
            }

            void End(Vector3 foot, Vector3 lip, Vector3 back, float tall, Vector3 o, Vector3 _, Vector3 away)
            {
                Vector3 rise = Vector3.up * CopingHeight;
                sketch.Quad(foot, foot + o * Thickness, lip + rise, back + rise, away,
                    0f, Thickness, -Buried, -Buried, tall, tall);
            }
        }

        private sealed class Sketch
        {
            private readonly List<Vector3> vertices = new List<Vector3>(4096);
            private readonly List<Vector3> normals = new List<Vector3>(4096);
            private readonly List<Vector2> uvs = new List<Vector2>(4096);
            private readonly List<int> triangles = new List<int>(6144);

            /// <summary>A quad over two ends of a sweep, turned to look towards <paramref name="facing"/>.</summary>
            public void Quad(Vector3 low0, Vector3 low1, Vector3 high0, Vector3 high1, Vector3 facing,
                float along0, float along1, float up0, float up1, float top0, float top1)
            {
                int start = vertices.Count;
                Vector3 normal = Vector3.Cross(high0 - low0, low1 - low0).normalized;
                bool turned = Vector3.Dot(normal, facing) < 0f;
                normal = turned ? -normal : normal;

                vertices.Add(low0);
                vertices.Add(low1);
                vertices.Add(high0);
                vertices.Add(high1);
                uvs.Add(new Vector2(along0, up0));
                uvs.Add(new Vector2(along1, up1));
                uvs.Add(new Vector2(along0, top0));
                uvs.Add(new Vector2(along1, top1));
                for (int i = 0; i < 4; i++)
                {
                    normals.Add(normal);
                }

                Triangle(start, start + 2, start + 1, turned);
                Triangle(start + 1, start + 2, start + 3, turned);
            }

            private void Triangle(int a, int b, int c, bool turned)
            {
                triangles.Add(a);
                triangles.Add(turned ? c : b);
                triangles.Add(turned ? b : c);
            }

            public Mesh ToMesh(string name)
            {
                if (triangles.Count == 0)
                {
                    return null;
                }

                var mesh = new Mesh { name = name };
                mesh.indexFormat = vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetUVs(0, uvs);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}

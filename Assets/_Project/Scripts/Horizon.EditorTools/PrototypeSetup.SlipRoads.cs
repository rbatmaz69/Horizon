using System.Collections.Generic;
using Horizon.Core;
using Horizon.Racing;
using Horizon.World;
using UnityEditor;
using UnityEngine;

namespace Horizon.EditorTools
{
    public static partial class PrototypeSetup
    {
        private const float SlipHalfWidth = 5.2f;
        private const float SlipStep = 2.5f;

        /// <summary>
        /// Tarmac wherever a course cuts the corner between two roads.
        ///
        /// <para>A fork's mouth is as wide as its two roads need, and somebody turning off at a hundred and fifty
        /// swings out long before it: over the verge, down half a metre onto the grass and up again into the other
        /// road. Rivals took off there. It is asked of the finished ground with rays, course by course, and what is
        /// laid for one is found by the next.</para>
        /// </summary>
        private static void BuildSlipRoads(Transform parent, RaceRouteSet routes, PrototypeMaterials materials)
        {
            Physics.SyncTransforms();
            int laid = 0;
            float metres = 0f;
            for (int r = 0; r < routes.Count; r++)
            {
                RaceRoute route = routes[r];
                float from = -1f, last = -1f;
                for (float d = SlipStep * 6f; d < route.Length - SlipStep * 6f; d += SlipStep)
                {
                    // A line that brushes the inside of a hairpin has one wheel on the verge. This is all of the car.
                    bool hole = true;
                    float towards = -Mathf.Sign(route.LineAt(d));
                    for (int c = 0; c <= 2 && hole; c++)
                    {
                        hole = !OnTarmac(SlipPoint(route, d, towards * c * 1.4f), out _, out bool ground) && ground;
                    }

                    if (hole)
                    {
                        from = from < 0f ? d : from;
                        last = d;
                    }

                    if (from >= 0f && (d - last > 9f || d + SlipStep >= route.Length - SlipStep * 6f))
                    {
                        if (last - from < 90f)
                        {
                            if (LaySlipRoad(parent, route, from, last, laid, materials))
                            {
                                laid++;
                                metres += last - from;
                                Physics.SyncTransforms();
                            }
                        }
                        else
                        {
                            Debug.LogWarning($"[Horizon] {route.Id} runs over open ground for {last - from:0} m from {from:0} m.");
                        }

                        from = -1f;
                    }
                }
            }

            Debug.Log($"[Horizon] Slip roads: {laid}, {metres:0} m of tarmac where a course cuts between two roads.");
        }

        private static Vector3 SlipPoint(RaceRoute route, float d, float aside) =>
            route.PointAt(d, route.LineAt(d) + aside);

        /// <summary>Whether there is tarmac here. <paramref name="ground"/> is false over a bridge's edge or nothing at all.</summary>
        private static bool OnTarmac(Vector3 at, out float height, out bool ground)
        {
            ground = Physics.Raycast(at + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 7f, ~0, QueryTriggerInteraction.Ignore);
            height = ground ? hit.point.y : at.y;
            if (!ground)
            {
                return false;
            }

            // What nobody tagged drives like tarmac, streets and bridge decks among it.
            var surface = hit.collider.GetComponent<GroundSurface>();
            return surface == null || surface.KindAt(hit.triangleIndex) == SurfaceKind.Asphalt;
        }

        private static bool LaySlipRoad(Transform parent, RaceRoute route, float from, float to, int number,
            PrototypeMaterials materials)
        {
            const int columns = 7;
            from -= SlipStep * 5f;
            to += SlipStep * 5f;
            int rows = Mathf.RoundToInt((to - from) / SlipStep) + 1;
            var points = new Vector3[rows, columns];
            for (int c = 0; c < columns; c++)
            {
                float aside = (c / (columns - 1f) * 2f - 1f) * SlipHalfWidth;
                int before = -1;
                for (int i = 0; i < rows; i++)
                {
                    float d = from + i * SlipStep;

                    // Narrow at both ends, so that no corner of it hangs out over the grass.
                    float full = Mathf.SmoothStep(0.25f, 1f, Mathf.Min(i, rows - 1 - i) / 6f);
                    Vector3 at = SlipPoint(route, d, aside * full);
                    bool tarmac = OnTarmac(at, out float height, out _);
                    points[i, c] = new Vector3(at.x, height + 0.02f, at.z);
                    if (!tarmac && i < rows - 1)
                    {
                        continue;
                    }

                    if (!tarmac)
                    {
                        // Never came onto the other road: this side of it stays level with the course.
                        points[i, c].y = before >= 0 ? points[before, c].y + (route.PointAt(d, 0f).y - route.PointAt(from + before * SlipStep, 0f).y)
                            : float.NaN;
                    }

                    for (int k = before + 1; k < i && !float.IsNaN(points[i, c].y); k++)
                    {
                        float start = before >= 0 ? points[before, c].y : points[i, c].y;
                        points[k, c].y = Mathf.Lerp(start, points[i, c].y, before >= 0 ? (k - before) / (float)(i - before) : 1f);
                    }

                    before = i;
                }
            }

            // A column that found no road at all goes with its neighbour towards the middle.
            for (int c = columns / 2 - 1; c >= 0; c--)
            {
                Borrow(c, c + 1);
            }

            for (int c = columns / 2 + 1; c < columns; c++)
            {
                Borrow(c, c - 1);
            }

            void Borrow(int c, int other)
            {
                for (int i = 0; i < rows; i++)
                {
                    if (float.IsNaN(points[rows - 1, c].y) || Mathf.Abs(points[i, c].y - points[i, other].y) > 0.25f)
                    {
                        points[i, c].y = points[i, other].y;
                    }
                }

                if (float.IsNaN(points[rows - 1, c].y))
                {
                    points[rows - 1, c].y = points[rows - 1, other].y;
                }
            }

            if (float.IsNaN(points[rows - 1, columns / 2].y))
            {
                Debug.LogWarning($"[Horizon] No slip road on {route.Id} from {from:0} m: it joins nothing.");
                return false;
            }

            var buffer = new VegetationMeshBuffer(2);
            for (int i = 0; i + 1 < rows; i++)
            {
                for (int c = 0; c + 1 < columns; c++)
                {
                    buffer.AddQuadFacing(0, points[i, c], points[i + 1, c], points[i + 1, c + 1], points[i, c + 1], Vector3.up);
                }

                Edge(points[i, 0], points[i + 1, 0], -1f);
                Edge(points[i, columns - 1], points[i + 1, columns - 1], 1f);
            }

            void Edge(Vector3 a, Vector3 b, float side)
            {
                Vector3 along = b - a;
                Vector3 outward = new Vector3(along.z, 0f, -along.x).normalized * side * 1.3f + Vector3.down * 0.62f;
                buffer.AddQuadFacing(1, a, b, b + outward, a + outward, Vector3.up);
            }

            buffer.MergeTinted(new Color?[] { new Color(0.094f, 0.090f, 0.094f), new Color(0.42f, 0.38f, 0.33f) });
            string name = "SlipRoad" + number;
            Mesh mesh = HorizonAssetUtility.ReplaceAsset(buffer.ToMesh(name + "Mesh", new List<int>()), $"{GeneratedFolder}/{name}Mesh.asset");
            GameObject made = CreateMeshObject(parent, name, mesh, new[] { materials.RoadTint },
                surfaces: new[] { SurfaceKind.Asphalt });
            WorldChunk chunk = made.AddComponent<WorldChunk>();
            chunk.RecalculateBounds();
            chunk.SetBounds(chunk.Center, 100000f);
            Vector3 middle = points[rows / 2, columns / 2];
            Vector3 way = (points[rows / 2 + 1, columns / 2] - points[rows / 2 - 1, columns / 2]).normalized;
            AddEye(made, points[0, columns / 2] - way * 18f + Vector3.up * 2.4f, middle);
            Debug.Log($"[Horizon] {name}: {route.Id}, {from:0} to {to:0} m, at {middle:0}.");
            return true;
        }
    }
}

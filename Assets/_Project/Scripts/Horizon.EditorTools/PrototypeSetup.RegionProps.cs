using System;
using System.Collections.Generic;
using Horizon.World;
using UnityEditor;
using UnityEngine;

namespace Horizon.EditorTools
{
    // What tells each region apart, and where it stands. Drawn by RegionPropMeshes.
    //
    // Planned before the terrain and built after it: the vegetation has to know what ground is taken before
    // it plants anything, and the props have to know the finished surface before they can stand on it.
    public static partial class PrototypeSetup
    {
        /// <summary>One group wanted along a stretch of road, and how much ground it takes.</summary>
        private sealed class PropWish
        {
            public string Name;
            public IRoadPath Path;
            public RoadShape Shape;
            public RoadCourse Course;
            public float From;
            public float To;
            public int Count = 1;

            /// <summary>-1 or 1 for one hand of the road, 0 for whichever is better.</summary>
            public int Side;

            /// <summary>Ground taken: half across, towards the road, and away from it.</summary>
            public Vector3 Reach;

            /// <summary>How far past the paved edge the front of it may stand.</summary>
            public float Near = 5f;
            public float Far = 60f;

            /// <summary>How much the ground under it may rise or fall from its middle.</summary>
            public float Uneven = 2.5f;
            public float Below = 4f;
            public float Above = 14f;

            /// <summary>Wants a bank behind it, not a level piece of ground.</summary>
            public bool AgainstBank;

            /// <summary>Wants open water within this distance.</summary>
            public float Water;

            public Action<PropSketch, PlantPlacement, PlantRandom> Draw;
            public Action<Transform, PlantPlacement, int> After;

            /// <summary>What this is called in the journal, if finding it counts.</summary>
            public string Find;
        }

        /// <summary>
        /// The field, asked once per three metres. Looking for a place asks after the same ground hundreds of
        /// times over, and one answer of the field's costs a walk through every road sample in reach.
        /// </summary>
        private sealed class GroundProbe
        {
            private const float Grain = 3f;
            private readonly MountainField field;
            private readonly Dictionary<long, Vector2> known = new Dictionary<long, Vector2>();

            public GroundProbe(MountainField field)
            {
                this.field = field;
            }

            public float HeightAt(float x, float z) => At(x, z).x;

            public float DistanceToRoad(float x, float z) => At(x, z).y;

            public bool IsUnderWater(float x, float z, float y, float freeboard = 0f) =>
                field.IsUnderWater(x, z, y, freeboard);

            private Vector2 At(float x, float z)
            {
                int column = Mathf.RoundToInt(x / Grain);
                int row = Mathf.RoundToInt(z / Grain);
                long key = ((long)column << 32) ^ (uint)row;
                if (!known.TryGetValue(key, out Vector2 answer))
                {
                    answer = new Vector2(field.HeightAt(column * Grain, row * Grain),
                        field.DistanceToRoad(column * Grain, row * Grain));
                    known[key] = answer;
                }

                return answer;
            }
        }

        private sealed class PropGroup
        {
            public string Name;
            public PropWish Wish;
            public PlantPlacement Place;
            public Vector3 Eye;
            public Vector3 LookAt;

            /// <summary>Metres from the edge of its road to the near edge of it.</summary>
            public float Off;
        }

        private sealed class PropPlan
        {
            public readonly List<PropGroup> Groups = new List<PropGroup>();

            /// <summary>x and z of ground nothing may grow on, and its radius in y.</summary>
            public readonly List<Vector3> Clearings = new List<Vector3>();
        }

        private static PropPlan PlanRegionProps(
            IReadOnlyList<PropWish> wishes, GroundProbe field, IReadOnlyList<TownBuild> towns)
        {
            var plan = new PropPlan();
            var missing = new List<string>();

            foreach (PropWish wish in wishes)
            {
                int found = 0;
                float window = (wish.To - wish.From) / wish.Count;
                for (int i = 0; i < wish.Count; i++)
                {
                    float from = wish.From + window * i;
                    if (!TryPlaceProp(wish, from, from + window, field, towns, plan, out PropGroup group))
                    {
                        continue;
                    }

                    group.Name = $"{wish.Name}{found}";
                    plan.Groups.Add(group);
                    found++;
                    Clear(plan, group, wish);
                }

                if (found < wish.Count)
                {
                    missing.Add($"{wish.Name} {found}/{wish.Count}");
                }
            }

            if (missing.Count > 0)
            {
                Debug.LogWarning("[Horizon] Region props without a place to stand: " + string.Join(", ", missing)
                                 + ". Their stretch of road has no ground level, dry and clear enough — widen "
                                 + "From/To or Far on the wish.");
            }

            return plan;
        }

        private static bool TryPlaceProp(
            PropWish wish, float from, float to, GroundProbe field, IReadOnlyList<TownBuild> towns,
            PropPlan plan, out PropGroup best)
        {
            best = null;
            float bestScore = float.MaxValue;
            float half = wish.Shape.OuterHalfWidth;
            float length = wish.Reach.x;
            RoadCourse course = wish.Course;

            for (float d = from; d <= to; d += 11f)
            {
                float along = wish.Path.NormalizeDistance(d);
                if (course.IsCoveredOrNear(along, length + 25f) || course.IsBridged(along, length + 20f)
                    || course.IsForecourt(along, length + 45f) || course.IsJunction(along, length + 30f))
                {
                    continue;
                }

                Vector3 road = wish.Path.GetPositionAtDistance(along);
                Vector3 right = wish.Path.GetRightAtDistance(along);
                Vector3 ahead = wish.Path.GetDirectionAtDistance(along);

                for (int side = -1; side <= 1; side += 2)
                {
                    if (wish.Side != 0 && wish.Side != side)
                    {
                        continue;
                    }

                    for (float off = wish.Near; off <= wish.Far; off += 5f)
                    {
                        Vector3 at = road + right * (side * (half + off + wish.Reach.y));
                        at.y = field.HeightAt(at.x, at.z);
                        if (at.y < road.y - wish.Below || at.y > road.y + wish.Above)
                        {
                            continue;
                        }

                        Vector3 toRoad = Vector3.ProjectOnPlane(right * -side, Vector3.up).normalized;
                        var place = new PlantPlacement(at, Vector3.up, Mathf.Atan2(toRoad.x, toRoad.z), 1f,
                            (uint)(Mathf.RoundToInt(at.x) * 73856093 ^ Mathf.RoundToInt(at.z) * 19349663));

                        if (!Fits(wish, place, field, towns, plan, half, out float uneven))
                        {
                            continue;
                        }

                        float score = uneven + off * 0.06f + Mathf.Abs(d - (from + to) * 0.5f) / (to - from + 1f);
                        if (score < bestScore)
                        {
                            bestScore = score;
                            float back = Mathf.Max(26f, length * 1.25f + off * 0.6f);
                            float eyeAt = wish.Path.NormalizeDistance(along - back);
                            best = new PropGroup
                            {
                                Wish = wish,
                                Place = place,
                                Off = off,
                                Eye = wish.Path.GetPositionAtDistance(eyeAt) + Vector3.up * 1.7f,
                                LookAt = at + Vector3.up * 2.5f + ahead * 2f,
                            };
                        }
                    }
                }
            }

            return best != null;
        }

        private static bool Fits(
            PropWish wish, in PlantPlacement place, GroundProbe field, IReadOnlyList<TownBuild> towns,
            PropPlan plan, float ownHalf, out float uneven)
        {
            uneven = 0f;
            float level = place.Position.y;

            for (int i = -2; i <= 2; i++)
            {
                for (int k = 0; k <= 4; k++)
                {
                    float z = Mathf.Lerp(-wish.Reach.z, wish.Reach.y, k / 4f);
                    Vector3 at = place.ToWorld(wish.Reach.x * i * 0.5f, 0f, z);

                    // 12.4 m is the widest paved half in the world, so this holds against somebody else's
                    // road as well as against its own.
                    if (field.DistanceToRoad(at.x, at.z) < Mathf.Max(ownHalf, 9f) + Mathf.Min(3f, wish.Near))
                    {
                        return false;
                    }

                    float y = field.HeightAt(at.x, at.z);
                    if (field.IsUnderWater(at.x, at.z, y, 0.4f))
                    {
                        return false;
                    }

                    for (int t = 0; t < towns.Count; t++)
                    {
                        if (towns[t].Plan != null && towns[t].Plan.IsOccupied(at.x, at.z, 9f))
                        {
                            return false;
                        }
                    }

                    // Behind a waterfall the ground is meant to climb.
                    float off = wish.AgainstBank && k < 2 ? 0f : Mathf.Abs(y - level);
                    uneven = Mathf.Max(uneven, off);
                    if (uneven > wish.Uneven)
                    {
                        return false;
                    }
                }
            }

            if (wish.AgainstBank)
            {
                Vector3 behind = place.ToWorld(0f, 0f, -wish.Reach.z - 8f);
                float climb = field.HeightAt(behind.x, behind.z) - level;
                if (climb < 4.5f)
                {
                    return false;
                }

                uneven -= Mathf.Min(climb, 14f) * 0.3f;
            }

            if (wish.Water > 0f)
            {
                bool wet = false;
                for (int i = 0; i < 12 && !wet; i++)
                {
                    float angle = i * Mathf.PI / 6f;
                    Vector3 at = place.Position + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * wish.Water;
                    wet = field.IsUnderWater(at.x, at.z, field.HeightAt(at.x, at.z));
                }

                if (!wet)
                {
                    return false;
                }
            }

            float mine = Mathf.Max(wish.Reach.x, (wish.Reach.y + wish.Reach.z) * 0.5f);
            for (int i = 0; i < plan.Groups.Count; i++)
            {
                PropWish other = plan.Groups[i].Wish;
                float theirs = Mathf.Max(other.Reach.x, (other.Reach.y + other.Reach.z) * 0.5f);
                Vector3 apart = plan.Groups[i].Place.Position - place.Position;
                apart.y = 0f;
                if (apart.magnitude < mine + theirs + 10f)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Clears the ground a group stands on, and a gap in the wood so it can be seen from the road.</summary>
        private static void Clear(PropPlan plan, PropGroup group, PropWish wish)
        {
            const float Spot = 9f;
            int across = Mathf.CeilToInt(wish.Reach.x / Spot);
            float deep = wish.Reach.y + wish.Reach.z;
            int rows = Mathf.CeilToInt(deep / (Spot * 1.4f));
            for (int i = -across; i <= across; i++)
            {
                for (int k = 0; k <= rows; k++)
                {
                    Vector3 at = group.Place.ToWorld(wish.Reach.x * i / across, 0f, wish.Reach.y - deep * k / rows);
                    plan.Clearings.Add(new Vector3(at.x, Spot, at.z));
                }
            }

            for (int i = 1; i <= 5; i++)
            {
                Vector3 at = Vector3.Lerp(group.Eye, group.Place.Position, i / 6f);
                plan.Clearings.Add(new Vector3(at.x, 5f, at.z));
            }
        }

        private static PropSketch NewSketch(MountainField field, TerrainShape shape)
        {
            return new PropSketch((x, z) =>
            {
                TerrainTileBuilder.SampleSurface(field, shape, x, z, out Vector3 point, out _);
                return point;
            });
        }

        /// <summary>One group as one streamed object: a mesh, its solid boxes, and its windows on the night list.</summary>
        private static GameObject FinishSketch(
            Transform parent, string name, PropSketch sketch, PrototypeMaterials materials, LitLists lit)
        {
            if (sketch.Buffer.IsEmpty)
            {
                return null;
            }

            sketch.Buffer.Glaze(BuildingMeshes.WindowDarkSubmesh, BuildingMeshes.WindowLitSubmesh);
            sketch.Buffer.MergeTinted(PropSketch.Tints());
            var used = new List<int>();
            Mesh mesh = sketch.Buffer.ToMesh(name + "Mesh", used);
            mesh = HorizonAssetUtility.ReplaceAsset(mesh, $"{GeneratedFolder}/{name}Mesh.asset");

            var painted = new Material[used.Count];
            for (int i = 0; i < used.Count; i++)
            {
                painted[i] = used[i] == BuildingMeshes.WindowLitSubmesh ? materials.WindowDay
                    : used[i] == BuildingMeshes.LampPoolSubmesh ? materials.LampPoolDay
                    : materials.BuildingTint;
            }

            // Not batched: a combined copy of every one of these would be in the build a second time.
            GameObject made = CreateMeshObject(parent, name, mesh, painted, addCollider: false,
                markStatic: true, staticFlags: StaticEditorFlags.OccludeeStatic);

            int glass = used.IndexOf(BuildingMeshes.WindowLitSubmesh);
            int pools = used.IndexOf(BuildingMeshes.LampPoolSubmesh);
            if ((glass >= 0 || pools >= 0) && lit != null)
            {
                lit.Renderers.Add(made.GetComponent<MeshRenderer>());
                if (glass >= 0)
                {
                    lit.Slots.Add(glass);
                    lit.Groups.Add((int)LitGroup.Windows);
                }

                if (pools >= 0)
                {
                    lit.Slots.Add(pools);
                    lit.Groups.Add((int)LitGroup.LampPools);
                }

                lit.Start.Add(lit.Slots.Count);
            }

            foreach (PropSketch.Solid solid in sketch.Solids)
            {
                var box = new GameObject("Solid");
                box.transform.SetParent(made.transform, false);
                box.transform.SetPositionAndRotation(
                    solid.Foot + Vector3.up * (solid.Size.y * 0.5f), Quaternion.Euler(0f, solid.Yaw, 0f));
                box.AddComponent<BoxCollider>().size = solid.Size;
            }

            return made;
        }

        private sealed class LitLists
        {
            public List<MeshRenderer> Renderers;
            public List<int> Start;
            public List<int> Slots;
            public List<int> Groups;
        }

        private static void Stream(GameObject made)
        {
            if (made == null)
            {
                return;
            }

            WorldChunk chunk = made.AddComponent<WorldChunk>();
            chunk.RecalculateBounds();
            EditorUtility.SetDirty(chunk);
        }

        private static void BuildRegionProps(
            Transform parent, PropPlan plan, MountainField field, in TerrainShape shape,
            PrototypeMaterials materials, LitLists lit)
        {
            var root = new GameObject(RegionPropsRoot);
            root.transform.SetParent(parent, false);

            var counts = new SortedDictionary<string, int>();
            int triangles = 0;

            foreach (PropGroup group in plan.Groups)
            {
                PropSketch sketch = NewSketch(field, shape);
                group.Wish.Draw?.Invoke(sketch, group.Place, new PlantRandom(group.Place.Seed));
                triangles += sketch.Buffer.TriangleCount;

                GameObject made = FinishSketch(root.transform, "Region" + group.Name, sketch, materials, lit);
                counts.TryGetValue(group.Wish.Name, out int n);
                group.Wish.After?.Invoke(made.transform, group.Place, n);
                counts[group.Wish.Name] = n + 1;
                Stream(made);

                // Where the preview stands: on the road, as far back as a driver first has it in the frame.
                var eye = new GameObject(PropEyeName);
                eye.transform.SetParent(made.transform, false);
                eye.transform.SetPositionAndRotation(group.Eye, Quaternion.LookRotation(group.LookAt - group.Eye));
            }

            var parts = new List<string>();
            foreach (KeyValuePair<string, int> pair in counts)
            {
                parts.Add($"{pair.Value} {pair.Key}");
            }

            Debug.Log($"[Horizon] Region props: {plan.Groups.Count} groups, {triangles} triangles, one draw call "
                      + $"each by day — {string.Join(", ", parts)}. {plan.Clearings.Count} clearings.");
        }

        internal const string RegionPropsRoot = "RegionProps";
        internal const string PropEyeName = "SeenFrom";

        private static void AddRotor(Transform tower, PlantPlacement place, Mesh rotor, PrototypeMaterials materials, int index)
        {
            GameObject blades = CreateMeshObject(tower, "Rotor", rotor, new[] { materials.BuildingTint },
                addCollider: false, markStatic: false);

            Quaternion facing = Quaternion.Euler(0f, Mathf.Atan2(place.Forward.x, place.Forward.z) * Mathf.Rad2Deg, 0f);
            blades.transform.SetPositionAndRotation(
                place.Position + Vector3.up * RegionPropMeshes.TurbineHub + facing * Vector3.forward * 2.9f, facing);
            Spinner spinner = blades.AddComponent<Spinner>();
            HorizonAssetUtility.Configure(spinner, serialized =>
                serialized.FindProperty("degreesPerSecond").floatValue = 62f + index * 7f);
        }

        // --- Things that run along a road rather than standing beside it.

        /// <summary>Gantries over both carriageways, and a noise barrier along the last stretch into the city.</summary>
        private static void BuildMotorwayFurniture(
            Transform parent, IRoadPath median, in RoadShape shape, RoadCourse course, MountainField field,
            in TerrainShape terrain, PrototypeMaterials materials, float barrierFrom, float barrierTo)
        {
            int gantries = 0;
            gantryAt = null;
            for (float wanted = 700f; wanted < median.Length - 500f; wanted += 950f)
            {
                for (float shift = 0f; shift < 400f; shift += 20f)
                {
                    float d = wanted + shift;
                    if (course.IsCoveredOrNear(d, 90f) || course.IsBridged(d, 40f)
                        || course.IsForecourt(d, 120f) || course.IsJunction(d, 60f))
                    {
                        continue;
                    }

                    Vector3 at = median.GetPositionAtDistance(d);
                    Vector3 ahead = median.GetDirectionAtDistance(d);
                    var place = new PlantPlacement(at, Vector3.up, Mathf.Atan2(ahead.x, ahead.z), 1f, 1);
                    PropSketch sketch = NewSketch(field, terrain);
                    RegionPropMeshes.Gantry(sketch, place, AutobahnCourse.CarriagewayOffset, shape.OuterHalfWidth, gantries);
                    GameObject made = FinishSketch(parent, $"Gantry{gantries}", sketch, materials, null);
                    Stream(made);
                    gantryAt ??= at + Vector3.up * 6f;
                    Vector3 lane = median.GetPositionAtDistance(d - 48f)
                                   + median.GetRightAtDistance(d - 48f) * AutobahnCourse.CarriagewayOffset;
                    AddEye(made, lane + Vector3.up * 1.7f, at + Vector3.up * 4f + median.GetRightAtDistance(d) * 6f);
                    gantries++;
                    break;
                }
            }

            int bays = 0;
            for (int side = -1; side <= 1; side += 2)
            {
                for (float start = barrierFrom; start < barrierTo; start += 240f)
                {
                    PropSketch sketch = NewSketch(field, terrain);
                    for (float d = start; d < Mathf.Min(start + 240f, barrierTo); d += 4f)
                    {
                        if (course.IsCoveredOrNear(d, 30f) || course.IsBridged(d, 20f)
                            || course.IsForecourt(d, 90f) || course.IsJunction(d, 40f))
                        {
                            continue;
                        }

                        float off = side * (AutobahnCourse.CarriagewayOffset + shape.OuterHalfWidth + 2.4f);
                        Vector3 a = Foot(d, off);
                        Vector3 b = Foot(d + 4f, off);
                        RegionPropMeshes.BarrierBay(sketch, a, b, median.GetRightAtDistance(d) * -side, bays++);
                        if (bays % 3 == 0)
                        {
                            Vector3 middle = (a + b) * 0.5f;
                            Vector3 along = b - a;
                            sketch.Solids.Add(new PropSketch.Solid(middle - Vector3.up,
                                Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg, new Vector3(0.4f, 5f, 12.2f)));
                        }
                    }

                    Stream(FinishSketch(parent, $"NoiseBarrier{(side < 0 ? "L" : "R")}{start:0}", sketch, materials, null));
                }
            }

            if (gantries == 0 || bays == 0)
            {
                Debug.LogWarning($"[Horizon] The motorway came out with {gantries} gantries and {bays} bays of "
                                 + "noise barrier.");
            }

            Debug.Log($"[Horizon] Motorway furniture: {gantries} gantries, {bays * 4} m of noise barrier.");

            // The level of the road, or of the ground where that stands higher.
            Vector3 Foot(float d, float off)
            {
                Vector3 at = median.GetPositionAtDistance(d) + median.GetRightAtDistance(d) * off;
                at.y = Mathf.Max(at.y - 0.5f, field.HeightAt(at.x, at.z));
                return at;
            }
        }

        private static void AddEye(GameObject made, Vector3 eye, Vector3 at)
        {
            var from = new GameObject(PropEyeName);
            from.transform.SetParent(made.transform, false);
            from.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye));
        }

        /// <summary>
        /// Banks of ploughed snow and striped poles, on a mountain road above a height.
        ///
        /// <para>Taller where the ground climbs away from the road. None where it falls away: that is where the
        /// guard rail is, and where the plough throws it over the edge.</para>
        /// </summary>
        private static void BuildSnowBanks(
            Transform parent, IRoadPath path, in RoadShape shape, RoadCourse course, MountainField field,
            in TerrainShape terrain, PrototypeMaterials materials, float above)
        {
            const float Step = 4f;
            const float Piece = 400f;
            int steps = Mathf.FloorToInt(path.Length / Step);
            int poles = 0;
            float metres = 0f;
            var tall = new float[2][];
            var feet = new Vector3[2][];
            var outs = new Vector3[2][];

            for (int hand = 0; hand < 2; hand++)
            {
                int side = hand == 0 ? -1 : 1;
                tall[hand] = new float[steps + 1];
                feet[hand] = new Vector3[steps + 1];
                outs[hand] = new Vector3[steps + 1];
                for (int i = 0; i <= steps; i++)
                {
                    float d = Mathf.Min(i * Step, path.Length);
                    Vector3 centre = path.GetPositionAtDistance(d);
                    Vector3 right = path.GetBankedRightAtDistance(d, shape.MaxBankDegrees, shape.FullBankRadius);
                    Vector3 outward = Vector3.ProjectOnPlane(right * side, Vector3.up).normalized;
                    feet[hand][i] = centre + right * (side * (shape.OuterHalfWidth + 0.75f)) - Vector3.up * shape.ShoulderDrop;
                    outs[hand][i] = outward;

                    if (centre.y < above || course.IsCoveredOrNear(d, 14f) || course.IsBridged(d, 12f)
                        || course.IsForecourt(d, 48f) || course.IsJunction(d, 40f))
                    {
                        continue;
                    }

                    Vector3 near = feet[hand][i] + outward * 7f;
                    Vector3 probe = feet[hand][i] + outward * 17f;
                    if (field.HeightAt(near.x, near.z) < feet[hand][i].y - 1.6f)
                    {
                        continue;
                    }

                    float rise = field.HeightAt(probe.x, probe.z) - feet[hand][i].y;
                    float deeper = Mathf.InverseLerp(above, above + 220f, centre.y);
                    float h = Mathf.Lerp(0.55f, 2.5f, Mathf.InverseLerp(-0.5f, 5f, rise)) * Mathf.Lerp(0.7f, 1.15f, deeper);
                    bool marked = path.GetRadiusAtDistance(d, RoadSignBuilder.RadiusWindow) < RoadSignBuilder.BakeRadius * 1.4f
                                  && RoadSignBuilder.TurnSign(path, d) == -side;
                    tall[hand][i] = marked ? Mathf.Min(h, 0.75f) : h;
                }
            }

            for (int first = 0; first < steps; first += Mathf.RoundToInt(Piece / Step))
            {
                int end = Mathf.Min(steps, first + Mathf.RoundToInt(Piece / Step));
                PropSketch sketch = NewSketch(field, terrain);
                for (int hand = 0; hand < 2; hand++)
                {
                    int from = first;
                    while (from < end)
                    {
                        if (tall[hand][from] <= 0f)
                        {
                            from++;
                            continue;
                        }

                        int to = from;
                        while (to < end && tall[hand][to + 1 > steps ? steps : to + 1] > 0f && to + 1 <= steps)
                        {
                            to++;
                        }

                        if (to - from >= 5)
                        {
                            RegionPropMeshes.SnowBank(sketch, feet[hand], outs[hand], tall[hand], from, to);
                            metres += (to - from) * Step;
                        }

                        from = to + 1;
                    }

                    for (int i = first; i < end; i++)
                    {
                        float d = i * Step;
                        if (i % 9 == 0 && path.GetPositionAtDistance(d).y > above - 40f && !course.IsCoveredOrNear(d, 8f)
                            && !course.IsBridged(d, 8f) && !course.IsForecourt(d, 48f) && !course.IsJunction(d, 40f))
                        {
                            RegionPropMeshes.SnowPole(sketch, feet[hand][i] + outs[hand][i] * 0.15f);
                            poles++;
                        }
                    }
                }

                GameObject made = FinishSketch(parent, $"SnowBanks{first * Step:0}", sketch, materials, null);
                Stream(made);
                if (made != null)
                {
                    int tallest = first;
                    for (int i = first; i < end; i++)
                    {
                        tallest = tall[0][i] + tall[1][i] > tall[0][tallest] + tall[1][tallest] ? i : tallest;
                    }

                    float d = Mathf.Clamp(tallest * Step - 16f, 0f, path.Length - 60f);
                    AddEye(made, path.GetPositionAtDistance(d) + Vector3.up * 1.7f, path.GetPositionAtDistance(d + 40f) + Vector3.up);
                }
            }

            Debug.Log($"[Horizon] Snow banks above {above:0} m: {metres:0} m of them and {poles} poles.");
            if (metres <= 0f)
            {
                Debug.LogWarning("[Horizon] No snow banks anywhere on the mountain road.");
            }
        }

        /// <summary>
        /// A chairlift beside the top of a mountain road, over its hairpins if that is what lies between.
        /// Looked for rather than authored: the ground between stacked legs is nobody's to choose.
        /// </summary>
        private static void PlanLift(
            IRoadPath path, in RoadShape shape, RoadCourse course, GroundProbe field, float from, float to,
            PropPlan plan, out Vector3[] line)
        {
            line = null;
            float best = 0f;

            for (float d = from; d < to; d += 45f)
            {
                if (course.IsCoveredOrNear(d, 40f) || course.IsForecourt(d, 70f) || course.IsJunction(d, 60f))
                {
                    continue;
                }

                Vector3 road = path.GetPositionAtDistance(d);
                Vector3 right = path.GetRightAtDistance(d);
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 foot = On(road + right * (side * (shape.OuterHalfWidth + 16f)));
                    if (!Stands(foot, 15f) || Mathf.Abs(foot.y - road.y) > 5f)
                    {
                        continue;
                    }

                    for (int turn = 0; turn < 36; turn++)
                    {
                        float angle = turn * Mathf.PI / 18f;
                        var ahead = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                        for (int spans = 7; spans >= 5; spans--)
                        {
                            Vector3[] tried = Walk(foot, ahead, spans);
                            if (tried == null)
                            {
                                continue;
                            }

                            float rise = tried[tried.Length - 1].y - foot.y;
                            if (rise > best && rise < 190f)
                            {
                                best = rise;
                                line = tried;
                            }
                        }
                    }
                }
            }

            if (line == null)
            {
                Debug.LogWarning("[Horizon] No line for a chairlift on the Weissjoch.");
                return;
            }

            for (int i = 0; i < line.Length; i++)
            {
                plan.Clearings.Add(new Vector3(line[i].x, i == 0 || i == line.Length - 1 ? 13f : 6f, line[i].z));
                for (int k = 1; i > 0 && k < 8; k++)
                {
                    Vector3 at = Vector3.Lerp(line[i - 1], line[i], k / 8f);
                    plan.Clearings.Add(new Vector3(at.x, 6f, at.z));
                }
            }

            Debug.Log($"[Horizon] Chairlift: {line.Length - 2} pylons, {best:0} m up over "
                      + $"{Vector3.Distance(line[0], line[line.Length - 1]):0} m, from ({line[0].x:0}, {line[0].z:0}).");

            Vector3 On(Vector3 at)
            {
                at.y = field.HeightAt(at.x, at.z);
                return at;
            }

            bool Stands(Vector3 at, float clear) =>
                field.DistanceToRoad(at.x, at.z) > clear && field.DistanceToRoad(at.x, at.z) < 190f;

            Vector3[] Walk(Vector3 foot, Vector3 ahead, int spans)
            {
                var places = new Vector3[spans + 1];
                places[0] = foot;
                for (int i = 1; i <= spans; i++)
                {
                    bool last = i == spans;
                    bool stood = false;
                    for (int shift = 0; shift < 7 && !stood; shift++)
                    {
                        float reach = i * 56f + (shift % 2 == 0 ? 1f : -1f) * (shift + 1) / 2 * 6f;
                        Vector3 at = On(foot + ahead * reach);
                        stood = Stands(at, last ? 15f : 10f) && Clears(places[i - 1], at);
                        places[i] = at;
                    }

                    if (!stood)
                    {
                        return null;
                    }
                }

                return places;
            }

            // A chair hangs three and a half metres under the rope and there is a bus under that.
            bool Clears(Vector3 a, Vector3 b)
            {
                for (int k = 1; k < 8; k++)
                {
                    float t = k / 8f;
                    Vector3 at = Vector3.Lerp(a, b, t);
                    float rope = at.y + RegionPropMeshes.PylonHeight - LiftSag * 4f * t * (1f - t);
                    bool overRoad = field.DistanceToRoad(at.x, at.z) < 12f;
                    if (rope - field.HeightAt(at.x, at.z) < (overRoad ? 8.4f : 5f))
                    {
                        return false;
                    }
                }

                return Mathf.Abs(b.y - a.y) < 40f;
            }
        }

        private const float LiftSag = 1.4f;

        private static void BuildLift(
            Transform parent, IRoadPath road, Vector3[] line, MountainField field, in TerrainShape terrain,
            PrototypeMaterials materials, LitLists lit)
        {
            if (line == null)
            {
                return;
            }

            PropSketch sketch = NewSketch(field, terrain);
            Vector3 whole = line[line.Length - 1] - line[0];
            float yaw = Mathf.Atan2(whole.x, whole.z);
            Vector3 right = new Vector3(Mathf.Cos(yaw), 0f, -Mathf.Sin(yaw));
            var random = new PlantRandom(4711);
            for (int i = 0; i < line.Length; i++)
            {
                bool end = i == 0 || i == line.Length - 1;
                Vector3 at = sketch.Ground(line[i]);
                line[i] = at;
                var place = new PlantPlacement(at, Vector3.up, i == 0 ? yaw : yaw + (end ? Mathf.PI : 0f), 1f, 1);
                if (end)
                {
                    RegionPropMeshes.LiftStation(sketch, place, i != 0);
                }
                else
                {
                    RegionPropMeshes.LiftPylon(sketch, place);
                }

                if (i > 0)
                {
                    Vector3 rope0 = line[i - 1] + Vector3.up * (i == 1 ? 6f : RegionPropMeshes.PylonHeight);
                    Vector3 rope1 = at + Vector3.up * (end ? 6f : RegionPropMeshes.PylonHeight);
                    RegionPropMeshes.LiftSpan(sketch, rope0, rope1, right, LiftSag, ref random);
                }
            }

            GameObject made = FinishSketch(parent, "Chairlift", sketch, materials, lit);
            Stream(made);

            // From the nearest road, some way short of it.
            float nearest = 0f;
            float best = float.MaxValue;
            for (float d = 0f; d < road.Length; d += 6f)
            {
                float apart = (road.GetPositionAtDistance(d) - line[0]).sqrMagnitude;
                if (apart < best)
                {
                    best = apart;
                    nearest = d;
                }
            }

            AddEye(made, road.GetPositionAtDistance(nearest - 38f) + Vector3.up * 1.7f,
                Vector3.Lerp(line[0], line[1], 0.6f) + Vector3.up * 6f);
        }

        /// <summary>Boards down the straights of a circuit and tyres round the outside of its corners.</summary>
        private static void BuildCircuitDressing(
            Transform parent, string label, IRoadPath path, in RoadShape shape, RoadCourse course,
            MountainField field, in TerrainShape terrain, PrototypeMaterials materials,
            float line, float paddockSide, int main, int accent)
        {
            int boards = 0;
            int walls = 0;
            float half = shape.OuterHalfWidth;
            const float Piece = 480f;
            float lastWall = -500f;

            for (float start = 0f; start < path.Length; start += Piece)
            {
                PropSketch sketch = NewSketch(field, terrain);
                float end = Mathf.Min(start + Piece, path.Length);
                for (float d = start; d < end - 6f; d += 6f)
                {
                    if (course.IsForecourt(d, 60f) || course.IsJunction(d, 60f) || course.IsCoveredOrNear(d, 20f))
                    {
                        continue;
                    }

                    float radius = path.GetRadiusAtDistance(d, 24f);
                    int inside = path.GetSignedCurvatureAtDistance(d, 24f) > 0f ? 1 : -1;

                    for (int side = -1; side <= 1; side += 2)
                    {
                        // The apron is on one hand of the line, and the pit wall belongs to it.
                        if (side == Mathf.RoundToInt(paddockSide) && Mathf.Abs(d - line) < 240f)
                        {
                            continue;
                        }

                        bool straight = radius > 450f && Mathf.FloorToInt(d / 48f) % 3 != 2;
                        bool nearLine = Mathf.Abs(d - line) < 220f;
                        if (!straight && !nearLine)
                        {
                            continue;
                        }

                        if (!Rail(d, side, half + 3.2f, 6f, out Vector3 a, out Vector3 b, out Vector3 toRoad))
                        {
                            continue;
                        }

                        RegionPropMeshes.Banner(sketch, a, b, toRoad, Mathf.FloorToInt(d / 48f) + side + 1, main, accent);
                        boards++;
                    }

                    if (radius < 190f && d - lastWall > 130f)
                    {
                        // Outside of the corner, eight lengths of them.
                        for (int k = 0; k < 8; k++)
                        {
                            if (d + k * 5f + 5f < path.Length
                                && Rail(d + k * 5f, -inside, half + 4.4f, 5f, out Vector3 a, out Vector3 b, out Vector3 toRoad))
                            {
                                RegionPropMeshes.TyreWall(sketch, a, b, toRoad);
                                walls++;
                            }
                        }

                        lastWall = d;
                    }
                }

                GameObject made = FinishSketch(parent, $"{label}Boards{start:0}", sketch, materials, null);
                Stream(made);
                if (made != null)
                {
                    AddEye(made, path.GetPositionAtDistance(start + 40f) + Vector3.up * 1.7f,
                        path.GetPositionAtDistance(Mathf.Min(start + 90f, path.Length)) + Vector3.up);
                }
            }

            Debug.Log($"[Horizon] {label}: {boards} boards along the track, {walls * 5} m of tyres.");
            if (boards == 0)
            {
                Debug.LogWarning($"[Horizon] {label} has no boards along it.");
            }

            bool Rail(float d, int side, float off, float reach, out Vector3 a, out Vector3 b, out Vector3 toRoad)
            {
                Vector3 r0 = path.GetPositionAtDistance(d);
                Vector3 r1 = path.GetPositionAtDistance(path.NormalizeDistance(d + reach));
                a = r0 + path.GetRightAtDistance(d) * (side * off);
                b = r1 + path.GetRightAtDistance(path.NormalizeDistance(d + reach)) * (side * off);
                a = Surface(a);
                b = Surface(b);
                toRoad = Vector3.ProjectOnPlane(path.GetRightAtDistance(d) * -side, Vector3.up).normalized;

                // Not where the bank drops away: that is the guard rail's ground.
                return Mathf.Abs(a.y - r0.y) < 1.8f && Mathf.Abs(b.y - r1.y) < 1.8f
                       && field.DistanceToRoad(a.x, a.z) > off - 1.5f;
            }

            Vector3 Surface(Vector3 at)
            {
                at.y = field.HeightAt(at.x, at.z);
                return at;
            }
        }

        /// <summary>Puts a boat on an oval of open water, shrunk until all of it is.</summary>
        private static void BuildBoat(
            Transform parent, string name, Mesh mesh, PrototypeMaterials materials, MountainField field,
            WaterBody[] waters, Vector3 centre, Vector3 along, Vector2 oval, float speed, Vector2 swell, float start)
        {
            float yaw = Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg;
            for (int attempt = 0; attempt < 9; attempt++, oval *= 0.8f)
            {
                float surface = float.NaN;
                bool afloat = true;
                for (int i = 0; i < 32 && afloat; i++)
                {
                    float angle = i * Mathf.PI / 16f;
                    Vector3 at = centre + Quaternion.Euler(0f, yaw, 0f)
                        * new Vector3(Mathf.Sin(angle) * oval.y, 0f, Mathf.Cos(angle) * oval.x);
                    float level = float.NaN;
                    foreach (WaterBody body in waters)
                    {
                        if (body.DistanceOutside(at.x, at.z) <= 0f)
                        {
                            level = body.SurfaceY;
                        }
                    }

                    afloat = !float.IsNaN(level) && field.HeightAt(at.x, at.z) < level - 2f
                             && (float.IsNaN(surface) || Mathf.Abs(surface - level) < 0.05f);
                    surface = level;
                }

                if (!afloat)
                {
                    continue;
                }

                GameObject boat = CreateMeshObject(parent, name, mesh, new[] { materials.BuildingTint },
                    addCollider: false, markStatic: false);
                Cruiser cruiser = boat.AddComponent<Cruiser>();
                centre.y = surface;
                HorizonAssetUtility.Configure(cruiser, serialized =>
                {
                    serialized.FindProperty("centre").vector3Value = centre;
                    serialized.FindProperty("oval").vector3Value = new Vector3(oval.x, oval.y, yaw);
                    serialized.FindProperty("metresPerSecond").floatValue = speed;
                    serialized.FindProperty("swell").vector2Value = swell;
                    serialized.FindProperty("start").floatValue = start;
                });
                cruiser.PlaceAtStart();
                Debug.Log($"[Horizon] {name} afloat at {surface:0.0} m on an oval of {oval.x * 2f:0} by {oval.y * 2f:0} m.");
                return;
            }

            Debug.LogWarning($"[Horizon] No open water for {name} about ({centre.x:0}, {centre.z:0}).");
        }

        private static Material FallMaterial()
        {
            Shader shader = Shader.Find("Horizon/Fall");
            string path = MaterialsFolder + "/M_Waterfall.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (shader == null)
            {
                Debug.LogError("[Horizon] Horizon/Fall not found, so the waterfall has no water.");
                return material;
            }

            if (material == null)
            {
                material = new Material(shader) { name = "M_Waterfall" };
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            material.SetTexture("_DetailMap",
                AssetDatabase.LoadAssetAtPath<Texture2D>(ProjectRoot + "/Art/T_GroundDetail.png"));
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}

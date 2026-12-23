using System;
using System.Collections.Generic;
using Horizon.Career;
using Horizon.Racing;
using Horizon.Vehicle;
using Horizon.World;
using UnityEditor;
using UnityEngine;

namespace Horizon.EditorTools
{
    /// <summary>What a free drive comes across: cameras, zones, ramps, meeting points, and a race's own dressing.</summary>
    public static partial class PrototypeSetup
    {
        private static readonly Dictionary<SpotKind, (string Word, int Ground, Color Tube)> SpotLooks =
            new Dictionary<SpotKind, (string, int, Color)>
            {
                { SpotKind.Speed, ("SPEED", PropSketch.Red, NeonMeshes.Red) },
                { SpotKind.Drift, ("DRIFT", PropSketch.Pink, NeonMeshes.Pink) },
                { SpotKind.Section, ("TIME", PropSketch.SignBlue, NeonMeshes.Cyan) },
                { SpotKind.Jump, ("JUMP", PropSketch.Yellow, NeonMeshes.Amber) },
            };

        private static void BuildOpenWorld(Transform parent, RaceRoads roads, PrototypeMaterials materials)
        {
            Physics.SyncTransforms();
            var lit = new LitLists
            {
                Renderers = new List<MeshRenderer>(), Start = new List<int> { 0 }, Slots = new List<int>(),
                Groups = new List<int>(),
            };
            var spots = new List<WorldSpot>();
            var report = new System.Text.StringBuilder();
            foreach (SpotSpec spec in SpotCatalog.All)
            {
                bool found = spec.Kind == SpotKind.Jump
                    ? AddJumpSpot(parent, spec, materials, lit, out WorldSpot spot)
                    : AddRoadSpot(parent, roads, spec, materials, lit, out spot);
                if (!found)
                {
                    Debug.LogWarning($"[Horizon] No place for {spec.Id} on {spec.Road}.");
                    continue;
                }

                spots.Add(spot);
                report.Append($"\n  {spec.Id,-14} {spec.Name,-22} gold {spot.Gold,6:0} silver {spot.Silver,6:0} bronze "
                              + $"{spot.Bronze,6:0}  at {spot.Middle:0}");
            }

            List<MeetingPoint> meetings = BuildMeetings(parent, roads, materials, lit);
            OpenWorld open = parent.gameObject.AddComponent<OpenWorld>();
            open.SetParts(spots.ToArray(), meetings.ToArray());
            EditorUtility.SetDirty(open);
            WireTownLights(parent, lit.Renderers, lit.Start, lit.Slots, lit.Groups, materials);
            Debug.Log($"[Horizon] Open world: {spots.Count} of {SpotCatalog.All.Count} challenges, "
                      + $"{meetings.Count} meeting points.{report}");
        }

        // --- Challenges on a road ---------------------------------------------------------------------------

        private static VehicleConfig CarFor(int chapter)
        {
            // A plain car of the class that chapter is about, taken to the top of it.
            (int car, CarClass top) = chapter <= 1 ? (7, CarClass.D) : chapter == 2 ? (13, CarClass.C)
                : chapter <= 4 ? (0, CarClass.B) : (5, CarClass.A);
            VehicleConfig config = UnityEngine.Object.Instantiate(LoadVehicleConfig(CarMeshBuilder.PlayerProfiles[car].Name));
            CarTuning.BringTo(config, CarClasses.CeilingOf(top));
            return config;
        }

        private static bool AddRoadSpot(Transform parent, RaceRoads roads, SpotSpec spec, PrototypeMaterials materials,
            LitLists lit, out WorldSpot spot)
        {
            spot = default;
            if (!roads.Roads.TryGetValue(spec.Road, out (IRoadPath Path, float Half) road))
            {
                return false;
            }

            float length = road.Path.Length;
            float from = Mathf.Clamp(spec.From, 0f, length);
            float to = spec.To <= 0f ? length + spec.To : Mathf.Min(spec.To, length);
            if (to - from < 120f)
            {
                return false;
            }

            VehicleConfig car = CarFor(spec.Chapter);
            float run = Mathf.Max(0f, from - 1200f);
            RaceRoute approach = new RaceRouteBuilder().Along(road.Path, run, to, road.Half)
                .Build(spec.Id, false, from - run, 0f);
            var profile = new SpeedProfile(approach, car, 0.92f);

            // A profile comes in flying. Nobody does: from a crawl a kilometre away it takes a while to get there.
            PerformanceIndex index = PerformanceIndex.Of(car);
            float top = index.TopKmh / 3.6f;
            float hundred = 0.55f * 27.8f * index.ToHundred;
            float slow = -hundred / Mathf.Log(1f - 27.8f * 27.8f / (top * top));
            float Pace(float d) => Mathf.Min(profile.PaceAt(d - run),
                top * Mathf.Sqrt(1f - Mathf.Exp(-(d - run + 15f) / slow)));

            if (spec.Kind == SpotKind.Speed)
            {
                float best = 0f, place = from;
                for (float d = from + 60f; d < to - 60f; d += 10f)
                {
                    float pace = Pace(d);
                    if (pace > best + 0.2f)
                    {
                        best = pace;
                        place = d;
                    }
                }

                from = Mathf.Max(0f, place - 90f);
                to = Mathf.Min(length, place + 90f);
                spot.Gold = Round5(best * 3.6f * 0.93f);
                spot.Silver = Round5(best * 3.6f * 0.82f);
                spot.Bronze = Round5(best * 3.6f * 0.68f);
            }

            float lead = Mathf.Min(35f, from, length - to);
            spot.Way = new RaceRouteBuilder().Along(road.Path, from - lead, to + lead, road.Half)
                .Build(spec.Id, false, lead, lead);
            if (spec.Kind == SpotKind.Section)
            {
                float seconds = 0f;
                for (float d = from; d < to; d += 5f)
                {
                    seconds += 5f / Mathf.Max(3f, Pace(d));
                }

                spot.Gold = Mathf.Ceil(seconds * 1.10f * 2f) * 0.5f;
                spot.Silver = Mathf.Ceil(seconds * 1.28f * 2f) * 0.5f;
                spot.Bronze = Mathf.Ceil(seconds * 1.6f * 2f) * 0.5f;
            }
            else if (spec.Kind == SpotKind.Drift)
            {
                float metres = to - from;
                spot.Gold = Mathf.Round(metres * 7f / 100f) * 100f;
                spot.Silver = Mathf.Round(metres * 4f / 100f) * 100f;
                spot.Bronze = Mathf.Round(metres * 1.8f / 100f) * 100f;
            }

            UnityEngine.Object.DestroyImmediate(car);
            spot.Id = spec.Id;
            RaceRoute way = spot.Way;
            spot.Middle = way.CentreAt(way.Length * 0.5f);
            for (int i = 0; i < way.Count; i++)
            {
                spot.Reach = Mathf.Max(spot.Reach, Vector3.Distance(spot.Middle, way.Centre[i]));
            }

            int stood = 0;
            float[] gates = spec.Kind == SpotKind.Speed ? new[] { (way.StartAt + way.FinishAt) * 0.5f }
                : new[] { way.StartAt, way.FinishAt };
            for (int g = 0; g < gates.Length; g++)
            {
                var sketch = new PropSketch((x, z) => new Vector3(x, 0f, z));
                Vector3 forward = way.ForwardAt(gates[g]);
                float yaw = Mathf.Atan2(forward.x, forward.z);
                for (int side = -1; side <= 1; side += 2)
                {
                    if (FindVerge(way, gates[g], side, out Vector3 foot))
                    {
                        AddSpotBoard(sketch, new PlantPlacement(foot, Vector3.up, yaw, 1f, 1u), SpotLooks[spec.Kind], side,
                            spec.Kind == SpotKind.Speed);
                        stood++;
                    }
                }

                GameObject made = FinishSketch(parent, "Spot_" + spec.Id.Substring(5).Replace('.', '_') + g, sketch,
                    materials, lit);
                if (made != null)
                {
                    Stream(made);
                    Vector3 eye = way.PointAt(gates[g] - 24f, 2f) + Vector3.up * 1.5f;
                    AddEye(made, eye, way.CentreAt(gates[g] + 6f) + Vector3.up * 1.6f);
                }
            }

            if (stood == 0)
            {
                Debug.LogWarning($"[Horizon] {spec.Id} has no board: nothing beside the road to stand one on.");
            }

            return true;

            static float Round5(float v) => Mathf.Round(v / 5f) * 5f;
        }

        /// <summary>Somewhere beside the tarmac a post can stand: ground at about the road's height, nothing in it.</summary>
        private static bool FindVerge(RaceRoute way, float at, float side, out Vector3 foot)
        {
            foreach (float off in new[] { 2.5f, 3.3f, 1.8f, 4.2f, 1.2f })
            {
                Vector3 spot = way.PointAt(at, side * (way.HalfAt(at) + off));
                if (Physics.Raycast(spot + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 5f)
                    && Mathf.Abs(hit.point.y - spot.y) < 1.5f
                    && !Physics.CheckBox(hit.point + Vector3.up * 1.9f, new Vector3(0.35f, 1.4f, 0.35f)))
                {
                    foot = hit.point;
                    return true;
                }
            }

            foot = default;
            return false;
        }

        /// <summary>A tall narrow board, read from both ways, with the letters one under another.</summary>
        private static void AddSpotBoard(PropSketch s, in PlantPlacement p, (string Word, int Ground, Color Tube) look,
            int side, bool camera)
        {
            const float letter = 0.52f, line = 0.66f;
            float high = look.Word.Length * line + 0.25f;
            const float foot = 0.9f;
            BuildingKit.Box(s.Buffer, p, PropSketch.Steel, 0f, -0.6f, 0f, 0.09f, foot + 0.7f, 0.07f);
            BuildingKit.Box(s.Buffer, p, look.Ground, 0f, foot, 0f, 0.42f, high, 0.07f);
            BuildingKit.Box(s.Buffer, p, PropSketch.White, 0f, foot + high, 0f, 0.46f, 0.07f, 0.09f);
            for (int face = -1; face <= 1; face += 2)
            {
                Vector3 towards = p.Forward * face;
                Vector3 right = p.Right * -face;
                for (int i = 0; i < look.Word.Length; i++)
                {
                    string one = look.Word[i].ToString();
                    float wide = RoadLettering.Width(one, letter);
                    Vector3 at = p.ToWorld(0f, foot + high - 0.18f - letter - i * line, 0.085f * face) - right * (wide * 0.5f);
                    RoadLettering.Add(s.Buffer, BuildingMeshes.WindowLitSubmesh, one, at, right, Vector3.up, towards, letter,
                        NeonMeshes.Ice);
                }

                for (int edge = -1; edge <= 1; edge += 2)
                {
                    Vector3 a = p.ToWorld(edge * 0.40f, foot + 0.05f, 0.09f * face), b = a + p.Right * (-edge * 0.05f);
                    Vector3 up = Vector3.up * (high - 0.1f);
                    s.Buffer.AddNeon(BuildingMeshes.WindowLitSubmesh, a, b, b + up, a + up, towards, look.Tube);
                }
            }

            if (camera)
            {
                BuildingKit.Box(s.Buffer, p, PropSketch.Black, -side * 0.1f, foot + high + 0.12f, 0f, 0.2f, 0.26f, 0.3f);
            }
        }

        // --- Ramps ------------------------------------------------------------------------------------------

        private static bool AddJumpSpot(Transform parent, SpotSpec spec, PrototypeMaterials materials, LitLists lit,
            out WorldSpot spot)
        {
            spot = default;
            Transform ramp = null;
            foreach (MeshFilter filter in UnityEngine.Object.FindObjectsByType<MeshFilter>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                ramp = filter.name == "Jump" + spec.Road ? filter.transform : ramp;
            }

            if (ramp == null)
            {
                return false;
            }

            Bounds box = ramp.GetComponent<MeshFilter>().sharedMesh.bounds;
            int number = int.Parse(spec.Road);
            float size = number < 4 ? 1f : number < 6 ? 0.88f : 0.92f;
            spot.Id = spec.Id;
            spot.Forward = ramp.forward;
            spot.Middle = ramp.TransformPoint(new Vector3(0f, box.max.y, box.max.z));
            spot.Reach = 30f;
            spot.Bronze = Mathf.Round(18f * size);
            spot.Silver = Mathf.Round(30f * size);
            spot.Gold = Mathf.Round(45f * size);

            var sketch = new PropSketch((x, z) => new Vector3(x, 0f, z));
            Vector3 beside = ramp.TransformPoint(new Vector3(4.6f, 0f, 1f));
            if (Physics.Raycast(beside + Vector3.up * 2f, Vector3.down, out RaycastHit hit, 5f))
            {
                float yaw = Mathf.Atan2(ramp.forward.x, ramp.forward.z);
                AddSpotBoard(sketch, new PlantPlacement(hit.point, Vector3.up, yaw, 1f, 1u), SpotLooks[SpotKind.Jump], 1, false);
                GameObject made = FinishSketch(parent, "Spot_j_" + number, sketch, materials, lit);
                Stream(made);
                AddEye(made, ramp.position - ramp.forward * 16f + Vector3.up * 2f, spot.Middle);
            }

            return true;
        }

        /// <summary>One ramp in the paddock of each circuit, with a run-up and somewhere to land.</summary>
        private static void BuildPaddockJumps(Transform parent, PrototypeMaterials materials)
        {
            int index = 6;
            RoadPath[] all = UnityEngine.Object.FindObjectsByType<RoadPath>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var tarmac = new List<Vector3>();
            LoadPlants();
            foreach ((Vector3 middle, Vector3 way) in new[]
                     {
                         (WeissjochringCourse.PaddockCentre, WeissjochringCourse.StartPoint),
                         (BahceRingCourse.PaddockCentre, BahceRingCourse.StartPoint),
                     })
            {
                Physics.SyncTransforms();
                tarmac.Clear();
                foreach (RoadPath path in all)
                {
                    for (float d = 0f; d < path.Length; d += 6f)
                    {
                        Vector3 on = path.GetPositionAtDistance(d);
                        if (on.FlatDistance(middle) < 480f)
                        {
                            tarmac.Add(on);
                        }
                    }
                }

                bool stood = false;
                Vector3 along = middle - way;
                float heading = Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg;
                for (int k = 0; k < 40000 && !stood; k++)
                {
                    float r = 2f * Mathf.Sqrt(k), a = k * 2.4f;
                    if (r > 390f)
                    {
                        break;
                    }

                    Quaternion turn = Quaternion.Euler(0f, heading + k % 6 * 30f, 0f);
                    Vector3 at = middle + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                    float low = float.MaxValue, high = float.MinValue;
                    // A track is level and empty as well.
                    bool ground = true;
                    for (int i = -4; i <= 6 && ground; i++)
                    {
                        Vector3 on = at + turn * Vector3.forward * (i * 7f);
                        ground = !OnARoad(on) && !Overgrown(on, 5f);
                    }

                    for (int i = 0; i < 8 && ground; i++)
                    {
                        Vector3 probe = at + turn * new Vector3(0f, 30f, -30f + i * 10f);
                        // Only ground is ground: the roof of the pits is level and empty too.
                        ground = Physics.Raycast(probe, Vector3.down, out RaycastHit hit, 60f)
                                 && hit.collider.GetComponentInParent<Horizon.Core.GroundSurface>() != null;
                        low = Mathf.Min(low, hit.point.y);
                        high = Mathf.Max(high, hit.point.y);
                        ground &= i != 4 || Mathf.Abs(hit.point.y - at.y) < 0.35f;
                        at.y = i == 3 ? hit.point.y : at.y;
                    }

                    if (!ground || high - low > 2f
                        || Physics.CheckBox(new Vector3(at.x, high + 2.6f, at.z) + turn * new Vector3(0f, 0f, 8f),
                            new Vector3(4.4f, 2.2f, 36f), turn))
                    {
                        continue;
                    }

                    stood = true;
                    Mesh mesh = HorizonAssetUtility.ReplaceAsset(YardMeshes.Ramp($"Jump{index}Mesh", 3.4f, 14f, 2f),
                        $"{GeneratedFolder}/Jump{index}Mesh.asset");
                    GameObject made = CreateMeshObject(parent, "Jump" + index, mesh, new[] { materials.BuildingTint },
                        addCollider: true, markStatic: false);
                    made.transform.SetPositionAndRotation(at, turn);
                    made.isStatic = true;
                    Stream(made);
                }

                if (!stood)
                {
                    Debug.LogWarning($"[Horizon] No room for ramp {index} in the paddock at {middle:0}.");
                }

                index++;
            }

            bool OnARoad(Vector3 at) => tarmac.Exists(on => on.FlatDistance(at) < 15f);
        }

        // --- Meeting points ---------------------------------------------------------------------------------

        private const float MeetHalfWide = 9.5f, MeetHalfDeep = 7f;

        private static List<MeetingPoint> BuildMeetings(Transform parent, RaceRoads roads, PrototypeMaterials materials,
            LitLists lit)
        {
            var found = new List<MeetingPoint>();
            LoadPlants();
            Vector3 Square(string town, bool yard)
            {
                TownSquare best = null;
                foreach (TownSquare square in roads.Towns[town].Network.Squares)
                {
                    if (square.Yard == yard && (best == null || square.Area > best.Area))
                    {
                        best = square;
                    }
                }

                return best != null ? best.Centre : roads.Towns[town].Footprint.center;
            }

            float edge = RoadShape.Runway.HalfWidth;
            foreach ((string name, int chapter, Vector3 middle, float reach) in new[]
                     {
                         ("Talheim", 1, Square("Talheim", false), 420f),
                         ("Seeburg", 2, Square("Seeburg", false), 200f),
                         ("Hochstadt", 3, Square("Hochstadt", true), 190f),
                         ("Weissjochring", 4, WeissjochringCourse.PaddockCentre, 110f),
                         ("Airfield", 5, AirfieldCourse.At(AirfieldCourse.ApronFrom + 60f, edge + 70f), 90f),
                     })
            {
                if (!FindMeeting(roads, middle, reach, out Vector3 at, out float yaw))
                {
                    Debug.LogWarning($"[Horizon] No room for a meeting at {name}.");
                    continue;
                }

                found.Add(AddMeeting(parent, name, chapter, at, yaw, materials, lit));
            }

            return found;
        }

        /// <summary>The nearest level piece of ground with nothing on it that no road runs over.</summary>
        private static bool FindMeeting(RaceRoads roads, Vector3 middle, float reach, out Vector3 at, out float yaw)
        {
            for (int k = 0; k < 20000; k++)
            {
                float r = 3.2f * Mathf.Sqrt(k), a = k * 2.4f;
                if (r > reach)
                {
                    break;
                }

                at = middle + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                if (Overgrown(at) || OnAStreet(roads, at) || UnderAJump(at))
                {
                    continue;
                }

                for (int turn = 0; turn < 6; turn++)
                {
                    yaw = turn * 30f;
                    Quaternion way = Quaternion.Euler(0f, yaw, 0f);
                    float low = float.MaxValue, high = float.MinValue;
                    bool ground = true;
                    for (int i = 0; i < 12 && ground; i++)
                    {
                        Vector3 probe = at + way * new Vector3((i % 4 - 1.5f) / 1.5f * MeetHalfWide, 25f,
                            (i / 4 - 1f) * MeetHalfDeep + 2f);
                        ground = Physics.Raycast(probe, Vector3.down, out RaycastHit hit, 50f);
                        low = Mathf.Min(low, hit.point.y);
                        high = Mathf.Max(high, hit.point.y);
                    }

                    if (ground && high - low < 0.35f && Mathf.Abs(low - middle.y) < 14f && !Physics.CheckBox(
                            new Vector3(at.x, high + 2f, at.z) + way * new Vector3(0f, 0f, 2f),
                            new Vector3(MeetHalfWide, 1.8f, MeetHalfDeep), way))
                    {
                        at.y = (low + high) * 0.5f;
                        yaw += OpenSide(at + Vector3.up, way);
                        return true;
                    }
                }
            }

            at = default;
            yaw = 0f;
            return false;
        }

        private static List<Vector2> plants;

        private static void LoadPlants()
        {
            plants = new List<Vector2>();
            var standing = AssetDatabase.LoadAssetAtPath<NearPlantField>($"{GeneratedFolder}/NearPlants.asset");
            foreach (NearPlantRecord plant in standing != null ? standing.Records : default)
            {
                if (plant.Kind != (byte)PlantKind.Tuft && plant.Kind != (byte)PlantKind.Flower)
                {
                    plants.Add(new Vector2(plant.Position.x, plant.Position.z));
                }
            }
        }

        /// <summary>Trees and bushes are drawn and not solid, so nothing else would say they are there.</summary>
        private static bool Overgrown(Vector3 at, float reach = 11f)
        {
            foreach (Vector2 plant in plants)
            {
                if ((plant - new Vector2(at.x, at.z)).sqrMagnitude < reach * reach)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Whether somebody coming off a ramp would come down here.</summary>
        private static bool UnderAJump(Vector3 at)
        {
            for (int i = 0; i < 8; i++)
            {
                GameObject ramp = GameObject.Find("Jump" + i);
                if (ramp != null)
                {
                    Vector3 local = ramp.transform.InverseTransformPoint(at);
                    if (Mathf.Abs(local.x) < 20f && local.z > -70f && local.z < 120f)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>The cars look to the side there is more room on.</summary>
        private static float OpenSide(Vector3 at, Quaternion way)
        {
            float Room(Vector3 dir) => Physics.Raycast(at, dir, out RaycastHit hit, 60f) ? hit.distance : 60f;
            return Room(way * Vector3.back) > Room(way * Vector3.forward) + 6f ? 180f : 0f;
        }

        private static bool OnAStreet(RaceRoads roads, Vector3 at)
        {
            foreach (TownBuild town in roads.Towns.Values)
            {
                if (town.Trunk.GetPositionAtDistance(NearestDistanceOn(town.Trunk, at)).FlatDistance(at) > 1500f)
                {
                    continue;
                }

                foreach (StreetEdge street in town.Network.Edges)
                {
                    for (float d = 0f; d <= street.Length; d += 6f)
                    {
                        if (street.Path.GetPositionAtDistance(d).FlatDistance(at) < street.HalfWidth + MeetHalfWide + 2f)
                        {
                            return true;
                        }
                    }
                }
            }

            foreach ((string name, (IRoadPath path, float half)) in roads.Roads)
            {
                if (name != "apron" && name != "freightyard"
                    && path.GetPositionAtDistance(NearestDistanceOn(path, at)).FlatDistance(at) < half + MeetHalfWide + 4f)
                {
                    return true;
                }
            }

            return false;
        }

        private static MeetingPoint AddMeeting(Transform parent, string name, int chapter, Vector3 at, float yaw,
            PrototypeMaterials materials, LitLists lit)
        {
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            var point = new MeetingPoint
            {
                Name = name, Chapter = chapter, Middle = at + turn * Vector3.forward * 4f, Forward = turn * Vector3.forward,
                Stands = new Vector3[4], Facing = new Vector3[4],
            };
            for (int i = 0; i < 4; i++)
            {
                point.Stands[i] = Grounded(at + turn * new Vector3((i - 1.5f) * 4.5f, 0f, 0f));
                point.Facing[i] = turn * Quaternion.Euler(0f, 24f, 0f) * Vector3.forward;
            }

            var s = new PropSketch((x, z) => Grounded(new Vector3(x, at.y, z)));
            var frame = new PlantPlacement(at, Vector3.up, yaw * Mathf.Deg2Rad, 1f, (uint)(chapter * 77 + 5));
            var random = new PlantRandom((uint)(chapter * 131 + 9));
            const float back = -4.6f;

            // A banner between two posts behind the cars, and a string of lamps over them.
            Color tube = chapter == 1 ? NeonMeshes.Amber : chapter == 2 ? NeonMeshes.Cyan : chapter == 3 ? NeonMeshes.Pink
                : chapter == 4 ? NeonMeshes.Ice : NeonMeshes.Lime;
            for (int side = -1; side <= 1; side += 2)
            {
                BuildingKit.Box(s.Buffer, frame, PropSketch.Steel, side * 8.8f, -0.6f, back, 0.08f, 5.4f, 0.08f);
                BuildingKit.Box(s.Buffer, frame, PropSketch.Steel, side * 8.8f, -0.6f, back + 8.6f, 0.06f, 4.8f, 0.06f);
                s.Solidify(frame, side * 8.8f, back, 0.3f, 3f, 0.3f);
                s.Solidify(frame, side * 8.8f, back + 8.6f, 0.3f, 3f, 0.3f);
            }

            BuildingKit.Box(s.Buffer, frame, PropSketch.Black, 0f, 3.2f, back, 8.7f, 1.25f, 0.05f);
            const string word = "STREET MEET";
            const float height = 0.78f;
            float wide = RoadLettering.Width(word, height);
            RoadLettering.Add(s.Buffer, BuildingMeshes.WindowLitSubmesh, word, frame.ToWorld(wide * 0.5f, 3.45f, back + 0.06f),
                -frame.Right, Vector3.up, frame.Forward, height, NeonMeshes.Ice);
            foreach (float y in new[] { 3.26f, 4.34f })
            {
                Vector3 a = frame.ToWorld(-8.5f, y, back + 0.07f), b = frame.ToWorld(8.5f, y, back + 0.07f);
                s.Buffer.AddNeon(BuildingMeshes.WindowLitSubmesh, a, b, b + Vector3.up * 0.06f, a + Vector3.up * 0.06f,
                    frame.Forward, tube);
            }

            for (int row = -1; row <= 1; row++)
            {
                for (int i = 0; i < 11; i++)
                {
                    float t = i / 10f;
                    float z = row == 0 ? back + 8.6f : back + 8.6f * t;
                    float x = row == 0 ? Mathf.Lerp(-8.8f, 8.8f, t) : row * 8.8f;
                    float sag = 4.05f - Mathf.Sin(t * Mathf.PI) * (row == 0 ? 0.7f : 0.35f) + (row == 0 ? 0f : (1f - t) * 0.5f);
                    Vector3 bulb = frame.ToWorld(x, sag, z);
                    foreach (Vector3 dir in new[] { frame.Forward, -frame.Forward, frame.Right, -frame.Right })
                    {
                        Vector3 across = Vector3.Cross(Vector3.up, dir) * 0.09f;
                        Vector3 up = Vector3.up * 0.18f;
                        Vector3 on = bulb + dir * 0.09f;
                        s.Buffer.AddNeon(BuildingMeshes.WindowLitSubmesh, on - across, on + across, on + across + up,
                            on - across + up, dir, NeonMeshes.Amber);
                    }
                }
            }

            // Their light on the ground, one pool to a car and one before them.
            for (int i = 0; i < 5; i++)
            {
                Vector3 middle = i < 4 ? frame.ToWorld((i - 1.5f) * 4.5f, 0f, 1.5f) : frame.ToWorld(0f, 0f, 6f);
                float reach = i < 4 ? 4.2f : 7.5f;
                middle = Grounded(middle) + Vector3.up * 0.05f;
                int mark = s.Buffer.VertexCount;
                for (int k = 0; k < 12; k++)
                {
                    float a0 = k * Mathf.PI / 6f, a1 = (k + 1) * Mathf.PI / 6f;
                    s.Buffer.AddTriangleFacing(BuildingMeshes.LampPoolSubmesh, middle,
                        middle + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * reach,
                        middle + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * reach, Vector3.up);
                }

                s.Buffer.Occlude(mark, (position, normal) => (position - middle).sqrMagnitude < 0.01f ? 0.8f : 0f);
            }

            int[] coats = { PropSketch.Red, PropSketch.Teal, PropSketch.Yellow, PropSketch.White, PropSketch.Sky, PropSketch.Pink };
            for (int i = 0; i < 9; i++)
            {
                // Between the cars and behind them, looking at one or at each other.
                float x = i < 5 ? (i - 2f) * 4.5f + random.Range(-0.3f, 0.3f) : random.Range(-7.5f, 7.5f);
                float z = i < 5 ? random.Range(-1.5f, 1.8f) : random.Range(back + 0.8f, back + 1.6f);
                x = Mathf.Abs(x) > 8.3f ? Mathf.Sign(x) * 8.1f : x;
                FigureMeshes.AddFigure(s.Buffer, frame, x, z, random.Range(-2.4f, 2.4f), coats[i % coats.Length],
                    PropSketch.Black, ref random);
            }

            GameObject made = FinishSketch(parent, "Meeting" + name, s, materials, lit);
            Stream(made);
            AddEye(made, at + turn * new Vector3(8f, 2.3f, 15f), at + Vector3.up * 1.4f);
            return point;

            Vector3 Grounded(Vector3 p) => Physics.Raycast(new Vector3(p.x, at.y + 6f, p.z), Vector3.down,
                out RaycastHit hit, 14f) ? hit.point : new Vector3(p.x, at.y, p.z);
        }

        // --- Beside a race ----------------------------------------------------------------------------------

        private static CourseDressing BuildDressing(Transform parent, PrototypeMaterials materials)
        {
            var holder = new GameObject("CourseDressing");
            holder.transform.SetParent(parent, false);
            CourseDressing dressing = holder.AddComponent<CourseDressing>();
            var crowds = new Mesh[4];
            for (int i = 0; i < crowds.Length; i++)
            {
                crowds[i] = DressingMesh("Crowd" + i, s => AddCrowd(s, i));
            }

            dressing.SetParts(materials.BuildingTint, DressingMesh("Arch", AddArch),
                DressingMesh("ArrowLeft", s => AddArrow(s, 1f)), DressingMesh("ArrowRight", s => AddArrow(s, -1f)), crowds);
            EditorUtility.SetDirty(dressing);
            return dressing;
        }

        private static Mesh DressingMesh(string name, Action<PropSketch> draw)
        {
            var sketch = new PropSketch((x, z) => new Vector3(x, 0f, z));
            draw(sketch);
            sketch.Buffer.MergeTinted(PropSketch.Tints());
            Mesh mesh = sketch.Buffer.ToMesh("Dressing" + name, new List<int>());
            return HorizonAssetUtility.ReplaceAsset(mesh, $"{GeneratedFolder}/Dressing{name}Mesh.asset");
        }

        private static PlantPlacement AtOrigin => new PlantPlacement(Vector3.zero, Vector3.up, 0f, 1f, 1u);

        private static void AddArch(PropSketch s)
        {
            PlantPlacement p = AtOrigin;
            const float half = CourseDressing.ArchHalf;
            for (int side = -1; side <= 1; side += 2)
            {
                BuildingKit.Box(s.Buffer, p, PropSketch.Black, side * half, -0.8f, 0f, 0.22f, 6.9f, 0.28f);
                for (int i = 0; i < 4; i++)
                {
                    BuildingKit.Box(s.Buffer, p, i % 2 == 0 ? PropSketch.Red : PropSketch.White, side * half, i * 0.7f, 0f,
                        0.26f, 0.7f, 0.33f);
                }
            }

            BuildingKit.Box(s.Buffer, p, PropSketch.Red, 0f, 5.0f, 0f, half + 0.22f, 0.24f, 0.26f);
            const int across = 24, rows = 3;
            const float cell = half * 2f / across;
            for (int row = 0; row < rows; row++)
            {
                for (int i = 0; i < across; i++)
                {
                    BuildingKit.Box(s.Buffer, p, (i + row) % 2 == 0 ? PropSketch.White : PropSketch.Black,
                        -half + (i + 0.5f) * cell, 5.24f + row * 0.36f, 0f, cell * 0.5f, 0.36f, 0.2f);
                }
            }
        }

        /// <summary>Faces +z. Seen from there, a positive hand points to the left.</summary>
        private static void AddArrow(PropSketch s, float hand)
        {
            PlantPlacement p = AtOrigin;
            for (int side = -1; side <= 1; side += 2)
            {
                BuildingKit.Box(s.Buffer, p, PropSketch.Steel, side * 0.5f, -0.6f, -0.05f, 0.04f, 1.2f, 0.04f);
            }

            BuildingKit.Box(s.Buffer, p, PropSketch.Red, 0f, 0.45f, 0f, 0.75f, 0.95f, 0.05f);
            for (int i = 0; i < 2; i++)
            {
                float x = (i - 0.5f) * 0.6f;
                foreach (float tip in new[] { -1f, 1f })
                {
                    Vector3 On(float ox, float oy) => p.ToWorld((x + ox) * hand, 0.925f + oy, 0.06f);
                    s.Buffer.AddQuadFacing(PropSketch.White, On(0.2f, 0f), On(-0.12f, tip * 0.36f), On(-0.32f, tip * 0.36f),
                        On(0f, 0f), p.Forward);
                }
            }
        }

        private static void AddCrowd(PropSketch s, int variant)
        {
            PlantPlacement p = AtOrigin;
            var random = new PlantRandom((uint)(variant * 97 + 11));
            const float half = 4.6f, front = 0.95f;
            int[] cloths = { PropSketch.Red, PropSketch.SignBlue, PropSketch.Yellow, PropSketch.Teal };
            string[] words = { "HORIZON", "STREET", "MEISTER", "NITRO" };
            BuildingKit.Box(s.Buffer, p, cloths[variant], 0f, 0.16f, front, half, 0.8f, 0.04f);
            for (int i = 0; i <= 4; i++)
            {
                BuildingKit.Box(s.Buffer, p, PropSketch.Steel, (i - 2f) * half * 0.5f, -0.5f, front - 0.06f, 0.035f, 1.55f, 0.035f);
            }

            BuildingKit.Box(s.Buffer, p, PropSketch.Steel, 0f, 1.0f, front - 0.06f, half, 0.05f, 0.03f);
            const float letter = 0.42f;
            for (int i = 0; i < 2; i++)
            {
                float wide = RoadLettering.Width(words[variant], letter);
                RoadLettering.Add(s.Buffer, PropSketch.White, words[variant],
                    p.ToWorld((i - 0.5f) * -half + wide * 0.5f, 0.35f, front + 0.05f), -p.Right, Vector3.up, p.Forward, letter);
            }

            int[] coats = { PropSketch.Red, PropSketch.Teal, PropSketch.Yellow, PropSketch.White, PropSketch.Sky,
                PropSketch.Pink, PropSketch.Olive };
            for (int i = 0; i < 11; i++)
            {
                float x = Mathf.Lerp(-half + 0.4f, half - 0.4f, i / 10f) + random.Range(-0.16f, 0.16f);
                float z = i % 2 == 0 ? random.Range(0.35f, 0.55f) : random.Range(-0.5f, -0.2f);
                FigureMeshes.AddFigure(s.Buffer, p, x, z, random.Range(-0.5f, 0.5f),
                    coats[(i * 3 + variant) % coats.Length], PropSketch.Black, ref random);
            }
        }
    }
}

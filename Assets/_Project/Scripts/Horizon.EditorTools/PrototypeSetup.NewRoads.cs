using System.Collections.Generic;
using System.Linq;
using Horizon.Core;
using Horizon.Music;
using Horizon.World;
using UnityEditor;
using UnityEngine;

namespace Horizon.EditorTools
{
    public static partial class PrototypeSetup
    {
        /// <summary>Where one end of an added road opens onto another.</summary>
        private readonly struct Mouth
        {
            public readonly string Name;
            public readonly IRoadPath Trunk;
            public readonly RoadShape Shape;
            public readonly Vector3 At;

            public Mouth(string name, IRoadPath trunk, in RoadShape shape, Vector3 at)
            {
                Name = name;
                Trunk = trunk;
                Shape = shape;
                At = at;
            }
        }

        /// <summary>
        /// A road with everything the build asks about one. The older roads are wired by hand in two dozen
        /// places each; these are one entry in a list, and every one of those places walks the list.
        /// </summary>
        private sealed class AddedRoad
        {
            public string Key;
            public string Said;
            public RoadPath Path;
            public RoadCourse Course;
            public RoadShape Shape;
            public Mesh Mesh;
            public Mouth[] Mouths;
            public LandRegion[] Regions = new LandRegion[0];
            public string MapRegion;
            public MusicPlace Tune;
            public Vector2 Range;
            public Color Mood;
            public bool Poles;
        }

        /// <summary>Lays the roads that close the two rings, and the airfield's two.</summary>
        private static List<AddedRoad> LayAddedRoads(Transform parent, PrototypeMaterials materials,
            RoadPath ebental, RoadPath ringAccess, RoadPath bahceAccess)
        {
            RoadShape country = RoadShape.Default;
            RoadShape express = RoadShape.Express;
            var roads = new List<AddedRoad>();

            AddedRoad north = Lay(parent, "Nordabfahrt", "the Nordabfahrt", NordabfahrtCourse.Build(), country,
                materials.RoadSurface, materials,
                new Mouth("NordabfahrtTop", ringAccess, country, WeissjochringCourse.NorthForkPoint),
                new Mouth("NordabfahrtBottom", ebental, country, EbentalCourse.NorthForkPoint));
            north.Regions = new[] { LandRegion.Nordabfahrt(north.Path) };
            north.MapRegion = "Weissjoch";
            north.Tune = MusicPlace.Weissjoch;
            north.Range = new Vector2(1.15f, 0.7f);
            north.Mood = new Color(0.80f, 0.94f, 1.22f);
            roads.Add(north);

            AddedRoad east = Lay(parent, "Express", "the Ostschnellstraße", ExpressCourse.Build(), express,
                materials.ExpressSurface, materials,
                new Mouth("ExpressEnd", bahceAccess, country, BahceRingCourse.ExpressForkPoint));
            float turns = NearestDistanceOn(east.Path, ExpressCourse.AirfieldForkPoint) + 2300f;
            east.Regions = new[]
            {
                LandRegion.Kalk(east.Path, 0f, turns), LandRegion.Anadolu(east.Path, turns),
            };
            east.MapRegion = "Bahçe";
            east.Tune = MusicPlace.Autobahn;
            east.Range = new Vector2(0.66f, 0.05f);
            east.Mood = new Color(1.16f, 0.88f, 0.76f);
            roads.Add(east);

            AddedRoad runway = Lay(parent, "Runway", "the runway", AirfieldCourse.BuildRunway(), RoadShape.Runway,
                materials.RunwaySurface, materials);
            runway.MapRegion = "Bahçe";
            runway.Tune = MusicPlace.Autobahn;
            runway.Range = east.Range;
            runway.Mood = east.Mood;

            AddedRoad field = Lay(parent, "AirfieldRoad", "the airfield road", AirfieldCourse.BuildRoad(), country,
                materials.RoadSurface, materials,
                new Mouth("AirfieldGate", east.Path, express, ExpressCourse.AirfieldForkPoint),
                new Mouth("AirfieldRunway", runway.Path, RoadShape.Runway,
                    AirfieldCourse.At(90f, 0f)));
            field.MapRegion = "Bahçe";
            field.Tune = MusicPlace.Autobahn;
            field.Range = east.Range;
            field.Mood = east.Mood;
            roads.Add(runway);
            roads.Add(field);
            return roads;
        }

        private static AddedRoad Lay(Transform parent, string key, string said, RoadCourse course, in RoadShape shape,
            Material surface, PrototypeMaterials materials, params Mouth[] mouths)
        {
            var host = new GameObject(key + "RoadPath");
            host.transform.SetParent(parent, false);
            RoadPath path = host.AddComponent<RoadPath>();
            path.SetControlPoints(course.ControlPoints);
            ReportCourse(course, path, said);

            // An end that opens onto another road stops where that road's edge is, and the throat goes on.
            float from = 0f;
            float to = path.Length;
            foreach (Mouth mouth in mouths)
            {
                ResolveBranchMouth(path, mouth.At, out float at, out float sign, out _);
                float trim = TrunkForkBuilder.RibbonTrim(mouth.Trunk, mouth.Shape,
                    NearestDistanceOn(mouth.Trunk, mouth.At), path, shape, at, sign);
                if (sign > 0f)
                {
                    from = trim;
                }
                else
                {
                    to = path.Length - trim;
                }
            }

            Mesh mesh = RoadMeshBuilder.BuildRoad(path, shape, key + "RoadMesh", from, to);
            mesh = HorizonAssetUtility.ReplaceAsset(mesh, $"{GeneratedFolder}/{key}RoadMesh.asset");
            GameObject road = CreateMeshObject(parent, key + "Road", mesh, new[] { surface, materials.RoadShoulder },
                surfaces: CarriagewaySurfaces);
            WorldChunk chunk = road.AddComponent<WorldChunk>();
            chunk.RecalculateBounds();
            chunk.SetBounds(chunk.Center, 100000f);

            return new AddedRoad
            {
                Key = key, Said = said, Path = path, Course = course, Shape = shape, Mesh = mesh, Mouths = mouths,
            };
        }

        /// <summary>Rails, posts, signs, bores, bridges and the mouths, on every added road.</summary>
        private static void FurnishAddedRoads(Transform parent, List<AddedRoad> roads, MountainField field,
            PrototypeMaterials materials, List<(Vector3 At, string Road)> signPosts)
        {
            foreach (AddedRoad road in roads)
            {
                BuildCoveredSections(parent, road.Path, road.Shape, road.Course, field, materials, road.Key + "Road");
                BuildBridges(parent, road.Path, road.Shape, field, road.Course, materials, road.Key + "Road");
                if (road.Key != "Runway")
                {
                    BuildGuardRails(parent, road.Path, road.Shape, field, road.Course, materials, road.Key + "Road");
                    BuildDelineatorPosts(parent, road.Path, road.Shape, field, road.Course, materials, road.Key + "Road");
                    BuildRoadSigns(parent, road.Path, road.Shape, road.Course, materials, road.Key + "Road", signPosts);
                }

                foreach (Mouth mouth in road.Mouths)
                {
                    BuildTrunkFork(parent, mouth.Name + "Fork", mouth.Trunk, mouth.Shape, mouth.At, road.Path,
                        road.Shape, road.Mesh, materials);
                }
            }
        }

        private static void ValidateAddedRoads(List<AddedRoad> roads, MountainField field)
        {
            foreach (AddedRoad road in roads)
            {
                ValidateRoadClearance(road.Path, road.Shape, field, road.Course, road.Said);
                ValidateRoadSupport(road.Path, road.Shape, field, road.Course, road.Said);
                ValidateBridges(road.Path, field, road.Course);
            }
        }

        /// <summary>The level ground an airfield stands on: runway, apron and a margin round both.</summary>
        private static void AddAirfieldSamples(List<Vector3> levelSamples, in TerrainShape terrain)
        {
            float pitch = Mathf.Max(terrain.VergeWidth, terrain.CellSize * 2f) * 0.5f;
            for (float along = -40f; along <= AirfieldCourse.RunwayLength + 60f; along += pitch)
            {
                bool apron = along > AirfieldCourse.ApronFrom - 60f && along < AirfieldCourse.ApronTo + 60f;
                float to = apron ? RoadShape.Runway.HalfWidth + AirfieldCourse.ApronDepth + 60f : 60f;
                for (float across = -60f; across <= to; across += pitch)
                {
                    levelSamples.Add(AirfieldCourse.At(along, across));
                }
            }
        }

        /// <summary>The traffic's way round both rings.</summary>
        private static List<TrafficNetworkBuilder.LinkRoad> AddedLinks(List<AddedRoad> roads, RoadPath ebental,
            RoadPath weissjoch, RoadPath ringAccess, RoadPath yalikoy, RoadPath bahceAccess, int hochstadt)
        {
            RoadShape country = RoadShape.Default;
            RoadShape express = RoadShape.Express;
            AddedRoad north = roads.Find(r => r.Key == "Nordabfahrt");
            AddedRoad east = roads.Find(r => r.Key == "Express");
            float top = NearestDistanceOn(ringAccess, WeissjochringCourse.NorthForkPoint);
            float end = NearestDistanceOn(bahceAccess, BahceRingCourse.ExpressForkPoint);
            float narrow = TrunkForkBuilder.MouthHalfWidth(country, country);
            float wide = TrunkForkBuilder.MouthHalfWidth(express, country);

            // Nobody drives on to either circuit: the lanes stop where the new road leaves.
            return new List<TrafficNetworkBuilder.LinkRoad>
            {
                new TrafficNetworkBuilder.LinkRoad(ringAccess, country, TrafficNetworkBuilder.Joint.EndOf(weissjoch),
                    TrafficNetworkBuilder.Joint.Nowhere, 16f, false, top, narrow),
                new TrafficNetworkBuilder.LinkRoad(north.Path, country,
                    TrafficNetworkBuilder.Joint.EndOf(ringAccess, country),
                    TrafficNetworkBuilder.Joint.Fork(ebental, country,
                        NearestDistanceOn(ebental, EbentalCourse.NorthForkPoint)), 15f),
                new TrafficNetworkBuilder.LinkRoad(bahceAccess, country, TrafficNetworkBuilder.Joint.EndOf(yalikoy),
                    TrafficNetworkBuilder.Joint.Nowhere, 19f, false, end, wide),
                new TrafficNetworkBuilder.LinkRoad(east.Path, express,
                    TrafficNetworkBuilder.Joint.Gate(hochstadt, HochstadtLayout.SouthEastGateNode),
                    TrafficNetworkBuilder.Joint.EndOf(bahceAccess, country), 23f, true),
            };
        }

        /// <summary>The two lines a drift is judged along. They are paths and no roads.</summary>
        private static void LayDriftLines(Transform parent, TownBuild hochstadt)
        {
            TownSquare yard = hochstadt.Network.Squares.First(s => s.Yard);
            var trunk = hochstadt.Trunk;
            Vector3 middle = TownShape.ToWorld(trunk, hochstadt.Shape, 800f, 690f);
            Line(DriftCourse.YardPath, DriftCourse.Build(middle, HochstadtCourse.EastGateHeading, 1f,
                at => yard.PavedHeightAt(at.x, at.z)));

            float level = AirfieldCourse.RunwayStart.y + RoadShape.Runway.SurfaceLift;
            Line(DriftCourse.ApronPath, DriftCourse.Build(
                AirfieldCourse.At((AirfieldCourse.ApronFrom + AirfieldCourse.ApronTo) * 0.5f,
                    RoadShape.Runway.HalfWidth + AirfieldCourse.ApronDepth * 0.5f - 14f),
                AirfieldCourse.Heading, 1.2f, _ => level));

            void Line(string name, Vector3[] points)
            {
                var host = new GameObject(name);
                host.transform.SetParent(parent, false);
                host.AddComponent<RoadPath>().SetControlPoints(points);
            }
        }

        /// <summary>
        /// Containers round the edge of the freight yard and inside its loop, and the lamps over it. Whatever
        /// would stand in the line a drift is judged along is left out.
        /// </summary>
        private static void BuildFreightYard(Transform parent, TownBuild hochstadt, PrototypeMaterials materials,
            LitLists lit)
        {
            TownSquare yard = hochstadt.Network.Squares.First(q => q.Yard);
            Vector3 middle = TownShape.ToWorld(hochstadt.Trunk, hochstadt.Shape, 800f, 690f);
            float heading = HochstadtCourse.EastGateHeading;
            Vector3[] line = DriftCourse.Build(middle, heading, 1f, at => at.y);
            Quaternion turn = Quaternion.Euler(0f, heading, 0f);
            var random = new PlantRandom(0x46726569u);
            int[] paints =
            {
                PropSketch.Red, PropSketch.Sky, PropSketch.Teal, PropSketch.Yellow, PropSketch.Steel, PropSketch.Hide,
            };

            bool Clear(Vector3 at, float needed)
            {
                foreach (Vector3 on in line)
                {
                    if (new Vector2(on.x - at.x, on.z - at.z).magnitude < needed)
                    {
                        return false;
                    }
                }

                return true;
            }

            int boxes = 0;
            for (int part = -1; part <= 1; part++)
            {
                var sketch = new PropSketch((x, z) => new Vector3(x, yard.PavedHeightAt(x, z), z));
                for (float along = part * 124f - 62f + 8f; along < part * 124f + 62f; along += 15.5f)
                {
                    for (float across = -70f; across <= 70f; across += 7f)
                    {
                        // Rows with lanes between them, and not everywhere: a yard is mostly room.
                        if (Mathf.Abs(across) < 62f && !random.Chance(0.34f))
                        {
                            continue;
                        }

                        Vector3 at = middle + turn * new Vector3(across, 0f, along);
                        if (!Clear(at, DriftCourse.HalfWidth + 13f) || random.Chance(0.25f))
                        {
                            continue;
                        }

                        PlantPlacement place = new PlantPlacement(sketch.Ground(at), Vector3.up,
                            (heading + 90f) * Mathf.Deg2Rad, 1f, random.NextSeed());
                        int high = random.Chance(0.45f) ? 2 : random.Chance(0.3f) ? 3 : 1;
                        for (int i = 0; i < high; i++)
                        {
                            YardMeshes.AddContainer(sketch, place, i * 2.6f,
                                paints[(int)(random.NextSeed() % (uint)paints.Length)]);
                            boxes++;
                        }

                        sketch.Solidify(place, 0f, 0f, 12.1f, high * 2.6f, 2.4f);
                    }
                }

                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 at = middle + turn * new Vector3(side * 78f, 0f, part * 124f);
                    YardMeshes.AddFloodlight(sketch, new PlantPlacement(sketch.Ground(at), Vector3.up,
                        (heading - side * 90f) * Mathf.Deg2Rad, 1f, 1u), 15f, 34f, 0.12f, NeonMeshes.Amber);
                }

                GameObject made = FinishSketch(parent, $"FreightYard{part + 1}", sketch, materials, lit);
                Stream(made);
                AddEye(made, middle + turn * new Vector3(0f, 0f, part * 124f - 90f) + Vector3.up * 1.7f, middle);
            }

            Debug.Log($"[Horizon] Freight yard: {boxes} containers.");
        }

        /// <summary>Nothing grows on an airfield: not on the apron, and not within thirty metres of the runway.</summary>
        private static void ClearAirfield(PropPlan props)
        {
            for (float along = -20f; along <= AirfieldCourse.RunwayLength + 40f; along += 22f)
            {
                bool apron = along > AirfieldCourse.ApronFrom - 30f && along < AirfieldCourse.ApronTo + 30f;
                float to = apron ? RoadShape.Runway.HalfWidth + AirfieldCourse.ApronDepth + 25f : 38f;
                for (float across = -38f; across <= to; across += 19f)
                {
                    Vector3 at = AirfieldCourse.At(along, across);
                    props.Clearings.Add(new Vector3(at.x, 16f, at.z));
                }
            }
        }

        /// <summary>The airfield's apron and everything on it, and the lamps and paint of its runway.</summary>
        private static void BuildAirfield(Transform parent, PrototypeMaterials materials, LitLists lit)
        {
            float edge = RoadShape.Runway.HalfWidth;
            float lift = RoadShape.Runway.SurfaceLift;
            float level = AirfieldCourse.RunwayStart.y + lift;
            float far = edge + AirfieldCourse.ApronDepth;
            float inwards = (AirfieldCourse.Heading - 90f) * Mathf.Deg2Rad;

            Vector3 On(float along, float across, float up = 0f)
            {
                Vector3 at = AirfieldCourse.At(along, across);
                at.y = level + up;
                return at;
            }

            BuildApron(parent, materials, edge, far, On);

            PlantPlacement Facing(float along, float across, float turn, uint seed) => new PlantPlacement(
                On(along, across), Vector3.up, inwards + turn * Mathf.Deg2Rad, 1f, seed);

            var buildings = new PropSketch((x, z) => new Vector3(x, level, z));
            int[] marks = { PropSketch.Red, PropSketch.Teal, PropSketch.Yellow };
            for (int i = 0; i < 3; i++)
            {
                YardMeshes.AddHangar(buildings, Facing(690f + i * 62f, far - 14f, 0f, 1u), 22f, 17f, PropSketch.White, marks[i]);
            }

            YardMeshes.AddControlTower(buildings, Facing(905f, far - 6f, 0f, 1u));
            YardMeshes.AddPlane(buildings, Facing(690f, far - 18f, 0f, 1u), PropSketch.Red);
            for (int i = 0; i < 4; i++)
            {
                YardMeshes.AddPlane(buildings, Facing(960f + i * 17f, far - 14f, 24f, 1u), marks[i % 3]);
            }

            Vector3[] line = DriftCourse.Build(On((AirfieldCourse.ApronFrom + AirfieldCourse.ApronTo) * 0.5f,
                edge + AirfieldCourse.ApronDepth * 0.5f - 14f), AirfieldCourse.Heading, 1.2f, _ => level);
            for (int i = 0; i < 5; i++)
            {
                float along = Mathf.Lerp(AirfieldCourse.ApronFrom + 25f, AirfieldCourse.ApronTo - 25f, i / 4f);

                // The mast stands clear of the line a drift is judged along, which swings right across here.
                float across = far - 26f, most = 0f;
                float about = along;
                for (float a = about - 24f; a <= about + 24f; a += 4f)
                {
                    for (float c = edge + 14f; c < far - 25f; c += 3f)
                    {
                        float off = 999f;
                        foreach (Vector3 on in line)
                        {
                            off = Mathf.Min(off, on.FlatDistance(On(a, c)));
                        }

                        if (Mathf.Min(off, 24f) > most)
                        {
                            (most, across, along) = (Mathf.Min(off, 24f), c, a);
                        }
                    }
                }

                YardMeshes.AddFloodlight(buildings, Facing(along, across, 0f, 1u), 16f, 38f, 0.03f, NeonMeshes.Ice);
            }

            GameObject stand = FinishSketch(parent, "AirfieldBuildings", buildings, materials, lit);
            Stream(stand);
            AddEye(stand, On(700f, edge + 20f, 1.7f), On(780f, far, 4f));

            // Lamps along both edges and the paint at both ends, in pieces that stream.
            const float piece = 500f;
            for (float from = 0f; from < AirfieldCourse.RunwayLength; from += piece)
            {
                var strip = new PropSketch((x, z) => new Vector3(x, level, z));
                for (float along = from; along < from + piece; along += 50f)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        bool open = side > 0 && along > AirfieldCourse.ApronFrom - 5f && along < AirfieldCourse.ApronTo + 5f;
                        bool road = side < 0 && along > 40f && along < 150f;
                        if (!open && !road)
                        {
                            Lamp(strip, On(along, side * (edge + 0.7f)), along < 1700f ? NeonMeshes.Ice : NeonMeshes.Amber);
                        }
                    }
                }

                if (from < 1f)
                {
                    Keys(20f);
                }

                if (from + piece >= AirfieldCourse.RunwayLength)
                {
                    Keys(AirfieldCourse.RunwayLength - 55f);
                }

                void Keys(float at)
                {
                    for (int i = -4; i <= 4; i++)
                    {
                        if (i != 0)
                        {
                            float x = i * 3.4f;
                            strip.Buffer.AddQuadFacing(PropSketch.White, On(at, x - 0.9f, 0.045f), On(at + 32f, x - 0.9f, 0.045f),
                                On(at + 32f, x + 0.9f, 0.045f), On(at, x + 0.9f, 0.045f), Vector3.up);
                        }
                    }
                }

                GameObject made = FinishSketch(parent, $"RunwayLamps{from:0}", strip, materials, lit);
                Stream(made);
            }

            void Lamp(PropSketch strip, Vector3 at, Color colour)
            {
                var p = new PlantPlacement(at - Vector3.up * 0.2f, Vector3.up, inwards, 1f, 1u);
                BuildingKit.Box(strip.Buffer, p, PropSketch.Yellow, 0f, -0.3f, 0f, 0.1f, 0.62f, 0.1f);
                for (int side = 0; side < 4; side++)
                {
                    Vector3 outward = Quaternion.Euler(0f, side * 90f, 0f) * p.Forward;
                    Vector3 across = Vector3.Cross(Vector3.up, outward) * 0.16f;
                    Vector3 mid = p.Position + Vector3.up * 0.45f + outward * 0.16f;
                    strip.Buffer.AddNeon(BuildingMeshes.WindowLitSubmesh, mid - across - Vector3.up * 0.13f,
                        mid + across - Vector3.up * 0.13f, mid + across + Vector3.up * 0.13f, mid - across + Vector3.up * 0.13f,
                        outward, colour);
                }
            }
        }

        /// <summary>
        /// Slabs of concrete, laid flush against the edge of the runway and with a skirt down into the ground on
        /// the other three sides, because the terrain is kept half a metre under every road.
        /// </summary>
        private static void BuildApron(Transform parent, PrototypeMaterials materials, float near, float far,
            System.Func<float, float, float, Vector3> on)
        {
            const float slab = 20f;
            var buffer = new VegetationMeshBuffer(3);
            var random = new PlantRandom(77u);
            float from = AirfieldCourse.ApronFrom;
            float to = AirfieldCourse.ApronTo;
            for (float along = from; along < to - 1f; along += slab)
            {
                for (float across = near; across < far - 1f; across += slab)
                {
                    float end = Mathf.Min(across + slab, far);
                    int mark = buffer.VertexCount;
                    buffer.AddQuadFacing(0, on(along, across, 0f), on(along + slab, across, 0f), on(along + slab, end, 0f),
                        on(along, end, 0f), Vector3.up);
                    buffer.Occlude(mark, random.Range(0.88f, 1f));
                }
            }

            void Skirt(float a0, float c0, float a1, float c1, Vector3 outward) => buffer.AddQuadFacing(1,
                on(a0, c0, 0f), on(a1, c1, 0f), on(a1, c1, -1.2f), on(a0, c0, -1.2f), outward + Vector3.up * 0.01f);
            Skirt(from, near, from, far, -AirfieldCourse.Forward);
            Skirt(to, near, to, far, AirfieldCourse.Forward);
            Skirt(from, far, to, far, AirfieldCourse.Right);

            void Paint(float a0, float c0, float a1, float c1) => buffer.AddQuadFacing(2,
                on(a0, c0, 0.02f), on(a1, c0, 0.02f), on(a1, c1, 0.02f), on(a0, c1, 0.02f), Vector3.up);
            Paint(from + 10f, near + 14f, to - 10f, near + 14.4f);
            Paint(from + 10f, far - 45f, to - 10f, far - 44.6f);
            for (float along = from + 70f; along < to - 60f; along += 62f)
            {
                Paint(along - 0.2f, far - 45f, along + 0.2f, far - 32f);
            }

            buffer.MergeTinted(new Color?[]
            {
                new Color(0.34f, 0.34f, 0.33f), new Color(0.28f, 0.27f, 0.25f), new Color(0.72f, 0.52f, 0.10f),
            });
            var used = new List<int>();
            Mesh mesh = HorizonAssetUtility.ReplaceAsset(buffer.ToMesh("ApronMesh", used), GeneratedFolder + "/ApronMesh.asset");
            GameObject made = CreateMeshObject(parent, "Apron", mesh, new[] { materials.TownStreet },
                surfaces: new[] { SurfaceKind.Asphalt });
            WorldChunk chunk = made.AddComponent<WorldChunk>();
            chunk.RecalculateBounds();
            chunk.SetBounds(chunk.Center, 100000f);
        }

        private static T[] With<T>(T[] those, IEnumerable<T> more) => those.Concat(more).ToArray();
    }
}

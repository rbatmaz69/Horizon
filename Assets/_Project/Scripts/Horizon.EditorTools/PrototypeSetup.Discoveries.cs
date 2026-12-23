using System;
using System.Collections.Generic;
using System.Linq;
using Horizon.Game;
using Horizon.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Horizon.EditorTools
{
    /// <summary>The things to find, what to photograph, and the list the journal counts.</summary>
    public static partial class PrototypeSetup
    {
        /// <summary>
        /// Forty finds. Each takes a stretch of its own road, so no two of a road can end up side by side, and
        /// the search picks the spot. <c>FindReach</c> past the edge of the road is where it counts.
        /// </summary>
        private static List<PropWish> DiscoveryWishes(
            RoadShape road, RoadShape motorway, RoadShape circuit,
            IRoadPath pass, RoadCourse passCourse, IRoadPath ebental, RoadCourse ebentalCourse,
            IRoadPath stadtfeld, RoadCourse stadtfeldCourse, IRoadPath kalkgrat, RoadCourse kalkgratCourse,
            IRoadPath meerenge, RoadCourse meerengeCourse, IRoadPath yalikoy, RoadCourse yalikoyCourse,
            IRoadPath coast, RoadCourse coastCourse, IRoadPath weissjoch, RoadCourse weissjochCourse,
            IRoadPath ring, RoadCourse ringCourse, IRoadPath bahce, RoadCourse bahceCourse,
            IRoadPath eastbound, RoadCourse motorwayCourse)
        {
            var wishes = new List<PropWish>();

            void Along(string label, IRoadPath path, RoadCourse course, RoadShape shape, float from, float to, int side,
                params (string Name, float Half, Action<PropSketch, PlantPlacement, PlantRandom> Draw)[] things)
            {
                float window = (to - from) / things.Length;
                for (int i = 0; i < things.Length; i++)
                {
                    wishes.Add(new PropWish
                    {
                        // A letter and not a number: the preview tells kinds apart by the name without its digits.
                        Name = "Find" + label + (char)('A' + i), Find = things[i].Name,
                        Path = path, Course = course, Shape = shape, Side = side,
                        From = from + window * i + window * 0.06f, To = from + window * (i + 1) - window * 0.06f,
                        Reach = new Vector3(things[i].Half, 2.8f, 2.8f), Near = 5f, Far = 32f,
                        Uneven = 2.2f, Below = 5f, Above = 11f, Draw = things[i].Draw,
                    });
                }
            }

            Along("Pass", pass, passCourse, road, MountainPassCourse.TownEndDistance + 200f, pass.Length - 150f, 0,
                ("The Last Summer", 4f, (s, p, r) => DiscoveryMeshes.Camper(s, p, ref r)),
                ("The Fishing Bear", 2f, (s, p, r) => DiscoveryMeshes.Bear(s, p, PropSketch.Hide, ref r)),
                ("The Stone Circle", 5.2f, (s, p, r) => DiscoveryMeshes.StoneCircle(s, p, false, ref r)),
                ("The Night Camp", 4f, (s, p, r) => DiscoveryMeshes.Camp(s, p, PropSketch.Yellow, ref r)));

            Along("Ebental", ebental, ebentalCourse, road, 250f, ebental.Length - 250f, 0,
                ("The Giant's Chair", 2.2f, (s, p, r) => DiscoveryMeshes.GiantChair(s, p, PropSketch.Red)),
                ("The Piano in the Field", 1.8f, (s, p, r) => DiscoveryMeshes.Piano(s, p, PropSketch.Hide)),
                ("The Red Balloon", 4.5f, (s, p, r) => DiscoveryMeshes.Balloon(s, p, PropSketch.Red, PropSketch.Yellow)),
                ("The Tree House", 3.4f, (s, p, r) => DiscoveryMeshes.TreeHouse(s, p, ref r)));

            Along("Stadtfeld", stadtfeld, stadtfeldCourse, road, 300f, stadtfeld.Length - 300f, 0,
                ("The Rocket", 4f, (s, p, r) => DiscoveryMeshes.Rocket(s, p)),
                ("The Old Pump", 1.8f, (s, p, r) => DiscoveryMeshes.OldPump(s, p, PropSketch.Red)),
                ("The Phone Box", 1.2f, (s, p, r) => DiscoveryMeshes.PhoneBox(s, p)),
                ("The Duck", 3.2f, (s, p, r) => DiscoveryMeshes.Duck(s, p, PropSketch.Yellow)));

            Along("Kalkgrat", kalkgrat, kalkgratCourse, road, 150f, kalkgrat.Length - 120f, 0,
                ("The Stargazer", 2.9f, (s, p, r) => DiscoveryMeshes.Observatory(s, p)),
                ("The Wind Harp", 2.6f, (s, p, r) => DiscoveryMeshes.WindHarp(s, p)),
                ("The White Stones", 5.2f, (s, p, r) => DiscoveryMeshes.StoneCircle(s, p, true, ref r)),
                ("The Ridge Camp", 4f, (s, p, r) => DiscoveryMeshes.Camp(s, p, PropSketch.Teal, ref r)));

            Along("Meerenge", meerenge, meerengeCourse, road, 100f, MeerengeCourse.CrossingStart - 250f, 0,
                ("The Boat on Land", 2.6f, (s, p, r) => DiscoveryMeshes.RowBoat(s, p, PropSketch.Red)),
                ("The Message in a Bottle", 3f, (s, p, r) => DiscoveryMeshes.Bottle(s, p)),
                ("The Anchor", 2.4f, (s, p, r) => DiscoveryMeshes.Anchor(s, p)),
                ("The Captain's Telescope", 1.9f, (s, p, r) => DiscoveryMeshes.Telescope(s, p)));

            Along("Anadolu", yalikoy, yalikoyCourse, road, YalikoyCourse.CityEnd + 150f, yalikoy.Length - 120f, 0,
                ("The Blue Door", 1.8f, (s, p, r) => DiscoveryMeshes.Door(s, p, PropSketch.Sky)),
                ("The Old Spring", 2.2f, (s, p, r) => DiscoveryMeshes.Spring(s, p, PropSketch.Teal)),
                ("The Swing in the Olive Tree", 3.6f, (s, p, r) => DiscoveryMeshes.Swing(s, p, PropSketch.Olive, PropSketch.OliveDark, ref r)),
                ("The Blue Balloon", 4.5f, (s, p, r) => DiscoveryMeshes.Balloon(s, p, PropSketch.Sky, PropSketch.White)));

            Along("Westmeer", coast, coastCourse, road, 120f, coast.Length - 120f, 0,
                ("The Beach Hut", 1.9f, (s, p, r) => DiscoveryMeshes.BeachHut(s, p)),
                ("The Blue Boat", 2.6f, (s, p, r) => DiscoveryMeshes.RowBoat(s, p, PropSketch.Sky)),
                ("The White Chair", 2.2f, (s, p, r) => DiscoveryMeshes.GiantChair(s, p, PropSketch.White)));

            Along("Weissjoch", weissjoch, weissjochCourse, road, 500f, weissjoch.Length - 150f, 0,
                ("The Wood Bear", 2f, (s, p, r) => DiscoveryMeshes.Bear(s, p, Pale, ref r)),
                ("The Forest Swing", 3.6f, (s, p, r) => DiscoveryMeshes.Swing(s, p, PropSketch.OliveDark, PropSketch.VineGreen, ref r)),
                ("The Lost Sledge", 2.4f, (s, p, r) => DiscoveryMeshes.Sledge(s, p)),
                ("The Snowman", 2.2f, (s, p, r) => DiscoveryMeshes.Snowman(s, p, ref r)),
                ("The Winter Piano", 1.8f, (s, p, r) => DiscoveryMeshes.Piano(s, p, PropSketch.Black)));

            Along("Weissjochring", ring, ringCourse, circuit, 1500f, ring.Length - 900f, 0,
                ("The Golden Cup", 1.8f, (s, p, r) => DiscoveryMeshes.Cup(s, p)),
                ("The Tyre Tower", 1.6f, (s, p, r) => DiscoveryMeshes.TyreTower(s, p, ref r)));

            Along("Bahce", bahce, bahceCourse, circuit, 700f, bahce.Length - 300f, 0,
                ("The Moon Gate", 3.6f, (s, p, r) => DiscoveryMeshes.MoonGate(s, p, PropSketch.White, ref r)),
                ("The Painter's Easel", 1.8f, (s, p, r) => DiscoveryMeshes.Easel(s, p)),
                ("The Long Table", 3f, (s, p, r) => DiscoveryMeshes.LaidTable(s, p, PropSketch.White, PropSketch.Pink)),
                ("The Blossom Swing", 3.6f, (s, p, r) => DiscoveryMeshes.Swing(s, p, PropSketch.Pink, PropSketch.White, ref r)));

            Along("Autobahn", eastbound, motorwayCourse, motorway, 900f, eastbound.Length - 600f, 1,
                ("The Yellow Pump", 1.8f, (s, p, r) => DiscoveryMeshes.OldPump(s, p, PropSketch.Yellow)),
                ("The Pink Duck", 3.2f, (s, p, r) => DiscoveryMeshes.Duck(s, p, PropSketch.Pink)));

            return wishes;
        }

        /// <summary>The same list with nowhere to stand, for the picture of every one of them.</summary>
        internal static List<(string Name, Action<PropSketch, PlantPlacement, PlantRandom> Draw)> FindsForPreview()
        {
            var straight = new GameObject("Straight") { hideFlags = HideFlags.DontSave };
            try
            {
                RoadPath p = straight.AddComponent<RoadPath>();
                p.SetControlPoints(new[] { Vector3.zero, Vector3.forward * 6000f, Vector3.forward * 12000f });
                RoadShape s = RoadShape.Default;
                return DiscoveryWishes(s, s, s, p, null, p, null, p, null, p, null, p, null, p, null, p, null, p, null,
                    p, null, p, null, p, null).ConvertAll(wish => (wish.Find, wish.Draw));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(straight);
            }
        }

        private const int Pale = BuildingMeshes.TimberPaleSubmesh;

        /// <summary>How far past the edge of its road a find still counts from.</summary>
        private const float FindReach = 13f;

        /// <summary>A viewpoint has always counted from thirty metres: its lay-by is 38 across.</summary>
        private const float ViewReach = 30f;

        /// <summary>One subject per region: what it is called, and which thing in the world it is.</summary>
        private static readonly (string Region, string Motif, string Group, float Up)[] Motifs =
        {
            ("The Pass", "The waterfall", "Waterfall0", 6f),
            ("Ebental", "A vineyard", "Vineyard0", 1.5f),
            ("Stadtfeld", "A wind turbine", "Turbine0", 26f),
            ("Kalkgrat", "The rock needles", "KalkNeedles0", 5f),
            ("Meerenge", "The great bridge", null, 0f),
            ("Anadolu", "The temple", "Temple0", 4f),
            ("Westmeer", "The lighthouse", null, 0f),
            ("Weissjoch", "A mountain hut", "MountainHut0", 3f),
            ("Weissjochring", "The grandstand", "RingStand0", 4f),
            ("Bahçe", "The stand in blossom", "BahceStand0", 4f),
            ("Autobahn", "The signs over the road", null, 0f),
        };

        /// <summary>Where the lighthouse stands. Set by <c>BuildHarbour</c>, read by the map.</summary>
        private static Vector3 lighthouseTop;

        /// <summary>
        /// Writes the stops and the motifs into the map, before it is saved. Every viewpoint of every course is
        /// one, whether or not the drawing gives it a mark of its own.
        /// </summary>
        private static void FillStops(
            WorldMap map, IReadOnlyList<WorldMapBuilder.Featured> featured, IReadOnlyDictionary<IRoadPath, string> regionOf,
            PropPlan props, IRoadPath meerenge, IRoadPath motorway)
        {
            var at = new List<Vector2>();
            var names = new List<string>();
            var kinds = new List<byte>();
            var regions = new List<int>();
            var reaches = new List<float>();

            int RegionIndex(IRoadPath path)
            {
                for (int i = 0; regionOf.TryGetValue(path, out string wanted) && i < map.RegionCount; i++)
                {
                    if (map.RegionNameOf(i) == wanted)
                    {
                        return i;
                    }
                }

                Debug.LogError("[Horizon] A road with something to find on it belongs to no region of the map.");
                return 0;
            }

            void Add(Vector3 position, string name, MapStopKind kind, int region, float reach)
            {
                if (names.Contains(name))
                {
                    Debug.LogError($"[Horizon] Two stops are called '{name}', and the save tells them apart by name.");
                    return;
                }

                at.Add(new Vector2(position.x, position.z));
                names.Add(name);
                kinds.Add((byte)kind);
                regions.Add(region);
                reaches.Add(reach);
            }

            foreach (WorldMapBuilder.Featured road in featured)
            {
                foreach (RoadFeature feature in road.Course.Features)
                {
                    if (feature.Kind == RoadFeatureKind.Viewpoint)
                    {
                        Add(road.Path.GetPositionAtDistance(feature.StartDistance), feature.Name, MapStopKind.View,
                            RegionIndex(road.Path), ViewReach);
                    }
                }
            }

            int views = names.Count;
            foreach (PropGroup group in props.Groups)
            {
                if (group.Wish.Find != null)
                {
                    // From the middle of the thing to the far edge of the road it stands by.
                    float off = group.Off + group.Wish.Reach.y + group.Wish.Shape.OuterHalfWidth * 2f;
                    Add(group.Place.Position, group.Wish.Find, MapStopKind.Find, RegionIndex(group.Wish.Path), off + FindReach);
                }
            }

            var motifAt = new Vector3[map.RegionCount];
            var motifName = new string[map.RegionCount];
            for (int i = 0; i < map.RegionCount; i++)
            {
                (string Region, string Motif, string Group, float Up) motif = Motifs.First(m => m.Region == map.RegionNameOf(i));
                motifName[i] = motif.Motif;
                PropGroup group = props.Groups.Find(g => g.Name == motif.Group);
                if (group != null)
                {
                    motifAt[i] = group.Place.Position + Vector3.up * motif.Up;
                }
                else if (motif.Region == "Meerenge")
                {
                    motifAt[i] = meerenge.GetPositionAtDistance(
                        MeerengeCourse.CrossingStart + MeerengeCourse.StructureLength * 0.5f) + Vector3.up * 12f;
                }
                else if (motif.Region == "Westmeer")
                {
                    motifAt[i] = lighthouseTop;
                }
                else if (motif.Region == "Autobahn" && gantryAt.HasValue)
                {
                    motifAt[i] = gantryAt.Value;
                }
                else
                {
                    Debug.LogError($"[Horizon] Nothing in the world is '{motif.Motif}', so {motif.Region} has no "
                                   + "picture to take. See Motifs.");
                }
            }

            map.SetStops(at.ToArray(), names.ToArray(), kinds.ToArray(), regions.ToArray(), reaches.ToArray(), motifAt, motifName);
            Debug.Log($"[Horizon] Journal: {views} viewpoints, {names.Count - views} finds and {map.RegionCount} motifs; with "
                      + $"{ScenicDrives.All.Length} drives that is {Rewards.TotalOf(map)} things. The last gift is at {Rewards.Last}.");

            foreach (string name in names.Skip(views).Concat(motifName))
            {
                if (!UiText.Has(name))
                {
                    Debug.LogWarning($"[Horizon] '{name}' has no German name in UiText.");
                }
            }
        }

        /// <summary>The first gantry over the motorway, for its picture.</summary>
        private static Vector3? gantryAt;

        /// <summary>A drive is a list of names, and a name nothing answers to is a drive that never ends.</summary>
        private static void ValidateDrives(WorldMap map, IReadOnlyList<SpawnPoint> spawns)
        {
            foreach (ScenicDrives.Drive drive in ScenicDrives.All)
            {
                bool Known(string name) => map.TryStop(name, out Vector2 _) || spawns.Any(s => s.Name == name);
                if (!spawns.Any(s => s.Name == drive.From))
                {
                    Debug.LogError($"[Horizon] The drive '{drive.Name}' starts at '{drive.From}', which is no start place.");
                }

                foreach (string stop in drive.Stops)
                {
                    if (!Known(stop))
                    {
                        Debug.LogError($"[Horizon] The drive '{drive.Name}' goes to '{stop}', and nothing is called that.");
                    }
                }
            }
        }

        /// <summary>
        /// The photo page's own effects. Everything in it is on: the build keeps only the shaders of effects it
        /// finds in a profile, and it looks at the profiles and not at what a component writes later.
        /// </summary>
        internal static VolumeProfile PhotoProfile()
        {
            VolumeProfile profile = HorizonAssetUtility.LoadOrCreate(
                "Assets/_Project/Settings/PostProfile_Photo.asset",
                () => ScriptableObject.CreateInstance<VolumeProfile>());
            if (profile.components.Count == 0)
            {
                ColorAdjustments grade = profile.Add<ColorAdjustments>(true);
                grade.postExposure.value = 0.5f;
                grade.contrast.value = 10f;
                grade.saturation.value = 8f;
                WhiteBalance white = profile.Add<WhiteBalance>(true);
                white.temperature.value = 10f;
                DepthOfField blur = profile.Add<DepthOfField>(true);
                blur.mode.value = DepthOfFieldMode.Gaussian;
                blur.highQualitySampling.value = false;
                AttachProfileComponents(profile);
            }

            return profile;
        }

        internal static Material GhostMaterial()
        {
            const string Path = "Assets/_Project/Art/Materials/M_Ghost.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(Path);
            if (material == null)
            {
                material = new Material(Shader.Find("Horizon/Ghost"));
                AssetDatabase.CreateAsset(material, Path);
            }

            return material;
        }
    }
}

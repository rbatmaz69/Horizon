using System.Collections.Generic;
using Horizon.Career;
using Horizon.Racing;
using Horizon.Vehicle;
using Horizon.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Horizon.EditorTools
{
    public static partial class PrototypeSetup
    {
        private const int RivalSlots = 5;

        /// <summary>
        /// The roads a course may use, by the names the list below calls them. A course over a road that is not
        /// there is left out and said so, which is how the list can be longer than the world for a while.
        /// </summary>
        private sealed class RaceRoads
        {
            public readonly Dictionary<string, (IRoadPath Path, float Half)> Roads =
                new Dictionary<string, (IRoadPath, float)>();

            public readonly Dictionary<string, TownBuild> Towns = new Dictionary<string, TownBuild>();
        }

        private sealed class CourseSketch
        {
            private readonly RaceRoads roads;
            private readonly RaceRouteBuilder builder = new RaceRouteBuilder();

            public string Missing { get; private set; }

            public CourseSketch(RaceRoads roads)
            {
                this.roads = roads;
            }

            /// <summary>A stretch of road. A negative end counts from the far one.</summary>
            public CourseSketch Road(string name, float from, float to, float narrower = 0f)
            {
                if (!roads.Roads.TryGetValue(name, out (IRoadPath Path, float Half) road))
                {
                    Missing = name;
                    return this;
                }

                float length = road.Path.Length;
                builder.Along(road.Path, from < 0f ? length + from : from, to <= 0f ? length + to : to,
                    road.Half - narrower);
                return this;
            }

            /// <summary>
            /// Through a town's streets, by way of the crossings nearest to the given places, each a pair of
            /// metres along and across the town.
            /// </summary>
            public CourseSketch Streets(string town, params float[] places) => StreetsFrom(town, 0f, places);

            /// <summary>
            /// The same where the course comes in from a road and goes out onto one: that much is left off the
            /// first and the last street for the corner.
            /// </summary>
            public CourseSketch StreetsFrom(string town, float corner, params float[] places)
            {
                if (!roads.Towns.TryGetValue(town, out TownBuild build))
                {
                    Missing = town;
                    return this;
                }

                StreetNetwork network = build.Network;
                var nodes = new List<int>();
                for (int i = 0; i + 1 < places.Length; i += 2)
                {
                    Vector3 at = TownShape.ToWorld(build.Trunk, build.Shape, places[i], places[i + 1]);
                    int node = Nearest(network, at);
                    if (nodes.Count == 0)
                    {
                        nodes.Add(node);
                    }
                    else if (nodes[nodes.Count - 1] != node)
                    {
                        Walk(network, nodes[nodes.Count - 1], node, nodes);
                    }
                }

                for (int i = 0; i + 1 < nodes.Count; i++)
                {
                    if (Between(network, nodes[i], nodes[i + 1]) == null)
                    {
                        Missing = $"a street from {network.Nodes[nodes[i]].Position} to {network.Nodes[nodes[i + 1]].Position}";
                        return this;
                    }
                }

                bool round = nodes.Count > 2 && nodes[0] == nodes[nodes.Count - 1];
                for (int i = 0; i + 1 < nodes.Count; i++)
                {
                    StreetEdge edge = Between(network, nodes[i], nodes[i + 1]);
                    int before = i > 0 ? nodes[i - 1] : round ? nodes[nodes.Count - 2] : -1;
                    int after = i + 2 < nodes.Count ? nodes[i + 2] : round ? nodes[1] : -1;
                    float cutIn = before < 0 ? corner : Cut(network, edge, nodes[i], before);
                    float cutOut = after < 0 ? corner : Cut(network, edge, nodes[i + 1], after);
                    bool ahead = edge.FromNode == nodes[i];
                    float length = edge.Length;
                    builder.Along(edge.Path, ahead ? cutIn : length - cutIn, ahead ? length - cutOut : cutOut,
                        edge.HalfWidth - 0.2f);
                }

                return this;
            }

            /// <summary>How much of a street the corner at its end takes away: more for a wide street and a sharp turn.</summary>
            private static float Cut(StreetNetwork network, StreetEdge edge, int node, int beyond)
            {
                if (beyond < 0)
                {
                    return 0f;
                }

                StreetEdge next = Between(network, node, beyond);
                Vector3 mine = Leaving(edge, node);
                Vector3 theirs = Leaving(next, node);
                float turn = 180f - Vector3.Angle(mine, theirs);
                if (turn < 12f)
                {
                    return Mathf.Min(2f, edge.Length * 0.2f);
                }

                float wide = Mathf.Max(edge.HalfWidth, next.HalfWidth);
                return Mathf.Min(edge.Length * 0.42f, wide * Mathf.Lerp(0.6f, 1.9f, turn / 90f) + 2f);
            }

            private static Vector3 Leaving(StreetEdge edge, int node)
            {
                bool start = edge.FromNode == node;
                Vector3 way = edge.Path.GetDirectionAtDistance(start ? 0f : edge.Length);
                return start ? way : -way;
            }

            private static StreetEdge Between(StreetNetwork network, int a, int b)
            {
                foreach (int index in network.Nodes[a].Edges)
                {
                    if (network.Edges[index].Other(a) == b)
                    {
                        return network.Edges[index];
                    }
                }

                return null;
            }

            private static int Nearest(StreetNetwork network, Vector3 at)
            {
                int best = 0;
                float least = float.MaxValue;
                for (int i = 0; i < network.Nodes.Count; i++)
                {
                    Vector3 d = network.Nodes[i].Position - at;
                    d.y = 0f;
                    if (network.Nodes[i].Degree > 0 && d.sqrMagnitude < least)
                    {
                        least = d.sqrMagnitude;
                        best = i;
                    }
                }

                return best;
            }

            /// <summary>The shortest way over the streets. A dozen crossings, so nothing clever.</summary>
            private static void Walk(StreetNetwork network, int from, int to, List<int> into)
            {
                int n = network.Nodes.Count;
                var cost = new float[n];
                var via = new int[n];
                var done = new bool[n];
                for (int i = 0; i < n; i++)
                {
                    cost[i] = float.MaxValue;
                    via[i] = -1;
                }

                cost[from] = 0f;
                for (int round = 0; round < n; round++)
                {
                    int at = -1;
                    for (int i = 0; i < n; i++)
                    {
                        if (!done[i] && cost[i] < float.MaxValue && (at < 0 || cost[i] < cost[at]))
                        {
                            at = i;
                        }
                    }

                    if (at < 0 || at == to)
                    {
                        break;
                    }

                    done[at] = true;
                    foreach (int index in network.Nodes[at].Edges)
                    {
                        StreetEdge edge = network.Edges[index];
                        int other = edge.Other(at);
                        if (cost[at] + edge.Length < cost[other])
                        {
                            cost[other] = cost[at] + edge.Length;
                            via[other] = at;
                        }
                    }
                }

                var way = new List<int>();
                for (int at = to; at >= 0 && at != from; at = via[at])
                {
                    way.Add(at);
                }

                way.Reverse();
                into.AddRange(way);
            }

            public RaceRoute Build(string id, bool loop, float start, float end) =>
                builder.Build(id, loop, start, end);
        }

        /// <summary>Every course the career races on, over the roads as they lie.</summary>
        private static RaceRouteSet BuildRaceRoutes(RaceRoads roads)
        {
            var built = new List<RaceRoute>();
            var absent = new List<string>();

            void Open(string id, CourseSketch sketch, float start = 45f, float end = 70f)
            {
                Finish(id, sketch, false, start, end);
            }

            void Round(string id, CourseSketch sketch, float start)
            {
                Finish(id, sketch, true, start, 0f);
            }

            void Finish(string id, CourseSketch sketch, bool loop, float start, float end)
            {
                if (sketch.Missing != null)
                {
                    absent.Add($"{id} ({sketch.Missing})");
                    return;
                }

                built.Add(sketch.Build(id, loop, start, end));
            }

            CourseSketch New() => new CourseSketch(roads);

            // Talheim and the pass.
            Open("talheim_climb", New().Road("pass", 1000f, 3560f));
            Round("talheim_loop", New().Road("pass", 536f, 864f).StreetsFrom("Talheim", 17f,
                880f, 0f, 880f, 50f, 880f, 128f, 790f, 138f, 700f, 188f, 605f, 140f, 605f, 60f, 520f, 54f, 520f, 0f), 120f);
            Open("pass_down", New().Road("pass", 3560f, -20f));
            Open("pass_hairpins", New().Road("pass", 4060f, 5720f));
            Open("pass_full", New().Road("pass", 1000f, -20f));
            Open("motorway_strip", New().Road("eastbound", 950f, 2350f), 45f, 420f);
            Open("ebental_out", New().Road("ebental", 60f, 4700f));

            // The coast and the motorway.
            Open("motorway_west", New().Road("westbound", 7900f, 1300f));
            Open("motorway_east", New().Road("eastbound", 620f, 7900f));
            Round("seeburg_loop", New().Streets("Seeburg",
                40f, 0f, 120f, 0f, 200f, 0f, 290f, 0f, 380f, 0f, 470f, 0f, 560f, 0f, 650f, 0f, 650f, 88f, 560f, 92f,
                470f, 96f, 378f, 102f, 312f, 106f, 255f, 104f, 200f, 102f, 120f, 98f, 45f, 95f, 40f, 0f), 300f);
            Open("seeburg_quay", New().Streets("Seeburg",
                650f, 88f, 650f, 0f, 560f, 0f, 470f, 0f, 380f, 0f, 290f, 0f, 200f, 0f, 200f, 56f, 200f, 102f, 255f, 104f,
                312f, 106f, 378f, 102f, 470f, 96f, 560f, 92f), 45f, 40f);
            Open("coast_to_pass", New().Road("coast", 1200f, 60f).Road("eastbound", 230f, 4060f)
                .Road("link", 30f, -20f).Road("pass", 20f, 3560f));

            // Hochstadt.
            Round("city_core", New().Streets("Hochstadt",
                400f, -120f, 600f, -120f, 800f, -120f, 800f, 0f, 800f, 120f, 600f, 120f, 600f, 280f, 400f, 280f,
                400f, 120f, 400f, 0f, 400f, -120f), 130f);
            Open("city_strip", New().Streets("Hochstadt",
                120f, 0f, 200f, 0f, 400f, 0f, 600f, 0f, 800f, 0f, 1000f, 0f, 1180f, 0f), 40f, 250f);
            Round("city_west", New().Streets("Hochstadt",
                200f, 0f, 200f, -120f, 200f, -280f, 400f, -440f, 600f, -440f, 800f, -440f, 1000f, -280f, 1000f, -120f,
                1000f, 0f, 800f, 0f, 600f, 0f, 400f, 0f, 200f, 0f), 60f);
            Round("city_ring", CityRing(New()), 150f);
            Round("freight_loop", New().Streets("Hochstadt",
                600f, 440f, 800f, 440f, 1000f, 440f, 1000f, 600f, 1000f, 780f, 600f, 780f, 400f, 780f, 400f, 600f,
                400f, 440f, 600f, 440f), 60f);
            Open("freight_yard", New().Road("freightyard", 0f, 0f), 30f, 30f);

            // The high country.
            Open("stadtfeld_out", New().Road("stadtfeld", 60f, -120f));
            Open("stadtfeld_in", New().Road("stadtfeld", -120f, 60f));
            Open("weissjoch_low", New().Road("weissjoch", 420f, 6600f));
            Open("weissjoch_high", New().Road("weissjoch", 6800f, 13300f));
            Open("weissjoch_drift", New().Road("weissjoch", 7600f, 9700f));
            Open("weissjoch_down", New().Road("weissjoch", 13300f, 6900f));
            Open("weissjoch_full", New().Road("weissjoch", 420f, 13300f));
            Open("nordabfahrt_down", New().Road("nordabfahrt", 80f, -120f));
            Open("nordabfahrt_up", New().Road("nordabfahrt", -120f, 80f));
            Open("kalkgrat_out", New().Road("kalkgrat", 60f, -40f));
            Open("talheim_to_city", New().Road("pass", 3560f, -20f).Road("ebental", 20f, 4820f)
                .Road("stadtfeld", -70f, 60f));
            Round("weissjochring", New().Road("weissjochring", 0.01f, -5f), WeissjochringCourse.LineDistance);

            // Two shores.
            Open("meerenge_out", New().Road("meerenge", 60f, -40f));
            Open("meerenge_back", New().Road("meerenge", -40f, 60f));
            Open("yalikoy_out", New().Road("yalikoy", 60f, -60f));
            Open("yalikoy_back", New().Road("yalikoy", -60f, 60f));
            Open("kalkgrat_to_yalikoy", New().Road("kalkgrat", 60f, -20f).Road("meerenge", 20f, -20f)
                .Road("yalikoy", 20f, 2700f));
            Open("airfield_strip", New().Road("airfield", 40f, 1300f), 40f, 420f);
            Open("airfield_mile", New().Road("airfield", 20f, -10f), 40f, 340f);
            Open("airfield_drift", New().Road("apron", 0f, 0f), 30f, 30f);
            Open("express_east", New().Road("express", 80f, -80f));
            Open("express_west", New().Road("express", -80f, 80f));
            Round("bahce_ring", New().Road("bahcering", 0.01f, -5f), BahceRingCourse.LineDistance);
            Open("bahce_drift", New().Road("bahcering", 850f, 3650f));
            Open("west_ring", New().Road("pass", 1000f, -20f).Road("ebental", 20f, 1880f).Road("nordabfahrt", -70f, 70f)
                .Road("ringaccess", 910f, 20f).Road("weissjoch", -20f, 420f));
            Open("east_ring", New().Road("bahceaccess", 60f, 700f).Road("express", -80f, 30f)
                .Streets("Hochstadt", 1180f, 440f, 1000f, 440f, 1000f, 280f, 1000f, 120f, 1000f, 0f, 1180f, 0f)
                .Road("stadtfeld", 30f, -90f).Road("kalkgrat", 60f, -20f).Road("meerenge", 20f, -20f)
                .Road("yalikoy", 20f, -20f));

            // The whole ring, starting on its southern straight and going round with the sun.
            static CourseSketch CityRing(CourseSketch sketch) => sketch.Streets("Hochstadt",
                1000f, 440f, 800f, 440f, 600f, 440f, 400f, 440f, 200f, 280f, 200f, 120f, 200f, 0f, 200f, -120f,
                200f, -280f, 400f, -440f, 600f, -440f, 800f, -440f, 1000f, -280f, 1000f, -120f, 1000f, 0f,
                1000f, 120f, 1000f, 280f, 1000f, 440f);

            var set = ScriptableObject.CreateInstance<RaceRouteSet>();
            set.SetRoutes(built.ToArray());
            set = HorizonAssetUtility.ReplaceAsset(set, GeneratedFolder + "/RaceRoutes.asset");
            ReportRaceRoutes(built, absent);
            return set;
        }

        /// <summary>
        /// Asks of every course what a picture of it would: does it hold together, does it fold back on itself at
        /// a join, and is every bend one a car gets round.
        /// </summary>
        private static void ReportRaceRoutes(List<RaceRoute> routes, List<string> absent)
        {
            var text = new System.Text.StringBuilder();
            float total = 0f;
            var faults = new List<string>();
            foreach (RaceRoute route in routes)
            {
                float tightest = float.MaxValue;
                float tightAt = 0f;
                float kink = 0f;
                float kinkAt = 0f;
                for (int i = 0; i < route.Count; i++)
                {
                    float bend = Mathf.Abs(route.Bend[i]);
                    if (bend > 1e-5f && 1f / bend < tightest)
                    {
                        tightest = 1f / bend;
                        tightAt = i * route.Step;
                    }

                    if (i > 1 && i < route.Count - 1)
                    {
                        Vector3 a = route.Centre[i] - route.Centre[i - 1];
                        Vector3 b = route.Centre[i + 1] - route.Centre[i];
                        float turn = Vector3.Angle(a, b);
                        if (turn > kink)
                        {
                            kink = turn;
                            kinkAt = i * route.Step;
                        }
                    }
                }

                total += route.LapLength;
                text.Append($"\n  {route.Id,-20} {(route.Loop ? "lap" : "run"),-4}{route.LapLength,7:0} m, tightest line "
                            + $"{tightest,4:0} m at {tightAt:0}, sharpest step {kink:0} deg");
                if (kink > 38f)
                {
                    faults.Add($"{route.Id} turns {kink:0} degrees in one step, {kinkAt:0} m along at "
                               + $"{route.CentreAt(kinkAt)}");
                }

                if (tightest < 7f)
                {
                    faults.Add($"{route.Id} asks for a line of {tightest:0.0} m at {tightAt:0} m, {route.CentreAt(tightAt)}");
                }

                if (route.StartAt < 40f && !route.Loop && route.StartAt < 25f)
                {
                    faults.Add($"{route.Id} has no room for a grid");
                }
            }

            Debug.Log($"[Horizon] Race courses: {routes.Count}, {total / 1000f:0.0} km.{text}");
            foreach (string fault in faults)
            {
                Debug.LogError("[Horizon] Race course " + fault);
            }

            var wanted = new HashSet<string>();
            foreach (EventSpec spec in EventCatalog.All)
            {
                wanted.Add(spec.Route);
                if (!string.IsNullOrEmpty(spec.SecondRoute))
                {
                    wanted.Add(spec.SecondRoute);
                }
            }

            foreach (RaceRoute route in routes)
            {
                wanted.Remove(route.Id);
            }

            if (wanted.Count > 0)
            {
                Debug.LogWarning($"[Horizon] {wanted.Count} courses the career asks for are not there: "
                                 + string.Join(", ", wanted) + ". Left out: " + string.Join(", ", absent));
            }
        }

        /// <summary>
        /// The rivals' cars. Each is a car with everything that drives and nothing that only the player sees or
        /// hears: the lighter bodies the other players' cars wear, no lamps thrown on the road, no cabin.
        /// </summary>
        private static RivalCar[] BuildRivalCars(Transform parent, PrototypeMaterials materials)
        {
            CarMeshBuilder.CarProfile[] profiles = CarMeshBuilder.PlayerProfiles;
            var configs = new VehicleConfig[profiles.Length];
            var bodies = new Mesh[profiles.Length];
            var wheels = new Mesh[profiles.Length];
            var hulls = new Bounds[profiles.Length];
            for (int i = 0; i < profiles.Length; i++)
            {
                configs[i] = LoadVehicleConfig(profiles[i].Name);
                bodies[i] = AssetDatabase.LoadAssetAtPath<Mesh>($"{GeneratedFolder}/RemoteBodyMesh_{profiles[i].Name}.asset");
                wheels[i] = AssetDatabase.LoadAssetAtPath<Mesh>($"{GeneratedFolder}/RemoteWheelMesh_{profiles[i].Name}.asset");
                hulls[i] = CarMeshBuilder.HullBounds(profiles[i]);
            }

            Material fittings = CarModels.RemoteFittings();
            var slots = new[] { materials.CarBody, fittings, materials.LightFront, materials.LightRear };
            var wheelNames = new[] { "Wheel_FL", "Wheel_FR", "Wheel_RL", "Wheel_RR" };
            var pool = new GameObject("Rivals");
            pool.transform.SetParent(parent, false);
            var cars = new RivalCar[RivalSlots];

            for (int slot = 0; slot < RivalSlots; slot++)
            {
                var root = new GameObject($"Rival_{slot}");
                root.transform.SetParent(pool.transform, false);
                root.transform.position = new Vector3(slot * 12f, -9000f, 0f);
                Rigidbody body = root.AddComponent<Rigidbody>();
                BoxCollider hull = root.AddComponent<BoxCollider>();
                hull.center = hulls[0].center;
                hull.size = hulls[0].size;

                var shells = new GameObject("Bodies");
                shells.transform.SetParent(root.transform, false);
                var shellObjects = new GameObject[profiles.Length];
                for (int i = 0; i < profiles.Length; i++)
                {
                    shellObjects[i] = CreateMeshObject(shells.transform, $"Body_{profiles[i].Name}", bodies[i], slots,
                        addCollider: false, markStatic: false);
                    shellObjects[i].SetActive(i == 0);
                }

                var anchors = new Transform[4];
                var visuals = new Transform[4];
                var filters = new MeshFilter[4];
                for (int i = 0; i < 4; i++)
                {
                    var anchor = new GameObject(wheelNames[i] + "_Anchor");
                    anchor.transform.SetParent(root.transform, false);
                    anchor.transform.localPosition = configs[0].WheelAnchorLocal(i);
                    anchors[i] = anchor.transform;

                    var pivot = new GameObject(wheelNames[i]);
                    pivot.transform.SetParent(root.transform, false);
                    pivot.transform.localPosition =
                        configs[0].WheelAnchorLocal(i) - new Vector3(0f, configs[0].SuspensionRestLength, 0f);
                    pivot.transform.localScale = new Vector3(pivot.transform.localPosition.x < 0f ? -1f : 1f, 1f, 1f);
                    visuals[i] = pivot.transform;
                    filters[i] = pivot.AddComponent<MeshFilter>();
                    filters[i].sharedMesh = wheels[0];
                    pivot.AddComponent<MeshRenderer>().sharedMaterial = fittings;
                }

                VehicleController controller = root.AddComponent<VehicleController>();
                HorizonAssetUtility.Configure(controller, serialized =>
                {
                    serialized.FindProperty("config").objectReferenceValue = configs[0];
                    HorizonAssetUtility.SetObjectArray(serialized, "wheelAnchors", anchors);
                    HorizonAssetUtility.SetObjectArray(serialized, "wheelVisuals", visuals);
                });

                NitroSystem nitro = root.AddComponent<NitroSystem>();
                VehicleBodySet set = root.AddComponent<VehicleBodySet>();
                ContactShade shade = CreateContactShade(root, set, controller, filters, materials);
                CarDresser dresser = CreateDresser(root, null, remote: true);
                HorizonAssetUtility.Configure(set, serialized =>
                {
                    SerializedProperty array = serialized.FindProperty("bodies");
                    array.arraySize = profiles.Length;
                    for (int i = 0; i < profiles.Length; i++)
                    {
                        SerializedProperty element = array.GetArrayElementAtIndex(i);
                        element.FindPropertyRelative("Name").stringValue = profiles[i].Name;
                        element.FindPropertyRelative("Root").objectReferenceValue = shellObjects[i];
                        element.FindPropertyRelative("Renderer").objectReferenceValue =
                            shellObjects[i].GetComponent<MeshRenderer>();
                        element.FindPropertyRelative("Config").objectReferenceValue = configs[i];
                        element.FindPropertyRelative("ColliderCenter").vector3Value = hulls[i].center;
                        element.FindPropertyRelative("ColliderSize").vector3Value = hulls[i].size;
                        element.FindPropertyRelative("WheelMesh").objectReferenceValue = wheels[i];
                        element.FindPropertyRelative("Headlights").arraySize = 0;
                    }

                    HorizonAssetUtility.SetObjectArray(serialized, "paints", materials.CarPaints);
                    HorizonAssetUtility.SetObjectArray(serialized, "wheelFilters", filters);
                    serialized.FindProperty("controller").objectReferenceValue = controller;
                    serialized.FindProperty("hull").objectReferenceValue = hull;
                    serialized.FindProperty("shade").objectReferenceValue = shade;
                    serialized.FindProperty("dresser").objectReferenceValue = dresser;
                });

                RivalCar rival = root.AddComponent<RivalCar>();
                rival.SetParts(controller, set, nitro, body, hull);
                controller.IsRival = true;
                EditorUtility.SetDirty(rival);
                root.SetActive(false);
                cars[slot] = rival;
            }

            Debug.Log($"[Horizon] Rivals: {RivalSlots} cars, each able to wear {profiles.Length} bodies in "
                      + $"{materials.CarPaints.Length} paints.");
            return cars;
        }

        /// <summary>What puts parts, vinyls and neon on a car. See <see cref="CarLooks"/>.</summary>
        private static CarDresser CreateDresser(GameObject root, VehicleLights lights, bool remote)
        {
            LookParts parts = CarLooks.LoadOrBuild();
            CarDresser dresser = root.AddComponent<CarDresser>();
            HorizonAssetUtility.Configure(dresser, serialized =>
            {
                serialized.FindProperty("parts").objectReferenceValue = parts;
                serialized.FindProperty("lights").objectReferenceValue = lights;
                serialized.FindProperty("remote").boolValue = remote;
            });
            HorizonAssetUtility.AssertReferenceAssigned(dresser, "parts");
            return dresser;
        }

        /// <summary>The courses and rivals alone, into the world as it was last built. Seconds, not minutes.</summary>
        [MenuItem("Tools/Horizon/Rebuild Race Courses Only", priority = 2)]
        public static void RebuildRaceWorld()
        {
            EditorSceneManager.OpenScene(WorldScenePath, OpenSceneMode.Single);
            RaceWorld old = UnityEngine.Object.FindFirstObjectByType<RaceWorld>(FindObjectsInactive.Include);
            if (old != null)
            {
                UnityEngine.Object.DestroyImmediate(old.gameObject);
            }

            var paths = new Dictionary<string, RoadPath>();
            foreach (RoadPath path in UnityEngine.Object.FindObjectsByType<RoadPath>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                paths[path.name] = path;
            }

            var scratch = new GameObject("RaceScratch");
            RoadShape road = RoadShape.Default;
            RoadShape motorway = RoadShape.Autobahn;
            TerrainShape terrain = TerrainShape.Default;
            var level = new List<Vector3>();
            var roads = new RaceRoads();
            foreach ((string name, string path, float half) in RacedPaths)
            {
                if (paths.TryGetValue(path, out RoadPath found))
                {
                    roads.Roads[name] = (found, half);
                }
            }

            RoadPath median = paths["MotorwayPath"];
            roads.Roads["westbound"] = (new OffsetRoadPath(median, -AutobahnCourse.CarriagewayOffset), motorway.HalfWidth);
            roads.Roads["eastbound"] = (new OffsetRoadPath(median, AutobahnCourse.CarriagewayOffset), motorway.HalfWidth);
            roads.Towns["Talheim"] = PrepareTown("Talheim", TalheimLayout.Build(), paths["RoadPath"], TownShape.Default,
                scratch.transform, road, terrain, level);
            roads.Towns["Hochstadt"] = PrepareTown("Hochstadt", HochstadtLayout.Build(), paths["ArterialPath"],
                TownShape.Hochstadt, scratch.transform, motorway, terrain, level);
            roads.Towns["Seeburg"] = PrepareTown("Seeburg", SeeburgLayout.Build(), paths["SeeburgAxis"], TownShape.Seeburg,
                scratch.transform, road, terrain, level);

            GameObject world = null;
            foreach (GameObject root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            {
                world = root.GetComponentInChildren<RoadPath>(true) != null && root != scratch ? root : world;
            }

            var materials = new PrototypeMaterials();
            UnityEngine.Object.DestroyImmediate(GameObject.Find("Jump6"));
            UnityEngine.Object.DestroyImmediate(GameObject.Find("Jump7"));
            BuildPaddockJumps(world.transform, materials);

            BuildRaceWorld(world.transform, roads, materials);
            UnityEngine.Object.DestroyImmediate(scratch);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();
        }

        /// <summary>What a course calls a road, the object that is it, and half its tarmac.</summary>
        private static readonly (string Name, string Path, float Half)[] RacedPaths =
        {
            ("pass", "RoadPath", RoadShape.Default.HalfWidth),
            ("ebental", "EbentalRoadPath", RoadShape.Default.HalfWidth),
            ("stadtfeld", "StadtfeldRoadPath", RoadShape.Default.HalfWidth),
            ("kalkgrat", "KalkgratRoadPath", RoadShape.Default.HalfWidth),
            ("meerenge", "MeerengeRoadPath", RoadShape.Default.HalfWidth),
            ("yalikoy", "YalikoyRoadPath", RoadShape.Default.HalfWidth),
            ("coast", "CoastRoadPath", RoadShape.Default.HalfWidth),
            ("weissjoch", "WeissjochRoadPath", RoadShape.Default.HalfWidth),
            ("link", "MotorwayLinkPath", RoadShape.Default.HalfWidth),
            ("weissjochring", "WeissjochringPath", RoadShape.Circuit.HalfWidth),
            ("bahcering", "BahceRingPath", RoadShape.Circuit.HalfWidth),
            ("ringaccess", "WeissjochringAccessPath", RoadShape.Default.HalfWidth),
            ("bahceaccess", "BahceRingAccessPath", RoadShape.Default.HalfWidth),
            ("nordabfahrt", "NordabfahrtRoadPath", RoadShape.Default.HalfWidth),
            ("express", "ExpressRoadPath", RoadShape.Express.HalfWidth),
            ("airfield", "RunwayRoadPath", RoadShape.Runway.HalfWidth),
            ("freightyard", DriftCourse.YardPath, DriftCourse.HalfWidth),
            ("apron", DriftCourse.ApronPath, DriftCourse.HalfWidth * 1.2f),
        };

        private static void BuildRaceWorld(Transform parent, RaceRoads roads, PrototypeMaterials materials)
        {
            var holder = new GameObject("RaceWorld");
            holder.transform.SetParent(parent, false);
            RaceWorld world = holder.AddComponent<RaceWorld>();
            world.SetParts(BuildRaceRoutes(roads), BuildRivalCars(holder.transform, materials),
                BuildDressing(holder.transform, materials));
            BuildSlipRoads(holder.transform, world.Routes, materials);
            BuildOpenWorld(holder.transform, roads, materials);
            BuildWetSurfaces(parent, materials, parent.GetComponentInChildren<Horizon.Game.WetSurfaces>(true));
            EditorUtility.SetDirty(world);
            ValidateCoursesClear(world.Routes);
        }

        /// <summary>
        /// Runs a box as big as a car along the line of every course. Everything that is built after a course has
        /// to keep off it, and the courses over open yards look like empty ground to whatever is looking for some.
        /// </summary>
        private static void ValidateCoursesClear(RaceRouteSet routes)
        {
            Physics.SyncTransforms();
            var hits = new Collider[24];
            var found = new SortedDictionary<string, string>();
            for (int r = 0; r < routes.Count; r++)
            {
                RaceRoute route = routes[r];
                // A drift uses all of the yard it is given and not only its line.
                bool yard = route.Id == "airfield_drift" || route.Id == "freight_yard";
                for (int side = yard ? -1 : 0; side <= (yard ? 1 : 0); side++)
                for (float d = 0f; d < route.Length; d += 2.5f)
                {
                    float across = side == 0 ? route.LineAt(d) : side * (route.HalfAt(d) - 1.5f);
                    Vector3 at = route.PointAt(d, across) + Vector3.up * 1.35f;
                    int count = Physics.OverlapBoxNonAlloc(at, new Vector3(1.4f, 0.55f, 1.3f), hits,
                        Quaternion.LookRotation(route.ForwardAt(d), Vector3.up), ~0, QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < count; i++)
                    {
                        if (hits[i].attachedRigidbody != null)
                        {
                            continue;
                        }

                        Transform thing = hits[i].transform;
                        string key = $"{route.Id}: {thing.name} of {(thing.parent != null ? thing.parent.name : "nothing")}";
                        if (!found.ContainsKey(key))
                        {
                            Vector3 off = at - AirfieldCourse.RunwayStart;
                            string field = route.Id == "airfield_drift"
                                ? $", {Vector3.Dot(off, AirfieldCourse.Forward):0} along and {Vector3.Dot(off, AirfieldCourse.Right):0} across the runway" : "";
                            found.Add(key, $"{d:0} m along at {at:0}{field}, {hits[i].bounds.center:0} {hits[i].bounds.size:0}");
                        }
                    }
                }
            }

            foreach (KeyValuePair<string, string> thing in found)
            {
                Debug.LogError($"[Horizon] In the way of {thing.Key}, {thing.Value}.");
            }

            Debug.Log($"[Horizon] Courses clear: {routes.Count} looked along, {found.Count} things in the way.");
        }
    }
}

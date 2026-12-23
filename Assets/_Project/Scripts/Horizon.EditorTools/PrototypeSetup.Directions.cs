using System;
using System.Collections.Generic;
using Horizon.World;
using UnityEditor;
using UnityEngine;

namespace Horizon.EditorTools
{
    public static partial class PrototypeSetup
    {
        /// <summary>One way on out of a fork, and what lies along it.</summary>
        private readonly struct Way
        {
            public readonly IRoadPath Path;
            public readonly RoadShape Shape;
            public readonly float At;
            public readonly float Sign;
            public readonly string[] Names;

            public Way(IRoadPath path, in RoadShape shape, float at, float sign, params string[] names)
            {
                Path = path;
                Shape = shape;
                At = at;
                Sign = sign;
                Names = names;
            }
        }

        /// <summary>A board, found before the wood is planted and built after it.</summary>
        private sealed class DirectionBoard
        {
            public string Name;
            public Vector3 Foot;
            public Vector3 Eye;
            public Vector3 Travel;
            public float HalfWide;
            public readonly List<(string Text, float Turn)> Lines = new List<(string, float)>();
        }

        /// <summary>How far before a fork its board stands, metres. Four seconds at a hundred.</summary>
        private const float BoardBefore = 115f;

        private const float LetterHeight = 0.52f;
        private const float LineHeight = 0.86f;

        /// <summary>
        /// A board on every way into every fork. Which way an arrow points is measured, from where the car is
        /// going to where the other road is sixty metres on, so nobody has to say which side a branch leaves on.
        /// </summary>
        private static List<DirectionBoard> PlanDirections(PropPlan props, params (string Name, Way[] Ways)[] forks)
        {
            var boards = new List<DirectionBoard>();
            foreach ((string name, Way[] ways) in forks)
            {
                for (int i = 0; i < ways.Length; i++)
                {
                    Way from = ways[i];
                    float at = from.At + from.Sign * BoardBefore;
                    // Nobody drives against the traffic on a motorway, so there is no board for it.
                    bool against = from.Shape.HalfWidth == RoadShape.Autobahn.HalfWidth && from.Sign < 0f;
                    if (against || at < 0f || at > from.Path.Length)
                    {
                        continue;
                    }

                    var board = new DirectionBoard
                    {
                        Name = $"{name}{i}", Travel = -from.Sign * Level(from.Path.GetDirectionAtDistance(at)),
                    };
                    Vector3 mouth = -from.Sign * Level(from.Path.GetDirectionAtDistance(from.At + from.Sign * 25f));
                    Vector3 fork = from.Path.GetPositionAtDistance(from.At);
                    float widest = 0f;
                    for (int j = 0; j < ways.Length; j++)
                    {
                        if (j == i)
                        {
                            continue;
                        }

                        float on = Mathf.Clamp(ways[j].At + ways[j].Sign * 70f, 0f, ways[j].Path.Length);
                        float turn = Vector3.SignedAngle(mouth, Level(ways[j].Path.GetPositionAtDistance(on) - fork), Vector3.up);
                        turn = Mathf.Abs(turn) < 12f ? 0f : Mathf.Sign(turn) * Mathf.Clamp(Mathf.Abs(turn), 45f, 135f);
                        foreach (string text in ways[j].Names)
                        {
                            board.Lines.Add((text, turn));
                            widest = Mathf.Max(widest, RoadLettering.Width(text, LetterHeight));
                        }
                    }

                    if (board.Lines.Count == 0)
                    {
                        continue;
                    }

                    // Straight on at the top, as everywhere.
                    board.Lines.Sort((a, b) => Mathf.Abs(a.Turn).CompareTo(Mathf.Abs(b.Turn)));
                    board.HalfWide = (widest + 1.7f) * 0.5f;
                    Vector3 right = Vector3.Cross(Vector3.up, board.Travel);
                    Vector3 road = from.Path.GetPositionAtDistance(at);
                    board.Foot = road + right * (from.Shape.OuterHalfWidth + 1.3f + board.HalfWide);

                    // Beside this road can be on the one it has just met. Further back they are apart.
                    for (int tries = 0; tries < 14 && Array.Exists(ways, w => w.Path != from.Path && Reaches(w, board)); tries++)
                    {
                        at += from.Sign * 15f;
                        if (at < 0f || at > from.Path.Length)
                        {
                            break;
                        }

                        board.Travel = -from.Sign * Level(from.Path.GetDirectionAtDistance(at));
                        right = Vector3.Cross(Vector3.up, board.Travel);
                        road = from.Path.GetPositionAtDistance(at);
                        board.Foot = road + right * (from.Shape.OuterHalfWidth + 1.3f + board.HalfWide);
                    }

                    board.Foot.y = road.y - from.Shape.ShoulderDrop;
                    board.Eye = from.Path.GetPositionAtDistance(Mathf.Clamp(at + from.Sign * 26f, 0f, from.Path.Length))
                                + right * 2.6f + Vector3.up * 1.5f;
                    boards.Add(board);
                    for (int back = 0; back < 4; back++)
                    {
                        Vector3 clear = board.Foot - board.Travel * (back * 14f);
                        props.Clearings.Add(new Vector3(clear.x, 8f, clear.z));
                    }
                }
            }

            return boards;

            static bool Reaches(in Way way, DirectionBoard board)
            {
                Vector3 on = way.Path.GetPositionAtDistance(NearestDistanceOn(way.Path, board.Foot));
                return on.FlatDistance(board.Foot) < way.Shape.OuterHalfWidth + board.HalfWide + 1f;
            }

            static Vector3 Level(Vector3 v) => new Vector3(v.x, 0f, v.z).normalized;
        }

        /// <summary>Every fork in the world outside its towns.</summary>
        private static List<DirectionBoard> PlanWorldDirections(PropPlan props, List<AddedRoad> added, IRoadPath ebental,
            IRoadPath ringAccess, IRoadPath bahceAccess, IRoadPath link, IRoadPath weissjoch, IRoadPath westbound,
            IRoadPath stadtfeld)
        {
            RoadShape country = RoadShape.Default;
            RoadShape wide = RoadShape.Express;
            RoadShape motorway = RoadShape.Autobahn;
            IRoadPath north = added.Find(r => r.Key == "Nordabfahrt").Path;
            IRoadPath express = added.Find(r => r.Key == "Express").Path;
            IRoadPath field = added.Find(r => r.Key == "AirfieldRoad").Path;
            float fork = NearestDistanceOn(ebental, EbentalCourse.ForkPoint);
            float bottom = NearestDistanceOn(ebental, EbentalCourse.NorthForkPoint);
            float top = NearestDistanceOn(ringAccess, WeissjochringCourse.NorthForkPoint);
            float end = NearestDistanceOn(bahceAccess, BahceRingCourse.ExpressForkPoint);
            float gate = NearestDistanceOn(express, ExpressCourse.AirfieldForkPoint);
            bool fromFork = field.GetPositionAtDistance(0f).FlatDistance(ExpressCourse.AirfieldForkPoint) < 50f;
            float linkMouth = NearestDistanceOn(westbound, link.GetPositionAtDistance(link.Length));
            float passMouth = NearestDistanceOn(westbound, weissjoch.GetPositionAtDistance(0f));

            return PlanDirections(props,
                ("Stadtfeld", new[]
                {
                    new Way(ebental, country, fork, -1f, "TALHEIM", "WEISSJOCHRING"),
                    new Way(ebental, country, fork, 1f, "MEERENGE", "YALIKÖY"),
                    new Way(stadtfeld, country, 0f, 1f, "HOCHSTADT"),
                }),
                ("NorthBottom", new[]
                {
                    new Way(ebental, country, bottom, -1f, "TALHEIM"),
                    new Way(ebental, country, bottom, 1f, "HOCHSTADT", "MEERENGE"),
                    new Way(north, country, north.Length, -1f, "WEISSJOCHRING"),
                }),
                ("NorthTop", new[]
                {
                    new Way(ringAccess, country, top, -1f, "WEISSJOCH", "AUTOBAHN"),
                    new Way(ringAccess, country, top, 1f, "WEISSJOCHRING"),
                    new Way(north, country, 0f, 1f, "EBENTAL", "TALHEIM"),
                }),
                ("Bahce", new[]
                {
                    new Way(bahceAccess, country, end, -1f, "YALIKÖY", "MEERENGE"),
                    new Way(bahceAccess, country, end, 1f, "BAHÇE RING"),
                    new Way(express, wide, express.Length, -1f, "HOCHSTADT", "FLUGFELD"),
                }),
                ("Airfield", new[]
                {
                    new Way(express, wide, gate, -1f, "HOCHSTADT"),
                    new Way(express, wide, gate, 1f, "BAHÇE RING", "YALIKÖY"),
                    new Way(field, country, fromFork ? 0f : field.Length, fromFork ? 1f : -1f, "FLUGFELD"),
                }),
                ("Link", new[]
                {
                    new Way(westbound, motorway, linkMouth, -1f, "SEEBURG", "WEISSJOCH"),
                    new Way(westbound, motorway, linkMouth, 1f),
                    new Way(link, country, link.Length, -1f, "TALHEIM"),
                }),
                ("Weissjoch", new[]
                {
                    new Way(westbound, motorway, passMouth, -1f, "SEEBURG"),
                    new Way(westbound, motorway, passMouth, 1f),
                    new Way(weissjoch, country, 0f, 1f, "WEISSJOCH", "WEISSJOCHRING"),
                }));
        }

        private static float FlatDistance(this Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        private static void BuildDirections(Transform parent, List<DirectionBoard> boards, PrototypeMaterials materials,
            List<(Vector3 At, string Road)> registry)
        {
            int triangles = 0;
            foreach (DirectionBoard board in boards)
            {
                var buffer = new VegetationMeshBuffer(RoadSignMeshes.SubmeshCount);
                Vector3 forward = board.Travel;
                Vector3 right = Vector3.Cross(Vector3.up, forward);
                float tall = board.Lines.Count * LineHeight + 0.35f;
                const float foot = 2.1f;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 post = board.Foot + right * (side * board.HalfWide * 0.62f);
                    buffer.AddBox(RoadSignMeshes.PostSubmesh, post - Vector3.up * 0.8f, forward, right, 0.1f, 0.1f, foot + tall + 0.6f);
                    registry.Add((board.Foot + right * (side * board.HalfWide), "the fork " + board.Name));
                }

                // Grey behind and bright in front: nobody reads the back of one.
                Vector3 low = board.Foot + Vector3.up * foot - forward * 0.16f;
                buffer.AddBox(RoadSignMeshes.PostSubmesh, low, forward, right, 0.05f, board.HalfWide, tall);
                Vector3 face = low - forward * 0.06f;
                Plate(face, RoadSignMeshes.SymbolSubmesh, 0.06f);
                face -= forward * 0.02f;
                Plate(face, RoadSignMeshes.FaceSubmesh, 0.12f);
                face -= forward * 0.02f;

                for (int i = 0; i < board.Lines.Count; i++)
                {
                    (string text, float turn) = board.Lines[i];
                    float up = tall - 0.18f - (i + 0.5f) * LineHeight;
                    RoadLettering.Add(buffer, RoadSignMeshes.SymbolSubmesh, text,
                        face + right * (1.25f - board.HalfWide) + Vector3.up * (up - LetterHeight * 0.5f),
                        right, Vector3.up, -forward, LetterHeight);
                    Arrow(face + right * (0.66f - board.HalfWide) + Vector3.up * up, turn);
                }

                buffer.MergeTinted(RoadSignMeshes.Tints());
                var used = new List<int>();
                Mesh mesh = HorizonAssetUtility.ReplaceAsset(buffer.ToMesh("DirectionMesh", used),
                    $"{GeneratedFolder}/Direction{board.Name}Mesh.asset");
                triangles += (int)(mesh.GetIndexCount(0) + (mesh.subMeshCount > 1 ? mesh.GetIndexCount(1) : 0)) / 3;
                GameObject made = CreateMeshObject(parent, "Direction" + board.Name, mesh,
                    used.ConvertAll(s => s == RoadSignMeshes.FaceSubmesh ? materials.SignFace : materials.BuildingTint).ToArray(),
                    addCollider: false, markStatic: true);
                Stream(made);
                AddEye(made, board.Eye,
                    board.Foot + Vector3.up * 3f);

                void Plate(Vector3 at, int submesh, float margin)
                {
                    Vector3 x = right * (board.HalfWide - margin);
                    Vector3 y0 = Vector3.up * margin;
                    Vector3 y1 = Vector3.up * (tall - margin);
                    buffer.AddQuadFacing(submesh, at - x + y0, at + x + y0, at + x + y1, at - x + y1, -forward);
                }

                void Arrow(Vector3 at, float turn)
                {
                    Quaternion q = Quaternion.AngleAxis(-turn, -forward);
                    Vector3 ahead = q * Vector3.up;
                    if (Vector3.Dot(ahead, right) * turn < 0f)
                    {
                        ahead = Quaternion.AngleAxis(turn, -forward) * Vector3.up;
                    }

                    Vector3 across = Vector3.Cross(ahead, forward);
                    Vector3 tail = at - ahead * 0.34f;
                    buffer.AddQuadFacing(RoadSignMeshes.SymbolSubmesh, tail - across * 0.07f, tail + across * 0.07f,
                        at + across * 0.07f + ahead * 0.08f, at - across * 0.07f + ahead * 0.08f, -forward);
                    buffer.AddTriangleFacing(RoadSignMeshes.SymbolSubmesh, at + ahead * 0.38f, at + across * 0.24f + ahead * 0.02f,
                        at - across * 0.24f + ahead * 0.02f, -forward);
                }
            }

            Debug.Log($"[Horizon] Directions: {boards.Count} boards with place names, {triangles} triangles.");
        }

        /// <summary>
        /// Something to jump off, wherever the ground is level and wide: the airfield, the freight yard and both
        /// paddocks. None stands on a road or in a line a drift is judged along.
        /// </summary>
        private static void BuildJumps(Transform parent, TownBuild hochstadt, PrototypeMaterials materials)
        {
            TownSquare yard = null;
            foreach (TownSquare square in hochstadt.Network.Squares)
            {
                yard = square.Yard ? square : yard;
            }

            Vector3 Yard(float along, float across)
            {
                Vector3 at = TownShape.ToWorld(hochstadt.Trunk, hochstadt.Shape, along, across);
                at.y = yard.PavedHeightAt(at.x, at.z);
                return at;
            }

            Vector3 Field(float along, float across)
            {
                Vector3 at = AirfieldCourse.At(along, across);
                at.y = AirfieldCourse.RunwayStart.y + RoadShape.Runway.SurfaceLift;
                return at;
            }

            var found = new List<Vector3>();
            Quaternion field = Quaternion.LookRotation(AirfieldCourse.Forward);
            Quaternion town = Quaternion.Euler(0f, HochstadtCourse.EastGateHeading, 0f);
            float near = RoadShape.Runway.HalfWidth;
            float far = near + AirfieldCourse.ApronDepth;
            var places = new (Vector3 At, Quaternion Turn, float Long, float High)[]
            {
                (Field(AirfieldCourse.ApronFrom + 30f, near + 7f), field, 13f, 1.7f),
                (Field(AirfieldCourse.ApronTo - 30f, far - 52f), field * Quaternion.Euler(0f, 180f, 0f), 16f, 2.5f),
                (Field((AirfieldCourse.ApronFrom + AirfieldCourse.ApronTo) * 0.5f - 90f, far - 35f), field, 16f, 2.5f),
                (Field(AirfieldCourse.ApronTo - 12f, near + 30f), field, 11f, 1.3f),
                Free(town), Free(town * Quaternion.Euler(0f, 180f, 0f)),
            };

            // Between the boxes there is not much room: a run-up, the ramp and somewhere to come down.
            (Vector3, Quaternion, float, float) Free(Quaternion turn)
            {
                Physics.SyncTransforms();
                RoadPath line = null;
                foreach (RoadPath path in UnityEngine.Object.FindObjectsByType<RoadPath>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    line = path.name == DriftCourse.YardPath ? path : line;
                }

                for (int k = 0; k < 4; k++)
                {
                    Quaternion way = turn * Quaternion.Euler(0f, k * 45f, 0f);
                    for (float across = 610f; across < 772f; across += 4f)
                    {
                        for (float along = 590f; along < 1010f; along += 6f)
                        {
                            Vector3 at = Yard(along, across);
                            bool room = !found.Exists(f => f.FlatDistance(at) < 60f);
                            for (float d = -36f; d <= 56f && room && line != null; d += 7f)
                            {
                                Vector3 on = at + way * Vector3.forward * d;
                                room = line.GetPositionAtDistance(NearestDistanceOn(line, on)).FlatDistance(on)
                                       > DriftCourse.HalfWidth + (d > -1f && d < 16f ? 4.5f : 1f);
                            }

                            if (room && !Physics.CheckBox(at + way * new Vector3(0f, 3.4f, 10f), new Vector3(4.4f, 2.4f, 46f), way))
                            {
                                found.Add(at);
                                return (at, way, 13f, 1.7f);
                            }
                        }
                    }
                }

                Debug.LogWarning("[Horizon] No room for a ramp in the freight yard.");
                return (Yard(640f, 628f), turn, 13f, 1.7f);
            }

            for (int i = 0; i < places.Length; i++)
            {
                (Vector3 at, Quaternion turn, float length, float high) = places[i];
                Mesh mesh = HorizonAssetUtility.ReplaceAsset(YardMeshes.Ramp($"Jump{i}Mesh", 3.4f, length, high),
                    $"{GeneratedFolder}/Jump{i}Mesh.asset");
                GameObject made = CreateMeshObject(parent, "Jump" + i, mesh, new[] { materials.BuildingTint },
                    addCollider: true, markStatic: false);
                made.transform.SetPositionAndRotation(at, turn);
                made.isStatic = true;
                Stream(made);
                AddEye(made, at - turn * new Vector3(7f, -2.2f, 14f), at + turn * new Vector3(0f, 0.8f, length * 0.5f));
            }

            Debug.Log($"[Horizon] Jumps: {places.Length}.");
        }
    }
}

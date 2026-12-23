using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Horizon.EditorTools
{
    /// <summary>
    /// The one place that answers "what does this car look like": a model from
    /// <c>Art/Models/Vehicles</c> when there is one, <see cref="CarMeshBuilder"/>'s loft when there is not.
    ///
    /// <para>The models are written by <c>Tools/Blender/cars</c>, from dimensions
    /// <see cref="ExportDimensions"/> takes out of the same <see cref="CarMeshBuilder.CarProfile"/> the
    /// physics, the collider, the lamps and the exhaust already use. So the profile stays the only copy of
    /// where a wheel stands, and a model is a skin over it.</para>
    ///
    /// <para><b>The mesh is rebuilt here rather than used as imported.</b> Everything downstream indexes
    /// submeshes by constant — <c>VehicleBodySet</c> paints slot 0, <c>VehicleLights</c> drives 2, 3 and 5 —
    /// and an FBX hands its submeshes over in whatever order its faces first used them, silently dropping
    /// any that are empty. The material names carry the slot instead.</para>
    /// </summary>
    internal static class CarModels
    {
        internal const string ModelFolder = "Assets/_Project/Art/Models/Vehicles";
        private const string SpecFolder = "Tools/Blender/cars/specs";
        private const string MaterialsFolder = "Assets/_Project/Art/Materials";

        /// <summary>The cabin behind the glass. Only a model has one.</summary>
        internal const int InteriorSubmesh = CarMeshBuilder.BodySubmeshCount;

        /// <summary>Grilles, wells, rubber and shut lines.</summary>
        internal const int TrimSubmesh = InteriorSubmesh + 1;

        private const int ModelSubmeshCount = TrimSubmesh + 1;

        internal static bool HasModel(in CarMeshBuilder.CarProfile profile) => File.Exists(PathOf(profile));

        private static string PathOf(in CarMeshBuilder.CarProfile profile) => $"{ModelFolder}/{profile.Name}.fbx";

        internal static Mesh Body(in CarMeshBuilder.CarProfile profile, string meshName)
        {
            if (!HasModel(profile))
            {
                return CarMeshBuilder.BuildBody(profile, meshName);
            }

            Mesh mesh = Convert(PathOf(profile), "Body", meshName, ModelSubmeshCount);
            CheckFit(profile, mesh);
            MarkRoof(profile, mesh);
            return mesh;
        }

        private const float RoadsterShoulder = 0.10f;

        /// <summary>
        /// Says which vertices are roof, in the first texture coordinate, for a two-tone paint to read.
        ///
        /// <para>The roof is the one piece of sheet metal with windows cut into it: every script builds the
        /// greenhouse as a shell of its own and stands it on the body. So it is found by what it is joined
        /// to and never by a height, which a bonnet that rises above the window line would have failed.</para>
        /// </summary>
        private static void MarkRoof(in CarMeshBuilder.CarProfile profile, Mesh mesh)
        {
            Vector3[] vertices = mesh.vertices;
            var parent = new int[vertices.Length];
            var first = new Dictionary<Vector3Int, int>(vertices.Length);

            int Root(int i)
            {
                while (parent[i] != i)
                {
                    i = parent[i] = parent[parent[i]];
                }

                return i;
            }

            // Hard edges split a vertex, so pieces are joined by where their corners are, to a tenth of a millimetre.
            for (int i = 0; i < vertices.Length; i++)
            {
                parent[i] = i;
                Vector3Int at = Vector3Int.RoundToInt(vertices[i] * 10000f);
                if (first.TryGetValue(at, out int same))
                {
                    parent[i] = same;
                }
                else
                {
                    first[at] = i;
                }
            }

            int[] all = mesh.triangles;
            for (int i = 0; i < all.Length; i += 3)
            {
                parent[Root(all[i + 1])] = Root(all[i]);
                parent[Root(all[i + 2])] = Root(all[i]);
            }

            var glazed = new HashSet<int>();
            float glassEnd = float.MaxValue;
            foreach (int i in mesh.GetTriangles(CarMeshBuilder.GlassSubmesh))
            {
                glassEnd = Mathf.Min(glassEnd, vertices[i].z);
                glazed.Add(Root(i));
            }

            var roof = new Vector2[vertices.Length];
            float low = float.MaxValue, high = float.MinValue, area = 0f, whole = 0f;
            int[] paint = mesh.GetTriangles(CarMeshBuilder.BodySubmesh);

            // And what is built onto it: the post between two rear windows, the lip over a tailgate. Paint of
            // its own that stands wholly inside the shell's own box. A mirror and a boot wing do not.
            var pieces = new Dictionary<int, Bounds>();
            foreach (int i in paint)
            {
                int root = Root(i);
                Bounds box = pieces.TryGetValue(root, out Bounds so) ? so : new Bounds(vertices[i], Vector3.zero);
                box.Encapsulate(vertices[i]);
                pieces[root] = box;
            }

            var shells = new List<Bounds>();
            foreach (KeyValuePair<int, Bounds> piece in pieces)
            {
                if (glazed.Contains(piece.Key))
                {
                    shells.Add(piece.Value);
                }
            }

            foreach (KeyValuePair<int, Bounds> piece in pieces)
            {
                foreach (Bounds shell in shells)
                {
                    Vector3 from = shell.min + new Vector3(0f, 0.05f, -0.15f);
                    Vector3 to = shell.max + new Vector3(0f, 0.03f, 0.15f);
                    if (Vector3.Max(from, piece.Value.min) == piece.Value.min
                        && Vector3.Min(to, piece.Value.max) == piece.Value.max)
                    {
                        glazed.Add(piece.Key);
                    }
                }
            }

            // The camper's second roof stands on the first and has no window in it.
            float top = float.MinValue;
            shells.ForEach(shell => top = Mathf.Max(top, shell.max.y));
            if (profile.Name == "Camper")
            {
                foreach (KeyValuePair<int, Bounds> piece in pieces)
                {
                    if (piece.Value.min.y > top - 0.15f)
                    {
                        glazed.Add(piece.Key);
                    }
                }
            }

            for (int i = 0; i < paint.Length; i += 3)
            {
                float triangle = Vector3.Cross(vertices[paint[i + 1]] - vertices[paint[i]],
                    vertices[paint[i + 2]] - vertices[paint[i]]).magnitude * 0.5f;
                whole += triangle;

                // An open car has no roof. Its second colour is everything above a line along its shoulders.
                if (profile.Name == "Roadster")
                {
                    for (int k = 0; k < 3; k++)
                    {
                        float over = vertices[paint[i + k]].y - RoadsterShoulder;
                        roof[paint[i + k]] = new Vector2(0.5f + over, 0f);
                        high = Mathf.Max(high, vertices[paint[i + k]].y);
                        area += over > 0f ? triangle / 3f : 0f;
                    }

                    low = RoadsterShoulder;
                    continue;
                }

                if (!glazed.Contains(Root(paint[i])))
                {
                    continue;
                }

                for (int k = 0; k < 3; k++)
                {
                    // The Liftback's glass tail dies into its boot lid at so shallow an angle that where the
                    // two cross is a ragged line. Its roof stops square behind the glass instead: a distance,
                    // which the shader cuts at a half.
                    roof[paint[i + k]] = new Vector2(
                        profile.Name == "Liftback" ? 0.5f + vertices[paint[i + k]].z - (glassEnd - 0.035f) : 1f, 0f);
                    low = Mathf.Min(low, vertices[paint[i + k]].y);
                    high = Mathf.Max(high, vertices[paint[i + k]].y);
                }

                area += triangle;
            }

            mesh.uv = roof;

            // Too much is the whole car taken for a roof, none is a two-tone paint that is one tone.
            string line = $"[Horizon] {profile.Name}'s roof: {area:0.0} of {whole:0.0} m² of paint, from {low:0.00} to {high:0.00} m.";
            if (area > 0.1f * whole && area < 0.6f * whole && low > profile.Stations[0].SillY + 0.25f && high > mesh.bounds.max.y - 0.35f)
            {
                Debug.Log(line);
            }
            else
            {
                Debug.LogError(line + " That is not a roof, so its two-tone paints will look wrong.");
            }
        }

        /// <summary>
        /// Takes the steering wheel out of a body and says where it was, so that one that turns can stand there.
        ///
        /// <para>Every script models it as a plain ring in the trim slot, joined to nothing. It is found by
        /// that and by its shape: as wide as it is tall and a bit, and on the driver's side.</para>
        /// </summary>
        internal static bool TakeSteeringWheel(Mesh mesh, out Vector3 centre, out float radius)
        {
            centre = Vector3.zero;
            radius = 0f;
            if (mesh.subMeshCount <= TrimSubmesh)
            {
                return false;
            }

            Vector3[] vertices = mesh.vertices;
            int[] trim = mesh.GetTriangles(TrimSubmesh);
            var parent = new Dictionary<Vector3Int, Vector3Int>();

            Vector3Int At(int i) => Vector3Int.RoundToInt(vertices[i] * 10000f);

            Vector3Int Root(Vector3Int p)
            {
                if (!parent.TryGetValue(p, out Vector3Int up))
                {
                    parent[p] = p;
                    return p;
                }

                while (up != p)
                {
                    p = up;
                    up = parent[p];
                }

                return p;
            }

            for (int i = 0; i < trim.Length; i += 3)
            {
                parent[Root(At(trim[i + 1]))] = Root(At(trim[i]));
                parent[Root(At(trim[i + 2]))] = Root(At(trim[i]));
            }

            var pieces = new Dictionary<Vector3Int, Bounds>();
            foreach (int i in trim)
            {
                Vector3Int root = Root(At(i));
                Bounds box = pieces.TryGetValue(root, out Bounds so) ? so : new Bounds(vertices[i], Vector3.zero);
                box.Encapsulate(vertices[i]);
                pieces[root] = box;
            }

            Vector3Int found = default;
            foreach (KeyValuePair<Vector3Int, Bounds> piece in pieces)
            {
                Vector3 size = piece.Value.size;
                float wide = size.x / Mathf.Max(0.001f, size.y);
                bool ring = size.x > 0.3f && size.x < 0.7f && wide > 0.95f && wide < 1.4f
                            && size.z > size.y * 0.3f && size.z < size.y * 0.85f;

                if (ring && piece.Value.center.x < -0.25f && piece.Value.center.x > -0.75f)
                {
                    found = piece.Key;
                    centre = piece.Value.center;
                    radius = size.x * 0.5f;
                }
            }

            if (radius <= 0f)
            {
                return false;
            }

            var kept = new List<int>(trim.Length);
            for (int i = 0; i < trim.Length; i += 3)
            {
                if (Root(At(trim[i])) != found)
                {
                    kept.Add(trim[i]);
                    kept.Add(trim[i + 1]);
                    kept.Add(trim[i + 2]);
                }
            }

            mesh.SetTriangles(kept, TrimSubmesh, false);
            return true;
        }

        /// <summary>How far a steering wheel leans back from upright, degrees. kit.py's own angle.</summary>
        internal const float SteeringTilt = 28f;

        /// <summary>
        /// A steering wheel of radius one, facing back along z: a rim, a boss and three spokes. One for all
        /// ten cars, scaled to the ring it replaces.
        /// </summary>
        internal static Mesh SteeringWheel(string meshName)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();

            void Tube(System.Func<float, Vector3> along, System.Func<float, Vector3> out1, Vector3 out2,
                      int steps, int sides, float across, float deep)
            {
                int start = vertices.Count;
                for (int i = 0; i <= steps; i++)
                {
                    float t = i / (float)steps;
                    for (int k = 0; k < sides; k++)
                    {
                        float a = k * Mathf.PI * 2f / sides;
                        vertices.Add(along(t) + out1(t) * (Mathf.Cos(a) * across) + out2 * (Mathf.Sin(a) * deep));
                    }
                }

                for (int i = 0; i < steps; i++)
                {
                    for (int k = 0; k < sides; k++)
                    {
                        int p = start + i * sides + k, q = start + i * sides + (k + 1) % sides;
                        triangles.AddRange(new[] { p, p + sides, q, q, p + sides, q + sides });
                    }
                }
            }

            Vector3 Round(float turns)
            {
                float a = turns * Mathf.PI * 2f;
                return new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0f);
            }

            Tube(Round, Round, Vector3.back, 32, 8, 0.085f, 0.085f);

            // Three, at quarter to three and six. Dished: the boss stands further from the driver.
            foreach (float turn in new[] { 0.25f, 0.5f, 0.75f })
            {
                Vector3 outward = Round(turn);
                Vector3 side = Vector3.Cross(outward, Vector3.back);
                Tube(t => outward * Mathf.Lerp(0.15f, 0.95f, t) + Vector3.forward * (0.16f * (1f - t)),
                    t => side * Mathf.Lerp(1.25f, 0.85f, t), Vector3.back, 1, 6, 0.10f, 0.03f);
            }

            int hub = vertices.Count;
            const int Sides = 12;
            vertices.Add(new Vector3(0f, 0f, 0.04f));
            for (int i = 0; i < Sides; i++)
            {
                Vector3 at = Round(i / (float)Sides);
                vertices.Add(at * 0.24f + Vector3.forward * 0.07f);
                vertices.Add(at * 0.27f + Vector3.forward * 0.24f);
            }

            for (int i = 0; i < Sides; i++)
            {
                int p = hub + 1 + i * 2, q = hub + 1 + (i + 1) % Sides * 2;
                triangles.AddRange(new[] { hub, p, q, p, p + 1, q, q, p + 1, q + 1 });
            }

            var mesh = new Mesh { name = meshName };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        internal static Mesh Wheel(in CarMeshBuilder.CarProfile profile, string meshName)
        {
            return HasModel(profile)
                ? Convert(PathOf(profile), "Wheel", meshName, CarMeshBuilder.WheelSubmeshCount)
                : CarMeshBuilder.BuildWheel(
                    profile.WheelRadius, profile.TyreWidth, 18, meshName, profile.RimFraction, profile.Rim);
        }

        /// <summary>
        /// The slots for one car, exactly as long as its mesh has submeshes: Unity draws a surplus material
        /// over the last submesh a second time, and a missing one in magenta.
        /// </summary>
        internal static Material[] Materials(in CarMeshBuilder.CarProfile profile, Material paint)
        {
            Material Load(string name) => AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsFolder}/{name}.mat");

            Material front = Load("M_LightFront");
            Material plate = Load("M_CarPlate");
            bool model = HasModel(profile);

            var slots = new List<Material>
            {
                paint, model ? Glass() : Load("M_CarGlass"), front, Load("M_LightRear"), Load("M_CarRim"),

                // The reversing lamp, on the headlight's off-white: the one lamp at the back that is white.
                front, plate != null ? plate : front,
            };

            if (model)
            {
                slots.Add(HorizonAssetUtility.LoadOrCreateMaterial(
                    $"{MaterialsFolder}/M_CarInterior.mat", "M_CarInterior", new Color(0.21f, 0.15f, 0.12f), 0.18f));
                slots.Add(HorizonAssetUtility.LoadOrCreateMaterial(
                    $"{MaterialsFolder}/M_CarTrim.mat", "M_CarTrim", new Color(0.055f, 0.055f, 0.06f), 0.32f));
            }

            return slots.ToArray();
        }

        /// <summary>The black trim, for what is built onto a car outside its mesh.</summary>
        internal static Material TrimMaterial() =>
            AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsFolder}/M_CarTrim.mat");

        /// <summary>The slots of a car somebody else drives: paint, everything unpainted, and the two lamps.</summary>
        internal const int RemoteSubmeshCount = 4;

        /// <summary>
        /// The body another player is seen in: remote.py's lighter build of the same car, in four slots
        /// where the garage's has nine. <c>RemoteCar</c> swaps slots 2 and 3, <c>VehicleBodySet</c> paints
        /// 0, and what is left never changes, so it shares one material and says what it is on its vertices,
        /// the way the traffic does.
        /// </summary>
        internal static Mesh RemoteBody(in CarMeshBuilder.CarProfile profile, string meshName)
        {
            Mesh split = Convert($"{ModelFolder}/Remote{profile.Name}.fbx", "Body", meshName, ModelSubmeshCount);
            CheckFit(profile, split);
            MarkRoof(profile, split);

            return Folded(split, TrafficSlots, RemoteSubmeshCount, slot =>
                slot == CarMeshBuilder.BodySubmesh || slot == CarMeshBuilder.HeadlightSubmesh
                                                   || slot == CarMeshBuilder.TaillightSubmesh
                    ? slot
                    : CarMeshBuilder.GlassSubmesh);
        }

        /// <summary>
        /// Its wheel, in one slot, with a face on the +X side only. The left-hand pivots carry it mirrored.
        /// The two parts are not Tyre and Rim: those are turned by the shader, and these pivots turn themselves.
        /// </summary>
        internal static Mesh RemoteWheel(in CarMeshBuilder.CarProfile profile, string meshName)
        {
            Mesh split = Convert($"{ModelFolder}/Remote{profile.Name}.fbx", "Wheel", meshName, CarMeshBuilder.WheelSubmeshCount);

            return Folded(split, new[]
            {
                (TrafficPart.Matt, new Color(0.016f, 0.016f, 0.018f)), (TrafficPart.Metal, new Color(0.42f, 0.43f, 0.45f)),
            }, 1, slot => 0);
        }

        /// <summary>
        /// Writes each slot's part and colour onto its vertices and gathers the slots into fewer. A corner
        /// two slots share is given to each of them, or one would be drawn in the other's colour.
        /// </summary>
        private static Mesh Folded(
            Mesh split, (TrafficPart Part, Color Colour)[] parts, int count, System.Func<int, int> into)
        {
            Vector3[] fromVertices = split.vertices;
            Vector3[] fromNormals = split.normals;
            Vector2[] fromRoof = split.uv;

            var vertices = new List<Vector3>(fromVertices.Length);
            var normals = new List<Vector3>(fromVertices.Length);
            var roof = new List<Vector2>(fromVertices.Length);
            var colours = new List<Color32>(fromVertices.Length);
            var gathered = new List<int>[count];
            var placed = new Dictionary<int, int>();

            for (int i = 0; i < count; i++)
            {
                gathered[i] = new List<int>();
            }

            for (int slot = 0; slot < split.subMeshCount; slot++)
            {
                Color lit = parts[slot].Colour;
                lit.a = (int)parts[slot].Part / 15f;
                placed.Clear();

                foreach (int from in split.GetTriangles(slot))
                {
                    if (!placed.TryGetValue(from, out int to))
                    {
                        to = placed[from] = vertices.Count;
                        vertices.Add(fromVertices[from]);
                        normals.Add(fromNormals[from]);
                        roof.Add(from < fromRoof.Length ? fromRoof[from] : Vector2.zero);
                        colours.Add(lit);
                    }

                    gathered[into(slot)].Add(to);
                }
            }

            var mesh = new Mesh { name = split.name };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, roof);
            mesh.SetColors(colours);
            mesh.subMeshCount = count;

            for (int i = 0; i < count; i++)
            {
                mesh.SetTriangles(gathered[i], i);
            }

            mesh.RecalculateBounds();
            Object.DestroyImmediate(split);
            return mesh;
        }

        /// <summary>One material for all of a remote car that is neither painted nor lit.</summary>
        internal static Material RemoteFittings()
        {
            Material fittings = HorizonAssetUtility.LoadOrCreateMaterial(
                $"{MaterialsFolder}/M_RemoteCarFittings.mat", "M_RemoteCarFittings", Color.white, 0.35f);
            fittings.shader = TrafficShader;
            EditorUtility.SetDirty(fittings);
            return fittings;
        }

        /// <summary>
        /// Glass that can be seen through, for cars with something behind it. The lofted bodies keep the
        /// opaque one: through theirs you would see the road.
        /// </summary>
        private static Material Glass()
        {
            const string path = MaterialsFolder + "/M_CarGlassTint.mat";

            Material glass = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (glass == null)
            {
                glass = new Material(PaintShader) { name = "M_CarGlassTint" };
                AssetDatabase.CreateAsset(glass, path);
            }

            glass.SetColor("_BaseColor", new Color(0.05f, 0.07f, 0.08f, 0.52f));
            glass.SetFloat("_Smoothness", 0.9f);
            glass.SetFloat("_Coat", 1f);
            glass.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            glass.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            glass.SetFloat("_ZWrite", 0f);
            glass.SetOverrideTag("RenderType", "Transparent");
            glass.renderQueue = (int)RenderQueue.Transparent;

            // A window that casts a solid shadow puts the cabin behind it in the dark.
            glass.SetShaderPassEnabled("ShadowCaster", false);
            EditorUtility.SetDirty(glass);
            return glass;
        }

        internal static Shader PaintShader => Shader.Find("Horizon/CarPaint");

        /// <summary>One shape of ambient car, and what it will not go faster than, in m/s.</summary>
        internal readonly struct TrafficShape
        {
            internal readonly string Name;
            internal readonly float TopSpeed;

            internal TrafficShape(string name, float topSpeed = 99f)
            {
                Name = name;
                TopSpeed = topSpeed;
            }
        }

        /// <summary>
        /// What drives around by itself: the ten cars of the garage again, so that the player's own is one
        /// car among many, and three nobody can choose. Thirteen, against seven paints: the two share no
        /// factor, so a pool of ninety-six repeats a pairing only after the ninety-first.
        /// </summary>
        internal static readonly TrafficShape[] Traffic =
        {
            new TrafficShape("Fastback"), new TrafficShape("Estate"), new TrafficShape("Delivery", 32f),
            new TrafficShape("Hatchback"), new TrafficShape("Saloon"), new TrafficShape("Lorry", 23f),
            new TrafficShape("Notchback"), new TrafficShape("Van"), new TrafficShape("Coupe"),
            new TrafficShape("Pickup"), new TrafficShape("Bus", 25f), new TrafficShape("Liftback"),
            new TrafficShape("Offroader"),
        };

        internal static Shader TrafficShader => Shader.Find("Horizon/Traffic");

        /// <summary>What a triangle of an ambient car is made of. HorizonTraffic.shader has the same list.</summary>
        private enum TrafficPart
        {
            Paint, Matt, Metal, Glass, Tyre, Rim, Head, Tail, Left, Right, Cargo,
        }

        /// <summary>
        /// What each of traffic.py's slots becomes, and its own colour in linear light. Paint is white: the
        /// material multiplies it.
        /// </summary>
        private static readonly (TrafficPart Part, Color Colour)[] TrafficSlots =
        {
            (TrafficPart.Paint, Color.white), (TrafficPart.Glass, new Color(0.012f, 0.017f, 0.021f)),
            (TrafficPart.Head, new Color(0.62f, 0.62f, 0.58f)), (TrafficPart.Tail, new Color(0.26f, 0.012f, 0.010f)),
            (TrafficPart.Metal, new Color(0.50f, 0.51f, 0.53f)), (TrafficPart.Glass, new Color(0.55f, 0.55f, 0.55f)),
            (TrafficPart.Matt, new Color(0.70f, 0.70f, 0.66f)), (TrafficPart.Matt, new Color(0.03f, 0.02f, 0.02f)),
            (TrafficPart.Matt, new Color(0.014f, 0.014f, 0.016f)), (TrafficPart.Left, new Color(0.45f, 0.15f, 0.01f)),
            (TrafficPart.Right, new Color(0.45f, 0.15f, 0.01f)), (TrafficPart.Tyre, new Color(0.016f, 0.016f, 0.018f)),
            (TrafficPart.Rim, new Color(0.42f, 0.43f, 0.45f)), (TrafficPart.Cargo, new Color(0.62f, 0.60f, 0.54f)),
        };

        /// <summary>
        /// One ambient car as a single submesh, its origin on the road under the middle of its wheelbase.
        ///
        /// <para>Five materials a car were 480 draw calls of the pool's making. What told them apart is on
        /// the vertices now, with the shade a car stands in: darker towards the road, darker again
        /// underneath, which is what stops it looking pasted on.</para>
        /// </summary>
        internal static Mesh TrafficBody(in TrafficShape shape, out float wheelTurn)
        {
            string path = $"{ModelFolder}/Traffic{shape.Name}.fbx";
            Mesh split = Convert(path, "Traffic", $"TrafficCarMesh_{shape.Name}", TrafficSlots.Length);

            Vector3[] fromVertices = split.vertices;
            Vector3[] fromNormals = split.normals;
            Vector2[] fromAxles = split.uv;

            var vertices = new List<Vector3>(fromVertices.Length);
            var normals = new List<Vector3>(fromVertices.Length);
            var axles = new List<Vector2>(fromVertices.Length);
            var colours = new List<Color32>(fromVertices.Length);
            var triangles = new List<int>();
            var placed = new Dictionary<int, int>();
            float radius = 0f;

            for (int slot = 0; slot < TrafficSlots.Length; slot++)
            {
                (TrafficPart part, Color colour) = TrafficSlots[slot];
                bool wheel = part == TrafficPart.Tyre || part == TrafficPart.Rim;
                bool lamp = part >= TrafficPart.Head && part <= TrafficPart.Right;
                placed.Clear();

                foreach (int from in split.GetTriangles(slot))
                {
                    if (!placed.TryGetValue(from, out int to))
                    {
                        to = placed[from] = vertices.Count;
                        Vector3 at = fromVertices[from];
                        Vector3 normal = fromNormals[from];

                        float shade = wheel || lamp
                            ? 1f
                            : Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(at.y / 0.9f)) * Mathf.Lerp(0.5f, 1f, Mathf.Clamp01(normal.y + 1f));

                        // Straight into bytes: the shader wants these linear, and nothing converts a vertex.
                        Color lit = colour * shade;
                        lit.a = (int)part / 15f;

                        vertices.Add(at);
                        normals.Add(normal);
                        axles.Add(wheel ? fromAxles[from] : Vector2.zero);
                        colours.Add(lit);

                        if (wheel)
                        {
                            radius = Mathf.Max(radius, fromAxles[from].x);
                        }
                    }

                    triangles.Add(to);
                }
            }

            var mesh = new Mesh { name = split.name };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, axles);
            mesh.SetColors(colours);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();

            float Middle(TrafficPart part, int axis)
            {
                float sum = 0f;
                int count = 0;
                for (int i = 0; i < colours.Count; i++)
                {
                    if (colours[i].a == (int)part * 17)
                    {
                        sum += vertices[i][axis];
                        count++;
                    }
                }

                return count > 0 ? sum / count : 0f;
            }

            // Mirrored or back to front, every one of these is a car that looks perfectly good parked.
            bool right = Middle(TrafficPart.Head, 2) > 0.5f && Middle(TrafficPart.Tail, 2) < -0.5f
                         && Middle(TrafficPart.Left, 0) < -0.5f && Middle(TrafficPart.Right, 0) > 0.5f
                         && radius > 0.3f && Mathf.Abs(mesh.bounds.min.y) < 0.06f;
            if (!right)
            {
                Debug.LogError($"[Horizon] {path}: lamps at {Middle(TrafficPart.Head, 2):0.0} and "
                               + $"{Middle(TrafficPart.Tail, 2):0.0} along, indicators at {Middle(TrafficPart.Left, 0):0.0} "
                               + $"and {Middle(TrafficPart.Right, 0):0.0} across, wheels {radius:0.00} m, lowest point "
                               + $"{mesh.bounds.min.y:0.00} m. One of those is not where a car keeps it: run traffic.py again.");
            }

            Object.DestroyImmediate(split);
            wheelTurn = radius * 2f * Mathf.PI;
            return mesh;
        }

        /// <summary>
        /// The cars people leave at the kerb: the ambient fleet's own bodies without its lorries and its bus,
        /// for a town to copy into the mesh it is already drawing. The caller destroys them.
        /// </summary>
        internal static void ParkedFleet(out Mesh[] bodies, out Color[] paints)
        {
            var found = new List<Mesh>();
            foreach (TrafficShape shape in Traffic)
            {
                if (shape.Name != "Lorry" && shape.Name != "Bus" && shape.Name != "Delivery")
                {
                    found.Add(TrafficBody(shape, out float _));
                }
            }

            bodies = found.ToArray();
            paints = new[]
            {
                new Color(0.33f, 0.36f, 0.40f), new Color(0.72f, 0.66f, 0.52f), new Color(0.12f, 0.24f, 0.20f),
                new Color(0.46f, 0.08f, 0.06f), new Color(0.80f, 0.79f, 0.74f), new Color(0.08f, 0.15f, 0.32f),
                new Color(0.62f, 0.30f, 0.08f), new Color(0.09f, 0.09f, 0.10f),
            };
        }

        private static Mesh Convert(string path, string objectName, string meshName, int submeshCount)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            if (importer == null)
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                importer = (ModelImporter)AssetImporter.GetAtPath(path);
            }

            if (!importer.isReadable || importer.importNormals != ModelImporterNormals.Import)
            {
                importer.isReadable = true;
                importer.importNormals = ModelImporterNormals.Import;
                importer.importTangents = ModelImporterTangents.None;
                importer.importAnimation = false;
                importer.animationType = ModelImporterAnimationType.None;
                importer.importCameras = false;
                importer.importLights = false;
                importer.meshCompression = ModelImporterMeshCompression.Off;
                importer.SaveAndReimport();
            }

            Transform found = null;
            foreach (Transform t in AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<Transform>(true))
            {
                found = t.name == objectName ? t : found;
            }

            // A file with one object in it has that object as its root, under the file's own name.
            found = found != null ? found : AssetDatabase.LoadAssetAtPath<GameObject>(path).transform;

            Mesh source = found.GetComponent<MeshFilter>().sharedMesh;
            Material[] named = found.GetComponent<MeshRenderer>().sharedMaterials;

            // The FBX axis change leaves the model facing backwards; half a turn about up puts its nose on +Z.
            Matrix4x4 place = Matrix4x4.Rotate(Quaternion.Euler(0f, 180f, 0f)) * found.localToWorldMatrix;

            Vector3[] vertices = source.vertices;
            Vector3[] normals = source.normals;
            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i] = place.MultiplyPoint3x4(vertices[i]);
                normals[i] = place.MultiplyVector(normals[i]).normalized;
            }

            var mesh = new Mesh
            {
                name = meshName,
                indexFormat = vertices.Length > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16,
                vertices = vertices,
                normals = normals,
                uv = source.uv,
                subMeshCount = submeshCount,
            };

            for (int i = 0; i < source.subMeshCount; i++)
            {
                if (named[i] == null || named[i].name.Length < 2
                    || !int.TryParse(named[i].name.Substring(0, 2), out int slot) || slot >= submeshCount)
                {
                    Debug.LogError($"[Horizon] {path}: submesh {i} of '{objectName}' is on material "
                                   + $"'{(named[i] != null ? named[i].name : "none")}', which names no slot.");
                    continue;
                }

                mesh.SetTriangles(source.GetTriangles(i), slot);
            }

            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Whether the model is the car its profile describes. Facing the wrong way, mirrored or built from
        /// an old export all look perfectly good on their own.
        /// </summary>
        private static void CheckFit(in CarMeshBuilder.CarProfile profile, Mesh mesh)
        {
            Bounds hull = CarMeshBuilder.HullBounds(profile);
            Bounds model = mesh.bounds;
            float front = mesh.GetSubMesh(CarMeshBuilder.HeadlightSubmesh).bounds.center.z;
            float rear = mesh.GetSubMesh(CarMeshBuilder.TaillightSubmesh).bounds.center.z;
            float side = mesh.GetSubMesh(TrimSubmesh).bounds.center.x;

            float longer = model.size.z - hull.size.z;
            float wider = model.size.x - hull.size.x;
            // The camper carries its bed and two boards on the roof, and they are not what it collides with.
            bool fits = front > 0f && rear < 0f && Mathf.Abs(longer) < 0.35f && Mathf.Abs(wider) < 0.15f
                        && Mathf.Abs(model.max.y - hull.max.y) < (profile.Name == "Camper" ? 0.40f : 0.12f) && Mathf.Abs(side) < 0.1f;

            string line = $"[Horizon] Car model {profile.Name}: {mesh.triangles.Length / 3} triangles, "
                          + $"{mesh.vertexCount} vertices, {longer * 100f:+0;-0} cm in length and "
                          + $"{wider * 100f:+0;-0} cm in width against the hull, lamps at {front:0.00} and {rear:0.00}.";

            if (fits)
            {
                Debug.Log(line);
            }
            else
            {
                Debug.LogError(line + " It does not fit its own profile: export the dimensions again and "
                               + "rebuild the model.");
            }
        }

        /// <summary>Writes every player car's dimensions for the Blender scripts to build to.</summary>
        [MenuItem("Tools/Horizon/Export Car Dimensions", priority = 63)]
        internal static void ExportDimensions()
        {
            string folder = Path.Combine(Directory.GetParent(Application.dataPath).FullName, SpecFolder);
            Directory.CreateDirectory(folder);

            foreach (CarMeshBuilder.CarProfile p in CarMeshBuilder.PlayerProfiles)
            {
                var json = new StringBuilder("{\n");
                void Put(string key, float value) => json.Append($" \"{key}\": {Number(value)},\n");

                json.Append($" \"name\": \"{p.Name}\",\n");
                Put("noseZ", p.NoseZ);
                Put("tailZ", p.TailZ);
                Put("wheelRadius", p.WheelRadius);
                Put("suspensionRestLength", p.SuspensionRestLength);
                Put("rideHeight", p.RideHeight);
                Put("tyreWidth", p.TyreWidth);
                Put("flareWidth", p.FlareWidth);
                Put("archTop", p.ArchTop);
                Put("trackHalfFront", p.TrackHalfFront);
                Put("trackHalfRear", p.TrackHalfRear);
                Put("wheelBaseHalf", p.WheelBaseHalf);
                Put("rimFraction", p.RimFraction);
                Put("exhaustRadius", p.ExhaustRadius);

                json.Append(" \"exhausts\": [");
                Vector3[] pipes = CarMeshBuilder.ExhaustOutletsFor(p);
                for (int i = 0; i < pipes.Length; i++)
                {
                    json.Append(i > 0 ? ", " : "").Append(
                        $"[{Number(pipes[i].x)}, {Number(pipes[i].y)}, {Number(pipes[i].z)}]");
                }

                json.Append("],\n \"stations\": [\n");
                for (int i = 0; i < p.Stations.Length; i++)
                {
                    CarMeshBuilder.Station s = p.Stations[i];
                    json.Append($"  {{\"z\": {Number(s.Z)}, \"halfWidth\": {Number(s.HalfWidth)}, "
                                + $"\"beltY\": {Number(s.BeltY)}, \"topY\": {Number(s.TopY)}, "
                                + $"\"topHalfWidth\": {Number(s.TopHalfWidth)}, \"sillY\": {Number(s.SillY)}}}"
                                + (i + 1 < p.Stations.Length ? ",\n" : "\n"));
                }

                json.Append(" ]\n}\n");
                File.WriteAllText(Path.Combine(folder, p.Name + ".json"), json.ToString());
            }

            Debug.Log($"[Horizon] {CarMeshBuilder.PlayerProfiles.Length} car dimension files written to {SpecFolder}.");
        }

        private static string Number(float value) =>
            value.ToString("0.#####", System.Globalization.CultureInfo.InvariantCulture);
    }
}

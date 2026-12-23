using System.Collections.Generic;
using Horizon.Core;
using UnityEngine;

namespace Horizon.Vehicle
{
    /// <summary>
    /// Puts a <see cref="CarLook"/> on whichever body a <see cref="VehicleBodySet"/> is showing.
    ///
    /// <para>Whatever is bolted on becomes one mesh of at most three materials, joined when it is chosen and not
    /// while driving. Paint is a copy made at run time: the assets are shared by every car in the world, and Unity
    /// would keep what was written into them.</para>
    /// </summary>
    public sealed class CarDresser : MonoBehaviour
    {
        public const string PartsName = "LookParts";
        private const string GlowName = "LookGlow";

        [SerializeField] private LookParts parts;
        [SerializeField] private VehicleLights lights;

        [Tooltip("Whether the bodies are the lighter ones, whose glass is part of their fittings.")]
        [SerializeField] private bool remote;

        private static readonly int BaseColour = Shader.PropertyToID("_BaseColor");
        private static readonly int RoofColour = Shader.PropertyToID("_RoofColor");
        private static readonly int Smoothness = Shader.PropertyToID("_Smoothness");
        private static readonly int Metallic = Shader.PropertyToID("_Metallic");
        private static readonly int Coat = Shader.PropertyToID("_Coat");
        private static readonly int Pearl = Shader.PropertyToID("_Pearl");
        private static readonly int VinylMap = Shader.PropertyToID("_Vinyl");
        private static readonly int VinylFrame = Shader.PropertyToID("_VinylFrame");
        private static readonly int VinylOn = Shader.PropertyToID("_VinylOn");
        private static readonly int[] VinylColour =
        {
            Shader.PropertyToID("_Vinyl1"), Shader.PropertyToID("_Vinyl2"), Shader.PropertyToID("_Vinyl3"),
        };

        private readonly Dictionary<MeshFilter, Mesh> works = new Dictionary<MeshFilter, Mesh>();
        private readonly List<Material> slots = new List<Material>();
        private Material paint;
        private Material glass;
        private Material worksGlass;
        private Mesh joined;
        private Mesh glow;
        private string built;

        public CarLook Look { get; private set; }

        public LookParts Parts => parts;

        /// <summary>Takes effect with the next body or paint that is chosen, or at once through <see cref="VehicleBodySet.Wear"/>.</summary>
        public void Take(CarLook look) => Look = look;

        /// <summary>
        /// Dresses one body. <paramref name="materials"/> are its slots with the chosen paint already in the first;
        /// what comes back in them is what the renderer should wear.
        /// </summary>
        internal void Dress(int body, VehicleConfig config, GameObject root, MeshRenderer shell, Material[] materials)
        {
            if (parts == null || root == null || shell == null || body >= parts.Bodies.Length)
            {
                return;
            }

            bool plain = Look == null || Look.Plain;
            if (!remote && materials.Length > 1)
            {
                worksGlass = worksGlass != null ? worksGlass : materials[1];
                materials[1] = plain ? worksGlass : Glass();
            }

            if (lights != null)
            {
                lights.LampColour = CarLook.LampColours[plain ? 0 : Look.Of[CarLook.Lamps]];
            }

            Transform old = root.transform.Find(PartsName);
            Transform oldGlow = root.transform.Find(GlowName);
            Unwing(body, shell, !plain && Look.Of[CarLook.Spoiler] > 0);
            if (!plain)
            {
                materials[0] = Paint(body, materials[0]);
            }

            if (plain || !Look.HasParts)
            {
                Show(old, false);
            }
            else
            {
                Join(body, root, old, materials[0]);
            }

            int neon = plain ? 0 : Look.Of[CarLook.Neon];
            if (neon == 0)
            {
                Show(oldGlow, false);
            }
            else
            {
                Glow(body, config, root, oldGlow, CarLook.NeonColours[neon]);
            }
        }

        private static void Show(Transform part, bool on)
        {
            if (part != null)
            {
                part.gameObject.SetActive(on);
            }
        }

        private void Unwing(int body, MeshRenderer shell, bool off)
        {
            Mesh bare = remote ? parts.Bodies[body].RemoteWithoutWing : parts.Bodies[body].WithoutWing;
            if (bare == null)
            {
                return;
            }

            MeshFilter filter = shell.GetComponent<MeshFilter>();
            if (!works.TryGetValue(filter, out Mesh whole))
            {
                works[filter] = whole = filter.sharedMesh;
            }

            filter.sharedMesh = off ? bare : whole;
        }

        // --- Paint -------------------------------------------------------------------------------------------

        private Material Paint(int body, Material from)
        {
            int finish = Look.Of[CarLook.Finish];
            int vinyl = Look.Of[CarLook.Vinyl];
            if (finish == 0 && vinyl == 0 && Look.Custom < 0)
            {
                return from;
            }

            if (paint == null)
            {
                paint = new Material(from) { hideFlags = HideFlags.DontSave };
            }

            paint.CopyPropertiesFromMaterial(from);
            paint.name = "Paint of its own";
            Color colour = paint.GetColor(BaseColour);
            if (Look.Custom >= 0)
            {
                colour = CarLook.Unpack(Look.Custom);
                paint.SetColor(RoofColour, Color.clear);
            }

            paint.SetColor(Pearl, Color.clear);
            switch (finish)
            {
                case 1: // Metallic
                    Finish(0.55f, 0.62f, 0.95f);
                    break;
                case 2: // Matt
                    Finish(0.10f, 0f, 0.04f);
                    break;
                case 3: // Pearl: turns towards the next colour round the wheel where it falls away.
                    Finish(0.50f, 0.34f, 0.95f);
                    Color.RGBToHSV(colour, out float h, out float s, out float v);
                    Color other = Color.HSVToRGB(Mathf.Repeat(h + 0.13f, 1f), Mathf.Max(0.45f, s), Mathf.Max(0.55f, v));
                    paint.SetColor(Pearl, new Color(other.r, other.g, other.b, 0.7f));
                    break;
                case 4: // Chrome, tinted by what is under it.
                    Finish(0.95f, 1f, 11f);
                    colour = Color.Lerp(colour, new Color(0.94f, 0.95f, 0.97f), 0.55f);
                    paint.SetColor(RoofColour, Color.clear);
                    break;
            }

            colour.a = 1f;
            paint.SetColor(BaseColour, colour);
            paint.SetFloat(VinylOn, 0f);
            if (vinyl > 0 && vinyl <= parts.Vinyls.Length)
            {
                Bounds frame = parts.Bodies[body].Frame;
                paint.SetTexture(VinylMap, parts.Vinyls[vinyl - 1]);
                paint.SetVector(VinylFrame, new Vector4(frame.min.z, 1f / frame.size.z, frame.min.y, 1f / frame.size.y));
                paint.SetFloat(VinylOn, 1f / frame.size.x);
                for (int i = 0; i < VinylColour.Length; i++)
                {
                    int swatch = Mathf.Clamp(Look.VinylColours[i], 0, CarLook.Swatches.Length - 1);
                    paint.SetColor(VinylColour[i], CarLook.Swatches[swatch]);
                }
            }

            return paint;

            void Finish(float smoothness, float metallic, float coat)
            {
                paint.SetFloat(Smoothness, smoothness);
                paint.SetFloat(Metallic, metallic);
                paint.SetFloat(Coat, coat);
            }
        }

        private Material Glass()
        {
            int tint = Look.Of[CarLook.Tint];
            if (tint == 0 || worksGlass == null)
            {
                return worksGlass;
            }

            if (glass == null)
            {
                glass = new Material(worksGlass) { hideFlags = HideFlags.DontSave, name = "Glass of its own" };
            }

            Color colour = worksGlass.GetColor(BaseColour);
            colour *= 1f - 0.25f * tint;
            colour.a = CarLook.Tints[tint];
            glass.SetColor(BaseColour, colour);
            return glass;
        }

        // --- Bodywork ----------------------------------------------------------------------------------------

        private void Join(int body, GameObject root, Transform old, Material painted)
        {
            string key = body + ":" + Key() + Look.Plate;
            if (joined == null || key != built)
            {
                built = key;
                Build(body);
            }

            if (joined.subMeshCount == 0 || joined.vertexCount == 0)
            {
                Show(old, false);
                return;
            }

            Transform made = old != null ? old : Child(root, PartsName);
            made.gameObject.SetActive(true);
            made.GetComponent<MeshFilter>().sharedMesh = joined;
            var worn = new Material[slots.Count];
            for (int i = 0; i < worn.Length; i++)
            {
                worn[i] = slots[i] != null ? slots[i] : painted;
            }

            made.GetComponent<MeshRenderer>().sharedMaterials = worn;
        }

        private string Key()
        {
            string key = string.Empty;
            for (int i = 0; i < CarLook.BodyKinds; i++)
            {
                key += Look.Of[i] + ",";
            }

            return key;
        }

        private static Transform Child(GameObject root, string name)
        {
            var made = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)) { layer = root.layer };
            made.hideFlags = HideFlags.DontSave;
            made.transform.SetParent(root.transform, false);
            return made.transform;
        }

        private void Build(int body)
        {
            var chosen = new List<Mesh>();
            for (int kind = 0; kind < CarLook.BodyKinds; kind++)
            {
                Mesh part = parts.Find(body, kind, Look.Of[kind]);
                if (part != null)
                {
                    chosen.Add(part);
                }
            }

            Mesh letters = Letters(parts.Bodies[body], Look.Plate);
            slots.Clear();
            var bySlot = new List<CombineInstance>();
            for (int slot = 0; slot < LookParts.Slots; slot++)
            {
                var these = new List<CombineInstance>();
                foreach (Mesh part in chosen)
                {
                    if (part.GetIndexCount(slot) > 0)
                    {
                        these.Add(new CombineInstance { mesh = part, subMeshIndex = slot });
                    }
                }

                if (slot == LookParts.TrimSlot && letters != null)
                {
                    these.Add(new CombineInstance { mesh = letters });
                }

                if (these.Count == 0)
                {
                    continue;
                }

                var one = new Mesh();
                one.CombineMeshes(these.ToArray(), true, false);
                bySlot.Add(new CombineInstance { mesh = one });
                slots.Add(slot == LookParts.TrimSlot ? parts.Trim : slot == LookParts.ChromeSlot ? parts.Chrome : null);
            }

            if (joined == null)
            {
                joined = new Mesh { name = "Bolted on", hideFlags = HideFlags.DontSave };
            }

            joined.Clear();
            joined.CombineMeshes(bySlot.ToArray(), false, false);
            joined.RecalculateBounds();
            foreach (CombineInstance one in bySlot)
            {
                Throw(one.mesh);
            }

            Throw(letters);
        }

        /// <summary>The plate's own letters, front and back: flat bars a few millimetres off it.</summary>
        private static Mesh Letters(in LookParts.Body body, string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return null;
            }

            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            var bars = new List<(Vector2 From, Vector2 To)>();
            Write(body.Front);
            Write(body.Rear);
            if (vertices.Count == 0)
            {
                return null;
            }

            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, new Vector2[vertices.Count]);
            mesh.SetTriangles(triangles, 0);
            return mesh;

            void Write(LookParts.Plate plate)
            {
                if (plate.Width < 0.1f)
                {
                    return;
                }

                // Whoever reads it looks against its normal, so what is right for them is this.
                Vector3 right = Vector3.Cross(Vector3.up, -plate.Normal).normalized;
                Vector3 up = Vector3.Cross(-plate.Normal, right).normalized;
                float unit = Mathf.Min(plate.Height * 0.62f / 6f, plate.Width * 0.84f / StrokeFont.Width(text));
                float x = -StrokeFont.Width(text) * 0.5f;
                foreach (char letter in text)
                {
                    StrokeFont.Bars(letter, bars);
                    foreach ((Vector2 from, Vector2 to) in bars)
                    {
                        Vector2 along = (to - from).normalized * 0.5f;
                        var side = new Vector2(-along.y, along.x);
                        int at = vertices.Count;
                        Corner(from - along - side);
                        Corner(from - along + side);
                        Corner(to + along + side);
                        Corner(to + along - side);
                        triangles.AddRange(new[] { at, at + 1, at + 2, at, at + 2, at + 3 });
                    }

                    x += StrokeFont.Wide(letter) + StrokeFont.Gap;
                }

                void Corner(Vector2 p)
                {
                    vertices.Add(plate.Centre + plate.Normal * 0.012f + right * ((x + p.x) * unit) + up * ((p.y - 3f) * unit));
                    normals.Add(plate.Normal);
                }
            }
        }

        // --- What glows under it -----------------------------------------------------------------------------

        private void Glow(int body, VehicleConfig config, GameObject root, Transform old, Color colour)
        {
            const int across = 12;
            const int along = 18;
            const float reach = 1.05f;
            Bounds frame = parts.Bodies[body].Frame;
            float halfWide = frame.extents.x - 0.12f;
            float halfLong = frame.extents.z - 0.15f;
            var vertices = new Vector3[(across + 1) * (along + 1)];
            var colours = new Color32[vertices.Length];
            var triangles = new int[across * along * 6];
            int t = 0;
            for (int j = 0; j <= along; j++)
            {
                for (int i = 0; i <= across; i++)
                {
                    int at = j * (across + 1) + i;
                    float x = Mathf.Lerp(-halfWide - reach, halfWide + reach, i / (float)across);
                    float z = Mathf.Lerp(-halfLong - reach, halfLong + reach, j / (float)along);
                    float dx = Mathf.Abs(x) - halfWide;
                    float dz = Mathf.Abs(z) - halfLong;
                    float outside = new Vector2(Mathf.Max(dx, 0f), Mathf.Max(dz, 0f)).magnitude;
                    float inside = Mathf.Min(0f, Mathf.Max(dx, dz));
                    float level = outside > 0f ? 0.78f * Mathf.Pow(Mathf.Clamp01(1f - outside / reach), 1.35f) : 0.45f + 0.33f * Mathf.Exp(inside * 4f);
                    vertices[at] = new Vector3(x, 0f, z + frame.center.z);
                    Color lit = colour * level;
                    lit.a = 0.5f;
                    colours[at] = lit;
                    if (i < across && j < along)
                    {
                        triangles[t++] = at;
                        triangles[t++] = at + across + 1;
                        triangles[t++] = at + 1;
                        triangles[t++] = at + 1;
                        triangles[t++] = at + across + 1;
                        triangles[t++] = at + across + 2;
                    }
                }
            }

            if (glow == null)
            {
                glow = new Mesh { name = "Underglow", hideFlags = HideFlags.DontSave };
            }

            glow.Clear();
            glow.vertices = vertices;
            glow.colors32 = colours;
            glow.triangles = triangles;
            Transform made = old != null ? old : Child(root, GlowName);
            made.gameObject.SetActive(true);
            made.localPosition = new Vector3(0f, 0.055f + config.WheelAnchorLocal(0).y - VehicleController.RideHeightOf(config), 0f);
            made.GetComponent<MeshFilter>().sharedMesh = glow;
            MeshRenderer renderer = made.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = parts.Glow;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private void OnDestroy()
        {
            Throw(paint);
            Throw(glass);
            Throw(joined);
            Throw(glow);
        }

        private static void Throw(Object made)
        {
            if (made == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(made);
            }
            else
            {
                DestroyImmediate(made);
            }
        }
    }
}

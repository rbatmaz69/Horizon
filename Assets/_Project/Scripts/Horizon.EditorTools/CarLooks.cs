using System.Collections.Generic;
using System.IO;
using System.Text;
using Horizon.Atmosphere;
using Horizon.Game;
using Horizon.Vehicle;
using UnityEditor;
using UnityEngine;

namespace Horizon.EditorTools
{
    /// <summary>
    /// Everything a car can be dressed in, out of <c>Tools/Blender/cars/parts.py</c> and <see cref="VinylPainter"/>
    /// into the one asset the game reads, and the sheet that shows it on every car.
    /// </summary>
    internal static class CarLooks
    {
        internal const string AssetPath = "Assets/_Project/Settings/LookParts.asset";
        private const string MaterialsFolder = "Assets/_Project/Art/Materials";

        private static readonly string[] Kinds = { "Front", "Skirts", "Rear", "Spoiler", "Bonnet", "Scoop", "Fenders", "Exhaust" };

        /// <summary>Raise it when this file or the painter makes something different of the same models.</summary>
        private const string Version = "3";

        internal static LookParts LoadOrBuild()
        {
            CarMeshBuilder.CarProfile[] profiles = CarMeshBuilder.PlayerProfiles;
            string stamp = Stamp(profiles);
            var parts = AssetDatabase.LoadAssetAtPath<LookParts>(AssetPath);
            if (parts != null && parts.Stamp == stamp && parts.Trim != null && parts.Glow != null && parts.Vinyls.Length == VinylPainter.Count)
            {
                return parts;
            }

            parts = ScriptableObject.CreateInstance<LookParts>();
            HorizonAssetUtility.EnsureFolder(Path.GetDirectoryName(AssetPath).Replace('\\', '/'));
            AssetDatabase.CreateAsset(parts, AssetPath);
            parts.Bodies = new LookParts.Body[profiles.Length];
            int made = 0, triangles = 0;
            var missing = new List<string>();
            for (int i = 0; i < profiles.Length; i++)
            {
                CarMeshBuilder.CarProfile profile = profiles[i];
                string path = PathOf(profile.Name);
                var body = new LookParts.Body { Name = profile.Name, Parts = new Mesh[LookParts.PerBody] };
                Mesh whole = CarModels.Body(profile, "Whole");
                body.Frame = FrameOf(whole);
                body.Front = PlateOf(whole, 1f);
                body.Rear = PlateOf(whole, -1f);
                Object.DestroyImmediate(whole);
                body.WithoutWing = Keep(CarModels.WithoutWing(profile, false, $"{profile.Name} without wing"));
                body.RemoteWithoutWing = Keep(CarModels.WithoutWing(profile, true, $"{profile.Name} remote without wing"));

                int at = 0;
                for (int kind = 0; kind < Kinds.Length; kind++)
                {
                    for (int n = 1; n <= LookParts.Counts[kind]; n++, at++)
                    {
                        string name = Kinds[kind] + n;
                        if (!File.Exists(path) || !CarModels.HasObject(path, name))
                        {
                            missing.Add($"{profile.Name}.{name}");
                            continue;
                        }

                        Mesh part = Folded(CarModels.Convert(path, name, name, CarModels.TrimSubmesh + 1), $"{profile.Name} {name}", kind == CarLook.Scoop);
                        triangles += part.triangles.Length / 3;
                        made++;
                        body.Parts[at] = Keep(part);
                    }
                }

                parts.Bodies[i] = body;
            }

            parts.Vinyls = new Texture2D[VinylPainter.Count];
            for (int i = 0; i < parts.Vinyls.Length; i++)
            {
                parts.Vinyls[i] = VinylPainter.Paint(i);
                AssetDatabase.AddObjectToAsset(parts.Vinyls[i], parts);
            }

            parts.Trim = AssetDatabase.LoadAssetAtPath<Material>(MaterialsFolder + "/M_CarTrim.mat");
            parts.Chrome = AssetDatabase.LoadAssetAtPath<Material>(MaterialsFolder + "/M_CarRim.mat");
            parts.Glow = GlowMaterial();
            parts.Stamp = stamp;
            EditorUtility.SetDirty(parts);
            AssetDatabase.SaveAssetIfDirty(parts);

            // An open car has no roof to put a scoop on, and that is the only gap there may be.
            missing.Remove("Roadster.Scoop1");
            string line = $"[Horizon] Looks: {made} parts for {profiles.Length} cars, {triangles / Mathf.Max(1, made)} triangles each, {parts.Vinyls.Length} vinyls.";
            if (missing.Count > 0)
            {
                Debug.LogError(line + $" Missing: {string.Join(", ", missing)}. Run Tools/Blender/cars/parts.py.");
            }
            else
            {
                Debug.Log(line);
            }

            return parts;

            Mesh Keep(Mesh mesh)
            {
                if (mesh != null)
                {
                    AssetDatabase.AddObjectToAsset(mesh, parts);
                }

                return mesh;
            }
        }

        private static string PathOf(string name) => $"{CarModels.ModelFolder}/{name}Parts.fbx";

        private static string Stamp(CarMeshBuilder.CarProfile[] profiles)
        {
            var text = new StringBuilder(Version);
            using var hash = System.Security.Cryptography.MD5.Create();
            foreach (CarMeshBuilder.CarProfile profile in profiles)
            {
                foreach (string path in new[] { PathOf(profile.Name), CarModels.PathOf(profile), $"{CarModels.ModelFolder}/Remote{profile.Name}.fbx" })
                {
                    text.Append(File.Exists(path) ? System.BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(path)), 0, 4) : "-");
                }
            }

            return text.ToString();
        }

        private static Material GlowMaterial()
        {
            const string path = MaterialsFolder + "/M_Underglow.mat";
            var glow = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (glow == null)
            {
                glow = new Material(Shader.Find("Horizon/LightPool")) { name = "M_Underglow" };
                AssetDatabase.CreateAsset(glow, path);
            }

            glow.SetColor("_BaseColor", new Color(1.1f, 1.1f, 1.1f, 1f));
            EditorUtility.SetDirty(glow);
            return glow;
        }

        /// <summary>The model's nine slots into the three a part may use.</summary>
        private static Mesh Folded(Mesh split, string name, bool onRoof)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(split.vertices);
            mesh.SetNormals(split.normals);
            var roof = new Vector2[split.vertexCount];
            System.Array.Fill(roof, onRoof ? Vector2.right : Vector2.zero);
            mesh.uv = roof;
            mesh.subMeshCount = LookParts.Slots;
            mesh.SetTriangles(split.GetTriangles(CarMeshBuilder.BodySubmesh), LookParts.PaintSlot);
            mesh.SetTriangles(split.GetTriangles(CarModels.TrimSubmesh), LookParts.TrimSlot);
            mesh.SetTriangles(split.GetTriangles(CarMeshBuilder.ChromeSubmesh), LookParts.ChromeSlot);
            mesh.RecalculateBounds();
            mesh.Optimize();
            Object.DestroyImmediate(split);
            return mesh;
        }

        /// <summary>The box a vinyl is drawn in: the painted shell, from its sill to its roof.</summary>
        private static Bounds FrameOf(Mesh mesh)
        {
            Vector3[] vertices = mesh.vertices;
            var box = new Bounds();
            bool any = false;
            foreach (int i in mesh.GetTriangles(CarMeshBuilder.BodySubmesh))
            {
                // Mirrors stand out of it, and a wing stands over it.
                Vector3 at = vertices[i];
                if (!any)
                {
                    box = new Bounds(at, Vector3.zero);
                    any = true;
                }

                box.Encapsulate(at);
            }

            return box;
        }

        private static LookParts.Plate PlateOf(Mesh mesh, float end)
        {
            Vector3[] vertices = mesh.vertices;
            int[] all = mesh.GetTriangles(CarMeshBuilder.PlateSubmesh);
            Vector3 normal = Vector3.zero;
            var points = new List<Vector3>();
            for (int i = 0; i < all.Length; i += 3)
            {
                Vector3 a = vertices[all[i]], b = vertices[all[i + 1]], c = vertices[all[i + 2]];
                Vector3 n = Vector3.Cross(b - a, c - a);
                if ((a.z + b.z + c.z) * end > 0f && n.z * end > 0f && Mathf.Abs(n.z) > n.magnitude * 0.6f)
                {
                    normal += n;
                    points.Add(a);
                    points.Add(b);
                    points.Add(c);
                }
            }

            if (points.Count == 0)
            {
                return default;
            }

            normal.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, -normal).normalized;
            Vector3 up = Vector3.Cross(-normal, right).normalized;
            Vector3 low = Vector3.positiveInfinity, high = Vector3.negativeInfinity;
            foreach (Vector3 point in points)
            {
                var own = new Vector3(Vector3.Dot(point, right), Vector3.Dot(point, up), Vector3.Dot(point, normal));
                low = Vector3.Min(low, own);
                high = Vector3.Max(high, own);
            }

            Vector3 middle = (low + high) * 0.5f;
            return new LookParts.Plate
            {
                Centre = right * middle.x + up * middle.y + normal * high.z, Normal = normal,
                Width = high.x - low.x, Height = high.y - low.y,
            };
        }

        // --- The sheets --------------------------------------------------------------------------------------

        /// <summary>
        /// Every car in every part, twenty-four vinyls and all the finishes, in the garage's own light. A part that
        /// hovers, sticks out of a wheel or is wound the wrong way shows here and in no log.
        /// </summary>
        [MenuItem("Tools/Horizon/Render Look Sheets", priority = 46)]
        public static void RenderSheets()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrototypeSetup.VehiclePrefabPath);
            LookParts parts = LoadOrBuild();
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Bootstrap.unity");
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                "Assets/_Project/Scenes/World_MountainPass.unity", UnityEditor.SceneManagement.OpenSceneMode.Additive);
            var stage = Object.FindFirstObjectByType<GarageStage>(FindObjectsInactive.Include);
            var clock = Object.FindFirstObjectByType<TimeOfDayController>(FindObjectsInactive.Include);
            GameObject car = Object.Instantiate(prefab, new Vector3(0f, -3000f, 0f), Quaternion.identity);
            var bodies = car.GetComponent<VehicleBodySet>();
            if (bodies.Dresser == null || stage == null || clock == null)
            {
                Debug.LogError("[Horizon] The car in the prefab cannot be dressed. Rebuild the prototype scene first.");
                return;
            }

            stage.gameObject.SetActive(true);
            Horizon.World.Backdrop.SetShown(false);
            clock.Studio = true;
            clock.Apply();
            Camera eye = new GameObject("LookEye").AddComponent<Camera>();
            eye.enabled = false;
            eye.nearClipPlane = 0.2f;
            eye.farClipPlane = 200f;
            string folder = Directory.GetParent(Application.dataPath).FullName;
            ShaderUtil.allowAsyncCompilation = false;

            string[] only = System.Environment.GetCommandLineArgs();
            int flag = System.Array.IndexOf(only, "-cars");
            string wanted = flag >= 0 ? only[flag + 1] : null;
            for (int body = 0; body < parts.Bodies.Length; body++)
            {
                if (wanted != null && !wanted.Contains(parts.Bodies[body].Name))
                {
                    continue;
                }

                var cells = new List<(CarLook Look, float Yaw)>();
                void Add(float yaw, params int[] pairs)
                {
                    var look = new CarLook { Plate = "HZ 100" };
                    for (int i = 0; i < pairs.Length; i += 2)
                    {
                        look.Of[pairs[i]] = pairs[i + 1];
                    }

                    cells.Add((look, yaw));
                }

                const float front = 214f, rear = 326f;
                for (int n = 1; n <= 3; n++)
                {
                    Add(front, 0, n);
                    Add(front, 1, n);
                    Add(rear, 2, n);
                    Add(front, 4, n);
                }

                for (int n = 1; n <= 4; n++)
                {
                    Add(rear, 3, n);
                }

                for (int n = 1; n <= 4; n++)
                {
                    Add(rear, 7, n);
                }

                Add(front, 5, 1);
                Add(front, 6, 1);
                Add(front, 0, 3, 1, 3, 2, 3, 3, 4, 4, 3, 5, 1, 6, 1, 7, 4, 8, 1, 10, 2, 11, 3);
                Add(rear, 0, 3, 1, 3, 2, 3, 3, 4, 4, 3, 5, 1, 6, 1, 7, 4, 8, 3, 9, 5, 10, 1, 11, 2);
                Sheet($"LookSheet_{parts.Bodies[body].Name}.png", body, 6, 8, cells);
            }

            if (wanted == null || wanted.Contains("Vinyls"))
            {
                var vinyls = new List<(CarLook Look, float Yaw)>();
                for (int n = 1; n <= VinylPainter.Count; n++)
                {
                    var look = new CarLook { Plate = "HZ 100" };
                    look.Of[CarLook.Vinyl] = n;
                    look.VinylColours[0] = 0;
                    vinyls.Add((look, n % 2 == 0 ? 142f : 214f));
                }

                Sheet("LookSheet_Vinyls.png", 0, 6, 8, vinyls);
                var finishes = new List<(CarLook Look, float Yaw)>();
                foreach (int custom in new[] { 0x1C5FD0, 0xB01826, 0xD9A010 })
                {
                    for (int n = 0; n < 5; n++)
                    {
                        var look = new CarLook { Custom = custom, Plate = "HZ 100" };
                        look.Of[CarLook.Finish] = n;
                        look.Of[CarLook.Neon] = 1 + n;
                        look.Of[CarLook.Tint] = n % 4;
                        look.Of[CarLook.Lamps] = n;
                        finishes.Add((look, 214f));
                    }
                }

                Sheet("LookSheet_Finishes.png", 7, 5, 0, finishes);
            }

            // One plate from near by: letters are the smallest thing on a car.
            var near = new CarLook { Plate = "HZ 1086" };
            bodies.Dresser.Take(near);
            bodies.SelectAppearance(5, 8);
            stage.Show(bodies);
            stage.ShowFrom(196f, 4f, 0f);
            stage.Place(eye);
            eye.fieldOfView *= 0.22f;
            PreviewCapture.Shoot(eye, 960, 540, Path.Combine(folder, "LookSheet_Plate.png"));

            // What glows is only seen where it is dark.
            clock.Studio = false;
            clock.TimeOfDayHours = 23f;
            clock.Overcast = 0.2f;
            clock.Apply();
            if (wanted == null || wanted.Contains("Vinyls"))
            {
                var neons = new List<(CarLook Look, float Yaw)>();
                for (int n = 1; n < CarLook.NeonColours.Length; n++)
                {
                    var look = new CarLook { Plate = "HZ 100" };
                    look.Of[CarLook.Neon] = n;
                    neons.Add((look, n % 2 == 0 ? 326f : 214f));
                }

                Sheet("LookSheet_Neon.png", 5, 4, 7, neons);
            }

            Object.DestroyImmediate(eye.gameObject);
            Object.DestroyImmediate(car);
            Debug.Log("[Horizon] Look sheets written to " + folder);

            void Sheet(string file, int body, int columns, int paint, List<(CarLook Look, float Yaw)> cells)
            {
                const int w = 480, h = 270;
                int rows = (cells.Count + columns - 1) / columns;
                var sheet = new Texture2D(columns * w, rows * h, TextureFormat.RGB24, false);
                string one = Path.Combine(folder, "LookCell.png");
                var cell = new Texture2D(2, 2);
                for (int i = 0; i < cells.Count; i++)
                {
                    bodies.Dresser.Take(cells[i].Look);
                    bodies.SelectAppearance(body, paint);
                    stage.Show(bodies);
                    stage.ShowFrom(cells[i].Yaw, 12f, 0f);
                    stage.Place(eye);
                    eye.fieldOfView *= 0.62f;
                    PreviewCapture.Shoot(eye, w, h, one);
                    cell.LoadImage(File.ReadAllBytes(one));
                    sheet.SetPixels(i % columns * w, (rows - 1 - i / columns) * h, w, h, cell.GetPixels());
                }

                sheet.Apply();
                File.WriteAllBytes(Path.Combine(folder, file), sheet.EncodeToPNG());
                File.Delete(one);
                Object.DestroyImmediate(cell);
                Object.DestroyImmediate(sheet);
            }
        }
    }
}

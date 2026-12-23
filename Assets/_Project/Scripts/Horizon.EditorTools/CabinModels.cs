using System.IO;
using Horizon.Vehicle;
using UnityEditor;
using UnityEngine;

namespace Horizon.EditorTools
{
    /// <summary>
    /// Puts the cabin cockpit.py built into a car: the room itself, a steering wheel that turns, three hands,
    /// two wipers and the glass the rain stands on.
    ///
    /// <para>Where each of them goes is read from the file the model was written with, so a dial and its hand
    /// cannot come apart.</para>
    /// </summary>
    internal static class CabinModels
    {
        private const string MaterialsFolder = "Assets/_Project/Art/Materials";

        [System.Serializable]
        internal sealed class Dial
        {
            public string kind;
            public float[] at;
            public float radius;
            public float tilt;
        }

        [System.Serializable]
        internal sealed class Wipe
        {
            public float[] foot;
            public float[] up;
            public float length;
            public float[] at;
            public float tall;
        }

        [System.Serializable]
        internal sealed class Numbers
        {
            public float[] eye;
            public float[] wheel;
            public float wheelRadius;
            public float tilt;
            public bool open;
            public Dial[] dials;
            public Wipe wipe;
        }

        /// <summary>What cockpit.py wrote beside the model, or null where it has not run.</summary>
        internal static Numbers Read(in CarMeshBuilder.CarProfile profile)
        {
            string path = Path.ChangeExtension(CarModels.PathOf(profile), ".cockpit.json");
            return File.Exists(path) ? JsonUtility.FromJson<Numbers>(File.ReadAllText(path)) : null;
        }

        private static Vector3 At(float[] p) => new Vector3(p[0], p[1], p[2]);

        private static Material Material(string name, string shader)
        {
            string path = $"{MaterialsFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find(shader)) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }

            return material;
        }

        /// <summary>
        /// Builds the cabin under a body and returns what drives it, or null for a car without one.
        /// </summary>
        /// <param name="folder">Where the meshes are kept, or null for a picture that throws them away.</param>
        internal static Cockpit Build(Transform body, in CarMeshBuilder.CarProfile profile, string folder)
        {
            Numbers numbers = Read(profile);
            if (numbers == null)
            {
                return null;
            }

            string file = CarModels.PathOf(profile);
            string name = profile.Name;
            Material cabin = Material("M_Cabin", "Horizon/Cabin");

            Mesh Take(Mesh mesh, string asset)
            {
                return folder != null ? HorizonAssetUtility.ReplaceAsset(mesh, $"{folder}/{asset}.asset") : mesh;
            }

            MeshRenderer Stand(Transform parent, string called, Mesh mesh, Material material)
            {
                var part = new GameObject(called);
                part.transform.SetParent(parent, false);
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer renderer = part.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;

                // The body round it throws the shadow already.
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                return renderer;
            }

            Mesh room = Take(CarModels.Convert(file, "Cockpit", $"CabinMesh_{name}", 1), $"CabinMesh_{name}");
            Transform root = Stand(body, "Cabin", room, cabin).transform;

            Transform wheel = Stand(root, "SteeringWheel",
                Take(CarModels.Convert(file, "Steering", $"SteeringMesh_{name}", 1), $"SteeringMesh_{name}"), cabin).transform;
            wheel.localPosition = At(numbers.wheel);
            wheel.localRotation = Quaternion.Euler(numbers.tilt, 0f, 0f);
            wheel.gameObject.AddComponent<SteeringWheel>();

            // Named for the car although all of them are alike: replacing one shared asset thirteen times took it
            // away from the twelve cars before.
            Mesh hand = Take(Hand($"DialHandMesh_{name}"), $"DialHandMesh_{name}");
            Transform speed = null, revs = null, fuel = null;
            float dialTilt = 0f;
            foreach (Dial dial in numbers.dials)
            {
                Transform needle = Stand(root, $"Hand_{dial.kind}", hand, cabin).transform;
                needle.localScale = Vector3.one * (dial.radius * 0.86f);
                needle.localPosition = At(dial.at)
                                       + Quaternion.Euler(dial.tilt, 0f, 0f) * Vector3.back * 0.006f;
                dialTilt = dial.tilt;
                speed = dial.kind == "speed" ? needle : speed;
                revs = dial.kind == "revs" ? needle : revs;
                fuel = dial.kind == "fuel" ? needle : fuel;
            }

            Mesh blade = Take(CarModels.Convert(file, "Wiper", $"WiperMesh_{name}", 1), $"WiperMesh_{name}");
            Vector3 foot = At(numbers.wipe.foot);
            Vector3 up = At(numbers.wipe.up);
            var wipers = new Transform[numbers.wipe.at.Length];
            for (int i = 0; i < wipers.Length; i++)
            {
                wipers[i] = Stand(root, $"Wiper_{i}", blade, cabin).transform;
                wipers[i].localPosition = foot + up * 0.02f + Vector3.right * numbers.wipe.at[i];
            }

            Mesh glass = Take(CarModels.Convert(file, "Screen", $"ScreenMesh_{name}", 1), $"ScreenMesh_{name}");
            MeshRenderer rain = Stand(root, "ScreenRain", glass, Material("M_ScreenRain", "Horizon/ScreenRain"));
            rain.receiveShadows = false;
            rain.enabled = false;

            Cockpit cockpit = body.gameObject.AddComponent<Cockpit>();
            var serialized = new SerializedObject(cockpit);
            serialized.FindProperty("speedHand").objectReferenceValue = speed;
            serialized.FindProperty("revHand").objectReferenceValue = revs;
            serialized.FindProperty("fuelHand").objectReferenceValue = fuel;
            serialized.FindProperty("dialTilt").floatValue = dialTilt;
            serialized.FindProperty("glassFoot").vector3Value = foot;
            serialized.FindProperty("glassUp").vector3Value = up;
            serialized.FindProperty("wiperLength").floatValue = numbers.wipe.length;
            serialized.FindProperty("rain").objectReferenceValue = rain;
            serialized.FindProperty("open").boolValue = numbers.open;
            SerializedProperty blades = serialized.FindProperty("wipers");
            blades.arraySize = wipers.Length;
            for (int i = 0; i < wipers.Length; i++)
            {
                blades.GetArrayElementAtIndex(i).objectReferenceValue = wipers[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            cockpit.Pose(0f, 0.08f, 1f, 0f);
            return cockpit;
        }

        /// <summary>The hand of a dial, one long and pointing up, facing back along z.</summary>
        private static Mesh Hand(string name)
        {
            var mesh = new Mesh { name = name };
            var vertices = new System.Collections.Generic.List<Vector3>
            {
                new Vector3(-0.045f, -0.20f, 0f), new Vector3(-0.014f, 1f, 0f),
                new Vector3(0.014f, 1f, 0f), new Vector3(0.045f, -0.20f, 0f),
            };
            var triangles = new System.Collections.Generic.List<int> { 0, 1, 2, 0, 2, 3 };

            const int Sides = 10;
            int hub = vertices.Count;
            for (int i = 0; i < Sides; i++)
            {
                float a = i * Mathf.PI * 2f / Sides;
                vertices.Add(new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0f) * 0.12f + Vector3.back * 0.03f);
            }

            for (int i = 1; i < Sides - 1; i++)
            {
                triangles.AddRange(new[] { hub, hub + i, hub + i + 1 });
            }

            var colours = new Color32[vertices.Count];
            for (int i = 0; i < colours.Length; i++)
            {
                colours[i] = i < hub ? new Color32(240, 78, 34, 0) : new Color32(22, 22, 24, 255);
            }

            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.colors32 = colours;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}

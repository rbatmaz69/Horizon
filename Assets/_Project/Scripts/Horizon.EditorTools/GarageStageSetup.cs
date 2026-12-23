using System.Collections.Generic;
using Horizon.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Horizon.EditorTools
{
    /// <summary>
    /// Builds the room the garage shows the car in: a floor that runs up into the wall behind it, and a turntable.
    ///
    /// <para>The shade under the car is in the turntable's own vertices. A studio floor with one hard sun shadow
    /// on it and nothing under the sills is a car hanging a hand's breadth over the ground.</para>
    /// </summary>
    internal static class GarageStageSetup
    {
        /// <summary>Under everything. The world's lowest ground is a harbour basin.</summary>
        private const float Depth = -4000f;

        private const float RoomRadius = 24f;
        private const float RoomHeight = 15f;
        private const float CoveRadius = 6f;
        private const float TableRadius = 3.9f;
        private const float TableHeight = 0.10f;
        private const int Sides = 144;

        internal static GarageStage Build(Transform parent, string meshFolder, string materialFolder)
        {
            Material material = HorizonAssetUtility.LoadOrCreateTintMaterial(
                materialFolder + "/M_Studio.mat", "M_Studio", 0.30f);

            var root = new GameObject("GarageStage");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(0f, Depth, 0f);

            Mesh room = HorizonAssetUtility.ReplaceAsset(BuildRoom(), meshFolder + "/GarageRoom.asset");
            Mesh table = HorizonAssetUtility.ReplaceAsset(BuildTable(), meshFolder + "/GarageTurntable.asset");
            Place(root.transform, "Room", room, material);
            Transform turntable = Place(root.transform, "Turntable", table, material);

            // The car stands on the table and not in it.
            var deck = new GameObject("Deck");
            deck.transform.SetParent(turntable, false);
            deck.transform.localPosition = new Vector3(0f, TableHeight, 0f);

            GarageStage stage = root.AddComponent<GarageStage>();
            stage.SetTurntable(turntable, deck.transform);
            EditorUtility.SetDirty(stage);
            root.SetActive(false);
            return stage;
        }

        private static Transform Place(Transform parent, string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return go.transform;
        }

        /// <summary>A profile swept round the middle: out along the floor, through the cove, up the wall.</summary>
        private static Mesh BuildRoom()
        {
            var profile = new List<Vector2>();
            foreach (float r in new[] { 0.01f, 2f, 4f, 6f, 8f, 10.5f, 13f, 15.5f })
            {
                profile.Add(new Vector2(r, 0f));
            }

            float cove = RoomRadius - CoveRadius;
            for (int i = 0; i <= 8; i++)
            {
                float a = i / 8f * Mathf.PI * 0.5f;
                profile.Add(new Vector2(cove + Mathf.Sin(a) * CoveRadius, CoveRadius - Mathf.Cos(a) * CoveRadius));
            }

            profile.Add(new Vector2(RoomRadius, 10f));
            profile.Add(new Vector2(RoomRadius, RoomHeight));

            return Sweep("GarageRoom", profile, (at, radius) =>
            {
                // Brightest where the car is and falling away in every direction, which is what puts the eye there.
                float far = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2f, 17f, radius));
                float up = Mathf.SmoothStep(0f, 1f, at.y / RoomHeight);
                Color floor = Color.Lerp(new Color(0.25f, 0.215f, 0.19f), new Color(0.115f, 0.098f, 0.09f), far);
                return Color.Lerp(floor, new Color(0.045f, 0.037f, 0.036f), up);
            });
        }

        private static Mesh BuildTable()
        {
            var profile = new List<Vector2>();
            for (int i = 0; i <= 14; i++)
            {
                profile.Add(new Vector2(Mathf.Max(0.01f, i / 14f * (TableRadius - 0.14f)), TableHeight));
            }

            profile.Add(new Vector2(TableRadius - 0.13f, TableHeight));
            profile.Add(new Vector2(TableRadius - 0.04f, TableHeight));
            profile.Add(new Vector2(TableRadius - 0.03f, TableHeight));
            profile.Add(new Vector2(TableRadius, TableHeight - 0.03f));
            profile.Add(new Vector2(TableRadius, 0f));

            return Sweep("GarageTurntable", profile, (at, radius) =>
            {
                if (radius > TableRadius - 0.135f && radius < TableRadius - 0.035f)
                {
                    return new Color(0.86f, 0.36f, 0.17f);
                }

                // Longer than it is wide, like what stands on it.
                float under = new Vector2(at.x / 1.25f, at.z / 2.75f).magnitude;
                float shade = Mathf.SmoothStep(0.20f, 1f, Mathf.InverseLerp(0.35f, 1.25f, under));
                return new Color(0.23f, 0.20f, 0.18f) * shade;
            });
        }

        private static Mesh Sweep(string name, List<Vector2> profile, System.Func<Vector3, float, Color> paint)
        {
            var vertices = new List<Vector3>();
            var colours = new List<Color32>();
            var away = new List<Vector2>();
            var triangles = new List<int>();

            for (int p = 0; p < profile.Count; p++)
            {
                for (int s = 0; s <= Sides; s++)
                {
                    float a = s / (float)Sides * Mathf.PI * 2f;
                    var at = new Vector3(Mathf.Sin(a) * profile[p].x, profile[p].y, Mathf.Cos(a) * profile[p].x);
                    Color colour = paint(at, profile[p].x);
                    colour.a = 1f;
                    vertices.Add(at);
                    colours.Add(colour);

                    // Not a plant, so nothing that stands aside for the near field.
                    away.Add(new Vector2(30000f, 30000f));

                    if (p == 0 || s == Sides)
                    {
                        continue;
                    }

                    int here = p * (Sides + 1) + s;
                    int before = here - (Sides + 1);
                    triangles.AddRange(new[] { before, here, here + 1, before, here + 1, before + 1 });
                }
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetColors(colours);
            mesh.SetUVs(0, away);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}

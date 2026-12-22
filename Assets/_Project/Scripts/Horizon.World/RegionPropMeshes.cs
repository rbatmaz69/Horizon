using System.Collections.Generic;
using UnityEngine;

namespace Horizon.World
{
    /// <summary>
    /// What tells one part of this world from the next at a glance: an alm, a vineyard, wind turbines, a
    /// gantry over the motorway, limestone needles, an olive grove, a chairlift, a grandstand.
    ///
    /// <para>Every one is drawn in a frame whose forward is the road, and asks the ground its height for each
    /// thing it stands down, so a group can be put on a hillside. Where they go is
    /// <c>PrototypeSetup.RegionProps</c>' business.</para>
    /// </summary>
    public static class RegionPropMeshes
    {
        // --- The pass.

        public static void Alm(PropSketch s, in PlantPlacement p, ref PlantRandom random)
        {
            PlantPlacement hut = s.Stand(p, -4.5f, -5f, random.Range(-0.3f, 0.3f), random.NextSeed());
            s.Box(hut, BuildingMeshes.StoneSubmesh, 0f, -3f, 0f, 5.4f, 3.05f, 4.9f);
            ChaletMeshes.AddChalet(s.Buffer, hut, 0.7f);
            s.Solidify(hut, 0f, 0f, 10f, 5f, 8.6f);

            PlantPlacement shed = s.Stand(p, 8f, -7f, random.Range(-0.5f, 0.1f), random.NextSeed());
            HayShed(s, shed);

            PlantPlacement trough = s.Stand(p, 3.5f, -0.5f, 0.3f, 1);
            s.Box(trough, BuildingMeshes.TimberPaleSubmesh, 0f, -0.2f, 0f, 1.5f, 0.75f, 0.4f);
            s.Box(trough, PropSketch.Sky, 0f, 0.5f, 0f, 1.38f, 0.07f, 0.3f);
            s.Box(trough, BuildingMeshes.TimberSubmesh, -1.2f, 0f, -0.5f, 0.09f, 1.35f, 0.09f);

            s.Fence(BuildingMeshes.TimberPaleSubmesh, p.ToWorld(-13f, 0f, 1f), p.ToWorld(-12f, 0f, 11f),
                p.ToWorld(12f, 0f, 11f), p.ToWorld(13.5f, 0f, -1f));

            for (int i = 0; i < 5; i++)
            {
                PlantPlacement cow = s.Stand(p, -9.5f + i * 4.6f + random.Range(-1f, 1f),
                    random.Range(3f, 8.5f), random.Range(-3f, 3f), random.NextSeed());
                Cow(s, cow, ref random);
            }
        }

        private static void HayShed(PropSketch s, in PlantPlacement p)
        {
            const int Boards = BuildingMeshes.TimberSubmesh;
            s.Box(p, BuildingMeshes.StoneSubmesh, 0f, -2.5f, 0f, 2.7f, 2.9f, 2.3f);
            int mark = s.Buffer.VertexCount;
            s.Box(p, Boards, 0f, 0.4f, 0f, 2.5f, 2.3f, 2.1f);
            Shade(s, mark, p, 2.7f, 0.6f);
            BuildingMeshes.AddGableRoof(s.Buffer, p, Boards, BuildingMeshes.TimberPaleSubmesh, 2.5f, 2.1f, 2.7f, 4f, 0.6f);
            s.Box(p, PropSketch.Black, 0f, 0.6f, 2.12f, 0.8f, 1.7f, 0.03f);
            s.Solidify(p, 0f, 0f, 5f, 3.5f, 4.2f);
        }

        private static void Cow(PropSketch s, in PlantPlacement p, ref PlantRandom random)
        {
            int hide = random.Chance(0.6f) ? PropSketch.Hide : PropSketch.White;
            int patch = hide == PropSketch.Hide ? PropSketch.White : PropSketch.Hide;
            for (int i = 0; i < 4; i++)
            {
                s.Box(p, hide, (i & 1) == 0 ? -0.24f : 0.24f, -0.1f, (i & 2) == 0 ? -0.72f : 0.72f, 0.09f, 0.85f, 0.09f);
            }

            s.Box(p, hide, 0f, 0.66f, 0f, 0.38f, 0.74f, 1.0f);
            s.Box(p, patch, 0f, 0.80f, -0.18f, 0.39f, 0.61f, 0.33f);

            // Half of them have their heads down in the grass.
            bool grazing = random.Chance(0.55f);
            float y = grazing ? 0.12f : 1.12f;
            s.Beam(hide, p.ToWorld(0f, 1.15f, 0.9f), p.ToWorld(0f, y + 0.25f, 1.25f), 0.17f);
            s.Box(p, hide, 0f, y, 1.42f, 0.17f, 0.34f, 0.28f);
            s.Box(p, PropSketch.Pink, 0f, y + 0.02f, 1.70f, 0.13f, 0.18f, 0.03f);
            s.Box(p, PropSketch.Marble, 0f, y + 0.34f, 1.30f, 0.30f, 0.05f, 0.04f);
        }

        public static void Chapel(PropSketch s, in PlantPlacement p, ref PlantRandom random)
        {
            // Turned a quarter, so the long side of the nave runs away from the road behind its tower.
            PlantPlacement nave = s.Stand(p, 0f, -4.2f, Mathf.PI * 0.5f, 3);
            nave = new PlantPlacement(p.ToWorld(0f, 0f, -4.2f), Vector3.up,
                Mathf.Atan2(nave.Forward.x, nave.Forward.z), 1f, 3);
            s.Box(p, BuildingMeshes.StoneSubmesh, 0f, -4f, -3f, 3.6f, 4.35f, 6.2f);
            int mark = s.Buffer.VertexCount;
            s.Box(nave, PropSketch.White, 0f, 0.3f, 0f, 4.4f, 3.7f, 2.9f);
            Shade(s, mark, nave, 4f, 0.7f);
            BuildingMeshes.AddGableRoof(s.Buffer, nave, PropSketch.White, BuildingMeshes.TimberSubmesh, 4.4f, 2.9f, 4f, 6.9f, 0.45f);

            mark = s.Buffer.VertexCount;
            s.Box(p, PropSketch.White, 0f, 0.3f, 1.4f, 1.35f, 7.0f, 1.35f);
            Shade(s, mark, p, 7.3f, 0.75f);
            s.Box(p, BuildingMeshes.TimberSubmesh, 0f, 7.3f, 1.4f, 1.6f, 0.22f, 1.6f);
            LandmarkMeshes.AddSpire(s.Buffer, p, BuildingMeshes.TimberSubmesh, 8, 1.6f, 7.5f, 13.2f, 0.4f, 0f, 1.4f);
            s.Beam(PropSketch.Yellow, p.ToWorld(0f, 13f, 1.4f), p.ToWorld(0f, 14.6f, 1.4f), 0.07f);
            s.Beam(PropSketch.Yellow, p.ToWorld(-0.45f, 14.1f, 1.4f), p.ToWorld(0.45f, 14.1f, 1.4f), 0.07f);

            s.Box(p, PropSketch.Black, 0f, 5.4f, 2.76f, 0.38f, 1.2f, 0.02f);
            s.Box(p, BuildingMeshes.TimberSubmesh, 0f, 0.35f, 2.77f, 0.6f, 2.1f, 0.04f);
            s.Box(p, BuildingMeshes.StoneSubmesh, 0f, -1.5f, 3.3f, 1.1f, 1.75f, 0.6f);
            for (int i = -1; i <= 1; i++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    BuildingMeshes.AddFramedWindow(s.Buffer, p, (-4.2f + i * 2.5f), 1.6f, 2.9f, 0.32f, 1.5f, side,
                        BuildingMeshes.StoneSubmesh, BuildingMeshes.WindowLitSubmesh);
                }
            }

            s.Solidify(p, 0f, -3.4f, 5.9f, 7f, 11.5f);
            s.Fence(BuildingMeshes.TimberPaleSubmesh, p.ToWorld(-7f, 0f, 5f), p.ToWorld(-1.6f, 0f, 5.5f));
            s.Fence(BuildingMeshes.TimberPaleSubmesh, p.ToWorld(1.6f, 0f, 5.5f), p.ToWorld(7f, 0f, 5f));
        }

        /// <summary>The rock a waterfall comes over, its basin and a footbridge in front of it.</summary>
        public static void FallRocks(PropSketch s, in PlantPlacement p, ref PlantRandom random)
        {
            for (int i = 0; i < 9; i++)
            {
                float x = (i - 4f) * 3.3f;
                bool middle = Mathf.Abs(i - 4) == 0;
                float height = middle ? 10f : 10.6f + random.Range(0.5f, 4.5f) - Mathf.Abs(i - 4) * 1.1f;
                s.Pillar(p, i % 3 == 0 ? BuildingMeshes.StoneSubmesh : PropSketch.DarkRock,
                    x + random.Range(-0.4f, 0.4f), middle ? -3.2f : -1.4f - Mathf.Abs(i - 4) * 0.5f,
                    middle ? 3f : random.Range(2.3f, 3.1f), height, ref random);
            }

            for (int i = 0; i < 15; i++)
            {
                float angle = Mathf.Lerp(-0.35f, Mathf.PI + 0.35f, i / 14f);
                float size = random.Range(0.55f, 1.15f);
                Vector3 at = p.ToWorld(Mathf.Cos(angle) * 6.3f, 0.15f, 5f + Mathf.Sin(angle) * 4.6f);
                s.Blob(i % 4 == 0 ? BuildingMeshes.StoneSubmesh : PropSketch.DarkRock, at, size, size * 0.75f, ref random);
            }

            // A log bridge over what runs out of the basin.
            Vector3 left = s.Ground(p.ToWorld(-3.4f, 0f, 11.5f)) + Vector3.up * 0.5f;
            Vector3 right = s.Ground(p.ToWorld(3.4f, 0f, 11.5f)) + Vector3.up * 0.5f;
            for (int i = 0; i < 12; i++)
            {
                Vector3 at = Vector3.Lerp(left, right, (i + 0.5f) / 12f);
                s.Beam(BuildingMeshes.TimberPaleSubmesh, at - p.Forward * 0.9f, at + p.Forward * 0.9f, 0.2f);
            }

            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 off = p.Forward * (0.85f * side);
                s.Beam(BuildingMeshes.TimberSubmesh, left + off + Vector3.up * 1.1f, right + off + Vector3.up * 1.1f, 0.06f);
                for (int i = 0; i <= 3; i++)
                {
                    Vector3 at = Vector3.Lerp(left, right, i / 3f) + off;
                    s.Beam(BuildingMeshes.TimberSubmesh, at - Vector3.up * 0.8f, at + Vector3.up * 1.1f, 0.07f);
                }
            }

            s.Solidify(p, 0f, -2f, 27f, 9f, 5f);
        }

        /// <summary>
        /// The water: over the lip, down the face, and the basin it lands in. uv.y runs down the fall in
        /// metres; the red channel is how fast it moves and the green how white it is.
        /// </summary>
        public static Mesh FallWater(in PlantPlacement p, string name)
        {
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var colours = new List<Color32>();
            var triangles = new List<int>();

            // Down the profile: back over the shelf, out over the lip, and falling clear of the rock.
            var profile = new[]
            {
                new Vector2(-7f, 10.5f), new Vector2(-1.0f, 10.3f), new Vector2(0.2f, 9.9f), new Vector2(0.8f, 8.9f),
                new Vector2(1.3f, 6.5f), new Vector2(1.8f, 3.4f), new Vector2(2.2f, 0.1f),
            };
            const int Across = 6;
            float run = 0f;
            for (int row = 0; row < profile.Length; row++)
            {
                run += row == 0 ? 0f : (profile[row] - profile[row - 1]).magnitude;
                float half = Mathf.Lerp(1.3f, 2.1f, row / (profile.Length - 1f));
                for (int i = 0; i <= Across; i++)
                {
                    float t = i / (float)Across * 2f - 1f;
                    float bulge = (1f - t * t) * 0.35f;
                    points.Add(p.ToWorld(t * half, profile[row].y, profile[row].x + bulge));
                    normals.Add((p.Forward + p.Right * (t * 0.5f) + Vector3.up * 0.4f).normalized);
                    uvs.Add(new Vector2(t * half, run));
                    colours.Add(new Color32(255, (byte)(row < 2 ? 90 : 200), 0, 255));
                }
            }

            for (int row = 0; row + 1 < profile.Length; row++)
            {
                for (int i = 0; i < Across; i++)
                {
                    int a = row * (Across + 1) + i;
                    int b = a + Across + 1;
                    triangles.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b });
                }
            }

            // The basin, white where the water lands.
            const int Sides = 18;
            int centre = points.Count;
            void Add(Vector3 at, byte white)
            {
                points.Add(at);
                normals.Add(Vector3.up);
                uvs.Add(new Vector2(at.x, at.z));
                colours.Add(new Color32(0, white, 255, 255));
            }

            Add(p.ToWorld(0f, 0.32f, 2.6f), 255);
            for (int ring = 0; ring < 2; ring++)
            {
                for (int i = 0; i < Sides; i++)
                {
                    float angle = i * Mathf.PI * 2f / Sides;
                    float x = Mathf.Cos(angle) * (ring == 0 ? 2.9f : 6.4f);
                    float z = ring == 0 ? 2.8f + Mathf.Sin(angle) * 1.6f : 4.6f + Mathf.Sin(angle) * 5f;
                    Add(p.ToWorld(x, 0.32f, z), (byte)(ring == 0 ? 150 : 25));
                }
            }

            for (int i = 0; i < Sides; i++)
            {
                int n = (i + 1) % Sides;
                int a = centre + 1 + i;
                int b = centre + 1 + n;
                triangles.AddRange(new[] { centre, b, a, a, b, a + Sides, b, b + Sides, a + Sides });
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colours);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        // --- The Ebental and the Stadtfeld.

        /// <summary>
        /// Rows of vines up and down whatever the ground does, turned to autumn row by row.
        /// </summary>
        public static void Vineyard(PropSketch s, in PlantPlacement p, float halfAcross, float depth,
            ref PlantRandom random)
        {
            const float Spacing = 2.7f;
            const float Step = 3f;
            int rows = Mathf.FloorToInt(halfAcross * 2f / Spacing);
            int steps = Mathf.FloorToInt(depth / Step);

            for (int row = 0; row <= rows; row++)
            {
                float x = -halfAcross + row * Spacing;
                var feet = new Vector3[steps + 1];
                var tops = new float[steps + 1];
                for (int i = 0; i <= steps; i++)
                {
                    feet[i] = s.Ground(p.ToWorld(x, 0f, -i * Step));
                    tops[i] = random.Range(1.45f, 1.85f);
                    if (i % 2 == 0)
                    {
                        s.Beam(BuildingMeshes.TimberPaleSubmesh, feet[i] - Vector3.up * 0.3f,
                            feet[i] + Vector3.up * 1.95f, 0.05f);
                    }
                }

                bool golden = random.Chance(0.62f);
                for (int i = 0; i < steps; i++)
                {
                    if (random.Chance(0.05f))
                    {
                        continue;
                    }

                    int slot = golden != random.Chance(0.2f) ? PropSketch.VineGold
                        : random.Chance(0.25f) ? PropSketch.Red : PropSketch.VineGreen;
                    int mark = s.Buffer.VertexCount;
                    Vector3 side = p.Right * random.Range(0.36f, 0.5f);
                    Vector3 a = feet[i] + Vector3.up * 0.55f;
                    Vector3 b = feet[i + 1] + Vector3.up * 0.55f;
                    Vector3 at = feet[i] + Vector3.up * tops[i];
                    Vector3 bt = feet[i + 1] + Vector3.up * tops[i + 1];
                    s.Buffer.AddQuadFacing(slot, a + side, b + side, bt + side * 0.5f, at + side * 0.5f, side);
                    s.Buffer.AddQuadFacing(slot, a - side, b - side, bt - side * 0.5f, at - side * 0.5f, -side);
                    s.Buffer.AddQuadFacing(slot, at + side * 0.5f, bt + side * 0.5f, bt - side * 0.5f, at - side * 0.5f, Vector3.up);
                    s.Buffer.AddQuadFacing(slot, a + side, a - side, at - side * 0.5f, at + side * 0.5f, p.Forward);
                    float low = Mathf.Min(a.y, b.y);
                    s.Buffer.Occlude(mark, (v, n) => Mathf.Lerp(0.5f, 1f, (v.y - low) / 1.2f));
                }
            }

            // The press house at the corner of it.
            PlantPlacement press = s.Stand(p, halfAcross + 5f, -4f, -0.2f, random.NextSeed());
            s.Box(press, BuildingMeshes.StoneSubmesh, 0f, -2f, 0f, 2.9f, 5f, 2.5f);
            BuildingMeshes.AddGableRoof(s.Buffer, press, BuildingMeshes.StoneSubmesh, BuildingMeshes.RoofSubmesh(0), 2.9f, 2.5f, 3f, 4.9f, 0.45f);
            s.Box(press, BuildingMeshes.TimberSubmesh, 0f, 0f, 2.52f, 0.75f, 2f, 0.04f);
            s.Solidify(press, 0f, 0f, 5.8f, 4f, 5f);
            for (int i = 0; i < 3; i++)
            {
                Vector3 at = press.ToWorld(-4f - i * 1.1f, 0.5f, 1.2f);
                s.Beam(BuildingMeshes.TimberPaleSubmesh, at - press.Forward * 0.55f, at + press.Forward * 0.55f, 0.42f);
            }
        }

        public static void Farm(PropSketch s, in PlantPlacement p, ref PlantRandom random)
        {
            PlantPlacement house = s.Stand(p, -11f, -3f, 0.15f, random.NextSeed());
            s.Box(house, BuildingMeshes.StoneSubmesh, 0f, -2.5f, 0f, 5.2f, 2.6f, 4.6f);
            ChaletMeshes.AddChalet(s.Buffer, house, 0.7f);
            s.Solidify(house, 0f, 0f, 10f, 5f, 8.6f);

            PlantPlacement barn = s.Stand(p, 5.5f, -9f, 0f, random.NextSeed());
            s.Box(barn, BuildingMeshes.StoneSubmesh, 0f, -2.5f, 0f, 7f, 2.6f, 5f);
            MillMeshes.AddBarn(s.Buffer, barn);
            s.Solidify(barn, 0f, 0f, 14f, 6f, 10f);

            PlantPlacement silo = s.Stand(p, 15.5f, -8.5f, 0f, 1);
            s.Drum(silo, PropSketch.Steel, 10, 0f, 0f, 1.9f, 1.9f, -1f, 9f);
            LandmarkMeshes.AddDome(s.Buffer, silo, PropSketch.Red, 10, 1.95f, 9f, 10.4f);
            for (int i = 1; i < 5; i++)
            {
                s.Drum(silo, PropSketch.Concrete, 10, 0f, 0f, 1.98f, 1.98f, i * 1.8f, i * 1.8f + 0.12f);
            }

            s.Solidify(silo, 0f, 0f, 3.6f, 9f, 3.6f);

            // Round bales, stacked three on two by the barn.
            for (int i = 0; i < 5; i++)
            {
                PlantPlacement stack = s.Stand(p, 5.5f, -0.5f, 0f, 1);
                float x = i < 3 ? (i - 1) * 1.5f : (i - 3.5f) * 1.5f;
                Vector3 at = stack.ToWorld(x, i < 3 ? 0.7f : 1.95f, 0f);
                Bale(s, at, stack.Forward, stack.Right);
            }

            // A cart in the yard.
            PlantPlacement cart = s.Stand(p, -2.5f, 3f, 0.9f, 1);
            s.Box(cart, BuildingMeshes.TimberPaleSubmesh, 0f, 0.8f, 0f, 0.9f, 0.55f, 1.7f);
            for (int side = -1; side <= 1; side += 2)
            {
                Bale(s, cart.ToWorld(side * 1.05f, 0.55f, -0.6f), cart.Right * 0.12f, cart.Forward * 0.8f);
            }

            s.Fence(BuildingMeshes.TimberPaleSubmesh, p.ToWorld(-19f, 0f, 5f), p.ToWorld(-5f, 0f, 7f));
            s.Fence(BuildingMeshes.TimberPaleSubmesh, p.ToWorld(1f, 0f, 7f), p.ToWorld(18f, 0f, 5f));
        }

        private static void Bale(PropSketch s, Vector3 at, Vector3 axis, Vector3 side)
        {
            const int Sides = 9;
            Vector3 up = Vector3.up * side.magnitude;
            axis *= 0.6f;
            for (int i = 0; i < Sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / Sides;
                float a1 = (i + 1) * Mathf.PI * 2f / Sides;
                Vector3 r0 = (side * Mathf.Cos(a0) + up * Mathf.Sin(a0)) * 0.7f;
                Vector3 r1 = (side * Mathf.Cos(a1) + up * Mathf.Sin(a1)) * 0.7f;
                s.Buffer.AddQuadFacing(PropSketch.Yellow, at + r0 - axis, at + r1 - axis, at + r1 + axis, at + r0 + axis, r0 + r1);
                s.Buffer.AddTriangleFacing(PropSketch.VineGold, at + r0 + axis, at + r1 + axis, at + axis, axis);
                s.Buffer.AddTriangleFacing(PropSketch.VineGold, at + r0 - axis, at + r1 - axis, at - axis, -axis);
            }
        }

        public const float TurbineHub = 46f;

        public static void Turbine(PropSketch s, in PlantPlacement p)
        {
            s.Drum(p, PropSketch.Concrete, 12, 0f, 0f, 3.2f, 3f, -3f, 0.35f);
            s.Drum(p, PropSketch.White, 12, 0f, 0f, 1.75f, 1.0f, 0.3f, TurbineHub - 1.2f);
            s.Box(p, PropSketch.White, 0f, TurbineHub - 1.3f, -1.1f, 1.25f, 2.6f, 3.3f);
            s.Box(p, PropSketch.Red, 0f, TurbineHub - 1.3f, -4f, 1.28f, 2.63f, 0.45f);
            s.Box(p, PropSketch.Black, 0f, 0.4f, 1.72f, 0.5f, 2f, 0.05f);
            s.Solidify(p, 0f, 0f, 3.2f, 8f, 3.2f);
        }

        /// <summary>Three blades and a hub about the origin, turning about z.</summary>
        public static Mesh TurbineRotor(string name)
        {
            var s = new PropSketch((x, z) => Vector3.zero);
            var frame = new PlantPlacement(Vector3.zero, Vector3.up, 0f, 1f, 1);
            for (int blade = 0; blade < 3; blade++)
            {
                float angle = blade * Mathf.PI * 2f / 3f;
                Vector3 along = new Vector3(Mathf.Sin(angle), Mathf.Cos(angle), 0f);
                Vector3 across = new Vector3(Mathf.Cos(angle), -Mathf.Sin(angle), 0f);
                Blade(0.5f, 0.45f, 0.45f, 5f, 1.15f, 0.7f, PropSketch.White);
                Blade(5f, 1.15f, 0.7f, 19f, 0.55f, 0.35f, PropSketch.White);
                Blade(19f, 0.55f, 0.35f, 22f, 0.16f, 0.1f, PropSketch.Red);

                void Blade(float from, float lead0, float trail0, float to, float lead1, float trail1, int slot)
                {
                    Vector3 a0 = along * from - across * trail0 * 0.4f + Vector3.forward * 0.22f;
                    Vector3 b0 = along * from + across * lead0 - Vector3.forward * 0.1f;
                    Vector3 a1 = along * to - across * trail1 * 0.4f + Vector3.forward * 0.12f;
                    Vector3 b1 = along * to + across * lead1 - Vector3.forward * 0.05f;
                    s.Buffer.AddQuadFacing(slot, a0, b0, b1, a1, Vector3.forward);
                    s.Buffer.AddQuadFacing(slot, a0, b0, b1, a1, -Vector3.forward);
                }
            }

            s.Box(frame, PropSketch.White, 0f, -0.8f, 0f, 0.8f, 1.6f, 0.9f);
            s.Buffer.MergeTinted(PropSketch.Tints());
            return s.Buffer.ToMesh(name, new List<int>());
        }

        // --- The motorway.

        /// <summary>
        /// A gantry over both carriageways. The frame's forward is the way the median runs; traffic going that
        /// way is on the right and reads the near face of the boards on that side.
        /// </summary>
        public static void Gantry(PropSketch s, in PlantPlacement p, float carriageway, float outerHalf, int kind)
        {
            const float Clear = 6.4f;
            float far = carriageway + outerHalf + 1.3f;
            for (int leg = -1; leg <= 1; leg++)
            {
                float x = leg * far;
                s.Box(p, PropSketch.Concrete, x, -1.5f, 0f, 0.55f, 2.2f, 0.55f);
                s.Box(p, PropSketch.Steel, x, 0.5f, 0f, 0.24f, Clear + 1.7f, 0.24f);
                s.Solidify(p, x, 0f, 1.1f, 7f, 1.1f);
            }

            for (int row = 0; row < 2; row++)
            {
                for (int z = -1; z <= 1; z += 2)
                {
                    float y = Clear + 0.3f + row * 1.5f;
                    s.Beam(PropSketch.Steel, p.ToWorld(-far, y, z * 0.4f), p.ToWorld(far, y, z * 0.4f), 0.10f);
                }
            }

            int bays = Mathf.RoundToInt(far * 2f / 2.4f);
            for (int i = 0; i < bays; i++)
            {
                float x0 = Mathf.Lerp(-far, far, i / (float)bays);
                float x1 = Mathf.Lerp(-far, far, (i + 1f) / bays);
                for (int z = -1; z <= 1; z += 2)
                {
                    bool rising = i % 2 == 0;
                    s.Beam(PropSketch.Steel, p.ToWorld(x0, Clear + (rising ? 0.3f : 1.8f), z * 0.4f),
                        p.ToWorld(x1, Clear + (rising ? 1.8f : 0.3f), z * 0.4f), 0.055f);
                }
            }

            for (int side = -1; side <= 1; side += 2)
            {
                // A driver on the right comes from behind the frame and sees -z; right is right for him.
                for (int board = 0; board < 2; board++)
                {
                    float x = side * (carriageway + (board == 0 ? -3.4f : 3.6f));
                    Board(s, p, x, Clear - 0.1f, -side, board == 0 ? 2.7f : 3.1f,
                        board == 0 ? 0 : 1 + (kind + (side > 0 ? 0 : 1)) % 3);
                }
            }
        }

        private static void Board(PropSketch s, in PlantPlacement place, float x, float y, int face, float half, int sign)
        {
            PlantPlacement p = place;
            const float Tall = 3.1f;
            float z = face * 0.62f;
            s.Box(p, PropSketch.Black, x, y, z - face * 0.06f, half + 0.02f, Tall, 0.05f);
            Panel(PropSketch.White, -half, 0f, half, Tall, 0.02f);
            Panel(PropSketch.SignBlue, -half + 0.1f, 0.1f, half - 0.1f, Tall - 0.1f, 0.035f);

            switch (sign)
            {
                case 0: // straight on, one arrow to a lane
                    Arrow(-1.25f, 0.6f, 0f, 1f);
                    Arrow(1.25f, 0.6f, 0f, 1f);
                    break;
                case 1: // a town
                    Panel(PropSketch.White, -2.4f, 0.8f, -1.7f, 1.9f, 0.05f);
                    Panel(PropSketch.White, -1.6f, 0.8f, -1.0f, 2.5f, 0.05f);
                    Panel(PropSketch.White, -0.9f, 0.8f, -0.1f, 1.6f, 0.05f);
                    Arrow(1.5f, 0.6f, 0.7f, 0.9f);
                    break;
                case 2: // mountains
                    Peak(-2.5f, -0.9f, 2.4f);
                    Peak(-1.5f, 0.1f, 1.9f);
                    Arrow(1.5f, 0.6f, 0.7f, 0.9f);
                    break;
                default: // the sea
                    for (int i = 0; i < 3; i++)
                    {
                        for (int k = 0; k < 4; k++)
                        {
                            float w = -2.4f + k * 0.62f;
                            Slant(w, 0.9f + i * 0.5f, w + 0.31f, 1.15f + i * 0.5f);
                            Slant(w + 0.31f, 1.15f + i * 0.5f, w + 0.62f, 0.9f + i * 0.5f);
                        }
                    }

                    Arrow(1.5f, 0.6f, 0.7f, 0.9f);
                    break;
            }

            // Measured to the reader's own right, so a picture is not a mirror image on one of the two sides.
            Vector3 On(float a, float b, float proud) => p.ToWorld(x - face * a, y + b, z + face * proud);

            void Panel(int slot, float x0, float y0, float x1, float y1, float proud) =>
                s.Buffer.AddQuadFacing(slot, On(x0, y0, proud), On(x1, y0, proud), On(x1, y1, proud),
                    On(x0, y1, proud), p.Forward * face);

            void Peak(float x0, float x1, float top) =>
                s.Buffer.AddTriangleFacing(PropSketch.White, On(x0, 0.8f, 0.05f), On(x1, 0.8f, 0.05f),
                    On((x0 + x1) * 0.5f, top, 0.05f), p.Forward * face);

            void Slant(float x0, float y0, float x1, float y1) =>
                s.Buffer.AddQuadFacing(PropSketch.White, On(x0, y0, 0.05f), On(x1, y1, 0.05f), On(x1, y1 + 0.16f, 0.05f),
                    On(x0, y0 + 0.16f, 0.05f), p.Forward * face);

            void Arrow(float at, float foot, float lean, float size)
            {
                Vector2 along = new Vector2(Mathf.Sin(lean), Mathf.Cos(lean)) * size;
                Vector2 across = new Vector2(along.y, -along.x);
                var from = new Vector2(at - along.x, foot);
                Vector3 V(float u, float v)
                {
                    Vector2 q = from + along * u + across * v;
                    return On(q.x, q.y, 0.05f);
                }

                s.Buffer.AddQuadFacing(PropSketch.White, V(0f, -0.14f), V(0f, 0.14f), V(1.15f, 0.14f), V(1.15f, -0.14f), p.Forward * face);
                s.Buffer.AddTriangleFacing(PropSketch.White, V(1.1f, -0.52f), V(1.1f, 0.52f), V(2f, 0f), p.Forward * face);
            }
        }

        /// <summary>One bay of a noise barrier: a post and the panel to the next one.</summary>
        public static void BarrierBay(PropSketch s, Vector3 from, Vector3 to, Vector3 toRoad, int bay)
        {
            const float Tall = 3.4f;
            Vector3 up = Vector3.up;
            Vector3 along = (to - from).normalized;
            s.Buffer.AddBox(PropSketch.Concrete, from - up * 0.8f, along, toRoad, 0.17f, 0.2f, Tall + 1f);
            Vector3 middle = (from + to) * 0.5f;
            float half = (to - from).magnitude * 0.5f - 0.17f;
            int lower = bay % 9 < 3 ? PropSketch.Teal : PropSketch.OliveDark;
            s.Buffer.AddBox(PropSketch.Concrete, middle - up * 0.8f, along, toRoad, half, 0.1f, 1.3f);
            for (int plank = 0; plank < 3; plank++)
            {
                int mark = s.Buffer.VertexCount;
                s.Buffer.AddBox(lower, middle + up * (0.5f + plank * 0.72f), along, toRoad, half, 0.08f, 0.68f);
                s.Buffer.Occlude(mark, plank == 1 ? 0.86f : 1f);
            }

            s.Buffer.AddBox(PropSketch.Sky, middle + up * 2.66f, along, toRoad, half, 0.03f, 0.70f);
            s.Buffer.AddBox(PropSketch.Steel, middle + up * 3.36f, along, toRoad, half, 0.07f, 0.08f);
        }

        // --- The coasts.

        public static void BoatShed(PropSketch s, in PlantPlacement p, ref PlantRandom random)
        {
            var paints = new[] { PropSketch.Red, PropSketch.Teal, PropSketch.Yellow, PropSketch.Sky };
            for (int i = 0; i < 4; i++)
            {
                PlantPlacement hut = s.Stand(p, (i - 1.5f) * 4.3f, -3f, random.Range(-0.06f, 0.06f), 1);
                s.Box(hut, BuildingMeshes.TimberSubmesh, 0f, -2f, 0f, 1.65f, 2.3f, 1.9f);
                for (int board = 0; board < 6; board++)
                {
                    s.Box(hut, board % 2 == 0 ? PropSketch.White : paints[i], -1.25f + board * 0.5f, 0.3f, 0f, 0.25f, 2.2f, 1.6f);
                }

                PlantPlacement roof = new PlantPlacement(hut.Position, Vector3.up,
                    Mathf.Atan2(hut.Forward.x, hut.Forward.z) + Mathf.PI * 0.5f, 1f, 1);
                BuildingMeshes.AddGableRoof(s.Buffer, roof, paints[i], BuildingMeshes.TimberPaleSubmesh, 1.6f, 1.5f, 2.5f, 3.7f, 0.3f);
                s.Box(hut, BuildingMeshes.TimberSubmesh, 0f, 0.3f, 1.62f, 0.42f, 1.8f, 0.03f);
                s.Solidify(hut, 0f, 0f, 3.2f, 3f, 3.2f);
            }

            for (int i = 0; i < 3; i++)
            {
                PlantPlacement boat = s.Stand(p, -6f + i * 5.5f, 3.2f, random.Range(-0.5f, 0.5f) + 1.4f, 1);
                Hull(s, boat, paints[(i + 1) % 4], 2.1f, 0.75f, 0.75f, 0.05f);
                s.Box(boat, BuildingMeshes.TimberPaleSubmesh, 0f, 0.6f, 0f, 0.68f, 0.06f, 0.16f);
            }

            // Nets drying between poles.
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = s.Ground(p.ToWorld(9.5f, 0f, -3f + i * 2.4f));
                s.Beam(BuildingMeshes.TimberPaleSubmesh, a - Vector3.up * 0.3f, a + Vector3.up * 2.2f, 0.06f);
                if (i < 3)
                {
                    Vector3 b = s.Ground(p.ToWorld(9.5f, 0f, -0.6f + i * 2.4f));
                    Vector3 dip = (a + b) * 0.5f + Vector3.up * 1.6f;
                    for (int face = -1; face <= 1; face += 2)
                    {
                        s.Buffer.AddQuadFacing(PropSketch.Teal, a + Vector3.up * 2.1f, dip, dip - Vector3.up, a + Vector3.up * 0.7f, p.Right * face);
                        s.Buffer.AddQuadFacing(PropSketch.Teal, dip, b + Vector3.up * 2.1f, b + Vector3.up * 0.7f, dip - Vector3.up, p.Right * face);
                    }
                }
            }
        }

        /// <summary>A hull along z: pointed at the front, square behind, wider at the rail than the keel.</summary>
        private static void Hull(PropSketch s, in PlantPlacement place, int slot, float half, float beam, float tall, float low)
        {
            PlantPlacement p = place;
            var z = new[] { -1f, -0.35f, 0.4f, 1f };
            var wide = new[] { 0.78f, 1f, 0.82f, 0.02f };
            var rise = new[] { 1.05f, 1f, 1.08f, 1.4f };
            for (int i = 0; i < 3; i++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 k0 = p.ToWorld(side * beam * wide[i] * 0.55f, low, z[i] * half * 0.92f);
                    Vector3 k1 = p.ToWorld(side * beam * wide[i + 1] * 0.55f, low, z[i + 1] * half * 0.92f);
                    Vector3 r0 = p.ToWorld(side * beam * wide[i], low + tall * rise[i], z[i] * half);
                    Vector3 r1 = p.ToWorld(side * beam * wide[i + 1], low + tall * rise[i + 1], z[i + 1] * half);
                    s.Buffer.AddQuadFacing(slot, k0, k1, Vector3.Lerp(k1, r1, 0.72f), Vector3.Lerp(k0, r0, 0.72f), p.Right * side);
                    s.Buffer.AddQuadFacing(PropSketch.White, Vector3.Lerp(k0, r0, 0.72f), Vector3.Lerp(k1, r1, 0.72f), r1, r0, p.Right * side);
                }

                Vector3 d0 = p.ToWorld(beam * wide[i] * 0.94f, low + tall * rise[i] * 0.86f, z[i] * half);
                Vector3 d1 = p.ToWorld(-beam * wide[i] * 0.94f, low + tall * rise[i] * 0.86f, z[i] * half);
                Vector3 d2 = p.ToWorld(-beam * wide[i + 1] * 0.94f, low + tall * rise[i + 1] * 0.86f, z[i + 1] * half);
                Vector3 d3 = p.ToWorld(beam * wide[i + 1] * 0.94f, low + tall * rise[i + 1] * 0.86f, z[i + 1] * half);
                s.Buffer.AddQuadFacing(BuildingMeshes.TimberPaleSubmesh, d0, d1, d2, d3, Vector3.up);
            }

            s.Buffer.AddQuadFacing(slot, p.ToWorld(-beam * 0.43f, low, -half * 0.92f), p.ToWorld(beam * 0.43f, low, -half * 0.92f),
                p.ToWorld(beam * 0.78f, low + tall * 1.05f, -half), p.ToWorld(-beam * 0.78f, low + tall * 1.05f, -half), -p.Forward);
        }

        public enum Boat
        {
            Sail,
            Ferry,
            Fishing,
        }

        /// <summary>A boat about its own waterline, bow along z.</summary>
        public static Mesh BoatMesh(Boat boat, string name)
        {
            var s = new PropSketch((x, z) => new Vector3(x, 0f, z));
            var p = new PlantPlacement(Vector3.zero, Vector3.up, 0f, 1f, 1);
            switch (boat)
            {
                case Boat.Sail:
                    Hull(s, p, PropSketch.Teal, 4.6f, 1.5f, 1.5f, -0.5f);
                    s.Box(p, PropSketch.White, 0f, 0.7f, -0.4f, 0.85f, 0.6f, 1.6f);
                    s.Beam(PropSketch.White, new Vector3(0f, 0.6f, 0.6f), new Vector3(0f, 12f, 0.6f), 0.08f);
                    s.Beam(PropSketch.White, new Vector3(0f, 1.9f, 0.6f), new Vector3(0.7f, 1.9f, -3.9f), 0.06f);
                    for (int face = -1; face <= 1; face += 2)
                    {
                        s.Buffer.AddQuadFacing(PropSketch.White, new Vector3(0f, 2f, 0.5f), new Vector3(0.7f, 2f, -3.8f),
                            new Vector3(0.55f, 6.5f, -2.3f), new Vector3(0f, 6.5f, 0.5f), Vector3.right * face);
                        s.Buffer.AddTriangleFacing(PropSketch.White, new Vector3(0f, 6.5f, 0.5f), new Vector3(0.55f, 6.5f, -2.3f),
                            new Vector3(0f, 11.6f, 0.5f), Vector3.right * face);
                        s.Buffer.AddTriangleFacing(PropSketch.Red, new Vector3(0f, 1.4f, 4.5f), new Vector3(0.5f, 1.7f, 0.9f),
                            new Vector3(0f, 9.6f, 0.7f), Vector3.right * face);
                    }

                    break;

                case Boat.Ferry:
                    Hull(s, p, PropSketch.Black, 21f, 5f, 4f, -1.2f);
                    s.Box(p, PropSketch.White, 0f, 2.6f, -1.5f, 4.5f, 2.6f, 15f);
                    s.Box(p, PropSketch.White, 0f, 5.3f, -2f, 4.1f, 2.4f, 12f);
                    s.Box(p, PropSketch.White, 0f, 7.8f, 5.5f, 2.6f, 2.2f, 2.6f);
                    for (int i = 0; i < 11; i++)
                    {
                        s.Box(p, i % 4 == 0 ? BuildingMeshes.WindowDarkSubmesh : BuildingMeshes.WindowLitSubmesh,
                            0f, 3.3f, -14.2f + i * 2.5f, 4.55f, 1.1f, 0.75f);
                        if (i < 9)
                        {
                            s.Box(p, BuildingMeshes.WindowLitSubmesh, 0f, 6f, -12.4f + i * 2.5f, 4.15f, 1f, 0.75f);
                        }
                    }

                    s.Box(p, BuildingMeshes.WindowDarkSubmesh, 0f, 8.5f, 5.6f, 2.65f, 0.9f, 2.65f);
                    s.Drum(p, PropSketch.Yellow, 10, 0f, -4f, 1.3f, 1.15f, 7.7f, 11.4f);
                    s.Drum(p, PropSketch.Black, 10, 0f, -4f, 1.2f, 1.15f, 11.4f, 12.2f);
                    s.Beam(PropSketch.White, new Vector3(0f, 10f, 6f), new Vector3(0f, 14f, 5.6f), 0.09f);
                    s.Box(p, PropSketch.Red, 0f, 2.5f, -1.5f, 4.56f, 0.18f, 15.05f);
                    break;

                default:
                    Hull(s, p, PropSketch.Sky, 4.4f, 1.6f, 1.7f, -0.5f);
                    s.Box(p, PropSketch.White, 0f, 0.8f, -1.8f, 0.85f, 1.9f, 1.0f);
                    s.Box(p, BuildingMeshes.WindowLitSubmesh, 0f, 1.7f, -1.8f, 0.88f, 0.6f, 0.75f);
                    s.Box(p, PropSketch.Red, 0f, 2.7f, -1.7f, 1.05f, 0.12f, 1.25f);
                    s.Beam(BuildingMeshes.TimberPaleSubmesh, new Vector3(0f, 0.8f, 0.6f), new Vector3(0f, 5f, 0.6f), 0.07f);
                    s.Beam(BuildingMeshes.TimberPaleSubmesh, new Vector3(0f, 1.6f, 0.6f), new Vector3(0f, 4.2f, 3.2f), 0.05f);
                    break;
            }

            // Lit glass on a boat stays dark glass: a hull that moves is not worth a slot of its own.
            Color?[] tints = PropSketch.Tints();
            tints[BuildingMeshes.WindowLitSubmesh] = new Color(0.10f, 0.13f, 0.16f);
            s.Buffer.MergeTinted(tints);
            return s.Buffer.ToMesh(name, new List<int>());
        }

        // --- The Kalkgrat.

        public static void Needles(PropSketch s, in PlantPlacement p, int count, float tallest, ref PlantRandom random)
        {
            for (int i = 0; i < count; i++)
            {
                float x = (i - (count - 1) * 0.5f) * 4.6f + random.Range(-1f, 1f);
                PlantPlacement at = s.Stand(p, x, random.Range(-4f, 2f), random.Range(0f, 3f), 1);
                float height = tallest * (i == count / 2 ? 1f : random.Range(0.35f, 0.8f));
                s.Pillar(at, PropSketch.PaleRock, 0f, 0f, random.Range(1.4f, 2.4f) + height * 0.06f, height, ref random);
                s.Solidify(at, 0f, 0f, 2.8f, height, 2.8f);
            }

            for (int i = 0; i < count * 2; i++)
            {
                Vector3 at = s.Ground(p.ToWorld(random.Range(-count * 2.6f, count * 2.6f), 0f, random.Range(-5f, 6f)));
                float size = random.Range(0.35f, 1f);
                s.Blob(PropSketch.PaleRock, at + Vector3.up * size * 0.2f, size, size * 0.7f, ref random);
            }
        }

        /// <summary>A watchtower with its top gone and a length of its wall.</summary>
        public static void Watchtower(PropSketch s, in PlantPlacement place, ref PlantRandom random)
        {
            PlantPlacement p = place;
            const int Sides = 12;
            const float Radius = 3.9f;
            const float Thick = 0.85f;
            int mark = s.Buffer.VertexCount;
            for (int i = 0; i < Sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / Sides;
                float a1 = (i + 1) * Mathf.PI * 2f / Sides;
                float gone = Mathf.Max(0f, Mathf.Cos((i - 2) * Mathf.PI * 2f / Sides));
                float top = 13.5f - gone * 5.5f + random.Range(-0.7f, 0.7f);
                Vector3 V(float a, float r, float y) => p.ToWorld(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                Vector3 outward = V((a0 + a1) * 0.5f, 1f, 0f) - p.Position;
                float inner = Radius - Thick;
                s.Buffer.AddQuadFacing(PropSketch.PaleRock, V(a0, Radius + 0.35f, -4f), V(a1, Radius + 0.35f, -4f), V(a1, Radius, top), V(a0, Radius, top), outward);
                s.Buffer.AddQuadFacing(PropSketch.PaleRock, V(a0, inner, -1f), V(a1, inner, -1f), V(a1, inner, top), V(a0, inner, top), -outward);
                s.Buffer.AddQuadFacing(PropSketch.PaleRock, V(a0, Radius, top), V(a1, Radius, top), V(a1, inner, top), V(a0, inner, top), Vector3.up);
                s.Buffer.AddQuadFacing(PropSketch.PaleRock, V(a0, Radius, 0f), V(a0, inner, 0f), V(a0, inner, top), V(a0, Radius, top), p.Right * Mathf.Sin(a0) - p.Forward * Mathf.Cos(a0));
                s.Buffer.AddQuadFacing(PropSketch.PaleRock, V(a1, Radius, 0f), V(a1, inner, 0f), V(a1, inner, top), V(a1, Radius, top), p.Forward * Mathf.Cos(a1) - p.Right * Mathf.Sin(a1));
            }

            float foot = p.Position.y;
            s.Buffer.Occlude(mark, (at, normal) => Mathf.Lerp(0.66f, 1f, (at.y - foot) / 5f));
            s.Box(p, PropSketch.Black, 0f, 1f, Radius + 0.1f, 0.65f, 2.2f, 0.08f);
            s.Box(p, PropSketch.Black, 0f, 7f, Radius + 0.02f, 0.18f, 1.3f, 0.06f);
            s.Solidify(p, 0f, 0f, 7.4f, 9f, 7.4f);

            for (int i = 0; i < 6; i++)
            {
                PlantPlacement stub = s.Stand(p, -5.5f - i * 1.9f, -0.4f, 0f, 1);
                float tall = 3.6f - i * 0.5f + random.Range(-0.4f, 0.4f);
                s.Box(stub, PropSketch.PaleRock, 0f, -2f, 0f, 1.02f, tall + 2f, 0.6f);
            }

            for (int i = 0; i < 10; i++)
            {
                Vector3 at = s.Ground(p.ToWorld(random.Range(-12f, 9f), 0f, random.Range(3.5f, 8f)));
                float size = random.Range(0.3f, 0.7f);
                s.Blob(PropSketch.PaleRock, at, size, size * 0.8f, ref random);
            }
        }

        // --- The far shore.

        public static void OliveGrove(PropSketch s, in PlantPlacement p, int across, int deep, ref PlantRandom random)
        {
            for (int row = 0; row < deep; row++)
            {
                for (int i = 0; i < across; i++)
                {
                    if (random.Chance(0.08f))
                    {
                        continue;
                    }

                    PlantPlacement at = s.Stand(p, (i - (across - 1) * 0.5f) * 7.2f + random.Range(-0.8f, 0.8f),
                        -row * 7f + random.Range(-0.8f, 0.8f), random.Range(0f, 6f), 1);
                    OliveTree(s, at, random.Range(0.85f, 1.25f), ref random);
                }

                // A dry wall under every other terrace.
                if (row % 2 == 0)
                {
                    float half = across * 3.6f + 1f;
                    int stones = Mathf.RoundToInt(half);
                    for (int i = 0; i < stones; i++)
                    {
                        PlantPlacement stone = s.Stand(p, Mathf.Lerp(-half, half, (i + 0.5f) / stones), 3.4f - row * 7f, random.Range(-0.05f, 0.05f), 1);
                        s.Box(stone, PropSketch.PaleRock, 0f, -0.5f, 0f, 1.04f, 1.15f + random.Range(-0.12f, 0.15f), 0.32f);
                    }
                }
            }
        }

        private static void OliveTree(PropSketch s, in PlantPlacement p, float size, ref PlantRandom random)
        {
            // Two trunks from one foot, leaning apart, and a low wide crown of silver on each.
            Vector3 fork = p.ToWorld(random.Range(-0.2f, 0.2f), 0.75f * size, 0f);
            s.Beam(PropSketch.Bark, p.ToWorld(0f, -0.4f, 0f), fork, 0.30f * size);
            int limbs = random.Chance(0.5f) ? 3 : 2;
            float turn = random.Range(0f, 6f);
            for (int i = 0; i < limbs; i++)
            {
                float angle = turn + i * Mathf.PI * 2f / limbs;
                Vector3 end = fork + new Vector3(Mathf.Cos(angle) * 0.95f, random.Range(1.0f, 1.5f), Mathf.Sin(angle) * 0.95f) * size;
                s.Beam(PropSketch.Bark, fork - Vector3.up * 0.1f, end, 0.15f * size);
                int mark = s.Buffer.VertexCount;
                s.Blob(i == 1 ? PropSketch.OliveDark : PropSketch.Olive, end + Vector3.up * 0.45f * size,
                    random.Range(1.15f, 1.5f) * size, random.Range(0.85f, 1.1f) * size, ref random);
                float middle = end.y + 0.45f * size;
                float reach = size;
                s.Buffer.Occlude(mark, (at, normal) => Mathf.Lerp(0.55f, 1f, 0.5f + (at.y - middle) / (1.6f * reach)));
            }
        }

        public static void WhiteFarm(PropSketch s, in PlantPlacement p, ref PlantRandom random)
        {
            Cube(s, s.Stand(p, -4f, -4f, 0.1f, 1), 4.2f, 3.4f, 3.6f, true);
            Cube(s, s.Stand(p, 3.6f, -5.5f, 0.1f, 1), 3.2f, 5.8f, 3.2f, true);
            Cube(s, s.Stand(p, 9f, -3f, -0.1f, 1), 2.2f, 2.7f, 2.4f, false);

            // The vine-covered shade in front of the door.
            PlantPlacement porch = s.Stand(p, -4f, 1.6f, 0.1f, 1);
            for (int i = 0; i < 4; i++)
            {
                s.Box(porch, BuildingMeshes.TimberPaleSubmesh, (i & 1) == 0 ? -2.6f : 2.6f, -0.5f, (i & 2) == 0 ? -1.6f : 1.6f, 0.08f, 3f, 0.08f);
            }

            for (int i = 0; i < 6; i++)
            {
                s.Blob(i % 3 == 0 ? PropSketch.Pink : PropSketch.VineGreen, porch.ToWorld(-2.4f + i * 0.95f, 2.6f, random.Range(-0.9f, 0.9f)),
                    random.Range(0.8f, 1.2f), 0.35f, ref random);
            }

            // Jars by the wall, and the well.
            for (int i = 0; i < 3; i++)
            {
                PlantPlacement jar = s.Stand(p, 0.6f + i * 0.9f, -0.8f, 0f, 1);
                s.Drum(jar, BuildingMeshes.RoofSubmesh(0), 7, 0f, 0f, 0.2f, 0.36f, 0f, 0.6f);
                s.Drum(jar, BuildingMeshes.RoofSubmesh(0), 7, 0f, 0f, 0.36f, 0.16f, 0.6f, 1f);
            }

            PlantPlacement well = s.Stand(p, 5.5f, 3f, 0.4f, 1);
            s.Drum(well, PropSketch.PaleRock, 9, 0f, 0f, 1f, 0.95f, -0.6f, 0.9f);
            s.Drum(well, PropSketch.Black, 9, 0f, 0f, 0.7f, 0.7f, 0.88f, 0.92f);
            for (int side = 0; side < 5; side++)
            {
                Vector3 at = s.Ground(p.ToWorld(-10f - side * 1.6f, 0f, -6f + side * 3f));
                OliveTree(s, new PlantPlacement(at, Vector3.up, side, 1f, 1), 1f, ref random);
            }
        }

        private static void Cube(PropSketch s, in PlantPlacement p, float w, float h, float d, bool door)
        {
            s.Box(p, PropSketch.PaleRock, 0f, -2.5f, 0f, w + 0.08f, 2.8f, d + 0.08f);
            int mark = s.Buffer.VertexCount;
            s.Box(p, PropSketch.White, 0f, 0f, 0f, w, h, d);
            Shade(s, mark, p, h, 0.8f);

            // A flat roof you could sleep on, behind a low wall.
            s.Box(p, PropSketch.White, 0f, h, d - 0.12f, w, 0.55f, 0.12f);
            s.Box(p, PropSketch.White, 0f, h, 0.12f - d, w, 0.55f, 0.12f);
            s.Box(p, PropSketch.White, w - 0.12f, h, 0f, 0.12f, 0.55f, d);
            s.Box(p, PropSketch.White, 0.12f - w, h, 0f, 0.12f, 0.55f, d);
            for (float x = -w + 0.6f; x < w; x += 1.1f)
            {
                s.Beam(BuildingMeshes.TimberSubmesh, p.ToWorld(x, h - 0.35f, d - 0.1f), p.ToWorld(x, h - 0.35f, d + 0.35f), 0.08f);
            }

            if (door)
            {
                s.Box(p, PropSketch.Sky, 0f, 0.05f, d + 0.01f, 0.55f, 2.1f, 0.03f);
            }

            for (int storey = 0; storey < (h > 5f ? 2 : 1); storey++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * w * 0.6f;
                    float y = 1.1f + storey * 2.7f;
                    BuildingMeshes.AddFramedWindow(s.Buffer, p, x, y, d, 0.42f, 1.05f, 0, PropSketch.Sky,
                        side < 0 ? BuildingMeshes.WindowLitSubmesh : BuildingMeshes.WindowDarkSubmesh);
                }
            }

            s.Solidify(p, 0f, 0f, w * 2f, h, d * 2f);
        }

        /// <summary>A temple with half its columns standing.</summary>
        public static void Temple(PropSketch s, in PlantPlacement p, ref PlantRandom random)
        {
            const float HalfX = 9f;
            const float HalfZ = 5.6f;
            for (int step = 0; step < 3; step++)
            {
                s.Box(p, PropSketch.Marble, 0f, step == 0 ? -4f : step * 0.4f, 0f, HalfX + 1.6f - step * 0.5f, step == 0 ? 4.4f : 0.4f,
                    HalfZ + 1.6f - step * 0.5f);
            }

            float[] tops = new float[7];
            for (int row = 0; row < 2; row++)
            {
                for (int i = 0; i < 7; i++)
                {
                    float x = Mathf.Lerp(-HalfX, HalfX, i / 6f);
                    float z = row == 0 ? HalfZ : -HalfZ;
                    bool whole = row == 0 ? i < 4 : i > 2 && i < 6;
                    float tall = whole ? 7.4f : random.Range(0.8f, 4.6f);
                    Column(s, p, x, z, tall, whole);
                    s.Solidify(p, x, z, 1.4f, tall + 1f, 1.4f);
                }
            }

            // What is left of the beam across them, and a corner of the pediment.
            s.Box(p, PropSketch.Marble, -HalfX + 4.5f, 8.95f, HalfZ, 5.3f, 1.0f, 0.7f);
            s.Box(p, PropSketch.Marble, HalfX - 5.2f, 8.95f, -HalfZ, 3.9f, 1.0f, 0.7f);
            s.Buffer.AddTriangleFacing(PropSketch.Marble, p.ToWorld(-HalfX - 0.7f, 9.95f, HalfZ + 0.5f), p.ToWorld(-3f, 9.95f, HalfZ + 0.5f), p.ToWorld(-3.4f, 11.6f, HalfZ + 0.5f), p.Forward);
            s.Buffer.AddTriangleFacing(PropSketch.Marble, p.ToWorld(-HalfX - 0.7f, 9.95f, HalfZ - 0.5f), p.ToWorld(-3f, 9.95f, HalfZ - 0.5f), p.ToWorld(-3.4f, 11.6f, HalfZ - 0.5f), -p.Forward);
            s.Buffer.AddQuadFacing(PropSketch.Marble, p.ToWorld(-HalfX - 0.7f, 9.95f, HalfZ + 0.5f), p.ToWorld(-HalfX - 0.7f, 9.95f, HalfZ - 0.5f), p.ToWorld(-3.4f, 11.6f, HalfZ - 0.5f), p.ToWorld(-3.4f, 11.6f, HalfZ + 0.5f), Vector3.up);
            s.Buffer.AddQuadFacing(PropSketch.Marble, p.ToWorld(-3f, 9.95f, HalfZ + 0.5f), p.ToWorld(-3f, 9.95f, HalfZ - 0.5f), p.ToWorld(-3.4f, 11.6f, HalfZ - 0.5f), p.ToWorld(-3.4f, 11.6f, HalfZ + 0.5f), p.Right);

            // Fallen drums in the grass in front.
            for (int i = 0; i < 6; i++)
            {
                Vector3 at = s.Ground(p.ToWorld(random.Range(-2f, 12f), 0f, HalfZ + random.Range(3f, 7f))) + Vector3.up * 0.45f;
                float turn = random.Range(0f, 3f);
                Vector3 along = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
                s.Beam(PropSketch.Marble, at - along * 0.7f, at + along * 0.7f, 0.5f);
            }
        }

        private static void Column(PropSketch s, in PlantPlacement p, float x, float z, float tall, bool whole)
        {
            int mark = s.Buffer.VertexCount;
            s.Drum(p, PropSketch.Marble, 10, x, z, 0.72f, whole ? 0.58f : 0.66f, 1.2f, 1.2f + tall);
            float foot = p.Position.y + 1.2f;
            s.Buffer.Occlude(mark, (at, normal) => Mathf.Lerp(0.72f, 1f, (at.y - foot) / 2.5f));
            if (whole)
            {
                s.Drum(p, PropSketch.Marble, 10, x, z, 0.6f, 0.86f, 1.2f + tall, 1.2f + tall + 0.2f);
                s.Box(p, PropSketch.Marble, x, 1.4f + tall, z, 0.85f, 0.35f, 0.85f);
            }
        }

        // --- The Weissjoch.

        public static void MountainHut(PropSketch s, in PlantPlacement p, ref PlantRandom random)
        {
            const float W = 6f;
            const float D = 4.6f;
            s.Box(p, BuildingMeshes.StoneSubmesh, 0f, -5f, 0f, W + 0.2f, 7.4f, D + 0.2f);
            int mark = s.Buffer.VertexCount;
            s.Box(p, BuildingMeshes.TimberSubmesh, 0f, 2.4f, 0f, W, 2.4f, D);
            Shade(s, mark, p, 4.8f, 0.7f);
            BuildingMeshes.AddGableRoof(s.Buffer, p, BuildingMeshes.TimberSubmesh, BuildingMeshes.TimberSubmesh, W, D, 4.7f, 7.4f, 0.9f);

            // The same roof again in white, thicker than it and short of its edges.
            for (int side = -1; side <= 1; side += 2)
            {
                float ez = (D + 0.75f) * side;
                Vector3 e0 = p.ToWorld(-W - 0.7f, 4.85f, ez), e1 = p.ToWorld(W + 0.7f, 4.85f, ez);
                Vector3 r0 = p.ToWorld(-W - 0.7f, 7.45f, 0f), r1 = p.ToWorld(W + 0.7f, 7.45f, 0f);
                Vector3 up = Vector3.up * 0.55f;
                s.Buffer.AddQuadFacing(PropSketch.Snow, e0 + up, e1 + up, r1 + up, r0 + up, Vector3.up);
                s.Buffer.AddQuadFacing(PropSketch.Snow, e0, e1, e1 + up, e0 + up, p.Forward * side);
                s.Buffer.AddQuadFacing(PropSketch.Snow, e0, r0, r0 + up, e0 + up, -p.Right);
                s.Buffer.AddQuadFacing(PropSketch.Snow, e1, r1, r1 + up, e1 + up, p.Right);
            }

            for (int i = -2; i <= 2; i++)
            {
                BuildingMeshes.AddFramedWindow(s.Buffer, p, i * 2.2f, 2.9f, D, 0.5f, 1.15f, 0, PropSketch.White,
                    i % 2 == 0 ? BuildingMeshes.WindowLitSubmesh : BuildingMeshes.WindowDarkSubmesh);
                s.Box(p, PropSketch.Red, i * 2.2f - 0.82f, 2.9f, D + 0.03f, 0.2f, 1.2f, 0.04f);
                s.Box(p, PropSketch.Red, i * 2.2f + 0.82f, 2.9f, D + 0.03f, 0.2f, 1.2f, 0.04f);
            }

            s.Box(p, BuildingMeshes.TimberPaleSubmesh, 1.4f, 0.2f, D + 0.22f, 0.6f, 2f, 0.05f);
            s.Box(p, BuildingMeshes.StoneSubmesh, -3.6f, 6f, -1.4f, 0.5f, 3f, 0.5f);
            s.Box(p, PropSketch.Snow, -3.6f, 9f, -1.4f, 0.56f, 0.25f, 0.56f);
            s.Solidify(p, 0f, 0f, W * 2f, 6f, D * 2f);

            // Skis against the wall, wood under the eaves, and somebody's snowman.
            for (int i = 0; i < 5; i++)
            {
                float x = -4.6f + i * 0.35f;
                s.Beam(i % 2 == 0 ? PropSketch.Yellow : PropSketch.Sky, p.ToWorld(x, 0f, D + 0.9f), p.ToWorld(x + 0.1f, 2f, D + 0.3f), 0.05f);
            }

            PlantPlacement man = s.Stand(p, 6.8f, D + 3.4f, 0.3f, 1);
            s.Blob(PropSketch.Snow, man.ToWorld(0f, 0.5f, 0f), 0.75f, 0.65f, ref random);
            s.Blob(PropSketch.Snow, man.ToWorld(0f, 1.35f, 0f), 0.52f, 0.48f, ref random);
            s.Blob(PropSketch.Snow, man.ToWorld(0f, 1.98f, 0f), 0.36f, 0.34f, ref random);
            s.Beam(PropSketch.Yellow, man.ToWorld(0f, 1.98f, 0.3f), man.ToWorld(0f, 1.94f, 0.7f), 0.05f);
            s.Box(man, PropSketch.Black, 0f, 2.24f, 0f, 0.3f, 0.06f, 0.3f);
            s.Box(man, PropSketch.Black, 0f, 2.28f, 0f, 0.19f, 0.36f, 0.19f);
            s.Beam(BuildingMeshes.TimberSubmesh, man.ToWorld(0.4f, 1.4f, 0f), man.ToWorld(1.15f, 1.9f, 0.1f), 0.035f);
            s.Beam(BuildingMeshes.TimberSubmesh, man.ToWorld(-0.4f, 1.4f, 0f), man.ToWorld(-1.1f, 1.85f, 0.1f), 0.035f);

            // The flag every hut has.
            PlantPlacement pole = s.Stand(p, -8f, D + 1.5f, 0f, 1);
            Flag(s, pole, PropSketch.Red, 7f);
        }

        public static void Flag(PropSketch s, in PlantPlacement p, int slot, float tall)
        {
            s.Beam(PropSketch.White, p.ToWorld(0f, -0.5f, 0f), p.ToWorld(0f, tall, 0f), 0.06f);
            for (int face = -1; face <= 1; face += 2)
            {
                Vector3 a = p.ToWorld(0.05f, tall - 0.1f, 0f), b = p.ToWorld(1.1f, tall - 0.25f, 0.16f), c = p.ToWorld(2.1f, tall - 0.15f, -0.05f);
                Vector3 down = Vector3.up * -1.25f;
                s.Buffer.AddQuadFacing(slot, a, b, b + down, a + down, p.Forward * face);
                s.Buffer.AddQuadFacing(slot, b, c, c + down, b + down, p.Forward * face);
            }
        }

        public const float PylonHeight = 11f;
        public const float LiftGauge = 2.3f;

        public static void LiftStation(PropSketch s, in PlantPlacement p, bool top)
        {
            s.Box(p, PropSketch.Concrete, 0f, -5f, 0f, 3.4f, 5.6f, 5f);
            s.Box(p, PropSketch.Concrete, 0f, 0.5f, -1.8f, 0.7f, 5.4f, 1f);
            s.Box(p, top ? PropSketch.Teal : PropSketch.Red, 0f, 5.2f, 0f, 3.6f, 1.9f, 5.2f);
            s.Box(p, PropSketch.Snow, 0f, 7.1f, 0f, 3.7f, 0.4f, 5.3f);
            s.Box(p, BuildingMeshes.TimberSubmesh, 5.2f, -3f, -1f, 1.5f, 5.7f, 1.9f);
            s.Box(p, PropSketch.Snow, 5.2f, 2.7f, -1f, 1.75f, 0.35f, 2.1f);
            BuildingMeshes.AddFramedWindow(s.Buffer, s.Stand(p, 5.2f, -1f, 0f, 1), 0f, 1.2f, 1.9f, 0.8f, 0.9f, 0,
                PropSketch.White, BuildingMeshes.WindowLitSubmesh);
            s.Solidify(p, 1.5f, 0f, 10f, 6f, 9f);
        }

        public static void LiftPylon(PropSketch s, in PlantPlacement p)
        {
            s.Box(p, PropSketch.Concrete, 0f, -3f, 0f, 0.9f, 3.5f, 0.9f);
            s.Drum(p, PropSketch.Steel, 8, 0f, 0f, 0.42f, 0.3f, 0.4f, PylonHeight + 0.4f);
            s.Box(p, PropSketch.Steel, 0f, PylonHeight, 0f, LiftGauge + 0.4f, 0.3f, 0.2f);
            for (int side = -1; side <= 1; side += 2)
            {
                s.Box(p, PropSketch.Black, side * LiftGauge, PylonHeight - 0.25f, 0f, 0.12f, 0.3f, 1.1f);
            }

            s.Solidify(p, 0f, 0f, 1.2f, 8f, 1.2f);
        }

        /// <summary>One span of rope on both sides, sagging, with a chair every so often.</summary>
        public static void LiftSpan(PropSketch s, Vector3 from, Vector3 to, Vector3 right, float sag, ref PlantRandom random)
        {
            const int Pieces = 6;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 off = right * (LiftGauge * side);
                Vector3 last = from + off;
                for (int i = 1; i <= Pieces; i++)
                {
                    float t = i / (float)Pieces;
                    Vector3 at = Vector3.Lerp(from, to, t) + off - Vector3.up * (sag * 4f * t * (1f - t));
                    s.Beam(PropSketch.Black, last, at, 0.05f);
                    if (i % 2 == (side > 0 ? 0 : 1))
                    {
                        Chair(s, at, right, ref random);
                    }

                    last = at;
                }
            }
        }

        private static void Chair(PropSketch s, Vector3 at, Vector3 right, ref PlantRandom random)
        {
            Vector3 ahead = Vector3.Cross(right, Vector3.up).normalized;
            Vector3 seat = at - Vector3.up * 2.9f;
            s.Beam(PropSketch.Steel, at, seat + Vector3.up * 1.2f, 0.05f);
            s.Beam(PropSketch.Steel, seat + Vector3.up * 1.2f - right * 0.8f, seat + Vector3.up * 1.2f + right * 0.8f, 0.045f);
            s.Buffer.AddBox(PropSketch.Red, seat, right, ahead, 0.85f, 0.26f, 0.09f);
            s.Buffer.AddBox(PropSketch.Red, seat - ahead * 0.26f, right, ahead, 0.85f, 0.04f, 0.65f);
            s.Beam(PropSketch.Steel, seat - right * 0.8f, seat - right * 0.8f + Vector3.up * 1.2f, 0.035f);
            s.Beam(PropSketch.Steel, seat + right * 0.8f, seat + right * 0.8f + Vector3.up * 1.2f, 0.035f);
            if (random.Chance(0.4f))
            {
                Vector3 who = seat + right * random.Range(-0.4f, 0.4f) + Vector3.up * 0.08f;
                s.Buffer.AddBox(random.Chance(0.5f) ? PropSketch.Yellow : PropSketch.Sky, who, right, ahead, 0.22f, 0.15f, 0.62f);
                s.Buffer.AddBox(PropSketch.White, who + Vector3.up * 0.65f, right, ahead, 0.12f, 0.12f, 0.24f);
                s.Buffer.AddBox(PropSketch.Black, who + ahead * 0.3f - Vector3.up * 0.55f, right, ahead, 0.18f, 0.08f, 0.6f);
            }
        }

        /// <summary>
        /// A ploughed bank along a piece of road, between two places given as foot, outward and height.
        /// </summary>
        public static void SnowBank(PropSketch s, Vector3[] feet, Vector3[] outs, float[] tall, int from, int to)
        {
            var section = new Vector3[2, 5];
            for (int step = from; step <= to; step++)
            {
                int now = (step - from) & 1;
                float ends = Mathf.Clamp01(Mathf.Min(step - from, to - step) / 3f);
                float h = tall[step] * Mathf.SmoothStep(0f, 1f, ends) + 0.05f;
                float ragged = Mathf.PerlinNoise(step * 0.83f, outs[step].x * 3f + 7f) - 0.5f;
                h *= 1f + ragged * 0.5f;
                Vector3 o = outs[step];
                Vector3 f = feet[step];

                // Cut nearly plumb by the blade, rounded over, and running out into the drift behind.
                section[now, 0] = f - Vector3.up * 0.7f;
                section[now, 1] = f + o * (0.12f + ragged * 0.12f) + Vector3.up * (h * 0.78f);
                section[now, 2] = f + o * (0.55f + h * 0.12f) + Vector3.up * h;
                section[now, 3] = f + o * (1.7f + h * 0.35f) + Vector3.up * (h * 0.94f);
                section[now, 4] = f + o * (3.2f + h * 1.4f) - Vector3.up * 1f;

                if (step == from)
                {
                    continue;
                }

                for (int k = 0; k < 4; k++)
                {
                    Vector3 facing = k == 0 ? -o : k == 1 ? Vector3.up - o : k == 2 ? Vector3.up : Vector3.up + o;
                    int mark = s.Buffer.VertexCount;
                    s.Buffer.AddQuadFacing(PropSketch.Snow, section[1 - now, k], section[now, k], section[now, k + 1], section[1 - now, k + 1], facing);
                    s.Buffer.Occlude(mark, k == 0 ? 0.86f : 1f);
                }
            }
        }

        /// <summary>The striped pole that says where the road is when it cannot be seen.</summary>
        public static void SnowPole(PropSketch s, Vector3 foot)
        {
            for (int i = 0; i < 5; i++)
            {
                s.Beam(i % 2 == 0 ? PropSketch.Red : PropSketch.White, foot + Vector3.up * (i * 0.62f - 0.3f), foot + Vector3.up * (i * 0.62f + 0.32f), 0.055f);
            }
        }

        // --- The circuits.

        public static void Grandstand(PropSketch s, in PlantPlacement p, float half, int main, int accent, ref PlantRandom random)
        {
            const int Rows = 7;
            const float Depth = 0.95f;
            const float Rise = 0.55f;
            for (int row = 0; row < Rows; row++)
            {
                float z = -row * Depth;
                float y = 1.3f + row * Rise;
                s.Box(p, PropSketch.Concrete, 0f, -3f, z, half, y + 3f, Depth * 0.5f);
                int blocks = 6;
                for (int block = 0; block < blocks; block++)
                {
                    float x = Mathf.Lerp(-half, half, (block + 0.5f) / blocks);
                    float w = half / blocks - 0.45f;
                    int seats = (block + row / 4) % 2 == 0 ? main : PropSketch.White;
                    s.Box(p, seats, x, y, z - 0.18f, w, 0.32f, 0.2f);
                    s.Box(p, seats, x, y + 0.3f, z - 0.38f, w, 0.34f, 0.04f);
                    for (float at = -w + 0.3f; at < w; at += 0.72f)
                    {
                        if (random.Chance(0.34f))
                        {
                            int shirt = random.Chance(0.4f) ? accent : random.Chance(0.5f) ? PropSketch.Sky : PropSketch.Yellow;
                            s.Box(p, shirt, x + at, y + 0.3f, z - 0.1f, 0.2f, 0.58f, 0.13f);
                            s.Box(p, random.Chance(0.3f) ? main : PropSketch.Hide, x + at, y + 0.9f, z - 0.1f, 0.11f, 0.24f, 0.11f);
                        }
                    }
                }
            }

            float back = -Rows * Depth - 0.2f;
            float roof = 1.3f + Rows * Rise + 3.6f;
            s.Box(p, main, 0f, -3f, back, half, roof + 2.6f, 0.15f);
            for (int i = 0; i <= 6; i++)
            {
                float x = Mathf.Lerp(-half + 0.3f, half - 0.3f, i / 6f);
                s.Beam(PropSketch.Steel, p.ToWorld(x, 0f, back - 0.4f), p.ToWorld(x, roof + 0.5f, back - 0.4f), 0.16f);
                s.Beam(PropSketch.Steel, p.ToWorld(x, roof + 0.4f, back - 0.4f), p.ToWorld(x, roof + 0.9f, 0.8f), 0.12f);
                Flag(s, new PlantPlacement(p.ToWorld(x, roof, back - 0.4f), Vector3.up, Mathf.Atan2(p.Forward.x, p.Forward.z), 1f, 1),
                    i % 2 == 0 ? accent : main, 3.6f);
            }

            Vector3 r0 = p.ToWorld(-half - 0.5f, roof + 0.55f, back - 0.6f), r1 = p.ToWorld(half + 0.5f, roof + 0.55f, back - 0.6f);
            Vector3 f0 = p.ToWorld(-half - 0.5f, roof + 1.05f, 1.2f), f1 = p.ToWorld(half + 0.5f, roof + 1.05f, 1.2f);
            s.Buffer.AddQuadFacing(PropSketch.White, r0, r1, f1, f0, Vector3.up);
            s.Buffer.AddQuadFacing(PropSketch.White, r0, r1, f1, f0, Vector3.down);
            s.Buffer.AddQuadFacing(accent, f0, f1, f1 - Vector3.up * 0.7f, f0 - Vector3.up * 0.7f, p.Forward);
            s.Buffer.AddQuadFacing(accent, f0, f1, f1 - Vector3.up * 0.7f, f0 - Vector3.up * 0.7f, -p.Forward);

            // The rail in front.
            s.Beam(PropSketch.Steel, p.ToWorld(-half, 2.2f, 0.9f), p.ToWorld(half, 2.2f, 0.9f), 0.05f);
            s.Box(p, accent, 0f, -2f, 0.9f, half, 3.5f, 0.08f);
            s.Solidify(p, 0f, -2.8f, half * 2f, 5f, 8f);
        }

        /// <summary>One board of the advertising along a straight. No words: stripes, chequers and arrows.</summary>
        public static void Banner(PropSketch s, Vector3 from, Vector3 to, Vector3 toRoad, int design, int main, int accent)
        {
            Vector3 along = (to - from).normalized;
            Vector3 middle = (from + to) * 0.5f;
            float half = (to - from).magnitude * 0.5f - 0.08f;
            const float Tall = 1.05f;
            s.Buffer.AddBox(PropSketch.Black, middle - Vector3.up * 0.6f, along, toRoad, half, 0.06f, Tall + 0.75f);
            int ground = design % 3 == 0 ? main : design % 3 == 1 ? PropSketch.White : accent;
            int ink = design % 3 == 1 ? main : PropSketch.White;
            Vector3 On(float x, float y, float proud) => middle + along * x + Vector3.up * (0.1f + y) + toRoad * proud;
            void Patch(int slot, float x0, float y0, float x1, float y1, float lean, float proud) =>
                s.Buffer.AddQuadFacing(slot, On(x0, y0, proud), On(x1, y0, proud), On(x1 + lean, y1, proud), On(x0 + lean, y1, proud), toRoad);

            Patch(ground, -half + 0.03f, 0f, half - 0.03f, Tall, 0f, 0.075f);
            switch (design % 4)
            {
                case 0:
                    for (int i = 0; i < 3; i++)
                    {
                        Patch(ink, -0.9f + i * 0.65f, 0.15f, -0.6f + i * 0.65f, Tall - 0.15f, 0.3f, 0.09f);
                    }

                    break;
                case 1:
                    for (int i = 0; i < 8; i++)
                    {
                        float x = -half + 0.2f + (i / 2) * 0.35f * 2f + (i % 2) * 0.35f;
                        Patch(PropSketch.Black, x, (i % 2) * 0.35f + 0.17f, x + 0.35f, (i % 2) * 0.35f + 0.52f, 0f, 0.09f);
                    }

                    break;
                case 2:
                    Patch(ink, -half * 0.7f, 0.4f, half * 0.7f, 0.65f, 0f, 0.09f);
                    break;
                default:
                    s.Buffer.AddTriangleFacing(ink, On(-0.5f, 0.15f, 0.09f), On(-0.5f, Tall - 0.15f, 0.09f), On(0.6f, Tall * 0.5f, 0.09f), toRoad);
                    break;
            }
        }

        public static void TyreWall(PropSketch s, Vector3 from, Vector3 to, Vector3 toRoad)
        {
            int count = Mathf.Max(1, Mathf.RoundToInt((to - from).magnitude / 0.72f));
            for (int i = 0; i < count; i++)
            {
                Vector3 at = Vector3.Lerp(from, to, (i + 0.5f) / count);
                var p = new PlantPlacement(at, Vector3.up, 0f, 1f, 1);
                s.Drum(p, PropSketch.Black, 7, 0f, 0f, 0.36f, 0.36f, -0.4f, 0.55f);
                s.Drum(p, (i / 3) % 2 == 0 ? PropSketch.Red : PropSketch.White, 7, 0f, 0f, 0.36f, 0.36f, 0.57f, 0.95f);
            }
        }

        private static void Shade(PropSketch s, int mark, in PlantPlacement p, float eave, float dark)
        {
            // Dark at the foot and under the eaves, as the houses are.
            float foot = p.Position.y;
            s.Buffer.Occlude(mark, (at, normal) =>
            {
                if (Mathf.Abs(normal.y) > 0.5f)
                {
                    return 1f;
                }

                float up = at.y - foot;
                return up > eave * 0.5f ? dark : Mathf.Lerp(dark, 1f, up / 1.5f + 0.2f);
            });
        }
    }
}

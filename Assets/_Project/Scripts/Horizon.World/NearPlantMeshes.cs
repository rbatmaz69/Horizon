using System.Collections.Generic;
using UnityEngine;

namespace Horizon.World
{
    /// <summary>
    /// The plants as they look from a car beside them: three meshes for each <see cref="PlantKind"/>.
    ///
    /// <para>Every one stands on the origin, one unit tall and one unit in radius, and is stretched to the
    /// plant it replaces. Nothing here knows how big a spruce is; the far mesh already decided that.</para>
    ///
    /// <para><b>Still low-poly, on purpose.</b> What makes these read as finished is not the triangle
    /// count but three things the far mesh has no room for: a silhouette made of branches or of several
    /// crowns rather than of one cone or one blob, light that fails towards the inside, and a normal
    /// leaned halfway from the facet to the form, so a crown is round and still visibly cut.</para>
    /// </summary>
    public static class NearPlantMeshes
    {
        public static Mesh Build(PlantKind kind, int variant)
        {
            var random = new PlantRandom((uint)(7919 * ((int)kind + 1) + 104729 * (variant + 1)));
            var sketch = new Sketch();

            switch (kind)
            {
                case PlantKind.Spruce:
                    Conifer(sketch, ref random, 9, 0.13f, 0.30f);
                    break;
                case PlantKind.Fir:
                    Conifer(sketch, ref random, 7, 0.15f, 0.42f);
                    break;
                case PlantKind.Broadleaf:
                    Broadleaf(sketch, ref random);
                    break;
                case PlantKind.Spire:
                    Spire(sketch, ref random);
                    break;
                case PlantKind.Blossom:
                    Spreading(sketch, ref random, 6, 0.30f);
                    break;
                case PlantKind.Fruit:
                    Spreading(sketch, ref random, 4, 0.36f);
                    break;
                case PlantKind.Shrub:
                    Shrub(sketch, ref random);
                    break;
                case PlantKind.Tuft:
                    Tuft(sketch, ref random);
                    break;
                case PlantKind.Flower:
                    Flower(sketch, ref random);
                    break;
                default:
                    Boulder(sketch, ref random);
                    break;
            }

            return sketch.ToMesh($"NearPlant_{kind}_{variant}");
        }

        // --- Trees.

        private static void Conifer(
            Sketch sketch, ref PlantRandom random, int tiers, float skirt, float overlap)
        {
            sketch.Trunk(7, 0.13f, 0.03f, -0.05f, 0.9f, Vector3.zero, Vector3.zero);

            const int boughs = 8;
            float phase = random.Range(0f, Mathf.PI * 2f);

            for (int tier = 0; tier < tiers; tier++)
            {
                float t = tier / (float)tiers;
                float hang = Mathf.Lerp(skirt, 0.985f - 1f / tiers * 0.6f, t);
                float radius = Mathf.Pow(1f - t, 0.82f) * random.Range(0.92f, 1.06f);
                float rise = (1f - skirt) / tiers * (1f + overlap * 2.6f);
                float top = tier == tiers - 1 ? 1f : Mathf.Min(1f, hang + rise);
                phase += 0.39f + random.Range(-0.12f, 0.12f);

                // The bough tips hang and the gaps between them are drawn in and up. That zigzag is the
                // whole difference between a conifer and a paper hat.
                var tips = new Vector3[boughs];
                var gaps = new Vector3[boughs];
                for (int i = 0; i < boughs; i++)
                {
                    float angle = phase + i * Mathf.PI * 2f / boughs + random.Range(-0.1f, 0.1f);
                    float reach = radius * random.Range(0.86f, 1.1f);
                    tips[i] = Polar(angle, reach, hang - rise * random.Range(0.10f, 0.26f));

                    float between = angle + Mathf.PI / boughs;
                    gaps[i] = Polar(between, reach * 0.66f, hang + rise * random.Range(0.10f, 0.2f));
                }

                var apex = new Vector3(0f, top, 0f);
                var under = new Vector3(0f, hang + rise * 0.22f, 0f);
                Vector3 centre = new Vector3(0f, hang - rise * 0.5f, 0f);

                for (int i = 0; i < boughs; i++)
                {
                    int before = (i + boughs - 1) % boughs;
                    float shade = random.Range(0.35f, 0.65f);
                    sketch.Leaf(tips[i], gaps[i], apex, centre, 0.35f, shade, 1f, 0.82f, 0.42f);
                    sketch.Leaf(gaps[before], tips[i], apex, centre, 0.35f, shade - 0.12f, 0.82f, 1f, 0.42f);
                    sketch.Leaf(gaps[i], tips[i], under, new Vector3(0f, 2f, 0f), 0f, 0.3f, 0.5f, 0.6f, 0.2f);
                    sketch.Leaf(tips[i], gaps[before], under, new Vector3(0f, 2f, 0f), 0f, 0.3f, 0.6f, 0.5f, 0.2f);
                }
            }
        }

        private static void Broadleaf(Sketch sketch, ref PlantRandom random)
        {
            Vector3 fork = new Vector3(random.Range(-0.04f, 0.04f), 0.40f, random.Range(-0.04f, 0.04f));
            sketch.Trunk(7, 0.105f, 0.065f, -0.06f, 0.40f, Vector3.zero, fork);

            const int crowns = 5;
            float phase = random.Range(0f, Mathf.PI * 2f);
            var heart = new Vector3(0f, 0.62f, 0f);

            for (int i = 0; i < crowns; i++)
            {
                float angle = phase + i * Mathf.PI * 2f / crowns + random.Range(-0.25f, 0.25f);
                float size = random.Range(0.44f, 0.56f);
                Vector3 centre = Polar(angle, 1f - size + random.Range(-0.08f, 0.02f),
                    random.Range(0.48f, 0.66f));
                sketch.Trunk(4, 0.045f, 0.025f, 0f, 0f, fork, centre);
                sketch.Crown(centre, new Vector3(size, size * 0.40f, size), heart, 0.15f, ref random);
            }

            sketch.Crown(new Vector3(random.Range(-0.1f, 0.1f), 0.78f, random.Range(-0.1f, 0.1f)),
                new Vector3(0.66f, 0.22f, 0.66f), heart, 0.14f, ref random);
        }

        /// <summary>A cherry or an orchard tree: low fork, wide flat head, sky between the crowns.</summary>
        private static void Spreading(Sketch sketch, ref PlantRandom random, int crowns, float forkAt)
        {
            Vector3 fork = new Vector3(random.Range(-0.06f, 0.06f), forkAt * 0.72f, random.Range(-0.06f, 0.06f));
            sketch.Trunk(7, 0.13f, 0.09f, -0.08f, fork.y, Vector3.zero, fork);

            float phase = random.Range(0f, Mathf.PI * 2f);
            var heart = new Vector3(0f, 0.60f, 0f);

            for (int i = 0; i < crowns; i++)
            {
                float angle = phase + i * Mathf.PI * 2f / crowns + random.Range(-0.2f, 0.2f);
                float size = random.Range(0.36f, 0.48f);
                Vector3 centre = Polar(angle, 1f - size, random.Range(0.52f, 0.74f));
                sketch.Trunk(4, 0.05f, 0.025f, 0f, 0f, fork, centre);
                sketch.Crown(centre, new Vector3(size, size * 0.44f, size), heart, 0.17f, ref random);
            }

            sketch.Crown(new Vector3(0f, 0.80f, 0f), new Vector3(0.58f, 0.20f, 0.58f), heart, 0.16f,
                ref random);
        }

        private static void Spire(Sketch sketch, ref PlantRandom random)
        {
            sketch.Trunk(6, 0.20f, 0.14f, -0.03f, 0.2f, Vector3.zero, new Vector3(0f, 0.2f, 0f));

            // A conifer upside down: every whorl's tips point up and lie close, so the edge is feathered
            // from the ground to the point. Built from blobs it read as something stacked.
            const int whorls = 12;
            for (int i = 0; i < whorls; i++)
            {
                float t = i / (float)(whorls - 1);
                float girth = Mathf.Pow(Mathf.Sin(Mathf.Lerp(0.55f, 3.0f, Mathf.Pow(t, 1.15f))), 0.75f);
                Upward(sketch, ref random, 7, Mathf.Lerp(0.11f, 0.84f, t), 0.16f,
                    Mathf.Max(0.16f, girth) * random.Range(0.86f, 1.02f), i * 0.46f, 0.62f);
            }
        }

        /// <summary>One whorl of sprays growing up and out of the stem.</summary>
        private static void Upward(
            Sketch sketch, ref PlantRandom random, int sprays, float foot, float rise, float radius,
            float phase, float gap)
        {
            var root = new Vector3(0f, foot, 0f);
            var crown = new Vector3(0f, foot + rise * 0.62f, 0f);
            var inside = new Vector3(0f, foot + rise * 0.5f, 0f);
            var tips = new Vector3[sprays];
            var gaps = new Vector3[sprays];

            for (int i = 0; i < sprays; i++)
            {
                float angle = phase + i * Mathf.PI * 2f / sprays + random.Range(-0.14f, 0.14f);
                float reach = radius * random.Range(0.84f, 1.1f);
                tips[i] = Polar(angle, reach, foot + rise * random.Range(0.82f, 1.12f));
                gaps[i] = Polar(angle + Mathf.PI / sprays, reach * gap, foot + rise * random.Range(0.36f, 0.5f));
            }

            for (int i = 0; i < sprays; i++)
            {
                int before = (i + sprays - 1) % sprays;
                float shade = random.Range(0.36f, 0.66f);
                Vector3 below = Vector3.up * 3f;
                sketch.Leaf(tips[i], gaps[i], root, inside, 0.4f, shade, 1f, 0.62f, 0.34f);
                sketch.Leaf(gaps[before], tips[i], root, inside, 0.4f, shade - 0.12f, 0.62f, 1f, 0.34f);
                sketch.Leaf(tips[i], gaps[i], crown, -below, 0.2f, shade, 1f, 0.6f, 0.4f);
                sketch.Leaf(gaps[before], tips[i], crown, -below, 0.2f, shade - 0.08f, 0.6f, 1f, 0.4f);
            }
        }

        // --- Under them.

        private static void Shrub(Sketch sketch, ref PlantRandom random)
        {
            float phase = random.Range(0f, Mathf.PI * 2f);
            var heart = new Vector3(0f, 0.15f, 0f);
            sketch.Crown(new Vector3(0f, 0.46f, 0f), new Vector3(0.66f, 0.54f, 0.66f), heart, 0.2f, ref random);
            for (int i = 0; i < 3; i++)
            {
                float size = random.Range(0.40f, 0.52f);
                sketch.Crown(Polar(phase + i * 2.1f, 0.96f - size, random.Range(0.18f, 0.32f)),
                    new Vector3(size, 0.36f, size), heart, 0.2f, ref random, coarse: true);
            }
        }

        private static void Tuft(Sketch sketch, ref PlantRandom random)
        {
            const int blades = 17;
            for (int i = 0; i < blades; i++)
            {
                float angle = i * 2.4f + random.Range(-0.4f, 0.4f);
                float from = Mathf.Sqrt(random.Next()) * 0.75f;
                Vector3 root = Polar(angle, from, -0.06f);
                float lean = random.Range(0.15f, 0.55f);
                sketch.Blade(root, angle + random.Range(-0.5f, 0.5f), random.Range(0.55f, 1f), lean,
                    random.Range(0.05f, 0.085f), random.Range(0.42f, 0.8f), 1f);
            }
        }

        private static void Flower(Sketch sketch, ref PlantRandom random)
        {
            for (int i = 0; i < 7; i++)
            {
                sketch.Blade(Polar(i * 2.4f, random.Range(0.1f, 0.8f), -0.06f), i * 2.4f,
                    random.Range(0.35f, 0.6f), 0.4f, 0.07f, 0.45f, 0f);
            }

            for (int i = 0; i < 5; i++)
            {
                Vector3 foot = Polar(i * 2.4f + 1f, random.Range(0.1f, 0.85f), 0f);
                Vector3 head = foot + new Vector3(
                    random.Range(-0.12f, 0.12f), random.Range(0.66f, 0.95f), random.Range(-0.12f, 0.12f));
                sketch.Stem(foot, head, 0.025f);
                sketch.Bloom(head, random.Range(0.17f, 0.25f), random.Range(0f, 1f));
            }
        }

        private static void Boulder(Sketch sketch, ref PlantRandom random)
        {
            sketch.Stone(new Vector3(0f, 0.34f, 0f), new Vector3(0.95f, 0.66f, 0.95f), ref random, false);
            sketch.Stone(Polar(random.Range(0f, 6.2f), 0.86f, 0.02f), new Vector3(0.36f, 0.24f, 0.36f),
                ref random, true);
            sketch.Stone(Polar(random.Range(0f, 6.2f), 1.05f, 0f), new Vector3(0.22f, 0.15f, 0.22f),
                ref random, true);
        }

        private static Vector3 Polar(float angle, float radius, float y)
        {
            return new Vector3(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius);
        }

        /// <summary>A mesh being drawn, with its masks. See HorizonPlant.shader for what they mean.</summary>
        private sealed class Sketch
        {
            private readonly List<Vector3> positions = new List<Vector3>(2048);
            private readonly List<Vector3> normals = new List<Vector3>(2048);
            private readonly List<Color32> masks = new List<Color32>(2048);

            private static Vector3[] fine;
            private static Vector3[] coarseFaces;

            private void Vertex(Vector3 at, Vector3 normal, float light, float leaf, float shade, float sway)
            {
                float up = Mathf.Clamp01(at.y);
                positions.Add(at);
                normals.Add(normal.normalized);
                masks.Add(new Color(
                    Mathf.Clamp01(light), leaf, Mathf.Clamp01(shade), 1f - Mathf.Clamp01(up * up * sway)));
            }

            /// <summary>A facet, turned to look away from <paramref name="inside"/>.</summary>
            public void Leaf(
                Vector3 a, Vector3 b, Vector3 c, Vector3 inside, float round, float shade,
                float lightA, float lightB, float lightC, float leaf = 1f, float sway = 1f)
            {
                Vector3 facet = Vector3.Cross(b - a, c - a);
                if (facet.sqrMagnitude < 1e-12f)
                {
                    return;
                }

                facet.Normalize();
                if (Vector3.Dot(facet, (a + b + c) / 3f - inside) < 0f)
                {
                    (b, c) = (c, b);
                    (lightB, lightC) = (lightC, lightB);
                    facet = -facet;
                }

                Vertex(a, Vector3.Lerp(facet, (a - inside).normalized, round), lightA, leaf, shade, sway);
                Vertex(b, Vector3.Lerp(facet, (b - inside).normalized, round), lightB, leaf, shade, sway);
                Vertex(c, Vector3.Lerp(facet, (c - inside).normalized, round), lightC, leaf, shade, sway);
            }

            /// <summary>A tapering limb between two points, darkening into whatever it runs up into.</summary>
            public void Trunk(
                int sides, float bottom, float top, float fromY, float toY, Vector3 from, Vector3 to)
            {
                Vector3 a = new Vector3(from.x, from.y + (from == Vector3.zero ? fromY : 0f), from.z);
                Vector3 b = to == Vector3.zero ? new Vector3(0f, toY, 0f) : to;

                for (int i = 0; i < sides; i++)
                {
                    float a0 = i * Mathf.PI * 2f / sides;
                    float a1 = (i + 1) * Mathf.PI * 2f / sides;
                    Vector3 p0 = a + Polar(a0, bottom, 0f);
                    Vector3 p1 = a + Polar(a1, bottom, 0f);
                    Vector3 q0 = b + Polar(a0, top, 0f);
                    Vector3 q1 = b + Polar(a1, top, 0f);
                    Vector3 axis = (a + b) * 0.5f;
                    float shade = i % 2 == 0 ? 0.5f : 0.38f;
                    Leaf(p0, q0, q1, axis, 0f, shade, 0.7f, 0.45f, 0.45f, 0f, 1f);
                    Leaf(p0, q1, p1, axis, 0f, shade, 0.7f, 0.45f, 0.7f, 0f, 1f);
                }
            }

            /// <summary>
            /// One crown of several. Its light falls off towards the middle of the tree and towards the
            /// ground, which is what separates it from the crown behind.
            /// </summary>
            public void Crown(
                Vector3 centre, Vector3 size, Vector3 heart, float jitter, ref PlantRandom random,
                bool coarse = false)
            {
                Vector3[] faces = coarse ? CoarseFaces() : FineFaces();
                float seed = random.Range(0f, 50f);

                Vector3 At(Vector3 d)
                {
                    float n = Mathf.PerlinNoise(seed + d.x * 1.7f + d.z, seed * 0.7f + d.y * 1.9f - d.z * 0.8f);
                    float r = 1f + (n - 0.5f) * 2f * jitter * 1.6f;
                    // Flat underneath, as a crown is.
                    float y = d.y < 0f ? d.y * 0.72f : d.y;
                    return centre + new Vector3(d.x * size.x * r, y * size.y * r, d.z * size.z * r);
                }

                float Light(Vector3 at, Vector3 d)
                {
                    float outward = Vector3.Dot((at - heart).normalized, d) * 0.5f + 0.5f;
                    return 0.28f + 0.42f * outward + 0.34f * (d.y * 0.5f + 0.5f);
                }

                for (int i = 0; i < faces.Length; i += 3)
                {
                    Vector3 a = At(faces[i]);
                    Vector3 b = At(faces[i + 1]);
                    Vector3 c = At(faces[i + 2]);
                    Leaf(a, b, c, centre, 0.55f, random.Range(0.36f, 0.64f),
                        Light(a, faces[i]), Light(b, faces[i + 1]), Light(c, faces[i + 2]));

                    // Sprays standing a little off the crown, tips down. They are what breaks the outline.
                    if (random.Next() < 0.42f)
                    {
                        Vector3 d = (faces[i] + faces[i + 1] + faces[i + 2]).normalized;
                        Vector3 side = Vector3.Cross(Vector3.up, d);
                        if (side.sqrMagnitude < 0.02f)
                        {
                            continue;
                        }

                        side.Normalize();
                        float turn = random.Range(-0.5f, 0.5f);
                        Vector3 down = (Vector3.Cross(d, side) * -1f + side * turn).normalized;
                        float reach = random.Range(0.24f, 0.36f);
                        Vector3 At2(Vector3 dir, float lift) =>
                            centre + (At(dir) - centre) * (1f + lift);

                        Vector3 left = At2((d - down * reach - side * reach * 0.8f).normalized, 0.03f);
                        Vector3 right = At2((d - down * reach + side * reach * 0.8f).normalized, 0.03f);
                        Vector3 tip = At2((d + down * reach).normalized, 0.17f);
                        float light = Light(At(d), d);
                        Leaf(left, right, tip, centre, 0.55f, random.Range(0.5f, 0.78f),
                            light * 0.95f, light * 0.95f, light * 1.12f);
                    }
                }
            }

            public void Stone(Vector3 centre, Vector3 size, ref PlantRandom random, bool coarse)
            {
                Vector3[] faces = coarse ? CoarseFaces() : FineFaces();
                float seed = random.Range(0f, 50f);

                Vector3 At(Vector3 d)
                {
                    float n = Mathf.PerlinNoise(seed + d.x * 1.3f - d.z * 0.6f, seed + d.y * 1.4f + d.z);
                    float r = 0.78f + n * 0.44f;
                    // Two planes sheared off it. A stone is a thing that has broken, not a ball.
                    Vector3 p = d * r;
                    p.y = Mathf.Min(p.y, 0.74f + p.x * 0.22f);
                    p.x = Mathf.Min(p.x, 0.80f - p.z * 0.2f);
                    return centre + Vector3.Scale(p, size);
                }

                for (int i = 0; i < faces.Length; i += 3)
                {
                    Vector3 a = At(faces[i]);
                    Vector3 b = At(faces[i + 1]);
                    Vector3 c = At(faces[i + 2]);
                    float up = Vector3.Cross(b - a, c - a).normalized.y;
                    up = Vector3.Dot(Vector3.Cross(b - a, c - a), (a + b + c) / 3f - centre) < 0f ? -up : up;
                    // Moss on what faces the sky.
                    float stone = up > 0.8f ? 0.62f : 1f;
                    Leaf(a, b, c, centre, 0.08f, random.Range(0.36f, 0.66f),
                        Foot(a), Foot(b), Foot(c), stone, 0f);
                }

                float Foot(Vector3 at) => Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(at.y * 2.2f));
            }

            /// <summary>A bent blade in three triangles, dark at the root and light at the tip.</summary>
            public void Blade(
                Vector3 root, float angle, float height, float lean, float width, float shade, float leaf)
            {
                Vector3 out_ = Polar(angle, 1f, 0f);
                Vector3 side = new Vector3(-out_.z, 0f, out_.x) * width;
                Vector3 middle = root + out_ * (lean * 0.35f) + Vector3.up * (height * 0.6f);
                Vector3 tip = root + out_ * lean + Vector3.up * height;

                // Lit like the ground they grow out of rather than like the sheets they are: a field of
                // blades each shaded by its own facing is a field of splinters.
                Vector3 normal = (Vector3.up * 2.2f + out_ * 0.6f).normalized;
                Raw(root - side, root + side, middle + side * 0.7f, normal, shade, 0.7f, 0.7f, 0.9f, leaf);
                Raw(root - side, middle + side * 0.7f, middle - side * 0.7f, normal, shade, 0.7f, 0.9f, 0.9f, leaf);
                Raw(middle - side * 0.7f, middle + side * 0.7f, tip, normal, shade, 0.9f, 0.9f, 1f, leaf);
            }

            public void Stem(Vector3 foot, Vector3 head, float width)
            {
                Raw(foot - Vector3.right * width, foot + Vector3.right * width, head, Vector3.up, 0.4f,
                    0.4f, 0.4f, 0.8f, 0f);
                Raw(foot - Vector3.forward * width, foot + Vector3.forward * width, head, Vector3.up, 0.4f,
                    0.4f, 0.4f, 0.8f, 0f);
            }

            public void Bloom(Vector3 head, float size, float turn)
            {
                const int petals = 5;
                for (int i = 0; i < petals; i++)
                {
                    float at = turn + i * Mathf.PI * 2f / petals;
                    Vector3 a = head + Polar(at - 0.5f, size, 0.05f);
                    Vector3 b = head + Polar(at + 0.5f, size, 0.05f);
                    Raw(head, a, b, Vector3.up, i % 2 == 0 ? 0.6f : 0.48f, 0.7f, 1f, 1f, 1f);
                }
            }

            private void Raw(
                Vector3 a, Vector3 b, Vector3 c, Vector3 normal, float shade,
                float lightA, float lightB, float lightC, float leaf)
            {
                Vertex(a, normal, lightA, leaf, shade, 0.8f);
                Vertex(b, normal, lightB, leaf, shade, 0.8f);
                Vertex(c, normal, lightC, leaf, shade, 0.8f);
            }

            private static Vector3[] CoarseFaces()
            {
                if (coarseFaces != null)
                {
                    return coarseFaces;
                }

                float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
                var v = new[]
                {
                    new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                    new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                    new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
                };
                int[] f =
                {
                    0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6,
                    7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6,
                    7, 9, 8, 1,
                };

                coarseFaces = new Vector3[f.Length];
                for (int i = 0; i < f.Length; i++)
                {
                    coarseFaces[i] = v[f[i]].normalized;
                }

                return coarseFaces;
            }

            private static Vector3[] FineFaces()
            {
                if (fine != null)
                {
                    return fine;
                }

                Vector3[] from = CoarseFaces();
                var result = new List<Vector3>(from.Length * 4);
                for (int i = 0; i < from.Length; i += 3)
                {
                    Vector3 a = from[i], b = from[i + 1], c = from[i + 2];
                    Vector3 ab = (a + b).normalized, bc = (b + c).normalized, ca = (c + a).normalized;
                    result.AddRange(new[] { a, ab, ca, ab, b, bc, ca, bc, c, ab, bc, ca });
                }

                fine = result.ToArray();
                return fine;
            }

            public Mesh ToMesh(string name)
            {
                var indices = new int[positions.Count];
                for (int i = 0; i < indices.Length; i++)
                {
                    indices[i] = i;
                }

                var mesh = new Mesh { name = name };
                mesh.SetVertices(positions);
                mesh.SetNormals(normals);
                mesh.SetColors(masks);
                mesh.SetTriangles(indices, 0);
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}

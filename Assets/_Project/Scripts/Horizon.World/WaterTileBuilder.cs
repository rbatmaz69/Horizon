using System.Collections.Generic;
using UnityEngine;

namespace Horizon.World
{
    /// <summary>
    /// Lays the water surface over whatever <see cref="MountainField.UnderWater"/> has dug out,
    /// one piece per terrain tile.
    ///
    /// <para><b>Per tile, so streaming comes free.</b> The mesh is hung under the terrain tile it
    /// belongs to before that tile's <c>WorldChunk</c> is added, exactly the way the vegetation and
    /// the town buildings are, so it inherits the chunk's bounds, its load radius and its asset
    /// naming without any of them being mentioned here. Water then exists precisely where terrain
    /// exists, which is the only place anybody can see it from.</para>
    ///
    /// <para><b>The depth is baked and the surface is not.</b> On the phone this project has <b>no
    /// depth texture and no opaque texture</b>, so a transparent water shader would get no soft shore and
    /// no refraction there. Depth is resolved here instead, into the vertex colour and, in metres, into
    /// the first texture coordinate. <c>Horizon/Water</c> adds what moves: ripples, the sun broken up on
    /// them, and foam walking in to the shore, which is what it needs the metres for.</para>
    ///
    /// <para><b>The edge dives to meet the ground.</b> A flat plane clipped to the waterline leaves a
    /// hairline of terrain showing through wherever the two disagree, and the two do disagree: the
    /// terrain mesh is a linear interpolation across 12 m cells while the height field is smooth, so
    /// they differ by a metre or two on a slope. Instead every vertex takes
    /// <c>max(surface, groundOfTheMesh)</c> — level inside the water, and rising out of it to sit
    /// exactly on the terrain at the bank. The ground is sampled through
    /// <see cref="TerrainTileBuilder.SampleSurface"/> rather than <c>HeightAt</c> for that reason:
    /// the question is where the mesh is, not where the field says it is.</para>
    /// </summary>
    public static class WaterTileBuilder
    {
        /// <summary>Colour of water a hand deep. Warm, because it is the sand showing through.</summary>
        private static readonly Color32 ShallowTint = new Color(0.24f, 0.45f, 0.44f);

        /// <summary>And of water deep enough to hide its bed.</summary>
        private static readonly Color32 DeepTint = new Color(0.10f, 0.20f, 0.30f);

        /// <summary>
        /// The last of the water over its bed. Pale, but not foam: the shader draws that and moves it, and
        /// a white band under it made every tarn in the world look frozen over.
        /// </summary>
        private static readonly Color32 FoamTint = new Color(0.44f, 0.60f, 0.57f);

        /// <summary>
        /// Over how many metres of depth the colour reaches its deep value.
        ///
        /// <para>3.5, not 6, and the difference is the whole look. The rivers here are 3.5 m deep at
        /// the middle, so a ramp that only bottomed out at 6 m never got past its own halfway point:
        /// every body in the world came out the pale grey-green of a puddle. It has to be set near the
        /// depth of the shallowest body that matters, not at some depth water might reach.</para>
        /// </summary>
        private const float DeepAt = 3.5f;

        /// <summary>
        /// Under how much water the foam band shows, on average.
        ///
        /// <para><b>On average, because a constant here draws the waterline as a perfect offset of the
        /// bank.</b> The shore is already a jagged mesh edge and the foam is already a colour band on
        /// it, so a fixed depth gives a band of exactly even width following every wiggle — which is
        /// what a contour line does and not what a beach does. One noise lookup at the sample's own
        /// position widens and narrows it by <see cref="FoamWander"/>, so the band pools in some places
        /// and thins to nothing in others. It costs a Perlin call per water vertex at build time and
        /// not one byte at run time.</para>
        ///
        /// <para>Unity's Perlin rather than a hand-rolled one, which is the rule <c>SurfaceRelief</c>
        /// states: this bakes once, so a changed implementation would move the foam and nothing else.</para>
        /// </summary>
        private const float FoamDepth = 0.55f;

        /// <summary>How much of the foam depth the wander adds or takes away.</summary>
        private const float FoamWander = 0.55f;

        /// <summary>Metres per cycle of that wander. About a bus length, so it reads from the road.</summary>
        private const float FoamWanderScale = 0.06f;

        /// <summary>
        /// How much finer than the terrain the water is meshed.
        ///
        /// <para>Half a terrain cell, because the shore is drawn at the resolution of this grid and the
        /// terrain's twelve metres are far too coarse for it. Every quad with one corner in the water is
        /// emitted whole, so a body gets a dry skirt a full cell wide with the waterline's colour on it
        /// — on a tarn seventy metres across that skirt was two thirds of what you saw, and the lake
        /// read as a white diamond with a blue middle. At six metres the outline rounds off, the foam
        /// goes back to being a line at the bank, and the depth ramp has somewhere to happen.</para>
        ///
        /// <para>It costs four times the triangles of a grid nobody would have accepted anyway: under
        /// four thousand over the whole world, against two and a quarter million of foliage.</para>
        /// </summary>
        private const int Refinement = 2;

        /// <summary>
        /// Builds one tile's worth of water, or null if no body reaches it.
        /// </summary>
        public static Mesh BuildTile(
            TerrainTileKey key,
            MountainField field,
            in TerrainShape shape,
            IReadOnlyList<WaterBody> waters,
            string meshName,
            out int triangleCount)
        {
            triangleCount = 0;

            if (waters == null || waters.Count == 0)
            {
                return null;
            }

            float tileSize = TerrainTileBuilder.TileSize(shape);
            float originX = key.Column * tileSize;
            float originZ = key.Row * tileSize;

            var vertices = new List<Vector3>(256);
            var colours = new List<Color32>(256);
            var triangles = new List<int>(384);
            var depths = new List<Vector2>(256);

            for (int w = 0; w < waters.Count; w++)
            {
                WaterBody body = waters[w];

                // The tile against the body's plan bounds first. Almost every pairing is a no, and the
                // rest of this loop is 225 height samples.
                if (originX + tileSize < body.Plan.min.x || originX > body.Plan.max.x
                    || originZ + tileSize < body.Plan.min.z || originZ > body.Plan.max.z)
                {
                    continue;
                }

                // The sea keeps the terrain's own step. The refinement exists to give a small body a
                // shore worth the name, and the sea is a kilometre and a half across — refining it
                // would spend four times the triangles on open water where every vertex is the same
                // colour as the one beside it.
                float cell = body.Kind == WaterKind.Sea
                    ? shape.CellSize
                    : shape.CellSize / Refinement;

                int cells = Mathf.Max(1, Mathf.RoundToInt(tileSize / cell));

                AppendBody(body, field, shape, originX, originZ, cell, cells,
                    vertices, colours, depths, triangles);
            }

            if (triangles.Count == 0)
            {
                return null;
            }

            var mesh = new Mesh { name = meshName };
            mesh.indexFormat = vertices.Count > 65000
                ? UnityEngine.Rendering.IndexFormat.UInt32
                : UnityEngine.Rendering.IndexFormat.UInt16;

            mesh.SetVertices(vertices);
            mesh.SetColors(colours);
            mesh.SetUVs(0, depths);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            triangleCount = triangles.Count / 3;
            return mesh;
        }

        /// <summary>
        /// One body's surface across one tile.
        ///
        /// <para>A quad is emitted when <i>any</i> of its four corners is under open water, not when
        /// all four are. Emitting only the fully covered ones stops the surface a whole cell short of
        /// its own shore and leaves a ring of dug basin showing all the way round; the corners that
        /// are outside simply rise to sit on the terrain, which is what closes the waterline.</para>
        /// </summary>
        private static void AppendBody(
            in WaterBody body,
            MountainField field,
            in TerrainShape shape,
            float originX,
            float originZ,
            float cell,
            int cells,
            List<Vector3> vertices,
            List<Color32> colours,
            List<Vector2> depths,
            List<int> triangles)
        {
            int corners = cells + 1;

            var height = new float[corners * corners];
            var depth = new float[corners * corners];
            var wet = new bool[corners * corners];

            for (int row = 0; row < corners; row++)
            {
                for (int column = 0; column < corners; column++)
                {
                    float x = originX + column * cell;
                    float z = originZ + row * cell;
                    int index = row * corners + column;

                    TerrainTileBuilder.SampleSurface(field, shape, x, z,
                        out Vector3 ground, out Vector3 _);

                    bool inside = body.DistanceOutside(x, z) <= 0f;

                    wet[index] = inside && ground.y < body.SurfaceY;
                    depth[index] = Mathf.Max(0f, body.SurfaceY - ground.y);

                    // Level over the water, and climbing out onto the bank so the two meshes meet.
                    height[index] = Mathf.Max(body.SurfaceY, ground.y);
                }
            }

            for (int row = 0; row < cells; row++)
            {
                for (int column = 0; column < cells; column++)
                {
                    int i00 = row * corners + column;
                    int i10 = i00 + 1;
                    int i01 = i00 + corners;
                    int i11 = i01 + 1;

                    if (!wet[i00] && !wet[i10] && !wet[i01] && !wet[i11])
                    {
                        continue;
                    }

                    float x0 = originX + column * cell;
                    float z0 = originZ + row * cell;

                    int start = vertices.Count;

                    Add(vertices, colours, x0, height[i00], z0, depth[i00]);
                    depths.Add(new Vector2(depth[i00], 0f));
                    Add(vertices, colours, x0 + cell, height[i10], z0, depth[i10]);
                    depths.Add(new Vector2(depth[i10], 0f));
                    Add(vertices, colours, x0, height[i01], z0 + cell, depth[i01]);
                    depths.Add(new Vector2(depth[i01], 0f));
                    Add(vertices, colours, x0 + cell, height[i11], z0 + cell, depth[i11]);
                    depths.Add(new Vector2(depth[i11], 0f));

                    // Wound so the face points up, which is the only way anybody looks at water here.
                    triangles.Add(start);
                    triangles.Add(start + 2);
                    triangles.Add(start + 1);

                    triangles.Add(start + 1);
                    triangles.Add(start + 2);
                    triangles.Add(start + 3);
                }
            }
        }

        /// <summary>
        /// How much of the wind open water feels, 0 still and 1 as flexible as a canopy.
        ///
        /// <para>Small, and it is the shoreline that decides how small rather than the look of the open
        /// surface. This world's water meets its land as a mesh edge with no foam animation behind it,
        /// so every centimetre the surface moves horizontally is a centimetre the waterline moves across
        /// the beach.</para>
        /// </summary>
        private const float WaterSway = 0.35f;

        /// <summary>Depth in metres over which the swell fades in from a dead-still shore.</summary>
        private const float SwellShallows = 2.5f;

        /// <summary>
        /// Water vertices that came out able to move, counted since the last read.
        ///
        /// <para>Counted for the reason the vegetation's mask is, which the build log already states: a
        /// world whose swell never got written builds, validates and photographs exactly like one that
        /// works. Water is the harder case of the two — the mask fades with depth, so a shoreline change
        /// or a shallower body could quietly take it to nothing everywhere without any code being
        /// wrong.</para>
        /// </summary>
        public static int SwellVertices { get; private set; }

        /// <summary>Zeroes the count. Called by the setup tool before it builds the water.</summary>
        public static void ResetSwellCount() => SwellVertices = 0;

        private static void Add(
            List<Vector3> vertices, List<Color32> colours, float x, float y, float z, float depth)
        {
            vertices.Add(new Vector3(x, y, z));

            // The tint carries the colour and the alpha carries the wind, which the shared shader reads
            // as 1 - alpha. Water was already on that shader and already writing vertex colours, so a
            // moving surface costs nothing here either — but it is faded out in the shallows on purpose:
            // a swell that keeps its full amplitude right up to the beach slides the waterline back and
            // forth across the sand, which reads as the shore being loose rather than as water.
            Color32 tint = TintFor(depth, x, z);
            float sway = WaterSway * Mathf.Clamp01(depth / SwellShallows);

            colours.Add(new Color32(tint.r, tint.g, tint.b, (byte)Mathf.RoundToInt((1f - sway) * 255f)));

            if (sway > 0.02f)
            {
                SwellVertices++;
            }
        }

        /// <summary>
        /// The colour of water this deep.
        ///
        /// <para>Foam first and only in the last half-metre, so the shore reads as a line rather than
        /// as a gradient that happens to end. Everything past that is the shallow-to-deep ramp, eased
        /// rather than linear because the interesting part of the change is all in the first two
        /// metres.</para>
        /// </summary>
        private static Color32 TintFor(float depth, float x, float z)
        {
            // Where the foam reaches to at this point of the shore, rather than everywhere.
            float wander = Mathf.PerlinNoise(x * FoamWanderScale + 91.7f, z * FoamWanderScale + 41.3f);
            float foamDepth = Mathf.Max(0.05f, FoamDepth * (1f + (wander * 2f - 1f) * FoamWander));

            if (depth < foamDepth)
            {
                return Color32.Lerp(FoamTint, ShallowTint, Mathf.Clamp01(depth / foamDepth));
            }

            float t = Mathf.Clamp01((depth - foamDepth) / Mathf.Max(0.01f, DeepAt - foamDepth));
            return Color32.Lerp(ShallowTint, DeepTint, Mathf.SmoothStep(0f, 1f, t));
        }
    }
}

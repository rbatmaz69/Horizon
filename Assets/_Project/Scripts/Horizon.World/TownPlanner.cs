using System.Collections.Generic;
using UnityEngine;

namespace Horizon.World
{
    /// <summary>
    /// What stands on a plot.
    ///
    /// <para>The numbering is not contiguous and that is deliberate — these are persisted in nothing, but
    /// they are read by name in four files, and renumbering them to tidy the list would be a change with
    /// no upside.</para>
    /// </summary>
    public enum TownPlotKind
    {
        House = 0,

        /// <summary>One of the town's three silhouettes. It was the landmark when this was a village.</summary>
        Windmill = 1,

        /// <summary>The tallest thing in the town, and what it is recognised by from the pass above.</summary>
        Mosque = 5,

        /// <summary>The market square's civic front, on its uphill edge.</summary>
        TownHall = 6,

        /// <summary>At the centre of the market square.</summary>
        Fountain = 7,

        /// <summary>One of the stalls scattered over the market square's paving.</summary>
        Stall = 8,

        Barn = 2,
        Sawmill = 3,

        /// <summary>A city tower. What the skyline is made of.</summary>
        Tower = 9,

        /// <summary>A city perimeter block: a continuous street wall rather than a free-standing house.</summary>
        Block = 10,

        /// <summary>The four Hochstadt is known by. See <see cref="CityLandmarkMeshes"/>.</summary>
        TelevisionTower = 11,
        Minster = 12,
        Station = 13,
        HorizonTower = 14,

        /// <summary>A hall in the freight yards. See <see cref="YardMeshes"/>.</summary>
        Warehouse = 15,

        /// <summary>A court in the middle of a block: paving, trees and something to do. Its half-width is its radius.</summary>
        Court = 16,
    }

    /// <summary>
    /// One street lamp: where it stands, which way its arm reaches, and the patch of carriageway it
    /// lights.
    ///
    /// <para>The pool is stored as world points rather than as an offset, because its corners have to sit
    /// on the street's own cross-section — a carriageway has a 6 cm crown, and a flat polygon lifted
    /// bodily z-fights against it down the middle of the road. Only the planner has the street, so only
    /// the planner can work them out; the mesh builder just closes the polygon.</para>
    ///
    /// <para><see cref="PoolCount"/> is zero for the lamps along the trunk road. Their pool would have to
    /// lie on the textured asphalt of the pass, and a flat day colour cannot disappear into a texture the
    /// way it disappears into the streets' single-colour surface.</para>
    /// </summary>
    public readonly struct TownLamp
    {
        /// <summary>Corners in a pool, when it has one. A hexagon: round enough at three metres across.</summary>
        /// <summary>
        /// Corners round a pool of light.
        ///
        /// <para>Ten rather than six. A hexagon four metres across has 60-degree corners you can count
        /// from the car, which reads as a painted sign rather than as light falling; the extra four
        /// triangles per lamp are the cheapest thing in this file.</para>
        /// </summary>
        public const int PoolCorners = 10;

        public readonly Vector3 Position;
        public readonly float Yaw;
        public readonly uint Seed;

        /// <summary>Index of this lamp's first pool corner in <see cref="TownPlan.LampPools"/>.</summary>
        public readonly int PoolStart;

        public readonly int PoolCount;

        public TownLamp(Vector3 position, float yaw, uint seed, int poolStart, int poolCount)
        {
            Position = position;
            Yaw = yaw;
            Seed = seed;
            PoolStart = poolStart;
            PoolCount = poolCount;
        }
    }

    /// <summary>
    /// Where everything in the town goes, worked out once and then read by several passes: the mesh
    /// builder puts geometry on it, the vegetation scatter keeps out of it, and the setup tool hangs a
    /// collider on each plot.
    ///
    /// One plan rather than each pass deciding for itself, because the three would drift apart and the
    /// result would be a hedge growing through a wall.
    /// </summary>
    public sealed class TownPlan
    {
        public readonly struct Plot
        {
            public readonly Vector3 Position;
            public readonly float Yaw;
            public readonly float HalfWidth;
            public readonly float HalfDepth;
            public readonly TownPlotKind Kind;
            public readonly bool HasCar;
            public readonly bool Fenced;
            public readonly uint Seed;

            /// <summary>
            /// Fraction of this building's panes that light after dark, from the quarter it stands in.
            ///
            /// Carried on the plot rather than re-derived in the mesh builder for the same reason
            /// everything else here is: the builder runs per terrain tile and has no idea which street a
            /// house faced or what quarter that street was in.
            /// </summary>
            public readonly float LitChance;

            /// <summary>
            /// How much bigger than its recipe this building is built.
            ///
            /// <para>One for everything the frontage pass puts down, and it has to be: a street of houses
            /// at assorted sizes is a street of houses drawn wrong. What this is for is the set piece a
            /// town is <i>known</i> by — a grand mosque on a waterfront is not a large version of the
            /// village one so much as a different order of building, and the cheapest honest way to say
            /// that with one recipe is to build it bigger.</para>
            ///
            /// <para>It multiplies through <c>PlantPlacement.ToWorld</c>, so every offset in the recipe
            /// scales together and nothing has to know it is being scaled.</para>
            /// </summary>
            public readonly float Scale;

            public Plot(Vector3 position, float yaw, float halfWidth, float halfDepth,
                TownPlotKind kind, bool hasCar, bool fenced, float litChance, uint seed,
                float scale = 1f)
            {
                Position = position;
                Yaw = yaw;
                HalfWidth = halfWidth;
                HalfDepth = halfDepth;
                Kind = kind;
                HasCar = hasCar;
                Fenced = fenced;
                LitChance = litChance;
                Seed = seed;
                Scale = scale;
            }

            /// <summary>Radius that covers the whole plot — garden and all.</summary>
            public float Radius => Mathf.Sqrt(HalfWidth * HalfWidth + HalfDepth * HalfDepth);

            /// <summary>
            /// Radius of the building alone, not of its garden.
            ///
            /// The distinction is what lets anything grow in the town. Blocking planting over the whole
            /// plot radius meant a 14.9 m circle per plot, and with plots 26 m apart those circles
            /// overlapped into one continuous bare strip down every street. A wall needs 8 m of clearance;
            /// a lawn needs none.
            /// </summary>
            public float BuildingRadius => Scale * (Kind == TownPlotKind.Tower ? 20f
                : Kind == TownPlotKind.Block ? 13f
                : Kind == TownPlotKind.Warehouse ? 17f
                : Kind == TownPlotKind.Court ? HalfWidth
                : Kind == TownPlotKind.TelevisionTower ? 15f
                : Kind == TownPlotKind.Minster ? 27f
                : Kind == TownPlotKind.Station ? 30f
                : Kind == TownPlotKind.HorizonTower ? 21f
                : Kind == TownPlotKind.Mosque ? 16f
                : Kind == TownPlotKind.TownHall ? 15f
                : Kind == TownPlotKind.Windmill ? 11f
                : Kind == TownPlotKind.Barn ? 9f
                : Kind == TownPlotKind.Fountain ? 4f
                : Kind == TownPlotKind.Stall ? 2.5f
                : 7.5f);
        }

        private readonly List<Plot> plots;
        private readonly List<TownLamp> lamps;
        private readonly List<Vector3> lampPools;

        /// <summary>
        /// A uniform grid over the plots, so asking "is anything built here" is a handful of cells
        /// rather than a walk down the whole list.
        ///
        /// <para>This is the one query in the build that is genuinely hot, and it was found by measuring
        /// rather than by suspicion. The vegetation scatter asks it for <i>every plant candidate on every
        /// tile</i> — a few hundred thousand of them — and the list is a hundred and forty plots long, so
        /// the plain version is tens of millions of distance checks and it is most of the forty-five
        /// seconds the terrain phase takes. Counts, prefix offsets, items: the same shape as
        /// <c>MountainField.BuildBuckets</c> and <c>StreetIndex</c>.</para>
        /// </summary>
        private readonly int[] cellStart;

        private readonly int[] cellItems;
        private readonly Vector2 gridOrigin;
        private readonly float cellSize;
        private readonly int columns;
        private readonly int rows;
        private readonly float largestRadius;

        internal TownPlan(List<Plot> plots, List<TownLamp> lamps, List<Vector3> lampPools, Bounds footprint)
        {
            this.plots = plots;
            this.lamps = lamps;
            this.lampPools = lampPools;
            Footprint = footprint;

            cellSize = 32f;

            for (int i = 0; i < plots.Count; i++)
            {
                largestRadius = Mathf.Max(largestRadius, plots[i].Radius);
            }

            gridOrigin = new Vector2(footprint.min.x - cellSize, footprint.min.z - cellSize);
            columns = Mathf.Max(1, Mathf.CeilToInt((footprint.size.x + cellSize * 2f) / cellSize));
            rows = Mathf.Max(1, Mathf.CeilToInt((footprint.size.z + cellSize * 2f) / cellSize));

            int cellCount = columns * rows;
            var counts = new int[cellCount + 1];

            for (int i = 0; i < plots.Count; i++)
            {
                counts[CellOf(plots[i].Position.x, plots[i].Position.z) + 1]++;
            }

            for (int cell = 0; cell < cellCount; cell++)
            {
                counts[cell + 1] += counts[cell];
            }

            cellStart = counts;
            cellItems = new int[plots.Count];
            var cursor = new int[cellCount];

            for (int i = 0; i < plots.Count; i++)
            {
                int cell = CellOf(plots[i].Position.x, plots[i].Position.z);
                cellItems[cellStart[cell] + cursor[cell]] = i;
                cursor[cell]++;
            }
        }

        private int CellOf(float x, float z)
        {
            int column = Mathf.Clamp(Mathf.FloorToInt((x - gridOrigin.x) / cellSize), 0, columns - 1);
            int row = Mathf.Clamp(Mathf.FloorToInt((z - gridOrigin.y) / cellSize), 0, rows - 1);
            return row * columns + column;
        }

        public IReadOnlyList<Plot> Plots => plots;

        public IReadOnlyList<TownLamp> Lamps => lamps;

        /// <summary>Every lamp's pool corners, flattened. See <see cref="TownLamp.PoolStart"/>.</summary>
        public IReadOnlyList<Vector3> LampPools => lampPools;

        /// <summary>Plan bounds of everything in the town, for a cheap early-out.</summary>
        public Bounds Footprint { get; }

        public int HouseCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < plots.Count; i++)
                {
                    if (plots[i].Kind == TownPlotKind.House)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>True if a point stands on a building, with <paramref name="margin"/> to spare.</summary>
        public bool IsBuiltOn(float x, float z, float margin)
        {
            return Within(x, z, margin, buildingOnly: true);
        }

        /// <summary>True if a point falls on a plot — building or garden.</summary>
        public bool IsOccupied(float x, float z, float margin)
        {
            return Within(x, z, margin, buildingOnly: false);
        }

        private bool Within(float x, float z, float margin, bool buildingOnly)
        {
            if (plots.Count == 0)
            {
                return false;
            }

            // The reach has to cover the largest plot as well as the margin: a plot is indexed by where
            // it stands, so one whose centre is two cells away can still reach this point.
            int span = Mathf.Max(1, Mathf.CeilToInt((margin + largestRadius) / cellSize));

            int centreColumn = Mathf.Clamp(Mathf.FloorToInt((x - gridOrigin.x) / cellSize), 0, columns - 1);
            int centreRow = Mathf.Clamp(Mathf.FloorToInt((z - gridOrigin.y) / cellSize), 0, rows - 1);

            int minColumn = Mathf.Max(0, centreColumn - span);
            int maxColumn = Mathf.Min(columns - 1, centreColumn + span);
            int minRow = Mathf.Max(0, centreRow - span);
            int maxRow = Mathf.Min(rows - 1, centreRow + span);

            for (int row = minRow; row <= maxRow; row++)
            {
                for (int column = minColumn; column <= maxColumn; column++)
                {
                    int cell = row * columns + column;
                    for (int slot = cellStart[cell]; slot < cellStart[cell + 1]; slot++)
                    {
                        Plot plot = plots[cellItems[slot]];
                        float dx = plot.Position.x - x;
                        float dz = plot.Position.z - z;
                        float reach = (buildingOnly ? plot.BuildingRadius : plot.Radius) + margin;

                        if (dx * dx + dz * dz <= reach * reach)
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }
    }

    /// <summary>Counts from a town pass, for the build log.</summary>
    public sealed class TownStats
    {
        public int Houses;
        public int Mosques;
        public int TownHalls;
        public int Fountains;
        public int Stalls;
        public int Windmills;
        public int Barns;
        public int Sawmills;

        /// <summary>City towers, and what the skyline is counted in.</summary>
        public int Towers;

        /// <summary>City perimeter blocks.</summary>
        public int Blocks;
        public int Fences;
        public int Lamps;

        /// <summary>Pools of light on the carriageway. One per street lamp; the trunk lamps have none.</summary>
        public int Pools;

        public int Cars;

        /// <summary>
        /// Standing people, at the stalls.
        ///
        /// <para>Counted because they are free and therefore easy to lose: a figure costs no draw call
        /// and thirty triangles inside a mesh of forty thousand, so a build that stopped placing them
        /// would move no other number in this log at all.</para>
        /// </summary>
        public int Figures;

        /// <summary>Set pieces a layout asked for by name.</summary>
        public int Landmarks;

        /// <summary>Trees in beds, benches, café tables and shelters on the pavements.</summary>
        public int StreetTrees;

        public int Benches;
        public int Cafes;
        public int Halls;
        public int Courts;
        public int Neons;
        public int Shelters;

        public int Triangles;

        /// <summary>
        /// Where this tile's windmills hang their sails, for the caller to build a turning object at.
        ///
        /// <para>A list rather than a count, and it is the one field here that is not a number — which
        /// is why <see cref="Add"/> has to append it rather than sum it. Forgetting that is the failure
        /// <c>VegetationStats.Add</c> has now had twice: the tile builds what it was going to build and
        /// the total reports nothing, silently.</para>
        /// </summary>
        public readonly List<SailMount> Sails = new List<SailMount>();

        /// <summary>
        /// Triangles in each of the two glass submeshes.
        ///
        /// <para>The one thing about the night a night render cannot tell you. A town where the
        /// <c>litChance</c> plumbing quietly failed and every pane is being rolled at a flat 50 % looks
        /// entirely plausible in a screenshot; the giveaway is the number, and only the number.</para>
        ///
        /// <para>Counted in triangles rather than in panes because <see cref="BuildingMeshes.GlassSubmesh"/>
        /// is a static helper with nothing to count into. Panes are two triangles each with the exception
        /// of the windmill's, which are boxes, so the ratio is a good proxy and not an exact one.</para>
        /// </summary>
        public int LitGlass;

        public int DarkGlass;

        /// <summary>
        /// Faces that had to be turned round on the way into the buffer. Must be zero.
        ///
        /// Anything else means a helper in <see cref="BuildingMeshes"/> or <see cref="MillMeshes"/> is
        /// authoring its corners in an order that disagrees with the direction it says the face looks in.
        /// The mesh comes out right either way — this is the cheap tripwire that says which helper to go
        /// and read, and it is here because the town once shipped with every wall inside out.
        /// </summary>
        public int Flips;

        public readonly List<int> Submeshes = new List<int>(BuildingMeshes.SubmeshCount);

        public void Add(TownStats other)
        {
            Houses += other.Houses;
            Mosques += other.Mosques;
            TownHalls += other.TownHalls;
            Fountains += other.Fountains;
            Stalls += other.Stalls;
            Windmills += other.Windmills;
            Barns += other.Barns;
            Sawmills += other.Sawmills;
            Towers += other.Towers;
            Blocks += other.Blocks;
            Fences += other.Fences;
            Lamps += other.Lamps;
            Pools += other.Pools;
            Cars += other.Cars;
            Figures += other.Figures;
            Landmarks += other.Landmarks;
            StreetTrees += other.StreetTrees;
            Benches += other.Benches;
            Cafes += other.Cafes;
            Halls += other.Halls;
            Courts += other.Courts;
            Neons += other.Neons;
            Shelters += other.Shelters;
            Triangles += other.Triangles;
            LitGlass += other.LitGlass;
            DarkGlass += other.DarkGlass;
            Flips += other.Flips;

            // Appended, not summed — see the field. Everything else on this class is an int and this
            // one is not, which is exactly the shape of thing a summing method quietly drops.
            Sails.AddRange(other.Sails);
        }
    }

    /// <summary>
    /// Works out what stands where in the town: a plot for every frontage along every street.
    ///
    /// <para>Runs after <see cref="MountainField"/> and after the street network, because a plot needs
    /// both — the streets to face and the finished terrain to stand on. The streets themselves come from
    /// <see cref="StreetNetwork"/> now; this used to lay out two lanes of its own, and the difference
    /// between two lanes and a graph is most of the difference between a village and a town.</para>
    ///
    /// <para><b>Transitional.</b> Plots are still ranged along each street independently at a fixed
    /// spacing, which is why the corner keep-outs are crude and why nothing here knows what a block is.
    /// Block-based parcelling replaces the lot.</para>
    /// </summary>
    public static class TownPlanner
    {
        /// <summary>
        /// Adds a path's own centreline to a level-sample list.
        ///
        /// The apron grid takes its heights from the *main* road at the matching distance, which is right
        /// for open ground and wrong under a lane: a lane runs its own grade, so 100 m out it sat almost a
        /// metre above the shelf the apron had laid, and the ribbon stood on a plinth with daylight under
        /// its edge. Sampling the lane itself makes the ground follow it exactly.
        /// </summary>
        public static void AddPathSamples(IRoadPath path, float spacing, List<Vector3> into)
        {
            if (path == null || into == null)
            {
                return;
            }

            int steps = Mathf.Max(2, Mathf.CeilToInt(path.Length / Mathf.Max(1f, spacing)) + 1);
            for (int i = 0; i < steps; i++)
            {
                into.Add(path.GetPositionAtDistance(path.Length * i / (steps - 1)));
            }
        }

        /// <summary>
        /// What gets built along a street, decided by which quarter the block behind it belongs to.
        ///
        /// <para>This is where a quarter stops being a label and becomes something you can see from the
        /// car. An old-town street has narrow plots almost on the pavement; a housing street has wide
        /// ones set well back behind gardens; industry has a few very large ones further back still. The
        /// numbers matter more than any amount of variation within a plot, because what reads at driving
        /// speed is rhythm and setback, not detail.</para>
        /// </summary>
        private readonly struct QuarterStyle
        {
            /// <summary>How far the house stands back from the kerb, metres.</summary>
            public readonly float Setback;

            /// <summary>Spacing of plots along the frontage, metres.</summary>
            public readonly float Spacing;

            /// <summary>Depth of a plot away from the street, metres.</summary>
            public readonly float Depth;

            /// <summary>Chance a plot is left empty, so the row is not extruded.</summary>
            public readonly float Vacancy;

            /// <summary>
            /// Fraction of a building's panes that light after dark.
            ///
            /// The quarter is the right place for it because "how awake is this street at night" is a
            /// property of the street rather than of the house on it. A market frontage of shops is lit
            /// nearly twice as much as a housing street, and a yard full of warehouses is nearly dark —
            /// which, on the night render, is most of what tells the two apart.
            /// </summary>
            public readonly float LitChance;

            public QuarterStyle(float setback, float spacing, float depth, float vacancy, float litChance)
            {
                Setback = setback;
                Spacing = spacing;
                Depth = depth;
                Vacancy = vacancy;
                LitChance = litChance;
            }

            public static QuarterStyle For(TownQuarter quarter)
            {
                switch (quarter)
                {
                    case TownQuarter.OldTown:
                        return new QuarterStyle(4.5f, 12f, 16f, 0.10f, 0.45f);

                    case TownQuarter.Market:
                        return new QuarterStyle(3.0f, 11f, 16f, 0.06f, 0.60f);

                    case TownQuarter.Industry:
                        return new QuarterStyle(12f, 30f, 26f, 0.30f, 0.15f);

                    case TownQuarter.Green:
                        return new QuarterStyle(11f, 26f, 20f, 0.55f, 0.30f);

                    // A tower needs a footprint several times a house's, and this is where it gets one:
                    // 44 m of frontage and 40 m of depth against the old town's 12 by 16. The vacancy is
                    // low because a gap in a skyline reads as a demolition rather than as a garden, and
                    // the lit fraction is the highest in the world — an office block at night is the one
                    // building that is more than half awake.
                    case TownQuarter.Downtown:
                        return new QuarterStyle(6f, 44f, 40f, 0.08f, 0.62f);

                    // Perimeter blocks: shallow setback so the buildings make a continuous street wall,
                    // and spacing close to their own width so the wall has no gaps in it.
                    case TownQuarter.Commercial:
                        return new QuarterStyle(2.5f, 26f, 22f, 0.05f, 0.50f);

                    // Sheds on the quay. Industry's footprint — a store is a big shallow box — but built
                    // out to the kerb and with hardly a gap in it, because quayside ground is the most
                    // expensive in a harbour town and nobody leaves a yard of it as garden. Nearly dark
                    // after hours: a warehouse has a lamp over its door and nothing else.
                    case TownQuarter.Harbour:
                        return new QuarterStyle(4f, 28f, 24f, 0.08f, 0.12f);

                    default:
                        return new QuarterStyle(9f, 18f, 20f, 0.20f, 0.35f);
                }
            }

            /// <summary>True where the streets are lit at the closer of the two spacings.</summary>
            public static bool IsCore(TownQuarter quarter)
            {
                return quarter == TownQuarter.OldTown
                       || quarter == TownQuarter.Market
                       || quarter == TownQuarter.Downtown
                       || quarter == TownQuarter.Commercial
                       || quarter == TownQuarter.Harbour;
            }
        }

        /// <summary>
        /// Works out where every plot, lamp and parked car goes.
        ///
        /// Run once, after the terrain exists — plots are seated with
        /// <see cref="TerrainTileBuilder.SampleSurface"/> rather than with the raw height field, because
        /// the mesh is a 12 m linear interpolation of the field and a house placed against the field
        /// itself sinks a corner into the ground on any slope. The same trap the plants were in.
        ///
        /// <para>Frontage is laid out per <i>side</i> of a street rather than per street, because the two
        /// sides of a street belong to different blocks and can be in different quarters. That is what a
        /// high street with shops on one side and the backs of housing on the other is.</para>
        /// </summary>
        public static TownPlan Plan(
            StreetNetwork network,
            StreetIndex index,
            MountainField field,
            in TerrainShape terrainShape,
            in TownShape shape,
            IRoadPath trunk,
            IReadOnlyList<TownBlock> blocks,
            int[] blockOfHalfEdge)
        {
            var plots = new List<TownPlan.Plot>(400);
            var lamps = new List<TownLamp>(128);
            var lampPools = new List<Vector3>(128 * TownLamp.PoolCorners);

            float side = shape.Side;

            // One windmill, not one per industrial street. It is a landmark, and five of them are
            // scenery — the whole point of the thing is that there is one of it.
            bool millPlaced = false;

            for (int i = 0; i < network.Edges.Count; i++)
            {
                StreetEdge edge = network.Edges[i];

                // From one junction pad to the other, with a corner keep-out at each end so nothing
                // stands in a sight line — and so two streets' frontages cannot collide at a corner.
                float keepOut = edge.HalfOuter + 4f;
                float from = edge.TrimStart + keepOut;
                float to = edge.Length - edge.TrimEnd - keepOut;

                for (int s = 0; s < 2; s++)
                {
                    // s = 0 is the path's own left. The block on that side decides the quarter; where
                    // there is no block — the outer edge of the town, or a dead-end spur with nothing
                    // behind it — the street's own quarter stands in.
                    bool left = s == 0;
                    int face = FaceOn(network, blockOfHalfEdge, i, left);

                    // Nothing fronts *into* a square. The buildings that address one stand across the
                    // street from it, and the open space is the whole point — a market place with a row
                    // of back gardens down the middle of it is a block with a hole in it.
                    if (face >= 0 && face < blocks.Count && blocks[face].IsSquare)
                    {
                        continue;
                    }

                    TownQuarter quarter = face >= 0 && face < blocks.Count
                        ? blocks[face].Quarter
                        : edge.Quarter;

                    QuarterStyle style = QuarterStyle.For(quarter);

                    bool allowMill = shape.Landmarks && !millPlaced && left
                                     && edge.Quarter == TownQuarter.Industry;

                    int before = plots.Count;
                    AddFrontage(
                        plots, edge, field, terrainShape, shape, style, quarter, from, to,
                        i * 2 + s, left, allowMill);

                    for (int p = before; !millPlaced && p < plots.Count; p++)
                    {
                        millPlaced = plots[p].Kind == TownPlotKind.Windmill;
                    }
                }

                AddStreetLamps(lamps, lampPools, edge, shape, i);
            }

            if (shape.Landmarks)
            {
                AddMosque(plots, trunk, index, field, terrainShape, shape);
            }

            if (shape.Metropolis)
            {
                AddCourts(plots, blocks, index, field, terrainShape);
            }

            for (int i = 0; i < network.Squares.Count; i++)
            {
                if (network.Squares[i].Yard)
                {
                    continue;
                }

                AddSquareFurniture(plots, network, network.Squares[i], index);
                AddTownHall(plots, network, network.Squares[i], field, terrainShape);
            }

            // Lamps down the trunk road through the town, on the town side only. Poolless — see
            // TownLamp — because the pass is textured asphalt and a flat day colour cannot vanish into it.
            for (float along = shape.AlongStart;
                 shape.TrunkLamps && along <= shape.AlongEnd;
                 along += shape.LampSpacing)
            {
                float clamped = Mathf.Clamp(along, 0f, trunk.Length);
                Vector3 centre = trunk.GetPositionAtDistance(clamped);
                Vector3 right = trunk.GetRightAtDistance(clamped);

                Vector3 at = centre + right * (shape.TrunkHalfWidth + 1.6f) * side;
                TerrainTileBuilder.SampleSurface(field, terrainShape, at.x, at.z,
                    out Vector3 point, out Vector3 _);

                lamps.Add(new TownLamp(
                    point, HeadingOf(-right * side), Hash(4211, Mathf.RoundToInt(along), 0), 0, 0));
            }

            // Each frontage was laid out against its own street and knows nothing about the others, so a
            // plot fronting one street can sit squarely in another that crosses behind it. Cheaper to
            // drop those here than to make every frontage aware of every street — and with the spatial
            // index it is one cell lookup per plot rather than a walk down every centreline.
            ClearStreets(plots, index, trunk, shape);

            // After ClearStreets, deliberately. That pass drops any plot standing in a street it does not
            // face, which is right for three hundred plots laid out by rule and wrong for the one the
            // table asked for by name: a monument quietly swept up by a clearance sweep leaves nothing in
            // the log to say where it went. It cost an afternoon once already, on a town hall.
            AddTableLandmarks(plots, network, index, trunk, shape, field, terrainShape);

            var footprint = new Bounds(
                plots.Count > 0 ? plots[0].Position : Vector3.zero, Vector3.one);
            for (int i = 0; i < plots.Count; i++)
            {
                footprint.Encapsulate(new Bounds(plots[i].Position, Vector3.one * (plots[i].Radius * 2f)));
            }

            return new TownPlan(plots, lamps, lampPools, footprint);
        }

        /// <summary>How far the pool of light floats above the carriageway, metres.</summary>
        private const float PoolLift = 0.03f;

        /// <summary>
        /// Radius of a pool of light on the road, metres.
        ///
        /// <para>2.1 and not the 1.5 it was, and the two changes went together: the pool stopped
        /// sharing the lantern's material, so it is no longer as bright as the bulb, and a wash that is
        /// dimmer can afford to be wider. Three metres of white was a patch; four and a bit of warm
        /// grey is a lamp lighting a street.</para>
        ///
        /// <para>It cannot grow past the carriageway however far it is pushed, because
        /// <see cref="AddPoolCorners"/> seats the centre at <c>HalfWidth - PoolRadius - 0.05</c> — the
        /// far edge lands five centimetres inside the near gutter whatever this is, and the near edge
        /// walks towards the crown instead. On the narrowest alley that puts the pool across most of the
        /// road, which is what a lamp on an alley does.</para>
        /// </summary>
        private const float PoolRadius = 3.4f;

        /// <summary>
        /// Lamps down one street: alternating sides, on the footway, clear of both junction pads.
        ///
        /// <para>Alternating rather than lining both kerbs. Two rows of lamps down a 7 m street is a
        /// motorway interchange; one row that crosses over is what a street looks like, and it halves both
        /// the triangles and the number of pools competing for the same patch of road.</para>
        ///
        /// <para>The keep-out at each end is the junction pad plus a little, the same reasoning as the
        /// frontage above: a lamp standing in a pad is a lamp in the middle of a crossroads.</para>
        /// </summary>
        private static void AddStreetLamps(
            List<TownLamp> lamps,
            List<Vector3> pools,
            StreetEdge edge,
            in TownShape shape,
            int edgeIndex)
        {
            if (edge.Path == null)
            {
                return;
            }

            float keepOut = edge.HalfOuter + 3f;
            float from = edge.TrimStart + keepOut;
            float to = edge.Length - edge.TrimEnd - keepOut;
            if (to <= from)
            {
                return;
            }

            float spacing = Mathf.Max(8f,
                QuarterStyle.IsCore(edge.Quarter) ? shape.LampSpacingCore : shape.LampSpacingOuter);

            TownStreetShape section = edge.Shape;

            // Where along the footway the post stands, and how high its foot is: both straight off the
            // street's own cross-section, so a lamp cannot end up buried in the pavement or floating over
            // it whatever the kerb height of that street kind happens to be.
            float postAcross = section.HalfWidth + section.KerbFace + section.FootwayWidth * 0.5f;
            float footwayRise = section.SurfaceLift + section.KerbHeight;

            // Odd streets start on the other side, so two parallel streets do not line their lamps up.
            bool left = (edgeIndex & 1) == 0;
            int index = 0;

            for (float along = from; along <= to; along += spacing, left = !left, index++)
            {
                float sign = left ? -1f : 1f;

                Vector3 position = TownStreetBuilder.PointAcross(
                    edge.Path, section, along, postAcross * sign, footwayRise);

                Vector3 right = edge.Path.GetRightAtDistance(Mathf.Clamp(along, 0f, edge.Path.Length));

                int poolStart = pools.Count;
                AddPoolCorners(pools, edge, section, along, sign);

                lamps.Add(new TownLamp(
                    position,
                    HeadingOf(-right * sign),
                    Hash(5501, edgeIndex, index),
                    poolStart,
                    TownLamp.PoolCorners));
            }
        }

        /// <summary>
        /// The hexagon of light on the carriageway under one lamp, corner by corner.
        ///
        /// <para>Each corner is seated on the street's cross-section at its <i>own</i> distance from the
        /// centreline, which is the whole reason this is not a flat disc: the carriageway is crowned 6 cm
        /// and a flat polygon would cut through it near the middle of the road and float at the gutter.
        /// The crown is linear from the crown line to the gutter, and so is this.</para>
        ///
        /// <para>Placed just inside the near kerb rather than under the post, because the lantern hangs
        /// out over the road — and the pool is sized so its outer edge stops a few centimetres short of
        /// the gutter, where the kerb face would otherwise cut through it.</para>
        /// </summary>
        private static void AddPoolCorners(
            List<Vector3> pools,
            StreetEdge edge,
            in TownStreetShape section,
            float along,
            float sign)
        {
            // Never past the crown: a polygon across it is a chord under the road.
            float radius = Mathf.Min(PoolRadius, section.HalfWidth * 0.5f - 0.03f);
            float centreAcross = sign * (section.HalfWidth - radius - 0.05f);

            for (int i = 0; i < TownLamp.PoolCorners; i++)
            {
                float angle = i * (Mathf.PI * 2f / TownLamp.PoolCorners);
                float across = centreAcross + Mathf.Cos(angle) * radius;
                
                // Longer than it is wide, as a lantern's is: a row of round spots is a runway.
                float at = along + Mathf.Sin(angle) * radius * 2.1f;

                float toGutter = Mathf.Clamp01(Mathf.Abs(across) / Mathf.Max(0.1f, section.HalfWidth));
                float rise = section.SurfaceLift + section.Crown * (1f - toGutter) + PoolLift;

                pools.Add(TownStreetBuilder.PointAcross(edge.Path, section, at, across, rise));
            }
        }

        /// <summary>
        /// Puts the mosque on the highest ground the town has.
        ///
        /// <para>Not by eye and not at a hand-picked coordinate: the basin's cross-fall lifts the floor
        /// four and a half metres from the trunk road out to the far edge, so the highest ground is
        /// wherever <see cref="TownShape.FloorHeight"/> says it is, and the search asks it. Height is
        /// what a landmark trades on — every metre of ground under the minaret is a metre of minaret seen
        /// from the pass — so the one decision that matters here is made by measurement.</para>
        ///
        /// <para>It faces the trunk road rather than the street it stands on, because a minaret is read
        /// from the road that passes the town, not from the lane behind it.</para>
        /// </summary>
        private static void AddMosque(
            List<TownPlan.Plot> plots,
            IRoadPath trunk,
            StreetIndex index,
            MountainField field,
            in TerrainShape terrainShape,
            in TownShape shape)
        {
            float bestAlong = 0f;
            float bestAcross = 0f;
            float bestHeight = float.MinValue;

            // Off the back of the town, where the cross-fall has done its work, and clear of the streets.
            for (float along = shape.AlongStart + 80f; along <= shape.AlongEnd - 80f; along += 15f)
            {
                for (float across = shape.AcrossOuter * 0.62f; across <= shape.AcrossOuter * 0.94f;
                     across += 15f)
                {
                    Vector3 at = TownShape.ToWorld(trunk, shape, along, across);

                    // Not in a street, and not so far from one that the mosque has no way in.
                    float toStreet = index.DistanceTo(at.x, at.z, out int _);
                    if (toStreet < 22f || toStreet > 55f)
                    {
                        continue;
                    }

                    if (at.y > bestHeight)
                    {
                        bestHeight = at.y;
                        bestAlong = along;
                        bestAcross = across;
                    }
                }
            }

            if (bestHeight <= float.MinValue)
            {
                Debug.LogWarning("[Horizon] Town: nowhere to put the mosque. Every candidate was either "
                                 + "in a street or too far from one to reach.");
                return;
            }

            Vector3 site = TownShape.ToWorld(trunk, shape, bestAlong, bestAcross);
            TerrainTileBuilder.SampleSurface(field, terrainShape, site.x, site.z,
                out Vector3 point, out Vector3 _);

            Vector3 towards = trunk.GetPositionAtDistance(
                Mathf.Clamp(bestAlong, 0f, trunk.Length)) - point;
            towards.y = 0f;

            // 0.7, but the minaret's own openings ignore it and are always lit — see LandmarkMeshes.
            plots.Add(new TownPlan.Plot(
                point, HeadingOf(towards), 16f, 20f, TownPlotKind.Mosque, false, false, 0.7f,
                Hash(7717, Mathf.RoundToInt(bestAlong), 0)));
        }

        /// <summary>
        /// A fountain at the middle of a square, and a scatter of stalls over the rest of it.
        ///
        /// <para>Everything here is seated on <see cref="TownSquare.PavedHeightAt"/> rather than on the
        /// terrain, because the paving stands a kerb height above the ground it covers — a stall placed
        /// against the height field stands 16 cm into the flagstones.</para>
        ///
        /// <para>Candidates are rejected against the street index up front rather than left for
        /// <see cref="ClearStreets"/> to sweep up afterwards. Both would work, but a stall dropped after
        /// placement leaves a gap in the pattern the placement was trying to make, and the count would
        /// then depend on how many happened to survive.</para>
        /// </summary>
        private static void AddSquareFurniture(
            List<TownPlan.Plot> plots, StreetNetwork network, TownSquare square, StreetIndex index)
        {
            if (square.Interior == null || square.Interior.Length < 3)
            {
                return;
            }

            var random = new PlantRandom(Hash(3301, square.Index, 0));

            plots.Add(new TownPlan.Plot(
                square.Centre, 0f, 4f, 4f, TownPlotKind.Fountain, false, false, 0f, random.NextSeed()));

            // Clear of the fountain, clear of the surrounding carriageways, and inside the paving. A
            // rejection sample rather than a grid: the square is not rectangular, and a grid clipped to a
            // polygon reads as a grid with its corners bitten off.
            const float fountainKeepOut = 7f;
            const float streetKeepOut = 12f;
            int wanted = 8 + Mathf.FloorToInt(random.Range(0f, 7f));
            int placed = 0;

            var bounds = new Bounds(square.Interior[0], Vector3.zero);
            for (int i = 1; i < square.Interior.Length; i++)
            {
                bounds.Encapsulate(square.Interior[i]);
            }

            for (int attempt = 0; attempt < wanted * 30 && placed < wanted; attempt++)
            {
                float x = random.Range(bounds.min.x, bounds.max.x);
                float z = random.Range(bounds.min.z, bounds.max.z);
                var at = new Vector3(x, 0f, z);

                if (!StreetNetwork.Contains(square.Interior, at)
                    || index.IsWithin(x, z, streetKeepOut))
                {
                    continue;
                }

                float dx = x - square.Centre.x;
                float dz = z - square.Centre.z;
                if (dx * dx + dz * dz < fountainKeepOut * fountainKeepOut)
                {
                    continue;
                }

                if (TooClose(plots, x, z, 4.5f))
                {
                    continue;
                }

                plots.Add(new TownPlan.Plot(
                    new Vector3(x, square.PavedHeightAt(x, z), z),
                    random.Range(0f, 360f),
                    2.5f, 2.5f, TownPlotKind.Stall, false, false, 0f, random.NextSeed()));

                placed++;
            }

            if (placed < 6)
            {
                Debug.LogWarning($"[Horizon] Square '{square.Name}' took only {placed} stalls. Either it "
                                 + "is too small for the keep-outs, or its paved boundary has come out "
                                 + "inside out and the point-in-polygon test is rejecting the middle.");
            }
        }

        /// <summary>Whether any plot already stands within a radius of a point, in plan.</summary>
        private static bool TooClose(List<TownPlan.Plot> plots, float x, float z, float radius)
        {
            for (int i = 0; i < plots.Count; i++)
            {
                float dx = plots[i].Position.x - x;
                float dz = plots[i].Position.z - z;

                if (dx * dx + dz * dz < radius * radius)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The set-piece buildings the layout table named, seated on the finished ground.
        ///
        /// <para><b>Placed here rather than by a rule, and last.</b> Last because the frontage pass has
        /// already filled the block it stands in, and clearing what is in the way is the same trade
        /// <see cref="AddTownHall"/> makes: the alternative is teaching the frontage code to avoid every
        /// landmark there will ever be. The clearing radius is the building's own, which scales with it —
        /// a mosque at one and a half times village size sweeps twenty-four metres, not sixteen.</para>
        ///
        /// <para>The facing is turned from the table's trunk-relative bearing into a world one here,
        /// because this is the first point at which the trunk road's own heading at that station is a
        /// thing anybody can ask for.</para>
        /// </summary>
        private static void AddTableLandmarks(
            List<TownPlan.Plot> plots,
            StreetNetwork network,
            StreetIndex index,
            IRoadPath trunk,
            in TownShape shape,
            MountainField field,
            in TerrainShape terrainShape)
        {
            if (network.Landmarks == null || trunk == null)
            {
                return;
            }

            for (int i = 0; i < network.Landmarks.Count; i++)
            {
                TownLandmarkSpec landmark = network.Landmarks[i];

                Vector3 site = TownShape.ToWorld(
                    trunk, shape, landmark.At.Along, landmark.At.Across);

                TerrainTileBuilder.SampleSurface(field, terrainShape, site.x, site.z,
                    out Vector3 point, out Vector3 _);

                float along = Mathf.Clamp(landmark.At.Along, 0f, trunk.Length);
                float heading = HeadingOf(trunk.GetDirectionAtDistance(along)) + landmark.Facing;

                var plot = new TownPlan.Plot(
                    point, heading, 1f, 1f, landmark.Kind, false, false, 0.7f,
                    Hash(9371, i, 0), landmark.Scale);

                // Everything the frontage pass put inside the footprint comes out. Squared once and
                // compared squared, because this runs over every plot in the town.
                float clear = plot.BuildingRadius + 6f;
                float clearSqr = clear * clear;

                for (int p = plots.Count - 1; p >= 0; p--)
                {
                    float dx = plots[p].Position.x - point.x;
                    float dz = plots[p].Position.z - point.z;

                    if (dx * dx + dz * dz < clearSqr)
                    {
                        plots.RemoveAt(p);
                    }
                }

                plots.Add(plot);

                // Said out loud rather than fixed, because there is nothing sensible to fix it to: a
                // monument standing in a carriageway is a number in the table, and the table is the only
                // place it can be corrected. This is the check ClearStreets would otherwise have made
                // silently, by deleting it.
                if (index != null && index.IsWithin(point.x, point.z, plot.BuildingRadius))
                {
                    Debug.LogWarning(
                        $"[Horizon] Landmark '{landmark.Name}' stands at {landmark.At.Along:0} m along / "
                        + $"{landmark.At.Across:0} m across, and a street runs within its own "
                        + $"{plot.BuildingRadius:0} m footprint. Move it in the layout table, or build it "
                        + "smaller.");
                }
            }
        }

        /// <summary>
        /// The town hall, across the street from the uphill edge of a square and facing back into it.
        ///
        /// <para>Uphill because that is where a civic building goes: it is the one frontage on the square
        /// that is seen against the sky from the other side rather than against the buildings behind it.
        /// Which edge that is comes from <see cref="TownSquare.UphillEdge"/>, measured off the built
        /// geometry — naming it in the layout table would be a number that quietly stopped being true the
        /// first time the square moved.</para>
        ///
        /// <para>Anything the frontage pass has already put on that spot is removed first. The alternative
        /// is placing the hall before the frontages and teaching those to avoid it, which would mean the
        /// frontage code carrying a special case for every landmark there will ever be.</para>
        /// </summary>
        private static void AddTownHall(
            List<TownPlan.Plot> plots,
            StreetNetwork network,
            TownSquare square,
            MountainField field,
            in TerrainShape terrainShape)
        {
            if (square.Edges == null || square.Edges.Length == 0)
            {
                return;
            }

            StreetEdge edge = network.Edges[square.Edges[square.UphillEdge]];
            if (edge.Path == null)
            {
                return;
            }

            float at = edge.Length * 0.5f;
            Vector3 centre = edge.Path.GetPositionAtDistance(at);
            Vector3 right = edge.Path.GetRightAtDistance(at);

            // Away from the square: the hall stands on the far side of the street that edges it.
            float sign = -Mathf.Sign(Vector3.Dot(right, square.Centre - centre));

            const float halfWidth = 12f;
            const float halfDepth = 8f;

            // Close to the pavement — 2 m, against the 9 m an ordinary house on a housing street stands
            // back. A civic building addresses its square; one set back behind a front garden is a large
            // villa. It is also the only setback the land allows: the strip between the square and the
            // housing row behind it is under twenty metres deep.
            float setback = edge.HalfOuter + 2f + halfDepth;

            Vector3 site = centre + right * (setback * sign);
            TerrainTileBuilder.SampleSurface(field, terrainShape, site.x, site.z,
                out Vector3 point, out Vector3 _);

            for (int i = plots.Count - 1; i >= 0; i--)
            {
                float dx = plots[i].Position.x - point.x;
                float dz = plots[i].Position.z - point.z;

                if (dx * dx + dz * dz < 20f * 20f)
                {
                    plots.RemoveAt(i);
                }
            }

            plots.Add(new TownPlan.Plot(
                point, HeadingOf(-right * sign), halfWidth, halfDepth,
                TownPlotKind.TownHall, false, false, 0.75f,
                Hash(6151, square.Index, 0)));
        }

        /// <summary>Which block lies on one side of a street, or -1 for the open edge of the town.</summary>
        private static int FaceOn(
            StreetNetwork network, int[] blockOfHalfEdge, int edgeIndex, bool left)
        {
            bool forwardHalfIsLeft = network.BlocksLieLeftOfWalk;
            int half = (edgeIndex << 1) | (left == forwardHalfIsLeft ? 0 : 1);
            return blockOfHalfEdge[half];
        }

        /// <summary>
        /// Drops any plot standing in a street it does not face.
        ///
        /// <para>A plot is always at least its street's setback from the street it fronts, so a threshold
        /// well under that only catches the ones sitting on a <i>different</i> street — which happens all
        /// the time when frontages are laid out one street at a time and forty of them cross.</para>
        ///
        /// <para>Through <see cref="StreetIndex"/> rather than by walking every centreline. The old
        /// version was plots times streets times samples-per-street: at four hundred plots and forty
        /// streets that is a million arc-length lookups, and it was comfortably the most expensive thing
        /// in the build.</para>
        /// </summary>
        private static void ClearStreets(
            List<TownPlan.Plot> plots, StreetIndex index, IRoadPath trunk, in TownShape shape)
        {
            float trunkClearance = shape.TrunkHalfWidth + 6f;

            for (int i = plots.Count - 1; i >= 0; i--)
            {
                Vector3 at = plots[i].Position;

                // Its own street is further away than this, so anything inside it is a street the plot
                // does not face.
                float minimum = shape.PlotSetback * 0.7f;

                bool blocked = index.IsWithin(at.x, at.z, minimum)
                               || PlanDistance(trunk, at) < trunkClearance;

                if (blocked)
                {
                    plots.RemoveAt(i);
                }
            }
        }

        /// <summary>Plan distance from a point to the nearest place on a path.</summary>
        private static float PlanDistance(IRoadPath path, Vector3 point)
        {
            const float step = 5f;
            float best = float.MaxValue;

            for (float along = 0f; along <= path.Length; along += step)
            {
                Vector3 at = path.GetPositionAtDistance(Mathf.Min(along, path.Length));

                float dx = at.x - point.x;
                float dz = at.z - point.z;
                best = Mathf.Min(best, dx * dx + dz * dz);
            }

            return Mathf.Sqrt(best);
        }

        /// <summary>Lines plots up along one side of one street.</summary>
        private static void AddFrontage(
            List<TownPlan.Plot> plots,
            StreetEdge edge,
            MountainField field,
            in TerrainShape terrainShape,
            in TownShape shape,
            in QuarterStyle style,
            TownQuarter quarter,
            float from,
            float to,
            int frontageId,
            bool left,
            bool allowMill)
        {
            if (edge.Path == null || to <= from)
            {
                return;
            }

            float sign = left ? -1f : 1f;
            float setback = edge.HalfOuter + style.Setback + style.Depth * 0.5f;
            int index = 0;

            for (float along = from; along <= to; along += style.Spacing, index++)
            {
                float clamped = Mathf.Clamp(along, 0f, edge.Path.Length);
                Vector3 centre = edge.Path.GetPositionAtDistance(clamped);
                Vector3 right = edge.Path.GetRightAtDistance(clamped);

                // The mill is decided before the vacancy roll, not after. Testing for it further down
                // meant a plot could be left empty before the test ever ran, and the town came out with
                // no landmark at all and nothing saying so.
                bool mill = allowMill && left
                            && Mathf.Abs(along - (from + to) * 0.5f) < style.Spacing * 0.5f;

                var random = new PlantRandom(Hash(frontageId, index, 0));
                if (!mill && random.Chance(style.Vacancy))
                {
                    continue;
                }

                // What stands on the plot follows from the quarter, not from the town. That is what lets
                // one planner build a village and a city: a downtown frontage is the same code with a
                // different QuarterStyle in front of it and a different recipe behind it.
                var kind = TownPlotKind.House;
                if (mill)
                {
                    kind = TownPlotKind.Windmill;
                }
                else if (quarter == TownQuarter.Downtown)
                {
                    kind = TownPlotKind.Tower;
                }
                else if (quarter == TownQuarter.Commercial)
                {
                    kind = TownPlotKind.Block;
                }
                else if (quarter == TownQuarter.Harbour)
                {
                    // Mostly stores, with a kontor house every fourth plot or so. All sheds reads as a
                    // depot; all offices reads as a business park. A quay is both, and the tall ones
                    // standing between the low ones is most of what makes it look worked in.
                    kind = random.Chance(0.26f) ? TownPlotKind.Block : TownPlotKind.Barn;
                }
                else if (quarter == TownQuarter.Industry && shape.Metropolis)
                {
                    kind = TownPlotKind.Warehouse;
                }
                else if (random.Chance(shape.WorkingBuildingChance))
                {
                    // A working building rather than another house. Scattered through the town instead
                    // of pushed to one edge, because a barn between two cottages is what a town actually
                    // looks like.
                    kind = random.Chance(0.6f) ? TownPlotKind.Barn : TownPlotKind.Sawmill;
                }

                // Towers and blocks hold their line: a skyline whose feet wander looks like subsidence,
                // and a perimeter block with a gap in it is not a perimeter block.
                bool landmark = kind != TownPlotKind.House;
                float jitter = landmark ? 0f : random.Range(-1.5f, 1.5f);

                Vector3 at = centre + right * (setback * sign)
                             + edge.Path.GetDirectionAtDistance(clamped) * jitter;

                TerrainTileBuilder.SampleSurface(field, terrainShape, at.x, at.z,
                    out Vector3 point, out Vector3 _);

                float halfWidth = mill ? 10f : style.Spacing * 0.44f;
                float halfDepth = mill ? 10f : style.Depth * 0.5f;

                plots.Add(new TownPlan.Plot(
                    point,
                    HeadingOf(-right * sign),
                    halfWidth,
                    halfDepth,
                    kind,
                    kind == TownPlotKind.House && random.Chance(shape.ParkedCarChance),
                    kind == TownPlotKind.House && random.Chance(0.55f),
                    style.LitChance,
                    random.NextSeed()));
            }
        }

        /// <summary>
        /// Everything standing on one terrain tile, as a single mesh. Null when the tile holds no plots,
        /// which is almost all of them.
        /// </summary>
        public static Mesh BuildTile(
            TerrainTileKey key,
            in TerrainShape terrainShape,
            in TownShape shape,
            TownPlan plan,
            string meshName,
            out TownStats stats,
            BuildingStyle style = BuildingStyle.Plain,
            IReadOnlyList<Mesh> parkedCars = null,
            IReadOnlyList<Color> parkedPaints = null)
        {
            stats = new TownStats();
            if (plan == null)
            {
                return null;
            }

            float tileSize = TerrainTileBuilder.TileSize(terrainShape);
            float originX = key.Column * tileSize;
            float originZ = key.Row * tileSize;

            // Nearly every tile in the world has no town on it, and a buffer is a list per colour.
            bool any = false;
            for (int i = 0; i < plan.Plots.Count && !any; i++)
            {
                any = Owns(plan.Plots[i].Position, originX, originZ, tileSize);
            }

            for (int i = 0; i < plan.Lamps.Count && !any; i++)
            {
                any = Owns(plan.Lamps[i].Position, originX, originZ, tileSize);
            }

            if (!any)
            {
                return null;
            }

            var buffer = new VegetationMeshBuffer(BuildingMeshes.SubmeshCount);

            var standing = new List<(int From, float Ground)>();

            for (int i = 0; i < plan.Plots.Count; i++)
            {
                TownPlan.Plot plot = plan.Plots[i];
                if (!Owns(plot.Position, originX, originZ, tileSize))
                {
                    continue;
                }

                standing.Add((buffer.VertexCount, plot.Position.y));

                var place = new PlantPlacement(plot.Position, Vector3.up,
                    plot.Yaw * Mathf.Deg2Rad, plot.Scale, plot.Seed);
                var random = new PlantRandom(plot.Seed);

                switch (plot.Kind)
                {
                    case TownPlotKind.Mosque:
                        LandmarkMeshes.AddMosque(buffer, place, ref random);
                        stats.Mosques++;
                        continue;

                    case TownPlotKind.TownHall:
                        LandmarkMeshes.AddTownHall(buffer, place, ref random);
                        stats.TownHalls++;
                        continue;

                    case TownPlotKind.Fountain:
                        LandmarkMeshes.AddFountain(buffer, place, ref random);
                        stats.Fountains++;
                        continue;

                    case TownPlotKind.Stall:
                        stats.Figures += LandmarkMeshes.AddMarketStall(buffer, place, ref random);
                        stats.Stalls++;
                        continue;

                    case TownPlotKind.Windmill:
                        MillMeshes.AddWindmill(buffer, place, out SailMount mount);
                        stats.Windmills++;

                        if (mount.Exists)
                        {
                            stats.Sails.Add(mount);
                        }

                        continue;

                    case TownPlotKind.Barn:
                        if (style == BuildingStyle.Hanse)
                        {
                            HanseMeshes.AddWarehouse(buffer, place, new BuildingFootprint(7.5f, 5.5f, 6.8f, 0f), plot.LitChance);
                        }
                        else if (style == BuildingStyle.Aegean)
                        {
                            AegeanMeshes.AddStore(buffer, place, plot.LitChance);
                        }
                        else
                        {
                            MillMeshes.AddBarn(buffer, place);
                        }

                        stats.Barns++;
                        continue;

                    case TownPlotKind.Sawmill:
                        MillMeshes.AddSawmill(buffer, place);
                        stats.Sawmills++;
                        continue;

                    // No garden and no parked car for either of these — a tower stands on its plot to
                    // the kerb, and the fence-and-lawn treatment below is what a cottage has.
                    case TownPlotKind.Tower:
                        CityMeshes.AddTower(buffer, place, TownHouse.Measure(style, plot.Kind, plot.Seed,
                            plot.HalfWidth, plot.HalfDepth), plot.LitChance);
                        stats.Towers++;
                        continue;

                    case TownPlotKind.Warehouse:
                        BuildingFootprint hall = YardMeshes.MeasureHall(plot.Seed, plot.HalfWidth, plot.HalfDepth);
                        YardMeshes.AddHall(buffer, place, hall, plot.LitChance);
                        stats.Neons += NeonMeshes.AddTo(buffer, place, hall, 0.14f, false);
                        stats.Halls++;
                        continue;

                    case TownPlotKind.Court:
                        YardMeshes.AddCourt(buffer, place, plot.HalfWidth, style, stats);
                        stats.Courts++;
                        continue;

                    case TownPlotKind.TelevisionTower:
                        CityLandmarkMeshes.AddTelevisionTower(buffer, place, ref random);
                        stats.Landmarks++;
                        continue;

                    case TownPlotKind.Minster:
                        CityLandmarkMeshes.AddMinster(buffer, place, ref random);
                        stats.Landmarks++;
                        continue;

                    case TownPlotKind.Station:
                        CityLandmarkMeshes.AddStation(buffer, place, ref random);
                        stats.Landmarks++;
                        continue;

                    case TownPlotKind.HorizonTower:
                        CityLandmarkMeshes.AddHorizonTower(buffer, place, ref random);
                        stats.Landmarks++;
                        continue;

                    case TownPlotKind.Block:
                        BuildingFootprint block = TownHouse.Measure(style, plot.Kind, plot.Seed,
                            plot.HalfWidth, plot.HalfDepth);
                        if (style == BuildingStyle.Hanse)
                        {
                            HanseMeshes.AddWarehouse(buffer, place, block, plot.LitChance);
                        }
                        else
                        {
                            CityMeshes.AddBlock(buffer, place, block, plot.LitChance);
                            stats.Neons += NeonMeshes.AddTo(buffer, place, block, 0.75f, plot.Seed % 3 == 0);
                            StreetLifeMeshes.AddForecourt(buffer, place, plot.HalfWidth, block.Front, plot.HalfDepth, style);
                            StreetLifeMeshes.AddFrontage(buffer, place, block.HalfWidth, block.Front, style, stats);
                        }

                        stats.Blocks++;
                        continue;
                }

                TownHouse.Add(buffer, style, place, plot.HalfWidth, plot.HalfDepth, plot.LitChance);

                stats.Houses++;

                // A house on the pavement has a pavement in front of it, and the one in a garden has a hedge.
                bool inTown = style != BuildingStyle.Chalet && style != BuildingStyle.Plain
                              && TownHouse.IsInTown(plot.HalfWidth);
                if (inTown)
                {
                    BuildingFootprint house = TownHouse.Measure(style, plot.Kind, plot.Seed, plot.HalfWidth, plot.HalfDepth);
                    StreetLifeMeshes.AddForecourt(buffer, place, plot.HalfWidth, house.Front, plot.HalfDepth, style);
                    if (shape.Metropolis)
                    {
                        stats.Neons += NeonMeshes.AddTo(buffer, place, house, 0.6f, false);
                    }

                    StreetLifeMeshes.AddFrontage(buffer, place, house.HalfWidth, house.Front, style, stats);
                }
                else
                {
                    AddGarden(buffer, place, plot, shape, ref random, stats);
                }

                if (plot.HasCar && !inTown)
                {
                    var carPlace = new PlantPlacement(plot.Position, Vector3.up,
                        (plot.Yaw + random.Range(-10f, 10f)) * Mathf.Deg2Rad, 1f, random.NextSeed());

                    // Parked on the street side of the house, clear of the front door.
                    Vector3 offset = carPlace.Right * (plot.HalfWidth * 0.62f) + carPlace.Forward * 3.5f;
                    var parked = new PlantPlacement(plot.Position + offset, Vector3.up,
                        (plot.Yaw + 90f) * Mathf.Deg2Rad, 1f, random.NextSeed());

                    if (parkedCars == null || parkedCars.Count == 0)
                    {
                        BuildingMeshes.AddParkedCar(buffer, parked);
                    }
                    else
                    {
                        uint pick = random.NextSeed();
                        buffer.AddMesh(BuildingMeshes.PaintedSubmesh, parkedCars[(int)(pick % (uint)parkedCars.Count)],
                            Matrix4x4.TRS(parked.Position, Quaternion.LookRotation(parked.Forward, Vector3.up), Vector3.one),
                            parkedPaints[(int)((pick >> 8) % (uint)parkedPaints.Count)], 0);
                    }

                    stats.Cars++;
                }
            }

            // Whatever stands on the ground is darker where it meets it, and darker again underneath.
            // Baked into the colour the vertex already carries, so it costs a frame nothing.
            for (int i = 0; i < standing.Count; i++)
            {
                float ground = standing[i].Ground;
                buffer.Occlude(standing[i].From, (position, normal) =>
                    (normal.y < -0.5f ? 0.6f : 1f)
                    * (normal.y > 0.5f
                        ? 1f
                        : Mathf.Lerp(0.7f, 1f, Mathf.Clamp01((position.y - ground - 0.1f) / 1.4f))),
                    i + 1 < standing.Count ? standing[i + 1].From : buffer.VertexCount);
            }

            for (int i = 0; i < plan.Lamps.Count; i++)
            {
                TownLamp lamp = plan.Lamps[i];
                if (!Owns(lamp.Position, originX, originZ, tileSize))
                {
                    continue;
                }

                var place = new PlantPlacement(
                    lamp.Position, Vector3.up, lamp.Yaw * Mathf.Deg2Rad, 1f, lamp.Seed);
                BuildingMeshes.AddStreetLamp(buffer, place, style);
                stats.Lamps++;
                if (lamp.PoolCount > 0)
                {
                    StreetLifeMeshes.AddBesideLamp(buffer, place, style, stats);
                }

                // The pool goes on the tile the *lamp* is on, even where a corner of it strays over a
                // tile boundary. Three metres of polygon on the wrong side of a seam is nothing; a pool
                // split between two tiles that stream independently is a half-lit road.
                if (lamp.PoolCount > 0)
                {
                    BuildingMeshes.AddGroundPool(
                        buffer, plan.LampPools, lamp.PoolStart, lamp.PoolCount);
                    stats.Pools++;
                }
            }

            stats.Triangles = buffer.TriangleCount;
            stats.Flips = buffer.FlipCount;
            stats.LitGlass = buffer.TriangleCountIn(BuildingMeshes.WindowLitSubmesh) - buffer.NeonTriangles;

            // Counted before the merge, not after: the dark glass is about to stop being a submesh of its
            // own and become a colour, and the lit-versus-dark split is the one thing about the town at
            // night that a night render cannot tell you.
            stats.DarkGlass = buffer.TriangleCountIn(BuildingMeshes.WindowDarkSubmesh);

            // One material for every pane, and which of them light is on the vertices.
            buffer.Glaze(BuildingMeshes.WindowDarkSubmesh, BuildingMeshes.WindowLitSubmesh);

            // Ten of the twelve categories fold into one submesh here, carrying their colour in their
            // vertices. Everything above this line is written exactly as it was.
            buffer.MergeTinted(BuildingMeshes.OpaqueTints());

            return buffer.ToMesh(meshName, stats.Submeshes);
        }

        /// <summary>
        /// Finds the open ground in the middle of every block and puts a court on it, three to a block at most.
        /// A block behind its frontages was a meadow a hundred metres across, which no city has.
        /// </summary>
        private static void AddCourts(List<TownPlan.Plot> plots, IReadOnlyList<TownBlock> blocks, StreetIndex index,
            MountainField field, in TerrainShape terrainShape)
        {
            const float step = 8f;
            const float smallest = 9f;
            const float largest = 17f;
            int houses = plots.Count;

            foreach (TownBlock block in blocks)
            {
                if (block.IsSquare || block.Quarter == TownQuarter.Industry || block.Outline == null)
                {
                    continue;
                }

                var bounds = new Bounds(block.Outline[0], Vector3.zero);
                foreach (Vector3 corner in block.Outline)
                {
                    bounds.Encapsulate(corner);
                }

                int first = plots.Count;
                for (int turn = 0; turn < 3; turn++)
                {
                    float best = smallest;
                    Vector2 where = default;
                    for (float x = bounds.min.x; x <= bounds.max.x; x += step)
                    {
                        for (float z = bounds.min.z; z <= bounds.max.z; z += step)
                        {
                            if (!Inside(block.Outline, x, z))
                            {
                                continue;
                            }

                            float free = Mathf.Min(largest, index.DistanceTo(x, z, out int _) - 14f);
                            for (int i = 0; i < plots.Count && free > best; i++)
                            {
                                if (i >= houses && i < first)
                                {
                                    continue;
                                }

                                float dx = plots[i].Position.x - x;
                                float dz = plots[i].Position.z - z;
                                free = Mathf.Min(free, Mathf.Sqrt(dx * dx + dz * dz) - plots[i].BuildingRadius - 1f);
                            }

                            if (free > best)
                            {
                                best = free;
                                where = new Vector2(x, z);
                            }
                        }
                    }

                    if (best <= smallest)
                    {
                        break;
                    }

                    TerrainTileBuilder.SampleSurface(field, terrainShape, where.x, where.y, out Vector3 ground, out Vector3 _);
                    var random = new PlantRandom(Hash(block.Index + 7000, turn, 0));
                    plots.Add(new TownPlan.Plot(ground, random.Range(0f, 360f), best, best, TownPlotKind.Court, false, false,
                        0f, random.NextSeed()));
                }
            }
        }

        private static bool Inside(Vector3[] outline, float x, float z)
        {
            bool inside = false;
            for (int i = 0, j = outline.Length - 1; i < outline.Length; j = i++)
            {
                if (outline[i].z > z != outline[j].z > z
                    && x < (outline[j].x - outline[i].x) * (z - outline[i].z) / (outline[j].z - outline[i].z) + outline[i].x)
                {
                    inside = !inside;
                }
            }

            return inside;
        }

        /// <summary>A hedge or a fence around the front of a plot, and a couple of garden bushes.</summary>
        private static void AddGarden(
            VegetationMeshBuffer buffer,
            in PlantPlacement place,
            in TownPlan.Plot plot,
            in TownShape shape,
            ref PlantRandom random,
            TownStats stats)
        {
            float frontZ = plot.HalfDepth;
            float halfWidth = plot.HalfWidth * 0.92f;

            if (plot.Fenced)
            {
                BuildingMeshes.AddFence(buffer, place, 0f, frontZ, halfWidth, 0f, ref random);
                stats.Fences++;
            }
            else
            {
                BuildingMeshes.AddHedge(buffer, place, 0f, frontZ, halfWidth, 0f, ref random);
            }

            // Side boundaries, one or both, so plots read as separate gardens rather than one long lawn.
            if (random.Chance(0.75f))
            {
                BuildingMeshes.AddHedge(buffer, place, halfWidth, frontZ * 0.35f, 0f,
                    plot.HalfDepth * 0.6f, ref random);
            }

            if (random.Chance(0.75f))
            {
                BuildingMeshes.AddHedge(buffer, place, -halfWidth, frontZ * 0.35f, 0f,
                    plot.HalfDepth * 0.6f, ref random);
            }
        }

        /// <summary>Which tile a plot belongs to, decided by where it stands.</summary>
        private static bool Owns(Vector3 position, float originX, float originZ, float tileSize)
        {
            return position.x >= originX && position.x < originX + tileSize
                   && position.z >= originZ && position.z < originZ + tileSize;
        }

        /// <summary>FNV-1a with an avalanche, so a plot depends on nothing but which plot it is.</summary>
        private static uint Hash(int a, int b, int c)
        {
            unchecked
            {
                uint hash = 2166136261u;
                hash = (hash ^ (uint)a) * 16777619u;
                hash = (hash ^ (uint)b) * 16777619u;
                hash = (hash ^ (uint)c) * 16777619u;

                hash ^= hash >> 15;
                hash *= 2246822519u;
                hash ^= hash >> 13;
                hash *= 3266489917u;
                hash ^= hash >> 16;
                return hash;
            }
        }

        /// <summary>Heading in the builder's convention: 0 faces +Z, increasing turns towards +X.</summary>
        private static float HeadingOf(Vector3 direction)
        {
            return Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        }
    }
}

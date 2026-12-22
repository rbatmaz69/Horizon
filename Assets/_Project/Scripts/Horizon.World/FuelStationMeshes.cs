using UnityEngine;

namespace Horizon.World
{
    /// <summary>
    /// One filling station, authored in its own frame and emitted into a shared buffer.
    ///
    /// <para><b>Everything here is written in metres along, across and up from the forecourt's centre</b>,
    /// and never in world coordinates — the same discipline <c>HarbourMeshes</c> keeps. The station has to
    /// come out the same whether it faces north on the motorway or south-east above Talheim, and the only
    /// way to be sure of that is for the shapes never to learn where they are.</para>
    ///
    /// <para><b>What a station is for, in order of importance.</b> The totem sign first: it is how a driver
    /// learns there is fuel ahead while there is still time to lift, and at four hundred metres it is the
    /// only part of this that is more than a smudge. Then the canopy, which is the silhouette that says
    /// what the place is. The pumps and the shop are detail for the last fifty metres. Sized in that
    /// order too — the sign is deliberately taller than a station of this size would really carry.</para>
    ///
    /// <para>Three tinted submeshes and one left bare. The tinted ones merge into the single vertex-tint
    /// material the buildings already use; the bare one is the glazing and the sign face, which
    /// <c>TownLights</c> swaps to a lit material after dusk and therefore cannot have a colour baked into
    /// its vertices. Two draw calls for the whole station.</para>
    /// </summary>
    public static class FuelStationMeshes
    {
        /// <summary>The concrete slab, its skirt and the entry ramp.</summary>
        public const int ApronSubmesh = 0;

        /// <summary>Canopy deck, columns, shop walls, pump bodies, the sign's post.</summary>
        public const int StructureSubmesh = 1;

        /// <summary>The canopy fascia and the pump islands — the paint that reads from the road.</summary>
        public const int TrimSubmesh = 2;

        /// <summary>
        /// Paint on the forecourt: the bay outlines that say where to stop.
        ///
        /// <para>Geometry rather than a texture, which is what <c>TownStreetBuilder.MarkingSubmesh</c>
        /// settled for every marking in the world that is not on the trunk road. Laid-on quads cost two
        /// triangles a stripe and merge into the same tinted material as everything else here, so they
        /// are free at the draw call.</para>
        /// </summary>
        public const int MarkingSubmesh = 3;

        /// <summary>
        /// The shop's glazing and the pumps' displays — the things that are dark glass by day and lit
        /// after dusk.
        ///
        /// <para>Left untinted so it survives <c>MergeTinted</c> on a submesh of its own, exactly as
        /// <c>HarbourMeshes.LanternSubmesh</c> does: a colour baked into a vertex cannot be swapped, and
        /// swapping is the whole point of a lit slot.</para>
        ///
        /// <para><b>Registered under <c>LitGroup.Windows</c>, and not under <c>Lamps</c>.</b> It was
        /// Lamps at first, which was a real bug rather than a preference: that group's day material is
        /// <c>M_Lane</c>, the road's own asphalt, because a lamp's pool of light is meant to vanish into
        /// the carriageway by day. Applied to a shop window it paints it tarmac. Windows gives dark
        /// glass by day — right for glazing, right for an unlit pump display, and right for a luminaire
        /// that is switched off.</para>
        /// </summary>
        public const int LitSubmesh = 4;

        /// <summary>
        /// The sign faces, and the canopy's light strips — everything that is bright in both states.
        ///
        /// <para><b>Its own slot because no <c>LitGroup</c> can express what a sign does.</b> Every
        /// group swaps between a day material and a night one, and an illuminated sign is the one thing
        /// on a forecourt that looks the same at noon as at midnight. Registered with nothing, and given
        /// a plain bright unlit material that never changes.</para>
        ///
        /// <para>This is most of why the stations were hard to find. The sign face used to share the lit
        /// slot, so in daylight the object whose entire job is to advertise the place was painted with
        /// road asphalt.</para>
        /// </summary>
        public const int SignSubmesh = 5;

        // Colours, folded with the rest into the one draw call the slab already is.
        private const int DarkSubmesh = 6;
        private const int SteelSubmesh = 7;
        private const int RedSubmesh = 8;
        private const int GreenSubmesh = 9;
        private const int WoodSubmesh = 10;
        private const int BlueSubmesh = 11;

        /// <summary>Glass with nobody behind it. <c>Glaze</c> folds it into <see cref="LitSubmesh"/>.</summary>
        public const int DarkGlassSubmesh = 12;

        /// <summary>Light on the slab, on <c>Horizon/LightPool</c>. After dusk only.</summary>
        public const int PoolSubmesh = 13;

        public const int SubmeshCount = 14;

        /// <summary>Half the forecourt along the road, metres.</summary>
        public const float ApronHalfLength = 26f;

        /// <summary>Half the forecourt across it, measured from the centre of the slab.</summary>
        public const float ApronHalfDepth = 17f;

        /// <summary>How far the sign's panel reaches above the forecourt, metres.</summary>
        public const float TotemHeight = 8.5f;

        /// <summary>Clear height under the canopy. A van is 2.6 m, and a real canopy is signed at 4.</summary>
        private const float CanopyClear = 4.6f;

        private const float CanopyHalfLength = 11f;
        private const float CanopyHalfDepth = 5.5f;
        private const float CanopyDeck = 0.32f;
        private const float FasciaDepth = 0.55f;
        private const float ColumnHalf = 0.18f;

        /// <summary>How far the slab drops below its top face before the ground is left to it.</summary>
        private const float SkirtDrop = 0.32f;

        /// <summary>The slab's own colour. It keeps a material of its own, or its cracks are on the pumps too.</summary>
        public static readonly Color ApronColour = new Color(0.44f, 0.44f, 0.43f);
        private static readonly Color StructureColour = new Color(0.87f, 0.86f, 0.82f);
        private static readonly Color TrimColour = new Color(0.84f, 0.38f, 0.20f);

        /// <summary>
        /// Road paint. The motorway's value, restated rather than referenced.
        ///
        /// <para><c>RoadTextureBuilder.PaintBase</c> is the original and is Editor-only, so it cannot
        /// compile into a player — the same bind <c>MotorwayMergeBuilder.SurfaceTints</c> is in, and it
        /// restates this exact literal for the same reason. Take the motorway's and not the town
        /// street's paler 0.82: using the wrong one of the two once laid a visibly paler strip down the
        /// side of the motorway.</para>
        /// </summary>
        private static readonly Color MarkingColour = new Color(0.86f, 0.86f, 0.83f);

        /// <summary>One entry per submesh, null where it must keep its own material.</summary>
        public static Color?[] Tints()
        {
            var tints = new Color?[SubmeshCount];
            tints[StructureSubmesh] = StructureColour;
            tints[TrimSubmesh] = TrimColour;
            tints[MarkingSubmesh] = MarkingColour;
            tints[DarkSubmesh] = new Color(0.13f, 0.14f, 0.15f);
            tints[SteelSubmesh] = new Color(0.62f, 0.65f, 0.67f);
            tints[RedSubmesh] = new Color(0.70f, 0.12f, 0.09f);
            tints[GreenSubmesh] = new Color(0.24f, 0.38f, 0.17f);
            tints[WoodSubmesh] = new Color(0.55f, 0.37f, 0.21f);
            tints[BlueSubmesh] = new Color(0.13f, 0.32f, 0.55f);

            // ApronSubmesh, LitSubmesh, SignSubmesh and PoolSubmesh stay null. See the constants.
            return tints;
        }

        /// <summary>
        /// A sign standing beside the road some way before the station it announces.
        ///
        /// <para>A second world frame on the same site, which is the one place this file's rule about
        /// never learning where it is has to bend: the road curves over the 250 m between the sign and
        /// the forecourt, so one frame cannot describe both ends. It comes from the same path and the
        /// same side as the station, which is what keeps the two honest.</para>
        /// </summary>
        public readonly struct AdvanceSign
        {
            /// <summary>False where no spot up the road was clear enough to stand one.</summary>
            public readonly bool Exists;

            /// <summary>Ground at the base of the post.</summary>
            public readonly Vector3 Foot;

            public readonly Vector3 Forward;

            /// <summary>Across the road towards the sign, side folded in.</summary>
            public readonly Vector3 Outward;

            /// <summary>How far upstream of the station it ended up, metres. For the build log.</summary>
            public readonly float Distance;

            public AdvanceSign(Vector3 foot, Vector3 forward, Vector3 outward, float distance)
            {
                Exists = true;
                Foot = foot;
                Forward = forward;
                Outward = outward;
                Distance = distance;
            }
        }

        /// <summary>Where one station stands and which way it faces.</summary>
        public readonly struct StationSite
        {
            /// <summary>Centre of the forecourt slab, at the height of its top face.</summary>
            public readonly Vector3 Centre;

            /// <summary>Unit vector along the road, in the direction of travel.</summary>
            public readonly Vector3 Forward;

            /// <summary>
            /// Unit vector from the carriageway towards the forecourt — the side folded in already, so
            /// nothing downstream has to remember which way a left-hand station faces.
            /// </summary>
            public readonly Vector3 Outward;

            /// <summary>How far the carriageway's edge is from <see cref="Centre"/>, metres.</summary>
            public readonly float RoadEdge;

            public readonly string Name;
            public readonly uint Seed;

            /// <summary>Its advance sign, if a clear spot was found for one.</summary>
            public readonly AdvanceSign Sign;

            public StationSite(
                Vector3 centre, Vector3 forward, Vector3 outward, float roadEdge, string name, uint seed,
                AdvanceSign sign = default)
            {
                Centre = centre;
                Forward = forward;
                Outward = outward;
                RoadEdge = roadEdge;
                Name = name;
                Seed = seed;
                Sign = sign;
            }

            /// <summary>
            /// The same station with its sign dropped.
            ///
            /// <para>For the one hazard the course cannot see: <c>Sites</c> resolves signs before the
            /// height field exists, so whether a spot is under water is a question only the caller can
            /// answer, and only later.</para>
            /// </summary>
            public StationSite WithoutSign()
            {
                return new StationSite(Centre, Forward, Outward, RoadEdge, Name, Seed);
            }
        }

        /// <summary>How far the sign's post stands from the carriageway's paved edge, metres.</summary>
        private const float SignStandoff = 3.5f;

        private const float SignBoardHalf = 1.5f;
        private const float SignBoardDeep = 0.16f;
        private const float SignBoardTall = 1.8f;

        /// <summary>Bottom edge of the board above the ground, so its top reaches 4 m.</summary>
        private const float SignBoardFoot = 2.2f;

        private const float SignPostHalf = 0.18f;

        /// <summary>
        /// How far below the road line the post is sunk, metres.
        ///
        /// <para>The ground is never queried for this. Within <c>TerrainShape.VergeWidth</c> — 24 m —
        /// of any road sample the field returns a dead-flat shelf at the carriageway's height less
        /// <c>RoadShelfDrop</c>, and a sign 10 m out is well inside that, so its foot is at most a
        /// couple of decimetres out from a straight guess. Burying most of a metre of post swallows
        /// that, and <see cref="AddBox"/> emits no bottom face to give it away.</para>
        /// </summary>
        private const float SignBury = 0.8f;

        /// <summary>
        /// The sign that stands up the road from a station, announcing it.
        ///
        /// <para><b>This is the object that answers "where are the filling stations".</b> The totem at
        /// the entrance only helps somebody already level with the place; by then the decision to pull
        /// in has been made or missed. This one is 250 m back, which is nine seconds at 100 km/h.</para>
        ///
        /// <para>Facing oncoming traffic, which is the whole difference between it and the totem, and
        /// the frame is handed to <see cref="AddBox"/> swapped to get it: the board is 32 cm along the
        /// road and 3 m across it, so its broad faces point up and down the carriageway.</para>
        /// </summary>
        public static void AddAdvanceSign(VegetationMeshBuffer buffer, in AdvanceSign sign)
        {
            if (!sign.Exists)
            {
                return;
            }

            Vector3 foot = sign.Foot - Vector3.up * SignBury;

            AddBox(buffer, StructureSubmesh, foot, sign.Forward, sign.Outward,
                SignPostHalf, SignPostHalf, SignBoardFoot + SignBury);

            Vector3 board = sign.Foot + Vector3.up * SignBoardFoot;

            AddBox(buffer, SignSubmesh, board, sign.Forward, sign.Outward,
                SignBoardDeep, SignBoardHalf, SignBoardTall);

            AddPictogram(buffer, board + Vector3.up * (SignBoardTall * 0.5f),
                sign.Forward, sign.Outward, SignBoardDeep, 0.62f);
        }

        /// <summary>How far out from the paved edge a sign's post stands. Read by the resolver.</summary>
        public static float AdvanceSignStandoff => SignStandoff;

        /// <summary>Lays one station into <paramref name="buffer"/>.</summary>
        public static void AddStation(VegetationMeshBuffer buffer, in StationSite site)
        {
            var random = new PlantRandom(site.Seed);

            AddApron(buffer, site);
            AddCanopy(buffer, site);

            // AddPumps hands back its own dice roll rather than AddBays asking for it again. One
            // PlantRandom drawn in order is what makes a station reproducible, and the price of that is
            // that anything downstream of a roll has to be told the answer: a second PlantRandom(Seed)
            // would draw in a different order and paint an aisle beside an island that is not there.
            bool thirdIsland = AddPumps(buffer, site, ref random);

            AddShop(buffer, site, ref random);
            AddBays(buffer, site, thirdIsland);
            AddTotem(buffer, site);
            PlantPlacement yard = Frame(site);
            AddYard(buffer, yard, site.Seed);
            AddPool(buffer, yard, 0f, -1.5f, 17f, 10.5f, 1f);
            AddPool(buffer, yard, 21f, -11.5f, 7f, 6f, 0.75f);
            AddPool(buffer, yard, -21f, -11.5f, 7f, 6f, 0.75f);
        }

        private static void AddPool(VegetationMeshBuffer buffer, in PlantPlacement p, float x, float z, float rx, float rz, float light)
        {
            const int sides = 14;
            Vector3 centre = p.ToWorld(x, 0.03f, z);
            int mark = buffer.VertexCount;
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides, b = (i + 1) * Mathf.PI * 2f / sides;

                // Kept to the slab, whose edge the outer pools would otherwise hang over.
                float ax = Mathf.Clamp(x + Mathf.Cos(a) * rx, -25.9f, 25.9f), bx = Mathf.Clamp(x + Mathf.Cos(b) * rx, -25.9f, 25.9f);
                float az = Mathf.Clamp(z + Mathf.Sin(a) * rz, -16.9f, 16.9f), bz = Mathf.Clamp(z + Mathf.Sin(b) * rz, -16.9f, 16.9f);
                buffer.AddTriangleFacing(PoolSubmesh, centre, p.ToWorld(bx, 0.03f, bz), p.ToWorld(ax, 0.03f, az), Vector3.up);
            }

            buffer.Occlude(mark, (position, normal) => (position - centre).sqrMagnitude < 0.01f ? light : 0f);
        }

        /// <summary>
        /// The forecourt as a plot: x along the road, z towards it, so <see cref="BuildingKit"/> and
        /// <see cref="Facade"/> build a shop here exactly as they do in a town.
        /// </summary>
        private static PlantPlacement Frame(in StationSite site)
        {
            Vector3 toRoad = -site.Outward;
            return new PlantPlacement(site.Centre, Vector3.up, Mathf.Atan2(toRoad.x, toRoad.z), 1f, site.Seed);
        }

        /// <summary>
        /// The slab, its skirt and the ramp up off the carriageway.
        ///
        /// <para>The skirt is not decoration. A slab with no thickness is a single plane sitting a few
        /// centimetres over the ground, and the raycast wheels find whichever of the two the ray happens
        /// to hit first — so a car crossing the edge drops through it. Boxing the edge in gives the
        /// suspension something continuous to run up.</para>
        /// </summary>
        private static void AddApron(VegetationMeshBuffer buffer, in StationSite site)
        {
            Vector3 along = site.Forward * ApronHalfLength;
            Vector3 across = site.Outward * ApronHalfDepth;
            Vector3 top = site.Centre;

            Vector3 a = top - along - across;
            Vector3 b = top + along - across;
            Vector3 c = top + along + across;
            Vector3 d = top - along + across;

            buffer.AddQuadFacing(ApronSubmesh, a, b, c, d, Vector3.up);

            Vector3 drop = Vector3.down * SkirtDrop;
            AddSkirt(buffer, a, b, drop, -site.Outward);
            AddSkirt(buffer, b, c, drop, site.Forward);
            AddSkirt(buffer, c, d, drop, site.Outward);
            AddSkirt(buffer, d, a, drop, -site.Forward);

            // The way in. A short wedge from the shoulder up to the slab across the whole frontage,
            // rather than two dropped kerbs: a continuous open frontage is what a rural forecourt has,
            // and two throats would be two more places for a wheel to catch on nothing.
            Vector3 lip = site.Centre - site.Outward * (ApronHalfDepth + 2.5f) + Vector3.down * SkirtDrop;
            Vector3 e = lip - along;
            Vector3 f = lip + along;

            buffer.AddQuadFacing(ApronSubmesh, e, f, b, a, Vector3.up);
        }

        private static void AddSkirt(
            VegetationMeshBuffer buffer, Vector3 from, Vector3 to, Vector3 drop, Vector3 outward)
        {
            buffer.AddQuadFacing(ApronSubmesh, from, to, to + drop, from + drop, outward);
        }

        /// <summary>The canopy: a flat deck on four columns, with the fascia that carries the colour.</summary>
        private static void AddCanopy(VegetationMeshBuffer buffer, in StationSite site)
        {
            // Set back from the road so the pumps under it are not on the frontage, and short of the
            // shop behind.
            Vector3 centre = site.Centre + site.Outward * 1.5f;
            Vector3 deck = centre + Vector3.up * CanopyClear;

            AddBox(buffer, StructureSubmesh, deck, site.Forward, site.Outward,
                CanopyHalfLength, CanopyHalfDepth, CanopyDeck);

            // The underside, which AddBox does not give: it emits a top and four sides and no bottom,
            // deliberately, because nothing else in this file is ever seen from below. A canopy is —
            // by a driver who has stopped directly under it, which is the whole point of the object.
            // Without this quad the roof over the pumps is a hole onto the sky with three light strips
            // hanging in it, and at night that reads as a dark soffit rather than as the bug it is.
            Vector3 alongDeck = site.Forward * CanopyHalfLength;
            Vector3 acrossDeck = site.Outward * CanopyHalfDepth;

            buffer.AddQuadFacing(StructureSubmesh,
                deck - alongDeck - acrossDeck, deck - alongDeck + acrossDeck,
                deck + alongDeck + acrossDeck, deck + alongDeck - acrossDeck,
                Vector3.down);

            // The fascia hangs below the deck's edge on all four sides. It is the band of colour that
            // says what this place is from further away than any of the detail under it.
            AddRim(buffer, TrimSubmesh, deck, site.Forward, site.Outward,
                CanopyHalfLength, CanopyHalfDepth, -FasciaDepth);

            // Light in the soffit — three strips, not the whole ceiling.
            //
            // The whole ceiling was tried first, on the reasoning that a forecourt canopy reads as a lit
            // plane at night. It does in life, because the light falls out of it onto everything below.
            // Here it cannot: the lit slot is an unlit material, so a 22-by-11-metre panel of it is 240
            // square metres of pure white filling half the screen the moment the car pulls under, with
            // the pumps in silhouette against it. It looked like a hole in the world rather than like a
            // roof, and no amount of tinting fixes a surface that emits and does not illuminate.
            //
            // Three narrow luminaires are what a real canopy actually has, and they work here for the
            // same reason the town's lamp heads do: small bright things read as lights. About a
            // twentieth of the area, and the soffit around them is the quad above.
            //
            // On the sign slot rather than the lit one, and it took two wrong answers to get here.
            // LitGroup.Lamps is what a lamp head uses, and its day material is M_Lane — the road's own
            // asphalt — because a pool of light has to vanish into the carriageway when it is off. It
            // only vanishes when the surface it is painted on *is* the road; on a pale soffit it is a
            // grey stripe. LitGroup.Windows is not right either: a diffuser that is switched off is
            // white, not near-black glass. What a canopy luminaire actually is, is the same object as
            // the sign — white by day, bright by night, one material for both — so it shares its slot
            // and costs nothing.
            Vector3 soffit = deck - Vector3.up * 0.02f;
            Vector3 a = site.Forward * (CanopyHalfLength - 1.2f);

            for (int i = -1; i <= 1; i++)
            {
                Vector3 across = site.Outward * (i * CanopyHalfDepth * 0.55f);
                Vector3 w = site.Outward * 0.32f;

                buffer.AddQuadFacing(SignSubmesh,
                    soffit - a + across - w, soffit + a + across - w,
                    soffit + a + across + w, soffit - a + across + w,
                    Vector3.down);
            }

            // A thread of light under the fascia, which draws the roof's outline at night.
            AddRim(buffer, SignSubmesh, deck - Vector3.up * FasciaDepth, site.Forward, site.Outward,
                CanopyHalfLength + 0.03f, CanopyHalfDepth + 0.03f, 0.07f);
            AddRim(buffer, StructureSubmesh, deck + Vector3.up * CanopyDeck, site.Forward, site.Outward,
                CanopyHalfLength + 0.12f, CanopyHalfDepth + 0.12f, -0.2f);

            PlantPlacement p = Frame(site);
            for (int i = 0; i < 4; i++)
            {
                float x = ((i & 1) == 0 ? -1f : 1f) * (CanopyHalfLength - 1.6f);
                float z = -1.5f + ((i & 2) == 0 ? -1f : 1f) * (CanopyHalfDepth - 1.2f);

                BuildingKit.Box(buffer, p, StructureSubmesh, x, 0f, z, ColumnHalf, CanopyClear, ColumnHalf);
                BuildingKit.Box(buffer, p, TrimSubmesh, x, 0f, z, ColumnHalf + 0.05f, 1.1f, ColumnHalf + 0.05f);
                BuildingKit.Taper(buffer, p, StructureSubmesh, x, z, ColumnHalf, ColumnHalf, CanopyClear - 0.7f, 0.5f, 0.5f, CanopyClear);
            }
        }

        /// <summary>Two islands under the canopy, two pumps on each.</summary>
        /// <returns>Whether the third island was rolled, which the bay paint has to know.</returns>
        private static bool AddPumps(
            VegetationMeshBuffer buffer, in StationSite site, ref PlantRandom random)
        {
            PlantPlacement p = Frame(site);
            for (int island = -1; island <= 1; island += 2)
            {
                float z = -1.5f + island * 2.6f;
                BuildingKit.Box(buffer, p, StructureSubmesh, 0f, 0f, z, 5f, 0.14f, 1.1f);
                BuildingKit.Box(buffer, p, TrimSubmesh, 0f, 0.14f, z, 4.95f, 0.04f, 1.05f);
                for (int end = -1; end <= 1; end += 2)
                {
                    AddPump(buffer, p, end * 2.4f, z);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        BuildingKit.Drum(buffer, p, SteelSubmesh, 6, end * 4.6f, z + side * 0.75f, 0.09f, 0.09f, 0.18f, 1.05f);
                        BuildingKit.Drum(buffer, p, RedSubmesh, 6, end * 4.6f, z + side * 0.75f, 0.10f, 0.10f, 0.75f, 0.93f);
                    }
                }

                // Squeegee bucket and bin between the pumps.
                BuildingKit.Taper(buffer, p, BlueSubmesh, -0.35f, z, 0.17f, 0.17f, 0.18f, 0.2f, 0.2f, 0.62f, DarkSubmesh);
                BuildingKit.Box(buffer, p, DarkSubmesh, 0.35f, 0.18f, z, 0.22f, 0.85f, 0.22f);
                BuildingKit.Box(buffer, p, GreenSubmesh, 0.35f, 1.03f, z, 0.25f, 0.1f, 0.25f);
            }

            // A third aisle on some of them, between the outer island and the shop's own kerb, so that
            // fourteen stations are not one station fourteen times.
            return random.Chance(0.5f);
        }

        /// <summary>One pump, the same on both of its long sides because a car can stop at either.</summary>
        private static void AddPump(VegetationMeshBuffer buffer, in PlantPlacement p, float x, float z)
        {
            BuildingKit.Box(buffer, p, DarkSubmesh, x, 0.18f, z, 0.58f, 0.12f, 0.36f);
            BuildingKit.Box(buffer, p, StructureSubmesh, x, 0.30f, z, 0.55f, 1.45f, 0.33f);
            BuildingKit.Box(buffer, p, TrimSubmesh, x, 1.75f, z, 0.62f, 0.24f, 0.38f);

            for (int side = 0; side <= 2; side += 2)
            {
                var face = new Facade(buffer, p, side, x, z, 0.55f, 0.33f);
                face.Pane(DarkSubmesh, -0.46f, 1.12f, 0.46f, 1.68f, 0.012f);
                face.Pane(LitSubmesh, -0.38f, 1.36f, 0.38f, 1.62f, 0.02f);
                for (int i = 0; i < 3; i++)
                {
                    float at = -0.32f + i * 0.32f;
                    face.Pane(DarkSubmesh, at - 0.12f, 0.5f, at + 0.12f, 1.05f, 0.012f);
                    face.Slab(i == 0 ? GreenSubmesh : i == 1 ? BlueSubmesh : RedSubmesh, at, 0.78f, 0.07f, 0.2f, 0f, 0.13f);
                    face.Slab(DarkSubmesh, at, 0.42f, 0.018f, 0.36f, 0.05f, 0.09f);
                }
            }
        }

        /// <summary>
        /// The painted aisles, which are what say where to stop.
        ///
        /// <para><b>Per aisle, not per pump.</b> An aisle is exactly one car wide and runs parallel to
        /// the road, so it is the space a car is actually in — and from it a driver can reach a pump on
        /// each hand. Marking the pumps instead would mark two things a car cannot occupy.</para>
        ///
        /// <para>The positions are read off where <see cref="AddPumps"/> put the islands rather than
        /// written down again: the canopy centre is 1.5 m out, the islands sit ±2.6 either side of it
        /// with a 1.1 m half-depth, so in metres from the site centre they occupy −2.2…0.0 and 3.0…5.2,
        /// and the third, when it is rolled, 7.8…10.0. What is left between them is the aisles.</para>
        ///
        /// <para>Each gets two lines down its edges and a bar across the middle. The lines run three
        /// metres past the islands at both ends, which is a lead-in funnel where a car enters — and the
        /// bar divides fore from aft, putting one bay beside each pump. Six triangles an aisle.</para>
        /// </summary>
        private static void AddBays(VegetationMeshBuffer buffer, in StationSite site, bool thirdIsland)
        {
            AddBay(buffer, site, -5.0f, -2.2f);
            AddBay(buffer, site, 0f, 3.0f);

            if (thirdIsland)
            {
                AddBay(buffer, site, 5.2f, 7.8f);
            }
        }

        /// <summary>One aisle's paint, between two island edges given in metres of Outward.</summary>
        private static void AddBay(
            VegetationMeshBuffer buffer, in StationSite site, float low, float high)
        {
            // 24 cm, wider than the 10-to-15 a real bay is painted at. This world is read at speed and
            // from a car, and the same argument the town's markings make about a 14 cm kerb applies:
            // the geometry that is technically correct is below the width at which anything registers.
            const float lineHalf = 0.12f;
            const float inset = 0.10f;
            const float reach = 8f;

            float left = low + inset + lineHalf;
            float right = high - inset - lineHalf;

            AddStripe(buffer, site, left - lineHalf, left + lineHalf, -reach, reach);
            AddStripe(buffer, site, right - lineHalf, right + lineHalf, -reach, reach);
            AddStripe(buffer, site, left, right, -lineHalf, lineHalf);
        }

        /// <summary>
        /// One painted rectangle, laid on the slab.
        ///
        /// <para><b>A constant lift is legitimate here and would not be on a road.</b> The technique is
        /// <c>TownStreetBuilder</c>'s, and so is the trap: paint lifted a flat 1.5 cm over a carriageway
        /// with a 6 cm crown sat <i>underneath</i> the asphalt on every marked street in the town, which
        /// is what commit 08aba1f had to unpick with a height that follows the camber. This slab has no
        /// camber — <see cref="AddApron"/> emits it as a single flat quad and
        /// <c>FuelStationBuilder.AddPadSamples</c> levels the ground under it flat across and level
        /// along — so there is nothing to follow, and that is why the machinery is absent rather than
        /// forgotten.</para>
        ///
        /// <para>Two centimetres, the motorway merge's figure and its argument: it beats the depth
        /// buffer outright and is a twentieth of the suspension's travel at rest, so a raycast wheel
        /// crossing a stripe cannot feel the step.</para>
        ///
        /// <para>Nothing here comes near the entry ramp, and by construction rather than by care: the
        /// paint stays inside ±8 m along and −5…8 across, while the ramp starts at −19.5 across. Nine
        /// metres of flat slab separate them, and it would take <see cref="ApronHalfDepth"/> shrinking
        /// below about 9 to close that.</para>
        /// </summary>
        private static void AddStripe(
            VegetationMeshBuffer buffer,
            in StationSite site,
            float acrossFrom,
            float acrossTo,
            float alongFrom,
            float alongTo)
        {
            const float lift = 0.02f;

            Vector3 top = site.Centre + Vector3.up * lift;

            Vector3 a = top + site.Forward * alongFrom + site.Outward * acrossFrom;
            Vector3 b = top + site.Forward * alongTo + site.Outward * acrossFrom;
            Vector3 c = top + site.Forward * alongTo + site.Outward * acrossTo;
            Vector3 d = top + site.Forward * alongFrom + site.Outward * acrossTo;

            buffer.AddQuadFacing(MarkingSubmesh, a, b, c, d, Vector3.up);
        }

        /// <summary>The shop, at the back of the forecourt with its glazing towards the pumps.</summary>
        private static void AddShop(
            VegetationMeshBuffer buffer, in StationSite site, ref PlantRandom random)
        {
            float w = random.Range(4.2f, 5.4f) + 1.8f;
            const float d = 3.2f;
            const float height = 3.5f;
            const float z = -(ApronHalfDepth - d - 1.6f);
            PlantPlacement p = Frame(site);

            // Its own kerb, which is what people walk to and what keeps a bumper off the glass.
            BuildingKit.Box(buffer, p, StructureSubmesh, 0f, 0f, z + 0.55f, w + 0.5f, 0.14f, d + 0.6f);
            BuildingKit.Walls(buffer, p, StructureSubmesh, 0f, z, w, d, 0f, height);
            BuildingKit.Box(buffer, p, WoodSubmesh, -w + 1.1f, 0.14f, z + d - 0.45f, 1.14f, height - 0.14f, 0.5f);

            var front = new Facade(buffer, p, 0, 0f, z, w, d);
            const int bays = 7;
            float from = -w + 2.4f;
            float bay = (w - 0.3f - from) / bays;
            front.Pane(DarkSubmesh, from - 0.08f, 0.2f, w - 0.22f, 3.02f, 0.03f);
            for (int i = 0; i < bays; i++)
            {
                float a = from + i * bay;
                bool door = i == 2 || i == 3;
                front.Pane(i == 6 ? DarkGlassSubmesh : LitSubmesh, a + 0.05f, door ? 0.2f : 0.55f, a + bay - 0.05f, 2.95f, 0.05f);
                if (door)
                {
                    front.Pane(SteelSubmesh, a + (i == 2 ? bay - 0.17f : 0.1f), 1.0f, a + (i == 2 ? bay - 0.1f : 0.17f), 1.7f, 0.08f);
                }
            }

            // The board over the window, lit, with three shapes on it in place of a name.
            BuildingKit.Box(buffer, p, TrimSubmesh, 0f, 3.12f, z + d + 0.65f, w + 0.4f, 0.62f, 0.75f);
            BuildingKit.Box(buffer, p, DarkSubmesh, 0f, 3.07f, z + d + 0.65f, w + 0.3f, 0.05f, 0.65f);
            var board = new Facade(buffer, p, 0, 0f, z + d + 0.65f, w + 0.4f, 0.75f);
            board.Pane(SignSubmesh, -1.5f, 3.33f, 0.7f, 3.52f, 0.02f);
            board.Pane(SignSubmesh, 0.95f, 3.33f, 1.14f, 3.52f, 0.02f);
            board.Pane(SignSubmesh, 1.3f, 3.33f, 1.49f, 3.52f, 0.02f);
            for (int side = 1; side <= 3; side += 2)
            {
                var flank = new Facade(buffer, p, side, 0f, z, w, d);
                flank.Pane(DarkSubmesh, -1.0f, 1.0f, 1.0f, 2.4f, 0.03f);
                flank.Pane(LitSubmesh, -0.93f, 1.07f, 0.93f, 2.33f, 0.05f);
            }

            AddRim(buffer, StructureSubmesh, p.ToWorld(0f, height, z), site.Forward, site.Outward, w, d, 0.42f);
            Vector3 roof = p.ToWorld(0f, height + 0.05f, z);
            Vector3 along = site.Forward * w;
            Vector3 across = site.Outward * d;
            buffer.AddQuadFacing(DarkSubmesh, roof - along - across, roof + along - across, roof + along + across,
                roof - along + across, Vector3.up);
            BuildingKit.Box(buffer, p, SteelSubmesh, w * 0.4f, height, z - 0.6f, 0.9f, 1.0f, 0.7f);
            BuildingKit.Drum(buffer, p, DarkSubmesh, 8, w * 0.4f, z - 0.6f, 0.45f, 0.45f, height + 1f, height + 1.08f);
            BuildingKit.Box(buffer, p, SteelSubmesh, -w * 0.45f, height, z - 0.8f, 0.5f, 0.75f, 0.5f);

            // What a petrol station sells from the pavement: gas, ice, wood and flowers.
            float shelf = z + d + 0.42f;
            BuildingKit.Box(buffer, p, SteelSubmesh, -w + 0.85f, 0.14f, shelf + 0.1f, 0.62f, 0.08f, 0.3f);
            for (int i = 0; i < 3; i++)
            {
                BuildingKit.Drum(buffer, p, i == 1 ? BlueSubmesh : RedSubmesh, 7, -w + 0.42f + i * 0.42f, shelf + 0.1f, 0.17f, 0.17f, 0.22f, 0.95f);
                BuildingKit.Drum(buffer, p, SteelSubmesh, 6, -w + 0.42f + i * 0.42f, shelf + 0.1f, 0.08f, 0.06f, 0.95f, 1.1f);
            }

            BuildingKit.Box(buffer, p, StructureSubmesh, w - 0.9f, 0.14f, shelf, 0.6f, 0.95f, 0.32f);
            BuildingKit.Box(buffer, p, BlueSubmesh, w - 0.9f, 1.09f, shelf, 0.62f, 0.08f, 0.34f);
            for (int i = 0; i < 4; i++)
            {
                float x = w - 2.05f - i * 0.4f;
                BuildingKit.Taper(buffer, p, SteelSubmesh, x, shelf, 0.12f, 0.12f, 0.14f, 0.16f, 0.16f, 0.5f);
                BuildingKit.Drum(buffer, p, i % 2 == 0 ? RedSubmesh : TrimSubmesh, 5, x, shelf, 0.2f, 0.1f, 0.5f, 0.82f);
            }

            AddWash(buffer, p, (random.Chance(0.5f) ? 1f : -1f) * (w + 4.2f));
        }

        /// <summary>A car wash one bay wide, open towards the pumps. It is big enough to drive into.</summary>
        private static void AddWash(VegetationMeshBuffer buffer, in PlantPlacement p, float x)
        {
            const float half = 2.75f;
            const float z = -12.1f;
            const float deep = 3.6f;
            for (int side = -1; side <= 1; side += 2)
            {
                BuildingKit.Box(buffer, p, StructureSubmesh, x + side * half, 0f, z, 0.2f, 3.9f, deep);
                BuildingKit.Box(buffer, p, BlueSubmesh, x + side * half, 0.7f, z, 0.23f, 0.35f, deep + 0.03f);
                for (int i = 0; i < 2; i++)
                {
                    float bz = z + 1.6f - i * 2.8f;
                    BuildingKit.Drum(buffer, p, i == 0 ? RedSubmesh : BlueSubmesh, 8, x + side * (half - 0.62f), bz, 0.36f, 0.36f, 0.35f, 2.7f);
                    BuildingKit.Drum(buffer, p, SteelSubmesh, 6, x + side * (half - 0.62f), bz, 0.08f, 0.08f, 0f, 3.6f);
                }
            }

            BuildingKit.Box(buffer, p, DarkGlassSubmesh, x, 0f, z - deep + 0.1f, half, 3.6f, 0.05f);
            BuildingKit.Box(buffer, p, StructureSubmesh, x, 3.6f, z, half + 0.2f, 0.35f, deep);
            BuildingKit.Box(buffer, p, TrimSubmesh, x, 3.5f, z + deep, half + 0.35f, 0.7f, 0.14f);
            var board = new Facade(buffer, p, 0, x, z + deep, half + 0.35f, 0.14f);
            for (int i = -1; i <= 1; i++)
            {
                // Three drops.
                float at = i * 0.7f;
                board.Pane(SignSubmesh, at - 0.13f, 3.64f, at + 0.13f, 3.88f, 0.02f);
                board.Triangle(SignSubmesh, new Vector2(at - 0.13f, 3.88f), new Vector2(at + 0.13f, 3.88f), new Vector2(at, 4.08f), 0.02f);
            }
        }

        /// <summary>What stands round the edge of the slab. Nothing on the frontage, which is the way in.</summary>
        private static void AddYard(VegetationMeshBuffer buffer, in PlantPlacement p, uint seed)
        {
            var random = new PlantRandom(seed ^ 0x51ed270bu);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 5; i++)
                {
                    float z = -15.2f + i * 2.9f;
                    float h = random.Range(0.75f, 1.05f);
                    BuildingKit.Box(buffer, p, StructureSubmesh, side * 25.3f, 0f, z, 0.5f, 0.3f, 1.42f);
                    BuildingKit.Taper(buffer, p, GreenSubmesh, side * 25.3f, z, 0.42f, 1.32f, 0.3f, 0.34f, 1.2f, h + 0.2f, GreenSubmesh);
                }

                // Lamp standards at the two back corners.
                BuildingKit.Box(buffer, p, SteelSubmesh, side * 21f, 0f, -14.6f, 0.09f, 7f, 0.09f);
                BuildingKit.Box(buffer, p, SteelSubmesh, side * 21f, 6.9f, -13.6f, 0.07f, 0.1f, 1.1f);
                BuildingKit.Box(buffer, p, DarkSubmesh, side * 21f, 6.86f, -12.6f, 0.26f, 0.14f, 0.5f);
                Vector3 a = p.ToWorld(side * 21f - 0.2f, 6.85f, -13.0f), b = p.ToWorld(side * 21f + 0.2f, 6.85f, -13.0f);
                Vector3 c = p.ToWorld(side * 21f + 0.2f, 6.85f, -12.2f), d = p.ToWorld(side * 21f - 0.2f, 6.85f, -12.2f);
                buffer.AddQuadFacing(SignSubmesh, a, b, c, d, Vector3.down);
            }

            // Air and water, and the bins behind.
            float at = random.Chance(0.5f) ? 17f : -17f;
            BuildingKit.Box(buffer, p, StructureSubmesh, at, 0f, -8.2f, 1.1f, 0.14f, 0.7f);
            BuildingKit.Box(buffer, p, RedSubmesh, at - 0.45f, 0.14f, -8.2f, 0.26f, 1.35f, 0.24f);
            BuildingKit.Box(buffer, p, BlueSubmesh, at + 0.45f, 0.14f, -8.2f, 0.26f, 1.35f, 0.24f);
            for (int i = -1; i <= 1; i += 2)
            {
                var face = new Facade(buffer, p, 0, at + i * 0.45f, -8.2f, 0.26f, 0.24f);
                face.Pane(SignSubmesh, -0.16f, 1.0f, 0.16f, 1.34f, 0.02f);
            }

            for (int i = 0; i < 3; i++)
            {
                float x = -at + (i - 1) * 1.15f;
                BuildingKit.Taper(buffer, p, i == 0 ? GreenSubmesh : i == 1 ? BlueSubmesh : DarkSubmesh, x, -15.4f, 0.45f, 0.42f, 0.1f, 0.52f, 0.5f, 1.15f);
                BuildingKit.Taper(buffer, p, DarkSubmesh, x, -15.4f, 0.55f, 0.53f, 1.15f, 0.42f, 0.3f, 1.35f, DarkSubmesh);
            }
        }

        /// <summary>
        /// The sign by the road.
        ///
        /// <para>The most important object on the forecourt and the only one sized for distance rather
        /// than for realism. A station the driver sees only once they are level with it is a station they
        /// have already passed, so the panel goes up where it clears the canopy and everything the
        /// vegetation keep-out has left standing behind it.</para>
        /// </summary>
        private static void AddTotem(VegetationMeshBuffer buffer, in StationSite site)
        {
            Vector3 foot = site.Centre
                           - site.Outward * (ApronHalfDepth - 2f)
                           + site.Forward * (ApronHalfLength - 4f);

            for (int side = -1; side <= 1; side += 2)
            {
                AddBox(buffer, SteelSubmesh, foot + site.Outward * (side * 1.2f), site.Forward, site.Outward,
                    0.12f, 0.12f, TotemHeight - 1.8f);
            }

            AddBox(buffer, StructureSubmesh, foot, site.Forward, site.Outward, 0.45f, 1.7f, 0.3f);

            // The prices, as a board has them: a colour for the fuel and a lit row of figures nobody can read
            // at this distance in life either.
            Vector3 prices = foot + Vector3.up * (TotemHeight - 4.2f);
            AddBox(buffer, DarkSubmesh, prices, site.Forward, site.Outward, 0.14f, 1.5f, 2.35f);
            for (int row = 0; row < 3; row++)
            {
                Vector3 line = prices + Vector3.up * (0.22f + row * 0.72f);
                AddBox(buffer, row == 0 ? RedSubmesh : row == 1 ? BlueSubmesh : GreenSubmesh,
                    line - site.Outward * 0.95f, site.Forward, site.Outward, 0.17f, 0.32f, 0.46f);
                for (int digit = 0; digit < 3; digit++)
                {
                    AddBox(buffer, SignSubmesh, line + site.Outward * (0.05f + digit * 0.5f) + Vector3.up * 0.05f,
                        site.Forward, site.Outward, 0.16f, digit == 2 ? 0.1f : 0.17f, digit == 2 ? 0.2f : 0.36f);
                }
            }

            AddBox(buffer, TrimSubmesh, foot + Vector3.up * TotemHeight, site.Forward, site.Outward, 0.2f, 1.6f, 0.22f);

            Vector3 panel = foot + Vector3.up * (TotemHeight - 1.8f);

            // Broadside to the road — and it was not, which is half of why nobody could find these.
            //
            // AddBox's halfLength runs along `forward`, so the first version's 1.5 by 0.16 made a slab
            // 3 m long down the road and 32 cm across it: broad faces pointing at the verge, and a
            // sixteen-centimetre edge presented to the only person who was ever going to read it. The
            // comment said broadside and the geometry did the opposite. Swapped, it is 32 cm along the
            // road and 3 m across, which is a sign.
            AddBox(buffer, SignSubmesh, panel, site.Forward, site.Outward, 0.16f, 1.5f, 1.8f);

            AddPictogram(buffer, panel + Vector3.up * 0.9f, site.Forward, site.Outward, 0.16f, 0.82f);
        }

        /// <summary>
        /// The pump symbol, standing proud of a sign face.
        ///
        /// <para><b>A bright blank rectangle says "something is coming"; it does not say "fuel".</b>
        /// This world has bright rectangles in it already — lit windows, the totem, the shop front — so
        /// a face with nothing on it is one more of those. There is no text to draw with: nothing in
        /// this project renders a glyph in world space, and an atlas for four signs would be an art
        /// pipeline for four signs.</para>
        ///
        /// <para>So it is three boxes in the dark trim colour, in the proportions the HUD's own pump
        /// glyph settled on — see <c>HorizonAssetUtility.GlyphAlpha</c>'s "fuel" case, whose numbers
        /// were arrived at by drawing it and looking at it at forty units and again at twenty. A body,
        /// the hose arm beside it, and a plinth. Standing 4 cm off the face, which is the same trick
        /// <c>TrafficSignalMeshes.LensProud</c> uses at 1.2 cm and for the same reason: two coplanar
        /// surfaces are two surfaces fighting for the depth buffer.</para>
        /// </summary>
        /// <param name="faceHalfDepth">
        /// Half the thickness of the panel this sits on, metres. It has to be passed in and not guessed:
        /// the symbol goes <i>proud of the face</i>, and a version that measured from the panel's centre
        /// instead put every bar inside the sign, where they were rendered exactly as asked and seen by
        /// nobody.
        /// </param>
        /// <param name="scale">Half-height of the symbol, metres. It is drawn to a unit square.</param>
        private static void AddPictogram(
            VegetationMeshBuffer buffer,
            Vector3 centre,
            Vector3 forward,
            Vector3 outward,
            float faceHalfDepth,
            float scale)
        {
            const float proud = 0.05f;
            float standOff = faceHalfDepth + proud * 0.5f;

            // Both faces of the sign carry it, so it reads whichever way the sign is turned.
            for (int face = -1; face <= 1; face += 2)
            {
                Vector3 at = centre + forward * (standOff * face);

                // Body, hose arm, plinth — laid out across `outward`, because that is the sign's width.
                AddSymbolBar(buffer, at, forward, outward, proud, -0.28f * scale, 0.02f, 0.30f * scale, 0.58f * scale);
                AddSymbolBar(buffer, at, forward, outward, proud, 0.40f * scale, 0.02f, 0.08f * scale, 0.44f * scale);
                AddSymbolBar(buffer, at, forward, outward, proud, -0.28f * scale, -0.62f * scale, 0.40f * scale, 0.10f * scale);
            }
        }

        /// <summary>One bar of the pump symbol: a flat box standing off the sign's face.</summary>
        private static void AddSymbolBar(
            VegetationMeshBuffer buffer,
            Vector3 faceCentre,
            Vector3 forward,
            Vector3 outward,
            float thickness,
            float across,
            float up,
            float halfAcross,
            float halfUp)
        {
            Vector3 at = faceCentre + outward * across + Vector3.up * (up - halfUp);

            AddBox(buffer, TrimSubmesh, at, forward, outward, thickness * 0.5f, halfAcross, halfUp * 2f);
        }

        /// <summary>
        /// A box standing on <paramref name="foot"/> and rising <paramref name="height"/>.
        ///
        /// <para>The geometry moved onto <see cref="VegetationMeshBuffer.AddBox"/> when
        /// <c>RoadSignBuilder</c> turned out to be made of the same shape; this stays as the spelling
        /// the forty-odd call sites in this file already use.</para>
        /// </summary>
        private static void AddBox(
            VegetationMeshBuffer buffer,
            int submesh,
            Vector3 foot,
            Vector3 forward,
            Vector3 outward,
            float halfLength,
            float halfDepth,
            float height)
        {
            buffer.AddBox(submesh, foot, forward, outward, halfLength, halfDepth, height);
        }

        /// <summary>
        /// A band round the four edges of a rectangle, hanging below it or standing above it.
        ///
        /// <para>Negative <paramref name="height"/> hangs — that is the canopy fascia; positive stands,
        /// which is the shop's parapet. One helper because they are the same four quads.</para>
        /// </summary>
        private static void AddRim(
            VegetationMeshBuffer buffer,
            int submesh,
            Vector3 top,
            Vector3 forward,
            Vector3 outward,
            float halfLength,
            float halfDepth,
            float height)
        {
            Vector3 a = forward * halfLength;
            Vector3 d = outward * halfDepth;
            Vector3 rise = Vector3.up * height;

            Vector3 c0 = top - a - d;
            Vector3 c1 = top + a - d;
            Vector3 c2 = top + a + d;
            Vector3 c3 = top - a + d;

            buffer.AddQuadFacing(submesh, c0, c1, c1 + rise, c0 + rise, -outward);
            buffer.AddQuadFacing(submesh, c2, c3, c3 + rise, c2 + rise, outward);
            buffer.AddQuadFacing(submesh, c1, c2, c2 + rise, c1 + rise, forward);
            buffer.AddQuadFacing(submesh, c3, c0, c0 + rise, c3 + rise, -forward);
        }

        /// <summary>
        /// A flat panel facing across the road, double-sided.
        ///
        /// <para>Double-sided because these are glazing and displays, which are seen from both hands, and
        /// a single quad seen from behind is a hole. Cheaper than boxing them at this size.</para>
        /// </summary>
        private static void AddPanel(
            VegetationMeshBuffer buffer,
            int submesh,
            Vector3 centre,
            Vector3 forward,
            Vector3 outward,
            float halfLength,
            float offset,
            float halfHeight)
        {
            Vector3 at = centre - outward * offset;
            Vector3 a = forward * halfLength;
            Vector3 up = Vector3.up * halfHeight;

            buffer.AddDoubleSided(submesh, at - a - up, at + a - up, at + a + up);
            buffer.AddDoubleSided(submesh, at - a - up, at + a + up, at - a + up);
        }
    }
}

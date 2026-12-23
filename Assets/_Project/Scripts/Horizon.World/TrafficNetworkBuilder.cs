using System.Collections.Generic;
using UnityEngine;

namespace Horizon.World
{
    /// <summary>
    /// Turns a finished <see cref="StreetNetwork"/> and the trunk road it hangs off into the lanes and
    /// turn connectors ambient traffic drives on.
    ///
    /// <para>Runs at edit time, after <see cref="StreetJunctionBuilder.ResolveTrims"/>, because a lane
    /// runs between the same trim points the ribbon does — the stretch between the trim point and the
    /// node belongs to the junction pad, and that is exactly the stretch a turn connector covers.</para>
    ///
    /// <para><b>The trunk road is in here too, and that is most of what this file is.</b> A town with
    /// traffic on its streets and none on the road through it is a town nobody drives to, and the pass is
    /// where the player spends nearly all of their time. It is cut into one lane pair per stretch between
    /// junctions, so a junction is the same object it is in the town — a place where lanes end and
    /// connectors take over — rather than a special case anything has to know about.</para>
    ///
    /// <para>In <c>Horizon.World</c> alongside the street graph it reads, not in the editor assembly:
    /// nothing here touches <c>UnityEditor</c>, and the lane maths is the sort of thing a route validator
    /// and a runtime director should both be able to see. Saving the result as an asset is the setup
    /// tool's business.</para>
    /// </summary>
    public static class TrafficNetworkBuilder
    {
        /// <summary>
        /// One more road chained onto the end of the last one, for traffic purposes.
        ///
        /// <para><b>A list rather than two more parameters, because the chain got long.</b> The trunk road
        /// runs into the country road runs into the Kalkgrat runs into the Meerenge — four courses that are
        /// one drive — and each of the first two arrived as its own pair of arguments. Past two that stops
        /// scaling, and every one of them is handled identically: one junction where it runs out, and one
        /// lane each way from the previous road's end node to it.</para>
        /// </summary>
        public readonly struct OnwardRoad
        {
            public readonly IRoadPath Path;
            public readonly RoadShape Shape;

            /// <summary>
            /// The settlement whose junctions cut this road, as an index into the networks handed to
            /// <see cref="Build"/>, or −1 for a road with no town on it.
            ///
            /// <para><b>This is a field because it was a comment, and the comment went stale.</b> Every
            /// onward road was handed <c>null</c> for its network, justified by a note saying none of
            /// them had a settlement whose junctions could cut it. That was true when it was written and
            /// stopped being true the day Yalıköy was hung off its own seafront: four <c>OnTrunkRoad</c>
            /// quay nodes, none of them cutting anything, so the front was one unbroken lane pair past
            /// all four and <c>AddConnectors</c> could build no turn between the village and its own
            /// harbour. The traffic drove through the place without ever entering it.</para>
            ///
            /// <para>An index rather than the network itself, so it is the same handle the rest of this
            /// method uses and <c>nodeOffset</c> applies to it without a second lookup.</para>
            /// </summary>
            public readonly int Town;

            public OnwardRoad(IRoadPath path, in RoadShape shape, int town = -1)
            {
                Path = path;
                Shape = shape;
                Town = town;
            }
        }

        /// <summary>
        /// A road that leaves another one part way along it, rather than carrying on from its end.
        ///
        /// <para><b>This is the thing <see cref="OnwardRoad"/> is not.</b> That struct chains: each road
        /// begins at the node the one before it finished on, which makes the whole world one drive and
        /// gives a car exactly one thing to do at every join. A fork is a node with three edges, and
        /// until there was one the ring through Hochstadt was drawn, driveable and empty — traffic ran
        /// Ebental → Kalkgrat and nothing ever turned off.</para>
        ///
        /// <para><b>Nothing new had to be invented for it, which is worth saying because this file used
        /// to claim otherwise.</b> A lane already carries an entry node and an exit node, and
        /// <c>AddConnectors</c> already builds one turn per pair of lanes meeting at a shared node — so a
        /// fork is a cut in the parent's lane pair, a node at the cut, and the branch's own pair ending
        /// there. The same realisation <c>AddInterchangeLanes</c> records about the on-ramp.</para>
        ///
        /// <para><b>The parent is named by reference and not by an index.</b> Every road in this build
        /// arrives here as an <c>IRoadPath</c> and the caller holds the same object, so matching on
        /// identity cannot be got wrong — where an index into a chain that has grown to five entries
        /// would silently cut the road next to the one meant. <see cref="Build"/> errors if the parent is
        /// not a road it laid lanes down.</para>
        /// </summary>
        public readonly struct BranchRoad
        {
            /// <summary>The branch itself, walked from its far end towards the fork.</summary>
            public readonly IRoadPath Path;

            public readonly RoadShape Shape;

            /// <summary>The road it leaves, by reference — the very object handed to <see cref="Build"/>.</summary>
            public readonly IRoadPath Leaves;

            /// <summary>How far along that road the mouth is. The course's own junction mark.</summary>
            public readonly float LeavesAt;

            /// <summary>
            /// The parent's cross-section, which is half of how wide the mouth is.
            ///
            /// <para>Carried rather than looked up, because nothing here maps a path to a shape and
            /// <c>TrunkForkBuilder.MouthHalfWidth</c> needs both — and its own remarks record what
            /// sizing a mouth from the branch alone cost: on a circuit it returned a bell narrower at
            /// its widest than the road it opened onto.</para>
            /// </summary>
            public readonly RoadShape LeavesShape;

            /// <summary>
            /// The settlement the branch's far end arrives in, as an index into the networks, or −1.
            ///
            /// <para>A real node and not a synthetic one wherever there is one to use, for the reason
            /// <c>joinsATown</c> gives about the motorway: two junctions in the same place give the
            /// traffic nothing to do at the end of the road but turn round.</para>
            /// </summary>
            public readonly int EndTown;

            /// <summary>That settlement's own node index, before <c>nodeOffset</c> is applied.</summary>
            public readonly int EndNode;

            public BranchRoad(
                IRoadPath path, in RoadShape shape,
                IRoadPath leaves, in RoadShape leavesShape, float leavesAt,
                int endTown = -1, int endNode = -1)
            {
                Path = path;
                Shape = shape;
                Leaves = leaves;
                LeavesShape = leavesShape;
                LeavesAt = leavesAt;
                EndTown = endTown;
                EndNode = endNode;
            }
        }

        /// <summary>
        /// A road that comes down onto the westbound carriageway over an acceleration lane.
        ///
        /// <para>Every ramp here points with the traffic it joins, so a car can come off one and none can turn
        /// into one: it would have to go round in the mouth, against whoever is coming down. What drives up such
        /// a road has started on it.</para>
        /// </summary>
        public readonly struct Interchange
        {
            /// <summary>The road, walked away from the motorway.</summary>
            public readonly IRoadPath Path;

            public readonly RoadShape Shape;

            /// <summary>Where its end cap and the end of its wedge lie, along the median.</summary>
            public readonly float Cap;

            public readonly float Merge;

            /// <summary>
            /// How far up the road the slip road begins, or nought where all of it is one. Above that it is an
            /// ordinary road with a lane each way, and dead at its far end.
            /// </summary>
            public readonly float SlipLength;

            /// <summary>Its limit above there, m/s.</summary>
            public readonly float Speed;

            public Interchange(
                IRoadPath path, in RoadShape shape, float cap, float merge, float slipLength = 0f, float speed = 0f)
            {
                Path = path;
                Shape = shape;
                Cap = cap;
                Merge = merge;
                SlipLength = slipLength;
                Speed = speed;
            }
        }

        /// <summary>Where one end of a <see cref="LinkRoad"/> hangs on what is already there.</summary>
        public readonly struct Joint
        {
            /// <summary>The road it is on, or null for a town's node and for a dead end.</summary>
            public readonly IRoadPath Road;

            public readonly RoadShape Shape;

            /// <summary>How far along that road, or less than nothing for wherever its own lanes stop.</summary>
            public readonly float At;

            public readonly int Town;

            public readonly int Node;

            private Joint(IRoadPath road, in RoadShape shape, float at, int town, int node)
            {
                Road = road;
                Shape = shape;
                At = at;
                Town = town;
                Node = node;
            }

            /// <summary>In the middle of a road that is driven past it.</summary>
            public static Joint Fork(IRoadPath road, in RoadShape shape, float at) => new Joint(road, shape, at, -1, -1);

            /// <summary>Where another road's lanes stop. The shape is what to keep clear of, or none to run straight on.</summary>
            public static Joint EndOf(IRoadPath road, RoadShape shape = default) => new Joint(road, shape, -1f, -1, -1);

            public static Joint Gate(int town, int node) => new Joint(null, default, -1f, town, node);

            public static Joint Nowhere => new Joint(null, default, -1f, -1, -1);
        }

        /// <summary>
        /// A road that joins two others, and what the rings are closed with. A <see cref="BranchRoad"/> hangs on
        /// a chain by one end and on a town by the other; this can hang on anything by both.
        /// </summary>
        public readonly struct LinkRoad
        {
            public readonly IRoadPath Path;

            public readonly RoadShape Shape;

            public readonly Joint Start;

            public readonly Joint End;

            /// <summary>Where its lanes stop. Past it there is still road, and nothing drives on it.</summary>
            public readonly float LanesTo;

            /// <summary>Kept clear at that end, because another link opens there, metres.</summary>
            public readonly float EndGap;

            public readonly float Speed;

            /// <summary>Two lanes each way.</summary>
            public readonly bool Wide;

            public LinkRoad(IRoadPath path, in RoadShape shape, Joint start, Joint end, float speed,
                bool wide = false, float lanesTo = -1f, float endGap = 0f)
            {
                Path = path;
                Shape = shape;
                Start = start;
                End = end;
                Speed = speed;
                Wide = wide;
                LanesTo = lanesTo < 0f ? path.Length : lanesTo;
                EndGap = endGap;
            }
        }

        /// <summary>
        /// One place a road's lane pair has to be broken, and how much room the mouth there takes.
        ///
        /// <para>A town entrance produces one of these from the street graph and a fork produces one
        /// from a <see cref="BranchRoad"/>; <see cref="AddTrunkLanes"/> cannot tell them apart and does
        /// not need to. That is the point of the type: the alternative is a second cut loop beside the
        /// first, with its own sort, agreeing with it until one of them is changed.</para>
        /// </summary>
        private readonly struct TrunkCut
        {
            public readonly int Node;
            public readonly float At;
            public readonly float Gap;

            public TrunkCut(int node, float at, float gap)
            {
                Node = node;
                At = at;
                Gap = gap;
            }
        }

        /// <summary>Target spacing between lane samples, metres.</summary>
        private const float SampleSpacing = 2.5f;

        /// <summary>
        /// How far from the centreline a lane runs, as a fraction of the carriageway's half-width.
        ///
        /// Half, which puts a car in the middle of its own side. Not further out: town streets here are
        /// 7.8 m wide kerb to kerb at their narrowest, and a lane at 0.75 would put a 2.9 m car's flank
        /// within a handspan of the kerb on every alley in the place. It is also the offset the player's
        /// own car is spawned at, so the two agree about where a lane is.
        /// </summary>
        private const float LaneOffset = 0.5f;

        /// <summary>
        /// A lane is lifted this far above the carriageway it follows, metres.
        ///
        /// The director adds the car's own ride height on top; this is only enough to keep a baked
        /// polyline off a surface that is itself interpolated, so a validator comparing the two is not
        /// measuring rounding.
        /// </summary>
        private const float SurfaceClearance = 0.02f;

        /// <summary>Speed limit on a town street, metres per second. Eleven is about 40 km/h.</summary>
        private const float StreetSpeed = 11f;

        /// <summary>
        /// And per kind of street, because one number for all of them was wrong in both directions.
        ///
        /// <para>Every town street was baked at <see cref="StreetSpeed"/>, which made a four-lane
        /// boulevard and a back alley behind a barn the same road as far as the traffic was concerned.
        /// Two things were wrong with that. The visible one is that a city's main avenue should move
        /// faster than a lane you can touch both walls of. The invisible one matters more: the turn a
        /// car takes at a junction is now weighted by where it leads, and with one speed everywhere that
        /// weighting had nothing to weigh — a boulevard and a dead-end stub scored identically.</para>
        ///
        /// <para>The spread is small on purpose. These are all 25–45 km/h; the point is the ordering,
        /// not the numbers, and a town where the traffic differs by more than that reads as a race
        /// track with pavements.</para>
        /// </summary>
        private static float StreetSpeedFor(TownStreetKind kind)
        {
            switch (kind)
            {
                case TownStreetKind.Boulevard: return 12.5f;
                case TownStreetKind.CityStreet: return 11.5f;
                case TownStreetKind.Avenue: return 10f;
                case TownStreetKind.HighStreet: return 9f;
                case TownStreetKind.Lane: return 9f;
                case TownStreetKind.SquareEdge: return 8f;
                case TownStreetKind.Alley: return 7f;
                default: return StreetSpeed;
            }
        }

        /// <summary>
        /// And on the trunk road. Nineteen is about 70 km/h — a country-road speed, quick enough that
        /// meeting a car on the pass is a moment rather than an obstacle, and slow enough that the player
        /// overtakes rather than being overtaken.
        /// </summary>
        private const float TrunkSpeed = 19f;

        /// <summary>What a car does to its speed to take a junction, as a fraction of the slower lane's.</summary>
        private const float ConnectorSpeedFactor = 0.7f;

        private const float MinimumConnectorSpeed = 6f;

        /// <summary>
        /// The least a stretch of trunk road between two junctions may be, metres.
        ///
        /// Two mouths closer together than the sum of their reaches would leave a lane of negative length
        /// between them, which the director would hand a car onto and back off in the same frame. The
        /// layout's junctions are sixty metres apart at their closest, so this is a guard rather than a
        /// thing that happens.
        /// </summary>
        private const float MinimumTrunkLane = 6f;

        /// <summary>
        /// Speed on the on-ramp, metres per second. Twenty-two is about 80 km/h.
        ///
        /// <para>Between the trunk road's 19 and the nearside motorway lane's, because that is what the
        /// lane is for: the loop is taken at country-road speed and the straight after it exists so a car
        /// arrives at the carriageway doing something close to what is already on it. A ramp at trunk
        /// speed puts a 70 km/h car into 110 km/h traffic, which the merge connector then has to
        /// absorb.</para>
        /// </summary>
        private const float RampSpeed = 22f;

        /// <summary>
        /// Builds the routes.
        ///
        /// <para>Two directed lanes per street and per stretch of trunk road, and one connector per legal
        /// turn at every junction. The one turn that is excluded is the U-turn — a car that arrives at a
        /// crossroads and reverses direction reads as a mistake even when it is legal — <b>unless there is
        /// nothing else to do</b>, which is the case at a dead end and at both ends of the trunk road,
        /// where the alternative is a car parked forever on the last lane it reached.</para>
        /// </summary>
        /// <param name="highway">
        /// The motorway's <b>median</b> line, or null. Never itself paved — the carriageways are offsets
        /// off it, and so are the lanes.
        /// </param>
        public static TrafficNetwork Build(
            IReadOnlyList<StreetNetwork> networks,
            IRoadPath trunk,
            in RoadShape trunkShape,
            IRoadPath highway = null,
            RoadShape highwayShape = default,
            float carriagewayOffset = 0f,
            int highwayEndTown = -1,
            int highwayEndNode = -1,
            IReadOnlyList<Interchange> interchanges = null,
            IReadOnlyList<TrafficSignalPlan> signalPlans = null,
            IRoadPath coast = null,
            RoadShape coastShape = default,
            int coastEndTown = -1,
            int coastEndNode = -1,
            IRoadPath country = null,
            RoadShape countryShape = default,
            IReadOnlyList<OnwardRoad> onward = null,
            IReadOnlyList<BranchRoad> branches = null,
            RoadShape highwayEastShape = default,
            IReadOnlyList<LinkRoad> links = null)
        {
            var lanes = new LaneBuffer();

            // Node indices run through every settlement in turn, so a street's own FromNode/ToNode has to
            // be shifted by however many nodes came before its town. Everything downstream — connectors,
            // give-way tokens, the exit table — sees one flat numbering and needs to know nothing about
            // which town a junction belongs to.
            var nodeOffset = new int[networks.Count];
            int nodeCount = 0;

            for (int i = 0; i < networks.Count; i++)
            {
                nodeOffset[i] = nodeCount;
                nodeCount += networks[i].Nodes.Count;
            }

            // Four synthetic junctions past the end of the street graphs: one for each end of the trunk
            // road, and two for the motorway. They carry no geometry — they exist so a road's open ends
            // are places where a lane ends and a connector begins, like every other junction here, rather
            // than a case the exit table has to special-case.
            int roadStartNode = nodeCount;
            int roadEndNode = nodeCount + 1;
            int highwayWestNode = nodeCount + 2;
            int highwayEastNode = nodeCount + 3;
            nodeCount += 4;

            // And one where the country road runs out. It needs a junction only at that end: the other
            // end is the trunk road's own far end, the same metre of tarmac and therefore the same node,
            // which is how the coast road joins the motorway and how the two become one drive rather
            // than two roads that happen to touch.
            bool continues = country != null && trunk != null;

            int countryEndNode = -1;
            if (continues)
            {
                countryEndNode = nodeCount;
                nodeCount += 1;
            }

            // And a fifth where the ramp meets the motorway, when there is one. It is a junction in every
            // sense the rest of this file means: lanes end there and connectors take over, which is what
            // turns two roads arriving at the same place into traffic that gives way to itself.
            // And one apiece for whatever carries on past the country road. Same shape as the line
            // above and for the same reason: each of these joins the previous one at a node they share,
            // so the whole chain is one drive rather than a row of roads that happen to touch.
            int onwardCount = continues && onward != null ? onward.Count : 0;
            var onwardEndNode = new int[onwardCount];

            for (int i = 0; i < onwardCount; i++)
            {
                onwardEndNode[i] = nodeCount;
                nodeCount += 1;
            }

            // And two apiece for whatever forks off one of them. The mouth is a junction like any other
            // — a lane ends there and connectors take over — and the far end is one too, unless it lands
            // on a town's own gateway, in which case it is that node and the branch's traffic drives
            // into the place rather than turning round outside it.
            int branchCount = branches != null ? branches.Count : 0;
            var branchForkNode = new int[branchCount];
            var branchEndNode = new int[branchCount];
            var branchLands = new bool[branchCount];

            for (int i = 0; i < branchCount; i++)
            {
                branchForkNode[i] = nodeCount;
                nodeCount += 1;

                int town = branches[i].EndTown;
                branchLands[i] = town >= 0 && town < networks.Count
                                 && branches[i].EndNode >= 0
                                 && branches[i].EndNode < networks[town].Nodes.Count;

                if (branchLands[i])
                {
                    branchEndNode[i] = nodeOffset[town] + branches[i].EndNode;
                }
                else
                {
                    branchEndNode[i] = nodeCount;
                    nodeCount += 1;
                }
            }

            // The far one first, which is the order a car on the westbound carriageway comes to them in.
            var joins = new List<Interchange>();
            for (int i = 0; highway != null && interchanges != null && i < interchanges.Count; i++)
            {
                if (interchanges[i].Path != null && interchanges[i].Merge >= 0f
                    && interchanges[i].Merge < highway.Length)
                {
                    joins.Add(interchanges[i]);
                }
            }

            joins.Sort((x, y) => y.Merge.CompareTo(x.Merge));

            var joinNode = new int[joins.Count];
            var slipNode = new int[joins.Count];
            var topNode = new int[joins.Count];

            for (int i = 0; i < joins.Count; i++)
            {
                joinNode[i] = nodeCount++;
                slipNode[i] = joins[i].SlipLength > 0f ? nodeCount++ : roadStartNode;
                topNode[i] = joins[i].SlipLength > 0f ? nodeCount++ : -1;
            }

            // Unless the motorway ends somewhere real. Where it runs into a city, its far end and that
            // city's gateway are the same junction — not two junctions in the same place — and that
            // single fact is the whole of how the two networks join: AddConnectors works by node, so it
            // then builds the turns from all four nearside lanes into the boulevard by itself. With a
            // synthetic node there instead, the motorway's traffic has nothing to do at the end of the
            // road but turn round, which is what it was doing.
            // Where the lanes of each road stop, for a link to carry on from.
            var endOf = new Dictionary<IRoadPath, int>();
            if (continues)
            {
                endOf[country] = countryEndNode;
            }

            for (int i = 0; i < onwardCount; i++)
            {
                endOf[onward[i].Path] = onwardEndNode[i];
            }

            for (int i = 0; i < joins.Count; i++)
            {
                if (topNode[i] >= 0)
                {
                    endOf[joins[i].Path] = topNode[i];
                }
            }

            int linkCount = links != null ? links.Count : 0;
            var linkStart = new int[linkCount];
            var linkEnd = new int[linkCount];
            var linkNodes = new List<(int Node, Vector3 At)>();
            var linkForks = new List<(IRoadPath Road, TrunkCut Cut)>();

            for (int i = 0; i < linkCount; i++)
            {
                LinkRoad link = links[i];
                linkStart[i] = NodeAt(link.Start, link, 0f);
                linkEnd[i] = NodeAt(link.End, link, link.LanesTo);
                endOf[link.Path] = linkEnd[i];
            }

            int NodeAt(in Joint joint, in LinkRoad link, float along)
            {
                if (joint.Town >= 0)
                {
                    return nodeOffset[joint.Town] + joint.Node;
                }

                if (joint.Road != null && joint.At < 0f)
                {
                    if (endOf.TryGetValue(joint.Road, out int known))
                    {
                        return known;
                    }

                    Debug.LogError("[Horizon] Traffic: a link was told to carry on from the end of a road that "
                                   + "has none here. The links are read in order, so what it hangs on has to "
                                   + "come before it.");
                }

                int node = nodeCount++;
                bool fork = joint.Road != null && joint.At >= 0f;
                linkNodes.Add((node, fork
                    ? joint.Road.GetPositionAtDistance(joint.At)
                    : link.Path.GetPositionAtDistance(along)));

                if (fork)
                {
                    linkForks.Add((joint.Road, new TrunkCut(node, joint.At,
                        TrunkForkBuilder.MouthHalfWidth(link.Shape, joint.Shape))));
                }

                return node;
            }

            bool joinsATown = highwayEndTown >= 0 && highwayEndTown < networks.Count
                              && highwayEndNode >= 0
                              && highwayEndNode < networks[highwayEndTown].Nodes.Count;

            if (joinsATown)
            {
                highwayEastNode = nodeOffset[highwayEndTown] + highwayEndNode;
            }

            // The coast road is a second road that runs out of one network and into another, and it needs
            // no synthetic junction at either end: it <i>starts</i> where the motorway starts — the same
            // metre of tarmac, so the same node — and it ends on the town's own gateway. Two real nodes,
            // and AddConnectors builds the turns at both from the lanes that meet there.
            bool coastJoinsATown = coast != null && highway != null
                                   && coastEndTown >= 0 && coastEndTown < networks.Count
                                   && coastEndNode >= 0
                                   && coastEndNode < networks[coastEndTown].Nodes.Count;

            var nodeAt = new Vector3[nodeCount];
            foreach ((int node, Vector3 at) in linkNodes)
            {
                nodeAt[node] = at;
            }

            for (int i = 0; i < networks.Count; i++)
            {
                for (int n = 0; n < networks[i].Nodes.Count; n++)
                {
                    nodeAt[nodeOffset[i] + n] = networks[i].Nodes[n].Position;
                }
            }

            if (trunk != null)
            {
                nodeAt[roadStartNode] = trunk.GetPositionAtDistance(0f);
                nodeAt[roadEndNode] = trunk.GetPositionAtDistance(trunk.Length);
            }

            if (highway != null)
            {
                nodeAt[highwayWestNode] = highway.GetPositionAtDistance(0f);

                // Left alone when it is a town's own node: that position came from the street graph and
                // is where the junction actually is.
                if (!joinsATown)
                {
                    nodeAt[highwayEastNode] = highway.GetPositionAtDistance(highway.Length);
                }
            }

            if (continues)
            {
                nodeAt[countryEndNode] = country.GetPositionAtDistance(country.Length);

                for (int i = 0; i < onwardCount; i++)
                {
                    nodeAt[onwardEndNode[i]] =
                        onward[i].Path.GetPositionAtDistance(onward[i].Path.Length);
                }
            }

            for (int i = 0; i < branchCount; i++)
            {
                BranchRoad branch = branches[i];

                if (branch.Path == null || branch.Leaves == null)
                {
                    Debug.LogError("[Horizon] Traffic: a branch road was handed in with no path or no "
                                   + "road to leave. It is matched to its parent by reference, so a "
                                   + "null on either side cannot be resolved to anything.");
                    continue;
                }

                nodeAt[branchForkNode[i]] = branch.Leaves.GetPositionAtDistance(
                    Mathf.Clamp(branch.LeavesAt, 0f, branch.Leaves.Length));

                // Only a synthetic far end gets a position written here. Where the branch lands on a
                // town's own gateway, that node's position came from the street graph and writing over
                // it would move the junction the streets are built around.
                if (!branchLands[i])
                {
                    nodeAt[branchEndNode[i]] = branch.Path.GetPositionAtDistance(0f);
                }
            }

            for (int i = 0; i < joins.Count; i++)
            {
                // On the nearside lane itself, not on the median: this is the point the ramp's lane and
                // the carriageway's two halves all end or begin at, and AddConnector shapes every turn
                // through it around this position.
                var nearside = new OffsetRoadPath(highway, -carriagewayOffset);
                float across = (-(carriagewayOffset + 1.5f * HighwayLaneWidth) + carriagewayOffset)
                               / Mathf.Max(0.001f, highwayShape.HalfWidth);

                nodeAt[joinNode[i]] = LanePoint(nearside, highwayShape, joins[i].Merge, across);

                if (topNode[i] >= 0)
                {
                    nodeAt[slipNode[i]] = joins[i].Path.GetPositionAtDistance(joins[i].SlipLength);
                    nodeAt[topNode[i]] = joins[i].Path.GetPositionAtDistance(joins[i].Path.Length);
                }
            }

            var entryNode = new List<int>(256);
            var exitNode = new List<int>(256);

            for (int i = 0; i < networks.Count; i++)
            {
                // The plan is queried with the town's own node indices, before nodeOffset is added to
                // anything — which is why re-numbering cannot corrupt it. The group it returns is 0 or 1
                // and carries no node identity at all.
                TrafficSignalPlan plan = signalPlans != null && i < signalPlans.Count
                    ? signalPlans[i]
                    : null;

                AddStreetLanes(networks[i], nodeOffset[i], lanes, entryNode, exitNode, plan);
            }

            // One cut list per road, keyed on the path object itself. A fork names its parent by
            // reference for the reason BranchRoad gives, and this is where that reference is spent.
            var forksOf = new Dictionary<IRoadPath, List<TrunkCut>>();

            for (int i = 0; i < branchCount; i++)
            {
                BranchRoad branch = branches[i];

                if (branch.Path == null || branch.Leaves == null)
                {
                    continue;
                }

                if (!forksOf.TryGetValue(branch.Leaves, out List<TrunkCut> list))
                {
                    list = new List<TrunkCut>(2);
                    forksOf[branch.Leaves] = list;
                }

                // The gap is the bell mouth's own half-width on the parent, which is the same question
                // MouthHalf answers for a town entrance — how far short of the junction a lane has to
                // stop so the connector is the turn rather than a swerve at the end of a straight.
                list.Add(new TrunkCut(
                    branchForkNode[i], branch.LeavesAt,
                    TrunkForkBuilder.MouthHalfWidth(branch.Shape, branch.LeavesShape)));
            }

            // Every road that could carry a fork, so a parent named by reference can be checked against
            // the roads lanes are actually laid on. A branch off something not in here would otherwise
            // build its own lanes, find no cut in anything, and hang off a node no lane ever reaches.
            foreach ((IRoadPath road, TrunkCut cut) in linkForks)
            {
                if (!forksOf.TryGetValue(road, out List<TrunkCut> list))
                {
                    forksOf[road] = list = new List<TrunkCut>(2);
                }

                list.Add(cut);
            }

            var laidOn = new HashSet<IRoadPath>();

            AddTrunkLanes(networks[0], trunk, trunkShape, roadStartNode, roadEndNode,
                lanes, entryNode, exitNode, 0, ForksOn(trunk));

            if (continues)
            {
                // No network, and that is not a shortcut. The cut list exists to break a trunk lane at
                // the junctions a town puts on it, and it reads each node's AlongTrunk — a distance
                // measured along the road that town sits on. Handing in a settlement that sits on a
                // different road would cut this one at distances that mean nothing here.
                AddTrunkLanes(null, country, countryShape, roadEndNode, countryEndNode,
                    lanes, entryNode, exitNode, 0, ForksOn(country));

                // Chained: each starts at the node the one before it ended on. Each is handed its own
                // settlement when it has one, so the cut list can break the lane at that town's
                // junctions — see OnwardRoad.Town for what handing every one of them null cost.
                int previous = countryEndNode;

                for (int i = 0; i < onwardCount; i++)
                {
                    int town = onward[i].Town;
                    StreetNetwork on = town >= 0 && town < networks.Count ? networks[town] : null;
                    int offset = on != null ? nodeOffset[town] : 0;

                    AddTrunkLanes(on, onward[i].Path, onward[i].Shape, previous, onwardEndNode[i],
                        lanes, entryNode, exitNode, offset, ForksOn(onward[i].Path));

                    previous = onwardEndNode[i];
                }
            }

            if (coastJoinsATown)
            {
                // Its town is handed in only so the cut list can look for junctions on it, and there are
                // none: Seeburg's axis is never paved, so nothing in that table is OnTrunkRoad. What this
                // builds is one lane each way over the whole road, ending at the two junctions above.
                //
                // Its node offset goes in all the same. Nothing depends on it while that table has no
                // trunk node, which is precisely why it would be handed the wrong numbering in silence
                // the first time somebody added one — Seeburg is the third settlement, so its indices
                // are not the flat ones and a cut would land on a junction in Talheim.
                AddTrunkLanes(networks[coastEndTown], coast, coastShape,
                    highwayWestNode, nodeOffset[coastEndTown] + coastEndNode,
                    lanes, entryNode, exitNode, nodeOffset[coastEndTown], ForksOn(coast));
            }

            // The branches themselves, walked from their far end to the fork — which is the direction
            // they are authored in, so nothing here has to reverse a path. No settlement is handed in
            // even where one is at the far end: a town's AlongTrunk is a distance measured along the
            // road that town sits on, and cutting this road at those distances is the fault
            // AddTrunkLanes' own remarks describe.
            for (int i = 0; i < branchCount; i++)
            {
                BranchRoad branch = branches[i];

                if (branch.Path == null || branch.Leaves == null)
                {
                    continue;
                }

                if (!laidOn.Contains(branch.Leaves))
                {
                    Debug.LogError(
                        "[Horizon] Traffic: a branch was told to leave a road this build lays no lanes "
                        + "on, so its mouth would be a node no lane ever reaches and the branch would "
                        + "be a piece of tarmac with cars on it and no way in. Fork off the trunk, the "
                        + "country road, the coast road or one of the onward roads.");
                    continue;
                }

                AddTrunkLanes(null, branch.Path, branch.Shape,
                    branchEndNode[i], branchForkNode[i], lanes, entryNode, exitNode,
                    0, null,
                    TrunkForkBuilder.MouthHalfWidth(branch.Shape, branch.LeavesShape));
            }

            for (int i = 0; i < joins.Count; i++)
            {
                if (topNode[i] >= 0)
                {
                    AddTrunkLanes(null, joins[i].Path, joins[i].Shape, slipNode[i], topNode[i],
                        lanes, entryNode, exitNode, 0, null, 0f, joins[i].SlipLength, joins[i].Speed);
                }
            }

            if (highway != null)
            {
                bool cut = joins.Count > 0;
                AddHighwayLanes(highway, highwayShape, carriagewayOffset, coastShape, highwayEastShape,
                    highwayWestNode, highwayEastNode, lanes, entryNode, exitNode,
                    cut, cut ? joins[joins.Count - 1].Merge : 0f, cut ? joinNode[joins.Count - 1] : -1);
            }

            int firstJoinLane = lanes.Count;
            for (int i = 0; i < joins.Count; i++)
            {
                // Appended last, and as pairs, so the lane^1 arithmetic AddConnectors depends on keeps
                // landing on an even boundary. Everything before this is emitted two at a time.
                if ((lanes.Count & 1) != 0)
                {
                    Debug.LogError("[Horizon] Traffic lanes are meant to come in pairs and there is an "
                                   + "odd number of them before the interchange. AddConnectors reads a "
                                   + "lane's reverse as lane ^ 1, and from here on it would be reading "
                                   + "the wrong one.");
                }

                AddInterchangeLanes(highway, highwayShape, carriagewayOffset, coastShape, highwayEastShape,
                    joins[i], i > 0 ? joins[i - 1].Merge : -1f, i > 0 ? joinNode[i - 1] : highwayEastNode,
                    slipNode[i], joinNode[i], lanes, entryNode, exitNode);
            }

            // Records the road as one lanes were laid on and hands back whatever forks it carries.
            // Both jobs in one call so the two lists cannot come apart: a road that got its cuts is by
            // construction a road a branch may name.
            List<TrunkCut> ForksOn(IRoadPath road)
            {
                if (road == null)
                {
                    return null;
                }

                laidOn.Add(road);
                return forksOf.TryGetValue(road, out List<TrunkCut> list) ? list : null;
            }

            for (int i = 0; i < linkCount; i++)
            {
                LinkRoad link = links[i];
                float startGap = GapAt(link.Start, link);
                float endGap = Mathf.Max(link.EndGap, GapAt(link.End, link));

                for (int pair = 0; pair < (link.Wide ? 2 : 1); pair++)
                {
                    float fraction = link.Wide ? (pair == 0 ? 0.75f : 0.25f) : LaneOffset;
                    float speed = link.Wide && pair == 1 ? link.Speed * 1.2f : link.Speed;
                    AddTrunkLanes(null, link.Path, link.Shape, linkStart[i], linkEnd[i], lanes, entryNode, exitNode,
                        0, null, endGap, 0f, speed, startGap, link.LanesTo, fraction);
                }
            }

            foreach ((IRoadPath road, TrunkCut cut) in linkForks)
            {
                if (!laidOn.Contains(road))
                {
                    Debug.LogError($"[Horizon] Traffic: a link leaves a road at {cut.At:0} m that has no lanes, so "
                                   + "nothing can turn into it.");
                }
            }

            static float GapAt(in Joint joint, in LinkRoad link) =>
                joint.Shape.HalfWidth > 0f ? TrunkForkBuilder.MouthHalfWidth(link.Shape, joint.Shape) : 0f;

            int drivenLanes = lanes.Count;
            AddConnectors(lanes, entryNode, exitNode, nodeAt, drivenLanes,
                out List<int>[] connectorsOf, out List<int> connectorTarget);

            int[] exitStart = BuildExitTable(
                drivenLanes, connectorsOf, connectorTarget, out int[] exits);

            for (int i = 0; i < joins.Count; i++)
            {
                ReportInterchange(lanes, exitStart, firstJoinLane + i * 2, joins[i]);
            }

            ReportForks(branches, branchForkNode, exitNode, exitStart, drivenLanes);
            ReportLinks(links, linkStart, linkEnd, exitNode, exitStart, drivenLanes);

            var asset = ScriptableObject.CreateInstance<TrafficNetwork>();
            asset.Fill(
                lanes.Points.ToArray(), lanes.Start.ToArray(), lanes.Length.ToArray(),
                lanes.Step.ToArray(), lanes.Node.ToArray(), lanes.Kind.ToArray(),
                lanes.Speed.ToArray(), exitStart, exits, nodeCount);

            asset.FillSignals(
                lanes.Signal.ToArray(), TrafficSignalPlan.Groups, SignalCycle, SignalGreen, SignalAmber);

            ReportSignals(lanes, signalPlans);

            return asset;
        }

        /// <summary>Seconds in a full round of every phase. See <see cref="TrafficSignalPlan"/>.</summary>
        private const float SignalCycle = 16f;

        private const float SignalGreen = 6f;

        private const float SignalAmber = 1f;

        /// <summary>
        /// Says how many lanes ended up stopping at a light, and checks that against how many approaches
        /// the plans asked for.
        ///
        /// <para>That single equality is the whole cross-check between the two bakes. The heads are built
        /// from the plan and the stopping is baked onto the lanes, and nothing else connects them — so a
        /// mismatch is a junction with lights nobody obeys, or cars stopping at nothing. Neither throws,
        /// and neither is visible in a screenshot.</para>
        /// </summary>
        private static void ReportSignals(LaneBuffer lanes, IReadOnlyList<TrafficSignalPlan> plans)
        {
            int signalled = 0;
            for (int i = 0; i < lanes.Signal.Count; i++)
            {
                if (lanes.Signal[i] != TrafficNetwork.NoSignal)
                {
                    signalled++;
                }
            }

            int junctions = 0;
            int approaches = 0;

            if (plans != null)
            {
                for (int i = 0; i < plans.Count; i++)
                {
                    if (plans[i] == null)
                    {
                        continue;
                    }

                    junctions += plans[i].JunctionCount;
                    approaches += plans[i].ApproachCount;
                }
            }

            if (signalled != approaches)
            {
                Debug.LogError(
                    $"[Horizon] Traffic signals: {approaches} approach(es) were planned but {signalled} "
                    + "lane(s) were baked to stop at one. The heads and the stopping come from the same "
                    + "plan and must agree — see TrafficSignalPlan.GroupOf and AddStreetLanes.");
                return;
            }

            if (junctions == 0)
            {
                return;
            }

            Debug.Log($"[Horizon] Traffic signals: {junctions} junction(s), {approaches} approach(es) on "
                      + $"{TrafficSignalPlan.Groups} phase groups, {SignalCycle:0}s cycle "
                      + $"({SignalGreen:0}s green, {SignalAmber:0}s amber, "
                      + $"{SignalCycle / TrafficSignalPlan.Groups - SignalGreen - SignalAmber:0.0}s "
                      + "all-red between phases).");
        }

        /// <summary>
        /// Whether anybody arriving at an end of a link can go anywhere but back. That is the whole of what a
        /// closed ring is, and no picture shows it.
        /// </summary>
        private static void ReportLinks(IReadOnlyList<LinkRoad> links, int[] startNode, int[] endNode,
            List<int> exitNode, int[] exitStart, int drivenLanes)
        {
            for (int i = 0; links != null && i < links.Count; i++)
            {
                for (int side = 0; side < 2; side++)
                {
                    Joint joint = side == 0 ? links[i].Start : links[i].End;
                    if (joint.Road == null && joint.Town < 0)
                    {
                        continue;
                    }

                    int node = side == 0 ? startNode[i] : endNode[i];
                    int arriving = 0;
                    int fewest = int.MaxValue;
                    for (int lane = 0; lane < drivenLanes; lane++)
                    {
                        if (exitNode[lane] == node)
                        {
                            arriving++;
                            fewest = Mathf.Min(fewest, exitStart[lane + 1] - exitStart[lane]);
                        }
                    }

                    string where = $"link {i} ({links[i].Path.Length:0} m), {(side == 0 ? "start" : "end")}";
                    if (arriving < 2 || fewest < 1)
                    {
                        Debug.LogError($"[Horizon] Traffic: {where}: {arriving} lanes arrive and the least-served "
                                       + $"has {fewest} ways on, so the ring is not closed there.");
                    }
                    else
                    {
                        Debug.Log($"[Horizon] Traffic: {where}: {arriving} lanes arrive, at least {fewest} way(s) on.");
                    }
                }
            }
        }

        /// <summary>
        /// Two directed lanes down every town street.
        ///
        /// Lane 2i is edge i travelled forwards and 2i + 1 is the same edge travelled back, which is also
        /// what makes a pair each other's U-turn. The director never needs that fact; the connector rule
        /// and the validator do.
        /// </summary>
        private static void AddStreetLanes(
            StreetNetwork network, int nodeOffset, LaneBuffer lanes,
            List<int> entryNode, List<int> exitNode, TrafficSignalPlan plan)
        {
            for (int i = 0; i < network.Edges.Count; i++)
            {
                StreetEdge edge = network.Edges[i];

                // The signal a lane stops at is the one facing the junction it *ends* at, so the two
                // directions of one street read different ends of it — and a street between two
                // controlled junctions is on one axis at one end and possibly the other axis at the
                // other.
                AddStreetLane(edge, true, lanes, SignalAt(plan, edge.ToNode, i));
                entryNode.Add(nodeOffset + edge.FromNode);
                exitNode.Add(nodeOffset + edge.ToNode);

                AddStreetLane(edge, false, lanes, SignalAt(plan, edge.FromNode, i));
                entryNode.Add(nodeOffset + edge.ToNode);
                exitNode.Add(nodeOffset + edge.FromNode);
            }
        }

        private static byte SignalAt(TrafficSignalPlan plan, int node, int edge)
        {
            int group = plan != null ? plan.GroupOf(node, edge) : -1;
            return group < 0 ? TrafficNetwork.NoSignal : (byte)group;
        }

        /// <summary>
        /// One directed lane down one street, between its two trim points.
        ///
        /// Offset to the <i>direction of travel's</i> right, which for the backwards lane is the path's
        /// own left. Getting that sign from the side the town is on, or from which end of the edge the
        /// lane starts, is the class of mistake that puts half the traffic in the oncoming lane and looks
        /// almost right.
        /// </summary>
        private static void AddStreetLane(
            StreetEdge edge, bool forward, LaneBuffer lanes, byte signal)
        {
            float from = forward ? edge.TrimStart : edge.Length - edge.TrimEnd;
            float to = forward ? edge.Length - edge.TrimEnd : edge.TrimStart;

            float span = Mathf.Abs(to - from);
            int count = Mathf.Max(2, Mathf.CeilToInt(span / SampleSpacing) + 1);

            float across = edge.Shape.HalfWidth * LaneOffset * (forward ? 1f : -1f);
            float rise = edge.Shape.SurfaceLift + SurfaceClearance;

            for (int i = 0; i < count; i++)
            {
                float at = Mathf.Lerp(from, to, i / (float)(count - 1));
                lanes.Points.Add(TownStreetBuilder.PointAcross(edge.Path, edge.Shape, at, across, rise));
            }

            lanes.Close(span, count, -1, TrafficLaneKind.Street, StreetSpeedFor(edge.Kind), signal);
        }

        /// <summary>
        /// The trunk road, cut at every junction the town hangs on it and laid out as one lane pair per
        /// stretch between them.
        ///
        /// <para>Cut rather than run end to end, because a lane has to stop where a connector takes over —
        /// and a car that could drive straight past a junction on an unbroken lane would have no way to
        /// turn off it, which would leave the town's five entrances as decoration.</para>
        ///
        /// <para><paramref name="network"/> may be null, for a road with no settlement on it at all. The
        /// cuts come from each node's <c>AlongTrunk</c>, which is a distance measured along the road that
        /// town sits on — so the alternative to null is a road cut at distances belonging to a different
        /// road.</para>
        /// </summary>
        /// <param name="nodeOffset">
        /// What to add to a node index of <paramref name="network"/> to reach the flat numbering
        /// everything downstream uses.
        ///
        /// <para>Zero for the pass, whose town is the first in the list and therefore already flat, and
        /// that is exactly why this parameter did not exist: the one caller that passed a network passed
        /// <c>networks[0]</c>. A second one that does not — Yalıköy is the fourth settlement — would
        /// otherwise cut its lanes at Talheim's junction indices, which is a lane ending at a node five
        /// kilometres away on a different road.</para>
        /// </param>
        private static void AddTrunkLanes(
            StreetNetwork network,
            IRoadPath trunk,
            in RoadShape trunkShape,
            int roadStartNode,
            int roadEndNode,
            LaneBuffer lanes,
            List<int> entryNode,
            List<int> exitNode,
            int nodeOffset = 0,
            IReadOnlyList<TrunkCut> forks = null,
            float endGap = 0f,
            float startAt = 0f,
            float speed = TrunkSpeed,
            float startGap = 0f,
            float endAt = -1f,
            float fraction = LaneOffset)
        {
            if (trunk == null || trunk.Length < MinimumTrunkLane)
            {
                return;
            }

            var cutNode = new List<int>(8) { roadStartNode };
            var cutAt = new List<float>(8) { startAt };
            var cutGap = new List<float>(8) { startGap };

            for (int i = 0; network != null && i < network.Nodes.Count; i++)
            {
                StreetNode node = network.Nodes[i];
                if (!node.OnTrunkRoad || node.Degree == 0)
                {
                    continue;
                }

                Cut(nodeOffset + i, node.AlongTrunk, MouthHalf(network, node));
            }

            // And wherever a branch leaves. A fork is exactly a town entrance as far as this loop is
            // concerned — a place the lane has to stop so a connector can take over — which is why it
            // goes through the same insertion rather than through a case of its own.
            for (int i = 0; forks != null && i < forks.Count; i++)
            {
                Cut(forks[i].Node, forks[i].At, forks[i].Gap);
            }

            cutNode.Add(roadEndNode);
            cutAt.Add(endAt < 0f ? trunk.Length : endAt);
            cutGap.Add(endGap);

            // Sorted in as it is found. Five junctions makes an insertion sort the honest choice, and
            // neither the layout table nor a fork list has any obligation to arrive in order along the
            // road.
            void Cut(int node, float at, float gap)
            {
                int slot = 1;
                while (slot < cutAt.Count && cutAt[slot] < at)
                {
                    slot++;
                }

                cutNode.Insert(slot, node);
                cutAt.Insert(slot, Mathf.Clamp(at, 0f, trunk.Length));
                cutGap.Insert(slot, gap);
            }

            for (int s = 0; s < cutAt.Count - 1; s++)
            {
                float from = cutAt[s] + cutGap[s];
                float to = cutAt[s + 1] - cutGap[s + 1];

                if (to - from < MinimumTrunkLane)
                {
                    Debug.LogWarning(
                        $"[Horizon] Traffic: the trunk road between {cutAt[s]:0} m and {cutAt[s + 1]:0} m "
                        + "has less room between its two junction mouths than a lane needs. The mouths "
                        + "have been pulled back to make room, which means they now reach further than "
                        + "the geometry does — move the two entrances apart in the layout table.");

                    float middle = (cutAt[s] + cutAt[s + 1]) * 0.5f;
                    from = middle - MinimumTrunkLane * 0.5f;
                    to = middle + MinimumTrunkLane * 0.5f;
                }

                AddTrunkLane(trunk, trunkShape, from, to, true, lanes, speed, fraction);
                entryNode.Add(cutNode[s]);
                exitNode.Add(cutNode[s + 1]);

                AddTrunkLane(trunk, trunkShape, to, from, false, lanes, speed, fraction);
                entryNode.Add(cutNode[s + 1]);
                exitNode.Add(cutNode[s]);
            }
        }

        /// <summary>
        /// Speed limit of each motorway lane, nearside first, metres per second — 72, 90, 108 and
        /// 126 km/h.
        ///
        /// <para><b>This table is the entire traffic model on the motorway, and that is deliberate.</b>
        /// Every car in a lane drives at exactly that lane's limit, so nobody ever closes on anybody:
        /// there are no queues to form, no overtaking to arbitrate, and no lane changes to get wrong. The
        /// field still moves against itself, because the lanes move at different speeds — which is what
        /// weaving through it means from the driver's seat. The alternative, per-car speed variation,
        /// sounds livelier and requires lane changing to be built the same afternoon, because without it
        /// the first slow car turns its lane into a permanent stationary queue.</para>
        ///
        /// <para><b>Calibrated against the speed you travel at, not the one the car can reach.</b> These
        /// were 86 to 158 km/h, chosen so that a player at the top of fourth was passed by the offside
        /// lane — which read well on paper and was wrong in the car. The car tops out at 235 km/h, but
        /// nobody threading through traffic is doing that; the speed you are actually carrying is
        /// somewhere near 170, and against a 158 km/h lane that is a closing speed of twelve. Overtaking
        /// stopped being overtaking and became a slow drift past, which is the least interesting thing a
        /// motorway can offer.</para>
        ///
        /// <para>At 170 the offside lane now closes at 44 km/h and the nearside at 98, so every lane is
        /// something you go past and the four of them are visibly different speeds. The spread still
        /// matters more than the values: 54 km/h between the outside and inside lanes is what makes the
        /// field move against itself rather than drift along as a block.</para>
        /// </summary>
        private static readonly float[] HighwayLaneSpeeds = { 20f, 25f, 30f, 35f };

        /// <summary>
        /// Width of one motorway lane, metres. Four of these make <see cref="RoadShape.Autobahn"/>, and
        /// it is derived from that shape rather than written down beside it.
        ///
        /// <para><b>It was the literal 3.75, and what that would have cost is silence.</b> Widening the
        /// carriageway without this leaves all four lanes inside the asphalt, simply bunched down the
        /// middle of it with a lane and a half of empty tarmac on each flank —
        /// <c>CheckLanesFollowTheTrunkRoad</c> asks whether a lane is on its carriageway and would have
        /// reported every one of them as correct.</para>
        /// </summary>
        private static readonly float HighwayLaneWidth = RoadShape.Autobahn.HalfWidth * 0.5f;

        /// <summary>
        /// Both carriageways of the motorway, four lanes each, run end to end.
        ///
        /// <para><b>Not cut at the interchange, and the link road carries no ambient traffic at all.</b>
        /// That is a stated limitation rather than an oversight. Joining a slip road into this graph
        /// properly means a diverge from the nearside lane and a merge back into it, on one carriageway
        /// only, with the other three lanes running through uninterrupted — and a lane graph whose only
        /// topology is "what may I do at the end of this lane" cannot express a merge without inventing
        /// one. The player uses the link; the traffic stays on the motorway. Adding it later is a matter
        /// of cutting the nearside lane at the junction and giving the link its own node.</para>
        ///
        /// <para>Emitted strictly as forward/backward pairs, because <see cref="AddConnectors"/> finds a
        /// lane's reverse with <c>lane ^ 1</c> and that arithmetic is load-bearing for the U-turn rule.
        /// At each end of the road the U-turn is the only thing to do, so traffic turns round there — the
        /// same behaviour the trunk road already has at its own two ends.</para>
        /// </summary>
        private static void AddHighwayLanes(
            IRoadPath centre,
            in RoadShape shape,
            float carriagewayOffset,
            in RoadShape westShape,
            in RoadShape eastShape,
            int westNode,
            int eastNode,
            LaneBuffer lanes,
            List<int> entryNode,
            List<int> exitNode,
            bool merging,
            float mergeDistance,
            int interchangeNode)
        {
            if (centre == null || centre.Length < MinimumTrunkLane)
            {
                return;
            }

            for (int ordinal = 0; ordinal < HighwayLaneSpeeds.Length; ordinal++)
            {
                // Ordinal 0 is the nearside lane, furthest from the median; the offside lane is nearest
                // it. Measured out from the median line so both carriageways are described by one number
                // and the pair stays symmetric.
                float fromCentre = (1.5f - ordinal) * HighwayLaneWidth;
                float across = carriagewayOffset + fromCentre;
                float speed = HighwayLaneSpeeds[ordinal];

                AddHighwayLane(centre, shape, carriagewayOffset, westShape, eastShape, across, true, speed, lanes);
                entryNode.Add(westNode);
                exitNode.Add(eastNode);

                // The nearside lane on the carriageway the ramp feeds is cut at the merge point, and what
                // is emitted here is only the half downstream of it. The upstream half is appended after
                // the loop, alongside the ramp — see AddInterchangeLanes for why the two go together.
                bool cut = merging && ordinal == 0;

                AddHighwayLane(centre, shape, -carriagewayOffset, westShape, eastShape, -across, false, speed, lanes,
                    fromDistance: 0f, toDistance: cut ? mergeDistance : -1f);

                entryNode.Add(cut ? interchangeNode : eastNode);
                exitNode.Add(westNode);
            }
        }

        /// <summary>
        /// Says what the interchange actually came out as.
        ///
        /// <para>The merge is three lanes agreeing about one node, and every part of that is an index
        /// into a flat array. Nothing about a wrong one throws: the ramp simply leads nowhere, or the
        /// motorway's nearside lane stops feeding itself, and the first anybody knows is a queue of cars
        /// stopped on a slip road. Both counts below are two if it is wired right — the ramp reaching the
        /// carriageway, and the carriageway's upstream half reaching its downstream half.</para>
        /// </summary>
        private static void ReportInterchange(LaneBuffer lanes, int[] exitStart, int upstream, in Interchange join)
        {
            int ramp = upstream + 1;

            int RunsInto(int lane)
            {
                return lane >= 0 && lane + 1 < exitStart.Length
                    ? exitStart[lane + 1] - exitStart[lane]
                    : 0;
            }

            int fromRamp = RunsInto(ramp);
            int fromUpstream = RunsInto(upstream);

            if (fromRamp == 0 || fromUpstream == 0)
            {
                Debug.LogError(
                    $"[Horizon] The interchange at {join.Merge:0} m is not wired: the ramp has {fromRamp} way(s) on and the "
                    + $"motorway's upstream nearside lane has {fromUpstream}. Both need at least one, and "
                    + "they need to be the same lane — see AddInterchangeLanes.");
                return;
            }

            Debug.Log($"[Horizon] Interchange at {join.Merge:0} m: the ramp is {lanes.Length[ramp]:0} m of lane "
                      + $"with {fromRamp} way(s) onto the motorway, and the nearside carriageway lane is "
                      + $"cut into {lanes.Length[upstream]:0} m before the merge plus the rest after it, "
                      + $"with {fromUpstream} way(s) on. Traffic joins the motorway here rather than "
                      + "driving past the slip road as it did.");
        }

        /// <summary>
        /// Says whether each fork actually offers a choice, which is the one thing a count of lanes
        /// cannot.
        ///
        /// <para><b>A fork that built perfectly and gave nobody a decision is the failure this exists
        /// for.</b> The branch's lanes can be laid, its node can be allocated, the parent's pair can be
        /// cut in the right place, every number in the log can be right — and if the cut landed on a
        /// distance where no connector could be built, what ships is a road with cars on it that all
        /// carry straight on, which is indistinguishable in a picture and on the road from the fork not
        /// having been wired at all. That was the state of this world for three roads and several
        /// builds.</para>
        ///
        /// <para>The measurement is the number of ways on out of each driven lane that <i>ends</i> at a
        /// mouth. Two is the least a fork can mean — carry on, or turn off — so anything under it is an
        /// error rather than a warning.</para>
        /// </summary>
        private static void ReportForks(
            IReadOnlyList<BranchRoad> branches,
            int[] forkNode,
            List<int> exitNode,
            int[] exitStart,
            int drivenLanes)
        {
            for (int i = 0; branches != null && i < branches.Count; i++)
            {
                if (branches[i].Path == null || branches[i].Leaves == null)
                {
                    continue;
                }

                int arriving = 0;
                int fewest = int.MaxValue;

                for (int lane = 0; lane < drivenLanes && lane < exitNode.Count; lane++)
                {
                    if (exitNode[lane] != forkNode[i])
                    {
                        continue;
                    }

                    arriving++;
                    fewest = Mathf.Min(fewest, exitStart[lane + 1] - exitStart[lane]);
                }

                if (arriving == 0)
                {
                    Debug.LogError(
                        $"[Horizon] Traffic: the fork at {branches[i].LeavesAt:0} m has no lane ending "
                        + "at it, so nothing can turn off and nothing can turn in. The parent's lane "
                        + "pair was not cut where the mouth is — check that the distance handed in is "
                        + "measured along the road named beside it.");
                    continue;
                }

                if (fewest < 2)
                {
                    Debug.LogError(
                        $"[Horizon] Traffic: the fork at {branches[i].LeavesAt:0} m has {arriving} "
                        + $"lane(s) arriving and one of them offers {fewest} way(s) on, so a car "
                        + "reaching it has no decision to make. A fork with one exit is a road that "
                        + "widens.");
                    continue;
                }

                Debug.Log($"[Horizon] Fork at {branches[i].LeavesAt:0} m: {arriving} lanes arrive and "
                          + $"the least-served of them has {fewest} ways on. The branch is "
                          + $"{branches[i].Path.Length:0} m of road traffic can now choose.");
            }
        }

        /// <summary>
        /// The two lanes that meet at the interchange: the upstream half of the cut nearside lane, and
        /// the ramp coming down off the pass.
        ///
        /// <para><b>Emitted as one pair, and appended rather than woven in.</b> Both exit at the
        /// interchange node and the only lane entering it is the downstream half, so
        /// <see cref="AddConnectors"/> builds one connector from each — which is a merge, expressed
        /// entirely in the topology the graph already had. The file used to say this could not be done
        /// without inventing something; it could, because lanes already carry an entry and an exit node
        /// and connectors are already built from shared ones.</para>
        ///
        /// <para><b>Why the pair is these two and not the obvious ones.</b> <c>AddConnectors</c> reads a
        /// lane's reverse as <c>lane ^ 1</c> and uses it for one thing only: to hold the U-turn back
        /// unless there is nothing else to do. Pairing the upstream half with the ramp is harmless
        /// because neither of them enters a node the other leaves — the exclusion never fires, and both
        /// get their connector on the first pass. Splitting the eastbound nearside lane to keep a tidier
        /// pairing was the alternative, and it would have put a junction token on a motorway lane with no
        /// junction on it: one car through at a time, on a road where four go past abreast.</para>
        /// </summary>
        private static void AddInterchangeLanes(
            IRoadPath centre,
            in RoadShape shape,
            float carriagewayOffset,
            in RoadShape westShape,
            in RoadShape eastShape,
            in Interchange join,
            float upstreamFrom,
            int upstreamNode,
            int rampFromNode,
            int interchangeNode,
            LaneBuffer lanes,
            List<int> entryNode,
            List<int> exitNode)
        {
            float across = carriagewayOffset + 1.5f * HighwayLaneWidth;

            // The nearside lane upstream of here, from the far end or from the interchange before this one.
            AddHighwayLane(centre, shape, -carriagewayOffset, westShape, eastShape, -across, false, HighwayLaneSpeeds[0],
                lanes, fromDistance: join.Merge, toDistance: upstreamFrom);

            entryNode.Add(upstreamNode);
            exitNode.Add(interchangeNode);

            // The ramp. Its lane ends where the nearside lane's two halves meet, having already moved
            // across onto it, so the connector out of it is the last few metres rather than a swerve.
            var carriageway = new OffsetRoadPath(centre, -carriagewayOffset);
            float nearsideFraction = (-across + carriagewayOffset) / Mathf.Max(0.001f, shape.HalfWidth);

            AddRampLane(join.Path, join.Shape, carriageway, shape, join.Cap, join.Merge,
                nearsideFraction, join.SlipLength > 0f ? join.SlipLength : join.Path.Length, lanes);

            entryNode.Add(rampFromNode);
            exitNode.Add(interchangeNode);
        }

        /// <summary>
        /// One motorway lane, offset from the <i>median</i> line rather than from a carriageway.
        ///
        /// <para>The offset is in metres and absolute, not a fraction of a half-width, because the
        /// centreline this is measured from is not paved: it is the middle of the median, and the
        /// carriageway it belongs to is itself an <see cref="OffsetRoadPath"/> off it. Converting to the
        /// fraction <see cref="LanePoint"/> wants is done here, once, against that carriageway.</para>
        /// </summary>
        private static void AddHighwayLane(
            IRoadPath centre,
            in RoadShape shape,
            float carriagewayOffset,
            in RoadShape westShape,
            in RoadShape eastShape,
            float acrossFromMedian,
            bool forward,
            float speed,
            LaneBuffer lanes,
            float fromDistance = 0f,
            float toDistance = -1f)
        {
            // Rebased onto the carriageway this lane belongs to, so the camber and banking below are
            // measured across the asphalt the car is actually on rather than across the median.
            var carriageway = new OffsetRoadPath(centre, carriagewayOffset);
            float fraction = (acrossFromMedian - carriagewayOffset) / Mathf.Max(0.001f, shape.HalfWidth);

            float end = toDistance < 0f ? centre.Length : Mathf.Min(toDistance, centre.Length);
            float start = Mathf.Clamp(fromDistance, 0f, end);

            float length = end - start;
            int count = Mathf.Max(2, Mathf.CeilToInt(length / SampleSpacing) + 1);

            for (int i = 0; i < count; i++)
            {
                // Backwards lanes are walked from the far end, so a lane's points always run in the
                // direction its cars travel.
                float t = i / (float)(count - 1);
                float at = forward ? Mathf.Lerp(start, end, t) : Mathf.Lerp(end, start, t);

                // The last two hundred metres of either end are one road coming together, not a carriageway.
                bool west = at < centre.Length * 0.5f;
                float back = west ? at : centre.Length - at;

                if (back < MotorwayTerminusBuilder.TerminusLength)
                {
                    lanes.Points.Add(MotorwayTerminusBuilder.LanePoint(
                        centre, shape, Mathf.Abs(carriagewayOffset), west ? westShape : eastShape,
                        back, at, acrossFromMedian) + Vector3.up * SurfaceClearance);
                    continue;
                }

                lanes.Points.Add(LanePoint(carriageway, shape, at, fraction));
            }

            lanes.Close(length, count, -1, TrafficLaneKind.Highway, speed);
        }

        /// <summary>
        /// The on-ramp, as one lane: down the link road from the pass and along the acceleration lane
        /// until it is on the motorway's nearside lane.
        ///
        /// <para><b>One lane, not a pair, and that is the honest shape of it.</b> Ambient traffic joins
        /// the motorway here and never leaves it — a diverge would need its own node at the ramp's mouth
        /// rather than at the merge point 315 m downstream, and hanging one off this node instead would
        /// send cars up the acceleration lane against the traffic joining from it. The player drives the
        /// ramp both ways regardless; the geometry is two-way and always was.</para>
        ///
        /// <para>The last stretch is <c>MotorwayMergeBuilder.LaneAcross</c>, sampled in the carriageway's
        /// frame: the wedge under it was laid by the same class, so the cars stay on the asphalt that was laid
        /// for them.</para>
        /// </summary>
        private static void AddRampLane(
            IRoadPath link,
            in RoadShape linkShape,
            IRoadPath carriageway,
            in RoadShape highwayShape,
            float capDistance,
            float mergeDistance,
            float nearsideFraction,
            float linkLength,
            LaneBuffer lanes)
        {
            // Travelling down the link means walking its course backwards, so the driver's right hand is
            // the path's left: the lane sits on the negative side of the centreline.
            const float rampFraction = -0.5f;

            int linkCount = Mathf.Max(2, Mathf.CeilToInt(linkLength / SampleSpacing) + 1);

            for (int i = 0; i < linkCount; i++)
            {
                float at = Mathf.Lerp(linkLength, 0f, i / (float)(linkCount - 1));
                lanes.Points.Add(LanePoint(link, linkShape, at, rampFraction));
            }

            // Then the merge itself. The first sample would repeat the cap, which is already the last
            // point above, so it starts one step in.
            float mergeSpan = Mathf.Abs(mergeDistance - capDistance);
            int mergeCount = Mathf.Max(2, Mathf.CeilToInt(mergeSpan / SampleSpacing) + 1);

            // Where the ramp's own lane sits, expressed in the carriageway's frame, so the two ends of
            // the lerp are measured the same way and the line between them cannot kink.
            Vector3 cap = LanePoint(link, linkShape, 0f, rampFraction);
            float capFraction = FractionOf(carriageway, highwayShape, capDistance, cap);

            for (int i = 1; i < mergeCount; i++)
            {
                float t = i / (float)(mergeCount - 1);
                float at = Mathf.Lerp(capDistance, mergeDistance, t);

                // The wedge's own line, because the wedge is what there is to drive on. This was one long
                // ease from the mouth to the merge, which is a path across the grass beside it.
                float side = Mathf.Sign(nearsideFraction);
                float across = side * MotorwayMergeBuilder.LaneAcross(
                    mergeSpan * t, Mathf.Abs(capFraction) * highwayShape.HalfWidth,
                    Mathf.Abs(nearsideFraction) * highwayShape.HalfWidth, highwayShape.HalfWidth)
                    / highwayShape.HalfWidth;
                lanes.Points.Add(LanePoint(carriageway, highwayShape, at, across));
            }

            int count = linkCount + mergeCount - 1;
            lanes.Close(linkLength + mergeSpan, count, -1, TrafficLaneKind.Highway, RampSpeed);
        }

        /// <summary>
        /// Which fraction of a carriageway's half-width a world point sits at. Used to express the ramp's
        /// mouth in the motorway's own frame so the merge can be interpolated in one coordinate.
        /// </summary>
        private static float FractionOf(
            IRoadPath road, in RoadShape shape, float along, Vector3 point)
        {
            float at = Mathf.Clamp(along, 0f, road.Length);

            Vector3 centre = road.GetPositionAtDistance(at);
            Vector3 right = road.GetBankedRightAtDistance(
                at, shape.MaxBankDegrees, shape.FullBankRadius);

            return Vector3.Dot(point - centre, right) / Mathf.Max(0.001f, shape.HalfWidth);
        }

        /// <summary>How far a bell-mouth reaches along the trunk road either side of its junction.</summary>
        private static float MouthHalf(StreetNetwork network, StreetNode node)
        {
            float halfOuter = 0f;

            for (int i = 0; i < node.Degree; i++)
            {
                halfOuter = Mathf.Max(halfOuter, network.Edges[node.Edges[i]].HalfOuter);
            }

            return halfOuter + StreetJunctionBuilder.TrunkKerbReturn;
        }

        /// <summary>One directed lane down a stretch of trunk road.</summary>
        private static void AddTrunkLane(
            IRoadPath trunk, in RoadShape shape, float from, float to, bool forward, LaneBuffer lanes,
            float speed, float fraction)
        {
            float span = Mathf.Abs(to - from);
            int count = Mathf.Max(2, Mathf.CeilToInt(span / SampleSpacing) + 1);

            for (int i = 0; i < count; i++)
            {
                float at = Mathf.Lerp(from, to, i / (float)(count - 1));
                lanes.Points.Add(LanePoint(trunk, shape, at, forward ? fraction : -fraction));
            }

            lanes.Close(span, count, -1, TrafficLaneKind.Trunk, speed);
        }

        /// <summary>
        /// Where a lane sits on the trunk road's carriageway.
        ///
        /// <para>Built the way <c>RoadMeshBuilder.AppendRing</c> builds its own quarter-width vertex,
        /// camber and banking included, rather than by offsetting along the level right vector and hoping.
        /// The difference is the whole of the pass: at four degrees of bank a lane 2.6 m off the
        /// centreline is 18 cm from where the level construction puts it, so a car on a hairpin would be
        /// riding a fifth of a metre inside the road on the way up and the same distance above it on the
        /// way down.</para>
        /// </summary>
        private static Vector3 TrunkLanePoint(
            IRoadPath trunk, in RoadShape shape, float along, float side)
        {
            return LanePoint(trunk, shape, along, LaneOffset * side);
        }

        /// <summary>
        /// A point on a lane at an arbitrary fraction of the carriageway's half-width.
        ///
        /// <para><paramref name="acrossFraction"/> is signed and runs -1 to 1 across the asphalt, so the
        /// two-lane trunk road passes ±0.5 and the motorway's four lanes pass ±0.25 and ±0.75. It was a
        /// constant until there was a road with more than one lane each way; everything else about this
        /// calculation is unchanged, including the reason it exists.</para>
        /// </summary>
        private static Vector3 LanePoint(
            IRoadPath road, in RoadShape shape, float along, float acrossFraction)
        {
            float at = Mathf.Clamp(along, 0f, road.Length);

            Vector3 centre = road.GetPositionAtDistance(at);
            Vector3 right = road.GetBankedRightAtDistance(
                at, shape.MaxBankDegrees, shape.FullBankRadius);

            Vector3 up = Vector3.Cross(road.GetDirectionAtDistance(at), right).normalized;
            if (up.y < 0f)
            {
                up = -up;
            }

            // The camber is a parabola across the carriageway, so at half the half-width it has given up a
            // quarter of its rise. Written as the offset squared rather than as 0.75 so the two cannot
            // drift apart if the lane ever moves off the quarter point.
            // Nothing past the paved edge: what is laid beside a carriageway is flat, and the parabola run on
            // out there put the on-ramp's cars seventy centimetres under the road.
            float crown = shape.Crown * Mathf.Max(0f, 1f - acrossFraction * acrossFraction);

            return centre
                   + up * (shape.SurfaceLift + crown + SurfaceClearance)
                   + right * (shape.HalfWidth * acrossFraction);
        }

        /// <summary>Two roads this nearly opposite, twenty degrees off, are the same road the other way.</summary>
        private const float TurnBackDot = -0.94f;

        /// <summary>
        /// A connector for every legal turn, at every junction including the two synthetic ones at the
        /// ends of the trunk road.
        ///
        /// <para>The U-turn rule is stated once, here, and it is stated as "what else could this car do"
        /// rather than as a test on the junction's degree. Degree was the right question when every lane
        /// was a town street: a node with one street on it was a dead end. It is the wrong one now — a
        /// trunk junction has one street on it and three ways out.</para>
        /// </summary>
        private static void AddConnectors(
            LaneBuffer lanes,
            List<int> entryNode,
            List<int> exitNode,
            Vector3[] nodeAt,
            int drivenLanes,
            out List<int>[] connectorsOf,
            out List<int> connectorTarget)
        {
            connectorsOf = new List<int>[drivenLanes];
            connectorTarget = new List<int>(drivenLanes * 2);

            for (int lane = 0; lane < drivenLanes; lane++)
            {
                int node = exitNode[lane];
                if (node < 0)
                {
                    continue;
                }

                // Every driven lane is created as one of a pair covering the same stretch both ways, and
                // the street lanes come first in an even number of them — so a lane's reverse is its
                // sibling, and the U-turn out of a junction is the one turn that lands on it.
                int reverse = lane ^ 1;
                Vector3 leaving = lanes.Heading(lane, true);

                // Everything leaving this junction that is not the way we came in — and if that is
                // nothing at all, the way we came in after all.
                bool anyOnward = false;

                for (int pass = 0; pass < 2 && !anyOnward; pass++)
                {
                    bool allowReverse = pass == 1;

                    for (int other = 0; other < drivenLanes; other++)
                    {
                        if (entryNode[other] != node)
                        {
                            continue;
                        }

                        // A motorway has four ways back and only one of them is the sibling. Three in four of
                        // the cars that reached the city gate used to turn round in front of it.
                        bool turnsBack = other == reverse
                                         || Vector3.Dot(leaving, lanes.Heading(other, false)) < TurnBackDot;

                        if (turnsBack != allowReverse)
                        {
                            continue;
                        }

                        anyOnward = true;

                        int connector = lanes.Count;
                        AddConnector(lanes, nodeAt[node], node, lane, other);

                        (connectorsOf[lane] ??= new List<int>(3)).Add(connector);
                        connectorTarget.Add(other);
                    }
                }
            }
        }

        /// <summary>
        /// A turn through a junction: a quadratic from where one lane ends, bent about the node centre,
        /// to where the next one starts.
        ///
        /// <para>A quadratic Bézier passes through both its endpoints exactly, which is the whole reason
        /// for using one — a connector is flush with the lanes it joins by construction rather than to
        /// within a tolerance, and the validator checks that rather than assuming it. The node centre is
        /// the control point, not a point on the curve, so the turn cuts the corner the way a car does
        /// instead of driving to the middle of the junction and back out.</para>
        ///
        /// <para><b>The node is only the control point of a U-turn now.</b> For anything else it is where
        /// the two lanes would meet if they ran on, which is what makes the curve leave one lane and join
        /// the other along their own directions. The node is on the centreline and the lanes are not, so
        /// bending a car about it made one that was carrying straight on swerve towards the oncoming side
        /// and back, at every junction in the world.</para>
        /// </summary>
        private static void AddConnector(
            LaneBuffer lanes, Vector3 nodePosition, int node, int fromLane, int toLane)
        {
            Vector3 start = lanes.Last(fromLane);
            Vector3 end = lanes.First(toLane);

            Vector3 control = ControlFor(
                start, lanes.Heading(fromLane, true), end, lanes.Heading(toLane, false), nodePosition);
            control.y = (start.y + end.y) * 0.5f;

            // Length from the chord rather than by integrating the curve: a turn connector is a few tens
            // of metres of gentle arc, the two differ by a few per cent, and every consumer of this number
            // is either a speed or a look-ahead.
            float chord = Vector3.Distance(start, control) + Vector3.Distance(control, end);
            int count = Mathf.Max(3, Mathf.CeilToInt(chord / SampleSpacing) + 1);

            var previous = start;
            float measured = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)(count - 1);
                float inverse = 1f - t;

                Vector3 on = inverse * inverse * start + 2f * inverse * t * control + t * t * end;
                lanes.Points.Add(on);

                if (i > 0)
                {
                    measured += Vector3.Distance(previous, on);
                }

                previous = on;
            }

            float speed = Mathf.Max(
                MinimumConnectorSpeed,
                Mathf.Min(lanes.Speed[fromLane], lanes.Speed[toLane]) * ConnectorSpeedFactor);

            lanes.Close(measured, count, node, TrafficLaneKind.Connector, speed);
        }

        /// <summary>The point a turn is bent about. See <see cref="AddConnector"/>.</summary>
        private static Vector3 ControlFor(Vector3 start, Vector3 from, Vector3 end, Vector3 to, Vector3 node)
        {
            float dot = from.x * to.x + from.z * to.z;
            if (dot < -0.7f)
            {
                return node;
            }

            float cross = from.x * to.z - from.z * to.x;
            Vector3 gap = end - start;
            float chord = new Vector2(gap.x, gap.z).magnitude;

            if (Mathf.Abs(cross) > 0.05f)
            {
                // How far on from the first lane, and how far back from the second, the two lines cross.
                float on = (gap.x * to.z - gap.z * to.x) / cross;
                float back = (gap.x * from.z - gap.z * from.x) / cross;

                if (on > 0f && back < 0f && on < chord * 1.5f && -back < chord * 1.5f)
                {
                    return start + from * on;
                }
            }

            return dot > 0.7f ? (start + end) * 0.5f : node;
        }

        /// <summary>
        /// The exit table. A driven lane's exits are its connectors; a connector's single exit is the lane
        /// it feeds. Same shape as everything else here — counts, offsets, items.
        /// </summary>
        private static int[] BuildExitTable(
            int drivenLanes, List<int>[] connectorsOf, List<int> connectorTarget, out int[] exits)
        {
            var start = new List<int>(drivenLanes + connectorTarget.Count + 1) { 0 };
            var flat = new List<int>(drivenLanes * 2 + connectorTarget.Count);

            for (int lane = 0; lane < drivenLanes; lane++)
            {
                List<int> found = connectorsOf[lane];
                if (found != null)
                {
                    flat.AddRange(found);
                }

                start.Add(flat.Count);
            }

            for (int i = 0; i < connectorTarget.Count; i++)
            {
                flat.Add(connectorTarget[i]);
                start.Add(flat.Count);
            }

            exits = flat.ToArray();
            return start.ToArray();
        }

        /// <summary>
        /// The lanes being built, as the flat arrays they will be baked into.
        ///
        /// <para>A type rather than nine lists threaded through every method's arguments. It exists only
        /// for the duration of a bake and hands its contents to <see cref="TrafficNetwork.Fill"/>; nothing
        /// here is allocated at run time.</para>
        /// </summary>
        private sealed class LaneBuffer
        {
            public readonly List<Vector3> Points = new List<Vector3>(8192);
            public readonly List<int> Start = new List<int>(512) { 0 };
            public readonly List<float> Length = new List<float>(512);
            public readonly List<float> Step = new List<float>(512);
            public readonly List<int> Node = new List<int>(512);
            public readonly List<byte> Kind = new List<byte>(512);
            public readonly List<float> Speed = new List<float>(512);

            /// <summary>
            /// The signal group at the end of each lane, or <see cref="TrafficNetwork.NoSignal"/>.
            ///
            /// Defaulted at every call site but one: only a town street can end at a light. A connector
            /// must never carry one, or a car would stop in the middle of a junction rather than at the
            /// line in front of it.
            /// </summary>
            public readonly List<byte> Signal = new List<byte>(512);

            public int Count => Length.Count;

            /// <summary>Closes the lane whose points have just been added, and returns its index.</summary>
            public int Close(
                float length, int sampleCount, int node, TrafficLaneKind kind, float speed,
                byte signal = TrafficNetwork.NoSignal)
            {
                Start.Add(Points.Count);
                Length.Add(length);
                Step.Add(length / Mathf.Max(1, sampleCount - 1));
                Node.Add(node);
                Kind.Add((byte)kind);
                Speed.Add(speed);
                Signal.Add(signal);

                return Length.Count - 1;
            }

            /// <summary>Which way a lane runs at its far end or its near one, level and of unit length.</summary>
            public Vector3 Heading(int lane, bool atEnd)
            {
                int at = atEnd ? Start[lane + 1] - 2 : Start[lane];
                Vector3 along = Points[at + 1] - Points[at];
                along.y = 0f;
                return along.normalized;
            }

            public Vector3 First(int lane)
            {
                return Points[Start[lane]];
            }

            public Vector3 Last(int lane)
            {
                return Points[Start[lane + 1] - 1];
            }
        }
    }
}

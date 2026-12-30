using System.IO;
using System.Text.Json;

namespace LBAAssembler.Terrain;

// Builds a race track on an island from a centre line: levels the ground under it (with banking in the corners and an
// embankment either side), paints the retail Desert-island track's own pieces (asphalt, red/white curb line, orange arrows,
// red/gold hatching, the white start line) and clears the decor objects in the way. Works on the island-wide vertex grid, so a
// track can cross cube borders. The numbers (widths in cells of 512 units, heights in world units) are the ones the retail track
// uses: a 9-cell wide road with a one-cell curb line at each edge.
internal sealed class RaceTrackPlan
{
    // The plan's points are cells counted from this island cell.
    public int OriginCellX { get; set; }
    public int OriginCellZ { get; set; }
    // The closed centre line of the lap.
    public double[][] Points { get; set; } = Array.Empty<double[]>();
    // The two ends of the pit lane (it runs beside the lap between them).
    public double[]? PitA { get; set; }
    public double[]? PitB { get; set; }
    // A planned height for each point (world units): the road follows these instead of the ground, which it is cut into and built up
    // from as they say -- a lap that winds up a mountain whose sides are far steeper than a car can drive. They are grade-limited like the
    // ground's to MaxGrade (the plan's own when it gives one: a mountain lap is steeper than the Desert island's 9 %). Without them the
    // road follows the ground, smoothed and grade-limited.
    public double[]? Heights { get; set; }
    public double? MaxGrade { get; set; }
    // A bridge the plan draws (with Heights): the first and last point of its flat deck, which carries the road over whatever lies
    // beneath -- the sea, another part of the lap passing under it. Its heights must be level there.
    public int[]? Deck { get; set; }
    // A jump over a gap in the ground (with Heights) -- a bay, a chasm: the point of the take-off lip and of the landing lip. The ground
    // between is left as it is; the heights must be level from a ramp's length before the one to a landing ramp's length after the other.
    public int[]? GapJump { get; set; }
    // Several jumps over gaps (with Heights), each [take-off lip, landing lip] as GapJump's, up to RaceTrackJumpAnim.MaxJumps with it.
    // Celebration Island's lava lake has two, whose leaps cross: where the lap crosses itself inside a jump's gap -- each causeway's gap
    // takes in where the other would cross it -- nothing is built, and the cars fly over it.
    public int[][]? GapJumps { get; set; }
    // The plan's own ramps for its jumps (RaceTrackOptions.JumpRampLength, JumpLandingLength), and the shortest flight it may have, as a
    // share of the retail one (RaceTrackOptions.JumpMinScale): a small island's short leaps.
    public double? JumpRampLength { get; set; }
    public double? JumpLandingLength { get; set; }
    public double? JumpMinScale { get; set; }
    // The plan's gap jumps: GapJump's, then GapJumps'.
    public List<int[]> AllGapJumps => new[] { GapJump }.Concat(GapJumps ?? Array.Empty<int[]>()).OfType<int[]>().Where(j => j.Length == 2).ToList();
    // Cells over which each end of the pit lane moves out to its full offset beside the lap (24 when not given).
    public double? PitTaper { get; set; }
    // The road's own widths (cells from its middle), for an island too small for the usual road: the asphalt's edge, the curbs' outer
    // edge, the verge's, and how far beyond that the levelled ground blends back into the island's.
    public double? AsphaltHalf { get; set; }
    public double? CurbHalf { get; set; }
    public double? VergeHalf { get; set; }
    public double? Blend { get; set; }
    // A raised road (with Heights): the first and last point of a stretch that stands in the air on piers -- Celebration Island's lap
    // winds up round the statue and comes back down over itself, and the engine's ground is one height map. The ground under it is left
    // as it is; the road is a row of decor pieces following the plan's heights at any grade (RaisedHalf cells from its middle to its
    // rail), and the engine's race-track mode drives on it (RACEMOD.CPP: the raised road is a floor of its own).
    // A sprint (Open) may have several raised stretches, each its first and last point in turn: [from, to, from, to ...] -- Polar Island's
    // has its carried jump over the main straight and its jump onto the rocky peak, with the ground road between them.
    public int[]? Raised { get; set; }
    public double? RaisedHalf { get; set; }
    // How far behind each other the grid's spots are (RaceTrackScenes.GridSpot), when not the usual 3.5: the lava lake's lap comes down a
    // ramp onto its dock just behind the grid, which stands two abreast there (1.75).
    public double? GridStep { get; set; }
    // How far behind the start line pole is and how far either side of the road's middle the grid's two columns are (RaceTrackScenes.GridSpot),
    // when not the usual 3 and 1.75: the Temple of Bú's columns stand apart, its flag marshal between them ahead of the front row.
    public double? GridFirst { get; set; }
    public double? GridSide { get; set; }
    // How far every power-up of a row stands from the edges of its cube at the least (cells; RaceTrackScenes.MushroomSpots), when a row
    // may not stand across one: an actor is in one scene, the cube it stands in, so a row across an edge shows the car only the ones in its
    // own scene -- the Temple of Bú's ramp down into the lower hall runs along a cube's edge.
    public double? ItemCubeMargin { get; set; }
    // A footing of ground under a start gantry's post that stands over a hole (RaceTrackBuilder.PostFootings): the lava lake's dock is
    // narrower than its gantry.
    public bool GantryFootings { get; set; }
    // How near a cube the island hasn't got the lap's middle may come (cells), when not the ground road's verge and half a cell more
    // (RaceTrackBuilder.IslandEdgeMargin): a raised road whose rails are what the car keeps within -- Island CX, one cube, its road round
    // its corner towers over the gas and its halls' lanes along the room's walls, all of them near the cube's edges.
    public double? EdgeMargin { get; set; }
    // The ground cut down where it comes near the raised road's deck (RaceTrackBuilder.CutUnderRaised: the lava lake's lap, which runs
    // along cliffs and the crater's rim; the statue track's was left as it was built).
    public bool RaisedCut { get; set; }
    // The ground under the buildings KeepBodies keeps (and KeepGroundMargin cells round them) left as it is, unless the road's own surface
    // runs over it: a road's verge and embankment, blended into the ground, lifted Citadel Island's pharmacy 950 units with the ground
    // under its origin (decors follow it, IslandOps.DecorFollow) and cut the hill under its lighthouse's door (2026-10-06).
    public bool KeepGroundUnder { get; set; }
    // The lap's middle moved off the buildings KeepBodies keeps, as it is kept off the island's edge (KeepClear): its curbs half a cell
    // clear of each one's footprint where the island's edge leaves room -- the town circuit past Mr. Paul's house and the ticket office.
    public bool KeepClear { get; set; }
    // A building KeepBodies keeps that the road's surface still runs into from one side made shallower on that side, its front -- the far
    // side -- as it was (RaceTrackBuilder.TrimKept): the user's way with Citadel Island's buildings, "not quite as deep so they don't
    // interfere with the track" -- the pharmacy against the town circuit's bridge ramp.
    public bool TrimKept { get; set; }
    // Kept pieces cut down to a wall (RaceTrackBuilder.ThinKept): each squeezed toward one side of its own box (Toward: west, east, north or
    // south) until it is Cells deep, so its far face -- the building's own wall -- stands against that side. A building is several pieces
    // that share their inner sides, open there: one piece kept between two roads (Citadel Island's shop, the piece with its door, under the
    // town circuit's bridge and between its two streets) has its neighbours kept as its walls (2026-10-06).
    public ThinKeptPiece[]? ThinKept { get; set; }
    // Huts the road drives through (RaceTrackDriveThrough): made bigger and cut open where it runs -- the Island of the Francos' village.
    public DriveThroughHut[]? DriveThrough { get; set; }
    // Pipes over the road (RaceTrackPipes): gantries along stretches of the lap, steam from their tops and oil dripping onto the road -- the
    // Island of the Francos' refinery. From and To are the plan's points.
    public PipeRun[]? Pipes { get; set; }
    // Steam jets across the road (RaceTrackPipes.Place): along stretches of the lap, out of the gantries' uprights there (out of the rail
    // where a stretch has none: PlaceJets), one side of the road and then the other -- the Gazogem factory's steam, blowing in bursts that
    // hit a car in them. From and To are the plan's points.
    public SteamJetRun[]? SteamJets { get; set; }
    // A pipeline over the lap (RaceTrackPipes.PlacePipeline): the Island of the Francos' from the Gazogem factory to the air-boat.
    public PipeLine? Pipeline { get; set; }
    // Tunnels over the raised road (RaceTrackTunnel): Otringal's over the bridge to its square island. From and To are the plan's points.
    public TunnelRun[]? Tunnels { get; set; }
    // Lava balls (RACEMOD.CPP lavaball=): balls of fire shot up out of the lava at Source (plan cells) and raining onto the stretch of the
    // lap From..To (the plan's points), one every Every ms or so -- Volcano Island's (the user, 2026-10-08).
    public LavaBallRun[]? LavaBalls { get; set; }
    // Lava geysers (RACEMOD.CPP lavageyser=): as LavaBalls, but every so often a stream of lava shot up into the air and Balls balls at once
    // showering the stretch -- Volcano Island's (the user, 2026-10-11: "streams of lava randomly shooting up into the air sending lava balls
    // showering down onto the track").
    public LavaBallRun[]? LavaGeysers { get; set; }
    // Crystal shards (RACEMOD.CPP crystalshards=): as LavaGeysers, red crystal shards shot up out of the volcano (Source, a height its
    // third number), Balls of them at a time falling onto the stretch, each bursting where it lands and stunning the cars near it.
    public LavaBallRun[]? CrystalShards { get; set; }
    // Machine guns on knolls inside corners (RaceTrackGunner, RACEMOD.CPP gunner=): Otringal's Franco gun, firing bursts onto the corner's
    // inner half (the user, 2026-10-09).
    public GunnerRun[]? Gunners { get; set; }
    // A roulette wheel the lap runs through (RaceTrackRoulette, RACEMOD.CPP roulette=): Otringal's by the casino (the user, 2026-10-09).
    public RouletteRun? Roulette { get; set; }
    // Stretches of a raised road with no road at all (with Raised), each [first point, last point]: no deck, no piers and no floor of the
    // race-track mode's -- the cars drive on whatever the island has there, where they like, the route only their way through it (the
    // opponents' line, the grid's places, the scenes). The Emperor's palace's rooms (the user, 2026-10-12: "For the inside of the palace
    // let's remove the track but add some arrows to allow cars to take multiple directions").
    public int[][]? Bare { get; set; }
    // Stretches of a raised road under the ground (with Raised), each [first point, last point]: Island CX's road through its door and down
    // to the halls under its gas, and back up out of the door on the other side (the user, 2026-10-15). The race-track mode drives them
    // whatever ground is over them and finds no gas there (RACEMOD.CPP: raceraised.txt's eighth number); the builder cuts no ground for them
    // and stands no piers under them.
    public int[][]? Under { get; set; }
    // Where the cars drive where they like (with Bare), each [x0, z0, x1, z1] (cells from the origin): every cube one reaches has a
    // scene (PalaceTrack.SceneCubes), and the race-track mode's camera follows the car's own trail there, low (RACEMOD.CPP open_area=).
    public double[][]? OpenAreas { get; set; }
    // Arrows on the floor (with Bare), each [x, z (cells from the origin), y (the floor's height), the way it points (x, z)]: the ways
    // on through the palace's rooms (RaceTrackBuilder.PlaceFloorArrows).
    public double[][]? FloorArrows { get; set; }
    // The opponents' own ways through where the cars drive where they like (with Bare): each a line of [x, z] (cells from the origin) from
    // the start line to where it meets the route again; the second driver takes the first, the third the second, and so on round
    // (RaceTrackBuilder.RouteThrough). The first keeps the route itself, the test pilot's.
    public double[][][]? OpenRoutes { get; set; }
    // People in the cars' way (RaceTrackGuards, RACEMOD.CPP guard=), each [kind, which, x, z (cells from the origin), the floor's height,
    // the way they face (x, z), how far they step out (cells)]: the Emperor's palace's soldiers, pigheads and Stan (2026-10-13).
    public double[][]? Guards { get; set; }
    // Teleporters (RACEMOD.CPP teleport=), each [the box a car is taken in by: x0, z0, x1, z1 (cells from the origin), y0, y1 (world); where
    // it comes out: x, z (cells), y, the way it looks then (the engine's turn)]: the Emperor's palace's fireplaces (2026-10-13).
    public double[][]? Teleports { get; set; }
    // Gas monsters rising out of the gas beside the road to bite cars (RaceTrackGasMonster, RACEMOD.CPP gasmonster=): Otringal's docks and
    // the islets of Baldino's crash (the user, 2026-10-09).
    public GasMonsterRun[]? GasMonsters { get; set; }
    // Flying gas monsters to and fro beside the road, spitting fire balls at the cars (RaceTrackFlyers, RACEMOD.CPP flyer=): Island CX's
    // hall under its gas (the user, 2026-10-15).
    public FlyerRun[]? Flyers { get; set; }
    // A giant frog the lap drives through, into its mouth and out of its back (RaceTrackFrog, RACEMOD.CPP frog=): Wannies Island's
    // (the user, 2026-10-14).
    public FrogRun? Frog { get; set; }
    // Branches of a raised road: ways off the lap and back onto it (BranchRun; RACEMOD.CPP raised_branch=) -- Wannies Island's shortcut over
    // its boost panel and jump (the user, 2026-10-14: "Both: jump as a shortcut").
    public BranchRun[]? Branches { get; set; }
    // Giant hoops across the lap (RaceTrackHoop): Otringal's dog show's hoop, made big enough for the cars to drive through (2026-10-09).
    public HoopRun[]? Hoops { get; set; }
    // Decor bodies that stay where they are when the ground under them is cut or raised (IslandOps.DecorFollow): Otringal's gatehouse,
    // which the race track's tunnel runs under -- the cutting beyond the tunnel's mouth reaches the ground under its origin (2026-10-08).
    public int[]? StayPut { get; set; }
    // The raised road's colours stretch by stretch (DeckTheme by name: "dock", "refinery", "village"), From and To the plan's points;
    // elsewhere the standard greys, red and white.
    public ThemeRun[]? Themes { get; set; }
    // The road bridge's deck at least this high (RaceTrackOptions.RoadBridgeLeast): over a building the plan keeps under it -- the town
    // circuit's deck over Citadel Island's shop, whose top is 3500.
    public double? DeckLeast { get; set; }
    // The start line's point, for a lap with no pit lane (with one, the line is in the pit lane's middle).
    public int? Start { get; set; }
    // A sprint, not a lap (Polar Island's dream race): the route runs from its first point to its last and doesn't come back round, so
    // the road has two ends; the race starts at Start and ends at the finish line, at the point Finish. No checkpoints: the racing
    // lines run from the start line to the finish.
    public bool Open { get; set; }
    public int? Finish { get; set; }
    // The lowest the road is laid over the sea, when not the usual 700.
    public double? SeaClearance { get; set; }
    // Where the opponents' cars wait while the player qualifies, for a lap with no pit lane: [x, z, heading x, heading z] each.
    public double[][]? PitSpots { get; set; }
    // Decor bodies that stay where they are under the raised road (a statue the road winds round): where one's collision box reaches
    // into the road's space the box is cut down under the road instead of the object being cleared.
    public int[]? KeepBodies { get; set; }
    // Decor bodies taken off the island wherever they are: what the road cut through that means nothing without it (the Island of the Francos' piece of rainbow, the user, 2026-11-01:
    // "a random part of a rainbow that isn't connected to anything")
    public int[]? DropBodies { get; set; }
    // Hand adjustments of the checkpoints the builder places (PlaceCheckpoints), the user's, track by track, testing with the race-track
    // mode's missed-checkpoint alert (2026-10-14): CheckpointTweak.
    public CheckpointTweak[]? CheckpointTweaks { get; set; }
    // The plan's own checkpoints only (CheckpointTweaks' added lines), none in the corners: a route with several ways through it, all of
    // them good -- the Emperor's palace's. The user, 2026-10-28: "By design there are a few routes that can be taken in the palace and these
    // should all be valid", "add a check point at the top of the up loop and the top of the down loop".
    public bool OwnCheckpoints { get; set; }
    // No more than this many cells along the road without a checkpoint (0: as the corners have them): lines added, evenly, where the
    // corners' are further apart -- a long sweeping bend no corner's line is in, Polar Island's loop north of its crossing, which a car
    // could skip by turning off at the crossing (the user, 2026-10-28: "a user has found a massive track shortcut").
    public double CheckpointEvery { get; set; }
    // Decors whose top is this high or higher stay, whatever their body, as KeepBodies' do (their collision boxes cut down under a raised
    // road that passes over them): Polar Island's rocky peak and its plateau are decors, and its jump lands on the peak's top -- the
    // build took the peak's columns away under the road, down to the sea, and left the road on its piers in mid-air (2026-10-06).
    public int? KeepAbove { get; set; }
    // Single decors that stay where they are, as KeepBodies' do, named by [body, island cell x, island cell z] (a point in the decor's box):
    // a piece whose body is used all over the island -- a lamp's head -- kept here only. Otringal's footbridge under the raised road by its
    // tightest bend: its west wall and a lamp's head, the user, 2026-11-15, "it's not in the way of the track", "restore the lamp head too".
    public double[][]? KeepPlaced { get; set; }
    // A raised road's banking (with Raised), one number for each point: how much the road's surface rises across it, per unit of the way
    // to the left of the way the lap runs (so a bend to the left, its inside the lower, has it negative). The Elevator Platform's lap is
    // a rollercoaster: it leans into its bends.
    public double[]? Bank { get; set; }
    // For the race-track mode, on a raised road: how much the road's grade changes what a car can do there -- its top speed is that of
    // its gear times (1 - Gravity x grade), between a half and twice it, so it crawls up a lift and runs away down a drop. None: a
    // car goes as fast uphill as down.
    public double? Gravity { get; set; }
    // For the race-track mode, on a raised road: the camera that follows the car rides the road behind it -- [cells behind the car,
    // units over the road, cells ahead of the car that it looks at] -- instead of hanging on an arm behind the car, which the road's
    // other levels, a drop's crest and a tight bend all get in the way of. Two more, both or the first: [..., units over the road its
    // sight line ends at the car (0: its wheels -- the eye then rises to some 4,000 over a level road to see them; at the car's middle
    // it stays as low as asked), units over the road ahead it looks at (300)] -- the Emperor's palace's, a level view under the domes. A sixth, 1:
    // the camera goes across with the car where it drives off the road onto a floor beside it (RaisedFloors: the Temple of Bú's).
    public double[]? RailCamera { get; set; }
    // Decor bodies a raised road's piers may stand on (a platform's decks); with this given, the piers are placed by the island's real
    // shapes (RaceTrackScenery) -- on the sea, the ground or one of these, clear of everything else, beside the road where they cannot
    // stand under it. Without it they stand on the ground under the road's middle or are left out.
    public int[]? PierBodies { get; set; }
    // Land mines: [cell x, cell z] each (from the origin), off the road where a car could go round part of the lap -- Mosquibees Island's
    // way round its jump. Each is a copy of the retail Desert island's mine (RaceTrackScenes.AddMine).
    public double[][]? Mines { get; set; }
    // Vertical loops (with Heights): each [the point at the ring's foot, the ring's radius to its road surface (cells), how far across the
    // car comes down from where it went in (cells), the gap at its top (degrees, 0: none)]. A ring stands on the road there, in the plane
    // of the lap's way (RaceTrackLoopBody), and the engine's race-track mode carries the car round it (RACEMOD.CPP RaceMod_Loop): round a
    // whole ring as a real car would go, falling off if too slow; round a ring with a gap at its top at the speed it came in with, over
    // the gap upside down. The road must run straight and level for the radius and more either side of the foot. A fifth number: the
    // ring's band, from its middle to its rails (cells; RaceTrackBuilder.LoopBandHalf when not given) -- the Emerald Moon's are as wide as
    // its road, drifting across a deck twice as wide. A sixth number: the road steps sideways at the foot, by the shift -- the first
    // number is then the last point of the road the car comes in on, its lane's middle, and this the first of the road it goes on along,
    // the other lane's; the points between, the step under the ring, have no deck and no floor (the Emerald Moon's from 2026-10-12, the
    // user: "it should be a single width going into loop, and an offset single width coming out of the loop"). A negative shift: in on
    // the right, out on the left. A seventh: the side the camera watches the ring from, 1 the side the car goes in on (the default), -1
    // the other.
    public double[][]? Loops { get; set; }
    // A raised road's width point by point (with Raised): cells from its middle to its rail, instead of RaisedHalf everywhere -- the
    // Emerald Moon's lap widens to the reactor's dish for its jump, to twice its width at its loops and beside its straight for the pit lane.
    public double[]? RaisedHalfs { get; set; }
    // The widths the racing line is planned within, point by point (with RaisedHalfs), when they aren't the road's own: Island CX's road
    // made wider where there was room (2026-10-17, the user: "let's keep the current route"), its racing line left where it was.
    public double[]? LineHalfs { get; set; }
    // A strip of road beside a raised road, point by point (with Raised): [from, to] cells across it (the builder's Across; equal: none).
    // The Emerald Moon's pit lane (2026-10-12, the user: "remove the fence and have an extra strip of road with clear space between the
    // start/finish line and the pit straight with the pit lane being wider"): it grows out of the road's edge, then moves apart from it,
    // clear space between them, and back. Its own deck and rails; the race-track mode's floor and rail know it (RACEMOD.CPP StripLo/Hi).
    public double[][]? RaisedStrips { get; set; }
    // Jumps the engine carries the car over (with Raised), each [the take-off ramp's foot, its lip, the landing lip, the landing hill's
    // foot]: the plan's heights from foot to foot are the car's way -- a ramp curving up, the flight, a hill curving down -- and the road
    // has no deck between the lips. The race-track mode (RACEMOD.CPP arcjump=) takes the car at the ramp's foot and carries it along that
    // way, from one cube into the next if it crosses one: the Emerald Moon's leap over the whole reactor. A fifth number: where
    // the camera is while the car is carried -- 1 or -1 beside the jump, on the side the builder's Across points to or the other (the
    // default, 1), 0 behind the car as on the road (Polar Island's jump over its main straight).
    public int[][]? ArcJumps { get; set; }
    // Places a slick lies on the road (RACEMOD.CPP spill=), each [x, z (cells from the origin), the road's height], and lies again a while after a car has taken it: the Long Table's
    public double[][]? Spills { get; set; }
    // A white stripe along a raised road (with Raised): [first point, last point, how far across from the road's middle (cells, the way
    // the builder's Across points)] -- between the Emerald Moon's straight and the pit lane beside it on the same deck.
    public double[]? PitStripe { get; set; }
    // A fence along that stripe (with PitStripe): Citadel Island's white fence (CITADEL.OBL's bodies 53 and 54), solid, between the race
    // lanes and the pit lane. The racing lines keep off the pit lane's side of it.
    public bool PitFence { get; set; }
    // The grid's spots moved across the road by this much (cells, the way the builder's Across points): onto the Emerald Moon's race lanes,
    // beside its pit lane on the same deck (RaceTrackScenes.GridSpot).
    public double? GridShift { get; set; }
    // The raised road's pieces this many cells long, not 4: an island whose cubes are full of decors -- each piece is one, and a cube holds
    // 200 (Otringal's town and palace, 2026-10-08).
    public double? RaisedPiece { get; set; }
    // The plan's points as they are, not spaced again along their line (they are already, Spacing apart): the Emerald Moon's steps under
    // its rings are sharp corners, which spacing the points again cut -- the way in's last point off its lane, the ring turned with it.
    public bool KeepPoints { get; set; }
    // Boost panels on a raised road (with Raised): each [first point, last point, how far across from the road's middle it begins and ends
    // (cells, the way the builder's Across points)] -- chevrons on the deck there, and a car with two wheels on it is at 120 km/h at once
    // (RACEMOD.CPP boostpanel=; Volcano Island's in its pit lane, the user, 2026-10-10).
    public double[][]? BoostPanels { get; set; }
    // Lava falls (RaceTrackLavaFall): a crag of rock with lava pouring down its face into a pool, made in the island's ground.
    public LavaFallRun[]? LavaFalls { get; set; }
    // Crystals (RaceTrackCrystals): the island's own crystal clusters made big, standing by the road; and arches of crystal over it.
    public CrystalRun[]? Crystals { get; set; }
    public CrystalArchRun[]? CrystalArches { get; set; }
    // The island by car off the race: bridges off the lap (RaceTrackBridge; RACEMOD.CPP open_area='s seventh number) and ways graded and
    // opened over the ground (RaceTrackGroundWay) -- Volcano Island's, the user, 2026-12-13: "Let's also change the island so that a car
    // can drive around it - there's a large lava river that runs though the island let's add a bridge"
    public BridgeRun[]? Bridges { get; set; }
    public GroundWayRun[]? GroundWays { get; set; }
    // The Temple of Bú's cells the road passes through (TempleLayout's x, layer, z): doorways cut through its walls where the road goes
    // (TempleTrack builds the island without them).
    public int[][]? TempleCuts { get; set; }
    // ... and the floors they take, laid again (TempleIsland.Carve): each column the road comes within reach of, [x, z, the highest a cell
    // may stand there, the layer to lay a floor at, the floor's layer round it] (the last two left out where there is none).
    public int[][]? TempleFloors { get; set; }
    // ... and the skirts under the floors kept beside them: each [x, z, from layer, to layer].
    public int[][]? TempleSkirts { get; set; }
    // ... and cells the race fills, each [x, z, from layer, to layer, the x and z of the column whose bricks they take, layer by layer]: the
    // hidden passage's door walled up (the Temple of Bú's secret shortcut, 2026-10-19: TempleIsland.Carve; LBA1's door in there left out).
    public int[][]? TempleWalls { get; set; }
    // The floor beside a raised road, point by point (with Raised): [from, to] cells across it (the builder's Across), as RaisedStrips, but
    // never drawn -- the race-track mode's floor and rail only (RACEMOD.CPP's strip): where the road lies on a floor level with it, the cars
    // drive off it onto that floor as far as it goes (the Temple of Bú's ground stretch, the user, 2026-10-19: "let's have it sit on the
    // ground ... drop the track guard rails where it's level with the ground"). [0, 0]: none.
    public double[][]? RaisedFloors { get; set; }
    // A raised road's sides with no rail, point by point (with Raised): [the -Across side, the +Across side], 1 none -- its curb flat to the
    // road's edge (RaceTrackRaisedBody.Tile's flush): where it lies level with the floor beside it.
    public double[][]? RaisedFlush { get; set; }
    // Stretches of the lap a shortcut skips -- a teleporter's (the Temple of Bú's hidden passage) -- each [first, last], the plan's points:
    // no checkpoint on them, so a lap through the shortcut counts.
    public int[][]? Shortcuts { get; set; }
    // Where the raised road's rail lets a car go off its edge (RACEMOD.CPP rail_open=), each [y0, y1 (world), then the corners x, z of a
    // polygon (cells from the origin)]: a car between those heights driven past the road's edge in it goes off it and falls to the road
    // under it -- the Temple of Bú's spiral drop, 2026-10-20.
    public double[][]? RailOpens { get; set; }
    // Sea made land: each [x0, z0, x1, z1 (cells from the origin), height, or none for the land's round it] -- an arm of the sea up to the road,
    // Citadel 2's by the lighthouse (MakeLand)
    public double[][]? GroundFills { get; set; }
    // Low ground beside the road made land: x0, z0, x1, z1 (cells), its height, how low a corner has to be, a land cell x, z to take the tile from. The ground beside Celebration Island's
    // start line goes down to the gas in a pocket no fill finds, it being ground (the user, 2026-11-01: "Can we fully fill this gap")
    public double[][]? ShoreFills { get; set; }
    // The ground raised to a height: x0, z0, x1, z1 (cells), the height, how fast it falls to the land round it a cell. Citadel 2's far side of the drawbridge,
    // built low for the fine weather's island, its mill wheel in the air over it (RaiseGround)
    public double[][]? RaiseGround { get; set; }
    // Steep banks eased: x0, z0, x1, z1 (cells from the origin), the most a corner may stand over the one beside it (world units a cell) --
    // only lowered, so the ground at a bank's foot (the road) stays and its cliff is cut back into a slope that steep (EaseBanks). Citadel's
    // ridge left of the school, a sheer grass bank over the storm track's hairpin but for a walkable slope at its west end (the user,
    // 2026-11-14: "flatten the steep section to match the slope that's on the left of the green area"). Then any number of x, z, r (cells
    // from the origin): rounds of ground kept as they were -- the ridge's telescope, lowered with it, the user, 2026-11-15: "let's lift the
    // telescope back up to it's original height along with the ground underneath it"
    public double[][]? BankEases { get; set; }
    // Cells of level ground kept past the verge where the land rises straight up beside the road (SetBackBanks): Mosquibees Island's mounds
    public double SetBack { get; set; }
    // A car kept off the walls beside the road, sliding along them (RoadWalls)
    public bool WallRail { get; set; }
    // A rail along one edge of the road, [first plan point, last, side: 1 the driver's right, -1 his left], wall or no wall, for WallRail's RoadWalls: where the ground by the road
    // is a bank a car can run up (the user, 2026-11-02, Mosquibees: the inside of the spiral)
    public int[][]? SideRails { get; set; }
    // The bridge's railings starting at its deck, not on along the landing before it: Mosquibees Island's stood out past the rock beside it, a messy slot between them (the user, 2026-11-02)
    public bool DeckRailOnDeck { get; set; }
    // Decors moved up or down: cube x, cube z, body, those with Z at least this, their new Y; and copies of decors as other bodies beside them: cube x, cube z,
    // body, Z at least this, the copy's body, its box's XMin, XMax (LiftDecors)
    public int[][]? LiftDecors { get; set; }
    public int[][]? CopyDecors { get; set; }
    // A fence closed across a corner: cube x, cube z, the post's body, the new post's x, z, the post to join it to's x, z, their height (FenceLinks)
    public int[][]? FenceLinks { get; set; }
    // Ground drawn as water inland, by the road, drawn as the land round it (ClearBlueGround)
    public bool ClearBlueGround { get; set; }
    // Every decor held up by nothing goes, not only the ones the road's build left so: Polar Island's, made from LBA1's bricks with nothing
    // under them over the sea
    public bool ClearFloaters { get; set; }
    // The light along the road no less than this (0..15): Polar Island's low sun left its white kerbs grey, the palette having a true white
    public int? RoadLight { get; set; }
    // Halloween (Temple.TempleHalloween): the decor about the road, the spooks that fly over it, the mushrooms made pumpkins.
    public LBAAssembler.Terrain.Temple.HalloweenRun? Halloween { get; set; }
    public bool Planned => Heights is { Length: > 0 } h && h.Length == Points.Length;

    // The plan's own road widths and sea clearance, onto the options a build uses.
    public void ApplyTo(RaceTrackOptions o)
    {
        if (AsphaltHalf is { } a) o.AsphaltHalfWidth = a;
        if (CurbHalf is { } c) o.CurbHalfWidth = c;
        if (VergeHalf is { } v) o.VergeHalfWidth = v;
        if (Blend is { } b) o.BlendWidth = b;
        if (SeaClearance is { } s) o.BridgeClearance = s;
        if (RaisedHalf is { } r) o.RaisedHalfWidth = r;
        if (JumpRampLength is { } jr) o.JumpRampLength = jr;
        if (JumpLandingLength is { } jl) o.JumpLandingLength = jl;
        if (JumpMinScale is { } js) o.JumpMinScale = js;
        if (GridStep is { } gs) o.GridStep = gs;
        if (GridFirst is { } gf) o.GridFirst = gf;
        if (GridSide is { } gsd) o.GridSide = gsd;
        if (ItemCubeMargin is { } icm) o.ItemCubeMargin = icm;
        if (GridShift is { } gsh) o.GridShift = gsh;
        if (RaisedPiece is { } rp && rp >= 1) o.RaisedPiece = rp;
        o.PitFence = PitFence && PitStripe is { Length: 3 };
        o.GantryFootings = GantryFootings;
        o.PierBodies = PierBodies?.ToHashSet();
        o.EdgeMargin = EdgeMargin;
    }

    public static RaceTrackPlan Load(string path)
    {
        using var stream = File.OpenRead(path);
        return Read(stream);
    }

    public static RaceTrackPlan Read(Stream stream)
    {
        // (comments and trailing commas allowed: a plan file written by hand -- docs/racetrack/sample_track_plan.json explains itself in them)
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        try { return JsonSerializer.Deserialize<RaceTrackPlan>(stream, options) ?? throw new InvalidDataException("The plan is empty."); }
        catch (JsonException error) { throw new InvalidDataException($"The plan is not a race track plan: {error.Message}", error); }
    }

    // The track an island's route ships as inside the program (docs/racetrack/*_track_plan.json).
    public static RaceTrackPlan Built(RaceTrackIsland island) => Resource(island.PlanResource, island.Name);

    // The track of the island's other-weather file, when it has one of its own (Citadel Island's town circuit, in CITABAU); null when
    // that file is built with the same track as the island's own.
    public static RaceTrackPlan? BuiltTwin(RaceTrackIsland island) =>
        island.TwinPlanResource is { } name ? Resource(name, $"{island.Name} in its other weather") : null;

    private static RaceTrackPlan Resource(string name, string what)
    {
        using var stream = typeof(RaceTrackPlan).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidDataException($"This build of the program has no built-in track plan for {what}.");
        return Read(stream);
    }
}

internal enum CrossingStyle { Level, Viaduct, Jump, Bridge }

internal sealed class ThinKeptPiece
{
    public int Body { get; set; }
    public string? Toward { get; set; }
    public double Cells { get; set; } = 0.25;
}

// Where a jump takes off and lands (island cell coordinates), what the scene needs to run it. Index: which of the lap's jumps (its zone,
// its flight and its labels in the hero's track script are its own); S0, S1: where its flight starts and ends along the lap (cells, the
// lap's own distance from its first point: the flight is over that stretch of it, and no other).
// A vertical loop as built (RaceTrackPlan.Loops): its foot (island cells), the road's height there, the lap's way, the ring's radius and
// how far across the car comes out of it (cells), its top's gap (degrees), and the lap's point at the foot.
// Band: the ring's band from its middle to its rails (cells). Out: on a lap whose road steps sideways at the ring's foot (a plan's loop
// with a sixth number), the road's first point past the step -- the way out of the ring -- and Point the last before it; -1 otherwise.
// Camera: the side of the ring the camera watches it from while a car goes round, 1 the side it goes in on, -1 the other.
internal sealed record LoopInfo(double X, double Z, double Y, double DirX, double DirZ, double Radius, double Shift, double Gap, int Point, double Band = 0,
    int Out = -1, int Camera = 1);

// A hand adjustment of one of the lap's checkpoints (RaceTrackPlan.CheckpointTweaks): the one numbered Number as the race counts them
// from the start line (1 the first), or -- when Near is given -- the one whose line's middle is nearest Near (plan cells, within 12);
// moved to the lap's point nearest At (plan cells) when that is given, the line there reaching across the road at least (the road's
// edge), however near another part of the lap is; and its left and right ends (the driver's, the way the lap runs) Left and Right cells
// further out. The user, 2026-10-14: "Let's move check point 3 for CITADEL.ILE so it's further round at the middle of the corner",
// "extend checkpoint 4 slightly further to the left", "Desert, extend check point 7 slightly both left and right, then check point 8
// extend left".
internal sealed class CheckpointTweak
{
    public int Number { get; set; }
    public double[]? Near { get; set; }
    public double[]? At { get; set; }
    public double Left { get; set; }
    public double Right { get; set; }
    // (a line of the plan's own at At, beside the builder's, where a corner can be cut between two of them -- "On Desert.ile we need to
    // add a check point between 12 and 13, so the corner can't be skipped")
    public bool Add { get; set; }
    // (... or at the plan's point Point, in place of At: on a spiral, whose turns are over one another, the turn of that point's height)
    public int? Point { get; set; }
}

internal sealed record JumpInfo(double StartX, double StartZ, double LandX, double LandZ, double DirX, double DirZ, int Beta, double Height,
    int CubeX, int CubeZ, List<(int X0, int Z0, int X1, int Z1)> Boxes, int Zone, int Anim, double FlightScale, double FlightCells,
    int Index = 0, double S0 = 0, double S1 = 0, double Drop = 0);

internal sealed class RaceTrackOptions
{
    public double AsphaltHalfWidth { get; set; } = 3.5;
    public double CurbHalfWidth { get; set; } = 4.5;
    public double VergeHalfWidth { get; set; } = 6.0;
    // Cells over which the levelled ground blends back into the natural ground beyond the verge.
    public double BlendWidth { get; set; } = 7.0;
    // Steepest climb along the road, height per horizontal distance.
    public double MaxGrade { get; set; } = 0.09;
    // Cross slope in a bend: height units per cell of the way across, per (1 / turn radius in cells).
    public double BankGain { get; set; } = 700;
    public double MaxBank { get; set; } = 70;
    // How far the ground height along the road is smoothed (cells).
    public double ProfileSmoothing { get; set; } = 6;
    // How far the grade-limited profile is smoothed again (cells), so crests and dips are rounded rather than kinks.
    public double VerticalSmoothing { get; set; } = 4;
    // Where the road is lowest above the sea when it crosses water.
    public double BridgeClearance { get; set; } = 700;
    public double Spacing { get; set; } = 0.5;
    // What stands where the lap crosses itself: nothing (level crossing), a viaduct of retail arches over it, or a jump (the retail
    // Desert island's own "car jump": a scripted flight of the buggy, see RaceTrackScenes).
    public CrossingStyle Crossing { get; set; } = CrossingStyle.Bridge;
    // The hero's animation number that plays the jump's flight (RaceTrackJumpAnim: a longer copy of the retail flight, ANIM.HQR 51, which
    // Twinsen plays as 67). How much longer is decided by the layout (PlanJump): the flight carries the car from the take-off strip over
    // the gaps and the other road to JumpLandInto cells down the far ramp. Each island's own (RaceTrackJumpAnim.GenericFor, set by
    // RaceTrackService.Prepare), so the tracks of several islands built together each fly their own.
    public int JumpAnim { get; set; } = RaceTrackJumpAnim.Generic;
    public double JumpLandInto { get; set; } = 3.5;
    // The scenario zone number of the take-off strip and the labels the hero's track script gets.
    public int JumpZone { get; set; } = 40;
    // A jump clears the other road more easily the steeper it crosses it, so near the crossing the straighter road is turned until the two
    // meet at an angle, and bent back to the drawn course over the next cells. The steepest angle from JumpCrossingAngle down to
    // JumpMinCrossingAngle (degrees) is used whose turned road comes no closer than JumpClearance cells to any other part of the lap
    // (away from the crossing itself): turned too far, the stretch beyond the jump ran into the next part of the lap and read as a
    // second crossing.
    public double JumpCrossingAngle { get; set; } = 64;
    public double JumpMinCrossingAngle { get; set; } = 36;
    public double JumpClearance { get; set; } = 12.5;
    // The ramps. The up ramp climbs this high above the road over this many cells, to a lip; between the lip and the other road's curbs
    // lies a gap of sand this many cells long (measured along the road), and as much again between the other road and the down ramp,
    // which runs back down to the road over this many cells. The down ramp's top is lower than the lip: the flight ends lower than it
    // starts, and it lands a few cells down the ramp.
    public double JumpRampHeight { get; set; } = 800;
    public double JumpRampLength { get; set; } = 8;
    public double JumpGap { get; set; } = 3;
    public double JumpLandingLength { get; set; } = 12;
    // The shortest flight a jump has, as a share of the retail one (17.6 cells): a plan's short leaps fly less (RaceTrackPlan.JumpMinScale).
    public double JumpMinScale { get; set; } = 1;
    // How far behind each other the grid's spots are (RaceTrackScenes.GridSpot; RaceTrackPlan.GridStep).
    public double GridStep { get; set; } = RaceTrackScenes.DefaultGridStep;
    // How far behind the start line pole is, and the grid's columns either side of the road's middle (RaceTrackScenes.GridSpot;
    // RaceTrackPlan.GridFirst, GridSide).
    public double GridFirst { get; set; } = RaceTrackScenes.GridFirst;
    public double GridSide { get; set; } = RaceTrackScenes.GridSide;
    // How far apart the power-ups' rows of mushrooms are round the lap (RaceTrackScenes.MushroomSpots): seconds of driving, the lap cut
    // into even stretches about this long, a row in each. With ItemSpacingCells, every that many cells of road instead -- the rule until
    // 2026-10-17 was every 40 cells, a row every second or two (ScriptRoundTrip buildtogether's RT_ITEM_SPACING, for comparisons:
    // tools/RaceTrackStress/items.py).
    // (8 s until 2026-10-20, when the user asked for about 1.5 times the power-ups: 16/3 s -- every track's rows 168 to 255 in all; then,
    // the same day, rows spread across a wide road's width and the user: "spread item pickups out slightly more, currently the second we've
    // used one powerup there's another one almost instantly": 6.5 s)
    public double ItemSpacing { get; set; } = 6.5;
    public double? ItemSpacingCells { get; set; }
    // How far each power-up of a row stands from its cube's edges at the least, or 0: anywhere (RaceTrackPlan.ItemCubeMargin).
    public double ItemCubeMargin { get; set; }
    // A footing under a gantry's post that stands over a hole (RaceTrackPlan.GantryFootings).
    public bool GantryFootings { get; set; }
    // How near a missing cube the lap's middle may come (RaceTrackPlan.EdgeMargin), or null: the verge's width and half a cell more.
    public double? EdgeMargin { get; set; }
    // The grid moved across the road (RaceTrackPlan.GridShift, cells).
    public double GridShift { get; set; }
    // How long each of the raised road's pieces is, cells (RaceTrackPlan.RaisedPiece; a decor body each).
    public double RaisedPiece { get; set; } = 4;
    // A fence along a raised road's stripe (RaceTrackPlan.PitFence), and its bodies -- a section and its end post, copied from Citadel
    // Island's own (RaceTrackService.Prepare).
    public bool PitFence { get; set; }
    public byte[]? FenceSection { get; set; }
    public byte[]? FencePost { get; set; }
    // A physical, walkable bridge deck (like Citadel Island's rope bridge at "the Cliffs of the Woodbridge"): the straighter road
    // is carried over the other, on a flat deck built of decor objects (RaceTrackDeckBody), while the ground underneath keeps
    // the other road's own grade. How far above the lower road's own height the deck's walking surface sits. The engine's solid
    // collision (WorldColBrickDecors) tests the car's whole ZV box against the deck's, so the deck's UNDERSIDE must clear the
    // car's roof: the retail Desert arch keeps its deck 2260 units over the road it spans; measured in the engine, Twinsen walking the lower road
    // is still stopped at 2300 (the lower road climbs under the deck's far end) and walks straight through at 2800.
    public double RoadBridgeClearance { get; set; } = 2800;
    // (and never lower than this: RaceTrackPlan.DeckLeast)
    public double RoadBridgeLeast { get; set; }
    // How deep the deck's collision box reaches below its own walking surface. Thin, so what passes underneath only has to
    // clear RoadBridgeClearance - this.
    public double RoadBridgeDeckThickness { get; set; } = 200;
    // The crossing is re-shaped to meet at this angle (degrees) before the bridge is planned -- the concept picture's own
    // crossing is a clean X of about 42 degrees, and a shallow crossing would need an absurdly long deck.
    public double BridgeCrossingAngle { get; set; } = 42;
    // Extra clearance (cells) the deck's flat core must reach past the lower road's own verge, each side.
    public double RoadBridgeMargin { get; set; } = 2;
    // How many cells of deck each placed piece covers along the road (the deck is as wide as the upper road itself).
    public double RoadBridgeTileLength { get; set; } = 4;
    // How many cells of ramp lead up to (and down from) the deck's own flat core, each side.
    public double RoadBridgeRampLength { get; set; } = 50;
    // How many cells of ground at the deck's own height lie between each end of the deck and the top of its ramp. A decor's
    // collision box is axis-aligned, so a turned tile's box overhangs its mesh by up to (cos + sin - 1) / 2 of a tile (0.8 cells
    // here, 2 cells at the edge tiles' outer corners), and a car carried by it reaches ~0.6 cells further: with the ground there
    // level with the deck, driving onto the overhang is not a step (it was an 84-unit bump ~3 cells before the deck), and a car
    // turning off the deck's last cells comes down on level ground, not over the ramp's rock shoulder (it fell 1000-3300).
    public double RoadBridgeLanding { get; set; } = 4;
    // Low red and white railings along both edges of the deck (solid: the car cannot drive off the side and drop 2800).
    public bool DeckRailings { get; set; } = true;
    // The scene side (RaceTrackScenes): actors other than Twinsen, the buggy and the hidden Zoe slot removed; the buggy present from the start of any game (the
    // car quest no longer hides it); Twinsen and the buggy set at the start line; zones that would act on a car on the road (doors, hit, ladder ...) removed.
    public bool RemoveActors { get; set; } = true;
    public bool BuggyAlways { get; set; } = true;
    public bool StartAtLine { get; set; } = true;
    // A copy of the retail track's racer in every outside scene, for the race-track mode to race against (RaceTrackScenes).
    public bool AddOpponent { get; set; } = true;
    // A second opponent: Baldino in his rocket car (RaceTrackBaldinoCar), a body added to BODY.HQR for the racer's entity, with a line of his own.
    public bool AddBaldino { get; set; } = true;
    // The motorbike Rabbibunny (Citadel Island's bike taxi, entity 100) races too, on a line of his own.
    public bool AddBiker { get; set; } = true;
    // The track's own line-up (RaceTrackIsland.Roster) in place of the three above; null: those three, as they say.
    public List<RaceDriver>? Drivers { get; set; }
    // Who races, in the engine's order: the line-up, or the racer, Baldino and the biker as the three above say (Baldino rides on the
    // racer's entity: only with it).
    public List<RaceDriver> Racers() => Drivers?.ToList()
        ?? new[] { RaceDriver.Racer, RaceDriver.Baldino, RaceDriver.Biker }.Where(d => d.Bike ? AddBiker : AddOpponent && (d == RaceDriver.Racer || AddBaldino)).ToList();
    public bool RemoveRoadZones { get; set; } = true;
    // Camera zones (type 1: while the hero is inside the box the view jumps to a fixed camera) that reach the road or within
    // CameraMargin cells of it are removed, so the view keeps following the car all the way round.
    public bool RemoveTrackCameras { get; set; } = true;
    public double CameraMargin { get; set; } = 2;
    public bool RemoveSolidDecors { get; set; } = true;
    // The island's doors into inside scenes (its outside scenes' cube-change zones to the others: a lift down into the sewers, a cave's
    // mouth, a house's door), island cells and heights, as the game has them (RaceTrackService.DoorBoxes): the decor that makes one -- the
    // lift, the cave's rock, the house -- stays unless it stands on the asphalt itself. Citadel Island's lift by the start line went with
    // the town circuit's verge, and walking onto its place took Twinsen down into the sewers (the user, 2026-10-27)
    public List<(double X0, double Z0, double X1, double Z1, double Y0, double Y1)> DoorBoxes { get; set; } = new();
    public const double DoorDecorReach = 1.5;

    // The island's decor pieces that stand at a door (DoorBoxes, DoorDecorReach round it)
    public static HashSet<IslandDecor> DecorsAtDoor(IslandFile island, (double X0, double Z0, double X1, double Z1, double Y0, double Y1) b)
    {
        var n = new HashSet<IslandDecor>(ReferenceEqualityComparer.Instance);
        const double r = DoorDecorReach;
        foreach (var (cx, cz, cube) in IslandOps.CubeCells(island))
            foreach (var d in cube.Decors)
            {
                var (x0, z0, x1, z1) = RaceTrackBuilder.DecorCells(d, cx, cz);
                if (x1 >= b.X0 - r && x0 <= b.X1 + r && z1 >= b.Z0 - r && z0 <= b.Z1 + r && d.YMax >= b.Y0 - 512 && d.YMin <= b.Y1 + 512) n.Add(d);
            }
        return n;
    }
    // The track drawn into the island's holomap picture(s) (RaceTrackHolomap).
    public bool DrawOnHolomap { get; set; } = true;
    // Citadel Island's opening sends Twinsen to the start line (RaceTrackStory): Zoe's line and a holomap arrow.
    public bool Story { get; set; } = true;
    // The island OBL index of the flat deck body (RaceTrackDeckBody), appended by RaceTrackService before the build runs. -1 if
    // no bridge deck body is available (the Bridge crossing style then falls back to a level crossing).
    public int DeckBodyIndex { get; set; } = -1;
    // A raised road (RaceTrackPlan.Raised): half its width, rail to rail, and the island OBL index its pieces' bodies start at (the
    // build makes a body for each piece -- RaceTrackReport.NewBodies -- and RaceTrackService appends them after the build).
    public double RaisedHalfWidth { get; set; } = 3.75;
    public int NewBodyBase { get; set; } = -1;
    // The bodies its piers may stand on (RaceTrackPlan.PierBodies), and the island's OBL as the build finds it, for their shapes.
    public HashSet<int>? PierBodies { get; set; }
    public string? SceneryObl { get; set; }
    // Decor bodies that are plants, posts, fences and small props: cleared where they stand on the road. Everything else is
    // a building or a rock.
    public HashSet<int> RemovableBodies { get; set; } = new()
    {
        0, 1, 2, 4, 5, 6, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 23, 29, 30, 31, 32, 34, 35, 36, 37, 39, 41, 44, 45, 47, 48, 50, 51, 55, 56, 57,
        58, 59, 60, 61, 62, 63, 72, 73, 74, 76, 77, 78, 79, 80, 81, 82, 83, 84, 85, 86, 87, 88, 89, 90, 91, 93, 98, 99, 101, 103, 104, 105,
    };
    // Decor bodies of the retail race track that are left alone (its gantry and arch). Only on its own island: body numbers are an island's
    // own, and on Citadel Island 64-69 are the walls, pillars and a frame of ordinary buildings.
    public HashSet<int> ProtectedBodies { get; set; } = new() { 64, 65, 66, 67, 68, 69, 70, 71 };
    // The retail race track's cube (island cube coordinates): what is left of it -- its painted road, curbs, arrows and hatching,
    // and its decor pieces (OldTrackBodies) -- is cleared before the new lap is laid, which now runs through the same ground.
    // null leaves the retail track as it was.
    public (int X, int Z)? OldTrackCube { get; set; } = (7, 10);
    // Which island the track is built on, and how its road is painted (RaceTrackTextures.Import fills the theme in before the build).
    public RaceTrackIsland Island { get; set; } = RaceTrackIsland.Desert;
    // The retail race track's decor bodies the build places -- the start gantry (64-66) and the viaduct's arch (68-70) -- are the Desert
    // island's; on another island those numbers are its own, quite different objects (on Citadel Island 64 and 65 are a building's stone
    // wall and pillar, which stood at the start line as "the remains of a building"). There RaceTrackService copies the bodies into the
    // island's own OBL and this maps each retail number to its copy. Empty: the numbers as they are (the Desert island).
    public Dictionary<int, int> RetailBodies { get; set; } = new();
    public int RetailBody(int body) => RetailBodies.TryGetValue(body, out var copy) ? copy : body;
    // (the same options for the island's fine-weather twin, which differs in its deck body and its theme)
    public RaceTrackOptions Copy() => (RaceTrackOptions)MemberwiseClone();
    // The lifts' frame (RaceTrackIsland.LiftLook): the retail lift's pieces above the ground -- its grate floor, its striped barriers and
    // posts -- each as it stands, where it stands from the floor's origin (units: across, along, up), and its body from the island's own OBL
    // (RaceTrackService)
    public List<(IslandDecor Decor, int Dx, int Dz, int Dy, byte[] Body)>? LiftFrame { get; set; }

    // An island's track as it is always built: its crossing (RaceTrackIsland.Crossing) and, on the Desert island, the retail track's
    // leftovers cleared (the race track window and the command line's builds both start from this).
    public static RaceTrackOptions For(RaceTrackIsland island) => new()
    {
        Island = island, OldTrackCube = island.OldTrackCube, Crossing = island.Crossing,
        DrawOnHolomap = !island.NoHolomap,
        Drivers = island.Roster,
    };
    public RaceTrackTheme Theme { get; set; } = RaceTrackTheme.Retail;
    // The retail track's own decor pieces: start gantry (64-66), billboard (67), arch and its abutments (68-70), wedge (71). The
    // garage's lamp (36) and the sphero's crystal (1) stay.
    public HashSet<int> OldTrackBodies { get; set; } = new() { 64, 65, 66, 67, 68, 69, 70, 71 };
    // Cells (island cell coordinates, inclusive) the new track must not touch: the retail track.
    public List<(int X0, int Z0, int X1, int Z1)> Keep { get; set; } = new();
}

internal sealed class RaceTrackReport
{
    // the huts the road drives through: each its cube, its origin (cube units) and how much bigger it was made (RaceTrackDriveThrough)
    public List<(int CubeX, int CubeZ, int X, int Z, double Scale)> DriveThroughs { get; } = new();
    // the pipes' steam vents, [x, y, z, every (ms)], and oil drips, [x, y, z, the road's y under it, every (ms)] (world units from the
    // island's corner; RACEMOD.CPP steam= and drip=)
    public List<int[]> Steam { get; } = new();
    public List<int[]> Drips { get; } = new();
    // ... and the steam jets across the road, [x, y, z (its middle), half width, reach, blowing (ms), not (ms), phase (ms), way x, way z]
    // (RACEMOD.CPP jet=)
    public List<int[]> Jets { get; } = new();
    // ... and where their signals stand: the first gantry of each stretch of them, [x, y, z (the road's middle), the road's way x and z (thousandths), the uprights' half width]
    public List<int[]> JetSignalPlaces { get; } = new();
    // The barriers across the mouths of spurs shut while racing (BranchRun.RaceShut; RACEMOD.CPP spur_gate=): each [x, z (world units), the
    // deck's height there, the way the spur runs (0 +z, 1024 +x), the deck's half width there] -- the last taken for the bodies made to
    // that width, which RaceTrackService adds (RaceTrackSpurGate)
    public List<int[]> SpurGatePlaces { get; } = new();
    // the tunnels over the raised road (RaceTrackTunnel): each one's first and last point (the lap's) and its roof's height over the deck,
    // and the height the camera's eye is kept under there (TunnelRun.Ceiling), if any
    public List<(int From, int To, double Roof, double? Ceiling)> Tunnels { get; } = new();
    // the lava balls (RaceTrackPlan.LavaBalls): each one's source (island units, on the ground there), the lap's points of the stretch it
    // rains on, every (ms) and phase (ms)
    public List<(double X, double Y, double Z, int From, int To, int Every, int Phase)> LavaBalls { get; } = new();
    // ... and the lava geysers (RaceTrackPlan.LavaGeysers): the same, and how many balls each shower
    public List<(double X, double Y, double Z, int From, int To, int Every, int Phase, int Balls)> LavaGeysers { get; } = new();
    // ... and the crystal shards (RaceTrackPlan.CrystalShards), the same way
    public List<(double X, double Y, double Z, int From, int To, int Every, int Phase, int Balls)> CrystalShards { get; } = new();
    // the lava falls (RaceTrackLavaFall): across each one's face, [its lip's x, y, z, the foot's below it x, y, z (island units), the way the
    // face looks (the engine's beta, 0-4095)] (RACEMOD.CPP lavafall=)
    public List<int[]> LavaFalls { get; } = new();
    // the boost panels (RaceTrackPlan.BoostPanels): each [its middle's x, y (the deck's surface), z (island units), the way the road runs
    // there (x and z, thousandths), half its length and half its width (units)] (RACEMOD.CPP boostpanel=)
    public List<int[]> BoostPanels { get; } = new();
    // the machine guns on their knolls (RaceTrackPlan.Gunners): RaceTrackGunner.Place's
    public List<GunnerSpot> Gunners { get; } = new();
    // the roulette wheel (RaceTrackPlan.Roulette): RaceTrackRoulette.Place's
    public RouletteSpot? Roulette;
    // the gas monsters (RaceTrackPlan.GasMonsters): RaceTrackGasMonster.Place's
    public List<GasMonsterSpot> GasMonsters { get; } = new();
    // the flying gas monsters (RaceTrackPlan.Flyers): RaceTrackFlyers.Place's
    public List<FlyerSpot> Flyers { get; } = new();
    // the lap's point of each of Raised's (PlaceRaised): where a point of the lap is in the engine's list
    public List<int> RaisedSpan { get; } = new();
    public int Vertices, Cells, DecorsRemoved, SolidDecorsRemoved, BridgeCells;
    public double Length;
    public List<string> Notes { get; } = new();
    public List<(int Start, int End)> BridgeSpans { get; } = new();
    public List<(int CubeX, int CubeZ, int Body, string Kind)> Removed { get; } = new();
    // The lifts on the raised road (RaceTrackIsland.DeckLifts): where (island cells), the deck's height there, and the scene and place they
    // take Twinsen down to -- a door zone over each (RaceTrackScenes)
    // ... and where it brings him back up, on the road beside it (island cells)
    public List<(double X, double Z, double Y, int Scene, int ToX, int ToY, int ToZ, double BackX, double BackZ, int Pad)> DeckLifts { get; } = new();
    // The ladders up to the raised road (RaceTrackIsland.Ladders): each one's climbing zone, world units -- a type 6 zone in the scene of
    // its cube (RaceTrackScenes) -- and where it stands: its foot (island cells) and the way out from the road it faces
    public List<(int X0, int Z0, int X1, int Z1, int Y0, int Y1, double FootX, double FootZ, double OutX, double OutZ)> Ladders { get; } = new();
    // (each ladder's zone number, where it is switched by a script: RaceTrackIsland.TwinLadders; none, or 0, for the rest -- always on)
    public Dictionary<int, int> LadderZones { get; } = new();
    // The racers' garage tent (RaceTrackIsland.GarageTent): its middle on the ground (island cells, the ground's height), the way along the
    // road it stands by (its long side), and the way out of its open front to the road
    public (double X, double Z, double Y, double AlongX, double AlongZ, double OutX, double OutZ)? Garage { get; set; }
    // ... its size (cells) and its cars' bays along its back: how many, how deep (cells from the back wall)
    public (double Long, double Deep, int Bays, double BayDeep) GarageSize { get; set; }
    // The island's doors into inside scenes (RaceTrackOptions.DoorBoxes) whose every piece of decor the road took away -- a lift under the
    // road's deck: the scenes' door zone goes with it (RaceTrackScenes), or walking onto its empty place took Twinsen down into the sewers,
    // and the ride back up straight down again (Citadel Island, by the storm track's start line, 2026-10-27)
    public List<(double X0, double Z0, double X1, double Z1)> LostDoors { get; } = new();
    // A building's front put back elsewhere (RaceTrackIsland.TwinMuseum): its old place and how far it moved (cells), for its door zone
    // and its way out (RaceTrackScenes)
    public (double FromX, double FromZ, double Dx, double Dz)? Moved { get; set; }
    // The lost doors whose building was put back elsewhere (RaceTrackBuilder.RestoreLostBuildings): the door's box (island cells) and how far
    // it moved (units: x, z, and up)
    public List<(double X0, double Z0, double X1, double Z1, int Mx, int Mz, int Dy)> Relocated { get; } = new();
    // ... and the places before such a building's doors that went with it (RaceTrackIsland.RestoreSpot.Frontage, island cells, where it
    // stood): the scenes' actors, their ways' points and their zones there moved as far (RaceTrackScenes)
    public List<(double X0, double Z0, double X1, double Z1, int Mx, int Mz, int Dy)> Frontages { get; } = new();
    // ... of them, the ones whose decor is still there, under the ground the build raised (RaceTrackService.NoteLostDoors)
    public List<(double X0, double Z0, double X1, double Z1)> BuriedDoors { get; } = new();
    public List<double[]> Arrows { get; } = new();
    // Where the lap crosses itself (island cell coordinates, the height there, the angle between the two roads in degrees).
    public List<(double X, double Z, double Y, double Angle)> Crossings { get; } = new();
    public List<(double X, double Z, double Y, double DirX, double DirZ)> StartLine { get; } = new();
    // Where the opponents' cars wait in the pit lane while the player qualifies (island cells, the height and the way the lane runs there).
    public List<(double X, double Z, double Y, double DirX, double DirZ)> Pits { get; } = new();
    // The plan's land mines (island cells).
    public List<(double X, double Z)> Mines { get; } = new();
    // ... their heights are the plan's own (spots on a deck of decor), not the ground's.
    public bool PitHeights { get; set; }
    // The roads as built (the lap first, then the pit lane): their shape, heights, widths and deck, for drawing them elsewhere (the holomap).
    public List<TrackRoad> Roads { get; } = new();
    // The way the start line's road runs as the line is painted: the road's heading turned onto the cell grid when it is close to it
    // (the gantry over the line and the line laps are counted at follow it), else the heading itself.
    public (double DirX, double DirZ)? StartLineSquare { get; set; }
    // How far the outer curbs reach either side of the start line's middle (cells, to its left and right across the way the lap runs):
    // the lap's own, or on the pit lane's side the pit lane's, where it runs beside the start line. The gantry stands outside them.
    public (double Left, double Right)? StartCurbs { get; set; }
    // Where a lap is counted: the start line's ends (island cells), across the road and the pit lane beside it, and the way the lap runs.
    public (double X0, double Z0, double X1, double Z1, double DirX, double DirZ)? LapLine { get; set; }
    // Checkpoints round the lap, in order (PlaceCheckpoints): a line across the road (island cells) and the way the lap crosses it.
    public List<(double X0, double Z0, double X1, double Z1, double DirX, double DirZ)> Checkpoints { get; } = new();
    // A sprint's (RaceTrackPlan.Open): the route has two ends, and the race is over at the finish line (the plan's Finish point: across
    // the road there, as the lap line is), at its height.
    public bool Open { get; set; }
    public (double X0, double Z0, double X1, double Z1, double DirX, double DirZ)? FinishLine { get; set; }
    public double? FinishLineHeight { get; set; }
    // The road's height at each checkpoint and at the lap line: a lap that passes over itself crosses a line's place at several heights.
    public List<double> CheckpointHeights { get; } = new();
    public double? LapLineHeight { get; set; }
    // A raised road, for the engine: its middle, point by point in lap order, [x, z, y, half width] in world units from the island's corner.
    public List<int[]> Raised { get; } = new();
    // ... and the plan's Gravity.
    public double? Gravity { get; set; }
    public double[]? RailCamera { get; set; }
    // The raised road's surface at an island cell position, for something at about height `near` (the road passes over itself: the
    // level nearest that height), or null where the road isn't.
    public Func<double, double, double, double?>? RaisedFloor { get; set; }
    // Decor bodies the build made (a raised road's pieces and piers), to append to the island's OBL from RaceTrackOptions.NewBodyBase on.
    public List<byte[]> NewBodies { get; } = new();
    // The opponent's line (PlanRacePath) from the start line round the lap: island cells, the height, the speed in world units a second (with
    // the race car setup's reference car) and the line's bend radius there (world units; the engine plans the speeds from it and the car).
    public List<(double X, double Z, double Y, double Speed, double Radius)> RacePath { get; } = new();
    // Baldino's line: the same, keeping more to the other side of the road.
    // ... and each driver's (RaceTrackOptions.Racers, in that order; the first is RacePath)
    public List<List<(double X, double Z, double Y, double Speed, double Radius)>> DriverPaths { get; } = new();
    // The room the racing lines are planned in, for the race-track mode's opponents to pass in (RACEMOD.CPP lanes=): the road's middle point
    // by point in lap order, each [x, z, y, its normal across the road a thousand long, how far along it a car's middle may go either way
    // (units: lo, hi), the road's banking (height a cell across)] -- PlanRacePath's, the first driver's
    public List<int[]> Lanes { get; } = new();
    // The lap's centre line as built (island cells), for checks.
    public double[] LapX { get; set; } = Array.Empty<double>();
    public double[] LapZ { get; set; } = Array.Empty<double>();
    public List<(double X0, double Z0, double X1, double Z1)> BridgeCoords { get; } = new();
    public List<string> Placed { get; } = new();
    // The lap's jumps (a plan's gap jumps, in the plan's order; the crossing's jump).
    public List<JumpInfo> Jumps { get; } = new();
    // The plan's vertical loops (RaceTrackPlan.Loops).
    public List<LoopInfo> Loops { get; } = new();
    // The plan's carried jumps (RaceTrackPlan.ArcJumps): the lap's points (as built) of each one's ramp foot, lip, landing lip and hill
    // foot, the lap's distance at the two feet (from its first point), and -- once the raised road is placed -- the same four as indices
    // into Raised (the engine's arcjump=).
    public List<(int Foot, int Lip, int Land, int LandFoot, double S0, double S1)> ArcJumps { get; } = new();
    // ... and where the camera is while the car is carried over each (the plan's fifth number; null: the engine's own, beside it)
    public List<int?> ArcCameras { get; } = new();
    public List<int[]> ArcRaised { get; } = new();
    // The lap's heights as built, and whether each point is on the raised road and in a carried jump's gap (the cube edges' crossing zones
    // stand at the raised road's height).
    public double[] LapY { get; set; } = Array.Empty<double>();
    public bool[]? LapRaised { get; set; }
    public bool[]? LapArc { get; set; }
    // A drop's camera (RACEMOD.CPP jumpcam=): its flight's animation and the place the camera stands while the car flies it (cells, units up).
    public List<(int Anim, int CubeX, int CubeZ, double X, double Y, double Z)> JumpCameras { get; } = new();
    // Where the cars drive where they like (RaceTrackPlan.OpenAreas), each [x0, z0, x1, z1, its floor's height] in world units (RACEMOD.CPP
    // open_area=); and the arrows on the floor there (RaceTrackPlan.FloorArrows: x, z cells, y, the way it points).
    public List<int[]> OpenAreas { get; } = new();
    // The ways over the ground for the car (RaceTrackGroundWay): each step [x0, z0, x1, z1, its half width] in island cells -- a crossing
    // zone where one meets a cube's edge (RaceTrackScenes.EdgeCrossings)
    public List<double[]> GroundWayLines { get; } = new();
    public List<double[]> FloorArrows { get; } = new();
    // The people in the cars' way (RaceTrackPlan.Guards: kind, which, x, z cells, the floor's height, the way they face, their leash cells)
    public List<double[]> Guards { get; } = new();
    // The teleporters (RaceTrackPlan.Teleports, cells from the island's own origin; and, when the plan gives them, the speed a car comes out at
    // the most and its passage's time)
    public List<double[]> Teleports { get; } = new();
    // The stretches of the lap a shortcut skips (RaceTrackPlan.Shortcuts): the road's first and last points
    public List<(int From, int To)> Shortcuts { get; } = new();
    // Where the rail lets a car go off the road's edge (RaceTrackPlan.RailOpens): each [y0, y1, then a polygon's corners x, z], world units
    public List<int[]> RailOpens { get; } = new();
    // The giant frogs the lap drives through (RaceTrackFrog)
    public List<FrogInfo> Frogs { get; } = new();
    // The spooks (Temple.TempleHalloween: RACEMOD.CPP spook=): what each is, its flags, its height, its way (island cells), its body once
    // in BODY.HQR, (2026-10-18) its animation of ANIM.HQR and, standing, the one it plays as Twinsen's car comes (-1 none), and an entity
    // whose body number Body is (-1: Body is BODY.HQR's); and whether the power-ups' mushrooms are mini pumpkins
    public sealed record Spook(string Kind, int Flags, double Y, List<(double X, double Z)> Way, int Body = -1, int Anim = -1, int Action = -1, int Entity = -1);
    public List<Spook> Spooks { get; } = new();
    public bool Pumpkins { get; set; }
    // (2026-10-19) Twinsen may get out of his car and explore (RACEMOD.CPP on_foot=): the Temple of Bú's secret party (Temple.TempleParty)
    public bool OnFoot { get; set; }
    // Halloween's scares (2026-10-17, RACEMOD.CPP dive=, scare=): the places a witch dives at the car from (island cells, the road's height
    // there), and what jumps up beside the road (a "skeleton" or a "ghost", island cells, the floor's height, the way it faces) -- each its
    // body once in BODY.HQR; the ghost power-up (haunt=) and, once in BODY.HQR, its ghost and its icon
    public sealed record Dive(double X, double Z, double Y, int Body = -1);
    public List<Dive> Dives { get; } = new();
    public sealed record Scare(string Kind, double X, double Z, double Y, int Turn, int Body = -1);
    public List<Scare> Scares { get; } = new();
    public bool Haunt { get; set; }
    // The Desert's balloons: the ghost power-up with a bunch of balloons for the ghost (HauntBodies; RACEMOD.CPP haunt_balloons=)
    public bool Balloons { get; set; }
    public List<int[]> RoadWalls { get; } = new();
    public List<int> BalloonBodies { get; } = new();
    public (int Ghost, int Icon)? HauntBodies { get; set; }
    // The giant webs the lap drives through (2026-10-17, RACEMOD.CPP web=, web_part=): each its foot (island cells, the road's height), the
    // lap's way through it, its posts' half width (cells); once in BODY.HQR, its spider's two bodies and its parts (Temple.TempleHalloween
    // .WebPart's kind, the body, its place across and up in the web, its turn)
    public sealed record GiantWeb(double X, double Z, double Y, double WayX, double WayZ, double Half, int SpiderA = -1, int SpiderB = -1,
        List<(int Kind, int Body, int Across, int Up, int Turn)>? Parts = null);
    public List<GiantWeb> GiantWebs { get; } = new();
    // The flag marshal by the start line (2026-10-17, Temple.TempleMarshal.Place; RACEMOD.CPP marshal=): the race file's numbers, or null
    public int[]? Marshal { get; set; }
    // Zoe in the pit box by the start line (RaceTrackPitCrew.Place; RACEMOD.CPP pit_crew=): the race file's numbers, or null
    public int[]? PitCrew { get; set; }
    // The raised road's branches (RaceTrackPlan.Branches) as planned -- their points in island cells, the lap's points they leave from and
    // come back onto -- and, once placed (PlaceBranch), each one's first and last point in Raised and the lap's points in Raised it leaves
    // from and comes back onto (RACEMOD.CPP raised_branch=); the lap's own points in Raised, the branches after them (raised_lap=).
    public List<(BranchRun Run, double[] X, double[] Z, int From, int To)> BranchPlans { get; } = new();
    public List<int[]> RaisedBranches { get; } = new();
    public int RaisedLap { get; set; }
    public JumpInfo? Jump => Jumps.Count > 0 ? Jumps[0] : null;
    public RoadBridgeInfo? RoadBridge { get; set; }
    // How far (cells) an island cell position is from the nearest road's centre line, 1e9 when far away.
    public Func<double, double, double> DistanceToRoad { get; set; } = (_, _) => 1e9;
    // ... of a road at a height that meets something there from height lo to hi: one passing more than RoadHeadroom over its top or
    // RoadUnder under its bottom -- Otringal's roulette wheel over the town, its floor 10,600 at its hole, rising to its wall 24 cells out --
    // isn't there for it
    public Func<double, double, double, double, double> DistanceToRoadAt { get; set; } = (_, _, _, _) => 1e9;
    public const double RoadUnder = 1000;
    // Whether something at an island cell (x, z), from height lo to hi (world units), is in the way of the cars: on a road there -- within
    // its width (the curbs', or a raised road's own) and a cell more -- and within the height a car on it takes up, from a little under
    // the road's surface to RoadHeadroom over it. A lift over a road on the ground, a cave's door in the cliff beside a raised road, a
    // townsman under a bridge: not in the way (the user, 2026-10-27: "make sure we're keeping all zones that don't directly interfere with
    // the tracks on all levels")
    public Func<double, double, double, double, bool> InTheWay { get; set; } = (_, _, _, _) => false;
    public const double RoadHeadroom = 1600;
    // The ground's height at an island cell position before and after the build (the scenes re-seat what stood on reshaped ground).
    public Func<double, double, double>? GroundBefore { get; set; }
    public Func<double, double, double>? GroundAfter { get; set; }
    // Whether an island cell position was drawn ground before the build (not the sea).
    public Func<double, double, bool>? WasGround { get; set; }
}

internal sealed class TrackRoad
{
    public string Name = "";
    public bool Closed;
    public double[] X = Array.Empty<double>(), Z = Array.Empty<double>();     // island cell coordinates
    public double[] S = Array.Empty<double>(), Tx = Array.Empty<double>(), Tz = Array.Empty<double>(), Kappa = Array.Empty<double>();
    public double[] H = Array.Empty<double>();
    public bool[] Bridge = Array.Empty<bool>();
    public bool[] Deck = Array.Empty<bool>();
    // The road-over-road bridge's heads: the ground level with the deck (under its last cells and on the landings beyond),
    // shaped wider than the road so a turned deck tile's overhanging collision box always lies over ground at its height.
    public bool[] Landing = Array.Empty<bool>();
    // ... and of those, the ones under the deck's own last cells (hidden by the tiles from above; the ground there rises steeply
    // from the other road's level, so it is painted as rock, not as road)
    public bool[] UnderDeck = Array.Empty<bool>();
    // The jump: its ramps and the gap between them (Jump), the gap alone, where the car is in the air and the road gives way to sand
    // (Gap), and the last cell of each ramp's top, painted as a warning stripe (Lip).
    public bool[] Jump = Array.Empty<bool>(), Gap = Array.Empty<bool>(), Lip = Array.Empty<bool>();
    // A gap jump's gap (RaceTrackPlan.GapJump): nothing there is the road's -- the ground is left as it is and not painted.
    public bool[] Void = Array.Empty<bool>();
    // The plan's own heights, point by point (RaceTrackPlan.Heights), or null.
    public double[]? Planned;
    // The raised road's colours point by point (RaceTrackPlan.Themes), or null: the standard ones.
    public DeckTheme?[]? Themes;
    // A raised road's points (RaceTrackPlan.Raised), or null: they keep the plan's heights at any grade and are Deck, so the ground under
    // them is neither shaped nor painted.
    public bool[]? Raised;
    // A raised road's banking, point by point (RaceTrackPlan.Bank), or null: level across.
    public double[]? RoadBank;
    // A raised road's width, point by point (RaceTrackPlan.RaisedHalfs, cells from its middle to its rail), or null: RaisedHalfWidth.
    public double[]? RaisedHalfs;
    // ... the widths its racing line is planned within (RaceTrackPlan.LineHalfs), or null: RaisedHalfs.
    public double[]? LineHalfs;
    // ... and a strip of road beside it (RaceTrackPlan.RaisedStrips): from and to, cells across (Across; equal: none), or null.
    public double[]? StripLo, StripHi;
    // The points in a carried jump's gap (RaceTrackPlan.ArcJumps), or null: the car is carried through the air there, nothing in the way
    // of the road is cleared and no crossing zone stands at the cube's edge.
    public bool[]? Arc;
    // The points of a loop's sideways step at its ring's foot (RaceTrackPlan.Loops' sixth number), or null: no deck, no floor, and the
    // road's way either side of it its own (Geometry doesn't look across it).
    public bool[]? Jog;
    // A raised road's points with no deck of its own (no pieces, no piers: the roulette wheel's lane, whose floor the wheel is), or null.
    public bool[]? Bare;
    // A raised road's points under the ground (RaceTrackPlan.Under), or null.
    public bool[]? Under;
    // A raised road's points with no deck of its own that the cars still drive on (no pieces, no piers; the race-track mode's floor as
    // anywhere: a giant frog's throat, RaceTrackFrog), or null.
    public bool[]? Hidden;
    // A spur of the raised road (a branch with no way back, RaceTrackPlan.Branches' to -1): driven both ways, up and down, so no arrows on it
    public bool Spur;
    // ... over a floor that is there already (BranchRun.Floor): nothing of it drawn, no piers
    public bool FloorOnly;
    // A raised road's points with no rail on one side (OpenMinus: the side -Across, OpenPlus: +Across), or null: where another road's
    // deck runs on from it -- a branch leaving the lap or coming back onto it.
    public bool[]? OpenMinus, OpenPlus;
    // A raised road's floor beside it that isn't drawn (RaceTrackPlan.RaisedFloors): from and to, cells across (Across; equal: none), or null;
    // and its sides with no rail, its curb flat to its edge (RaceTrackPlan.RaisedFlush), or null.
    public double[]? FloorLo, FloorHi;
    public bool[]? FlushMinus, FlushPlus;
    // A white stripe along a raised road (RaceTrackPlan.PitStripe): its first and last point and how far across (cells), or null.
    public (int From, int To, double Offset)? Stripe;
    // Boost panels on a raised road (RaceTrackPlan.BoostPanels): each one's first and last point and how far across it reaches (cells).
    // (Lift: the panel's own lift on the car's top speed, 0 the engine's own -- RACEMOD.CPP boostpanel='s eighth number)
    public List<(int From, int To, double Lo, double Hi, double Lift)> Boosts = new();
    public double AsphaltHalf, CurbHalf, VergeHalf, Blend;
    public int Count => X.Length;
    public double Length;

    public TrackRoad Clone()
    {
        var copy = (TrackRoad)MemberwiseClone();
        foreach (var f in typeof(TrackRoad).GetFields())
            if (f.GetValue(this) is Array array) f.SetValue(copy, array.Clone());
        return copy;
    }
}

internal readonly record struct RoadHit(int Road, double Dist, double Lat, double S, double H, bool Bridge, double Kappa, bool Deck, bool Landing = false, bool UnderDeck = false,
    bool Jump = false, bool Gap = false, bool Lip = false, bool Void = false, bool Raised = false, double Cross = 0, double Half = 0, bool Arc = false, bool Bare = false,
    bool Under = false);

// A road-over-road bridge: the straighter road's own flat deck core (island cell coordinates), oriented along its own heading.
// RailBehind, RailAhead: whether the railings run on along the landing behind the deck's start and past its end (the way DirX, DirZ
// points) -- not where the road turns off the bridge's line there (the lava lake's bridge runs straight into a corner).
internal readonly record struct RoadBridgeInfo(double X, double Z, double Height, double DirX, double DirZ, double Width, double Length, int UnderRoad,
    bool RailBehind = true, bool RailAhead = true);

internal static class RaceTrackBuilder
{
    private const int Grid = IslandFile.GridSize;

    public static RaceTrackReport Build(IslandFile island, RaceTrackPlan plan, RaceTrackOptions options)
    {
        var report = new RaceTrackReport();
        var field = new Field(island);
        var roads = new List<TrackRoad>();
        // (the island's ground as it was, for the water under a deck over the water to come back: WaterUnderDeck)
        var seaBefore = options.Island.WaterDeck
            ? IslandOps.CubeCells(island).ToDictionary(c => (c.X, c.Z), c => ((uint[])c.Cube.Polygons.Clone(), (short[])c.Cube.Heights.Clone()))
            : null;
        // (the island's own ground where it comes back away from the road: RaceTrackIsland.OwnRimsAt)
        var ownRims = (options.Island.OwnRimsAt ?? Array.Empty<(int X0, int Z0, int X1, int Z1)>())
            .SelectMany(b => from gz in Enumerable.Range(b.Z0, b.Z1 - b.Z0 + 1) from gx in Enumerable.Range(b.X0, b.X1 - b.X0 + 1) select (gx, gz))
            .Select(g => (g.gx, g.gz, H: island.HeightAt(g.gx, g.gz))).Where(g => g.H is not null).Select(g => (g.gx, g.gz, H: (int)g.H!.Value)).ToList();
        // A plan with its own heights (Mosquibees Island's mountain lap) is built as it is drawn: its bridge and its jump are where the plan
        // puts them, so no crossing is re-shaped, and its heights are limited to the plan's own steepest grade.
        var planned = plan.Planned;
        if (planned) plan.ApplyTo(options);
        if (planned && plan.MaxGrade is { } planGrade && planGrade > options.MaxGrade) { options = options.Copy(); options.MaxGrade = planGrade; }

        var main = MakeRoad("lap", plan, options, closed: !plan.Open);
        // (a loop's sideways step at its ring's foot: the road either side of it its own way, not bent towards the step)
        if (planned && MarkLoopJogs(plan, main)) Geometry(main, options);
        report.Open = plan.Open;
        roads.Add(main);
        double EdgeDistance(double x, double z) => DistanceToMissingCube(island, x, z);
        KeepOnIsland(main, EdgeDistance, options, report);
        if (plan.DeckLeast is { } least && least > options.RoadBridgeLeast) { options = options.Copy(); options.RoadBridgeLeast = least; }
        var keptBoxes = plan.KeepBodies is { Length: > 0 } kb ? KeptBoxes(island, kb) : new();
        if (plan.KeepClear && keptBoxes.Count > 0) KeepClear(main, keptBoxes, EdgeDistance, options, report);
        if (planned && plan.Raised is { Length: >= 2 } raisedStretches && (raisedStretches.Length == 2 || plan.Open && raisedStretches.Length % 2 == 0))
        {
            main.Raised = new bool[main.Count];
            for (var s = 0; s + 1 < raisedStretches.Length; s += 2)
            {
                foreach (var k in Stretch(main, PlanPoint(plan, main, raisedStretches[s]), PlanPoint(plan, main, raisedStretches[s + 1]))) main.Raised[k] = true;
            }
            // (no banking on the ground such a lap has: its ends meet the raised road, which is level across, and a bend of the raised
            // road just beyond an end -- Celebration Island's hairpin onto the dock -- tilted the dock's first cells 70 a cell)
            options = options.Copy(); options.BankGain = 0;
        }
        if (!planned && options.Crossing == CrossingStyle.Jump)
        {
            var drawn = main.Clone();
            var angle = JumpAngle(main, options, report);
            SteepenCrossing(main, options, report, angle, JumpStraight(options, angle));
            SquareOtherRoad(drawn, main, options, report);
        }
        else if (!planned && options.Crossing == CrossingStyle.Bridge)
        {
            // straighten far enough that the whole deck, its landings AND the ramp mouths lie on the straightened line. One deck over
            // several crossings (BridgeSpan) straightens the road it carries through all of them, along that road's own heading there;
            // one crossing turns the straighter road to BridgeCrossingAngle as it always has.
            var drawnCrossings = FindCrossings(main, options);
            var span = drawnCrossings.Count > 1 ? BridgeSpan(main, drawnCrossings, options) : null;
            if (span is { Count: > 1 })
            {
                var (s0, half, _) = SpanOf(main, span, options);
                int PointAt(double ds) => Enumerable.Range(0, main.Count).MinBy(k => Math.Abs(Along(main, main.S[k] - (s0 + ds))));
                var pivot = PointAt(0);
                var reach = half + options.RoadBridgeLanding;
                var a = PointAt(-reach); var b = PointAt(reach);
                double nx = main.X[b] - main.X[a], nz = main.Z[b] - main.Z[a]; var nl = Math.Sqrt(nx * nx + nz * nz); nx /= nl; nz /= nl;
                // (a straight line cannot bend round the island's edge: where it would run within IslandEdgeMargin of a cube the island
                // hasn't got -- the engine's open sea -- the whole line moves sideways, staying straight, until it doesn't)
                var straightHalf = reach + 1 + SpanSlack;
                var shift = StraightShift(main.X[pivot], main.Z[pivot], nx, nz, straightHalf, EdgeDistance, options);
                if (Math.Abs(shift) > 0.01) report.Notes.Add($"the bridge's straight moved {Math.Abs(shift):0.0} cells {(shift > 0 ? "left" : "right")} to keep off the island's edge");
                SteepenCrossing(main, options, report, 0, straightHalf, at: (pivot, nx, nz, -nz * shift, nx * shift));
            }
            else
                SteepenCrossing(main, options, report, options.BridgeCrossingAngle, Math.Max(15, DeckHalfCells(options, options.BridgeCrossingAngle) + options.RoadBridgeLanding + 1));
        }
        report.Length = main.Length; // as built: re-shaping the crossing shortens the lap a little
        if (planned) PlannedProfile(main, field, options, report); else Profile(main, field, options, report);
        var crossings = FindCrossings(main, options);
        if (crossings.Count > 1 && !planned)
        {
            // several crossings close together on the same road are one bridge (a loop that dips under the same road twice: Citadel Island's
            // town circuit does it); any others really are a fault in the plan
            var spanned = options.Crossing == CrossingStyle.Bridge ? BridgeSpan(main, crossings, options).Count : 1;
            if (spanned > 1) report.Notes.Add($"the road crosses over the rest of the lap {spanned} times within one deck's length: one bridge spans them all");
            if (crossings.Count > spanned)
                report.Notes.Add($"WARNING: the route crosses itself {crossings.Count} times, not {(spanned > 1 ? spanned + " times" : "once")} -- only {(spanned > 1 ? "the first " + spanned + " are" : "the first is")} bridged; check the plan, the others will paint as plain overlapping road.");
        }
        if (options.Crossing != CrossingStyle.Bridge && !planned) EqualiseCrossings(main, crossings, options);
        foreach (var c in crossings) report.Crossings.Add((c.X, c.Z, main.H[c.I], c.Angle));
        if (crossings.Count > 1 && Environment.GetEnvironmentVariable("RT_XDEBUG") == "1")
            foreach (var c in crossings)
            {
                var (ov, un) = OverUnder(main, c, options);
                report.Notes.Add($"  crossing detail: I {c.I} (s {main.S[c.I]:0.0}) J {c.J} (s {main.S[c.J]:0.0}), over {ov} (s {main.S[ov]:0.0}), under {un}, angle {c.Angle:0}");
            }
        report.Notes.Add("tightest turns: " + string.Join(", ", Tightest(main, options, 3).Select(t => $"radius {t.Radius:0.0} cells at cell ({t.X:0.0}, {t.Z:0.0})")));
        if (planned)
        {
            // (where the lap crosses itself inside a gap jump's gap, nothing carries one road over the other: the cars fly over it)
            var gaps = plan.AllGapJumps.Select(j => (Lip: PlanPoint(plan, main, j[0]), Landing: PlanPoint(plan, main, j[1]))).ToList();
            bool InGap(int k) => gaps.Any(g => Within(main, g.Lip, g.Landing, k));
            var carried = crossings.Where(c => !InGap(c.I) && !InGap(c.J)).ToList();
            if (crossings.Count > carried.Count) report.Notes.Add($"the lap crosses itself {crossings.Count - carried.Count} times in a jump's gap: the cars fly over it there");
            if (plan.Deck is [var d0, var d1]) report.RoadBridge = PlanDeck(main, PlanPoint(plan, main, d0), PlanPoint(plan, main, d1), carried, options, report);
            if (plan.DeckRailOnDeck && report.RoadBridge is { } deckRail) report.RoadBridge = deckRail with { RailBehind = false };
            else if (carried.Count > 0 && main.Raised is null) report.Notes.Add($"WARNING: the lap crosses itself {carried.Count} times and the plan draws no bridge: the roads meet there");
            else if (carried.Count > 0) report.Notes.Add($"the lap passes over itself {carried.Count} times, on its raised road");
            if (gaps.Count > RaceTrackJumpAnim.MaxJumps) report.Notes.Add($"WARNING: the plan has {gaps.Count} jumps; only the first {RaceTrackJumpAnim.MaxJumps} are built");
            for (var k = 0; k < Math.Min(gaps.Count, RaceTrackJumpAnim.MaxJumps); k++)
                if (PlanGapJump(main, gaps[k].Lip, gaps[k].Landing, options, report, k) is { } gapJump) report.Jumps.Add(gapJump);
        }
        else
        {
            if (options.Crossing == CrossingStyle.Jump && crossings.Count > 0 && PlanJump(main, crossings[0], options, report) is { } jump) report.Jumps.Add(jump);
            if (options.Crossing == CrossingStyle.Bridge && crossings.Count > 0) report.RoadBridge = PlanRoadBridge(main, BridgeSpan(main, crossings, options), options, report);
        }
        foreach (var (a, b) in report.BridgeSpans) report.BridgeCoords.Add((main.X[a], main.Z[a], main.X[b], main.Z[b]));
        if (!planned && options.Island.WaterDeck && main.Raised is null && report.BridgeSpans.Count > 0) WaterDeck(main, field, options, report);
        // (the raised road's colours, stretch by stretch)
        if (planned && plan.Themes is { Length: > 0 } themes)
        {
            main.Themes = new DeckTheme?[main.Count];
            foreach (var t in themes)
            {
                if (DeckTheme.ByName(t.Theme) is not { } theme) { report.Notes.Add($"WARNING: no deck theme \"{t.Theme}\""); continue; }
                int a = PlanPoint(plan, main, t.From), b = PlanPoint(plan, main, t.To);
                for (var k = a; ; k = (k + 1) % main.Count) { main.Themes[k] = theme; if (k == b) break; }
            }
            report.Notes.Add($"the raised road's colours: {string.Join(", ", themes.Select(t => $"{t.Theme} from the plan's point {t.From} to {t.To}"))}");
        }
        if (planned)
            foreach (var l in plan.Loops ?? Array.Empty<double[]>())
            {
                if (l.Length < 4) continue;
                var k = PlanPoint(plan, main, (int)l[0]);
                var band = l.Length > 4 ? l[4] : LoopBandHalf;
                var camera = l.Length > 6 && l[6] < 0 ? -1 : 1;
                if (l.Length > 5)
                {
                    // (the road steps sideways under the ring: its foot halfway between the way in's last point and the way out's first,
                    // the ring along the way in; the step's points have no deck and no floor)
                    var o2 = PlanPoint(plan, main, (int)l[5]);
                    for (var j = At(main, k + 1); j != o2; j = At(main, j + 1)) { main.Gap[j] = true; main.Void[j] = true; }
                    report.Loops.Add(new LoopInfo((main.X[k] + main.X[o2]) / 2, (main.Z[k] + main.Z[o2]) / 2, main.H[k], main.Tx[k], main.Tz[k], l[1], l[2], l[3], k, band, o2, camera));
                }
                else report.Loops.Add(new LoopInfo(main.X[k], main.Z[k], main.H[k], main.Tx[k], main.Tz[k], l[1], l[2], l[3], k, band, Camera: camera));
            }
        if (planned && main.Raised is not null)
        {
            PlanArcJumps(plan, main, report);
            if (plan.Frog is { } frog) RaceTrackFrog.Place(island, main, PlanPoint(plan, main, frog.Mouth), PlanPoint(plan, main, frog.Back), report);
            if (plan.Branches is { Length: > 0 } branchRuns)
                foreach (var run in branchRuns)
                {
                    if (run.Points.Length < 4 || run.Heights.Length != run.Points.Length) { report.Notes.Add("WARNING: a branch of the raised road with too few points, or not a height each -- left out"); continue; }
                    report.BranchPlans.Add((run, run.Points.Select(p => p[0] + plan.OriginCellX).ToArray(), run.Points.Select(p => p[1] + plan.OriginCellZ).ToArray(),
                                            PlanPoint(plan, main, run.From), run.To < 0 ? -1 : PlanPoint(plan, main, run.To)));
                }
            if (plan.Roulette is { } wheel)
            {
                main.Bare = new bool[main.Count];
                for (int k = PlanPoint(plan, main, wheel.From), last = PlanPoint(plan, main, wheel.To); ; k = (k + 1) % main.Count) { main.Bare[k] = true; if (k == last) break; }
            }
            // (stretches with no road at all: the palace's rooms -- the cars where they like there, its floor the race-track mode's open area's,
            // arrows on it)
            if (plan.Bare is { Length: > 0 } bareRuns)
            {
                main.Bare ??= new bool[main.Count];
                foreach (var run in bareRuns.Where(b => b.Length >= 2))
                    foreach (var k in Stretch(main, PlanPoint(plan, main, run[0]), PlanPoint(plan, main, run[1]))) main.Bare[k] = true;
                report.Notes.Add($"no road at all over {main.Bare.Count(b => b)} of the route's points (the plan's Bare): the cars drive on what is there");
            }
            // (stretches under the ground: Island CX's road down to its halls)
            if (plan.Under is { Length: > 0 } underRuns)
            {
                main.Under = new bool[main.Count];
                foreach (var run in underRuns.Where(u => u.Length >= 2))
                    foreach (var k in Stretch(main, PlanPoint(plan, main, run[0]), PlanPoint(plan, main, run[1]))) main.Under[k] = true;
                report.Notes.Add($"the raised road under the ground over {main.Under.Count(u => u)} of its points (the plan's Under): no ground cut for it, no piers under it");
            }
        }
        // (a track drawn over the island's own roads has its people too: Citadel 2's Felix)
        foreach (var g in (plan.Guards ?? Array.Empty<double[]>()).Where(g => g.Length >= 8))
            report.Guards.Add(new[] { g[0], g[1], g[2] + plan.OriginCellX, g[3] + plan.OriginCellZ, g[4], g[5], g[6], g[7] });
        if (report.Guards.Count > 0)
            report.Notes.Add($"people in the cars' way: {string.Join(", ", report.Guards.GroupBy(g => (int)g[0]).Select(k => $"{k.Count()} {RaceTrackGuards.KindName((int)k.Key, k.Count())}"))}");
        if (planned)
        {
            // (an area's sixth number: under the ground, as Under's stretches are)
            foreach (var a in (plan.OpenAreas ?? Array.Empty<double[]>()).Where(a => a.Length >= 5))
                report.OpenAreas.Add(new[] { (int)Math.Round((a[0] + plan.OriginCellX) * 512), (int)Math.Round((a[1] + plan.OriginCellZ) * 512),
                                             (int)Math.Round((a[2] + plan.OriginCellX) * 512), (int)Math.Round((a[3] + plan.OriginCellZ) * 512), (int)Math.Round(a[4]) }
                                       .Concat(a.Length >= 6 && a[5] != 0 ? new[] { 1 } : Array.Empty<int>()).ToArray());
            foreach (var a in (plan.FloorArrows ?? Array.Empty<double[]>()).Where(a => a.Length >= 5))
                report.FloorArrows.Add(new[] { a[0] + plan.OriginCellX, a[1] + plan.OriginCellZ, a[2], a[3], a[4] });
            foreach (var t in (plan.Teleports ?? Array.Empty<double[]>()).Where(t => t.Length >= 10))
                report.Teleports.Add(new[] { t[0] + plan.OriginCellX, t[1] + plan.OriginCellZ, t[2] + plan.OriginCellX, t[3] + plan.OriginCellZ, t[4], t[5],
                                             t[6] + plan.OriginCellX, t[7] + plan.OriginCellZ, t[8], t[9] }.Concat(t.Skip(10).Take(2)).ToArray());
            if (report.Teleports.Count > 0) report.Notes.Add($"{report.Teleports.Count} teleporter{(report.Teleports.Count == 1 ? "" : "s")}");
            // (the stretches of the lap a shortcut skips: the road's points)
            foreach (var s in (plan.Shortcuts ?? Array.Empty<int[]>()).Where(s => s.Length >= 2))
                report.Shortcuts.Add((PlanPoint(plan, main, s[0]), PlanPoint(plan, main, s[1])));
            foreach (var o in (plan.RailOpens ?? Array.Empty<double[]>()).Where(o => o.Length >= 8 && o.Length % 2 == 0))
                report.RailOpens.Add(new[] { (int)Math.Round(o[0]), (int)Math.Round(o[1]) }
                    .Concat(o.Skip(2).Select((v, k) => (int)Math.Round((v + (k % 2 == 0 ? plan.OriginCellX : plan.OriginCellZ)) * 512))).ToArray());
            if (report.RailOpens.Count > 0) report.Notes.Add($"{report.RailOpens.Count} place{(report.RailOpens.Count == 1 ? "" : "s")} where the rail lets a car off the road's edge");
        }
        if (planned && main.Raised is not null)
        {
            if (plan.PitStripe is [var stripeFrom, var stripeTo, var stripeAt])
                main.Stripe = (PlanPoint(plan, main, (int)stripeFrom), PlanPoint(plan, main, (int)stripeTo), stripeAt);
            if (plan.BoostPanels is { Length: > 0 } panels)
                foreach (var p in panels.Where(p => p.Length >= 4))
                    main.Boosts.Add((PlanPoint(plan, main, (int)p[0]), PlanPoint(plan, main, (int)p[1]), Math.Min(p[2], p[3]), Math.Max(p[2], p[3]), p.Length > 4 ? p[4] : 0));
        }

        var pitMiddle = -1;
        if (plan.PitA is { } pa && plan.PitB is { } pb) roads.Add(MakePit(main, plan, pa, pb, options, report, out pitMiddle));

        // (a raised road as wide as there is room for, where the plan doesn't say how wide: overtaking room on the Elevator Platform's lap)
        if (planned && main.Raised is not null && plan.RaisedHalfs is null) WidenRaised(island, main, plan, options, report);
        var index = new RoadIndex(roads);
        // (how far out from a road's middle its edge is where it is hit: a raised stretch's own width, else its curbs)
        double RoadEdge(RoadHit h) => h.Raised && h.Half > 0 ? h.Half : roads[h.Road].CurbHalf;
        report.DistanceToRoad = (x, z) => { var h = index.Near(x, z, 14, 1); return h.Count == 0 ? 1e9 : h[0].Dist; };
        report.DistanceToRoadAt = (x, z, lo, hi) => index.Near(x, z, 14, 8).Where(h => hi >= h.H - RaceTrackReport.RoadUnder && lo <= h.H + RaceTrackReport.RoadHeadroom)
                                                        .Select(h => h.Dist).DefaultIfEmpty(1e9).Min();
        report.InTheWay = (x, z, lo, hi) => index.Near(x, z, 14, 4).Any(h => h.Dist <= RoadEdge(h) + 1 && hi >= h.H - 400 && lo <= h.H + RaceTrackReport.RoadHeadroom);
        var startIndex = roads.Count > 1 ? pitMiddle : planned && plan.Start is { } startPoint ? PlanPoint(plan, main, startPoint) : -1;
        ClearOldTrack(island, options, report);
        DropDecors(island, options, report);
        var adrift = AdriftDecors(island);
        var floating = plan.ClearFloaters ? new HashSet<IslandDecor>() : IslandFloaters.Find(island).Select(f => f.Decor).ToHashSet();
        var ownDecors = IslandOps.CubeCells(island).SelectMany(c => c.Item3.Decors).ToHashSet();
        // (the decor at the island's doors keeps its height: the inside scene's way out brings Twinsen up at the height the game has --
        // Citadel Island's sewer lift by the start line, its platform carried up 119 with the ground, had him in the air for a frame on the
        // way back up, the user 2026-10-27)
        var doorDecors = new HashSet<IslandDecor>(ReferenceEqualityComparer.Instance);
        foreach (var b in options.DoorBoxes) doorDecors.UnionWith(RaceTrackOptions.DecorsAtDoor(island, b));
        var follow = new IslandOps.DecorFollow(island, plan.StayPut?.ToHashSet(), keep: doorDecors);
        var keepBodies = plan.KeepBodies;
        // (the huts the road drives through, made after the ground's followers are counted: their parts keep their heights -- the road's
        // middle, where the ground is cut, is their origin -- and kept by the clearing)
        var through = new HashSet<int>();
        if (plan.DriveThrough is { Length: > 0 } huts) { through.UnionWith(RaceTrackDriveThrough.Make(island, main, huts, options, report)); keepBodies = (keepBodies ?? Array.Empty<int>()).Concat(through).ToArray(); }
        ClearDecors(island, index, options, report, roads, keepBodies, plan.KeepAbove, through, plan.KeepPlaced);
        // (a kept building made shallower has bodies of its own, kept as the ones they copy; and so has a piece cut down to a wall)
        if (plan.ThinKept is { Length: > 0 } thin) { keepBodies = (keepBodies ?? Array.Empty<int>()).Concat(ThinKept(island, thin, options, report)).ToArray(); keptBoxes = KeptBoxes(island, keepBodies); }
        if (plan.TrimKept && keepBodies is { Length: > 0 }) { keepBodies = keepBodies.Concat(TrimKept(island, roads, keepBodies, options, report)).ToArray(); keptBoxes = KeptBoxes(island, keepBodies); }
        // (a building of the island's made over: Otringal's Imperial Hotel -- HotelFacade)
        if (options.Island.HotelFacade is { } facade) HotelFacade.Apply(island, facade, options, report);
        if (options.Island.HireBeach is { } beach) BeachHire.Apply(island, beach, options, report);
        // (the island's own new things: Beacon Head's -- RaceTrackIsland.MoreDecors)
        options.Island.MoreDecors?.Invoke(island, options, report);
        var natural = new Field(island);
        // (and the ground in front of the island's doors, DoorGroundReach round each: the road's bank stops there in a step, room to walk
        // up to the door -- Citadel Island's pharmacy, the town circuit's bank climbing from its doorstep, the user, 2026-10-27: "if we need
        // to we could make the side of the road a vertical wall instead of a sloped bank to give more room to access the pharmacy")
        var groundKept = plan.KeepGroundUnder
            // (only a door whose building still stands: the town circuit's file had the museum's ground kept round its lost door, the
            // bank by the road cut back to a step there)
            ? KeptGround(island, keptBoxes.Concat(options.DoorBoxes.Where(d => RaceTrackOptions.DecorsAtDoor(island, d).Count > 0)
                                                    .Select(d => (d.X0 - DoorGroundReach + KeepGroundMargin, d.Z0 - DoorGroundReach + KeepGroundMargin,
                                                                                  d.X1 + DoorGroundReach - KeepGroundMargin, d.Z1 + DoorGroundReach - KeepGroundMargin))).ToList())
            : null;
        ModifyGround(island, field, index, roads, options, report, groundKept);
        // (and up again to the island's own height where the levelling cut it down, clear of the road -- its curbs and OwnRimClear cells
        // more: the road and the ground beside it as they are)
        var rimsBack = 0;
        foreach (var (gx, gz, h) in ownRims)
        {
            if (island.HeightAt(gx, gz) is not { } now || now >= h) continue;
            if (index.Near(gx, gz, 14, 4).Any(hit => hit.Dist <= RoadEdge(hit) + OwnRimClear)) continue;
            island.SetHeight(gx, gz, h);
            rimsBack++;
        }
        if (rimsBack > 0) report.Notes.Add($"{rimsBack} points of the island's own ground put back up to their height, clear of the road (its rims round the places the island keeps)");
        // (not under a sunk tunnel's stretch: RaceTrackTunnel cuts the ground there itself, straight down beside its walls)
        var sunk = new HashSet<int>();
        if (planned && plan.Tunnels is { Length: > 0 } sunkRuns)
            foreach (var t in sunkRuns.Where(t => t.Sunk))
            {
                int a = PlanPoint(plan, main, t.From), b = PlanPoint(plan, main, t.To);
                for (var k = a; ; k = (k + 1) % main.Count) { sunk.Add(k); if (k == b) break; }
            }
        if (main.Raised is not null && plan.RaisedCut) CutUnderRaised(island, field, main, options, report, groundKept, sunk);
        if (main.Raised is not null) FlushOverDeck(island, field, main, options, report, sunk);
        GroundFills(island, field, plan, report);
        RaiseGround(island, plan, report);
        EaseBanks(island, plan, report);
        SetBackBanks(island, field, index, main, plan, report);
        FillPockets(island, field, index, report);
        report.Balloons = (options.Island.SharedFrom ?? options.Island) == RaceTrackIsland.Desert || options.Island == RaceTrackIsland.Harvest;
        var painted = PaintRoad(island, field, index, roads, options, report, startIndex, planned, plan);
        if (plan.ClearBlueGround && options.Theme.Palette is { } groundPalette) ClearBlueGround(island, field, index, painted, groundPalette, report);
        if (options.Island.OpenGround) OpenAllGround(island, report);
        report.LapLine = LapLine(roads, report);
        report.LapX = (double[])main.X.Clone(); report.LapZ = (double[])main.Z.Clone();
        report.LapY = (double[])main.H.Clone(); report.LapRaised = (bool[]?)main.Raised?.Clone(); report.LapArc = (bool[]?)main.Arc?.Clone();
        var finishAt = plan.Open && plan.Finish is { } finish ? PlanPoint(plan, main, finish) : -1;
        if (finishAt >= 0) FinishLine(main, finishAt, options, report);
        PlaceCheckpoints(roads, report, options, planned, plan.CheckpointTweaks, plan.OriginCellX, plan.OriginCellZ, finishAt,
            p => PlanPoint(plan, main, p), plan.OwnCheckpoints, plan.CheckpointEvery);
        PlacePits(roads, report, options, planned);
        foreach (var mine in plan.Mines ?? Array.Empty<double[]>())
            if (mine.Length >= 2) report.Mines.Add((mine[0] + plan.OriginCellX, mine[1] + plan.OriginCellZ));
        if (report.Mines.Count > 0) report.Notes.Add($"{report.Mines.Count} land mines off the road (the plan's)");
        if (report.Pits.Count == 0 && plan.PitSpots is { Length: > 0 } spots)
        {
            foreach (var p in spots.Where(p => p.Length >= 4))
            {
                double px = p[0] + plan.OriginCellX, pz = p[1] + plan.OriginCellZ;
                report.Pits.Add((px, pz, p.Length > 4 ? p[4] : IslandOps.Altitude(island, px * 512, pz * 512) ?? 0, p[2], p[3]));
            }
            report.PitHeights = spots.All(p => p.Length > 4);
            report.Notes.Add($"the pits: {report.Pits.Count} waiting spots beside the road (the plan's own: this lap has no pit lane)");
        }
        report.Roads.AddRange(roads);
        report.Gravity = planned && main.Raised is not null ? plan.Gravity : null;
        report.RailCamera = planned && main.Raised is not null && plan.RailCamera is { Length: >= 3 and <= 6 } ? plan.RailCamera : null;
        if (main.Raised is not null) report.RaisedFloor = (x, z, near) => RaisedFloor(main, options, x, z, near);
        // each driver's racing line (with none, the retail racer's: the test pilot and the rescue go by it)
        var drivers = options.Racers();
        foreach (var d in drivers.Count > 0 ? drivers : new List<RaceDriver> { RaceDriver.Racer })
        {
            var line = new List<(double X, double Z, double Y, double Speed, double Radius)>();
            PlanRacePath(main, report, options, d.Line, line, $"{d.Name}'s line");
            if (report.Loops.Count > 0) LaneIntoLoops(report, line);
            report.DriverPaths.Add(line);
        }
        // (where the cars drive where they like, the opponents each their own way through it: the plan's routes, the second driver on)
        if (planned && plan.OpenRoutes is { Length: > 0 } openRoutes)
            for (var k = 1; k < report.DriverPaths.Count; k++)
                RouteThrough(report.DriverPaths[k], openRoutes[(k - 1) % openRoutes.Length], plan, report);
        report.RacePath.AddRange(report.DriverPaths[0]);
        ClearStaleCol(island, natural, field, index, painted, report, options.Theme.Sand);
        if (planned) WallSteepBanks(island, natural, field, index, painted, options, report, plan);
        if (plan.WallRail) RoadWalls(field, main, plan, report);
        follow.Apply();
        if (options.Island.GateSill is { } sill) GateSill(island, index, RoadEdge, sill, report);
        // (and what the ground carried up into the road's way: the decors stood clear of it when they were cleared, and ground filled
        // under a raised road's end lifts what stood there -- 2026-10-06: two of LBA1's barrels at the foot of Polar Island's 108, lifted
        // 7,000 onto the start of the raised road round the rocky peak)
        ClearDecors(island, index, options, report, roads, keepBodies, plan.KeepAbove, through, plan.KeepPlaced);
        ClearAdrift(island, adrift, report, through);
        // (Otringal's way down beside the casino: after the clearing, so the fence it puts back stays)
        if (options.Island.CasinoWay) OtringalCasinoWay.Apply(island, report);
        // (Citadel's path into the port, in the storm's file: after the decors have followed the ground)
        if (options.Island.PortWay) CitadelPortWay.Apply(island, report);
        // (the pipes after the clearing: they stand over the road, out of its way)
        // (the steam jets out of the gantries' uprights where there are some: with them)
        var jetRuns = planned && plan.SteamJets is { Length: > 0 } jets
            ? jets.Select(j => (PlanPoint(plan, main, j.From), PlanPoint(plan, main, j.To), j)).ToList() : new List<(int, int, SteamJetRun)>();
        if (planned && plan.Pipes is { Length: > 0 } pipes)
            RaceTrackPipes.Place(island, main, pipes.Select(p => (PlanPoint(plan, main, p.From), PlanPoint(plan, main, p.To), p)).ToList(), jetRuns, options, report);
        else if (jetRuns.Count > 0)
            RaceTrackPipes.PlaceJets(main, jetRuns, options, report);
        if (planned && plan.Tunnels is { Length: > 0 } tunnels)
            RaceTrackTunnel.Place(island, main, tunnels.Select(t => (PlanPoint(plan, main, t.From), PlanPoint(plan, main, t.To), t)).ToList(), options, report);
        // (after the sunk tunnels' cuttings: the faces they leave over the mouths)
        if (main.Under is not null) OpenTunnelMouths(island, main, options, report);
        if (planned && plan.Pipeline is { } pipeline)
            RaceTrackPipes.PlacePipeline(island, main, pipeline, plan.OriginCellX, plan.OriginCellZ, options, report);
        // (the lava falls before the lava balls: a ball shot out of a fall's pool starts from the pool's surface)
        if (planned && plan.LavaFalls is { Length: > 0 } falls)
            foreach (var fall in falls) RaceTrackLavaFall.Make(island, fall, plan.OriginCellX, plan.OriginCellZ, main, options, report);
        // (a lava shower's places: each run's source, in island units, its stretch of the lap, and its phase -- `prime` putting one run
        // out of step with the next)
        IEnumerable<(double X, double Y, double Z, int From, int To, int Every, int Phase, int Balls)> Showers(LavaBallRun[] runs, int prime, bool balls)
        {
            var nth = 0;
            foreach (var b in runs.Where(b => b.Source is { Length: >= 2 } && b.Every > 0 && (!balls || b.Balls > 0)))
            {
                double sx = b.Source[0] + plan.OriginCellX, sz = b.Source[1] + plan.OriginCellZ;
                var y = b.Source.Length >= 3 ? b.Source[2] : IslandOps.Altitude(island, sx * 512, sz * 512) ?? 0;
                yield return (sx * 512, y, sz * 512, PlanPoint(plan, main, b.From), PlanPoint(plan, main, b.To), b.Every, nth++ * prime % b.Every, b.Balls);
            }
        }
        if (planned && plan.LavaBalls is { Length: > 0 } lava)
        {
            report.LavaBalls.AddRange(Showers(lava, 1733, false).Select(b => (b.X, b.Y, b.Z, b.From, b.To, b.Every, b.Phase)));
            report.Notes.Add($"{report.LavaBalls.Count} places the lava shoots balls of fire from onto the road");
        }
        if (planned && plan.LavaGeysers is { Length: > 0 } geysers)
        {
            report.LavaGeysers.AddRange(Showers(geysers, 2311, true));
            report.Notes.Add($"{report.LavaGeysers.Count} lava geysers showering the road");
        }
        if (planned && plan.CrystalShards is { Length: > 0 } shardRuns)
        {
            report.CrystalShards.AddRange(Showers(shardRuns, 3307, true));
            report.Notes.Add($"{report.CrystalShards.Count} stretches the volcano's crystal shards fall on");
        }
        if (planned && plan.Gunners is { Length: > 0 } gunners)
            foreach (var g in gunners.Where(g => g.Knoll is { Length: >= 2 }))
                report.Gunners.Add(RaceTrackGunner.Place(island, main, PlanPoint(plan, main, g.From), PlanPoint(plan, main, g.To), g,
                    g.Knoll[0] + plan.OriginCellX, g.Knoll[1] + plan.OriginCellZ, options, report));
        if (planned && main.Raised is not null && plan.Roulette is { Centre.Length: >= 2 } roulette)
        {
            var keep = keepBodies?.ToHashSet() ?? new HashSet<int>();
            var keepOne = KeptPlaced(island, plan.KeepPlaced);
            report.Roulette = RaceTrackRoulette.Place(island, main, roulette, roulette.Centre[0] + plan.OriginCellX, roulette.Centre[1] + plan.OriginCellZ,
                PlanPoint(plan, main, roulette.Landing), options, report, d => keep.Contains(d.Body & 0xFFFF) || keepOne.Contains(d));
        }
        if (planned && plan.GasMonsters is { Length: > 0 } monsters)
            foreach (var g in monsters)
                report.GasMonsters.AddRange(RaceTrackGasMonster.Place(island, main, PlanPoint(plan, main, g.From), PlanPoint(plan, main, g.To), g, options, report));
        if (planned && plan.Flyers is { Length: > 0 } flyers)
        {
            // (how high what is built over the road's deck reaches at each point: a tunnel's roof where one of pieces stands -- the monsters
            // keep clear of it)
            var tops = new Dictionary<int, double>();
            foreach (var t in plan.Tunnels ?? Array.Empty<TunnelRun>())
            {
                if (!t.Pieces) continue;
                int a = PlanPoint(plan, main, t.From), b = PlanPoint(plan, main, t.To), span = ((b - a) % main.Count + main.Count) % main.Count;
                for (var k = 0; k <= span; k++) { var i = (a + k) % main.Count; tops[i] = Math.Max(tops.GetValueOrDefault(i), t.Roof + RaceTrackTunnel.Slab); }
            }
            foreach (var f in flyers)
                if (RaceTrackFlyers.Place(island, main, PlanPoint(plan, main, f.From), PlanPoint(plan, main, f.To), f, options, tops) is { } spot) report.Flyers.Add(spot);
        }
        if (planned && plan.Crystals is { Length: > 0 } crystals)
            RaceTrackCrystals.Place(island, main, crystals, plan.OriginCellX, plan.OriginCellZ, options, report);
        if (planned && plan.CrystalArches is { Length: > 0 } arches)
            RaceTrackCrystals.PlaceArches(island, main, arches, plan.OriginCellX, plan.OriginCellZ, options, report);
        if (planned && plan.GroundWays is { Length: > 0 } groundWays)
            RaceTrackGroundWay.Carve(island, groundWays, plan.OriginCellX, plan.OriginCellZ, report, plan.Bridges);
        if (planned && plan.Bridges is { Length: > 0 } bridges)
            RaceTrackBridge.Place(island, bridges, plan.OriginCellX, plan.OriginCellZ, options, report);
        if (planned && plan.Hoops is { Length: > 0 } hoops)
            foreach (var h in hoops.Where(h => h.At is { Length: >= 2 }))
                RaceTrackHoop.Place(island, main, h, h.At[0] + plan.OriginCellX, h.At[1] + plan.OriginCellZ, options, report);
        report.GroundBefore = (x, z) => natural.Height(x, z);
        report.GroundAfter = (x, z) => IslandOps.Altitude(island, x * 512, z * 512) ?? field.Height(x, z);
        report.WasGround = (x, z) => natural.Drawn(x, z);
        LiftDecors(island, plan, report);
        FenceLinks(island, plan, options, report);
        PlaceStructures(island, main, crossings, startIndex, options, report, planned);
        if (options.Island.Ladders) Ladders(island, options, report);
        if (options.Island.GarageTent) GarageTent(island, options, report);
        // (Halloween: its decor about the road; its spooks, whose bodies go into BODY.HQR when the build finishes; its pumpkins)
        if (plan.Halloween is { } halloween)
        {
            LBAAssembler.Terrain.Temple.TempleHalloween.PlaceDecor(island, plan, options, report);
            foreach (var s in halloween.Spooks ?? Array.Empty<LBAAssembler.Terrain.Temple.SpookRun>())
                if (s.Way.Length >= 1)
                    report.Spooks.Add(new RaceTrackReport.Spook(s.Kind, s.Flags, s.Y, s.Way.Where(p => p.Length >= 2).Select(p => (p[0] + plan.OriginCellX, p[1] + plan.OriginCellZ)).ToList()));
            report.Pumpkins = halloween.Pumpkins;
            if (report.Spooks.Count > 0) report.Notes.Add($"the spooks: {report.Spooks.Count} flying over the lap ({string.Join(", ", report.Spooks.GroupBy(s => s.Kind).Select(g => $"{g.Count()} {g.Key}"))})");
            // (its scares: the witches' dives at the car, what jumps up beside the road; and the ghost power-up)
            foreach (var d in halloween.Dives ?? Array.Empty<double[]>())
                if (d.Length >= 3) report.Dives.Add(new RaceTrackReport.Dive(d[0] + plan.OriginCellX, d[1] + plan.OriginCellZ, d[2]));
            foreach (var c in halloween.Scares ?? Array.Empty<double[]>())
                if (c.Length >= 5) report.Scares.Add(new RaceTrackReport.Scare((int)c[0] == 1 ? "ghost" : "skeleton", c[1] + plan.OriginCellX, c[2] + plan.OriginCellZ, c[3], (int)Math.Round(c[4]) & 4095));
            report.Haunt = halloween.Haunt;
            if (report.Dives.Count > 0 || report.Scares.Count > 0)
                report.Notes.Add($"the scares: {report.Dives.Count} places a witch dives at the car from, {report.Scares.Count} things jumping up beside the road{(report.Haunt ? "; the ghost power-up" : "")}");
            // (its giant webs: drawn by the race-track mode, their bodies into BODY.HQR when the build finishes; a still copy among the decor)
            LBAAssembler.Terrain.Temple.TempleHalloween.PlaceGiantWebs(island, plan, options, report);
            // (the Temple of Bú's secret party, reached on foot: its decor, its bodies after every other -- TempleParty)
            LBAAssembler.Terrain.Temple.TempleHalloween.PlaceParty(island, plan, options, report);
        }
        if (seaBefore is not null && main.Raised is not null) WaterUnderDeck(island, index, roads, seaBefore, report);
        // (the game's own islands, and one that asks: the Temple of Bu, the palace and the like are built of pieces that hold each other up in
        // ways this doesn't see, and 288 of the Temple's went)
        // (a shared track's copy of one of the game's islands too)
        if (!options.Island.Created || options.Island.SharedFrom is not null || plan.ClearFloaters) ClearFloaters(island, floating, ownDecors, keepBodies, report);
        Relight(island, index, plan.RoadLight);
        if (planned) SeaEverywhere(island, main, report);
        ShoreFills(island, plan, report);
        DropBodies(island, plan, report);
        return report;
    }

    // The island's own decors the build has left held up by nothing that weren't before it: what they stood on gone or moved. (The ones the
    // build made stand on its deck or are in the air on purpose.) ClearAdrift goes by the ground under a decor alone,
    // and leaves what stood on another: the user, 2026-10-31, of a piece of rainbow, a bell and blocks over the sea, "More stuff floating in
    // the air".
    private static void ShoreFills(IslandFile island, RaceTrackPlan plan, RaceTrackReport report)
    {
        foreach (var f in (plan.ShoreFills ?? Array.Empty<double[]>()).Where(f => f.Length >= 8))
        {
            int x0 = (int)f[0] + plan.OriginCellX, z0 = (int)f[1] + plan.OriginCellZ, x1 = (int)f[2] + plan.OriginCellX, z1 = (int)f[3] + plan.OriginCellZ;
            int sx = (int)f[6] + plan.OriginCellX, sz = (int)f[7] + plan.OriginCellZ;
            if (island.CubeAt(sx / IslandCube.Cells, sz / IslandCube.Cells) is not { HasPolygons: true } from) continue;
            var a = from.Polygon(sx % IslandCube.Cells, sz % IslandCube.Cells, 0);
            var b = from.Polygon(sx % IslandCube.Cells, sz % IslandCube.Cells, 1);
            var done = 0;
            for (var z = z0; z < z1; z++)
            for (var x = x0; x < x1; x++)
            {
                if (island.CubeAt(x / IslandCube.Cells, z / IslandCube.Cells) is not { HasPolygons: true } cube) continue;
                int lx = x % IslandCube.Cells, lz = z % IslandCube.Cells;
                var low = false;
                for (var dz = 0; dz <= 1; dz++)
                for (var dx = 0; dx <= 1; dx++) low |= island.HasVertex(x + dx, z + dz) && (island.HeightAt(x + dx, z + dz) ?? 0) < f[5];
                if (!low || !ReferenceEquals(cube, from)) continue;
                cube.SetPolygon(lx, lz, 0, a);
                cube.SetPolygon(lx, lz, 1, b);
                for (var dz = 0; dz <= 1; dz++)
                for (var dx = 0; dx <= 1; dx++)
                    if (island.HasVertex(x + dx, z + dz) && (island.HeightAt(x + dx, z + dz) ?? 0) < f[4]) island.SetHeight(x + dx, z + dz, (int)f[4]);
                done++;
            }
            report.Notes.Add($"shore made land: {done} cells round ({x0},{z0}), {f[4]} high");
        }
    }

    private static void DropBodies(IslandFile island, RaceTrackPlan plan, RaceTrackReport report)
    {
        if (plan.DropBodies is not { Length: > 0 } bodies) return;
        foreach (var (cx, cz, cube) in IslandOps.CubeCells(island))
            foreach (var d in cube.Decors.Where(d => bodies.Contains(d.Body & 0xFFFF)).ToList())
            {
                cube.Decors.Remove(d);
                report.Removed.Add((cx, cz, d.Body & 0xFFFF, "dropped"));
                report.DecorsRemoved++;
                report.Notes.Add($"decor body {d.Body & 0xFFFF} in cube ({cx},{cz}) taken off the island");
            }
    }

    // (what the plan keeps stays, held up or not: a kept decor's collision box is cut down to end under a raised road that passes over it
    // (ClearDecors), and what stood on that box -- the Elevator Platform's lift shaft and towers on its deck, their lamps on top -- looked held
    // up by nothing and went: the user, 2026-11-04, "the actual elevator appears to be removed by our track script")
    private static void ClearFloaters(IslandFile island, HashSet<IslandDecor> before, HashSet<IslandDecor> own, int[]? keepBodies, RaceTrackReport report)
    {
        var kept = keepBodies?.ToHashSet() ?? new HashSet<int>();
        var gone = new Dictionary<int, int>();
        foreach (var (cx, cz, d) in IslandFloaters.Find(island))
        {
            if (before.Contains(d) || !own.Contains(d) || kept.Contains(d.Body & 0xFFFF) || island.CubeAt(cx, cz) is not { } cube) continue;
            cube.Decors.Remove(d);
            report.Removed.Add((cx, cz, d.Body & 0xFFFF, "floating"));
            report.DecorsRemoved++;
            gone[d.Body & 0xFFFF] = gone.GetValueOrDefault(d.Body & 0xFFFF) + 1;
        }
        if (gone.Count > 0) report.Notes.Add($"{gone.Values.Sum()} decors left held up by nothing taken away, bodies {string.Join(" ", gone.OrderBy(g => g.Key).Select(g => $"{g.Key}x{g.Value}"))}");
    }

    // Under a deck over the water (WaterDeck): the island's own sea back where the road's levelling filled it in -- every cell that was sea
    // before the build, within a road's verge and blend of the deck and of no road on the ground: its triangles and its corners' heights as
    // they were (the Desert island's ferry channel open under the road again)
    private static void WaterUnderDeck(IslandFile island, RoadIndex index, List<TrackRoad> roads, Dictionary<(int, int), (uint[] Polygons, short[] Heights)> before, RaceTrackReport report)
    {
        var back = 0;
        foreach (var (cx, cz, cube) in IslandOps.CubeCells(island))
        {
            if (!before.TryGetValue((cx, cz), out var was)) continue;
            for (var z = 0; z < IslandCube.Cells; z++)
                for (var x = 0; x < IslandCube.Cells; x++)
                {
                    var cell = z * IslandCube.Cells + x;
                    // (sea before: both its triangles not drawn)
                    if (Drawn(was.Polygons[cell * 2]) || Drawn(was.Polygons[cell * 2 + 1])) continue;
                    var hits = index.Near(cx * 64 + x + 0.5, cz * 64 + z + 0.5, 14, 4);
                    if (!hits.Any(h => h.Raised && h.Dist <= roads[h.Road].VergeHalf + roads[h.Road].Blend)) continue;
                    if (hits.Any(h => !h.Raised && h.Dist <= roads[h.Road].VergeHalf + roads[h.Road].Blend)) continue;
                    cube.Polygons[cell * 2] = was.Polygons[cell * 2]; cube.Polygons[cell * 2 + 1] = was.Polygons[cell * 2 + 1];
                    foreach (var (vx, vz) in new[] { (x, z), (x + 1, z), (x, z + 1), (x + 1, z + 1) })
                        cube.Heights[vz * IslandCube.Vertices + vx] = was.Heights[vz * IslandCube.Vertices + vx];
                    back++;
                }
        }
        if (back > 0) report.Notes.Add($"the water under the deck over the water: {back} cells of sea as they were");
    }
    private static bool Drawn(uint polygon) { var p = new IslandPolygon(polygon); return p.TexFlag != 0 || p.PolyFlag != 0; }

    // ---------------------------------------------------------------------------------------------------------------------
    // the centre line

    private static TrackRoad MakeRoad(string name, RaceTrackPlan plan, RaceTrackOptions o, bool closed)
    {
        var raw = plan.Points.Select(p => (X: p[0] + plan.OriginCellX, Z: p[1] + plan.OriginCellZ)).ToList();
        var banked = plan.Planned && plan.Raised is not null && plan.Bank is { } bank && bank.Length == plan.Points.Length && bank.Any(b => b != 0);
        var widths = plan.Planned && plan.Raised is not null && plan.RaisedHalfs is { } rh && rh.Length == plan.Points.Length ? plan.RaisedHalfs : null;
        var strips = plan.Planned && plan.Raised is not null && plan.RaisedStrips is { } rs && rs.Length == plan.Points.Length && rs.Any(s => s.Length == 2 && s[1] > s[0]) ? plan.RaisedStrips : null;
        var lineWidths = widths is not null && plan.LineHalfs is { } lh && lh.Length == plan.Points.Length ? plan.LineHalfs : null;
        if (plan.KeepPoints && plan.Planned && plan.Heights is { } kh && kh.Length == raw.Count)
        {
            // (the plan's own points, RaceTrackPlan.KeepPoints)
            var kept = new TrackRoad { Name = name, Closed = closed, X = raw.Select(p => p.X).ToArray(), Z = raw.Select(p => p.Z).ToArray(), Planned = kh.ToArray(),
                RoadBank = banked ? plan.Bank!.ToArray() : null, RaisedHalfs = widths?.ToArray(), LineHalfs = lineWidths?.ToArray(),
                StripLo = strips?.Select(s => s.Length == 2 ? s[0] : 0).ToArray(), StripHi = strips?.Select(s => s.Length == 2 ? s[1] : 0).ToArray() };
            kept.AsphaltHalf = o.AsphaltHalfWidth; kept.CurbHalf = o.CurbHalfWidth; kept.VergeHalf = o.VergeHalfWidth; kept.Blend = o.BlendWidth;
            Geometry(kept, o);
            FloorsFromPlan(kept, plan, raw, closed);
            return kept;
        }
        // (the racing line's widths resampled as the road's are)
        var road = Resample(name, raw, o, closed, plan.Planned ? plan.Heights : null, banked ? plan.Bank : null, widths, strips, lineWidths);
        FloorsFromPlan(road, plan, raw, closed);
        return road;
    }

    // The floor beside a raised road that isn't drawn and its sides with no rail (RaceTrackPlan.RaisedFloors, RaisedFlush): each of the road's
    // points the plan's nearest along the line (not between two: a floor ends where the plan's does).
    private static void FloorsFromPlan(TrackRoad road, RaceTrackPlan plan, List<(double X, double Z)> raw, bool closed)
    {
        var n = plan.Points.Length;
        var floors = plan.Planned && plan.Raised is not null && plan.RaisedFloors is { } rf && rf.Length == n && rf.Any(f => f.Length == 2 && f[1] > f[0] + 1e-6) ? rf : null;
        var flush = plan.Planned && plan.Raised is not null && plan.RaisedFlush is { } rl && rl.Length == n && rl.Any(f => f.Length == 2 && (f[0] != 0 || f[1] != 0)) ? rl : null;
        if (floors is null && flush is null) return;
        var cum = Cumulative(closed ? raw.Append(raw[0]).ToList() : raw);
        var count = road.Count;
        if (floors is not null) { road.FloorLo = new double[count]; road.FloorHi = new double[count]; }
        if (flush is not null) { road.FlushMinus = new bool[count]; road.FlushPlus = new bool[count]; }
        var j = 0;
        for (var k = 0; k < count; k++)
        {
            var d = road.Length > 0 && road.S is { } s ? s[k] * cum[^1] / Math.Max(1e-9, road.Length) : 0;
            while (j < cum.Count - 2 && cum[j + 1] < d) j++;
            var p = (d - cum[j] <= cum[j + 1] - d ? j : j + 1) % n;
            if (floors is not null && floors[p] is [var lo, var hi] && hi > lo + 1e-6) { road.FloorLo![k] = lo; road.FloorHi![k] = hi; }
            if (flush is not null && flush[p] is [var minus, var plus]) { road.FlushMinus![k] = minus != 0; road.FlushPlus![k] = plus != 0; }
        }
    }

    // The distance along a line of points to each of them (cells).
    private static List<double> Cumulative(List<(double X, double Z)> pts)
    {
        var cum = new List<double> { 0 };
        for (var i = 1; i < pts.Count; i++) cum.Add(cum[^1] + Math.Sqrt(Sq(pts[i].X - pts[i - 1].X) + Sq(pts[i].Z - pts[i - 1].Z)));
        return cum;
    }

    // (with `heights`, one per raw point, the road's Planned heights are taken along with it; and its banking, raised widths and its racing
    // line's widths)
    private static TrackRoad Resample(string name, List<(double X, double Z)> raw, RaceTrackOptions o, bool closed, IReadOnlyList<double>? heights = null,
        IReadOnlyList<double>? banks = null, IReadOnlyList<double>? halfs = null, IReadOnlyList<double[]>? strips = null, IReadOnlyList<double>? lineHalfs = null)
    {
        // (a closed lap's lists with their first again at the end)
        List<T>? Wrap<T>(IReadOnlyList<T>? v) => v is null ? null : closed ? v.Append(v[0]).ToList() : v.ToList();
        var pts = Wrap(raw)!;
        var hs = Wrap(heights); var bs = Wrap(banks); var ws = Wrap(halfs); var ss = Wrap(strips); var ls = Wrap(lineHalfs);
        var cum = Cumulative(pts);
        var total = cum[^1];
        var n = Math.Max(8, (int)Math.Round(total / o.Spacing));
        var count = closed ? n : n + 1;
        var road = new TrackRoad { Name = name, Closed = closed, X = new double[count], Z = new double[count], Length = total, Planned = hs is null ? null : new double[count],
            RoadBank = bs is null ? null : new double[count], RaisedHalfs = ws is null ? null : new double[count], LineHalfs = ls is null ? null : new double[count],
            StripLo = ss is null ? null : new double[count], StripHi = ss is null ? null : new double[count] };
        var j = 0;
        for (var i = 0; i < count; i++)
        {
            var d = total * i / n;
            while (j < pts.Count - 2 && cum[j + 1] < d) j++;
            var seg = cum[j + 1] - cum[j];
            var t = seg <= 1e-9 ? 0 : (d - cum[j]) / seg;
            road.X[i] = pts[j].X + (pts[j + 1].X - pts[j].X) * t;
            road.Z[i] = pts[j].Z + (pts[j + 1].Z - pts[j].Z) * t;
            if (hs is not null) road.Planned![i] = hs[j] + (hs[j + 1] - hs[j]) * t;
            if (bs is not null) road.RoadBank![i] = bs[j] + (bs[j + 1] - bs[j]) * t;
            if (ws is not null) road.RaisedHalfs![i] = ws[j] + (ws[j + 1] - ws[j]) * t;
            if (ls is not null) road.LineHalfs![i] = ls[j] + (ls[j + 1] - ls[j]) * t;
            if (ss is not null)
            {
                road.StripLo![i] = ss[j][0] + (ss[j + 1][0] - ss[j][0]) * t;
                road.StripHi![i] = ss[j][1] + (ss[j + 1][1] - ss[j][1]) * t;
            }
        }
        road.AsphaltHalf = o.AsphaltHalfWidth; road.CurbHalf = o.CurbHalfWidth; road.VergeHalf = o.VergeHalfWidth; road.Blend = o.BlendWidth;
        Geometry(road, o);
        return road;
    }

    // A road's per-point flags, none set: its deck, landings, the stretch under a deck, jumps, their gaps and lips.
    private static void NewFlags(TrackRoad r)
    {
        var n = r.Count;
        r.Deck = new bool[n]; r.Landing = new bool[n]; r.UnderDeck = new bool[n]; r.Jump = new bool[n]; r.Gap = new bool[n]; r.Lip = new bool[n];
    }

    private static void Geometry(TrackRoad r, RaceTrackOptions o)
    {
        var n = r.Count;
        r.S = new double[n]; r.Tx = new double[n]; r.Tz = new double[n]; r.Kappa = new double[n];
        for (var i = 1; i < n; i++) r.S[i] = r.S[i - 1] + Math.Sqrt(Sq(r.X[i] - r.X[i - 1]) + Sq(r.Z[i] - r.Z[i - 1]));
        var total = r.Closed ? r.S[n - 1] + Math.Sqrt(Sq(r.X[0] - r.X[n - 1]) + Sq(r.Z[0] - r.Z[n - 1])) : r.S[n - 1];
        r.Length = total;
        var theta = new double[n];
        var w = Math.Max(1, (int)Math.Round(3 / o.Spacing));
        // (the points `w` either side, but not across a loop's sideways step, TrackRoad.Jog: the way in and the way out each keep their own
        // line up to it, and the step its own)
        (int A, int B) Window(int i)
        {
            if (r.Jog is not { } jog) return (At(r, i - w), At(r, i + w));
            int lo = i - w, hi = i + w;
            if (!r.Closed) { lo = Math.Max(0, lo); hi = Math.Min(n - 1, hi); }
            for (var j = i - 1; j >= lo; j--) if (jog[At(r, j)] != jog[i]) { lo = j + 1; break; }
            for (var j = i + 1; j <= hi; j++) if (jog[At(r, j)] != jog[i]) { hi = j - 1; break; }
            if (lo == hi) { lo = i - 1; hi = i + 1; }
            return (At(r, lo), At(r, hi));
        }
        for (var i = 0; i < n; i++)
        {
            var (a, b) = Window(i);
            var dx = r.X[b] - r.X[a]; var dz = r.Z[b] - r.Z[a];
            var len = Math.Sqrt(dx * dx + dz * dz) + 1e-12;
            r.Tx[i] = dx / len; r.Tz[i] = dz / len; theta[i] = Math.Atan2(dz, dx);
        }
        var k = new double[n];
        for (var i = 0; i < n; i++)
        {
            var (a, b) = Window(i);
            var d = theta[b] - theta[a];
            while (d > Math.PI) d -= 2 * Math.PI;
            while (d < -Math.PI) d += 2 * Math.PI;
            var ds = Math.Max(1e-6, Dist(r, a, b));
            k[i] = d / ds;
        }
        r.Kappa = Smooth(k, 4 / o.Spacing, r.Closed);
    }

    // The lap's `count` tightest turns, each at least 20 cells from the others: the radius of the circle through points 3 cells either
    // side of a point.
    private static List<(double Radius, double X, double Z)> Tightest(TrackRoad r, RaceTrackOptions o, int count)
    {
        var k = Math.Max(1, (int)Math.Round(3 / o.Spacing));
        var all = new List<(double Radius, double X, double Z, double S)>();
        for (var i = 0; i < r.Count; i++)
        {
            int a = At(r, i - k), c = At(r, i + k);
            if (!r.Closed && (i - k < 0 || i + k >= r.Count)) continue;
            double abx = r.X[i] - r.X[a], abz = r.Z[i] - r.Z[a], acx = r.X[c] - r.X[a], acz = r.Z[c] - r.Z[a];
            var area2 = Math.Abs(abx * acz - abz * acx);
            if (area2 < 1e-9) continue;
            all.Add((Math.Sqrt(abx * abx + abz * abz) * Math.Sqrt(acx * acx + acz * acz) * Math.Sqrt(Sq(r.X[c] - r.X[i]) + Sq(r.Z[c] - r.Z[i])) / (2 * area2), r.X[i], r.Z[i], r.S[i]));
        }
        var picked = new List<(double Radius, double X, double Z, double S)>();
        foreach (var t in all.OrderBy(t => t.Radius))
        {
            if (picked.Any(p => Math.Min(Math.Abs(p.S - t.S), r.Length - Math.Abs(p.S - t.S)) < 20)) continue;
            picked.Add(t);
            if (picked.Count == count) break;
        }
        return picked.Select(t => (t.Radius, t.X, t.Z)).ToList();
    }

    // A decor piece of `body` at (x, y, z) in its cube, turned `beta`, its box the body's own (`box`: x0 y0 z0 x1 y1 z1) turned with it --
    // the box round its turned corners (`cos`, `sin`: of the turn).
    private static IslandDecor TurnedDecor(int body, int x, int y, int z, int beta, int[] box, double cos, double sin)
    {
        var d = IslandDecors.Blank(body, x, y, z, beta);
        double minX = 1e18, maxX = -1e18, minZ = 1e18, maxZ = -1e18;
        foreach (var (bx, bz) in new[] { (box[0], box[2]), (box[3], box[2]), (box[0], box[5]), (box[3], box[5]) })
        {
            var rx = bx * cos + bz * sin; var rz = -bx * sin + bz * cos;
            minX = Math.Min(minX, rx); maxX = Math.Max(maxX, rx); minZ = Math.Min(minZ, rz); maxZ = Math.Max(maxZ, rz);
        }
        d.XMin = x + (int)Math.Floor(minX); d.XMax = x + (int)Math.Ceiling(maxX);
        d.ZMin = z + (int)Math.Floor(minZ); d.ZMax = z + (int)Math.Ceiling(maxZ);
        d.YMin = y + box[1]; d.YMax = y + box[4];
        return d;
    }

    // The radius of the circle through three points (cells) in island units, 1e6 at most (a straight line's): a bend's, at b.
    private static double BendRadius(double ax, double az, double bx, double bz, double cx, double cz)
    {
        double abx = bx - ax, abz = bz - az, bcx = cx - bx, bcz = cz - bz, cax = ax - cx, caz = az - cz;
        var cross = Math.Abs(abx * bcz - abz * bcx);
        return cross < 1e-9 ? 1e6 : Math.Min(1e6, Math.Sqrt((abx * abx + abz * abz) * (bcx * bcx + bcz * bcz) * (cax * cax + caz * caz)) / (2 * cross) * 512);
    }

    // A decor piece's box in island cells (`cx`, `cz`: its cube).
    internal static (double X0, double Z0, double X1, double Z1) DecorCells(IslandDecor d, int cx, int cz) =>
        ((cx * (double)IslandFile.CubeSize + d.XMin) / 512, (cz * (double)IslandFile.CubeSize + d.ZMin) / 512,
         (cx * (double)IslandFile.CubeSize + d.XMax) / 512, (cz * (double)IslandFile.CubeSize + d.ZMax) / 512);

    // The points of a road from a to b the way it runs (an open road's: to its end at most).
    private static IEnumerable<int> Stretch(TrackRoad r, int a, int b)
    {
        for (var k = a; ; k = At(r, k + 1)) { yield return k; if (k == b || !r.Closed && k == r.Count - 1) yield break; }
    }

    private static int At(TrackRoad r, int i) => r.Closed ? ((i % r.Count) + r.Count) % r.Count : Math.Clamp(i, 0, r.Count - 1);

    // Whether point k is on the stretch of the lap from point a forward to point b.
    private static bool Within(TrackRoad r, int a, int b, int k)
    {
        if (!r.Closed) return k >= Math.Min(a, b) && k <= Math.Max(a, b);
        var span = ((b - a) % r.Count + r.Count) % r.Count;
        return ((k - a) % r.Count + r.Count) % r.Count <= span;
    }

    // Whether point k is on the stretch of the lap a jump's flight is over (JumpInfo.S0..S1), give or take `margin` cells.
    private static bool OnFlight(TrackRoad r, JumpInfo j, int k, double margin = 0)
    {
        double Fwd(double from, double to) { var d = (to - from) % r.Length; return d < 0 ? d + r.Length : d; }
        var span = Fwd(j.S0, j.S1) + 2 * margin;
        return Fwd(j.S0 - margin, r.S[k]) <= span;
    }

    // Along-the-road distance between two point indices (the short way round a closed road).
    private static double Dist(TrackRoad r, int a, int b)
    {
        var d = Math.Abs(r.S[b] - r.S[a]);
        return r.Closed ? Math.Min(d, r.Length - d) : d;
    }

    private static double[] Smooth(double[] v, double sigma, bool closed)
    {
        var n = v.Length; var radius = (int)Math.Ceiling(sigma * 3);
        var kernel = new double[radius * 2 + 1]; double sum = 0;
        for (var i = -radius; i <= radius; i++) { kernel[i + radius] = Math.Exp(-0.5 * i * i / (sigma * sigma)); sum += kernel[i + radius]; }
        var result = new double[n];
        for (var i = 0; i < n; i++)
        {
            double acc = 0, wsum = 0;
            for (var k = -radius; k <= radius; k++)
            {
                var j = i + k;
                if (closed) j = ((j % n) + n) % n; else if (j < 0 || j >= n) continue;
                acc += v[j] * kernel[k + radius]; wsum += kernel[k + radius];
            }
            result[i] = acc / wsum;
        }
        return result;
    }

    // ---------------------------------------------------------------------------------------------------------------------
    // the height profile along the road

    private static void Profile(TrackRoad r, Field field, RaceTrackOptions o, RaceTrackReport report)
    {
        var n = r.Count;
        var h = new double[n]; var sea = new bool[n];
        for (var i = 0; i < n; i++)
        {
            sea[i] = !field.Drawn(r.X[i], r.Z[i]);
            h[i] = field.Height(r.X[i], r.Z[i]);
        }
        // water crossings: merge short gaps, then add the approach on either side
        var bridge = new bool[n];
        var i0 = 0;
        while (i0 < n)
        {
            if (!sea[i0]) { i0++; continue; }
            var i1 = i0; var gap = 0;
            for (var k = i0; k < n; k++)
            {
                if (sea[k]) { i1 = k; gap = 0; } else if (++gap > 8 / o.Spacing) break;
            }
            var approach = (int)(5 / o.Spacing);
            var a = i0 - approach; var b = i1 + approach;
            for (var k = a; k <= b; k++) bridge[At(r, k)] = true;
            report.BridgeSpans.Add((At(r, a), At(r, b)));
            i0 = i1 + 1;
        }
        // the ground under a bridge is the sea: replace it by a straight line between the two shores
        for (var i = 0; i < n; i++)
        {
            if (!bridge[i]) continue;
            var a = i; while (bridge[At(r, a)] && a > i - n) a--;
            var b = i; while (bridge[At(r, b)] && b < i + n) b++;
            var ha = h[At(r, a)]; var hb = h[At(r, b)];
            var t = (double)(i - a) / Math.Max(1, b - a);
            h[i] = ha + (hb - ha) * t;
        }
        var smooth = Smooth(h, o.ProfileSmoothing / o.Spacing, r.Closed);
        for (var i = 0; i < n; i++) if (bridge[i]) smooth[i] = Math.Max(smooth[i], o.BridgeClearance);
        r.H = smooth; r.Bridge = bridge; NewFlags(r);
        LimitGrade(r, o);
        // round the crests and dips the limit leaves (a grade that changes all at once pitches the car all at once); smoothing a
        // profile never makes it steeper, so the grade limit still holds
        r.H = Smooth(r.H, o.VerticalSmoothing / o.Spacing, r.Closed);
        // water bridges keep their clearance: raised where they fell short, and the approaches filled up to meet them at the limit
        for (var i = 0; i < n; i++) if (bridge[i] && r.H[i] < o.BridgeClearance) r.H[i] = o.BridgeClearance;
        r.H = Envelope(r, o.MaxGrade, below: false);
    }

    // The lap's longest water crossing as a bridge (RaceTrackIsland.WaterDeck): the road up a ramp on the ground to WaterDeckTop, over the
    // water on a stretch of raised road -- its sea and WaterDeckMargin cells either side -- and down a ramp again, at WaterDeckGrade, the
    // water left under it: the Desert island's ferry seen to sail through under the road (the user, 2026-10-27: "If a draw bridge isn't
    // feasible let's change it into a small raised track section with a slight ramp up and down to give us the height we need for the ferry
    // to pass"; then, the ferry's top still through it: "Let's make the bridge section slightly higher ... let's have a road ramp up, the
    // bridge over, then a ramp back down again"). The deck as wide as the road.
    private const double WaterDeckTop = 3400, WaterDeckGrade = 0.15, WaterDeckMargin = 2, WaterDeckWidest = 16;
    private static void WaterDeck(TrackRoad r, Field field, RaceTrackOptions o, RaceTrackReport report)
    {
        var n = r.Count;
        int Len((int A, int B) s) => ((s.B - s.A) % n + n) % n;
        var (a, b) = report.BridgeSpans.MaxBy(Len);
        var steps = Len((a, b));
        var sea = Enumerable.Range(0, steps + 1).Where(j => !field.Drawn(r.X[At(r, a + j)], r.Z[At(r, a + j)])).ToList();
        if (sea.Count == 0) return;
        // (over the water by the whole of the road's width, not its middle: the shore crosses it at a slant, and a deck ending by the middle left wedges of open water
        // between it and the ramps, both ends, the user, 2026-11-01)
        bool Wet(int j)
        {
            int k = At(r, a + j), ahead = At(r, a + j + 1), behind = At(r, a + j - 1);
            double dx = r.X[ahead] - r.X[behind], dz = r.Z[ahead] - r.Z[behind], l = Math.Sqrt(dx * dx + dz * dz);
            if (l <= 0) return false;
            double nx = -dz / l * (o.CurbHalfWidth + 1), nz = dx / l * (o.CurbHalfWidth + 1);
            return new[] { -1.0, -0.5, 0, 0.5, 1 }.Any(s => !field.Drawn(r.X[k] + nx * s, r.Z[k] + nz * s));
        }
        var longest = (int)Math.Round(WaterDeckWidest / o.Spacing);
        int wet0 = sea[0], wet1 = sea[^1];
        while (sea[0] - wet0 < longest && Wet(wet0 - 1)) wet0--;
        while (wet1 - sea[^1] < longest && Wet(wet1 + 1)) wet1++;
        var margin = (int)Math.Round(WaterDeckMargin / o.Spacing);
        int d0 = wet0 - margin, d1 = wet1 + margin;
        // (the ramps: down from the deck's ends at the grade, as far as they rise over the road as it was)
        var drop = WaterDeckGrade * 512 * o.Spacing;
        var reach = (int)Math.Ceiling(WaterDeckTop / drop);
        r.Raised = new bool[n];
        r.RaisedHalfs = Enumerable.Repeat(r.CurbHalf, n).ToArray();
        int from = int.MaxValue, to = int.MinValue;
        for (var j = d0 - reach; j <= d1 + reach; j++)
        {
            var k = At(r, a + j);
            var off = j < d0 ? d0 - j : j > d1 ? j - d1 : 0;
            var h = WaterDeckTop - off * drop;
            if (h > r.H[k]) { r.H[k] = h; from = Math.Min(from, j); to = Math.Max(to, j); }
            if (off == 0) r.Raised[k] = true;
        }
        // (the ramps' feet and the deck's ends rounded off)
        var sm = Smooth(r.H, 2 / o.Spacing, r.Closed);
        for (var j = from + 1; j < to; j++) { var k = At(r, a + j); r.H[k] = Math.Max(r.H[k], sm[k]); }
        report.Notes.Add($"the water crossing a bridge: a ramp up, {(d1 - d0) * o.Spacing:0} cells of deck over the water {WaterDeckTop:0} high, a ramp down -- {(to - from) * o.Spacing:0} cells in all, at {WaterDeckGrade:P0}");
    }

    // The profile with no stretch steeper than MaxGrade that is closest to the road's own: the average of its two grade-limited
    // envelopes -- the highest profile that nowhere rises above it (cut only) and the lowest that nowhere drops below it (fill
    // only). Both climb at most MaxGrade, so their average does too, and it sits halfway between the cut and the fill everywhere.
    // Exact in one go: the pairwise relaxation this replaces stopped after 60 passes, which on a hilly stretch (the retail
    // track's bed) left climbs of 23% against a 9% limit -- converging would have taken tens of thousands.
    private static void LimitGrade(TrackRoad r, RaceTrackOptions o)
    {
        var cut = Envelope(r, o.MaxGrade, below: true);
        var fill = Envelope(r, o.MaxGrade, below: false);
        for (var i = 0; i < r.Count; i++) r.H[i] = (cut[i] + fill[i]) / 2;
    }

    // below: the highest profile at or under H whose grade nowhere exceeds `grade` (H[i] = min over j of H[j] + grade * distance);
    // otherwise the lowest at or over it (max over j of H[j] - grade * distance). Two sweeps each way (two laps round a closed road,
    // so the limit carries across the start).
    private static double[] Envelope(TrackRoad r, double grade, bool below)
    {
        var n = r.Count; var e = (double[])r.H.Clone();
        var rise = new double[n];   // the most the height may change from point i to point i + 1
        for (var i = 0; i < n; i++)
        {
            var j = r.Closed ? (i + 1) % n : Math.Min(i + 1, n - 1);
            rise[i] = Math.Sqrt(Sq(r.X[j] - r.X[i]) + Sq(r.Z[j] - r.Z[i])) * 512 * grade;
            // (a raised road is as steep as its plan draws it)
            if (r.Raised is { } raised && (raised[i] || raised[j])) rise[i] = 1e12;
        }
        void Relax(int i, int from, double limit) => e[i] = below ? Math.Min(e[i], e[from] + limit) : Math.Max(e[i], e[from] - limit);
        var sweep = r.Closed ? 2 * n : n;
        for (var k = 1; k < sweep; k++) Relax(k % n, (k - 1) % n, rise[(k - 1) % n]);
        for (var k = sweep - 2; k >= 0; k--) Relax(k % n, (k + 1) % n, rise[k % n]);
        return e;
    }

    // A planned profile (RaceTrackPlan.Heights): the plan's own heights, raised to BridgeClearance over the sea and grade-limited to
    // MaxGrade (a plan that keeps to its own grade comes out as it is). Where the road stands well clear of the ground -- built up over
    // the sea or a valley, or cut deep into a mountainside -- it is walled like the water bridge (Bridge: a level top CurbHalf +
    // RampShoulder cells each side, blocking rock at its edges, no banking) instead of the sand verge and 7-cell earth skirt, which spilled
    // a slope of fill across whatever lies below it: the sea, or the road on the next terrace of the mountain. Short breaks between walled
    // stretches are walled too, and each reaches a few cells further, so the walls don't come and go along the road.
    private const double PlannedWallHeight = 1200, PlannedWallJoin = 12, PlannedWallGrow = 4;

    private static void PlannedProfile(TrackRoad r, Field field, RaceTrackOptions o, RaceTrackReport report)
    {
        var n = r.Count;
        var h = (double[])r.Planned!.Clone();
        var walled = new bool[n];
        var sea = 0;
        var up = r.Raised ?? new bool[n];
        for (var i = 0; i < n; i++)
        {
            if (up[i]) continue;
            var over = !field.Drawn(r.X[i], r.Z[i]);
            if (over) { h[i] = Math.Max(h[i], o.BridgeClearance); sea++; }
            walled[i] = over || Math.Abs(h[i] - field.Height(r.X[i], r.Z[i])) > PlannedWallHeight;
        }
        walled = Grow(Close(walled, (int)Math.Round(PlannedWallJoin / o.Spacing), r.Closed), (int)Math.Round(PlannedWallGrow / o.Spacing), r.Closed);
        r.H = h; r.Bridge = walled; NewFlags(r); r.Void = new bool[n];
        // the raised road: not the ground's (Deck), and no wall beside it
        for (var i = 0; i < n; i++) if (up[i]) { r.Deck[i] = true; r.Bridge[i] = false; }
        var before = (double[])h.Clone();
        LimitGrade(r, o);
        for (var i = 0; i < n; i++) if (up[i]) r.H[i] = before[i];
        var moved = Enumerable.Range(0, n).Max(i => Math.Abs(r.H[i] - before[i]));
        double Grade(int i) { var j = At(r, i + 1); return Math.Abs(r.H[j] - r.H[i]) / Math.Max(1e-6, Math.Sqrt(Sq(r.X[j] - r.X[i]) + Sq(r.Z[j] - r.Z[i])) * 512); }
        var steepest = Enumerable.Range(0, n).Where(i => !up[i] && !up[At(r, i + 1)]).Select(Grade).DefaultIfEmpty(0).Max();
        if (r.Raised is not null)
            report.Notes.Add($"the raised road: {up.Count(u => u) * o.Spacing:0} cells on piers, from {Enumerable.Range(0, n).Where(i => up[i]).Min(i => r.H[i]):0} to {Enumerable.Range(0, n).Where(i => up[i]).Max(i => r.H[i]):0}, " +
                             $"steepest {Enumerable.Range(0, n).Where(i => up[i] && up[At(r, i + 1)]).Max(Grade) * 100:0} % (its own plan's: the ground's grade limit is not its)");
        report.Notes.Add($"planned heights {r.H.Min():0} to {r.H.Max():0}, steepest grade {steepest * 100:0.0} % (limit {o.MaxGrade * 100:0.#} %, the limit moved them by up to {moved:0}); " +
                         $"{walled.Count(w => w) * o.Spacing:0} cells of the lap walled (built up or cut down more than {PlannedWallHeight:0} from the ground, or over the sea: {sea * o.Spacing:0} cells)");
    }

    // A mask with its short false runs (up to `gap` points, between two true ones) filled, and one grown by `grow` points each way.
    private static bool[] Close(bool[] mask, int gap, bool closed)
    {
        var n = mask.Length; var result = (bool[])mask.Clone();
        if (!mask.Any(m => m)) return result;
        for (var i = 0; i < n; i++)
        {
            if (!mask[i] || mask[(i + 1) % n] || (!closed && i == n - 1)) continue;
            var run = 0;
            while (run <= gap && (closed || i + 1 + run < n) && !mask[(i + 1 + run) % n]) run++;
            if (run <= gap && (closed || i + 1 + run < n)) for (var k = 1; k <= run; k++) result[(i + k) % n] = true;
        }
        return result;
    }

    private static bool[] Grow(bool[] mask, int grow, bool closed)
    {
        var n = mask.Length; var result = (bool[])mask.Clone();
        for (var i = 0; i < n; i++)
        {
            if (!mask[i]) continue;
            for (var k = -grow; k <= grow; k++)
            {
                var j = i + k;
                if (closed) j = ((j % n) + n) % n; else if (j < 0 || j >= n) continue;
                result[j] = true;
            }
        }
        return result;
    }

    // The lap's point for a plan point: the nearest of the lap's points to it, looked for around where it falls along the lap (the lap is
    // the plan resampled, so it is near the same share of the way round -- and a point near another part of the lap, under a bridge or
    // on the next terrace, is not taken for that part's).
    // The plan's loops whose road steps sideways at the ring's foot (RaceTrackPlan.Loops' sixth number): their steps' points, between the
    // last point of the way in and the first of the way out (TrackRoad.Jog). Whether there are any.
    private static bool MarkLoopJogs(RaceTrackPlan plan, TrackRoad r)
    {
        var any = false;
        foreach (var l in plan.Loops ?? Array.Empty<double[]>())
        {
            if (l.Length < 6) continue;
            int a = PlanPoint(plan, r, (int)l[0]), b = PlanPoint(plan, r, (int)l[5]);
            r.Jog ??= new bool[r.Count];
            for (var k = At(r, a + 1); k != b; k = At(r, k + 1)) { r.Jog[k] = true; any = true; }
        }
        return any;
    }

    private static int PlanPoint(RaceTrackPlan plan, TrackRoad r, int p)
    {
        p = Math.Clamp(p, 0, plan.Points.Length - 1);
        var x = plan.Points[p][0] + plan.OriginCellX; var z = plan.Points[p][1] + plan.OriginCellZ;
        var guess = (int)Math.Round((double)p / plan.Points.Length * r.Count);
        var window = Math.Max(20, r.Count / 20);
        var best = At(r, guess); var bd = double.MaxValue;
        for (var k = -window; k <= window; k++) { var i = At(r, guess + k); var d = Sq(r.X[i] - x) + Sq(r.Z[i] - z); if (d < bd) { bd = d; best = i; } }
        // (a road over itself -- a spiral's turns: the nearest point another level's, the nearest at the plan point's own height instead. The
        // palace's down-stairwell, 2026-10-15: the ramp's foot, where the plan's bare floor begins, lies under its turn above, and the bare
        // stretch began up there -- no road under the lower turns, "it just stops forcing cars to just drop off")
        // (a road point's height: the plan's at its place along the plan -- the road is the plan's line resampled, in its order; its own
        // heights may still be the ground's here)
        double PlanHeight(int i, double[] h) => h[Math.Clamp((int)Math.Round((double)i / r.Count * plan.Points.Length), 0, h.Length - 1)];
        if (plan.Heights is { Length: > 0 } ph && p < ph.Length && Math.Abs(PlanHeight(best, ph) - ph[p]) > PlanPointLevel)
        {
            var level = -1; var ld = double.MaxValue;
            for (var k = -window; k <= window; k++)
            {
                var i = At(r, guess + k);
                if (Math.Abs(PlanHeight(i, ph) - ph[p]) > PlanPointLevel) continue;
                var d = Sq(r.X[i] - x) + Sq(r.Z[i] - z);
                if (d < ld) { ld = d; level = i; }
            }
            if (level >= 0) return level;
        }
        return best;
    }
    private const double PlanPointLevel = 1500;

    // ---------------------------------------------------------------------------------------------------------------------
    // the pit lane: a short road beside the lap, tapering onto it at both ends

    private static TrackRoad MakePit(TrackRoad main, RaceTrackPlan plan, double[] a, double[] b, RaceTrackOptions o, RaceTrackReport report, out int middle)
    {
        var ax = a[0] + plan.OriginCellX; var az = a[1] + plan.OriginCellZ; var bx = b[0] + plan.OriginCellX; var bz = b[1] + plan.OriginCellZ;
        var ia = Nearest(main, ax, az); var ib = Nearest(main, bx, bz);
        // the way from a to b that follows the lap's own direction and is the shorter of the two
        var fwd = ((ib - ia) % main.Count + main.Count) % main.Count;
        var step = fwd <= main.Count / 2 ? 1 : -1;
        var count = step == 1 ? fwd : main.Count - fwd;
        var mid = At(main, ia + step * count / 2);
        // which side the pit lane's picture sits on
        var mx = (ax + bx) / 2; var mz = (az + bz) / 2;
        var side = Math.Sign(main.Tx[mid] * (mz - main.Z[mid]) - main.Tz[mid] * (mx - main.X[mid]));
        if (side == 0) side = 1;
        const double offset = 10.5, halfAsphalt = 2.5, halfCurb = 3.5;
        var taper = plan.PitTaper ?? 24;
        var pts = new List<(double X, double Z)>();
        var hs = new List<double>();
        for (var k = 0; k <= count; k++)
        {
            var i = At(main, ia + step * k);
            var fromEnd = Math.Min(k, count - k) * o.Spacing;
            var t = Math.Clamp(fromEnd / taper, 0, 1); var e = t * t * (3 - 2 * t);
            var nx = -main.Tz[i] * side; var nz = main.Tx[i] * side;      // toward the pit side
            pts.Add((main.X[i] + nx * offset * e, main.Z[i] + nz * offset * e));
            hs.Add(main.H[i]);
        }
        var pit = Resample("pit", pts, o, closed: false);
        pit.AsphaltHalf = halfAsphalt; pit.CurbHalf = halfCurb; pit.VergeHalf = halfCurb + 1.0; pit.Blend = 4;
        // heights: the lap's own height at the nearest point of the stretch the pit lane runs beside -- where the two merge they
        // are then one surface (taking the point a fixed fraction along instead put the merge several cells off, a 200-unit step
        // on the bridge's ramp)
        pit.H = new double[pit.Count]; pit.Bridge = new bool[pit.Count]; NewFlags(pit);
        for (var i = 0; i < pit.Count; i++)
        {
            var best = 0; var bd = double.MaxValue;
            for (var k = 0; k <= count; k++)
            {
                var j = At(main, ia + step * k);
                var dd = Sq(main.X[j] - pit.X[i]) + Sq(main.Z[j] - pit.Z[i]);
                if (dd < bd) { bd = dd; best = k; }
            }
            pit.H[i] = hs[best];
        }
        middle = mid;
        report.Notes.Add($"pit lane: {pit.Length:0} cells long, {(side > 0 ? "left" : "right")} of the lap (points {ia} to {At(main, ia + step * count)}, from cell ({main.X[ia]:0.0}, {main.Z[ia]:0.0}) to ({main.X[At(main, ia + step * count)]:0.0}, {main.Z[At(main, ia + step * count)]:0.0}))");
        return pit;
    }

    // ---------------------------------------------------------------------------------------------------------------------
    // finding the road near a place

    private sealed class RoadIndex
    {
        private const int Bucket = 4;
        private readonly Dictionary<(int, int), List<(int Road, int Index)>> grid = new();
        private readonly List<TrackRoad> roads;
        public (int X0, int Z0, int X1, int Z1) Bounds { get; }

        public RoadIndex(List<TrackRoad> roads)
        {
            this.roads = roads;
            double minX = 1e9, minZ = 1e9, maxX = -1e9, maxZ = -1e9;
            for (var ri = 0; ri < roads.Count; ri++)
            {
                var r = roads[ri];
                for (var i = 0; i < r.Count; i++)
                {
                    var key = ((int)Math.Floor(r.X[i] / Bucket), (int)Math.Floor(r.Z[i] / Bucket));
                    if (!grid.TryGetValue(key, out var list)) grid[key] = list = new();
                    list.Add((ri, i));
                    minX = Math.Min(minX, r.X[i]); maxX = Math.Max(maxX, r.X[i]); minZ = Math.Min(minZ, r.Z[i]); maxZ = Math.Max(maxZ, r.Z[i]);
                }
            }
            var pad = roads.Max(r => r.VergeHalf + r.Blend) + 2;
            Bounds = ((int)Math.Floor(minX - pad), (int)Math.Floor(minZ - pad), (int)Math.Ceiling(maxX + pad), (int)Math.Ceiling(maxZ + pad));
        }

        // The nearest road point of each different piece of road within `radius` (up to `max`), closest first.
        public List<RoadHit> Near(double x, double z, double radius, int max = 3)
        {
            var found = new List<(double D2, int Road, int Index)>();
            var b0 = (int)Math.Floor((x - radius) / Bucket); var b1 = (int)Math.Floor((x + radius) / Bucket);
            var c0 = (int)Math.Floor((z - radius) / Bucket); var c1 = (int)Math.Floor((z + radius) / Bucket);
            var r2 = radius * radius;
            for (var bz = c0; bz <= c1; bz++)
            for (var bx = b0; bx <= b1; bx++)
                if (grid.TryGetValue((bx, bz), out var list))
                    foreach (var (ri, i) in list)
                    {
                        var d2 = Sq(roads[ri].X[i] - x) + Sq(roads[ri].Z[i] - z);
                        if (d2 <= r2) found.Add((d2, ri, i));
                    }
            found.Sort((a, b) => a.D2.CompareTo(b.D2));
            var picked = new List<(int Road, int Index)>();
            var hits = new List<RoadHit>();
            foreach (var (_, ri, i) in found)
            {
                var road = roads[ri];
                if (picked.Any(p => p.Road == ri && Dist(road, p.Index, i) < 18)) continue;
                picked.Add((ri, i));
                hits.Add(Project(road, ri, i, x, z));
                if (hits.Count >= max) break;
            }
            return hits;
        }

        private static RoadHit Project(TrackRoad r, int ri, int i, double x, double z)
        {
            // exact distance to the two segments around the point
            var best = new RoadHit(ri, double.MaxValue, 0, 0, 0, false, 0, false);
            for (var side = -1; side <= 0; side++)
            {
                int a, b;
                if (r.Closed) { a = At(r, i + side); b = At(r, i + side + 1); }
                else { a = i + side; b = i + side + 1; if (a < 0 || b >= r.Count) continue; }
                var sx = r.X[b] - r.X[a]; var sz = r.Z[b] - r.Z[a];
                var len2 = sx * sx + sz * sz;
                var t = len2 < 1e-12 ? 0 : Math.Clamp(((x - r.X[a]) * sx + (z - r.Z[a]) * sz) / len2, 0, 1);
                var px = r.X[a] + sx * t; var pz = r.Z[a] + sz * t;
                var d = Math.Sqrt(Sq(x - px) + Sq(z - pz));
                if (d >= best.Dist) continue;
                var tx = r.Tx[a] * (1 - t) + r.Tx[b] * t; var tz = r.Tz[a] * (1 - t) + r.Tz[b] * t;
                var tl = Math.Sqrt(tx * tx + tz * tz) + 1e-12; tx /= tl; tz /= tl;
                var lat = tx * (z - pz) - tz * (x - px);
                var k = r.Kappa[a] * (1 - t) + r.Kappa[b] * t;
                var s = r.S[a] + Math.Sqrt(len2) * t;
                var h = r.H[a] * (1 - t) + r.H[b] * t;
                best = new RoadHit(ri, d, lat, s, h, r.Bridge[a] && r.Bridge[b], k, r.Deck[a] && r.Deck[b], r.Landing[a] || r.Landing[b], r.UnderDeck[a] || r.UnderDeck[b],
                    r.Jump[a] || r.Jump[b], r.Gap[a] && r.Gap[b], t < 0.5 ? r.Lip[a] : r.Lip[b], r.Void.Length > 0 && r.Void[a] && r.Void[b],
                    r.Raised is { } up && up[a] && up[b], r.RoadBank is { } rb ? rb[a] * (1 - t) + rb[b] * t : 0,
                    r.RaisedHalfs is { } rh ? rh[a] * (1 - t) + rh[b] * t : 0, r.Arc is { } arc && arc[a] && arc[b], r.Bare is { } bare && bare[a] && bare[b],
                    r.Under is { } under && (under[a] || under[b]));
            }
            return best;
        }
    }

    // How far a point is from the road, for its shaping and painting: the true distance to the nearest segment, not the sideways
    // offset alone. Where the projection stops at a segment's end the sideways offset reads ~0 however far away the point lies:
    // past the pit lane's open ends (it claimed a whole 13-cell circle round each end at its own height, a cliff across the lap
    // where the circle stopped), and in tight bends, where the index's second hit on the same road -- a point 18 cells further
    // round the bend -- got full weight and pulled the surface 500 units out of shape.
    private static double Across(TrackRoad r, RoadHit hit) => Math.Max(Math.Abs(hit.Lat), hit.Dist);

    // An open road (the pit lane) merges into the lap at both ends, so near its ends it hands the ground over to the lap: its weight
    // fades from nothing at an end to full `PitFade` cells in.
    private const double PitFade = 8;
    private static double EndFade(TrackRoad r, RoadHit hit)
    {
        if (r.Closed) return 1;
        var t = Math.Clamp(Math.Min(hit.S, r.Length - hit.S) / PitFade, 0, 1);
        return t * t * (3 - 2 * t);
    }

    private static double BankOf(TrackRoad r, RoadHit hit, RaceTrackOptions o)
        => hit.Bridge ? 0 : Math.Clamp(-hit.Kappa * o.BankGain, -o.MaxBank, o.MaxBank);

    // ---------------------------------------------------------------------------------------------------------------------
    // where the lap crosses itself

    private readonly record struct Crossing(int I, int J, double X, double Z, double Angle, double BisX, double BisZ);

    private static List<Crossing> FindCrossings(TrackRoad r, RaceTrackOptions o)
    {
        var found = new List<(int I, int J, double D)>();
        for (var i = 0; i < r.Count; i++)
        for (var j = i + 1; j < r.Count; j++)
        {
            var sep = Math.Abs(r.S[j] - r.S[i]); sep = Math.Min(sep, r.Length - sep);
            if (sep < 40) continue;
            var d2 = Sq(r.X[i] - r.X[j]) + Sq(r.Z[i] - r.Z[j]);
            if (d2 < 1.5 * 1.5) found.Add((i, j, Math.Sqrt(d2)));
        }
        var result = new List<Crossing>();
        foreach (var (i, j, _) in found.OrderBy(f => f.D))
        {
            var dot = r.Tx[i] * r.Tx[j] + r.Tz[i] * r.Tz[j];
            var angle = Math.Acos(Math.Clamp(Math.Abs(dot), 0, 1)) * 180 / Math.PI;
            // (a raised road's levels one over the other, running much the same way -- a helix, a road leaving it -- are not a crossing)
            if (r.Raised is not null && angle < 60) continue;
            if (result.Any(c => (Math.Abs(c.I - i) < 80 || Math.Abs(c.I - j) < 80) && (Math.Abs(c.J - j) < 80 || Math.Abs(c.J - i) < 80))) continue;
            var sign = dot >= 0 ? 1 : -1;
            var bx = r.Tx[i] + sign * r.Tx[j]; var bz = r.Tz[i] + sign * r.Tz[j];
            var bl = Math.Sqrt(bx * bx + bz * bz) + 1e-9;
            result.Add(new Crossing(i, j, (r.X[i] + r.X[j]) / 2, (r.Z[i] + r.Z[j]) / 2, angle, bx / bl, bz / bl));
        }
        return result;
    }

    // Both roads meet at the same height where they cross (the ground is one surface): pull the two profiles together over the
    // stretch where they share cells, then re-limit the grade.
    private static void EqualiseCrossings(TrackRoad r, List<Crossing> crossings, RaceTrackOptions o)
    {
        if (crossings.Count == 0) return;
        var pairs = new List<(int I, int J)>();
        for (var i = 0; i < r.Count; i++)
        for (var j = i + 1; j < r.Count; j++)
        {
            var sep = Math.Abs(r.S[j] - r.S[i]); sep = Math.Min(sep, r.Length - sep);
            if (sep < 40) continue;
            if (Sq(r.X[i] - r.X[j]) + Sq(r.Z[i] - r.Z[j]) < 7 * 7) pairs.Add((i, j));
        }
        for (var round = 0; round < 120; round++)
        {
            foreach (var (i, j) in pairs)
            {
                var m = (r.H[i] + r.H[j]) / 2;
                r.H[i] += (m - r.H[i]) * 0.5; r.H[j] += (m - r.H[j]) * 0.5;
            }
            var sm = Smooth(r.H, 2.0 / o.Spacing, r.Closed);
            for (var i = 0; i < r.Count; i++) r.H[i] = r.Bridge[i] ? r.H[i] : sm[i];
        }
        LimitGrade(r, o);
        for (var round = 0; round < 40; round++)
            foreach (var (i, j) in pairs) { var m = (r.H[i] + r.H[j]) / 2; r.H[i] = m; r.H[j] = m; }
    }

    // Turns the straighter of the two roads that cross so they meet at `angleDeg`, with a straight run of about 15 cells either side of
    // the crossing and a smooth blend back to the drawn course over the next 40. The concept picture's crossing is a clean 42-degree X,
    // but the extracted centre line collapsed it to a near-parallel 17 degrees, so both the jump and the bridge re-shape it here.
    // `at`: straighten the road through that point along that heading instead of turning a crossing to angleDeg (a bridge over several
    // crossings, where no one angle is to be set).
    private static void SteepenCrossing(TrackRoad r, RaceTrackOptions o, RaceTrackReport report, double angleDeg, double straightCells = 15, bool turnOther = false, double blendCells = 40,
        (int Pivot, double Nx, double Nz, double ShiftX, double ShiftZ)? at = null)
    {
        var found = FindCrossings(r, o);
        if (found.Count == 0) return;
        var c = found[0];
        int ia; double ax = 0, az = 0, nx, nz;
        if (at is { } given)
        {
            ia = given.Pivot; nx = given.Nx; nz = given.Nz;
            // (keep the lap running the way it does: the heading along the road's own direction there)
            if (nx * r.Tx[ia] + nz * r.Tz[ia] < 0) { nx = -nx; nz = -nz; }
            ax = r.Tx[ia]; az = r.Tz[ia];
        }
        else
        {
            int ib;
            (ia, ib) = OverUnder(r, c, o);
            if (turnOther) (ia, ib) = (ib, ia);
            double bx = 0, bz = 0; var span = (int)(6 / o.Spacing);
            for (var k = -span; k <= span; k++) { var a = At(r, ia + k); var b = At(r, ib + k); ax += r.Tx[a]; az += r.Tz[a]; bx += r.Tx[b]; bz += r.Tz[b]; }
            var al = Math.Sqrt(ax * ax + az * az); ax /= al; az /= al;
            var bl = Math.Sqrt(bx * bx + bz * bz); bx /= bl; bz /= bl;
            // the road B's direction oriented like A's, and how far A must turn away from it
            if (ax * bx + az * bz < 0) { bx = -bx; bz = -bz; }
            var current = Math.Atan2(ax * bz - az * bx, ax * bx + az * bz);           // signed angle from A to B
            var target = angleDeg * Math.PI / 180;
            // new direction of A: B's direction turned by +-target, on the side A already lies on
            var sign = current >= 0 ? -1.0 : 1.0;
            var na = Math.Atan2(bz, bx) + sign * target;
            nx = Math.Cos(na); nz = Math.Sin(na);
        }
        var px = r.X[ia] + (at?.ShiftX ?? 0); var pz = r.Z[ia] + (at?.ShiftZ ?? 0); var s0 = r.S[ia];
        var straight = straightCells; var blend = blendCells;
        var n = r.Count;
        double Ds(int k) => Along(r, r.S[k] - s0);
        // the drawn road's points where the re-shaped stretch rejoins it, one blend length past each end of the straight
        int Join(double ds)
        {
            var best = ia; var bd = double.MaxValue; var reach = (int)((straight + blend) / o.Spacing) + 20;
            for (var k = -reach; k <= reach; k++) { var j = At(r, ia + k); var d = Math.Abs(Ds(j) - ds); if (d < bd) { bd = d; best = j; } }
            return best;
        }
        var kIn = Join(-(straight + blend)); var kOut = Join(straight + blend);
        // The new stretch: straight through the crossing, joined to the drawn road at both ends by a cubic Hermite curve that
        // matches the road's position and heading there; then the whole lap is resampled evenly. (Moving the old points towards
        // the straight line point by point bunched them up where the drawn road curved away: a 103-degree turn in 4 cells on
        // the bridge's south-east ramp, tighter than the car can drive.)
        var raw = new List<(double X, double Z)>();
        for (var k = kOut; k != kIn; k = (k + 1) % n) raw.Add((r.X[k], r.Z[k]));
        void Hermite(double x0, double z0, double tx0, double tz0, double x1, double z1, double tx1, double tz1)
        {
            var len = Math.Sqrt(Sq(x1 - x0) + Sq(z1 - z0));
            var steps = Math.Max(8, (int)Math.Ceiling(len / 0.25));
            for (var i = 0; i < steps; i++)
            {
                var t = (double)i / steps; var t2 = t * t; var t3 = t2 * t;
                double h00 = 2 * t3 - 3 * t2 + 1, h10 = t3 - 2 * t2 + t, h01 = -2 * t3 + 3 * t2, h11 = t3 - t2;
                raw.Add((h00 * x0 + h10 * tx0 * len + h01 * x1 + h11 * tx1 * len, h00 * z0 + h10 * tz0 * len + h01 * z1 + h11 * tz1 * len));
            }
        }
        double sx0 = px - nx * straight, sz0 = pz - nz * straight, sx1 = px + nx * straight, sz1 = pz + nz * straight;
        Hermite(r.X[kIn], r.Z[kIn], r.Tx[kIn], r.Tz[kIn], sx0, sz0, nx, nz);
        Hermite(sx0, sz0, nx, nz, sx1, sz1, nx, nz);
        Hermite(sx1, sz1, nx, nz, r.X[kOut], r.Z[kOut], r.Tx[kOut], r.Tz[kOut]);
        // the lap still starts where it did (the pit lane, arrows and start line are found from it)
        var first = raw.Select((p, i) => (I: i, D: Sq(p.X - r.X[0]) + Sq(p.Z - r.Z[0]))).MinBy(t => t.D).I;
        raw = raw.Skip(first).Concat(raw.Take(first)).ToList();
        var reshaped = Resample(r.Name, raw, o, closed: true);
        r.X = reshaped.X; r.Z = reshaped.Z;
        Geometry(r, o);
        var after = FindCrossings(r, o);
        if (at is not null)
            report.Notes.Add($"the road the bridge carries straightened over {straight * 2:0} cells through its {found.Count} crossings (now at {string.Join(", ", after.Select(a => $"{a.Angle:0}"))} degrees)");
        else
            report.Notes.Add($"crossing steepened from {c.Angle:0} to {(after.Count > 0 ? after[0].Angle : 0):0} degrees (the straighter road turned by {(Math.Atan2(nz, nx) - Math.Atan2(az, ax)) * 180 / Math.PI:0} degrees at the crossing)");
    }

    // ---------------------------------------------------------------------------------------------------------------------
    // a physical, walkable road-over-road bridge (Citadel Island's own "Cliffs of the Woodbridge" does this with a plank decor;
    // see RaceTrackDeckBody). The straighter road climbs, on its own natural grade-limited profile, onto a flat deck carried by a
    // row of deck decors; the other road keeps its own profile untouched underneath. No terrain height is shared between them at
    // the crossing (unlike EqualiseCrossings, which is skipped for this style), so this needs no steepening of the crossing angle.

    // Half the flat deck's length along the upper road. The ramp must start where nothing of the lower road reaches any more:
    // the lower road's own shaping spreads VergeHalf + BlendWidth cells to each side of it, the ramp's rock-sided shoulders
    // another CurbHalf + ~2, plus RoadBridgeMargin -- measured along the upper road that's that distance / sin(crossing angle).
    // (With the deck any shorter the lower road's embankment pulled the first ramp cells ~1000 units under the deck: a car coming
    // up the ramp would have hit the deck's edge.)
    // Rounded up to whole deck tiles, so the deck laid by PlaceDeck ends exactly where the ground's own flat landing starts.
    private static double DeckHalfCells(RaceTrackOptions o, double angleDeg)
    {
        var clear = o.VergeHalfWidth + o.BlendWidth + o.CurbHalfWidth + 2 + o.RoadBridgeMargin;   // (the landings add another 4 cells of room)
        var half = Math.Clamp(clear / Math.Sin(Math.Max(angleDeg, 12) * Math.PI / 180), 8, 45);
        return Math.Ceiling(2 * half / o.RoadBridgeTileLength - 1e-9) * o.RoadBridgeTileLength / 2;
    }

    // How many cells of each deck end have ground shaped under them (to meet the landing without a crack), and how far below
    // the deck's top that ground sits (out of sight under the tiles -- 150 deep: RaceTrackDeckBody.AppendTo -- and not fighting their top
    // faces for the same depth: at 40, and 15 under the deck's last cells (DeckEndUnder), the ground showed through both ends of Citadel's
    // town circuit bridge in patches -- the user, 2026-12-01, "terrain pokes up through the track at both ends of the bridge")
    private const double DeckEndOverlap = 1.5, UnderDeckDepth = 120;

    // Which road of a crossing carries the other: the straighter one over the bendier.
    private static (int Over, int Under) OverUnder(TrackRoad r, Crossing c, RaceTrackOptions o)
    {
        double Bend(int i) { double sum = 0; var w = (int)(12 / o.Spacing); for (var k = -w; k <= w; k++) sum += Math.Abs(r.Kappa[At(r, i + k)]); return sum; }
        return Bend(c.I) <= Bend(c.J) ? (c.I, c.J) : (c.J, c.I);
    }

    // The crossings one deck spans, each with the side of the road that goes over it. A stretch of road can cross the rest of the lap more
    // than once (Citadel Island's town circuit runs over a loop that passes under it twice); one deck then carries that stretch over them
    // all, as the plan draws it. Which of the first crossing's two sides is the carried one is decided by how many of the other crossings
    // lie on the same stretch -- not by which road is straighter, which can pick a different road at each crossing and carry neither.
    private static List<(Crossing C, int Over, int Under)> BridgeSpan(TrackRoad r, List<Crossing> crossings, RaceTrackOptions o)
    {
        var first = crossings[0];
        var reach = DeckHalfCells(o, Math.Max(first.Angle, 12)) * 2;
        List<(Crossing C, int Over, int Under)>? best = null;
        foreach (var (over, under) in new[] { (first.I, first.J), (first.J, first.I) })
        {
            var list = new List<(Crossing, int, int)> { (first, over, under) };
            foreach (var c in crossings.Skip(1))
            {
                double dI = Math.Abs(Along(r, r.S[c.I] - r.S[over])), dJ = Math.Abs(Along(r, r.S[c.J] - r.S[over]));
                if (Math.Min(dI, dJ) > reach) continue;
                list.Add(dI <= dJ ? (c, c.I, c.J) : (c, c.J, c.I));
            }
            if (best is null || list.Count > best.Count) best = list;
        }
        // one crossing to span: the straighter road goes over, as ever
        if (best!.Count == 1) { var (ov, un) = OverUnder(r, first, o); return new() { (first, ov, un) }; }
        return best;
    }

    // A distance along a closed road, taken the short way round.
    private static double Along(TrackRoad r, double ds)
    {
        if (!r.Closed) return ds;
        if (ds > r.Length / 2) ds -= r.Length;
        else if (ds < -r.Length / 2) ds += r.Length;
        return ds;
    }

    // ---- the island's edge ----
    // An island is a set of cubes; beyond one it hasn't got, the engine has no ground at all (a car that gets there is in NUM_CUBE_PHANTOM,
    // the open sea). A road is kept this far from such a cube, centre to edge: its verge and half a cell more.
    private static double IslandEdgeMargin(RaceTrackOptions o) => o.EdgeMargin ?? o.VergeHalfWidth + 0.5;

    // How far an island cell position is from the nearest cube the island hasn't got (or from the edge of the 16 x 16 map). Large when
    // there is none nearby.
    private static double DistanceToMissingCube(IslandFile island, double x, double z)
    {
        var best = 1e9;
        int cx = (int)Math.Floor(x / 64), cz = (int)Math.Floor(z / 64);
        for (var dz = -1; dz <= 1; dz++)
        for (var dx = -1; dx <= 1; dx++)
        {
            int nx = cx + dx, nz = cz + dz;
            var missing = nx < 0 || nz < 0 || nx >= 16 || nz >= 16 || island.CubeAt(nx, nz) is null;
            if (!missing) continue;
            // the distance from the point to that cube's square
            var qx = Math.Clamp(x, nx * 64.0, nx * 64.0 + 64); var qz = Math.Clamp(z, nz * 64.0, nz * 64.0 + 64);
            best = Math.Min(best, Math.Sqrt(Sq(x - qx) + Sq(z - qz)));
        }
        return best;
    }

    // Moves the lap's middle away from cubes the island hasn't got, where the drawn route runs so close that its road would reach one
    // (Citadel Island's circuit passes 2 cells from such a corner north of the bridge): each point too near is pushed straight away
    // from the edge by what it lacks, the pushes are smoothed along the road so it bends gently rather than kinks, and the lap is
    // resampled. Several rounds, as a push can bring a neighbour nearer another edge.
    private static void KeepOnIsland(TrackRoad r, Func<double, double, double> edge, RaceTrackOptions o, RaceTrackReport report)
    {
        var margin = IslandEdgeMargin(o);
        var n = r.Count;
        var worstBefore = Enumerable.Range(0, n).Min(i => edge(r.X[i], r.Z[i]));
        if (worstBefore >= margin) return;
        for (var round = 0; round < 6; round++)
        {
            var px = new double[n]; var pz = new double[n]; var any = false;
            for (var i = 0; i < n; i++)
            {
                var d = edge(r.X[i], r.Z[i]);
                if (d >= margin) continue;
                // away from the edge: along the distance's own gradient
                const double h = 0.25;
                var gx = edge(r.X[i] + h, r.Z[i]) - edge(r.X[i] - h, r.Z[i]); var gz = edge(r.X[i], r.Z[i] + h) - edge(r.X[i], r.Z[i] - h);
                var gl = Math.Sqrt(gx * gx + gz * gz);
                if (gl < 1e-9) continue;
                px[i] = gx / gl * (margin - d + 0.25); pz[i] = gz / gl * (margin - d + 0.25);
                any = true;
            }
            if (!any) break;
            // the pushes spread along the road (a bell a dozen cells wide), keeping the largest at each point so none is watered down
            var w = (int)Math.Round(12 / o.Spacing);
            var sx = new double[n]; var sz = new double[n];
            for (var i = 0; i < n; i++)
            {
                if (px[i] == 0 && pz[i] == 0) continue;
                for (var k = -w; k <= w; k++)
                {
                    var j = At(r, i + k); var f = 0.5 * (1 + Math.Cos(Math.PI * k / (w + 1)));
                    if (Math.Abs(px[i] * f) > Math.Abs(sx[j])) sx[j] = px[i] * f;
                    if (Math.Abs(pz[i] * f) > Math.Abs(sz[j])) sz[j] = pz[i] * f;
                }
            }
            var pts = new List<(double X, double Z)>();
            for (var i = 0; i < n; i++) pts.Add((r.X[i] + sx[i], r.Z[i] + sz[i]));
            var moved = Resample(r.Name, pts, o, closed: r.Closed, r.Planned);
            r.X = moved.X; r.Z = moved.Z; r.Planned = moved.Planned; n = r.Count;
            Geometry(r, o);
        }
        var worstAfter = Enumerable.Range(0, r.Count).Min(i => edge(r.X[i], r.Z[i]));
        report.Notes.Add($"the lap kept off the island's edge: it came within {worstBefore:0.0} cells of a cube the island hasn't got (the engine's open sea), now {worstAfter:0.0} (the road needs {margin:0.0})" +
                         (worstAfter < margin - 0.25 ? " -- WARNING: still too near" : ""));
    }

    // How far to move a straight (through (x, z) along (nx, nz), `half` cells each way) sideways -- to its left for a positive answer --
    // so all of it is at least IslandEdgeMargin from a missing cube: the smallest such move, or 0 when it is clear already.
    private static double StraightShift(double x, double z, double nx, double nz, double half, Func<double, double, double> edge, RaceTrackOptions o)
    {
        var margin = IslandEdgeMargin(o);
        bool Clear(double s)
        {
            for (var t = -half; t <= half; t += 0.5)
                if (edge(x + nx * t - nz * s, z + nz * t + nx * s) < margin) return false;
            return true;
        }
        for (var s = 0.0; s <= 16; s += 0.25)
        {
            if (Clear(s)) return s;
            if (s > 0 && Clear(-s)) return -s;
        }
        return 0;
    }

    // Where one deck over a group of crossings sits: its middle along the road it carries (s), half its flat length, and the height of
    // the highest road it passes over. (For one crossing: that crossing, DeckHalfCells, and the road under it.)
    private static (double S0, double Half, double UnderHeight) SpanOf(TrackRoad r, List<(Crossing C, int Over, int Under)> group, RaceTrackOptions o)
    {
        // (the heights are there once the road has its profile; before that, while it is being straightened, only the place matters)
        double Height(int i) => i < r.H.Length ? r.H[i] : 0;
        var s0 = r.S[group[0].Over];
        var half = DeckHalfCells(o, Math.Max(group[0].C.Angle, 12));
        var under = Height(group[0].Under);
        if (group.Count < 2) return (s0, half, under);
        var spans = group.Select(g => (At: Along(r, r.S[g.Over] - s0), Half: DeckHalfCells(o, Math.Max(g.C.Angle, 12)), Under: Height(g.Under))).ToList();
        var mid = (spans.Min(g => g.At - g.Half) + spans.Max(g => g.At + g.Half)) / 2;
        return (s0 + mid, spans.Max(g => Math.Abs(g.At - mid) + g.Half), spans.Max(g => g.Under));
    }

    // How much further than the deck and its landings a multi-crossing span is straightened: the crossings move a little when the road
    // is straightened, and the deck is then centred on where they are.
    private const double SpanSlack = 6;

    private static RoadBridgeInfo? PlanRoadBridge(TrackRoad r, List<(Crossing C, int Over, int Under)> group, RaceTrackOptions o, RaceTrackReport report)
    {
        var c = group[0].C;
        var (over, under) = (group[0].Over, group[0].Under);
        var angleDeg = Math.Max(c.Angle, 12);                                                 // never let a near-parallel crossing blow the deck length up
        // the crossing was straightened over coreHalf+3 cells each side (see Build), so the straight deck matches the road under it; over
        // several, one deck over them all: centred between them, long enough for each one's own span, and high enough over the highest road
        // it carries the lap above (SpanOf)
        var (s0, coreHalfCells, underHeight) = SpanOf(r, group, o);
        var rampCells = o.RoadBridgeRampLength;
        var deckHeight = Math.Max(underHeight + o.RoadBridgeClearance, o.RoadBridgeLeast);

        // flat at the deck's height over the deck and its two landings, then the ramps
        var flatHalf = coreHalfCells + o.RoadBridgeLanding;
        double Weight(double ds)
        {
            var ad = Math.Abs(ds);
            if (ad <= flatHalf) return 1;
            if (ad >= flatHalf + rampCells) return 0;
            var t = (ad - flatHalf) / rampCells; return 1 - t * t * (3 - 2 * t);
        }
        var n = r.Count;
        // The natural profile is already grade-limited; the ramp is laid over it directly and NOT run through LimitGrade again,
        // which would spread a 2800-unit climb over ~60 cells each way and sag the deck joint. With the smoothstep blend the
        // steepest point of the ramp is 1.5 x clearance / ramp length (84 units per cell, about 9 degrees, at the defaults).
        for (var k = 0; k < n; k++)
        {
            var ds = Along(r, r.S[k] - s0);
            var w = Weight(ds);
            if (w <= 0) continue;
            r.H[k] = r.H[k] * (1 - w) + deckHeight * w;
            var ad = Math.Abs(ds);
            if (ad <= coreHalfCells - DeckEndOverlap) { r.Deck[k] = true; continue; }
            // the ramps get the water bridge's own narrow, rock-sided shoulders (ModifyGround: level to CurbHalf + RampShoulder) instead of the
            // ordinary 13-cell earth skirt, which would otherwise spill a bulge across the road passing under the deck
            r.Bridge[k] = true;
            if (ad > flatHalf) continue;
            // the bridge heads: the landings level with the deck, and the ground under the deck's last cells just below its top
            // (hidden by the tiles, so there is no crack between the landing and the deck)
            r.Landing[k] = true;
            if (ad <= coreHalfCells) { r.H[k] = deckHeight - UnderDeckDepth; r.UnderDeck[k] = true; }
        }
        var widthUnits = r.VergeHalf * 2 * 512;
        var lengthUnits = coreHalfCells * 2 * 512;
        // (the deck is centred on the group, which may be a little along the road from the first crossing)
        var centre = r.Count > 0 ? Nearest(r, r.X[over], r.Z[over]) : over;
        for (var k = 0; k < r.Count; k++) if (Math.Abs(Along(r, r.S[k] - s0)) < o.Spacing) { centre = k; break; }
        report.Notes.Add($"road bridge: the straighter road climbs onto a deck over the other -- {coreHalfCells * 2:0} cells of flat deck ({widthUnits / 512:0.#} cells wide) plus {o.RoadBridgeLanding:0.#} cells of level ground and {rampCells:0} cells of ramp each side, deck height {deckHeight:0} ({o.RoadBridgeClearance:0} above the road it crosses, at {angleDeg:0} degrees)");
        // how well the straight deck fits the road it carries: the road's middle, anywhere along the deck, is this far off its axis (more than
        // a cell or so and the deck juts out over the verge while the road runs off its side)
        double worst = 0;
        for (var k = 0; k < r.Count; k++)
        {
            var ds = Along(r, r.S[k] - s0);
            if (Math.Abs(ds) > coreHalfCells) continue;
            worst = Math.Max(worst, Math.Abs(-(r.X[k] - r.X[centre]) * r.Tz[centre] + (r.Z[k] - r.Z[centre]) * r.Tx[centre]));
        }
        report.Notes.Add($"road bridge: the road runs within {worst:0.0} cells of the deck's middle all along it" + (worst > 1.5 ? " -- WARNING: the deck does not follow the road" : ""));
        return new RoadBridgeInfo(r.X[centre], r.Z[centre], deckHeight, r.Tx[centre], r.Tz[centre], widthUnits, lengthUnits, under);
    }

    // The plan's own bridge (RaceTrackPlan.Deck): a flat deck from lap point a to lap point b, the way the lap runs, over whatever lies
    // beneath -- the sea, a part of the lap passing under it. The plan keeps the road straight and level there. As PlanRoadBridge's: the
    // deck is a whole number of tiles (lengthened evenly at both ends to make it so), the tiles cover it but for DeckEndOverlap cells at
    // each end, where the ground rises to just under their top, and RoadBridgeLanding cells of ground level with it lie beyond each end;
    // the rest of the road keeps the plan's heights. Each part of the lap it crosses is checked for the clearance a car needs under it.
    private static RoadBridgeInfo? PlanDeck(TrackRoad r, int a, int b, List<Crossing> crossings, RaceTrackOptions o, RaceTrackReport report)
    {
        var n = r.Count;
        var drawn = Along(r, r.S[b] - r.S[a]); if (drawn < 0) drawn += r.Length;
        var tile = o.RoadBridgeTileLength;
        var len = Math.Ceiling(drawn / tile - 1e-9) * tile;
        a = At(r, a - (int)Math.Round((len - drawn) / 2 / o.Spacing));
        double Pos(int k) { var t = r.S[k] - r.S[a]; if (t < 0) t += r.Length; return t; }        // 0 .. Length, from a the way the lap runs
        var mid = At(r, a + (int)Math.Round(len / 2 / o.Spacing));
        var deckHeight = r.H[mid];
        var under = -1;
        foreach (var c in crossings)
        {
            var (over, below) = Pos(c.I) <= len ? (c.I, c.J) : Pos(c.J) <= len ? (c.J, c.I) : (-1, -1);
            if (over < 0) { report.Notes.Add($"WARNING: the lap crosses itself at cell ({c.X:0.0}, {c.Z:0.0}), away from the plan's bridge: the roads meet there"); continue; }
            under = below;
            var clear = deckHeight - r.H[below];
            report.Notes.Add($"the plan's bridge passes {clear:0} over the lap at cell ({c.X:0.0}, {c.Z:0.0}), crossing it at {c.Angle:0} degrees" +
                             (clear < o.RoadBridgeClearance ? $" -- WARNING: a car needs {o.RoadBridgeClearance:0}" : ""));
        }
        var level = 0.0;
        for (var k = 0; k < n; k++)
        {
            var t = Pos(k);
            if (t <= len)
            {
                level = Math.Max(level, Math.Abs(r.H[k] - deckHeight));
                r.H[k] = deckHeight;
                if (Math.Min(t, len - t) >= DeckEndOverlap) { r.Deck[k] = true; continue; }
                r.Bridge[k] = true; r.Landing[k] = true; r.UnderDeck[k] = true; r.H[k] = deckHeight - UnderDeckDepth;
            }
            else if (t - len <= o.RoadBridgeLanding || r.Length - t <= o.RoadBridgeLanding)
            {
                level = Math.Max(level, Math.Abs(r.H[k] - deckHeight));
                r.H[k] = deckHeight; r.Bridge[k] = true; r.Landing[k] = true;
            }
        }
        var b2 = At(r, a + (int)Math.Round(len / o.Spacing));
        double dx = r.X[b2] - r.X[a], dz = r.Z[b2] - r.Z[a]; var dl = Math.Sqrt(dx * dx + dz * dz) + 1e-9; dx /= dl; dz /= dl;
        double cx = (r.X[a] + r.X[b2]) / 2, cz = (r.Z[a] + r.Z[b2]) / 2;
        double worst = 0;
        for (var k = 0; k < n; k++) if (Pos(k) <= len) worst = Math.Max(worst, Math.Abs(-(r.X[k] - cx) * dz + (r.Z[k] - cz) * dx));
        report.Notes.Add($"the plan's bridge: {len:0} cells of flat deck ({len / tile:0} tiles) at {deckHeight:0} from ({r.X[a]:0.0}, {r.Z[a]:0.0}) to ({r.X[b2]:0.0}, {r.Z[b2]:0.0}), " +
                         $"{o.RoadBridgeLanding:0.#} cells of level ground each end; the plan's heights were up to {level:0} off level along it, " +
                         $"and the road runs within {worst:0.0} cells of the deck's middle" + (worst > 1.5 ? " -- WARNING: the deck does not follow the road" : ""));
        // (a landing the road doesn't run straight on along: no railing there, or a car turning off the bridge drives into it)
        double behind = 0, ahead = 0;
        for (var k = 0; k < n; k++)
        {
            var t = Pos(k); var off = Math.Abs(-(r.X[k] - cx) * dz + (r.Z[k] - cz) * dx);
            if (t > len && t - len <= o.RoadBridgeLanding) ahead = Math.Max(ahead, off);
            else if (t > len && r.Length - t <= o.RoadBridgeLanding) behind = Math.Max(behind, off);
        }
        if (behind > 1 || ahead > 1) report.Notes.Add($"the bridge's railings stop at the deck {(behind > 1 && ahead > 1 ? "at both ends" : behind > 1 ? "where the road comes onto it" : "where the road leaves it")}: the road turns there");
        return new RoadBridgeInfo(cx, cz, deckHeight, dx, dz, r.VergeHalf * 2 * 512, len * 512, under, behind <= 1, ahead <= 1);
    }

    // ---------------------------------------------------------------------------------------------------------------------
    // the jump where the lap crosses itself

    // How far the road is made straight either side of the crossing for a jump at `angleDeg`: the ramps, their gaps and a little more.
    private static double JumpStraight(RaceTrackOptions o, double angleDeg) => Math.Max(15, JumpLip(o, angleDeg) + Math.Max(o.JumpRampLength, o.JumpLandingLength) + 3);

    // The angle the jump crosses at: the steepest (from JumpCrossingAngle down, 2 degrees at a time) whose turned road keeps JumpClearance
    // cells from every other part of the lap, else the one that keeps the most.
    private static double JumpAngle(TrackRoad r, RaceTrackOptions o, RaceTrackReport report)
    {
        var bestAngle = o.JumpCrossingAngle; var bestClear = double.MinValue;
        for (var angle = o.JumpCrossingAngle; angle >= o.JumpMinCrossingAngle - 1e-9; angle -= 2)
        {
            var trial = r.Clone();
            SteepenCrossing(trial, o, new RaceTrackReport(), angle, JumpStraight(o, angle));
            var clear = JumpClearance(r, trial, o);
            if (clear >= o.JumpClearance)
            {
                if (angle < o.JumpCrossingAngle)
                    report.Notes.Add($"jump: crossing at {angle:0} degrees, the steepest that keeps the road {o.JumpClearance:0.#} cells from the rest of the lap ({clear:0.0}; steeper, the stretch beyond the jump ran into another part of the lap)");
                return angle;
            }
            if (clear > bestClear) { bestClear = clear; bestAngle = angle; }
        }
        report.Notes.Add($"WARNING: at no crossing angle from {o.JumpCrossingAngle:0} to {o.JumpMinCrossingAngle:0} degrees does the jump's road keep {o.JumpClearance:0.#} cells from the rest of the lap; {bestAngle:0} degrees keeps {bestClear:0.0}");
        return bestAngle;
    }

    // The other road, squared up to the jump near the crossing. The jump's road can only be turned so far (JumpAngle), and at that angle the
    // other road's two arms run so close beside the jump's ramps that its asphalt reached onto the ramps' sides (up to 3 cells: the ramps
    // lost their curbs there). So the other road is turned too, over a short stretch only: straight across the jump for SquareStraight
    // cells either side, then back to its own course over a short blend. Turned the way the jump's road was, over the usual long blend,
    // it ran into other parts of the lap. Tried from 90 degrees down, with the shortest blends last; the first that keeps the lap
    // JumpClearance cells from itself, crosses it once, and bends no tighter than SquareMinRadius cells is used.
    private const double SquareStraight = 8, SquareMinRadius = 6;

    // Whether (x, z) is on the road's line: within half a cell of one of its points.
    private static bool OnRoad(TrackRoad road, double x, double z)
    {
        for (var m = 0; m < road.Count; m++) if (Sq(road.X[m] - x) + Sq(road.Z[m] - z) < 0.25) return true;
        return false;
    }

    private static void SquareOtherRoad(TrackRoad drawn, TrackRoad r, RaceTrackOptions o, RaceTrackReport report)
    {
        var before = FindCrossings(r, o);
        if (before.Count == 0) return;
        var current = before[0].Angle;
        foreach (var target in new double[] { 90, 85, 80, 75, 70, 65, 60 })
        {
            if (target <= current + 5) break;
            foreach (var blend in new double[] { 32, 28, 24 })
            {
                var trial = r.Clone();
                SteepenCrossing(trial, o, new RaceTrackReport(), target, SquareStraight, turnOther: true, blendCells: blend);
                if (FindCrossings(trial, o).Count != 1) continue;
                if (JumpClearance(drawn, trial, o) < o.JumpClearance) continue;
                // the tightest bend of what this turn moved
                var tightest = double.MaxValue;
                for (var k = 0; k < trial.Count; k++)
                {
                    var moved = !OnRoad(r, trial.X[k], trial.Z[k]);
                    if (moved && Math.Abs(trial.Kappa[k]) > 1e-9) tightest = Math.Min(tightest, 1 / Math.Abs(trial.Kappa[k]));
                }
                if (tightest < SquareMinRadius) continue;
                SteepenCrossing(r, o, report, target, SquareStraight, turnOther: true, blendCells: blend);
                report.Notes.Add($"jump: the other road squared up to the jump ({target:0} degrees, straight {SquareStraight:0} cells either side, back on its course over {blend:0} cells; its bends there no tighter than {tightest:0.0} cells)");
                return;
            }
        }
        report.Notes.Add($"WARNING: the other road could not be squared up to the jump without coming within {o.JumpClearance:0.#} cells of the rest of the lap; its arms run close beside the ramps");
    }

    // How close the re-shaped stretch of the road (the points of `r` that are no longer on the drawn road `drawn`) comes to another part of
    // the lap, cells between centre lines, against points at least 30 cells away along the lap. The two roads' own meeting -- the other
    // road within 40 cells of the crossing, along it -- is left out: that is the one crossing there should be.
    private static double JumpClearance(TrackRoad drawn, TrackRoad r, RaceTrackOptions o)
    {
        var found = FindCrossings(r, o);
        if (found.Count == 0) return 0;
        double Along(double a, double b) { var d = Math.Abs(a - b); return Math.Min(d, r.Length - d); }
        var sI = r.S[found[0].I]; var sJ = r.S[found[0].J];
        bool Moved(int k) => !OnRoad(drawn, r.X[k], r.Z[k]);
        var best = double.MaxValue;
        for (var i = 0; i < r.Count; i++)
        {
            if (!Moved(i)) continue;
            for (var j = 0; j < r.Count; j++)
            {
                if (Along(r.S[j], r.S[i]) < 30 || Along(r.S[j], sI) < 40 || Along(r.S[j], sJ) < 40) continue;
                var d = Sq(r.X[i] - r.X[j]) + Sq(r.Z[i] - r.Z[j]);
                if (d < best) best = d;
            }
        }
        return best == double.MaxValue ? double.MaxValue : Math.Sqrt(best);
    }

    // How far each ramp's end -- the lip, and the down ramp's top -- is from the crossing, cells along the road: the other road's curbs,
    // measured along this one, and the gap.
    private static double JumpLip(RaceTrackOptions o, double angleDeg) => o.CurbHalfWidth / Math.Sin(Math.Clamp(angleDeg, 30, 90) * Math.PI / 180) + o.JumpGap;

    // The take-off strip: it starts this many cells before the lip and is this deep. The flight starts where the car enters it (the
    // hero's script looks every frame; a car at full speed moves a fifth of a cell a frame). The flight's first cell is on the ground,
    // so it has to start well short of the lip: the lip runs across the cell grid at an angle, and the blocking rock of its face steps
    // onto the ramp's top at one side, which stopped a flight started 1.5 cells short of it three cells off the centre line.
    private const double JumpZoneBefore = 2.5, JumpZoneDepth = 1.25;

    // A ramp's shape, 0 at its foot to 1 at its top: a straight climb with a rounded foot, so the car doesn't pitch up all at once.
    private static double Rise(double t)
    {
        const double foot = 0.3;
        t = Math.Clamp(t, 0, 1);
        return (t < foot ? t * t / (2 * foot) : t - foot / 2) / (1 - foot / 2);
    }

    // One of the two roads that meet (the straighter) climbs a ramp before the crossing, flies over the other road and lands on a down
    // ramp beyond it; between each ramp and the other road lies a gap of sand, so the road visibly doesn't cross itself. The flight is the
    // retail buggy jump's mechanism with a longer flight (RaceTrackJumpAnim): a strip of scenario zones across the ramp (the hero's script
    // starts the flight when the buggy is in it and heads roughly the right way), and the flight's steps carry the car along the road's
    // heading from where it entered the strip. The whole jump sits on a level stretch at the crossing's height, so the flight, which
    // knows nothing of the ground, ends where the down ramp is.
    private static JumpInfo? PlanJump(TrackRoad r, Crossing c, RaceTrackOptions o, RaceTrackReport report)
    {
        var (ia, ib) = OverUnder(r, c, o);
        double hx = 0, hz = 0; var span = (int)(6 / o.Spacing);
        for (var k = -span; k <= span; k++) { var i = At(r, ia + k); hx += r.Tx[i]; hz += r.Tz[i]; }
        var hl = Math.Sqrt(hx * hx + hz * hz) + 1e-9; hx /= hl; hz /= hl;

        // Where the jump's line leaves the other road's curbs, cells from the crossing either way. The other road bends through the
        // crossing, so its curbs are not as far on one side as on the other; each lip is a gap past its own side's curb.
        double Edge(int way)
        {
            for (var t = 0.0; t < 40; t += 0.1)
            {
                var px = r.X[ia] + way * hx * t; var pz = r.Z[ia] + way * hz * t;
                var d = double.MaxValue;
                for (var k = -120; k < 120; k++)
                {
                    int a = At(r, ib + k), b = At(r, ib + k + 1);
                    var sx = r.X[b] - r.X[a]; var sz = r.Z[b] - r.Z[a]; var len2 = sx * sx + sz * sz;
                    var u = len2 < 1e-12 ? 0 : Math.Clamp(((px - r.X[a]) * sx + (pz - r.Z[a]) * sz) / len2, 0, 1);
                    d = Math.Min(d, Sq(px - r.X[a] - sx * u) + Sq(pz - r.Z[a] - sz * u));
                }
                if (Math.Sqrt(d) > r.CurbHalf) return t;
            }
            return 40;
        }
        var lipUp = Edge(-1) + o.JumpGap; var lipDown = Edge(1) + o.JumpGap;
        return LayJump(r, ia, hx, hz, lipUp, lipDown, openGap: false, o, report);
    }

    // A jump the plan draws over a gap in the ground (RaceTrackPlan.GapJump: a bay between two arms of a plateau): the take-off lip at
    // one point, the landing lip at the other, the road straight and level between and around them (the plan keeps it so). The ground in
    // the gap is left as it is -- the car flies over it -- and the flight is the crossing jump's.
    private static JumpInfo? PlanGapJump(TrackRoad r, int lip, int landing, RaceTrackOptions o, RaceTrackReport report, int index = 0)
    {
        var len = Along(r, r.S[landing] - r.S[lip]); if (len < 0) len += r.Length;
        var ia = At(r, lip + (int)Math.Round(len / 2 / o.Spacing));
        double hx = r.X[landing] - r.X[lip], hz = r.Z[landing] - r.Z[lip];
        var hl = Math.Sqrt(hx * hx + hz * hz) + 1e-9; hx /= hl; hz /= hl;
        var lipUp = Math.Abs(Along(r, r.S[ia] - r.S[lip])); var lipDown = Math.Abs(Along(r, r.S[landing] - r.S[ia]));
        // (the plan's road should run straight over the gap: the flight flies straight on)
        var off = 0.0;
        for (var k = 0; k <= (int)Math.Round(len / o.Spacing); k++)
        {
            var i = At(r, lip + k);
            off = Math.Max(off, Math.Abs(-(r.X[i] - r.X[lip]) * hz + (r.Z[i] - r.Z[lip]) * hx));
        }
        // (a landing lower than the take-off by more than a ramp's height: a drop -- the lava lake's, off the mesa onto the dock)
        double? landLevel = r.H[lip] - r.H[landing] > DropFrom ? r.H[landing] : null;
        report.Notes.Add($"gap jump: {len:0.0} cells from the take-off lip at ({r.X[lip]:0.0}, {r.Z[lip]:0.0}) to the landing lip at ({r.X[landing]:0.0}, {r.Z[landing]:0.0}), " +
                         (landLevel is { } low ? $"from {r.H[lip]:0} down to {low:0} (a drop); " : $"level at {r.H[ia]:0}; ") +
                         $"the road runs within {off:0.0} cells of the flight's line over it" + (off > 1 ? " -- WARNING: the plan's road bends over the gap" : ""));
        return LayJump(r, ia, hx, hz, lipUp, lipDown, openGap: true, o, report, index, landLevel is null ? null : (r.H[lip], landLevel.Value));
    }

    // A gap jump whose landing lip is this much lower than its take-off lip, or more, is a drop: its flight is one of its own, diving down
    // (RaceTrackJumpAnim.Drop), and its landing ramp a low one.
    private const double DropFrom = 600, DropRamp = 200;

    // The ramps, the gap and the flight of a jump through point `ia` along (hx, hz): the take-off lip lipUp cells before it, the landing
    // lip lipDown cells after. `openGap`: a gap jump -- the gap is left as the ground is (Void), and the road's own profile is already level
    // there, so it is not blended.
    // `levels`: a drop's take-off and landing levels (the plan's heights at its lips; the jump is level at its middle's height otherwise).
    private static JumpInfo? LayJump(TrackRoad r, int ia, double hx, double hz, double lipUp, double lipDown, bool openGap, RaceTrackOptions o, RaceTrackReport report, int index = 0,
        (double Up, double Down)? levels = null)
    {
        var n = r.Count; var s0 = r.S[ia];
        double Ds(int k) => Along(r, r.S[k] - s0);

        // along the road from the crossing: the up ramp's foot, its lip, the gap, the other road, the gap, the down ramp's top and foot
        var upFoot = -lipUp - o.JumpRampLength; var downFoot = lipDown + o.JumpLandingLength;
        var start = -lipUp - JumpZoneBefore;
        // the flight: long enough to reach JumpLandInto cells down the far ramp (never shorter than the retail one, or the plan's shortest)
        var scale = RaceTrackJumpAnim.ForwardFor(JumpZoneBefore + lipUp + lipDown + o.JumpLandInto, o.JumpMinScale);
        var flight = RaceTrackJumpAnim.Distance(scale);
        var land = start + flight;
        var up = o.JumpRampHeight;
        var takeoff = up * Rise((start - upFoot) / o.JumpRampLength);
        // the down ramp is as high as puts its surface, where the flight ends, just under the flight's end
        var landT = (land - lipDown) / o.JumpLandingLength;
        var down = Math.Clamp((takeoff + RaceTrackJumpAnim.EndDrop(scale) - 30) / Math.Max(0.05, Rise(1 - landT)), 150, up);
        // (a drop: a low landing ramp, and the flight ends just over it, however far below the take-off that is)
        var drop = 0.0;
        if (levels is { } lv)
        {
            down = DropRamp;
            drop = lv.Up + takeoff - (lv.Down + down * Rise(Math.Clamp(1 - landT, 0, 1)) + 30);
        }

        // a level stretch at the crossing's height (EqualiseCrossings made the two roads meet there) over the whole jump, blended into the
        // road's own profile over the next cells, then the ramps on it (a drop: its take-off side at its own level, its landing side at its)
        var level = levels?.Up ?? r.H[ia];
        var landLevel = levels?.Down ?? level;
        const double blendCells = 15;
        for (var k = 0; k < n; k++)
        {
            var ds = Ds(k);
            var outside = ds < upFoot - 2 ? upFoot - 2 - ds : ds > downFoot + 2 ? ds - downFoot - 2 : 0;
            if (outside >= (openGap ? 1e-9 : blendCells)) continue;
            var t = outside / blendCells;
            var w = 1 - t * t * (3 - 2 * t);
            r.H[k] = r.H[k] * (1 - w) + (ds > 0 ? landLevel : level) * w;
            // (the warning stripe on each ramp's last cell of flat top: the cell at the very end holds the drop, and is rock)
            if (ds >= upFoot && ds <= -lipUp)
            {
                r.H[k] = level + up * Rise((ds - upFoot) / o.JumpRampLength);
                r.Bridge[k] = true; r.Jump[k] = true; r.Lip[k] = ds >= -lipUp - 2 && ds < -lipUp - 0.75;
            }
            else if (ds > -lipUp && ds < lipDown) { r.Jump[k] = true; r.Gap[k] = true; if (openGap) r.Void[k] = true; }
            else if (ds >= lipDown && ds <= downFoot)
            {
                r.H[k] = landLevel + down * Rise(1 - (ds - lipDown) / o.JumpLandingLength);
                r.Bridge[k] = true; r.Jump[k] = true; r.Lip[k] = ds > lipDown + 0.75 && ds <= lipDown + 2;
            }
        }

        // (the road is straight here: SteepenCrossing made it so over the whole jump)
        var sx = r.X[ia] + hx * start; var sz = r.Z[ia] + hz * start;       // where the flight starts
        var lx = r.X[ia] + hx * land; var lz = r.Z[ia] + hz * land;         // where it ends
        var beta = RaceTrackMath.Turn(Math.Atan2(hx, hz));
        // the strip across the ramp: cells whose centre is 0..JumpZoneDepth cells past the start and on the ramp's top -- its kerbs, its
        // rock shoulders and the walls at their edges (within the curbs until 2026-10-14: on Mosquibees Island the strip ended a cell into
        // the kerb on one side and half a cell short of the shoulder's edge on the other, and a car there drove off the lip into the gap --
        // the user: "extend the jump zone ... fully across ... A car has to be almost fully off the track to jump there, but it should
        // still work for them")
        var cells = new HashSet<(int, int)>();
        for (var gz = (int)Math.Floor(sz) - 9; gz <= (int)Math.Ceiling(sz) + 9; gz++)
        for (var gx = (int)Math.Floor(sx) - 9; gx <= (int)Math.Ceiling(sx) + 9; gx++)
        {
            var qx = gx + 0.5 - sx; var qz = gz + 0.5 - sz;
            var f = qx * hx + qz * hz; var u = -qx * hz + qz * hx;
            if (f >= 0 && f <= JumpZoneDepth && Math.Abs(u) <= r.CurbHalf + RampShoulder) cells.Add((gx, gz));
        }
        // rows of cells become boxes; equal runs in neighbouring rows join
        var rows = cells.GroupBy(q => q.Item2).OrderBy(g => g.Key).ToList();
        var boxes = new List<(int X0, int Z0, int X1, int Z1)>();
        var open = new List<(int X0, int Z0, int X1, int Z1)>();
        foreach (var row in rows)
        {
            var xs = row.Select(q => q.Item1).OrderBy(x => x).ToList();
            var runs = new List<(int, int)>(); var first = xs[0]; var prev = xs[0];
            foreach (var x in xs.Skip(1)) { if (x != prev + 1) { runs.Add((first, prev + 1)); first = x; } prev = x; }
            runs.Add((first, prev + 1));
            var next = new List<(int X0, int Z0, int X1, int Z1)>();
            foreach (var (x0, x1) in runs)
            {
                var at = open.FindIndex(b => b.X0 == x0 && b.X1 == x1 && b.Z1 == row.Key);
                if (at >= 0) { next.Add((x0, open[at].Z0, x1, row.Key + 1)); open.RemoveAt(at); }
                else next.Add((x0, row.Key, x1, row.Key + 1));
            }
            boxes.AddRange(open); open = next;
        }
        boxes.AddRange(open);
        var height = level + takeoff;
        var cube = ((int)Math.Floor(sx / 64), (int)Math.Floor(sz / 64));
        if ((int)Math.Floor(lx / 64) != cube.Item1 || (int)Math.Floor(lz / 64) != cube.Item2)
            report.Notes.Add("WARNING: the jump lands in another cube than it starts in; the game changes scene at the cube's edge and the flight would break");
        report.Notes.Add((openGap
                             ? $"jump: a ramp {up:0} high over {o.JumpRampLength:0} cells to the lip, a gap of {lipUp + lipDown:0.0} cells the car flies over{(drop > 0 ? $", diving {drop:0} down" : "")}, and a down ramp {down:0} high over {o.JumpLandingLength:0} cells; "
                             : $"jump: a ramp {up:0} high over {o.JumpRampLength:0} cells to a lip {lipUp:0.0} cells before the crossing, a gap of sand, the other road, " +
                               $"a gap and a down ramp {down:0} high over {o.JumpLandingLength:0} cells from {lipDown:0.0} cells past it (the gaps {o.JumpGap:0.#} cells past the other road's curbs); ") +
                         $"the flight ({flight:0.0} cells, the retail one x{scale:0.00}) starts at cell ({sx:0.0}, {sz:0.0}), " +
                         $"{JumpZoneBefore:0.#} cells before the lip, and lands {land - lipDown:0.0} cells down the far ramp at ({lx:0.0}, {lz:0.0}); heading turn {beta}, {boxes.Count} zone boxes");
        double OnLap(double ds) { var v = (s0 + ds) % r.Length; return v < 0 ? v + r.Length : v; }
        return new JumpInfo(sx, sz, lx, lz, hx, hz, beta, height, cube.Item1, cube.Item2, boxes, o.JumpZone + index, o.JumpAnim + RaceTrackJumpAnim.StepFor(o.Island) * index,
            scale, flight, index, OnLap(start), OnLap(land), drop);
    }

    // The plan's carried jumps (RaceTrackPlan.ArcJumps): no deck between the lips (Gap; the ground there is left as it is, Void), nothing
    // that stands under the car's way cleared (Arc: the engine carries the car through the air, over the Emerald Moon's reactor), and
    // where each is along the lap, for the checkpoints to keep off it. Its heights are the plan's own, foot to foot: the engine's way.
    private static void PlanArcJumps(RaceTrackPlan plan, TrackRoad r, RaceTrackReport report)
    {
        foreach (var j in plan.ArcJumps ?? Array.Empty<int[]>())
        {
            if (j.Length < 4) continue;
            int foot = PlanPoint(plan, r, j[0]), lip = PlanPoint(plan, r, j[1]), land = PlanPoint(plan, r, j[2]), landFoot = PlanPoint(plan, r, j[3]);
            r.Arc ??= new bool[r.Count];
            var top = r.H[lip];
            for (var k = At(r, lip + 1); k != land; k = At(r, k + 1)) { r.Gap[k] = true; r.Void[k] = true; r.Arc[k] = true; top = Math.Max(top, r.H[k]); }
            report.ArcJumps.Add((foot, lip, land, landFoot, r.S[foot], r.S[landFoot]));
            report.ArcCameras.Add(j.Length > 4 ? j[4] : null);
            double Cells(int a, int b) { var d = r.S[b] - r.S[a]; return d < 0 ? d + r.Length : d; }
            report.Notes.Add($"carried jump: a ramp from cell ({r.X[foot]:0.0}, {r.Z[foot]:0.0}) up {r.H[lip] - r.H[foot]:0} over {Cells(foot, lip):0.0} cells to its lip, a flight of " +
                             $"{Cells(lip, land):0.0} cells topping out at {top:0}, a hill down {r.H[land] - r.H[landFoot]:0} over {Cells(land, landFoot):0.0} cells to cell ({r.X[landFoot]:0.0}, {r.Z[landFoot]:0.0}) " +
                             $"(the race-track mode carries the car from foot to foot)");
        }
    }

    // ---------------------------------------------------------------------------------------------------------------------
    // what Play's race-track mode needs besides the ground: checkpoints round the lap, and the opponent's line

    // Checkpoints: lines across the road the car has to cross in order before a lap counts (the engine's race-track mode, RACEMOD.CPP);
    // without them a car could reverse over the start line and cross it again. Spread evenly round the lap, clear of what would make a
    // line unfair or unseen: the stretch the pit lane runs beside (a car in the pits skips it), the crossing (the other road passes under
    // the bridge or the jump there), and the edges of the cubes (the engine only sees a car's moves within one cube). Each reaches past
    // the verge on both sides, but never half way to another part of the lap.
    // (2026-10-03) One line in the middle of every corner -- what a car cutting a corner skips -- reaching CheckpointPastEdge past the road's
    // edge (its curbs, or a raised road's rail) on both sides: a car half off the road, running wide or overtaking on the edge, still
    // crosses it; one cutting across the inside goes round its end. A corner is a stretch bending one way tighter than CornerRadius cells,
    // through CornerTurn at the least (two such stretches a few cells apart are one corner); one turning further than half a circle has a
    // line in the middle of each half-circle of it. (Before: one about every 60 cells, where the road ran straightest.)
    private const int MaxCheckpoints = 64;      // (the engine's RACE_MAX_CHECKPOINTS)
    // (2026-10-29, the user: "make sure all checkpoints on all laps extend at least the width of Twinsen's buggy either side of the track"
    // -- the buggy's box 1,266 units across, RACEMOD.CPP's "the car's box": every line reaches that far past the edge on both sides, where
    // they reached 2 cells on the outside, half a cell less where the stepping fell short, and only to the edge where another part of the
    // lap stopped them)
    private const double CheckpointPastEdge = 2.5, CornerRadius = 40, CornerTurn = 0.5, CornerJoin = 8;
    // (on a corner's inside, where cars cut it, a line reaches this far past the edge when nothing stops it short: PlaceCheckpoints)
    private const double CheckpointInsidePastEdge = 6;
    // (a corner with no place in it a line reaches far enough on both sides: looked for this many cells either side of it, cells)
    private const double CornerWiden = 10;

    // Where the opponents' cars wait while the player drives his qualifying lap: in the pit lane beside the start line, PitStep cells
    // apart, the first PitFirst cells before the line, each facing the way a car leaves the pits. On the grid they stand across the start
    // line, which a qualifying lap has to cross. The spots are found by where they lie along the lap, not by counting points: the pit lane
    // is its own road, and its points may run either way round the lap.
    private const double PitFirst = 2, PitStep = 4;
    // (8 since 2026-11-16: the Desert race's seven entrants from all round Twinsun -- the engine's RACE_MAX_OPPONENTS)
    private const int PitWaitSpots = 8;

    // (a planned lap's short pit lane -- Mosquibees Island's plateau has room for 24 cells of it -- is still moving out from the lap where
    // the third spot before the line would be: a car waiting there stood on the lap. There a spot must be PitClear cells to the side, and
    // the ones that aren't are taken after the line instead.)
    private const double PitClear = 6;

    private static void PlacePits(List<TrackRoad> roads, RaceTrackReport report, RaceTrackOptions o, bool planned = false)
    {
        if (roads.Count < 2 || report.StartLine.Count == 0) return;
        var pit = roads[1];
        var s = report.StartLine[0];
        double Along(int i) => (pit.X[i] - s.X) * s.DirX + (pit.Z[i] - s.Z) * s.DirZ;
        double Across(int i) => -(pit.X[i] - s.X) * s.DirZ + (pit.Z[i] - s.Z) * s.DirX;
        var targets = Enumerable.Range(0, PitWaitSpots).Select(k => -(PitFirst + k * PitStep)).ToList();
        if (planned) targets.AddRange(Enumerable.Range(0, PitWaitSpots).Select(k => PitFirst + k * PitStep));
        foreach (var target in targets)
        {
            if (report.Pits.Count == PitWaitSpots) break;
            var best = -1; var bd = double.MaxValue;
            for (var i = 2; i < pit.Count - 2; i++) { var d = Math.Abs(Along(i) - target); if (d < bd) { bd = d; best = i; } }
            if (planned && (best < 0 || bd > PitStep || Math.Abs(Across(best)) < PitClear)) continue;
            if (best < 0 || bd > PitStep) break;
            // facing the way a car leaves the pits: the lane's own direction there, turned to agree with the lap's
            var sign = pit.Tx[best] * s.DirX + pit.Tz[best] * s.DirZ < 0 ? -1 : 1;
            report.Pits.Add((pit.X[best], pit.Z[best], pit.H[best], pit.Tx[best] * sign, pit.Tz[best] * sign));
        }
        if (report.Pits.Count == 0) return;
        var side = Math.Abs(Across(Nearest(pit, report.Pits[0].X, report.Pits[0].Z)));
        var after = report.Pits.Count(p => (p.X - s.X) * s.DirX + (p.Z - s.Z) * s.DirZ > 0);
        report.Notes.Add($"the pits: {report.Pits.Count} waiting spots in the pit lane, from {PitFirst:0.#} cells before the start line, {PitStep:0.#} apart, " +
                         $"{side:0.#} cells to the side of the lap" + (after > 0 ? $" ({after} of them after the line: the lane is too short to hold them all before it)" : ""));
    }

    private static int Nearest(TrackRoad road, double x, double z)
    {
        var best = 0; var bd = double.MaxValue;
        for (var i = 0; i < road.Count; i++) { var d = Sq(road.X[i] - x) + Sq(road.Z[i] - z); if (d < bd) { bd = d; best = i; } }
        return best;
    }

    // Two parts of a raised road this far apart in height are different levels: a line across one is not crossed on the other (the
    // engine counts a line within 1200 of its height, RACEMOD.CPP RACE_LINE_REACH).
    private const double RaisedLevelApart = 2400;

    // A sprint's finish line (RaceTrackPlan.Finish): across the road at point k, a cell past its rail or verge either side, the way the
    // route runs there, at the road's height. Its checkpoints are a lap's, one in each corner (PlaceCheckpoints): the finish counts once the
    // car has crossed them all.
    private static void FinishLine(TrackRoad r, int k, RaceTrackOptions o, RaceTrackReport report)
    {
        double x = r.X[k], z = r.Z[k], dx = r.Tx[k], dz = r.Tz[k];
        var half = (r.Raised is { } up && up[k] ? r.RaisedHalfs?[k] ?? o.RaisedHalfWidth : r.VergeHalf) + 1;
        double nx = -dz, nz = dx;
        report.FinishLine = (x - nx * half, z - nz * half, x + nx * half, z + nz * half, dx, dz);
        report.FinishLineHeight = r.H[k];
        report.Notes.Add($"a sprint: the finish line at cell ({x:0.0}, {z:0.0}), height {r.H[k]:0}, {r.S[k] - (report.StartLine.Count > 0 ? r.S[Nearest(r, report.StartLine[0].X, report.StartLine[0].Z)] : 0):0} cells from the start line");
    }

    // (`finish`: a sprint's finish line's point -- the route open, from the start line to it, driven once -- else -1; `planPoint`: the
    // road's point of a plan's point; `own`: the plan's added lines only, RaceTrackPlan.OwnCheckpoints; `every`: RaceTrackPlan.CheckpointEvery)
    private static void PlaceCheckpoints(List<TrackRoad> roads, RaceTrackReport report, RaceTrackOptions o, bool planned = false,
        IReadOnlyList<CheckpointTweak>? tweaks = null, double originX = 0, double originZ = 0, int finish = -1, Func<int, int>? planPoint = null,
        bool own = false, double every = 0)
    {
        if (report.StartLine.Count == 0) return;
        var r = roads[0]; var n = r.Count;
        var i0 = Nearest(r, report.StartLine[0].X, report.StartLine[0].Z); var s0 = r.S[i0];
        // (how far along from the start line: round a lap from it; on an open road straight on, behind it below 0)
        double Ahead(int k) { var d = r.S[k] - s0; return d < 0 && r.Closed ? d + r.Length : d; }
        var avoid = new List<(double From, double To)>();
        // (a stretch from `lo` to `hi` cells along the lap, either end past the start line wrapped round to the lap's other end)
        void Avoid(double lo, double hi)
        {
            avoid.Add((lo, hi));
            if (!r.Closed) return;
            if (lo < 0) avoid.Add((lo + r.Length, r.Length));
            if (hi > r.Length) avoid.Add((0, hi - r.Length));
        }
        if (!r.Closed)
        {
            // (a sprint: nothing behind the start line or just past it, nor just before the finish or past it -- Polar Island's, whose route
            // had no checkpoints at all till 2026-10-28, the user: "make sure each corner has one please, as a user has found a massive
            // track shortcut")
            avoid.Add((double.MinValue, 6));
            avoid.Add((finish >= 0 ? Ahead(finish) - 6 : r.Length, double.MaxValue));
        }
        else if (roads.Count > 1)
        {
            var pit = roads[1];
            var a = Ahead(Nearest(r, pit.X[0], pit.Z[0])); var b = Ahead(Nearest(r, pit.X[pit.Count - 1], pit.Z[pit.Count - 1]));
            var (from, to) = a > r.Length / 2 ? (a, b) : (b, a);          // the pit lane runs through the start line: from before it to after it
            avoid.Add((from - 6, r.Length)); avoid.Add((0, to + 6));
        }
        else
        {
            avoid.Add((r.Length - 10, r.Length));
            // (and just past the start line: a line there is crossed in the frame the car crosses the start line, which begins the lap
            // after the checkpoints are counted -- Wannies Island's checkpoint 1, at the bend through its start line, never taken)
            avoid.Add((0, 6));
        }
        // (every line has its height, so near a bridge's crossing the road over it and the road under it each have their own lines; only a
        // level crossing, where both roads are at one height, keeps them away)
        var crossingClear = !planned && o.Crossing == CrossingStyle.Level ? 45 : 8;
        // (a jump: a line there would be crossed in the air -- out of its height's reach -- or not at all by a car that missed the jump; 20
        // cells either side of the flight, or 4 on a short lap with several jumps, where 20 would leave no room for any line. Where its
        // flight is along the lap: the point nearest the flight's middle may be the other road's, where the lap crosses itself under it.)
        var jumps = report.Jumps;
        var jumpClear = jumps.Sum(j => j.FlightCells + 40) > r.Length / 2 ? 4 : 20;
        foreach (var jump in jumps)
        {
            var j = (r.Closed ? ((jump.S0 - s0) % r.Length + r.Length) % r.Length : jump.S0 - s0) + jump.FlightCells / 2;
            Avoid(j - jump.FlightCells / 2 - jumpClear, j + jump.FlightCells / 2 + jumpClear);
        }
        // (not on the stretch of the lap a branch of the raised road goes round -- Wannies Island's shortcut: a car taking it doesn't cross it)
        // (and a branch that runs past the start line -- Wannies Island's pit lane: the stretch round the line)
        foreach (var bp in report.BranchPlans.Where(bp => bp.To >= 0))
        {
            double a = Ahead(bp.From) - 4, b = Ahead(bp.To) + 4;
            if (Ahead(bp.From) > Ahead(bp.To)) { avoid.Add((a, r.Length)); avoid.Add((0, b)); }
            else Avoid(a, b);
        }
        // (nor on the stretch a shortcut skips -- the Temple of Bú's hidden passage: a car through it doesn't cross it)
        foreach (var (from, to) in report.Shortcuts)
        {
            double a = Ahead(from) - 4, b = Ahead(to) + 4;
            if (Ahead(from) > Ahead(to)) { avoid.Add((a, r.Length)); avoid.Add((0, b)); }
            else Avoid(a, b);
        }
        // (the roulette wheel's way round its bowl: the cars drive it freely, not along the line -- a line there would be missed)
        if (r.Bare is { } bare)
            for (var k = 0; k < r.Count; k++)
                if (bare[k]) { var a = Ahead(k); avoid.Add((a - 3, a + 3)); }
        // (a carried jump: the car is in the air from its ramp's foot to its landing hill's)
        foreach (var arc in report.ArcJumps)
        {
            var a = Ahead(arc.Foot);
            Avoid(a - 6, a + ((arc.S1 - arc.S0) % r.Length + r.Length) % r.Length + 6);
        }
        // (a loop: the car is in the air round its ring, a radius either side of its foot, and lines' heights don't reach it there)
        foreach (var l in report.Loops)
        {
            var a = Ahead(l.Point);
            // (and a road that steps sideways under the ring: to a radius past the step's far side)
            var b = l.Out >= 0 ? a + ((Ahead(l.Out) - a) % r.Length + r.Length) % r.Length : a;
            Avoid(a - l.Radius - 6, b + l.Radius + 6);
        }
        foreach (var c in FindCrossings(r, o))
        {
            // (where both roads leap over the crossing -- the lava lake's -- the jumps keep the lines off it)
            if (jumps.Any(j => OnFlight(r, j, c.I)) && jumps.Any(j => OnFlight(r, j, c.J))) continue;
            foreach (var k in new[] { c.I, c.J }) avoid.Add((Ahead(k) - crossingClear, Ahead(k) + crossingClear));
        }
        bool Clear(int k) { var a = Ahead(k); return !avoid.Any(v => a >= v.From && a <= v.To); }
        bool InsideCube(double x, double z) { var fx = x - Math.Floor(x / 64) * 64; var fz = z - Math.Floor(z / 64) * 64; return fx >= 2 && fx <= 62 && fz >= 2 && fz <= 62; }
        // the corners: the road's bend, smoothed over 3 cells either way; runs of it tighter than CornerRadius one way, from a straight point
        var w = Math.Max(1, (int)Math.Round(3 / o.Spacing));
        var bend = new double[n];
        for (var k = 0; k < n; k++) { double sum = 0; for (var m = -w; m <= w; m++) sum += r.Kappa[At(r, k + m)]; bend[k] = sum / (2 * w + 1); }
        var startAt = r.Closed ? Enumerable.Range(0, n).FirstOrDefault(k => Math.Abs(bend[k]) < 1 / CornerRadius) : 0;
        var runs = new List<(int From, int Count, int Sign)>();
        for (var j = 0; j < n; j++)
        {
            var k = (startAt + j) % n;
            var sign = Math.Abs(bend[k]) >= 1 / CornerRadius ? Math.Sign(bend[k]) : 0;
            if (sign == 0) continue;
            if (runs.Count > 0 && runs[^1].Sign == sign && j - (runs[^1].From + runs[^1].Count) <= CornerJoin / o.Spacing)
                runs[^1] = (runs[^1].From, j - runs[^1].From + 1, sign);
            else runs.Add((j, 1, sign));
        }
        // each corner's middle -- where it has turned half of its whole turn -- or the middles of its half-circles
        var targets = new List<(int Point, int From, int Count)>();
        foreach (var (from, count, _) in runs)
        {
            var turn = Enumerable.Range(from, count).Sum(j => Math.Abs(r.Kappa[(startAt + j) % n]) * o.Spacing);
            if (turn < CornerTurn) continue;
            var pieces = Math.Max(1, (int)Math.Round(turn / Math.PI));
            for (var q = 0; q < pieces; q++)
            {
                double want = turn * (q + 0.5) / pieces, sum = 0;
                var j = from;
                for (; j < from + count - 1; j++) { sum += Math.Abs(r.Kappa[(startAt + j) % n]) * o.Spacing; if (sum >= want) break; }
                targets.Add(((startAt + j) % n, from, count));
            }
        }
        // the road's edge at a point: its curbs, or a raised road's rail
        double Edge(int k) => r.HalfAt(k, o);
        // ... and on a side where a floor beside the road reaches further -- the cars drive off the road onto it (RaceTrackPlan.RaisedFloors):
        // that floor's edge (the driver's left, way -1, the floor's -Across end)
        double SideEdge(int k, int way) => r.FloorLo is { } fl && r.FloorHi is { } fh && fh[k] > fl[k] + 1e-6 ? Math.Max(Edge(k), way < 0 ? -fl[k] : fh[k]) : Edge(k);
        // A line across the road at point k: how far each side reaches from its middle (the driver's left, -Across, and right), and whether
        // that is far enough -- CheckpointPastEdge past the road's edge (and a floor beside it), whatever stops it.
        (double Left, bool LeftEnough, double Right, bool RightEnough, int Inside) LineAt(int k)
        {
            var x = r.X[k]; var z = r.Z[k]; var nx = -r.Tz[k]; var nz = r.Tx[k];
            var full = Edge(k) + CheckpointPastEdge;
            // (the corner's inside -- the side the road turns to, its point a few cells on -- reaching CheckpointInsidePastEdge past the
            // edge where nothing stops it: a car cutting the corner goes round the line's inner end. The user, 2026-10-14: "CITABAU.ILE
            // check point three needs extending to the left" -- the town circuit's left-hand bend north of the shop, the square on its
            // inside drivable. Only as far as that side reaches; the line is placed as before when it is stopped short of it)
            var ahead = At(r, k + (int)Math.Round(5 / o.Spacing));
            var inside = (r.X[ahead] - x) * nx + (r.Z[ahead] - z) * nz > 0 ? 1 : -1;
            // (what stops a side short: 0 nothing, 2 another part of the lap at its height -- the road coming back round a hairpin,
            // another running alongside -- by that part's verge. Not the cube's edge since 2026-10-29: the engine sees a line from the cube
            // beside its own too -- RACEMOD.CPP CrossLineIn -- and a line by a cube's edge ran short of a car's width past the road's)
            int Stop(double t)
            {
                var px = x + nx * t; var pz = z + nz * t;
                var own = r.VergeHalf + 3;
                for (var m = 0; m < n; m += 2)
                {
                    var sep = Math.Abs(r.S[m] - r.S[k]); if (r.Closed) sep = Math.Min(sep, r.Length - sep);
                    // (another level -- a bridge over the line's place, a raised road's helix -- doesn't count: the line has its height)
                    if (sep <= own || Math.Abs(r.H[m] - r.H[k]) > RaisedLevelApart) continue;
                    if (Sq(r.X[m] - px) + Sq(r.Z[m] - pz) < Sq(r.VergeHalf)) return 2;
                }
                return 0;
            }
            (double Reach, bool Enough) Side(int way)
            {
                var reach = 0.0; var stop = 0;
                // (across a floor beside the road, to its edge and half a cell past it)
                var floor = SideEdge(k, way) > Edge(k) ? SideEdge(k, way) + 0.5 : 0;
                var most = Math.Max(way == inside ? Edge(k) + CheckpointInsidePastEdge : full, floor);
                // (in half cells, the last step to `most` itself: an edge 3.2 from the middle is reached to 5.7, not 5.5)
                for (var t = 0.5; ; t += 0.5)
                {
                    if (t > most) t = most;
                    stop = Stop(way * t);
                    if (stop != 0) break;
                    reach = t;
                    if (t >= most) break;
                }
                return (reach, reach >= Math.Max(full, floor) - 1e-6);
            }
            var (left, leftEnough) = Side(-1); var (right, rightEnough) = Side(1);
            return (left, leftEnough, right, rightEnough, inside);
        }
        var placed = new List<(int Point, double Left, double Right)>();
        // A line at the first of `places` it fits -- inside a cube, clear of the lines already placed, reaching CheckpointPastEdge past the
        // road's edge on both sides -- else, with `warn`, at the one it comes nearest at and a warning (a corner with no line was the
        // shortcut nobody saw); 1 placed, 0 none, -1 a line already there (`stopAtPlaced`: the first place clear of the cubes' edges near one)
        int Place(IEnumerable<int> places, string? warn, bool stopAtPlaced)
        {
            (int Point, double Left, double Right, double Short)? nearest = null;
            foreach (var k in places)
            {
                if (!InsideCube(r.X[k], r.Z[k])) continue;
                if (placed.Any(p => Math.Abs(Ahead(p.Point) - Ahead(k)) < 6)) { if (stopAtPlaced) return -1; continue; }
                var (left, leftEnough, right, rightEnough, _) = LineAt(k);
                if (leftEnough && rightEnough) { placed.Add((k, left, right)); return 1; }
                var shortBy = CheckpointPastEdge - Math.Min(left - SideEdge(k, -1), right - SideEdge(k, 1));
                if (nearest is null || shortBy < nearest.Value.Short) nearest = (k, left, right, shortBy);
            }
            if (warn is null || nearest is not { } best) return 0;
            placed.Add((best.Point, best.Left, best.Right));
            report.Notes.Add($"WARNING: {warn} at cell ({r.X[best.Point]:0.0}, {r.Z[best.Point]:0.0}) has no place a checkpoint reaches {CheckpointPastEdge:0.#} cells " +
                             $"past the road's edge on both sides: its line is {best.Short:0.0} short (another part of the lap or the cube's edge in the way)");
            return 1;
        }
        foreach (var (point, from, count) in own ? Enumerable.Empty<(int, int, int)>() : targets.OrderBy(t => Ahead(t.Point)))
        {
            if (placed.Count >= MaxCheckpoints) break;
            // the corner's middle, or the nearest place in the corner a line will do (clear of the pits, the jumps, the crossings and the
            // cubes' edges, and reaching past the road's edge on both sides) -- else within CornerWiden cells of the corner's ends
            var inCorner = Enumerable.Range(from, count).Select(j => (startAt + j) % n).Where(Clear).OrderBy(k => Math.Abs(r.S[k] - r.S[point])).ToList();
            if (Place(inCorner, null, true) != 0) continue;
            var widen = (int)Math.Round(CornerWiden / o.Spacing);
            var round = Enumerable.Range(from - widen, count + 2 * widen).Where(j => r.Closed || (startAt + j >= 0 && startAt + j < n))
                .Select(j => ((startAt + j) % n + n) % n).Where(Clear).OrderBy(k => Math.Abs(r.S[k] - r.S[point])).ToList();
            Place(round, "the corner", false);
        }
        // where the corners' lines are further apart than `every` cells (and from the start line to the first, the last to the finish or the
        // start line again): lines between them, evenly -- at the nearest place to each a line will do, within a quarter of `every`
        if (every > 0 && !own)
        {
            var end = r.Closed ? r.Length : finish >= 0 ? Ahead(finish) : r.Length;
            var stops = placed.Select(p => Ahead(p.Point)).Append(0).Append(end).OrderBy(a => a).ToList();
            for (var q = 0; q + 1 < stops.Count && placed.Count < MaxCheckpoints; q++)
            {
                double a = stops[q], b = stops[q + 1];
                var pieces = (int)Math.Ceiling((b - a) / every);
                for (var m = 1; m < pieces && placed.Count < MaxCheckpoints; m++)
                {
                    var want = a + (b - a) * m / pieces;
                    Place(Enumerable.Range(0, n).Where(k => Math.Abs(Ahead(k) - want) <= every / 4 && Clear(k)).OrderBy(k => Math.Abs(Ahead(k) - want)), "the stretch", false);
                }
            }
        }
        // the plan's own adjustments (RaceTrackPlan.CheckpointTweaks): a line moved to another place round its corner -- reaching across the
        // road there at least, however near another part of the lap is -- a side reaching further, or a line of its own added; the
        // numbers the builder's, before any is added
        var tweaked = new List<string>();
        (double X, double Z) Middle((int Point, double Left, double Right) p)
        {
            double nx = -r.Tz[p.Point], nz = r.Tx[p.Point];
            return (r.X[p.Point] + nx * (p.Right - p.Left) / 2, r.Z[p.Point] + nz * (p.Right - p.Left) / 2);
        }
        (int Point, double Left, double Right) Across(int k, CheckpointTweak tw)
        {
            var line = LineAt(k);
            return Least((k, Math.Max(line.Left, Edge(k)) + tw.Left, Math.Max(line.Right, Edge(k)) + tw.Right), line);
        }
        // (a plan's line no shorter than CheckpointPastEdge past the edge, as far as nothing stops it -- the palace's loop tops' lines, cut to
        // their rails, 2026-10-28)
        (int Point, double Left, double Right) Least((int Point, double Left, double Right) p,
            (double Left, bool LeftEnough, double Right, bool RightEnough, int Inside) line) =>
            (p.Point, Math.Max(p.Left, Math.Min(line.Left, Edge(p.Point) + CheckpointPastEdge)), Math.Max(p.Right, Math.Min(line.Right, Edge(p.Point) + CheckpointPastEdge)));
        var built = placed.ToList();
        var added = new List<(int Point, double Left, double Right)>();
        foreach (var tw in tweaks ?? Array.Empty<CheckpointTweak>())
        {
            if (tw.Add)
            {
                var k = tw.Point is { } pp && planPoint is not null ? planPoint(pp)
                      : tw.At is { Length: >= 2 } where ? Nearest(r, where[0] + originX, where[1] + originZ) : -1;
                if (k < 0) { report.Notes.Add("WARNING: the plan adds a checkpoint without a place (At or Point)"); continue; }
                added.Add(Across(k, tw));
                tweaked.Add($"a checkpoint added at cell ({r.X[added[^1].Point]:0.0}, {r.Z[added[^1].Point]:0.0})");
                continue;
            }
            var c = -1;
            if (tw.Near is { Length: >= 2 } near)
            {
                var best = 12.0;
                for (var q = 0; q < built.Count; q++)
                {
                    var (mx, mz) = Middle(built[q]);
                    var d = Math.Sqrt(Sq(mx - (near[0] + originX)) + Sq(mz - (near[1] + originZ)));
                    if (d < best) { best = d; c = q; }
                }
            }
            else if (tw.Number >= 1 && tw.Number <= built.Count) c = tw.Number - 1;
            if (c < 0) { report.Notes.Add($"WARNING: the plan's adjustment of checkpoint {tw.Number} found no checkpoint there"); continue; }
            if (tw.Number > 0 && tw.Number != c + 1) report.Notes.Add($"WARNING: the plan's adjustment of checkpoint {tw.Number} is checkpoint {c + 1}'s now");
            var at = placed.IndexOf(built[c]);
            placed[at] = tw.At is { Length: >= 2 } there ? Across(Nearest(r, there[0] + originX, there[1] + originZ), tw)
                                                         : Least((built[c].Point, built[c].Left + tw.Left, built[c].Right + tw.Right), LineAt(built[c].Point));
            built[c] = placed[at];
            tweaked.Add($"checkpoint {c + 1} at cell ({r.X[placed[at].Point]:0.0}, {r.Z[placed[at].Point]:0.0}), {placed[at].Left:0.#} cells left of the road's middle and {placed[at].Right:0.#} right");
        }
        // (a line the plan adds takes the place of the builder's within 6 cells of it: Island CX's, where a corner's nearest had come too)
        placed.RemoveAll(p => added.Any(q => Math.Abs(Ahead(q.Point) - Ahead(p.Point)) < 6));
        placed.AddRange(added);
        placed = placed.OrderBy(p => Ahead(p.Point)).ToList();
        foreach (var (k, left, right) in placed)
        {
            double x = r.X[k], z = r.Z[k], nx = -r.Tz[k], nz = r.Tx[k];
            report.Checkpoints.Add((x - nx * left, z - nz * left, x + nx * right, z + nz * right, r.Tx[k], r.Tz[k]));
            report.CheckpointHeights.Add(r.H[k]);
        }
        if (tweaked.Count > 0) report.Notes.Add("checkpoints adjusted by the plan: " + string.Join("; ", tweaked));
        if (Environment.GetEnvironmentVariable("RT_CPDEBUG") == "1")
            for (var q = 0; q < placed.Count; q++)
                Console.WriteLine($"CP {q + 1} at point {placed[q].Point} ({r.X[placed[q].Point]:0.0}, {r.Z[placed[q].Point]:0.0}) left {placed[q].Left:0.0} right {placed[q].Right:0.0} inside {(LineAt(placed[q].Point).Inside < 0 ? "left" : "right")} edge {Edge(placed[q].Point):0.0}");
        report.Notes.Add(own ? $"{report.Checkpoints.Count} checkpoints, the plan's own (a lap counts once the car has crossed them all, in order)"
            : $"{report.Checkpoints.Count} checkpoints round the lap, in the middle of {targets.Count} corners{(every > 0 ? $" and no more than {every:0} cells apart" : "")} (a lap counts once the car has crossed them all, in order)");
    }

    // An opponent's racing line (the race-track mode drives a car along it): a point a cell apart round the lap from the start line, placed
    // across the road where the car is quickest -- wide into a bend, clipping its inside, wide out of it -- with each point kept within
    // `Reach` cells of the middle of the road (the car's middle; its wheels then just reach the curb): first smoothed (each point moved to
    // the middle of its neighbours over windows from 30 cells down to 2, then back within the road), then a local search for the lap time
    // itself. On the inside of a bend a point stays far enough from the bend's centre that the line keeps a radius of `LineTightest` cells
    // at least (the lap's tightest bends are 2.6 cells round the middle of the road, less than `Reach`: the line would fold there). Each
    // opponent leans a little to its own side (`Side`, a weak pull), so the two lines don't lie on each other. With the ground's height
    // there (the deck on the bridge, the flight's arc over the jump), the line's bend radius at each point (the circle through the points
    // three cells either side), and speeds for a reference car, the race car setup's: as fast as its steering takes each bend (the buggy
    // turns at a fixed rate, so a bend of radius R is taken at up to that rate times R) and its top gear, braking and pulling away as hard
    // as it can. The engine plans the speeds again from the player's own car (RACEMOD.CPP PlanSpeeds).
    // Side: the side of the road it leans to (cells); Grid: how many cells behind the start line it started before there was a grid (an
    // old engine's opponent_grid); Top and Grip: its character, its top speed and pull, and its cornering, as shares of the player's car's
    // (the engine file passes them on, RaceCarEngineFile).
    internal sealed record RacingLine(double Side, double Grid, double Top, double Grip);
    internal static readonly RacingLine RacerLine = new(-2.5, 4, 1.0, 1.0);
    // Baldino's rocket car: a little quicker on the straights, a good deal slower in the bends
    internal static readonly RacingLine BaldinoLine = new(2.5, RaceTrackScenes.BaldinoGridBack, 1.02, 0.92);
    // the motorbike: a little slower on the straights, quicker through the bends, down the middle of the road
    internal static readonly RacingLine BikerLine = new(0, RaceTrackScenes.BikerGridBack, 0.97, 1.06);
    private const double Reach = 3.2, SideLean = 0.02, LineTightest = 1.2;
    // (a car passing keeps its middle this far from the road's edge: half the car's 2.5 cells and a little)
    private const double LaneEdge = 1.45;
    // round a loop whose road steps sideways under its ring: the line held on the road's middle (its ring's lane) this many cells into
    // the ring and out of it, and no bend counted this near the step (cells)
    private const double StepLaneHold = 8, StepNear = 4;
    private static readonly int[] SmoothWindows = { 30, 15, 8, 4, 2 };
    private const int SmoothRounds = 100, SearchSpacing = 4;
    private static readonly double[] SearchSteps = { 1, 0.5, 0.25, 0.1 };
    // the reference car (RaceCarSetup's "Race car"): top gear 34 km/h, steering 110 % (1126 of 4096 a second), acceleration 4000 and brakes
    // 15600 units a second squared, gears topping out at 11, 16, 22, 28 and 34 km/h
    private static readonly double[] ReferenceGears = { 1564, 2276, 3129, 3982, 4836 };
    private const double ReferenceTurn = 1126 * 2 * Math.PI / 4096, ReferenceAccel = 4000, ReferenceBrake = 15600, ReferenceTop = 4836;
    // the engine's gravity on a rollercoaster of a lap (RACEMOD.H RACE_GRAVITY, RACE_OVERSPEED_DRAG, RACE_CLIMB)
    private const double EngineGravity = 5000, EngineOverspeedDrag = 0.5, EngineBankSteer = 2.2, EngineClimb = 0.6;
    // how far inside a raised road's edge its rail keeps a car's middle, cells (RACEMOD.CPP RAISED_INSET, 640 units)
    private const double RailInset = 1.25, RailMargin = 0.6, NarrowMargin = 0.15;

    // (how far a racing line keeps from a stripe beside the pit lane: a car's half width and some)
    private const double StripeClear = 1.6;

    private static void PlanRacePath(TrackRoad r, RaceTrackReport report, RaceTrackOptions o, RacingLine line,
        List<(double X, double Z, double Y, double Speed, double Radius)> result, string name)
    {
        if (report.StartLine.Count == 0) return;
        var i0 = Nearest(r, report.StartLine[0].X, report.StartLine[0].Z);
        // (a sprint's line runs from the start line to the route's end, and its ends are its own: W holds an index there instead of
        // going round)
        var open = !r.Closed;
        var count = open ? (r.Count - 1 - i0) / 2 + 1 : r.Count / 2;
        int W(int m) => open ? Math.Clamp(m, 0, count - 1) : ((m % count) + count) % count;
        var cx = new double[count]; var cz = new double[count]; var nx = new double[count]; var nz = new double[count]; var at = new int[count];
        for (var m = 0; m < count; m++)
        {
            var k = (i0 + 2 * m) % r.Count;
            at[m] = k; cx[m] = r.X[k]; cz[m] = r.Z[k]; nx[m] = -r.Tz[k]; nz[m] = r.Tx[k];
        }
        // how far across the road each point may go: `Reach` either way, less on the inside of a bend (the middle of the road's own turn,
        // measured over two cells either side, the sharpest of the five: its centre is on the side the road turns to)
        var lo = new double[count]; var hi = new double[count];
        var reach = Math.Min(Reach, r.AsphaltHalf - 0.3);
        // (on a rollercoaster of a lap the road's rail slows a car it holds, and it holds a car's middle RailInset from the road's edge:
        // the line keeps RailMargin inside that)
        if (report.Gravity is > 0) reach = Math.Min(reach, o.RaisedHalfWidth - RailInset - RailMargin);
        // (where a raised road is narrower than the island's own -- a tunnel's, the roulette wheel's lane, 2026-10-09 -- within the rail
        // there: the line had run outside Otringal's wheel's lane, over the bowl's floor inside it, and the test pilot drove into its wall)
        // (or narrower than the widths the plan gives the line, LineHalfs: Island CX's line kept within its road's old widths)
        double ReachAt(int k) => r.Raised is { } upAt && upAt[k] && (r.LineHalfs ?? r.RaisedHalfs) is { } halfsAt && k < halfsAt.Length && halfsAt[k] < o.RaisedHalfWidth
            ? Math.Max(0, Math.Min(reach, halfsAt[k] - RailInset - NarrowMargin)) : reach;
        double Turn(int m)
        {
            int a = W(m - 1), b = W(m + 1);
            double ax = cx[m] - cx[a], az = cz[m] - cz[a], bx = cx[b] - cx[m], bz = cz[b] - cz[m];
            var angle = Math.Atan2(ax * bz - az * bx, ax * bx + az * bz);
            return angle / Math.Max(1e-6, (Math.Sqrt(ax * ax + az * az) + Math.Sqrt(bx * bx + bz * bz)) / 2);
        }
        var turns = Enumerable.Range(0, count).Select(Turn).ToArray();
        for (var m = 0; m < count; m++)
        {
            var sharpest = Enumerable.Range(-2, 5).Select(d => turns[W(m + d)]).MaxBy(Math.Abs);
            var reachM = ReachAt(at[m]);
            var inside = Math.Abs(sharpest) < 1e-6 ? reachM : Math.Clamp(1 / Math.Abs(sharpest) - LineTightest, 0, reachM);
            // (the normal (-Tz, Tx) is the way the road runs turned a quarter turn the way a positive turn goes, so a positive turn has its
            // centre on the normal's side)
            lo[m] = sharpest > 0 ? -reachM : -inside;
            hi[m] = sharpest > 0 ? inside : reachM;
            // (beside a stripe -- the Emerald Moon's pit lane -- no further than a car's width from it, on the road's side of it)
            if (r.Stripe is { } st && (st.From <= st.To ? at[m] >= st.From - 12 && at[m] <= st.To + 12 : at[m] >= st.From - 12 || at[m] <= st.To + 12))
            {
                if (st.Offset > 0) hi[m] = Math.Min(hi[m], st.Offset - StripeClear); else lo[m] = Math.Max(lo[m], st.Offset + StripeClear);
                if (lo[m] > hi[m]) lo[m] = hi[m];
            }
        }
        // the offsets across the road, from the middle of the road. (None is held: the race-track mode lines the cars up on grid spots in
        // the qualifying's order and moves each from its spot onto its line over its first cells.)
        var off = new double[count]; var held = new bool[count];
        // the points over a jump's flight: no bend there (the car is in the air, on the flight's arc). Those of the stretch of the lap the
        // flight is over, from 2 cells before it to 2 after -- not the other road where the lap crosses itself under a jump, which a car
        // drives on.
        var flight = new bool[count]; var flown = new JumpInfo?[count];
        for (var m = 0; m < count; m++)
            if (report.Jumps.FirstOrDefault(j => OnFlight(r, j, at[m], 2)) is { } over) { flight[m] = true; flown[m] = over; }
        // round a loop whose road steps sideways under its ring (LoopInfo.Out): the line on the road's middle, its ring's lane, for
        // StepLaneHold cells into it and out of it, and no bend at the step (the car goes round the ring and comes down in the other lane).
        // stepIn: the loop whose step the point is on or just short of (StepNear cells), -1 none; stepOut: just past.
        var stepped = report.Loops.Where(l => l.Out >= 0).ToList();
        var straight = new bool[count]; var stepOn = Enumerable.Repeat(-1, count).ToArray();
        double Fwd(int from, int to) { var d = r.S[to] - r.S[from]; return r.Closed ? (d % r.Length + r.Length) % r.Length : d; }
        for (var q = 0; q < stepped.Count; q++)
        {
            var l = stepped[q];
            var span = Fwd(l.Point, l.Out);
            for (var m = 0; m < count; m++)
            {
                // (how far short of the way in's last point, and past the way out's first)
                var pos = Fwd(l.Point, at[m]);
                double into, past;
                if (pos >= 0 && pos <= span) { into = 0; past = 0; }
                else if (r.Closed) { into = r.Length - pos; past = pos - span; }
                else if (pos < 0) { into = -pos; past = double.MaxValue; }
                else { into = double.MaxValue; past = pos - span; }
                if (into <= StepLaneHold || past <= StepLaneHold) { lo[m] = 0; hi[m] = 0; }
                if (into <= StepNear || past <= StepNear) { straight[m] = true; stepOn[m] = q; }
            }
        }

        // (the room it is planned in, for the race-track mode's passing -- none over a jump's flight -- once: the user, 2026-10-29, "Let's
        // see if we can implement more dynamic driving for our opponents with basic over taking logic")
        if (report.Lanes.Count == 0)
            for (var m = 0; m < count; m++)
            {
                var k = at[m];
                var bank = r.Bridge[k] || r.Deck[k] ? 0 : Math.Clamp(-r.Kappa[k] * o.BankGain, -o.MaxBank, o.MaxBank);
                if (r.Raised is { } up && up[k] && r.RoadBank is { } rb) bank = rb[k] * 512;
                // (the road's own width, not the room the line is planned in: Reach is how far a racing line wanders, and on the narrower decks it left a car less room
                // than a pass takes on every point of the lap, Celebration 1's 1.9 cells; the inside of a bend, a stripe and a loop's step stay as they are)
                var roadHalf = r.Raised is { } upHere && upHere[k]
                    ? (r.LineHalfs ?? r.RaisedHalfs) is { } halfsHere && k < halfsHere.Length ? halfsHere[k] : o.RaisedHalfWidth
                    : r.AsphaltHalf;
                var room = Math.Max(ReachAt(k), roadHalf - LaneEdge);
                double l = flight[m] ? 0 : lo[m] == -ReachAt(k) ? -room : lo[m], h = flight[m] ? 0 : hi[m] == ReachAt(k) ? room : hi[m];
                report.Lanes.Add(new[] { (int)Math.Round(cx[m] * 512), (int)Math.Round(cz[m] * 512), (int)Math.Round(r.H[k]), (int)Math.Round(nx[m] * 1000),
                                         (int)Math.Round(nz[m] * 1000), (int)Math.Round(l * 512), (int)Math.Round(h * 512), (int)Math.Round(bank) });
            }

        // 1. smoothed, wide windows first: each point moved to the middle of the points `w` either side of it, then back within the road;
        //    a long bend's line is moved as a whole, which point-by-point curvature sweeps take tens of thousands of rounds to do
        var px = new double[count]; var pz = new double[count];
        var sumX = new double[3 * count + 1]; var sumZ = new double[3 * count + 1];
        foreach (var w in SmoothWindows)
            for (var round = 0; round < SmoothRounds; round++)
            {
                for (var m = 0; m < count; m++) { px[m] = cx[m] + nx[m] * off[m]; pz[m] = cz[m] + nz[m] * off[m]; }
                for (var i = 0; i < 3 * count; i++) { sumX[i + 1] = sumX[i] + px[W(i - count)]; sumZ[i + 1] = sumZ[i] + pz[W(i - count)]; }
                for (var m = 0; m < count; m++)
                {
                    if (held[m]) continue;
                    int from = count + m - w, to = count + m + w + 1;
                    var ax = (sumX[to] - sumX[from]) / (2 * w + 1); var az = (sumZ[to] - sumZ[from]) / (2 * w + 1);
                    var across = (ax - cx[m]) * nx[m] + (az - cz[m]) * nz[m];
                    off[m] = Math.Clamp((across + SideLean * line.Side) / (1 + SideLean), lo[m], hi[m]);
                }
            }

        // (gravity, RaceTrackPlan.Gravity: a raised road's slopes pull at the car, as the engine has it -- RACEMOD.CPP PlanSpeeds, BUGGY.CPP
        // RaceSpeedOnSlope: the slope's pull at each point, and the share of its top speed the engine holds up a climb)
        var gravity = report.Gravity is { } g and > 0 ? g : 0;
        var slopePull = new double[count]; var share = new double[count];
        for (var m = 0; m < count; m++)
        {
            int a = at[m], b = at[W(m + 1)];
            var run = Math.Sqrt(Sq(r.X[b] - r.X[a]) + Sq(r.Z[b] - r.Z[a])) * 512;
            var slope = gravity > 0 && run > 1 ? (r.H[b] - r.H[a]) / run : 0;
            slopePull[m] = -gravity * EngineGravity * slope / Math.Sqrt(1 + slope * slope);
            share[m] = slope > 0 ? Math.Max(0.5, 1 - gravity * EngineClimb * slope) : 1;
        }
        // ... and a banked bend turns it: the car steers quicker by EngineBankSteer per unit of banking (BUGGY.CPP), so the bend counts
        // as one that much wider -- in the radii the engine plans the opponents' speeds from, too
        var bankTurn = new double[count];
        for (var m = 0; m < count; m++) bankTurn[m] = gravity > 0 && r.RoadBank is { } rb ? 1 + EngineBankSteer * Math.Abs(rb[at[m]]) : 1;

        // the lap time of a line (offsets across the road) for this opponent's car, and its speeds and bend radii
        var timer = new LapTimer { count = count, open = open, cx = cx, cz = cz, nx = nx, nz = nz, bankTurn = bankTurn, slopePull = slopePull, share = share,
                                   flight = flight, straight = straight, gravity = gravity, Grip = line.Grip, Top = line.Top };

        // 2. then a local search for the lap time itself: the line held at points every few cells (straight between them), each moved in
        //    and out by a step, a move kept when the lap is quicker, with smaller steps as it settles
        off = Quickest(timer, off, held, lo, hi, line.Side);

        var speeds = new double[count]; var radius = new double[count];
        var lap = timer.Time(off, speeds, radius);
        var footed = new bool[stepped.Count];
        for (var m = 0; m < count; m++)
        {
            var k = at[m];
            double x = cx[m] + nx[m] * off[m], z = cz[m] + nz[m] * off[m];
            // (at a loop whose road steps sideways under its ring: not the step's points, nor the way in's past the ring's foot or the way
            // out's short of it -- in their place the way in's lane at the foot and the way out's there; the engine takes a car round the
            // ring from one and puts it down on the other, RACEMOD.CPP OpponentLoops)
            if (stepOn[m] is var q and >= 0)
            {
                var l = stepped[q];
                var along = (x - l.X) * l.DirX + (z - l.Z) * l.DirZ;
                var wayIn = Fwd(k, l.Point) <= StepNear;
                if (r.Jog?[k] == true || (wayIn ? along > 0 : along < 0))
                {
                    if (!footed[q])
                    {
                        footed[q] = true;
                        foreach (var side in new[] { -1.0, 1.0 })
                            result.Add((l.X - l.DirZ * side * l.Shift / 2, l.Z + l.DirX * side * l.Shift / 2, l.Y, speeds[m], 1e6));
                    }
                    continue;
                }
            }
            var bank = r.Bridge[k] || r.Deck[k] ? 0 : Math.Clamp(-r.Kappa[k] * o.BankGain, -o.MaxBank, o.MaxBank);
            // (a raised road's own banking is per unit across, the ground's per cell)
            if (r.Raised is { } up && up[k] && r.RoadBank is { } rb) bank = rb[k] * 512;
            var y = r.H[k] + bank * off[m];
            if (flown[m] is { } jump)
            {
                // over the jump: the flight's own arc
                var along = (x - jump.StartX) * jump.DirX + (z - jump.StartZ) * jump.DirZ;
                if (along >= 0 && along <= jump.FlightCells)
                    y = jump.Height + (jump.Drop > 0 ? RaceTrackJumpAnim.DropAt(along / jump.FlightCells, jump.Drop) : RaceTrackJumpAnim.Climb(jump.FlightScale, along));
            }
            result.Add((x, z, y, speeds[m], radius[m]));
        }
        report.Notes.Add($"{name}: {count} points, up to {off.Max(Math.Abs):0.0} cells from the middle of the road, bends down to {radius.Min() / 512:0.0} cells; " +
                         $"with the race car driven perfectly {speeds.Min() * 3.6 / 512:0}-{speeds.Max() * 3.6 / 512:0} km/h, a lap in {lap:0.0} s " +
                         $"(the middle of the road {timer.Time(new double[count]):0.0} s)");
    }

    // The lap time of a line (offsets across the road) for an opponent's car, and its speeds and bend radii: a track's sums for it, made
    // once (PlanRacePath). A thing of its own, with nothing in it but what the time depends on, so that the search for the quickest line
    // can be kept from one build to the next (Quickest, BuildMemo). Its working arrays are made once: every element written before it is read.
    private sealed class LapTimer
    {
        public required int count;
        public required bool open;
        public required double[] cx, cz, nx, nz, bankTurn, slopePull, share;
        public required bool[] flight, straight;
        public required double gravity, Grip, Top;
        [BuildMemo.Scratch] private double[]? lineX, lineZ, lineDs, lineV;
        private int W(int m) => open ? Math.Clamp(m, 0, count - 1) : ((m % count) + count) % count;

        public double Time(double[] offsets, double[]? speeds = null, double[]? bends = null)
        {
            var qx = lineX ??= new double[count]; var qz = lineZ ??= new double[count];
            for (var m = 0; m < count; m++) { qx[m] = cx[m] + nx[m] * offsets[m]; qz[m] = cz[m] + nz[m] * offsets[m]; }
            var v = speeds ?? (lineV ??= new double[count]); var ds = lineDs ??= new double[count];
            for (var m = 0; m < count; m++)
            {
                int a = W(m - 3), c = W(m + 3), next = W(m + 1);
                var bend = flight[m] || straight[m] ? 1e6 : BendRadius(qx[a], qz[a], qx[m], qz[m], qx[c], qz[c]);
                if (bankTurn[m] > 1) bend = Math.Min(1e6, bend * bankTurn[m]);
                if (bends is not null) bends[m] = bend;
                // (on a rollercoaster of a lap the car steers quicker the faster it goes over its top speed: a bend it can take at that
                // speed it can take at any)
                var steered = ReferenceTurn * Grip * bend;
                v[m] = Math.Max(400, gravity > 0 ? steered < ReferenceTop * Top ? steered : ReferenceTop * Top * 4 : Math.Min(ReferenceTop * Top, steered));
                ds[m] = Math.Sqrt(Sq(qx[next] - qx[m]) + Sq(qz[next] - qz[m])) * 512;
            }
            // braking before bends and pulling away after them, two rounds each way (the lap is a loop)
            // (a sprint's from its start to its end, once each way)
            var last = open ? count - 1 : count;
            for (var round = 0; round < 2 && gravity <= 0; round++)
            {
                for (var i = last - 1; i >= 0; i--) v[i] = Math.Min(v[i], Math.Sqrt(Sq(v[W(i + 1)]) + 2 * ReferenceBrake * ds[i]));
                for (var i = 0; i < last; i++) v[W(i + 1)] = Math.Min(v[W(i + 1)], Math.Sqrt(Sq(v[i]) + 2 * ReferenceAccel * Top * ReferencePull(v[i]) * ds[i]));
            }
            // ... on a rollercoaster of a lap, with the slopes: the engine up to its share of the top speed, the slope's pull, the drag on
            // speed over the top gear's; and the slope counted when braking
            var top = ReferenceTop * Top;
            for (var round = 0; round < 3 && gravity > 0; round++)
            {
                for (var i = 0; i < last; i++)
                {
                    var a = slopePull[i];
                    if (v[i] < top * share[i]) a += ReferenceAccel * Top * ReferencePull(v[i] / share[i]);
                    if (v[i] > top) a -= EngineOverspeedDrag * (v[i] - top);
                    var reach2 = Sq(v[i]) + 2 * a * ds[i];
                    if (a < 0 && v[i] >= top * share[i] && reach2 < Sq(top * share[i])) reach2 = Sq(top * share[i]);
                    v[W(i + 1)] = Math.Min(v[W(i + 1)], reach2 > 400.0 * 400.0 ? Math.Sqrt(reach2) : 400);
                }
                for (var i = last - 1; i >= 0; i--)
                    v[i] = Math.Min(v[i], Math.Sqrt(Sq(v[W(i + 1)]) + 2 * Math.Max(ReferenceBrake / 4, ReferenceBrake - slopePull[i]) * ds[i]));
            }
            var time = 0.0;
            for (var m = 0; m < count; m++) time += ds[m] / v[m];
            return time;
        }
    }

    // The quickest line the search finds from `off`, or `off` itself where it finds none quicker. Given only what the answer depends on
    // -- the timer's sums, the line to start from, where it is held and how far across it may go -- and kept from one build to the next
    // while those and this code stay the same (BuildMemo): the search times thousands of laps, 19 s of a build over all the tracks.
    private static double[] Quickest(LapTimer timer, double[] off, bool[] held, double[] lo, double[] hi, double side) =>
        BuildMemo.Run("racing line", () =>
        {
            var count = timer.count; var open = timer.open;
            var controls = Enumerable.Range(0, (count + SearchSpacing - 1) / SearchSpacing).Select(j => j * SearchSpacing).ToArray();
            double[] Expand(double[] c)
            {
                var o = new double[count];
                for (var j = 0; j < controls.Length; j++)
                {
                    int m0 = controls[j], m1 = j + 1 < controls.Length ? controls[j + 1] : count;
                    var c1 = j + 1 < controls.Length ? c[j + 1] : open ? c[j] : c[0];
                    for (var m = m0; m < m1; m++) o[m] = c[j] + (c1 - c[j]) * (m - m0) / (m1 - m0);
                }
                for (var m = 0; m < count; m++) o[m] = held[m] ? side : Math.Clamp(o[m], lo[m], hi[m]);
                return o;
            }
            var smoothed = timer.Time(off);
            var ctrl = controls.Select(m => off[m]).ToArray();
            var best = timer.Time(Expand(ctrl));
            foreach (var step in SearchSteps)
                for (var round = 0; round < 3; round++)
                {
                    var improved = false;
                    for (var j = 0; j < controls.Length; j++)
                    {
                        if (held[controls[j]]) continue;
                        foreach (var d in new[] { step, -step })
                        {
                            var saved = ctrl[j];
                            ctrl[j] = saved + d;
                            var t = timer.Time(Expand(ctrl));
                            if (t < best - 1e-4) { best = t; improved = true; break; }
                            ctrl[j] = saved;
                        }
                    }
                    if (!improved) break;
                }
            var searched = Expand(ctrl);
            return best < smoothed ? searched : off;
        });

    // A driver's line from the start through where the cars drive where they like, taken another way (RaceTrackPlan.OpenRoutes): its points
    // from its first to the one nearest the route's end replaced by the route's, a cell apart, at the floor's height there, each with its
    // bend's radius (the engine plans the driver's speeds from those).
    private static void RouteThrough(List<(double X, double Z, double Y, double Speed, double Radius)> line, double[][] route, RaceTrackPlan plan,
        RaceTrackReport report)
    {
        var pts = route.Where(p => p.Length >= 2).Select(p => (X: p[0] + plan.OriginCellX, Z: p[1] + plan.OriginCellZ)).ToList();
        if (pts.Count < 2 || line.Count < 4) return;
        // (where it meets the line again: the line's point nearest its end, in the line's first half)
        var join = Enumerable.Range(0, line.Count / 2).MinBy(i => Sq(line[i].X - pts[^1].X) + Sq(line[i].Z - pts[^1].Z));
        // (a cell apart along it)
        var dense = new List<(double X, double Z)> { pts[0] };
        for (var i = 1; i < pts.Count; i++)
        {
            double ax = pts[i - 1].X, az = pts[i - 1].Z, d = Math.Sqrt(Sq(pts[i].X - ax) + Sq(pts[i].Z - az));
            var n = Math.Max(1, (int)Math.Round(d));
            for (var s = 1; s <= n; s++) dense.Add((ax + (pts[i].X - ax) * s / n, az + (pts[i].Z - az) * s / n));
        }
        var y = line[join].Y;
        var speed = line.Take(join + 1).Max(p => p.Speed);
        var way = new List<(double X, double Z, double Y, double Speed, double Radius)>();
        for (var i = 0; i < dense.Count; i++)
        {
            int a = Math.Max(0, i - 3), c = Math.Min(dense.Count - 1, i + 3);
            var bend = a == i || c == i ? 1e6 : BendRadius(dense[a].X, dense[a].Z, dense[i].X, dense[i].Z, dense[c].X, dense[c].Z);
            way.Add((dense[i].X, dense[i].Z, y, speed, bend));
        }
        line.RemoveRange(0, join + 1);
        line.InsertRange(0, way);
        report.Notes.Add($"a line through by its own way: {way.Count} points, from ({pts[0].X:0.0}, {pts[0].Z:0.0}) to ({pts[^1].X:0.0}, {pts[^1].Z:0.0})");
    }

    private static double ReferencePull(double v)
    {
        var g = 0;
        while (g < ReferenceGears.Length - 1 && ReferenceGears[g] <= v) g++;
        return Math.Clamp(3800 / ReferenceGears[g], 0.25, 4);
    }

    // ---------------------------------------------------------------------------------------------------------------------
    // a raised road widened

    // (2026-10-04) A raised road too narrow to overtake on -- the Elevator Platform's, 6.5 cells rail to rail -- is widened to WidenedHalf
    // from its middle to its rail wherever there is room, point by point (its RaisedHalfs, as the Emerald Moon's plan gives its own): no
    // further than its bend lets its inside edge go (BendShare of the radius), clear by WidenedClear of every other part of the lap at a
    // height near its own (another level of a road that winds over itself, a road alongside -- half of the gap each) and of every decor
    // object its space would newly reach (no building the plan's road missed is cleared for a wider one), and over the ground. It keeps
    // the plan's width at the start line (its gantry) and over a jump's gap,
    // and changes width by WidenRate a cell along at the most, so it widens and narrows evenly.
    private const double WidenedHalf = 4.75, WidenedClear = 0.75, WidenRate = 0.2, BendShare = 0.8, WidenStartKeep = 10, WidenJumpKeep = 3, WidenLevel = 1800;

    private static void WidenRaised(IslandFile island, TrackRoad r, RaceTrackPlan plan, RaceTrackOptions o, RaceTrackReport report)
    {
        var n = r.Count; var up = r.Raised!; var plain = o.RaisedHalfWidth;
        if (plain >= WidenedHalf) return;
        var limit = new double[n];
        var why = new string[n];
        // (the road's own width where it comes down to the ground too: held to the plan's there, 8 cells of deck narrower than the verge and kerb running onto it left a
        // corner each side, and a car off the kerb went by the deck's end and wedged against its side, Polar's first bridge, the user, 2026-11-01)
        for (var i = 0; i < n; i++) limit[i] = WidenedHalf;
        void Limit(int i, double to, string reason) { if (to < limit[i] - 1e-9) { limit[i] = to; why[i] = reason; } }
        // the plan's width at its ends, its start line and its jumps
        var keepAt = new List<(double S, double Reach)>();
        if (plan.Start is { } start) keepAt.Add((r.S[PlanPoint(plan, r, start)], WidenStartKeep));
        foreach (var j in report.Jumps) keepAt.Add((j.S0 + j.FlightCells / 2, j.FlightCells / 2 + WidenJumpKeep));
        for (var i = 0; i < n; i++)
            foreach (var (s, reach) in keepAt)
            {
                var d = Math.Abs(r.S[i] - s); if (r.Closed) d = Math.Min(d, r.Length - d);
                if (d <= reach) { Limit(i, plain, "kept"); break; }
            }
        // the bend: the inside edge no further in than BendShare of its radius
        for (var i = 0; i < n; i++)
            if (Math.Abs(r.Kappa[i]) > 1e-6) Limit(i, Math.Max(plain, BendShare / Math.Abs(r.Kappa[i])), "bend");
        // the rest of the lap at a height near its own: each side gets half of the gap between them
        for (var i = 0; i < n; i++)
        {
            if (limit[i] <= plain) continue;
            for (var j = 0; j < n; j += 2)
            {
                if (Dist(r, i, j) <= 2 * WidenedHalf + 4 || Math.Abs(r.H[i] - r.H[j]) > WidenLevel) continue;
                var d = Math.Sqrt(Sq(r.X[i] - r.X[j]) + Sq(r.Z[i] - r.Z[j]));
                var room = up[j] ? (d - WidenedClear) / 2 : d - r.VergeHalf - WidenedClear;
                if (room < limit[i]) Limit(i, Math.Max(plain, room), up[j] ? "level" : "road");
            }
        }
        // decor objects its space would newly reach (those the plan's road reaches are cleared anyway), and the ground over its slab
        var boxes = new List<(double X0, double Z0, double X1, double Z1, double Y0, double Y1, int Body)>();
        foreach (var (cx, cz, cube) in IslandOps.CubeCells(island))
            foreach (var d in cube.Decors)
                boxes.Add(((cx * (double)IslandFile.CubeSize + d.XMin) / 512, (cz * (double)IslandFile.CubeSize + d.ZMin) / 512,
                           (cx * (double)IslandFile.CubeSize + d.XMax) / 512, (cz * (double)IslandFile.CubeSize + d.ZMax) / 512, d.YMin, d.YMax, d.Body & 0xFFFF));
        var byBody = new Dictionary<int, int>();
        for (var i = 0; i < n; i++)
        {
            if (limit[i] <= plain) continue;
            var lean = Math.Abs(r.RoadBank?[i] ?? 0) * limit[i] * 512;
            double y0 = r.H[i] - lean - RaisedBelow, y1 = r.H[i] + lean + RaisedAbove;
            foreach (var b in boxes)
            {
                if (b.Y1 < y0 || b.Y0 > y1) continue;
                var dx = Math.Max(0, Math.Max(b.X0 - r.X[i], r.X[i] - b.X1)); var dz = Math.Max(0, Math.Max(b.Z0 - r.Z[i], r.Z[i] - b.Z1));
                var dist = Math.Sqrt(dx * dx + dz * dz);
                if (dist <= plain + WidenedClear || dist > limit[i] + WidenedClear) continue;
                Limit(i, Math.Max(plain, dist - WidenedClear - 0.25), "decor");
                byBody[b.Body] = byBody.GetValueOrDefault(b.Body) + 1;
            }
            if (!plan.RaisedCut)
                for (var side = -1; side <= 1; side += 2)
                    for (var w = plain + 0.5; w <= limit[i]; w += 0.5)
                    {
                        var gx = r.X[i] - r.Tz[i] * side * w; var gz = r.Z[i] + r.Tx[i] * side * w;
                        if (IslandOps.Altitude(island, gx * 512, gz * 512) is { } ground && ground > r.H[i] - lean - RaisedBelow) { Limit(i, Math.Max(plain, w - 0.5), "ground"); break; }
                    }
        }
        // evenly: no faster than WidenRate a cell along
        var half = new double[n];
        for (var i = 0; i < n; i++)
        {
            var h = limit[i];
            for (var j = 0; j < n; j++) h = Math.Min(h, limit[j] + WidenRate * Dist(r, i, j));
            half[i] = Math.Max(plain, h);
        }
        r.RaisedHalfs = half;
        if (Environment.GetEnvironmentVariable("RT_WIDEN_DEBUG") == "1")
            report.Notes.Add("  widening held by decor bodies: " + string.Join(", ", byBody.OrderByDescending(kv => kv.Value).Take(12).Select(kv => $"{kv.Key} x{kv.Value}")));
        var raised = Enumerable.Range(0, n).Where(i => up[i]).ToList();
        var wide = raised.Count(i => half[i] >= WidenedHalf - 0.01);
        report.Notes.Add($"the raised road widened from {plain:0.##} to {WidenedHalf:0.##} cells either side of its middle along {100.0 * wide / Math.Max(1, raised.Count):0}% of it" +
                         $" ({raised.Average(i => half[i]):0.##} on average, {raised.Min(i => half[i]):0.##} at the least); held narrower by: " +
                         string.Join(", ", raised.Where(i => why[i] is not null && limit[i] < WidenedHalf - 0.01).GroupBy(i => why[i]).OrderByDescending(g => g.Count())
                             .Select(g => $"{g.Key} {100.0 * g.Count() / raised.Count:0}%")));
    }

    // ---------------------------------------------------------------------------------------------------------------------
    // decor objects in the way

    // A raised road's own space: from under its slab to over a car's roof.
    private const double RaisedBelow = 320, RaisedAbove = 1400;
    // The decor of `body` nearest (x, z) (island cells, within 6), copied with its cube cell -- before the build takes it away (TwinMuseum)
    public static (IslandDecor Decor, int CubeX, int CubeZ)? FindDecor(IslandFile island, int body, double x, double z)
    {
        (IslandDecor, int, int)? best = null; var bd = 36.0;
        foreach (var (cx, cz, cube) in IslandOps.CubeCells(island))
            foreach (var d in cube.Decors)
            {
                if ((d.Body & 0xFFFF) != body) continue;
                double dx = cx * 64 + d.X / 512.0 - x, dz = cz * 64 + d.Z / 512.0 - z;
                if (dx * dx + dz * dz < bd) { bd = dx * dx + dz * dz; best = (d.Clone(), cx, cz); }
            }
        return best;
    }

    // Citadel Island's museum in the town circuit's file (RaceTrackIsland.TwinMuseum): its front -- `front`, the retail decor with its door --
    // set against the road's bank at To, and a lift on the road above down into it, as the storm file's (the user, 2026-10-27: "In citabau.ile
    // we removed the museum to make way for the track, let's add the museum back in ... just add in the side wall, and the front door, and add
    // an elevator in on the road above the same as we did for citadel.ile")
    // RaceTrackIsland.MarshalPad: the flag marshal's pad -- a slab two cells across, its top the road's height, on a pillar down to the
    // ground, an island decor (its box the slab's top: nothing drives over it, it stands in a gap between roads)
    public static void MarshalPad(IslandFile island, (double X, double Z, int Top, int Beta) pad, RaceTrackOptions o, RaceTrackReport report)
    {
        if (o.NewBodyBase < 0) return;
        var g = IslandOps.Altitude(island, pad.X * 512, pad.Z * 512) ?? 0;
        if (IslandDecors.Locate(island, pad.X * 512, pad.Z * 512) is not { } spot || pad.Top - g < 300) { report.Notes.Add($"the flag marshal's pad at cell ({pad.X:0.##}, {pad.Z:0.##}): no room ({pad.Top - g:0} over the ground)"); return; }
        var h = (float)(pad.Top - g);
        const float Half = 512, Slab = 120, Pillar = 180;
        var pts = new List<System.Numerics.Vector3>(); var faces = new List<LbaBodyStudio.Face>();
        RaceTrackPipes.Box(pts, faces, System.Numerics.Vector3.Zero, new System.Numerics.Vector3(Half, 0, 0), new System.Numerics.Vector3(0, 0, Half), h - Slab, h, RaceTrackPipes.SupportLight, RaceTrackPipes.SupportDark, RaceTrackPipes.SupportTop);
        RaceTrackPipes.Box(pts, faces, System.Numerics.Vector3.Zero, new System.Numerics.Vector3(Pillar, 0, 0), new System.Numerics.Vector3(0, 0, Pillar), 0, h - Slab, RaceTrackPipes.SupportLight, RaceTrackPipes.SupportDark, RaceTrackPipes.SupportTop);
        var body = o.NewBodyBase + report.NewBodies.Count;
        report.NewBodies.Add(RaceTrackPipes.Write(pts, faces, true));
        var decor = IslandDecors.Blank(body, spot.X, (int)Math.Round(g), spot.Z, 0);
        decor.XMin = spot.X - (int)Half; decor.XMax = spot.X + (int)Half; decor.ZMin = spot.Z - (int)Half; decor.ZMax = spot.Z + (int)Half;
        decor.YMin = (int)Math.Round(g); decor.YMax = pad.Top;
        spot.Cube.Decors.Add(decor);
        report.Notes.Add($"the flag marshal's pad at cell ({pad.X:0.##}, {pad.Z:0.##}): {h:0} over the ground, its top {pad.Top}");
    }

    // RaceTrackIsland.TwinLadders: a ladder at each place given, from the ground at its foot up to the highest ground a cell and a half
    // in front of its back (the top it climbs to), built as the raised road's ladders are, its zone numbered for the story to switch
    public static void FixedLadders(IslandFile island, IEnumerable<(double FootX, double FootZ, double OutX, double OutZ, int Zone)> ladders, RaceTrackOptions o, RaceTrackReport report)
    {
        if (o.NewBodyBase < 0) return;
        double Ground(double x, double z) => IslandOps.Altitude(island, x * 512, z * 512) ?? 0;
        foreach (var (fx, fz, nx, nz, zone) in ladders)
        {
            double tx = -nz, tz = nx;
            var g = Ground(fx, fz);
            var top = new[] { 0.6, 0.9, 1.2, 1.5 }.Max(s => Ground(fx - nx * s, fz - nz * s));
            if (top - g < LadderLeast || IslandDecors.Locate(island, fx * 512, fz * 512) is not { } spot) { report.Notes.Add($"a ladder at cell ({fx:0.0}, {fz:0.0}): no climb there ({top - g:0})"); continue; }
            var height = (float)(top - g);
            var along = new System.Numerics.Vector3((float)tx, 0, (float)tz); var outward = new System.Numerics.Vector3((float)nx, 0, (float)nz);
            var pts = new List<System.Numerics.Vector3>(); var faces = new List<LbaBodyStudio.Face>();
            foreach (var s in new[] { 1f, -1f })
                RaceTrackPipes.Box(pts, faces, along * s * (LadderHalf - LadderRail), along * LadderRail, outward * LadderRail, 0, height, RaceTrackPipes.SupportLight, RaceTrackPipes.SupportDark, RaceTrackPipes.SupportTop);
            for (var y = LadderRung; y < height - 60; y += LadderRung)
                RaceTrackPipes.Box(pts, faces, System.Numerics.Vector3.Zero, along * (LadderHalf - LadderRail), outward * (LadderRail * 0.6f), y, y + 50, RaceTrackPipes.SupportLight, RaceTrackPipes.SupportDark, RaceTrackPipes.SupportTop);
            var body = o.NewBodyBase + report.NewBodies.Count;
            report.NewBodies.Add(RaceTrackPipes.Write(pts, faces, true));
            var decor = IslandDecors.Blank(body, spot.X, (int)Math.Round(g), spot.Z, 0);
            int halfX = (int)Math.Round(Math.Abs(tx) * LadderHalf + Math.Abs(nx) * LadderThick), halfZ = (int)Math.Round(Math.Abs(tz) * LadderHalf + Math.Abs(nz) * LadderThick);
            decor.XMin = spot.X - halfX; decor.XMax = spot.X + halfX; decor.ZMin = spot.Z - halfZ; decor.ZMax = spot.Z + halfZ;
            decor.YMin = (int)Math.Round(g); decor.YMax = (int)Math.Round(top);
            spot.Cube.Decors.Add(decor);
            double faceX = fx + nx * LadderThick / 512.0, faceZ = fz + nz * LadderThick / 512.0;
            double farX = fx + nx * (LadderZoneOut - LadderOut), farZ = fz + nz * (LadderZoneOut - LadderOut);
            int zx0 = (int)Math.Round((Math.Min(faceX, farX) - Math.Abs(tx) * LadderZoneAlong) * 512), zx1 = (int)Math.Round((Math.Max(faceX, farX) + Math.Abs(tx) * LadderZoneAlong) * 512);
            int zz0 = (int)Math.Round((Math.Min(faceZ, farZ) - Math.Abs(tz) * LadderZoneAlong) * 512), zz1 = (int)Math.Round((Math.Max(faceZ, farZ) + Math.Abs(tz) * LadderZoneAlong) * 512);
            report.LadderZones[report.Ladders.Count] = zone;
            report.Ladders.Add((zx0, zz0, zx1, zz1, (int)Math.Round(g) - 256, (int)Math.Round(top), fx, fz, nx, nz));
            report.Notes.Add($"a ladder at cell ({fx:0.0}, {fz:0.0}), from {g:0} up {top - g:0}, facing ({nx:0.#}, {nz:0.#}), its zone {zone} switched by the story");
        }
    }

    public static void PlaceTwinMuseum(IslandFile island, (IslandDecor Decor, int CubeX, int CubeZ) front, RaceTrackOptions o, RaceTrackReport report)
    {
        if (o.Island.TwinMuseum is not { } m) return;
        var d = front.Decor;
        double fromX = front.CubeX * 64 + d.X / 512.0, fromZ = front.CubeZ * 64 + d.Z / 512.0;
        if (IslandDecors.Locate(island, m.ToX * 512, m.ToZ * 512) is not { } at || at.Cube.Decors.Count >= IslandDecors.MaxPerCubeRaceTrack)
        { report.Notes.Add("WARNING: no room for the museum's front -- its cube is full"); return; }
        d.MoveTo(at.X, d.Y, at.Z);
        at.Cube.Decors.Add(d);
        report.Moved = (fromX, fromZ, m.ToX - fromX, m.ToZ - fromZ);
        report.Notes.Add($"the museum's front (body {d.Body & 0xFFFF}) put back at cell ({m.ToX}, {m.ToZ}), moved ({m.ToX - fromX:0.0}, {m.ToZ - fromZ:0.0}) cells");
        // (the lift: a pad on the road nearest LiftX, LiftZ, level with it, down into the museum where the storm file's goes)
        if (o.Island.DeckLifts is not [var to, ..] || o.NewBodyBase < 0) return;
        var best = (R: -1, K: -1, D: 1e9);
        for (var r = 0; r < report.Roads.Count; r++)
            for (var k = 0; k < report.Roads[r].Count; k++)
            {
                var q = (report.Roads[r].X[k] - m.LiftX) * (report.Roads[r].X[k] - m.LiftX) + (report.Roads[r].Z[k] - m.LiftZ) * (report.Roads[r].Z[k] - m.LiftZ);
                if (q < best.D) best = (r, k, q);
            }
        if (best.R < 0 || best.D > 36) { report.Notes.Add("WARNING: no road near the museum's lift"); return; }
        // (on the ground there, or the road's, whichever is the higher -- set at the road's nearest point it sank just under the ground --
        // and a little over it, as the sewer lift's floor stands over its ground: the user, 2026-10-28, "it's just below the surface, we
        // should bring it to ground level")
        var ground = IslandOps.Altitude(island, m.LiftX * 512, m.LiftZ * 512) ?? 0;
        var y = (int)Math.Round(Math.Max(report.Roads[best.R].H[best.K], ground)) + LiftFloorRise;
        var padBody = AddLiftPad(island, o, report, m.LiftX, y, m.LiftZ);
        if (padBody < 0) return;
        report.DeckLifts.Add((m.LiftX, m.LiftZ, y, to.Scene, to.ToX, to.ToY, to.ToZ, m.LiftX, m.LiftZ, padBody));
        report.Notes.Add($"a lift on the road at cell ({m.LiftX}, {m.LiftZ}), {y} high, down into scene {to.Scene}");
    }

    // A lift's pad at island cell (x, z), its floor at height y: the retail lift's frame (RaceTrackOptions.LiftFrame -- the sewer lift's,
    // its striped posts round its floor) where there is one, a copy of its body at the end of the island's OBL; else a flat pad, drawn
    // only. Returns its body (or -1: no room).
    private static int AddLiftPad(IslandFile island, RaceTrackOptions o, RaceTrackReport report, double x, double y, double z)
    {
        if (o.NewBodyBase < 0 || IslandDecors.Locate(island, x * 512, z * 512) is not { } at || at.Cube.Decors.Count >= IslandDecors.MaxPerCubeRaceTrack) return -1;
        var body = o.NewBodyBase + report.NewBodies.Count;
        if (o.LiftFrame is { Count: > 0 } frame)
        {
            // (each piece at its place round the floor, its body copied after the island's own; the floor's the pad's)
            var floor = -1;
            foreach (var piece in frame)
            {
                if (IslandDecors.Locate(island, x * 512 + piece.Dx, z * 512 + piece.Dz) is not { } pat || pat.Cube.Decors.Count >= IslandDecors.MaxPerCubeRaceTrack) continue;
                var d = piece.Decor.Clone();
                var b = o.NewBodyBase + report.NewBodies.Count;
                d.Body = (d.Body & ~0xFFFF) | b;
                d.MoveTo(pat.X, (int)Math.Round(y) + piece.Dy, pat.Z);
                // (its barriers and posts drawn only: the lift stands on the race's road, and the cars run through them)
                if (floor >= 0) d.YMax = NoBoxTop;
                pat.Cube.Decors.Add(d);
                report.NewBodies.Add(piece.Body);
                if (floor < 0) floor = b;
            }
            return floor;
        }
        var pad = IslandDecors.Blank(body, at.X, (int)Math.Round(y), at.Z, 0);
        pad.XMin = at.X - (int)LiftPad; pad.XMax = at.X + (int)LiftPad; pad.YMin = (int)Math.Round(y); pad.YMax = NoBoxTop; pad.ZMin = at.Z - (int)LiftPad; pad.ZMax = at.Z + (int)LiftPad;
        at.Cube.Decors.Add(pad);
        report.NewBodies.Add(RaceTrackRaisedBody.Block(LiftPad, LiftPad, LiftPadTop, RaceTrackRaisedBody.RailTop, RaceTrackRaisedBody.RailSide, RaceTrackRaisedBody.RailTop));
        return body;
    }

    // A lift's shaft (RaceTrackIsland.LiftShafts) in the game's own way, the sewer lift's by the start line (its shaft's middle GameShaft:
    // scene 42's actor 21's grate sinking between four walls into a hollow of the ground) -- the user, 2026-11-17, of the first, a cell-wide
    // grey frame of walls round the plate: "The elevator has a box around it that looks out of place, let's have the normal flooring around
    // our elevator instead. Are we able to swap in the retail elevator grid for our blue elevator pad please" / "The elevator at the quay
    // should look like this, with the flooring flush to the edge" (a picture of the game's own grate in its narrow stone border). So: its
    // middle a cell's middle, as the game's; the ground's four points round it sunk ShaftDepth, those round them level at the rim; and the
    // game's own decors there copied -- its four thin walls, their tops the stone border, deep enough to meet the ground's slope inside, and
    // its grate over the opening (drawn only: the scene's plate under it carries Twinsen, the grate going down with it -- RACEMOD.CPP
    // follow_decor=). After the road is built (its ground's own), before the island is saved.
    public const int ShaftDepth = 1500;
    // (the grate's top over the ground round it: the game's, 294 over 250 -- the plate's top, where Twinsen stands on it)
    public const int GrateTop = 44;
    public static readonly (double X, double Z, int Rim) GameShaft = (567.5, 589.5, 250);
    // (its grate's decor body in each weather's file -- CITADEL.OBL's 47, CITABAU.OBL's 64 -- for the engine's follow_decor=, by file name)
    public static readonly (string File, int Grate)[] GameShaftGrates = { ("citadel", 47), ("citabau", 64) };
    // (an island whose own file has no game's shaft -- the Island of the Francos', RaceTrackIsland.LiftShaftFrom -- has the fine-weather
    // Citadel's copied: its five decors' bodies on the end of this island's object file (RaceTrackReport.NewBodies, once for all its shafts)
    // and their textures a page of this island's object textures (IslandFile.ObjectPages, the decors' body numbers' page: DecorPageShift) --
    // the other island's object textures, each colour the nearest of this island's palette. The game's own bodies, the game's own pixels:
    // nothing modelled)
    public static void LiftShafts(IslandFile island, RaceTrackOptions o, RaceTrackReport report)
    {
        if (o.Island.LiftShafts is not { Length: > 0 } shafts) return;
        var source = island;
        Dictionary<int, int>? bodies = null;
        var gameDirectory = Path.GetDirectoryName(o.SceneryObl) ?? "";
        if (o.Island.LiftShaftFrom is { } from)
        {
            var ile = RaceTrackService.OriginalPath(gameDirectory, from.Ile);
            var obl = RaceTrackService.OriginalPath(gameDirectory, from.Obl);
            if (!File.Exists(ile) || !File.Exists(obl)) { report.Notes.Add($"WARNING: no lift shafts: no {from.Ile} and {from.Obl} to copy the game's shaft from"); return; }
            source = IslandFile.Load(ile);
            bodies = new Dictionary<int, int>();
        }
        // (the game's shaft's decors: every one whose box lies within its 3 x 3 cells round its middle, at its ground)
        var pieces = IslandOps.CubeCells(source).SelectMany(c => c.Cube.Decors.Select(d => (c.X, c.Z, D: d))).Where(t =>
        {
            double x0 = (t.X * 32768.0 + t.D.XMin) / 512, x1 = (t.X * 32768.0 + t.D.XMax) / 512, z0 = (t.Z * 32768.0 + t.D.ZMin) / 512, z1 = (t.Z * 32768.0 + t.D.ZMax) / 512;
            return x0 >= GameShaft.X - 1.6 && x1 <= GameShaft.X + 1.6 && z0 >= GameShaft.Z - 1.6 && z1 <= GameShaft.Z + 1.6 && t.D.YMax <= GameShaft.Rim + 100 && t.D.YMin >= GameShaft.Rim - 700;
        }).ToList();
        if (pieces.Count < 5) { report.Notes.Add($"WARNING: no lift shafts: the game's shaft has {pieces.Count} decors, not its walls and grate"); return; }
        if (o.Island.LiftShaftFrom is { } copyFrom && bodies is not null)
        {
            if (island.ObjectPages.Count >= IslandFile.MaxObjectPages - 1) { report.Notes.Add("WARNING: no lift shafts: the island's object pages are full"); return; }
            // the other island's object textures in this island's colours (0 stays 0: the grate's bars' gaps, see-through)
            var fromPalette = IslandMapRenderer.LoadPaletteEntry(gameDirectory, copyFrom.Palette);
            var toPalette = IslandMapRenderer.LoadPaletteEntry(gameDirectory, o.Island.PaletteEntry);
            var cache = new Dictionary<(float, float, float), int>();
            var map = new byte[256];
            for (var i = 1; i < 256; i++)
            {
                var (r, g, b) = Palace.BrickBuilding.Colour(fromPalette, i);
                map[i] = (byte)Palace.BrickBuilding.Nearest(toPalette, (r, g, b), cache);
            }
            island.ObjectPages.Add(source.ObjectTexture.Select(v => map[v]).ToArray());
            var page = island.ObjectPages.Count;
            var oblFile = HqrArchive.Open(RaceTrackService.OriginalPath(gameDirectory, copyFrom.Obl));
            foreach (var body in pieces.Select(p => p.D.Body & 0xFFFF).Distinct())
            {
                bodies[body] = (o.NewBodyBase + report.NewBodies.Count) | page << IslandFile.DecorPageShift;
                report.NewBodies.Add(oblFile.Read(body));
            }
            report.Notes.Add($"the lifts' shafts: {copyFrom.Ile}'s game shaft (bodies {string.Join(", ", bodies.Keys)} of {copyFrom.Obl}) copied into {o.Island.OblFile} as " +
                             $"{string.Join(", ", bodies.Values.Select(b => b & 0xFFFF))}, its textures object page {page} (palette {copyFrom.Palette}'s colours as palette {o.Island.PaletteEntry}'s)");
        }
        foreach (var (sx, sz, rim) in shafts)
        {
            var target = IslandDecors.Locate(island, sx * 512, sz * 512);
            if (target is null || target.Value.Cube.Decors.Count + pieces.Count > IslandDecors.MaxPerCubeRaceTrack) { report.Notes.Add($"WARNING: no shaft for the lift at cell ({sx}, {sz}): no room for its decors"); continue; }
            // the ground: its four points round the middle sunk, the twelve round them level with the rim
            int gx0 = (int)Math.Floor(sx) - 1, gz0 = (int)Math.Floor(sz) - 1, floor = rim - ShaftDepth;
            for (var gz = gz0; gz <= gz0 + 3; gz++)
                for (var gx = gx0; gx <= gx0 + 3; gx++)
                    island.SetHeight(gx, gz, gx > gx0 && gx < gx0 + 3 && gz > gz0 && gz < gz0 + 3 ? floor : rim);
            // the game's decors copied, as far from its middle as from ours, as high over our rim as over its
            double dx = (sx - GameShaft.X) * 512, dz = (sz - GameShaft.Z) * 512;
            var dy = rim - GameShaft.Rim;
            var grates = 0;
            foreach (var (cx, cz, d) in pieces)
            {
                double wx = cx * 32768.0 + d.X + dx, wz = cz * 32768.0 + d.Z + dz;
                if (IslandDecors.Locate(island, wx, wz) is not { } at) continue;
                var copy = d.Clone();
                copy.MoveTo(at.X, d.Y + dy, at.Z);
                if (bodies is not null) copy.Body = bodies[d.Body & 0xFFFF];
                // (the grate -- inside the walls, low: the plate's look, drawn only; the walls keep their boxes)
                var x0 = (cx * 32768.0 + d.XMin) / 512; var x1 = (cx * 32768.0 + d.XMax) / 512;
                // (and shown whatever the game's variables: the game's grate is hidden till its own var 165 is set -- its Beta's high half,
                // -165, DECORS.CPP -- which our story never sets, so the quay's shaft stood open; the user, 2026-11-18, "The elevator shaft in
                // the quay seems to be missing the grate")
                if (x1 - x0 > 1.5 && d.YMax - d.YMin < 300) { copy.YMax = NoBoxTop; copy.Beta &= 0xFFFF; grates++; }
                at.Cube.Decors.Add(copy);
            }
            report.Notes.Add($"a lift's shaft at cell ({sx}, {sz}): the game's (at {GameShaft.X}, {GameShaft.Z}{(bodies is null ? "" : $", {o.Island.LiftShaftFrom!.Value.Ile}'s")}) copied -- its ground sunk to {floor} under the opening, level at {rim} round it, its {pieces.Count - grates} walls and {grates} grate");
        }
    }

    // The building at each door: of the decor there (RaceTrackOptions.DecorsAtDoor's), the pieces against the door's zone -- not a rope
    // bridge's railings beside it, the Mosquibees' cliff house's -- and the rest of each one's object there, the decors at its origin (a
    // Mosquibee village gate's beams over its posts); copied as they are with their cube cells, before the build takes any away
    // (RestoreLostBuildings)
    public static List<List<(IslandDecor Decor, int CubeX, int CubeZ)>> DoorPieces(IslandFile island, List<(double X0, double Z0, double X1, double Z1, double Y0, double Y1)> doors,
        List<HashSet<IslandDecor>> atDoors)
    {
        var cubeOf = new Dictionary<IslandDecor, (int X, int Z)>(ReferenceEqualityComparer.Instance);
        var byOrigin = new Dictionary<(int, int, int, int, int), List<IslandDecor>>();
        foreach (var (cx, cz, cube) in IslandOps.CubeCells(island))
            foreach (var d in cube.Decors)
            {
                cubeOf[d] = (cx, cz);
                var key = (cx, cz, d.X, d.Y, d.Z);
                if (!byOrigin.TryGetValue(key, out var list)) byOrigin[key] = list = new List<IslandDecor>();
                list.Add(d);
            }
        return atDoors.Select((s, i) =>
        {
            var b = doors[i];
            bool Against(IslandDecor d)
            {
                var (cx, cz) = cubeOf[d];
                var (x0, z0, x1, z1) = DecorCells(d, cx, cz);
                return x1 >= b.X0 - DoorAgainst && x0 <= b.X1 + DoorAgainst && z1 >= b.Z0 - DoorAgainst && z0 <= b.Z1 + DoorAgainst;
            }
            var near = s.Where(cubeOf.ContainsKey).ToList();
            var core = near.Where(Against).ToList();
            if (core.Count == 0) core = near;
            var set = new HashSet<IslandDecor>(ReferenceEqualityComparer.Instance);
            foreach (var d in core)
                foreach (var o in byOrigin[(cubeOf[d].X, cubeOf[d].Z, d.X, d.Y, d.Z)]) set.Add(o);
            return set.Select(d => (d.Clone(), cubeOf[d].X, cubeOf[d].Z)).ToList();
        }).ToList();
    }

    // The buildings the road took away, every piece of them (RaceTrackReport.LostDoors), on an island of one file: put back as they were
    // at the nearest place off the road -- in the same cube, clear of the road and of the decor standing there, on ground as level round
    // them as theirs was -- the ground under them dug as theirs was (Otringal's sunken stairway's pit), their doors' zones and the inside
    // scenes' ways out moved with them (RaceTrackReport.Relocated, RaceTrackScenes). The user, 2026-10-28: "check all zone changes i.e.
    // building entrances to see what's been removed with the view of restoring them the same as we have with citadel", "Place them
    // yourself as close as possible to where they were"
    public static void RestoreLostBuildings(IslandFile island, List<(double X0, double Z0, double X1, double Z1, double Y0, double Y1)> doors,
        List<List<(IslandDecor Decor, int CubeX, int CubeZ)>> before, RaceTrackOptions o, RaceTrackReport report)
    {
        if (report.GroundBefore is not { } groundBefore || report.GroundAfter is not { } groundAfter) return;
        bool Same((double X0, double Z0, double X1, double Z1) l, int i) =>
            Math.Abs(l.X0 - doors[i].X0) < 0.01 && Math.Abs(l.Z0 - doors[i].Z0) < 0.01 && Math.Abs(l.X1 - doors[i].X1) < 0.01 && Math.Abs(l.Z1 - doors[i].Z1) < 0.01;
        // (the doors of one building together: those sharing a piece -- the Otringal shop's two)
        static (int, int, int, int, int, int) Key((IslandDecor D, int Cx, int Cz) p) => (p.Cx, p.Cz, p.D.X, p.D.Y, p.D.Z, p.D.Body);
        var groups = new List<(List<int> Doors, List<(IslandDecor D, int Cx, int Cz)> Pieces)>();
        for (var i = 0; i < doors.Count; i++)
        {
            if (before[i].Count == 0 || !report.LostDoors.Any(l => Same(l, i))) continue;
            var keys = before[i].Select(Key).ToHashSet();
            var g = groups.FirstOrDefault(g => g.Pieces.Any(p => keys.Contains(Key(p))));
            if (g.Doors is null) { groups.Add((new List<int> { i }, before[i].ToList())); continue; }
            g.Doors.Add(i);
            var have = g.Pieces.Select(Key).ToHashSet();
            foreach (var p in before[i]) if (have.Add(Key(p))) g.Pieces.Add(p);
        }
        // (what stands now, in island cells and heights: a building put back stands clear of it, and of those put back before it)
        var standing = new List<(double X0, double Z0, double X1, double Z1, int Y0, int Y1)>();
        static (double X0, double Z0, double X1, double Z1, int Y0, int Y1) Box(IslandDecor d, int cx, int cz)
        {
            var (x0, z0, x1, z1) = DecorCells(d, cx, cz);
            return (x0, z0, x1, z1, d.YMin, Math.Max(d.YMin, d.YMax));
        }
        // (not what is drawn only, with no box to walk into: the road's own deck, Otringal's roulette wheel over the town)
        foreach (var (cx, cz, cube) in IslandOps.CubeCells(island))
            foreach (var d in cube.Decors) if (d.YMax >= d.YMin) standing.Add(Box(d, cx, cz));
        // (the small props among it -- RestorePropMax cells across at the most, none at a door: posts, lamps, benches -- cleared from where a
        // building is put back, as the road clears them: the user, 2026-10-29, wanted Otringal's casino "directly backs up to the race
        // track", and a pair of posts stood between)
        var props = new List<(IslandDecor D, int Cx, int Cz, (double X0, double Z0, double X1, double Z1, int Y0, int Y1) B)>();
        foreach (var (cx, cz, cube) in IslandOps.CubeCells(island))
            foreach (var d in cube.Decors)
            {
                if (d.YMax < d.YMin) continue;
                var b = Box(d, cx, cz);
                if (b.X1 - b.X0 > RestorePropMax || b.Z1 - b.Z0 > RestorePropMax) continue;
                if (doors.Any(q => b.X1 >= q.X0 - 1 && b.X0 <= q.X1 + 1 && b.Z1 >= q.Z0 - 1 && b.Z0 <= q.Z1 + 1)) continue;
                props.Add((d, cx, cz, b));
            }
        var propBoxes = props.Select(q => q.B).ToHashSet();
        // (the places tried, whole cells from where it was, the nearest first; and how far apart most of some heights are, sorted)
        var candidates = (from dz in Enumerable.Range(-RestoreSearch, 2 * RestoreSearch + 1)
                          from dx in Enumerable.Range(-RestoreSearch, 2 * RestoreSearch + 1)
                          where dx != 0 || dz != 0
                          select (Dx: dx, Dz: dz)).OrderBy(c => c.Dx * c.Dx + c.Dz * c.Dz).ToList();
        static double Spread(List<double> sorted) => sorted[sorted.Count * 9 / 10] - sorted[sorted.Count / 10];
        // (places every half cell over boxes, `margin` cells round them)
        static List<(double X, double Z)> Samples(IEnumerable<(double X0, double Z0, double X1, double Z1)> boxes, double margin)
        {
            var list = new List<(double X, double Z)>();
            foreach (var b in boxes)
                for (var z = Math.Floor(b.Z0 * 2) / 2 - margin; z <= b.Z1 + margin; z += 0.5)
                for (var x = Math.Floor(b.X0 * 2) / 2 - margin; x <= b.X1 + margin; x += 0.5) list.Add((x, z));
            return list;
        }
        foreach (var (doorList, pieces) in groups)
        {
            var boxes = pieces.Select(p => Box(p.D, p.Cx, p.Cz)).ToList();
            var doorBoxes = doorList.Select(i => doors[i]).ToList();
            double bx0 = boxes.Min(b => b.X0), bz0 = boxes.Min(b => b.Z0), bx1 = boxes.Max(b => b.X1), bz1 = boxes.Max(b => b.Z1);
            bool Inside(double x, double z, double grow) => boxes.Any(b => x >= b.X0 - grow && x <= b.X1 + grow && z >= b.Z0 - grow && z <= b.Z1 + grow);
            // (its own place, sampled every half cell: the pieces, and before each door the ground Twinsen walks up to it on)
            var own = Samples(boxes.Select(b => (b.X0, b.Z0, b.X1, b.Z1)), 0.5);
            var approach = Samples(doorBoxes.Select(b => (b.X0, b.Z0, b.X1, b.Z1)), RestoreApproach);
            // (the ground round it, its vertices up to two cells out, not those at its doors -- the foot of a stairway's pit: how much higher
            // or lower it stands at the new place)
            var ring = new List<(int X, int Z)>();
            for (var z = (int)Math.Floor(bz0) - 2; z <= (int)Math.Ceiling(bz1) + 2; z++)
            for (var x = (int)Math.Floor(bx0) - 2; x <= (int)Math.Ceiling(bx1) + 2; x++)
                if (!Inside(x, z, 0.5) && !doorBoxes.Any(b => x >= b.X0 - 2 && x <= b.X1 + 2 && z >= b.Z0 - 2 && z <= b.Z1 + 2)) ring.Add((x, z));
            if (ring.Count == 0) ring.Add(((int)Math.Round(bx0) - 2, (int)Math.Round(bz0) - 2));
            var oldRing = ring.Select(v => groundBefore(v.X, v.Z)).OrderBy(h => h).ToList();
            var oldSpread = Spread(oldRing);
            int y0 = boxes.Min(b => b.Y0), y1 = boxes.Max(b => b.Y1);
            var found = ((int Dx, int Dz, int Dy)?)null;
            // (how far the places tried got, for the log: tried, in its cube, off the curbs, level enough)
            int[] why = new int[4];
            // (LBA_RESTORE_MAP=<file>: a map of the cells round it appended there -- B its pieces, O its doors, # the road, ~ the sea, d decor
            // standing at its heights, else the ground's height against its own in steps of 500 units, 5 level with it)
            if (Environment.GetEnvironmentVariable("LBA_RESTORE_MAP") is { } mapFile)
            {
                var sb = new System.Text.StringBuilder($"== group bbox x {bx0:0.0}..{bx1:0.0} z {bz0:0.0}..{bz1:0.0} y {y0}..{y1}" + Environment.NewLine);
                for (var z = (int)bz0 - 30; z <= (int)bz1 + 30; z++)
                {
                    sb.Append($"{z,4} ");
                    for (var x = (int)bx0 - 30; x <= (int)bx1 + 30; x++)
                    {
                        double cx = x + 0.5, cz = z + 0.5;
                        char ch = Inside(cx, cz, 0) ? 'B' : doorBoxes.Any(b => cx >= b.X0 && cx <= b.X1 && cz >= b.Z0 && cz <= b.Z1) ? 'O'
                            : report.DistanceToRoad(cx, cz) <= o.VergeHalfWidth + 1 ? '#'
                            : report.WasGround is { } l && !l(cx, cz) ? '~'
                            : standing.Any(t => cx >= t.X0 && cx <= t.X1 && cz >= t.Z0 && cz <= t.Z1 && t.Y1 > y0 - 600 && t.Y0 < y1) ? 'd'
                            : (char)('0' + Math.Clamp((int)(groundAfter(cx, cz) - groundBefore((bx0 + bx1) / 2, (bz0 + bz1) / 2) + 2500) / 500, 0, 9));
                        sb.Append(ch);
                    }
                    sb.AppendLine();
                }
                File.AppendAllText(mapFile, sb.ToString());
            }
            // (only the decor near enough to be in its way at any of the places tried, and the places before its doors outside it)
            var outside = approach.Where(a => !Inside(a.X, a.Z, 0)).ToList();
            double lx = Math.Min(boxes.Min(b => b.X0), outside.Count > 0 ? outside.Min(a => a.X) : double.MaxValue) - RestoreSearch - 1;
            double hx = Math.Max(boxes.Max(b => b.X1), outside.Count > 0 ? outside.Max(a => a.X) : double.MinValue) + RestoreSearch + 1;
            double lz = Math.Min(boxes.Min(b => b.Z0), outside.Count > 0 ? outside.Min(a => a.Z) : double.MaxValue) - RestoreSearch - 1;
            double hz = Math.Max(boxes.Max(b => b.Z1), outside.Count > 0 ? outside.Max(a => a.Z) : double.MinValue) + RestoreSearch + 1;
            var near = standing.Where(t => t.X1 > lx && t.X0 < hx && t.Z1 > lz && t.Z0 < hz).ToList();
            // (each piece in its own cube, each door in its scene's)
            bool InCubes(int dx, int dz) =>
                !pieces.Any(p => p.D.X + dx * 512 < 0 || p.D.X + dx * 512 >= IslandFile.CubeSize || p.D.Z + dz * 512 < 0 || p.D.Z + dz * 512 >= IslandFile.CubeSize)
                && !doorBoxes.Any(b => Math.Floor(b.X0 / 64) != Math.Floor((b.X0 + dx) / 64) || Math.Floor((b.X1 - 1e-6) / 64) != Math.Floor((b.X1 + dx - 1e-6) / 64)
                                    || Math.Floor(b.Z0 / 64) != Math.Floor((b.Z0 + dz) / 64) || Math.Floor((b.Z1 - 1e-6) / 64) != Math.Floor((b.Z1 + dz - 1e-6) / 64));
            // (its pieces off the curbs -- the island's roads run close by one another, Otringal's and the Mosquibees' all over their
            // towns: on the verge, if need be -- and on land; before its doors anything Twinsen can walk on, the road's verge too)
            // (a road passing over it -- Otringal's roulette wheel over the town -- not in its way: only the road at its own heights there)
            bool OffRoad(int dx, int dz)
            {
                var dy = Rise(dx, dz);
                return !own.Any(s => report.DistanceToRoadAt(s.X + dx, s.Z + dz, y0 + dy, y1 + dy) <= o.CurbHalfWidth + RestoreCurb
                                     || report.InTheWay(s.X + dx, s.Z + dz, y0 + dy, y1 + dy) || report.WasGround is { } land && !land(s.X + dx, s.Z + dz));
            }
            // (nothing standing in its place, from its floor up -- not even on top of a pit's rim: Otringal's kiosk by the stairway's -- nor
            // before its doors)
            bool Clear(int dx, int dz, int dy) =>
                !boxes.Any(b => near.Any(s => !propBoxes.Contains(s) && s.X1 > b.X0 + dx + 0.25 && s.X0 < b.X1 + dx - 0.25 && s.Z1 > b.Z0 + dz + 0.25 && s.Z0 < b.Z1 + dz - 0.25
                                              && s.Y1 > b.Y0 + dy + 100 && s.Y0 < b.Y1 + dy + RestoreAbove))
                && !outside.Any(a => near.Any(s => !propBoxes.Contains(s) && a.X + dx > s.X0 && a.X + dx < s.X1 && a.Z + dz > s.Z0 && a.Z + dz < s.Z1
                                                   && s.Y1 > doorBoxes[0].Y0 + dy + 100 && s.Y0 < doorBoxes[0].Y0 + dy + 1000));
            // (how much higher it stands there: the middle of the ground round it against the ground round it where it was)
            int Rise(int dx, int dz) => (int)Math.Round(ring.Select(v => groundAfter(v.X + dx, v.Z + dz) - groundBefore(v.X, v.Z)).OrderBy(d => d).ToList()[ring.Count / 2]);
            // (its back: the side away from its doors, sampled every half cell half a cell out -- the road within RestoreBack of it there)
            double mx = (bx0 + bx1) / 2, mz = (bz0 + bz1) / 2;
            double ax = (doorBoxes.Average(b => (b.X0 + b.X1) / 2) - mx) / Math.Max(1, bx1 - bx0), az = (doorBoxes.Average(b => (b.Z0 + b.Z1) / 2) - mz) / Math.Max(1, bz1 - bz0);
            var back = Math.Abs(ax) > Math.Abs(az)
                ? Enumerable.Range(0, (int)((bz1 - bz0) * 2) + 1).Select(i => (X: ax > 0 ? bx0 - 0.5 : bx1 + 0.5, Z: bz0 + i * 0.5)).ToList()
                : Enumerable.Range(0, (int)((bx1 - bx0) * 2) + 1).Select(i => (X: bx0 + i * 0.5, Z: az > 0 ? bz0 - 0.5 : bz1 + 0.5)).ToList();
            bool Backed(int dx, int dz, int dy) => back.Any(s => report.DistanceToRoadAt(s.X + dx, s.Z + dz, y0 + dy, y1 + dy) <= o.CurbHalfWidth + RestoreCurb + RestoreBack);
            // (whether it fits at a place in a pass, and how much higher it stands there)
            int? Fits(int dx, int dz, int pass)
            {
                why[0]++;
                if (!InCubes(dx, dz)) return null;
                why[1]++;
                if (!OffRoad(dx, dz)) return null;
                why[2]++;
                // (the ground round it as level with it as it was: the middle of the differences, most of them within RestoreLevel of it)
                int dy;
                if (pass == 0)
                {
                    var diffs = ring.Select(v => groundAfter(v.X + dx, v.Z + dz) - groundBefore(v.X, v.Z)).OrderBy(d => d).ToList();
                    if (Spread(diffs) > RestoreLevel) return null;
                    dy = (int)Math.Round(diffs[diffs.Count / 2]);
                }
                else
                {
                    var now = ring.Select(v => groundAfter(v.X + dx, v.Z + dz)).OrderBy(h => h).ToList();
                    if (Spread(now) > oldSpread + RestoreLevel) return null;
                    dy = (int)Math.Round(now[now.Count / 2] - oldRing[oldRing.Count / 2]);
                }
                why[3]++;
                return Clear(dx, dz, dy) ? dy : null;
            }
            // (put back where the island's record says, by hand: RaceTrackIsland.RestoreAt)
            var byHand = false;
            var spot = o.Island.RestoreAt?.FirstOrDefault(r => pieces.Any(p => (p.D.Body & 0xFFFF) == r.Body));
            if (spot is not null && InCubes(spot.Dx, spot.Dz))
            {
                found = (spot.Dx, spot.Dz, Rise(spot.Dx, spot.Dz));
                byHand = true;
                report.Notes.Add($"a building put back by hand (the island's RestoreAt, body {spot.Body}) at ({spot.Dx}, {spot.Dz}) cells and " +
                                 $"({spot.NudgeX}, {spot.NudgeZ}) units, {found.Value.Dy} up");
            }
            // (the ground round it as it was round it first; failing that, as level as it was -- a house on a cliff's ledge, the Mosquibees')
            for (var pass = 0; pass < 2 && found is null; pass++)
            {
                foreach (var (dx, dz) in candidates)
                    if (Fits(dx, dz, pass) is { } dy) { found = (dx, dz, dy); break; }
                // (its back to the road, if a place where it is is no more than RestoreBackSlack cells further: the user, 2026-10-29, wanted
                // Otringal's casino to "directly back up to the race track" -- the nearest place had the town's wall behind it)
                if (found is not { } near0 || Backed(near0.Dx, near0.Dz, near0.Dy)) continue;
                var reach = Math.Sqrt(near0.Dx * near0.Dx + near0.Dz * near0.Dz) + RestoreBackSlack;
                foreach (var (dx, dz) in candidates.Where(c => Math.Sqrt(c.Dx * c.Dx + c.Dz * c.Dz) <= reach))
                    if (Fits(dx, dz, pass) is { } dy && Backed(dx, dz, dy))
                    {
                        report.Notes.Add($"a building put back off the road at ({dx}, {dz}) cells, its back to the road, not ({near0.Dx}, {near0.Dz})");
                        found = (dx, dz, dy);
                        break;
                    }
            }
            // (and slid back towards where it stood, a cell at a time, while it still fits off the curbs and clear -- its back to the road:
            // the user, 2026-10-29, "push the casino back closer to its original position so it directly backs up to the race track". The
            // ground round it needn't be as level there: it takes its own ground with it)
            if (found is { } first && !byHand)
            {
                var steps = Math.Max(Math.Abs(first.Dx), Math.Abs(first.Dz));
                for (var k = steps - 1; k >= 1; k--)
                {
                    int tx = (int)Math.Round(first.Dx * (double)k / steps), tz = (int)Math.Round(first.Dz * (double)k / steps);
                    if (tx == found.Value.Dx && tz == found.Value.Dz) continue;
                    if (!InCubes(tx, tz) || !OffRoad(tx, tz)) break;
                    var ty = Rise(tx, tz);
                    if (!Clear(tx, tz, ty)) break;
                    found = (tx, tz, ty);
                }
                if (found.Value.Dx != first.Dx || found.Value.Dz != first.Dz)
                    report.Notes.Add($"a building put back off the road slid from ({first.Dx}, {first.Dz}) to ({found.Value.Dx}, {found.Value.Dz}) cells: against the road");
            }
            var what = $"the building of the door{(doorList.Count > 1 ? "s" : "")} at cell{(doorList.Count > 1 ? "s" : "")} " +
                       string.Join(" and ", doorBoxes.Select(b => $"({(b.X0 + b.X1) / 2:0.#}, {(b.Z0 + b.Z1) / 2:0.#})"));
            if (found is not { } f) { report.Notes.Add($"WARNING: {what}: no place for it off the road within {RestoreSearch} cells -- its doors go (of {why[0]} tries over two passes, {why[1]} in its cube, {why[2]} of them off the curbs, {why[3]} of them level enough, none clear of the decor standing there)"); continue; }
            if (pieces.GroupBy(p => (p.Cx, p.Cz)).Any(g => island.CubeAt(g.Key.Cx, g.Key.Cz) is not { } c || c.Decors.Count + g.Count() > IslandDecors.MaxPerCubeRaceTrack))
            { report.Notes.Add($"WARNING: {what}: no room for its {pieces.Count} pieces in their cube -- its doors go"); continue; }
            // (how far it goes, in units: whole cells, and by hand a nudge -- RestoreSpot.NudgeX/Z -- and in cells, exactly)
            int shiftX = f.Dx * 512 + (byHand ? spot!.NudgeX : 0), shiftZ = f.Dz * 512 + (byHand ? spot!.NudgeZ : 0);
            double ox = shiftX / 512.0, oz = shiftZ / 512.0;
            // (by hand, the place before its doors goes with it: its decor -- a bin, a bench -- moved as far, before the props where it goes
            // are cleared; the scenes' actors, points and zones there by RaceTrackScenes, RaceTrackReport.Frontages)
            if (byHand && spot!.Frontage is { Length: 4 } fr)
            {
                var carried = new List<int>();
                foreach (var (qx, qz, cube) in IslandOps.CubeCells(island))
                    foreach (var d in cube.Decors.ToList())
                    {
                        double ux = (qx * (double)IslandFile.CubeSize + d.X) / 512, uz = (qz * (double)IslandFile.CubeSize + d.Z) / 512;
                        if (ux < fr[0] || ux > fr[2] || uz < fr[1] || uz > fr[3] || pieces.Any(p => ReferenceEquals(p.D, d)) || !props.Any(q => ReferenceEquals(q.D, d))) continue;
                        if (d.X + shiftX < 0 || d.X + shiftX >= IslandFile.CubeSize || d.Z + shiftZ < 0 || d.Z + shiftZ >= IslandFile.CubeSize) continue;
                        var was = Box(d, qx, qz);
                        d.MoveTo(d.X + shiftX, d.Y + f.Dy, d.Z + shiftZ);
                        props.RemoveAll(q => ReferenceEquals(q.D, d));
                        standing.Remove(was);
                        standing.Add(Box(d, qx, qz));
                        carried.Add(d.Body & 0xFFFF);
                    }
                report.Frontages.Add((fr[0], fr[1], fr[2], fr[3], shiftX, shiftZ, f.Dy));
                report.Notes.Add($"the place before its doors went with it: {carried.Count} decors (bodies {string.Join(",", carried)}), and the scenes' actors, points and zones there");
            }
            // (the props where it goes, and before its doors, cleared)
            var cleared = new List<int>();
            foreach (var q in props.ToList())
            {
                var t = q.B;
                var under = boxes.Any(b => t.X1 > b.X0 + ox + 0.25 && t.X0 < b.X1 + ox - 0.25 && t.Z1 > b.Z0 + oz + 0.25 && t.Z0 < b.Z1 + oz - 0.25
                                           && t.Y1 > b.Y0 + f.Dy + 100 && t.Y0 < b.Y1 + f.Dy + RestoreAbove)
                            || outside.Any(a => a.X + ox > t.X0 && a.X + ox < t.X1 && a.Z + oz > t.Z0 && a.Z + oz < t.Z1
                                                && t.Y1 > doorBoxes[0].Y0 + f.Dy + 100 && t.Y0 < doorBoxes[0].Y0 + f.Dy + 1000);
                if (!under || island.CubeAt(q.Cx, q.Cz) is not { } c || !c.Decors.Remove(q.D)) continue;
                props.Remove(q);
                standing.Remove(t);
                report.Removed.Add((q.Cx, q.Cz, q.D.Body & 0xFFFF, "restore"));
                report.DecorsRemoved++;
                cleared.Add(q.D.Body & 0xFFFF);
            }
            if (cleared.Count > 0) report.Notes.Add($"{cleared.Count} props cleared where a building was put back: bodies {string.Join(",", cleared)}");
            var standingBefore = standing.ToList();
            foreach (var p in pieces)
            {
                var d = p.D.Clone();
                d.MoveTo(d.X + shiftX, d.Y + f.Dy, d.Z + shiftZ);
                island.CubeAt(p.Cx, p.Cz)!.Decors.Add(d);
                standing.Add(Box(d, p.Cx, p.Cz));
            }
            // (and the room before its doors kept for Twinsen: the next one put back stands clear of it -- the Mosquibees' village gate
            // came to stand before the cliff house's door)
            foreach (var b in doorBoxes)
                standing.Add((b.X0 + ox - RestoreApproach, b.Z0 + oz - RestoreApproach, b.X1 + ox + RestoreApproach, b.Z1 + oz + RestoreApproach,
                              (int)b.Y0 + f.Dy, (int)b.Y0 + f.Dy + (int)RaceTrackReport.RoadHeadroom));
            // (its ground with it: the ground under it and its doors, and round them, as it was there -- a stairway's pit, its foot at the doors;
            // the hollow a Mosquibee village gate stands over; the slope down from a cliff house's door -- blended into the new place's
            // over RestoreBlend cells, and not on the road's own)
            var shaped = 0;
            double gx0 = Math.Min(bx0, doorBoxes.Min(b => b.X0)), gz0 = Math.Min(bz0, doorBoxes.Min(b => b.Z0));
            double gx1 = Math.Max(bx1, doorBoxes.Max(b => b.X1)), gz1 = Math.Max(bz1, doorBoxes.Max(b => b.Z1));
            for (var z = (int)Math.Floor(gz0) - 1 - (int)RestoreBlend; z <= (int)Math.Ceiling(gz1) + 1 + (int)RestoreBlend; z++)
            for (var x = (int)Math.Floor(gx0) - 1 - (int)RestoreBlend; x <= (int)Math.Ceiling(gx1) + 1 + (int)RestoreBlend; x++)
            {
                var out_ = Math.Max(Math.Max(gx0 - x, x - gx1), Math.Max(gz0 - z, z - gz1));
                var w = out_ <= 1 ? 1 : Math.Max(0, 1 - (out_ - 1) / RestoreBlend);
                if (w <= 0 || island.HeightAt(x + f.Dx, z + f.Dz) is not { } now || report.DistanceToRoadAt(x + f.Dx, z + f.Dz, now - 100, now + 100) <= o.CurbHalfWidth + 1) continue;
                // (not under what stands there besides it: a building beside it keeps its ground)
                if (!Inside(x, z, 0) && standingBefore.Any(t => x + f.Dx >= t.X0 - 0.5 && x + f.Dx <= t.X1 + 0.5 && z + f.Dz >= t.Z0 - 0.5 && z + f.Dz <= t.Z1 + 0.5 && t.Y1 > now + 100)) continue;
                var want = now + (groundBefore(x, z) + f.Dy - now) * w;
                if (Math.Abs(want - now) < 1) continue;
                island.SetHeight(x + f.Dx, z + f.Dz, (int)Math.Round(want));
                shaped++;
            }
            foreach (var i in doorList) report.Relocated.Add((doors[i].X0, doors[i].Z0, doors[i].X1, doors[i].Z1, shiftX, shiftZ, f.Dy));
            report.Notes.Add($"{what} ({pieces.Count} pieces, bodies {string.Join(",", pieces.Select(p => p.D.Body & 0xFFFF).Distinct())}) put back off the road: " +
                             $"moved ({f.Dx}, {f.Dz}) cells and {f.Dy} up" + (shaped > 0 ? $", {shaped} ground points round it shaped as its were" : ""));
        }
    }
    // RestoreLostBuildings: how far it looks (cells), the room kept before a door (cells), and how far the ground round the new place may
    // stand off level with the old (units)
    private const int RestoreSearch = 28;
    // DoorPieces: how near a door's zone a piece of its building is (cells)
    private const double DoorAgainst = 0.25;
    private const double RestoreApproach = 1.5, RestoreCurb = 0.75;
    // ... and how near the road its back is for it to back onto it, and how much further than the nearest place one that does may be (cells)
    private const double RestoreBack = 1.5, RestoreBackSlack = 2;
    // ... and the most a prop that may be cleared from its place is across (cells)
    private const double RestorePropMax = 2.5;
    // ... and how far over its top nothing may stand in its place (units)
    private const double RestoreAbove = 300;
    private const double RestoreLevel = 700;
    // ... and how far out the ground it takes with it is blended into the new place's (cells)
    private const double RestoreBlend = 3;

    // A lift's floor over the road's surface (units): the sewer lift's grate stands a little over its ground
    private const int LiftFloorRise = 20;

    // DeckLifts: the pad's half width and its top over the road (units)
    private const double LiftPad = 640, LiftPadTop = 40;
    public const int LiftZoneHalf = 560;
    // RaceTrackIsland.OwnRimsAt: the ground put back this far past the road's curbs (cells)
    private const double OwnRimClear = 0.75;

    // RaceTrackIsland.Ladders (the Emerald Moon, 2026-11-07; the user: "Add a few ladders around the track ... so he can climb back up from
    // every pocket he can fall into"). The ground under and beside the raised road is cut into stretches Twinsen can walk about in (cells
    // whose triangles aren't walls, Col, or the sea, joined edge to edge); a stretch with ground he can land on jumping off the road -- out
    // past its edge, LadderLandFrom to LadderLandTo cells, the road high over it -- gets one ladder, where the climb is least: against the
    // road's side, its foot on the stretch (the ground there about level), its climbing zone in one cube and clear of the other decors (a
    // ladder by a stretch of road that runs at a slant has a box square to the axes round it, a little bigger than it is). A ladder: a decor of its own (two rails and rungs, a solid box from the
    // ground to the road's top -- the game's climb wants a wall in front of Twinsen, OBJECT.CPP's ladder zone) and a type 6 zone in front
    // of it to the road's top (report.Ladders: RaceTrackScenes puts it in the scene of its cube).
    private const double LadderLandFrom = 0.4, LadderLandTo = 4, LadderOut = 0.35, LadderZoneOut = 2.2, LadderZoneAlong = 0.8;
    private const int LadderHalf = 300, LadderThick = 70, LadderRung = 300, LadderLeast = 800, LadderRail = 45;

    private static void Ladders(IslandFile island, RaceTrackOptions o, RaceTrackReport report)
    {
        var road = report.Raised.Where(p => p.Length >= 4).Select(p => (X: p[0] / 512.0, Z: p[1] / 512.0, Y: (double)p[2], Half: p[3] / 512.0)).ToList();
        if (road.Count < 2 || o.NewBodyBase < 0) { report.Notes.Add("ladders: no raised road, or no new bodies here"); return; }
        var segs = new List<int>();
        for (var i = 0; i + 1 < road.Count; i++)
            if (road[i].Half > 0 && road[i + 1].Half > 0 && Math.Abs(road[i].X - road[i + 1].X) + Math.Abs(road[i].Z - road[i + 1].Z) < 4) segs.Add(i);
        // (the road over a place: the nearest stretch of it, how far out from its middle, its height and half width there)
        (double D, double Y, double Half)? Over(double x, double z)
        {
            (double D, double Y, double Half)? best = null;
            foreach (var i in segs)
            {
                var (a, b) = (road[i], road[i + 1]);
                double dx = b.X - a.X, dz = b.Z - a.Z, l2 = dx * dx + dz * dz;
                var t = l2 > 0 ? Math.Clamp(((x - a.X) * dx + (z - a.Z) * dz) / l2, 0, 1) : 0;
                double px = a.X + t * dx, pz = a.Z + t * dz, d = Math.Sqrt((x - px) * (x - px) + (z - pz) * (z - pz));
                if (best is null || d - (a.Half + t * (b.Half - a.Half)) < best.Value.D - best.Value.Half)
                    best = (d, a.Y + t * (b.Y - a.Y), a.Half + t * (b.Half - a.Half));
            }
            return best;
        }
        int bx0 = (int)road.Min(p => p.X) - 8, bx1 = (int)road.Max(p => p.X) + 8, bz0 = (int)road.Min(p => p.Z) - 8, bz1 = (int)road.Max(p => p.Z) + 8;
        double Ground(double x, double z) => IslandOps.Altitude(island, x * 512, z * 512) ?? 0;
        // (and not where a building or a fence of the island's stands on it at a walker's height, any part of the cell: the moon base's
        // halls and railings -- a railing between two cells closes the way between them)
        var built = new HashSet<(int, int)>();
        foreach (var (cx, cz, cube) in IslandOps.CubeCells(island))
            foreach (var d in cube.Decors.Where(d => d.YMax >= d.YMin))
            {
                int x0 = (int)Math.Floor((cx * IslandFile.CubeSize + d.XMin) / 512.0), x1 = (int)Math.Floor((cx * IslandFile.CubeSize + d.XMax - 1) / 512.0);
                int z0 = (int)Math.Floor((cz * IslandFile.CubeSize + d.ZMin) / 512.0), z1 = (int)Math.Floor((cz * IslandFile.CubeSize + d.ZMax - 1) / 512.0);
                if (x1 < bx0 || x0 > bx1 || z1 < bz0 || z0 > bz1 || (x1 - x0 + 1) * (z1 - z0 + 1) > 4096) continue;
                for (var gz = z0; gz <= z1; gz++)
                for (var gx = x0; gx <= x1; gx++)
                {
                    var g = Ground(gx + 0.5, gz + 0.5);
                    if (d.YMin < g + 600 && d.YMax > g + 200) built.Add((gx, gz));
                }
            }
        bool Walk(int gx, int gz)
        {
            if (gx < 0 || gz < 0 || built.Contains((gx, gz)) || island.CubeAt(gx / IslandCube.Cells, gz / IslandCube.Cells) is not { HasPolygons: true } cube) return false;
            int x = gx % IslandCube.Cells, z = gz % IslandCube.Cells;
            var a = new IslandPolygon(cube.Polygon(x, z, 0)); var b = new IslandPolygon(cube.Polygon(x, z, 1));
            // (not the sea, nor lava, gas or deep water: Wannies Island's lava -- a ladder isn't wanted where he can't stand)
            static bool Deadly(int cj) => cj is 1 or 9 or 11 or 13 or 14 or 15;
            return !a.Col && !b.Col && !Deadly(a.CodeJeu) && !Deadly(b.CodeJeu);
        }
        // the stretches of walkable ground
        var region = new Dictionary<(int, int), int>();
        var regions = 0;
        for (var gz = bz0; gz <= bz1; gz++)
        for (var gx = bx0; gx <= bx1; gx++)
        {
            if (region.ContainsKey((gx, gz)) || !Walk(gx, gz)) continue;
            var queue = new Queue<(int, int)>(); queue.Enqueue((gx, gz)); region[(gx, gz)] = regions;
            while (queue.Count > 0)
            {
                var (x, z) = queue.Dequeue();
                foreach (var (nx, nz) in new[] { (x + 1, z), (x - 1, z), (x, z + 1), (x, z - 1) })
                    if (nx >= bx0 && nx <= bx1 && nz >= bz0 && nz <= bz1 && !region.ContainsKey((nx, nz)) && Walk(nx, nz)) { region[(nx, nz)] = regions; queue.Enqueue((nx, nz)); }
            }
            regions++;
        }
        // the stretches he can land in off the road
        var landing = new Dictionary<int, int>();
        foreach (var ((gx, gz), r) in region)
        {
            if (Over(gx + 0.5, gz + 0.5) is not { } over) continue;
            var past = over.D - over.Half;
            if (past < LadderLandFrom || past > LadderLandTo || over.Y - Ground(gx + 0.5, gz + 0.5) < LadderLeast) continue;
            landing[r] = landing.GetValueOrDefault(r) + 1;
        }
        // a ladder for each: the least climb along a straight, axis-square stretch of the road's side over that ground
        var made = new List<string>();
        foreach (var r in landing.Keys.OrderByDescending(k => landing[k]))
        {
            (double Climb, double FootX, double FootZ, double Ground, double Top, double Tx, double Tz, double Nx, double Nz)? best = null;
            // (why each place along the road's side by this stretch was turned down: for the log, where none was left)
            int offStretch = 0, uneven = 0, low = 0, cubeEdge = 0, noCube = 0, clashed = 0;
            foreach (var i in segs)
            {
                var (a, b) = (road[i], road[i + 1]);
                double dx = b.X - a.X, dz = b.Z - a.Z, len = Math.Sqrt(dx * dx + dz * dz);
                if (len < 0.2) continue;
                double tx = dx / len, tz = dz / len;
                if (Math.Abs(a.Y - b.Y) > 512 * len) continue;      // (not up a steep ramp)
                for (var t = 0.0; t <= len; t += 0.25)
                {
                    double px = a.X + tx * t, pz = a.Z + tz * t, half = a.Half + (b.Half - a.Half) * t / len, top = a.Y + (b.Y - a.Y) * t / len;
                    foreach (var side in new[] { 1.0, -1.0 })
                    {
                        double nx = -tz * side, nz = tx * side;
                        double fx = px + nx * (half + LadderOut), fz = pz + nz * (half + LadderOut);
                        double zx = px + nx * (half + (LadderOut + LadderZoneOut) / 2 + 0.2), zz = pz + nz * (half + (LadderOut + LadderZoneOut) / 2 + 0.2);
                        if (!region.TryGetValue(((int)Math.Floor(zx), (int)Math.Floor(zz)), out var rz) || rz != r) { offStretch++; continue; }
                        if (!region.TryGetValue(((int)Math.Floor(fx), (int)Math.Floor(fz)), out var rf) || rf != r) { offStretch++; continue; }
                        var g = Ground(fx, fz);
                        var heights = new[] { g, Ground(zx, zz), Ground(zx + tx * LadderZoneAlong, zz + tz * LadderZoneAlong), Ground(zx - tx * LadderZoneAlong, zz - tz * LadderZoneAlong) };
                        if (heights.Max() - heights.Min() > 600) { uneven++; continue; }
                        if (top - g < LadderLeast) { low++; continue; }
                        // (the zone in one cube, a cell clear of its edges; nothing else's box where the ladder stands)
                        double ex0 = Math.Min(fx, px + nx * (half + LadderZoneOut)) - Math.Abs(tx) * LadderZoneAlong, ex1 = Math.Max(fx, px + nx * (half + LadderZoneOut)) + Math.Abs(tx) * LadderZoneAlong;
                        double ez0 = Math.Min(fz, pz + nz * (half + LadderZoneOut)) - Math.Abs(tz) * LadderZoneAlong, ez1 = Math.Max(fz, pz + nz * (half + LadderZoneOut)) + Math.Abs(tz) * LadderZoneAlong;
                        if ((int)Math.Floor((ex0 - 1) / IslandCube.Cells) != (int)Math.Floor((ex1 + 1) / IslandCube.Cells) || (int)Math.Floor((ez0 - 1) / IslandCube.Cells) != (int)Math.Floor((ez1 + 1) / IslandCube.Cells)) { cubeEdge++; continue; }
                        if (IslandDecors.Locate(island, fx * 512, fz * 512) is not { } at) { noCube++; continue; }
                        double hx = (Math.Abs(tx) * LadderHalf + Math.Abs(nx) * LadderThick) / 512.0, hz = (Math.Abs(tz) * LadderHalf + Math.Abs(nz) * LadderThick) / 512.0;
                        int cx = at.X, cz = at.Z;
                        var clash = at.Cube.Decors.Any(d => d.YMax >= d.YMin && d.YMax > g && d.YMin < top
                                                            && d.XMax > cx - hx * 512 - 64 && d.XMin < cx + hx * 512 + 64 && d.ZMax > cz - hz * 512 - 64 && d.ZMin < cz + hz * 512 + 64);
                        if (clash) { clashed++; continue; }
                        var climb = top - g;
                        if (best is null || climb < best.Value.Climb) best = (climb, fx, fz, g, top, tx, tz, nx, nz);
                    }
                }
            }
            if (best is not { } l) { made.Add($"stretch {r} ({landing[r]} cells to land on): no place for a ladder (turned down: off the stretch {offStretch}, uneven {uneven}, too low {low}, by a cube's edge {cubeEdge}, no cube {noCube}, a decor there {clashed})"); continue; }
            if (IslandDecors.Locate(island, l.FootX * 512, l.FootZ * 512) is not { } spot || spot.Cube.Decors.Count >= IslandDecors.MaxPerCubeRaceTrack) { made.Add($"stretch {r}: its cube is full"); continue; }
            var height = (float)(l.Top - l.Ground);
            var along = new System.Numerics.Vector3((float)l.Tx, 0, (float)l.Tz); var outward = new System.Numerics.Vector3((float)l.Nx, 0, (float)l.Nz);
            var pts = new List<System.Numerics.Vector3>(); var faces = new List<LbaBodyStudio.Face>();
            foreach (var s in new[] { 1f, -1f })
                RaceTrackPipes.Box(pts, faces, along * s * (LadderHalf - LadderRail), along * LadderRail, outward * LadderRail, 0, height, RaceTrackPipes.SupportLight, RaceTrackPipes.SupportDark, RaceTrackPipes.SupportTop);
            for (var y = LadderRung; y < height - 60; y += LadderRung)
                RaceTrackPipes.Box(pts, faces, System.Numerics.Vector3.Zero, along * (LadderHalf - LadderRail), outward * (LadderRail * 0.6f), y, y + 50, RaceTrackPipes.SupportLight, RaceTrackPipes.SupportDark, RaceTrackPipes.SupportTop);
            var body = o.NewBodyBase + report.NewBodies.Count;
            report.NewBodies.Add(RaceTrackPipes.Write(pts, faces, true));
            var decor = IslandDecors.Blank(body, spot.X, (int)Math.Round(l.Ground), spot.Z, 0);
            int halfX = (int)Math.Round(Math.Abs(l.Tx) * LadderHalf + Math.Abs(l.Nx) * LadderThick), halfZ = (int)Math.Round(Math.Abs(l.Tz) * LadderHalf + Math.Abs(l.Nz) * LadderThick);
            decor.XMin = spot.X - halfX; decor.XMax = spot.X + halfX; decor.ZMin = spot.Z - halfZ; decor.ZMax = spot.Z + halfZ;
            decor.YMin = (int)Math.Round(l.Ground); decor.YMax = (int)Math.Round(l.Top);
            spot.Cube.Decors.Add(decor);
            // (the zone: from the ladder's face out, along its width, from under its foot to the road's top)
            double faceX = l.FootX + l.Nx * LadderThick / 512.0, faceZ = l.FootZ + l.Nz * LadderThick / 512.0;
            double farX = l.FootX + l.Nx * (LadderZoneOut - LadderOut), farZ = l.FootZ + l.Nz * (LadderZoneOut - LadderOut);
            int zx0 = (int)Math.Round((Math.Min(faceX, farX) - Math.Abs(l.Tx) * LadderZoneAlong) * 512), zx1 = (int)Math.Round((Math.Max(faceX, farX) + Math.Abs(l.Tx) * LadderZoneAlong) * 512);
            int zz0 = (int)Math.Round((Math.Min(faceZ, farZ) - Math.Abs(l.Tz) * LadderZoneAlong) * 512), zz1 = (int)Math.Round((Math.Max(faceZ, farZ) + Math.Abs(l.Tz) * LadderZoneAlong) * 512);
            report.Ladders.Add((zx0, zz0, zx1, zz1, (int)Math.Round(l.Ground) - 256, (int)Math.Round(l.Top), l.FootX, l.FootZ, l.Nx, l.Nz));
            made.Add($"stretch {r} ({landing[r]} cells to land on): a ladder at cell ({l.FootX:0.0}, {l.FootZ:0.0}), from {l.Ground:0} up {l.Top - l.Ground:0} to the road, facing ({l.Nx:0.#}, {l.Nz:0.#})");
        }
        report.Notes.Add($"ladders: {regions} stretches of walkable ground about the raised road, {landing.Count} that a jump off it lands on; " + string.Join("; ", made));
    }

    // RaceTrackIsland.GarageTent (the White Leaf Desert, 2026-11-08; the user, 2026-11-07: "a massive tent with the racers inside working on
    // their cars ... the large sand area to the left of the track just after the start line"): a striped marquee, its long side along the
    // road, its front open to it. Its place: from the start line on along the lap, the first spot on the driver's left -- a little out past
    // every road's verge -- whose whole floor is walkable ground (not the sea), about level, with nothing of the island's standing on it.
    // Square to the island's axes (its walls' solid boxes are). The roof's cloth faces down only -- seen from under it, not from the
    // camera over it, which looks into the tent as into the game's rooms with their ceilings off -- the valance, the gables and the back
    // and end walls both ways. Three decors: the tent (its solid box the back wall) and its two end walls (theirs each). report.Garage:
    // where it stands, for the story's people and cars in it.
    private const double TentLong = 10, TentDeep = 6, TentOut = 2.5;   // cells: along the road, back from it; past the verge
    private const double TentKerbClear = 1.0;                          // (its floor's grey no nearer a road's verge than this: cells)
    private const float TentEave = 2100, TentRidge = 3400, TentValance = 380, TentPole = 45, TentWall = 40;
    // (the tent's cells, for painting its floor)
    private sealed class TentCells(IEnumerable<(int Gx, int Gz)> cells) : IslandRegion
    {
        private readonly List<(int Gx, int Gz)> list = cells.ToList();
        public override IEnumerable<(int Gx, int Gz, double Weight)> Vertices(IslandFile island) => list.Select(c => (c.Gx, c.Gz, 1.0));
        public override (double Gx, double Gz) Center => list.Count == 0 ? (0, 0) : (list.Average(c => c.Gx), list.Average(c => c.Gz));
    }
    private static void GarageTent(IslandFile island, RaceTrackOptions o, RaceTrackReport report)
    {
        if (report.StartLine.Count == 0 || report.LapX.Length < 8 || o.NewBodyBase < 0) { report.Notes.Add("garage tent: no start line or lap, or no new bodies here"); return; }
        var s = report.StartLine[0];
        // (square to the island: the road's way at the start line rounded to the nearest axis; the driver's left of it)
        double ax = Math.Abs(s.DirX) >= Math.Abs(s.DirZ) ? Math.Sign(s.DirX) : 0, az = ax == 0 ? Math.Sign(s.DirZ) : 0;
        double lx = -az, lz = ax;
        // (or where the island says, the size it says: the way to its back given, along the road square to it)
        var fixedAt = o.Island.GarageAt;
        double tentLong = TentLong, tentDeep = TentDeep;
        if (fixedAt is { } fa) { tentLong = fa.Long; tentDeep = fa.Deep; lx = fa.BackX; lz = fa.BackZ; ax = -lz; az = lx; }
        // (taller as it's deeper: the ridge over the middle; the eaves high enough to drive under)
        float eave = fixedAt is null ? TentEave : 2600f, ridge = fixedAt is null ? TentRidge : eave + (float)Math.Min(3000, 220 * tentDeep);
        var bays = fixedAt?.Bays ?? 0;
        // (a bay: from the back wall this far towards the front, the cars' way out in front of them)
        var bayDeep = Math.Min(10.0, tentDeep * 0.5);
        double Ground(double x, double z) => IslandOps.Altitude(island, x * 512, z * 512) ?? -1;
        bool Floor(double x, double z)
        {
            int gx = (int)Math.Floor(x), gz = (int)Math.Floor(z);
            if (gx < 0 || gz < 0 || island.CubeAt(gx / IslandCube.Cells, gz / IslandCube.Cells) is not { HasPolygons: true } cube) return false;
            int cx = gx % IslandCube.Cells, cz = gz % IslandCube.Cells;
            var a = new IslandPolygon(cube.Polygon(cx, cz, 0)); var b = new IslandPolygon(cube.Polygon(cx, cz, 1));
            static bool Deadly(int cj) => cj is 1 or 9 or 11 or 13 or 14 or 15;
            return !a.Col && !b.Col && !Deadly(a.CodeJeu) && !Deadly(b.CodeJeu);
        }
        double Off(double x, double z)
        {
            if (report.Roads.Count == 0) return report.DistanceToRoad(x, z) - 5;
            var off = double.MaxValue;
            foreach (var r in report.Roads)
                for (var i = 0; i < r.X.Length; i++) off = Math.Min(off, Math.Sqrt((r.X[i] - x) * (r.X[i] - x) + (r.Z[i] - z) * (r.Z[i] - z)) - r.VergeHalf);
            return off;
        }
        // (the island's decors standing a walker's height over the ground, by cell)
        var built = new HashSet<(int, int)>();
        foreach (var (cx, cz, cube) in IslandOps.CubeCells(island))
            foreach (var d in cube.Decors.Where(d => d.YMax >= d.YMin))
            {
                int x0 = (int)Math.Floor((cx * IslandFile.CubeSize + d.XMin) / 512.0), x1 = (int)Math.Floor((cx * IslandFile.CubeSize + d.XMax - 1) / 512.0);
                int z0 = (int)Math.Floor((cz * IslandFile.CubeSize + d.ZMin) / 512.0), z1 = (int)Math.Floor((cz * IslandFile.CubeSize + d.ZMax - 1) / 512.0);
                if (Math.Abs((x0 + x1) / 2.0 - s.X) > 60 || Math.Abs((z0 + z1) / 2.0 - s.Z) > 60 || (x1 - x0 + 1) * (z1 - z0 + 1) > 4096) continue;
                for (var gz = z0; gz <= z1; gz++)
                for (var gx = x0; gx <= x1; gx++)
                {
                    var g = Ground(gx + 0.5, gz + 0.5);
                    if (d.YMin < g + 600 && d.YMax > g + 100) built.Add((gx, gz));
                }
            }
        // along the lap from the start line, out to the left
        var n = report.LapX.Length;
        var first = Enumerable.Range(0, n).MinBy(i => (report.LapX[i] - s.X) * (report.LapX[i] - s.X) + (report.LapZ[i] - s.Z) * (report.LapZ[i] - s.Z));
        var step = (report.LapX[(first + 1) % n] - report.LapX[first]) * s.DirX + (report.LapZ[(first + 1) % n] - report.LapZ[first]) * s.DirZ >= 0 ? 1 : -1;
        (double X, double Z, double Y)? best = null;
        var walked = 0.0;
        int noFloor = 0, onBuilt = 0, nearRoad = 0, low = 0;
        // (the ground there levelled for it: the user, 2026-11-08, "If the ground ... isn't flat enough... level it", "Just leave the track
        // unchanged" -- of the spots that fit, the levellest; the first level enough as it is ends the search)
        var bestSpread = double.MaxValue;
        var level = false;
        if (fixedAt is { } given)
        {
            var heights = new List<double>();
            for (var u = -tentLong / 2; u <= tentLong / 2; u += 1)
            for (var v = -tentDeep / 2; v <= tentDeep / 2; v += 1)
                heights.Add(Ground(given.X + ax * u + lx * v, given.Z + az * u + lz * v));
            heights.Sort();
            bestSpread = heights[^1] - heights[0];
            // (its floor at the ground's middle height across it: the Desert's, 598 -- the low sand by the road 170-255 as the island had
            // it, the road's verge raised to 900-1000 by the track beside it, a dune 1870 in the middle, the beach 0 at its east end. Its
            // front's own height, 255, left the road's verge 700 over it; the road's, a platform 700 over the beach)
            best = (given.X, given.Z, heights[heights.Count / 2]);
            level = true;
        }
        for (int k = 0, i = first; k < n && walked < 40 && !level && fixedAt is null; k++, i = ((i + step) % n + n) % n)
        {
            var j = ((i + step) % n + n) % n;
            walked += Math.Sqrt((report.LapX[j] - report.LapX[i]) * (report.LapX[j] - report.LapX[i]) + (report.LapZ[j] - report.LapZ[i]) * (report.LapZ[j] - report.LapZ[i]));
            if (walked < 3 || report.LapRaised?[i] == true) continue;
            for (var out_ = 2.0; out_ <= 30 && !level; out_ += 0.5)
            {
                double mx = report.LapX[i] + lx * (out_ + tentDeep / 2), mz = report.LapZ[i] + lz * (out_ + tentDeep / 2);
                var heights = new List<double>();
                var fits = true;
                for (var u = -tentLong / 2 - 0.5; u <= tentLong / 2 + 0.5 && fits; u += 0.5)
                for (var v = -tentDeep / 2 - 0.5; v <= tentDeep / 2 + 0.5 && fits; v += 0.5)
                {
                    double px = mx + ax * u + lx * v, pz = mz + az * u + lz * v;
                    if (!Floor(px, pz)) { noFloor++; fits = false; break; }
                    if (built.Contains(((int)Math.Floor(px), (int)Math.Floor(pz)))) { onBuilt++; fits = false; break; }
                    if (Off(px, pz) < TentOut) { nearRoad++; fits = false; break; }
                    var g = Ground(px, pz);
                    if (g < 200) { low++; fits = false; break; }
                    heights.Add(g);
                }
                if (!fits) continue;
                heights.Sort();
                var spread = heights[^1] - heights[0];
                if (spread < bestSpread) { bestSpread = spread; best = (mx, mz, heights[heights.Count / 2]); level = spread <= 120; }
            }
        }
        if (best is not { } at) { report.Notes.Add($"garage tent: no room on the left of the road within 40 cells of the start line (spots tried: {noFloor} not ground, {onBuilt} with something standing, {nearRoad} on a road, {low} under the sea's height)"); return; }
        if (IslandDecors.Locate(island, at.X * 512, at.Z * 512) is not { } spot || spot.Cube.Decors.Count + 6 > IslandDecors.MaxPerCubeRaceTrack) { report.Notes.Add("garage tent: its cube is full"); return; }
        // the ground levelled: its floor (and a cell round it) at the middle height of what was there, sloping back to the ground as it was
        // over the next Blend cells; no point within a cell of a road's verge moved (the track as it is)
        const double Blend = 3;
        var levelled = 0;
        {
            double hu = tentLong / 2 + 1, hv = tentDeep / 2 + 1;
            int x0 = (int)Math.Floor(at.X - hu - hv - Blend), x1 = (int)Math.Ceiling(at.X + hu + hv + Blend);
            int z0 = (int)Math.Floor(at.Z - hu - hv - Blend), z1 = (int)Math.Ceiling(at.Z + hu + hv + Blend);
            for (var gz = z0; gz <= z1; gz++)
            for (var gx = x0; gx <= x1; gx++)
            {
                if (island.HeightAt(gx, gz) is not { } was || Off(gx, gz) < 1) continue;
                double du = Math.Abs((gx - at.X) * ax + (gz - at.Z) * az) - hu, dv = Math.Abs((gx - at.X) * lx + (gz - at.Z) * lz) - hv;
                var past = Math.Max(Math.Max(du, dv), 0);
                if (past >= Blend) continue;
                var t = past / Blend;
                var want = (int)Math.Round(at.Y + (was - at.Y) * t * t * (3 - 2 * t));
                if (want == was) continue;
                island.SetHeight(gx, gz, want);
                levelled++;
            }
        }
        // the ground under it painted the road's grey (the start line's own cell's texture): only its bays' mats were grey, a little over the
        // sand, and the sand showed through between and under them -- the user, 2026-11-13, "make sure the floor under the garage is a solid
        // grey without patches of sand coming through"
        if (report.StartLine.Count > 0 && IslandGround.Pick(island, (int)Math.Floor(report.StartLine[0].X + report.StartLine[0].DirX * 3), (int)Math.Floor(report.StartLine[0].Z + report.StartLine[0].DirZ * 3), 0) is { } asphalt)
        {
            // (a cell past the tent all round: the sand between its walls' foot and the painted cells showed -- the user, 2026-11-14)
            double hu = tentLong / 2 + 1.5, hv = tentDeep / 2 + 1.5;
            var under = new List<(int, int)>();
            // (none at a road's verge: its corner by the lap covered the road's red and white kerb -- the user, 2026-11-16, "A patch of the
            // garage ground spills onto the race track, we just need to trim this corner so it doesn't cover the red/white line")
            var trimmed = 0;
            var inside = new List<(int X, int Z)>();
            for (var gz = (int)Math.Floor(at.Z - hu - hv); gz <= (int)Math.Ceiling(at.Z + hu + hv); gz++)
            for (var gx = (int)Math.Floor(at.X - hu - hv); gx <= (int)Math.Ceiling(at.X + hu + hv); gx++)
            {
                double cx = gx + 0.5 - at.X, cz = gz + 0.5 - at.Z;
                if (Math.Abs(cx * ax + cz * az) > hu || Math.Abs(cx * lx + cz * lz) > hv) continue;
                inside.Add((gx, gz));
                if (Off(gx + 0.5, gz + 0.5) < TentKerbClear) { trimmed++; continue; }
                under.Add((gx, gz));
            }
            if (trimmed > 0) report.Notes.Add($"garage tent: {trimmed} of its floor's cells left the sand's, by a road's verge");
            var painted = IslandGround.Paint(island, new TentCells(under), asphalt, PolygonFields.All);
            report.Notes.Add($"garage tent: its floor the road's grey ({painted} ground triangles, {under.Count} cells)");
            // (and no wall across its floor: the island's own ground had a line of blocking cells (Col) where the tent stands -- cube (8,11)'s
            // cell row 25, x 24-63 -- and Twinsen walked into it between every two bays at the lifts' depth, the user, 2026-11-20: "some of
            // the stands appear to have invisible blocks between them stopping Twinsen from walking through")
            var opened = 0;
            foreach (var (gx, gz) in inside)
            {
                if (island.CubeAt(gx / IslandCube.Cells, gz / IslandCube.Cells) is not { HasPolygons: true } cube) continue;
                int x = gx % IslandCube.Cells, z = gz % IslandCube.Cells;
                for (var half = 0; half < 2; half++)
                {
                    var p = new IslandPolygon(cube.Polygon(x, z, half));
                    if (!p.Col) continue;
                    cube.SetPolygon(x, z, half, p.With(col: false).Raw);
                    opened++;
                }
            }
            if (opened > 0) report.Notes.Add($"garage tent: {opened} blocking ground triangles across its floor opened");
        }

        // the tent, round its middle on the ground: `along` the road's way, `back` away from the road (the front open towards it)
        var along = new System.Numerics.Vector3((float)ax, 0, (float)az); var back = new System.Numerics.Vector3((float)lx, 0, (float)lz);
        float hl = (float)(tentLong * 256), hd = (float)(tentDeep * 256);
        const int Red = 66, White = 62, Pole = 57, PoleDark = 54, Top = 55;
        var pts = new List<System.Numerics.Vector3>(); var faces = new List<LbaBodyStudio.Face>();
        int P(System.Numerics.Vector3 v) { pts.Add(v); return pts.Count - 1; }
        // (a quad seen from `from`'s side, or from both; lit red, flat white)
        void Quad(System.Numerics.Vector3 a, System.Numerics.Vector3 b, System.Numerics.Vector3 c, System.Numerics.Vector3 d, int colour, System.Numerics.Vector3? from)
        {
            var q = new[] { P(a), P(b), P(c), P(d) };
            var normal = System.Numerics.Vector3.Cross(b - a, c - a);
            var material = colour == White ? 0 : -1;
            if (from is { } f) { faces.Add(new LbaBodyStudio.Face(System.Numerics.Vector3.Dot(normal, f) >= 0 ? q : q.Reverse().ToArray(), colour, Material: material)); return; }
            faces.Add(new LbaBodyStudio.Face(q, colour, Material: material)); faces.Add(new LbaBodyStudio.Face(q.Reverse().ToArray(), colour, Material: material));
        }
        void Tri(System.Numerics.Vector3 a, System.Numerics.Vector3 b, System.Numerics.Vector3 c, int colour)
        {
            var q = new[] { P(a), P(b), P(c) };
            var material = colour == White ? 0 : -1;
            faces.Add(new LbaBodyStudio.Face(q, colour, Material: material)); faces.Add(new LbaBodyStudio.Face(q.Reverse().ToArray(), colour, Material: material));
        }
        System.Numerics.Vector3 At(float u, float v, float y) => along * u + back * v + new System.Numerics.Vector3(0, y, 0);
        var Stripes = Math.Max(14, (int)Math.Round(tentLong * 1.4 / 2) * 2);
        // poles: the four corners and the back's middle, up to the eaves; the ridge's two up to it
        var backPoles = bays > 0 ? Enumerable.Range(0, bays + 1).Select(k => -hl + 2 * hl * k / bays).ToArray() : new[] { -hl, 0f, hl };
        foreach (var u in backPoles) RaceTrackPipes.Box(pts, faces, At(u, hd, 0), along * TentPole, back * TentPole, 0, eave, Pole, PoleDark, Top);
        foreach (var u in new[] { -hl, hl }) RaceTrackPipes.Box(pts, faces, At(u, -hd, 0), along * TentPole, back * TentPole, 0, eave, Pole, PoleDark, Top);
        foreach (var u in new[] { -hl, hl }) RaceTrackPipes.Box(pts, faces, At(u, 0, 0), along * TentPole, back * TentPole, 0, ridge, Pole, PoleDark, Top);
        // the roof: two slopes from the eaves up to the ridge, in stripes across, seen from under it only
        for (var k = 0; k < Stripes; k++)
        {
            float u0 = -hl + 2 * hl * k / Stripes, u1 = -hl + 2 * hl * (k + 1) / Stripes;
            var colour = k % 2 == 0 ? Red : White;
            Quad(At(u0, -hd, eave), At(u1, -hd, eave), At(u1, 0, ridge), At(u0, 0, ridge), colour, -System.Numerics.Vector3.UnitY);
            Quad(At(u0, hd, eave), At(u1, hd, eave), At(u1, 0, ridge), At(u0, 0, ridge), colour, -System.Numerics.Vector3.UnitY);
            // the valance along the front and the back: a striped band hanging from the eaves
            Quad(At(u0, -hd, eave), At(u1, -hd, eave), At(u1, -hd, eave - TentValance), At(u0, -hd, eave - TentValance), colour, null);
            // the back wall, down to the ground -- with a place given, seen from inside only, as the roof is from under it: the Desert's
            // opens north to the road and the game's camera looks north from behind its back, through it into the tent (its solid box
            // still stops a walker)
            Quad(At(u0, hd, eave), At(u1, hd, eave), At(u1, hd, 0), At(u0, hd, 0), colour, fixedAt is null ? null : -back);
        }
        // the gables and the end walls, in stripes from the front back (the front half of each end open: a way in)
        foreach (var u in new[] { -hl, hl })
        {
            Tri(At(u, -hd, eave), At(u, hd, eave), At(u, 0, ridge), Red);
            var ends = Math.Max(6, (int)Math.Round(tentDeep / 2) * 2);
            for (var k = 0; k < ends; k++)
            {
                float v0 = -hd + 2 * hd * k / ends, v1 = -hd + 2 * hd * (k + 1) / ends;
                var colour = k % 2 == 0 ? White : Red;
                var bottom = k < ends / 2 ? eave - TentValance : 0;
                Quad(At(u, v0, eave), At(u, v1, eave), At(u, v1, bottom), At(u, v0, bottom), colour, null);
            }
        }
        if (bays > 0)
        {
            // (the lines 24 over the ground: the ground under the tent is the road's grey, and the bays' grey pads 8 over it flickered with it
            // as Twinsen moved, the sand showing through -- the user, 2026-11-14; the pads gone, the lines lifted clear of it)
            float w = 2 * hl / bays, depth = (float)(bayDeep * 512), line = 70, lift = 22;
            // (in tiles a cell across at most: the engine leaves out a whole polygon with a corner behind the camera, and the game's camera
            // stands over the tent's back wall, where the pads and lines begin -- as one polygon each they were never seen)
            void Up(System.Numerics.Vector3 a, System.Numerics.Vector3 b, System.Numerics.Vector3 c2, System.Numerics.Vector3 d, int colour)
            {
                int nu = Math.Max(1, (int)Math.Ceiling((b - a).Length() / 512)), nv = Math.Max(1, (int)Math.Ceiling((d - a).Length() / 512));
                System.Numerics.Vector3 Pt(int i, int j) => a + (b - a) * i / nu + (d - a) * j / nv;
                for (var j = 0; j < nv; j++)
                for (var i = 0; i < nu; i++)
                    Quad(Pt(i, j), Pt(i + 1, j), Pt(i + 1, j + 1), Pt(i, j + 1), colour, System.Numerics.Vector3.UnitY);
            }
            for (var k = 0; k < bays; k++)
            {
                float u0 = -hl + w * k, u1 = u0 + w, uc = (u0 + u1) / 2;
                // the front line, either side of the way out
                Up(At(u0, hd - depth, lift + 2), At(uc - w * 0.3f, hd - depth, lift + 2), At(uc - w * 0.3f, hd - depth - line, lift + 2), At(u0, hd - depth - line, lift + 2), White);
                Up(At(uc + w * 0.3f, hd - depth, lift + 2), At(u1, hd - depth, lift + 2), At(u1, hd - depth - line, lift + 2), At(uc + w * 0.3f, hd - depth - line, lift + 2), White);
            }
            for (var k = 0; k <= bays; k++)
            {
                float u = -hl + w * k;
                Up(At(u - line / 2, hd, lift + 2), At(u + line / 2, hd, lift + 2), At(u + line / 2, hd - depth - line, lift + 2), At(u - line / 2, hd - depth - line, lift + 2), White);
            }
        }
        // (in parts, each a body of its own within the engine's points and polygons -- Body.Limit, 550: the Desert's 38-cell tent is three)
        var partBodies = new List<int>();
        {
            var pp = new List<System.Numerics.Vector3>(); var pf = new List<LbaBodyStudio.Face>(); var map = new Dictionary<int, int>();
            void Flush()
            {
                if (pf.Count == 0) return;
                partBodies.Add(o.NewBodyBase + report.NewBodies.Count);
                report.NewBodies.Add(RaceTrackPipes.Write(pp, pf, true));
                pp = new List<System.Numerics.Vector3>(); pf = new List<LbaBodyStudio.Face>(); map = new Dictionary<int, int>();
            }
            foreach (var face in faces)
            {
                var fresh = face.Points.Distinct().Count(i => !map.ContainsKey(i));
                if (pp.Count + fresh > 520 || pf.Count + 1 > 520) Flush();
                var mapped = face.Points.Select(i => { if (!map.TryGetValue(i, out var j)) { j = pp.Count; pp.Add(pts[i]); map[i] = j; } return j; }).ToArray();
                pf.Add(face with { Points = mapped });
            }
            Flush();
        }
        var tent = partBodies[0];
        var floor = (int)Math.Round(at.Y);
        // (its solid boxes, world units round the spot: the back wall's, and each end wall's back half)
        (int X0, int Z0, int X1, int Z1) Slab(float u0, float v0, float u1, float v1)
        {
            var a = At(u0, v0, 0); var b = At(u1, v1, 0);
            return ((int)Math.Round(Math.Min(a.X, b.X)), (int)Math.Round(Math.Min(a.Z, b.Z)), (int)Math.Round(Math.Max(a.X, b.X)), (int)Math.Round(Math.Max(a.Z, b.Z)));
        }
        // (the tent drawn from its middle's cube -- it may reach over into the next: the sand by the Desert's start does -- its own box the
        // back wall's middle pole; the walls' solid boxes each split by cube, a decor of a tiny body in each cube it reaches)
        var tentDecor = IslandDecors.Blank(tent, spot.X, floor, spot.Z, 0);
        var mid = Slab(-TentPole, hd - TentPole, TentPole, hd + TentPole);
        tentDecor.XMin = spot.X + mid.X0; tentDecor.XMax = spot.X + mid.X1; tentDecor.ZMin = spot.Z + mid.Z0; tentDecor.ZMax = spot.Z + mid.Z1;
        tentDecor.YMin = floor; tentDecor.YMax = floor + (int)eave;
        if (fixedAt is not null)
        {
            // (a tent this big drawn only, its box over its whole floor, its top under its bottom: drawn while any corner of it is in view
            // -- a game decor is drawn only with its middle in view, and from the start line its middle could be off the picture while its
            // front filled it (DECORS.CPP). Its walls' boxes, below, are what stop a walker)
            var all = Slab(-hl, -hd, hl, hd);
            tentDecor.XMin = spot.X + all.X0; tentDecor.XMax = spot.X + all.X1; tentDecor.ZMin = spot.Z + all.Z0; tentDecor.ZMax = spot.Z + all.Z1;
            tentDecor.YMin = floor + (int)ridge; tentDecor.YMax = floor;
        }
        spot.Cube.Decors.Add(tentDecor);
        // (its other parts: the same place and box)
        foreach (var part in partBodies.Skip(1))
        {
            var d = IslandDecors.Blank(part, spot.X, floor, spot.Z, 0);
            d.XMin = tentDecor.XMin; d.XMax = tentDecor.XMax; d.ZMin = tentDecor.ZMin; d.ZMax = tentDecor.ZMax; d.YMin = tentDecor.YMin; d.YMax = tentDecor.YMax;
            spot.Cube.Decors.Add(d);
        }
        var stub = o.NewBodyBase + report.NewBodies.Count;
        {
            var wp = new List<System.Numerics.Vector3>(); var wf = new List<LbaBodyStudio.Face>();
            RaceTrackPipes.Box(wp, wf, System.Numerics.Vector3.Zero, along * 4, back * 4, 0, 8, Pole, PoleDark, Top);
            report.NewBodies.Add(RaceTrackPipes.Write(wp, wf, true));
        }
        var walls = 0;
        void Solid((int X0, int Z0, int X1, int Z1) box)
        {
            // (world units)
            double wx0 = at.X * 512 + box.X0, wx1 = at.X * 512 + box.X1, wz0 = at.Z * 512 + box.Z0, wz1 = at.Z * 512 + box.Z1;
            for (var cxi = (int)Math.Floor(wx0 / IslandFile.CubeSize); cxi <= (int)Math.Floor((wx1 - 1) / IslandFile.CubeSize); cxi++)
            for (var czi = (int)Math.Floor(wz0 / IslandFile.CubeSize); czi <= (int)Math.Floor((wz1 - 1) / IslandFile.CubeSize); czi++)
            {
                double x0 = Math.Max(wx0, cxi * IslandFile.CubeSize), x1 = Math.Min(wx1, (cxi + 1) * IslandFile.CubeSize - 1);
                double z0 = Math.Max(wz0, czi * IslandFile.CubeSize), z1 = Math.Min(wz1, (czi + 1) * IslandFile.CubeSize - 1);
                if (IslandDecors.Locate(island, (x0 + x1) / 2, (z0 + z1) / 2) is not { } c || c.Cube.Decors.Count >= IslandDecors.MaxPerCubeRaceTrack) continue;
                int lx0 = (int)Math.Round(x0 - cxi * IslandFile.CubeSize), lx1 = (int)Math.Round(x1 - cxi * IslandFile.CubeSize);
                int lz0 = (int)Math.Round(z0 - czi * IslandFile.CubeSize), lz1 = (int)Math.Round(z1 - czi * IslandFile.CubeSize);
                var d = IslandDecors.Blank(stub, (lx0 + lx1) / 2, floor, (lz0 + lz1) / 2, 0);
                d.XMin = lx0; d.XMax = lx1; d.ZMin = lz0; d.ZMax = lz1; d.YMin = floor; d.YMax = floor + (int)eave;
                c.Cube.Decors.Add(d);
                walls++;
            }
        }
        Solid(Slab(-hl, hd - TentWall, hl, hd + TentWall));
        foreach (var u in new[] { -hl, hl }) Solid(Slab(u - TentWall, 0, u + TentWall, hd));
        report.Garage = (at.X, at.Z, at.Y, ax, az, -lx, -lz);
        report.GarageSize = (tentLong, tentDeep, bays, bayDeep);
        report.Notes.Add($"garage tent: at cell ({at.X:0.0}, {at.Z:0.0}), its floor {floor} (the ground {bestSpread:0} high across it, {levelled} points levelled), {tentLong} by {tentDeep} cells, along ({ax}, {az}), open to the road ({-lx}, {-lz})" + (fixedAt is null ? "" : $", where the island says, {bays} cars' bays {bayDeep:0.#} cells deep along its back"));
    }

    // RaceTrackIsland.GateSill: a gateway walked through again (the White Leaf Desert's School of Magic, 2026-11-07). The gate is the decors
    // whose origin is within a cell of its column and rows; the sill the highest of their origins (where the ground's following left the
    // leaves); each of them set on it (the lintel, floating over its origin, was left behind at the island's old height, a head's height
    // over the old floor and so under the raised one's); the ground under the gate the sill; along the passage's rows straight ramps from
    // the sill out to column Out and in to column In, those two columns as they are -- no vertex by the road lowered.
    private static void GateSill(IslandFile island, RoadIndex index, Func<RoadHit, double> roadEdge, (int X, int Z0, int Z1, int Out, int In) g, RaceTrackReport report)
    {
        var gate = new List<IslandDecor>();
        foreach (var (cx, cz, cube) in IslandOps.CubeCells(island))
            foreach (var d in cube.Decors)
            {
                double ox = cx * IslandCube.Cells + d.X / 512.0, oz = cz * IslandCube.Cells + d.Z / 512.0;
                if (Math.Abs(ox - (g.X + 0.5)) <= 1 && oz >= g.Z0 - 1 && oz <= g.Z1 + 1) gate.Add(d);
            }
        if (gate.Count == 0) { report.Notes.Add($"the gate at column {g.X}: no decors there -- left as it is"); return; }
        var sill = gate.Max(d => d.Y);
        foreach (var d in gate)
        {
            var up = sill - d.Y;
            d.Y += up; d.YMin += up; d.YMax += up;
        }
        var set = 0; var kept = 0;
        void Put(int x, int z, double h)
        {
            if (island.HeightAt(x, z) is not { } was) return;
            var want = (int)Math.Round(h);
            if (want == was) return;
            if (want < was && index.Near(x, z, 14, 4).Any(hit => hit.Dist <= roadEdge(hit) + OwnRimClear)) { kept++; return; }
            island.SetHeight(x, z, want);
            set++;
        }
        for (var z = g.Z0; z <= g.Z1; z++)
        {
            Put(g.X, z, sill); Put(g.X + 1, z, sill);
            if (z == g.Z0 || z == g.Z1) continue;
            if (island.HeightAt(g.Out, z) is { } outer)
                for (var x = g.X + 2; x < g.Out; x++) Put(x, z, sill + (outer - sill) * (double)(x - g.X - 1) / (g.Out - g.X - 1));
            if (island.HeightAt(g.In, z) is { } inner)
                for (var x = g.In + 1; x < g.X; x++) Put(x, z, inner + (sill - inner) * (double)(x - g.In) / (g.X - g.In));
        }
        report.Notes.Add($"the gate at column {g.X}: its {gate.Count} decors on a sill at {sill}, {set} ground corners set to it and its ramps" +
                         (kept > 0 ? $" ({kept} by the road left as they are)" : ""));
    }

    // The island's own decors its record says go whatever the road does (RaceTrackIsland.DropDecors): the pieces placed at each origin.
    private static void DropDecors(IslandFile island, RaceTrackOptions o, RaceTrackReport report)
    {
        foreach (var (cx, cz, x, z) in o.Island.DropDecors ?? Array.Empty<(int, int, int, int)>())
        {
            if (island.CubeAt(cx, cz) is not { } cube) continue;
            foreach (var d in cube.Decors.Where(d => d.X == x && d.Z == z).ToList())
            {
                // (and the dark patch painted under it, where the island's record says: RaceTrackIsland.DropShadows)
                if (o.Island.DropShadows)
                    report.Notes.Add($"decor body {d.Body & 0xFFFF}'s baked shadow lifted ({IslandBake.LiftFootprintShadow(island, cx, cz, d, BakeOptions.For(cube))} vertices)");
                cube.Decors.Remove(d);
                report.Removed.Add((cx, cz, d.Body & 0xFFFF, "dropped"));
                report.DecorsRemoved++;
                report.Notes.Add($"decor body {d.Body & 0xFFFF} at ({x}, {z}) in cube ({cx},{cz}) taken away (the island's record says so)");
            }
        }
        foreach (var (cx, cz, x, z, tx, tz) in o.Island.MoveDecors ?? Array.Empty<(int, int, int, int, int, int)>())
        {
            if (island.CubeAt(cx, cz) is not { } cube) continue;
            foreach (var d in cube.Decors.Where(d => d.X == x && d.Z == z).ToList())
            {
                d.MoveTo(tx, d.Y, tz);
                report.Notes.Add($"decor body {d.Body & 0xFFFF} at ({x}, {z}) in cube ({cx},{cz}) moved to ({tx}, {tz}) (the island's record says so)");
            }
        }
        foreach (var (cx, cz, x, z, tx, tz) in o.Island.MoveDecorsShaded ?? Array.Empty<(int, int, int, int, int, int)>())
        {
            if (island.CubeAt(cx, cz) is not { } cube) continue;
            foreach (var d in cube.Decors.Where(d => d.X == x && d.Z == z).ToList())
            {
                var (depth, lifted, painted) = IslandBake.MoveDecorShaded(island, cx, cz, d, tx, tz, BakeOptions.For(cube));
                report.Notes.Add($"decor body {d.Body & 0xFFFF} at ({x}, {z}) in cube ({cx},{cz}) moved to ({tx}, {tz}) with its shadow (depth {depth}: " +
                                 $"{lifted} vertices lifted, {painted} painted) (the island's record says so)");
            }
        }
        foreach (var (fromX, toX, z0, z1) in o.Island.CopyGroundVertices ?? Array.Empty<(int, int, int, int)>())
        {
            var n = 0;
            for (var gz = z0; gz <= z1; gz++)
            {
                if (island.CubeAt(fromX / IslandCube.Cells, gz / IslandCube.Cells) is not { } from || island.CubeAt(toX / IslandCube.Cells, gz / IslandCube.Cells) is not { } to) continue;
                int fx = fromX % IslandCube.Cells, tx = toX % IslandCube.Cells, z = gz % IslandCube.Cells;
                to.Heights[z * IslandCube.Vertices + tx] = from.Heights[z * IslandCube.Vertices + fx];
                to.Intensity[z * IslandCube.Vertices + tx] = from.Intensity[z * IslandCube.Vertices + fx];
                n++;
            }
            report.Notes.Add($"the ground's vertices along x {fromX} copied onto x {toX}, rows {z0}-{z1} ({n}) (the island's record says so)");
        }
        foreach (var (fromX, toX, z0, z1) in o.Island.CopyGroundCells ?? Array.Empty<(int, int, int, int)>())
        {
            var n = 0;
            for (var gz = z0; gz <= z1; gz++)
                for (var half = 0; half < 2; half++)
                {
                    if (IslandGround.Pick(island, fromX, gz, half) is not { } sample || island.CubeAt(toX / IslandCube.Cells, gz / IslandCube.Cells) is not { HasPolygons: true } to) continue;
                    int x = toX % IslandCube.Cells, z = gz % IslandCube.Cells;
                    var polygon = new IslandPolygon(to.Polygon(x, z, half)).With(bank: sample.Polygon.Bank, texFlag: sample.Polygon.TexFlag, polyFlag: sample.Polygon.PolyFlag,
                        sampleStep: sample.Polygon.SampleStep, codeJeu: sample.Polygon.CodeJeu, diagonal: sample.Polygon.Diagonal);
                    if (sample.Texture is not null)
                        polygon = island.WithGroundTexture(polygon, island.GroundTextureOf(sample.Polygon).Page, IslandGround.TextureIndexFor(to, sample.Texture));
                    to.SetPolygon(x, z, half, polygon.Raw);
                    n++;
                }
            report.Notes.Add($"the ground's cells along x {fromX} copied onto x {toX}, rows {z0}-{z1} ({n} triangles) (the island's record says so)");
        }
        foreach (var (cx, cz, x, z, dx, dz) in o.Island.CopyDecors ?? Array.Empty<(int, int, int, int, int, int)>())
        {
            if (island.CubeAt(cx, cz) is not { } cube) continue;
            foreach (var d in cube.Decors.Where(d => d.X == x && d.Z == z).ToList())
            {
                // (a second pass over a folder already built finds its copy there: not again)
                if (cube.Decors.Any(c => c.X == x + dx && c.Z == z + dz && c.Body == d.Body)) continue;
                var copy = d.Clone();
                copy.MoveTo(x + dx, d.Y, z + dz);
                cube.Decors.Add(copy);
                report.Notes.Add($"decor body {d.Body & 0xFFFF} at ({x}, {z}) in cube ({cx},{cz}) copied to ({x + dx}, {z + dz}) (the island's record says so)");
            }
        }
        foreach (var (fcx, fcz, x, z, tcx, tcz, tx, tz) in o.Island.PlaceDecors ?? Array.Empty<(int, int, int, int, int, int, int, int)>())
        {
            if (island.CubeAt(fcx, fcz) is not { } from || island.CubeAt(tcx, tcz) is not { } to) continue;
            foreach (var d in from.Decors.Where(d => d.X == x && d.Z == z).ToList())
            {
                // (a second pass over a folder already built finds its copy there: not again)
                if (to.Decors.Any(c => c.X == tx && c.Z == tz && c.Body == d.Body)) continue;
                var copy = d.Clone();
                // (as high over the ground there as it stood over its own: the beach umbrellas copied to the hovercraft hire stood half in
                // the sand at their first place's height)
                var fromGround = IslandOps.Altitude(island, fcx * (double)IslandFile.CubeSize + x, fcz * (double)IslandFile.CubeSize + z) ?? 0;
                var toGround = IslandOps.Altitude(island, tcx * (double)IslandFile.CubeSize + tx, tcz * (double)IslandFile.CubeSize + tz) ?? fromGround;
                var y = (int)Math.Round(d.Y - fromGround + toGround);
                copy.MoveTo(tx, y, tz);
                to.Decors.Add(copy);
                report.Notes.Add($"decor body {d.Body & 0xFFFF} at ({x}, {z}) in cube ({fcx},{fcz}) copied to ({tx}, {tz}) in cube ({tcx},{tcz}), {y} high ({d.Y} there; the ground {fromGround:0} there, {toGround:0} here) (the island's record says so)");
            }
        }
    }

    // `asIs`: bodies kept with their boxes as they are -- a drive-through hut's parts (RaceTrackDriveThrough), its walls beside the road and
    // its roof over it, whose boxes the build made itself
    // The decors RaceTrackPlan.KeepPlaced names: [body, island cell x, z] each, the decor of that body whose box holds that point.
    internal static HashSet<IslandDecor> KeptPlaced(IslandFile island, double[][]? keepPlaced)
    {
        var keep = new HashSet<IslandDecor>(ReferenceEqualityComparer.Instance);
        if (keepPlaced is not { Length: > 0 }) return keep;
        foreach (var (kx, kz, kcube) in IslandOps.CubeCells(island))
            foreach (var d in kcube.Decors)
            {
                var (x0, z0, x1, z1) = DecorCells(d, kx, kz);
                if (keepPlaced.Any(k => k.Length >= 3 && (int)k[0] == (d.Body & 0xFFFF) && k[1] >= x0 && k[1] <= x1 && k[2] >= z0 && k[2] <= z1)) keep.Add(d);
            }
        return keep;
    }

    private static void ClearDecors(IslandFile island, RoadIndex index, RaceTrackOptions o, RaceTrackReport report, List<TrackRoad>? roads = null, int[]? keepBodies = null,
        int? keepAbove = null, HashSet<int>? asIs = null, double[][]? keepPlaced = null)
    {
        var taken = new List<(int Cx, int Cz, IslandDecor D)>();
        bool Protected(int body) => o.Island.OldTrackCube is not null && o.ProtectedBodies.Contains(body);
        var keepSet = keepBodies?.ToHashSet() ?? new HashSet<int>();
        // (and the single decors the plan names by body and place: KeepPlaced)
        var keepOne = KeptPlaced(island, keepPlaced);
        bool Kept(IslandDecor d) => keepSet.Contains(d.Body & 0xFFFF) || keepOne.Contains(d) || keepAbove is { } high && d.YMax >= high;
        // (the decor at the island's doors: RaceTrackOptions.DoorBoxes)
        var atDoor = new HashSet<IslandDecor>(ReferenceEqualityComparer.Instance);
        foreach (var b in o.DoorBoxes) atDoor.UnionWith(RaceTrackOptions.DecorsAtDoor(island, b));
        // (and in the island's own kept places: RaceTrackIsland.KeepDecorBoxes)
        foreach (var k in o.Island.KeepDecorBoxes ?? Array.Empty<(double, double, double, double)>())
            foreach (var (kx, kz, kcube) in IslandOps.CubeCells(island))
                foreach (var d in kcube.Decors)
                {
                    var (x0, z0, x1, z1) = DecorCells(d, kx, kz);
                    if (x1 >= k.X0 && x0 <= k.X1 && z1 >= k.Z0 && z0 <= k.Z1) atDoor.Add(d);
                }
        var raised = roads is { Count: > 0 } && roads[0].Raised is not null;
        // (a raised road wider than a ground road's verge -- the Emerald Moon's, as wide as the reactor's dish -- is looked for further out)
        var look = raised ? Math.Max(8, (roads![0].RaisedHalfs is { Length: > 0 } wide ? wide.Max() : o.RaisedHalfWidth) + 1.5) : 8;
        var cut = 0;
        // (the roads near a cell, asked once: the decors' boxes lie over one another, and the same cells were asked about again and again
        // -- 16 s of a build. Nothing here moves a road)
        var nearCell = new Dictionary<(int, int), List<RoadHit>>();
        List<RoadHit> NearCell(int x, int z) => nearCell.TryGetValue((x, z), out var have) ? have : nearCell[(x, z)] = index.Near(x + 0.5, z + 0.5, look, raised ? 8 : 2);
        foreach (var (cx, cz, cube) in IslandOps.CubeCells(island))
        {
            var remove = new List<IslandDecor>();
            foreach (var d in cube.Decors)
            {
                var body = d.Body & 0xFFFF;
                if (Protected(body)) continue;
                var cells = DecorCells(d, cx, cz);
                int x0 = (int)Math.Floor(cells.X0), x1 = (int)Math.Floor(cells.X1), z0 = (int)Math.Floor(cells.Z0), z1 = (int)Math.Floor(cells.Z1);
                var hit = false;
                // (the lowest raised road whose space the decor's box reaches into)
                var roof = double.MaxValue;
                for (var z = z0; z <= z1 && (!hit || raised); z++)
                for (var x = x0; x <= x1 && (!hit || raised); x++)
                    foreach (var h in NearCell(x, z))
                    {
                        // a raised road passes over what stands on the ground: only what reaches into its own space is in its way
                        if (h.Raised)
                        {
                            // (a carried jump's flight: over whatever stands under it, the Emerald Moon's reactor; and where there is no road
                            // at all -- the Emperor's palace's rooms, the cars on their floor between their walls -- nothing is in its way: the
                            // rooms' east wall, its box cut down under the floor there, was no wall, and the user drove out through it, 2026-10-13)
                            // (nor under the ground -- Island CX's road down to its halls: the island made for it has its way through them, and
                            // what stands on the ground far over it stays)
                            if (h.Arc || h.Bare || h.Under) continue;
                            var half = h.Half > 0 ? h.Half : o.RaisedHalfWidth;
                            var lean = Math.Abs(h.Cross) * half * 512;
                            // (a wall that starts at the deck's own level and only stands by it, in the margin past its edge, isn't over it, and "cut down to end under the road" left a
                            // sliver one unit tall: the palace's walls by its stairwells' doors, no wall, and the user drove into one, 2026-11-02)
                            var beside = d.YMin >= h.H - lean - 1 && h.Dist > half;
                            if (beside || h.Dist > half + 0.75 || d.YMax < h.H - lean - RaisedBelow || d.YMin > h.H + lean + RaisedAbove) continue;
                            roof = Math.Min(roof, h.H - lean);
                            hit = true;
                        }
                        // (a door's decor only on the asphalt itself: Citadel Island's lift by the storm track's start line stands on the curb)
                        else if (h.Dist <= (atDoor.Contains(d) ? (roads is { } rs && h.Road < rs.Count ? rs[h.Road].AsphaltHalf : o.AsphaltHalfWidth) : h.Road == 0 ? 6.5 : 4.5)) hit = true;
                    }
                if (!hit) continue;
                if (asIs?.Contains(body) == true) continue;
                if (Kept(d))
                {
                    // (one only drawn -- its box's top under its bottom, nothing touches it: it keeps that box. Cut down, it became a
                    // box things hit, and the engine culls such a decor as a game decor: the Emperor's palace's rooms' walls went from
                    // the picture, 2026-10-13)
                    if (d.YMax < d.YMin) continue;
                    // it stays: its collision box is cut down to end under the road (the box is a box, a statue isn't: the plan keeps
                    // the road clear of the statue itself)
                    if (roof < double.MaxValue) { d.YMax = Math.Max(d.YMin + 1, (int)Math.Floor(roof - RaisedBelow - 60)); cut++; }
                    else report.Notes.Add($"decor body {body} in cube ({cx},{cz}) stands on the road and is kept (the plan says so)");
                    continue;
                }
                var removable = o.RemovableBodies.Contains(body);
                if (!removable && !o.RemoveSolidDecors) { report.Notes.Add($"solid decor left on the road: body {body} in cube ({cx},{cz})"); continue; }
                remove.Add(d);
                report.Removed.Add((cx, cz, body, removable ? "prop" : "solid"));
                if (removable) report.DecorsRemoved++; else report.SolidDecorsRemoved++;
            }
            // pieces placed at one origin are one object (a palm is a trunk and a crown, the gantry a beam and two posts): the rest of
            // an object goes with the piece that was on the road, or a bare trunk is left standing by the road
            foreach (var d in cube.Decors.Where(e => !remove.Contains(e) && remove.Any(r => r.X == e.X && r.Y == e.Y && r.Z == e.Z)).ToList())
            {
                var body = d.Body & 0xFFFF;
                if (Protected(body) || Kept(d)) continue;
                remove.Add(d);
                report.Removed.Add((cx, cz, body, "part"));
                report.DecorsRemoved++;
            }
            foreach (var d in remove) { cube.Decors.Remove(d); taken.Add((cx, cz, d)); }
        }
        if (cut > 0) report.Notes.Add($"{cut} kept decor objects' collision boxes cut down to end under the raised road that passes over them");
        if (atDoor.Count > 0) report.Notes.Add($"{atDoor.Count} decor pieces at the island's doors into its inside scenes (lifts, caves, houses) kept unless on the asphalt");
        ClearRuins(island, index, taken, o, report, d => Kept(d) || atDoor.Contains(d));
    }

    // The rest of a structure the road ran through. A building is several decor pieces placed apart (walls, pillars, a roof beam), so
    // clearing the pieces on the road leaves the others standing: a wall on its own by the kerb, a beam in mid-air. Pieces whose boxes
    // touch are one structure; where one lost pieces to the road and all that is left of it are small parts -- no whole building among
    // them -- those parts go too, as far as RuinReach cells from the road. A whole building that only touched a prop on the road keeps
    // everything. (Pieces are compared in island units: a piece that reaches into a second cube is kept in both, and goes from both.)
    //
    // Pieces that stand a little apart are one structure too, as long as they sit at much the same height: Mosquibees Island's plank
    // walkway over a gully is a row of deck slabs half a cell apart with a handrail along each side a thousand units higher, and with
    // touching boxes alone every slab was its own structure -- so the road went through the middle of it and left both halves standing.
    // The gap is kept small: reaching further merged whole hillsides of separate objects into one structure, which then kept a big
    // piece and nothing of it was cleared at all.
    private const double RuinTouch = 0.25, RuinReach = 14, RuinBigPiece = 12;
    private const double RuinGap = 0.6, RuinRise = 1200;

    // A decor held up by nothing: its underside (YMin -- for many decors Y is 0, the body's own heights are YMin..YMax) more than AdriftBy
    // above the highest ground anywhere under its footprint. The island has some of its own -- a roof on its walls, a sign on its post, a
    // plank over a gully, each held up by other decors -- and those stay; what goes is one that rested on the ground before the build and is
    // held up by nothing after it (ClearAdrift). A decor follows the ground under its origin (IslandOps.DecorFollow), and on Citadel Island's
    // fine-weather file a rock whose corner stood where the road's embankment rose was lifted 2,057 units, 1,132 clear of everything under
    // the rest of it, and a sign whose ground the road cut away was left 2,392 up: from the road they looked like loose ground in the air.
    private const int AdriftBy = 400;

    private static bool Adrift(IslandFile island, int cx, int cz, IslandDecor d)
    {
        var (x0, z0, x1, z1) = DecorCells(d, cx, cz);
        return Hanging(island, x0, z0, x1, z1, d.YMin);
    }

    // Whether a box (cells; its underside at y0) hangs more than AdriftBy over the highest ground under it, sampled every quarter cell --
    // not once any of the ground comes that near (y0 - g falls as g rises: the highest ground's test and any sample's are one; most decors
    // rest on the ground, and the whole box was sampled for each, a third of the build's time, 2026-10-29).
    private static bool Hanging(IslandFile island, double x0, double z0, double x1, double z1, double y0)
    {
        var any = false;
        for (var z = z0; z <= z1; z += 0.25)
        for (var x = x0; x <= x1; x += 0.25)
            if (IslandOps.Altitude(island, x * 512, z * 512) is { } g)
            {
                if (y0 - g <= AdriftBy) return false;
                any = true;
            }
        return any;
    }

    private static HashSet<IslandDecor> AdriftDecors(IslandFile island) =>
        IslandOps.CubeCells(island).SelectMany(c => c.Item3.Decors.Where(d => Adrift(island, c.Item1, c.Item2, d))).ToHashSet();

    // (`asIs`: bodies the build put in the air on purpose -- a drive-through hut's roof over the road -- left where they are)
    private static void ClearAdrift(IslandFile island, HashSet<IslandDecor> before, RaceTrackReport report, HashSet<int>? asIs = null)
    {
        var gone = 0;
        foreach (var (cx, cz, cube) in IslandOps.CubeCells(island))
            foreach (var d in cube.Decors.Where(d => !before.Contains(d) && asIs?.Contains(d.Body & 0xFFFF) != true && Adrift(island, cx, cz, d)).ToList())
            {
                cube.Decors.Remove(d);
                report.Removed.Add((cx, cz, d.Body & 0xFFFF, "adrift"));
                report.DecorsRemoved++;
                gone++;
            }
        if (gone > 0) report.Notes.Add($"{gone} decor objects that rested on the ground and were left held up by nothing once it was reshaped (lifted with it by a corner, or with their ground cut away from under them) removed");
    }

    private static void ClearRuins(IslandFile island, RoadIndex index, List<(int Cx, int Cz, IslandDecor D)> taken, RaceTrackOptions o, RaceTrackReport report,
        Func<IslandDecor, bool>? kept = null)
    {
        if (taken.Count == 0) return;
        (double X0, double Z0, double X1, double Z1, double Y0, double Y1) Box(int cx, int cz, IslandDecor d) =>
            ((cx * (double)IslandFile.CubeSize + d.XMin) / 512, (cz * (double)IslandFile.CubeSize + d.ZMin) / 512,
             (cx * (double)IslandFile.CubeSize + d.XMax) / 512, (cz * (double)IslandFile.CubeSize + d.ZMax) / 512, d.YMin, d.YMax);
        (int Body, long X, long Z) Id(int cx, int cz, IslandDecor d) => (d.Body & 0xFFFF, cx * (long)IslandFile.CubeSize + d.X, cz * (long)IslandFile.CubeSize + d.Z);
        var pieces = new List<(bool Gone, (int, long, long) Id, (double X0, double Z0, double X1, double Z1, double Y0, double Y1) B)>();
        var seen = new HashSet<(int, long, long)>();
        foreach (var (cx, cz, d) in taken) if (seen.Add(Id(cx, cz, d))) pieces.Add((true, Id(cx, cz, d), Box(cx, cz, d)));
        foreach (var (cx, cz, cube) in IslandOps.CubeCells(island))
            foreach (var d in cube.Decors)
                if (seen.Add(Id(cx, cz, d))) pieces.Add((false, Id(cx, cz, d), Box(cx, cz, d)));
        // structures: pieces whose boxes touch (in plan and in height), joined
        var parent = Enumerable.Range(0, pieces.Count).ToArray();
        int Find(int i) { while (parent[i] != i) i = parent[i] = parent[parent[i]]; return i; }
        bool Touch(int i, int j)
        {
            var a = pieces[i].B; var b = pieces[j].B;
            // touching, or standing a little apart at much the same height (a row of planks, a rail over a deck)
            var gap = a.X0 <= b.X1 + RuinTouch && b.X0 <= a.X1 + RuinTouch && a.Z0 <= b.Z1 + RuinTouch && b.Z0 <= a.Z1 + RuinTouch ? 64.0
                : a.X0 <= b.X1 + RuinGap && b.X0 <= a.X1 + RuinGap && a.Z0 <= b.Z1 + RuinGap && b.Z0 <= a.Z1 + RuinGap ? RuinRise : -1;
            return gap >= 0 && a.Y0 <= b.Y1 + gap && b.Y0 <= a.Y1 + gap;
        }
        // (holding up takes real contact: Touch's standing a little apart joins a row of planks into a structure, but holds up nothing)
        bool Holds(int i, int j)
        {
            var a = pieces[i].B; var b = pieces[j].B;
            return a.X0 <= b.X1 + RuinTouch && b.X0 <= a.X1 + RuinTouch && a.Z0 <= b.Z1 + RuinTouch && b.Z0 <= a.Z1 + RuinTouch && a.Y0 <= b.Y1 + 64 && b.Y0 <= a.Y1 + 64;
        }
        for (var i = 0; i < pieces.Count; i++)
        for (var j = i + 1; j < pieces.Count; j++)
            if (Touch(i, j)) parent[Find(i)] = Find(j);
        var ruins = new HashSet<(int, long, long)>();
        foreach (var group in Enumerable.Range(0, pieces.Count).GroupBy(Find))
        {
            var members = group.ToList();
            if (!members.Any(m => pieces[m].Gone)) continue;
            var left = members.Where(m => !pieces[m].Gone).ToList();
            if (left.Count == 0) continue;
            // (what is left hanging -- its underside clear of the ground under it, nothing that reaches the ground holding it, the pieces that
            // held it up gone with the road -- goes, however big: a slab of Polar Island's dock crane, 2,080 up over the road, 2026-10-27. By
            // what reaches the ground, not what it touches: pieces holding only each other up stayed in the air, the wheels and planks of a
            // building the road took on Citadel 2, the user, 2026-10-30: "this wheel floating in the air")
            var held = left.Where(m => pieces[m].B.Y1 < pieces[m].B.Y0 || !Hanging(island, pieces[m].B.X0, pieces[m].B.Z0, pieces[m].B.X1, pieces[m].B.Z1, pieces[m].B.Y0)).ToHashSet();
            for (var more = true; more;)
            {
                more = false;
                foreach (var m in left)
                    if (!held.Contains(m) && held.Any(n => Holds(m, n)))
                    {
                        held.Add(m);
                        more = true;
                    }
            }
            foreach (var m in left)
                if (!held.Contains(m)) ruins.Add(pieces[m].Id);
            if (left.Any(m => (pieces[m].B.X1 - pieces[m].B.X0) * (pieces[m].B.Z1 - pieces[m].B.Z0) > RuinBigPiece)) continue;
            foreach (var m in left)
            {
                var b = pieces[m].B;
                var near = index.Near((b.X0 + b.X1) / 2, (b.Z0 + b.Z1) / 2, RuinReach + 4, 1);
                if (near.Count > 0 && near[0].Dist <= RuinReach) ruins.Add(pieces[m].Id);
            }
        }
        if (ruins.Count == 0) return;
        foreach (var (cx, cz, cube) in IslandOps.CubeCells(island))
        {
            var gone = cube.Decors.Where(d => ruins.Contains(Id(cx, cz, d)) && kept?.Invoke(d) != true).ToList();
            foreach (var d in gone) { cube.Decors.Remove(d); report.Removed.Add((cx, cz, d.Body & 0xFFFF, "ruin")); report.DecorsRemoved++; }
        }
        report.Notes.Add($"{ruins.Count} pieces left of structures the road ran through (a wall, a pillar, a beam whose supports were on the road) removed too");
    }

    // The retail race track (see OldTrackCube): its decor pieces removed, and every triangle painted as road (the asphalt tile,
    // the white curb texel, the red/gold hatch tile, flat red curb and orange arrow banks) turned into the plain sand of its own
    // infield. Runs before the new lap is painted, so wherever the new road runs over the old one its own paint wins. The
    // ground's shape is left as it is: the old road bed simply becomes a sand strip between its rock banks.
    private static void ClearOldTrack(IslandFile island, RaceTrackOptions o, RaceTrackReport report)
    {
        if (o.OldTrackCube is not { } oc || island.CubeAt(oc.X, oc.Z) is not { } cube) return;
        var pieces = cube.Decors.Where(d => o.OldTrackBodies.Contains(d.Body & 0xFFFF)).ToList();
        foreach (var d in pieces) { cube.Decors.Remove(d); report.Removed.Add((oc.X, oc.Z, d.Body & 0xFFFF, "old track")); }
        var halves = 0;
        if (cube.HasPolygons)
        {
            var sand = new IslandPolygon(0).With(bank: 2, texFlag: 0, polyFlag: 3, sampleStep: 12, codeJeu: 0);
            for (var z = 0; z < IslandCube.Cells; z++)
            for (var x = 0; x < IslandCube.Cells; x++)
            {
                var diagonal = new IslandPolygon(cube.Polygon(x, z, 0)).Diagonal;
                for (var half = 0; half < 2; half++)
                {
                    if (!IsTrackPaint(cube, new IslandPolygon(cube.Polygon(x, z, half)))) continue;
                    cube.SetPolygon(x, z, half, sand.With(diagonal: diagonal).Raw);
                    halves++;
                }
            }
        }
        report.Notes.Add($"the retail race track in cube ({oc.X},{oc.Z}) cleared: {pieces.Count} decor pieces removed, {halves} painted triangles turned back to sand");
    }

    // Whether a ground triangle carries one of the race track's own paints.
    private static bool IsTrackPaint(IslandCube cube, IslandPolygon p)
    {
        if (p.TexFlag == 0) return p.PolyFlag != 0 && p.Bank is 4 or 5;   // red curb, orange arrow (flat)
        var i = p.TextureIndex;
        if (i * 6 + 6 > cube.TextureDefs.Length) return false;
        int u0 = int.MaxValue, u1 = int.MinValue, v0 = int.MaxValue, v1 = int.MinValue;
        for (var k = 0; k < 3; k++)
        {
            var u = cube.TextureDefs[i * 6 + k * 2] >> 8; var v = cube.TextureDefs[i * 6 + k * 2 + 1] >> 8;
            u0 = Math.Min(u0, u); u1 = Math.Max(u1, u); v0 = Math.Min(v0, v); v1 = Math.Max(v1, v);
        }
        bool Inside(int x0, int y0, int x1, int y1) => u0 >= x0 && u1 <= x1 && v0 >= y0 && v1 <= y1;
        return Inside(96, 0, 128, 32) || Inside(179, 154, 181, 156) || Inside(192, 48, 208, 64);   // asphalt, white curb / start line, hatch
    }

    // ---------------------------------------------------------------------------------------------------------------------
    // the ground

    // How much wider than the road's verge each bridge head's level top is (cells each side): a turned deck tile's collision box
    // reaches up to ~0.8 cells past its mesh, and an edge tile's reaches 8 cells out from the centre line.
    private const double LandingExtra = 2;

    // How far past the curb a ramp's (or the water bridge's) level top reaches, cells. Its first cell is plain rock, the rest (and
    // the bridge heads' wider tops past their first cell) the blocking rock wall: a car that drives into Col ground is held back
    // like a wall, but one put onto it -- the engine moves a car up to 0.7 cells sideways when it crosses into the next cube --
    // skates, and a car at the curb skated off the side. The wall is 1.5 cells wide: painted cell by cell, a narrower band had gaps.
    private const double RampShoulder = 2.5;

    // Whether a cell has a cell with no ground drawn (the sea) or no cube at all within `reach` cells.
    private static bool NearSea(Field field, int gx, int gz, int reach)
    {
        for (var dz = -reach; dz <= reach; dz++)
        for (var dx = -reach; dx <= reach; dx++)
            if (!field.Drawn(gx + dx + 0.5, gz + dz + 0.5)) return true;
        return false;
    }

    // How far a cell's highest corner is above its lowest.
    private static double CellRise(Field field, int gx, int gz)
    {
        double lo = double.MaxValue, hi = double.MinValue;
        for (var dz = 0; dz <= 1; dz++)
        for (var dx = 0; dx <= 1; dx++) { var h = field.VertexHeight(gx + dx, gz + dz); lo = Math.Min(lo, h); hi = Math.Max(hi, h); }
        return hi - lo;
    }

    // Whether a vertex touches a cell with no ground drawn (the sea) or no cube at all (off the island).
    private static bool BesideSea(Field field, int gx, int gz)
    {
        for (var dz = -1; dz <= 0; dz++)
        for (var dx = -1; dx <= 0; dx++)
            if (!field.Drawn(gx + dx + 0.5, gz + dz + 0.5)) return true;
        return false;
    }

    // The footprints of the island's decors whose body is one of `bodies` (the buildings a plan keeps), in island cells.
    private static List<(double X0, double Z0, double X1, double Z1)> KeptBoxes(IslandFile island, int[] bodies)
    {
        var set = bodies.ToHashSet();
        var boxes = new List<(double, double, double, double)>();
        foreach (var (cx, cz, cube) in IslandOps.CubeCells(island))
            foreach (var d in cube.Decors.Where(d => set.Contains(d.Body & 0xFFFF)))
                boxes.Add(DecorCells(d, cx, cz));
        return boxes;
    }

    // The kept buildings (RaceTrackPlan.TrimKept) the road's surface -- out to its curbs -- still reaches into from one side, where
    // the road is a ground road there (not a deck or a raised road over it, nor a jump's gap) and not inside the building (it runs through,
    // and no shortening helps): each building -- its pieces placed at one origin -- made shallower on that side by what the road takes,
    // up to TrimMost of its depth, its far side (its front) where it was. Each piece's body is copied with its points squeezed toward that
    // far side along the axis -- its own axis, as the decor's turn lays it in the world -- the copy appended to the island's OBL
    // (RaceTrackReport.NewBodies), and the decor's box is squeezed with it.
    private const double TrimMost = 0.4;

    // Returns the bodies it made.
    private static List<int> TrimKept(IslandFile island, List<TrackRoad> roads, int[] keep, RaceTrackOptions o, RaceTrackReport report)
    {
        var madeBodies = new List<int>();
        if (o.SceneryObl is not { } obl || o.NewBodyBase < 0) { report.Notes.Add("WARNING: the island's OBL wasn't counted -- no kept building made shallower"); return madeBodies; }
        var hqr = HqrArchive.Open(obl);
        var set = keep.ToHashSet();
        foreach (var (cx, cz, cube) in IslandOps.CubeCells(island))
            foreach (var group in cube.Decors.Where(d => set.Contains(d.Body & 0xFFFF) && IslandFile.ObjectPageOf(d) == 0).GroupBy(d => (d.X, d.Z)).ToList())
            {
                double ox = cx * (double)IslandFile.CubeSize, oz = cz * (double)IslandFile.CubeSize;
                double x0 = group.Min(d => (ox + d.XMin) / 512), x1 = group.Max(d => (ox + d.XMax) / 512);
                double z0 = group.Min(d => (oz + d.ZMin) / 512), z1 = group.Max(d => (oz + d.ZMax) / 512);
                // the cut each side (west, east, north, south) needs so that no road point's surface -- a disc of its curbs and half a cell --
                // reaches the building any more (infinite where cutting that side can't do it)
                var into = new double[4];
                var any = false;
                foreach (var r in roads)
                    for (var i = 0; i < r.Count; i++)
                    {
                        if (r.Deck.Length > i && r.Deck[i] || r.Void.Length > i && r.Void[i] || r.Raised is { } up && up[i]) continue;
                        // (the road's own surface: a building its curbs only touch -- a door on that side -- is left as it is)
                        double x = r.X[i], z = r.Z[i], reach = r.CurbHalf + 0.05;
                        double dx = Math.Max(Math.Max(x0 - x, 0), x - x1), dz = Math.Max(Math.Max(z0 - z, 0), z - z1);
                        if (dx * dx + dz * dz >= reach * reach) continue;
                        any = true;
                        var spanX = Math.Sqrt(reach * reach - dz * dz); var spanZ = Math.Sqrt(reach * reach - dx * dx);
                        into[0] = Math.Max(into[0], x + spanX >= x1 ? 1e9 : x + spanX - x0);
                        into[1] = Math.Max(into[1], x - spanX <= x0 ? 1e9 : x1 - (x - spanX));
                        into[2] = Math.Max(into[2], z + spanZ >= z1 ? 1e9 : z + spanZ - z0);
                        into[3] = Math.Max(into[3], z - spanZ <= z0 ? 1e9 : z1 - (z - spanZ));
                    }
                if (!any) continue;
                {
                    var side = Enumerable.Range(0, 4).MinBy(k => into[k] / (k < 2 ? x1 - x0 : z1 - z0));
                    var cut = into[side];
                    // (a touch -- under half a cell, the curbs' edge brushing a corner, or a door that faces the road -- is let be)
                    if (cut < 0.5) continue;
                    var alongX = side < 2;
                    var depth = alongX ? x1 - x0 : z1 - z0;
                    if (cut + 0.25 > TrimMost * depth) { report.Notes.Add($"a kept building in cube ({cx},{cz}) at ({group.Key.X}, {group.Key.Z}): the road runs {(cut > 1e8 ? "through" : $"{cut:0.0} cells into")} it, more than it can be made shallower by"); continue; }
                    // the new near side (cube-local units), and each piece squeezed toward its own far side -- not the building's: one less
                    // deep than the building, the pharmacy's piece with its door, had its door's face pushed 0.4 cells out over the doorway,
                    // and Twinsen couldn't step into the door's zone any more (Citadel Island's town circuit, 2026-10-27)
                    var near = alongX ? (side == 0 ? (x0 + cut + 0.25) * 512 - ox : (x1 - cut - 0.25) * 512 - ox)
                                      : (side == 2 ? (z0 + cut + 0.25) * 512 - oz : (z1 - cut - 0.25) * 512 - oz);
                    var made = new List<string>();
                    foreach (var d in group.ToList())
                    {
                        double far = alongX ? (side == 0 ? d.XMax : d.XMin) : (side == 2 ? d.ZMax : d.ZMin);
                        double nearFace = alongX ? (side == 0 ? d.XMin : d.XMax) : (side == 2 ? d.ZMin : d.ZMax);
                        // (a piece wholly past the new side stays as it is)
                        if (side % 2 == 0 ? nearFace >= near : nearFace <= near) continue;
                        var k = (far - near) / (far - nearFace);
                        if (k <= 0.05) { made.Add($"body {d.Body & 0xFFFF} left (wholly in the road's way)"); continue; }
                        var anchor = far - (alongX ? d.X : d.Z);
                        var body = Squeezed(hqr.Read(d.Body & 0xFFFF), d, alongX, anchor, k);
                        if (body is null) { made.Add($"body {d.Body & 0xFFFF} left (not a body of one bone)"); continue; }
                        var was = d.Body & 0xFFFF;
                        TakeSqueezed(d, body, alongX, anchor, k, o, report, madeBodies);
                        made.Add($"body {was} as {d.Body}");
                    }
                    report.Notes.Add($"a kept building in cube ({cx},{cz}) made {cut + 0.25:0.0} cells shallower on its {new[] { "west", "east", "north", "south" }[side]} side, where the road runs into it ({string.Join(", ", made)})");
                }
            }
        return madeBodies;
    }

    // The plan's kept pieces cut down to walls (RaceTrackPlan.ThinKept): every decor of each body squeezed toward the side named until it is
    // that many cells deep, as TrimKept squeezes a building -- a copy of its body with its points moved, at the end of the island's OBL --
    // so the face on its far side stands where that side was.
    private static List<int> ThinKept(IslandFile island, ThinKeptPiece[] pieces, RaceTrackOptions o, RaceTrackReport report)
    {
        var madeBodies = new List<int>();
        if (o.SceneryObl is not { } obl || o.NewBodyBase < 0) { report.Notes.Add("WARNING: the island's OBL wasn't counted -- no kept piece cut down to a wall"); return madeBodies; }
        var hqr = HqrArchive.Open(obl);
        var sides = new[] { "west", "east", "north", "south" };
        foreach (var piece in pieces)
        {
            var side = Array.IndexOf(sides, piece.Toward?.ToLowerInvariant());
            if (side < 0 || piece.Cells <= 0) { report.Notes.Add($"WARNING: kept piece {piece.Body} to cut down toward \"{piece.Toward}\": not a side (west, east, north, south) or no depth"); continue; }
            var alongX = side < 2;
            foreach (var (cx, cz, cube) in IslandOps.CubeCells(island))
                foreach (var d in cube.Decors.Where(d => (d.Body & 0xFFFF) == piece.Body && IslandFile.ObjectPageOf(d) == 0).ToList())
                {
                    // (world units from the decor's origin: the side that stays, and the squeeze)
                    double lo = alongX ? d.XMin - d.X : d.ZMin - d.Z, hi = alongX ? d.XMax - d.X : d.ZMax - d.Z;
                    var depth = (hi - lo) / 512;
                    if (depth <= piece.Cells) continue;
                    var anchor = side % 2 == 1 ? hi : lo;
                    var k = piece.Cells / depth;
                    var body = Squeezed(hqr.Read(piece.Body), d, alongX, anchor, k);
                    if (body is null) { report.Notes.Add($"kept piece {piece.Body} in cube ({cx},{cz}): not a body of one bone, left as it is"); continue; }
                    TakeSqueezed(d, body, alongX, anchor, k, o, report, madeBodies);
                    report.Notes.Add($"kept piece {piece.Body} in cube ({cx},{cz}) cut down to a wall {piece.Cells:0.##} cells deep against its {sides[side]} side (body {d.Body})");
                }
        }
        return madeBodies;
    }

    // A decor's body with its points squeezed toward `anchor` (world units from the decor's origin, along world X or Z) by `k`: the world
    // axis is one of the body's own as the decor's turn lays it (a building's turn is a quarter turn's multiple), found by matching the
    // body's box, turned, to the decor's. Null for a body of more than one bone (its points are its bones' own) or a turn that matches none.
    // A decor piece given its squeezed body (Squeezed's: a body of its own at the end of the island's OBL, its number kept in `made`) and
    // its box squeezed with it, toward `anchor` (TrimKept, ThinKept).
    private static void TakeSqueezed(IslandDecor d, byte[] body, bool alongX, double anchor, double k, RaceTrackOptions o, RaceTrackReport report, List<int> made)
    {
        d.Body = o.NewBodyBase + report.NewBodies.Count;
        made.Add(d.Body);
        report.NewBodies.Add(body);
        if (alongX)
        {
            d.XMin = (int)Math.Round(d.X + anchor + (d.XMin - d.X - anchor) * k); d.XMax = (int)Math.Round(d.X + anchor + (d.XMax - d.X - anchor) * k);
            if (d.XMin > d.XMax) (d.XMin, d.XMax) = (d.XMax, d.XMin);
        }
        else
        {
            d.ZMin = (int)Math.Round(d.Z + anchor + (d.ZMin - d.Z - anchor) * k); d.ZMax = (int)Math.Round(d.Z + anchor + (d.ZMax - d.Z - anchor) * k);
            if (d.ZMin > d.ZMax) (d.ZMin, d.ZMax) = (d.ZMax, d.ZMin);
        }
    }

    private static byte[]? Squeezed(byte[] body, IslandDecor d, bool alongX, double anchor, double k)
    {
        var b = (byte[])body.Clone();
        int I(int at) => System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(b.AsSpan(at));
        if (I(32) > 1) return null;
        int lx0 = I(8), lx1 = I(12), lz0 = I(24), lz1 = I(28);
        // the four quarter turns: world x and z from local x and z
        (int Ax, int Sx, int Az, int Sz)[] turns = { (0, 1, 2, 1), (2, 1, 0, -1), (0, -1, 2, -1), (2, -1, 0, 1) };
        double Error((int Ax, int Sx, int Az, int Sz) t)
        {
            (double Lo, double Hi) W(int axis, int sign) { var (lo, hi) = axis == 0 ? (lx0, lx1) : (lz0, lz1); return sign > 0 ? (lo, hi) : (-hi, -lo); }
            var (wx0, wx1) = W(t.Ax, t.Sx); var (wz0, wz1) = W(t.Az, t.Sz);
            return Math.Abs(wx0 - (d.XMin - d.X)) + Math.Abs(wx1 - (d.XMax - d.X)) + Math.Abs(wz0 - (d.ZMin - d.Z)) + Math.Abs(wz1 - (d.ZMax - d.Z));
        }
        var best = turns.MinBy(Error);
        if (Error(best) > 256) return null;
        var (axis, sign) = alongX ? (best.Ax, best.Sx) : (best.Az, best.Sz);
        var local = anchor * sign;                 // the anchor in the body's own axis
        var off = axis == 0 ? 0 : 4;               // a point's x at 0, z at 4
        short Squeeze(short v) => (short)Math.Round(local + (v - local) * k);
        int points = I(40), p = I(44);
        for (var i = 0; i < points; i++, p += 8)
            System.Buffers.Binary.BinaryPrimitives.WriteInt16LittleEndian(b.AsSpan(p + off), Squeeze(System.Buffers.Binary.BinaryPrimitives.ReadInt16LittleEndian(b.AsSpan(p + off))));
        // (its own box: the axis's two ends)
        int lo = axis == 0 ? 8 : 24;
        var e0 = (int)Math.Round(local + (I(lo) - local) * k); var e1 = (int)Math.Round(local + (I(lo + 4) - local) * k);
        System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(b.AsSpan(lo), Math.Min(e0, e1));
        System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(b.AsSpan(lo + 4), Math.Max(e0, e1));
        return b;
    }

    // How far round a kept building the ground stays as it is (RaceTrackPlan.KeepGroundUnder): its doorstep and the path to it.
    private const double KeepGroundMargin = 2, DoorGroundReach = 4;

    // The ground vertices under the kept buildings and KeepGroundMargin round them.
    private static HashSet<(int, int)> KeptGround(IslandFile island, List<(double X0, double Z0, double X1, double Z1)> boxes)
    {
        var set = new HashSet<(int, int)>();
        foreach (var (x0, z0, x1, z1) in boxes)
            for (var gz = (int)Math.Ceiling(z0 - KeepGroundMargin); gz <= (int)Math.Floor(z1 + KeepGroundMargin); gz++)
            for (var gx = (int)Math.Ceiling(x0 - KeepGroundMargin); gx <= (int)Math.Floor(x1 + KeepGroundMargin); gx++)
                set.Add((gx, gz));
        return set;
    }

    // Moves the lap's middle off the buildings the plan keeps (RaceTrackPlan.KeepClear), as KeepOnIsland moves it off the island's edge: each
    // point whose curbs would reach within half a cell of a kept building's footprint is pushed straight away from it by what it lacks --
    // but never nearer the island's edge than the road needs there -- the pushes spread along the road, and the lap resampled. Several
    // rounds, as a push can bring a neighbour nearer another building.
    // (the most a kept building moves the road in one round: one it runs through, or nearly, is given up rather than the road thrown about)
    private const double KeepClearMost = 3.5;

    private static void KeepClear(TrackRoad r, List<(double X0, double Z0, double X1, double Z1)> boxes, Func<double, double, double> edge, RaceTrackOptions o, RaceTrackReport report)
    {
        var need = o.CurbHalfWidth + 0.5;
        var margin = IslandEdgeMargin(o);
        // (the nearest kept building the road runs beside -- not one it runs through, over it on a bridge's deck, or one it can't miss)
        (double D, double Ux, double Uz) Away(double x, double z)
        {
            var best = (D: 1e9, Ux: 0.0, Uz: 0.0);
            foreach (var (x0, z0, x1, z1) in boxes)
            {
                var dx = x < x0 ? x - x0 : x > x1 ? x - x1 : 0; var dz = z < z0 ? z - z0 : z > z1 ? z - z1 : 0;
                var d = Math.Sqrt(dx * dx + dz * dz);
                if (d > 0 && d < best.D) best = (d, dx / d, dz / d);
            }
            return best;
        }
        double Nearest(double x, double z) => boxes.Min(b =>
        {
            var dx = Math.Max(Math.Max(b.X0 - x, 0), x - b.X1); var dz = Math.Max(Math.Max(b.Z0 - z, 0), z - b.Z1);
            return Math.Sqrt(dx * dx + dz * dz);
        });
        var n = r.Count;
        var worstBefore = Enumerable.Range(0, n).Min(i => Away(r.X[i], r.Z[i]).D);
        if (worstBefore >= need) return;
        for (var round = 0; round < 8; round++)
        {
            var px = new double[n]; var pz = new double[n]; var any = false;
            for (var i = 0; i < n; i++)
            {
                var (d, ux, uz) = Away(r.X[i], r.Z[i]);
                if (d >= need) continue;
                var lack = Math.Min(need - d + 0.1, KeepClearMost);
                // (as far as the island's edge lets it go, and not into another kept building)
                bool Blocked(double l)
                {
                    double nx = r.X[i] + ux * l, nz = r.Z[i] + uz * l;
                    var e = edge(nx, nz);
                    if (e < margin && e < edge(r.X[i], r.Z[i])) return true;
                    var o = Nearest(nx, nz);
                    return o < need && o < d + l - 0.05;
                }
                while (lack > 0.05 && Blocked(lack)) lack -= 0.25;
                if (lack <= 0.05) continue;
                px[i] = ux * lack; pz[i] = uz * lack; any = true;
            }
            if (!any) break;
            var w = (int)Math.Round(10 / o.Spacing);
            var sx = new double[n]; var sz = new double[n];
            for (var i = 0; i < n; i++)
            {
                if (px[i] == 0 && pz[i] == 0) continue;
                for (var k = -w; k <= w; k++)
                {
                    var j = At(r, i + k); var f = 0.5 * (1 + Math.Cos(Math.PI * k / (w + 1)));
                    if (Math.Abs(px[i] * f) > Math.Abs(sx[j])) sx[j] = px[i] * f;
                    if (Math.Abs(pz[i] * f) > Math.Abs(sz[j])) sz[j] = pz[i] * f;
                }
            }
            var pts = new List<(double X, double Z)>();
            for (var i = 0; i < n; i++) pts.Add((r.X[i] + sx[i], r.Z[i] + sz[i]));
            var moved = Resample(r.Name, pts, o, closed: r.Closed, r.Planned);
            r.X = moved.X; r.Z = moved.Z; r.Planned = moved.Planned; n = r.Count;
            Geometry(r, o);
        }
        var worstAfter = Enumerable.Range(0, r.Count).Min(i => Away(r.X[i], r.Z[i]).D);
        report.Notes.Add($"the lap moved off the buildings the plan keeps: its middle came within {worstBefore:0.0} cells of one, now {worstAfter:0.0} (its curbs need {need:0.0})" +
                         (worstAfter < need - 0.25 ? " -- the island's edge leaves no more room: where it is nearer, the curbs reach the building" : ""));
    }

    private static void ModifyGround(IslandFile island, Field field, RoadIndex index, List<TrackRoad> roads, RaceTrackOptions o, RaceTrackReport report,
        HashSet<(int, int)>? keptGround = null)
    {
        var b = index.Bounds;
        var maxReach = roads.Max(r => r.VergeHalf + r.Blend);
        var updates = new List<(int Gx, int Gz, double Height)>();
        for (var gz = Math.Max(0, b.Z0); gz <= Math.Min(Grid, b.Z1); gz++)
        for (var gx = Math.Max(0, b.X0); gx <= Math.Min(Grid, b.X1); gx++)
        {
            if (!island.HasVertex(gx, gz)) continue;
            var hits = index.Near(gx, gz, maxReach);
            if (hits.Count == 0) continue;
            // the sea's edge: a vertex beside undrawn ground (or at the island's own edge) that is only in the embankment, not
            // under the road (or a bridge head), keeps its natural height, so a fill ends in the island's own cliff instead of a
            // slab in mid-air
            if (!hits.Any(h => !h.Deck && !h.Void && Across(roads[h.Road], h) <= roads[h.Road].VergeHalf + (h.Landing ? LandingExtra : 0)) && BesideSea(field, gx, gz)) continue;
            // (a building the plan keeps: its ground as it is, but where the road's own surface runs over it)
            if (keptGround is not null && keptGround.Contains((gx, gz)) && !hits.Any(h => !h.Deck && !h.Void && Across(roads[h.Road], h) <= roads[h.Road].CurbHalf)) continue;
            var layers = new List<(double Dist, double Weight, double Target, int Order)>();
            foreach (var hit in hits)
            {
                // the deck (decor) carries the road here; the ground underneath is the other road's, untouched -- but for under its ends, where
                // the ground road runs on under it at its height: the deck's edge stood over the road, the user, 2026-11-01, of the Desert's bridge,
                // "This ridge still isn't fixed where the bridge meets the track"
                if (hit.Deck && !NearDeckEnd(roads[hit.Road], hit.S)) continue;
                if (hit.Void) continue;   // a gap jump's gap: the car flies over the ground as it is
                var r = roads[hit.Road];
                var verge = hit.Landing ? r.VergeHalf + LandingExtra : hit.Bridge ? r.CurbHalf + RampShoulder : r.VergeHalf;
                var blend = hit.Bridge ? 1.2 : r.Blend;
                var d = Across(r, hit);
                double w;
                if (d <= verge) w = 1;
                else if (d >= verge + blend) continue;
                else { var t = (d - verge) / blend; w = 1 - t * t * (3 - 2 * t); }
                w *= EndFade(r, hit);
                if (w <= 0) continue;
                var bank = BankOf(r, hit, o);
                // a jump ramp's flat top keeps its own height over another road's verge and embankment; a road's own surface (asphalt and
                // curbs) keeps its height over anything
                var rampTop = hit.Jump && hit.Bridge && d <= r.CurbHalf + RampShoulder;
                var order = rampTop ? 1 : d <= r.CurbHalf ? 2 : 0;
                layers.Add((d, w, hit.H - (hit.Deck ? DeckEndUnder : 0) + bank * Math.Clamp(hit.Lat, -r.CurbHalf - 1, r.CurbHalf + 1), order));
            }
            if (layers.Count == 0) continue;
            // the nearest road on top: each road's shape is laid over the ground from the farthest to the nearest, so a road's own
            // surface and verge always win over another piece's embankment. (Averaging them instead let a hairpin's other leg,
            // 8-13 cells away, pull the road surface 100-500 units out of level, and kept the bridge heads from being level.) Above
            // that order: a jump ramp's top over other roads' verges, and road surfaces over everything. Near the crossing the other
            // road runs 7-12 cells from the jump's ramps, so its verge reached the ramps' sides; the nearer of the two won, which cut
            // the ramp's edge down to the verge's height and left its curb cells as a steep face of rock.
            var value = field.VertexHeight(gx, gz);
            foreach (var (_, w, target, _) in layers.OrderBy(l => l.Order).ThenByDescending(l => l.Dist)) value = value * (1 - w) + target * w;
            updates.Add((gx, gz, value));
        }
        foreach (var (gx, gz, height) in updates) island.SetHeight(gx, gz, (int)Math.Round(height));
        report.Vertices = updates.Count;
        field.Refresh(island);
    }

    // The ground under a raised road is the island's own, but where it comes up near the deck -- a coast road at a cliff's foot, a road
    // along a rim -- the car meets rock beside the road, and the engine's floor is the deck only where it stands well over the ground
    // (RACEMOD.CPP RaisedAt: 300). The lava lake's lap (2026-10-01) ran along its north rim with the rock beside the road above the deck,
    // and the test pilot, cutting a corner, stopped dead against it. There the ground is cut down: RaisedClearance under the deck out to
    // RaisedCutReach cells past its edge, then a bank back up to the ground as it is -- a cutting the road runs along. Not near the ends
    // of the raised road where it rises from the ground road (RaisedCutFromEnd cells): there the deck starts on the ground. There only
    // ground standing over the deck is brought down, to just under it (RaisedFlushUnder) -- 2026-10-06: Polar Island's ramp up to the
    // peak rises from a dip beside a ledge of LBA1's terrain, and the ledge stood through the ramp's left half; neither the cutting (too
    // near the end) nor the ends' flush (the deck well over the dip under its middle) reached it. Not where the ground road is nearer:
    // the ground there is the road's own.
    private const double RaisedClearance = 450, RaisedCutReach = 1, RaisedCutBank = 1.5, RaisedCutFromEnd = 8;
    private const double UnderNearHeight = 2000;
    // And the ends themselves (later on 2026-10-01): the deck there is only a little over the ground, and the ground under it was the
    // island's own -- at the lava lake's dock the deck's first cells hovered over the slope down to the sea (a slit under its end), and
    // at its ramp's foot the hill's toe stood up through the deck (the engine takes the higher of deck and ground: cars rode up it and
    // over the rail). Under each end, as far as the deck stays within RaisedFlush of the ground under its middle, the ground is made the
    // deck's own surface (RaisedFlushUnder beneath it) out to its rails, and eased back to the ground as it is over RaisedFlushBlend
    // cells beyond them; the cutting leaves that ground alone.
    private const double RaisedFlush = 600, RaisedFlushUnder = 50, RaisedFlushBlend = 1.5;    // (15 under: the ground showed through the asphalt at a distance)

    // `keep`: the ground under the plan's kept buildings (KeepGroundUnder), left as it is -- but where it stands up through the deck, brought
    // down to just under it (Citadel Island's storm track, 2026-10-07: the cutting raised the baggage claim's floor 231 at the north end).
    // The ground's vertices within `reach` cells of the road's segment from point a to point b: each with where along it (0..1) the nearest
    // point of it is, and how far that is. None for a segment of no length.
    private static IEnumerable<(int Gx, int Gz, double T, double D)> CellsNearSegment(TrackRoad r, int a, int b, double reach)
    {
        double sx = r.X[b] - r.X[a], sz = r.Z[b] - r.Z[a], len2 = sx * sx + sz * sz;
        if (len2 < 1e-12) yield break;
        for (var gz = (int)Math.Floor(Math.Min(r.Z[a], r.Z[b]) - reach); gz <= (int)Math.Ceiling(Math.Max(r.Z[a], r.Z[b]) + reach); gz++)
        for (var gx = (int)Math.Floor(Math.Min(r.X[a], r.X[b]) - reach); gx <= (int)Math.Ceiling(Math.Max(r.X[a], r.X[b]) + reach); gx++)
        {
            var t = Math.Clamp(((gx - r.X[a]) * sx + (gz - r.Z[a]) * sz) / len2, 0, 1);
            var d = Math.Sqrt(Sq(gx - r.X[a] - sx * t) + Sq(gz - r.Z[a] - sz * t));
            if (d <= reach) yield return (gx, gz, t, d);
        }
    }

    // Whatever the cutting left, no ground stands over a deck out to its rails where the road is open to the sky: brought down to just under
    // it (RaisedFlushUnder). The user, 2026-10-30, on Island CX Mk2 -- "There's terrain on the track on the edge of our new CX Tower track":
    // its trenches' walls, Island CX's twice as big, stood 1,000 to 2,500 over the deck between the kerb and the rail all down both
    // trenches (Island CX's as well, at half the size), and over the kerb itself where the trench narrows at its ends. Not under the island
    // (the road's own Under, or the ground over the deck's middle: a doorway's lintel, the hall's roof), nor along a sunk tunnel's stretch,
    // whose walls RaceTrackTunnel cuts.
    private static void FlushOverDeck(IslandFile island, Field field, TrackRoad r, RaceTrackOptions o, RaceTrackReport report, HashSet<int> skip, bool always = false)
    {
        var up = r.Raised!; var n = r.Count;
        // (the road's points that are an open deck: raised, no gap, not under the island nor along a sunk tunnel, the sky over the middle --
        // `always`: whatever stands over the middle, a spur's foot)
        var open = new bool[n];
        for (var i = 0; i < n; i++)
            open[i] = up[i] && !r.Gap[i] && !skip.Contains(i) && r.Under?[i] != true
                      && (always || (IslandOps.Altitude(island, r.X[i] * 512, r.Z[i] * 512) is { } middle && middle <= r.H[i] + RaisedFlushUnder));
        // (a vertex is a stretch's only where the road's nearest point to it, of those near the deck's height, is an open one: the cliff over a
        // doorway the road runs on into, ahead of the last open point, is the doorway's; the hall under the island runs under the trenches)
        const int bucket = 8;
        var buckets = new Dictionary<(int, int), List<int>>();
        for (var i = 0; i < n; i++)
        {
            var key = ((int)Math.Floor(r.X[i] / bucket), (int)Math.Floor(r.Z[i] / bucket));
            if (!buckets.TryGetValue(key, out var list)) buckets[key] = list = new List<int>();
            list.Add(i);
        }
        bool NearestOpen(int gx, int gz, double deck)
        {
            int bx = (int)Math.Floor((double)gx / bucket), bz = (int)Math.Floor((double)gz / bucket), best = -1;
            var bestD = double.MaxValue;
            for (var dz = -1; dz <= 1; dz++)
                for (var dx = -1; dx <= 1; dx++)
                    if (buckets.TryGetValue((bx + dx, bz + dz), out var list))
                        foreach (var i in list)
                        {
                            if (Math.Abs(r.H[i] - deck) >= UnderNearHeight) continue;
                            var d = Sq(r.X[i] - gx) + Sq(r.Z[i] - gz);
                            if (d < bestD) { bestD = d; best = i; }
                        }
            return best >= 0 && open[best];
        }
        var limit = new Dictionary<(int, int), double>();
        for (var a = 0; a < n; a++)
        {
            var b = At(r, a + 1);
            if (!open[a] || !open[b] || Math.Abs(r.H[a] - r.H[b]) > DropFrom) continue;
            // (a quarter of a cell past the rail: the ground's triangles slope from a vertex inside it up to the next one out, over the deck's
            // edge when only those inside were brought down)
            var reach = (r.RaisedHalfs?[a] ?? o.RaisedHalfWidth) + 0.25;
            foreach (var (gx, gz, t, _) in CellsNearSegment(r, a, b, reach))
            {
                var deck = r.H[a] + (r.H[b] - r.H[a]) * t;
                if (!NearestOpen(gx, gz, deck)) continue;
                var allowed = deck - RaisedFlushUnder;
                limit[(gx, gz)] = limit.TryGetValue((gx, gz), out var was) ? Math.Min(was, allowed) : allowed;
            }
        }
        int flushed = 0; double most = 0;
        foreach (var ((gx, gz), allowed) in limit)
        {
            if (island.HeightAt(gx, gz) is not { } h || h <= allowed) continue;
            var to = Math.Max(0, (int)Math.Floor(allowed));
            most = Math.Max(most, h - to);
            island.SetHeight(gx, gz, to); flushed++;
        }
        if (flushed == 0) return;
        field.Refresh(island);
        report.Vertices += flushed;
        report.Notes.Add($"the raised road: the ground standing over the deck out to its rails brought down under it at {flushed} vertices, {most:0} at the most");
    }

    private static void CutUnderRaised(IslandFile island, Field field, TrackRoad r, RaceTrackOptions o, RaceTrackReport report, HashSet<(int, int)>? keep = null,
        HashSet<int>? skip = null)
    {
        var up = r.Raised!; var n = r.Count;
        var inner = o.RaisedHalfWidth + RaisedCutReach;
        const double reach = 6;                                    // cells past the deck's middle the bank may reach
        var flushed = FlushRaisedEnds(island, r, o, report, keep);
        // how far along the raised road each point is from where it meets the ground road
        var fromEnd = new double[n];
        for (var i = 0; i < n; i++)
        {
            fromEnd[i] = double.MaxValue;
            if (!up[i]) continue;
            for (var way = -1; way <= 1; way += 2)
                for (var k = 1; k < n; k++)
                {
                    var j = At(r, i + way * k);
                    if (up[j]) continue;
                    if (!r.Gap[j]) fromEnd[i] = Math.Min(fromEnd[i], k * o.Spacing);
                    break;
                }
        }
        var limit = new Dictionary<(int, int), double>();
        // (near the ends the nearest stretch of deck's, as the ends' flush: a ramp rises fast, and the lowest deck in reach was its foot)
        var endLimit = new Dictionary<(int, int), (double Allowed, double D)>();
        // (not the ground over the road where it runs under the island, `under`: a cell nearer one of those points than to the stretch
        // being cut is that road's -- Island CX's door A, 2026-10-15: the road in the trench cut the ground 4 cells on past the door's
        // portal, over the road going down under the island, and the road vanished into flat ground before the cliff it goes in at)
        // (only those near the deck's height: the hall under the island runs under the whole of the road outside)
        var underPoints = r.Under is { } under_ ? Enumerable.Range(0, n).Where(i => under_[i]).ToArray() : Array.Empty<int>();
        bool UnderNearer(int gx, int gz, double d, double deck)
        {
            foreach (var i in underPoints)
                if (Math.Abs(r.H[i] - deck) < UnderNearHeight && Sq(r.X[i] - gx) + Sq(r.Z[i] - gz) < d * d) return true;
            return false;
        }
        for (var a = 0; a < n; a++)
        {
            var b = At(r, a + 1);
            if (!up[a] || !up[b] || Math.Abs(r.H[a] - r.H[b]) > DropFrom) continue;
            if (skip is not null && skip.Contains(a) && skip.Contains(b)) continue;
            if (r.Under?[a] == true || r.Under?[b] == true) continue;
            var nearEnd = Math.Min(fromEnd[a], fromEnd[b]) < RaisedCutFromEnd;
            if (nearEnd && (r.Gap[a] || r.Gap[b])) continue;
            foreach (var (gx, gz, t, d) in CellsNearSegment(r, a, b, reach))
            {
                var deck = r.H[a] + (r.H[b] - r.H[a]) * t;
                if (underPoints.Length > 0 && UnderNearer(gx, gz, d, deck)) continue;
                if (r.RoadBank is { } rb) deck -= Math.Abs(rb[a]) * o.RaisedHalfWidth * 512;
                var allowed = deck - (nearEnd ? RaisedFlushUnder : RaisedClearance) + Math.Max(0, d - inner) * 512 * RaisedCutBank;
                if (nearEnd)
                {
                    if (!endLimit.TryGetValue((gx, gz), out var near) || d < near.D) endLimit[(gx, gz)] = (allowed, d);
                }
                else limit[(gx, gz)] = limit.TryGetValue((gx, gz), out var was) ? Math.Min(was, allowed) : allowed;
            }
        }
        // (never near the road on the ground: the ground there is the road's own)
        var ground = Enumerable.Range(0, n).Where(i => !up[i] && !r.Gap[i]).ToList();
        var clearOfRoad = r.VergeHalf + r.Blend + 1;
        int cut = 0; double deepest = 0;
        foreach (var ((gx, gz), allowed) in limit)
        {
            if (flushed.Contains((gx, gz))) continue;
            if (island.HeightAt(gx, gz) is not { } h || h <= allowed) continue;
            if (ground.Any(i => Sq(r.X[i] - gx) + Sq(r.Z[i] - gz) < Sq(clearOfRoad))) continue;
            var kept = keep?.Contains((gx, gz)) == true;
            if (kept && h <= allowed + RaisedClearance - RaisedFlushUnder) continue;
            var to = Math.Max(0, (int)Math.Floor(kept ? allowed + RaisedClearance - RaisedFlushUnder : allowed));
            deepest = Math.Max(deepest, h - to);
            island.SetHeight(gx, gz, to); cut++;
        }
        // (near the ends: the ground over the deck, where the deck's points are nearer than the ground road's)
        var deckPoints = Enumerable.Range(0, n).Where(i => up[i] && !r.Gap[i]).ToList();
        double Nearest(List<int> points, int gx, int gz) => points.Count == 0 ? double.MaxValue : points.Min(i => Sq(r.X[i] - gx) + Sq(r.Z[i] - gz));
        int endCut = 0; double endDeepest = 0;
        foreach (var ((gx, gz), (allowed, _)) in endLimit)
        {
            if (flushed.Contains((gx, gz))) continue;
            if (island.HeightAt(gx, gz) is not { } h || h <= allowed) continue;
            if (Nearest(ground, gx, gz) <= Nearest(deckPoints, gx, gz)) continue;
            if (keep?.Contains((gx, gz)) == true && h <= allowed) continue;
            var to = Math.Max(0, (int)Math.Floor(allowed));
            endDeepest = Math.Max(endDeepest, h - to);
            island.SetHeight(gx, gz, to); endCut++;
        }
        if (endCut > 0)
        {
            report.Vertices += endCut;
            report.Notes.Add($"the raised road's ends: the ground standing over the deck brought down under it at {endCut} vertices, {endDeepest:0} at the most");
        }
        if (cut == 0 && endCut == 0 && flushed.Count == 0) return;
        field.Refresh(island);
        if (cut == 0) return;
        report.Vertices += cut;
        report.Notes.Add($"the raised road: the ground cut down under and beside it at {cut} vertices, {deepest:0} at the most, to stand {RaisedClearance:0} under the deck");
    }

    // Where the road goes in under the island (`under`) and comes out again: the ground's face over the tunnel's mouth -- a cell over the
    // road there whose ground rises from the road's height up past its tunnel's roof -- left undrawn, so that the road is seen going in at
    // a doorway instead of into the rock (the user, 2026-10-15, of Island CX's door A: "Currently driving inside there's no visible door
    // way, it looks like we're driving into a cliff"). A heightmap can't hang over the road; with that cell's two triangles not drawn,
    // the tunnel's own walls and roof are seen through it, under the portal's roof (a sunk tunnel's, TunnelRun.Sunk).
    private const int MouthPoints = 6;                           // points either side of where the road goes under
    private const double MouthOpen = 300, MouthRoof = 1000;      // the face: ground from at most this over the road to at least this
    private static void OpenTunnelMouths(IslandFile island, TrackRoad r, RaceTrackOptions o, RaceTrackReport report)
    {
        if (r.Under is not { } under) return;
        var n = r.Count;
        var hidden = new HashSet<(int, int)>();
        for (var u = 0; u < n; u++)
        {
            if (under[u] == under[At(r, u - 1)]) continue;
            for (var j = -MouthPoints; j <= MouthPoints; j++)
            {
                var k = At(r, u + j);
                var half = r.RaisedHalfs?[k] ?? o.RaisedHalfWidth;
                for (var gz = (int)Math.Floor(r.Z[k] - half - 1); gz <= (int)Math.Ceiling(r.Z[k] + half); gz++)
                    for (var gx = (int)Math.Floor(r.X[k] - half - 1); gx <= (int)Math.Ceiling(r.X[k] + half); gx++)
                    {
                        // (a cell whose middle is over the road)
                        if (Sq(gx + 0.5 - r.X[k]) + Sq(gz + 0.5 - r.Z[k]) > half * half || hidden.Contains((gx, gz))) continue;
                        double lo = double.MaxValue, hi = double.MinValue;
                        foreach (var (dx, dz) in new[] { (0, 0), (1, 0), (0, 1), (1, 1) })
                        {
                            if (island.HeightAt(gx + dx, gz + dz) is not { } h) { lo = double.MaxValue; break; }
                            lo = Math.Min(lo, h); hi = Math.Max(hi, h);
                        }
                        if (lo == double.MaxValue || lo > r.H[k] + MouthOpen || hi < r.H[k] + MouthRoof) continue;
                        if (island.CubeAt(Math.DivRem(gx, IslandCube.Cells, out var lx), Math.DivRem(gz, IslandCube.Cells, out var lz)) is not { HasPolygons: true } cube) continue;
                        for (var half2 = 0; half2 < 2; half2++)
                            cube.SetPolygon(lx, lz, half2, new IslandPolygon(cube.Polygon(lx, lz, half2)).With(texFlag: 0, polyFlag: 0).Raw);
                        hidden.Add((gx, gz));
                    }
            }
        }
        if (hidden.Count > 0) report.Notes.Add($"the road going in under the island: the ground's face over its tunnel's mouth left undrawn at {hidden.Count} cells");
    }

    // ---------------------------------------------------------------------------------------------------------------------
    // sea made land

    // How big a patch of sea by a road may be and still be a hole in the ground, and how near the road it has to come: the user, 2026-10-31,
    // of Citadel 2, "This patch of "in-land" water near the lighthouse needs fixing, we can just fill it in with terrain", and Celebration 1,
    // "There's a hole inside the track at the first corner where we can see the gas". Shaping the ground for the road leaves them.
    private const int PocketMostCells = 500;
    private const double PocketNearRoad = 14;

    private static void EaseBanks(IslandFile island, RaceTrackPlan plan, RaceTrackReport report)
    {
        foreach (var f in (plan.BankEases ?? Array.Empty<double[]>()).Where(f => f.Length >= 5 && f[4] > 0))
        {
            int x0 = (int)f[0] + plan.OriginCellX, z0 = (int)f[1] + plan.OriginCellZ, x1 = (int)f[2] + plan.OriginCellX, z1 = (int)f[3] + plan.OriginCellZ;
            var step = f[4];
            var lowered = new HashSet<(int, int)>();
            var keep = new List<(double X, double Z, double R)>();
            for (var k = 5; k + 2 < f.Length; k += 3) keep.Add((f[k] + plan.OriginCellX, f[k + 1] + plan.OriginCellZ, f[k + 2]));
            bool Kept(int x, int z) => keep.Any(c => (x - c.X) * (x - c.X) + (z - c.Z) * (z - c.Z) <= c.R * c.R);
            // (each corner no higher than any beside it -- in the rectangle or round it -- plus the step a cell's distance; over and over
            // till nothing moves: the cliff's top worked back from its foot)
            for (var pass = 0; pass < 64; pass++)
            {
                var moved = false;
                for (var z = z0; z <= z1; z++)
                for (var x = x0; x <= x1; x++)
                {
                    if (Kept(x, z) || !island.HasVertex(x, z) || island.HeightAt(x, z) is not { } h) continue;
                    var most = (double)h;
                    for (var dz = -1; dz <= 1; dz++)
                    for (var dx = -1; dx <= 1; dx++)
                    {
                        if ((dx == 0 && dz == 0) || !island.HasVertex(x + dx, z + dz) || island.HeightAt(x + dx, z + dz) is not { } n) continue;
                        most = Math.Min(most, n + step * (dx != 0 && dz != 0 ? 1.4142 : 1));
                    }
                    if (most < h - 0.5) { island.SetHeight(x, z, (int)Math.Round(most)); lowered.Add((x, z)); moved = true; }
                }
                if (!moved) break;
            }
            report.Notes.Add($"a steep bank eased to {step} a cell, ({x0},{z0})-({x1},{z1}): {lowered.Count} corners lowered" + (keep.Count > 0 ? $", {keep.Count} round(s) of ground kept" : ""));
        }
    }

    private static void RaiseGround(IslandFile island, RaceTrackPlan plan, RaceTrackReport report)
    {
        // (land this low is the shore or a cliff's foot: the sea stays where it is)
        const double Land = 4000;
        foreach (var f in (plan.RaiseGround ?? Array.Empty<double[]>()).Where(f => f.Length >= 6))
        {
            int x0 = (int)f[0] + plan.OriginCellX, z0 = (int)f[1] + plan.OriginCellZ, x1 = (int)f[2] + plan.OriginCellX, z1 = (int)f[3] + plan.OriginCellZ;
            var reach = (int)Math.Ceiling((f[4] - Land) / f[5]);
            var raised = 0;
            for (var z = z0 - reach; z <= z1 + reach; z++)
            for (var x = x0 - reach; x <= x1 + reach; x++)
            {
                if (x < 0 || z < 0 || !island.HasVertex(x, z)) continue;
                var was = island.HeightAt(x, z) ?? 0;
                var away = Math.Max(Math.Max(x0 - x, x - x1), Math.Max(Math.Max(z0 - z, z - z1), 0));
                var want = f[4] - away * f[5];
                if (was < Land && away > 0 || was >= want) continue;
                island.SetHeight(x, z, (int)Math.Round(want));
                raised++;
            }
            report.Notes.Add($"the ground raised to {f[4]} round ({x0},{z0}): {raised} corners");
        }
    }

    // (the user, 2026-10-31, Otringal's plaza: "our track has cut the corner of this fence line, which is fine, let's make it look cleaner by adding in a fence post, then adding
    // fence bars in to join the two posts together": the fence's own post, and three gold bars at the heights of its own)
    private static readonly int[] FenceBarHeights = { 315, 894, 1526 };
    private const int FenceBarTall = 53, FenceBarDeep = 31, FenceGold = 106, FenceGoldDark = 104, FenceGoldTop = 107;

    private static void FenceLinks(IslandFile island, RaceTrackPlan plan, RaceTrackOptions o, RaceTrackReport report)
    {
        foreach (var f in (plan.FenceLinks ?? Array.Empty<int[]>()).Where(f => f.Length >= 8))
        {
            if (island.CubeAt(f[0], f[1]) is not { } cube || o.NewBodyBase < 0 || cube.Decors.FirstOrDefault(d => (d.Body & 0xFFFF) == f[2]) is not { } post) continue;
            var copy = post.Clone();
            copy.MoveTo(f[3], f[7], f[4]);
            cube.Decors.Add(copy);
            var along = new System.Numerics.Vector3(f[5] - f[3], 0, f[6] - f[4]) / 2;
            var across = System.Numerics.Vector3.Normalize(new System.Numerics.Vector3(-along.Z, 0, along.X)) * FenceBarDeep;
            var pts = new List<System.Numerics.Vector3>();
            var faces = new List<LbaBodyStudio.Face>();
            foreach (var y in FenceBarHeights)
                RaceTrackPipes.Box(pts, faces, System.Numerics.Vector3.Zero, along, across, y, y + FenceBarTall, FenceGold, FenceGoldDark, FenceGoldTop);
            int mx = (f[3] + f[5]) / 2, mz = (f[4] + f[6]) / 2;
            var bars = IslandDecors.Blank(o.NewBodyBase + report.NewBodies.Count, mx, f[7], mz, 0);
            report.NewBodies.Add(RaceTrackPipes.Write(pts, faces, true));
            bars.XMin = Math.Min(f[3], f[5]); bars.XMax = Math.Max(f[3], f[5]); bars.ZMin = Math.Min(f[4], f[6]); bars.ZMax = Math.Max(f[4], f[6]);
            bars.YMin = f[7]; bars.YMax = f[7] + 2000;
            cube.Decors.Add(bars);
            report.Notes.Add($"a fence closed across a corner of cube ({f[0]},{f[1]})");
        }
    }

    // (the user, 2026-10-31, Mosquibees: "let's clean up the inside of the track, it's too easy to get stuck on the wall": the mounds stood against the kerb. They are cut back
    // SetBack cells past the verge and rise again as steeply as before, so their tops stay, and the people standing on them.)
    private const double SetBackRise = 3000, SetBackLevel = 300;

    private static void SetBackBanks(IslandFile island, Field field, RoadIndex index, TrackRoad main, RaceTrackPlan plan, RaceTrackReport report)
    {
        if (plan.SetBack <= 0) return;
        var b = index.Bounds;
        var lowered = new HashSet<(int, int)>();
        var reach = main.VergeHalf + plan.SetBack + 4;
        for (var gz = Math.Max(0, b.Z0 - 8); gz <= Math.Min(Grid, b.Z1 + 8); gz++)
        for (var gx = Math.Max(0, b.X0 - 8); gx <= Math.Min(Grid, b.X1 + 8); gx++)
        {
            if (island.HeightAt(gx, gz) is not { } was) continue;
            var hits = index.Near(gx, gz, reach);
            if (hits.Count == 0 || hits.Any(h => h.Deck || h.Bridge || h.Landing)) continue;
            var limit = hits.Max(h => h.H + Math.Max(0, h.Dist - main.VergeHalf - plan.SetBack) * SetBackRise);
            if (was <= limit + SetBackLevel) continue;
            island.SetHeight(gx, gz, (int)Math.Round(limit));
            lowered.Add((gx, gz));
        }
        if (lowered.Count == 0) return;
        field.Refresh(island);
        // (what was a cliff and is level now no longer stops a car)
        var freed = 0;
        foreach (var (vx, vz) in lowered)
            for (var dz = -1; dz <= 0; dz++)
            for (var dx = -1; dx <= 0; dx++)
            {
                int gx = vx + dx, gz = vz + dz;
                if (gx < 0 || gz < 0 || island.CubeAt(gx / IslandCube.Cells, gz / IslandCube.Cells) is not { HasPolygons: true } cube) continue;
                var heights = new[] { field.VertexHeight(gx, gz), field.VertexHeight(gx + 1, gz), field.VertexHeight(gx, gz + 1), field.VertexHeight(gx + 1, gz + 1) };
                if (heights.Max() - heights.Min() > SetBackLevel) continue;
                int x = gx % IslandCube.Cells, z = gz % IslandCube.Cells;
                for (var half = 0; half < 2; half++)
                {
                    var p = new IslandPolygon(cube.Polygon(x, z, half));
                    if (p.Col) { cube.SetPolygon(x, z, half, p.With(col: false).Raw); freed++; }
                }
            }
        report.Notes.Add($"the banks against the road cut back {plan.SetBack:0.#} cells past the verge: {lowered.Count} corners lowered, {freed} triangles no longer walls");
    }

    // RaceTrackIsland.OpenGround: no ground triangle of the island blocks -- Twinsen walks and the car drives up and over anything (the engine
    // lifts both onto higher ground they move into unless its triangle blocks: EXTFUNC.CPP ReajustPosExt). Its game codes kept.
    private static void OpenAllGround(IslandFile island, RaceTrackReport report)
    {
        var opened = 0;
        foreach (var cube in island.Cubes.Values)
        {
            if (!cube.HasPolygons) continue;
            for (var z = 0; z < IslandCube.Cells; z++)
                for (var x = 0; x < IslandCube.Cells; x++)
                    for (var half = 0; half < 2; half++)
                    {
                        var p = new IslandPolygon(cube.Polygon(x, z, half));
                        if (!p.Col) continue;
                        cube.SetPolygon(x, z, half, p.With(col: false).Raw);
                        opened++;
                    }
        }
        report.Notes.Add($"open ground: {opened} blocking ground triangles opened -- the whole island walkable and drivable");
    }

    // (the user, 2026-10-31, Mosquibees: "it's too easy to get stuck on the wall": where a wall stands by the road a car is kept off it as a deck's rail keeps it on, sliding on along
    // it. The walls under the lap's upper levels can't move. Each road point with a wall: x, z, y, its normal, and how far along the normal a car's middle may go, units. SideRails: no wall
    // there, but a bank up to the next level of the lap, 10 cells off: a car ran up it, stuck on its rough ground or came out on the top road past a checkpoint -- "it's too easy to
    // accidentally skip". Held at the kerb's edge it slides on round instead.)
    private const double WallRise = 500, WallCar = 1.5, WallLook = 3.5;

    private static void RoadWalls(Field field, TrackRoad r, RaceTrackPlan plan, RaceTrackReport report)
    {
        var railed = new int[r.Count];
        foreach (var rail in (plan.SideRails ?? Array.Empty<int[]>()).Where(s => s.Length >= 3))
        {
            int from = PlanPoint(plan, r, rail[0]), to = PlanPoint(plan, r, rail[1]);
            for (var i = from; i != to; i = (i + 1) % r.Count) railed[i] = rail[2];
            railed[to] = rail[2];
        }
        for (var i = 0; i < r.Count; i++)
        {
            // (a rail asked for stands all the same: the stretch of the spiral the bridge crosses over counts as the bridge's)
            if (railed[i] == 0 && (r.Raised?[i] == true || r.Bridge[i] || r.Deck[i] || r.Gap[i])) continue;
            double nx = -r.Tz[i], nz = r.Tx[i];
            double? Wall(int side)
            {
                for (var d = r.CurbHalf; d <= r.CurbHalf + WallLook; d += 0.25)
                    if (field.Height(r.X[i] + nx * side * d, r.Z[i] + nz * side * d) - r.H[i] > WallRise) return Math.Max(r.AsphaltHalf, d - WallCar);
                return null;
            }
            double? h = Wall(1), l = Wall(-1);
            if (railed[i] > 0) h = Math.Min(h ?? 99, r.CurbHalf);
            if (railed[i] < 0) l = Math.Min(l ?? 99, r.CurbHalf);
            if (h is null && l is null) continue;
            report.RoadWalls.Add(new[] { (int)Math.Round(r.X[i] * 512), (int)Math.Round(r.Z[i] * 512), (int)Math.Round(r.H[i]), (int)Math.Round(nx * 1000), (int)Math.Round(nz * 1000),
                (int)Math.Round(-(l ?? 99) * 512), (int)Math.Round((h ?? 99) * 512) });
        }
        if (report.RoadWalls.Count > 0) report.Notes.Add($"{report.RoadWalls.Count} points of road have a rail along the wall beside them");
    }

    private static void LiftDecors(IslandFile island, RaceTrackPlan plan, RaceTrackReport report)
    {
        foreach (var l in (plan.LiftDecors ?? Array.Empty<int[]>()).Where(l => l.Length >= 5))
            if (island.CubeAt(l[0], l[1]) is { } cube)
                foreach (var d in cube.Decors.Where(d => (d.Body & 0xFFFF) == l[2] && d.Z >= l[3]))
                {
                    d.MoveTo(d.X, l[4], d.Z);
                    report.Notes.Add($"body {l[2]} of cube ({l[0]},{l[1]}) moved to height {l[4]}");
                }
        foreach (var c in (plan.CopyDecors ?? Array.Empty<int[]>()).Where(c => c.Length >= 7))
            if (island.CubeAt(c[0], c[1]) is { } cube)
                foreach (var d in cube.Decors.Where(d => (d.Body & 0xFFFF) == c[2] && d.Z >= c[3]).ToList())
                {
                    var copy = d.Clone();
                    copy.Body = (d.Body & ~0xFFFF) | c[4];
                    copy.XMin = c[5]; copy.XMax = c[6];
                    cube.Decors.Add(copy);
                }
    }

    private static void GroundFills(IslandFile island, Field field, RaceTrackPlan plan, RaceTrackReport report)
    {
        foreach (var f in plan.GroundFills ?? Array.Empty<double[]>())
        {
            if (f.Length < 4) continue;
            var cells = new HashSet<(int, int)>();
            for (var gz = (int)f[1] + plan.OriginCellZ; gz < (int)f[3] + plan.OriginCellZ; gz++)
            for (var gx = (int)f[0] + plan.OriginCellX; gx < (int)f[2] + plan.OriginCellX; gx++)
                if (gx >= 0 && gz >= 0 && gx < Grid && gz < Grid && island.CubeAt(gx / IslandCube.Cells, gz / IslandCube.Cells) is { HasPolygons: true } && !field.Drawn(gx + 0.5, gz + 0.5)) cells.Add((gx, gz));
            // (no height: as high as the land round it)
            MakeLand(island, field, cells, f.Length > 4 ? f[4] : null);
            report.Notes.Add($"sea made land: {cells.Count} cells");
        }
    }

    private static void FillPockets(IslandFile island, Field field, RoadIndex index, RaceTrackReport report)
    {
        var seen = new HashSet<(int, int)>();
        var filled = 0; var pockets = 0;
        for (var gz = 1; gz < Grid - 1; gz++)
        for (var gx = 1; gx < Grid - 1; gx++)
        {
            if (seen.Contains((gx, gz)) || island.CubeAt(gx / IslandCube.Cells, gz / IslandCube.Cells) is not { HasPolygons: true } || field.Drawn(gx + 0.5, gz + 0.5)) continue;
            // the patch of undrawn cells; one that reaches a cube with no ground, or is big, is the sea
            var patch = new List<(int X, int Z)> { (gx, gz) }; seen.Add((gx, gz));
            var open = false; var nearRoad = false;
            for (var i = 0; i < patch.Count; i++)
            {
                var (x, z) = patch[i];
                if (!nearRoad && index.Near(x + 0.5, z + 0.5, PocketNearRoad).Count > 0) nearRoad = true;
                foreach (var (nx, nz) in new[] { (x + 1, z), (x - 1, z), (x, z + 1), (x, z - 1) })
                {
                    if (nx < 0 || nz < 0 || nx >= Grid || nz >= Grid || island.CubeAt(nx / IslandCube.Cells, nz / IslandCube.Cells) is not { HasPolygons: true }) { open = true; continue; }
                    if (!field.Drawn(nx + 0.5, nz + 0.5) && seen.Add((nx, nz))) patch.Add((nx, nz));
                }
            }
            if (open || !nearRoad || patch.Count > PocketMostCells) continue;
            MakeLand(island, field, patch.ToHashSet(), null);
            pockets++; filled += patch.Count;
            report.Notes.Add($"a pocket of sea by the road made land: {patch.Count} cells round ({patch[0].X},{patch[0].Z})");
        }
        if (pockets > 0) report.Notes.Add($"{pockets} pocket(s) of sea by the road made land, {filled} cells");
    }

    // Land drawn with a water tile, inland: not the sea at all, so no fill finds it. Citadel 2 has jagged patches of it beside the road, and sea made
    // land takes after the shore (the user, 2026-11-01: "This random water patch by the lighthouse on Citadel 2 still needs filling with terrain").
    // Each cell near the road, not on the shore, is drawn as the nearest land in its cube that isn't.
    private const double BlueNearRoad = 22;
    private const int BlueLandReach = 24;

    private static void ClearBlueGround(IslandFile island, Field field, RoadIndex index, HashSet<(int, int)> painted, byte[] palette, RaceTrackReport report)
    {
        var b = index.Bounds;
        bool Blue(int gx, int gz, IslandPolygon p) =>
            p.TexFlag != 0 && GroundColour(island, gx, gz, p, palette) is { } c && c.B > c.R + 20 && c.B > c.G + 4;
        (IslandPolygon, IslandPolygon)? Cell(int gx, int gz)
        {
            if (gx < 0 || gz < 0 || gx >= Grid || gz >= Grid || island.CubeAt(gx / IslandCube.Cells, gz / IslandCube.Cells) is not { HasPolygons: true } cube) return null;
            return (new IslandPolygon(cube.Polygon(gx % IslandCube.Cells, gz % IslandCube.Cells, 0)), new IslandPolygon(cube.Polygon(gx % IslandCube.Cells, gz % IslandCube.Cells, 1)));
        }
        var blue = new HashSet<(int, int)>();
        for (var gz = Math.Max(0, b.Z0 - 22); gz < Math.Min(Grid, b.Z1 + 22); gz++)
        for (var gx = Math.Max(0, b.X0 - 22); gx < Math.Min(Grid, b.X1 + 22); gx++)
        {
            if (painted.Contains((gx, gz)) || Cell(gx, gz) is not { } c || !field.Drawn(gx + 0.5, gz + 0.5)) continue;
            if ((Blue(gx, gz, c.Item1) || Blue(gx, gz, c.Item2)) && index.Near(gx + 0.5, gz + 0.5, BlueNearRoad).Count > 0) blue.Add((gx, gz));
        }
        var done = 0;
        foreach (var (gx, gz) in blue)
        {
            // (the shore stays: a cell of the sea beside it)
            if (NearSea(field, gx, gz, 1)) continue;
            var cube = island.CubeAt(gx / IslandCube.Cells, gz / IslandCube.Cells)!;
            (IslandPolygon, IslandPolygon)? land = null;
            for (var r = 1; r <= BlueLandReach && land is null; r++)
            for (var dz = -r; dz <= r && land is null; dz++)
            for (var dx = -r; dx <= r && land is null; dx++)
            {
                if (Math.Max(Math.Abs(dx), Math.Abs(dz)) != r) continue;
                int x = gx + dx, z = gz + dz;
                if (x < 0 || z < 0 || x / IslandCube.Cells != gx / IslandCube.Cells || z / IslandCube.Cells != gz / IslandCube.Cells) continue;
                if (blue.Contains((x, z)) || painted.Contains((x, z)) || !field.Drawn(x + 0.5, z + 0.5) || Cell(x, z) is not { } c) continue;
                if (c.Item1.CodeJeu == 0 && c.Item2.CodeJeu == 0 && !c.Item1.Col && !c.Item2.Col && !Blue(x, z, c.Item1) && !Blue(x, z, c.Item2)) land = c;
            }
            if (land is not { } l) continue;
            cube.SetPolygon(gx % IslandCube.Cells, gz % IslandCube.Cells, 0, l.Item1.Raw);
            cube.SetPolygon(gx % IslandCube.Cells, gz % IslandCube.Cells, 1, l.Item2.Raw);
            done++;
        }
        if (done > 0) report.Notes.Add($"{done} cells of ground drawn as water beside the road drawn as the land round them");
    }

    // Undrawn cells made ground: at `height`, or as high as the land round them, drawn as the nearest land in their cube.
    private static void MakeLand(IslandFile island, Field field, HashSet<(int X, int Z)> cells, double? height)
    {
        if (cells.Count == 0) return;
        var vertices = new HashSet<(int, int)>();
        foreach (var (x, z) in cells)
            for (var dz = 0; dz <= 1; dz++)
            for (var dx = 0; dx <= 1; dx++) vertices.Add((x + dx, z + dz));
        // the vertices on the patch's edge belong to the land as well, and keep their height when it is the land's
        var fixedAt = new Dictionary<(int, int), double>();
        foreach (var (x, z) in vertices)
            for (var dz = -1; dz <= 0; dz++)
            for (var dx = -1; dx <= 0; dx++)
                if (!cells.Contains((x + dx, z + dz)) && field.Drawn(x + dx + 0.5, z + dz + 0.5)) fixedAt[(x, z)] = field.VertexHeight(x, z);
        var h = vertices.ToDictionary(v => v, v => height ?? (fixedAt.TryGetValue(v, out var a) ? a : (fixedAt.Count > 0 ? fixedAt.Values.Average() : field.VertexHeight(v.Item1, v.Item2))));
        if (height is null)
            for (var pass = 0; pass < 12; pass++)
                foreach (var v in vertices.Where(v => !fixedAt.ContainsKey(v)).ToList())
                {
                    var near = new[] { (v.Item1 + 1, v.Item2), (v.Item1 - 1, v.Item2), (v.Item1, v.Item2 + 1), (v.Item1, v.Item2 - 1) }.Where(h.ContainsKey).Select(n => h[n]).ToList();
                    if (near.Count > 0) h[v] = near.Average();
                }
        foreach (var ((x, z), value) in h)
            if (island.HasVertex(x, z) && (height is not null || !fixedAt.ContainsKey((x, z)))) island.SetHeight(x, z, (int)Math.Round(value));
        (IslandPolygon A, IslandPolygon B, IslandCube From)? last = null;
        foreach (var (x, z) in cells.OrderBy(c => Math.Abs(c.Z % IslandCube.Cells - IslandCube.Cells / 2)).ThenBy(c => c.Z).ThenBy(c => c.X))
        {
            var cube = island.CubeAt(x / IslandCube.Cells, z / IslandCube.Cells)!;
            int cx = x / IslandCube.Cells, cz = z / IslandCube.Cells;
            IslandPolygon? a = null, b = null;
            for (var r = 1; r <= 40 && a is null; r++)
            for (var dz = -r; dz <= r && a is null; dz++)
            for (var dx = -r; dx <= r && a is null; dx++)
            {
                if (Math.Max(Math.Abs(dx), Math.Abs(dz)) != r) continue;
                int sx = x + dx, sz = z + dz;
                if (sx < 0 || sz < 0 || sx / IslandCube.Cells != cx || sz / IslandCube.Cells != cz || cells.Contains((sx, sz))) continue;
                var p0 = new IslandPolygon(cube.Polygon(sx % IslandCube.Cells, sz % IslandCube.Cells, 0));
                var p1 = new IslandPolygon(cube.Polygon(sx % IslandCube.Cells, sz % IslandCube.Cells, 1));
                if (p0.CodeJeu == 0 && p1.CodeJeu == 0 && (p0.TexFlag != 0 || p0.PolyFlag != 0) && (p1.TexFlag != 0 || p1.PolyFlag != 0)) { a = p0; b = p1; }
            }
            if (a is { } foundA && b is { } foundB) last = (foundA, foundB, cube);
            // (no land in the cube -- the far part of a fill: the land found last, its texture brought into this cube's list)
            else if (last is { } l)
            {
                IslandPolygon Bring(IslandPolygon p)
                {
                    if (p.TexFlag == 0 || l.From == cube) return p;
                    var (page, definition) = island.GroundTextureOf(p);
                    return island.WithGroundTexture(p, page, IslandGround.TextureIndexFor(cube, l.From.TextureDefs[(definition * 6)..(definition * 6 + 6)]));
                }
                a = Bring(l.A); b = Bring(l.B);
            }
            var flat = new IslandPolygon(0).With(bank: 2, texFlag: 0, polyFlag: 3, sampleStep: 12, codeJeu: 0);
            cube.SetPolygon(x % IslandCube.Cells, z % IslandCube.Cells, 0, (a ?? flat).With(col: false).Raw);
            cube.SetPolygon(x % IslandCube.Cells, z % IslandCube.Cells, 1, (b ?? flat).With(col: false).Raw);
            for (var dz = 0; dz <= 1; dz++)
            for (var dx = 0; dx <= 1; dx++)
                foreach (var (c, vx, vz) in island.Owners(x + dx, z + dz))
                    if (c.HasIntensity) c.Intensity[vz * IslandCube.Vertices + vx] &= 0x0F;
            field.MarkDrawn(x, z);
        }
        field.Refresh(island);
    }

    // ---------------------------------------------------------------------------------------------------------------------
    // painting

    // Wall: rock that blocks (Col); Rock: the same rock look, passable
    private enum Kind { None, Asphalt, RedCurb, WhiteCurb, Sand, Hatch, Wall, Rock, Arrow, Start }

    // Which road's paint wins where roads meet: asphalt over curbs over the rest -- and a jump ramp's rock shoulders over another road's
    // sand verge
    private static double Rank(Kind k, RoadHit? h) =>
        k == Kind.Asphalt ? 3 : k is Kind.RedCurb or Kind.WhiteCurb ? 2 : k == Kind.None ? 0 : h is { Jump: true, Bridge: true } && k is Kind.Rock or Kind.Wall ? 1.5 : 1;

    private static HashSet<(int, int)> PaintRoad(IslandFile island, Field field, RoadIndex index, List<TrackRoad> roads, RaceTrackOptions o, RaceTrackReport report, int startIndex, bool planned = false, RaceTrackPlan? plan = null)
    {
        var b = index.Bounds;
        var kinds = new Dictionary<(int, int), Kind>();
        // (the cells on one road alone, plain road -- no deck, jump, bridge or landing -- for the smooth kerbs: KerbCells)
        var plain = new Dictionary<(int, int), RoadHit>();
        var maxReach = roads.Max(r => r.VergeHalf) + LandingExtra + 0.8;
        for (var gz = Math.Max(0, b.Z0); gz < Math.Min(Grid, b.Z1); gz++)
        for (var gx = Math.Max(0, b.X0); gx < Math.Min(Grid, b.X1); gx++)
        {
            if (island.CubeAt(gx / IslandCube.Cells, gz / IslandCube.Cells) is not { HasPolygons: true }) continue;
            var hits = index.Near(gx + 0.5, gz + 0.5, maxReach, 2);
            if (hits.Count == 0) continue;
            // the road whose surface the cell is really part of: a pit lane cell belongs to the pit lane when it is inside its asphalt
            RoadHit? chosen = null; var ck = Kind.None;
            foreach (var hit in hits)
            {
                var r = roads[hit.Road]; var d = Across(r, hit);
                Kind k;
                // (the deck's own polygons draw the road here, not the ground -- but for its last cells: the road on the ground runs on under
                // them, or a strip of the ground showed where the two meet, the user, 2026-10-31, "There's a clear line of terrain where the
                // track surface meets the jump", and "We changed the bridge over the water ... it's not joined up cleanly")
                if (hit.Deck && !NearDeckEnd(r, hit.S)) continue;
                if (hit.Void) continue;   // (a gap jump's gap keeps its own ground)
                if (hit.Gap) { if (d <= r.VergeHalf) k = Kind.Sand; else continue; }
                else if (hit.Lip && d <= r.AsphaltHalf) k = Kind.Hatch;
                else if (hit.UnderDeck) { if (d <= r.VergeHalf + LandingExtra) k = Kind.Rock; else continue; }
                else if (d <= r.AsphaltHalf) k = Kind.Asphalt;
                else if (d <= r.CurbHalf) k = (int)Math.Floor(hit.S / 1.6) % 2 == 0 ? Kind.RedCurb : Kind.WhiteCurb;
                else if (hit.Landing) { if (d <= r.VergeHalf + LandingExtra) k = d <= r.CurbHalf + 1 ? Kind.Rock : Kind.Wall; else continue; }
                else if (hit.Bridge) { if (d <= r.CurbHalf + RampShoulder) k = d <= r.CurbHalf + 1 ? Kind.Rock : Kind.Wall; else continue; }
                else if (d <= r.VergeHalf) k = Kind.Sand;
                else continue;
                if (Rank(k, hit) > Rank(ck, chosen)) { chosen = hit; ck = k; }
            }
            if (chosen is null || ck == Kind.None) continue;
            // the jump's ends, where a ramp drops to the gap, are a face of blocking rock
            if (chosen.Value.Jump && CellRise(field, gx, gz) > 250) ck = Kind.Wall;
            // (a planned lap's verge that holds a step -- the edge of a terrace, where the next part of the lap lies far below or above -- is
            // blocking rock too: the engine lifts a car onto any higher ground it drives into, so a sand step was a ramp up the cliff)
            // (A jump's warning stripe is hatched but it is road -- the car drives over it to the lip -- so neither of these makes it a wall:
            // Citadel Island's storm track, reversed, has its take-off ramp built over the harbour's basin, and the stripe's cells within
            // two cells of that water became blocking rock across the ramp. A car taking off hit it mid-flight, the engine started Twinsen
            // skating back down the ramp -- an animation nothing interrupts -- and the flight was dropped until the skid ended.)
            var stripe = chosen.Value.Lip && ck == Kind.Hatch;
            // (and a rock shoulder that holds one: under each end of a bridge's deck the ground is raised to the deck and drops straight
            // to the ground under its middle, and on Mosquibees Island a car on the road beneath drove up that 5,000-high face onto the
            // landing. A ramp's shoulders rise far less than SteepVerge a cell.)
            if (planned && !stripe && ck is Kind.Sand or Kind.Hatch or Kind.Rock && CellRise(field, gx, gz) > SteepVerge) ck = Kind.Wall;
            // (a banked bend's outside verge was hatched, the retail track's red and gold, until the user, 2026-11-01, on Polar: "it's almost like we now have brown and
            // yellow as well": the verge is the island's own ground now on every track; a jump's lip keeps its warning stripe)
            // a verge within 2 cells of the sea (or the island's edge) is a blocking rock wall: where the road runs along a cliff top
            // (the west rim of the old track's cube, 8 cells from the edge) a car running wide stopped at the world's edge with its
            // nose over the drop
            // (one cell, not two: "have the edge of the track driveable", the user, 2026-10-31)
            if (!stripe && ck is Kind.Sand or Kind.Hatch && NearSea(field, gx, gz, 1)) ck = Kind.Wall;
            kinds[(gx, gz)] = ck;
            // (another part of the lap near enough only with its verge -- past its kerb by more than the cell reaches -- leaves the cell
            // the chosen road's: the smooth kerb draws the verge past its own kerb anyway; and a jump's gap over it, where the lap has no
            // surface, leaves it the road's under the leap. Where the lap ran close to itself, cells of one kerb within the other's verge
            // were painted cell by cell, a kerb in steps -- the user, 2026-10-14, of the Desert island's)
            if (ck is Kind.Asphalt or Kind.RedCurb or Kind.WhiteCurb or Kind.Sand or Kind.Hatch && Plain(chosen.Value)
                && hits.Where(h => !h.Deck && !h.Gap && !h.Void && !h.Equals(chosen.Value) && Across(roads[h.Road], h) <= roads[h.Road].CurbHalf + 1.5)
                       .All(h => Plain(h) && Across(roads[h.Road], h) > roads[h.Road].CurbHalf + KerbClear))
                plain[(gx, gz)] = chosen.Value;
        }
        // the start line first, so the arrows (which only go where every cell is plain asphalt) keep clear of it
        if (startIndex >= 0) MarkStartLine(roads[0], startIndex, kinds, report);
        var arrows = new Dictionary<(int, int), ArrowCell>();
        MarkArrows(island, roads[0], kinds, arrows, o, report);
        // the kerbs drawn smooth: a texture of their own in the island's page, mapped onto the triangles along them (KerbCells)
        var kerbCells = new Dictionary<(int, int), KerbCell>();
        var kerbPage = 0;
        if (plain.Count > 0)
        {
            var overRoad = kinds.Where(k => k.Value is Kind.Asphalt or Kind.RedCurb or Kind.WhiteCurb).Select(k => k.Key).ToHashSet();
            var kerbFound = RaceTrackTextures.KerbTexture(island, o.Theme) ?? RaceTrackTextures.KerbTexture(island, o.Theme, overRoad);
            // (a page the game fills: the kerb on a page of its own, added to the island -- Celebration Island's)
            if (kerbFound is null && RaceTrackTextures.KerbTextureOwnPage(island, o.Theme) is { } ownPage)
            {
                kerbFound = (ownPage.X, ownPage.Y); kerbPage = ownPage.Page;
                report.Notes.Add($"the kerb texture on a page of its own, page {ownPage.Page} added to the island: its one page is full");
            }
            if (kerbFound is { } kerbAt)
            {
                // (on an island with more ground pages -- POLAR.ILE -- a cube has room for 1024 texture definitions: the road's coordinates
                // snapped, so a straight kerb's triangles share theirs)
                kerbCells = KerbCells(island, index, roads, kinds, arrows, plain, kerbAt, o.Theme, island.GroundPages.Count > 0 ? KerbSnap : null);
                var triangles = kerbCells.Values.Sum(c => c.Uvs.Count(u => u is not null));
                report.Notes.Add($"the kerbs drawn smooth: {triangles} triangles along them carry a kerb texture of their own (at ({kerbAt.X},{kerbAt.Y}) in the ground's page {kerbPage}, " +
                                 $"mapped by the road's own coordinates), {kerbCells.Count} cells cut the way the road runs");
            }
            else report.Notes.Add("the kerbs are painted cell by cell: the island's ground texture has no free block for the kerb texture");
        }
        // (the kerbs still painted cell by cell, in steps: where they are, and why, for the log)
        var stepped = kinds.Where(c => c.Value is Kind.RedCurb or Kind.WhiteCurb && !kerbCells.ContainsKey(c.Key)).Select(c => c.Key).ToList();
        if (stepped.Count > 0)
        {
            var notPlain = stepped.Count(c => !plain.ContainsKey(c));
            report.Notes.Add($"(kerb cells that wouldn't map: width {KerbMiss[0]}, a corner past the road's other side {KerbMiss[1]}, too far across {KerbMiss[2]}; asphalt {roads[0].AsphaltHalf}, kerb {roads[0].CurbHalf})");
            Array.Clear(KerbMiss);
            report.Notes.Add($"{stepped.Count} kerb cells painted cell by cell: {notPlain} beside another part of the road, a deck, a jump or a landing, {stepped.Count - notPlain} that wouldn't map; "
                             + "round cells " + string.Join(" ", stepped.GroupBy(c => (c.Item1 / 16 * 16, c.Item2 / 16 * 16)).OrderByDescending(g => g.Count()).Take(12).Select(g => $"{g.Key.Item1},{g.Key.Item2}:{g.Count()}")));
        }
        // The verge and the banks are the island's own ground, not the Desert's sand and rock: the cell keeps what it was drawn with, or takes
        // it from the nearest land in its cube, with the rock's block where it has one. (The user, 2026-10-31: "The edge of the track for Polar
        // looks to be the desert sand, we should better blend it in to the ground terrain of Polar island"; "we should probably check all
        // islands that the track edge blends in nicely where the track is running on the actual ground".) Over water, with no land near, a
        // flat colour of the island's own ground (GroundFlat).
        var own = kinds.Keys.ToDictionary(c => c, c =>
        {
            var cube = island.CubeAt(c.Item1 / IslandCube.Cells, c.Item2 / IslandCube.Cells)!;
            return (new IslandPolygon(cube.Polygon(c.Item1 % IslandCube.Cells, c.Item2 % IslandCube.Cells, 0)), new IslandPolygon(cube.Polygon(c.Item1 % IslandCube.Cells, c.Item2 % IslandCube.Cells, 1)));
        });
        (IslandPolygon A, IslandPolygon B) Own(int gx, int gz)
        {
            if (own.TryGetValue((gx, gz), out var kept)) return kept;
            var cube = island.CubeAt(gx / IslandCube.Cells, gz / IslandCube.Cells)!;
            return (new IslandPolygon(cube.Polygon(gx % IslandCube.Cells, gz % IslandCube.Cells, 0)), new IslandPolygon(cube.Polygon(gx % IslandCube.Cells, gz % IslandCube.Cells, 1)));
        }
        static bool Land(IslandPolygon p) => p.CodeJeu == 0 && (p.TexFlag != 0 || p.PolyFlag != 0);
        // (the Desert's own ground is the sand: copying the land near a cell brought its grey patches onto the verges, the user, 2026-11-01, "there's
        // some grey sections on the start/finish line, these would be better as the base sand colour")
        (IslandPolygon A, IslandPolygon B)? LandNear(int gx, int gz)
        {
            if ((o.Island.SharedFrom ?? o.Island).IleFile == RaceTrackIsland.Desert.IleFile) return null;
            var cube = gx / IslandCube.Cells; var row = gz / IslandCube.Cells;
            for (var r = 0; r <= VergeLandReach; r++)
            for (var dz = -r; dz <= r; dz++)
            for (var dx = -r; dx <= r; dx++)
            {
                if (Math.Max(Math.Abs(dx), Math.Abs(dz)) != r) continue;
                int x = gx + dx, z = gz + dz;
                if (x < 0 || z < 0 || x / IslandCube.Cells != cube || z / IslandCube.Cells != row || island.CubeAt(cube, row) is not { HasPolygons: true }) continue;
                // (not what the road paints over: its tiles may be the kerb's now)
                if (kinds.TryGetValue((x, z), out var under) && under is Kind.Asphalt or Kind.RedCurb or Kind.WhiteCurb) continue;
                var (a, b) = Own(x, z);
                if (Land(a) && Land(b)) return (a, b);
            }
            return null;
        }
        var colours = new List<(double R, double G, double B)>();
        // (and its footsteps: the land's it is coloured after, the commonest step of the land near the road -- not the flowers' rustle, nor
        // silence. The flat colour's place in its bank was its step, and a palette's number is no sound: the user, 2026-12-15, flowers heard
        // on Citadel Island's kerbs and verges -- GroundStepSounds)
        var landSteps = new int[16];
        foreach (var ((gx, gz), _) in own)
            if (LandNear(gx, gz) is { } land)
            {
                if (o.Theme.Palette is { } palette && GroundColour(island, gx, gz, land.A, palette) is { } colour) colours.Add(colour);
                foreach (var t in new[] { land.A, land.B })
                    if (t.SampleStep is not (GroundStepSounds.Silent or GroundStepSounds.Flowers)) landSteps[t.SampleStep]++;
            }
        if (o.Theme.Palette is { } pal && colours.Count > 0)
            o.Theme = o.Theme with { Sand = FlatNearest(pal, colours.Average(c => c.R), colours.Average(c => c.G), colours.Average(c => c.B)) };
        var vergeStep = landSteps.Max() > 0 ? Array.IndexOf(landSteps, landSteps.Max()) : (o.Island.SharedFrom ?? o.Island).IleFile == RaceTrackIsland.Desert.IleFile ? o.Theme.Sand.Pos : Painter.RoadStep;
        var painter = new Painter(island, o.Theme) { KerbPage = kerbPage, VergeStep = vergeStep };
        var kept = 0;
        // (the flat colour showing past a kerb's stripe: each cell's land, read at a few points of its texture, came out gold now and then among the brown, in blocks along the kerb --
        // the user, 2026-11-01, Polar: "it's almost like we now have brown and yellow as well": the land along the kerb's, KerbColourReach cells either way)
        // (and the commonest of them, not their average: Citadel Island's brown earth, green grass and grey paving averaged came out the
        // yellow of its beaches -- a sand-coloured strip along the kerbs through the town, the user, 2026-11-26: "Patches of sand around the
        // race track when there's no sand nearby normally". A flat-coloured land -- the town's earth -- gives its own colour, not the nearest)
        var kerbLand = new Dictionary<(int, int), (int Bank, int Pos)>();
        if (o.Theme.Palette is { } kerbPalette)
            foreach (var (gx, gz) in kerbCells.Keys)
                if (LandNear(gx, gz) is { } land)
                {
                    if (land.A.TexFlag == 0 && land.A.PolyFlag != 0) kerbLand[(gx, gz)] = (land.A.Bank, land.A.SampleStep);
                    else if (GroundColour(island, gx, gz, land.A, kerbPalette) is { } colour) kerbLand[(gx, gz)] = FlatNearest(kerbPalette, colour.R, colour.G, colour.B);
                }
        (int Bank, int Pos) KerbUnder(int gx, int gz)
        {
            var votes = new Dictionary<(int Bank, int Pos), int>();
            for (var dz = -KerbColourReach; dz <= KerbColourReach; dz++)
            for (var dx = -KerbColourReach; dx <= KerbColourReach; dx++)
                if (kerbLand.TryGetValue((gx + dx, gz + dz), out var c)) votes[c] = votes.TryGetValue(c, out var n) ? n + 1 : 1;
            return votes.Count > 0 ? votes.OrderByDescending(v => v.Value).ThenBy(v => v.Key.Bank).ThenBy(v => v.Key.Pos).First().Key : o.Theme.Sand;
        }
        foreach (var ((gx, gz), kind) in kinds)
        {
            if (kerbCells.TryGetValue((gx, gz), out var kerb))
                painter.PaintKerb(gx, gz, kerb with { Under = KerbUnder(gx, gz), Land = LandNear(gx, gz) });
            else if (kind is Kind.Sand or Kind.Wall or Kind.Rock && LandNear(gx, gz) is { } land2)
            {
                // (a wall Twinsen could walk up -- a steep verge of grass, not a cliff's face -- is walled for the cars only, as the steep banks
                // are: LBRA issue #5, the user, 2026-11-09: "The steep grass section in Citadel 1 at the edge of the race track lets make it
                // walkable" -- the north end's verges, x 537-560 z 519-542, had become blocking ground the island hadn't had)
                // (and beside a bank eased into a slope -- EasedBank, within EasedVerge cells of it -- not walled at all: the user, 2026-11-16,
                // of Citadel's eased slope left of the school, "now allows Twinsen to drive on it if he approaches it from the side, but stops
                // him coming off and on to it via the track, like there's a thin barrier preventing this" -- the verge's strip of wall between)
                var open = EasedBank(plan, gx, gz, EasedVerge);
                painter.Keep(gx, gz, land2.A, land2.B, kind == Kind.Wall && !open, carsOnly: kind == Kind.Wall && !open && CellRise(field, gx, gz) <= FootClimb);
                kept++;
            }
            else painter.Paint(gx, gz, kind, kind == Kind.Asphalt && arrows.TryGetValue((gx, gz), out var arrow) ? arrow : null);
            report.Cells++;
            if (kind is Kind.Wall or Kind.Rock) report.BridgeCells++;
        }
        report.Notes.Add($"the verges and banks: {kept} cells keep the island's own ground; flat colour for the rest bank {o.Theme.Sand.Bank}, {o.Theme.Sand.Pos}, its footsteps {vergeStep}");
        return kinds.Keys.ToHashSet();
    }

    private const double KerbOver = 1.9;
    private static readonly int[] KerbMiss = new int[3];
    private const int VergeLandReach = 24, KerbColourReach = 7;

    // What a ground triangle looks like, as a colour: its flat colour, or the average of its texture's three corners and middle. Null: not to
    // be read.
    private static (double R, double G, double B)? GroundColour(IslandFile island, int gx, int gz, IslandPolygon p, byte[] pal)
    {
        var cube = island.CubeAt(gx / IslandCube.Cells, gz / IslandCube.Cells);
        if (cube is null) return null;
        if (p.TexFlag == 0)
        {
            var i = p.Bank * 16 + p.SampleStep;
            return i < 256 ? (pal[i * 3], pal[i * 3 + 1], pal[i * 3 + 2]) : null;
        }
        var (page, definition) = island.GroundTextureOf(p);
        if (definition * 6 + 6 > cube.TextureDefs.Length) return null;
        var pixels = island.GroundPage(page);
        var def = cube.TextureDefs.AsSpan(definition * 6, 6);
        int[] us = { def[0] >> 8, def[2] >> 8, def[4] >> 8 }, vs = { def[1] >> 8, def[3] >> 8, def[5] >> 8 };
        double r = 0, g = 0, b = 0; var n = 0;
        void Take(int u, int v)
        {
            var c = pixels[(v & 255) * 256 + (u & 255)];
            if (c == 0) return;
            r += pal[c * 3]; g += pal[c * 3 + 1]; b += pal[c * 3 + 2]; n++;
        }
        for (var i = 0; i < 3; i++) { Take(us[i], vs[i]); Take((us[i] + us[(i + 1) % 3]) / 2, (vs[i] + vs[(i + 1) % 3]) / 2); }
        Take((us[0] + us[1] + us[2]) / 3, (vs[0] + vs[1] + vs[2]) / 3);
        return n == 0 ? null : (r / n, g / n, b / n);
    }

    // The flat colour nearest a colour, any of the palette's: Polar Island's palette isn't in ramps, and its nearest ramp was olive
    private static (int Bank, int Pos) FlatNearest(byte[] pal, double r, double g, double b)
    {
        var best = 16 + 9; var bd = double.MaxValue;
        for (var j = 16; j < 240; j++)
        {
            var d = Sq(pal[j * 3] - r) + Sq(pal[j * 3 + 1] - g) + Sq(pal[j * 3 + 2] - b);
            if (d < bd) { bd = d; best = j; }
        }
        return (best / 16, best % 16);
    }

    private const double RaisedEndPaint = 2.5, DeckEndUnder = 120;

    private static bool NearDeckEnd(TrackRoad r, double s)
    {
        for (var i = 1; i < r.Count; i++)
            if (r.Deck[i] != r.Deck[i - 1] && Math.Abs(r.S[i] - s) <= RaisedEndPaint) return true;
        return false;
    }

    // Plain road, for the smooth kerbs: not a deck's, a jump's lip or gap, or a landing's (a walled road -- Bridge: over water or a valley,
    // or cut into a cliff -- is, its verge rock; and so is a jump's ramp up to its lip since 2026-10-14: its kerbs were painted cell by
    // cell, in steps up the Desert island's ramp, which runs on a slant -- the user: "Some of the red/white lines around the track on
    // desert.ile aren't smooth lines").
    private static bool Plain(RoadHit h) => !h.Deck && !h.Void && !h.Gap && !h.Lip && !h.UnderDeck && !h.Raised && !h.Arc;

    // A cell along a kerb, drawn triangle by triangle: cut the way the road runs (Diagonal), and each of its two triangles either plain
    // paint (Kinds: the asphalt, or the verge -- sand, or a banked bend's hatching) or, reaching the kerb, its kerb texture's corners
    // (Uvs) over the verge's flat colour (Under: the texture's colour 0 lets it show).
    private sealed record KerbCell(bool Diagonal, Kind[] Kinds, ushort[]?[] Uvs, (int Bank, int Pos) Under, (IslandPolygon A, IslandPolygon B)? Land = null);

    private static readonly (int X, int Z)[] CellCorners = { (0, 0), (0, 1), (1, 1), (1, 0) };
    private static readonly int[][] CellHalves = { new[] { 0, 1, 2 }, new[] { 2, 3, 0 }, new[] { 3, 0, 1 }, new[] { 1, 2, 3 } };

    // The kerbs drawn smooth (2026-10-05: painted cell by cell, a kerb a cell wide stepped along every bend). Each cell near a kerb on
    // one plain road gets the road's coordinates at its four corners -- how far across it (from its middle) and how far along it -- and
    // is cut along whichever diagonal keeps both its triangles within a cell across the road (a cell cut against the road's way reaches
    // 1.4 cells across). A triangle short of the kerb is asphalt, one past it the verge; one that reaches it is drawn as the verge's flat
    // colour with the kerb texture over it (RaceTrackTextures.KerbTexture: asphalt, the kerb's red and white blocks, and nothing past
    // it), mapped corner by corner from the road's coordinates -- so the kerb's edges and the blocks' ends run where the road says, to a
    // tenth of a cell, not along the cells.
    // `snap`: the road's coordinates at the corners rounded to it (cells), and the kerb's blocks KerbSnapBlock cells long -- its red and
    // white a whole number of cells -- so a kerb's triangles share texture definitions wherever the road runs straight, every
    // 2 * KerbSnapBlock cells (2026-10-06: Polar Island, twice LBA1's size, the curve through the plan's points wavering by a hundredth of a
    // cell and the blocks 1.6 cells long, had a definition a triangle -- 1,815 for 1,871 in its busiest cube -- and an island with more
    // ground pages has room for 1,024)
    private const double KerbSnap = 1.0 / 16, KerbSnapBlock = 2;
    // How far past its kerb another part of the lap must be for a cell to be drawn as the chosen road's alone (PaintRoad): more than
    // a cell reaches from its middle (half a diagonal)
    private const double KerbClear = 0.75;

    private static Dictionary<(int, int), KerbCell> KerbCells(IslandFile island, RoadIndex index, List<TrackRoad> roads, Dictionary<(int, int), Kind> kinds,
        Dictionary<(int, int), ArrowCell> arrows, Dictionary<(int, int), RoadHit> plain, (int X, int Y) texture, RaceTrackTheme theme, double? snap = null)
    {
        const int T = RaceTrackTextures.KerbTexels;
        var cells = new Dictionary<(int, int), KerbCell>();
        var rockFlat = Common(island, theme, theme.Rock, theme.Sand);
        double Sep(TrackRoad r, double a, double b)
        {
            var d = a - b;
            if (r.Closed) { d = (d % r.Length + r.Length) % r.Length; if (d > r.Length / 2) d -= r.Length; }
            return d;
        }
        foreach (var ((gx, gz), hit) in plain)
        {
            if (!kinds.TryGetValue((gx, gz), out var kind) || kind is Kind.Start or Kind.Arrow or Kind.Wall || arrows.ContainsKey((gx, gz))) continue;
            var r = roads[hit.Road];
            // (the texture's kerb is a cell wide: a narrower road's kerb is a cell wide on the ground too, in one line rather than in steps)
            double inner = r.AsphaltHalf, outer = r.AsphaltHalf + 1;
            var across = Across(r, hit);
            if (across < inner - 1.25 || across > outer + 1.25) continue;
            // the corners in the road's coordinates (the same stretch of it as the cell's middle, on the same side)
            var d = new double[4]; var s = new double[4]; var ok = true;
            for (var k = 0; k < 4 && ok; k++)
            {
                var (ox, oz) = CellCorners[k];
                RoadHit? best = null; var bestSep = 6.0;
                foreach (var n in index.Near(gx + ox, gz + oz, outer + 3, 4))
                {
                    if (n.Road != hit.Road) continue;
                    var sep = Math.Abs(Sep(r, n.S, hit.S));
                    if (sep < bestSep) { bestSep = sep; best = n; }
                }
                if (best is not { } c || (c.Lat >= 0) != (hit.Lat >= 0)) { KerbMiss[1]++; ok = false; break; }
                d[k] = Across(r, c);
                s[k] = hit.S + Sep(r, c.S, hit.S);
                if (snap is { } q) { d[k] = Math.Round(d[k] / q) * q; s[k] = Math.Round(s[k] / q) * q; }
            }
            if (!ok) continue;
            double Spread(int[] t) => t.Max(c => d[c]) - t.Min(c => d[c]);
            double Reach(bool diagonal) => Math.Max(Spread(CellHalves[diagonal ? 2 : 0]), Spread(CellHalves[diagonal ? 3 : 1]));
            var cut = Reach(true) < Reach(false);
            // (a walled road's verge is rock -- its wall, further out, keeps its own cells)
            var verge = hit.Bridge ? Kind.Rock : kind == Kind.Hatch ? Kind.Hatch : Kind.Sand;
            var halves = new Kind[2]; var uvs = new ushort[]?[2];
            for (var half = 0; half < 2 && ok; half++)
            {
                var t = CellHalves[(cut ? 2 : 0) + half];
                double lo = t.Min(c => d[c]), hi = t.Max(c => d[c]);
                if (hi <= inner) { halves[half] = Kind.Asphalt; continue; }
                if (lo >= outer) { halves[half] = verge; continue; }
                // (reaching much further across than the texture: the cell keeps its own paint. A little further, on a tight bend, the coordinates are held at the texture's edge:
                // the kerb stays one line, the user, 2026-10-31, "so it's one smooth continuous line all the way around")
                if (lo < inner - KerbOver || hi > outer + KerbOver) { KerbMiss[2]++; ok = false; break; }
                halves[half] = Kind.RedCurb;
                var s0 = t.Min(c => s[c]);
                // (the texture's blocks are KerbBlock cells long at T texels a cell; snapped, KerbSnapBlock)
                var block = snap is null ? RaceTrackTextures.KerbBlock : KerbSnapBlock;
                var along = T * RaceTrackTextures.KerbBlock / block;
                var period = 2 * block;
                var phase = (s0 % period + period) % period;
                var uv = new ushort[6];
                for (var i = 0; i < 3; i++)
                {
                    var c = t[i];
                    double x = (s[c] - s0 + phase) * along, y = (d[c] - (inner - 1)) * T;
                    uv[i * 2] = (ushort)Math.Clamp((int)Math.Round((texture.X + x) * 256), texture.X * 256 + 24, (texture.X + RaceTrackTextures.KerbWide) * 256 - 24);
                    uv[i * 2 + 1] = (ushort)Math.Clamp((int)Math.Round((texture.Y + y) * 256), texture.Y * 256 + 24, (texture.Y + 3 * T) * 256 - 24);
                }
                uvs[half] = uv;
            }
            if (!ok) continue;
            // (beside a banked bend's hatching the kerb's edge is sand, the hatching from the next triangle out: the hatching's own colour
            // there read as the kerb's red running on round its white blocks)
            cells[(gx, gz)] = new KerbCell(cut, halves, uvs, verge == Kind.Rock ? rockFlat : theme.Sand);
        }
        return cells;
    }

    // A flat colour for a textured verge (a walled road's rock), where the kerb texture shows the verge's colour beside it: the ramp whose colour at the ground's usual light (its 9th: a flat colour shows its ramp from the 11th, less the light,
    // as the red kerb shows 73) is nearest the tile's average -- the tile's most common colour's ramp without the palette. (Mosquibees
    // Island's rock by its most common colour was a dark brown band beside the lighter rock.)
    private static (int Bank, int Pos) Common(IslandFile island, RaceTrackTheme theme, (int X, int Y, int W, int H) h, (int Bank, int Pos) none)
    {
        if (h.W == 0) return none;
        var counts = new int[256];
        for (var y = h.Y; y < h.Y + h.H; y++)
        for (var x = h.X; x < h.X + h.W; x++) counts[island.GroundTexture[y * 256 + x]]++;
        if (theme.Palette is not { } pal)
        {
            var common = Array.IndexOf(counts, counts.Max());
            return (common / 16, common % 16);
        }
        double r = 0, g = 0, b = 0, n = 0;
        for (var i = 1; i < 256; i++) { r += counts[i] * pal[i * 3]; g += counts[i] * pal[i * 3 + 1]; b += counts[i] * pal[i * 3 + 2]; n += counts[i]; }
        if (n == 0) return none;
        r /= n; g /= n; b /= n;
        var best = 0; var bd = double.MaxValue;
        for (var bank = 1; bank < 15; bank++)
        {
            var j = bank * 16 + 9;
            var d = Sq(pal[j * 3] - r) + Sq(pal[j * 3 + 1] - g) + Sq(pal[j * 3 + 2] - b);
            if (d < bd) { bd = d; best = bank; }
        }
        return (best, 11);
    }

    // Triangles outside the painted road that still carry the retail rock's blocking bit (Col) although the shaping has left them
    // nearly flat: invisible walls just past the verge (a car running wide at a corner stopped dead on a grey rock patch in the
    // sand). Where the shaping moved a triangle's ground (a corner by 50 units or more) and it is now walkable, the bit is
    // cleared, and a rock-textured triangle left nearly flat is painted as the sand around it.
    private static void ClearStaleCol(IslandFile island, Field natural, Field field, RoadIndex index, HashSet<(int, int)> painted, RaceTrackReport report, (int Bank, int Pos) ground)
    {
        var b = index.Bounds;
        var sand = new IslandPolygon(0).With(bank: ground.Bank, texFlag: 0, polyFlag: 3, sampleStep: ground.Pos, codeJeu: 0);
        IslandPolygon? At(int gx, int gz, int half) =>
            island.CubeAt(gx / IslandCube.Cells, gz / IslandCube.Cells) is { HasPolygons: true } c ? new IslandPolygon(c.Polygon(gx % IslandCube.Cells, gz % IslandCube.Cells, half)) : null;
        // (neighbours are judged as they were before this pass, so the order of the cells doesn't matter)
        var changes = new List<(IslandCube Cube, int X, int Z, int Half, uint Raw, bool Sand)>();
        for (var gz = Math.Max(1, b.Z0); gz < Math.Min(Grid - 1, b.Z1); gz++)
        for (var gx = Math.Max(1, b.X0); gx < Math.Min(Grid - 1, b.X1); gx++)
        {
            if (painted.Contains((gx, gz))) continue;
            if (island.CubeAt(gx / IslandCube.Cells, gz / IslandCube.Cells) is not { HasPolygons: true } cube) continue;
            var x = gx % IslandCube.Cells; var z = gz % IslandCube.Cells;
            var diagonal = new IslandPolygon(cube.Polygon(x, z, 0)).Diagonal;
            for (var half = 0; half < 2; half++)
            {
                var p = new IslandPolygon(cube.Polygon(x, z, half));
                if (!p.Col) continue;
                var corners = TriangleCorners(diagonal, half);
                var moved = corners.Max(c => Math.Abs(field.VertexHeight(gx + c.X, gz + c.Z) - natural.VertexHeight(gx + c.X, gz + c.Z)));
                var slope = Slope(field, gx, gz, corners);
                if (moved < 50 || slope >= 0.5) continue;
                // a rock patch left on nearly flat ground in the middle of sand or road reads as the wall it was, so it becomes sand;
                // next to a real outcrop or hillside it stays rock (just passable), or the sand would bite a sawtooth into the rock
                var soft = 0;
                for (var dz = -1; dz <= 1; dz++)
                for (var dx = -1; dx <= 1; dx++)
                    for (var h = 0; h < 2; h++)
                        if ((dx != 0 || dz != 0) && (painted.Contains((gx + dx, gz + dz)) || At(gx + dx, gz + dz, h) is { TexFlag: 0, PolyFlag: not 0, Bank: 2 })) soft++;
                var toSand = slope < 0.35 && IsRock(cube, p) && soft >= 10;
                changes.Add((cube, x, z, half, (toSand ? sand.With(diagonal: diagonal) : p.With(col: false)).Raw, toSand));
            }
        }
        foreach (var c in changes) c.Cube.SetPolygon(c.X, c.Z, c.Half, c.Raw);
        var cleared = changes.Count; var repainted = changes.Count(c => c.Sand);
        if (cleared > 0) report.Notes.Add($"{cleared} blocking rock triangles that the shaping left nearly flat made passable ({repainted} repainted as sand)");
    }

    // A planned lap (RaceTrackPlan.Heights) is cut into mountainsides and built up over valleys and the sea, and one part of it runs on a
    // terrace above another: the banks the shaping leaves beside it are steep, and the engine lifts a car straight onto higher ground it
    // moves into, however much higher, unless the ground's triangle blocks (EXTFUNC.CPP ReajustPosExt) -- an ordinary bank was a ramp up
    // the cliff to the next terrace. So every cell of the shaping that it left steeper than SteepBank (rise over run) is painted as the
    // blocking rock. A verge cell holding a step of more than SteepVerge is the same (PaintRoad).
    private const double SteepBank = 1.0, SteepVerge = 300, BankNearRoad = 12;
    // the most a verge wall's cell may rise for Twinsen to walk it (a cars-only wall); a steeper one is a cliff's face and blocks him too
    private const double FootClimb = 1200;
    // the game code of a triangle walled for the cars only (RaceTrackIsland.SoftBanks; the engine's CJ_CAR_WALL)
    public const int CarWall = 10;

    // A cell in, or within `margin` cells of, one of the plan's banks eased into a slope (its bankEases): driven onto and off from the road
    private const int EasedVerge = 2;
    private static bool EasedBank(RaceTrackPlan? plan, int gx, int gz, int margin) =>
        (plan?.BankEases ?? Array.Empty<double[]>()).Where(f => f.Length >= 5 && f[4] > 0).Any(f =>
            gx >= (int)f[0] + plan!.OriginCellX - margin && gx < (int)f[2] + plan.OriginCellX + margin &&
            gz >= (int)f[1] + plan.OriginCellZ - margin && gz < (int)f[3] + plan.OriginCellZ + margin);

    private static void WallSteepBanks(IslandFile island, Field natural, Field field, RoadIndex index, HashSet<(int, int)> painted, RaceTrackOptions o, RaceTrackReport report, RaceTrackPlan? plan = null)
    {
        var b = index.Bounds;
        // (a bank eased into a slope -- EaseBanks, the plan's bankEases -- is there to be climbed, in the car too: not walled. Citadel's ridge
        // left of the school, eased to 520 a cell, just over SteepBank, was walled for the cars only -- the user, 2026-11-16, "The area on
        // Citadel Island that we turned into a gentle slope doesn't allow Twinsen to drive up it ... as he can walk on it")
        bool Eased(int gx, int gz) => EasedBank(plan, gx, gz, EasedVerge);
        var painter = new Painter(island, o.Theme);
        var walls = new List<(int, int)>();
        for (var gz = Math.Max(0, b.Z0); gz < Math.Min(Grid, b.Z1); gz++)
        for (var gx = Math.Max(0, b.X0); gx < Math.Min(Grid, b.X1); gx++)
        {
            if (painted.Contains((gx, gz)) || Eased(gx, gz)) continue;
            if (island.CubeAt(gx / IslandCube.Cells, gz / IslandCube.Cells) is not { HasPolygons: true } cube) continue;
            var diagonal = new IslandPolygon(cube.Polygon(gx % IslandCube.Cells, gz % IslandCube.Cells, 0)).Diagonal;
            var steep = false;
            for (var half = 0; half < 2 && !steep; half++)
            {
                var corners = TriangleCorners(diagonal, half);
                var moved = corners.Max(c => Math.Abs(field.VertexHeight(gx + c.X, gz + c.Z) - natural.VertexHeight(gx + c.X, gz + c.Z)));
                // (and the island's own banks beside the road: the user, 2026-10-31, "the wall is fine, but it's driveable, so a car could
                // unintentionally skip part of the track if they lose control")
                steep = (moved >= 50 || index.Near(gx + 0.5, gz + 0.5, BankNearRoad).Count > 0) && Slope(field, gx, gz, corners) >= SteepBank;
            }
            if (steep) walls.Add((gx, gz));
        }
        // (an island whose banks Twinsen walks on -- RaceTrackIsland.SoftBanks -- keeps their own ground, grass where it was grass, and walls them
        // for the cars only: the blocking bit and game code 10, which the engine opens to Twinsen on foot -- MAPTOOLS.CPP GiveTerrainCol. The
        // user, 2026-10-27, of Citadel Island: "The steep section on the right on the citadel track can we make it grass terrain and walkable
        // as currently Twinsen slides on it and it looks ugly")
        // (every island's, since the user, 2026-10-31, of the rock these were painted with: "All the grey undrivable terrain around the track
        // like this, let's make sure this is all blended into Polar's ground too")
        {
            foreach (var (gx, gz) in walls)
            {
                if (island.CubeAt(gx / IslandCube.Cells, gz / IslandCube.Cells) is not { HasPolygons: true } cube) continue;
                int x = gx % IslandCube.Cells, z = gz % IslandCube.Cells;
                for (var half = 0; half < 2; half++) cube.SetPolygon(x, z, half, new IslandPolygon(cube.Polygon(x, z, half)).With(col: true, codeJeu: CarWall).Raw);
                painted.Add((gx, gz));
            }
            if (walls.Count > 0) report.Notes.Add($"{walls.Count} cells of steep bank the shaping left beside the road walled for the cars only, their own ground kept (steeper than {SteepBank:0.#} rise over run)");
            return;
        }
    }

    // The engine draws the sea under a cube in 4 x 4 squares, only those its info word marks (CubeBitField, LOADISLE.CPP; DrawOneSea):
    // the retail cubes mark the squares with open water, and leave out the ones under a mountain, which nothing ever sees. A planned lap
    // runs on terraces one above another, and the camera following the car sees the ground of the next terrace up from underneath, where
    // the engine draws no triangle (back faces are culled): with no sea square beneath either, that showed as a black hole in the view
    // beside the mountain lap's loops. Every square is marked, so the view through there is the sea instead, as it is round the island.
    // Where the ground is drawn it hides the sea as ever. But not a square the road runs through under the island (`under`): the sea's
    // plane is drawn over all the square, through anything under it the ground doesn't cover -- the road's way in under the island
    // seen from outside, its doorway, went down into the gas (Island CX, the user, 2026-10-16: "the door way is filled with gas"); such a
    // square keeps the retail cube's mark. (With the road's sunk stretches on into the doorways, wherever they are under the sea's height.)
    private const double SeaY = -50;   // the engine's sea height (Y_SEA, TERRAIN.H)
    private static void SeaEverywhere(IslandFile island, TrackRoad main, RaceTrackReport report)
    {
        var keep = new HashSet<(int CubeX, int CubeZ, int Bit)>();
        if (main.Under is { } under)
            for (var i = 0; i < main.Count; i++)
            {
                if (!under[i] && main.H[i] >= SeaY) continue;
                int cx = (int)Math.Floor(main.X[i] / IslandCube.Cells), cz = (int)Math.Floor(main.Z[i] / IslandCube.Cells);
                int sx = Math.Clamp((int)Math.Floor((main.X[i] - cx * IslandCube.Cells) / 16), 0, 3), sz = Math.Clamp((int)Math.Floor((main.Z[i] - cz * IslandCube.Cells) / 16), 0, 3);
                keep.Add((cx, cz, sz * 4 + sx));
            }
        // (and a square with ground under the sea in it, Polar's fortress's pit: the plane would be drawn over it)
        foreach (var (cx, cz, cube) in IslandOps.CubeCells(island))
            for (var b = 0; b < 16; b++)
                if ((cube.BitField & (1 << b)) == 0)
                {
                    var deep = false;
                    for (var vz = b / 4 * 16; vz <= (b / 4 + 1) * 16; vz++)
                        for (var vx = b % 4 * 16; vx <= (b % 4 + 1) * 16; vx++) deep |= cube.Height(vx, vz) < SeaY;
                    if (deep) keep.Add((cx, cz, b));
                }
        int marked = 0, kept = 0;
        var at = IslandOps.CubeCells(island).ToDictionary(c => c.Cube.Id, c => (c.X, c.Z));
        foreach (var cube in island.Cubes.Values)
        {
            if (cube.BitField == 0xFFFF) continue;
            var bits = cube.BitField;
            var (cx, cz) = at.TryGetValue(cube.Id, out var p) ? p : (-1, -1);
            for (var b = 0; b < 16; b++)
            {
                if ((bits & (1 << b)) != 0) continue;
                if (keep.Contains((cx, cz, b))) { kept++; continue; }
                bits |= 1 << b; marked++;
            }
            cube.BitField = bits;
        }
        if (marked > 0) report.Notes.Add($"the sea drawn under the whole of every cube ({marked} more of the engine's sea squares): no black holes where the camera sees a terrace from below" +
            (kept > 0 ? $"; {kept} squares the road runs through under the island left without" : ""));
    }

    // The corners (x, z offsets in the cell) of triangle `half` of a cell cut along `diagonal` (IslandGround's own HalfCorners).
    private static (int X, int Z)[] TriangleCorners(bool diagonal, int half) => (diagonal, half) switch
    {
        (false, 0) => new[] { (0, 0), (0, 1), (1, 1) },
        (false, _) => new[] { (1, 1), (1, 0), (0, 0) },
        (true, 0) => new[] { (1, 0), (0, 0), (0, 1) },
        _ => new[] { (0, 1), (1, 1), (1, 0) },
    };

    // Rise over run of a ground triangle.
    private static double Slope(Field field, int gx, int gz, (int X, int Z)[] c)
    {
        double P(int k, int axis) => axis == 0 ? c[k].X * 512.0 : axis == 2 ? c[k].Z * 512.0 : field.VertexHeight(gx + c[k].X, gz + c[k].Z);
        double ux = P(1, 0) - P(0, 0), uy = P(1, 1) - P(0, 1), uz = P(1, 2) - P(0, 2);
        double vx = P(2, 0) - P(0, 0), vy = P(2, 1) - P(0, 1), vz = P(2, 2) - P(0, 2);
        double nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx;
        return Math.Abs(ny) < 1e-9 ? double.MaxValue : Math.Sqrt(nx * nx + nz * nz) / Math.Abs(ny);
    }

    // Whether a triangle is textured with one of the atlas's rock tiles (rows 128-191).
    private static bool IsRock(IslandCube cube, IslandPolygon p)
    {
        if (p.TexFlag == 0) return false;
        var i = p.TextureIndex;
        if (i * 6 + 6 > cube.TextureDefs.Length) return false;
        for (var k = 0; k < 3; k++) { var v = cube.TextureDefs[i * 6 + k * 2 + 1] >> 8; if (v < 128 || v > 192) return false; }
        return true;
    }

    // Orange arrows, drawn at the resolution of the ground's own triangles (half cells) like the retail track's. A retail arrow
    // (flat bank 5, 17 triangles) is 4.95 cells long -- a right-angled head 2.1 long and 4.2 wide on a shaft 1.4 wide -- and always
    // points along a diagonal: then every edge of it lies on a cell side or a cell diagonal and the triangles draw it exactly. Ours
    // do the same: each arrow is turned onto the nearest of the eight directions the triangles draw exactly and placed where the
    // road runs that way, its tip on a cell corner. Outlines are in road-aligned cells, F forward (the tip at F = 0, the arrow
    // behind it) and U across.
    // Along a row or column: head 2 long and 4 wide on a shaft 2 wide, 6 long -- the retail proportions, and with the tip snapped to
    // the nearest cell corner the head keeps a cell clear of the curbs (a 6-wide head touched them).
    private static readonly (double F, double U)[] ArrowAxis =
    {
        (0, 0), (-2, 2), (-2, 1), (-6, 1), (-6, -1), (-2, -1), (-2, -2),
    };
    // Along a diagonal (steps of half a cell diagonal): the retail head (2.1 long, 4.2 wide) and shaft (1.4 wide), 6.4 long.
    private static readonly (double F, double U)[] ArrowDiagonal = Steps(new (double, double)[]
    {
        (0, 0), (-3, 3), (-3, 1), (-9, 1), (-9, -1), (-3, -1), (-3, -3),
    }, Math.Sqrt(0.5));
    // How far the arrow may be turned off the road's own heading to land on one of the eight: first 5 degrees, then 8, 12 and 16. (An
    // arrow at any other heading had its edges step by half cells and came out ragged -- the user, 2026-10-14, of the town circuit's
    // first arrow past the start line, 11 degrees off: "looks corrupted" -- so none is drawn at another heading: an arrow no spot of the
    // straight fits within 16 degrees of the eight is left out.)
    private static readonly double[] ArrowSnapDegrees = { 5, 8, 12, 16 };
    // The stretch searched for the arrow's spot (cells after the bend's exit) and the usual spot within it.
    private const double ArrowSearchFrom = 4, ArrowSearchTo = 36, ArrowUsual = 18;
    // Over what length of road its heading is measured (the chord, so an arrow where the road still turns sits in its lane).
    private const double ArrowChord = 7;

    private static (double F, double U)[] Steps((double F, double U)[] outline, double step) => outline.Select(p => (p.F * step, p.U * step)).ToArray();
    private static double OutlineLength((double F, double U)[] outline) => -outline.Min(p => p.F);

    // One cell of an arrow: which way the cell is cut and which of its two triangles are orange.
    private readonly record struct ArrowCell(bool Diagonal, bool Half0, bool Half1);

    // Orange arrows on the straight after each bend (and every 150 cells of a long straight), pointing the way of the lap.
    private static void MarkArrows(IslandFile island, TrackRoad r, Dictionary<(int, int), Kind> kinds, Dictionary<(int, int), ArrowCell> arrows, RaceTrackOptions o, RaceTrackReport report)
    {
        var n = r.Count;
        // find corner exits: where |kappa| drops below the threshold after a bend of at least 20 cells, plus every 140 cells on long straights
        var marks = new List<int>();
        var lastMark = -1000.0;
        for (var i = 0; i < n; i++)
        {
            if (r.Bridge[i] || r.Jump[i]) continue;
            // (a raised road's arrows are in its own pieces: RaceTrackRaisedBody)
            if (r.Raised is { } raised && raised[i]) continue;
            if (Math.Abs(r.Kappa[i]) >= 0.02) continue;
            var prevBend = false;
            for (var k = 1; k <= (int)(14 / o.Spacing); k++) if (Math.Abs(r.Kappa[At(r, i - k)]) > 0.06) { prevBend = true; break; }
            var s = r.S[i];
            var since = s - lastMark; if (since < 0) since += r.Length;
            if ((prevBend && since > 40) || since > 150)
            {
                marks.Add(i); lastMark = s;
            }
        }
        foreach (var i in marks)
            if (!PlaceArrow(island, r, i, kinds, arrows, o, report))
                report.Notes.Add($"arrow {ArrowUsual:0} cells after cell ({r.X[i]:0.0}, {r.Z[i]:0.0}) left out: no spot near it lies wholly on plain asphalt");
    }

    // One arrow for the straight that starts at point i: at the spot nearest the usual one whose heading is within
    // ArrowSnapDegrees of one of the eight exact directions (the smallest turn first), else none. The whole arrow or none of it: a
    // spot where it would touch anything but plain asphalt (a curb, the start line, a bridge deck ...) is passed over.
    private static bool PlaceArrow(IslandFile island, TrackRoad r, int i, Dictionary<(int, int), Kind> kinds, Dictionary<(int, int), ArrowCell> arrows, RaceTrackOptions o, RaceTrackReport report)
    {
        var usual = (int)(ArrowUsual / o.Spacing);
        var from = (int)(ArrowSearchFrom / o.Spacing); var to = (int)(ArrowSearchTo / o.Spacing);
        var candidates = Enumerable.Range(from, to - from + 1).OrderBy(k => Math.Abs(k - usual)).ToList();
        // (not under the road bridge's deck either, where it can't be seen)
        bool Fits(Dictionary<(int, int), ArrowCell> cells) => cells.Count > 0 && cells.Keys.All(c => kinds.TryGetValue(c, out var kind) && kind == Kind.Asphalt && !UnderBridgeDeck(report, c.Item1, c.Item2));
        void Keep(Dictionary<(int, int), ArrowCell> cells, int j, double tx, double tz)
        {
            foreach (var (cell, arrow) in cells) arrows[cell] = arrow;
            report.Arrows.Add(new[] { r.X[j], r.Z[j], tx, tz });
        }
        // (a spot within a smaller turn that didn't fit doesn't fit with a larger)
        var tried = new HashSet<int>();
        foreach (var tolerance in ArrowSnapDegrees)
        foreach (var k in candidates)
        {
            var j = At(r, i + k);
            if (r.Bridge[j] || r.Deck[j] || r.Jump[j]) continue;
            var (cx, cz) = Chord(r, j, ArrowChord, o);
            var angle = Math.Atan2(cz, cx);
            var octant = (int)Math.Round(angle / (Math.PI / 4));
            if (Math.Abs(angle - octant * Math.PI / 4) * 180 / Math.PI > tolerance || !tried.Add(k)) continue;
            // (dx, dz) one of (1,0), (1,1), (0,1) ... ; the unit heading is (dx, dz) * scale
            var dx = Math.Round(Math.Cos(octant * Math.PI / 4)); var dz = Math.Round(Math.Sin(octant * Math.PI / 4));
            var diagonal = dx != 0 && dz != 0;
            var outline = diagonal ? ArrowDiagonal : ArrowAxis;
            var scale = diagonal ? Math.Sqrt(0.5) : 1;
            var half = OutlineLength(outline) / 2;
            // the tip on the cell corner nearest to where it falls with the arrow centred on the road point
            var tipX = Math.Round(r.X[j] + dx * scale * half); var tipZ = Math.Round(r.Z[j] + dz * scale * half);
            var cells = RasteriseArrow(island, outline, tipX, tipZ, dx * scale, dz * scale);
            if (!Fits(cells)) continue;
            Keep(cells, j, dx * scale, dz * scale);
            return true;
        }
        return false;
    }

    // Whether a cell lies under the road bridge's deck (with a cell to spare).
    private static bool UnderBridgeDeck(RaceTrackReport report, int gx, int gz)
    {
        if (report.RoadBridge is not { } rb) return false;
        var dx = gx + 0.5 - rb.X; var dz = gz + 0.5 - rb.Z;
        var along = dx * rb.DirX + dz * rb.DirZ; var across = -dx * rb.DirZ + dz * rb.DirX;
        return Math.Abs(along) <= rb.Length / 1024 + 1 && Math.Abs(across) <= rb.Width / 1024 + 1;
    }

    // The road's unit heading at point j, measured over `length` cells of it.
    private static (double X, double Z) Chord(TrackRoad r, int j, double length, RaceTrackOptions o)
    {
        var reach = Math.Max(1, (int)Math.Round(length / 2 / o.Spacing));
        var a = At(r, j - reach); var b = At(r, j + reach);
        var dx = r.X[b] - r.X[a]; var dz = r.Z[b] - r.Z[a]; var len = Math.Sqrt(dx * dx + dz * dz);
        return len > 1e-6 ? (dx / len, dz / len) : (r.Tx[j], r.Tz[j]);
    }

    // Rasterises a polygon given in road-aligned cells (F along the heading (tx, tz), U across it), its origin placed at the island
    // cell position (ox, oz), at the resolution of the ground's triangles. The engine cuts a cell one of two ways (MAPTOOLS.CPP
    // GiveTriangle, read from the cell's first triangle): Sens 0 along corners 0-2 with triangle 0 where x < z, Sens 1 along
    // corners 1-3 with triangle 0 where x + z < 1. Each cell is sampled on a grid, each triangle is orange when most of its
    // samples are inside, and the cut is chosen whose triangles miss the fewest samples; a cell wholly inside, or one where both cuts
    // do equally well, keeps its own cut. (An outline whose edges all lie on cell sides and diagonals comes out exact.) The cut also
    // decides how the engine interpolates the cell's height, which is harmless here: the road is levelled flat across, so both cuts
    // give the same surface to within a few units. Returns only cells with an orange triangle.
    private static Dictionary<(int, int), ArrowCell> RasteriseArrow(IslandFile island, (double F, double U)[] outline, double ox, double oz, double tx, double tz)
    {
        const int Samples = 16;   // per cell side
        var result = new Dictionary<(int, int), ArrowCell>();
        var px = new double[outline.Length]; var pz = new double[outline.Length];
        for (var k = 0; k < outline.Length; k++)
        {
            px[k] = ox + outline[k].F * tx - outline[k].U * tz;
            pz[k] = oz + outline[k].F * tz + outline[k].U * tx;
        }
        var inside = new int[4]; var count = new int[4];   // per triangle, indexed Sens * 2 + half
        for (var gz = (int)Math.Floor(pz.Min()); gz <= (int)Math.Floor(pz.Max()); gz++)
        for (var gx = (int)Math.Floor(px.Min()); gx <= (int)Math.Floor(px.Max()); gx++)
        {
            Array.Clear(inside); Array.Clear(count);
            var total = 0;
            for (var j = 0; j < Samples; j++)
            for (var i = 0; i < Samples; i++)
            {
                var u = (i + 0.5) / Samples; var v = (j + 0.5) / Samples;
                var hit = PointInPolygon(px, pz, gx + u, gz + v) ? 1 : 0;
                var t0 = u < v ? 0 : 1; var t1 = 2 + (u + v < 1 ? 0 : 1);
                count[t0]++; inside[t0] += hit;
                count[t1]++; inside[t1] += hit;
                total += hit;
            }
            if (total == 0) continue;
            if (island.CubeAt(gx / IslandCube.Cells, gz / IslandCube.Cells) is not { HasPolygons: true } cube) continue;
            var own = new IslandPolygon(cube.Polygon(gx % IslandCube.Cells, gz % IslandCube.Cells, 0)).Diagonal;
            if (total == Samples * Samples) { result[(gx, gz)] = new ArrowCell(own, true, true); continue; }
            int Miss(int t) => Math.Min(inside[t], count[t] - inside[t]);
            bool Fill(int t) => inside[t] * 2 > count[t];
            var miss0 = Miss(0) + Miss(1); var miss1 = Miss(2) + Miss(3);
            var sens = miss0 == miss1 ? (own ? 1 : 0) : miss1 < miss0 ? 1 : 0;
            var cell = new ArrowCell(sens == 1, Fill(sens * 2), Fill(sens * 2 + 1));
            if (cell.Half0 || cell.Half1) result[(gx, gz)] = cell;
        }
        return result;
    }

    // Even-odd test of a point against a polygon.
    private static bool PointInPolygon(double[] px, double[] pz, double x, double z)
    {
        var inside = false;
        for (int a = 0, b = px.Length - 1; a < px.Length; b = a++)
            if ((pz[a] > z) != (pz[b] > z) && x < (px[b] - px[a]) * (z - pz[a]) / (pz[b] - pz[a]) + px[a]) inside = !inside;
        return inside;
    }

    private sealed class Painter
    {
        private readonly IslandFile island;
        private readonly RaceTrackTheme theme;
        public Painter(IslandFile island, RaceTrackTheme theme) { this.island = island; this.theme = theme; }
        // the page the kerb texture is on (RaceTrackTextures.KerbTextureOwnPage: 0 but where it has one of its own)
        public int KerbPage { get; init; }

        private static ushort[] Tile((int X, int Y, int W, int H) t, bool diagonal, int half) => IslandGround.TileDefinition(t.X, t.Y, t.W, t.H, diagonal, half);

        // sample words of the retail track's cells: (bank, texFlag, polyFlag, step)
        private static IslandPolygon Flat(int bank, int step) => new IslandPolygon(0).With(bank: bank, texFlag: 0, polyFlag: 3, sampleStep: step, codeJeu: 0);
        private static IslandPolygon Textured(int step) => new IslandPolygon(0).With(bank: 2, texFlag: 1, polyFlag: 0, sampleStep: step, codeJeu: 0);

        // The road's footsteps (the step: a triangle's SampleStep, the sound Twinsen's feet make on it -- GroundStepSounds), the retail Desert
        // track's: its asphalt, its red curb, its arrows and its rock stone (5), its white curb 4, its hatching 1. A flat colour's place in its
        // bank -- a theme's Pos -- is no step: the engine draws a flat triangle in its bank's colour 11 whatever its step, and the step was
        // what Twinsen heard -- the kerbs of Citadel Island rustled like its flowers, splashed like its shallows or played steps no ground of
        // the game has (the user, 2026-12-15). The verge's flat colour has the step of the land it is coloured after (VergeStep).
        public const int RoadStep = 5, CurbStep = 4, HatchStep = 1;
        public int VergeStep { get; init; } = RoadStep;

        // `arrow`: the cell carries part of an arrow -- its cut is set to the arrow's and its orange triangles painted as Kind.Arrow,
        // the others as `kind` (the asphalt tile's corners follow the new cut).
        public void Paint(int gx, int gz, Kind kind, ArrowCell? arrow = null)
        {
            var cube = island.CubeAt(gx / IslandCube.Cells, gz / IslandCube.Cells)!;
            var x = gx % IslandCube.Cells; var z = gz % IslandCube.Cells;
            var diagonal = arrow?.Diagonal ?? new IslandPolygon(cube.Polygon(x, z, 0)).Diagonal;
            for (var half = 0; half < 2; half++)
            {
                var p = Polygon(cube, arrow is { } a && (half == 0 ? a.Half0 : a.Half1) ? Kind.Arrow : kind, diagonal, half);
                cube.SetPolygon(x, z, half, Paged(p).Raw);
            }
            NoWater(gx, gz);
        }

        // A cell along a kerb (KerbCells): cut the road's way, each triangle its own paint -- or the verge's flat colour with the kerb
        // texture over it.
        public void PaintKerb(int gx, int gz, KerbCell kerb)
        {
            var cube = island.CubeAt(gx / IslandCube.Cells, gz / IslandCube.Cells)!;
            var x = gx % IslandCube.Cells; var z = gz % IslandCube.Cells;
            for (var half = 0; half < 2; half++)
            {
                // (the kerb's stripes a curb's, stone; its verge's side the verge's)
                var p = kerb.Uvs[half] is { } uv
                    ? Flat(kerb.Under.Bank, RoadStep).With(texFlag: 1, textureIndex: IslandGround.TextureIndexFor(cube, uv), diagonal: kerb.Diagonal, col: false)
                    : kerb.Kinds[half] == Kind.Sand ? Flat(kerb.Under.Bank, VergeStep).With(diagonal: kerb.Diagonal, col: false)
                    : Polygon(cube, kerb.Kinds[half], kerb.Diagonal, half);
                // (the verge's side of a kerb cell the same ground as the verge beside it: a flat colour takes the cell's light up its ramp, yellow next to Polar's brown, the
                // user, 2026-11-01: "it's almost like we now have brown and yellow as well")
                if (kerb.Uvs[half] is null && kerb.Kinds[half] == Kind.Sand && kerb.Land is { } land)
                {
                    cube.SetPolygon(x, z, half, (half == 0 ? land.A : land.B).With(diagonal: kerb.Diagonal, col: false).Raw);
                    continue;
                }
                cube.SetPolygon(x, z, half, (kerb.Uvs[half] is not null && KerbPage > 0 ? island.WithGroundTexture(p, KerbPage, p.TextureIndex) : Paged(p)).Raw);
            }
            NoWater(gx, gz);
        }

        // (the road's textures are on the ground's first page: on an island with more pages its definition is the page's and the triangle's
        // Wide bit -- IslandFile.WithGroundTexture; a flat triangle has neither)
        private IslandPolygon Paged(IslandPolygon p) =>
            island.GroundPages.Count == 0 ? p : p.TexFlag == 0 ? p.With(textureIndex: 0, wide: false) : island.WithGroundTexture(p, 0, p.TextureIndex);

        private IslandPolygon Polygon(IslandCube cube, Kind kind, bool diagonal, int half)
        {
                IslandPolygon p;
                bool col = false;
                switch (kind)
                {
                    case Kind.Asphalt: p = Textured(RoadStep).With(textureIndex: IslandGround.TextureIndexFor(cube, Tile(theme.Asphalt, diagonal, half))); break;
                    case Kind.Start:
                    case Kind.WhiteCurb: p = Textured(CurbStep).With(textureIndex: IslandGround.TextureIndexFor(cube, IslandGround.TileDefinition(theme.WhiteCurb.X, theme.WhiteCurb.Y, 1, 1, diagonal, half))); break;
                    case Kind.RedCurb: p = Flat(theme.RedCurb.Bank, RoadStep); break;
                    case Kind.Arrow: p = Flat(theme.Arrow.Bank, RoadStep); break;
                    case Kind.Hatch:
                        p = theme.FlatHatch is { } flat ? Flat(flat.Bank, HatchStep) : Textured(HatchStep).With(textureIndex: IslandGround.TextureIndexFor(cube, Tile(theme.Hatch, diagonal, half)));
                        break;
                    case Kind.Wall:
                    case Kind.Rock: p = Textured(RoadStep).With(texFlag: 3, textureIndex: IslandGround.TextureIndexFor(cube, Tile(theme.Rock, diagonal, half))); col = kind == Kind.Wall; break;
                    default: p = Flat(theme.Sand.Bank, VergeStep); break;
                }
                return p.With(diagonal: diagonal, col: col);
        }

        // A verge or bank cell drawn as the land it was, or the land near it, blocking or not
        public void Keep(int gx, int gz, IslandPolygon a, IslandPolygon b, bool col, bool carsOnly = false)
        {
            var cube = island.CubeAt(gx / IslandCube.Cells, gz / IslandCube.Cells)!;
            cube.SetPolygon(gx % IslandCube.Cells, gz % IslandCube.Cells, 0, (carsOnly ? a.With(col: true, codeJeu: CarWall) : a.With(col: col)).Raw);
            cube.SetPolygon(gx % IslandCube.Cells, gz % IslandCube.Cells, 1, (carsOnly ? b.With(col: true, codeJeu: CarWall) : b.With(col: col)).Raw);
            NoWater(gx, gz);
        }

        // no water code, no water depth under the road
        private void NoWater(int gx, int gz)
        {
            for (var dz = 0; dz <= 1; dz++)
            for (var dx = 0; dx <= 1; dx++)
                foreach (var (c, vx, vz) in island.Owners(gx + dx, gz + dz))
                    if (c.HasIntensity) c.Intensity[vz * IslandCube.Vertices + vx] &= 0x0F;
        }
    }

    // The line a lap is counted at: across the lap at the start line, from its verge on one side to past the pit lane on the other (a car
    // coming out of the pits crosses it too).
    private static (double, double, double, double, double, double)? LapLine(List<TrackRoad> roads, RaceTrackReport report)
    {
        if (report.StartLine.Count == 0) return null;
        var (x, z, _, dx, dz) = report.StartLine[0];
        if (report.StartLineSquare is { } square) (dx, dz) = square;
        var nx = -dz; var nz = dx;
        var main = roads[0];
        var at = Nearest(main, x, z);
        double left = main.VergeHalf, right = main.VergeHalf;
        double leftCurb = main.CurbHalf, rightCurb = main.CurbHalf;
        // (the line reaching further out on one side: past the verge, and past the curbs)
        void Widen(bool onRight, double verge, double curb)
        {
            if (onRight) { right = Math.Max(right, verge); rightCurb = Math.Max(rightCurb, curb); }
            else { left = Math.Max(left, verge); leftCurb = Math.Max(leftCurb, curb); }
        }
        // (a strip of road beside a raised road -- the Emerald Moon's pit lane -- at the line: the line across it too, or a car in the pit
        // lane would never cross it)
        if (main.StripLo is { } sl && main.StripHi is { } sh && sh[at] > sl[at])
        {
            if (sh[at] > 0) Widen(true, sh[at] + 0.5, sh[at]);
            if (sl[at] < 0) Widen(false, -sl[at] + 0.5, -sl[at]);
        }
        if (roads.Count > 1)
        {
            var pit = roads[1];
            // (where the pit lane crosses the line itself -- level with it along the lap -- not its point nearest the line's middle: a
            // short pit lane still moving out from the lap there (Mosquibees Island's) had its nearest point further along, nearer the
            // lap, and the gantry's post stood in the pit lane, the user, 2026-10-26)
            var level = Enumerable.Range(0, pit.Count).Where(i => Math.Abs((pit.X[i] - x) * nx + (pit.Z[i] - z) * nz) < 30).ToList();
            var best = level.Count > 0
                ? level.MinBy(i => Math.Abs((pit.X[i] - x) * dx + (pit.Z[i] - z) * dz))
                : Nearest(pit, x, z);
            var across = (pit.X[best] - x) * nx + (pit.Z[best] - z) * nz;
            Widen(across > 0, Math.Abs(across) + pit.VergeHalf, Math.Abs(across) + pit.CurbHalf);
        }
        // (a branch of the raised road beside the line -- Wannies Island's pit lane: the line across it too)
        foreach (var bp in report.BranchPlans)
            for (var i = 0; i < bp.X.Length; i++)
            {
                double ax = bp.X[i] - x, az = bp.Z[i] - z, along = ax * dx + az * dz, across = ax * nx + az * nz;
                if (Math.Abs(along) > 0.6 || Math.Abs(across) > 20 || Math.Abs(across) < 0.5) continue;
                var h = bp.Run.Halfs is { } halfs && i < halfs.Length ? halfs[i] : 2.5;
                Widen(across > 0, Math.Abs(across) + h + 0.5, Math.Abs(across) + h);
            }
        // (no further across than another part of the lap: just out of the lava lake's corner the line's end reached the road the grid
        // stands on, and a car leaving the grid crossed it there first)
        bool Alone(double t)
        {
            double px = x + nx * t, pz = z + nz * t;
            for (var m = 0; m < main.Count; m++)
            {
                var sep = Math.Abs(main.S[m] - main.S[at]); if (main.Closed) sep = Math.Min(sep, main.Length - sep);
                // (a raised road's other levels over the line don't count: the engine counts the line only near its own height)
                if (main.Raised is not null && Math.Abs(main.H[m] - main.H[at]) > RaisedLevelApart) continue;
                if (sep > 20 && Sq(main.X[m] - px) + Sq(main.Z[m] - pz) < Sq(main.CurbHalf + 1)) return false;
            }
            return true;
        }
        while (left > leftCurb && !Alone(-left)) left = Math.Max(leftCurb, left - 0.25);
        while (right > rightCurb && !Alone(right)) right = Math.Max(rightCurb, right - 0.25);
        report.StartCurbs = (leftCurb, rightCurb);
        report.LapLineHeight = report.StartLine[0].Y;
        return (x - nx * left, z - nz * left, x + nx * right, z + nz * right, dx, dz);
    }

    // The start line: a one-cell white row across the road at point i. Where the road runs within 25 degrees of the cell grid's rows or
    // columns the row is one straight column (or row) of cells through the cell the point is in; a row of the cells within half a cell
    // of the true line stepped sideways where the road runs a few degrees off the grid. Elsewhere, the cells along the true line.
    private static void MarkStartLine(TrackRoad r, int i, Dictionary<(int, int), Kind> kinds, RaceTrackReport report)
    {
        var cx = r.X[i]; var cz = r.Z[i]; var tx = r.Tx[i]; var tz = r.Tz[i];
        var heading = Math.Atan2(tz, tx);
        var quarter = Math.Round(heading / (Math.PI / 2));
        if (Math.Abs(heading - quarter * Math.PI / 2) <= 25 * Math.PI / 180)
        {
            var sx = Math.Round(Math.Cos(quarter * Math.PI / 2)); var sz = Math.Round(Math.Sin(quarter * Math.PI / 2));   // the road, on the grid
            var gx0 = (int)Math.Floor(cx); var gz0 = (int)Math.Floor(cz);
            for (var k = -8; k <= 8; k++)
            {
                // along the line: the road's grid direction turned a quarter
                var gx = gx0 - (int)sz * k; var gz = gz0 + (int)sx * k;
                var px = gx + 0.5 - cx; var pz = gz + 0.5 - cz;
                if (Math.Abs(-px * tz + pz * tx) > r.CurbHalf || !kinds.TryGetValue((gx, gz), out var was)) continue;
                kinds[(gx, gz)] = Kind.Start;
                // the curb blocks either side of the line red, so a white one doesn't run into the white line and bend its end
                if (was is Kind.RedCurb or Kind.WhiteCurb)
                    foreach (var side in new[] { 1, -1 })
                    {
                        var key = (gx + (int)sx * side, gz + (int)sz * side);
                        if (kinds.TryGetValue(key, out var next) && next == Kind.WhiteCurb) kinds[key] = Kind.RedCurb;
                    }
            }
            // the line's middle is the middle of that column across the road
            var mx = gx0 + 0.5; var mz = gz0 + 0.5;
            var along = (mx - cx) * sx + (mz - cz) * sz;
            report.StartLine.Add((cx + sx * along, cz + sz * along, r.H[i], tx, tz));
            report.StartLineSquare = (sx, sz);
            return;
        }
        for (var gz = (int)Math.Floor(cz - 6); gz <= (int)Math.Ceiling(cz + 6); gz++)
        for (var gx = (int)Math.Floor(cx - 6); gx <= (int)Math.Ceiling(cx + 6); gx++)
        {
            var px = gx + 0.5 - cx; var pz = gz + 0.5 - cz;
            var f = px * tx + pz * tz; var u = -px * tz + pz * tx;
            if (Math.Abs(f) <= 0.6 && Math.Abs(u) <= r.CurbHalf && kinds.ContainsKey((gx, gz))) kinds[(gx, gz)] = Kind.Start;
        }
        report.StartLine.Add((cx, cz, r.H[i], tx, tz));
    }

    // ---------------------------------------------------------------------------------------------------------------------
    // the gantry over the start line and the bridge-like gantry where the lap crosses itself

    // Retail gantry (the Desert track's start line): body 64 the beam, 65 and 66 its posts, all placed at one origin. Boxes are the
    // retail ZVs relative to that origin: (xMin, yMin, zMin, xMax, yMax, zMax).
    private static readonly (int Body, int[] Box)[] Gantry =
    {
        (64, new[] { -5519, 3141, -397, -141, 3990, -114 }),
        (65, new[] { -424, 28, -397, -141, 3141, -114 }),
        (66, new[] { -5519, -512, -397, -5236, 3141, -114 }),
    };
    private const double GantryCentreOffset = 2830;      // the origin is this far from the middle of the gantry, along its beam
    private const double GantryBeam = 5378;              // the beam's length (body 64's box), post to post
    private const double GantryMargin = 0.4;             // cells between an outer curb and the post outside it
    private const double GantryPost = 283 / 512.0;       // a retail post's width (bodies 65 and 66), cells
    private const double GantryClear = 1.75;             // cells a post stands clear of its kerb at the least: the race car's box reaches 1.24
                                                         // cells from its middle (RACEMOD.CPP logs it), and half a cell more
    private const double BuiltGantryClear = 3350, BuiltGantryBeam = 640;   // a built gantry's beam's underside and depth: the retail's 3990 top

    // A start gantry built to the road (RaceTrackRaisedBody.Gantry, as the raised road's): its posts GantryClear beyond the kerbs `left` and
    // `right` cells from the line's point, as tall as the retail gantry. The frame only draws; each post is solid, a box of an empty body.
    private static void BuiltGantry(IslandFile island, double cx, double cz, double height, double ex, double ez, double left, double right, string what,
        RaceTrackReport report, RaceTrackOptions o, double retailClear)
    {
        const double postHalf = 130;                        // RaceTrackRaisedBody.Gantry's post, units
        var y = (int)Math.Round(height);
        var mid = (right - left) / 2;                       // the road's middle across from the line's point, cells
        var half = (left + right) / 2 + GantryClear + postHalf / 512;
        double ox = (cx + ex * mid) * 512, oz = (cz + ez * mid) * 512;
        if (IslandDecors.Locate(island, ox, oz) is not { } at || at.Cube.Decors.Count + 3 > IslandDecors.MaxPerCubeRaceTrack)
        {
            report.Placed.Add($"{what}: no gantry -- " + (IslandDecors.Locate(island, ox, oz) is null ? "off the island" : $"its cube full ({IslandDecors.MaxPerCubeRaceTrack} decors)"));
            return;
        }
        var frame = IslandDecors.Blank(o.NewBodyBase + report.NewBodies.Count, at.X, y, at.Z, 0);
        frame.XMin = at.X - 16; frame.XMax = at.X + 16; frame.ZMin = at.Z - 16; frame.ZMax = at.Z + 16; frame.YMin = y - 200; frame.YMax = NoBoxTop;
        at.Cube.Decors.Add(frame);
        report.NewBodies.Add(RaceTrackRaisedBody.Gantry(new System.Numerics.Vector3((float)ex, 0, (float)ez), half * 512, BuiltGantryClear, BuiltGantryBeam));
        var empty = o.NewBodyBase + report.NewBodies.Count;
        report.NewBodies.Add(RaceTrackPipes.Write(new List<System.Numerics.Vector3> { System.Numerics.Vector3.Zero }, new List<LbaBodyStudio.Face>(), lit: false));
        // (the posts' boxes square to the island: as wide as a post turned with the road reaches)
        var reach = postHalf * (Math.Abs(ex) + Math.Abs(ez)) + 8;
        var boxes = new List<(double, double, double, double, double, double)>();
        var posts = new List<(double X0, double Z0, double X1, double Z1)>();
        foreach (var side in new[] { -1.0, 1.0 })
        {
            double px = ox + ex * side * half * 512, pz = oz + ez * side * half * 512;
            boxes.Add((px - reach, y - 200, pz - reach, px + reach, y + BuiltGantryClear + BuiltGantryBeam, pz + reach));
            posts.Add(((px - reach) / 512, (pz - reach) / 512, (px + reach) / 512, (pz + reach) / 512));
        }
        Palace.BrickBuilding.AddBoxes(island, empty, boxes, IslandDecors.MaxPerCubeRaceTrack);
        if (o.GantryFootings) PostFootings(island, o, posts, y, what, report);
        report.Placed.Add($"{what}: gantry built to the road at cell ({cx + ex * mid:0.0}, {cz + ez * mid:0.0}), height {y}, posts {half:0.0} cells either side of " +
                          $"the road's middle, {GantryClear:0.0} beyond its kerbs (the retail one's would have stood {Math.Max(0, retailClear):0.0} from one)");
    }

    // The gantry across the start line. One beam spans a road and its curbs; where the pit lane runs beside the start line (every track's
    // start is in the pit lane's middle) as many beams end to end as reach over both, centred on them, with the posts only at the two outer
    // ends -- a single gantry over the lap put its post on the strip between the lap and the pit lane, in the middle of the straight as a
    // driver sees it (Citadel Island's storm track). `curbs`: how far the outer curbs reach either side of the line (RaceTrackReport.StartCurbs).
    private static void PlaceGantry(IslandFile island, double cx, double cz, double height, double bisX, double bisZ, string what, RaceTrackReport report, RaceTrackOptions o,
        (double Left, double Right)? curbs = null)
    {
        // the beam runs across the road, i.e. at right angles to the way the road runs (local +X along e, to the line's right)
        var ex = -bisZ; var ez = bisX;
        var theta = Math.Atan2(-ez, ex);
        var beta = RaceTrackMath.Turn(theta);
        var cos = Math.Cos(theta); var sin = Math.Sin(theta);
        var y = (int)Math.Round(height);
        var beam = GantryBeam / 512;
        var (left, right) = curbs ?? (0, 0);
        var beams = curbs is null ? 1 : Math.Max(1, (int)Math.Ceiling((left + right + 2 * GantryMargin) / beam - 1e-9));
        var middle = beams == 1 && curbs is not null && left + right + 2 * GantryMargin <= beam ? 0 : (right - left) / 2;
        if (beams > 1)
        {
            // Beams end to end come out longer than the road and the pit lane need; the spare goes where both posts have ground under
            // them -- beyond the pit lane first, then either side evenly, then beyond the lap. Evenly, Mosquibees Island's lap-side post
            // stood past the plateau's edge, over the sea. (The ground under a post: no lower than a post's length under the road.)
            var total = beams * beam;
            bool Grounded(double across)
            {
                var g = IslandOps.Altitude(island, (cx + ex * across) * 512, (cz + ez * across) * 512);
                return g is { } h && h >= height - 1000;
            }
            var pitRight = right >= left;
            var choices = new[]
            {
                pitRight ? -(left + GantryMargin) + total / 2 : right + GantryMargin - total / 2,      // the spare beyond the pit lane
                (right - left) / 2,                                                                    // evenly
                pitRight ? right + GantryMargin - total / 2 : -(left + GantryMargin) + total / 2,      // beyond the lap
            };
            middle = choices.FirstOrDefault(m => Grounded(m - total / 2) && Grounded(m + total / 2), (right - left) / 2);
        }
        // (the retail gantry is one length, 10.5 cells post to post: over a road nearly as wide its posts stand under a car's width beyond
        // the kerbs -- 0.2 to 0.8 cells on Celebration Island's and the old moon's 9-cell roads, where the stress test's cars running wide
        // were held against them, 2026-10-16. Where either post would stand nearer its kerb than GantryClear, the gantry is built to the
        // road instead: BuiltGantry)
        if (curbs is not null && o.NewBodyBase >= 0)
        {
            var total = beams * beam;
            var leftClear = total / 2 - GantryPost - middle - left; var rightClear = middle + total / 2 - GantryPost - right;
            if (Math.Min(leftClear, rightClear) < GantryClear)
            {
                BuiltGantry(island, cx, cz, height, ex, ez, left, right, what, report, o, Math.Min(leftClear, rightClear));
                return;
            }
        }
        int placed = 0, full = 0;
        var posts = new List<(double X0, double Z0, double X1, double Z1)>();
        for (var k = 0; k < beams; k++)
        {
            var along = middle + (k + 0.5 - beams / 2.0) * beam;             // this beam's middle, across the line
            var originX = (cx + ex * (along + GantryCentreOffset / 512)) * 512; var originZ = (cz + ez * (along + GantryCentreOffset / 512)) * 512;
            if (IslandDecors.Locate(island, originX, originZ) is not { } at) continue;
            double cubeX = Math.Floor(originX / IslandFile.CubeSize) * IslandFile.CubeSize, cubeZ = Math.Floor(originZ / IslandFile.CubeSize) * IslandFile.CubeSize;
            foreach (var (body, box) in Gantry)
            {
                // (body 66 is the post at the beam's left end, 65 at its right: only the outermost ones stand)
                if (body == 66 && k != 0 || body == 65 && k != beams - 1) continue;
                var d = TurnedDecor(o.RetailBody(body), at.X, y, at.Z, beta, box, cos, sin);
                if (at.Cube.Decors.Count < IslandDecors.MaxPerCubeRaceTrack) { at.Cube.Decors.Add(d); placed++; } else full++;
                if (body != 64) posts.Add(((cubeX + d.XMin) / 512, (cubeZ + d.ZMin) / 512, (cubeX + d.XMax) / 512, (cubeZ + d.ZMax) / 512));
            }
        }
        if (placed == 0) { report.Placed.Add($"{what}: " + (full > 0 ? $"its cube full ({IslandDecors.MaxPerCubeRaceTrack} decors)" : "off the island")); return; }
        if (o.GantryFootings) PostFootings(island, o, posts, y, what, report);
        var span = beams == 1 ? "" : $", {beams} beams end to end over the lap and the pit lane beside it, posts {middle - beams * beam / 2:0.0} and {middle + beams * beam / 2:+0.0} cells across";
        report.Placed.Add($"{what}: gantry at cell ({cx:0.0}, {cz:0.0}), height {y}, turn {beta}{span}");
    }

    // The ground under the raised road's ends (CutUnderRaised): returns the vertices it set.
    private static HashSet<(int, int)> FlushRaisedEnds(IslandFile island, TrackRoad r, RaceTrackOptions o, RaceTrackReport report, HashSet<(int, int)>? keep = null)
    {
        var up = r.Raised!; var n = r.Count;
        var half = o.RaisedHalfWidth;
        // the points of each end's stretch: from where the road comes off the ground road, while the deck is still near the ground
        var end = new bool[n];
        for (var i = 0; i < n; i++)
        {
            if (!up[i] || r.Gap[i]) continue;
            for (var way = -1; way <= 1; way += 2)
            {
                var j = At(r, i + way);
                if (up[j] || r.Gap[j]) continue;
                for (var k = 0; k < n; k++)
                {
                    var p = At(r, i - way * k);
                    if (!up[p] || r.Gap[p]) break;
                    // (on until the deck is well over the ground -- or under it: there the road runs in a cutting, the cutting's)
                    var over = r.H[p] - (IslandOps.Altitude(island, r.X[p] * 512, r.Z[p] * 512) ?? 0);
                    if (over > RaisedFlush || over < -RaisedClearance) break;
                    end[p] = true;
                }
            }
        }
        // the nearest such stretch's surface for every vertex in reach: (the ground it should be, how much of it, how far it is)
        var want = new Dictionary<(int, int), (double H, double W, double D)>();
        for (var a = 0; a < n; a++)
        {
            var b = At(r, a + 1);
            if (!(end[a] || end[b]) || !up[a] || !up[b] || r.Gap[a] || r.Gap[b]) continue;
            foreach (var (gx, gz, t, d) in CellsNearSegment(r, a, b, half + RaisedFlushBlend))
            {
                var u = Math.Clamp((d - half) / RaisedFlushBlend, 0, 1);
                var w = 1 - u * u * (3 - 2 * u);
                var surface = r.H[a] + (r.H[b] - r.H[a]) * t - RaisedFlushUnder;
                if (!want.TryGetValue((gx, gz), out var was) || d < was.D) want[(gx, gz)] = (surface, w, d);
            }
        }
        var set = new HashSet<(int, int)>();
        double raised = 0, lowered = 0;
        foreach (var ((gx, gz), (surface, w, d)) in want)
        {
            if (w <= 0 || island.HeightAt(gx, gz) is not { } h) continue;
            // (a kept building's ground: only where it stands up through the deck)
            if (keep?.Contains((gx, gz)) == true && !(d <= half && h > surface)) continue;
            // (under the deck its surface; beside it, ground below it filled up towards it, ground above it brought down to it out to the
            // cutting's reach past the rail -- the engine's floor reaches a little past it -- and banked up from there)
            var to = d <= half || h < surface ? h + (surface - h) * w : Math.Min(h, surface + Math.Max(0, d - half - RaisedCutReach) * 512 * RaisedCutBank);
            if (Math.Abs(to - h) < 1) continue;
            raised = Math.Max(raised, to - h); lowered = Math.Max(lowered, h - to);
            island.SetHeight(gx, gz, (int)Math.Round(to)); set.Add((gx, gz));
        }
        if (set.Count > 0)
            report.Notes.Add($"the raised road's ends: the ground under {end.Count(e => e) * o.Spacing:0} cells of them made the deck's own surface ({set.Count} vertices, " +
                             $"raised {raised:0} and lowered {lowered:0} at the most)");
        return set;
    }

    // A gantry's post standing over a hole gets a footing (2026-10-01: the lava lake's dock is narrower than its start line's gantry, and
    // both posts stood in the sea beside it; a plan's choice, RaceTrackPlan.GantryFootings): the ground round it raised to the gantry's
    // foot out to FootingTop cells from the post, eased down to the ground as it is over FootingBlend more -- never on the road or its
    // verge -- and the cells of it that weren't drawn (the sea) drawn as rock.
    private const double FootingTop = 0.9, FootingBlend = 1.6, FootingHole = 100;

    private static void PostFootings(IslandFile island, RaceTrackOptions o, List<(double X0, double Z0, double X1, double Z1)> posts, int y, string what, RaceTrackReport report)
    {
        var painter = new Painter(island, o.Theme);
        int raised = 0, drawn = 0, footed = 0;
        foreach (var (x0, z0, x1, z1) in posts)
        {
            var under = new[] { (x0, z0), (x1, z0), (x0, z1), (x1, z1), ((x0 + x1) / 2, (z0 + z1) / 2) }.Min(p => IslandOps.Altitude(island, p.Item1 * 512, p.Item2 * 512) ?? 0);
            if (under >= y - FootingHole) continue;
            footed++;
            var reach = FootingTop + FootingBlend;
            var changed = new List<(int, int)>();
            for (var gz = (int)Math.Floor(z0 - reach); gz <= (int)Math.Ceiling(z1 + reach); gz++)
            for (var gx = (int)Math.Floor(x0 - reach); gx <= (int)Math.Ceiling(x1 + reach); gx++)
            {
                if (island.HeightAt(gx, gz) is not { } h) continue;
                var d = Math.Sqrt(Sq(Math.Max(0, Math.Max(x0 - gx, gx - x1))) + Sq(Math.Max(0, Math.Max(z0 - gz, gz - z1))));
                if (d > reach) continue;
                if (report.DistanceToRoad is { } road && road(gx, gz) < o.VergeHalfWidth) continue;
                var t = Math.Clamp((d - FootingTop) / FootingBlend, 0, 1);
                var want = h + (y - h) * (1 - t * t * (3 - 2 * t));
                if (want <= h + 1) continue;                                    // (only ever raised)
                island.SetHeight(gx, gz, (int)Math.Round(want)); raised++; changed.Add((gx, gz));
            }
            var cells = changed.SelectMany(v => new[] { (v.Item1 - 1, v.Item2 - 1), (v.Item1, v.Item2 - 1), (v.Item1 - 1, v.Item2), v }).Distinct();
            foreach (var (gx, gz) in cells)
            {
                if (island.CubeAt(gx / IslandCube.Cells, gz / IslandCube.Cells) is not { HasPolygons: true } cube || gx < 0 || gz < 0) continue;
                var x = gx % IslandCube.Cells; var z = gz % IslandCube.Cells;
                if (Drawn(cube.Polygon(x, z, 0)) || Drawn(cube.Polygon(x, z, 1))) continue;
                painter.Paint(gx, gz, Kind.Rock); drawn++;
            }
        }
        if (footed > 0) report.Notes.Add($"{what}: {footed} of the gantry's posts stood over a hole -- a footing of ground under each ({raised} vertices raised, {drawn} cells of the sea drawn as rock)");
    }

    private static void PlaceStructures(IslandFile island, TrackRoad main, List<Crossing> crossings, int startIndex, RaceTrackOptions options, RaceTrackReport report, bool planned = false)
    {
        // (a lap that is all raised road has a gantry of its own, on the road: PlaceRaised)
        if (startIndex >= 0 && report.StartLine.Count > 0 && !(main.Closed && main.Raised is { } all && all.All(u => u)))
        {
            var d = report.StartLine[0];
            var (dx, dz) = report.StartLineSquare ?? (d.DirX, d.DirZ);
            PlaceGantry(island, d.X, d.Z, d.Y, dx, dz, "start line", report, options, report.StartCurbs);
        }
        if (options.Crossing == CrossingStyle.Viaduct && !planned)
            foreach (var c in crossings) PlaceBridge(island, c.X, c.Z, main.H[c.I], c.BisX, c.BisZ, report, options);
        if ((options.Crossing == CrossingStyle.Bridge || planned) && report.RoadBridge is { } rb) PlaceDeck(island, rb, options, report);
        // (a branch of the raised road: made first, so that where it leaves the lap and comes back onto it neither road's deck has a rail
        // across the other's)
        var branchRoads = main.Raised is null ? new List<(TrackRoad Road, (BranchRun Run, double[] X, double[] Z, int From, int To) Plan)>()
            : report.BranchPlans.Select(p => (MakeBranch(main, p, options), p)).ToList();
        foreach (var (road, _) in branchRoads) { OpenRails(main, road, options); OpenRails(road, main, options); }
        // (each road's piers clear of the others' -- the helix's stood on the pit lane under it, 2026-10-15: "has a strut through it from
        // the road above")
        if (main.Raised is not null) PlaceRaised(island, main, options, report, startIndex, null, branchRoads.Select(b => b.Item1).ToList());
        foreach (var (road, plan) in branchRoads)
            PlaceBranch(island, main, road, plan, options, report, branchRoads.Select(b => b.Item1).Where(b => b != road).Append(main).ToList());
        // (a spur down onto the ground -- the Emerald Moon's ramp up from its landing pad: the ground standing over its deck out to its rails
        // brought down under it, as the lap's is -- the user, 2026-11-24, "The bottom of the slope up to the Emerald moon track from the
        // spaceship has terrain bleeding through")
        foreach (var (road, _) in branchRoads.Where(b => b.Item1.Spur && !b.Item1.FloorOnly))
            FlushOverDeck(island, new Field(island), road, options, report, new HashSet<int>(), always: true);
        // (a giant frog: a still copy of it among the island's decor, for the editor's view)
        foreach (var f in report.Frogs) RaceTrackFrog.AddDecor(island, f, options.NewBodyBase, report);
        if (report.Loops.Count > 0) PlaceLoops(island, options, report);
        if (report.FloorArrows.Count > 0) PlaceFloorArrows(island, options, report);
        if (report.Jumps.Any(j => j.Drop > 0)) PlaceJumpCameras(island, report);
    }

    // A drop's camera (RACEMOD.CPP jumpcam=): the camera that follows the car would go down the hillside behind it and into the hill, and
    // the landing would not be seen. Instead the camera stands beside the flight: of the places to either side of it, DropCamFar cells out
    // from a little past its middle, between the landing's height and a little over the take-off's, the one that sees the most of the
    // car's places along the flight and the road past the landing -- its line to each clear of the ground and of the raised road's decks
    // (through a slab, or past a rail) -- then the one whose lines pass highest over the ground, a little of that given up for each cell
    // farther out.
    private static readonly double[] DropCamFar = { 12, 15, 18 }, DropCamUp = { 0.6, 0.85, 1.05, 1.2 };

    private static void PlaceJumpCameras(IslandFile island, RaceTrackReport report)
    {
        double Ground(double x, double z) => IslandOps.Altitude(island, x * 512, z * 512) ?? 0;
        // the deck's pieces: segments between points that both have a width (a jump's gap has none)
        var points = report.Raised.Select(p => (X: p[0] / 512.0, Z: p[1] / 512.0, Y: (double)p[2], Half: p[3] / 512.0)).ToList();
        var decks = Enumerable.Range(0, Math.Max(0, points.Count - 1)).Where(i => points[i].Half > 0 && points[i + 1].Half > 0).Select(i => (A: points[i], B: points[i + 1])).ToList();
        bool Hidden(double px, double py, double pz)
        {
            foreach (var (a, b) in decks)
            {
                double sx = b.X - a.X, sz = b.Z - a.Z, l2 = sx * sx + sz * sz;
                if (l2 < 1e-9) continue;
                var t = ((px - a.X) * sx + (pz - a.Z) * sz) / l2;
                if (t < 0 || t > 1) continue;
                var lat = Math.Sqrt(Sq(px - a.X - sx * t) + Sq(pz - a.Z - sz * t));
                if (lat > a.Half + 0.3) continue;
                var y = a.Y + (b.Y - a.Y) * t;
                if (py > y - 300 && py < y - 20) return true;                          // (through the slab)
                if (lat > a.Half - 0.4 && py > y - 300 && py < y + 150) return true;    // (past a rail)
            }
            return false;
        }
        foreach (var j in report.Jumps.Where(j => j.Drop > 0))
        {
            double fx = j.LandX - j.StartX, fz = j.LandZ - j.StartZ, len = Math.Sqrt(fx * fx + fz * fz);
            if (len < 1) continue;
            fx /= len; fz /= len;
            var landY = j.Height - j.Drop;
            var sights = new List<(double X, double Y, double Z)>();
            // (the car's body, a little over the road it is on)
            const double body = 250;
            for (var u = 0.0; u <= 1.0001; u += 0.1) sights.Add((j.StartX + fx * len * u, j.Height + RaceTrackJumpAnim.DropAt(u, j.Drop) + body, j.StartZ + fz * len * u));
            for (var a = 1.0; a <= 4; a += 1) sights.Add((j.LandX + fx * a, landY + body, j.LandZ + fz * a));
            (double X, double Y, double Z, int Seen, double Clear, double Score)? best = null;
            foreach (var side in new[] { -1, 1 })
            foreach (var far in DropCamFar)
            foreach (var up in DropCamUp)
            {
                double mx = j.StartX + fx * len * 0.55, mz = j.StartZ + fz * len * 0.55;
                double ex = mx - fz * far * side, ez = mz + fx * far * side, ey = landY + (j.Height - landY) * up;
                if (ey < Ground(ex, ez) + 600) continue;
                int seen = 0; var clear = double.MaxValue;
                foreach (var (sx, sy, sz) in sights)
                {
                    var lowest = double.MaxValue; var open = true;
                    for (var t = 0.05; t < 0.97 && open; t += 0.03)
                    {
                        double px = ex + (sx - ex) * t, py = ey + (sy - ey) * t, pz = ez + (sz - ez) * t;
                        lowest = Math.Min(lowest, py - Ground(px, pz));
                        open = lowest > 0 && !Hidden(px, py, pz);
                    }
                    if (open) { seen++; clear = Math.Min(clear, lowest); }
                }
                var score = seen * 1000 + Math.Min(clear, 900) - far * 40;
                if (best is null || score > best.Value.Score) best = (ex, ey, ez, seen, clear, score);
            }
            if (best is not { Seen: > 0 } b) { report.Notes.Add("WARNING: no place for the drop's camera: the camera follows the car down"); continue; }
            report.JumpCameras.Add((j.Anim, j.CubeX, j.CubeZ, b.X, b.Y, b.Z));
            report.Notes.Add($"the drop's camera: at cell ({b.X:0.0}, {b.Z:0.0}), {b.Y:0} up; it sees {b.Seen} of {sights.Count} of the car's places along the flight and past the landing, " +
                             $"its lines to them {b.Clear:0} over the ground at the least");
        }
    }

    // Each loop's ring (RaceTrackLoopBody): a decor of its own at its foot, its box -- the ring's footprint on the road, its top far
    // under it -- touching nothing (the engine carries the car round the ring; the box's corners decide whether the ring is drawn).
    private static void PlaceLoops(IslandFile island, RaceTrackOptions o, RaceTrackReport report)
    {
        if (o.NewBodyBase < 0) { report.Notes.Add("WARNING: no place for the loops' rings was prepared (the island's OBL wasn't counted) -- no rings."); return; }
        foreach (var l in report.Loops)
        {
            var wx = l.X * 512; var wz = l.Z * 512;
            if (IslandDecors.Locate(island, wx, wz) is not { } at || at.Cube.Decors.Count >= IslandDecors.MaxPerCubeRaceTrack) { report.Notes.Add($"WARNING: the loop at cell ({l.X:0.0}, {l.Z:0.0}): no room for its ring"); continue; }
            var along = new System.Numerics.Vector3((float)l.DirX, 0, (float)l.DirZ);
            var radius = l.Radius * 512; var shift = l.Shift * 512; var half = l.Band * 512;
            var y = (int)Math.Round(l.Y);
            // (its legs down to the ground where the road steps sideways under it: no deck beside the road there for them to stand on)
            double[]? legs = null;
            if (l.Out >= 0)
                legs = RaceTrackLoopBody.LegAngles.Select(t =>
                {
                    var p = RaceTrackLoopBody.LegAt(along, radius, shift, t);
                    var ground = IslandOps.Altitude(island, wx + p.X, wz + p.Z) ?? 0;
                    return Math.Max(200, y - ground);
                }).ToArray();
            var bodies = RaceTrackLoopBody.Ring(along, radius, shift, half, l.Gap * Math.PI / 180, legs);
            if (at.Cube.Decors.Count + bodies.Count > IslandDecors.MaxPerCubeRaceTrack) { report.Notes.Add($"WARNING: the loop at cell ({l.X:0.0}, {l.Z:0.0}): no room for its ring"); continue; }
            var reach = (int)Math.Ceiling(radius + RaceTrackLoopBody.Thickness + 2 * RaceTrackLoopBody.LegHalf);
            var wide = (int)Math.Ceiling(Math.Abs(shift) / 2 + half + RaceTrackLoopBody.RailWidth);
            int ex = (int)Math.Ceiling(Math.Abs(l.DirX) * reach + Math.Abs(l.DirZ) * wide), ez = (int)Math.Ceiling(Math.Abs(l.DirZ) * reach + Math.Abs(l.DirX) * wide);
            // (the ring in quarters, a decor each at its foot, each with the ring's whole footprint as its box)
            foreach (var body in bodies)
            {
                var d = IslandDecors.Blank(o.NewBodyBase + report.NewBodies.Count, at.X, y, at.Z, 0);
                d.XMin = at.X - ex; d.XMax = at.X + ex; d.ZMin = at.Z - ez; d.ZMax = at.Z + ez; d.YMin = y - 200; d.YMax = NoBoxTop;
                at.Cube.Decors.Add(d);
                report.NewBodies.Add(body);
            }
            report.Placed.Add($"loop at cell ({l.X:0.0}, {l.Z:0.0}): a ring of {l.Radius:0.0} cells, {l.Shift:0.0} across, its band {2 * half / 512:0.0} wide{(l.Gap > 0 ? $", a gap of {l.Gap:0} degrees at its top" : "")}, height {y}");
        }
    }

    // a loop ring's band: from its middle to its rails (cells), when the plan doesn't say
    private const double LoopBandHalf = 1.3;

    // The arrows on the floor where the cars drive where they like (RaceTrackPlan.FloorArrows: the Emperor's palace's rooms, the ways on
    // through each): each a flat arrow FloorArrowLift over the floor, five cells long -- a shaft and a broad head -- in the colour of the
    // carpet's arrows, its decor's box touching nothing. One body for each way they point, the arrows that point it all using it.
    private const double FloorArrowLift = 24, FloorArrowLength = 2560, FloorArrowShaft = 320, FloorArrowHead = 800, FloorArrowHeadLength = 1024;
    private const int FloorArrowColour = 239;

    private static void PlaceFloorArrows(IslandFile island, RaceTrackOptions o, RaceTrackReport report)
    {
        if (o.NewBodyBase < 0) { report.Notes.Add("WARNING: no place for the floor's arrows was prepared (the island's OBL wasn't counted) -- no arrows."); return; }
        var bodies = new Dictionary<(int, int), int>();
        int placed = 0, left = 0;
        foreach (var a in report.FloorArrows)
        {
            double dx = a[3], dz = a[4], len = Math.Sqrt(dx * dx + dz * dz);
            if (len < 1e-6) continue;
            dx /= len; dz /= len;
            var key = ((int)Math.Round(dx * 1000), (int)Math.Round(dz * 1000));
            if (!bodies.TryGetValue(key, out var body))
            {
                body = o.NewBodyBase + report.NewBodies.Count;
                report.NewBodies.Add(FloorArrow((float)dx, (float)dz));
                bodies[key] = body;
            }
            var wx = a[0] * 512; var wz = a[1] * 512;
            if (IslandDecors.Locate(island, wx, wz) is not { } at || at.Cube.Decors.Count >= IslandDecors.MaxPerCubeRaceTrack) { left++; continue; }
            var d = IslandDecors.Blank(body, at.X, (int)Math.Round(a[2] + FloorArrowLift), at.Z, 0);
            var reach = (int)Math.Ceiling(FloorArrowLength / 2 + 64);
            d.XMin = at.X - reach; d.XMax = at.X + reach; d.ZMin = at.Z - reach; d.ZMax = at.Z + reach; d.YMin = d.Y - 64; d.YMax = NoBoxTop;
            at.Cube.Decors.Add(d);
            placed++;
        }
        report.Placed.Add($"arrows on the floor: {placed} ({bodies.Count} ways){(left > 0 ? $", {left} left out (their cubes full)" : "")}");
    }

    // A flat arrow pointing (dx, dz), its middle at the body's origin, facing up.
    private static byte[] FloorArrow(float dx, float dz)
    {
        var m = new RaceTrackRaisedBody.Mesh();
        var along = new System.Numerics.Vector3(dx, 0, dz);
        var across = new System.Numerics.Vector3(-dz, 0, dx);
        var up = System.Numerics.Vector3.UnitY;
        System.Numerics.Vector3 At(double u, double v) => along * (float)u + across * (float)v;
        double tail = -FloorArrowLength / 2, neck = FloorArrowLength / 2 - FloorArrowHeadLength, tip = FloorArrowLength / 2;
        int a = m.P(At(tail, -FloorArrowShaft)), b = m.P(At(neck, -FloorArrowShaft)), c = m.P(At(neck, FloorArrowShaft)), e = m.P(At(tail, FloorArrowShaft));
        m.Quad(a, b, c, e, FloorArrowColour, up);
        int h0 = m.P(At(neck, -FloorArrowHead)), h1 = m.P(At(tip, 0)), h2 = m.P(At(neck, FloorArrowHead));
        m.Tri(h0, h1, h2, FloorArrowColour, up);
        return m.Write();
    }

    // The racing lines past a loop (the opponents' and the test pilot's: the race-track mode takes them round it as it does the player's
    // car) run into its ring on its own lane -- left of the road's middle by half the loop's shift -- and away from it on the other. (Not
    // where the road itself steps sideways under the ring: its way in is that lane and its way out the other -- PlanRacePath.)
    private static void LaneIntoLoops(RaceTrackReport report, List<(double X, double Z, double Y, double Speed, double Radius)> line)
    {
        foreach (var l in report.Loops.Where(l => l.Out < 0))
        {
            double nx = -l.DirZ, nz = l.DirX;
            for (var i = 0; i < line.Count; i++)
            {
                var p = line[i];
                double a = (p.X - l.X) * l.DirX + (p.Z - l.Z) * l.DirZ, s = (p.X - l.X) * nx + (p.Z - l.Z) * nz;
                if (Math.Abs(a) > 16 || Math.Abs(s) > 6) continue;
                var lane = a < 0 ? -l.Shift / 2 : l.Shift / 2;
                var w = a < 0 ? Smooth((a + 16) / 8) : Smooth((16 - a) / 8);
                var t = s + (lane - s) * w;
                line[i] = (l.X + l.DirX * a + nx * t, l.Z + l.DirZ * a + nz * t, p.Y, p.Speed, p.Radius);
            }
        }
        static double Smooth(double u) { u = Math.Clamp(u, 0, 1); return u * u * (3 - 2 * u); }
    }

    // The raised road (RaceTrackPlan.Raised): its pieces, a decor body each (RaceTrackRaisedBody.Tile) RaisedPiece cells long, and a pier
    // every RaisedPier cells where the road stands RaisedPierFrom or more over the ground -- each pier a body of its own height, moved a
    // few cells along the road where it would stand on another part of the lap or in a decor object, and left out where there is no clear
    // place. The pieces' decors get a box nothing can touch: a decor's box is its collision, level and axis-aligned, and a box round a
    // sloping, turned piece would be a staircase of invisible floors and walls; the engine has the road as a floor of its own instead
    // (report.Raised, the road's middle point by point, for RACETRACK.JSON), so nothing may collide with the pieces themselves. Even a
    // box a few units across under the road's middle was a floor: on the bridge's steep fall the engine held the car's box, which
    // reaches over it, at that little box's top for as long as the car passed it, the road already hundreds of units lower, and then
    // dropped the car. So a piece's box has its top far under its own bottom (the engine's tests all need the top at or over something;
    // its bottom corners, at the piece's real place, are what decides whether the piece is drawn). A pier's box is its column, ending
    // well under the road all the way along the car's length.
    private const double RaisedPier = 10, RaisedPierFrom = 900, PierHalf = 230, PierBeam = 260;
    private const int NoBoxTop = -32000, PierClear = 5, RaisedArrowEvery = 3;
    private const double RaisedGantryClear = 2300, RaisedGantryBeam = 640;

    private static void PlaceRaised(IslandFile island, TrackRoad r, RaceTrackOptions o, RaceTrackReport report, int startIndex = -1, int[][]? branchArcs = null,
        IReadOnlyList<TrackRoad>? others = null)
    {
        // (branchArcs: r is a branch of the raised road -- PlaceBranch -- its points after the lap's in Raised, its carried jumps these, its
        // own points)
        var isBranch = branchArcs is not null;
        var offset = report.Raised.Count;
        var up = r.Raised!; var n = r.Count;
        // (a lap that is all raised road starts at its first point and closes on it)
        var loop = r.Closed && up.All(u => u);
        var first = loop ? 0 : -1;
        // (a sprint's road raised from its very first point -- the Emperor's palace's, its start on a carpet in a room -- starts there)
        if (!r.Closed && up[0]) first = 0;
        for (var i = 0; i < n && first < 0; i++) if (up[i] && !up[At(r, i - 1)]) first = i;
        if (first < 0) return;
        var span = new List<int>();
        // (a sprint's road ends where its route does: At holds the last point there. Its raised stretches -- it may have several -- are
        // one list for the engine, the ground road between them points with no width: no floor of the raised road's there)
        if (!r.Closed) { var last = Enumerable.Range(0, n).Last(i => up[i]); for (var k = first; k <= last; k++) span.Add(k); }
        else for (var k = first; up[k] && span.Count < n; k = At(r, k + 1)) span.Add(k);
        if (loop) span.Add(first);
        if (!isBranch) { report.RaisedSpan.Clear(); report.RaisedSpan.AddRange(span); }
        var half = o.RaisedHalfWidth * 512;
        double Half(int k) => (r.RaisedHalfs?[k] ?? o.RaisedHalfWidth) * 512;
        // (the strip beside the road there, cells across, or null)
        (double Lo, double Hi)? StripAt(int k) => r.StripLo is { } sl && r.StripHi is { } sh && sh[k] > sl[k] + 1e-6 ? (sl[k], sh[k]) : null;
        // (the floor beside it there that isn't drawn, cells across, or null: the race-track mode's as a strip's)
        (double Lo, double Hi)? FloorAt(int k) => r.FloorLo is { } fl && r.FloorHi is { } fh && fh[k] > fl[k] + 1e-6 ? (fl[k], fh[k]) : null;
        var banks = r.RoadBank;
        // (a jump's gap in it -- between the lips, r.Gap -- has no width: the engine's floor isn't there)
        foreach (var k in span)
        {
            // (no width where it is bare too: the roulette wheel's way round its bowl, whose floor is the race-track mode's own, without rails)
            var width = r.Gap[k] || !up[k] || r.Bare?[k] == true ? 0 : (int)Math.Round(Half(k));
            // (a strip beside it: two more numbers, from and to across -- the bank's before them, 0 if none; the floor beside it that isn't
            // drawn the same, for the engine)
            if (width > 0 && (StripAt(k) ?? FloorAt(k)) is { } strip)
                report.Raised.Add(new[] { (int)Math.Round(r.X[k] * 512), (int)Math.Round(r.Z[k] * 512), (int)Math.Round(r.H[k]), width,
                                          (int)Math.Round((banks?[k] ?? 0) * RaisedBankUnits), (int)Math.Round(strip.Lo * 512), (int)Math.Round(strip.Hi * 512) });
            else report.Raised.Add(banks is null
                ? new[] { (int)Math.Round(r.X[k] * 512), (int)Math.Round(r.Z[k] * 512), (int)Math.Round(r.H[k]), width }
                : new[] { (int)Math.Round(r.X[k] * 512), (int)Math.Round(r.Z[k] * 512), (int)Math.Round(r.H[k]), width, (int)Math.Round(banks[k] * RaisedBankUnits) });
            // (under the ground: an eighth number, the bank and the strip's before it 0 when it has none)
            if (r.Under?[k] == true) { var p = report.Raised[^1]; report.Raised[^1] = p.Concat(Enumerable.Repeat(0, Math.Max(0, 7 - p.Length))).Append(1).ToArray(); }
        }
        // (a carried jump's four places in that list, in the order the car comes to them: foot, lip, landing, the landing's foot)
        static bool InOrder(int[] ids) => ids[0] >= 0 && ids[0] < ids[1] && ids[1] < ids[2] && ids[2] < ids[3];
        // (a branch's carried jumps: its own points, after the lap's in the list)
        foreach (var j in branchArcs ?? Array.Empty<int[]>())
        {
            var ids = j.Take(4).Select(k => span.IndexOf(k) is var at and >= 0 ? at + offset : -1).ToArray();
            // (its camera's side, and how long its flight takes when it has its own time: the engine's fifth and sixth numbers)
            if (j.Length >= 4 && InOrder(ids)) report.ArcRaised.Add(ids.Concat(j.Skip(4).Take(2)).ToArray());
            else report.Notes.Add("WARNING: a carried jump of a branch of the raised road is not along it in one piece: the engine won't carry the car over it");
        }
        // (the carried jumps' feet and lips as places in that list: the engine's way over each)
        foreach (var (arc, which) in isBranch ? Enumerable.Empty<((int Foot, int Lip, int Land, int LandFoot, double S0, double S1), int)>() : report.ArcJumps.Select((a, i) => (a, i)))
        {
            var ids = new[] { arc.Foot, arc.Lip, arc.Land, arc.LandFoot }.Select(k => span.IndexOf(k)).ToArray();
            // (the camera's side, when the plan gives it: the engine's arcjump= fifth number)
            if (InOrder(ids))
                report.ArcRaised.Add(which < report.ArcCameras.Count && report.ArcCameras[which] is int side ? ids.Append(side).ToArray() : ids);
            else report.Notes.Add($"WARNING: the carried jump from cell ({r.X[arc.Foot]:0.0}, {r.Z[arc.Foot]:0.0}) is not along the raised road in one piece: the engine won't carry the car over it");
        }
        // (the boost panels, for the engine: each one's middle on the deck, the way the road runs there, its half length and half width)
        foreach (var b in r.Boosts)
        {
            var len = ((b.To - b.From) % n + n) % n;
            var mid = At(r, b.From + len / 2);
            var across = (b.Lo + b.Hi) / 2;
            double cx = r.X[mid] - r.Tz[mid] * across, cz = r.Z[mid] + r.Tx[mid] * across;
            var panel = new[] { (int)Math.Round(cx * 512), (int)Math.Round(r.H[mid]), (int)Math.Round(cz * 512), (int)Math.Round(r.Tx[mid] * 1000), (int)Math.Round(r.Tz[mid] * 1000),
                                (int)Math.Round(len * o.Spacing * 512 / 2), (int)Math.Round((b.Hi - b.Lo) * 512 / 2) };
            report.BoostPanels.Add(b.Lift > 0 ? panel.Append((int)Math.Round(b.Lift * 100)).ToArray() : panel);
            report.Notes.Add($"a boost panel at ({cx:0.0}, {cz:0.0}), {len * o.Spacing:0.0} cells long, {b.Hi - b.Lo:0.0} wide, {b.Lo:0.0}..{b.Hi:0.0} across the road");
        }
        if (o.NewBodyBase < 0) { report.Notes.Add("WARNING: no place for the raised road's bodies was prepared (the island's OBL wasn't counted) -- the raised road has no pieces."); return; }

        System.Numerics.Vector3 World(int k) => new((float)(r.X[k] * 512), (float)r.H[k], (float)(r.Z[k] * 512));
        // (across the road, to the left of the way the lap runs: level, or leaning with the road's banking)
        System.Numerics.Vector3 Across(int k) => new((float)-r.Tz[k], (float)(banks?[k] ?? 0), (float)r.Tx[k]);
        bool Add(byte[] body, double wx, double wy, double wz, int x0, int y0, int z0, int x1, int y1, int z1, bool untouchable = false)
        {
            if (IslandDecors.Locate(island, wx, wz) is not { } at || at.Cube.Decors.Count >= IslandDecors.MaxPerCubeRaceTrack) return false;
            var d = IslandDecors.Blank(o.NewBodyBase + report.NewBodies.Count, at.X, (int)Math.Round(wy), at.Z, 0);
            d.XMin = at.X + x0; d.XMax = at.X + x1; d.YMin = d.Y + y0; d.YMax = untouchable ? NoBoxTop : d.Y + y1; d.ZMin = at.Z + z0; d.ZMax = at.Z + z1;
            at.Cube.Decors.Add(d);
            report.NewBodies.Add(body);
            return true;
        }
        // (a piece round `origin`, its box round its corners, touching nothing)
        bool Place(byte[] body, System.Numerics.Vector3 origin, IEnumerable<System.Numerics.Vector3> corners)
        {
            var c = corners.ToList();
            int x0 = (int)Math.Floor(c.Min(p => p.X)), x1 = (int)Math.Ceiling(c.Max(p => p.X)), z0 = (int)Math.Floor(c.Min(p => p.Z)), z1 = (int)Math.Ceiling(c.Max(p => p.Z));
            return Add(body, origin.X, origin.Y, origin.Z, x0, -(int)RaceTrackRaisedBody.Thickness - 80, z0, x1, 0, z1, untouchable: true);
        }

        bool Striped(int k) => r.Stripe is { } st && (st.From <= st.To ? k >= st.From && k <= st.To : k >= st.From || k <= st.To);
        // (whether the place `across` (world units, the way Across runs) from point k lies on another road's own deck at about its height --
        // a branch's, past the edge of the strip beside this road: OpenRails' test, for the strip's edges)
        bool OnOtherDeck(int k, double across)
        {
            if (others is null) return false;
            double px = r.X[k] - r.Tz[k] * across / 512, pz = r.Z[k] + r.Tx[k] * across / 512;
            foreach (var other in others)
            {
                if (other == r || other.Raised is not { } otherUp) continue;
                for (var m = 0; m < other.Count; m++)
                {
                    if (!otherUp[m] || other.Gap[m] || other.Hidden?[m] == true || Math.Abs(other.H[m] - r.H[k]) > 300) continue;
                    var reach = (other.RaisedHalfs?[m] ?? o.RaisedHalfWidth) - 0.2;
                    if (Sq(other.X[m] - px) + Sq(other.Z[m] - pz) <= reach * reach) return true;
                }
            }
            return false;
        }

        // (where the island says so, and this raised road passes over: walls built up from a building cut down for it to the deck's
        // underside, and a lift on the deck down into a building -- RaceTrackIsland.DeckWalls, DeckLifts: Citadel Island's museum, 2026-10-27,
        // "add in an elevator into the track that Twinsen can take when he's on foot to go down and into the museum ... and build up the
        // walls under neath the track so they look like the track is supported by them")
        if (!isBranch)
        {
            foreach (var w in o.Island.DeckWalls ?? Array.Empty<(double X0, double Z0, double X1, double Z1, int BaseY)>())
            {
                // (the deck over the building, the lowest of it there, a little past its edges)
                var over = span.Where(k => r.X[k] >= w.X0 - 3 && r.X[k] <= w.X1 + 3 && r.Z[k] >= w.Z0 - 3 && r.Z[k] <= w.Z1 + 3).ToList();
                if (over.Count == 0) continue;
                var top = over.Min(k => r.H[k]) - RaceTrackRaisedBody.Thickness - 20 - w.BaseY;
                if (top < 200) continue;
                double hx = (w.X1 - w.X0) / 2 * 512, hz = (w.Z1 - w.Z0) / 2 * 512;
                if (Add(RaceTrackRaisedBody.Block(hx, hz, top), (w.X0 + w.X1) / 2 * 512, w.BaseY, (w.Z0 + w.Z1) / 2 * 512, -(int)hx, 0, -(int)hz, (int)hx, (int)top, (int)hz))
                    report.Notes.Add($"walls built up under the raised road on a building cut down for it: cells ({w.X0}, {w.Z0}) to ({w.X1}, {w.Z1}), from {w.BaseY} to {w.BaseY + top:0}");
            }
            foreach (var l in o.Island.DeckLifts ?? Array.Empty<(double X, double Z, int Scene, int ToX, int ToY, int ToZ)>())
            {
                if (!span.Any(k => r.X[k] >= l.X - 4 && r.X[k] <= l.X + 4 && r.Z[k] >= l.Z - 4 && r.Z[k] <= l.Z + 4)) continue;
                // (its place on the deck: nearest the deck's point there, its height the deck's)
                var k = span.Where(q => Math.Abs(r.X[q] - l.X) < 6 && Math.Abs(r.Z[q] - l.Z) < 6).MinBy(q => (r.X[q] - l.X) * (r.X[q] - l.X) + (r.Z[q] - l.Z) * (r.Z[q] - l.Z));
                var y = r.H[k] + LiftFloorRise;
                // (one large pad level with the road, drawn only: the cars run over it -- the user, 2026-10-27: "The post sticking out of the
                // track above the museum needs to go, we need one large elevator pad down, that's level with the track")
                var padBody = AddLiftPad(island, o, report, l.X, y, l.Z);
                if (padBody < 0) continue;
                // (where the lift brings Twinsen back up -- the building's way out by its window: on the road's middle beside the pad, off it,
                // or he went straight back down; along the road where the pad is on its middle)
                double bx = r.X[k], bz = r.Z[k];
                if (Math.Sqrt((bx - l.X) * (bx - l.X) + (bz - l.Z) * (bz - l.Z)) < LiftPad / 512 + 1) { bx += r.Tx[k] * 3; bz += r.Tz[k] * 3; }
                // (the pad goes down and up with the lift: the race-track mode moves its decor -- deck_lift=)
                report.DeckLifts.Add((l.X, l.Z, y, l.Scene, l.ToX, l.ToY, l.ToZ, bx, bz, padBody));
                report.Notes.Add($"a lift on the raised road at cell ({l.X}, {l.Z}), {y:0} high, down into scene {l.Scene}");
            }
        }

        // the pieces: cross-sections a cell apart, along each stretch of the road between its jumps' gaps (each ends at a lip), every one
        // with as many strips across its asphalt as the widest needs (RaceTrackRaisedBody.Tile: they meet on the same points)
        var strips = RaceTrackRaisedBody.StripsFor(span.Max(k => (r.AsphaltHalf - o.RaisedHalfWidth) * 512 + Half(k)));
        var per = Math.Max(1, (int)Math.Round(1 / o.Spacing));                    // lap points to a cell
        var cells = Math.Max(1, (int)Math.Round(o.RaisedPiece));
        int pieces = 0, left = 0;
        var runs = new List<List<int>> { new() };
        foreach (var k in span) { if (r.Gap[k] || !up[k] || r.Bare?[k] == true || r.Hidden?[k] == true || r.FloorOnly) { if (runs[^1].Count > 0) runs.Add(new()); } else runs[^1].Add(k); }
        foreach (var run in runs.Where(u => u.Count >= 2))
        for (var t = 0; t + per < run.Count + per - 1 && t < run.Count - 1; t += cells * per)
        {
            var ids = new List<int>();
            for (var j = 0; j <= cells && t + j * per < run.Count; j++) ids.Add(run[t + j * per]);
            if (ids[^1] != run[^1] && t + cells * per >= run.Count - 1) ids.Add(run[^1]);      // (the last piece reaches the stretch's end)
            if (ids.Count < 2) break;
            var origin = World(ids[ids.Count / 2]);
            origin = new((float)Math.Round(origin.X), (float)Math.Round(origin.Y), (float)Math.Round(origin.Z));
            var sections = ids.Select(k => (World(k) - origin, Across(k))).ToList();
            // (its last cross-section a little into the next piece's first cell: two pieces' bodies projected each on its own leave a
            // crack of a pixel between them where they only meet -- the background through a dotted line across the road)
            var (endMid, endAcross) = sections[^1];
            var onward = System.Numerics.Vector3.Normalize(endMid - sections[^2].Item1);
            sections[^1] = (endMid + onward * (float)RaceTrackRaisedBody.PieceOverlap, endAcross);
            // (the start line, where it is on a lap that is all raised road: the cell after its point painted white)
            var line = -1;
            for (var j = 0; j + 1 < ids.Count && startIndex >= 0 && loop; j++) if (ids[j] == startIndex) line = j;
            // (the plan's stripe along the road, cell by cell: between the Emerald Moon's straight and its pit lane)
            var striped = ids.Take(ids.Count - 1).Select((k, j) => Striped(k) && Striped(ids[j + 1])).ToArray();
            // (the boost panels over these cells: how far across each reaches, and how many cells into it the cell is -- its chevrons)
            var boosted = ids.Take(ids.Count - 1).Select((k, j) =>
            {
                foreach (var b in r.Boosts)
                {
                    int into = ((k - b.From) % n + n) % n, next = ((ids[j + 1] - b.From) % n + n) % n, len = ((b.To - b.From) % n + n) % n;
                    if (into <= len && next <= len && next > into) return ((double Lo, double Hi, int Q)?)(b.Lo * 512, b.Hi * 512, into / per);
                }
                return null;
            }).ToArray();
            // (an arrow on every third piece, the way the lap runs; none across the stripe or a boost panel)
            var arrow = !r.Spur && pieces % RaisedArrowEvery == 1 && ids.Count == cells + 1 && line < 0 && !striped.Any(b => b) && boosted.All(b => b is null);
            // (a strip beside the road over these cells -- the Emerald Moon's pit lane: where it meets the road's edge, the road's deck
            // reaches across to its far edge, one deck; where it is apart, a deck of its own beside it, clear space between)
            if (ids.Any(k => StripAt(k) is not null))
            {
                left += StripPieces(ids, sections, origin, t / per, line);
                continue;
            }
            var opened = r.OpenMinus is null && r.OpenPlus is null ? null : ids.Select(k => (r.OpenMinus?[k] == true, r.OpenPlus?[k] == true)).ToList();
            var flushed = r.FlushMinus is null && r.FlushPlus is null ? null : ids.Select(k => (r.FlushMinus?[k] == true, r.FlushPlus?[k] == true)).ToList();
            var body = RaceTrackRaisedBody.Tile(sections, t / per, r.AsphaltHalf * 512, r.CurbHalf * 512, half, arrow, line,
                r.RaisedHalfs is null ? null : ids.Select(k => Half(k) - half).ToArray(),
                r.Stripe is { } st && !o.PitFence ? st.Offset * 512 : double.NaN, striped, strips, r.Themes?[ids[ids.Count / 2]],   // (under a fence, no stripe)
                boosted.Any(b => b is not null) ? boosted : null, opened, flushed);
            // (its box over its footprint, touching nothing: the engine leaves out a decor whose middle is behind the camera unless a corner
            // of its box is in front of it -- 3DEXT/DECORS.CPP -- and a piece whose middle had just passed under the camera was a hole)
            var corners = ids.SelectMany(k => new[] { -1, 1 }.Select(side => World(k) + new System.Numerics.Vector3((float)-r.Tz[k], 0, (float)r.Tx[k]) * (float)(side * (Half(k) + 64)) - origin));
            if (Place(body, origin, corners)) pieces++; else left++;
        }

        // A piece of road with a strip beside it (StripAt), its sections from `sections` (round `origin`): cut where the strip meets the
        // road's edge or leaves it into runs, each one deck -- the road's reaching to the strip's far edge -- or two, the road's and the
        // strip's, the clear space between. Returns the decors left out.
        int StripPieces(List<int> ids, List<(System.Numerics.Vector3 Mid, System.Numerics.Vector3 Across)> sections, System.Numerics.Vector3 origin, int block, int line)
        {
            // (how a cell is: 0 no strip, 1 the strip at the road's edge -- one deck -- 2 apart; a cell's kind is its ends' larger)
            int Kind(int k) => StripAt(k) is not { } s ? 0 : s.Lo * 512 <= Half(k) + 1 && s.Hi * 512 >= -Half(k) - 1 ? 1 : 2;
            var stripAsphalt = RaceTrackRaisedBody.StripsFor(span.Where(k => StripAt(k) is not null).Max(k => (StripAt(k)!.Value.Hi - StripAt(k)!.Value.Lo) / 2 * 512
                                                                                                                + (r.AsphaltHalf - o.RaisedHalfWidth) * 512));
            var missed = 0;
            System.Numerics.Vector3 Flat(int k) => new((float)-r.Tz[k], 0, (float)r.Tx[k]);
            var j0 = 0;
            while (j0 + 1 < ids.Count)
            {
                var kind = Math.Max(Kind(ids[j0]), Kind(ids[j0 + 1]));
                var j1 = j0 + 1;
                while (j1 + 1 < ids.Count && Math.Max(Kind(ids[j1]), Kind(ids[j1 + 1])) == kind) j1++;
                var run = Enumerable.Range(j0, j1 - j0 + 1).ToList();
                var lineAt = line >= j0 && line < j1 ? line - j0 : -1;
                // (each section's extent across: from lo to hi, world units)
                List<(System.Numerics.Vector3 Mid, System.Numerics.Vector3 Across)> Shifted(Func<int, double> lo, Func<int, double> hi)
                    => run.Select(j => (sections[j].Mid + sections[j].Across * (float)((lo(ids[j]) + hi(ids[j])) / 2), sections[j].Across)).ToList();
                double[] Wider(Func<int, double> lo, Func<int, double> hi) => run.Select(j => (hi(ids[j]) - lo(ids[j])) / 2 - half).ToArray();
                IEnumerable<System.Numerics.Vector3> Corners(Func<int, double> lo, Func<int, double> hi)
                    => run.SelectMany(j => new[] { lo(ids[j]) - 64, hi(ids[j]) + 64 }.Select(u => World(ids[j]) + Flat(ids[j]) * (float)u - origin));
                double RoadLo(int k) => -Half(k);
                double RoadHi(int k) => Half(k);
                // the road's deck: as far as the strip reaches where the two are one
                Func<int, double> deckLo = kind == 1 ? k => Math.Min(-Half(k), StripAt(k) is { } s ? s.Lo * 512 : -Half(k)) : RoadLo;
                Func<int, double> deckHi = kind == 1 ? k => Math.Max(Half(k), StripAt(k) is { } s ? s.Hi * 512 : Half(k)) : RoadHi;
                var deck = RaceTrackRaisedBody.Tile(Shifted(deckLo, deckHi), block + j0, r.AsphaltHalf * 512, r.CurbHalf * 512, half, false, lineAt,
                    Wider(deckLo, deckHi), double.NaN, null, strips, r.Themes?[ids[run[run.Count / 2]]]);
                if (!Place(deck, origin, Corners(deckLo, deckHi))) missed++;
                if (kind == 2)
                {
                    // the strip's own deck (where it has none at a section -- its last cell before the road's edge -- as narrow as a deck goes)
                    double Lo(int k) => StripAt(k) is { } s ? s.Lo * 512 : Half(k);
                    double Hi(int k) => StripAt(k) is { } s ? Math.Max(s.Hi * 512, s.Lo * 512 + 2 * (o.RaisedHalfWidth - r.AsphaltHalf) * 512 + 64) : Half(k) + 2 * (o.RaisedHalfWidth - r.AsphaltHalf) * 512 + 64;
                    // (no rail along an edge where a branch's deck runs on from it -- the Emerald Moon's ramp off the pit lane, 2026-11-17)
                    var stripOpen = run.Select(j => (OnOtherDeck(ids[j], Lo(ids[j])), OnOtherDeck(ids[j], Hi(ids[j])))).ToList();
                    var strip = RaceTrackRaisedBody.Tile(Shifted(Lo, Hi), block + j0, r.AsphaltHalf * 512, r.CurbHalf * 512, half, false, lineAt,
                        Wider(Lo, Hi), double.NaN, null, stripAsphalt, r.Themes?[ids[run[run.Count / 2]]], null, stripOpen.Any(e => e.Item1 || e.Item2) ? stripOpen : null);
                    if (!Place(strip, origin, Corners(Lo, Hi))) missed++;
                }
                j0 = j1;
            }
            return missed;
        }

        // the gantry over a start line that is on the raised road: one body, its posts on the rails (nothing collides with it)
        if (loop && startIndex >= 0)
        {
            var at = World(startIndex);
            var gantry = RaceTrackRaisedBody.Gantry(new System.Numerics.Vector3((float)-r.Tz[startIndex], 0, (float)r.Tx[startIndex]), Half(startIndex), RaisedGantryClear, RaisedGantryBeam,
                r.Themes?[startIndex]);
            if (Add(gantry, Math.Round(at.X), Math.Round(at.Y), Math.Round(at.Z), -16, -(int)RaceTrackRaisedBody.Thickness - 80, -16, 16, 0, 16, untouchable: true))
                report.Placed.Add($"start line: a gantry on the raised road at cell ({r.X[startIndex]:0.0}, {r.Z[startIndex]:0.0}), height {r.H[startIndex]:0}, {RaisedGantryClear + RaisedGantryBeam:0} to its top");
            else left++;
        }

        if (o.PitFence && r.Stripe is { } fenced && o.FenceSection is { } section && o.FencePost is { } post) left += PlaceFence(island, r, o, report, fenced, section, post);

        var (piers, none) = o.PierBodies is { } stand && o.SceneryObl is { } obl && RaceTrackScenery.Load(island, obl) is { } scenery
            ? PlacePiersOnScenery(island, r, o, report, span, loop, scenery, stand, Across, Add, ref left)
            : PlacePiers(island, r, o, report, span, Across, Add, ref left, others);
        if (left > 0) report.Notes.Add($"WARNING: {left} pieces of the raised road were left out: the cube already holds {IslandDecors.MaxPerCubeRaceTrack} decors");
        report.Placed.Add($"raised road{(isBranch ? "'s branch" : "")}: {(span.Count(k => up[k]) - (loop ? 1 : 0)) * o.Spacing:0} cells in {pieces} pieces of {o.RaisedPiece:0} cells and {piers} piers" +
                          (none > 0 ? $" ({none} more left out: no clear ground under the road there)" : "") +
                          $", {report.NewBodies.Count} new decor bodies from {o.NewBodyBase} on");
    }

    // A branch of the raised road (RaceTrackPlan.Branches): its own road -- the plan's points as they are, half a cell apart, its heights and
    // widths, the gaps of its carried jumps, its boost panels -- its pieces and piers as the lap's (PlaceRaised), its points after the lap's
    // in Raised behind a point with no width, and where it leaves the lap and comes back onto it (RaisedBranches).
    private static TrackRoad MakeBranch(TrackRoad main, (BranchRun Run, double[] X, double[] Z, int From, int To) plan, RaceTrackOptions o)
    {
        var run = plan.Run;
        var n = plan.X.Length;
        var b = new TrackRoad { Name = "branch", Closed = false, X = plan.X.ToArray(), Z = plan.Z.ToArray(), Planned = run.Heights.ToArray(),
            RaisedHalfs = run.Halfs is { } h && h.Length == n ? h.ToArray() : null, Spur = plan.To < 0, FloorOnly = run.Floor };
        b.AsphaltHalf = main.AsphaltHalf; b.CurbHalf = main.CurbHalf; b.VergeHalf = main.VergeHalf; b.Blend = main.Blend;
        Geometry(b, o);
        b.H = run.Heights.ToArray();
        b.Raised = Enumerable.Repeat(true, n).ToArray();
        b.Deck = Enumerable.Repeat(true, n).ToArray();
        b.Gap = new bool[n]; b.Void = new bool[n]; b.Jump = new bool[n]; b.Lip = new bool[n]; b.Bridge = new bool[n]; b.Landing = new bool[n]; b.UnderDeck = new bool[n];
        b.Arc = new bool[n];
        foreach (var j in run.ArcJumps ?? Array.Empty<int[]>())
            if (j.Length >= 4) for (var k = Math.Max(0, j[1] + 1); k < Math.Min(n, j[2]); k++) { b.Gap[k] = true; b.Void[k] = true; b.Arc[k] = true; }
        // (a teleporter's gap: no road, nothing flown)
        foreach (var g in (run.Gaps ?? Array.Empty<int[]>()).Where(g => g.Length >= 2))
            for (var k = Math.Max(0, g[0]); k <= Math.Min(n - 1, g[1]); k++) { b.Gap[k] = true; b.Void[k] = true; }
        // (the lap's colours, where it has one theme all round -- the Temple of Bú's Halloween deck)
        if (main.Themes is { Length: > 0 } themes && themes.All(t => t is not null && t == themes[0])) b.Themes = Enumerable.Repeat(themes[0], n).ToArray();
        foreach (var p in (run.BoostPanels ?? Array.Empty<double[]>()).Where(p => p.Length >= 4))
            b.Boosts.Add(((int)p[0], (int)p[1], Math.Min(p[2], p[3]), Math.Max(p[2], p[3]), p.Length > 4 ? p[4] : 0));
        b.Hidden = new bool[n];
        foreach (var span in (run.Hidden ?? Array.Empty<int[]>()).Where(s => s.Length >= 2))
            for (var k = Math.Max(0, span[0]); k <= Math.Min(n - 1, span[1]); k++) b.Hidden[k] = true;
        return b;
    }

    // A spur's barrier (BranchRun.RaceShut): where its middle comes off the lap's deck -- the first of its points past the lap's edge
    // (RaceTrackOptions.RaisedHalfWidth, or the lap's own width there) by GateOut cells -- [x, z, its height, the way the spur runs there, its half width there].
    private const double GateOut = 0.6;
    private static int[]? SpurGate(TrackRoad main, TrackRoad spur, RaceTrackOptions o)
    {
        for (var k = 1; k < spur.Count - 1; k++)
        {
            var (near, at) = (double.MaxValue, -1);
            for (var m = 0; m < main.Count; m++)
            {
                if (main.Raised?[m] != true || Math.Abs(main.H[m] - spur.H[k]) > 600) continue;
                var d = Sq(main.X[m] - spur.X[k]) + Sq(main.Z[m] - spur.Z[k]);
                if (d < near) (near, at) = (d, m);
            }
            if (at < 0) return null;
            var edge = (main.RaisedHalfs?[at] ?? o.RaisedHalfWidth) + GateOut;
            if (Math.Sqrt(near) < edge) continue;
            double dx = spur.X[k + 1] - spur.X[k - 1], dz = spur.Z[k + 1] - spur.Z[k - 1];
            var beta = (int)Math.Round(Math.Atan2(dx, dz) * 2048 / Math.PI) & 4095;
            return new[] { (int)Math.Round(spur.X[k] * 512), (int)Math.Round(spur.Z[k] * 512), (int)Math.Round(spur.H[k]), beta, (int)Math.Round((spur.RaisedHalfs?[k] ?? o.RaisedHalfWidth) * 512) };
        }
        return null;
    }

    // Where one raised road's rail lies on another's deck, at about its height -- a branch leaving the lap or coming back onto it -- the
    // first road has no rail on that side there (TrackRoad.OpenMinus, OpenPlus).
    private static void OpenRails(TrackRoad r, TrackRoad other, RaceTrackOptions o)
    {
        if (r.Raised is not { } up || other.Raised is not { } otherUp) return;
        r.OpenMinus ??= new bool[r.Count]; r.OpenPlus ??= new bool[r.Count];
        for (var k = 0; k < r.Count; k++)
        {
            if (!up[k] || r.Gap[k]) continue;
            var half = r.RaisedHalfs?[k] ?? o.RaisedHalfWidth;
            foreach (var side in new[] { -1, 1 })
            {
                double px = r.X[k] - r.Tz[k] * side * half, pz = r.Z[k] + r.Tx[k] * side * half;
                for (var m = 0; m < other.Count; m++)
                {
                    if (!otherUp[m] || other.Gap[m] || other.Hidden?[m] == true || Math.Abs(other.H[m] - r.H[k]) > 300) continue;
                    var reach = (other.RaisedHalfs?[m] ?? o.RaisedHalfWidth) - 0.2;
                    if (Sq(other.X[m] - px) + Sq(other.Z[m] - pz) > reach * reach) continue;
                    if (side < 0) r.OpenMinus[k] = true; else r.OpenPlus[k] = true;
                    break;
                }
            }
        }
    }

    private static void PlaceBranch(IslandFile island, TrackRoad main, TrackRoad b, (BranchRun Run, double[] X, double[] Z, int From, int To) plan, RaceTrackOptions o, RaceTrackReport report,
        IReadOnlyList<TrackRoad> others)
    {
        var run = plan.Run;
        var n = b.Count;
        if (report.RaisedBranches.Count == 0) report.RaisedLap = report.Raised.Count;
        // (behind a point with no width: the engine's floor isn't there)
        report.Raised.Add(new[] { (int)Math.Round(b.X[0] * 512), (int)Math.Round(b.Z[0] * 512), (int)Math.Round(b.H[0]), 0 });
        var first = report.Raised.Count;
        PlaceRaised(island, b, o, report, -1, run.ArcJumps ?? Array.Empty<int[]>(), others);
        var last = report.Raised.Count - 1;
        // (a spur, To -1 -- the Emerald Moon's ramp from its landing pad: its last point on the ground, no way back onto the lap there)
        var spur = plan.To < 0;
        int from = report.RaisedSpan.IndexOf(plan.From), to = spur ? -1 : report.RaisedSpan.IndexOf(plan.To);
        if (last <= first || from < 0 || (to < 0 && !spur)) { report.Notes.Add("WARNING: a branch of the raised road doesn't leave the lap's raised road or come back onto it -- left out of the engine's road"); return; }
        report.RaisedBranches.Add(spur && run.RaceShut ? new[] { first, last, from, to, 1 } : new[] { first, last, from, to });
        // (a spur shut while racing: its barrier where its middle leaves the lap's deck, across it)
        if (spur && run.RaceShut && SpurGate(main, b, o) is { } gate) report.SpurGatePlaces.Add(gate);
        report.Notes.Add($"a {(spur ? "spur" : "branch")} of the raised road: {b.Length:0} cells from cell ({b.X[0]:0.0}, {b.Z[0]:0.0}) on the lap to ({b.X[n - 1]:0.0}, {b.Z[n - 1]:0.0}), " +
                         (spur ? $"down onto the ground there ({b.H[n - 1]:0} high), " : "back onto it, ") +
                         $"{run.ArcJumps?.Length ?? 0} carried jump(s), {b.Boosts.Count} boost panel(s)");
    }

    // A raised road's banking in the engine's file: this many to one (RACEMOD.CPP RAISED_BANK_UNITS).
    public const double RaisedBankUnits = 10000;

    // The fence along a raised road's stripe (RaceTrackPlan.PitFence): Citadel Island's white fence, a section every FenceStep along the
    // stripe from its first point to its last, turned along the road, and its end post after the last; solid, its box the section's own
    // (the road beside the Emerald Moon's pit lane runs straight along the island's grid, so a box fits it). Returns how many were left out.
    private const double FenceStep = 1000;

    private static int PlaceFence(IslandFile island, TrackRoad r, RaceTrackOptions o, RaceTrackReport report, (int From, int To, double Offset) stripe,
        byte[] section, byte[] post)
    {
        // the stripe's line, point by point (world units), and the fence's two bodies' shapes
        var line = new List<(double X, double Z, double Y)>();
        for (var k = stripe.From; ; k = At(r, k + 1))
        {
            line.Add(((r.X[k] - r.Tz[k] * stripe.Offset) * 512, (r.Z[k] + r.Tx[k] * stripe.Offset) * 512, r.H[k]));
            if (k == stripe.To || line.Count > r.Count) break;
        }
        static (float X0, float X1, float Y1, float Z0, float Z1) Bounds(byte[] body)
        {
            var b = LbaBodyStudio.Body.Read(body, 2, allowStatic: true);
            return (b.Vertices.Min(v => v.X), b.Vertices.Max(v => v.X), b.Vertices.Max(v => v.Y), b.Vertices.Min(v => v.Z), b.Vertices.Max(v => v.Z));
        }
        var sb = Bounds(section); var pb = Bounds(post);
        int sectionBody = o.NewBodyBase + report.NewBodies.Count; report.NewBodies.Add(section);
        int postBody = o.NewBodyBase + report.NewBodies.Count; report.NewBodies.Add(post);
        var cum = new List<double> { 0 };
        for (var i = 1; i < line.Count; i++) cum.Add(cum[^1] + Math.Sqrt(Sq(line[i].X - line[i - 1].X) + Sq(line[i].Z - line[i - 1].Z)));
        (double X, double Z, double Y, double DX, double DZ) Along(double s)
        {
            var i = 0;
            while (i < line.Count - 2 && cum[i + 1] < s) i++;
            var len = Math.Max(1e-6, cum[i + 1] - cum[i]); var t = Math.Clamp((s - cum[i]) / len, 0, 1);
            return (line[i].X + (line[i + 1].X - line[i].X) * t, line[i].Z + (line[i + 1].Z - line[i].Z) * t, line[i].Y + (line[i + 1].Y - line[i].Y) * t,
                (line[i + 1].X - line[i].X) / len, (line[i + 1].Z - line[i].Z) / len);
        }
        int placed = 0, left = 0;
        bool Put(int body, (float X0, float X1, float Y1, float Z0, float Z1) b, double wx, double wy, double wz, int turn)
        {
            if (IslandDecors.Locate(island, wx, wz) is not { } at || at.Cube.Decors.Count >= IslandDecors.MaxPerCubeRaceTrack) return false;
            var d = IslandDecors.Blank(body, at.X, (int)Math.Round(wy), at.Z, turn);
            // (the box: the body's own, turned as the engine turns it -- x' = x cos + z sin, z' = -x sin + z cos)
            var a = turn * 2 * Math.PI / 4096; double c = Math.Cos(a), sn = Math.Sin(a);
            var xs = new[] { b.X0, b.X1 }.SelectMany(x => new[] { b.Z0, b.Z1 }.Select(z => (X: x * c + z * sn, Z: -x * sn + z * c))).ToList();
            d.XMin = at.X + (int)Math.Floor(xs.Min(p => p.X)); d.XMax = at.X + (int)Math.Ceiling(xs.Max(p => p.X));
            d.ZMin = at.Z + (int)Math.Floor(xs.Min(p => p.Z)); d.ZMax = at.Z + (int)Math.Ceiling(xs.Max(p => p.Z));
            d.YMin = d.Y; d.YMax = d.Y + (int)Math.Ceiling(b.Y1);
            at.Cube.Decors.Add(d);
            return true;
        }
        // (the section's length along its own x: from its post to where the next one's begins)
        double s0 = -sb.X0;
        for (var s = s0; s + sb.X1 <= cum[^1] + 1; s += FenceStep)
        {
            var p = Along(s);
            // (turned so its own x runs the way the road does: the engine turns a body's x towards (cos b, -sin b))
            var turn = RaceTrackMath.Turn(Math.Atan2(-p.DZ, p.DX));
            if (Put(sectionBody, sb, p.X, p.Y, p.Z, turn)) placed++; else left++;
            s0 = s;
        }
        var end = Along(s0 + FenceStep);
        var endTurn = (RaceTrackMath.Turn(Math.Atan2(-end.DZ, end.DX)) + 2048) & 4095;
        if (Put(postBody, pb, end.X, end.Y, end.Z, endTurn)) placed++; else left++;
        report.Placed.Add($"pit lane fence: {placed} pieces of Citadel Island's white fence along the stripe, {cum[^1] / 512:0.0} cells, {(left > 0 ? $"{left} left out (the cube's decors are full)" : "solid")}");
        return left;
    }

    private delegate bool AddDecor(byte[] body, double wx, double wy, double wz, int x0, int y0, int z0, int x1, int y1, int z1, bool untouchable = false);

    // The piers under the road's middle, on the ground: one every RaisedPier cells, moved a few cells along the road where it would stand
    // on another part of the lap, where an opponent waits or in a decor object's box.
    // (a lane between buildings: walls this high within PierLane cells either side of a pier's place; a door: PierDoor cells round it)
    private const double PierLane = 3.5, PierLaneWall = 1200, PierDoor = 3;
    private static (int Piers, int None) PlacePiers(IslandFile island, TrackRoad r, RaceTrackOptions o, RaceTrackReport report, List<int> span,
        Func<int, System.Numerics.Vector3> across, AddDecor add, ref int left, IReadOnlyList<TrackRoad>? others = null)
    {
        var up = r.Raised!; var n = r.Count;
        (double X0, double Z0, double X1, double Z1, double Y1)[] boxes = IslandOps.CubeCells(island).SelectMany(c => c.Item3.Decors.Select(d =>
            ((c.Item1 * (double)IslandFile.CubeSize + d.XMin) / 512, (c.Item2 * (double)IslandFile.CubeSize + d.ZMin) / 512,
             (c.Item1 * (double)IslandFile.CubeSize + d.XMax) / 512, (c.Item2 * (double)IslandFile.CubeSize + d.ZMax) / 512, (double)d.YMax))).ToArray();
        bool Clear(int k, double ground)
        {
            // not on another part of the lap (any road under this point, raised or on the ground -- not one under the ground, `under`:
            // Island CX's ring under its outside road, whose wider east lane took four piers away, 2026-10-17) ...
            for (var m = 0; m < n; m++)
            {
                var sep = Math.Abs(r.S[m] - r.S[k]); sep = Math.Min(sep, r.Length - sep);
                if (sep < 12 || r.Under?[m] == true) continue;
                var reach = (up[m] ? r.RaisedHalfs?[m] ?? o.RaisedHalfWidth : r.VergeHalf) + 1.2;
                if (Sq(r.X[m] - r.X[k]) + Sq(r.Z[m] - r.Z[k]) < reach * reach && r.H[m] < r.H[k] - 300) return false;
            }
            // ... nor on another road of the raised road's -- the lap's under a branch, a branch under the lap (the pit lane under the
            // helix) -- where it has a deck of its own (not in a jump's gap, nor where it lies on this road)
            foreach (var other in others ?? Array.Empty<TrackRoad>())
            {
                if (other.Raised is not { } otherUp) continue;
                for (var m = 0; m < other.Count; m++)
                {
                    if (other.Gap.Length > m && other.Gap[m] || other.Hidden?[m] == true) continue;
                    var reach = (otherUp[m] ? other.RaisedHalfs?[m] ?? o.RaisedHalfWidth : other.VergeHalf) + 1.2;
                    if (Sq(other.X[m] - r.X[k]) + Sq(other.Z[m] - r.Z[k]) < reach * reach) return false;
                }
            }
            // ... nor where an opponent's car waits
            foreach (var p in report.Pits) if (Sq(p.X - r.X[k]) + Sq(p.Z - r.Z[k]) < Sq(2.5)) return false;
            // ... nor in a decor object that stands there
            foreach (var b in boxes)
                if (r.X[k] > b.X0 - 0.7 && r.X[k] < b.X1 + 0.7 && r.Z[k] > b.Z0 - 0.7 && r.Z[k] < b.Z1 + 0.7 && b.Y1 > ground + 50) return false;
            // ... nor in the way of those on foot: in a lane between buildings -- walls close on both sides of it, across or along -- nor
            // at a door into an inside scene (the user, 2026-10-27, Citadel Island: "The entrance to the port area on Citadel has a track
            // support in the way, let's just remove the support")
            bool Wall(double x0, double z0, double x1, double z1) => boxes.Any(b => b.X1 > x0 && b.X0 < x1 && b.Z1 > z0 && b.Z0 < z1 && b.Y1 > ground + PierLaneWall);
            double x = r.X[k], z = r.Z[k];
            if (Wall(x - PierLane, z - 1, x - 0.7, z + 1) && Wall(x + 0.7, z - 1, x + PierLane, z + 1)) return false;
            if (Wall(x - 1, z - PierLane, x + 1, z - 0.7) && Wall(x - 1, z + 0.7, x + 1, z + PierLane)) return false;
            foreach (var d in o.DoorBoxes)
                if (x > d.X0 - PierDoor && x < d.X1 + PierDoor && z > d.Z0 - PierDoor && z < d.Z1 + PierDoor) return false;
            foreach (var (nx, nz, reach) in o.Island?.NoPiersAt ?? Array.Empty<(double, double, double)>())
                if (Sq(x - nx) + Sq(z - nz) < reach * reach) return false;
            return true;
        }
        int piers = 0, none = 0;
        var every = (int)Math.Round(RaisedPier / o.Spacing);
        for (var t = every / 2; t < span.Count; t += every)
        {
            if (!up[span[t]]) continue;                                                      // (a sprint's ground road between its stretches)
            if (r.FloorOnly) break;                                                          // (a spur over a floor that is there)
            // (one due at or near a place no pier stands, RaceTrackIsland.NoPiersAt: none at all -- moved along, it stood a few cells down
            // the same alley, 2026-10-27)
            if ((o.Island?.NoPiersAt ?? Array.Empty<(double, double, double)>()).Any(np => Sq(r.X[span[t]] - np.Item1) + Sq(r.Z[span[t]] - np.Item2) < Sq(np.Item3 + 4))) { none++; continue; }
            var placed = false;
            foreach (var shift in new[] { 0, 2, -2, 4, -4, 6, -6, 8, -8 })
            {
                var at = t + shift;
                if (at < 1 || at >= span.Count - 1) continue;
                var k = span[at];
                if (r.Gap[k] || r.Gap[span[at - 1]] || r.Gap[span[at + 1]]) continue;      // (not in a jump's gap)
                if (r.Bare?[k] == true) continue;                                            // (nor under the roulette wheel's lane)
                if (r.Hidden?[k] == true) continue;                                          // (nor under a frog: its pad's stalk holds it)
                if (r.Under?[k] == true) { placed = true; break; }                           // (nor under the ground: nothing to stand on)
                if (!up[k] || !up[span[at - 1]] || !up[span[at + 1]]) continue;
                var ground = IslandOps.Altitude(island, r.X[k] * 512, r.Z[k] * 512) ?? 0;
                var road = Math.Min(r.H[k], Math.Min(r.H[span[at - 1]], r.H[span[at + 1]]));
                var height = road - RaceTrackRaisedBody.Thickness - ground;
                // (the road's lowest within a car's length of the pier: the column's box ends under that)
                var lowest = Enumerable.Range(-PierClear, 2 * PierClear + 1).Where(j => at + j >= 0 && at + j < span.Count).Min(j => r.H[span[at + j]]);
                if (height < RaisedPierFrom) { placed = true; break; }        // low enough to need none
                if (!Clear(k, ground)) continue;
                var body = RaceTrackRaisedBody.Pier(height, PierHalf, across(k), (r.RaisedHalfs?[k] ?? o.RaisedHalfWidth) * 512 - 150, PierBeam, PierHalf, r.Themes?[k]);
                var top = (int)Math.Round(Math.Min(height - PierBeam - 60, lowest - ground - 420));
                if (add(body, r.X[k] * 512, ground, r.Z[k] * 512, -(int)PierHalf, 0, -(int)PierHalf, (int)PierHalf, Math.Max(1, top), (int)PierHalf))
                {
                    piers++;
                    report.Notes.Add(FormattableString.Invariant($"  a pier at cell ({r.X[k]:0.0}, {r.Z[k]:0.0}), {height:0} high"));
                }
                else left++;
                placed = true;
                break;
            }
            if (!placed) none++;
        }
        return (piers, none);
    }

    // The piers of a road that stands among things (RaceTrackPlan.PierBodies: the Elevator Platform's lap, round a tower, over its decks
    // and over itself): each stands on what is really under it -- the sea, the ground, or a deck the plan lets it stand on -- and clear of
    // everything else's real shape, the lap's other levels included. Under the road's middle where it can; else beside the road, outside
    // its rail, with its beam reaching under the road from there -- on a helix that puts a level's columns beside the levels below it.
    // One every RaisedPier cells, moved up to four cells along the road to find a place.
    private const double PierBeside = 0.6;       // cells from the rail to the middle of a column beside the road
    private static (int Piers, int None) PlacePiersOnScenery(IslandFile island, TrackRoad r, RaceTrackOptions o, RaceTrackReport report, List<int> span, bool loop,
        RaceTrackScenery scenery, HashSet<int> stand, Func<int, System.Numerics.Vector3> across, AddDecor add, ref int left)
    {
        var n = r.Count;
        var count = loop ? span.Count - 1 : span.Count;
        int Point(int at) => loop ? span[((at % count) + count) % count] : span[Math.Clamp(at, 0, count - 1)];
        // what a column at a place (world units) can stand on, up to `top`: the height, or null when something is in its way
        double? Footing(double wx, double wz, double top)
        {
            double? foot = null;
            foreach (var (dx, dz) in new[] { (0.0, 0.0), (-PierHalf, -PierHalf), (PierHalf, -PierHalf), (PierHalf, PierHalf), (-PierHalf, PierHalf) })
            {
                var ground = IslandOps.Altitude(island, wx + dx, wz + dz) ?? 0;
                var y = ground;
                if (scenery.Under(wx + dx, wz + dz, top) is { } under && under.Y > ground + 60)
                {
                    if (!stand.Contains(under.Body)) return null;
                    y = under.Y;
                }
                if (foot is { } f && Math.Abs(f - y) > 60) return null;        // (half on a deck, half off it)
                foot ??= y;
            }
            return foot;
        }
        int piers = 0, none = 0;
        var every = (int)Math.Round(RaisedPier / o.Spacing);
        for (var t = every / 2; t < count; t += every)
        {
            var placed = false;
            foreach (var shift in new[] { 0, 2, -2, 4, -4, 6, -6, 8, -8 })
            {
                var at = t + shift;
                if (!loop && (at < 1 || at >= count - 1)) continue;
                var k = Point(at);
                var a = across(k);
                var bank = a.Y;
                var half = (r.RaisedHalfs?[k] ?? o.RaisedHalfWidth) * 512;
                // (beside the road: the outside of a bend first)
                var outer = r.Kappa[k] > 0 ? -1 : 1;
                foreach (var side in new[] { 0, outer, -outer })
                {
                    var lateral = side * (half + PierBeside * 512);               // from the road's middle, to the left positive
                    double wx = r.X[k] * 512 + a.X * lateral, wz = r.Z[k] * 512 + a.Z * lateral;
                    // the road's underside over the column (the banked surface carried out to it), and its lowest a car's length either way
                    var road = Enumerable.Range(-1, 3).Min(j => r.H[Point(at + j)]) + bank * lateral;
                    var top = road - RaceTrackRaisedBody.Thickness;
                    if (Footing(wx, wz, top) is not { } foot) continue;
                    var height = top - foot;
                    if (height < RaisedPierFrom) { if (side == 0) placed = true; break; }        // low enough to need none
                    // not through another part of the lap: no part of the road lower than this one within its width of the column
                    var blocked = false;
                    for (var m = 0; m < n && !blocked; m++)
                    {
                        var sep = Math.Abs(r.S[m] - r.S[k]); sep = Math.Min(sep, r.Length - sep);
                        if (sep < 12 || r.H[m] > r.H[k] - 300) continue;
                        blocked = Sq(r.X[m] * 512 - wx) + Sq(r.Z[m] * 512 - wz) < Sq((r.RaisedHalfs?[m] ?? o.RaisedHalfWidth) * 512 + PierHalf + 60);
                    }
                    // ... nor where an opponent's car waits, nor through anything that stands there
                    foreach (var p in report.Pits) if (Sq(p.X * 512 - wx) + Sq(p.Z * 512 - wz) < Sq(2.5 * 512)) blocked = true;
                    if (blocked || scenery.Touches(wx - PierHalf - 40, foot + 80, wz - PierHalf - 40, wx + PierHalf + 40, top - 40, wz + PierHalf + 40)) continue;
                    // the beam: under the road from rail to rail, and out to the column when that stands beside it
                    double lo = Math.Min(-(half - 150) - lateral, -PierHalf), hi = Math.Max(half - 150 - lateral, PierHalf);
                    var body = RaceTrackRaisedBody.Pier(height, PierHalf, a, lo, hi, PierBeam, PierHalf, r.Themes?[k]);
                    var lowest = Enumerable.Range(-PierClear, 2 * PierClear + 1).Min(j => r.H[Point(at + j)]) - Math.Abs(bank) * half;
                    var box = (int)Math.Round(Math.Min(height - PierBeam - 60, lowest - foot - 420));
                    if (add(body, wx, foot, wz, -(int)PierHalf, 0, -(int)PierHalf, (int)PierHalf, Math.Max(1, box), (int)PierHalf)) piers++; else left++;
                    placed = true;
                    break;
                }
                if (placed) break;
            }
            if (!placed) none++;
        }
        return (piers, none);
    }

    // The raised road's surface at a place (island cells) for something at about height `near`: of the road's levels there, the one
    // nearest that height; null where the road isn't, or has no level within RaisedLevelApart / 2 of that height (Celebration Island's
    // bridge passes high over the apron its opponents wait on).
    private static double? RaisedFloor(TrackRoad r, RaceTrackOptions o, double x, double z, double near)
    {
        var up = r.Raised!;
        double? best = null; var score = double.MaxValue;
        for (var i = 0; i < r.Count; i++)
        {
            var j = At(r, i + 1);
            if (!up[i] || !up[j] || j == i) continue;
            double sx = r.X[j] - r.X[i], sz = r.Z[j] - r.Z[i]; var len2 = sx * sx + sz * sz;
            if (len2 < 1e-12) continue;
            var t = Math.Clamp(((x - r.X[i]) * sx + (z - r.Z[i]) * sz) / len2, 0, 1);
            double px = r.X[i] + sx * t, pz = r.Z[i] + sz * t;
            var d2 = Sq(x - px) + Sq(z - pz);
            if (d2 > Sq(r.RaisedHalfs is { } rh ? rh[i] + (rh[j] - rh[i]) * t : o.RaisedHalfWidth)) continue;
            var lat = (sx * (z - pz) - sz * (x - px)) / Math.Sqrt(len2);
            var bank = r.RoadBank is { } b ? b[i] + (b[j] - b[i]) * t : 0;
            var y = r.H[i] + (r.H[j] - r.H[i]) * t + bank * lat * 512;
            var s = Math.Abs(y - near) + Math.Sqrt(d2);
            if (s < score) { score = s; best = y; }
        }
        return best is { } b2 && Math.Abs(b2 - near) <= RaisedLevelApart / 2 ? best : null;
    }

    // The flat deck of a road-over-road bridge: a row of RaceTrackDeckBody tiles, each as wide as the upper road and a few
    // cells long, laid end to end along the bridge's own heading so the whole flat core (RoadBridgeInfo.Length) is covered.
    // RaceTrackDeckBody's mesh has local X = width (across the road) and local Z = length (along it), top surface at local Y 0.
    // The same rotation convention as PlaceGantry (whose body is authored the same way: local X the piece's long/across axis):
    // ex,ez is the world direction local +X should point along (here, across the bridge's own heading), theta = atan2(-ez, ex)
    // is the Beta the engine rotates the mesh by, and a local (lx, lz) offset lands at world (lx*cos + lz*sin, -lx*sin + lz*cos).
    // A railing piece's collision square: its centre this far outside the deck's edge, and its half size (world units). With the
    // car's own box (about 600 either way) the car's centre then stops about 5.1 cells from the centre line: wider than the
    // ramp's rock walls allow, so there is no funnel where the road meets the deck, and wide enough that the engine's nudge at a
    // cube border (a car crossing into the next cube is moved to half a brick inside it, up to 0.73 cells sideways on the
    // diagonal deck) doesn't push a car on the curb into a square. The same on the landings, where a car still carried by a
    // tile's overhang doesn't feel the rock paint either.
    private const double RailBoxOutset = 700, RailBoxHalf = 180;

    private static void PlaceDeck(IslandFile island, RoadBridgeInfo rb, RaceTrackOptions o, RaceTrackReport report)
    {
        if (o.DeckBodyIndex < 0) { report.Notes.Add("WARNING: no deck body was prepared (DESERT.OBL wasn't extended) -- the bridge has no physical deck."); return; }
        var ex = -rb.DirZ; var ez = rb.DirX;                              // across the bridge (local +X)
        var theta = Math.Atan2(-ez, ex);
        var beta = RaceTrackMath.Turn(theta);
        var cos = Math.Cos(theta); var sin = Math.Sin(theta);
        // a grid of square tiles (see RaceTrackDeckBody.AppendTo for why): whole columns across the road, whole rows along it
        var tile = o.RoadBridgeTileLength * 512;
        var cols = RaceTrackDeckBody.Columns(o);   // the edge tiles' curb strip is placed for this many columns
        var rows = Math.Max(1, (int)Math.Ceiling(rb.Length / tile - 1e-6));
        var width = cols * tile; var length = rows * tile;
        var y = (int)Math.Round(rb.Height);
        int tiles = 0, rails = 0, copies = 0, full = 0;
        (double X, double Z) ToWorld(double lx, double lz) => (lx * cos + lz * sin, -lx * sin + lz * cos);
        // one piece: its centre (lx, lz) and half sizes (hx, hz) in the deck's own frame; its collision box is the axis-aligned
        // box round its turned corners, from yMin to yMax -- or, with `box`, a square of that half size round a point of the deck's frame
        bool Put(int body, int b, double lx, double lz, double hx, double hz, int yMin, int yMax, (double Lx, double Lz, double Half)? box = null)
        {
            var (ox, oz) = ToWorld(lx, lz);
            var wx = rb.X * 512 + ox; var wz = rb.Z * 512 + oz;
            double minX = 1e18, maxX = -1e18, minZ = 1e18, maxZ = -1e18;
            if (box is { } sq)
            {
                var (bx, bz) = ToWorld(sq.Lx, sq.Lz);
                minX = bx - ox - sq.Half; maxX = bx - ox + sq.Half; minZ = bz - oz - sq.Half; maxZ = bz - oz + sq.Half;
            }
            else
                foreach (var (cx, cz) in new[] { (-hx, -hz), (hx, -hz), (-hx, hz), (hx, hz) })
                {
                    var (rx, rz) = ToWorld(cx, cz);
                    minX = Math.Min(minX, rx); maxX = Math.Max(maxX, rx); minZ = Math.Min(minZ, rz); maxZ = Math.Max(maxZ, rz);
                }
            var (n, f) = AddToCubes(island, body, b, wx, y, wz, wx + minX, wx + maxX, yMin, yMax, wz + minZ, wz + maxZ);
            copies += n; full += f;
            return n > 0;
        }
        for (var row = 0; row < rows; row++)
        for (var col = 0; col < cols; col++)
        {
            // edge columns carry the red rail on their outer side: the +X column as is, the -X column turned half round
            var body = o.DeckBodyIndex; var b = beta;
            if (col == cols - 1) body = o.DeckBodyIndex + 1;
            else if (col == 0) { body = o.DeckBodyIndex + 1; b = (beta + 2048) % 4096; }
            if (Put(body, b, -width / 2 + tile * (col + 0.5), -length / 2 + tile * (row + 0.5), tile / 2, tile / 2, y - (int)o.RoadBridgeDeckThickness, y)) tiles++;
        }
        if (o.DeckRailings)
        {
            // Along both outer edges of the deck and its two landings. The deck runs diagonally and a decor's collision box is
            // axis-aligned: a box round a whole 2-cell piece reached a cell inside the rail, and the row of them made a sawtooth
            // that stopped a car dead 3 cells from the centre line (and head-on where the road meets the deck). The engine only
            // tests the box (and uses it for nothing else but a far-distance cull), so each piece's box is a small square just
            // outside the deck's edge instead: a car anywhere on the road never touches one; a car that runs onto the concrete
            // strip is stopped before it can drive off (the gaps between the squares are narrower than the car). The boxes
            // reach well above the step a car may climb (DEMI_BRICK_Y, 128), so they are walls, not floors.
            // (local +Z runs against the bridge's heading: the landing past its end is at -Z)
            var landing = o.RoadBridgeLanding * 512;
            double from = -length / 2 - (rb.RailAhead ? landing : 0), to = length / 2 + (rb.RailBehind ? landing : 0);
            var span = to - from;
            var pieces = Math.Max(1, (int)Math.Round(span / RaceTrackDeckBody.RailLength));
            var lateral = width / 2 - RaceTrackDeckBody.RailThickness / 2;
            foreach (var side in new[] { -1, 1 })
                for (var i = 0; i < pieces; i++)
                {
                    var lz = from + (i + 0.5) * span / pieces;
                    if (Put(o.DeckBodyIndex + 2, side > 0 ? beta : (beta + 2048) % 4096, side * lateral, lz, 0, 0,
                            y - 100, y + (int)RaceTrackDeckBody.RailHeight + 100, (side * (width / 2 + RailBoxOutset), lz, RailBoxHalf))) rails++;
                }
        }
        if (full > 0) report.Notes.Add($"WARNING: {full} deck pieces were left out of a cube that already holds {IslandDecors.MaxPerCubeRaceTrack} decors");
        report.Placed.Add($"road bridge: {tiles} deck tiles ({cols} x {rows} of {o.RoadBridgeTileLength:0} cells, {width / 512:0.#} x {length / 512:0.#} cells) and {rails} railing pieces ({copies} decors in all, counting the copies in each cube a piece reaches) at cell ({rb.X:0.0}, {rb.Z:0.0}), deck height {y}, turn {beta}, over road {rb.UnderRoad}");
    }

    // Adds one decor to every cube its collision box reaches into, each copy in that cube's own frame (its position may then lie
    // outside 0..32767). The engine only knows the decors of the cube the hero is in (LOADISLE.CPP LoadCube: ListDecors is that
    // cube's list alone), for drawing and for collision alike, so a deck tile kept only in the cube that holds its centre was
    // neither seen nor solid from the next one: a car driving the deck over a cube border fell through it (Y 3436 to 388 in one
    // frame). Returns how many copies went in, and how many cubes were too full to take one.
    private static (int Placed, int Full) AddToCubes(IslandFile island, int body, int beta, double wx, int y, double wz,
        double minX, double maxX, int yMin, int yMax, double minZ, double maxZ)
    {
        var size = (double)IslandFile.CubeSize;
        int placed = 0, full = 0;
        for (var cz = (int)Math.Floor(minZ / size); cz <= (int)Math.Floor(maxZ / size); cz++)
        for (var cx = (int)Math.Floor(minX / size); cx <= (int)Math.Floor(maxX / size); cx++)
        {
            if (island.CubeAt(cx, cz) is not { } cube) continue;
            if (cube.Decors.Count >= IslandDecors.MaxPerCubeRaceTrack) { full++; continue; }
            var ox = cx * size; var oz = cz * size;
            var d = IslandDecors.Blank(body, (int)Math.Round(wx - ox), y, (int)Math.Round(wz - oz), beta);
            d.XMin = (int)Math.Floor(minX - ox); d.XMax = (int)Math.Ceiling(maxX - ox);
            d.ZMin = (int)Math.Floor(minZ - oz); d.ZMax = (int)Math.Ceiling(maxZ - oz);
            d.YMin = yMin; d.YMax = yMax;
            cube.Decors.Add(d);
            placed++;
        }
        return (placed, full);
    }

    // The retail overpass of the Desert track (bodies 68 the arched deck, 69 and 70 the abutments), boxes relative to the piece's own origin.
    private static readonly (int Body, int[] Box)[] ArchPieces =
    {
        (68, new[] { -3499, 2260, -853, -616, 3288, 340 }),
        (69, new[] { -4115, 683, -1043, -3499, 2692, 530 }),
        (70, new[] { -616, 85, -1043, 0, 2692, 530 }),
    };

    // Three arched decks side by side between the two abutments, across the two roads where the lap crosses itself. The ground is one
    // surface, so the roads meet at grade and the bridge stands over the junction: the car drives under it.
    private static void PlaceBridge(IslandFile island, double cx, double cz, double height, double bisX, double bisZ, RaceTrackReport report, RaceTrackOptions o)
    {
        var ex = -bisZ; var ez = bisX;
        var theta = Math.Atan2(-ez, ex);
        var beta = RaceTrackMath.Turn(theta);
        var cos = Math.Cos(theta); var sin = Math.Sin(theta);
        const double deckWidth = 2883, abutment = 616, decks = 3;
        var half = decks * deckWidth / 2;
        var pieces = new List<(int Body, int[] Box, double OriginX)>();
        for (var k = 0; k < decks; k++) pieces.Add((68, ArchPieces[0].Box, -half + deckWidth * (k + 0.5) + 2057.5));
        pieces.Add((69, ArchPieces[1].Box, -half - abutment + 4115));
        pieces.Add((70, ArchPieces[2].Box, half + abutment));
        var y = (int)Math.Round(height);
        var placed = 0;
        foreach (var (body, box, originLocal) in pieces)
        {
            var wx = (cx * 512 + ex * originLocal); var wz = (cz * 512 + ez * originLocal);
            if (IslandDecors.Locate(island, wx, wz) is not { } at || at.Cube.Decors.Count >= IslandDecors.MaxPerCubeRaceTrack) continue;
            var d = TurnedDecor(o.RetailBody(body), at.X, y, at.Z, beta, box, cos, sin);
            at.Cube.Decors.Add(d);
            placed++;
        }
        report.Placed.Add($"crossing bridge: {placed} pieces (3 arched decks, 2 abutments) over cell ({cx:0.0}, {cz:0.0}), road height {y}, turn {beta}");
    }

    // ---------------------------------------------------------------------------------------------------------------------
    // light

    private static void Relight(IslandFile island, RoadIndex index, int? roadLight)
    {
        var field = new IslandHeightField(island);
        var b = index.Bounds;
        var reference = island.Cubes.Values.First();
        var bake = BakeOptions.For(reference);
        for (var gz = Math.Max(0, b.Z0); gz <= Math.Min(Grid, b.Z1); gz++)
        for (var gx = Math.Max(0, b.X0); gx <= Math.Min(Grid, b.X1); gx++)
        {
            if (!island.HasVertex(gx, gz)) continue;
            var hits = index.Near(gx, gz, 14, 1);
            if (hits.Count == 0) continue;
            // (a raised road changes no ground: what lies under it keeps the island's own light, its statue's shadow and all)
            if (hits[0].Raised) continue;
            var target = IslandBake.Compute(field, new List<(double, double, double, double, double, double)>(), gx, gz, bake);
            // the steep ground under and beside the bridge's deck ends faces away from the light and baked almost black -- a dark
            // hole below the deck seen from the road; it is kept at least mid-bright
            if (hits[0].Deck || hits[0].Landing) target = Math.Max(target, 7);
            if (roadLight is { } least && hits[0].Dist <= 5) target = Math.Max(target, least);
            var current = island.LightAt(gx, gz) ?? 15;
            island.SetLight(gx, gz, (int)Math.Round(current + (target - current) * 0.9));
        }
    }

    // ---------------------------------------------------------------------------------------------------------------------
    // the island's heights and what is drawn, as flat arrays

    private sealed class Field
    {
        private readonly double[] heights = new double[(Grid + 1) * (Grid + 1)];
        private readonly bool[] drawn = new bool[Grid * Grid];

        public Field(IslandFile island)
        {
            Refresh(island);
            for (var cz = 0; cz < IslandFile.MapSize; cz++)
            for (var cx = 0; cx < IslandFile.MapSize; cx++)
            {
                if (island.CubeAt(cx, cz) is not { HasPolygons: true } cube) continue;
                for (var z = 0; z < 64; z++)
                for (var x = 0; x < 64; x++)
                {
                    drawn[(cz * 64 + z) * Grid + cx * 64 + x] = RaceTrackBuilder.Drawn(cube.Polygon(x, z, 0)) || RaceTrackBuilder.Drawn(cube.Polygon(x, z, 1));
                }
            }
        }

        public void Refresh(IslandFile island)
        {
            for (var gz = 0; gz <= Grid; gz++)
            for (var gx = 0; gx <= Grid; gx++)
            {
                var h = island.HeightAt(gx, gz);
                heights[gz * (Grid + 1) + gx] = h ?? 0;
            }
        }

        public double VertexHeight(int gx, int gz) => heights[gz * (Grid + 1) + gx];
        public void MarkDrawn(int gx, int gz) => drawn[gz * Grid + gx] = true;

        public bool Drawn(double x, double z)
        {
            var gx = (int)Math.Floor(x); var gz = (int)Math.Floor(z);
            return (uint)gx < Grid && (uint)gz < Grid && drawn[gz * Grid + gx];
        }

        public double Height(double x, double z)
        {
            var gx = Math.Clamp((int)Math.Floor(x), 0, Grid - 1); var gz = Math.Clamp((int)Math.Floor(z), 0, Grid - 1);
            var fx = Math.Clamp(x - gx, 0, 1); var fz = Math.Clamp(z - gz, 0, 1);
            double H(int ix, int iz) => heights[iz * (Grid + 1) + ix];
            return H(gx, gz) * (1 - fx) * (1 - fz) + H(gx + 1, gz) * fx * (1 - fz) + H(gx, gz + 1) * (1 - fx) * fz + H(gx + 1, gz + 1) * fx * fz;
        }
    }

    private static double Sq(double v) => v * v;
}

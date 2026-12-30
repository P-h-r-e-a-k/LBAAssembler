namespace LBAAssembler.Terrain;

// Which island a race track is built on, and what differs between islands: the files it changes, the scenes it edits, and the ground
// textures and colours the road is painted with (every island has its own texture page and palette, so the Desert track's own tile
// coordinates draw something else on another island -- RaceTrackTextures copies the road's tiles into the island's spare texture space
// and gives back where they landed).
// Where a building the road took away is put back by hand (RaceTrackIsland.RestoreAt): the building one of whose pieces has Body, moved (Dx, Dz)
// whole cells and (NudgeX, NudgeZ) units from where it stood; with a Frontage (island cells x0, z0, x1, z1, where it stood), the place before
// its doors goes with it -- its decor, and the scenes' actors, their ways' points and their zones there (RaceTrackReport.Frontages).
internal sealed record RestoreSpot(int Body, int Dx, int Dz)
{
    public int NudgeX { get; init; }
    public int NudgeZ { get; init; }
    public double[]? Frontage { get; init; }
}

internal sealed record RaceTrackIsland(
    string Name,                    // as the dialog and the log call it
    string IleFile,                 // the island's ground
    string OblFile,                 // its decor bodies (the bridge deck's are added here)
    int IslandByte,                 // what a scene's own island byte says (SceneModel.Island)
    int FirstScene, int LastScene,  // its outside scenes (the demo copies, 190 and up, are left alone)
    int PaletteEntry,               // RESS.HQR: the palette its ground is drawn with
    string PlanResource,            // the route built into the program
    (int X, int Z)? OldTrackCube)   // a retail race track to clear first (the Desert island's own)
{
    // The Desert island: the retail race track's own island, and the first track built. Its lap jumps over itself.
    public static readonly RaceTrackIsland Desert = new("Desert island", "DESERT.ILE", "DESERT.OBL", 2, 55, 73, 29,
        "RaceTrackPlan.Desert.json", (7, 10))
    {
        Crossing = CrossingStyle.Jump, Roster = RaceDriver.Desert, View = (200000, 150000),
        // (the hovercraft hire's beach in cube (10, 8) set out as LBA1's credits have it: two parasols in blue and yellow, each with two red deck
        // chairs facing the sea -- BeachHire's own bodies; the user, 2026-11-22, "The hydroglyder hire place, can we add a couple of
        // sets of umbrella's with chairs", then 2026-11-24, "let's model those in please" from LBA1's ending. Before, the Desert beach's own
        // straw umbrellas and stools were copied there, PlaceDecors)
        // (each parasol's two chairs side by side, a gap between them where its pole stands, facing the water -- the user, 2026-12-01, "let's
        // have them side by side with a gap in the centre facing the water"; and the two sets in one row with a slight gap between them --
        // the user, 2026-12-11, "there's an umbrella and two chairs side by side, then the other umbrella and two chairs are next to them
        // with a slight gap, so both sets of umbrella and chairs are side by side just with a gap between them": the chairs had faced east
        // along their row, each one behind the other, and the second set stood off to the side. Now the row runs along the shore, south-east
        // (u = (0.707, 0.707)), every chair facing the sea to the north-east (turn 512: the chair's front is its +x), through (4585, 10937),
        // behind the hire man, clear of the slope to its south-east; the poles 2,300 apart, the canopies (1,000 out from the pole) 300
        // apart, each pole's chairs 520 either side of it)
        HireBeach = new BeachHire.Spec(10, 8, new[] { (3772, 10124), (5398, 11750) },
            new[] { (3404, 9756, 512), (4140, 10492, 512), (5030, 11382, 512), (5766, 12118, 512) }),
        OldActors = new[] { (RaceTrackScenes.RacerScene, 4) },
        // (the island's people and animals away from the road stay -- the camel: the user, 2026-10-27, "Let's make sure with Desert island
        // we're not removing any actors or zones we don't need the same as we checked with citadel")
        KeepOffRoadActors = true,
        // (the Temple of Bu's doorway big enough for a car, which drives into it: TempleDoorway, the user 2026-11-17)
        WideTempleDoor = true,
        // (the two posts at the foot of the slope up to the ferry's quay, body 18, gone: the car drives up it onto the car ferry -- the user,
        // 2026-11-19, "There's two blue posts at the bottom of the slope near the ferry, we'll have to remove these two posts as they prevent
        // the car driving up the slope", "Those posts are on the desert quay")
        DropDecors = new[] { (9, 8, 17664, 15168), (9, 8, 17664, 16576) },
        // (the racers' garage, a big tent on the sand after the start line: the user, 2026-11-07)
        GarageTent = true,
        // (... where the user chose it, 2026-11-11 -- "Let's make the tent area bigger and slightly to the left ... so it doesn't go over the
        // small bit of blue that cuts in", then "Let's build it there. A specific garage space for every car with room around them to be
        // worked on": south of the start straight, just past the line, 38 by 22 cells, open north to the road; a bay for each of the
        // race's six cars)
        // (eight bays since 2026-11-16 -- Twinsen's and the Desert race's seven opponents': the user, "our tent garage currently only
        // allows for 6 so we'll need to extend it slightly to the right" -- its west end where it was, six cells longer to the east)
        GarageAt = (574.5, 722.0, 44, 22, 0, 1, 8),
        // (the School of Magic's gates open from the start -- the game unlocks them later, game variable 65, which also shows the open gates'
        // decor: the user, 2026-10-27, "The gates to the school of magic are initially closed on Desert island and get unlocked later in the
        // game, let's just start the game with them open")
        HeldVars = new[] { (65, 1) },
        // (the School of Magic's canyon: its rim back up where the levelling cut it down beside the road -- in only through the gate, as
        // the game has it: the user, 2026-10-27, "Let's raise the terrain slightly around the school of magic to force the user to access
        // it via the gate, but let's make sure we don't change the near track terrain height")
        OwnRimsAt = new[] { (535, 590, 571, 630) },
        // (and its gates themselves: the levelling raised the ground east of them up to the road and under them, the gate's leaves with it
        // but not its lintel, and Twinsen walking in from the road was stopped by the lintel -- his head under it -- or by the leaves: a
        // level sill under the gate, the lintel on it as the leaves are, and ramps down from the road's verge and down into the canyon.
        // The user, 2026-11-06: "make the slope steeper so he can walk down into the gate courtyard WITHOUT lowering the track's edge")
        GateSill = (542, 610, 615, 546, 539),
        // (its water crossing a deck over the water, the ferry's channel open under it: RaceTrackBuilder.WaterDeck)
        WaterDeck = true,
        // (three cubes of open sea east of the hovercraft hire's, (11, 7) to (11, 9), each its own scene, for the hire man's buoy course out
        // on the water: HydroCourse.Grow -- the user, 2026-12-19, "The hydroglider course still feels too cramped, are we able to make it
        // bigger, even if we need to add in an extra cube to the map")
        // (the hydroglider course's open sea; the shallows before the islet's cave mouth, the coffee flask hunt's way into Dottie's caves)
        MoreGround = (island, log) => RaceTrackStory.IsletLanding(HydroCourse.Grow(island, log), log), NewCubes = HydroCourse.SeaCubes,
    };

    // Citadel Island: two tracks, one for each of its files, no retail track to clear, and no buggy in its scenes (the build puts one at each
    // start line). The storm's file, CITADEL, carries a short lap round the town -- along the west rampart and off its end over a jump,
    // round the harbour and back up through a double hairpin -- with no opponents yet. Once the storm is over (chapter 2, after the
    // lighthouse; in Play, the car setup's fine weather) the engine draws the island from CITABAU instead -- the same ground with its own
    // light, palette and decor bodies -- and that carries the town circuit, with its opponents and the story. The two share the island's
    // scenes (RaceTrackScenes applies both), so the island is built with both whichever one is chosen: the two entries, the town circuit
    // and the storm track, differ only in which one Play races (RacesTwin) -- and with it the weather it plays in -- when the editor has
    // neither file open (the race track window lists the island once, as this entry). The town circuit crosses itself on a bridge.
    public static readonly RaceTrackIsland Citadel = new("Citadel Island", "CITADEL.ILE", "CITADEL.OBL", 0, 42, 50, 27,
        "RaceTrackPlan.CitadelStorm.json", null)
    {
        RoamFree = true, RockFaces = true, TownWalls = true, PortWay = true,
        TwinIleFile = "CITABAU.ILE", TwinOblFile = "CITABAU.OBL", TwinPlanResource = "RaceTrackPlan.Citadel.json", RacesTwin = true,
        // (58.6 frames a second at 848 x 480 to 60.2 at the island's own 60,000, 2026-11-02)
        View = (200000, 150000),
        Title = "Citadel Island: the town circuit (once the storm is over)", Roster = RaceDriver.CitadelStorm, TwinRoster = RaceDriver.CitadelTown, StoryLeftOut = new[] { "Zoe" },
        // (the storm track's car, scene 42, when it is fine -- its start line is under CITABAU's ground -- in the yard north of Twinsen's
        // house, flat at 250 in both files; the town circuit's, scene 49, in the storm -- its start line is CITADEL's sea -- under the
        // carport, where the island's own car stands: that one, a decor that can't be driven, goes from both files)
        ParkOwn = (540.5, 637.5, 1024, 1), ParkTwin = (544.125, 654.75, 1024, 0),
        DropDecors = new[] { (8, 10, 16448, 7552), (7, 9, 7616, 19712) }, OwnWeather = 0,
        // (the neighbour's white fence along the edge between scenes 49 and 42, east of Twinsen's yard: both its lines, either side of the
        // edge, the town circuit beside its east end)
        KeepDecorBoxes = new[] { (551.0, 638.5, 566.0, 641.0) },
        // (the lighthouse, scene 46, where the storm ends: the game's own Raph by its door and Twinsen and Zoe on its top, whom the Weather
        // Wizard's spell needs -- RaceTrackStory -- and the door's people and track points on the storm file's ground: the town circuit, in
        // the fine weather's file, cut the hill there by 2,000. Raph's fiancee went with the others, 2026-10-14 -- the user: "an NPC on the
        // track behind the lighthouse that we need to remove": she wanders between five places behind it, on the town circuit, and runs
        // after Twinsen until the keeper is back -- after the car; no script of the scene's refers to her)
        StoryEntities = new[] { RaceTrackStory.LighthouseRaph, RaceTrackStory.CoupleOnTop },
        OwnGroundAt = new[] { (46, 481.5, 661.8, 10.0) },
        // (and the woman with the umbrella who loves Raph, put aside into a wall by the build: by his lighthouse door, the user, 2026-10-31 and 2026-11-01)
        MovedActors = new[] { "citabau 50 4 11264 8500 17152", "citabau 46 6 17000 3250 12100" },
        // (the museum (scene 48, its building's top taken for the storm track's deck): walls built up from what is left of it to the deck, and
        // a lift on the deck where its upper window was, down into the museum where the window took Twinsen -- scene 15, at the window's own
        // place: the user, 2026-10-27)
        DeckWalls = new[] { (518.7, 568.5, 523.1, 572.6, 2618) },
        // (no support for the storm track's deck in the walk into the port beside the big wall, its other side open park: the user,
        // 2026-10-27, "This post blocking access to the port ... it's a track support, but let's just remove the post")
        // ... and in the alley between the curved wall and the lattice-walled shop south of it, at cell (518.9, 614.0) (the user, 2026-10-27,
        // "the post on citadel.ile is still ... there")
        NoPiersAt = new[] { (519.0, 582.0, 3.0), (518.9, 614.0, 4.0) },
        // (the car ferry's quay at the pier's end, in both weathers' files: the gangway's planks laid twice as wide, a second set beside them to
        // the west -- the user, 2026-11-20, "Still not able to drive onto the ferry from Citadel. We should probably make the board to the boat
        // slightly wider and move the blue mooring post also"; that post, moved 3 cells up the pier's west edge then, gone: DropDecors -- the
        // user, 2026-11-22, "The mooring post nearest the ferry on Citadel island we should remove to make driving onto the boat easier")
        CopyDecors = new[] { (7, 9, 8196, 20988, -1024, 0) },
        // (Twinsen's car in the story where he left it, first under the carport at his house -- not on a start line: the user, 2026-10-27)
        CarHome = (544.125, 654.75, 1024),
        // (its steep banks beside the road its own ground, walked on by Twinsen, walls to the cars only: RaceTrackBuilder.WallSteepBanks)
        SoftBanks = true,
        // (no lift down into the museum from the storm track's deck, nor from the town circuit's road -- the user, 2026-11-19: "The elevator
        // into the museum, let's remove this for both Citadel islands citadel.ile and citabau.ile, let's also remove the window from the room
        // it connects to"; Twinsen gets into that room from inside the museum, its door released by the mop and bucket: CitadelMuseumDoor.ShutWindow.
        // The deck's lift was (520.8, 568.1) down into scene 15 at (12288, 3000, 13312); the road's TwinMuseum's last pair, below)
        // (and in the town circuit's file, where the road took the museum: its front against the road's bank, the retail front (body 38)
        // moved there -- the user, 2026-10-27, "Let's put the museum on the wall where Twinsen is currently facing": scene 48 at (10966,
        // 31375), facing west. Its lift on the road above needs DeckLifts, so it is gone with the deck's)
        TwinMuseum = (38, 520.5, 570.5, 525.5, 572.4, 521.5, 573.3),
        // (the grandstand the neighbour woke up with, along the trellis fence south of the storm car's yard; and the Esmers' ship where it
        // landed, the hollow in the road's crook filled level with the road for it)
        TwinDecors = (twin, o, report) =>
        {
            LBAAssembler.Terrain.Citadel.CitadelGrandstand.Place(twin, o, report);
            LBAAssembler.Terrain.Citadel.CitadelLanding.Place(twin, o, report);
        },
        // (and the people on it)
        Crowd = (LBAAssembler.Terrain.Citadel.CitadelSpectators.File, LBAAssembler.Terrain.Citadel.CitadelSpectators.Install),
        // (and the paved path along the bank south of the museum's door level at 250 again: a fin of the bank's ground crossed it, points x
        // 529-532 at z 577-578 rising to 2,000 towards the bank, and a bump at (529, 580) -- the user, 2026-11-17, "Part of the path near
        // the tavern and the museum is angled, it looks like we could flatten this path out without affecting the race track", "just to the
        // left of the museum entrance in Citabau.ile". The road is on the bank's top, 3,460 and over, x 527 and west: untouched)
        // (and the slot at the shop's west wall between the hairpin's two legs south of the bridge, x 511-513, z 603-607: the retail
        // terrace's edge left there by the road -- a 750 ridge (x 511-512) and a 250 trench at the wall (x 513) -- a V a car slid into off the
        // lower leg's verge and could climb out of neither way: the user, 2026-11-22, "Twinsen's car has driven into the back of a building
        // and is stuck, we need to make sure the car can't get stuck in the area it's currently in". The verge's slope carried on to the wall
        // -- each column as the verge's row 608 has it -- and the ledge over it at its 700)
        TwinFlats = new[] { (529, 577, 532, 578, 250), (529, 580, 529, 580, 250),
                            (511, 603, 513, 604, 700), (510, 605, 510, 605, 545), (511, 605, 511, 607, 508), (512, 605, 512, 607, 477), (513, 605, 513, 607, 448) },
        // (... and what held it there: the shop stands a tenth of a cell inside the next cube, scene 42's -- a car driven east to the cube's edge
        // beside it (scene 43's side, where that cube's decors aren't) came over into scene 42 with its box half inside the shop's, and every
        // move after was refused (the user's car at scene 42's x 256, 2026-11-22; the harness, steps/nov22/48). Cells x 510-511 by the edge,
        // from the bridge's leg north of the shop to the shop's south face and a car's glance past it (rows 601-608), walled for the cars
        // only: no car reaches the edge there, Twinsen on foot walks it)
        TwinCarWalls = new[] { (510, 601, 511, 608) },
        // (the sewer lift by the storm track's start line, at the bottom of a pit in the town circuit's file -- the user, 2026-12-14, "This
        // sewer grate by the track on Citabau.ile let's lift it up to the level of the nieghbouring ground": RaceTrackSewerLift)
        TwinShaftRaised = true,
        // (the Tralu's cave's door, scene 45: its ledge at 5,625, x 506-511, z 470-474; the ladder against the road's side at its east end)
        TwinLadders = new[] { (511.05, 470.95, -1.0, 0.0, RaceTrackStory.TraluLadderZone) },
        // (the lifts the sewer lift by the storm track's start line: its striped frame, decor body 47 of the storm's file there, and its grate,
        // scene 42's actor 21 -- the user, 2026-10-28: "They should look like and replicate the behaviour of the elevator that goes down into
        // the sewer")
        LiftLook = (42, 21, 47, 567.5, 589.5),
        // (the harbour quay's lift into the sewers, RaceTrackStory.Chapters' Hatch: a shaft under it -- the user, 2026-11-16, "We need to build
        // an elevator shaft for the elevator to correctly go down, currently it sort of just fades through the ground then Twinsen drops
        // afterwards"; asked how, "Cut a pit in the terrain there and line it with walls ... this is what the real game appears to do" --
        // the game's own sewer lift by the start line, scene 42's actor 21, sinks between four walls into a hollow of the ground). The quay
        // there is a pier five cells across (z 603-607, the sea north of it, its railing on its south edge), flat at 750 in both files west
        // of x 471 (the town circuit's bank rises east of it, Felix the fisherman at 472): the shaft's 4 cells x 467-471, z 603-607
        // (2026-11-17: the game's own shaft's way -- its middle a cell's middle, its thin walls and grate copied: RaceTrackBuilder.LiftShafts)
        LiftShafts = new[] { (469.5, 605.5, 750) },
        // (the island's people and things away from both roads stay: the cow, the sewer lifts by the start line and over the school -- without
        // them the lift's zone took Twinsen down into the sewers and the ride back up took him straight down again -- the user, 2026-10-27)
        KeepOffRoadActors = true,
    };

    public static readonly RaceTrackIsland CitadelStorm = Citadel with
    {
        Name = "Citadel Island, storm track", RacesTwin = false, Crowd = null, Title = "Citadel Island: the storm track (in the rain)",
        // (the rain's own short view: its mood)
        View = null,
    };

    // Mosquibees Island: a mountain lap from a drawing -- two loops winding up round the Mosquibees' mountain from the shore, a bridge
    // from its top over the first loop and the channel to the plateau's ridge, a jump over the plateau's west bay, the start line on its
    // north edge, and the long way down its east side. The plan carries its own heights, bridge and jump (RaceTrackPlan.Heights). Its
    // outside scenes are 102, 103 and 105; 104 between them is the Queen's throne, an inside scene.
    public static readonly RaceTrackIsland Mosquibe = new("Mosquibees Island", "MOSQUIBE.ILE", "MOSQUIBE.OBL", 7, 102, 105, 34,
        "RaceTrackPlan.Mosquibe.json", null)
    {
        Roster = RaceDriver.Mosquibe,
        // (Beacon Head, a headland in the island's empty corner, cube (7, 7): the Glow-worm Light, the flight school and the clock tower --
        // the user, 2026-12-17: "Let's implement number 8" -- its scene 408 a copy of the plateau's, Beacon.BeaconTerrain)
        MoreGround = Beacon.BeaconTerrain.Grow, MoreDecors = Beacon.BeaconProps.Place, NewCubes = new[] { (Beacon.BeaconDesign.CubeX, Beacon.BeaconDesign.CubeZ, Beacon.BeaconDesign.Scene, 102) },
        // (its checkpoint 6 catches a car cutting the corner up the mountainside: the user, 2026-11-01, "I keep missing checkpoint 6 ... let's extend it so it's not missable")
        CheckpointReach = new[] { (6, 4500) },
        // (the island's people and things away from the road stay, as Citadel Island's and the Desert's: the user, 2026-10-28, "Let's do
        // a full review of all islands checking for actors that have been removed that we can restore")
        KeepOffRoadActors = true,
    };

    // Celebration Island with the statue (CELEBRA2: the file the engine draws once the statue has risen, game variable 79; before that
    // it is CELEBRAT, the same island with its lava lake empty): from the dock where the taxi lands, round the island and up round the
    // statue in a spiral to its shoulders, a ring round its head, and a bridge straight back down to the dock. All of it but the dock is
    // a raised road on piers (RaceTrackPlan.Raised), which only the engine's race-track mode can drive; that mode draws the island with
    // the statue whatever the game variable says (Statue). One outside scene, 95, and one cube.
    public static readonly RaceTrackIsland Celebration = new("Celebration Island", "CELEBRA2.ILE", "CELEBRA2.OBL", 5, 95, 95, 32,
        "RaceTrackPlan.Celebration.json", null)
    {
        Statue = true, Title = "Celebration Island: round the statue", StoryEntities = new[] { RaceTrackStory.SellerEntity },
        // (the island's people and things away from the road stay, as Citadel Island's and the Desert's: the user, 2026-10-28, "Let's do
        // a full review of all islands checking for actors that have been removed that we can restore")
        KeepOffRoadActors = true,
        // (two flames, high over the square the road now crosses, with nothing left under them: the user, 2026-10-31, "2 flames floating in
        // the air on the start/finish line")
        // (and, 2026-11-23, the user: "There's a gas monster on the side of the island in a patch of gas ... it's coming through the track and
        // is blocking cars. The retail game also had blocks that floated in the lava which seem to have been repositioned and lost their
        // scripting, let's just remove them": the lava's six floating blocks, entity 218, and the gas monster, entity 222)
        OldActors = new[] { (95, 2), (95, 3), (95, 15), (95, 16), (95, 17), (95, 18), (95, 19), (95, 20), (95, 30) },
        DecorShifts = CelebrationTempleBack,
    };
    // (the temple a cell further from the road -- its door, on its west side, sat right at the raised road's edge: the user, 2026-11-26,
    // "it's currently difficult for Twinsen to enter the building, let's nudge the entire building slightly further back to make this
    // easier" -- both islands' temple, its book and its steps: cube (7,7), the decors at those places; scene 95's door and the way out
    // of the temple's inside, scene 93, with it: RaceTrackStory.CelebrationStatuettes)
    public const int TempleBack = 512;
    private static readonly (int CubeX, int CubeZ, int X, int Z, int Dx, int Dz)[] CelebrationTempleBack = { (7, 7, 11288, 18816, TempleBack, 0), (7, 7, 10752, 22144, TempleBack, 0) };

    // Celebration Island before the statue rises (CELEBRAT: the mesa's top a plateau round a lake of lava level with it, the temple on its
    // west edge, lava channels pouring off its north side): a figure of eight on the plateau, a loop over the north (a causeway over the
    // north channel's mouth) and one over the south, joined by two causeways that cross in the middle of the lake -- and both jump there, their
    // leaps crossing over one hole of lava (RaceTrackPlan.GapJumps). The island's one outside scene, 95, carries the statue's track, so
    // this one races in a scene of its own: 223, a copy of 95 the build adds (CopiesScene), which the race-track mode draws without the
    // statue (the car file's statue=0). Its jumps' flights are numbered as an other file's (OtherFile), clear of the statue's track's.
    public static readonly RaceTrackIsland CelebrationLava = new("Celebration Island, lava lake", "CELEBRAT.ILE", "CELEBRAT.OBL", 5, 223, 223, 32,
        "RaceTrackPlan.CelebrationLava.json", null)
    {
        OtherFile = true, CopiesScene = 95, Title = "Celebration Island: the lava lake", Roster = RaceDriver.CelebrationLava,
        DecorShifts = CelebrationTempleBack,
    };

    // The Elevator Platform (ASCENCE: the foot of the elevator from Otringal, a few decks on legs over the sea with the elevator's tower
    // in the middle and an airship moored beside it -- 28 cells by 24, all of it decor, the ground under it nothing but sea). Too small
    // for a road on it, so the lap is built upwards, a rollercoaster: all of it a raised road (RaceTrackPlan.Raised, the whole lap),
    // banked in its bends (Bank), from a station in front of the elevator's door up a helix round the tower, down a drop, over hills and
    // the airship and back. Only the engine's race-track mode can drive it, and there the grade changes the car's speed (Gravity).
    // One outside scene, 120, and one cube.
    public static readonly RaceTrackIsland Elevator = new("Elevator Platform", "ASCENCE.ILE", "ASCENCE.OBL", 10, 120, 120, 37,
        "RaceTrackPlan.Elevator.json", null)
    {
        Title = "The Elevator Platform: the rollercoaster", Roster = RaceDriver.Elevator, StoryHeadToHead = true,
        // (the monkey monster: on the road himself now, in his crate. On foot he stood clear of it and his script walked him up to Twinsen's car wherever it was, the
        // pole's most of all, kept by the review of 2026-10-28: its points are all his scripts' it can see, RaceTrackScenes OffRoad)
        OldActors = new[] { (120, 2) },
        // (the island's people and things away from the road stay, as Citadel Island's and the Desert's: the user, 2026-10-28, "Let's do
        // a full review of all islands checking for actors that have been removed that we can restore")
        KeepOffRoadActors = true,
    };

    // Sendell's Well (island 1, cut from the game: no SENDELL.ILE ships and no scene is on it): the build makes the island first --
    // one round cube, a beach, grassy slopes up to a plateau and a paved rim round the well -- and a scene for it, 224 (SendellWell).
    // The lap runs round the well, up from the beach onto the plateau and back down.
    public static readonly RaceTrackIsland Sendell = new("Sendell's Well", SendellWell.IleFile, SendellWell.OblFile, SendellWell.IslandByte,
        SendellWell.Scene, SendellWell.Scene, SendellWell.PaletteEntry, "RaceTrackPlan.Sendell.json", null)
    {
        Created = true, Title = "Sendell's Well: the cut island, made by the build",
    };

    // What carries the lap over itself where its plan doesn't draw that itself (RaceTrackPlan.Planned: Mosquibees Island's, Celebration
    // Island's, the Elevator Platform's and Citadel Island's storm track draw their own): the Desert island's jumps, Citadel Island's town
    // circuit (its twin's plan) has a bridge.
    public CrossingStyle Crossing { get; init; } = CrossingStyle.Bridge;

    // Who races there (RaceDriver: the user's line-up for the track), and on the twin's track (Citadel Island's town circuit). Null: the
    // retail track's racer, Baldino and the biker.
    public List<RaceDriver>? Roster { get; init; }
    // How far a race sees on it (RACEMOD.CPP view=): the far clip and where the fog starts, over its cubes' own; null: theirs
    public (int Far, int Fog)? View { get; init; }
    // In the story its race is Twinsen against the one to beat alone: the roster's others are for Track select's race
    public bool StoryHeadToHead { get; init; }
    // Drivers of its rosters who race in Track select but never in the story (Zoe: in the story she is the pit crew, with one player or two --
    // the user, 2026-11-03: "Story mode, Zoe is not to be on the grid, only Twinsen, even in two player mode")
    public string[]? StoryLeftOut { get; init; }
    // The race's levels, easy, medium and hard (RaceDifficulty: the Temple of Bú's, 2026-10-17); null: none -- the race as it is, whatever
    // the car setup's difficulty.
    public RaceLevel[]? Levels { get; init; }
    // ... and the levels its race files carry: its own, else every track's (RaceDifficulty.Standard, 2026-11-06: the game's difficulty
    // setting -- the race game's Difficulty page, Story Mode's)
    public RaceLevel[] RaceLevels => Levels ?? RaceDifficulty.Standard;
    // Points on every opponent's skill in the story's race, at every level (Wannies Island's, 2026-11-06 -- the user: "The Wannies track
    // times are currently very hard to beat so we may need to make these easier for story mode only": its opponents time their jumps into
    // the frog's mouth, Twinsen is thrown back from a shut one). Track select's race is as it is.
    public int StorySkill { get; init; }
    // The game's own people the story needs, by entity, kept in the island's scenes when the build takes the others off the road (the
    // souvenir seller on Celebration Island: RaceTrackStory.ApplyCelebration).
    public int[]? StoryEntities { get; init; }
    // The entities whose actors every build keeps, story or not (and moves off the road): the island's own story outside a race
    public int[]? KeptEntities { get; init; }
    // The build keeps every actor that is off the road -- it stands clear of it, and its scripts put it nowhere on it (RaceTrackScenes
    // OffRoad) -- taking only those on it away; without, every actor goes but the story's and the cutscenes'
    public bool KeepOffRoadActors { get; init; }
    // Places (island cells, x0 z0 x1 z1) where the island's own ground comes back up to its height after the road's levelling, clear of the
    // road: rims that kept people to a gate (RaceTrackBuilder)
    public (int X0, int Z0, int X1, int Z1)[]? OwnRimsAt { get; init; }
    // A gateway the levelling left with no way through on foot (RaceTrackBuilder.GateSill): its decors' origin column X (island cells: the
    // gate stands over vertices X..X+1, its passage between rows Z0 and Z1), the ground under it a level sill at the height the build left
    // its leaves on, every decor of the gate (the lintel too) on that sill, and straight ramps from the sill out to vertex column Out and
    // in to column In -- whose heights stay -- along the passage's rows; nothing by the road lowered
    public (int X, int Z0, int Z1, int Out, int In)? GateSill { get; init; }
    // Ladders up the raised road's side from the ground under it, one into every stretch of ground Twinsen can land on jumping off it
    // and walk about without reaching another (RaceTrackBuilder.Ladders): the Emerald Moon's
    public bool Ladders { get; init; }
    // Twinsen on foot can't walk off the raised road's edge but at a ladder's top (the Emerald Moon, 2026-11-12; RACEMOD.CPP foot_edge=, foot_gap=)
    // -- and Island CX Mk2's, 2026-12-24
    public bool FootEdge { get; init; }
    // ... and places besides the ladders' where he may (island units, x0 z0 x1 z1): the way the story goes down to the X building's door under the road
    public (int X0, int Z0, int X1, int Z1)[]? FootGapsMore { get; init; }
    // The racers' garage: a big striped tent on the ground beside the road just after the start line, on the driver's left, open to the
    // road (RaceTrackBuilder.GarageTent; the story's people and cars in it: RaceTrackStory.Garage.cs) -- the White Leaf Desert's
    public bool GarageTent { get; init; }
    // ... its place, if not looked for (island cells: its middle; its length along the road and its depth; the way from its open front to
    // its back; how many cars' bays along the back)
    public (double X, double Z, double Long, double Deep, int BackX, int BackZ, int Bays)? GarageAt { get; init; }
    // The lap's longest water crossing a raised deck over the water, humped for a boat to pass under (RaceTrackBuilder.WaterDeck)
    public bool WaterDeck { get; init; }
    // Walls built up under the raised road where it passes over a building cut down for it: island cells x0 z0 x1 z1 and the height they
    // stand on (the building's top), up to the deck's underside (RaceTrackBuilder)
    public (double X0, double Z0, double X1, double Z1, int BaseY)[]? DeckWalls { get; init; }
    // Places a raised road's pier never stands (island cells, a reach round each): a walkway the build's own rules (a lane between
    // buildings, a door) don't see (RaceTrackBuilder.PlacePiers)
    public (double X, double Z, double Reach)[]? NoPiersAt { get; init; }
    // Lifts on the raised road down into a building: island cell, and the scene and place there they take Twinsen to (a door zone on the deck)
    public (double X, double Z, int Scene, int ToX, int ToY, int ToZ)[]? DeckLifts { get; init; }
    // Lifts down through the island's ground into a scene below (RaceTrackBuilder.LiftShafts): the plate's middle (island cells, a cell's
    // middle, as the game's own shaft's) and the ground's height round it; the game's shaft is copied there in both weathers' files
    public (double X, double Z, int Rim)[]? LiftShafts { get; init; }
    // ... on an island whose own file has no game's shaft to copy: the island file it is copied from, its object file and its palette
    // (RESS.HQR) -- its walls and grate copied into this island's object file as bodies of its own, textured from a page of this island's
    // object textures that is the other's in this island's colours (RaceTrackBuilder.LiftShafts)
    public (string Ile, string Obl, int Palette)? LiftShaftFrom { get; init; }
    // A building's front put back in the other weather's file (RaceTrackBuilder.PlaceTwinMuseum): the retail decor of Body nearest FromX, FromZ
    // moved to ToX, ToZ (island cells; its door zone and way out moved with it, RaceTrackScenes), and a lift on the road at LiftX, LiftZ
    // into the building as DeckLifts' first
    public (int Body, double FromX, double FromZ, double ToX, double ToZ, double LiftX, double LiftZ)? TwinMuseum { get; init; }
    // Ladders at places of their own in the other weather's file (RaceTrackBuilder.FixedLadders): each one's foot (cells), the way its
    // face looks (out from the slope it stands against), and its climbing zone's number -- switched on by the story only in that weather,
    // the scene being both files' (LBRA issue #12, the user: "unable to reach the Tralu cave in citabau.ile -- solution add a ladder by
    // the cave entrance": the town circuit's road was built over the ledge's way in, at x 509-516, z 469-474, 2,700 above it)
    public (double FootX, double FootZ, double OutX, double OutZ, int Zone)[]? TwinLadders { get; init; }
    // The look of the lifts DeckLifts and TwinMuseum make: the retail lift whose frame is decor FrameBody of the island's own file nearest
    // FrameX, FrameZ (island cells) and whose grate is actor Actor of Scene (RaceTrackBuilder.AddLiftPad, RaceTrackScenes)
    public (int Scene, int Actor, int FrameBody, double FrameX, double FrameZ)? LiftLook { get; init; }
    // The entity of the one the island's story has waiting at the start, whatever the build's story setting: brought from the scene the
    // island has him in to stand just behind Twinsen on the grid (Polar Island's grobo with the digger's key, 2026-10-27)
    public int? StartPerson { get; init; }
    // The one to beat of the island's story's start, standing beside his car on pole before he gets in (RACEMOD.CPP chase_car=): the
    // game's actor brought from its scene, and its entity
    public (int Scene, int Actor, int Entity)? ChaseDriver { get; init; }
    // Where Twinsen's car first stands in the story (island cell, turn): its scene's car made there the first time, and every start scene's
    // car where he left it -- on the start line only when the race file starts the game there (RACEMOD.CPP RACE_GRID_CAR_VAR)
    public (double X, double Z, int Beta)? CarHome { get; init; }
    // The steep banks the shaping leaves beside the road kept as the island's own ground, walls to the cars only (RaceTrackBuilder)
    public bool SoftBanks { get; init; }
    // For an island with a track in each weather: places whose scene's people and track points belong to the own file's story (the storm's,
    // gone once it is over), each the scene, the island cell and a reach in cells -- the build seats them on the own file's reshaped ground,
    // not on the ground of whichever file's road is nearer (RaceTrackScenes.Reseat).
    public (int Scene, double X, double Z, double Reach)[]? OwnGroundAt { get; init; }
    // Ground points of the twin file (the other weather's) set to a height by hand, after the build: inclusive point ranges and the height
    // (RaceTrackService). Citadel Island's: the path below the town circuit's bank by the museum's door, a fin of the bank's ground across
    // it (RaceTrackIsland.Citadel)
    public (int X0, int Z0, int X1, int Z1, int Height)[]? TwinFlats { get; init; }
    // Cells of the twin file's ground walled for the cars only (game code 10, open to Twinsen on foot), each x0, z0, x1, z1 inclusive: where a car
    // would come over a cube's edge into a decor standing just inside the next cube
    public (int X0, int Z0, int X1, int Z1)[]? TwinCarWalls { get; init; }
    // The game's sewer lift by the storm track's start line raised out of the pit the twin file's build leaves it in, with the ground round
    // it (RaceTrackSewerLift): Citadel Island's town circuit
    public bool TwinShaftRaised { get; init; }
    // The Temple of Bu's doorway widened for a car (TempleDoorway): the Desert's.
    public bool WideTempleDoor { get; init; }
    // decors moved as the island is loaded, before its road is built: those of a cube at a place (cube-local), by so much
    public (int CubeX, int CubeZ, int X, int Z, int Dx, int Dz)[]? DecorShifts { get; init; }
    // The faces the build cut or raised near-vertical drawn as the island's own cliff rock, not its earth or paving stretched up them:
    // RaceTrackCliffs.Faces (Citadel Island, the user, 2026-11-26)
    public bool RockFaces { get; init; }
    // The town's one-cell cliffs the build raised beside its own ground walled in the town's brick and coping: RaceTrackTownWalls (Citadel
    // Island, the user, 2026-11-28)
    public bool TownWalls { get; init; }
    public List<RaceDriver>? TwinRoster { get; init; }

    // The island's other file for other weather (EXTFUNC.CPP loads it instead once the storm is over), built with the same track -- or,
    // with TwinPlanResource, with a track of its own (the route built into the program for it).
    public string? TwinIleFile { get; init; }
    public string? TwinOblFile { get; init; }
    public string? TwinPlanResource { get; init; }
    // For an island with a track in each file: whether Play races the twin's (Citadel Island's town circuit, in fine weather) or the
    // island's own file's (its storm track, in the rain).
    public bool RacesTwin { get; init; }
    // As the race track window lists it (the name, unless the island has two entries).
    public string? Title { get; init; }
    // The track is in the file the engine draws only while game variable 79 is set (Celebration Island's statue): the race-track mode
    // is told to draw that one (the car file's statue=1).
    public bool Statue { get; init; }
    // The file is the island's other one, raced on its own (Celebration Island's CELEBRAT, beside the statue's CELEBRA2): the race-track
    // mode is told to draw it (statue=0), and its jumps' flights are numbered as an other file's (RaceTrackJumpAnim.GenericFor).
    public bool OtherFile { get; init; }
    // The scene its track races in is not in the game: the build adds it, a copy of this one (CelebrationLava's 223, of 95), as
    // FirstScene (RaceTrackScenes.AddScene).
    public int? CopiesScene { get; init; }
    public string Shown => Title ?? Name;
    // How many tracks a build of the island makes: Citadel Island's two files each carry one (its storm track and its town circuit).
    public int Tracks => TwinPlanResource is not null ? 2 : 1;
    // As a list of the tracks built names it.
    public string Built => TwinPlanResource is not null ? $"{Name.Split(',')[0]} (the storm track and the town circuit)" : Name;

    // The Emerald Moon's older copy (MOON.ILE and MOON.OBL, 14 February 1997): the same moon as EMERAUDE.ILE, island 3, its heights all
    // but the same and its texturing different, which no version of the game loads -- free ground for a test track. The race-track mode
    // draws island 3 from it (the car file's island_file=: RaceFile), in scenes of its own, 225-228, copies of the Emerald Moon's four
    // outside scenes 74-77 (CopiesScenes). Its lap runs round the moon base on the crater's floor, through two vertical loops (the plan's
    // Loops: RACEMOD.CPP has the cars driven round them, upside down over the top), one with a gap at its top that a car has to leap. The
    // opponents go round them too (since 2026-10-03). Nothing is drawn on the holomap (island 3's picture is the Emerald Moon's).
    public static readonly RaceTrackIsland Moon = new("The old moon", "MOON.ILE", "MOON.OBL", 3, 225, 228, 30, "RaceTrackPlan.Moon.json", null)
    {
        CopiesScenes = (74, 4), RaceFile = "moon", NoHolomap = true,
        Title = "The old moon (MOON.ILE): two vertical loops",
    };

    // The Emerald Moon itself (EMERAUDE.ILE, island 3), from the user's sketch: all of it a raised road -- along the middle of the moon
    // base's long arm on its roof (the straight, its pit lane beside it: a strip of road of its own, clear space between them, since
    // 2026-10-12 -- RaceTrackPlan.RaisedStrips), up onto the crater's rim and round it through three
    // vertical loops (the plan's Loops: the deck there twice the road's width, the car going in on one half and coming out on the other),
    // and one jump over the whole reactor on the north rim (ArcJumps: the race-track mode carries the car up a curved ramp, over the
    // reactor's dish and down a curved hill, from one cube into the next), the road as wide as the dish there and banked hard through the
    // turns either side. It races in scenes of its own, 229-232, copies of the moon's four outside scenes 74-77 (CopiesScenes): the
    // story's scenes put Twinsen in his space suit, out of his car. The opponents race it too (since 2026-10-03: round the loops and over
    // the reactor), waiting in the pit lane while the player qualifies. Nothing is drawn on the holomap.
    public static readonly RaceTrackIsland Emerald = new("The Emerald Moon", "EMERAUDE.ILE", "EMERAUDE.OBL", 3, 229, 232, 30, "RaceTrackPlan.Emerald.json", null)
    {
        // (her pad in the gap between the main straight, x 57-64, and the pit lane, 45.5-53.5, just past the start line, z 61.5: off the
        // track for the whole race, facing the straight -- the user, 2026-11-17: "Let's add a small section of ground between the tracks by
        // the start/finish line where our race marshall can stand out of the way")
        MarshalPad = (448 + 55.25, 448 + 63.5, 5000, 1024),
        CopiesScenes = (74, 4), NoHolomap = true, Roster = RaceDriver.Emerald,
        // (its four cubes one moon's ground: walked from one to the next anywhere, not only where the road crosses -- the user, 2026-12-18,
        // "There appears to be invisible blocks in front of Twinsen ... they prevent access to our petanque easter egg NPC")
        OpenGroundEdges = true,
        // (no support before the triangle door into the airlock, scene 230's door zone to 167 at cells (507-510, 535-536): its pier stood at
        // (509.2, 536.8), just past the doors' margin -- the user, 2026-11-21, "This race track strut by the triangle door on the emerald
        // moon are we able to just remove it please")
        NoPiersAt = new[] { (509.25, 536.85, 2.0) },
        // (ladders up from the ground under the road: the user, 2026-11-06, "jumping off the raised track on foot can strand Twinsen in low
        // areas with no way back" -- and the moon base's doors come out on the crater's floor, 5,000 under the road)
        Ladders = true, FootEdge = true,
        // (and no ground there that stops him or the car: the moon's crater walls and rims were blocking ground, steep pits he dropped into
        // and couldn't leave -- the user, 2026-11-24, "There's a lot of places outside on the Emerald moon where Twinsen can potentially get
        // softlocked, let's make all outside terrain both walkable and driveable to prevent this")
        OpenGround = true,
        // (the Gallery's six, west of the pit lane)
        Crowd = (LBAAssembler.Terrain.Moon.GalleryPeople.File, LBAAssembler.Terrain.Moon.GalleryPeople.Install),
        // (chapter 4's way to the X building's door: off the road's north edge at x 273144, down onto a ledge and the ground -- ch04/02_deck)
        FootGapsMore = new[] { (270500, 246500, 275500, 251500) },
        Title = "The Emerald Moon: over the reactor, round the base",
    };

    // Polar Island (LBA1's at twice its size, made into LBA2's island 12: Terrain/Polar, POLAR.ILE and POLAR.OBL, scenes 233-253) and the
    // dream that picks up from the end of the first game: Twinsen dreams he is racing FunFrock to Sendell. From the dock down the arm and up
    // the island, round a hairpin at its top, back down its east side, over a jump across the main straight, up the terraces under the
    // rocky peak along LBA1's car tracks, round the peak on a raised road and a carried jump into it -- a sprint, not a lap (the plan's
    // Open: a start line and a finish line, the jump's lip), in Twinsen's car at 120 km/h at the most (Dream.TopKmh: the setup's gears,
    // scaled). A win wakes him up in mid-flight (Dream.WakeFlight): Zoe shakes him awake at home, in the second game's first scene. A loss
    // runs the race again. The island is added by the build when the folder hasn't got it (Polar.PolarIsland, from the LBA1 folder in the
    // settings), and stays when the track is put back.
    public static readonly RaceTrackIsland Polar = new("Polar Island", LBAAssembler.Terrain.Polar.PolarTerrain.IleFile, LBAAssembler.Terrain.Polar.PolarTerrain.OblFile,
        LBAAssembler.Terrain.Polar.PolarIsland.IslandByte, LBAAssembler.Terrain.Polar.PolarScenes.FirstScene,
        LBAAssembler.Terrain.Polar.PolarScenes.LastPossibleScene, LBAAssembler.Terrain.Polar.PolarIsland.PaletteEntry, "RaceTrackPlan.Polar.json", null)
    {
        MoreScenes = LBAAssembler.Terrain.Polar.PolarScenes.MoreScenes,
        Roster = RaceDriver.Polar, Dream = true, Title = "Polar Island: the dream race to Sendell (LBA1's island, added when missing)",
        // (the grobo with the digger's key, on the dock: Twinsen's car outside a race asks for it -- Polar.PolarGrobo)
        StartPerson = LBAAssembler.Terrain.Polar.PolarGrobo.Entity,
        // (the Dino-Fly on Fortress Island's docks, where LBA1 has him -- Polar.PolarDinofly)
        StoryEntities = new[] { LBAAssembler.Terrain.Polar.PolarDinofly.Entity },
        // (FunFrock himself beside his car on pole, talking to Twinsen before he gets in: the game's own, scene 95's actor 14)
        ChaseDriver = (95, 14, 217),
    };

    // A sprint dreamt at the start of the game (Polar Island's): won, Twinsen wakes up at home (RaceTrackService.DreamInfo).
    public bool Dream { get; init; }

    // An island with a track in each weather (Citadel Island): where a start scene's car parks when the other weather's file is shown --
    // the start line's ground in one file can be the sea, or under the ground, in the other (2026-10-06: the town circuit's car stood in
    // the sea in the storm, where the dream's race wakes Twinsen up, and couldn't be driven). Island cells (in the start scene's own
    // cube) and a turn, for the own file's start and the twin's, and the value of game variable 206 the engine sets for the weather the
    // car parks in (RACEMOD.CPP RaceMod_CitadelWeather: 1 fine, 0 the storm).
    public (double X, double Z, int Beta, int When)? ParkOwn { get; init; }
    // The value of game variable 206 while the island's own file is shown (the twin's is the other: 0 and 1) -- Citadel Island's storm, 0.
    // Each file's jump acts only in its own weather (RaceTrackScenes.AddJump).
    public int? OwnWeather { get; init; }
    public (double X, double Z, int Beta, int When)? ParkTwin { get; init; }

    // Decors of the island's own that every build takes away, wherever the road is: each the cube and the origin (cube units) of the
    // pieces placed there (RaceTrackBuilder.DropDecors) -- Citadel Island's car under Twinsen's carport, a model that can't be driven,
    // where the build parks the real one (2026-10-06: the user found two cars by the house, the island's and the build's).
    public (int CubeX, int CubeZ, int X, int Z)[]? DropDecors { get; init; }
    // ... the dark patch the island painted under each lifted with it (IslandBake.LiftFootprintShadow): Otringal's harbour boat on the
    // quay -- not Citadel's car, under the carport's own shadow
    public bool DropShadows { get; init; }
    // Otringal's way down beside the casino, by car or on foot (OtringalCasinoWay): a landing level with the plateau, the ramp widened and
    // made gentler down to the harbour path, the fence along the cube edge opened beside it and the rest of it put back
    public bool CasinoWay { get; init; }
    // Citadel Island's path into the port, the step under the bridge eased into a slope (CitadelPortWay)
    public bool PortWay { get; init; }
    // Crossings of a cube's edge the island's scenes have no zone for where the ground now lets him over: each the scene, the scene it
    // leads into, the edge it is on ('E' or 'W'), its stretch along the edge (cube units) and its heights (RaceTrackScenes.AddEdgeWays)
    public (int Scene, int Into, char Side, int From, int To, int Y0, int Y1)[]? EdgeWays { get; init; }
    // The ground walked over every edge between two of the island's outside scenes, not only where the road crosses (RaceTrackScenes.OpenGroundEdges)
    public bool OpenGroundEdges { get; init; }
    // ... and decors of its own moved, each the cube, its pieces' origin and the new origin (cube units; the height as it was), and copied
    // beside themselves, each the cube, the origin and the copy's shift (RaceTrackBuilder.DropDecors)
    public (int CubeX, int CubeZ, int X, int Z, int ToX, int ToZ)[]? MoveDecors { get; init; }
    // ... and moved with their baked shadows: the dark patch painted under each lifted where it stood, one as deep painted under its new
    // place (IslandBake.MoveDecorShaded; Otringal's quay)
    public (int CubeX, int CubeZ, int X, int Z, int ToX, int ToZ)[]? MoveDecorsShaded { get; init; }
    // ... and its ground widened, a column at a time (island units, rows Z0-Z1): a column of vertices' heights and light copied onto
    // another's, and a column of cells' triangles (texture, flags, code, diagonal) onto another's -- a deck of ground made wider
    // (RaceTrackBuilder.DropDecors; Otringal's footbridge)
    public (int FromX, int ToX, int Z0, int Z1)[]? CopyGroundVertices { get; init; }
    public (int FromX, int ToX, int Z0, int Z1)[]? CopyGroundCells { get; init; }
    // A building of the island's made over (HotelFacade, after the build has cut its kept buildings to the road): Otringal's Imperial Hotel
    public HotelFacade.Spec? HotelFacade { get; init; }
    public (int CubeX, int CubeZ, int X, int Z, int Dx, int Dz)[]? CopyDecors { get; init; }
    // Decors of the island's own copied into another of its cubes: the cube and origin (cube units) of the pieces there, and the cube and
    // origin to put the copies at, their height kept (RaceTrackBuilder.DropDecors)
    public (int FromCubeX, int FromCubeZ, int X, int Z, int ToCubeX, int ToCubeZ, int ToX, int ToZ)[]? PlaceDecors { get; init; }
    // A beach of the build's own parasols and deck chairs (BeachHire): the Desert's hovercraft hire
    public BeachHire.Spec? HireBeach { get; init; }
    // every ground triangle of the island walkable and drivable: none blocks (Col), cars' walls included (RaceTrackBuilder.OpenAllGround)
    public bool OpenGround { get; init; }
    // Where a building the road took away is put back (RaceTrackBuilder.RestoreLostBuildings), by hand, not the nearest place the search
    // finds: the building one of whose pieces has that body, moved (Dx, Dz) whole cells from where it stood (its height as the ground
    // round it says). Otringal's casino right up to the road west from under the roulette wheel -- the search keeps it 5 cells off the
    // wheel's own way round, which passes over it (the user, 2026-11-15: "push it back so it's right up to the stretch of track that's
    // behind it please").
    public RestoreSpot[]? RestoreAt { get; init; }
    // Places (island cells) whose decor stays unless it stands on the asphalt, as at the island's doors (RaceTrackOptions.DoorBoxes):
    // a fence along a cube's edge where the game has no way over that edge -- it was the wall there, and taken away for being near the
    // road it left the edge's invisible wall standing where it had been (Citadel Island's neighbour's fence, the user, 2026-11-08: "gone,
    // but its collision is still there ... We should be consistent with this")
    public (double X0, double Z0, double X1, double Z1)[]? KeepDecorBoxes { get; init; }

    // Props of the island's scenes the twin's track took the ground and the building from under, each [scene, actor]: they don't fall, and nothing
    // moves them, so they stayed in the air, kept out of sight in that track's races (RaceCarEngineFile: hide_actor=). Citadel Island's mill wheel over
    // the town circuit: the user, 2026-10-30, "this wheel floating in the air"
    public (int Scene, int Actor)[]? TwinStranded { get; init; }

    // Actors of the island's scenes that have no place on its track, each [scene, actor]: Otringal's under the roulette wheel, showing through it for a frame as the
    // scene comes up (the user, 2026-10-31: "The roulette wheel on Otringal has picked up an NPC, it looks like a vehicle")
    public (int Scene, int Actor)[]? HiddenFromRaces { get; init; }
    // A checkpoint that counts this far over or under its road, each [number, units] (RACEMOD.CPP checkpoint_reach=): Mosquibees' 6, a car cutting the corner goes up the mountainside
    public (int Number, int Reach)[]? CheckpointReach { get; init; }

    // Actors moved while one of the island's files is shown, each "<file> <scene> <actor> <x> <y> <z>" (RACEMOD.CPP actor_at=): Citadel 2's mill wheel, its place on the road,
    // onto the rock raised beside it under the far half of the drawbridge (the user, 2026-10-31: "it doesn't have to be back in its original position")
    public string[]? MovedActors { get; init; }

    // The island's own actors with no place in a race, each [scene, actor]: the build stops them where they are made, as a car waiting for a race is
    // (RaceTrackScenes.Hidden; hide_actor= can't: an actor that moves is back on the ground after its script runs). The retail track's racer, copied for the
    // race (RaceTrackScenes.RacerEntity) and left in scene 57 going round the retail lap by its own script. Among the opponents no one saw it; in a time
    // trial, the user, 2026-10-30, "the racer from the original desert track driving randomly around".
    public (int Scene, int Actor)[]? OldActors { get; init; }

    // The island isn't in the game: the build makes its files and its scene (Sendell's Well). They have no originals to keep, so the
    // build's backups leave them out (KeptFiles); it makes them afresh every time, and putting the folder back deletes them.
    public bool Created { get; init; }
    // Scenes the track races in that the game hasn't got: copies of `Count` original scenes from `First` on, numbered from FirstScene
    // (RaceTrackScenes.AddScene; CopiesScene is one).
    public (int First, int Count)? CopiesScenes { get; init; }
    // The file the race-track mode draws the island from instead of its own (the car file's island_file=): an island file no version of
    // the game loads (MOON).
    public string? RaceFile { get; init; }
    // Nothing drawn on the holomap.
    public bool NoHolomap { get; init; }
    // An island made bigger for its track (IslandScaler): Scale times each way, everything on it with it, its new cubes' scenes numbered
    // from MoreScenes (past 254: no holomap arrow -- the engine's CubeArrowFlags).
    public int Scale { get; init; } = 1;
    // Every car on Gazogem fuel all race, and no mushroom gives it (the race-track mode's fuel_always=): the Island of the Francos', where
    // the fuel is made (the user, 2026-10-07).
    public bool FuelAlways { get; init; }
    // The car driven anywhere off the race (the race-track mode's roam_free=): no "Back on the road" while Twinsen explores the island in his
    // car before a lap or after the race -- Citadel Island's (the user, 2026-11-12: "This should allow Twinsen to still drive around in his car and
    // explore the island without getting stopped")
    public bool RoamFree { get; init; }
    // Game variables the race-track mode holds at a value while it runs (the car file's vargame=): travel cutscenes kept from playing --
    // Otringal's square island's Dino-Fly landing, which holds Twinsen at its pad while variable 83 is under 2 (2026-10-08; held at 4 since
    // 2026-11-05).
    public (int Var, int Value)[] HeldVars { get; init; } = Array.Empty<(int, int)>();
    // ... of them, the ones the story leaves to the game's own scripts (not held in the story's car file, RaceCarEngineFile): Wannies
    // Island's 107, so that Twinsen, come down from the Elevator Platform, rides the game's elevator down into its foot (scene 98's
    // save_hero and no_body, the ride, scene 123's restore_hero and 107 set to 1) and walks out onto the deck. Held, it skipped the ride's
    // end in 123 and he stayed bodiless, his Action answered by no one (the scripted playthrough, chapter 9, 2026-11-05).
    public int[] StoryUnheldVars { get; init; } = Array.Empty<int>();
    // Shuttles the race-track mode flies (the car file's shuttle=): a scene's actor (its index and entity in the game's scene) and the pad
    // on the road it comes down onto (cube-local x and z) -- Otringal's spaceship on the square island hovers over the road, lands on it a
    // while and rises straight up again, over and over (the user, 2026-10-08).
    public (int Scene, int Actor, int Entity, int X, int Z)[] Shuttles { get; init; } = Array.Empty<(int, int, int, int, int)>();
    // Actors put somewhere else and kept still (RaceTrackScenes): a scene's actor (the game's index), where it stands (cube-local), the way it
    // faces and its body (generic), its scripts stopped
    public (int Scene, int Actor, int X, int Y, int Z, int Beta, int Body)[] Parked { get; init; } = Array.Empty<(int, int, int, int, int, int, int)>();
    // The flag marshal's own pad (RaceTrackBuilder.MarshalPad): a small slab on a pillar where she stands for the whole race, its middle
    // (island cells), its top, the way she faces -- or null (her place by the start line as TempleMarshal.Place finds it)
    public (double X, double Z, int Top, int Beta)? MarshalPad { get; init; }
    public int[] MoreScenes { get; init; } = Array.Empty<int>();
    // Cubes of the island's ground the game has no scene for, that the lap drives over: a scene the build makes for each (IslandScaler
    // .AddCubeScenes), numbered Scene, from a copy of Template (its actors inert stand-ins, cube changes to and from its neighbours) --
    // Otringal's south-west islets, cube (6,9) (2026-10-08).
    public (int CubeX, int CubeZ, int Scene, int Template)[] NewCubes { get; init; } = Array.Empty<(int, int, int, int)>();
    // Ground the game hasn't got, added to the island as the build reads it, before anything of its own: the island and the log's lines --
    // the Mosquibees' Beacon Head, a cube in their island's empty corner (Beacon.BeaconTerrain; its scene one of NewCubes).
    public Func<IslandFile, List<string>, IslandFile>? MoreGround { get; init; }
    // ... and its things, as the island's own (decors, their bodies the build's own: options.NewBodyBase on), placed after the road has
    // cleared its way -- Beacon Head's lighthouse, towers, deck and hoops (Beacon.BeaconProps)
    public Action<IslandFile, RaceTrackOptions, RaceTrackReport>? MoreDecors { get; init; }
    // ... and those of its second file alone (the town circuit's grandstand: Citadel.CitadelGrandstand)
    public Action<IslandFile, RaceTrackOptions, RaceTrackReport>? TwinDecors { get; init; }
    // The people watching its race (the race file's crowd=, RACEMOD.CPP): the file of them, and what puts them and it into the game folder,
    // after every other body is made
    public (string File, Func<string, List<string>> Install)? Crowd { get; init; }
    // The island's outside scenes: FirstScene..LastScene, MoreScenes when it is made bigger, and its new cubes'.
    public IEnumerable<int> Scenes => Enumerable.Range(FirstScene, LastScene - FirstScene + 1).Concat(MoreScenes).Concat(NewCubes.Select(c => c.Scene));
    public bool HasScene(int scene) => scene >= FirstScene && scene <= LastScene || MoreScenes.Contains(scene) || NewCubes.Any(c => c.Scene == scene);
    // The scenes the build adds, as (original, copy) pairs.
    public IEnumerable<(int From, int To)> AddedScenes =>
        SharedScenes is { } shared ? shared
        : CopiesScenes is { } many ? Enumerable.Range(0, many.Count).Select(k => (many.First + k, FirstScene + k))
        : CopiesScene is { } one ? new[] { (one, FirstScene) } : Enumerable.Empty<(int, int)>();

    // A track someone drew in the editor and shared (RaceTrackShare: a .lbrtrack file, the user, 2026-10-31: "Let's support them exporting a
    // track, sharing it, then loading a track into LBRA possibly for them to race a friend"; 2026-11-03: "Let's allow players to draw tracks
    // on all islands"), raced on a copy of the island it was drawn on: the island's files as the build has them before its track goes on --
    // the game's, or those the build makes (the palace, the temple, the Long Table, Island CX, Sendell's Well) -- copied as SHARE<n>.ILE and
    // .OBL (Created: RaceTrackShare.Install), drawn as the island's number from them (RaceFile), in copies of its outside scenes from
    // `firstScene` on (SharedScenes: those its own track races in, or the originals its build copies them from), made bigger with it where
    // its own build makes it bigger (Scale, its new cubes' scenes numbered after the copies: MoreScenes) and given scenes for the cubes the
    // game has none for (NewCubes) -- so the island's own track, in its own files and scenes, stays as it is. Its jumps' flights are numbered
    // past every island's own (RaceTrackJumpAnim.GenericFor: SharedIndex). What the island has by its scenes' numbers, and what its own
    // build adds by name (the Long Table's feast, the temple's Halloween), stays with the island: a copy is its ground and its decor.
    public RaceTrackIsland? SharedFrom { get; init; }
    public int? SharedIndex { get; init; }
    public (int From, int To)[]? SharedScenes { get; init; }
    public static RaceTrackIsland Shared(RaceTrackIsland from, int index, string name, int firstScene)
    {
        var sources = (from.AddedScenes.Any() ? from.AddedScenes.Select(p => p.From)
            : Enumerable.Range(from.FirstScene, from.LastScene - from.FirstScene + 1).Concat(from.Scale > 1 ? Enumerable.Empty<int>() : from.MoreScenes)).ToList();
        var copies = sources.Select((s, k) => (From: s, To: firstScene + k)).ToArray();
        var next = firstScene + copies.Length;
        var more = from.Scale > 1 ? Enumerable.Range(next, from.MoreScenes.Length).ToArray() : Array.Empty<int>();
        next += more.Length;
        var copyOf = copies.ToDictionary(c => c.From, c => c.To);
        var cubes = from.NewCubes.Select((c, k) => (c.CubeX, c.CubeZ, next + k, copyOf.GetValueOrDefault(c.Template, c.Template))).ToArray();
        var stem = $"SHARE{index + 1:00}";
        return new RaceTrackIsland(name, stem + ".ILE", stem + ".OBL", from.IslandByte, firstScene, firstScene + copies.Length - 1, from.PaletteEntry, from.PlanResource, from.OldTrackCube)
        {
            Created = true, RaceFile = stem.ToLowerInvariant(), SharedScenes = copies, MoreScenes = more, NewCubes = cubes, Scale = from.Scale, NoHolomap = true,
            SharedFrom = from, SharedIndex = index,
            // (Citadel Island's: the town circuit's line-up, the track a plan for it is)
            Crossing = from.Crossing, Roster = from.RacesTwin && from.TwinRoster is { } town ? town : from.Roster, View = from.View, Look = from.Look, KeepOffRoadActors = from.KeepOffRoadActors,
            OwnRimsAt = from.OwnRimsAt, GateSill = from.GateSill, Ladders = from.Ladders, WaterDeck = from.WaterDeck, SoftBanks = from.SoftBanks, FuelAlways = from.FuelAlways, HeldVars = from.HeldVars, StoryUnheldVars = from.StoryUnheldVars,
            RailHeld = from.RailHeld, Title = $"{name} (shared, on {from.Shown})",
        };
    }
    // A track laid on a map's island (File > New track; the user, 2026-11-03: "Either the user selects an existing island, out of any of our
    // islands that exist or can create a brand new island by placing new map squares on a grid"), raced as a shared track's copy is -- its
    // own files (CustomFile.ILE and .OBL, the map's island as it is now: MapInstall.Capture) and its outside scenes (the map's, numbered from
    // `firstScene`, their cube changes to one another pointed at one another: RaceTrackShare.InstallCustom) -- drawn as the island number the
    // map borrows its look from (its sky, palette, music). Nothing of that island's own goes with it: no scale, no story, no actors, no
    // doors. Its jumps' flights are numbered as a shared track's (SharedIndex CustomIndex).
    public LBAAssembler.Maps.LbaMap? CustomMap { get; init; }
    public const string CustomFile = "MAPTRACK";
    public const int CustomIndex = 900, CustomFirstScene = 900;
    public static RaceTrackIsland Custom(LBAAssembler.Maps.LbaMap map, int firstScene = CustomFirstScene)
    {
        var look = BuiltIn.FirstOrDefault(i => i.IslandByte == map.IslandByte && !i.Created && i.PaletteEntry > 0) ?? Desert;
        var copies = Enumerable.Range(0, map.Scenes.Count).Select(k => (From: LBAAssembler.Maps.LbaMap.LocalScene + k, To: firstScene + k)).ToArray();
        var name = $"{map.Name} (map)";
        var island = new RaceTrackIsland(name, CustomFile + ".ILE", CustomFile + ".OBL", map.IslandByte, firstScene, firstScene + copies.Length - 1, look.PaletteEntry, look.PlanResource, null)
        {
            Created = true, RaceFile = CustomFile.ToLowerInvariant(), SharedScenes = copies, NoHolomap = true, CustomMap = map, SharedIndex = CustomIndex,
            Title = $"{map.Name} (a map's island, in {look.Shown}'s look)", View = look.View, Look = look.Look,
        };
        // (known by its name to what reads a built folder's tracks back: RACETRACK.JSON's records, Play's track)
        SharedIslands.RemoveAll(i => i.CustomMap is not null);
        SharedIslands.Add(island);
        return island;
    }

    // The first scene number after a shared track's copies: the next one's first
    public int SharedNextScene => Scenes.Max() + 1;
    // The files a shared track's copy is made from: the island's own -- Citadel Island's town circuit's, CITABAU, the file a plan for it is
    // the track of (RacesTwin)
    public (string Ile, string Obl) SharedSource => RacesTwin && TwinIleFile is { } ile && TwinOblFile is { } obl ? (ile, obl) : (IleFile, OblFile);

    // The Island of the Francos (KNARTAS.ILE, the game's island 8, scenes 107-109): its dock, its gazogem refinery and its village of furry
    // dome huts, made twice its size each way for its track (Scale: IslandScaler -- 12 cubes, scenes 255-263 besides) and raced on a raised
    // road that passes over itself, in three looks (the user, 2026-10-07: "drop all the vertical loops ... more height ... more loops, but
    // not vertical ones ... 4 times its original size ... 3 distinctly themed sections"): the dock's -- the start up the dock's east arm, a
    // loop out over the sea that climbs over its own way in, a jump over the inlet's mouth and the island's rocket, the south arm; the
    // refinery's -- a loop over its south fence up onto the high road at 14,000, past its tanks and machine houses under pipes that puff
    // steam and drip oil, the factory's steam blowing out of the road, and a leap over the cracking tower down into the village; the
    // village's -- through its huts half way up their domes, a loop over the hills, the south shore, a leap past the refinery's fence and
    // the climb to the top road over the rocks; then down the channel between the dock and the refinery onto the start.
    // The plan: tools/RaceTrackPlan/knartas_design.py.
    public static readonly RaceTrackIsland Knartas = new("Island of the Francos", "KNARTAS.ILE", "KNARTAS.OBL", 8, 107, 109, 35, "RaceTrackPlan.Knartas.json", null)
    {
        Roster = RaceDriver.Knartas,
        Title = "The Island of the Francos: over the dock, the refinery and the village",
        // (53.9 frames a second at 848 x 480 to 59.9 at the island's own 49,100, 2026-11-02)
        View = (200000, 150000),
        // (twice its size each way, its 3 cubes 12: scenes 107-109 and 255-263 -- the user, 2026-10-07)
        Scale = 2,
        MoreScenes = Enumerable.Range(255, 9).ToArray(),
        FuelAlways = true,
        // (off the road and onto it by the spiral only, on foot and in the car: the village's stretches lie on the ground, and the refinery's
        // yard is under the jump beside it -- the user, 2026-12-30)
        RailHeld = true, FootEdge = true, DeckOnly = true,
        // (the island's people and things away from the road stay, as Citadel Island's and the Desert's: the user, 2026-10-28, "Let's do
        // a full review of all islands checking for actors that have been removed that we can restore")
        KeepOffRoadActors = true,
        // (the lifts down to the Francos' tunnels (FrancoTunnels, RaceTrackStory.FrancoTunnels.cs): each a shaft in the ground the game's
        // own way, as the harbour quay's on Citadel Island -- the user, 2026-12-14, "I've noticed a few elevator platforms that are like the
        // wrong ones we originally had modelled on Citadel Island by the quay, they need replacing with proper elevators built in the same
        // way": till then a hatch's sprite on the ground. Where the hatches were, open ground five cells and more from the road, each moved
        // to a cell's middle: the west hut's on the rock between the road and the crag in scene 109 (the ground 3,400-3,900 round it, levelled
        // at 3,625), the north hut's in scene 261 and the refinery's two in scene 108 on flat ground. Their scenes, in the same order:
        // RaceTrackStory.TunnelLifts.) This island's file has no such shaft: the fine-weather Citadel's is copied, LiftShaftFrom
        LiftShafts = new[] { (601.5, 660.5, 3625), (626.5, 630.5, 3550), (648.5, 556.5, 3200), (647.5, 524.5, 3200) },
        LiftShaftFrom = ("CITABAU.ILE", "CITABAU.OBL", 42),
    };

    // Otringal (OTRINGAL.ILE, the game's island 4, scenes 87-92), from the user's sketch (2026-10-08): one raised road round the island,
    // close over its ground (version 2, the same day) -- round the square island south-east of the town past its spaceships' pads, down the
    // game's own slope into the building at its foot and through the bridge's tube (the game's tunnel) and on under the gatehouse, climbing
    // into the town, up through it onto the straight along the palace's east side (the start line, the pit lane on its left between the
    // race lanes and the palace), west along the island's north edge, south down its west side and a jump over the inlet, an S round the
    // town's tanks, down through the west pier's yard over the sea to the south-west islets (cube (6,9): the game has its ground but no scene
    // there -- NewCubes, scene 264), along the south coast and a jump over the sea back onto the square island. The plan:
    // tools/RaceTrackPlan/otringal_design.py.
    public static readonly RaceTrackIsland Otringal = new("Otringal", "OTRINGAL.ILE", "OTRINGAL.OBL", 4, 87, 92, 31, "RaceTrackPlan.Otringal.json", null)
    {
        Title = "Otringal: through the game's tunnel, through the town and round the palace", Roster = RaceDriver.Otringal,
        // (the casino, bodies 70/71: its back 5.25 cells off the road's middle west from under the wheel, z 532 -- as the search keeps it off
        // a road -- under the wheel, lifted to 12,000 at its hole for it: otringal_design.py RW_YH)
        // (2026-11-15 later: "fully flush to the track" -- its back at the deck's own edge, 536.26 (the deck piece's box), 22 units off it; the
        // place before its doors with it: the hostess, the passer-by, the bin and its zones, behind it otherwise)
        RestoreAt = new[] { new RestoreSpot(70, 0, 7) { NudgeZ = 282, Frontage = new[] { 449.0, 535.2, 466.8, 543.8 } } },
        // (55.5 frames a second at 848 x 480 to 60.4 at the island's own 41,200, 2026-11-02)
        View = (200000, 150000),
        NewCubes = new[] { (6, 9, 264, 87) },
        // (Twinsen has arrived on Otringal: the square island's Dino-Fly landing doesn't play when the car flies into it off the jump --
        // 2 or more. At 4: at 3 the space port's guard (scene 92's actor 4) took Twinsen in on every visit, to the arrest in scene 86 and the
        // prison, whose way out needs 5, which the hold undid (findings_island4 #1, 2026-11-05); at 4 the guard is gone, the halls' doors 10
        // and 11 stay shut (scene 92's Twinsen: open at 5) and scene 86 skips the arrest. The prison still starts Twinsen in his cell at 4:
        // the story takes its doors out of the town -- RaceTrackStory.Travels.cs)
        HeldVars = new[] { (83, 4) },
        // (its spaceships: scene 92's actor 2, on its pad on the road along the square island's north side -- its script's own pos_point(1)
        // -- and actor 3, parked on the other pad, beside the road along its east side: the ground-level road runs into it, so it flies too)
        Shuttles = new[] { (92, 2, 47, 19200, 9472) },
        // (the other, actor 3, landed for good nearer the control tower, off the road it hung over -- the ship Twinsen arrives in from the
        // Emerald Moon, the spaceport's spur down beside it: the user, 2026-11-17, "When Twinsen lands in Ortingal let's have him arrive at
        // the spaceport via the spaceship on the left of this picture. Let's also push this spaceship closer to the control tower so it's not
        // overhanging the track. Leave the spaceship on the right, this is an intentional track obstacle". Its legs out, as actor 2 rests)
        Parked = new[] { (92, 3, 28 * 512, 3400, 27 * 512 + 256, 1024, 56) },
        // (the island's people and things away from the road stay, as Citadel Island's and the Desert's: the user, 2026-10-28, "Let's do
        // a full review of all islands checking for actors that have been removed that we can restore")
        KeepOffRoadActors = true,
        HiddenFromRaces = new[] { (89, 6) },
        // (the harbour boat on its stone quay in cube (6,8), body 64: the giant taxi's hull is that boat -- RaceTrackStory.GiantTaxi --
        // and the original stood on beside it. Gone, and the dark patch painted under it with it -- the user, 2026-12-11: "Our remodelled
        // boat is supposed to be at the dock next to the large one we based it on, which is nolonger supposed to be there"; then "I want
        // the giant taxi moved onto the quay where the boat was": moored afloat at that quay's west edge since 12-12)
        DropDecors = new[] { (6, 8, 17152, 7616) },
        DropShadows = true,
        // (the quay's way in for the car to the giant taxi -- its south-east corner, cells x 417-419 between the cars' walls -- had two of
        // the harbour's props in it, bodies 65 and 66, 880 high, at (418.4, 532.5) and (417.5, 530.4): under 900 left either side, the car
        // 1,266 wide. Both to the quay's north-east corner, against the cliff's foot, clear of the car's way across to the ramp, their dark
        // patches with them)
        MoveDecorsShaded = new[] { (6, 8, 17600, 10496, 17664, 6144), (6, 8, 17152, 9408, 16640, 6144) },
        // (the raised road's piers down the harbour's path in cube (6,8), from the casino's side to the quay -- at (437.9, 532.5) on the
        // path, (427.9, 532.8) up its slope and (419.1, 536.9) on the quay; the one in the sea at (413.2, 547.3) stays: the user,
        // 2026-12-11, "There's three race track struts on Otringal near the port area on the path, can we just remove these please")
        NoPiersAt = new[] { (437.9, 532.5, 1.5), (427.9, 532.8, 1.5), (419.1, 536.9, 1.5) },
        // (the way down by the casino's west side to the harbour path, and over the cube edge into the casino's lane both ways where the
        // fence is opened -- the user, 2026-12-11: "We need to make this slope slightly more gentle down to the path to allow Twinsen do
        // drive by the side of the casino and then down to the ship area ... we need to leave a wind enough gap to allow the car to use this
        // new path easily, but then restore the rest of the fence")
        CasinoWay = true,
        EdgeWays = new[]
        {
            (87, 89, 'E', OtringalCasinoWay.CrossZ0, OtringalCasinoWay.GapZ1, OtringalCasinoWay.CrossY0, OtringalCasinoWay.CrossY1),
            (89, 87, 'W', OtringalCasinoWay.CrossZ0, OtringalCasinoWay.GapZ1, OtringalCasinoWay.CrossY0, OtringalCasinoWay.CrossY1),
        },
        // (the footbridge into the town, cube (7,8) by the raised road's tightest bend, widened for the car -- the user, 2026-11-22, live:
        // "let's widen it slightly so his car fits across it, we'll probably have to move the two street lights fractionally to either side
        // to allow us ot move the sides of the bridge out": its walls (bodies 86-90 west, 91-95 east) stood 1,000 apart, the car 1,266 wide.
        // Its deck is the island's ground, arched to 8,700 along x 22-24 of the cube, the steep cells either side hidden under the walls:
        // each wall a cell out, the deck's edge vertices copied a cell out (heights and light), the paving's cells a cell wider each side --
        // 2,024 between the walls now; the street lights at its far end out too, 256 east and 128 west -- the west one under the raised
        // road, kept by the plan's keepPlaced, post and head)
        MoveDecors = new[] { (7, 8, 10776, 7680, 10264, 7680), (7, 8, 12800, 7680, 13312, 7680), (7, 8, 9792, 13056, 9664, 13056), (7, 8, 13760, 13056, 14016, 13056) },
        CopyGroundVertices = new[] { (470, 469, 527, 539), (472, 473, 527, 539) },
        CopyGroundCells = new[] { (470, 469, 527, 539), (471, 472, 527, 539) },
        // (the Imperial Hotel, by the start line in cube (7,7): its six pieces at one origin, twice as tall, a new face -- the user, 2026-11-22,
        // "smarten up and refresh the outside of it. Keep the same basic external footprint, but a new look, and double the height")
        HotelFacade = new(7, 7, 13872, 13000, new[] { 9, 10, 11, 12, 13, 14 }, (19672, 18800), (13872, 13000)),
    };

    // Volcano Island (SOUSCELB.ILE, the game's island 11 under Celebration Island, scenes 130-132; cube (7,8) isn't there), from the user's
    // sketch (2026-10-08), in layers since 2026-10-11: the start and the pit lane (its boost panel) on the sand plateau's north straight;
    // a climb twice round a circle over the plateau, each time past a lava fall down a crag's face (RaceTrackLavaFall), its second turn over
    // its first; a double spiral down, a circle over the main lava channel with a lava geyser up its open middle, and a slope over the
    // channel (both loops circles since 2026-10-11); between the channels, a jump onto the east edge (a
    // crystal arch, the crystal field in the lava: RaceTrackCrystals), a jump down to the south shore -- both landing as high as they leave --
    // along it and up the volcano's flank; along the plateau's south edge and its west side, under the crag's lava carried over the road on an
    // aqueduct. The game's lava balls out of lava geysers' showers, the aqueduct, the fall's pool; red crystal shards out of the volcano
    // (LavaBalls, LavaGeysers, CrystalShards). The plan: tools/RaceTrackPlan/volcano_design.py.
    public static readonly RaceTrackIsland Volcano = new("Volcano Island", "SOUSCELB.ILE", "SOUSCELB.OBL", 11, 130, 132, 38, "RaceTrackPlan.Volcano.json", null)
    {
        Title = "Volcano Island: over the lava", Roster = RaceDriver.Volcano,
        // (no pier in front of the hot spring's sign, by its door -- the sign scene 131's (8156, 5600, 10740), the pier a step south-east
        // of it, between it and whoever comes to the door: the user, 2026-12-13, "If a road pillar is blocking the sign just remove the
        // pillar")
        NoPiersAt = new[] { (528.8, 467.2, 1.0) },
        // (the island's people and things away from the road stay, as Citadel Island's and the Desert's: the user, 2026-10-28, "Let's do
        // a full review of all islands checking for actors that have been removed that we can restore")
        KeepOffRoadActors = true,
    };

    // Wannies Island (PLATFORM.ILE, island 6: outside scenes 96-99), from the user's drawing (2026-10-14): from the start straight east of
    // the elevator's pier (its pit lane down the pier: a branch of the raised road) round the east island and the west one (or a shortcut
    // off the east island's corner over a boost pad and a high leap over the west one's loop: another branch), climbing all the way, high
    // over the islands, to a jump into a giant frog's mouth (timed: it opens and shuts; a shut one throws the car back -- RaceTrackFrog),
    // through it and out of its back, up over the lava to the elevator tower's top and twice round it down a helix to the start. The plan:
    // tools/RaceTrackPlan/wannies_design.py.
    public static readonly RaceTrackIsland Wannies = new("Wannies Island", "PLATFORM.ILE", "PLATFORM.OBL", 6, 96, 99, 33, "RaceTrackPlan.Wannies.json", null)
    {
        Title = "Wannies Island: through the frog and down the tower", Roster = RaceDriver.Wannies, StorySkill = -8,
        // (Twinsen has come down in the elevator: scene 98's hero script plays the elevator's cutscene -- and puts him at its point 7, on
        // foot -- while it's 0, and above 1 the cinema of his way back up)
        // (and the frog's still copy among the decor -- the editor's -- hidden: the race-track mode draws the frog, RaceTrackFrog.AddDecor)
        HeldVars = new[] { (107, 1), (RaceTrackFrog.DecorVar, 1) },
        // (the story's Twinsen does come down in the elevator, on foot: the game's ride and its end in scene 123 play)
        StoryUnheldVars = new[] { 107 },
        // (the pier's east post, body 33: the pit lane runs over the pier there, low since the road came down -- 2026-10-15)
        DropDecors = new[] { (8, 7, 19712, 17664) },
        // (the quay's bollard by the start straight, body 24: at the foot of the side road up from the lift's hall -- along the quay with it)
        MoveDecors = new[] { (8, 7, 22272, 19712, 22272, 15616) },
        // (ladders up from the ground under the road: the deck round the elevator's house, where Twinsen comes out of it on foot, is 1,700
        // under the start line on the raised road, and nothing went up -- his car, parked on the line, out of reach on foot: the scripted
        // playthrough by inputs, 2026-11-07)
        Ladders = true,
        // (the island's people and things away from the road stay, as Citadel Island's and the Desert's: the user, 2026-10-28, "Let's do
        // a full review of all islands checking for actors that have been removed that we can restore")
        KeepOffRoadActors = true,
    };

    // The Emperor's palace (the user, 2026-10-12: "through the palace rooms, coming out the window and around the roof tops? Point-to-point
    // i.e. no laps, finishing with massive jump to harbor teleport? - Twinsen, quick, Dark monk's in the palace, he's killing everybody.
    // Leading into final showdown at Celebration"), on the Palace island (Terrain/Palace: PALACE.ILE and PALACE.OBL, made by the build --
    // Created: PalaceTrack.Install -- with its scenes from 265, a cube of the route each), raced as Otringal's island 4 drawn from the palace's
    // file (RaceFile). A sprint through the palace, two storeys high since 2026-10-15 (its outside dropped -- docs/racetrack/
    // palace_outside_archive -- and an upstairs added: PalaceUpstairs): from the sixteen rooms' south-east room west along the bottom row,
    // up the ramp round the stairwell's column, through the library, the music room, the bedrooms and the dressing room into the throne
    // room, down the other stairwell's ramp, through the long hall and up to its round window: the finish, the leap out of it -- won, the
    // Dark Monk's teleporter takes the car in mid-air and Twinsen arrives on Celebration Island (PalaceTrack's lines and the race-track
    // mode's wake=). The plan: tools/RaceTrackPlan/palace_design.py.
    public static readonly RaceTrackIsland Palace = new("The Emperor's palace", LBAAssembler.Terrain.Palace.PalaceIsland.IleFile, LBAAssembler.Terrain.Palace.PalaceIsland.OblFile,
        LBAAssembler.Terrain.Palace.PalaceTrack.IslandByte, LBAAssembler.Terrain.Palace.PalaceTrack.FirstScene, LBAAssembler.Terrain.Palace.PalaceTrack.LastScene,
        LBAAssembler.Terrain.Palace.PalaceIsland.PaletteEntry, "RaceTrackPlan.Palace.json", null)
    {
        Created = true, RaceFile = "palace", NoHolomap = true, Roster = RaceDriver.Palace, Sprint = true, OwnScenes = true, RailHeld = true,
        Title = "The Emperor's palace: through its rooms, upstairs past the throne, out of the round window to the Dark Monk's teleporter",
    };

    // Island CX (the user, 2026-10-15: "a loop around the tower, the track enters the underground section through a slope down through one of
    // the doors ... loops around the underground section a few times then back out a door on the other side ... a pit lane ... the cannons
    // that normally fire at Twinsen outside randomly firing at any outside car"; then: "In the underground section there's some gas monsters
    // that attack the player let's build on this theme"), on CXTOWER.ILE -- Island CX with the control tower's lower level under its gas,
    // made by the build as one ring of a hall round the control room (Created: ControlTower.CxTowerTrack.Install) -- raced as island 9 drawn
    // from it (RaceFile) in a copy of Island CX's outside scene, 300 (CopiesScene). Round the island under its corner towers' cannons, which
    // fire at whichever car outside they like (HuntingGuns); down the south-west trench and through its door, down under the gas and twice
    // round the ring past its gas monsters, up and out of the north-east trench's door. The plan: tools/RaceTrackPlan/cxtower_design.py.
    public static readonly RaceTrackIsland CxTower = new("Island CX", LBAAssembler.Terrain.ControlTower.ControlTowerIsland.IleFile,
        LBAAssembler.Terrain.ControlTower.ControlTowerIsland.OblFile, LBAAssembler.Terrain.ControlTower.CxTowerTrack.IslandByte,
        LBAAssembler.Terrain.ControlTower.CxTowerTrack.Scene, LBAAssembler.Terrain.ControlTower.CxTowerTrack.Scene,
        LBAAssembler.Terrain.ControlTower.ControlTowerIsland.PaletteEntry, LBAAssembler.Terrain.ControlTower.CxTowerTrack.PlanResource, null)
    {
        Created = true, RaceFile = "cxtower", CopiesScene = LBAAssembler.Terrain.ControlTower.CxTowerTrack.SourceScene, NoHolomap = true, RailHeld = true,
        Roster = RaceDriver.CxTower,
        HuntingGuns = (LBAAssembler.Terrain.ControlTower.CxTowerTrack.CannonEntity, LBAAssembler.Terrain.ControlTower.CxTowerTrack.CannonReach),
        Title = "Island CX: round the island under its cannons, down through a door and twice round the halls under the gas",
    };

    // Island CX Mk2 (the user, 2026-10-29: "Let's recreate our CXTower.ile into CXTowerMk2.ile but let's double the size of it, we'll keep
    // both islands for now, then select one to keep later"): Island CX's track twice its size every way, heights too -- CXTOWERMK2.ILE made
    // as CXTOWER.ILE is (ControlTower.CxTowerTrack.Install) and made twice as big (Scale: IslandScaler -- its one cube four, its copy of
    // Island CX's outside scene, 340, four scenes, 341-343 besides), the same lap on it twice as long and twice as wide
    // (tools/RaceTrackPlan/cxtower_mk2.py, its start line moved into one cube), its cannons reaching twice as far -- each firing while
    // the car is in its own cube's scene (the race-track mode's guns fire in their own scene).
    public static readonly RaceTrackIsland CxTowerMk2 = new("Island CX Mk2", LBAAssembler.Terrain.ControlTower.ControlTowerIsland.Mk2IleFile,
        LBAAssembler.Terrain.ControlTower.ControlTowerIsland.Mk2OblFile, LBAAssembler.Terrain.ControlTower.CxTowerTrack.IslandByte,
        LBAAssembler.Terrain.ControlTower.CxTowerTrack.Mk2Scene, LBAAssembler.Terrain.ControlTower.CxTowerTrack.Mk2Scene,
        LBAAssembler.Terrain.ControlTower.ControlTowerIsland.PaletteEntry, LBAAssembler.Terrain.ControlTower.CxTowerTrack.Mk2PlanResource, null)
    {
        Created = true, RaceFile = "cxtowermk2", CopiesScene = LBAAssembler.Terrain.ControlTower.CxTowerTrack.SourceScene, NoHolomap = true, RailHeld = true,
        Scale = 2, MoreScenes = LBAAssembler.Terrain.ControlTower.CxTowerTrack.Mk2MoreScenes,
        // (the tower's walls are a few huge polygons, their fog worked out at their corners: walls shifting as a car comes up to them, the user, 2026-10-31. Twice CX's size,
        // so the fog well past anything inside it)
        View = (120000, 90000),
        Roster = RaceDriver.CxTower,
        HuntingGuns = (LBAAssembler.Terrain.ControlTower.CxTowerTrack.CannonEntity, LBAAssembler.Terrain.ControlTower.CxTowerTrack.Mk2CannonReach),
        // (on foot he keeps to the road: past its kerb by the start he dropped 4,900 onto the low ground, from there up through the tower's
        // wall onto the plateau, or down the west side to his death -- 2026-12-24. But at the east side's way in to the tower: the tunnel to
        // the ladder up to the plateau, scene 341)
        FootEdge = true, FootGapsMore = new[] { (268500, 248500, 277500, 252500) },
        Title = "Island CX Mk2: Island CX's track twice its size -- round the island under its cannons, down through a door and twice round the halls",
    };

    // The Temple of Bú (the user, 2026-10-16: "Port the temple of Bu from LBA1 into LBA2 as a separate island ... generate a Halloween inspired
    // race track for it. This will be a separate release for a Halloween special track"), LBA1's three temple scenes ported as an island of
    // their own (Terrain/Temple: TEMPLE.ILE and TEMPLE.OBL, made by the build from the LBA1 folder in the settings -- Created; LBA1's colours
    // in a palette of its own, RESS 40, under a night sky, RESS 24: Look), raced as Otringal's island 4 drawn from the temple's file (RaceFile),
    // in scenes of its own from 301, a cube of the route each (TempleTrack). A lap round the temple on a raised road a little over its floors,
    // through doorways cut where it passes the walls: west along the long corridor, through the first floor's south side and its lower hall,
    // out over its open south edge and down a spiral through the dark to the crypt, through the crypt's rooms -- the start on the straight
    // through its west room -- and up a spiral to the corridor. The plan: tools/RaceTrackPlan/temple_design.py.
    public static readonly RaceTrackIsland Temple = new("The Temple of Bú", LBAAssembler.Terrain.Temple.TempleIsland.IleFile, LBAAssembler.Terrain.Temple.TempleIsland.OblFile,
        LBAAssembler.Terrain.Temple.TempleTrack.IslandByte, LBAAssembler.Terrain.Temple.TempleTrack.FirstScene, LBAAssembler.Terrain.Temple.TempleTrack.LastScene,
        LBAAssembler.Terrain.Temple.TempleIsland.PaletteEntry, LBAAssembler.Terrain.Temple.TempleTrack.PlanResource, null)
    {
        Created = true, RaceFile = "temple", Look = (LBAAssembler.Terrain.Temple.TempleIsland.PaletteEntry, LBAAssembler.Terrain.Temple.TempleIsland.SkyEntry),
        NoHolomap = true, RailHeld = true, OwnScenes = true, FromLba1 = true, Roster = RaceDriver.Temple, Levels = RaceDifficulty.Temple, RaceLaps = 5,
        FlagMarshal = true,
        Title = "The Temple of Bú: the Halloween race through LBA1's temple, down to its crypt and back (LBA1's scenes, made by the build)",
        // (the giant web's still copy among the decor -- the editor's -- hidden: the race-track mode draws the web, TempleHalloween.PlaceGiantWebs)
        HeldVars = new[] { (LBAAssembler.Terrain.Temple.TempleHalloween.GiantWebVar, 1) },
    };

    // The Long Table (the user, 2026-11-02: "a thanksgiving track ... a totally new track we create from scratch ... Canadian thanksgiving related
    // too and not just American"): an island of its own, made by the build (Terrain/Harvest: HARVEST.ILE and HARVEST.OBL), raced as Otringal's
    // island 4 drawn from its file in its own palette and sky, in scenes of its own from 350. A figure of eight, all of it a raised road: Canada's
    // half in October, the States' in November, over the table from one to the other and under it back. The plan: tools/RaceTrackPlan/harvest_design.py.
    public static readonly RaceTrackIsland Harvest = new("The Long Table", LBAAssembler.Terrain.Harvest.HarvestTrack.IleFile, LBAAssembler.Terrain.Harvest.HarvestTrack.OblFile,
        LBAAssembler.Terrain.Harvest.HarvestTrack.IslandByte, LBAAssembler.Terrain.Harvest.HarvestTrack.FirstScene, LBAAssembler.Terrain.Harvest.HarvestTrack.LastScene,
        LBAAssembler.Terrain.Harvest.HarvestTrack.PaletteEntry, LBAAssembler.Terrain.Harvest.HarvestTrack.PlanResource, null)
    {
        Created = true, RaceFile = "harvest", Look = (LBAAssembler.Terrain.Harvest.HarvestTrack.PaletteEntry, LBAAssembler.Terrain.Harvest.HarvestTrack.SkyEntry),
        NoHolomap = true, RailHeld = true, OwnScenes = true, Roster = RaceDriver.Harvest, View = (200000, 150000),
        Title = "The Long Table: over the feast from October into November, and under it back",
    };

    // An island drawn in a palette and under a sky of its own (RESS.HQR entries: the car file's island_palette=, island_sky=) -- the Temple of
    // Bú's, LBA1's colours.
    public (int Palette, int Sky)? Look { get; init; }
    // The build makes the island from LBA1's own scenes (the LBA1 folder in the settings): the Temple of Bú.
    public bool FromLba1 { get; init; }
    // A race over laps of its own (the race-track mode's race_laps=: the race is over at the last lap's line, the display counts them) --
    // the Temple of Bú's five (the user, 2026-10-17: "Let's make the temple track a 5 lap race"). Not for a story's race, which has its own.
    public int? RaceLaps { get; init; }
    // A flag marshal by the start line, dropping a flag at GO and waving the chequered flag at the finish (Temple.TempleMarshal; the
    // race-track mode's marshal=): the Temple of Bú's, the School of Magic's assistant.
    public bool FlagMarshal { get; init; }

    // Guns of the island's own scene the race-track mode fires at the cars (gunner= with gunner_hunt=): their entity, kept in the scene with
    // their scripts emptied, and how far they reach (cells) -- Island CX's cannons.
    public (int Entity, double Reach)? HuntingGuns { get; init; }

    // A sprint whose end the build makes (the Emperor's palace's: its lines and the teleport to Celebration Island, PalaceTrack) -- not a
    // dream (Dream: Polar Island's, which new games start in).
    public bool Sprint { get; init; }
    // Scenes of its own the build makes, FirstScene to LastScene (the palace's): a story set tells its track from the island's own by them.
    public bool OwnScenes { get; init; }
    // The rail holds the car on the raised road everywhere, even where it lies over flat ground (the race-track mode's rail_held=): the
    // Emperor's palace's road along the hilltop, 60 over it, let cars drive off onto the rocks.
    public bool RailHeld { get; init; }
    // The lap's raised road left, and come onto, by its spurs only (the race-track mode's deck_only=, with RailHeld and FootEdge): the Island
    // of the Francos -- the user, 2026-12-30, "Twinsen can't exit the side of the race track anywhere and can only get on and off it with
    // the slope that we've added, this is to stop him getting into the gazogem factory before he's meant to"
    public bool DeckOnly { get; init; }

    public static readonly RaceTrackIsland[] BuiltIn = { Desert, Citadel, CitadelStorm, Mosquibe, Celebration, CelebrationLava, Elevator, Sendell, Moon, Emerald, Polar, Knartas, Otringal, Volcano, Palace, Wannies, CxTower, CxTowerMk2, Temple, Harvest };
    // ... and the shared tracks' copies a build has been given (the race game's setup: RaceTrackShare), after them
    public static List<RaceTrackIsland> SharedIslands { get; } = new();
    public static RaceTrackIsland[] All => SharedIslands.Count == 0 ? BuiltIn : BuiltIn.Concat(SharedIslands).ToArray();

    public static RaceTrackIsland ByName(string name) => All.FirstOrDefault(i => string.Equals(i.Name, name, StringComparison.OrdinalIgnoreCase)) ?? Desert;

    // The files a build of this island changes, besides the ones every build does (SCENE.HQR, and BODY.HQR / ANIM.HQR / RESS.HQR for the
    // cars and the jump).
    public string[] IslandFiles => TwinIleFile is { } ti && TwinOblFile is { } to ? new[] { IleFile, OblFile, ti, to } : new[] { IleFile, OblFile };
    // Those the game has, whose originals a build keeps (none of an island the build makes).
    public string[] KeptFiles => Created ? Array.Empty<string>() : IslandFiles;
}

using System.IO;
using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// The giant taxi (L26, the user 2026-12-01): Otringal's harbour taxi, big enough for Twinsen AND his car -- "like the Citadel car ferry
// (the car driven aboard, the fare, departure, the crossing with the car on deck, arrival on the far quay) but a taxi". Its body:
// Citadel/CitadelProps.GiantTaxi (a flying boat under a balloon, the car deck amidships, ferry-style ramps on both sides). The car ferry's
// engine carries it (RACEMOD.CPP car_ferry=, its ferry -1: the taxi's own actor, moved by its own track -- FerryHere):
//   - Otringal's harbour (scene 87): moored where the game's harbour boat stood on its plinth (the user, 2026-12-11: "I want the giant
//     taxi moved onto the quay where the boat was"; the boat itself gone, RaceTrackIsland's DropDecors) -- afloat beside that quay's west
//     edge, side on, its +x ramp let down onto the quay -- driven across the quay where the boat stood and onto its deck (until 12-12 it
//     was moored at the wooden jetty's west end, further south). Till chapter 5 is won it waits;
//     the Cup's winner told (Q_FEE 4), the harbour taxi's driver sends him to it (no longer flying him on foot, his car left behind), and
//     his car aboard and still (the engine's aboard variable): the ramps up (the hold), the lift-off told, the taxi up off the water and
//     away (its track: goto_point_3d, a carrier's glide) -- the fare the Cup's (Q_FEE 5, inc_chapter) -- and on to Celebration Island in
//     his car on its deck (the in-car variable).
//   - Celebration Island (scene 95, from chapter 6): off the north shore, its +x ramp onto the edge of the lava lake's road along it --
//     the dock is the corner of the island's only cube, the sea by it within the cube nowhere wider (a deck past the cube's edge takes the
//     car out of the scene). Coming in: down from over the island onto its mooring, the car held on the deck, then let go, the ramp let
//     down, and he drives off onto the road. In chapter 7 (the lava lake won) it goes on: the harbour taxi's driver at the dock sends him
//     to it (LavaLake's TaxiStand: no longer flying him on foot), his car aboard and still, the ramps up, the lift-off told, up and back
//     east the way it came in, and there a door round it switched on (set_change_cube(ShipSwitch, 1): a change_cube names a scene up to
//     255 only) into the Francos' start, scene 257 -- in his car on its deck (the in-car variable).
//   - The Island of the Francos (scene 257, from chapter 7; L26 phase 4, 2026-12-03): beside the race's loop south of the refinery, at the
//     bottom of its bend, side on, its +x ramp let down onto the road's outer edge -- the road there on stilts, 7,000 over the sea, the
//     hull hanging under its balloon beside it. Coming in as at Celebration: from the east, down onto its mooring, the car let go; he
//     drives off onto the loop, the start line up the road to the north.
internal static partial class RaceTrackStory
{
    // the car ferry's variables for it (the wide ones: next free was 340): the car held on the deck; the car aboard and still (the engine's);
    // the next scene's arrival in the car on its deck
    internal const int TaxiHold = 340, TaxiAboard = 341, TaxiInCar = 342;
    // (the scene variable counting the frames of the ramps' raising before the lift-off)
    private const int TaxiWait = 70, TaxiRampFrames = 45;
    private const int OtringalTaxiScene = 87, CelebrationTaxiScene = 95;   // (and the Francos' start, FrancosStart: 257)
    // its moorings: the actor's place (the keel's middle; the main deck GiantTaxiDeck over it) and facing. At Otringal the deck at the
    // quay's top, its +x side (beta 0: world +x) east to it, the let-down ramp's outer 300 on the quay. The quay (cube (6,8): island cells
    // x 411-419, z 522-531, all 1,400 high, the game's boat stood on it on a plinth): its west edge the grid line x 411 (cube-local
    // 13,824), the cell west of it its wall down to the stone at the sea's level (x 409-410), the sea past that; the car comes onto it from
    // the harbour path through its south-east corner (cells x 417-419). The hull afloat along the edge, its car deck's middle at the quay's
    // (z 527: the deck z 525-529, the hull's ends past the quay's corners over the stone and the sea); the ground's blocking on the wall
    // under the ramp counts for nothing on a car ferry's deck (RACEMOD.CPP RaisedCol: FerryDeckAt). At Celebration the deck at the road's
    // edge's height, the hull deep in the sea, its +x side (beta 3072: world +z) south to the road.
    private const int OtringalQuayEdgeX = (411 - 6 * 64) * 512, OtringalQuayTop = 1400, OtringalQuayMiddleZ = (527 - 8 * 64) * 512;
    private static readonly (int X, int Y, int Z, int Beta) OtringalMooring = (
        OtringalQuayEdgeX + 300 - Citadel.CitadelProps.GiantTaxiHalfWide - Citadel.CitadelProps.GiantTaxiRamp,
        OtringalQuayTop - Citadel.CitadelProps.GiantTaxiDeck, OtringalQuayMiddleZ, 0);
    private static readonly (int X, int Y, int Z, int Beta) CelebrationMooring = (6200, -1361, 358, 3072);
    // At the Francos the deck at the road's height, its +x side (beta 1024: world -z) north to the road, the let-down ramp's outer 300 on
    // its edge. The road there (the race file of the island, track4_raceraised.txt, 2026-12-03): the bend's bottom, its middle at z 25,600
    // for x 23,345 to 24,881, 7,034 high, 2,432 either side of its middle -- the race's line rounds it westwards, then north to the start.
    private const int FrancosRoadY = 7034, FrancosRoadEdgeZ = 25600 + 2432, FrancosBerthX = 24113;
    private static readonly (int X, int Y, int Z, int Beta) FrancosMooring = (FrancosBerthX, FrancosRoadY - Citadel.CitadelProps.GiantTaxiDeck,
        FrancosRoadEdgeZ + Citadel.CitadelProps.GiantTaxiHalfWide + Citadel.CitadelProps.GiantTaxiRamp - 300, 1024);
    // (the flight, low enough for the camera -- it follows the car across, not up -- and inside the cube: an actor's place stops 256 short
    // of its edge, and a glide to a point past it never ends -- found at Otringal, 2026-12-02, the taxi held at x 256 over the sea: up off
    // the quay, then up a little and away north-west over the harbour, the cliffs east of it; into Celebration across from the east over the sea, then straight
    // down onto its mooring)
    private const int TaxiLiftUp = 1300, TaxiAwayUp = 500, TaxiAwayWest = 2800, TaxiAwayNorth = 4500, TaxiArriveHigh = 1700, TaxiArriveFrom = 3200;
    private const int TaxiLiftSpeed = 900, TaxiAwaySpeed = 1500, TaxiDescendSpeed = 800;
    // (each flight watched in cinema mode, whose camera is the game's own, aimed once and still -- at the Francos, where the taxi comes in
    // 7,000 over the sea, it was aimed at the sea under the landing and the taxi never in view, 2026-12-03: each frame of a flight its
    // watcher's camera_center(0), the camera on the car as the taxi carries it)
    // the deck's box in its own frame: across the hull and both ramps, along it from the stern to the cabin
    private static readonly int[] TaxiDeckBox = { -(Citadel.CitadelProps.GiantTaxiHalfWide + Citadel.CitadelProps.GiantTaxiRamp), -Citadel.CitadelProps.GiantTaxiDeckHalfLong,
        Citadel.CitadelProps.GiantTaxiHalfWide + Citadel.CitadelProps.GiantTaxiRamp, Citadel.CitadelProps.GiantTaxiDeckHalfLong };

    // The race file's lines: the taxi a car ferry in its three scenes (its ferry -1: its own actor)
    internal static IEnumerable<string> GiantTaxiLines()
    {
        string Line(int scene) => $"car_ferry={scene} -1 {Citadel.CitadelProps.Prop} {Citadel.CitadelProps.GiantTaxi} {TaxiDeckBox[0]} {TaxiDeckBox[1]} {TaxiDeckBox[2]} {TaxiDeckBox[3]} " +
                                  $"{Citadel.CitadelProps.GiantTaxiDeck} {TaxiHold} {TaxiAboard} {TaxiInCar} 0 {Citadel.CitadelProps.GiantTaxiHalfWide} 1";
        yield return Line(OtringalTaxiScene);
        yield return Line(CelebrationTaxiScene);
        yield return Line(FrancosStart);
    }

    // (the door from Celebration Island into the Francos' start: round the place the taxi's flight away ends -- the arrival's first, over
    // the sea to the east, at the deck's height and well over and under it; off until the taxi is there)
    private const int TaxiDoorReach = 1536, TaxiDoorUnder = 0, TaxiDoorOver = 8000;
    internal static (SceneZoneModel Zone, (int X, int Y, int Z) Offset) CelebrationTaxiDoor(SceneModel _)
    {
        var m = CelebrationMooring;
        return DoorRound(m.X + TaxiArriveFrom, m.Z, TaxiDoorReach, m.Y - TaxiDoorUnder, m.Y + TaxiDoorOver, FrancosStart, ShipSwitch, 0);
    }

    // The lava lake's road is a raised road, its rail holding the car on it: driven off the deck onto it went, driven back onto the deck
    // from it was held at its edge (2026-12-03, chapter 7's boarding). Its rail opened where the ramp meets the road (RACEMOD.CPP rail_open=,
    // world units, in scene 95's road's file -- RaceCarEngineFile's drive file): driven off the edge there the car drops onto the deck, 242
    // under the road. Along the deck a little less than its length either way of its middle (the hull's length along world x: beta
    // 3072), from the hull's middle across the road's edge onto the road.
    private const int CelebrationCube = 7;   // (scene 95: Celebration Island's cube (7, 7))
    private const int TaxiRailOpenHalf = 800, TaxiRailOpenReach = 4000, TaxiRailOpenTop = 2000;
    internal static IEnumerable<string> GiantTaxiDriveLines()
    {
        var m = CelebrationMooring;
        const int corner = CelebrationCube * IslandFile.CubeSize;
        int x0 = corner + m.X - TaxiRailOpenHalf, x1 = corner + m.X + TaxiRailOpenHalf, z0 = corner + m.Z, z1 = corner + m.Z + TaxiRailOpenReach;
        yield return $"rail_open=0 {TaxiRailOpenTop} {x0} {z0} {x1} {z0} {x1} {z1} {x0} {z1}";
    }

    // (where the door from Celebration Island lets Twinsen out at the Francos: on the deck where the taxi's descent begins, as the in-car
    // arrival puts him -- the scene's camera opens there, the taxi coming in under it, not on the start line far up the road)
    internal static (int X, int Y, int Z) FrancosTaxiLanding =>
        (FrancosMooring.X + TaxiArriveFrom, FrancosMooring.Y + TaxiArriveHigh + Citadel.CitadelProps.GiantTaxiDeck, FrancosMooring.Z);

    // a line's id in an island's texts (file `file`, English) by its words; -1 if it isn't there
    private static int TextIdOf(string gameDirectory, int file, string english)
    {
        var bank = Lba2TextBank.Load(HqrArchive.Open(Path.Combine(gameDirectory, "TEXT.HQR")), 0, file);
        var words = System.Text.Encoding.Latin1.GetString(Dos.GetBytes(english));
        return bank.Texts.FirstOrDefault(t => t.Value == words)?.Id ?? -1;
    }

    // the lift-off's line at Celebration Island (LavaLake's LavaLines) -- -1: no lift-off on to the Francos there
    internal static int CelebrationLiftLine(string gameDirectory, SceneStore store) =>
        store.SceneExists(FrancosStart) ? TextIdOf(gameDirectory, CelebrationTexts, LavaLines[(int)LavaLine.GiantTaxiLift][0]) : -1;

    private static SceneActorModel GiantTaxiActor((int X, int Y, int Z, int Beta) at)
    {
        var a = FerryActor(Citadel.CitadelProps.GiantTaxi, at.X, at.Y, at.Z, at.Beta);
        // (a carrier, its track's goto_point_3d its glide: GERETRAK.CPP)
        a.Flags |= RaceTrackScenes.CarrierFlag;
        return a;
    }

    // Otringal's harbour: the taxi at its mooring till chapter 5 is over, and the lift-off once the Cup's winner's car is aboard (`liftLine`:
    // the narration). Returns the scene's edit.
    private static Func<SceneModel, Action<SceneScripts>> OtringalGiantTaxi(int liftLine) => model =>
    {
        var m = OtringalMooring;
        var taxi = GiantTaxiActor(m);
        var up = SceneOps.AddTrackPoint(model, new SceneTrackPoint(m.X, m.Y + TaxiLiftUp, m.Z));
        var away = SceneOps.AddTrackPoint(model, new SceneTrackPoint(m.X - TaxiAwayWest, m.Y + TaxiLiftUp + TaxiAwayUp, m.Z - TaxiAwayNorth));
        var index = model.Actors.Count;
        var addTaxi = IslandBeatsA.Add(model, taxi, @"void comportement_0()
{
    if (6 > chapter())
    {
        set_comportement(comportement_1);
    }
    else
    {
        suicide();
    }
}

void comportement_1()
{
}
");
        var helper = RaceTrackScenes.InvisibleHelper(m.X, m.Y, m.Z);
        var addHelper = IslandBeatsA.Add(model, helper, $@"void comportement_0()
{{
    if (5 == chapter() && {FeeTold} <= var_game({QFee}) && {FeeDone} > var_game({QFee}))
    {{
        set_comportement(comportement_1);
    }}
}}

// (the Cup's winner: his car aboard and still -- the ramps up, the lift-off)
void comportement_1()
{{
    if (1 == var_game({TaxiAboard}))
    {{
        set_var_game({TaxiHold}, 1);
        cinema_mode(1);
        message({liftLine});
        set_var_cube({TaxiWait}, 0);
        set_comportement(comportement_2);
    }}
}}

void comportement_2()
{{
    add_var_cube({TaxiWait}, 1);
    if ({TaxiRampFrames} < var_cube({TaxiWait}))
    {{
        set_track_obj({index}, label_1);
        set_comportement(comportement_3);
    }}
}}

// (up and away: the fare the Cup's, and on to Celebration Island in his car on its deck)
void comportement_3()
{{
    camera_center(0);
    if (2 == l_track_obj({index}))
    {{
        set_var_game({QFee}, {FeeDone});
        inc_chapter();
        set_var_game({TaxiInCar}, 1);
        change_cube({CelebrationTaxiScene});
        set_comportement(comportement_4);
    }}
}}

void comportement_4()
{{
}}
");
        return scripts =>
        {
            addTaxi(scripts);
            scripts.SetText(index, ScriptKind.Track, $"label(0);\nstop();\n\nlabel(1);\nspeed({TaxiLiftSpeed});\ngoto_point_3d({up});\nspeed({TaxiAwaySpeed});\ngoto_point_3d({away});\nlabel(2);\nstop();\n");
            addHelper(scripts);
        };
    };

    // Celebration Island: the taxi at its mooring from chapter 6 on; coming in with the car on its deck (the in-car variable 1, as the
    // scene starts), down from over the island onto it, the car let go once it's there. In chapter 7, with `liftLine` (the narration; -1:
    // none, no Francos in the folder), the lift-off: the lava lake's winner's car aboard and still, the ramps up, up and back east the way
    // it came in, and the door into the Francos' start switched on there (CelebrationTaxiDoor) -- in his car on its deck.
    private static Func<SceneModel, Action<SceneScripts>> CelebrationGiantTaxi(int liftLine) => model =>
    {
        var m = CelebrationMooring;
        var taxi = GiantTaxiActor(m);
        var high = SceneOps.AddTrackPoint(model, new SceneTrackPoint(m.X + TaxiArriveFrom, m.Y + TaxiArriveHigh, m.Z));
        var over = SceneOps.AddTrackPoint(model, new SceneTrackPoint(m.X, m.Y + TaxiArriveHigh, m.Z));
        var berth = SceneOps.AddTrackPoint(model, new SceneTrackPoint(m.X, m.Y, m.Z));
        var index = model.Actors.Count;
        var departure = liftLine < 0 ? "" : $@"
    if (7 == chapter() && 1 == var_game({TaxiAboard}))
    {{
        set_var_game({TaxiHold}, 1);
        cinema_mode(1);
        message({liftLine});
        set_var_cube({TaxiWait}, 0);
        set_comportement(comportement_3);
    }}
";
        var addTaxi = IslandBeatsA.Add(model, taxi, @"void comportement_0()
{
    if (6 <= chapter())
    {
        set_comportement(comportement_1);
    }
    else
    {
        suicide();
    }
}

void comportement_1()
{
}
");
        var helper = RaceTrackScenes.InvisibleHelper(m.X, 0, m.Z + 2500);
        var addHelper = IslandBeatsA.Add(model, helper, $@"void comportement_0()
{{
    if (1 == var_game({TaxiInCar}) && 6 <= chapter())
    {{
        cinema_mode(1);
        set_track_obj({index}, label_1);
        set_comportement(comportement_1);
    }}
    else
    {{
        set_comportement(comportement_2);
    }}
}}

// (moored: the car let go, the ramp let down -- the engine's, docked)
void comportement_1()
{{
    camera_center(0);
    if (2 == l_track_obj({index}))
    {{
        set_var_game({TaxiHold}, 0);
        cinema_mode(0);
        set_comportement(comportement_2);
    }}
}}

// (chapter 7: the lava lake's winner's car aboard and still -- the ramps up, the lift-off)
void comportement_2()
{{{departure}}}

void comportement_3()
{{
    add_var_cube({TaxiWait}, 1);
    if ({TaxiRampFrames} < var_cube({TaxiWait}))
    {{
        set_track_obj({index}, label_3);
        set_comportement(comportement_4);
    }}
}}

// (up and away east: on to the Francos in his car on its deck, through the door round it there)
void comportement_4()
{{
    camera_center(0);
    if (4 == l_track_obj({index}))
    {{
        set_var_game({TaxiInCar}, 1);
        set_change_cube({ShipSwitch}, 1);
        set_comportement(comportement_5);
    }}
}}

void comportement_5()
{{
}}
");
        return scripts =>
        {
            addTaxi(scripts);
            scripts.SetText(index, ScriptKind.Track, $"label(0);\nstop();\n\nlabel(1);\npos_point({high});\nspeed({TaxiAwaySpeed});\ngoto_point_3d({over});\nspeed({TaxiDescendSpeed});\ngoto_point_3d({berth});\nlabel(2);\nstop();\n\n" +
                $"label(3);\nspeed({TaxiLiftSpeed});\ngoto_point_3d({over});\nspeed({TaxiAwaySpeed});\ngoto_point_3d({high});\nlabel(4);\nstop();\n");
            addHelper(scripts);
        };
    };

    // The Island of the Francos' start (scene 257): the taxi at its mooring from chapter 7 on; coming in with the car on its deck (the
    // in-car variable 1, as the scene starts: through Celebration Island's door), from the east down onto it, the car let go once there
    private static Func<SceneModel, Action<SceneScripts>> FrancosGiantTaxi() => model =>
    {
        var m = FrancosMooring;
        var taxi = GiantTaxiActor(m);
        var high = SceneOps.AddTrackPoint(model, new SceneTrackPoint(m.X + TaxiArriveFrom, m.Y + TaxiArriveHigh, m.Z));
        var over = SceneOps.AddTrackPoint(model, new SceneTrackPoint(m.X, m.Y + TaxiArriveHigh, m.Z));
        var berth = SceneOps.AddTrackPoint(model, new SceneTrackPoint(m.X, m.Y, m.Z));
        var index = model.Actors.Count;
        var addTaxi = IslandBeatsA.Add(model, taxi, @"void comportement_0()
{
    if (7 <= chapter())
    {
        set_comportement(comportement_1);
    }
    else
    {
        suicide();
    }
}

void comportement_1()
{
}
");
        var helper = RaceTrackScenes.InvisibleHelper(m.X, 0, m.Z);
        var addHelper = IslandBeatsA.Add(model, helper, $@"void comportement_0()
{{
    if (1 == var_game({TaxiInCar}) && 7 <= chapter())
    {{
        cinema_mode(1);
        set_track_obj({index}, label_1);
        set_comportement(comportement_1);
    }}
    else
    {{
        set_comportement(comportement_2);
    }}
}}

// (moored: the car let go, the ramp let down -- the engine's, docked)
void comportement_1()
{{
    camera_center(0);
    if (2 == l_track_obj({index}))
    {{
        set_var_game({TaxiHold}, 0);
        cinema_mode(0);
        set_comportement(comportement_2);
    }}
}}

void comportement_2()
{{
}}
");
        return scripts =>
        {
            addTaxi(scripts);
            scripts.SetText(index, ScriptKind.Track, $"label(0);\nstop();\n\nlabel(1);\npos_point({high});\nspeed({TaxiAwaySpeed});\ngoto_point_3d({over});\nspeed({TaxiDescendSpeed});\ngoto_point_3d({berth});\nlabel(2);\nstop();\n");
            addHelper(scripts);
        };
    };
}

using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// The giant taxi (L26, the user 2026-12-01): Otringal's harbour taxi, big enough for Twinsen AND his car -- "like the Citadel car ferry
// (the car driven aboard, the fare, departure, the crossing with the car on deck, arrival on the far quay) but a taxi". Its body:
// Citadel/CitadelProps.GiantTaxi (a flying boat under a balloon, the car deck amidships, ferry-style ramps on both sides). The car ferry's
// engine carries it (RACEMOD.CPP car_ferry=, its ferry -1: the taxi's own actor, moved by its own track -- FerryHere):
//   - Otringal's harbour (scene 87): moored at the wooden jetty's west end (the jetty's top 1,398 high, x 6,482-16,902, z 15,355-17,384),
//     side on, its +x ramp let down onto the jetty's end -- driven straight off the jetty onto its deck. Till chapter 5 is won it waits;
//     the Cup's winner told (Q_FEE 4), the harbour taxi's driver sends him to it (no longer flying him on foot, his car left behind), and
//     his car aboard and still (the engine's aboard variable): the ramps up (the hold), the lift-off told, the taxi up off the water and
//     away (its track: goto_point_3d, a carrier's glide) -- the fare the Cup's (Q_FEE 5, inc_chapter) -- and on to Celebration Island in
//     his car on its deck (the in-car variable).
//   - Celebration Island (scene 95, from chapter 6): off the north shore, its +x ramp onto the edge of the lava lake's road along it --
//     the dock is the corner of the island's only cube, the sea by it within the cube nowhere wider (a deck past the cube's edge takes the
//     car out of the scene). Coming in: down from over the island onto its mooring, the car held on the deck, then let go, the ramp let
//     down, and he drives off onto the road.
// (Phase 4 -- on from Celebration Island to the Francos in chapter 7 -- still the harbour taxi's flight on foot: LavaLake's TaxiStand.)
internal static partial class RaceTrackStory
{
    // the car ferry's variables for it (the wide ones: next free was 340): the car held on the deck; the car aboard and still (the engine's);
    // the next scene's arrival in the car on its deck
    internal const int TaxiHold = 340, TaxiAboard = 341, TaxiInCar = 342;
    // (the scene variable counting the frames of the ramps' raising before the lift-off)
    private const int TaxiWait = 70, TaxiRampFrames = 45;
    private const int OtringalTaxiScene = 87, CelebrationTaxiScene = 95;
    // its moorings: the actor's place (the keel's middle; the deck GiantTaxiDeck over it) and facing. At Otringal the deck at the jetty's
    // top (402 + 1,000: just over 400 -- the ferry engine sets a still ferry between 0 and 400 down onto the sea), its +x side (beta 0:
    // world +x) east, the let-down ramp's outer 300 on the jetty's end, the ramps' middle (z -500 along it) on the jetty's middle. At
    // Celebration the deck at the road's edge's height, the hull in the sea, its +x side (beta 3072: world +z) south to the road.
    private static readonly (int X, int Y, int Z, int Beta) OtringalMooring = (4482, 402, 16870, 0), CelebrationMooring = (6200, -694, 600, 3072);
    // (the flight, low enough for the camera -- it follows the car across, not up -- and inside the cube: an actor's place stops 256 short
    // of its edge, and a glide to a point past it never ends -- found at Otringal, 2026-12-02, the taxi held at x 256 over the sea: up off
    // the jetty, then up a little and away north-west over the harbour; into Celebration across from the east over the sea, then straight
    // down onto its mooring)
    private const int TaxiLiftUp = 1300, TaxiAwayUp = 500, TaxiAwayWest = 2800, TaxiAwayNorth = 4500, TaxiArriveHigh = 1700, TaxiArriveFrom = 3200;
    private const int TaxiLiftSpeed = 900, TaxiAwaySpeed = 1500, TaxiDescendSpeed = 800;
    // the deck's box in its own frame: across the hull and both ramps, along it from the stern to the cabin
    private static readonly int[] TaxiDeckBox = { -(Citadel.CitadelProps.GiantTaxiHalfWide + Citadel.CitadelProps.GiantTaxiRamp), -Citadel.CitadelProps.GiantTaxiHalfLong + 200,
        Citadel.CitadelProps.GiantTaxiHalfWide + Citadel.CitadelProps.GiantTaxiRamp, Citadel.CitadelProps.GiantTaxiCabinFrom - 100 };

    // The race file's lines: the taxi a car ferry in both scenes (its ferry -1: its own actor)
    internal static IEnumerable<string> GiantTaxiLines()
    {
        string Line(int scene) => $"car_ferry={scene} -1 {Citadel.CitadelProps.Prop} {Citadel.CitadelProps.GiantTaxi} {TaxiDeckBox[0]} {TaxiDeckBox[1]} {TaxiDeckBox[2]} {TaxiDeckBox[3]} " +
                                  $"{Citadel.CitadelProps.GiantTaxiDeck} {TaxiHold} {TaxiAboard} {TaxiInCar} 0 {Citadel.CitadelProps.GiantTaxiHalfWide} 1";
        yield return Line(OtringalTaxiScene);
        yield return Line(CelebrationTaxiScene);
    }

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
    // scene starts), down from over the island onto it, the car let go once it's there
    private static Func<SceneModel, Action<SceneScripts>> CelebrationGiantTaxi() => model =>
    {
        var m = CelebrationMooring;
        var taxi = GiantTaxiActor(m);
        var high = SceneOps.AddTrackPoint(model, new SceneTrackPoint(m.X + TaxiArriveFrom, m.Y + TaxiArriveHigh, m.Z));
        var over = SceneOps.AddTrackPoint(model, new SceneTrackPoint(m.X, m.Y + TaxiArriveHigh, m.Z));
        var berth = SceneOps.AddTrackPoint(model, new SceneTrackPoint(m.X, m.Y, m.Z));
        var index = model.Actors.Count;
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

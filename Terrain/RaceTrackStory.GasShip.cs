using System.IO;
using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// De La Fontaine's airship (the user, 2026-12-27: "The large boat from the island of the Franco's we need to adopt it to allow Twinsen and
// his car to be transported to the elevator platform"): the game's tanker airship with a car deck (GasShip), a car ferry of the engine's as
// the giant taxi is (RaceTrackStory.GiantTaxi: RACEMOD.CPP car_ferry=, its own actor the ferry, moved by its own track).
//   - The Island of the Francos (scene 256, from chapter 7): beside the start straight a little up the road from the line, nose north, its
//     ramp down on the road's east edge, 7,000 over the sea. The race won and Lyra's Fragment had (Q_FUEL FuelDone), De La Fontaine sends
//     Twinsen to it with his car (until then "Take the next convoy down" put him on the platform's start straight there and then, on foot):
//     the car aboard and still, the ramps up, the lift-off told, up and away north over the road -- the chapter's end, as his giant taxi's
//     from Otringal is chapter 5's -- and into scene 120 in his car on its deck.
//   - The Elevator Platform (scene 120, from chapter 8): at the start straight's west end, off its north edge over the open sea, nose west.
//     Coming in from the north, swinging round over the berth and down onto it; Lyra's welcome said there, the car held on the deck, then
//     let go, and he drives off onto the straight, the start line up it to his left.
//   - Both ways after that, free, asked first ("back to the Francos?"), whenever the car is driven aboard: from the platform west over the
//     sea and through a door round the flight's end (a change_cube names a scene up to 255 only) into 256.
// Its loadmaster (one of the village's Francos, the one in the hard hat, without his jackhammer) stands on the roof of the pod before the
// deck and says what's what, on foot or in the car.
internal static partial class RaceTrackStory
{
    // the car ferry's variables for it, as the giant taxi's 340-342: the car held on the deck; the car aboard and still (the engine's); the
    // next scene's arrival in the car on its deck
    internal const int ShipHold = 394, ShipAboard = 395, ShipInCar = 396;
    // the holomap's arrow at its berth on the Francos, from the race won to the first lift-off (a position of the empty ones: Hints)
    internal const int GasShipArrow = 213;
    private static readonly string[] GasShipArrowLabel =
    {
        "De La Fontaine's airship", "Le dirigeable de De La Fontaine", "De La Fontaines Luftschiff", "El dirigible de De La Fontaine", "Il dirigibile di De La Fontaine",
        "O dirigível de De La Fontaine",
    };
    private const int FrancosShipScene = 256, PlatformShipSwitch = 7;
    // The berths: the actor's place (the deck GasShip.Deck over it) and facing, its +x side to the road, the let-down ramp's outer ShipOnRoad
    // on the road's edge. The Francos' straight (cube (8,7)): the road's middle at island x 280,576, 2,384 either side, 7,000 high; the next
    // road east, 9,900 high there, begins 289,330: the fins end 170 short of it. The platform's (cube (7,7)): the straight's west end, still
    // wide from its bend, its north edge at island z 250,280 about x 233,900, 4,028 high; east of there the tower's road turns 7,300 to
    // 7,900 high over the sea, the ship's fins over it and its next turn over them.
    private const int ShipOnRoad = 300, ShipReach = GasShip.DeckHalfWide + GasShip.Ramp - ShipOnRoad;
    private const int FrancosStraightY = 7000, FrancosStraightEdge = 280576 + 2384, PlatformStraightY = 4028, PlatformStraightEdge = 250280;
    private static readonly (int X, int Y, int Z, int Beta) FrancosBerth =
        (FrancosStraightEdge + ShipReach - 8 * IslandFile.CubeSize, FrancosStraightY - 10 - GasShip.Deck, 254000 - 7 * IslandFile.CubeSize, 2048);
    private static readonly (int X, int Y, int Z, int Beta) PlatformBerth =
        (233900 - 7 * IslandFile.CubeSize, PlatformStraightY - 10 - GasShip.Deck, PlatformStraightEdge - ShipReach - 7 * IslandFile.CubeSize, 3072);
    // The flights (cube-local, an actor's place kept inside the cube), nose first: at the Francos in from the south, out to the north over
    // the bridge; at the platform in from the north, round a quarter over the berth (ShipOver over it: its fins between the tower's turns),
    // down, and out to the west
    private const int ShipUp = 1500, ShipOver = 1200, ShipHigh = 3000;
    private const int ShipLiftSpeed = 900, ShipFlySpeed = 1700, ShipTurnSpeed = 200, ShipDownSpeed = 800;
    private static (int X, int Y, int Z) FrancosShipFrom => (FrancosBerth.X, FrancosBerth.Y + ShipHigh, FrancosBerth.Z + 7000);
    private static (int X, int Y, int Z) FrancosShipAway => (FrancosBerth.X, FrancosBerth.Y + ShipHigh, FrancosBerth.Z - 9000);
    private static (int X, int Y, int Z) PlatformShipFrom => (PlatformBerth.X, PlatformBerth.Y + ShipHigh, PlatformBerth.Z - 15500);
    private static (int X, int Y, int Z) PlatformShipAway => (700, PlatformBerth.Y + ShipHigh, PlatformBerth.Z);
    // (where the door from the platform lets him out: on the deck as its way in begins, the camera there)
    private static (int X, int Y, int Z) FrancosShipLanding => (FrancosShipFrom.X, FrancosShipFrom.Y + GasShip.Deck, FrancosShipFrom.Z);

    // The race file's lines: the airship a car ferry in its two scenes, its loadmaster on the pod's roof, its propellers (none where the
    // build made no airship). Its pods are the deck's ends: the car is held 400 short of them, the sea past them (RaceMod_FerryKeep)
    private const int LoadmasterEntity = 259, Loadmaster = 1, LoadmasterTurn = 1536;
    private static IEnumerable<string> GasShipLines(string gameDirectory)
    {
        var entity = GasShip.Install(gameDirectory, lookOnly: true).Entity;
        if (entity < 0) yield break;
        const int across = GasShip.DeckHalfWide + GasShip.Ramp, along = GasShip.DeckHalfLong;
        foreach (var scene in new[] { FrancosShipScene, PlatformScene })
        {
            yield return $"car_ferry={scene} -1 {entity} {GasShip.Ship} {-across} {-along} {across} {along} {GasShip.Deck} {ShipHold} {ShipAboard} {ShipInCar} 0 {GasShip.DeckHalfWide} 1";
            yield return $"ferry_pilot={scene} {LoadmasterEntity} {Loadmaster} {GasShip.MateX} {GasShip.MateY} {GasShip.MateZ} {LoadmasterTurn}";
            yield return $"ferry_props={scene} {GasShip.Propellers} 2";
        }
    }

    // The raised roads' rails opened onto its deck (RACEMOD.CPP rail_open=), in each island's race file (RaceCarEngineFile): along the deck a
    // little less than its length either way of its middle, from the ship's middle across the road's edge onto the road
    private const int ShipRailHalf = 800, ShipRailReach = 4000;
    internal static IEnumerable<string> FrancosShipDriveLines()
    {
        int x = 8 * IslandFile.CubeSize + FrancosBerth.X, z = 7 * IslandFile.CubeSize + FrancosBerth.Z;
        yield return Rail(FrancosStraightY, x - ShipRailReach, x, z - ShipRailHalf, z + ShipRailHalf);
    }
    internal static IEnumerable<string> PlatformShipDriveLines()
    {
        int x = 7 * IslandFile.CubeSize + PlatformBerth.X, z = 7 * IslandFile.CubeSize + PlatformBerth.Z;
        yield return Rail(PlatformStraightY, x - ShipRailHalf, x + ShipRailHalf, z, z + ShipRailReach);
    }
    private static string Rail(int road, int x0, int x1, int z0, int z1) => $"rail_open={road - 1000} {road + 2000} {x0} {z0} {x1} {z0} {x1} {z1} {x0} {z1}";

    // the loadmaster's body: the village's Franco at work (entity 259's body 0) without the jackhammer (its bone JackhammerBone), at the
    // end of BODY.HQR and his entity's body Loadmaster
    private const int JackhammerBone = 29;
    private static string InstallLoadmaster(string gameDirectory)
    {
        string bodyPath = Path.Combine(gameDirectory, "BODY.HQR"), ressPath = Path.Combine(gameDirectory, "RESS.HQR");
        var table = HqrArchive.Open(ressPath).Read(44);
        if (RaceTrackGuards.BodyOf(table, LoadmasterEntity, 0) is not { } his) return $"WARNING: the airship's loadmaster: no entity {LoadmasterEntity} with a body 0 -- not made";
        var body = LbaBodyStudio.Body.Read(HqrArchive.Open(bodyPath).Read(his), 2, allowStatic: true);
        if (body.Bones.Count <= JackhammerBone) return $"WARNING: the airship's loadmaster: BODY.HQR {his} has no bone {JackhammerBone} -- not made";
        int from = body.Bones[JackhammerBone].Start, to = from + body.Bones[JackhammerBone].Count;
        var faces = body.Faces.Count;
        body.Faces.RemoveAll(f => f.Points.Any(p => p >= from && p < to));
        body.Lit = true;
        var bytes = body.Write();
        var what = $"the airship's loadmaster: the village's Franco in the hard hat (BODY.HQR {his}) without his jackhammer ({faces - body.Faces.Count} faces)";
        if (RaceTrackGuards.BodyOf(table, LoadmasterEntity, Loadmaster) is { } had)
        {
            HqrWriter.ReplaceInFile(bodyPath, had, bytes);
            return $"{what}: BODY.HQR {had} again";
        }
        var entry = HqrArchive.CountEntries(bodyPath);
        HqrWriter.AppendToFile(bodyPath, bytes);
        HqrWriter.ReplaceInFile(ressPath, 44, RaceTrackBaldinoCar.WithBodyLike(table, LoadmasterEntity, Loadmaster, entry, 0));
        return $"{what}: BODY.HQR {entry}, entity {LoadmasterEntity}'s body {Loadmaster}";
    }

    // The airship at both ends, once every track is built (Travels, as the giant taxi's): `edit` a scene's edit. The Francos' lines are
    // found by their words (FrancosLines, ElevatorLines); without them, or the ship, nothing is put in.
    private static void GasShips(string gameDirectory, SceneStore store, Action<int, string, Func<SceneModel, Action<SceneScripts>>> edit, bool platform, List<string> log)
    {
        var (entity, made) = GasShip.Install(gameDirectory);
        log.Add(made);
        if (entity < 0 || !store.SceneExists(FrancosShipScene) || !store.SceneExists(PlatformScene)) { log.Add("WARNING: De La Fontaine's airship left out: Twinsen has no way on from the Francos"); return; }
        log.Add(InstallLoadmaster(gameDirectory));
        var mate = CopyOf(RaceTrackService.OriginalScenes(store), VillageScene, LoadmasterEntity);
        if (mate is not null && RaceTrackGuards.BodyOf(HqrArchive.Open(Path.Combine(gameDirectory, "RESS.HQR")).Read(44), LoadmasterEntity, Loadmaster) is null) mate = null;
        if (mate is null) log.Add("WARNING: the airship's loadmaster left out: not the game's Franco in scene " + VillageScene);
        else
        {
            mate.Body = Loadmaster; mate.Anim = 0;
            // (nothing under him but the airship, which the engine puts him on -- as the giant taxi's pilot, TaxiPilot)
            mate.Flags = 0x1000 | ObjZBuffer;
        }
        int F(FrancosLine l) => TextIdOf(gameDirectory, 3 + RaceTrackIsland.Knartas.IslandByte, FrancosLines[(int)l][0]);
        int E(ElevatorLine l) => TextIdOf(gameDirectory, ElevatorTexts, ElevatorLines[(int)l][0]);
        edit(FrancosShipScene, $"De La Fontaine's airship beside the start straight from chapter 7, its loadmaster aboard: the race won, the car driven aboard, the lift-off to the Elevator Platform (chapter 7 won: inc_chapter); after that both ways, asked first",
            FrancosShip(entity, mate, new(F(FrancosLine.MateNotYet), F(FrancosLine.MateBoard), F(FrancosLine.MateFoot), F(FrancosLine.MateAsk), F(FrancosLine.ShipGo), F(FrancosLine.ShipStay), F(FrancosLine.ShipLift))));
        if (platform)
            edit(PlatformScene, $"De La Fontaine's airship off the start straight's west end from chapter 8: in from the north with the car on its deck, Lyra's welcome, the car let go; back to the Francos when asked (a door round its flight's end into scene {FrancosShipScene}, switch {PlatformShipSwitch})",
                PlatformShip(entity, mate, E(ElevatorLine.LyraArrival), new(-1, -1, E(ElevatorLine.MateFootBack), E(ElevatorLine.MateAskBack), E(ElevatorLine.ShipGoBack), E(ElevatorLine.ShipStayBack), E(ElevatorLine.ShipLiftBack))));
        log.AddRange(NewArrows(gameDirectory, new[] { (GasShipArrow, 8 * IslandFile.CubeSize + FrancosBerth.X, FrancosStraightY, 7 * IslandFile.CubeSize + FrancosBerth.Z) }, FontaineArrow, GasShipArrowLabel, "De La Fontaine's airship's arrow"));
    }

    // its lines' ids at one end: the loadmaster's before the race is won and once it is, on foot after that; his question, its two answers;
    // the lift-off told
    private sealed record ShipLines(int NotYet, int Board, int Foot, int Ask, int Go, int Stay, int Lift);

    private static SceneActorModel GasShipActor(int entity, (int X, int Y, int Z, int Beta) at)
    {
        var a = FerryActor(GasShip.Ship, at.X, at.Y, at.Z, at.Beta);
        a.Entity = entity;
        // (a carrier, its track's goto_point_3d its glide: GERETRAK.CPP)
        a.Flags |= RaceTrackScenes.CarrierFlag;
        return a;
    }

    // the ship at its berth from chapter `from` on, and its loadmaster (`talk`: on foot); their numbers
    private static (int Ship, int Mate, Action<SceneScripts> Edit) PutGasShip(SceneModel model, int entity, SceneActorModel? mate, (int X, int Y, int Z, int Beta) at, int from, string talk)
    {
        var ship = model.Actors.Count;
        var shipActor = GasShipActor(entity, at);
        var addShip = IslandBeatsA.Add(model, shipActor, $@"void comportement_0()
{{
    if ({from} <= chapter())
    {{
        set_comportement(comportement_1);
    }}
    else
    {{
        suicide();
    }}
}}

void comportement_1()
{{
}}
");
        WantStandIn(from == 7 ? FrancosShipScene : PlatformScene, shipActor, $"{from} <= chapter()", "De La Fontaine's airship");
        if (mate is null) return (ship, ship, addShip);
        var him = mate.Clone();
        var a = at.Beta * 2 * Math.PI / 4096;
        him.X = at.X + (int)Math.Round(GasShip.MateX * Math.Cos(a) + GasShip.MateZ * Math.Sin(a));
        him.Y = at.Y + GasShip.MateY;
        him.Z = at.Z + (int)Math.Round(-GasShip.MateX * Math.Sin(a) + GasShip.MateZ * Math.Cos(a));
        him.Beta = (at.Beta + LoadmasterTurn) & 4095;
        var index = model.Actors.Count;
        // (not a word as Action takes Twinsen into his car: the car's own mark, the cube's variable 30 -- PutPilot)
        var addMate = IslandBeatsA.Add(model, him, Talker($"{from} <= chapter()", $@"            if (0 == var_cube(30))
            {{
{talk}
            }}", PilotReach));
        WantStandIn(from == 7 ? FrancosShipScene : PlatformScene, him, $"{from} <= chapter()", "the airship's loadmaster");
        return (ship, index, scripts => { addShip(scripts); addMate(scripts); });
    }

    // the car aboard and still: once each time it is on the deck, `first` (a test and what's done then: its own way off, or his no), else asked
    private static string ShipDeparture(int mate, ShipLines l, string first = "")
    {
        var ask = $@"set_var_game({ShipHold}, 1);
add_choice({l.Go});
add_choice({l.Stay});
ask_choice_obj({mate}, {l.Ask});
if ({l.Go} == choice())
{{
{ShipLiftOff(mate, l)}}}
else
{{
set_var_game({ShipHold}, 0);
}}
";
        return $@"
if (0 == var_game({ShipAboard}))
{{
set_var_cube({TaxiAsked}, 0);
}}
else if (0 == var_cube({TaxiAsked}))
{{
set_var_cube({TaxiAsked}, 1);
{first}{ask}{(first.Length > 0 ? "}\n" : "")}}}
";
    }
    private static string ShipLiftOff(int mate, ShipLines l) => $"set_var_game({ShipHold}, 1);\ncinema_mode(1);\nmessage_obj({mate}, {l.Lift});\nset_var_cube({TaxiWait}, 0);\nset_comportement(comportement_3);\n";

    // the helper that brings it in, asks and sends it off: `landed` as it comes down with him, before the car is let go; `departure`
    // (ShipDeparture); `gone` at the end of its flight away; `view` the side it is seen from as it comes in, in quarter turns from behind him
    // (the Francos: from before him, over the start straight -- behind him the next road east, higher, passes between -- and
    // let go from his left, down the straight's side, till he drives off and it follows him)
    private static string ShipHelper(int ship, int from, int view, string landed, string departure, string gone) => $@"void comportement_0()
{{
    if (1 == var_game({ShipInCar}) && {from} <= chapter())
    {{
        cinema_mode(1);
        set_var_cube({TaxiAsked}, 1);
        set_track_obj({ship}, label_1);
        set_comportement(comportement_1);
    }}
    else
    {{
        set_comportement(comportement_2);
    }}
}}

// (down on its berth: the car let go, the ramp let down -- the engine's, docked)
void comportement_1()
{{
    camera_center({view});
    if (2 == l_track_obj({ship}))
    {{
{(view == 0 ? "" : "        camera_center(3);\n")}{landed}        set_var_game({ShipHold}, 0);
        cinema_mode(0);
        set_comportement(comportement_2);
    }}
}}

// (the car aboard and still)
void comportement_2()
{{{departure}}}

// (the ramps up, then the lift-off -- not if he got out of the car the moment it began: the ship waits till he is in it again)
void comportement_3()
{{
    add_var_cube({TaxiWait}, 1);
    if ({Driving} != comportement_hero())
    {{
        set_var_game({ShipHold}, 0);
        cinema_mode(0);
        set_comportement(comportement_2);
    }}
    else if ({TaxiRampFrames} < var_cube({TaxiWait}))
    {{
        set_track_obj({ship}, label_3);
        set_comportement(comportement_4);
    }}
}}

void comportement_4()
{{
    camera_center(0);
    if (4 == l_track_obj({ship}))
    {{
        set_var_game({ShipInCar}, 1);
{gone}        set_comportement(comportement_5);
    }}
}}

void comportement_5()
{{
}}
";

    private static Func<SceneModel, Action<SceneScripts>> FrancosShip(int entity, SceneActorModel? mate, ShipLines l) => model =>
    {
        var m = FrancosBerth;
        var from = SceneOps.AddTrackPoint(model, new SceneTrackPoint(FrancosShipFrom.X, FrancosShipFrom.Y, FrancosShipFrom.Z));
        var over = SceneOps.AddTrackPoint(model, new SceneTrackPoint(m.X, m.Y + ShipUp, m.Z));
        var berth = SceneOps.AddTrackPoint(model, new SceneTrackPoint(m.X, m.Y, m.Z));
        var away = SceneOps.AddTrackPoint(model, new SceneTrackPoint(FrancosShipAway.X, FrancosShipAway.Y, FrancosShipAway.Z));
        var (ship, mateIndex, add) = PutGasShip(model, entity, mate, m, 7, $@"                if (7 < chapter())
                {{
                    {Says(l.Foot)}
                }}
                else if ({FuelDone} <= var_game({QFuel}))
                {{
                    {Says(l.Board)}
                }}
                else
                {{
                    {Says(l.NotYet)}
                }}");
        // (chapter 7: off at once with the race won and the Fragment had; before that, not till the boss says so -- the car held while he
        // says it: a line to Twinsen in his car is left out unless a car ferry holds it, RACEMOD.CPP RaceMod_Hush)
        var departure = ShipDeparture(mateIndex, l, $@"if (8 > chapter())
{{
if ({FuelDone} <= var_game({QFuel}))
{{
{ShipLiftOff(mateIndex, l)}}}
else
{{
set_var_game({ShipHold}, 1);
message_obj({mateIndex}, {l.NotYet});
set_var_game({ShipHold}, 0);
}}
}}
else
{{
");
        var addHelper = IslandBeatsA.Add(model, RaceTrackScenes.InvisibleHelper(m.X, 0, m.Z), ShipHelper(ship, 7, 2, "", departure, $@"        if (8 > chapter())
        {{
            clr_holo_pos({GasShipArrow});
            inc_chapter();
        }}
        change_cube({PlatformScene});
"));
        return scripts =>
        {
            add(scripts);
            scripts.SetText(ship, ScriptKind.Track, $"label(0);\nstop();\n\nlabel(1);\npos_point({from});\nspeed({ShipFlySpeed});\ngoto_point_3d({over});\nspeed({ShipDownSpeed});\ngoto_point_3d({berth});\nlabel(2);\nstop();\n\n" +
                $"label(3);\nspeed({ShipLiftSpeed});\ngoto_point_3d({over});\nspeed({ShipFlySpeed});\ngoto_point_3d({away});\nlabel(4);\nstop();\n");
            addHelper(scripts);
        };
    };

    private static Func<SceneModel, Action<SceneScripts>> PlatformShip(int entity, SceneActorModel? mate, int lyraArrival, ShipLines l) => model =>
    {
        var m = PlatformBerth;
        var from = SceneOps.AddTrackPoint(model, new SceneTrackPoint(PlatformShipFrom.X, PlatformShipFrom.Y, PlatformShipFrom.Z));
        var over = SceneOps.AddTrackPoint(model, new SceneTrackPoint(m.X, m.Y + ShipOver, m.Z));
        var berth = SceneOps.AddTrackPoint(model, new SceneTrackPoint(m.X, m.Y, m.Z));
        var away = SceneOps.AddTrackPoint(model, new SceneTrackPoint(PlatformShipAway.X, PlatformShipAway.Y, PlatformShipAway.Z));
        var (ship, mateIndex, add) = PutGasShip(model, entity, mate, m, 8, "                " + Says(l.Foot));
        var (door, _) = DoorRound(PlatformShipAway.X, PlatformShipAway.Z, TaxiDoorReach, m.Y, m.Y + TaxiDoorOver, FrancosShipScene, PlatformShipSwitch, 0);
        (door.Info[0], door.Info[1], door.Info[2]) = FrancosShipLanding;
        SceneOps.AddZone(model, door);
        var helper = RaceTrackScenes.InvisibleHelper(m.X, 0, m.Z);
        var helperIndex = model.Actors.Count;
        var addHelper = IslandBeatsA.Add(model, helper, "void comportement_0()\n{\n}\n");
        return scripts =>
        {
            add(scripts);
            addHelper(scripts);
            // (Lyra's welcome in chapter 8, on the deck before the car is let go, in her own actor's voice: she says it to him on his feet
            // otherwise -- GroupB.Arrival, the cube's variable 44 -- and he drives off this ship)
            var lyra = Enumerable.Range(1, scripts.ActorCount - 1).FirstOrDefault(a => scripts.GetText(a, ScriptKind.Life).Contains($"message({lyraArrival});", StringComparison.Ordinal), -1);
            var landed = lyraArrival < 0 || lyra < 0 ? "" : $@"        if ({ElevatorChapter} == chapter() && 0 == var_cube(44))
        {{
            set_var_cube(44, 1);
            message_obj({lyra}, {lyraArrival});
        }}
";
            scripts.SetText(helperIndex, ScriptKind.Life, ShipHelper(ship, 8, 0, landed, ShipDeparture(mateIndex, l), $"        set_change_cube({PlatformShipSwitch}, 1);\n"));
            scripts.SetText(ship, ScriptKind.Track, $"label(0);\nstop();\n\nlabel(1);\nbeta(0);\npos_point({from});\nspeed({ShipFlySpeed});\ngoto_point_3d({over});\nspeed({ShipTurnSpeed});\nangle({m.Beta});\nspeed({ShipDownSpeed});\ngoto_point_3d({berth});\nlabel(2);\nstop();\n\n" +
                $"label(3);\nspeed({ShipLiftSpeed});\ngoto_point_3d({over});\nspeed({ShipFlySpeed});\ngoto_point_3d({away});\nlabel(4);\nstop();\n");
        };
    };
}

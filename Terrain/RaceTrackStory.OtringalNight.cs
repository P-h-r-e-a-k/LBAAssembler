using System.Text.RegularExpressions;
using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// Otringal's night between qualifying and race day, and the coil's fetch quest (the user, 2026-11-21/22: "let's have Twinsen told that all
// the cars are going to be held over night in the palace, and suggested to him that he get a room for the night in the Imperial hotel. When
// Twinsen arrives at the race track the following day then he gets told his car is missing something, and let's make it so Twinsen's car
// doesn't drive until he's managed to fix it"; "let's change the response when Twinsen asks 'Do you know where I can get an ignition coil?' To
// 'Maybe yes, maybe no ...' ... take a love letter to the singer in Rick's bar ... he agrees to sell Twinsen the ignition coil for 10 zilitos,
// and tells Twinsen 'Somebody dressed all in black and wearing a mask sold it to him yesterday'"; "We need to make Twinsen's opening line
// when he talks to somebody relevant to his current objective"; the hotel's upper floor, OtringalHotel):
//   - qualified (the day's variable DayQualified): out of his car by the line, the marshal -- every car in the Emperor's palace overnight, a
//     room at the Imperial Hotel (Q_NIGHT 1); the race file's car_held= keeps his car away (in the palace's room, scene 80) all night;
//   - the hotel's reception (a desk in the lobby, a clerk in the doorman's uniform): a room -- the Classic Room 100 zlitos, the Junior Suite
//     250, the Imperial Suite 500 (Q_NIGHT 2-4); the lift in the alcove's wall: in, the doors shut, the ride, out on the first floor
//     (LIFT_RIDE); the corridor: his room's door open to him (its zone), the others locked; in his room, Action by the bed: asleep, the night,
//     the morning -- race day -- and his word on the bed (the dearer, the better he slept);
//   - race day: his car back on the track (car_held= lets it go), its coil gone: at the line the marshal says so (Q_COIL 1), and the car
//     won't start (car_dead=) till the coil is back. Asked about a coil, Rick, Johnny, Lyra, the clerk and the marshal all send him to the
//     Lower City's gazogem seller; the seller: "maybe yes, maybe no" -- a love letter for the singer at Rick's bar (Q_COIL 2); she's on the
//     stage while he has it (game variable 131, the stage's turn), reads it, writes back (3); the seller, overjoyed, sells him the coil for 10
//     zlitos -- a masked man in black sold it him yesterday (4, the day DayCoil: the car goes).
internal static partial class RaceTrackStory
{
    // Q_COIL: 1 told the coil's gone, 2 the seller's letter carried, 3 the singer's answer carried, 4 the coil bought
    public const int QCoil = 276, CoilTold = 1, CoilLetter = 2, CoilAnswer = 3, CoilBought = 4;
    // Q_NIGHT: 1 told to take a room, 2 the Classic Room, 3 the Junior Suite, 4 the Imperial Suite; LIFT_RIDE: 1 going up, 2 going down (the
    // scene it comes to opens its doors for him)
    public const int QNight = 277, NightTold = 1, NightClassic = 2, NightJunior = 3, NightSuite = 4, HotelLiftRide = 278;
    // the hotel's complimentary pyjamas (the user, 2026-12-19: "add into all the bedrooms some complimentary pyjamas also that Twinsen has to
    // put on before getting into bed, and take them off before leaving", "similar to Twinsen's blue ones, but perhaps in white and more
    // traditional"): 1 while he wears them (RACEMOD.CPP pyjamas=, the body Citadel/CitadelPyjamas.HotelPyjamaBody). Folded in each room
    // (OtringalHotel's ClassicSeat, the Junior Suite's coffee table, SuiteChair); Action by them -- within ChairReach, TableReach, ArmchairReach -- and he is in
    // them, his racing suit folded there instead; after the night, Action there again and he is dressed. In them, the room's way out is shut
    // (OtringalHotel.RoomOutSwitch) and his word just inside it (zone PyjamaDoorZone) said once a visit there. Scene variables 10 and 11 (the
    // key let go since the last change, the word said).
    public const int HotelPyjamaVar = 376;
    private const int ChairReach = 750, TableReach = 1100, ArmchairReach = 950, PyjamaDoorZone = 5, ChairHeldCube = 10, DoorSaidCube = 11;
    private const int PriceClassic = 100, PriceJunior = 250, PriceSuite = 500, CoilPrice = 10, PalaceRoom = 80;
    // Rick's bar: the singer (actor 28) on the stage while game variable 131 is 2 -- the guitarist (24) at 0 and 3
    private const int Singer = 28, Guitarist = 24, SingerEntity = 290, GuitaristEntity = 289, StageTurn = 131;
    // her room behind the stage (scene 134, in from the stage's back door): the game's singer sat at her dressing table there, actor 8 --
    // her walking self, actor 11, hands over to it as she sits down
    private const int SingerRoom = 134, SingerSeated = 8, SingerWalking = 11;
    // ... and the guitarist there, the game's (his body Loko's since 2026-12-06: OtringalLoko)
    private const int RoomGuitarist = 10;
    // and the dressing screen in her room (the user, 2026-12-19: "The dressing screen in the backroom of the otringal bar ... let's add a
    // small easter egg, if Twinsen goes behind this dressing screen, when he emerges he's dressed as a nurse from the first game, we should
    // change his body back when he leaves the bar though"): game variable NurseVar 1 while he wears the first game's nurse's uniform
    // (Citadel/CitadelPyjamas.NurseBody; RACEMOD.CPP pyjamas= kept to the bar's scenes, NurseCubes: out of them it is 0 again and he is in
    // his own clothes). The screen is the grid's, bricks at x 4, z 13-16 (ScriptRoundTrip gridmap), the room's west wall at x 0, the basin
    // and the towel rail between: the way behind it is x 3 (and x 1-2 at z 13), in from z 17 -- zone NurseZone. A moment there
    // (NurseChangeFrames, counted in var_cube NurseBehindCube) and he comes out changed -- into it, or back into his own clothes -- his word
    // a frame later (NurseSayCube), once the engine has him in it
    public const int NurseVar = 377;
    internal static readonly int[] NurseCubes = { SingerRoom, BowlingRoom.RickBar, 137 };
    private const int NurseZone = 4, NurseBehindCube = 20, NurseSayCube = 21, NurseChangeFrames = 25;
    private static readonly (int X0, int X1, int Z0, int Z1) BehindScreen = (512, 2047, 6656, 8447);
    private const int NurseHelperX = 1792, NurseHelperZ = 9000;
    // the lobby: the clerk (the doorman's uniform: scene 81's actor 8) by the lift, beside its doors, facing the room -- the reception desk
    // that stood facing the street's door is gone, and the sofa at the alcove's edge (the user, 2026-11-23: the desk "is ugly and seems to
    // have no point. It also stops Twinsen getting inside to speak to the race marshall"; the sofa "near the pool needs removing")
    // (since 2026-11-27 behind a counter again -- the user, 2026-11-26: "we need to change the imperial hotel so the receptionist is behind
    // the counter. Let's remodel the counter to a more traditional look complete with keys and pigeon holes": HotelProps.ReceptionCounter,
    // its long side along z facing the room (+x), in front of him, its north end clear of the lift's doors; its keys' cabinet behind him.
    // He a little forward from where he stood, between the two)
    // (since 2026-11-29 inside the street's door, where the game's two S-shaped bar counters stood -- OtringalHotel takes them out: by the
    // lift it was behind the lobby's chain, out of reach from the street, and its counter shut the lift's way -- the user, 2026-11-28,
    // "it's blocking access to the lift. Let's move it to the entrance area instead and remove the original desks". The counter along z
    // facing the room (+x), the clerk behind it, the keys' cabinet against the bar's back wall, x 6656)
    private static readonly (int X, int Z) ClerkAt = (7250, 11520);
    private static readonly (int X, int Z) CounterAt = (7900, 11520);
    // the lobby's gate, where the game's chain hung between the posts (cells x 16 and 19, z 30; the chain the game's actor 9, gone with a
    // little key -- run into with one): two leaves hinged on the posts, swinging open towards the bar as Twinsen comes near, shut behind
    // him (the user, 2026-11-28: "We should also have an entrance gate that allows Twinsen access inside, there's currently a chain that
    // requires a key, meaning Twinsen can't get to the current check-in location")
    private const int LobbyChain = 9, LobbyGateZ = 15616, LobbyGateHingeWest = 8720, LobbyGateHingeEast = 9708, LobbyGateOpen = 1024, LobbyGateTurn = 400,
        LobbyGateNear = 1500, LobbyGateFar = 2000;
    // (the zone just past the gate: a scenario zone of the lobby's own number)
    private const int LobbyGateZone = 12;
    // the pool's day pass (game variable 300: 1 bought, or a room taken -- a guest swims) and its price; the engine keeps whoever hasn't one
    // out of the water (RACEMOD.CPP pool_pass=: back on the deck at the steps' foot) -- the user, 2026-11-26, "allow Twinsen to be able to
    // pay 50 zilitos for a day pass to the hotel to be able to use the swimming pool"
    public const int PoolPass = 300, PoolPassPrice = 50;
    internal static readonly (int X, int Y, int Z, int Beta) PoolOutAt = (16900, 2048, 8400, 0);
    internal const string PoolPassText = "The pool is for guests -- a day pass is 50 zlitos at the reception.";
    // (the scene variable the engine sets as it puts him out -- pool_refused= -- and the pool's attendant, by the steps' foot, saying why)
    internal const int PoolRefused = 76;
    private static readonly (int X, int Z, int Beta) AttendantAt = (17650, 8650, 3072);
    // (the lobby's actor 4 is no bellboy: the old woman in her bathrobe, walking her rounds of it -- copied as the pool's attendant, there
    // were two of her: the user, 2026-11-30, "The old woman inside the imperial hotel appears to be visibile twice". The attendant wears the
    // hotel's red uniform, the doorman's, as the clerk at the reception does)
    private const int HotelDoorman = 8, HotelGuardFar = 11, HotelOldWoman = 4;
    // the hero's labels: to the lift's doors and into them; out of them on arriving; in bed, the night, up again; the lift car's walk out
    private const int ToLift = 220, AtLift = 222, FromLift = 224, OutOfLift = 225, Sleeping = 230, NightOver = 231, GettingUp = 232, RoomUp = 233,
        NightFall = 234, FromFar = 235, FromFoot_ = 236, ToBed = 237, AtBed_ = 238, IntoBed_ = 239, CarWalk = 240, CarWalked = 241;
    private const int Asleep_ = 56, GetUp_ = 58;
    // (the zones by the beds he goes round its foot from, and along it first; how long the night is dark: tenths of a second -- 35 till the
    // user's "the black needs reducing", 2026-12-29)
    private const int HotelBedFoot = 6, HotelBedFar = 7, HotelNightDark = 8;
    // The ways to the rooms' beds' sides: along the bed to its foot, round its foot; and where he steps to from its side in the morning
    private static readonly Dictionary<int, ((int X, int Z) Far, (int X, int Z) Foot, (int X, int Z) Clear)> HotelWays = new()
    {
        [OtringalHotel.Classic] = ((2850, 2250), (2850, 4350), (1350, 4550)),
        [OtringalHotel.Junior] = ((2750, 3500), (2750, 3500), (1350, 3550)),
        [OtringalHotel.Suite] = ((7150, 4300), (9850, 4250), (9950, 2750)),
    };
    // The race file's lines: the way to each bed walked right up to its points (RACEMOD.CPP exact_point=)
    internal static string HotelWalkLines
    {
        get
        {
            var lines = new System.Text.StringBuilder();
            foreach (var (scene, him, _, _) in Citadel.HouseDuvet.HotelRooms)
            {
                var stand = Citadel.HouseDuvet.HotelStand(him);
                var (far, foot, clear) = HotelWays[scene];
                lines.Append($"exact_point={scene} {WalkNear} {far.X} {far.Z} {foot.X} {foot.Z} {clear.X} {clear.Z}\nexact_point={scene} {StandNear} {stand.X} {stand.Z}\n");
            }
            return lines.ToString();
        }
    }

    // Twinsen's question about a coil and the answer, before a talker's own lines on race day while the coil's still to be got
    private static string CoilAsked(Func<OtringalLine, int> say, OtringalLine answer) =>
        $@"            if ({DayRaceDay} == var_game({OtringalDay}) && {CoilTold} <= var_game({QCoil}) && {CoilBought} > var_game({QCoil}))
            {{
                message_obj(0, {say(OtringalLine.TwinsenAskCoil)});
                message({say(answer)});
            }}
            else
";

    private static void OtringalNight(IslandBeatsA b, Func<OtringalLine, int> say, string when)
    {
        var floors = new[] { OtringalHotel.Corridor, OtringalHotel.Classic, OtringalHotel.Junior, OtringalHotel.Suite };
        if (!b.Store.SceneExists(HotelScene) || floors.Any(s => !b.Store.SceneExists(s))) { b.Log.Add("the night at the Imperial Hotel left out: no hotel or no upper floor (OtringalHotel)"); return; }

        // ---- the lobby: the reception, the lift, a sofa
        if (Copy(b.Originals, HotelScene, HotelDoorman) is not { } clerk) { b.Log.Add("the hotel's reception left out: no doorman to dress its clerk"); return; }
        b.Edit(HotelScene, "the Imperial Hotel's lobby: the reception (a room for the night), the lift up to the first floor in the alcove's wall", model =>
        {
            var adds = new List<Action<SceneScripts>>();
            (clerk.X, clerk.Y, clerk.Z, clerk.Beta) = (ClerkAt.X, OtringalHotel.LobbyFloorY, ClerkAt.Z, 1024);
            clerk.Move = 0;
            string Book(OtringalLine room, int price, int night) => $@"if ({say(room)} == choice())
                {{
                    if ({price} > nb_gold_pieces())
                    {{
                        message({say(OtringalLine.ReceptionShort)});
                    }}
                    else
                    {{
                        give_gold_pieces({price});
                        set_var_game({QNight}, {night});
                        set_var_game({PoolPass}, 1);
                        message({say(OtringalLine.ReceptionKey)});
                    }}
                }}";
            adds.Add(IslandBeatsA.Add(model, clerk, Talker(when, $@"            if ({DayQualified} == var_game({OtringalDay}) && {NightClassic} > var_game({QNight}))
            {{
                add_choice({say(OtringalLine.RoomClassic)});
                add_choice({say(OtringalLine.RoomJunior)});
                add_choice({say(OtringalLine.RoomSuite)});
                add_choice({say(OtringalLine.ReceptionNoRoom)});
                ask_choice({say(OtringalLine.ReceptionOffer)});
                {Book(OtringalLine.RoomClassic, PriceClassic, NightClassic)}
                else {Book(OtringalLine.RoomJunior, PriceJunior, NightJunior)}
                else {Book(OtringalLine.RoomSuite, PriceSuite, NightSuite)}
            }}
            else if ({DayQualified} == var_game({OtringalDay}))
            {{
                message({say(OtringalLine.ReceptionKey)});
            }}
            else {CoilAsked(say, OtringalLine.ReceptionCoil).Trim()}
            if ({DayRaceDay} <= var_game({OtringalDay}))
            {{
                message({say(OtringalLine.ReceptionMorning)});
            }}
            else if ({FeeFull} == var_game({QFee}))
            {{
                message({GridSay(GridLine.ReceptionGuests)});
            }}
            else
            {{
                message({say(OtringalLine.ReceptionDay)});
            }}
            if (0 == var_game({PoolPass}))
            {{
                add_choice({say(OtringalLine.PassYes)});
                add_choice({say(OtringalLine.PassNo)});
                ask_choice({say(OtringalLine.PassOffer)});
                if ({say(OtringalLine.PassYes)} == choice())
                {{
                    if ({PoolPassPrice} > nb_gold_pieces())
                    {{
                        message({say(OtringalLine.ReceptionShort)});
                    }}
                    else
                    {{
                        give_gold_pieces({PoolPassPrice});
                        set_var_game({PoolPass}, 1);
                        message({say(OtringalLine.PassSold)});
                    }}
                }}
            }}
            else
            {{
                message({say(OtringalLine.PassHeld)});
            }}")));
            // (the pool's attendant at the steps' foot on the deck -- the hotel's uniform, the doorman's -- who has put a swimmer without a pass
            // out of the water says why; talked to, the pass or the swim)
            if (Copy(b.Originals, HotelScene, HotelDoorman) is { } attendant)
            {
                (attendant.X, attendant.Y, attendant.Z, attendant.Beta) = (AttendantAt.X, Citadel.CitadelProps.PoolDeck, AttendantAt.Z, AttendantAt.Beta);
                attendant.Move = 0;
                adds.Add(IslandBeatsA.Add(model, attendant, $@"void comportement_0()
{{
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    if (1 == var_cube({PoolRefused}))
    {{
        set_var_cube({PoolRefused}, 0);
        message({say(OtringalLine.AttendantRefuse)});
    }}
    swif (1 == action())
    {{
        if (1500 > distance(0) && {Driving} != comportement_hero())
        {{
            if (0 == var_game({PoolPass}))
            {{
                message({say(OtringalLine.AttendantRefuse)});
            }}
            else
            {{
                message({say(OtringalLine.AttendantEnjoy)});
            }}
        }}
    }}
}}
"));
            }
            // (the counter in front of him, the keys' cabinet behind him, the sign over it: three bodies round the counter's middle, each its
            // own box -- HotelProps.Reception)
            var counter = Citadel.CitadelProps.Actor(HotelProps.ReceptionCounter, CounterAt.X, OtringalHotel.LobbyFloorY, CounterAt.Z, 1024);
            if (HotelProps.Entity(b.GameDirectory) is var counterEntity && counterEntity >= 0) counter.Entity = counterEntity;
            adds.Add(IslandBeatsA.Add(model, counter, "void comportement_0()\n{\n}\n"));
            foreach (var piece in new[] { HotelProps.ReceptionKeys, HotelProps.ReceptionSign })
            {
                var part = Citadel.CitadelProps.Actor(piece, CounterAt.X, OtringalHotel.LobbyFloorY, CounterAt.Z, 1024);
                part.Entity = counter.Entity;
                adds.Add(IslandBeatsA.Add(model, part, "void comportement_0()\n{\n}\n"));
            }
            // the gate where the chain hung: its two leaves (the west one shut along +x at beta 0, the east one along -x at 2048), each
            // swinging to LobbyGateOpen -- towards the bar -- as Twinsen comes within LobbyGateNear, back shut once he's LobbyGateFar off (the shower
            // door's way, CitadelHouseRooms); the chain itself gone
            foreach (var (hinge, shut) in new[] { (LobbyGateHingeWest, 0), (LobbyGateHingeEast, 2048) })
            {
                var leaf = Citadel.CitadelProps.Actor(HotelProps.LobbyGate, hinge, OtringalHotel.LobbyFloorY, LobbyGateZ, shut);
                leaf.Entity = counter.Entity;
                leaf.Move = 3; leaf.SRot = LobbyGateTurn;
                leaf.Armor = WalkOverArmour;
                var leafIndex = model.Actors.Count;
                var addLeaf = IslandBeatsA.Add(model, leaf, $@"void comportement_0()
{{
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    if ({LobbyGateNear} > distance(0) && 0 < var_game({PoolPass}))
    {{
        set_track(label_1);
        set_comportement(comportement_2);
    }}
}}

void comportement_2()
{{
    if ({LobbyGateFar} < distance(0))
    {{
        set_track(label_0);
        set_comportement(comportement_1);
    }}
}}
");
                adds.Add(scripts => { addLeaf(scripts); scripts.SetText(leafIndex, ScriptKind.Track, $"label(0);\nangle({shut});\nstop();\n\nlabel(1);\nangle({LobbyGateOpen});\nstop();\n"); });
            }
            // (and opened only for a guest -- a pool pass or a room, PoolPass -- the user, 2026-12-01: "Imperial hotel gate shouldn't allow
            // access unless Twinsen has paid for access i.e. pool pass/hotel room". Its leaves are walked through, not run into -- a box
            // doesn't turn with a leaf swinging open -- so past the gate without one, Twinsen is put back before it, his word on it)
            model.Zones.Add(new SceneZoneModel { Type = 2, Num = LobbyGateZone, X0 = LobbyGateHingeWest, X1 = LobbyGateHingeEast, Y0 = OtringalHotel.LobbyFloorY - 200,
                Y1 = OtringalHotel.LobbyFloorY + 2000, Z0 = LobbyGateZ + 120, Z1 = LobbyGateZ + 900, Info = new int[8] });
            var beforeGate = SceneOps.AddTrackPoint(model, new SceneTrackPoint((LobbyGateHingeWest + LobbyGateHingeEast) / 2, OtringalHotel.LobbyFloorY, LobbyGateZ - 700));
            // (his movement stopped while he's put back, given back the next frame: moved as he ran, the game's own move undid it)
            adds.Add(scripts =>
            {
                var hero = Loose(scripts.GetText(0, ScriptKind.Life), "void comportement_1()\n{", $@"void comportement_1()
{{
    if ({LobbyGateZone} == zone() && 0 == var_game({PoolPass}))
    {{
        message({say(OtringalLine.GateGuestsOnly)});
        set_dir(NO_MOVE);
        pos_point({beforeGate});
        set_comportement(comportement_77);
    }}");
                scripts.SetText(0, ScriptKind.Life, hero.TrimEnd() + "\n\nvoid comportement_77()\n{\n    set_dir(MOVE_MANUAL);\n    set_comportement(comportement_1);\n}\n");
            });
            adds.Add(scripts =>
            {
                try
                {
                    var chain = scripts.GetText(LobbyChain, ScriptKind.Life);
                    if (!chain.Contains("use_one_little_key")) throw new NotTheGames($"actor {LobbyChain} isn't the chain (no little key in its life)");
                    scripts.SetText(LobbyChain, ScriptKind.Life, "void comportement_0()\n{\n    suicide();\n}\n");
                }
                catch (NotTheGames e) { b.Log.Add($"the hotel lobby's chain left as the game has it: {e.Message}"); }
            });
            // the lift: Action before it with a room booked tonight -- its doors open, Twinsen walks into them, into the lift car (its zone on,
            // Twinsen in it: OtringalHotel.LiftCar, the ride there); back from it, out of the doors and they shut behind him
            var front = SceneOps.AddTrackPoint(model, new SceneTrackPoint(OtringalHotel.LobbyLift.X + OtringalHotel.LiftFrontOut, OtringalHotel.LobbyFloorY, OtringalHotel.LobbyLift.Z));
            var doorway = SceneOps.AddTrackPoint(model, new SceneTrackPoint(OtringalHotel.LobbyLift.X + OtringalHotel.LiftDoorOut, OtringalHotel.LobbyFloorY, OtringalHotel.LobbyLift.Z));
            var lift = Citadel.CitadelProps.Actor(HotelProps.LiftFront, OtringalHotel.LobbyLift.X, OtringalHotel.LobbyFloorY, OtringalHotel.LobbyLift.Z, 1024);
            lift.Move = 3;
            // (the hotel's props' entity: HotelProps.Entity)
            if (HotelProps.Entity(b.GameDirectory) is var hotelEntity && hotelEntity >= 0) lift.Entity = hotelEntity;
            var liftIndex = model.Actors.Count;
            model.Zones.Add(new SceneZoneModel
            {
                Type = 0, Num = OtringalHotel.LiftCar, X0 = OtringalHotel.LobbyLift.X, X1 = OtringalHotel.LobbyLift.X + 1100, Y0 = OtringalHotel.LobbyFloorY, Y1 = OtringalHotel.LobbyFloorY + 2000,
                Z0 = OtringalHotel.LobbyLift.Z - 500, Z1 = OtringalHotel.LobbyLift.Z + 500,
                Info = new[] { OtringalHotel.CarStand.X, OtringalHotel.FloorY, OtringalHotel.CarStand.Z, 0, OtringalHotel.LiftSwitch, 0, 0, 0 },
            });
            adds.Add(scripts =>
            {
                // the guards (the doorman, actor 8, inside the door; actor 11, by the far end): in chapter 5 a racer is a guest -- their
                // word a welcome and the way to the reception, not "members only, get moving", and bumped into, no fight (the user,
                // 2026-11-24: "the guard at the front won't let Twinsen in so he can't buy a room" -- run into, the game's guard set on
                // him with a second one, and spoken to, "You can't get in here"). No fight in any other chapter either (the user,
                // 2026-11-27: "This isn't a world where people hate Twinsen, the only mystery is the black car" -- `5 != chapter()` had left
                // the game's fight in all the others)
                foreach (var (guard, refusal) in new[] { (HotelDoorman, 510), (HotelGuardFar, 511) })
                    try
                    {
                        var life = Loose(scripts.GetText(guard, ScriptKind.Life), "if (0 == hit_by())", "if (0 == hit_by() && 0 > chapter())");
                        life = Loose(life, $"message({refusal});", $"if (5 == chapter()) {{ message({say(OtringalLine.GuardGuest)}); }} else {{ message({refusal}); }}");
                        scripts.SetText(guard, ScriptKind.Life, life);
                    }
                    catch (NotTheGames e) { b.Log.Add($"the hotel's guard (actor {guard}) left as the game has him: {e.Message}"); }
                // the old woman (actor 4): no more sitting down at track point 10 now and then -- on the sofa that came out of the alcove for
                // the lift (the user, 2026-11-24: "we need to stop this NPC sitting in front of the lift on the sofa we removed")
                try { scripts.SetText(HotelOldWoman, ScriptKind.Life, Loose(scripts.GetText(HotelOldWoman, ScriptKind.Life), "1 == l_track() && 0 == rnd(25)", "1 == l_track() && 0 > rnd(25)")); }
                catch (NotTheGames e) { b.Log.Add($"the hotel's old woman (actor {HotelOldWoman}) left as the game has her: {e.Message}"); }
                var track = scripts.GetText(0, ScriptKind.Track).TrimEnd();
                if (!track.Contains("label(")) track += "\nlabel(0);\nstop();";
                scripts.SetText(0, ScriptKind.Track, track + "\n\n" + HeroLiftTrack(front, doorway));
                scripts.SetText(liftIndex, ScriptKind.Life, LiftLife(say, when, rideTo: 1, arrive: 2, needsRoom: true));
                scripts.SetText(liftIndex, ScriptKind.Track, LiftTrack);
            });
            var addLift = IslandBeatsA.Add(model, lift, "void comportement_0()\n{\n}\n");
            return scripts => { foreach (var a in adds.Take(adds.Count - 1)) a(scripts); addLift(scripts); adds[^1](scripts); };
        });

        // ---- the corridor: his room's door open to him, the others locked; the lift down
        b.Edit(OtringalHotel.Corridor, "the hotel's corridor: his room's door open to him, the others locked; the lift down", model =>
        {
            var front = SceneOps.AddTrackPoint(model, new SceneTrackPoint(OtringalHotel.CorridorLift.X + OtringalHotel.LiftFrontOut, OtringalHotel.FloorY, OtringalHotel.CorridorLift.Z));
            var doorway = SceneOps.AddTrackPoint(model, new SceneTrackPoint(OtringalHotel.CorridorLift.X + OtringalHotel.LiftDoorOut, OtringalHotel.FloorY, OtringalHotel.CorridorLift.Z));
            model.Actors[OtringalHotel.CorridorLiftActor].Move = 3;
            // (the doors: actor 4 + k room 101 + k, the suite's after them -- OtringalHotel puts them in that order)
            const int FirstDoor = 4;
            var suiteDoor = FirstDoor + HotelProps.Rooms;
            string Locked(int actor, string mine) => $@"
            else if ({mine}1300 > distance_message({actor}))
            {{
                bulle(0);
                message({say(OtringalLine.RoomLocked)});
                bulle(1);
            }}";
            var doors = string.Concat(Enumerable.Range(0, HotelProps.Rooms).Select(k =>
            {
                var room = HotelProps.FirstRoom + k;
                var mine = room == OtringalHotel.ClassicDoor ? $"{NightClassic} != var_game({QNight}) && " : room == OtringalHotel.JuniorDoor ? $"{NightJunior} != var_game({QNight}) && " : "";
                return Locked(FirstDoor + k, mine);
            })) + Locked(suiteDoor, $"{NightSuite} != var_game({QNight}) && ");
            return scripts =>
            {
                scripts.SetText(0, ScriptKind.Life, $@"void comportement_0()
{{
    if ({NightClassic} == var_game({QNight}))
    {{
        set_change_cube({OtringalHotel.ClassicSwitch}, 1);
    }}
    if ({NightJunior} == var_game({QNight}))
    {{
        set_change_cube({OtringalHotel.JuniorSwitch}, 1);
    }}
    if ({NightSuite} == var_game({QNight}))
    {{
        set_change_cube({OtringalHotel.SuiteSwitch}, 1);
    }}
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    swif (1 == action())
    {{
        if ({Driving} == comportement_hero())
        {{
        }}{doors}
    }}
}}
");
                scripts.SetText(0, ScriptKind.Track, "label(0);\nstop();\n\n" + HeroLiftTrack(front, doorway));
                scripts.SetText(OtringalHotel.CorridorLiftActor, ScriptKind.Life, LiftLife(say, when, rideTo: 2, arrive: 1, needsRoom: false));
                scripts.SetText(OtringalHotel.CorridorLiftActor, ScriptKind.Track, LiftTrack);
            };
        });

        // ---- the lift car: the ride between the floors (2026-11-23, the user: "Let's add an actual scene for the lift that Twinsen can walk
        // inside, have the door close, we'll play some music for 5 seconds, then bing and the doors open again at the different floor") --
        // in through its open doors, the cut-scene's bars, Twinsen held facing them; they shut, the lift's tune five seconds (the floor's
        // music stopped as it loads: RACEMOD.CPP quiet_scene=), its bell, they open, out he walks -- to the floor LIFT_RIDE says (1 the first
        // floor, 2 the lobby; a game saved in the car, and loaded: the lobby)
        var liftSounds = HotelLiftSounds.Install(b.GameDirectory);
        b.Log.Add($"the hotel lift's tune SAMPLES.HQR {liftSounds.Tune}, its bell {liftSounds.Bell}");
        b.Edit(OtringalHotel.LiftCar, "the Imperial Hotel's lift car: in, the doors shut, its tune, its bell, out at the other floor", model =>
        {
            var outPoint = SceneOps.AddTrackPoint(model, new SceneTrackPoint(OtringalHotel.CarOut.X, OtringalHotel.FloorY, OtringalHotel.CarOut.Z));
            return scripts =>
            {
                scripts.SetText(0, ScriptKind.Track, $"label(0);\nstop();\n\nlabel({CarWalk});\nanim(1);\ngoto_point({outPoint});\n\nlabel({CarWalked});\nstop();\n");
                scripts.SetText(OtringalHotel.CarDoorsActor, ScriptKind.Life, $@"void comportement_0()
{{
    cinema_mode(1);
    set_dir_obj(0, NO_MOVE);
    anim_obj(0, 0);
    body({HotelProps.LiftInsideOpen});
    set_track(label_10);
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    if (11 == l_track())
    {{
        body({HotelProps.LiftInside});
        sample({liftSounds.Tune});
        set_track(label_12);
        set_comportement(comportement_2);
    }}
}}

void comportement_2()
{{
    if (13 == l_track())
    {{
        sample({liftSounds.Bell});
        set_track(label_14);
        set_comportement(comportement_3);
    }}
}}

void comportement_3()
{{
    if (15 == l_track())
    {{
        body({HotelProps.LiftInsideOpen});
        set_track_obj(0, label_{CarWalk});
        set_comportement(comportement_4);
    }}
}}

void comportement_4()
{{
    if ({CarWalked} == l_track_obj(0))
    {{
        if (1 == var_game({HotelLiftRide}))
        {{
            set_change_cube({OtringalHotel.CarToCorridor}, 1);
        }}
        else
        {{
            set_var_game({HotelLiftRide}, 2);
            set_change_cube({OtringalHotel.CarToLobby}, 1);
        }}
        set_comportement(comportement_5);
    }}
}}

void comportement_5()
{{
}}
");
                scripts.SetText(OtringalHotel.CarDoorsActor, ScriptKind.Track, $"label(0);\nstop();\n\nlabel(10);\nwait_nb_dizieme(9);\n\nlabel(11);\nstop();\n\n" +
                    $"label(12);\nwait_nb_dizieme({(int)Math.Round(HotelLiftSounds.TuneSeconds * 10)});\n\nlabel(13);\nstop();\n\nlabel(14);\nwait_nb_dizieme(6);\n\nlabel(15);\nstop();\n");
            };
        });

        // ---- the rooms: Action by the bed on the night his room is: asleep, the morning (race day), up, his word on the bed.
        // (In bed he takes no notice of the bricks, nor falls: the Classic Room's and the Junior Suite's beds are the game's own rooms' bricks,
        // solid in their whole box up to the canopy, and laid on the mattress he was pushed up out of them onto its top -- asleep in the air
        // above the bed, the user, 2026-11-25. The Junior Suite's way up was the gap between the bed and the coffee table, narrower than him:
        // stuck there, the same day; now off the bed's foot, in the open.)
        // (the Junior Suite's zone round its whole bed, wider than the Classic's: by its long side Twinsen stood outside it -- the user,
        // 2026-12-01, "bed trigger zone too small, only works from the end and not the side"; and the Classic Room's as wide, out to the back
        // wall, past the foot and toward the camera -- the user, 2026-12-19: "The trigger zone for Twinsen getting into the basic bed in the
        // Imperial hotel seems small")
        // (the Classic Room's way out of bed in front of its foot, z 3,950: at its foot, z 3,328, he stood up inside the pyjamas' chair, 2026-12-19)
        // (and the hotel's pyjamas on before bed -- HotelPyjamaVar: without them, his word, unless he is by the chair, whose Action is to put
        // them on; and no shadow of his in bed -- the user, 2026-12-19, of the suite: "twinsen slept on top of that duvet" -- the shadow laid
        // over the duvet)
        // (and a duvet on each bed -- Citadel/HouseDuvet.Hotel.cs, the user, 2026-12-16: "now we have the duvet looking good for Twinsen we
        // shoudl do the other variants". Made as the room opens, or on his night turned down for him (its variable 1). Action by the bed: he
        // walks round to its side, sits on its edge, swings his legs in and lies down drawing the duvet up over himself; in the morning he
        // throws it back, sits up, and out over the side the same way -- all of it seen, no dark but the night itself: the user, 2026-12-29,
        // "remove the black totally and fully animate everything". Citadel/HouseDuvet.GetIn.cs; RACEMOD.CPP pull= moves the duvet with his
        // hands, as at home. A build without it: laid in the bed asleep, as before)
        // (`near`, `foot`, `far`: the bed's zone in three, by the way he has to go to its side: straight there, round its foot, along it first;
        // HotelWays the points he goes by)
        foreach (var (scene, night, bed, side, near, foot, far, wake) in new[]
                 {
                     (OtringalHotel.Classic, NightClassic, (X: 1280, Y: 256 + 450, Z: 3328, Beta: 1024), (X: 2950, Z: 3950),
                         (X0: 512, X1: 2600, Z0: 3900, Z1: 4900), (X0: 2601, X1: 3400, Z0: 2451, Z1: 4900), ((int X0, int X1, int Z0, int Z1)?)(512, 3400, 1100, 2450), OtringalLine.WakeClassic),
                     (OtringalHotel.Junior, NightJunior, (X: 1280, Y: 256 + 450, Z: 2300, Beta: 1024), (X: 2800, Z: 3700),
                         (X0: 300, X1: 2600, Z0: 3000, Z1: 4000), (X0: 2601, X1: 3300, Z0: 500, Z1: 4000), null, OtringalLine.WakeJunior),
                     (OtringalHotel.Suite, NightSuite, (X: OtringalHotel.SuiteBed.X, Y: 256 + HotelProps.BedTop + 10, Z: OtringalHotel.SuiteBed.Z, Beta: 0), (X: OtringalHotel.SuiteBed.X, Z: OtringalHotel.SuiteBed.Z + 1900),
                         (X0: 9409, X1: 10100, Z0: 1000, Z1: 4700), (X0: 7489, X1: 9408, Z0: 3700, Z1: 4700), ((int X0, int X1, int Z0, int Z1)?)(6800, 7488, 1000, 4700), OtringalLine.WakeSuite),
                 })
            b.Edit(scene, "a room upstairs at the hotel: Action by its bed on his night there -- the hotel's pyjamas on first, asleep, the morning, his word on the bed, the pyjamas off before he goes", model =>
            {
                var bedPoint = SceneOps.AddTrackPoint(model, new SceneTrackPoint(bed.X, bed.Y, bed.Z));
                // (what the pyjamas are laid out on, with them on it: one body, so that neither is drawn over the other -- HotelProps.PyjamaArmchair,
                // PyjamaTable; the Classic Room's on their own, on the room's seat)
                var hotelEntity = HotelProps.Entity(b.Store.Directory);
                var (laid, inThem, folded, reach) = scene == OtringalHotel.Classic ? (HotelProps.FoldedNight, HotelProps.FoldedDay, HotelProps.FoldedNight, ChairReach)
                    : scene == OtringalHotel.Junior ? (HotelProps.PyjamaTable, HotelProps.SuitTable, HotelProps.PyjamaTable, TableReach)
                    : (HotelProps.Armchair, HotelProps.SuitArmchair, HotelProps.PyjamaArmchair, ArmchairReach);
                var chair = hotelEntity < 0 ? null : model.Actors.FirstOrDefault(a => a.Entity == hotelEntity && (a.Body & 0xFF) == laid);
                var clothesIndex = chair is null ? -1 : model.Actors.IndexOf(chair);
                Action<SceneScripts>? clothesLife = null;
                if (chair is not null)
                {
                    chair.Body = (chair.Body & ~0xFF) | folded;
                    GiveVoice(chair);
                    clothesLife = scripts =>
                    {
                        scripts.SetText(clothesIndex, ScriptKind.Life, HotelClothesLife(say, folded, inThem, reach, scene == OtringalHotel.Classic));
                        scripts.SetText(clothesIndex, ScriptKind.Track, "label(0);\nstop();\n");
                    };
                    model.Zones.Add(new SceneZoneModel { Type = 2, Num = PyjamaDoorZone, X0 = (scene == OtringalHotel.Junior ? 8 : 6) * 512, X1 = (scene == OtringalHotel.Junior ? 10 : 8) * 512, Y0 = 0, Y1 = 2500, Z0 = 5700, Z1 = 6140, Info = new int[8] });
                }
                else b.Log.Add($"the hotel's pyjamas left out of scene {scene}: nothing of the hotel's there to lay them on");
                var pyjamas = chair is not null;
                var duvetEntity = Citadel.HouseDuvet.HotelEntity(b.Store.Directory, scene == OtringalHotel.Suite);
                var duvet = duvetEntity >= 0;
                var duvetLife = duvet ? IslandBeatsA.Add(model, Citadel.HouseDuvet.HotelActor(duvetEntity, bed), "void comportement_0()\n{\n}\n") : null;
                var sidePoint = SceneOps.AddTrackPoint(model, new SceneTrackPoint(side.X, OtringalHotel.FloorY, side.Z));
                void BedZoneAt(int num, (int X0, int X1, int Z0, int Z1) at) => model.Zones.Add(new SceneZoneModel { Type = 2, Num = (short)num, X0 = at.X0, X1 = at.X1, Y0 = 0, Y1 = 2500, Z0 = at.Z0, Z1 = at.Z1, Info = new int[8] });
                BedZoneAt(1, near); BedZoneAt(HotelBedFoot, foot);
                if (far is { } along) BedZoneAt(HotelBedFar, along);
                var byBed = $"(1 == zone() || {HotelBedFoot} == zone() || {HotelBedFar} == zone())";
                var stand = Citadel.HouseDuvet.HotelStand(bed);
                int Point((int X, int Z) at) => SceneOps.AddTrackPoint(model, new SceneTrackPoint(at.X, OtringalHotel.FloorY, at.Z));
                var ways = HotelWays[scene];
                int farPoint = Point(ways.Far), footPoint = Point(ways.Foot), standPoint = Point((stand.X, stand.Z)), clearPoint = Point(ways.Clear);
                var suite = scene == OtringalHotel.Suite;
                return scripts =>
                {
                    duvetLife?.Invoke(scripts);
                    clothesLife?.Invoke(scripts);
                    // (the pyjamas on before bed: in bed only in them; without them, his word -- but not by the chair, where Action puts them on)
                    var wearing = pyjamas ? $" && 1 == var_game({HotelPyjamaVar})" : "";
                    var notYet = pyjamas ? $@"
        else if ({byBed} && {Driving} != comportement_hero() && {DayQualified} == var_game({OtringalDay}) && {night} == var_game({QNight}) && {reach} < distance({clothesIndex}))
        {{
            message_obj(0, {say(OtringalLine.PyjamasFirst)});
        }}" : "";
                    scripts.SetText(0, ScriptKind.Life, $@"void comportement_0()
{{{(duvet ? $@"
    // (the bed made; on his night, turned down for him)
    set_var_game({Citadel.HouseDuvet.HotelDuvetVar}, 0);
    if ({DayQualified} == var_game({OtringalDay}) && {night} == var_game({QNight}))
    {{
        set_var_game({Citadel.HouseDuvet.HotelDuvetVar}, 1);
    }}" : "")}
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    swif (1 == action())
    {{
        if ({byBed} && {Driving} != comportement_hero() && {DayQualified} == var_game({OtringalDay}) && {night} == var_game({QNight}){wearing})
        {{
            set_dir(NO_MOVE);
            cinema_mode(1);
            message_obj(0, {say(OtringalLine.TwinsenSleep)});{(duvet ? $@"
            comportement_hero(0);
            obj_col(0);
            if ({HotelBedFar} == zone())
            {{
                set_track(label_{FromFar});
            }}
            else if ({HotelBedFoot} == zone())
            {{
                set_track(label_{FromFoot_});
            }}
            else
            {{
                set_track(label_{ToBed});
            }}
            set_comportement(comportement_5);" : $@"
            shadow_obj(0, 0);
            brick_col(0);
            fallable(0);
            pos_point({bedPoint});
            beta({bed.Beta});
            anim({Asleep_});
            set_track(label_{Sleeping});
            set_comportement(comportement_2);")}
        }}{notYet}
    }}
}}

// (round to the bed's side: the last steps up to it with its bricks no wall to him)
void comportement_5()
{{
    if ({ToBed} == l_track())
    {{
        brick_col(0);
        fallable(0);
        set_comportement(comportement_6);
    }}
}}

// (stood facing it: in, and the duvet drawn up over him)
void comportement_6()
{{
    if ({AtBed_} == l_track())
    {{
        shadow_obj(0, 0);
        set_track(label_{IntoBed_});
        set_comportement(comportement_2);
    }}
}}

// (a moment in bed, then the night)
void comportement_2()
{{
    if ({NightFall} == l_track())
    {{
        fade_to_pal(3);
        set_comportement(comportement_4);
    }}
}}

void comportement_4()
{{
    if ({NightOver} == l_track())
    {{
        set_var_game({OtringalDay}, {DayRaceDay});
        fade_to_pal(0);
        set_track(label_{GettingUp});
        set_comportement(comportement_3);
    }}
}}

void comportement_3()
{{
    if ({RoomUp} == l_track())
    {{
        brick_col(1);
        obj_col(1);
        fallable(1);
        shadow_obj(0, 1);
        message_obj(0, {say(wake)});
        cinema_mode(0);
        set_dir(MOVE_MANUAL);
        set_comportement(comportement_1);
    }}
}}
");
                    // (with the duvet: round to its side and in, lying down drawing it up, then asleep; in the morning throwing it back as he
                    // sits up, then out over the side and a step clear of it)
                    var intoBed = duvet ? $"label({FromFar});\nanim(1);\ngoto_point({farPoint});\n\nlabel({FromFoot_});\nanim(1);\ngoto_point({footPoint});\n\n" +
                        $"label({ToBed});\nanim(1);\nwait_nb_dizieme(1);\ngoto_point({standPoint});\nanim(0);\npos_point({standPoint});\nangle({stand.Beta});\n\nlabel({AtBed_});\nstop();\n\n" +
                        $"label({IntoBed_});\nbeta({stand.Beta});\nanim({(suite ? Citadel.HouseDuvet.ClimbSuite : Citadel.HouseDuvet.ClimbHotel)});\nwait_anim();\npos_point({bedPoint});\nbeta({bed.Beta});\n" +
                        $"anim({Citadel.HouseDuvet.BedLieDown});\nwait_anim();\npos_point({bedPoint});\nanim({Asleep_});\n\n" : "";
                    var outOfBed = duvet ? $"anim({Citadel.HouseDuvet.BedSitUp});\nwait_anim();\nanim({(suite ? Citadel.HouseDuvet.LeaveSuite : Citadel.HouseDuvet.LeaveHotel)});\nwait_anim();\nanim(1);\ngoto_point({clearPoint});\n\nlabel({RoomUp});\n"
                        : $"anim({GetUp_});\nwait_anim();\n\nlabel({RoomUp});\npos_point({sidePoint});\n";
                    scripts.SetText(0, ScriptKind.Track, $"label(0);\nstop();\n\n{intoBed}label({Sleeping});\nwait_nb_dizieme(15);\n\nlabel({NightFall});\nwait_nb_dizieme({HotelNightDark});\n\nlabel({NightOver});\nstop();\n\nlabel({GettingUp});\n{outOfBed}anim(0);\nstop();\n");
                };
            });

        // ---- Rick's bar and the room behind its stage: the singer where the game's own scripts have her (the user, 2026-11-25: "The singer
        // in Otringal is only supposed to be either on the stage or in the backroom ... we should defer to the retail scripting and force
        // Twinsen to wait until she's back stage sat at her dressing table"). The game's stage turn (game variable 131: 0 the guitarist on,
        // 1 her going out, 2 her singing, 3 her coming off) is left alone. On the stage, talked to while Twinsen carries the letter or her
        // answer: not now, wait in the back (the user, 2026-11-23). Behind the stage (scene 134) she sits at her dressing table as the game's
        // actor 8 -- there when he comes in between her songs, or once she has come off the stage and sat down (her walking self, actor 11,
        // hands over to it at its track 53): Twinsen's hello there (the hero's script: var_cube(0) 1 near her) gets the letter taken and
        // her answer written, in place of her own word -- so nothing comes of it till she is sat at the table.
        // And their turns on the stage go on while Twinsen's in the bar (the user, 2026-12-01: "the singer and the guitar player should swap
        // places in turn" -- after a while there it "seemed broken"): the game moved its turn on only in the room behind the stage (scene
        // 134's scripts: his walk out, her walk back to her table), so watched from the bar whoever was on stayed on for good. Now each
        // plays a set of its own -- his guitar some 45 seconds, her four songs -- walks off at the back door (point 6), and the other
        // comes on from there (points 7, then 8 his, 5 hers): variable 131 kept as the game keeps it (0 him on, 1 her coming on, 2 her
        // singing, 3 her going off), so the back room and the barman's word on them (actor 29) go on as they did. Their own words when
        // Twinsen's near the stage are kept, on the stage only.
        if (b.Store.SceneExists(RickBar))
            b.Edit(RickBar, "Rick's bar: the singer and the guitarist take turns on the stage; the singer on the stage while Twinsen carries the gazogem seller's letter -- not now, wait in the back", model =>
            {
                if (model.Actors.Count <= Singer || model.Actors[Singer].Entity != SingerEntity || model.Actors[Guitarist].Entity != GuitaristEntity)
                    throw new NotTheGames("Rick's bar's singer (actor 28) and guitarist (actor 24)");
                // (and between the stage's way in and the back door, point 7 to point 6, neither collides with anything: the corridor's
                // clear -- Twinsen walks it end to end -- but the guitarist walking off stood at (16655, 8959) for good, headless,
                // 2026-12-02; on the stage they collide again)
                // (each turned on the spot to the stage's way in before walking off: a walk begun facing the room turned round as it went,
                // out into the room, and stood against the tables for good -- the guitarist at (16616, 10495), headless, 2026-12-02)
                int Facing((int X, int Z) from, int point) => RaceTrackMath.Turn(Math.Atan2(model.TrackPoints[point].X - from.X, model.TrackPoints[point].Z - from.Z));
                var hisOff = Facing((model.Actors[Guitarist].X, model.Actors[Guitarist].Z), 7);
                var herOff = Facing((model.TrackPoints[5].X, model.TrackPoints[5].Z), 7);
                return scripts =>
                {
                    var hisLife = scripts.GetText(Guitarist, ScriptKind.Life);
                    if (!hisLife.Contains("message(335);", StringComparison.Ordinal)) throw new NotTheGames("Rick's guitarist's script (his word, 335)");
                    var herLife = scripts.GetText(Singer, ScriptKind.Life);
                    if (!herLife.Contains("message(266);", StringComparison.Ordinal)) throw new NotTheGames("Rick's singer's script (her word, 266)");
                    scripts.SetText(Guitarist, ScriptKind.Life, GuitaristLife(say(OtringalLine.LokoHello), say(OtringalLine.LokoTune)));
                    scripts.SetText(Guitarist, ScriptKind.Track, GuitaristTrack(hisOff));
                    scripts.SetText(Singer, ScriptKind.Life, SingerLife());
                    scripts.SetText(Singer, ScriptKind.Track, SingerTrack(herOff));
                    var her = scripts.GetText(Singer, ScriptKind.Life);
                    scripts.SetText(Singer, ScriptKind.Life, AtStart(her, "comportement_2", $@"    swif (1 == action())
    {{
        if (2300 > distance(0) && {Driving} != comportement_hero() && {DayRaceDay} == var_game({OtringalDay}) && {CoilLetter} <= var_game({QCoil}) && {CoilBought} > var_game({QCoil}))
        {{
            message({say(OtringalLine.SingerOnStage)});
        }}
    }}
"));
                };
            });
        else b.Log.Add($"the singer's letter left out: no Rick's bar (scene {RickBar})");
        if (b.Store.SceneExists(SingerRoom))
            b.Edit(SingerRoom, "the singer's room behind Rick's stage: sat at her dressing table, she takes the gazogem seller's letter and writes back", model =>
            {
                return scripts =>
                {
                    var seated = scripts.GetText(SingerSeated, ScriptKind.Life);
                    scripts.SetText(SingerSeated, ScriptKind.Life, AtStart(seated, "comportement_1", $@"    if (1 == var_cube(0) && 2200 > distance(0) && {DayRaceDay} == var_game({OtringalDay}) && {CoilLetter} <= var_game({QCoil}) && {CoilBought} > var_game({QCoil}))
    {{
        if ({CoilLetter} == var_game({QCoil}))
        {{
            message_obj(0, {say(OtringalLine.TwinsenGiveLetter)});
            message({say(OtringalLine.SingerReply)});
            set_var_game({QCoil}, {CoilAnswer});
            set_var_game({LetterSlot}, {ReplyHeld});
            found_object({LetterSlot});
        }}
        else
        {{
            message({say(OtringalLine.SingerWaiting)});
        }}
        set_var_cube(0, 0);
    }}
"));

                    // (walking to her table or out to the stage, her walking self stops by Twinsen where he's in her way and waits, for good,
                    // till he is well off: stood at the table with the letter he waited for her and she for him, Action answered by nobody
                    // -- found by the full playthrough, 2026-12-24. Now she waits three seconds, then goes on past him)
                    var walking = scripts.GetText(SingerWalking, ScriptKind.Life);
                    var steps = scripts.GetText(SingerWalking, ScriptKind.Track);
                    foreach (var (waits, walks) in new[] { ("comportement_2", "comportement_1"), ("comportement_7", "comportement_6") })
                        walking = AtStart(walking, waits, $@"    if (22 == l_track())
    {{
        obj_col(0);
        restore_l_track();
        set_comportement({walks});
        return;
    }}
");
                    const string seat = "    swif (53 == l_track())\n    {\n", stage = "    swif (18 == l_track())\n    {\n", wait = "label(21);\nstop();\n";
                    foreach (var piece in new[] { seat, stage })
                        if (!walking.Contains(piece, StringComparison.Ordinal)) throw new NotTheGames("the walking singer's script behind the stage (tracks 18 and 53)");
                    if (!steps.Contains(wait, StringComparison.Ordinal)) throw new NotTheGames("the walking singer's track behind the stage (label 21)");
                    scripts.SetText(SingerWalking, ScriptKind.Life, walking
                        .Replace(seat, seat + "        obj_col(1);\n", StringComparison.Ordinal)
                        .Replace(stage, stage + "        obj_col(1);\n", StringComparison.Ordinal));
                    scripts.SetText(SingerWalking, ScriptKind.Track, steps.Replace(wait, "label(21);\nwait_nb_second(3);\n\nlabel(22);\nstop();\n", StringComparison.Ordinal));
                };
            });
        else b.Log.Add($"the singer's back room left out: no room behind the stage (scene {SingerRoom})");

        // Loko behind the stage too: the game guitarist's words there -- "You're on!" to the singer as he comes off (336), "Lousy audience.
        // They used to be so cool!..." talked to (337; retold by IslandRetell after the story) -- were still his, in his voice (the user,
        // 2026-12-11: "his voice and line still seem to be the original ... we should change the voice line and revoice with Loko's voice
        // from the video"). Loko's own now (voiced in his: NewLinesCommand's "Loko" lines)
        if (b.Store.SceneExists(SingerRoom))
            b.Edit(SingerRoom, "Loko in the room behind Rick's stage: his own words, not the game guitarist's", model =>
            {
                if (model.Actors.Count <= RoomGuitarist || model.Actors[RoomGuitarist].Entity != GuitaristEntity)
                    throw new NotTheGames($"the guitarist behind the stage (actor {RoomGuitarist}, entity {GuitaristEntity})");
                return scripts =>
                {
                    var life = scripts.GetText(RoomGuitarist, ScriptKind.Life);
                    if (!life.Contains("message(336);", StringComparison.Ordinal) || !life.Contains("message(337);", StringComparison.Ordinal))
                        throw new NotTheGames("the guitarist behind the stage's words (336, 337)");
                    scripts.SetText(RoomGuitarist, ScriptKind.Life, life
                        .Replace("message(336);", $"message({say(OtringalLine.LokoYoureOn)});", StringComparison.Ordinal)
                        .Replace("message(337);", $"message({say(OtringalLine.LokoBackRoom)});", StringComparison.Ordinal));
                };
            });

        // the dressing screen behind the stage: behind it a moment, and out of it in the first game's nurse's uniform (NurseVar) -- or, in it,
        // back in his own clothes. A helper of no body's (an invisible voice by the dressing tables) watches the zone behind it
        if (b.Store.SceneExists(SingerRoom))
            b.Edit(SingerRoom, "the dressing screen behind Rick's stage: behind it, and out in the first game's nurse's uniform (and back)", model =>
            {
                if (model.Zones.Any(z => z.Type == 2 && z.Num == NurseZone))
                    throw new NotTheGames($"the room behind the stage's zone {NurseZone} (taken)");
                model.Zones.Add(new SceneZoneModel { Type = 2, Num = NurseZone, X0 = BehindScreen.X0, X1 = BehindScreen.X1, Y0 = 1024, Y1 = 2800, Z0 = BehindScreen.Z0, Z1 = BehindScreen.Z1, Info = new int[8] });
                return IslandBeatsA.Add(model, RaceTrackScenes.InvisibleHelper(NurseHelperX, 1280, NurseHelperZ), $@"void comportement_0()
{{
    if (0 != var_cube({NurseSayCube}))
    {{
        if (1 == var_game({NurseVar}))
        {{
            message_obj(0, {say(OtringalLine.NurseOn)});
        }}
        else
        {{
            message_obj(0, {say(OtringalLine.NurseOff)});
        }}
        set_var_cube({NurseSayCube}, 0);
    }}
    if ({NurseZone} == zone_obj(0))
    {{
        if ({NurseChangeFrames} > var_cube({NurseBehindCube}))
        {{
            add_var_cube({NurseBehindCube}, 1);
        }}
    }}
    else
    {{
        if ({NurseChangeFrames} <= var_cube({NurseBehindCube}))
        {{
            if (1 == var_game({NurseVar}))
            {{
                set_var_game({NurseVar}, 0);
            }}
            else
            {{
                set_var_game({NurseVar}, 1);
            }}
            set_var_cube({NurseSayCube}, 1);
        }}
        set_var_cube({NurseBehindCube}, 0);
    }}
}}
");
            });
    }

    // The hotel's pyjamas folded in a room (HotelPyjamaVar; `reach` how near, `byCoffee` not from before the coffee machine beside them): Action by it and he is in them, his racing suit folded there in their place
    // and the room's way out shut; after the night (OtringalDay past DayQualified), Action there again and he is dressed, the way out open.
    // In them, his word as he comes to the door (zone PyjamaDoorZone), once a visit there. The key let go before the next change (the same
    // press would undo it)
    private static string HotelClothesLife(Func<OtringalLine, int> say, int folded, int suit, int reach, bool byCoffee) => $@"void comportement_0()
{{
    if (1 == var_game({HotelPyjamaVar}))
    {{
        body({suit});
        set_change_cube({OtringalHotel.RoomOutSwitch}, 0);
        set_comportement(comportement_2);
    }}
    else
    {{
        set_change_cube({OtringalHotel.RoomOutSwitch}, 1);
        set_comportement(comportement_1);
    }}
}}

// (the pyjamas on the chair: Action by it and he is in them)
void comportement_1()
{{
    if (0 == action())
    {{
        set_var_cube({ChairHeldCube}, 0);
    }}
    swif (1 == action())
    {{
        if ({reach} > distance(0){(byCoffee ? $" && {CoffeeZone} != zone_obj(0)" : "")} && {Driving} != comportement_hero() && 1 == var_game({HeroFreeVar}) && 0 == var_cube({ChairHeldCube}))
        {{
            set_var_game({HotelPyjamaVar}, 1);
            body({suit});
            set_change_cube({OtringalHotel.RoomOutSwitch}, 0);
            set_var_cube({ChairHeldCube}, 1);
            set_var_cube({DoorSaidCube}, 0);
            set_comportement(comportement_2);
        }}
    }}
}}

// (he in them, his racing suit on the chair: the way out shut, his word at it; after the night, Action by the chair and he is dressed)
void comportement_2()
{{
    if (0 == action())
    {{
        set_var_cube({ChairHeldCube}, 0);
    }}
    if ({PyjamaDoorZone} == zone_obj(0))
    {{
        if (0 == var_cube({DoorSaidCube}))
        {{
            set_var_cube({DoorSaidCube}, 1);
            message_obj(0, {say(OtringalLine.PyjamasOffFirst)});
        }}
    }}
    else
    {{
        set_var_cube({DoorSaidCube}, 0);
    }}
    swif (1 == action())
    {{
        if ({reach} > distance(0){(byCoffee ? $" && {CoffeeZone} != zone_obj(0)" : "")} && {Driving} != comportement_hero() && 1 == var_game({HeroFreeVar}) && 0 == var_cube({ChairHeldCube}) && {DayQualified} != var_game({OtringalDay}))
        {{
            set_var_game({HotelPyjamaVar}, 0);
            body({folded});
            set_change_cube({OtringalHotel.RoomOutSwitch}, 1);
            set_var_cube({ChairHeldCube}, 1);
            set_comportement(comportement_1);
        }}
    }}
}}
";

    // A lift's life: Action before it -- its doors open, Twinsen walks to them and is in (his comportement `hidden`: out of sight), the doors
    // shut, eight seconds, LIFT_RIDE `rideTo` and the zone round him on (the other floor); come up or down to it (LIFT_RIDE `arrive`): open, a
    // moment, shut, Twinsen free. The lobby's only with a room booked tonight.
    // A floor's lift: Action before it -- the doors open, Twinsen walks into them and so into the lift car (LIFT_RIDE the floor he's going
    // to); come back from the car -- the doors open, he walks out of them, they shut behind him
    // (not from the lobby's coffee machine beside it: Action there is the coffee's -- RaceTrackStory.CoffeeStops)
    private static string LiftLife(Func<OtringalLine, int> say, string when, int rideTo, int arrive, bool needsRoom) => $@"void comportement_0()
{{
    if ({arrive} == var_game({HotelLiftRide}))
    {{
        cinema_mode(1);
        set_dir_obj(0, NO_MOVE);
        body({HotelProps.LiftOpen});
        set_track_obj(0, label_{FromLift});
        set_track(label_20);
        set_comportement(comportement_4);
    }}
    else
    {{
        set_comportement(comportement_1);
    }}
}}

void comportement_1()
{{
    swif (1 == action())
    {{
        if (1300 > distance(0) && {Driving} != comportement_hero(){(needsRoom ? $" && {CoffeeZone} != zone_obj(0)" : "")})
        {{
{(needsRoom ? $@"            if ({when} && {DayQualified} == var_game({OtringalDay}) && {NightClassic} <= var_game({QNight}))
            {{
{RideIn}            }}
            else
            {{
                message_obj(0, {say(OtringalLine.TwinsenNoKey)});
            }}
" : RideIn)}        }}
    }}
}}

void comportement_2()
{{
    if ({AtLift} == l_track_obj(0))
    {{
        set_var_game({HotelLiftRide}, {rideTo});
        set_change_cube({OtringalHotel.LiftSwitch}, 1);
        set_comportement(comportement_5);
    }}
}}

void comportement_3()
{{
}}

void comportement_4()
{{
    if (21 == l_track())
    {{
        body({HotelProps.LiftFront});
        cinema_mode(0);
        set_dir_obj(0, MOVE_MANUAL);
        set_var_game({HotelLiftRide}, 0);
        set_comportement(comportement_1);
    }}
}}

void comportement_5()
{{
}}
";
    // (into the lift: the cut-scene's bars, Twinsen held, the doors open, his walk to them)
    private static readonly string RideIn = $@"                cinema_mode(1);
                set_dir_obj(0, NO_MOVE);
                body({HotelProps.LiftOpen});
                set_track_obj(0, label_{ToLift});
                set_comportement(comportement_2);
";
    private const string LiftTrack = "label(0);\nstop();\n\nlabel(20);\nwait_nb_dizieme(20);\n\nlabel(21);\nstop();\n";
    // (the hero's walk into a floor's lift -- up to its doors, through them -- and out of it, from its doorway to before it, turned to the room)
    private static string HeroLiftTrack(int front, int doorway) =>
        $"label({ToLift});\nanim(1);\ngoto_point({front});\ngoto_point({doorway});\n\nlabel({AtLift});\nstop();\n\n" +
        $"label({FromLift});\nanim(1);\ngoto_point({front});\nanim(0);\nbeta(1024);\n\nlabel({OutOfLift});\nstop();\n";

    // ---- Rick's stage: the guitarist's and the singer's turns (OtringalNight, the bar's edit) -----------------------------------------------
    // (each: 0 in by the game's turn or hidden behind the back door; 3 on the stage -- his hello (Loko's, in place of the game's 335) and her 266, as Twinsen
    // comes near the stage, his turn to Twinsen and back when he's hit or spoken to; 6 walking off, 7 walking on, 8 called on by the
    // other's going off, 9 behind the door. A set's end is its track's label 40, the back door 41; on, its label 10)
    private static string GuitaristLife(int hello, int tune) => $@"void comportement_0()
{{
    if (1 == var_game({StageTurn}) || 2 == var_game({StageTurn}))
    {{
        no_body();
        pos_point(6);
        set_comportement(comportement_9);
    }}
    else
    {{
        set_var_game({StageTurn}, 0);
        set_track(label_10);
        set_comportement(comportement_3);
    }}
}}

void comportement_3()
{{
    swif (1 == action())
    {{
        if (2300 > distance(0) && {Driving} != comportement_hero())
        {{
            message({tune});
        }}
    }}
    swif (3000 > cone_view(0) && 4 == zone_obj(0))
    {{
        message({hello});
        set_dir(MOVE_FOLLOW, 0);
        set_track(label_22);
    }}
    if (20 > l_track() && 0 == hit_by())
    {{
        set_dir(MOVE_FOLLOW, 0);
        set_track(label_20);
    }}
    if (21 == l_track())
    {{
        set_dir(NO_MOVE);
        set_track(label_30);
    }}
    if (40 == l_track())
    {{
        brick_col(0);
        obj_col(0);
        set_comportement(comportement_6);
    }}
}}

void comportement_6()
{{
    if (41 == l_track())
    {{
        no_body();
        set_var_game({StageTurn}, 1);
        set_comportement_obj({Singer}, comportement_8);
        set_comportement(comportement_9);
    }}
}}

void comportement_7()
{{
    if (10 == l_track())
    {{
        brick_col(1);
        obj_col(1);
        set_var_game({StageTurn}, 0);
        set_comportement(comportement_3);
    }}
}}

void comportement_8()
{{
    brick_col(0);
    obj_col(0);
    body(0);
    pos_point(6);
    beta(0);
    set_track(label_5);
    set_comportement(comportement_7);
}}

void comportement_9()
{{
}}
";

    // (his set: his tune's start, playing, a flourish, playing, a flourish, playing -- some 45 seconds; label 10 all through it, as the
    // barman's word on him waits for)
    private static string GuitaristTrack(int off) => $@"label(5);
anim(1);
goto_point(7);

label(6);
anim(1);
goto_point(8);

label(10);
anim(0);
angle(500);
anim(211);
wait_anim();
anim(131);
wait_nb_second(14);
anim(276);
wait_anim();
anim(131);
wait_nb_second(14);
anim(276);
wait_anim();
anim(131);
wait_nb_second(12);

label(40);
anim(0);
angle({off});
anim(1);
goto_point(7);
goto_point(6);

label(41);
stop();

label(20);
wait_anim();

label(22);
anim(564);
wait_anim();

label(21);
stop();

label(30);
anim(0);
angle(500);
goto(label_10);
";

    private static string SingerLife() => $@"void comportement_0()
{{
    if (1 == var_game({StageTurn}) || 2 == var_game({StageTurn}))
    {{
        set_var_game({StageTurn}, 2);
        set_track(label_10);
        set_comportement(comportement_2);
    }}
    else
    {{
        no_body();
        pos_point(6);
        set_comportement(comportement_9);
    }}
}}

void comportement_2()
{{
    swif (3000 > cone_view(0) && 4 == zone_obj(0))
    {{
        message(266);
    }}
    if (40 == l_track())
    {{
        brick_col(0);
        obj_col(0);
        set_comportement(comportement_6);
    }}
}}

void comportement_6()
{{
    if (41 == l_track())
    {{
        no_body();
        set_var_game({StageTurn}, 3);
        set_comportement_obj({Guitarist}, comportement_8);
        set_comportement(comportement_9);
    }}
}}

void comportement_7()
{{
    if (10 == l_track())
    {{
        brick_col(1);
        obj_col(1);
        set_var_game({StageTurn}, 2);
        set_comportement(comportement_2);
    }}
}}

void comportement_8()
{{
    brick_col(0);
    obj_col(0);
    body(0);
    pos_point(6);
    beta(0);
    set_track(label_5);
    set_comportement(comportement_7);
}}

void comportement_9()
{{
}}
";

    // (her set: four songs, turned to one side of the room and the other between them, back to her place -- point 5 -- before each, as
    // the game's loop had her: her song's own steps carry her about the stage)
    private static string SingerTrack(int off) => $@"label(5);
anim(1);
goto_point(7);

label(10);
anim(145);
goto_point(5);

label(11);
anim(0);
angle(1024);

label(12);
anim(159);
wait_anim();

label(13);
anim(145);
goto_point(5);

label(14);
anim(0);
angle(0);

label(15);
anim(159);
wait_anim();

label(16);
anim(145);
goto_point(5);

label(17);
anim(0);
angle(1024);

label(18);
anim(159);
wait_anim();

label(19);
anim(145);
goto_point(5);

label(20);
anim(0);
angle(0);

label(21);
anim(159);
wait_anim();

label(22);
anim(145);
goto_point(5);

label(40);
anim(0);
angle({off});
anim(145);
goto_point(7);
goto_point(6);

label(41);
stop();
";
}

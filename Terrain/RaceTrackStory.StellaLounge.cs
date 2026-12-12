using LBAAssembler.Scenes;
using LBAAssembler.LbaScript;

namespace LBAAssembler.Terrain;

// Stella Entities' lounge (the user, 2026-11-13): "Let's add some booths around the edge of the room, and some cocktail waitresses";
// "chairs that Twinsen can actually sit on ... Twinsen already has a sitting animation that we can reuse. If Twinsen is sat down a girl comes
// over to him and starts talking to him, and asks him if he wants a private show"; "make this super expensive ... 250 zilitos and add in a
// currency change machine where the player gets ... 2 kashes into 1 zilito"; "the curtained booths in a back area that a dancer can lead him
// off into".
//   - the booths (CitadelProps.ClubBooth at BoothAngles): Action in front of one (its zone) sits Twinsen on its seat (his sitting animation,
//     CitadelSpanking.TwinsenSit, as at the Tralu's bar); Action again stands him up in front of it;
//   - sat a while, a hostess walks over from beside the catwalk round the hall (never across the catwalk) and asks -- the two take turns,
//     the rabbibunny first: a private show, 250 zlitos?; the Grobo: a lap dance, 50 zlitos? (StellaStaff, the user, 2026-11-13). Yes and he
//     has them: paid, "Follow me", into the private room (StellaRooms.Private); not enough: the change machine by the bar; no: she goes
//     back, and the other comes later if he stays;
//   - the private room: Twinsen on the sofa, the one he paid dancing before him (the rabbibunny in a thong, or the stage's Grobo), some
//     seconds of her dance, her thanks, back out into the hall (who: SeatVar 3 or 4, set as he pays);
//   - two waitresses walk round the hall between the booths and the bar, trays of cocktails in hand (the rabbibunny again);
//   - the change machine against the wall by the bar's end: Action -- change the kashes for zlitos? -- ExchangeVar (RACEMOD.CPP exchange=:
//     two kashes a zlito). The hall's and the private room's money is zlitos (zlitos_scene=), what the scripts count and pay and the counter shows.
internal static partial class RaceTrackStory
{
    // (256: past the game's 256 -- 196 until 2026-11-16, the postcards' EggCards too: the engine took any of them for an exchange, its
    // money changed and the count wiped, whenever a postcard was found with the story's race file loaded)
    internal const int ExchangeVar = 256;
    // (seated in a booth: 1; the engine makes it 2 at a key -- RACEMOD.CPP seat_var= -- and he gets up)
    // (247 since 2026-11-14: 210 was the Dark Monk statuette's EggStatuette as well)
    // (258: past the game's 256 -- 247 until 2026-11-16, the Polar dream's EggSendell too)
    internal const int SeatVar = 258;
    // (seated: the scene variable SeatCube 1, 2 once a key gets him up -- RACEMOD.CPP seat_cube=; SeatVar keeps who he paid. 2026-11-16:
    // the seat was SeatVar too, and SeatVar is the Polar dream's EggSendell -- the engine turned her 1 to 2 at the first key; no game
    // variable is free, every one is some script's)
    internal const int SeatCube = 79;
    // (the dance's music: Rick's bar's lounge saxophone, the game's track 23 -- the hall plays it too -- while she dances, then the private
    // room's own, 17, back after her thanks: the user, 2026-12-01, "a short soundtrack for the lap dance")
    private const int DanceMusic = 23, RoomMusic = 17;
    private const int StewardessScene = 41, StewardessActor = 6;
    private const int BoothZone0 = 80, SitLabel = 100, StandLabel = 120, HostGo = 200, HostAt = 210, HostBack = 220, HostHome = 230;
    // (paid: she leads him from his booth round the hall to the private rooms' doorway, CitadelProps.PrivateAt -- her HostLead + k, his
    // FollowHall + k, a moment behind her -- its bouncer stepping aside, and the doorway's zone on: in. The user, 2026-11-17: "Let's have the
    // entrance to the private show area to the left of the bar here guarded by a bouncer who only moves aside when Twinsen is following one
    // of the private dancers, we should script this". Following, BouncerTold: cell variables)
    private const int HostLead = 240, FollowHall = 140, Following = 66, BouncerTold = 67, BouncerPost = 0, BouncerAside = 1;
    private const int SeatBooth = 60, SeatWait = 61, Offered = 62, LaterRounds = 63, ShowFrames = 0, ShowRounds = 1;
    // (her show: five rounds of 200 frames, about 17 seconds -- the whole of her dance once, StellaStaff.LapRoutine, since its hip circles,
    // her look back over her shoulder and her bend, 2026-12-03; four rounds before, which cut it short of its shimmy)
    private const int ShowLastRound = 4;
    // (turned down -- or too dear -- she comes again only after LaterAfter rounds of 250 frames more, if he's still sat there)
    private const int LaterAfter = 4;
    private const int ShowPrice = 250, LapPrice = 50, ShowWait = 200, ReturnSwitch = 7;
    // (who comes next to his booth: 0 the rabbibunny, 1 the Grobo; who he paid, SeatVar: 3 the rabbibunny, 4 the Grobo; in the private room,
    // who dances: 1 the Grobo)
    private const int NextHost = 64, PaidBunny = 3, PaidGrobo = 4, ShowWho = 2;
    // (sitting armed once Action has been let go: stood up by Action in front of the booth, still in its zone, the same press sat him down
    // again -- the user, 2026-11-17, "Twinsen is being prevented from standing up again")
    private const int SitArmed = 65;
    // (the private room's: the scene variable the engine's view from Twinsen's eyes watches (RACEMOD.CPP pov=: StellaPovLine), the dancers'
    // armour it knows them by, his eyes' height sitting; the tracks' labels; the chair's seat)
    private const int PovVar = 5, PovArmour = 117, PovEye = 1150, LeadOn = 10, LeadAside = 11, ShowOn = 12, ShowDancing = 13, FollowOn = 20, Seated = 21, ChairSeat = 0;
    // (the private booths, StellaEntities.WingRooms: the bunny's the one nearest the door, the Grobo's the next; Twinsen waits by its mouth
    // this many tenths of a second while she goes in)
    private const int BunnyBooth = 0, GroboBooth = 1, HeroWaits = 12;
    // (and, led from his booth round the hall to the private rooms -- Following -- Twinsen through the people and props about him, and they
    // through him: RACEMOD.CPP led_walk=. The user, 2026-12-11: "When Twinsen is walking into the back area after paying for a private show we
    // need to make sure he isn't getting stuck on any NPCs, either the other girl or the bouncer, or any of the tables, this needs testing from
    // all locations")
    internal static string StellaPovLine => $"pov={StellaRooms.Private} {PovVar} 1 {PovEye} {PovArmour}\nled_walk={StellaEntities.Scene} {Following} 1\n";
    // (into the private room: a door zone over each booth's seat, off till the hostess's "Follow me" -- change_cube takes scenes up to 255)
    private const int PrivateSwitch = 8;
    // (the hostesses' home just before the bar's near end, BarFrom: by the catwalk's foot the bar is there now; walking round with the angle
    // going down, they reach every booth without passing it. And the way back from the private room in front of the booths, PrivateBack)
    // (the walkers' circle: between the tables' edge, 11.5 out and 1.5 across, and the bar stools at 14.2 -- 13.3 brushed the tables)
    // (the hostesses' homes clear of the private doorway, 177, and the office's door, 187 -- still past the last booth, 155)
    private const float LoungePath = 13.6f, HostHomeAngle = 168, GroboHomeAngle = 162, HostHomeCells = 15.5f, FrontCells = 15.9f;
    // (back out of the private rooms: before their doorway; the bouncer at his post in it, and aside)
    internal const float PrivateBack = Citadel.CitadelProps.PrivateAt, PrivateBackCells = 16.0f, BouncerCells = 17.4f;
    // (aside: a step out into the hall and round to the doorway's south side, away from the way in -- the user, 2026-11-21: "Twinsen stuck
    // by what appears the bodyguard during the cut scene to go into the backroom with the grobo stripper". He went along the wall to 6
    // degrees north of the doorway, met its jamb halfway and stood at its corner, 420 off the way in: Twinsen held by his side, the Grobo
    // behind Twinsen. Now: out to AsideCells, well clear of the jambs (a step out less than goto_point's reach was taken as there already,
    // and he went straight for his place and met the south jamb), then 5 degrees south -- 750 off the way in, 830 off the office door's)
    private const float AsideCells = 15.8f, AsideAngle = Citadel.CitadelProps.PrivateAt + 5;

    private static void StellaLounge(IslandBeatsA b, Func<MoonLine, int> say)
    {
        if (!b.Store.SceneExists(StellaEntities.Scene) || !b.Store.SceneExists(StellaRooms.Private)) { b.Log.Add("Stella Entities' lounge left out: no hall or no private room"); return; }
        var stewardess = Copy(b.Originals, StewardessScene, StewardessActor);
        var bouncer = CopyOf(b.Originals, RickBar, BouncerEntity);
        if (stewardess is null || bouncer is null) { b.Log.Add("Stella Entities' lounge left out: no stewardess (scene 41's actor 6) or no bouncer to copy"); return; }
        var angles = Citadel.CitadelProps.BoothAngles;
        b.Edit(StellaEntities.Scene, "Stella Entities' lounge: booths to sit in, the hostess's private show, the waitresses, the change machine", model =>
        {
            var adds = new List<Action<SceneScripts>>();
            int Point(float degrees, float cells, int y)
            {
                var (x, z) = StellaEntities.At(degrees, cells);
                return SceneOps.AddTrackPoint(model, new SceneTrackPoint(x, y, z));
            }
            // (round the hall, the angle going down -- the catwalk at 270 never crossed)
            List<int> Round(float from, float to)
            {
                var pts = new List<int>();
                for (var a = from; a > to; a -= 15) pts.Add(Point(a, LoungePath, StellaEntities.FloorY));
                pts.Add(Point(to, LoungePath, StellaEntities.FloorY));
                return pts;
            }
            // the benches, their zones, the seats and the places in front of them
            var seats = new List<int>(); var fronts = new List<int>(); var faces = new List<int>();
            for (var k = 0; k < angles.Length; k++)
            {
                var (bx, bz) = StellaEntities.At(angles[k], Citadel.CitadelProps.BoothCells);
                var bench = Citadel.CitadelProps.Actor(Citadel.CitadelProps.BoothBody(k), bx, StellaEntities.FloorY, bz, StellaEntities.FacingMiddle(bx, bz));
                bench.Armor = WalkOverArmour;
                SceneOps.AddActor(model, bench);
                seats.Add(Point(angles[k], Citadel.CitadelProps.SeatCells, StellaEntities.FloorY + Citadel.CitadelProps.BoothSeat));
                fronts.Add(Point(angles[k], FrontCells, StellaEntities.FloorY));
                faces.Add(StellaEntities.FacingMiddle(bx, bz));
                var (zx, zz) = StellaEntities.At(angles[k], 16.0f);
                model.Zones.Add(new SceneZoneModel { Type = 2, Num = BoothZone0 + k, X0 = zx - 400, X1 = zx + 400, Z0 = zz - 400, Z1 = zz + 400, Y0 = StellaEntities.FloorY - 100, Y1 = StellaEntities.FloorY + 1500, Info = new int[8] });
            }
            // the private rooms' doorway: its zone, on only while Twinsen follows the one he paid; the way from each booth to it, round the hall
            // the angle going up (the hostesses' own way back home, on past their homes); the bouncer in it
            var (dx, dz) = StellaEntities.At(Citadel.CitadelProps.PrivateAt, 18.1f);
            model.Zones.Add(new SceneZoneModel { Type = 0, Num = StellaRooms.Private, X0 = dx - 450, X1 = dx + 450, Z0 = dz - 450, Z1 = dz + 450, Y0 = StellaEntities.FloorY - 100, Y1 = StellaEntities.FloorY + 1800,
                Info = new[] { StellaRooms.InFromHallX - 200, 256 - 100, StellaRooms.WingDoorZ - 600, 0, PrivateSwitch, 0, 0, 0 } }); // (where he lands: this plus where he stood in the zone, 0 to 900 -- east of the corridor's way back out, north of its end)
            var doorNear = Point(Citadel.CitadelProps.PrivateAt, 16.3f, StellaEntities.FloorY);
            var doorIn = Point(Citadel.CitadelProps.PrivateAt, 18.3f, StellaEntities.FloorY);
            // (out of sight once through the doorway: under the floor, as the race's actors put away -- back at home as the hall next loads)
            var gone = Point(Citadel.CitadelProps.PrivateAt, 15f, -6000);
            List<int> Lead(int k, float homeAngle)
            {
                var to = angles[k] < homeAngle ? angles[k] : angles[k] - 360;
                var back = Round(homeAngle, to);
                back.Reverse();
                return back;
            }
            var guard = bouncer.Clone();
            var (gx, gz) = StellaEntities.At(Citadel.CitadelProps.PrivateAt, BouncerCells);
            (guard.X, guard.Y, guard.Z) = (gx, StellaEntities.FloorY, gz);
            guard.Beta = StellaEntities.FacingMiddle(gx, gz);
            guard.Move = 3;
            var guardIndex = model.Actors.Count;
            var asideStep = Point(Citadel.CitadelProps.PrivateAt, AsideCells, StellaEntities.FloorY);
            var aside = Point(AsideAngle, AsideCells, StellaEntities.FloorY);
            adds.Add(IslandBeatsA.Add(model, guard, $@"void comportement_0()
{{
    if (1 == var_cube({Following}))
    {{
        set_track(label_{BouncerAside});
        set_comportement(comportement_1);
    }}
    else if (1300 > distance(0) && 0 == var_cube({BouncerTold}) && {Driving} != comportement_hero())
    {{
        set_var_cube({BouncerTold}, 1);
        message_obj({guardIndex}, {say(MoonLine.ClubPrivateOnly)});
    }}
    else if (2600 < distance(0))
    {{
        set_var_cube({BouncerTold}, 0);
    }}
}}

void comportement_1()
{{
}}
"));
            var guardTrack = $"label({BouncerPost});\nanim(0);\nstop();\n\nlabel({BouncerAside});\nanim(1);\ngoto_point({asideStep});\ngoto_point({aside});\nanim(0);\nbeta({(guard.Beta + 1024) & 4095});\nstop();\n";
            // the hostesses (StellaStaff: the rabbibunny, the Grobo): home beside the catwalk's foot; each one's way to each booth and back
            var (hx, hz) = StellaEntities.At(HostHomeAngle, HostHomeCells);
            (int Index, string Track) Hostess(float homeAngle, int body, int stand, int walk)
            {
                var host = stewardess.Clone();
                var (x, z) = StellaEntities.At(homeAngle, HostHomeCells);
                (host.X, host.Y, host.Z) = (x, StellaEntities.FloorY, z);
                host.Beta = StellaEntities.FacingMiddle(x, z);
                host.Entity = StellaStaff.Entity; host.Body = body; host.Anim = stand;
                host.Move = 3; host.Flags &= ~1u;
                // (walked through, as the footprints are: Twinsen, following the one he paid 1.5 s behind, walks faster than the Grobo,
                // caught her up by the doorway and stood in her box -- neither could move, the user's "stuck ... during the cut scene to go
                // into the backroom with the grobo stripper", 2026-11-21)
                host.Armor = WalkOverArmour;
                var index = model.Actors.Count;
                adds.Add(IslandBeatsA.Add(model, host, "void comportement_0()\n{\n}\n"));
                var homePoint = Point(homeAngle, HostHomeCells, StellaEntities.FloorY);
                var track = new System.Text.StringBuilder($"label(0);\nanim({stand});\nstop();\n\nlabel({HostHome});\nanim({stand});\nstop();\n");
                for (var k = 0; k < angles.Length; k++)
                {
                    var to = angles[k] < homeAngle ? angles[k] : angles[k] - 360;
                    var way = Round(homeAngle, to);
                    track.Append($"\nlabel({HostGo + k});\nanim({walk});\n{string.Concat(way.Select(p => $"goto_point({p});\n"))}goto_point({fronts[k]});\nanim({stand});\nbeta({(faces[k] + 2048) & 4095});\n\nlabel({HostAt + k});\nstop();\n");
                    track.Append($"\nlabel({HostBack + k});\nanim({walk});\n{string.Concat(Enumerable.Reverse(way).Select(p => $"goto_point({p});\n"))}goto_point({homePoint});\nanim({stand});\nbeta({host.Beta});\nstop();\n");
                    // (paid: on past home to the private rooms' doorway, Twinsen behind her, and through it)
                    track.Append($"\nlabel({HostLead + k});\nanim({walk});\n{string.Concat(Lead(k, homeAngle).Select(p => $"goto_point({p});\n"))}goto_point({doorNear});\ngoto_point({doorIn});\npos_point({gone});\nanim({stand});\nstop();\n");
                }
                return (index, track.ToString());
            }
            var (hostIndex, hostTrack) = Hostess(HostHomeAngle, StellaStaff.Bunny, StellaStaff.BunnyStand, StellaStaff.BunnyWalk);
            var (groboIndex, groboTrack) = Hostess(GroboHomeAngle, StellaStaff.GroboHost, StellaStaff.GroboStand, StellaStaff.GroboWalk);
            // two waitresses, back and forth round the hall between the booths and the bar
            var waits = new List<(int Index, string Track)>();
            // (the first one's round clear of the bar, 200-260 since it moved there: from 245 she walked into its stools and stuck at its
            // end -- the user, 2026-11-17, "This waitress is getting stuck on the bar, we should check our actors scripts to prevent this")
            foreach (var (from, to) in new[] { (190f, 130f), (95f, -35f) })
            {
                var w = stewardess.Clone();
                var (wx, wz) = StellaEntities.At(from, LoungePath);
                (w.X, w.Y, w.Z) = (wx, StellaEntities.FloorY, wz);
                w.Entity = StellaStaff.Entity; w.Body = StellaStaff.BunnyTray; w.Anim = StellaStaff.TrayStand;
                w.Move = 3; w.Flags &= ~1u;
                var wi = model.Actors.Count;
                adds.Add(IslandBeatsA.Add(model, w, "void comportement_0()\n{\n}\n"));
                var way = Round(from, to);
                int walk = StellaStaff.TrayWalk, stand = StellaStaff.TrayStand;
                waits.Add((wi, $"label(0);\nanim({walk});\n{string.Concat(way.Select(p => $"goto_point({p});\n"))}anim({stand});\nwait_nb_dizieme(40);\nanim({walk});\n" +
                               $"{string.Concat(Enumerable.Reverse(way).Select(p => $"goto_point({p});\n"))}anim({stand});\nwait_nb_dizieme(40);\ngoto(label_0);\n"));
            }
            // the twinkling stars on the night sky, each its own beat, bright and dim (the user, 2026-11-13: "let's have some of the stars
            // twinkling emitting light around the room")
            var stars = new List<(int Index, string Track)>();
            var twinkle = new Random(11);
            for (var a = Citadel.CitadelProps.ClubWallFrom + 9; a < Citadel.CitadelProps.ClubWallTo - 5; a += 13)
            {
                if (a > Citadel.CitadelProps.BackstageAt - 20 && a < Citadel.CitadelProps.BackstageAt + 20) continue;   // (not over the club's name)
                var (sx, sz) = StellaEntities.At(a, Citadel.CitadelProps.ClubWallRadius / 512f - 0.12f);
                var y = StellaEntities.FloorY + 1700 + twinkle.Next(1600);
                var star = Citadel.CitadelProps.Actor(Citadel.CitadelProps.ClubStar, sx, y, sz, StellaEntities.FacingMiddle(sx, sz));
                star.Armor = WalkOverArmour;
                star.Move = 3;   // (its track: the twinkle)
                var si = model.Actors.Count;
                adds.Add(IslandBeatsA.Add(model, star, "void comportement_0()\n{\n}\n"));
                // (slow: bright 1.2-2.7 s, dim 0.8-1.7 s -- the user, 2026-11-14: "we need to slow the flashing down"; it was 0.3-1.0 and 0.2-0.6)
                int on = 12 + twinkle.Next(16), off = 8 + twinkle.Next(10);
                stars.Add((si, $"label(0);\nbody({Citadel.CitadelProps.ClubStar});\nwait_nb_dizieme({on});\nbody({Citadel.CitadelProps.ClubStarDim});\nwait_nb_dizieme({off});\ngoto(label_0);\n"));
            }
            // the change machine
            var (mx, mz) = StellaEntities.At(Citadel.CitadelProps.MachineAngle, Citadel.CitadelProps.MachineCells);
            var machine = Citadel.CitadelProps.Actor(Citadel.CitadelProps.ChangeMachine, mx, StellaEntities.FloorY, mz, StellaEntities.FacingMiddle(mx, mz));
            var machineIndex = model.Actors.Count;
            adds.Add(IslandBeatsA.Add(model, machine, $@"void comportement_0()
{{
    swif (1 == action())
    {{
        if (1100 > distance(0) && {Driving} != comportement_hero())
        {{
            add_choice({say(MoonLine.ClubMachineYes)});
            add_choice({say(MoonLine.ClubMachineNo)});
            ask_choice_obj({machineIndex}, {say(MoonLine.ClubMachineAsk)});
            if ({say(MoonLine.ClubMachineYes)} == choice())
            {{
                set_var_game({ExchangeVar}, 1);
                message_obj({machineIndex}, {say(MoonLine.ClubMachineDone)});
            }}
        }}
    }}
}}
"));
            // the lounge's keeper: sitting down and standing up, the hostess's offer
            string ForBooth(Func<int, string> body) => string.Concat(Enumerable.Range(0, angles.Length).Select(k => $"        if ({k} == var_cube({SeatBooth}))\n        {{\n{body(k)}        }}\n"));
            string sit = string.Concat(Enumerable.Range(0, angles.Length).Select(k => $@"            if ({BoothZone0 + k} == zone_obj(0))
            {{
                comportement_hero(0);
                set_var_cube({SeatCube}, 1);
                set_dir_obj(0, NO_MOVE);
                set_track_obj(0, label_{SitLabel + k});
                set_var_cube({SeatBooth}, {k});
                set_var_cube({SeatWait}, 0);
                set_var_cube({Offered}, 0);
                set_var_cube({LaterRounds}, 0);
                set_comportement(comportement_2);
            }}
"));
            var keeper = RaceTrackScenes.InvisibleHelper(hx, StellaEntities.FloorY, hz);
            adds.Add(IslandBeatsA.Add(model, keeper, $@"void comportement_0()
{{
    set_var_game({SeatVar}, 0);
    set_change_cube({PrivateSwitch}, 0);
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    if (0 == action())
    {{
        set_var_cube({SitArmed}, 1);
    }}
    swif (1 == action())
    {{
        if ({Driving} != comportement_hero() && 1 == var_cube({SitArmed}))
        {{
{sit}        }}
    }}
}}

void comportement_2()
{{
    if (250 > var_cube({SeatWait}))
    {{
        add_var_cube({SeatWait}, 1);
    }}
    if (2 == var_cube({SeatCube}))
    {{
{ForBooth(k => $"            set_track_obj(0, label_{StandLabel + k});\n")}        set_dir_obj(0, MOVE_MANUAL);
        set_var_cube({SeatCube}, 0);
        set_var_cube({SitArmed}, 0);
        set_comportement(comportement_1);
    }}
    if (2 == var_cube({Offered}) && 249 < var_cube({SeatWait}))
    {{
        set_var_cube({SeatWait}, 0);
        add_var_cube({LaterRounds}, 1);
        if ({LaterAfter} < var_cube({LaterRounds}))
        {{
            set_var_cube({Offered}, 0);
        }}
    }}
    if (0 == var_cube({Offered}) && {ShowWait} < var_cube({SeatWait}))
    {{
        set_var_cube({Offered}, 1);
        if (0 == var_cube({NextHost}))
        {{
{ForBooth(k => $"            set_track_obj({hostIndex}, label_{HostGo + k});\n")}        set_comportement(comportement_3);
        }}
        else
        {{
{ForBooth(k => $"            set_track_obj({groboIndex}, label_{HostGo + k});\n")}        set_comportement(comportement_4);
        }}
    }}
}}

void comportement_3()
{{
    if ({HostAt} <= l_track_obj({hostIndex}) && {HostAt + angles.Length} > l_track_obj({hostIndex}))
    {{
        add_choice({say(MoonLine.ClubShowYes)});
        add_choice({say(MoonLine.ClubShowNo)});
        ask_choice_obj({hostIndex}, {say(MoonLine.ClubOffer)});
        if ({say(MoonLine.ClubShowYes)} == choice() && {ShowPrice - 1} < nb_gold_pieces())
        {{
            give_gold_pieces({ShowPrice});
            set_var_game({SeatVar}, {PaidBunny});
            message_obj({hostIndex}, {say(MoonLine.ClubFollow)});
            set_var_cube({SeatCube}, 0);
            set_var_cube({Following}, 1);
{ForBooth(k => $"            set_track_obj(0, label_{FollowHall + k});\n            set_track_obj({hostIndex}, label_{HostLead + k});\n")}            set_change_cube({PrivateSwitch}, 1);
            set_comportement(comportement_5);
        }}
        else
        {{
            if ({say(MoonLine.ClubShowYes)} == choice())
            {{
                message_obj({hostIndex}, {say(MoonLine.ClubBroke)});
            }}
            else
            {{
                message_obj({hostIndex}, {say(MoonLine.ClubLater)});
            }}
{ForBooth(k => $"            set_track_obj({hostIndex}, label_{HostBack + k});\n")}            set_var_cube({SeatWait}, 0);
            set_var_cube({LaterRounds}, 0);
            set_var_cube({Offered}, 2);
            set_var_cube({NextHost}, 1);
            set_comportement(comportement_2);
        }}
    }}
}}

void comportement_4()
{{
    if ({HostAt} <= l_track_obj({groboIndex}) && {HostAt + angles.Length} > l_track_obj({groboIndex}))
    {{
        add_choice({say(MoonLine.ClubShowYes)});
        add_choice({say(MoonLine.ClubShowNo)});
        ask_choice_obj({groboIndex}, {say(MoonLine.ClubLapOffer)});
        if ({say(MoonLine.ClubShowYes)} == choice() && {LapPrice - 1} < nb_gold_pieces())
        {{
            give_gold_pieces({LapPrice});
            set_var_game({SeatVar}, {PaidGrobo});
            message_obj({groboIndex}, {say(MoonLine.ClubFollowGrobo)});
            set_var_cube({SeatCube}, 0);
            set_var_cube({Following}, 1);
{ForBooth(k => $"            set_track_obj(0, label_{FollowHall + k});\n            set_track_obj({groboIndex}, label_{HostLead + k});\n")}            set_change_cube({PrivateSwitch}, 1);
            set_comportement(comportement_5);
        }}
        else
        {{
            if ({say(MoonLine.ClubShowYes)} == choice())
            {{
                message_obj({groboIndex}, {say(MoonLine.ClubLapBroke)});
            }}
            else
            {{
                message_obj({groboIndex}, {say(MoonLine.ClubLater)});
            }}
{ForBooth(k => $"            set_track_obj({groboIndex}, label_{HostBack + k});\n")}            set_var_cube({SeatWait}, 0);
            set_var_cube({LaterRounds}, 0);
            set_var_cube({Offered}, 2);
            set_var_cube({NextHost}, 0);
            set_comportement(comportement_2);
        }}
    }}
}}

// (following the one he paid to the private rooms' doorway: his track has him, the doorway's zone takes him in)
void comportement_5()
{{
}}
"));
            var sitDown = string.Concat(Enumerable.Range(0, angles.Length).Select(k =>
                $"\nlabel({SitLabel + k});\npos_point({seats[k]});\nbeta({faces[k]});\nanim({Citadel.CitadelSpanking.TwinsenSit});\nstop();\n\nlabel({StandLabel + k});\npos_point({fronts[k]});\nbeta({faces[k]});\nanim(0);\nstop();\n" +
                // (up out of the booth, a moment behind her, and after her round the hall to the doorway and into it)
                $"\nlabel({FollowHall + k});\npos_point({fronts[k]});\nbeta({faces[k]});\nanim(0);\nwait_nb_dizieme(15);\nanim(1);\n{string.Concat(Lead(k, HostHomeAngle).Select(p => $"goto_point({p});\n"))}goto_point({doorNear});\ngoto_point({doorIn});\nstop();\n"));
            return scripts =>
            {
                foreach (var add in adds) add(scripts);
                scripts.SetText(hostIndex, ScriptKind.Track, hostTrack);
                scripts.SetText(groboIndex, ScriptKind.Track, groboTrack);
                scripts.SetText(guardIndex, ScriptKind.Track, guardTrack);
                foreach (var (wi, track) in waits) scripts.SetText(wi, ScriptKind.Track, track);
                foreach (var (si, track) in stars) scripts.SetText(si, ScriptKind.Track, track);
                var heroTrack = scripts.GetText(0, ScriptKind.Track).TrimEnd();
                if (!heroTrack.Contains("label(")) heroTrack += "\nlabel(0);\nstop();";
                scripts.SetText(0, ScriptKind.Track, heroTrack + "\n" + sitDown);
            };
        });

        // the private room (the back rooms since 2026-11-15: StellaRooms, StellaEntities.BuildWing): in at the corridor's south end, the
        // one he paid walks ahead up it to the room at its end and steps aside; he follows her in and sits on the chair; she comes before
        // him and dances, the screen his own eyes (RACEMOD.CPP pov=, StellaPovLine: PovVar while she does); her thanks, and back to the hall
        // (since 2026-11-17 the booths along the corridor's west side, StellaRooms: hers by the door for the bunny, BunnyBooth, the next one up
        // for the Grobo, GroboBooth; the curtain across its mouth drawn back as he comes in -- the others' stay drawn)
        b.Edit(StellaRooms.Private, "Stella Entities' private room: up the back corridor after her into her booth, the chair, her show from Twinsen's eyes, then back to the hall", model =>
        {
            var adds = new List<Action<SceneScripts>>();
            // her booth's points: in the corridor by its mouth (hers, his a little behind), into it -- where she stands aside, by its back
            // corner -- the chair, and her place before it
            (int Up, int Aside, int Show, int Behind, int InRoom, int Chair, int Mid) Booth(int k)
            {
                var (z0, z1) = StellaEntities.WingRooms[k];
                var mid = StellaRooms.BoothMid(z0, z1);
                return (SceneOps.AddTrackPoint(model, new SceneTrackPoint(StellaRooms.BoothDrapeX + 768, 256, mid)),
                    SceneOps.AddTrackPoint(model, new SceneTrackPoint(StellaRooms.BoothChairX + 560, 256, (z1 + 1) * 512 - 380)),
                    SceneOps.AddTrackPoint(model, new SceneTrackPoint(StellaRooms.BoothShowX, 256, mid)),
                    SceneOps.AddTrackPoint(model, new SceneTrackPoint(StellaRooms.SofaX, 256, mid + 700)),
                    SceneOps.AddTrackPoint(model, new SceneTrackPoint(StellaRooms.BoothChairX + 700, 256, mid)),
                    SceneOps.AddTrackPoint(model, new SceneTrackPoint(StellaRooms.BoothChairX, 256 + ChairSeat, mid)),
                    mid);
            }
            var bunnyBooth = Booth(BunnyBooth);
            var groboBooth = Booth(GroboBooth);
            var bunnyDrape = StellaRooms.BoothDrapeIndex(model, BunnyBooth);
            var groboDrape = StellaRooms.BoothDrapeIndex(model, GroboBooth);
            string Open(int drape) => drape < 0 ? "" : $"\n        kill_obj({drape});";
            int Dancer(int body, int stand)
            {
                var dancer = bouncer.Clone();
                (dancer.X, dancer.Y, dancer.Z) = (StellaRooms.SofaX, 256, StellaRooms.EntryZ - 1400);
                dancer.Entity = StellaStaff.Entity; dancer.Body = body; dancer.Anim = stand;
                dancer.Flags &= ~1u; dancer.Flags |= NoShadowFlag; dancer.Armor = PovArmour;
                dancer.Beta = 2048; dancer.Move = 3;
                var index = model.Actors.Count;
                adds.Add(IslandBeatsA.Add(model, dancer, "void comportement_0()\n{\n}\n"));
                return index;
            }
            var bunnyIndex = Dancer(StellaStaff.BunnyThong, StellaStaff.BunnyStand);
            var groboIndex = Dancer(StellaPerformers.Body0, StellaStaff.GroboStand);
            string DancerTrack(int walk, int lap, (int Up, int Aside, int Show, int Behind, int InRoom, int Chair, int Mid) p) =>
                $"label(0);\nstop();\n\nlabel({LeadOn});\nanim({walk});\ngoto_point({p.Up});\ngoto_point({p.Aside});\nanim(0);\nbeta(3072);\n\nlabel({LeadAside});\nstop();\n\n" +
                $"label({ShowOn});\nanim({walk});\ngoto_point({p.Show});\nbeta(3072);\nanim({lap});\n\nlabel({ShowDancing});\nstop();\n";
            // (the way back: a door zone round each booth's chair, off till the show's end -- into the hall in front of the booths)
            var (rx, rz) = StellaEntities.At(PrivateBack, PrivateBackCells);
            foreach (var mid in new[] { bunnyBooth.Mid, groboBooth.Mid })
                model.Zones.Add(new SceneZoneModel { Type = 0, Num = StellaEntities.Scene, X0 = StellaRooms.BoothChairX - 300, X1 = StellaRooms.BoothChairX + 300, Z0 = mid - 300, Z1 = mid + 300, Y0 = 0, Y1 = 2000,
                    Info = new[] { rx - 300, StellaEntities.FloorY, rz - 300, 0, ReturnSwitch, 0, 0, 0 } });
            var heroLife = $@"void comportement_0()
{{
    set_change_cube({ReturnSwitch}, 0);
    set_var_cube({PovVar}, 0);
    set_var_cube({ShowWho}, 0);
    set_dir(NO_MOVE);
    cinema_mode(1); // (walked in to the booth: the cut-scene bars, off as his own view of the show starts -- the user, 2026-11-18)
    if ({PaidGrobo} == var_game({SeatVar}))
    {{
        set_var_cube({ShowWho}, 1);
        kill_obj({bunnyIndex});{Open(groboDrape)}
        set_track_obj({groboIndex}, label_{LeadOn});
        set_track(label_{FollowOn + 2});
    }}
    else
    {{
        kill_obj({groboIndex});{Open(bunnyDrape)}
        set_track_obj({bunnyIndex}, label_{LeadOn});
        set_track(label_{FollowOn});
    }}
    set_var_game({SeatVar}, 0);
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    if ({Seated} == l_track() || {Seated + 2} == l_track())
    {{
        if (1 == var_cube({ShowWho}))
        {{
            set_track_obj({groboIndex}, label_{ShowOn});
        }}
        else
        {{
            set_track_obj({bunnyIndex}, label_{ShowOn});
        }}
        set_var_cube({ShowFrames}, 0);
        set_var_cube({ShowRounds}, 0);
        set_comportement(comportement_2);
    }}
}}

void comportement_2()
{{
    if ({ShowDancing} == l_track_obj({bunnyIndex}) || {ShowDancing} == l_track_obj({groboIndex}))
    {{
        cinema_mode(0);
        set_var_cube({PovVar}, 1);
        play_music({DanceMusic});
        set_comportement(comportement_3);
    }}
}}

void comportement_3()
{{
    add_var_cube({ShowFrames}, 1);
    if (200 < var_cube({ShowFrames}))
    {{
        set_var_cube({ShowFrames}, 0);
        add_var_cube({ShowRounds}, 1);
    }}
    if ({ShowLastRound} < var_cube({ShowRounds}))
    {{
        set_var_cube({PovVar}, 0);
        set_var_cube({ShowFrames}, 0);
        set_comportement(comportement_5);
    }}
}}

// (her thanks a few frames after his own view is off: the room drawn whole again first -- RACEMOD.CPP RaceMod_Story -- not her close-up
// left behind the dialog with the room's moving things drawn over it in patches, the user, 2026-11-16)
void comportement_5()
{{
    add_var_cube({ShowFrames}, 1);
    if (4 < var_cube({ShowFrames}))
    {{
        if (1 == var_cube({ShowWho}))
        {{
            message_obj({groboIndex}, {say(MoonLine.ClubThanksGrobo)});
        }}
        else
        {{
            message_obj({bunnyIndex}, {say(MoonLine.ClubThanks)});
        }}
        anim(0);
        set_dir(MOVE_MANUAL);
        set_change_cube({ReturnSwitch}, 1);
        play_music({RoomMusic});
        set_comportement(comportement_4);
    }}
}}

void comportement_4()
{{
}}
";
            // (Twinsen after her up the corridor, a moment by her booth's mouth while she goes in, then in past where she stands aside, onto
            // the chair facing out of the booth, east, sitting: FollowOn to Seated the bunny's booth, FollowOn + 2 to Seated + 2 the Grobo's)
            string HeroTo((int Up, int Aside, int Show, int Behind, int InRoom, int Chair, int Mid) p, int on, int seated) =>
                $"label({on});\nanim(1);\ngoto_point({p.Behind});\nanim(0);\nwait_nb_dizieme({HeroWaits});\nanim(1);\ngoto_point({p.InRoom});\npos_point({p.Chair});\nbeta(1024);\nanim({Citadel.CitadelSpanking.TwinsenSit});\n\nlabel({seated});\nstop();\n\n";
            var heroTrack = "label(0);\nstop();\n\n" + HeroTo(bunnyBooth, FollowOn, Seated) + HeroTo(groboBooth, FollowOn + 2, Seated + 2);
            return scripts =>
            {
                foreach (var add in adds) add(scripts);
                scripts.SetText(0, ScriptKind.Life, heroLife);
                scripts.SetText(0, ScriptKind.Track, heroTrack);
                scripts.SetText(bunnyIndex, ScriptKind.Track, DancerTrack(StellaStaff.BunnyWalk, StellaStaff.BunnyLap, bunnyBooth));
                scripts.SetText(groboIndex, ScriptKind.Track, DancerTrack(StellaStaff.GroboWalk, StellaStaff.GroboLap, groboBooth));
            };
        });
    }
}

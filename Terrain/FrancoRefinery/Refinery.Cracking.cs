using System.Numerics;
using LBAAssembler.Terrain.BuTemple;
using static LBAAssembler.Terrain.FrancoRefinery.RefineryKit;

namespace LBAAssembler.Terrain.FrancoRefinery;

// Hall 3, the Cracking Hall (scene 142): walk with the wave, shut the pipe upstream first. Four terraces climb from the south door to the
// east gallery; the still, a cracking tower fourteen layers tall, stands in the far corner, two open vats to the east. A puzzle on each of
// the middle terraces:
//   - The organ: five pipes blow across the terrace one after another, two at a time, a wave along it. It runs west to east at the start,
//     against him, and sweeps him back; wheel W, where he steps on, turns it round, and then he walks behind it, or is carried by it. At its
//     far end it falls silent, so that the way back is only a walk.
//   - The curtain: steam across the foot of the last stair, out of one pipe with two wheels on it and arrows painted along it. U is
//     upstream, D downstream. U and then D: it stops. D first: the steam shut in between them lifts the safety valve, it whistles, and
//     both wheels spring open again. The 1997 hall's secret stays: in the discreet mood he goes under it.
// On the gallery he is through (401 = 3): the organ silent, the curtain off, from then on.
internal static partial class Refinery
{
    // (the scene's variables: the wave turned; the organ silent; U and D shut, the safety valve lifted; who has been told what)
    private const int WaveWest = 30, OrganQuiet = 31, ShutU = 32, ShutD = 33, ValveBlew = 34, OperatorCalled = 35, OperatorHeard = 36;
    // (the places asked for; the jets: five that blow east, five that blow west, the curtain, the safety valve)
    private const int OnOrgan = 1, PastOrgan = 2, OnTerrace3 = 3, OnEastGallery = 4, EastJet = 20, WestJet = 30, Curtain = 40, SafetyValve = 41;
    private const int Terrace1 = 1, Terrace2 = 5, Terrace3 = 9, EastGallery = 13;
    // (along the curtain's pipe, clear of the curtain as the camera sees it: wheel U, the safety valve, wheel D)
    private const float WheelUAt = 23.7f, SafetyAt = 25.5f, WheelDAt = 27.3f;
    private static readonly float[] OrganPipes = { C(17), C(19), C(21), C(23), C(25) };

    private static IEnumerable<SteamJet> CrackingJets()
    {
        foreach (var way in new[] { 1, -1 })
            for (var k = 0; k < 5; k++)
                yield return new SteamJet((way > 0 ? EastJet : WestJet) + k, OrganPipes[k] - 512, OrganPipes[k] + 511, L(Terrace2), 4600, C(32), C(39) - 1, false, way, 0, false, 35,
                    (OrganPipes[k], L(Terrace2) + 30, C(33.0f)), (OrganPipes[k], L(Terrace2) + 30, C(35.2f)), (OrganPipes[k], L(Terrace2) + 30, C(37.6f)));
        yield return new SteamJet(Curtain, C(33.7f), C(34.9f), L(Terrace3), L(Terrace3) + 2600, C(21), C(28) - 1, true, 0, 0, true, 24,
            (C(34.4f), L(Terrace3) + 760, C(22.4f)), (C(34.4f), L(Terrace3) + 760, C(23.7f)), (C(34.4f), L(Terrace3) + 760, C(25.0f)), (C(34.4f), L(Terrace3) + 760, C(26.3f)), (C(34.4f), L(Terrace3) + 760, C(27.4f)));
        // (over the pipe: only to be seen and heard)
        yield return new SteamJet(SafetyValve, C(27.4f), C(27.6f), L(24.5f), L(24.6f), C(21.2f), C(21.4f), false, 0, 0, false, 30, (C(SafetyAt), L(Terrace3) + 760, C(21.3f)));
    }

    private static RefineryRoom Cracking(Works w)
    {
        var r = new RefineryRoom(CrackingHall, "Cracking Hall", w.Library);
        var old = w.Old(CrackingHall);
        var sounds = RefinerySounds.Install(w.Game);
        const int A = Terrace1, B = Terrace2, T = Terrace3, G = EastGallery;

        // ---- the ground: terrace 1, and the vats' floor east of it behind a railing
        r.Floor(12, 30, 39, 49, A, foot: 0);
        r.Floor(31, 43, 28, 49, A, dark: true, foot: 0);
        r.Floor(35, 38, 23, 27, A, dark: true, foot: 0);
        r.WallWest(11, 39, 49, A - 1, 12); r.Pillar(11, 50, A - 1, 12);
        r.RimX(12, 14, 50, A, A - 1); r.RimX(24, 43, 50, A, A - 1); r.RimCorner(44, 50, A, A - 1); r.RimZ(44, 29, 49, A, A - 1);
        r.Copy(old, 15, 23, 0, 11, 50, 51);
        r.RailAlongX(24, 43, 50, A); r.RailAlongZ(44, 29, 50, A); r.RailAlongX(12, 14, 50, A);
        r.RailAlongZ(31, 40, 49, A);
        r.Lamp(44, A, 50);

        // ---- terrace 2, the organ's
        r.Floor(12, 30, 32, 38, B, foot: A);
        r.Floor(12, 30, 29, 31, B, dark: true, foot: A);
        r.WallWest(11, 29, 38, A, 16);
        r.RimX(12, 25, 39, B, A); r.RimX(28, 30, 39, B, A); r.RimCorner(31, 39, B, A); r.RimZ(31, 29, 38, B, A);
        r.RailAlongX(12, 25, 39, B); r.RailAlongX(28, 30, 39, B); r.RailAlongZ(31, 29, 39, B);
        r.StairsSouth(26, 27, 39, 42, B, A);
        CheekZ(r, C(40), C(43), L(B - 1), L(A), C(26) - 96, L(A)); CheekZ(r, C(40), C(43), L(B - 1), L(A), C(28) + 96, L(A));
        for (var z = 39; z <= 42; z++) { r.Stop(25, 25, B - 1 - (z - 39), B + 5 - (z - 39), z, z); r.Stop(28, 28, B - 1 - (z - 39), B + 5 - (z - 39), z, z); }

        // ---- terrace 3 and the still's corner
        r.Floor(12, 34, 21, 27, T, foot: B);
        r.Floor(12, 18, 17, 20, T, dark: true, foot: B);
        r.Floor(12, 12, 28, 31, T, foot: B);
        r.WallWest(11, 17, 28, B, 21); r.Pillar(11, 16, B, 22);
        r.WallNorth(12, 18, 16, T - 1, 22);
        r.WallNorth(19, 34, 20, T - 1, 20);
        r.RimX(15, 30, 28, T, B); r.RimX(31, 34, 28, T, A); r.RimCorner(35, 28, T, A); r.RimZ(35, 25, 27, T, A);
        r.RimZ(12, 28, 31, T, B);
        r.RailAlongX(15, 34, 28, T); r.RailAlongZ(35, 25, 28, T); r.RailAlongZ(12, 28, 31, T);
        r.StairsSouth(13, 14, 28, 31, T, B);
        CheekZ(r, C(29), C(32), L(T - 1), L(B), C(15) + 96, L(B));
        for (var z = 28; z <= 31; z++) { r.Stop(15, 15, T - 1 - (z - 28), T + 5 - (z - 28), z, z); r.Stop(12, 12, T, T + 5, z, z); }

        // ---- the last stair, rising east, its wall behind it; the gallery and the next hall's door
        r.StairsWest(35, 38, 23, 24, T, A);
        r.WallNorth(35, 38, 22, A - 1, 20);
        CheekX(r, C(36), C(39), L(T + 1), L(G), C(25) + 96, L(A), rail: false);
        for (var x = 35; x <= 38; x++) r.Stop(x, x, T + (x - 35), T + 6 + (x - 35), 25, 25);
        r.Floor(39, 43, 18, 27, G, foot: A);
        r.WallWest(38, 18, 21, G - 1, 22); r.Pillar(38, 17, G - 1, 22);
        r.WallNorth(39, 43, 17, G - 1, 22);
        r.Copy(old, 44, 45, 11, 23, 18, 22);
        r.FaceEast(44, 18, 22, A, G - 3);
        r.RimX(39, 43, 28, G, A); r.RimCorner(44, 28, G, A); r.RimZ(44, 23, 27, G, A);
        r.RailAlongX(39, 43, 28, G); r.RailAlongZ(44, 23, 28, G); r.RailAlongZ(39, 25, 28, G);
        r.Lamp(44, G, 28);

        // ---- the still in its corner; from it the curtain's pipe along the wall, arrows on it, two wheels, the safety valve between them
        Still(r, C(13.9f), C(18.9f), L(T), 2980, C(17.2f), C(18.6f), 1900);
        float py = L(T) + 230, pz = C(21) + 190;
        Pipe(r, 95, Red, true, true, V(C(17.2f), py, C(19.2f)), V(C(17.2f), py, pz), V(C(18.6f), py, pz));
        ArrowPipe(r, 95, C(18.6f), C(34.0f), py, pz, Cream * 0.85f, Red);
        Pipe(r, 95, Cream * 0.85f, false, false, V(C(33.6f), py, pz), V(C(34.45f), py, pz), V(C(34.45f), L(T + 7), pz), V(C(34.45f), L(T + 7), C(27.9f)), V(C(34.45f), L(T) + 60, C(27.9f)));
        for (var k = 0; k < 5; k++) r.Add(Brushed(Copper), PRound.Along(V(C(34.45f), L(T + 7) - 60, C(22.4f) + k * 640), V(C(34.45f), L(T + 7) - 190, C(22.4f) + k * 640), 58, 92));
        foreach (var x in new[] { WheelUAt, WheelDAt }) { Box(r, V(C(x), py, pz), 150); Stand(r, C(x), L(T), pz, Red); }
        r.Add(Tex.Plain(Iron), PRound.Of(V(C(SafetyAt), py, pz), 130, 130)); r.Add(Brushed(Brass), PRound.Of(V(C(SafetyAt), py + 130, pz), 74, 170)); r.Add(Brushed(Brass * 1.1f), PRound.Of(V(C(SafetyAt), py + 300, pz), 104, 150)); r.Add(Brushed(Brass), PBall.Of(V(C(SafetyAt), py + 450, pz), V(104, 60, 104)));
        r.Stop(19, 34, T, T + 6, 21, 21);
        Board(r, C(19.7f), C(22.7f), L(T) + 620, C(21));
        foreach (var x in new[] { 25.4f, 30.5f }) WallLamp(r, V(C(x), L(T + 5), C(21)), true);
        foreach (var z in new[] { 25.5f }) WallLamp(r, V(C(12), L(T + 5), C(z)), false);
        Hazard(r, C(33.6f), C(33.6f) + 80, C(22), C(28), L(T));

        // ---- the organ behind its terrace: its pipes, their vents in the floor before them
        Organ(r, OrganPipes, C(30.8f), C(31.9f), L(B));
        r.Stop(12, 30, B, B + 8, 29, 31); r.Clear(13, 14, T - 5, T + 6, 28, 31);
        for (var z = 28; z <= 31; z++) r.Stretch(RefineryRoom.StairSouth, 13, 14, T - 1 - (z - 28), T - 1 - (z - 28), z, z);
        r.Stop(12, 14, B - 1, B - 1, 29, 31);
        foreach (var x in OrganPipes)
        {
            foreach (var z in new[] { 33.0f, 35.2f, 37.6f }) Nozzle(r, x, C(z), L(B), 190);
            Paint(r, x - 70, x + 70, C(32) + 20, C(38) + 480, L(B), IronDark);
        }
        Hazard(r, C(26) - 40, C(26) + 40, C(32), C(39), L(B)); Hazard(r, C(16) - 40, C(16) + 40, C(32), C(39), L(B));
        foreach (var z in new[] { 34f, 37.4f }) WallLamp(r, V(C(12), L(B + 5), C(z)), false);
        Keg(r, C(28.3f), C(30.5f), L(B), Teal, Yellow); Keg(r, C(29.3f), C(30.3f), L(B), Teal, Yellow); Keg(r, C(28.8f), C(31.2f), L(B), Olive, Red); Crate(r, C(29.6f), L(B), C(30.9f), 420, 380, 420);

        // ---- the vats and the drum hoist on the floor below; a feed drum lying by the west wall
        Vat(r, C(34.7f), C(45.3f), L(A), 1150, 800, Teal, new(34, 58, 62), new(96, 70, 30), new(190, 150, 210), true, 0.5f);
        Vat(r, C(40.2f), C(45.3f), L(A), 1150, 800, Teal, new(40, 66, 44), new(110, 92, 30), new(230, 190, 120), true, -0.4f);
        Pipe(r, 100, Red, true, true, V(C(33.0f), L(7.2f), C(29.0f)), V(C(33.0f), L(7.2f), C(42.4f)), V(C(33.0f), L(4.6f), C(42.4f)), V(C(33.0f), L(4.6f), C(43.9f)));
        foreach (var z in new[] { 32.5f, 38.5f }) Column(r, C(33.0f), C(z), L(A), L(7.2f) - 90, 44);
        Pipe(r, 100, Red, true, true, V(C(36.9f), L(2.4f), C(45.3f)), V(C(38.0f), L(2.4f), C(45.3f)));
        Gantry(r, C(38.0f), C(34.0f), L(A), 1150, 2250, L(A) + 700);
        foreach (var (x, z, c) in new[] { (41.6f, 31.0f, Teal), (42.5f, 31.2f, Teal), (42.0f, 32.0f, Olive), (42.6f, 38.6f, Teal), (41.7f, 38.9f, Teal) }) Keg(r, C(x), C(z), L(A), c, c == Olive ? Red : Yellow);
        FeedDrum(r, C(13.2f), C(41.4f), C(47.6f), L(A));
        r.Stop(12, 14, A, A + 6, 41, 47);
        foreach (var z in new[] { 42.5f, 46.5f }) WallLamp(r, V(C(12), L(A + 7.4f), C(z)), false);
        foreach (var (x, z, c) in new[] { (22.6f, 40.6f, Teal), (23.5f, 40.5f, Teal), (24.4f, 40.7f, Teal), (23.0f, 41.4f, Olive) }) Keg(r, C(x), C(z), L(A), c, c == Olive ? Red : Yellow);
        Crate(r, C(17.0f), L(A), C(40.3f), 620, 520, 560); Crate(r, C(17.1f), L(A) + 520, C(40.4f), 440, 380, 400); Crate(r, C(18.5f), L(A), C(40.4f), 520, 400, 480);
        Way(r, L(A), 60, Yellow, (C(19), C(49.4f)), (C(19), C(46)), (C(27), C(46)), (C(27), C(43.2f))); Way(r, L(B), 60, Yellow, (C(27), C(38.8f)), (C(27), C(35.5f)), (C(26.3f), C(35.5f)));

        // ---- the ways out
        WayOut(r, BoilerHouse, 9216, 10752, 256, 2304, 25600, 26112, 25600, 3840, 17920, 0, 0, 0, 0, 1);
        WayOut(r, BlendingHall, 22528, 23040, 3328, 5120, 9728, 11264, 16384, 2816, 28160, 0, 0, 0, 0, 1);
        Leaves(r, w, 8, 9, true); Leaves(r, w, 10, 11, false);
        r.Start = (9728, A * 256, 24700, 2048);

        // ---- the jets, the places asked for
        foreach (var j in CrackingJets()) r.Add(j);
        r.Sense(OnOrgan, C(26.2f), C(31), L(B), L(B) + 1400, C(32), C(39));
        r.Sense(PastOrgan, C(12), C(15.7f), L(B), L(T) + 1400, C(28), C(39));
        r.Sense(OnTerrace3, C(12), C(33.4f), L(T), L(T) + 1400, C(21), C(28) - 1);
        r.Sense(OnEastGallery, C(38.6f), C(44), L(G) - 100, L(G) + 1400, C(18), C(28));

        // ---- the wheels: W at the foot of the organ, U and D on the pipe, a lamp by each of these: red while the steam goes through it
        Stand(r, C(28.5f), L(B), C(36.5f), Copper); r.Stop(28, 28, B, B + 6, 36, 36);
        WheelAt(r, w, "w", C(28.5f), L(B), C(36.5f)); WheelAt(r, w, "u", C(WheelUAt), L(T), pz); WheelAt(r, w, "d", C(WheelDAt), L(T), pz);
        foreach (var (v, x) in new[] { (ShutU, WheelUAt + 0.95f), (ShutD, WheelDAt + 0.95f) })
            r.Put(RefineryProps.Actor(w.Game, RefineryProps.LampRed, C(x), py + 100, pz), $@"void comportement_0()
{{
    if (1 == var_cube({v}) || 3 <= var_game({Plant}))
    {{
        body({RefineryProps.LampGreen});
    }}
    else
    {{
        body({RefineryProps.LampRed});
    }}
}}
");
        // ---- the organ's arrow over its case, and the hall's own script on it: its wave goes round on its track, a note to a pipe (a track's
        // goto goes past the label it is given: a label and a step before the first pipe's, for that to be come to each time round)
        string Wave(int from, IEnumerable<int> pipes) => string.Concat(pipes.Select((p, k) => $"label({from + k});\n{(sounds.Pipes[p] >= 0 ? $"sample({sounds.Pipes[p]});\n" : "")}wait_nb_dizieme(7);\n\n"));
        var follow = string.Concat(Enumerable.Range(0, 5).Select(k => JetFollows(EastJet + k, $"{31 + k} == l_track() || {32 + k} == l_track()") + JetFollows(WestJet + k, $"{45 - k} == l_track() || {46 - k} == l_track()")));
        r.Put(RefineryProps.Actor(w.Game, RefineryProps.ArrowEast, C(21), L(B) + 205, C(32) + 20), $@"void comportement_0()
{{
    if (3 > var_game({Plant}))
    {{
        set_track(label_31);
    }}
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    if ({OnEastGallery} == zone_obj(0) && 3 > var_game({Plant}))
    {{
        set_var_game({Plant}, 3);
    }}
    if (3 <= var_game({Plant}) || {PastOrgan} == zone_obj(0) || {OnTerrace3} == zone_obj(0) || {OnEastGallery} == zone_obj(0))
    {{
        set_var_cube({OrganQuiet}, 1);
    }}
    if (1 == var_cube({OrganQuiet}))
    {{
        if (50 != l_track())
        {{
            set_track(label_50);
        }}
    }}
    else if (1 == var_cube({WaveWest}))
    {{
        if (41 > l_track())
        {{
            set_track(label_41);
        }}
    }}
    else if (40 <= l_track())
    {{
        set_track(label_31);
    }}
    if (1 == var_cube({WaveWest}) || 3 <= var_game({Plant}))
    {{
        body({RefineryProps.ArrowWest});
    }}
    else
    {{
        body({RefineryProps.ArrowEast});
    }}
{follow}}}
", $"label(0);\nstop();\n\nlabel(30);\nspeed(0);\n{Wave(31, new[] { 0, 1, 2, 3, 4 })}goto(label_30);\n\nlabel(40);\nspeed(0);\n{Wave(41, new[] { 4, 3, 2, 1, 0 })}goto(label_40);\n\nlabel(50);\nstop();\n", "mind");
        // ---- the curtain's: off with U and D shut; D shut alone lifts the safety valve, and both spring open
        r.Put(RefineryProps.Actor(w.Game, RefineryProps.Mind, C(SafetyAt), py + 300, pz), $@"void comportement_0()
{{
    if (0 == var_cube({ShutU}) && 1 == var_cube({ShutD}) && 0 == var_cube({ValveBlew}))
    {{
        set_var_cube({ValveBlew}, 1);
        set_track(label_10);
    }}
    if (1 == var_cube({ValveBlew}) && 11 == l_track())
    {{
        set_track(label_12);
        set_var_cube({ShutD}, 0);
        set_track_obj({{a:u}}, label_10);
        set_track_obj({{a:d}}, label_10);
    }}
    if (1 == var_cube({ValveBlew}) && 13 == l_track())
    {{
        set_track(label_0);
        set_var_cube({ValveBlew}, 0);
    }}
{JetFollows(Curtain, $"3 > var_game({Plant}) && (0 == var_cube({ShutU}) || 0 == var_cube({ShutD}))")}{JetFollows(SafetyValve, $"1 == var_cube({ValveBlew})")}}}
", $"label(0);\nstop();\n\nlabel(10);\n{(sounds.Whistle >= 0 ? $"sample({sounds.Whistle});\n" : "")}wait_nb_dizieme(12);\n\nlabel(11);\nstop();\n\nlabel(12);\nwait_nb_dizieme(14);\n\nlabel(13);\nstop();\n");
        string Turn(int v) => $"                if (3 > var_game({Plant}))\n                {{\n{Flip(v)}                }}\n";
        (r.HeroLife, r.HeroTrack) = Hands(new (string, int, string?, string)[]
        {
            ("w", WheelReach, null, Turn(WaveWest)), ("u", 900, $"0 == var_cube({ValveBlew})", Turn(ShutU)), ("d", 900, $"0 == var_cube({ValveBlew})", Turn(ShutD)),
        });

        // ---- the drum on its hoist, up and down all day
        int hang = r.Point(C(38.35f), L(A) + 640, C(34.35f)), up = r.Point(C(38.35f), L(A) + 1720, C(34.35f));
        r.Put(RefineryProps.Actor(w.Game, RefineryProps.Hoist, C(38.35f), L(A) + 640, C(34.35f), moves: true), RefineryRoom.Still,
            $"label(1);\nspeed(260);\ngoto_point_3d({up});\nspeed(0);\nwait_nb_dizieme(35);\nspeed(260);\ngoto_point_3d({hang});\nspeed(0);\nwait_nb_dizieme(60);\ngoto(label_1);\n");

        // ---- the still operator at her board: she calls down when he first comes up to the organ
        Somebody(r, "still", RefineryPeople.StillOperator, C(20.2f), L(T), C(22.6f), 0,
            Either($"3 <= var_game({Plant}) || (1 == var_cube({ShutU}) && 1 == var_cube({ShutD}))", Say(w, RefineryLine.StillDone, 4), Say(w, RefineryLine.StillCurtain, 4)), around: $@"    if ({OnOrgan} == zone_obj(0) && 0 == var_cube({OperatorCalled}) && 3 > var_game({Plant}))
    {{
        set_var_cube({OperatorCalled}, 1);
        message({w.Say(RefineryLine.StillOrgan)});
    }}
");

        // ---- the views: the two lower terraces; the two upper
        View(r, 1, 12, 44, A - 1, 9, 29, 51, 27, 5, 38);
        View(r, 2, 12, 45, 8, 25, 16, 29, 30, 9, 28);
        return r;
    }

    // a drum for the still's feed, lying along z on two saddles, its bolted head to the south
    private static void FeedDrum(RefineryRoom r, float x, float z0, float z1, float y)
    {
        const float R = 520;
        var c = y + 760;
        foreach (var z in new[] { z0 + 600, z1 - 700 }) r.Add(Tex.Plain(Iron), PBox.Of(x - 430, y, z - 120, x + 430, c - 120, z + 120, 20));
        r.Add(Plates(Olive, R * MathF.Tau / 8, 640), PRound.Along(V(x, c, z0), V(x, c, z1 - 120), R));
        foreach (var k in new[] { 0.12f, 0.5f, 0.88f }) { var z = z0 + (z1 - z0) * k; r.Add(Tex.Plain(Iron), PRound.Along(V(x, c, z - 40), V(x, c, z + 40), R + 20)); }
        r.Add(Tex.Plain(Iron), PRound.Along(V(x, c, z1 - 160), V(x, c, z1 - 90), R + 36)); r.Add(Brushed(Olive * 1.15f), PBall.Of(V(x, c, z1 - 100), V(R - 20, R - 20, 190)));
        for (var k = 0; k < 14; k++) { var (s, co) = MathF.SinCos(k * MathF.Tau / 14); r.Add(Tex.Plain(Iron * 1.5f), PBall.Of(V(x + co * (R + 6), c + s * (R + 6), z1 - 88), 24)); }
        r.Add(Brushed(Brass), PRound.Along(V(x, c + 60, z1 + 60), V(x, c + 60, z1 + 110), 130)); r.Glow(Tex.Plain(Bone), 0.8f, PRound.Along(V(x, c + 60, z1 + 110), V(x, c + 60, z1 + 116), 104));
        r.Add(Tex.Plain(Red), PBox.At(V(x + 26, c + 84, z1 + 120), V(14, 90, 8), 0).Turn(0, 0, -0.8f));
        r.Add(Tex.Plain(Iron), PRound.Of(V(x, c + R - 60, (z0 + z1) / 2), 200, 170)); r.Add(Tex.Plain(Iron * 1.3f), PRound.Of(V(x, c + R + 110, (z0 + z1) / 2), 236, 40));
        Pipe(r, 78, Red, true, true, V(x, c + R + 90, z0 + 500), V(x, c + R + 420, z0 + 500), V(C(12), c + R + 420, z0 + 500));
    }
}

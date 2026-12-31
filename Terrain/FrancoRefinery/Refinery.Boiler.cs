using System.Numerics;
using LBAAssembler.Terrain.BuTemple;
using static LBAAssembler.Terrain.FrancoRefinery.RefineryKit;

namespace LBAAssembler.Terrain.FrancoRefinery;

// Hall 2, the Boiler House (scene 141): send the steam where you need it. Three boilers make the plant's steam; here it is not only in the
// way, it does the work, and it can only be in one place at a time. In from the Pump Hall on the west terrace, down to the boiler floor;
// the Cracking Hall's door is on the gallery, and only the steam lift goes up there.
//   - The steam is out of the relief vents in the gallery's floor, across the door, and the lift is dead.
//   - Wheel X, on the terrace, sends it to the lift: the vents stop, and Action on the lift takes him up, or down.
//   - With the lift at the top its cylinder is full, the steam backs up and the vents blow again.
//   - Wheel Y, on the gallery clear of them, drops the pawl under the lift: it hangs there, its steam goes to the roof's whistle, the vents
//     stop. Turned back, the lift can go down.
//   - The lift is always where he is: gone without him, it comes back by itself. Through the door, all of it is free for good (401 = 2).
// Under the terrace a hole to crawl through, to the mess room.
internal static partial class Refinery
{
    // (the scene's variables: the steam sent to the lift; the pawl dropped; where the lift is; and the zones asked for: the door's mat, the
    // gallery, the lift's shaft, the boiler floor; the relief's jet, the whistle's)
    private const int SteamToLift = 20, PawlDropped = 21, LiftAt = 22, LiftLow = 0, LiftUp = 1, LiftGoes = 2, BoilerHeard = 23;
    private const int DoorMat = 1, OnGallery = 4, OnLift = 5, OnBoilerFloor = 6, ReliefJet = 10, WhistleJet = 11;
    private const int BoilerTerrace = 9, BoilerFloor = 3, BoilerGallery = 15;

    private static IEnumerable<SteamJet> BoilerJets() => new[]
    {
        new SteamJet(ReliefJet, C(49), C(54) - 1, L(BoilerGallery), 6200, C(35), C(38) - 1, false, 0, 0, false, 35,
            (C(49.8f), L(BoilerGallery) + 30, C(36.5f)), (C(51.5f), L(BoilerGallery) + 30, C(36.5f)), (C(53.2f), L(BoilerGallery) + 30, C(36.5f))),
        // (over the roof: only to be seen and heard)
        new SteamJet(WhistleJet, C(57.4f), C(57.6f), L(24.5f), L(24.6f), C(34.4f), C(34.6f), false, 0, 0, false, 30, (C(57.5f), L(24.2f), C(34.5f))),
    };

    private static RefineryRoom Boilers(Works w)
    {
        var r = new RefineryRoom(BoilerHouse, "Boiler House", w.Library);
        var old = w.Old(BoilerHouse);
        const int T = BoilerTerrace, F = BoilerFloor, G = BoilerGallery;

        // ---- the entry terrace, the Pump Hall's door in its west wall; the crawl-hole in its south face
        r.Floor(31, 39, 40, 46, T, foot: F);
        r.Floor(40, 40, 45, 46, T, foot: F);
        r.Copy(old, 30, 30, T - 1, 22, 42, 46);
        r.WallWest(30, 40, 41, T - 1, 22); r.Pillar(30, 39, T - 1, 22); r.Pillar(30, 47, F - 1, 22);
        r.WallNorth(31, 40, 39, T - 1, 19);
        r.RimX(31, 40, 47, T, F); r.RimCorner(41, 47, T, F);
        r.RimZ(40, 40, 44, T, F);
        r.RailAlongX(31, 40, 47, T); r.RailAlongZ(40, 40, 44, T);
        r.Lamp(40, T, 47);
        // (the hole: three cells wide, a sill round it, dark inside)
        r.Clear(34, 36, F, T - 3, 47, 47);
        r.Floor(34, 36, 47, 47, F, dark: true, foot: 1);
        r.Pass(34, 36, F, T - 3, 46, 47); r.Stop(34, 36, F - 1, F - 1, 46, 46); r.Stop(34, 36, F, T - 3, 45, 45);
        r.Add(Tex.Plain(Deep), PBox.Of(C(34) + 2, L(F), C(47) + 6, C(37) - 2, L(T - 3) + 250, C(47) + 40, 0));
        foreach (var x in new[] { C(34) + 40, C(37) - 40 }) r.Add(Tex.Plain(Iron * 1.2f), PBox.Of(x - 38, L(F), C(47) + 40, x + 38, L(T - 3) + 160, C(48) - 4, 12));
        r.Add(Tex.Plain(Iron * 1.2f), PBox.Of(C(34) + 2, L(T - 3) + 130, C(47) + 40, C(37) - 2, L(T - 2) - 2, C(48) - 4, 12));

        // ---- the boiler floor; the boilers' own, behind the stair
        r.Floor(33, 58, 48, 56, F, foot: 1);
        r.Floor(47, 58, 43, 47, F, foot: 1);
        r.Floor(41, 46, 36, 44, F, dark: true, foot: 1);
        r.WallWest(32, 48, 56, F - 1, T - 1); r.Pillar(32, 57, F - 1, T - 1);
        r.WallNorth(40, 46, 35, F - 1, 15); r.WallWest(40, 36, 38, F - 1, 15);
        r.RimX(33, 58, 57, F, 1); r.RimZ(59, 43, 56, F, 1); r.RimCorner(59, 57, F, 1);
        r.RailAlongX(33, 58, 57, F); r.RailAlongZ(59, 43, 56, F);
        r.Lamp(59, F, 57);
        r.Stop(41, 46, F, F + 8, 36, 44);

        // ---- the stair, falling east
        r.StairsEast(41, 46, 45, 46, T, F);
        r.Floor(42, 46, 47, 47, F, foot: 1);
        CheekX(r, C(42), C(47), L(T - 1), L(F), C(47) + 96, L(F));
        CheekX(r, C(41), C(47), L(T), L(F), C(45) - 96, L(F));
        for (var x = 41; x <= 46; x++) { r.Stop(x, x, T - 1 - (x - 41), T + 5 - (x - 41), 47, 47); r.Stop(x, x, T - 1 - (x - 41), T + 5 - (x - 41), 44, 44); }

        // ---- the gallery over the boiler floor, the Cracking Hall's door in its north wall, the lift's shaft let into its face
        r.Floor(48, 58, 35, 41, G, foot: F);
        r.FaceSouth(47, 48, 34, G - 1, 22); r.FaceSouth(54, 58, 34, G - 1, 22);
        r.Copy(old, 49, 53, G - 1, 22, 34, 34);
        r.Stretch(RefineryRoom.LowPanelSouth, 47, 58, 23, 24, 34, 34);
        r.Pillar(59, 34, F - 1, 24); r.Pillar(47, 34, F - 1, 24);
        r.RimZ(47, 35, 41, G, F); r.RimZ(59, 35, 41, G, F); r.RimCorner(59, 42, G, F); r.RimCorner(47, 42, G, F);
        r.RimX(48, 50, 42, G, F); r.RimCorner(51, 42, G, F); r.RimCorner(54, 42, G, F); r.RimX(55, 58, 42, G, F);
        r.FaceSouth(52, 53, 41, F, G - 2);
        r.RailAlongX(47, 50, 42, G); r.RailAlongX(54, 58, 42, G); r.RailAlongZ(59, 35, 42, G); r.RailAlongZ(47, 35, 41, G);
        r.Lamp(59, G, 42);
        r.Stop(51, 51, G, G + 6, 42, 42);
        // (the shaft: two rails up its back; the platform lies on the floor at its foot, a step up)
        r.Floor(52, 53, 42, 42, F, dark: true, foot: 1); r.Floor(52, 53, 43, 43, F, dark: true, foot: 1);
        r.Stop(52, 53, F, G - 1, 41, 41);
        r.OnWall(() =>
        {
            foreach (var x in new[] { 52.18f, 53.82f })
            {
                r.Add(Tex.Plain(Tan), PBox.Of(C(x) - 34, L(F), C(42), C(x) + 34, L(G) - 20, C(42) + 44, 8));
                for (var k = 0; k < 24; k++) r.Add(Tex.Plain(Tan * 0.55f), PBox.Of(C(x) - 40, L(F) + 60 + k * 126, C(42), C(x) + 40, L(F) + 84 + k * 126, C(42) + 50, 4));
            }
            r.Add(Brushed(Brass), PRound.Of(V(C(53), L(F), C(42) + 40), 62, L(G - F) - 260));
            foreach (var k in new[] { 0.02f, 0.36f, 0.7f, 0.98f }) r.Add(Tex.Plain(Iron), PRound.Of(V(C(53), L(F) + (L(G - F) - 280) * k, C(42) + 40), 84, 60));
        });

        // ---- three boilers, the header over them to the gallery's face: down to the lift, up to the vents
        foreach (var (x, c) in new[] { (42.02f, Olive), (44.02f, Teal), (46.02f, Olive) }) Boiler(r, C(x), C(36.2f), C(43.7f), L(F), c, L(17.5f));
        float head = L(13.3f), dome = C(36.2f) + C(7.5f) * 0.46f, face = C(43) + 170;
        foreach (var x in new[] { 42.02f, 44.02f }) Pipe(r, 60, Red, true, true, V(C(x), DomeTop(L(F)) - 60, dome), V(C(x), head, dome));
        Pipe(r, 88, Red, true, false, V(C(41.3f), head, dome), V(C(46.02f), head, dome), V(C(46.02f), head, face), V(C(50.6f), head, face), V(C(50.6f), L(F), face));
        Pipe(r, 60, Red, true, true, V(C(46.02f), DomeTop(L(F)) - 60, dome), V(C(46.02f), head, dome));
        Box(r, V(C(49), head, face), 130);
        Pipe(r, 60, Copper, false, true, V(C(49), head + 100, face), V(C(49), L(G) - 40, face), V(C(49), L(G) - 40, C(43) - 40));
        r.Stop(47, 51, F, F + 7, 43, 43); r.Stop(54, 58, F, F + 7, 43, 43);
        // (the lift's own dial by its foot: whether there is steam in it)
        Dial(r, C(55.6f), L(7.2f), C(43), 400, 4, 4);
        foreach (var x in new[] { 48.4f, 57.6f }) WallLamp(r, V(C(x), L(7.4f), C(43)), true);
        Pipe(r, 50, Copper, false, true, V(C(55.6f), L(5.6f), C(43) + 60), V(C(55.6f), L(4.2f), C(43) + 60), V(C(54.1f), L(4.2f), C(43) + 60));
        Keg(r, C(57.0f), C(43.5f), L(F), Teal, Yellow); Keg(r, C(57.9f), C(43.5f), L(F), Teal, Yellow);

        // ---- the relief's vents in the gallery's floor before the door; the whistle on the roof
        foreach (var x in new[] { 49.8f, 51.5f, 53.2f }) Nozzle(r, C(x), C(36.5f), L(G), 260);
        Paint(r, C(50.4f), C(50.9f), C(36.3f), C(36.7f), L(G), IronDark); Paint(r, C(52.1f), C(52.6f), C(36.3f), C(36.7f), L(G), IronDark);
        Hazard(r, C(49), C(54), C(38) - 70, C(38), L(G)); Hazard(r, C(49), C(49) + 70, C(35), C(38) - 70, L(G)); Hazard(r, C(54) - 70, C(54), C(35), C(38) - 70, L(G));
        foreach (var x in new[] { 48.4f, 55.4f }) WallLamp(r, V(C(x), L(19), C(35)), true);
        foreach (var x in new[] { 33.5f, 37.5f }) WallLamp(r, V(C(x), L(13.4f), C(40)), true);

        // ---- the egg mechanic's bench: clockwork eggs whole and open, cogs sorted into trays, a lamp; the farm's crates beside it, empty
        BenchOfEggs(r, C(42), C(55), C(46), C(57) - 30, L(F));
        r.Stop(42, 45, F, F + 5, 55, 56);
        for (var k = 0; k < 3; k++) EggCrate(r, C(39) + 60, L(F) + (k == 2 ? 330 : 0), C(53) + 40 + (k % 2) * 640, k);
        r.Stop(39, 40, F, F + 3, 53, 55);
        // ... and the stoker's corner: a bunker of slack for a cold start, his shovel in it
        r.Add(Planks(Wood * 0.8f), PBox.Of(C(33) + 20, L(F), C(52), C(33) + 70, L(F) + 420, C(56), 6)); r.Add(Planks(Wood * 0.8f), PBox.Of(C(33) + 20, L(F), C(51) + 460, C(35) + 200, L(F) + 420, C(52), 6));
        r.Add(Planks(Wood * 0.8f), PBox.Of(C(33) + 20, L(F), C(56) - 60, C(35) + 200, L(F) + 420, C(56), 6));
        for (var k = 0; k < 44; k++)
        {
            float a = Tex.Rand(k, 3), b = Tex.Rand(k, 5), h = (1 - a) * 330;
            r.Add((p, n) => new Vector3(44, 44, 50) * (0.7f + 0.8f * Tex.Rand((int)(p.X / 30), (int)(p.Z / 30), (int)(p.Y / 30))), PBall.Of(V(C(33) + 130 + a * 960, L(F) + h * 0.8f, C(52) + 120 + b * 1720), V(150, 110, 140)));
        }
        r.Add(Tex.Plain(Tan), PRound.Along(V(C(34.6f), L(F) + 260, C(53.4f)), V(C(35.3f), L(F) + 900, C(53.0f)), 18));
        r.Stop(33, 35, F, F + 5, 51, 56);

        // ---- the ways out
        WayOut(r, PumpHall, 15360, 15872, 2304, 4352, 22016, 23552, 30208, 512, 24064, 0, 0, 0, 0, 1);
        WayOut(r, CrackingHall, 25600, 27136, 3840, 5632, 17408, 17920, 9216, 256, 24576, 0, 0, 0, 0, 1);
        Leaves(r, w, 10, 11, true); Leaves(r, w, 12, 13, false);
        r.Start = (16100, T * 256, 22700, 1024);

        // ---- the jets, the places asked for
        foreach (var j in BoilerJets()) r.Add(j);
        // (right at the door: whoever walks into the vents from any side is blown out before he is there)
        r.Sense(DoorMat, C(50.1f), C(52.9f), L(G), L(G) + 1500, C(34.6f), C(36.2f));
        r.Sense(OnGallery, C(48), C(59), L(G), L(G) + 1500, C(37), C(42) - 1);
        r.Sense(OnLift, C(52) + 60, C(54) - 60, L(F) - 100, L(G) + 1500, C(42), C(44) - 1);
        r.Sense(OnBoilerFloor, C(33), C(59), L(F), L(F) + 1500, C(44), C(57));

        // ---- the wheels, the lift, its pawl
        Stand(r, C(38.5f), L(T), C(42.5f), Copper); r.Stop(38, 38, T, T + 6, 42, 42);
        Stand(r, C(56.5f), L(G), C(35.5f), Copper); r.Stop(56, 56, G, G + 6, 35, 35);
        WheelAt(r, w, "x", C(38.5f), L(T), C(42.5f)); WheelAt(r, w, "y", C(56.5f), L(G), C(35.5f));
        int low = r.Point(C(53), L(F) + RefineryProps.LiftThick, C(43)), high = r.Point(C(53), L(G), C(43));
        var lift = RefineryProps.Actor(w.Game, RefineryProps.Lift, C(53), L(F) + RefineryProps.LiftThick, C(43), stops: true, moves: true);
        r.Put(lift, $@"void comportement_0()
{{
    if ({DoorMat} == zone_obj(0) || {OnGallery} == zone_obj(0))
    {{
        set_var_cube({LiftAt}, {LiftUp});
        set_track(label_30);
    }}
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    swif (1 == action())
    {{
        if ({OnLift} == zone_obj(0))
        {{
            if ({LiftLow} == var_cube({LiftAt}) && (2 <= var_game({Plant}) || 1 == var_cube({SteamToLift})))
            {{
                set_var_cube({LiftAt}, {LiftGoes});
                set_track(label_10);
            }}
            else if ({LiftUp} == var_cube({LiftAt}) && (2 <= var_game({Plant}) || 0 == var_cube({PawlDropped})))
            {{
                set_var_cube({LiftAt}, {LiftGoes});
                set_track(label_20);
            }}
        }}
    }}
    if ({LiftUp} == var_cube({LiftAt}) && {OnBoilerFloor} == zone_obj(0))
    {{
        set_var_cube({LiftAt}, {LiftGoes});
        set_track(label_20);
    }}
    if ({LiftLow} == var_cube({LiftAt}) && {OnGallery} == zone_obj(0))
    {{
        set_var_cube({LiftAt}, {LiftGoes});
        set_track(label_10);
    }}
    if ({LiftGoes} == var_cube({LiftAt}))
    {{
        if (11 == l_track())
        {{
            set_var_cube({LiftAt}, {LiftUp});
        }}
        if (21 == l_track())
        {{
            set_var_cube({LiftAt}, {LiftLow});
        }}
    }}
}}
", $"label(0);\nstop();\n\nlabel(10);\nsample_always(775);\nspeed(900);\ngoto_point_3d({high});\nspeed(0);\nsample_stop(775);\n\nlabel(11);\nstop();\n\nlabel(20);\nsample_always(775);\nspeed(900);\ngoto_point_3d({low});\nspeed(0);\nsample_stop(775);\n\nlabel(21);\nstop();\n\nlabel(30);\npos_point({high});\n\nlabel(31);\nstop();\n", "lift");
        r.Put(RefineryProps.Actor(w.Game, RefineryProps.PawlUp, C(51.5f), L(G), C(42.6f)), $@"void comportement_0()
{{
    if ({LiftUp} == var_cube({LiftAt}) && (1 == var_cube({PawlDropped}) || 2 <= var_game({Plant})))
    {{
        body({RefineryProps.PawlDown});
    }}
    else
    {{
        body({RefineryProps.PawlUp});
    }}
}}
");
        // ---- the lamp by the door: whether the vents blow
        r.Put(RefineryProps.Actor(w.Game, RefineryProps.LampRed, C(48.4f), L(G) + 900, C(35) + 60), $@"void comportement_0()
{{
    if ({ReliefBlows})
    {{
        body({RefineryProps.LampRed});
    }}
    else
    {{
        body({RefineryProps.LampGreen});
    }}
}}
");
        r.Add(Tex.Plain(Iron), PBox.Of(C(48.4f) - 110, L(G) + 850, C(35), C(48.4f) + 110, L(G) + 900, C(35) + 150, 10));
        // ---- the hall's own script, on the lift's dial's needle (at the door he is through: past the vents, or in by it, from the Cracking
        // Hall -- so the vents don't blow before this script has had its say: the jet is off as the scene begins)
        r.Put(RefineryProps.Actor(w.Game, RefineryProps.SmallNeedle, C(55.6f), L(7.2f), C(43) + 100), $@"void comportement_0()
{{
    if ({DoorMat} == zone_obj(0) && 2 > var_game({Plant}))
    {{
        {Passed(2)}
    }}
{JetFollows(ReliefJet, ReliefBlows)}{JetFollows(WhistleJet, $"2 > var_game({Plant}) && {LiftUp} == var_cube({LiftAt}) && 1 == var_cube({PawlDropped})")}    if (2 <= var_game({Plant}) || 1 == var_cube({SteamToLift}))
    {{
        body({RefineryProps.SmallNeedle + 3});
    }}
    else
    {{
        body({RefineryProps.SmallNeedle});
    }}
}}
", tag: "mind");
        (r.HeroLife, r.HeroTrack) = Hands(new (string, int, string?, string)[]
        {
            ("x", WheelReach, null, $"                if (2 > var_game({Plant}))\n                {{\n{Flip(SteamToLift)}                }}\n"),
            ("y", WheelReach, null, $"                if (2 > var_game({Plant}))\n                {{\n{Flip(PawlDropped)}                }}\n"),
        });

        // ---- the stoker by his fires; the egg mechanic behind his bench
        Somebody(r, "stoker", RefineryPeople.Stoker, C(50.2f), L(F), C(48.2f), 512,
            Either($"2 <= var_game({Plant})", Say(w, RefineryLine.StokerDone, 4),
                Either($"1 == var_cube({SteamToLift}) || 1 == var_cube({BoilerHeard})", Say(w, RefineryLine.StokerPawl, 5) + $"                    set_var_cube({BoilerHeard}, 0);\n",
                    Say(w, RefineryLine.StokerSteam, 5) + $"                    set_var_cube({BoilerHeard}, 1);\n", 4)));
        Somebody(r, "eggs", RefineryPeople.EggMechanic, C(43.6f), L(F), C(54.3f), 0,
            Either($"{RaceTrackStory.HensDown} <= var_game({RaceTrackStory.QHens})", Say(w, RefineryLine.EggCrates, 4), Say(w, RefineryLine.EggNone, 4)));

        CrawlHole(r, F, MessRoom);
        View(r, 1, 30, 60, 1, 24, 34, 58, 47, 8, 46);
        return r;
    }
    // (whether the vents blow: the steam not sent to the lift, or the lift full at the top and not on its pawl)
    private static string ReliefBlows => $"2 > var_game({Plant}) && (0 == var_cube({SteamToLift}) || ({LiftUp} == var_cube({LiftAt}) && 0 == var_cube({PawlDropped})))";

    private static void BenchOfEggs(RefineryRoom r, float x0, float z0, float x1, float z1, float y)
    {
        r.Add(Planks(Wood), PBox.Of(x0, y + 390, z0, x1, y + 446, z1, 10));
        foreach (var x in new[] { x0 + 70, x1 - 70 }) foreach (var z in new[] { z0 + 60, z1 - 60 }) r.Add(Tex.Plain(Wood * 0.7f), PBox.Of(x - 44, y, z - 44, x + 44, y + 390, z + 44, 8));
        r.Add(Planks(Wood * 0.75f), PBox.Of(x0 + 60, y + 90, z0 + 60, x1 - 60, y + 130, z1 - 60, 8));
        var top = y + 446;
        Vector3 shell = new(196, 176, 120), blue = new(120, 150, 176);
        // (the sorting trays: cogs by their size)
        for (var t = 0; t < 3; t++)
        {
            float tx = x0 + 150 + t * 400, tz = z1 - 330;
            r.Add(Tex.Plain(IronDark), PBox.Of(tx, top, tz, tx + 330, top + 26, tz + 240, 6)); r.Add(Tex.Plain(Deep), PBox.Of(tx + 18, top + 20, tz + 18, tx + 312, top + 30, tz + 222, 4));
            var n = 6 - t; var s = 26 + t * 14;
            for (var k = 0; k < n; k++) Cog(r, V(tx + 60 + (k % 3) * 100 + Tex.Rand(k, t) * 20, top + 30, tz + 66 + k / 3 * 100), s, k % 2 == 0 ? Brass : Copper);
        }
        // (the eggs: whole, and open on their stand)
        for (var k = 0; k < 4; k++) Egg(r, V(x0 + 180 + k * 160, top, z0 + 170 + (k & 1) * 60), false, k % 2 == 0 ? shell : blue);
        foreach (var (ex, k) in new[] { (x0 + 960, 0), (x0 + 1200, 1) }) { r.Add(Tex.Plain(Iron), PRound.Of(V(ex, top, z0 + 220), 62, 30, 40)); Egg(r, V(ex, top + 24, z0 + 220), true, k == 0 ? shell : blue, 92); }
        r.Add(Brushed(shell), new[] { (Prim)PBall.Of(V(x0 + 1080, top, z0 + 360), V(74, 60, 74)), PHalf.Of(V(0, top, 0), -Vector3.UnitY) });
        // (his lamp, on its arm)
        var foot = V(x1 - 180, top, z0 + 130);
        r.Add(Tex.Plain(IronDark), PRound.Of(foot, 74, 24)); r.Add(Brushed(Brass), PRound.Along(foot, foot + V(-20, 330, 40), 14)); r.Add(Brushed(Brass), PRound.Along(foot + V(-20, 330, 40), foot + V(-220, 400, 130), 14));
        r.Add(Tex.Plain(Green), PRound.Of(foot + V(-240, 330, 140), 100, 90, 34)); r.Glow(Tex.Plain(new(255, 232, 160)), 1.1f, PRound.Of(foot + V(-240, 318, 140), 78, 14));
        r.Lamps.Add(new BrickBake.PointLamp(foot + V(-240, 280, 150), new Vector3(0.9f, 0.8f, 0.5f), 700));
    }
    // a farm's crate: open slats, straw in it, an egg left in one
    private static void EggCrate(RefineryRoom r, float x, float y, float z, int k)
    {
        const float W = 820, H = 320, D = 560;
        foreach (var s in new[] { 0f, 110, 220 })
        {
            r.Add(Planks(Tan), PBox.Of(x, y + s, z + D - 30, x + W, y + s + 84, z + D, 5)); r.Add(Planks(Tan), PBox.Of(x + W - 30, y + s, z, x + W, y + s + 84, z + D, 5));
            r.Add(Planks(Tan), PBox.Of(x, y + s, z, x + W, y + s + 84, z + 30, 5)); r.Add(Planks(Tan), PBox.Of(x, y + s, z, x + 30, y + s + 84, z + D, 5));
        }
        foreach (var (cx, cz) in new[] { (x, z), (x + W - 60, z), (x, z + D - 60), (x + W - 60, z + D - 60) }) r.Add(Tex.Plain(Wood), PBox.Of(cx, y, cz, cx + 60, y + H, cz + 60, 5));
        r.Add((p, n) => new Vector3(196, 164, 84) * (0.55f + 0.6f * Tex.Noise(new(p.X * 3, p.Y, p.Z), 40)), PBox.Of(x + 30, y, z + 30, x + W - 30, y + 170, z + D - 30, 20));
        if (k == 1) Egg(r, V(x + 300, y + 150, z + 260), false, new(196, 176, 120));
    }
}

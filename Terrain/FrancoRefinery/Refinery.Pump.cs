using LBAAssembler.Terrain.BuTemple;
using static LBAAssembler.Terrain.FrancoRefinery.RefineryKit;

namespace LBAAssembler.Terrain.FrancoRefinery;

// Hall 1, the Pump Hall (scene 140): turn the right wheels. Gazogem comes up from the wells here. In by the yard's two doors (or the tunnels')
// on the high west gallery; a catwalk runs out from it over the tanks, a stair goes down to the pump floor; the door to the Boiler House is
// across it, past a low pipe with three joints -- A, B and C, from the west -- that blow up through the floor across the only way. Wheel 1 (on the catwalk) turns A and B
// together, wheel 2 (on the catwalk) B and C, wheel 3 (on the floor, by the stair's foot) A alone: each one shut blows, each one blowing
// shuts. The dial on the north wall counts those that blow, and each has a lamp, red or green, so the whole of it is seen from the catwalk.
// All three blow at the start: wheel 2 and wheel 3 do it, and so do other ways round; every turn turned again is undone. Through to the
// far door, the joints are mended for good (401 = 1).
internal static partial class Refinery
{
    // (the scene's variables: each joint, 1 while it blows; its zone's number is the same; who has been told what)
    private const int JointA = 10, JointB = 11, JointC = 12, PumpHeard = 13;
    private const int PumpFloor = 2, PumpGallery = 14;

    private static IEnumerable<SteamJet> PumpJets() => new[] { (JointA, 50f), (JointB, 53), (JointC, 56) }.Select(j =>
        new SteamJet(j.Item1, C(j.Item2 - 1), C(j.Item2 + 1) - 1, L(PumpFloor), 3300, C(52), C(58) - 1, true, 0, 0, false, 35,
            (C(j.Item2), L(PumpFloor) + 30, C(52.8f)), (C(j.Item2), L(PumpFloor) + 30, C(54.7f)), (C(j.Item2), L(PumpFloor) + 30, C(56.6f))));

    private static RefineryRoom Pumps(Works w)
    {
        var r = new RefineryRoom(PumpHall, "Pump Hall", w.Library);
        var old = w.Old(PumpHall);
        const int F = PumpFloor, G = PumpGallery;

        // ---- the west gallery, its wall with the yard's two doors as they were, its back wall
        r.Floor(25, 32, 44, 57, G, foot: F);
        r.Copy(old, 24, 24, G - 1, 23, 44, 57);
        r.WallNorth(25, 33, 43, G - 1, 23);
        r.Pillar(24, 43, G - 1, 23);
        r.RimX(25, 32, 58, G, F); r.RimCorner(24, 58, G, F); r.RimCorner(33, 58, G, F);
        r.RimZ(33, 44, 47, G, F); r.RimZ(33, 50, 54, G, F); r.RimCorner(33, 57, G, F);
        r.FaceEast(33, 48, 49, F, G - 2); r.FaceEast(33, 55, 56, F, G - 3);
        r.RailAlongX(25, 32, 58, G);
        r.RailAlongZ(33, 44, 47, G); r.RailAlongZ(33, 50, 54, G);
        r.Lamp(33, G, 57); r.Lamp(24, G, 58);

        // ---- the machine floor: the tanks' bay under the catwalk, the pumps' behind a railing, the pump floor before them
        r.Floor(34, 44, 36, 57, F, dark: true, foot: 1);
        r.Floor(45, 59, 36, 45, F, dark: true, foot: 1);
        r.Floor(45, 59, 46, 57, F, foot: 1);
        r.WallNorth(33, 60, 35, F - 1, 13);
        r.WallWest(33, 36, 43, F - 1, 12);
        r.RimZ(60, 36, 45, F, 1); r.RimZ(60, 52, 57, F, 1); r.RimCorner(60, 58, F, 1);
        r.RimX(34, 59, 58, F, 1);
        r.Copy(old, 60, 60, 1, 11, 46, 51);
        r.RailAlongX(46, 59, 45, F);
        r.RailAlongZ(45, 45, 49, F); r.RailAlongZ(45, 52, 54, F);
        r.RailAlongX(45, 59, 58, F); r.RailAlongZ(60, 52, 57, F); r.RailAlongZ(60, 36, 45, F);
        r.Lamp(60, F, 58);

        // ---- the catwalk over the tanks: plates on three columns, a rim and a railing round it, the two wheels in the railing's place
        r.Floor(33, 47, 48, 49, G, foot: G);
        r.RimX(34, 47, 50, G, G); r.RimX(34, 47, 47, G, G); r.RimZ(48, 48, 49, G, G); r.RimCorner(48, 47, G, G); r.RimCorner(48, 50, G, G);
        r.RailAlongX(34, 47, 50, G); r.RailAlongZ(48, 47, 50, G);
        r.RailAlongX(34, 37, 47, G); r.RailAlongX(39, 43, 47, G); r.RailAlongX(45, 47, 47, G);
        foreach (var x in new[] { 36.5f, 41.5f, 45.5f }) Column(r, C(x), C(48.6f), L(F), L(G - 1));
        Hazard(r, C(47), C(48) - 20, C(48), C(50), L(G));

        // ---- the stair, falling east, a cheek with a railing either side
        r.StairsEast(33, 44, 55, 56, G, F);
        CheekX(r, C(34), C(45), L(G - 1), L(F), C(57) + 96, L(F));
        CheekX(r, C(33) + 40, C(45), L(G), L(F), C(55) - 96, L(F));
        for (var x = 33; x <= 44; x++) { r.Stop(x, x, G - 1 - (x - 33), G + 5 - (x - 33), 57, 57); r.Stop(x, x, G - 1 - (x - 33), G + 5 - (x - 33), 54, 54); }

        // ---- three storage tanks, and the pipes from them
        Tank(r, C(35.9f), C(39.2f), L(F), 830, 2050, Teal, Red, 0.8f);
        Tank(r, C(39.7f), C(39.2f), L(F), 830, 2050, Teal, Yellow, 0.55f);
        Tank(r, C(43.5f), C(39.2f), L(F), 830, 2050, Teal, Cream, 0.35f);
        Pipe(r, 92, Red, true, true, V(C(34.4f), L(12), C(36.5f)), V(C(58.8f), L(12), C(36.5f)));
        foreach (var x in new[] { 35.9f, 39.7f, 43.5f }) Pipe(r, 70, Red, true, true, V(C(x), L(9), C(41.0f)), V(C(x), L(3.4f), C(41.9f)), V(C(x), L(3.4f), C(44.6f)), V(C(x), L(F), C(44.6f)));
        // ---- two pumps, their flywheels turning
        foreach (var (x, tag) in new[] { (50.0f, "wheel1"), (55.0f, "wheel2") })
        {
            Pump(r, C(x), C(41.0f), L(F), Olive);
            Pipe(r, 78, Red, true, true, V(C(x) - 60, L(11.9f), C(36.6f)), V(C(x) - 60, L(5.5f), C(36.6f)), V(C(x) - 60, L(5.5f), C(39.6f)));
            Pipe(r, 78, Red, true, true, V(C(x), L(F) + 560, C(42.6f)), V(C(x), L(F) + 560, C(44.4f)), V(C(x), L(F), C(44.4f)));
            r.Put(RefineryProps.Actor(w.Game, RefineryProps.Flywheel, C(x) + 590, L(F) + 560, C(41.2f)), RefineryRoom.Still, Turning(RefineryProps.Flywheel, x < 52 ? 1 : 2), tag);
        }

        // ---- the low pipe with its three joints, out of the bay; before it, each joint's way up through the floor
        Pipe(r, 175, Red, true, false, V(C(43.5f), L(3.3f), C(46.2f)), V(C(43.5f), L(3.3f), C(51)), V(C(56.9f), L(3.3f), C(51)));
        r.Add(Brushed(Brass), PRound.Along(V(C(56.86f), L(3.3f), C(51)), V(C(57.0f), L(3.3f), C(51)), 205, 170));
        Box(r, V(C(43.5f), L(3.3f), C(46.0f)), 230);
        r.Stop(45, 56, F, F + 7, 50, 51);
        foreach (var x in new[] { 50f, 53f, 56f })
        {
            Box(r, V(C(x), L(3.3f), C(51)), 225);
            // (the branch: out of the joint's south side and down into the floor's duct)
            Pipe(r, 58, Copper, false, true, V(C(x), L(3.5f), C(51) + 200), V(C(x), L(3.5f), C(51.66f)), V(C(x), L(F), C(51.66f)));
            Paint(r, C(x) - 120, C(x) + 120, C(52), C(58) - 40, L(F), IronDark);
            Hazard(r, C(x) - 512, C(x) - 440, C(52), C(58), L(F)); Hazard(r, C(x) + 440, C(x) + 512, C(52), C(58), L(F));
            foreach (var z in new[] { 52.8f, 54.7f, 56.6f }) Nozzle(r, C(x), C(z), L(F));
        }

        // ---- the great dial: how many blow
        Dial(r, C(52), L(8.4f), C(36), 700, 4, 1);
        foreach (var x in new[] { 37.8f, 47.2f, 57.5f }) WallLamp(r, V(C(x), L(9), C(36)), true);
        foreach (var z in new[] { 45f, 50.5f, 56.5f }) WallLamp(r, V(C(25), L(18.4f), C(z)), false);
        foreach (var x in new[] { 27.5f, 30.5f }) WallLamp(r, V(C(x), L(18.4f), C(44)), true);

        // ---- what stands about: the bay's drums, crates by the pumps; the line painted from the doors to the catwalk and the stair
        foreach (var (x, z, c) in new[] { (35.0f, 52.2f, Teal), (35.9f, 52.0f, Teal), (35.4f, 53.0f, Olive), (43.9f, 47.4f, Teal), (58.9f, 37.0f, Teal), (58.0f, 36.9f, Olive), (58.9f, 38.0f, Teal) }) Keg(r, C(x), C(z), L(F), c, c == Olive ? Red : Yellow);
        Crate(r, C(45.4f), L(F), C(36.5f), 560, 440, 480); Crate(r, C(45.5f), L(F) + 440, C(36.6f), 430, 330, 380); Crate(r, C(46.7f), L(F), C(36.6f), 420, 360, 420);
        Keg(r, C(26.0f), C(44.6f), L(G), Teal, Yellow); Keg(r, C(26.9f), C(44.5f), L(G), Olive, Red);
        Way(r, L(G), 60, Yellow, (C(26.2f), C(47.5f)), (C(31.4f), C(47.5f)), (C(31.4f), C(56))); Way(r, L(G), 60, Yellow, (C(26.2f), C(53.5f)), (C(31.4f), C(53.5f)));
        Way(r, L(G), 60, Yellow, (C(31.4f), C(49)), (C(33.8f), C(49))); Way(r, L(G), 60, Yellow, (C(31.4f), C(56)), (C(32.9f), C(56)));

        // ---- the wheels' stands
        Stand(r, C(38.5f), L(G), C(47.5f), Red); Stand(r, C(44.5f), L(G), C(47.5f), Red); Stand(r, C(47), L(F), C(52.45f), Red);
        r.Stop(38, 38, G, G + 6, 47, 47); r.Stop(44, 44, G, G + 6, 47, 47); r.Stop(46, 47, F, F + 6, 52, 52);

        // ---- the ways out
        WayOut(r, Outside, 12288, 12800, 3584, 5632, 23552, 25088, 20480, 1600, 17920, 1, 0, 0, 0, 1);
        WayOut(r, Outside, 12288, 12800, 3584, 5632, 26624, 28160, 22016, 1600, 17920, 1, 0, 0, 0, 1);
        WayOut(r, BoilerHouse, 30720, 31232, 512, 2560, 24064, 25600, 15872, 2304, 22016, 0, 0, 0, 0, 1);
        Leaves(r, w, 9, 10, false); Leaves(r, w, 11, 12, false); Leaves(r, w, 17, 18, false);
        r.Start = (13568, G * 256, 27368, 1024);

        // ---- the jets
        foreach (var j in PumpJets()) r.Add(j);
        r.Sense(1, C(57.2f), C(60), L(F), L(F) + 1500, C(46), C(58));

        // ---- the wheels, the lamps by the joints
        WheelAt(r, w, "one", C(38.5f), L(G), C(47.5f)); WheelAt(r, w, "two", C(44.5f), L(G), C(47.5f)); WheelAt(r, w, "three", C(47), L(F), C(52.45f));
        foreach (var (v, x) in new[] { (JointA, 50f), (JointB, 53f), (JointC, 56f) })
            r.Put(RefineryProps.Actor(w.Game, RefineryProps.LampRed, C(x), L(3.3f) + 235, C(51)), $@"void comportement_0()
{{
    if (1 == var_cube({v}))
    {{
        body({RefineryProps.LampRed});
    }}
    else
    {{
        body({RefineryProps.LampGreen});
    }}
}}
");
        // ---- the hall's own script, on the dial's needle: the joints as they are, for his progress (by the far door he is through: past all
        // three, or in by it, from the Boiler House, before they were ever mended)
        r.Put(RefineryProps.Actor(w.Game, RefineryProps.Needle + 3, C(52), L(8.4f), C(36) + 100), $@"void comportement_0()
{{
    if (1 > var_game({Plant}))
    {{
        set_var_cube({JointA}, 1);
        set_var_cube({JointB}, 1);
        set_var_cube({JointC}, 1);
    }}
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    if (1 == zone_obj(0))
    {{
        set_var_cube({JointA}, 0);
        set_var_cube({JointB}, 0);
        set_var_cube({JointC}, 0);
        {Passed(1)}
    }}
{JetFollows(JointA, $"1 == var_cube({JointA})")}{JetFollows(JointB, $"1 == var_cube({JointB})")}{JetFollows(JointC, $"1 == var_cube({JointC})")}{Counted(RefineryProps.Needle, JointA, JointB, JointC)}}}
", tag: "mind");
        string Turn(params int[] joints) => $"                if (1 > var_game({Plant}))\n                {{\n{Flip(joints)}                }}\n";
        (r.HeroLife, r.HeroTrack) = Hands(new (string, int, string?, string)[]
        {
            ("one", WheelReach, null, Turn(JointA, JointB)), ("two", WheelReach, null, Turn(JointB, JointC)), ("three", WheelReach, null, Turn(JointA)),
        });

        // ---- the pump man at the stair's foot, with his spanner
        Somebody(r, "man", RefineryPeople.PumpMan, C(46.3f), L(F), C(57.2f), 1536,
            Either($"1 <= var_game({Plant}) || (0 == var_cube({JointA}) && 0 == var_cube({JointB}) && 0 == var_cube({JointC}))", Say(w, RefineryLine.PumpDry, 4),
                Either($"0 == var_cube({PumpHeard})", Say(w, RefineryLine.PumpCareful, 5) + Say(w, RefineryLine.PumpJoints, 5) + $"                    set_var_cube({PumpHeard}, 1);\n", Say(w, RefineryLine.PumpJoints, 5), 4)), 239);

        // ---- the views: the gallery; from the catwalk the joints as well; the pump floor
        View(r, 1, 25, 33, G - 1, 24, 44, 58, 31, 13, 51);
        View(r, 2, 33, 48, G - 1, 24, 47, 51, 46, 9, 50);
        View(r, 3, 39, 60, 1, 12, 46, 58, 48, 6, 48);
        return r;
    }

    // a wheel that turns by itself, `tenths` of a second to each of its bodies
    private static string Turning(int body, int tenths) =>
        "label(1);\n" + string.Concat(Enumerable.Range(0, RefineryProps.WheelTurns).Select(k => $"body({body + k});\nwait_nb_dizieme({tenths});\n")) + "goto(label_1);\n";
    // a dial's needle at how many of three of the scene's variables are 1
    private static string Counted(int needle, int a, int b, int c)
    {
        string At(int n, string pad) => $"{pad}body({needle + n});\n";
        string On(int v, string pad, string yes, string no) => $"{pad}if (1 == var_cube({v}))\n{pad}{{\n{yes}{pad}}}\n{pad}else\n{pad}{{\n{no}{pad}}}\n";
        return On(a, "    ", On(b, "        ", On(c, "            ", At(3, "                "), At(2, "                ")), On(c, "            ", At(2, "                "), At(1, "                "))),
            On(b, "        ", On(c, "            ", At(2, "                "), At(1, "                ")), On(c, "            ", At(1, "                "), At(0, "                "))));
    }
}

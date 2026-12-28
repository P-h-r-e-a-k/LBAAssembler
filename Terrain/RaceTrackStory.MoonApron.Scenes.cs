using LBAAssembler.Terrain.Moon;

namespace LBAAssembler.Terrain;

// The Moon's crew outside, scene by scene (RaceTrackStory.MoonApron.cs): where each stands or goes and what he does, and how what they work
// with moves. Positions are each scene's own units, laid out against the island's heights, its doors, fences and the way the car drives.
internal static partial class RaceTrackStory
{
    // The lighter on Pad A, its lanes' feet to the south; the stack before them, its front to them
    private static readonly (int X, int Y, int Z) ApronShip = (12800, 390, 10600), ApronStack = (12000, 325, 15820);
    private const int ApronPickZ = 13750, ApronTurnZ = 14480, ApronLiftZ = 14300;
    private static readonly (int X, int Y, int Z) ApronBowser = (25000, 390, 17200);
    private const int ApronBagsZ = 13950, ApronBagsWest = 24000, ApronBagsEast = 30000;

    // ---- scene 230: the two pads and the circle and triangle doors
    private static void ApronPadsScene(ApronScene a)
    {
        var s = a.S;
        ApronShared(a, (23300, a.Ground(23300, 13700), 13700), (26000, 900, 14500, 250, 300, 7000));
        ApronCargo(a);
        ApronFuel(a);
        ApronBags(a);

        // the lamp man: from lamp to lamp along the base's wall, each lit with a match on a pole; HAL's work again after, he only looks at them
        double[] lamps = { 25344, 29696, 32000 }; const double lampZ = 12672;
        string Lamp(int k, bool back) => $"anim({ApronMoves.LampStand});\nangle({(back ? 3072 : 1024)});\nanim({ApronMoves.LampWalk});\ngoto_point({a.To((lamps[k + (back ? 1 : -1)], lampZ), (lamps[k], lampZ))});\nanim({ApronMoves.LampStand});\nangle(2048);\npos_point({a.At(lamps[k], lampZ)});\n";
        string Round(int from, string there) => $@"label({from});
pos_point({a.At(lamps[0], lampZ)});
beta(2048);

label({from + 1});
{there}
{Lamp(1, false)}{there}
{Lamp(2, false)}{there}
{Lamp(1, true)}{there}
{Lamp(0, true)}goto(label_{from + 1});
";
        s.Add(a.Person(ApronSuit.LampLit, lamps[0], lampZ, 2048, true), a.Crew(ApronLine.LampHand, ApronLine.LampAwake, ApronLine.LampWon, 1, 11, 11),
            Round(1, $"body({ApronSuit.LampLit});\nanim({ApronMoves.LampBend});\nwait_anim();\nanim({ApronMoves.LampStand});\nwait_nb_second(1);") + "\n" +
            Round(11, $"body({ApronSuit.LampPole});\nanim({ApronMoves.LampStand});\nwait_nb_second(7);"), "lampman");

        // the marshal at the edge of Pad A: her wands at whatever moves -- at whoever comes, by turns at the sky -- and down once it's done
        s.Add(a.Person(ApronSuit.Marshal, 15600, 13300, 480), a.Crew(ApronLine.MarshalHand, ApronLine.MarshalAwake, ApronLine.MarshalWon, 1, 1, 11, post: (PostToMarshal, ApronLine.MarshalPost)),
            $@"label(1);
anim({ApronMoves.WaveOn});
wait_nb_second(5);
wait_anim();
anim({ApronMoves.WandsLow});
wait_nb_second(3);
face_twinsen(-1);
anim({ApronMoves.WaveOn});
wait_nb_second(4);
wait_anim();
anim({ApronMoves.WandsLow});
angle(480);
anim({ApronMoves.WandSky});
wait_nb_second(4);
wait_anim();
goto(label_1);

label(11);
anim({ApronMoves.WandsLow});
angle(480);
stop();
", "marshal");

        // the lights round Pad B; the scanner on the triangle door's roof
        s.Add(a.Thing(ApronThings.PadLightsOff, 21248, 390, 16690), a.Comes(ApronLamps, ApronThings.PadLightsOn, ApronThings.Chase));
        s.Add(a.Thing(ApronThings.ScannerOff, 30910, 3325, 10200, 2700), a.Comes(ApronScanners, ApronThings.ScannerOn, ApronThings.DishTurn));
        a.Post(MoonBaseProps.PostMarshal, 15930, 13000, 900, PostToMarshal);
    }

    // The cargo lighter on Pad A: its crates come down two lanes; a man at each carries them to the stack, up to the second and the third
    // course, each his own half of it. HAL awake, his lifter does the one's lane and half; that man stands with his arms folded, and the
    // other holds the crate he had in his hands
    private static void ApronCargo(ApronScene a)
    {
        var s = a.S; var (ship, stack) = (ApronShip, ApronStack);
        int left = s.Var++, right = s.Var++;
        s.Add(a.Thing(ApronThings.LighterDark, ship.X, ship.Y, ship.Z), a.Blinks(ApronThings.LighterDark, ApronThings.LighterLit), null, "ship");
        s.Add(a.Thing(ApronThings.StackBase, stack.X, stack.Y, stack.Z), BuStill);
        // the crates on the lanes: the next one down a little after the last is taken, a knock as it stops
        var crate = $"label(3);\nbody({ApronThings.ChuteCrate});\nanim({ApronThings.AtFoot});\nstop();\n\nlabel(4);\nno_body();\nwait_nb_dizieme(22);\n\nlabel(5);\nbody({ApronThings.ChuteCrate});\nanim({ApronThings.SlideDown});\nwait_anim();\nsample(510);\ngoto(label_3);\n";
        const string laid = "void comportement_0()\n{\n    set_track(label_3);\n    set_comportement(comportement_1);\n}\n\nvoid comportement_1()\n{\n";
        const string taken = "    swif ({0} == l_track_obj({{a:{1}}}))\n    {{\n        set_track(label_4);\n    }}\n";
        s.Add(a.Thing(ApronThings.ChuteCrate, ship.X - ApronThings.LaneX, ship.Y, ship.Z, 0, false, ApronThings.AtFoot), laid + string.Format(taken, 4, "loader") + "}\n", crate, "crateA");
        s.Add(a.Thing(ApronThings.ChuteCrate, ship.X + ApronThings.LaneX, ship.Y, ship.Z, 0, false, ApronThings.AtFoot), laid + string.Format(taken, 4, "tyres") + string.Format(taken, 8, "lifter") + "}\n", crate, "crateB");
        // the stack's two halves, by how many each has up -- as he comes, by hand one and two, awake three (the fourth is in the loader's
        // hands) and one; full, they are cleared again when nobody is looking
        string Half(int count, int body, int hand, int awake) => $@"void comportement_0()
{{
    if ({ApronMachines} <= var_game({ApronVar}))
    {{
        set_var_cube({count}, {awake});
    }}
    else
    {{
        set_var_cube({count}, {hand});
    }}
    set_comportement(comportement_1);
}}

void comportement_1()
{{
{string.Concat(Enumerable.Range(0, 5).Select(k => $"    swif ({k} == var_cube({count}))\n    {{\n        {(k == 0 ? "no_body();" : $"body({body + k - 1});")}\n    }}\n"))}    if (4 == var_cube({count}) && 0 == object_displayed({{a:stack}}))
    {{
        set_var_cube({count}, 0);
    }}
}}
";
        s.Add(a.Thing(ApronThings.StackLeft, stack.X, stack.Y, stack.Z), Half(left, ApronThings.StackLeft, 1, 3), null, "stack");
        s.Add(a.Thing(ApronThings.StackRight + 1, stack.X, stack.Y, stack.Z), Half(right, ApronThings.StackRight, 2, 1));

        // where a load's bearer stands to set it on its place
        (double X, double Z) Before(bool r, int k) => (stack.X + ApronThings.Slot(r, k).X, stack.Z + ApronThings.Slot(r, k).Z - ApronThings.ForkReach);
        // a loader's round: to the lane, a crate up, to the stack with it, on, and back. Labels: 1 his place, 2 waiting for a crate, 4 it is in
        // his hands, 5 waiting to go, 10 and on a place each: +1 it is on the stack, +2 his hands are off it
        string Loader(double laneX, bool r)
        {
            (double X, double Z) pick = (laneX, ApronPickZ); var t = new System.Text.StringBuilder();
            t.Append($@"label(1);
pos_point({a.At(pick.X, pick.Z)});
beta(2048);
body({ApronSuit.Loader});

label(2);
anim({ApronMoves.Stand});
stop();

label(3);
anim({ApronMoves.BendEmpty});
wait_anim();

label(4);
body({ApronSuit.LoaderCrate});
anim({ApronMoves.CrateUp});
wait_anim();
anim({ApronMoves.CarryStand});

label(5);
stop();

");
            for (var k = 0; k < 4; k++)
            {
                var at = Before(r, k); (double X, double Z) turn = (at.X, ApronTurnZ);
                t.Append($@"label({10 + 10 * k});
anim({ApronMoves.CarryStand});
angle({ApronScene.Heading(pick, turn)});
anim({ApronMoves.CarryWalk});
goto_point({a.To(pick, turn)});
anim({ApronMoves.CarryStand});
angle(0);
anim({ApronMoves.CarryWalk});
goto_point({a.To(turn, at)});
pos_point({a.At(at.X, at.Z)});
anim({(k < 2 ? ApronMoves.SetTwo : ApronMoves.SetThree)});
wait_anim();

label({11 + 10 * k});
wait_nb_dizieme(1);

label({12 + 10 * k});
body({ApronSuit.Loader});
anim({(k < 2 ? ApronMoves.LeaveTwo : ApronMoves.LeaveThree)});
wait_anim();
anim({ApronMoves.Stand});
angle({ApronScene.Heading(at, pick)});
anim({ApronMoves.Walk});
goto_point({a.To(at, pick)});
anim({ApronMoves.Stand});
angle(2048);
pos_point({a.At(pick.X, pick.Z)});
goto(label_2);

");
            }
            return t.ToString();
        }
        string Rounds(string crateName, int count, bool goes) => $@"    if (2 == l_track() && 3 == l_track_obj({{a:{crateName}}}))
    {{
        set_track(label_3);
    }}
{(goes ? $@"    if (5 == l_track())
    {{
{string.Concat(Enumerable.Range(0, 4).Select(k => $"        if ({k} == var_cube({count}))\n        {{\n            set_track(label_{10 + 10 * k});\n        }}\n"))}    }}
" : "")}{string.Concat(Enumerable.Range(0, 4).Select(k => $"    swif ({11 + 10 * k} == l_track())\n    {{\n        set_var_cube({count}, {k + 1});\n    }}\n"))}";
        double laneA = ship.X - ApronThings.LaneX, laneB = ship.X + ApronThings.LaneX;
        // (side by side, both near enough to be asked, they answer by turns: the first of a scene's actors spoke for both. `other`: it is the
        // second's turn, and he is near)
        int last = s.Var++, other = s.Var++;
        var turns = $"    if ({ApronReach} > distance(0) && 1 == var_cube({last}))\n    {{\n        set_var_cube({other}, 1);\n    }}\n    else\n    {{\n        set_var_cube({other}, 0);\n    }}\n";
        // (the first: awake he carries his last one through, then keeps the next in his hands where he stands.)
        s.Add(a.Person(ApronSuit.Loader, laneA, ApronPickZ, 2048, true), a.Crew(ApronLine.LoaderHand, ApronLine.LoaderLater, ApronLine.LoaderLater, 1, 60, 60, 61, Rounds("crateA", left, true), Rounds("crateA", left, false), "5 == l_track()", also: $" && 0 == var_cube({other})", then: $" set_var_cube({last}, 1);"),
            Loader(laneA, false) + $@"label(60);
pos_point({a.At(laneA, ApronPickZ)});
beta(2048);
body({ApronSuit.LoaderCrate});
anim({ApronMoves.CarryStand});

label(61);
stop();
", "loader");
        // (the second: his crate put down, he goes and stands by the lifter's way with his arms folded)
        (double X, double Z) watch = (14050, 13250);
        s.Add(a.Person(ApronSuit.Loader, laneB, ApronPickZ, 2048, true), a.Crew(ApronLine.TyresHand, ApronLine.TyresLater, ApronLine.TyresLater, 1, 71, 71, 70, turns + Rounds("crateB", right, true), turns, "2 == l_track()", then: $" set_var_cube({last}, 0);"),
            Loader(laneB, true) + $@"label(70);
anim({ApronMoves.Stand});
angle({ApronScene.Heading((laneB, ApronPickZ), watch)});
anim({ApronMoves.Walk});
goto_point({a.To((laneB, ApronPickZ), watch)});

label(71);
pos_point({a.At(watch.X, watch.Z)});
body({ApronSuit.Loader});
anim({ApronMoves.Stand});
angle(3500);

label(72);
anim({ApronMoves.ArmsFolded});
wait_nb_second(9);
wait_anim();
anim({ApronMoves.OnHeels});
wait_nb_second(6);
wait_anim();
goto(label_72);
", "tyres");

        // the lifter, HAL's: dead by the lane till he has it again. Its ways are straight lines at one pace, its turns on the spot
        (double X, double Z) park = (13950, 14600), home = (laneB, ApronLiftZ), fork = (laneB, ApronPickZ);
        const string slow = "speed(80);\n"; var pace = $"speed({ApronThings.LifterPace});\n"; var creep = $"speed({ApronThings.LifterPace / 2});\n";
        var lift = new System.Text.StringBuilder($@"label(1);
pos_point({a.At(park.X, park.Z)});
beta(2560);
body({ApronThings.LifterDead});
anim({ApronThings.ForkLow});
stop();

label(2);
body({ApronThings.LifterEmpty});
sample(552);
wait_nb_second(2);
{slow}angle({ApronScene.Heading(park, home)});
{pace}anim({ApronThings.RollLow});
goto_point_3d({a.At(home.X, home.Z)});
goto(label_5);

label(3);
pos_point({a.At(home.X, home.Z)});
beta(2048);
body({ApronThings.LifterEmpty});

label(5);
anim({ApronThings.ForkLow});
{slow}angle(2048);

label(6);
stop();

label(7);
{pace}anim({ApronThings.RollLow});
goto_point_3d({s.Pt(fork.X, ship.Y, fork.Z)});
anim({ApronThings.ForkLow});
wait_nb_dizieme(3);

label(8);
body({ApronThings.LifterLoaded});
anim({ApronThings.ForkPick});
wait_anim();
anim({ApronThings.BackHigh});
goto_point_3d({a.At(home.X, home.Z)});
anim({ApronThings.ForkCarry});

label(9);
stop();

");
        for (var k = 0; k < 4; k++)
        {
            var at = Before(true, k); (double X, double Z) turn = (at.X, ApronTurnZ); var third = k > 1;
            lift.Append($@"label({10 + 10 * k});
{slow}angle({ApronScene.Heading(home, turn)});
{pace}anim({ApronThings.RollHigh});
goto_point_3d({a.At(turn.X, turn.Z)});
anim({ApronThings.ForkCarry});
{slow}angle(0);
anim({(third ? ApronThings.ForkThree : ApronThings.ForkTwo)});
wait_anim();
{creep}anim({(third ? ApronThings.RollThree : ApronThings.RollTwo)});
goto_point_3d({s.Pt(at.X, stack.Y, at.Z)});
sample(510);

label({11 + 10 * k});
wait_nb_dizieme(1);

label({12 + 10 * k});
body({ApronThings.LifterEmpty});
anim({(third ? ApronThings.BackThree : ApronThings.BackTwo)});
goto_point_3d({a.At(turn.X, turn.Z)});
anim({(third ? ApronThings.ForkFromThree : ApronThings.ForkFromTwo)});
wait_anim();
anim({ApronThings.ForkLow});
{slow}angle({ApronScene.Heading(turn, home)});
{pace}anim({ApronThings.RollLow});
goto_point_3d({a.At(home.X, home.Z)});
goto(label_5);

");
        }
        s.Add(a.Thing(ApronThings.LifterDead, park.X, a.Ground(park.X, park.Z), park.Z, 2560, true, ApronThings.ForkLow), $@"void comportement_0()
{{
    if ({ApronMachines} <= var_game({ApronVar}))
    {{
        set_track(label_3);
        set_comportement(comportement_2);
    }}
    else
    {{
        set_track(label_1);
        set_comportement(comportement_1);
    }}
}}

void comportement_1()
{{
    if ({ApronMachines} <= var_game({ApronVar}) && 70 <= l_track_obj({{a:tyres}}))
    {{
        set_track(label_2);
        set_comportement(comportement_2);
    }}
}}

void comportement_2()
{{
    if (6 == l_track() && 3 == l_track_obj({{a:crateB}}) && 4 > var_cube({right}))
    {{
        set_track(label_7);
    }}
    if (9 == l_track())
    {{
{string.Concat(Enumerable.Range(0, 4).Select(k => $"        if ({k} == var_cube({right}))\n        {{\n            set_track(label_{10 + 10 * k});\n        }}\n"))}    }}
{string.Concat(Enumerable.Range(0, 4).Select(k => $"    swif ({11 + 10 * k} == l_track())\n    {{\n        set_var_cube({right}, {k + 1});\n    }}\n"))}}}
", lift.ToString(), "lifter");
    }

    // The bowser by Pad B and the man at its pump: the gauge dead; or the hose down to the Otringal saucer and the drums by him -- a drum short
    // once somebody has been away in the night
    private static void ApronFuel(ApronScene a)
    {
        var s = a.S; var o = ApronBowser;
        s.Add(a.Thing(ApronThings.Bowser, o.X, o.Y, o.Z), BuStill);
        s.Add(a.Thing(ApronThings.PumpDead, o.X, o.Y, o.Z), a.Comes(ApronMachines, ApronThings.PumpOn));
        s.Add(a.Thing(ApronThings.Hose, o.X - 520, o.Y, o.Z + 60, 0, false, ApronThings.HoseRun), $@"void comportement_0()
{{
    no_body();
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    if ({ApronMachines} <= var_game({ApronVar}))
    {{
        body({ApronThings.Hose});
        anim({ApronThings.HoseRun});
        set_comportement(comportement_2);
    }}
}}

void comportement_2()
{{
}}
");
        s.Add(a.Thing(ApronThings.DrumsFull, o.X - 1000, a.Ground(o.X - 1000, o.Z + 1300), o.Z + 1300, 512), $@"void comportement_0()
{{
    if ({HalWon} <= var_game({QHal}))
    {{
        body({ApronThings.DrumsShort});
        set_comportement(comportement_1);
    }}
}}

void comportement_1()
{{
}}
");
        s.Add(a.Person(ApronSuit.FuelHand, o.X, o.Z + 690, 2048), a.Crew(ApronLine.FuelHand, ApronLine.FuelAwake, ApronLine.FuelWon, 1, 2, 2),
            $"label(1);\nanim({ApronMoves.TapGauge});\nstop();\n\nlabel(2);\nanim({ApronMoves.AtPump});\nstop();\n", "fuel");
    }

    // The baggage, to and fro between the triangle door and Pad B: pushed in a barrow; or in the cart that drives itself, its driver walking
    // by it -- it stops half way and won't have it for a moment. After the race the marshal's flags are aboard
    private static void ApronBags(ApronScene a)
    {
        var s = a.S; const double z = ApronBagsZ, zMan = ApronBagsZ - 520, w = ApronBagsWest, e = ApronBagsEast, mid = (ApronBagsWest + ApronBagsEast) / 2.0;
        const string slow = "speed(80);\n"; var pace = $"speed({ApronThings.CartPace});\n"; var y = a.Ground(mid, z) + 10;
        s.Add(a.Thing(ApronThings.CartDead, 25900, a.Ground(25900, 14950), 14950, 1024, true, ApronThings.CartAsleep), $@"void comportement_0()
{{
    if ({HalWon} <= var_game({QHal}))
    {{
        set_track(label_3);
        set_comportement(comportement_3);
    }}
    else if ({ApronMachines} <= var_game({ApronVar}))
    {{
        set_track(label_2);
        set_comportement(comportement_2);
    }}
    else
    {{
        set_track(label_1);
        set_comportement(comportement_1);
    }}
}}

void comportement_1()
{{
    if ({ApronMachines} <= var_game({ApronVar}) && 40 <= l_track_obj({{a:driver}}))
    {{
        body({ApronThings.CartOn});
        set_track(label_4);
        set_comportement(comportement_2);
    }}
}}

void comportement_2()
{{
    if ({HalWon} <= var_game({QHal}))
    {{
        body({ApronThings.CartFlags});
        set_comportement(comportement_3);
    }}
}}

void comportement_3()
{{
}}
", $@"label(1);
body({ApronThings.CartDead});
anim({ApronThings.CartAsleep});
stop();

label(2);
body({ApronThings.CartOn});
goto(label_5);

label(3);
body({ApronThings.CartFlags});
goto(label_5);

label(4);
anim({ApronThings.CartLook});
wait_nb_second(2);
{slow}angle({ApronScene.Heading((25900, 14950), (w, z))});
{pace}anim({ApronThings.CartRoll});
goto_point_3d({s.Pt(w, y, z)});
goto(label_6);

label(5);
pos_point({s.Pt(w, y, z)});
beta(1024);

label(6);
anim({ApronThings.CartLook});
wait_nb_second(6);
{slow}angle(1024);

label(7);
{pace}anim({ApronThings.CartRoll});
goto_point_3d({s.Pt(mid, y, z)});

label(8);
anim({ApronThings.CartShake});
wait_nb_second(4);

label(9);
{pace}anim({ApronThings.CartRoll});
goto_point_3d({s.Pt(e, y, z)});

label(10);
anim({ApronThings.CartLook});
wait_nb_second(6);
{slow}angle(3072);

label(11);
{pace}anim({ApronThings.CartRoll});
goto_point_3d({s.Pt(mid, y, z)});

label(12);
anim({ApronThings.CartShake});
wait_nb_second(3);

label(13);
{pace}anim({ApronThings.CartRoll});
goto_point_3d({s.Pt(w, y, z)});
goto(label_6);
", "cart");
        // (the driver: with the barrow labels 1 to 9; by the cart 40 on, each stretch begun as the cart begins its own)
        string Along(int label, double from, double to) => $"label({label});\nanim({ApronMoves.Stand});\nangle({(to > from ? 1024 : 3072)});\nanim({ApronMoves.Stroll});\ngoto_point({a.To((from, zMan), (to, zMan))});\nanim({ApronMoves.Stand});\nangle({(to > from ? 512 : 3584)});\n\nlabel({label + 1});\nstop();\n\n";
        string Step(int cart, int label) => $"        swif ({cart} == l_track_obj({{a:cart}}))\n        {{\n            set_track(label_{label});\n        }}\n";
        s.Add(a.Person(ApronSuit.Barrow, w, z, 1024, true), a.Crew(ApronLine.BaggageHand, ApronLine.BaggageAwake, ApronLine.BaggageWon, 1, 50, 50, 40, awakeDoes: $"    if (41 <= l_track())\n    {{\n{Step(7, 60)}{Step(9, 62)}{Step(11, 64)}{Step(13, 66)}    }}\n"),
            $@"label(1);
pos_point({a.At(w, z)});
beta(1024);
body({ApronSuit.Barrow});

label(2);
anim({ApronMoves.BarrowWalk});
goto_point({a.To((w, z), (e, z))});
anim({ApronMoves.BarrowStand});
wait_nb_second(5);
anim({ApronMoves.BarrowWalk});
goto_point({a.To((e, z), (e + 500, z + 900))});
goto_point({a.To((e, z + 700), (w, z))});
anim({ApronMoves.BarrowStand});
wait_nb_second(5);
anim({ApronMoves.BarrowWalk});
goto_point({a.To((w, z), (w - 300, z - 800))});
goto(label_2);

label(40);
body({ApronSuit.Driver});
anim({ApronMoves.Stand});
wait_nb_second(1);

label(41);
anim({ApronMoves.Stand});
stop();

label(50);
pos_point({a.At(w, zMan)});
beta(512);
body({ApronSuit.Driver});
anim({ApronMoves.Stand});
goto(label_41);

{Along(60, w, mid)}{Along(62, mid, e)}{Along(64, e, mid)}{Along(66, mid, w)}", "driver");
    }

    // ---- scene 232: the square door, Dispatch
    private static void ApronDispatchScene(ApronScene a)
    {
        var s = a.S;
        ApronShared(a, (9300, a.Ground(9300, 12900), 12900), (10500, 1100, 9000, 200, 3300, 5500));
        // the surveyor and his tripod on the open ground: a look through it, a word in his book
        const int sightBeta = 3584; const double sx = 15500, sz = 5200; var (sin, cos) = Math.SinCos(sightBeta * Math.PI / 2048);
        double tx = sx + sin * ApronThings.SightFrom, tz = sz + cos * ApronThings.SightFrom;
        s.Add(a.Thing(ApronThings.Tripod, tx, a.Ground(tx, tz), tz, sightBeta), BuStill);
        s.Add(a.Person(ApronSuit.Surveyor, sx, sz, sightBeta), a.Crew(ApronLine.SurveyBefore, ApronLine.SurveyBefore, ApronLine.SurveyWon, 1, 1, 1, post: (PostToSurvey, ApronLine.SurveyPost)),
            $"label(1);\nanim({ApronMoves.Sight});\nwait_nb_second(9);\nwait_anim();\nanim({ApronMoves.Notes});\nwait_nb_second(5);\nwait_anim();\ngoto(label_1);\n");
        // the guard's spare rover on its jacks, and the mechanic at its bare hub
        const int roverBeta = 3584; const double rx = 11000, rz = 9300; var (rs, rc) = Math.SinCos(roverBeta * Math.PI / 2048); var m = ApronThings.MechanicAt;
        double mx = rx + m.X * rc + m.Z * rs, mz = rz + m.Z * rc - m.X * rs;
        s.Add(a.Thing(ApronThings.RoverOnJacks, rx, a.Ground(rx, rz), rz, roverBeta), BuStill);
        s.Add(a.Person(ApronSuit.Mechanic, mx, mz, roverBeta + 3072), a.Crew(ApronLine.RoverHand, ApronLine.RoverAwake, ApronLine.RoverWon, 1, 11, 11),
            $"label(1);\nanim({ApronMoves.Spanner});\nstop();\n\nlabel(11);\nanim({ApronMoves.Spanner});\nwait_nb_second(9);\nwait_anim();\nanim({ApronMoves.SpannerRest});\nwait_nb_second(7);\nwait_anim();\ngoto(label_11);\n");
        // the runner: between Dispatch's door and the square one with a chit, bent double at each end; nobody to run for after
        (double X, double Z) p1 = (7424, 12850), p2 = (7424, 8000), p3 = (10900, 4500);
        string Turn((double, double) from, (double, double) to) => $"anim({ApronMoves.Stand});\nangle({ApronScene.Heading(from, to)});\nanim({ApronMoves.Bound});\n";
        s.Add(a.Person(ApronSuit.Runner, p1.X, p1.Z, 2048, true), a.Crew(ApronLine.RunnerHand, ApronLine.RunnerLater, ApronLine.RunnerLater, 1, 21, 21, 20), $@"label(1);
pos_point({a.At(p1.X, p1.Z)});

label(2);
{Turn(p1, p2)}goto_point({a.At(p2.X, p2.Z)});
goto_point({a.To(p2, p3)});
anim({ApronMoves.CatchBreath});
wait_nb_second(5);
{Turn(p3, p2)}goto_point({a.At(p2.X, p2.Z)});
goto_point({a.To(p2, p1)});
anim({ApronMoves.CatchBreath});
wait_nb_second(5);
goto(label_2);

label(20);
anim({ApronMoves.Walk});
goto_point({a.At(p2.X, p2.Z)});
goto_point({a.To(p2, (8100, 12950))});

label(21);
pos_point({a.At(8100, 12950)});
anim({ApronMoves.Stand});
angle(1536);
anim({ApronMoves.OnHeels});
stop();
", "runner");
        // the scanner on Dispatch's roof
        s.Add(a.Thing(ApronThings.ScannerOff, 8180, 4325, 18640, 700), a.Comes(ApronScanners, ApronThings.ScannerOn, ApronThings.DishTurn));
        a.Post(MoonBaseProps.PostSurvey, sx + 520, sz + 60, 2600, PostToSurvey);
    }

    // ---- scene 231: the X door, under the road to the start line
    private static void ApronXScene(ApronScene a)
    {
        var s = a.S;
        ApronShared(a, (10900, a.Ground(10900, 22100), 22100), (9700, 1200, 22900, 150, 2250, 4200));
        s.Add(a.Person(ApronSuit.Keeper, 9600, 22700, 1024), a.Crew(ApronLine.KeeperHand, ApronLine.KeeperLater, ApronLine.KeeperLater, 1, 2, 2),
            $"label(1);\nanim({ApronMoves.CrankTurn});\nstop();\n\nlabel(2);\nanim({ApronMoves.CrankLean});\nstop();\n");
        // the sweeper: a stretch swept, on a step or two, to the end of his strip and back; the race behind his back
        const double z = 21900, w = 6000, e = 8600; var t = new System.Text.StringBuilder($"label(1);\npos_point({a.At(w, z)});\nbeta(1024);\n\nlabel(2);\n");
        foreach (var (from, to) in new[] { (w, e), (e, w) })
        {
            t.Append($"anim({ApronMoves.Sweep});\nangle({(to > from ? 1024 : 3072)});\n");
            for (var k = 1; k <= 3; k++) t.Append($"anim({ApronMoves.SweepWalk});\ngoto_point({a.To((from, z), (from + (to - from) * k / 3, z))});\nanim({ApronMoves.Sweep});\nwait_nb_second(5);\nwait_anim();\n");
        }
        t.Append($"goto(label_2);\n\nlabel(11);\npos_point({a.At(8000, z)});\nanim({ApronMoves.BroomLean});\nangle(600);\nstop();\n");
        s.Add(a.Person(ApronSuit.Sweeper, w, z, 1024, true), a.Crew(ApronLine.SweeperBefore, ApronLine.SweeperBefore, ApronLine.SweeperWon, 1, 1, 11), t.ToString());
        s.Add(a.Thing(ApronThings.MastOff, 5300, a.Ground(5300, 22250), 22250, 700), a.Blinks(ApronThings.MastOff, ApronThings.MastOn), null, "mast");
    }

    // ---- scene 229: the start line and the pit lane, on the deck
    private const int ApronDeck = 5000;
    private static void ApronStartScene(ApronScene a)
    {
        var s = a.S;
        ApronShared(a, (23560, ApronDeck, 30200), (27000, 5900, 29500, 180, 3000, 5500));
        // the start lights' electrician on a slab of his own by the marshal's, looking up at five dark lights; then with his arms folded
        const int ex = 28288, ez = 29700;
        s.Add(a.Thing(ApronThings.Slab, ex, ApronDeck, ez), BuStill);
        // (held at the slab's height: there is no ground under him there for him to stand on, and he dropped off it)
        var electrician = a.Person(ApronSuit.Electrician, ex, ez, 1024, false, ApronDeck); electrician.Flags &= ~0x802u;
        s.Add(electrician, a.Crew(ApronLine.LightsHand, ApronLine.LightsAwake, ApronLine.LightsWon, 1, 2, 2, reach: 1000),
            $"label(1);\nanim({ApronMoves.LookUp});\nstop();\n\nlabel(2);\nanim({ApronMoves.ArmsFolded});\nstop();\n");
        // HAL's pit mechanic, there with HAL's car: down at its wheel with a rag, then his visor; no car to polish after the race
        s.Add(a.Person(ApronSuit.PitCrew, 24340, 27010, 1024, false, ApronDeck), $@"void comportement_0()
{{
    if ({HalWon} <= var_game({QHal}))
    {{
        set_track(label_2);
        set_comportement(comportement_1);
    }}
    else if ({HalMended} <= var_game({QHal}))
    {{
        set_track(label_1);
        set_comportement(comportement_1);
    }}
    else
    {{
        no_body();
        set_comportement(comportement_2);
    }}
}}

void comportement_1()
{{
    swif (1 == action())
    {{
        if ({ApronReach} > distance(0) && {Driving} != comportement_hero() && 0 == var_cube({a.Talk}))
        {{
            set_var_cube({a.Talk}, 1);
            if ({HalWon} <= var_game({QHal}))
            {{
                message({a.Say(ApronLine.PolishWon)});
            }}
            else
            {{
                message({a.Say(ApronLine.PolishAwake)});
            }}
        }}
    }}
}}

void comportement_2()
{{
}}
", $@"label(0);
stop();

label(1);
anim({ApronMoves.ToKnee});
wait_anim();
anim({ApronMoves.Polish});
wait_nb_second(11);
wait_anim();
anim({ApronMoves.FromKnee});
wait_anim();
anim({ApronMoves.WipeVisor});
wait_anim();
goto(label_1);

label(2);
anim({ApronMoves.ArmsFolded});
wait_nb_second(9);
wait_anim();
anim({ApronMoves.WipeVisor});
wait_anim();
goto(label_2);
", "polish");
    }
}

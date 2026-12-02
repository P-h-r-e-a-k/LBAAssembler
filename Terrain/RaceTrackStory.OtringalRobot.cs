using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// The blue robot by the prison's way out, back (the user, 2026-11-30: "The blue robot that's naturally above the elevator in retail that
// we've removed, let's add it back. We should check the pathing so it correctly walks as we've changed the angle of one of the fence
// sections"). Scene 90's actor of entity 105, the game's prison robot, in the fenced square behind the prison where the bowling alley's
// lift is (BowlingAlley: the pad in the platform's middle) -- "a hidden elevator behind the prison guarded by a killer blue robot". Nobody
// attacks Twinsen (RaceTrackStory.NoAttacks.cs), so it guards by looks alone:
//   - the game's robot walked an L along the inside of the square's fence, down its west side and along its south side (points 8, 9, 10),
//     turned and fired at Twinsen (its animation 173) whenever he stepped off the platform (scenario zone 33) or hit it, struck him for 20
//     when it bumped into him, and could be destroyed (where its wreck lay: game variables 101-105). The build took it out altogether
//     (NoAttacks, 2026-11-28);
//   - the race's road cut the fence's south-west corner (RaceTrackPlan.Otringal's fenceLinks: a post at (10495, 22789) and gold bars on to
//     the post at (12546, 24840) -- the fence section at an angle). A decor's collision is its box, so the whole square under the diagonal,
//     x 10495..12546, z 22789..24840, is solid, and the game's corner point -- point 9, moved a cell east by the race build, (11680, 24128)
//     -- is inside it: walking down the west side to it, the robot would have walked into the box and stood against it for good (as
//     Twinsen does, walked south there: he stops at the box's edge, z 22538 -- the headless test of 2026-12-01);
//   - so its rounds now (RobotBeat, points of its own): down the west side to short of the corner, east across the platform's south-west
//     corner round the box, south to the south side and along it to its east end, and back, stopping to turn at each corner as the game's
//     did. Its box (586 a side of its middle: FICHE.CPP InitBodyZV of body 157) stays clear of every fence and of the box under the
//     diagonal -- 185 from the west fence and 228 from the corner's box at its nearest, walked headless for three minutes (2026-12-01) --
//     and every point and every stretch between them is 7.6 cells or more from the road's middle (7.8 where it really walks) -- off the
//     road (the race's in-the-way reach is the road's half, 4 cells, and one more), so no race needs it hidden;
//   - and it's the GAME'S robot again (the user, 2026-12-01: "it no longer shoots at Twinsen and Twinsen can't kill it" -- asked, "Retail
//     robot": the one exception to nobody attacking him): its own script on the new rounds -- bumped into, it strikes him for 20; Twinsen
//     walking into its square (any of the square's scenario zones, 104-109, as the game had "off the platform", zone 33 -- but not from
//     anywhere else in the scene: the game's turned to him wherever he was) or hitting it, it stops, turns to him and fires (its animation
//     173), then walks on where it left off; its armour and life the game's (15, 36): under 20 life it falls (its animation 10), bursts
//     (impact 22) and its wreck's zone is kept in game variables 101-105, as the game did -- gone for good after. Never at Twinsen driving
//     (the race's road passes the square's corner). Its rounds keep its middle 1,150 or more from the pad's middle (the platform's corner its
//     nearest): never on the pad, nor across the way to it from the prison's door in the square's north-east corner;
//   - Action by it, its line (OtringalLine.RobotHalt) -- not on the lift's pad, whose Action is the lift's: the pad has a scenario zone of
//     its own (RobotPadZone, added last, so it's Twinsen's zone there over the platform's 33 -- a safe zone too, as 33 is).
internal static partial class RaceTrackStory
{
    private const int PrisonRobotEntity = 105;
    // the robot's rounds (scene 90's units, the platform's ground: BowlingAlley.PadY): the west side's north end, its south end short of the
    // corner, the platform's south-west corner, the south side's west end, its east end
    private static readonly (int X, int Z)[] RobotBeat = { (11450, 19400), (11450, 21600), (13700, 21600), (13700, 23850), (15700, 23850) };
    private const int RobotReach = 1500, RobotArmour = 15, RobotPadZone = 34;
    // its animations (entity 105): standing, walking, its shot, its fall; the game's wreck variables (where it fell: the zone's)
    private const int RobotStand = 0, RobotWalk = 1, RobotFire = 173, RobotFall = 10;
    private static readonly (int Zone, int Var)[] RobotWreck = { (104, 101), (105, 102), (106, 103), (108, 104), (109, 105) };
    // (Twinsen in its square, worked out each frame into a scene variable of its own: a swif's edge is its last test's alone -- a swif
    // on "(one of the zones) && not driving" flipped once on "not driving" and was never set again, one shot a visit; and its shot,
    // thrown straight along its facing (anim 173's two F_THROW_3D), fired as the game's did once it faced him within 512 -- 45 degrees --
    // flew wide of him from across its square: it fires once it faces him within RobotAim, still turning to him as it fires)
    private const int RobotSeesVar = 41, RobotAim = 100;

    private static void PrisonExitRobot(IslandBeatsA b, int halt)
    {
        if (!b.Store.SceneExists(BowlingAlley.Outside)) { b.Log.Add($"the prison exit's robot left out: no scene {BowlingAlley.Outside}"); return; }
        b.Edit(BowlingAlley.Outside, "the prison exit's blue robot back on its rounds by the bowling alley's lift, the game's: round the corner fence's box, " +
            "firing at Twinsen in its square, destroyable, a word on Action", model =>
        {
            var robots = Enumerable.Range(1, model.Actors.Count - 1).Where(i => model.Actors[i].Entity == PrisonRobotEntity).ToList();
            if (robots.Count != 1) throw new NotTheGames($"{robots.Count} actors of entity {PrisonRobotEntity} (the robot), not 1");
            var robot = robots[0];
            var first = model.TrackPoints.Count;
            foreach (var (x, z) in RobotBeat) model.TrackPoints.Add(new SceneTrackPoint(x, BowlingAlley.PadY, z));
            var a = model.Actors[robot];
            (a.X, a.Y, a.Z, a.Beta) = (RobotBeat[0].X, BowlingAlley.PadY, RobotBeat[0].Z, 0);
            a.Armor = RobotArmour;
            GiveVoice(a, b.Store);
            const int Tall = 700;
            model.Zones.Add(new SceneZoneModel
            {
                Type = 2, Num = RobotPadZone, Info = new[] { 0, 0, 0, 0, 0, 0, 0, 1 },
                X0 = BowlingAlley.PadX - BowlingAlley.PadReach, X1 = BowlingAlley.PadX + BowlingAlley.PadReach - 1,
                Z0 = BowlingAlley.PadZ - BowlingAlley.PadReach, Z1 = BowlingAlley.PadZ + BowlingAlley.PadReach - 1,
                Y0 = BowlingAlley.PadY - Tall, Y1 = BowlingAlley.PadY + Tall,
            });
            return scripts =>
            {
                // (the game's: its blow when it bumps into him, and its turn to him once he's off the platform -- kept, its zone changed)
                var life = scripts.GetText(robot, ScriptKind.Life);
                if (!life.Contains("hit_obj(0, 20);", StringComparison.Ordinal) || !life.Contains("33 != zone_obj(0)", StringComparison.Ordinal))
                    throw new NotTheGames("the robot's script (its blow, hit_obj(0, 20), and its watch on zone 33)");
                scripts.SetText(robot, ScriptKind.Life, RobotLife(robot, halt));
                scripts.SetText(robot, ScriptKind.Track, RobotTrack(first));
            };
        });
    }

    // the game's script (scene 90's actor 8), but for where it turns on him -- its square, not anywhere off the platform -- never at him
    // driving, the pad a safe zone as the platform is, and its word on Action: on its rounds (1); turned to him, firing (2); falling (3);
    // burst (4)
    private static string RobotLife(int robot, int halt)
    {
        var wrecked = string.Join(" || ", RobotWreck.Select(w => $"0 < var_game({w.Var})"));
        var inSquare = string.Join(" || ", RobotWreck.Select(w => $"{w.Zone} == zone_obj(0)"));
        var cases = string.Concat(RobotWreck.Select(w => $@"
            case {w.Zone}:
                set_var_game({w.Var}, 1);
                break;"));
        var word = $@"
    swif (1 == action())
    {{
        if ({RobotReach} > distance(0) && {RobotPadZone} != zone_obj(0) && {Driving} != comportement_hero())
        {{
            message({halt});
        }}
    }}";
        return $@"void comportement_0()
{{
    if ({wrecked})
    {{
        no_body();
        end_life();
    }}
    else
    {{
        set_armure({RobotArmour});
        set_track(label_10);
        set_comportement(comportement_1);
    }}
}}

void comportement_1()
{{
    swif (0 == col() && {Driving} != comportement_hero())
    {{
        hit_obj(0, 20);
    }}
    set_var_cube({RobotSeesVar}, 0);
    if (({inSquare}) && {Driving} != comportement_hero())
    {{
        set_var_cube({RobotSeesVar}, 1);
    }}
    swif (1 == var_cube({RobotSeesVar}))
    {{
        stop_l_track();
        anim({RobotStand});
        set_dir(MOVE_FOLLOW, 0);
        set_comportement(comportement_2);
    }}
    swif (0 == hit_by())
    {{
        stop_l_track();
        set_dir(MOVE_FOLLOW, 0);
        set_comportement(comportement_2);
    }}{word}
    oneif (20 > life_point())
    {{
        set_dir(MOVE_FOLLOW, 0);
        no_choc(1);
        set_armure(51);
        if (5 == anim() || 22 == anim() || 6 == anim())
        {{
            set_track(label_99);
        }}
        else
        {{
            set_track(label_100);
        }}
        set_comportement(comportement_3);
    }}
}}

void comportement_2()
{{
    swif (49 > l_track() && 22 != anim() && 5 != anim() && 6 != anim())
    {{
        anim({RobotStand});
    }}
    if (49 > l_track() && {RobotAim} > angle(0))
    {{
        if (22 == anim() || 5 == anim() || 6 == anim())
        {{
            set_track(label_49);
        }}
        else
        {{
            set_track(label_50);
        }}
    }}
    if (51 == l_track())
    {{
        restore_l_track();
        set_dir(NO_MOVE);
        set_comportement(comportement_1);
    }}{word}
}}

void comportement_3()
{{
    if (101 == l_track())
    {{
        impact_obj({robot}, 22, 0);
        switch (zone())
        {{{cases}
        }}
        cam_follow(0);
        set_comportement(comportement_4);
    }}
}}

void comportement_4()
{{
    suicide();
}}
";
    }

    // its rounds, out along the west side and the south side and back, each stretch with its walk (restore_l_track goes back to the last
    // label: each starts its own animation); the game's: 49/50 its shot (after any flinch), 99/100 its fall (after any flinch)
    private static string RobotTrack(int p) => $@"label(10);
anim({RobotWalk});
goto_point({p + 1});

label(11);
anim({RobotStand});
angle(1024);

label(12);
anim({RobotWalk});
goto_point({p + 2});

label(13);
anim({RobotStand});
angle(0);

label(14);
anim({RobotWalk});
goto_point({p + 3});

label(15);
anim({RobotStand});
angle(1024);

label(16);
anim({RobotWalk});
goto_point({p + 4});

label(17);
anim({RobotStand});
wait_nb_second(2);
angle(3072);

label(18);
anim({RobotWalk});
goto_point({p + 3});

label(19);
anim({RobotStand});
angle(2048);

label(20);
anim({RobotWalk});
goto_point({p + 2});

label(21);
anim({RobotStand});
angle(3072);

label(22);
anim({RobotWalk});
goto_point({p + 1});

label(23);
anim({RobotStand});
angle(2048);

label(24);
anim({RobotWalk});
goto_point({p});

label(25);
anim({RobotStand});
wait_nb_second(2);
angle(0);
goto(label_10);

label(49);
wait_anim();

label(50);
anim({RobotFire});
wait_anim();
anim({RobotStand});

label(51);
stop();

label(99);
wait_anim();

label(100);
anim({RobotFall});
wait_anim();

label(101);
stop();
";
}

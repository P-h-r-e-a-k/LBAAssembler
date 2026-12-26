using System.IO;
using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// The Casino made a boxing ring for Golum's bout (the user, 2026-12-01: "Twinsen enters the remodelled back room with the casino looking
// normal, then comes out and it's been turned into a boxing ring"; "make a second copy of the casino scene with the central square
// redressed as a boxing ring please. Let's add some NPCs around the ring to watch the fight"). The copy, its grid's middle made the ring's
// platform, is CasinoRing (scene CasinoRing.Scene); the story's part:
//   - the ball game gone from it -- the croupier, the ball and the cover of its hole, the four cabinets' reels and lights, the
//     scoreboard's -- and Twinsen's bets at the cabinets and his word with the croupier with it;
//   - the ring on the table (RingProps): the canvas, the corner posts (Bruno's red to the north-west, Twinsen's blue to the south-east),
//     the ropes, the stools, the velvet skirts, the steps up at the south face's middle;
//   - Bruno, Golum's fighter (a kangaroo in red gloves and blue shorts, BoxingAnims), in his guard north of the ring's middle; Action at the steps, or walking
//     up them (Q_GRID 3, the bout paid for: GridBoxPaid) -- Bruno's word, and the bout (Q_GRID 4: RACEMOD.CPP BoxFrame, its places the
//     game folder's BOXRING.TXT -- Twinsen climbs the steps and flips over the ropes, ten rounds, and out and back down the steps); after it
//     Bruno's word on the result;
//   - the crowd round the table on the Casino's floor, facing the ring, cheering in turn: each its own line, and after the bout the
//     loser's or the winner's;
//   - the way in: the Casino's doors -- from Golum's room upstairs (133) and from the Lower City (89) -- lead here, not to the Casino, while
//     the bout is paid for and not yet over (Q_GRID 3 or 4); its own doors are the Casino's, up to Golum and out to the street.
internal static partial class RaceTrackStory
{
    // the ball game's actors in the Casino (their scripts the game's): the croupier, the scoreboard's light, the hole's cover, the ball,
    // the four cabinets' reels, the scoreboard's lights, the cabinets' lights
    private static readonly int[] BallGame = { 4, 5, 6, 8, 9, 10, 11, 12, 28, 29, 30, 31, 33, 34, 35, 36 };
    private const int Croupier = 4, CroupierEntity = 204, Ball = 8, BallEntity = 291, FirstReel = 9, ReelEntity = 16;
    // the Casino's doors' switches (their zones' info 4) where they are: to the Casino itself, to the ring
    private const int CasinoDoorSwitch = 60, RingDoorSwitch = 61;
    private const int LowerCityStreet = 89;
    // how near the steps Twinsen asks Bruno up; how near one of the crowd he talks to them (none of them that near the steps)
    private const int StepsReach = 900, CrowdReach = 800;
    // how far inside the ropes the fighters' feet stay; the bout's rounds, each round's seconds and the break's between them
    private const int RingInside = 280, BoxRounds = 10, BoxRoundSeconds = 30, BoxBreakSeconds = 6;
    // where Twinsen's feet leave the floor and come down again as he flips over the ropes (BoxingAnims.TFlip): this far outside the south
    // ropes, on the platform's edge (412 of it there), and this far inside them
    internal const int FlipOutside = 392, FlipInside = 520;
    // the bout's places: Twinsen south of the ring's middle facing north, Bruno north of it facing him
    private static readonly (int X, int Z, int Beta) RingTwinsen = (CasinoRing.MiddleX, CasinoRing.MiddleZ + 600, 2048),
                                                     RingBruno = (CasinoRing.MiddleX, CasinoRing.MiddleZ - 600, 0);
    // the crowd, on the Casino's floor round the table, facing the ring: who (entity, body), where, the cheer they play (the bowling
    // alley's rigs' celebrating and remonstrating, BowlingAnims; the others' talking), their line, the seconds they stand between cheers
    private const int SpheroEntity = 28, FrancoEntity = 56, GloomEntity = 204, SailorEntity = 297, SwordMonkeyEntity = 252, Talking = 28;
    private static readonly (int Entity, int Body, int X, int Z, int Beta, int Cheer, GridLine Line, int Wait)[] RingCrowd =
    {
        (GloomEntity, 0, 10496, 6400, 0, BowlingAnims.Celebrate, GridLine.CrowdBruno, 2),
        (SailorEntity, 186, 12032, 6350, 0, BowlingAnims.Celebrate, GridLine.CrowdTenOnBruno, 3),
        (SpheroEntity, 0, 13568, 6400, 0, Talking, GridLine.CrowdCoronation, 1),
        (SwordMonkeyEntity, BowlingAnims.Swordless, 10496, 12800, 2048, BowlingAnims.Remonstrate, GridLine.CrowdShoulders, 3),
        (GloomEntity, 151, 13568, 12800, 2048, BowlingAnims.Celebrate, GridLine.CrowdOnRabbit, 1),
        (SailorEntity, 0, 8960, 8192, 1024, BowlingAnims.Remonstrate, GridLine.CrowdGolumWins, 4),
        (FrancoEntity, 0, 8960, 10752, 1024, Talking, GridLine.CrowdNose, 2),
        (GloomEntity, 152, 15104, 8192, 3072, BowlingAnims.Celebrate, GridLine.CrowdMisses, 2),
        (SpheroEntity, 43, 15104, 10752, 3072, Talking, GridLine.CrowdTable, 3),
        (SailorEntity, 187, 14848, 12544, 2560, BowlingAnims.Celebrate, GridLine.CrowdGuard, 1),
    };

    // The ring's copy's people and props (after the copy is made: CasinoRing.Install); whether they're in
    private static bool CasinoRingPeople(IslandBeatsA b)
    {
        if (!b.Store.SceneExists(CasinoRing.Scene)) { b.Log.Add($"the Casino's ring left out: no scene {CasinoRing.Scene}"); return false; }
        int props;
        try
        {
            (props, var line) = RingProps.Install(b.GameDirectory);
            b.Log.Add(line);
        }
        catch (Exception e) when (e is InvalidDataException or InvalidOperationException or IOException or IndexOutOfRangeException or ArgumentException)
        {
            b.Log.Add($"WARNING: the Casino's ring left out: {e.Message}");
            return false;
        }
        if (props < 0) { b.Log.Add("the Casino's ring left out: no props' entity"); return false; }
        const string Still = "void comportement_0()\n{\n}\n";
        const int Top = CasinoRing.Top, Floor = CasinoRing.Floor, Mx = CasinoRing.MiddleX, Mz = CasinoRing.MiddleZ;
        int west = Mx - (int)RingProps.RopeHalf, east = Mx + (int)RingProps.RopeHalf, north = Mz - (int)RingProps.RopeHalf, south = Mz + (int)RingProps.RopeHalf;
        int faceSouth = (CasinoRing.Z1 + 1) * 512, faceEast = (CasinoRing.X1 + 1) * 512;

        var brunoIndex = -1;
        var made = b.Edit(CasinoRing.Scene, $"the Casino's ring: the ball game gone, the ring on its table (entity {props}), Bruno in it, the crowd round it", model =>
        {
            if (model.Actors.Count <= BallGame.Max() || model.Actors[Croupier].Entity != CroupierEntity || model.Actors[Ball].Entity != BallEntity ||
                Enumerable.Range(FirstReel, 4).Any(a => model.Actors[a].Entity != ReelEntity))
                throw new NotTheGames($"the Casino's ball game isn't actors {string.Join(", ", BallGame)} (the croupier, entity {CroupierEntity}; the ball, {BallEntity}; the reels, {ReelEntity})");
            var adds = new List<Action<SceneScripts>>();
            var tracks = new Dictionary<int, string>();
            SceneActorModel Prop(int generic, int x, int y, int z, bool walkOver = false)
            {
                var a = Citadel.CitadelProps.Actor(generic, x, y, z, 0);
                a.Entity = props; a.Move = 3; a.HitForce = 0;
                if (walkOver) a.Armor = WalkOverArmour;
                return a;
            }
            // the canvas first (walked over, drawn first); the skirts, the steps; the posts, the ropes, the stools
            adds.Add(IslandBeatsA.Add(model, Prop(RingProps.Mat, Mx, Top, Mz, walkOver: true), Still));
            adds.Add(IslandBeatsA.Add(model, Prop(RingProps.SkirtSouth, Mx, Floor, faceSouth), Still));
            adds.Add(IslandBeatsA.Add(model, Prop(RingProps.SkirtEast, faceEast, Floor, Mz), Still));
            foreach (var (generic, x, z) in new[] { (RingProps.PostRed, west, north), (RingProps.PostWhite, east, north), (RingProps.PostWhite, west, south), (RingProps.PostBlue, east, south) })
                adds.Add(IslandBeatsA.Add(model, Prop(generic, x, Top, z), Still));
            foreach (var (generic, x, z) in new[] { (RingProps.RopesAlongX, Mx, north), (RingProps.RopesAlongZ, west, Mz), (RingProps.RopesAlongX, Mx, south), (RingProps.RopesAlongZ, east, Mz) })
                adds.Add(IslandBeatsA.Add(model, Prop(generic, x, Top, z), Still));
            adds.Add(IslandBeatsA.Add(model, Prop(RingProps.Stool, west + 260, Top, north + 260), Still));
            adds.Add(IslandBeatsA.Add(model, Prop(RingProps.Stool, east - 260, Top, south - 260), Still));

            // Bruno, in his guard north of the ring's middle, facing Twinsen's place (the bout's: BoxFrame puts them there)
            var bruno = SceneOps.BlankActor(SceneGame.Lba2, RingBruno.X, Top, RingBruno.Z, BoxingAnims.Entity);
            bruno.Body = BrunoBody; bruno.Anim = BoxingAnims.Guard; bruno.Beta = RingBruno.Beta; bruno.Flags = 0x1000; bruno.CoulObj = DefaultVoice;
            bruno.Armor = 51; bruno.LifePoints = -1; bruno.Move = 0;
            brunoIndex = model.Actors.Count;
            adds.Add(IslandBeatsA.Add(model, bruno, Still));
            tracks[brunoIndex] = $"label(0);\nanim({BoxingAnims.Guard});\nstop();\n";

            // the steps: Action at them, Bruno's word -- and, the bout paid for, the bout (or a rematch: Q_REMATCH, RaceTrackStory.OtringalGrid)
            var steps = Prop(RingProps.Steps, Mx, Floor, faceSouth);
            adds.Add(IslandBeatsA.Add(model, steps, $@"void comportement_0()
{{
    swif (1 == action())
    {{
        if ({StepsReach} > distance(0) && {Driving} != comportement_hero())
        {{
            if ({GridBoxPaid} == var_game({QGrid}))
            {{
                message_obj({brunoIndex}, {GridSay(GridLine.BrunoLine)});
                set_var_game({QGrid}, {GridBoxOn});
            }}
            else if ({GridBoxLost} == var_game({QGrid}))
            {{
                message_obj({brunoIndex}, {GridSay(GridLine.BrunoAgain)});
            }}
            else if ({GridBoxWon} == var_game({QGrid}))
            {{
                message_obj({brunoIndex}, {GridSay(GridLine.BrunoDown)});
            }}
            else if ({GridBoxPaid} == var_game({QRematch}))
            {{
                message_obj({brunoIndex}, {GridSay(GridLine.BrunoLine)});
                set_var_game({QRematch}, {GridBoxOn});
            }}
            else if ({GridBoxLost} == var_game({QRematch}))
            {{
                message_obj({brunoIndex}, {GridSay(GridLine.BrunoAgain)});
            }}
            else if ({GridBoxWon} == var_game({QRematch}))
            {{
                message_obj({brunoIndex}, {GridSay(GridLine.BrunoDown)});
            }}
        }}
    }}
}}
"));

            // the crowd
            foreach (var (entity, body, x, z, beta, cheer, line, wait) in RingCrowd)
            {
                var a = SceneOps.BlankActor(SceneGame.Lba2, x, Floor, z, entity);
                a.Body = unchecked((sbyte)body); a.Anim = 0; a.Beta = beta; a.Flags = 0x1000; a.Armor = 51; a.LifePoints = -1; a.Move = 3;
                var index = model.Actors.Count;
                adds.Add(IslandBeatsA.Add(model, a, Talker("0 <= chapter()", $@"            if ({GridBoxLost} == var_game({QGrid}))
            {{
                message({GridSay(GridLine.CrowdLost)});
            }}
            else if ({GridBoxWon} == var_game({QGrid}))
            {{
                message({GridSay(GridLine.CrowdWon)});
            }}
            else if ({GridBoxLost} == var_game({QRematch}))
            {{
                message({GridSay(GridLine.CrowdRematchLost)});
            }}
            else if ({GridBoxWon} == var_game({QRematch}))
            {{
                message({GridSay(GridLine.CrowdRematchWon)});
            }}
            else
            {{
                message({GridSay(line)});
            }}", CrowdReach)));
                tracks[index] = $"label(0);\nanim(0);\nwait_nb_second({wait});\nanim({cheer});\nwait_anim();\nanim({cheer});\nwait_anim();\ngoto(label_0);\n";
            }

            return scripts =>
            {
                // the ball game out, and Twinsen's bets at its cabinets and his word with its croupier
                // (an empty first comportement -- the lights' -- just the suicide: "else" before its closing brace isn't a statement)
                var empty = new System.Text.RegularExpressions.Regex(@"void comportement_0\(\)\s*\{\s*\}");
                foreach (var a in BallGame)
                {
                    var life = scripts.GetText(a, ScriptKind.Life);
                    scripts.SetText(a, ScriptKind.Life, empty.IsMatch(life)
                        ? empty.Replace(life, "void comportement_0()\n{\n    if (0 <= chapter())\n    {\n        suicide();\n    }\n}", 1)
                        : Loose(life, "void comportement_0()\n{", "void comportement_0()\n{\n    if (0 <= chapter())\n    {\n        suicide();\n    }\n    else"));
                }
                var hero = scripts.GetText(0, ScriptKind.Life);
                hero = Loose(hero, "if (1500 > distance_message(4))", "if (0 > chapter() && 1500 > distance_message(4))");
                hero = Loose(hero, "if (0 == var_cube(0))\n{\nif (1400 > distance_message(9))", "if (0 > chapter() && 0 == var_cube(0))\n{\nif (1400 > distance_message(9))");
                scripts.SetText(0, ScriptKind.Life, hero);
                foreach (var add in adds) add(scripts);
                foreach (var (index, track) in tracks) scripts.SetText(index, ScriptKind.Track, track);
            };
        });
        if (!made) return false;
        // the bout's places for the engine
        File.WriteAllText(Path.Combine(b.GameDirectory, "BOXRING.TXT"),
            $"box {QGrid} {GridBoxOn} {GridBoxWon} {GridBoxLost} {CasinoRing.Scene} {brunoIndex} {RingTwinsen.X} {RingTwinsen.Z} {RingTwinsen.Beta} " +
            $"{RingBruno.X} {RingBruno.Z} {RingBruno.Beta} {BoxingAnims.Guard} {BoxingAnims.Wind} {BoxingAnims.Punch} {BoxingAnims.Hurt} {BoxingAnims.Fall}\n" +
            // (the ring: where the fighters' feet may go, inside the ropes; the steps -- walked up into the ring, Q_GRID at "paid" or "on",
            // and down again after it -- at the south face's middle, the table's face, how far out they reach, the Casino's floor; Bruno's
            // line as Twinsen climbs in. The user, 2026-12-01: "Twinsen is unable to get into the boxing ring")
            $"ring {west + RingInside} {north + RingInside} {east - RingInside} {south - RingInside} {GridBoxPaid} {Mx} {faceSouth} {(int)RingProps.StepsOut} {Floor} {GridSay(GridLine.BrunoLine)}\n" +
            // (the moves -- BoxingAnims: Bruno's left wind-up and punch, his uppercut, his duck, knocked down and up again; Twinsen's guard,
            // uppercut, duck, knocked down and up again; Bruno's hop as he moves; and the rounds: how many, their seconds, the break's -- the
            // user, 2026-12-01: "Boxing to have 10 rounds")
            $"moves {BoxingAnims.WindLeft} {BoxingAnims.PunchLeft} {BoxingAnims.Uppercut} {BoxingAnims.Duck} {BoxingAnims.Down} {BoxingAnims.Up} " +
            $"{BoxingAnims.TGuard} {BoxingAnims.TUppercut} {BoxingAnims.TDuck} {BoxingAnims.TDown} {BoxingAnims.TUp} {BoxingAnims.Hop}\n" +
            $"rounds {BoxRounds} {BoxRoundSeconds} {BoxBreakSeconds}\n" +
            // (the flip over the south ropes, in and out: Twinsen's animation, its crouch, its time in the air and its landing, how high; where his
            // feet leave the floor and land, outside the ropes and inside -- the user, 2026-12-26: "Twinsen walks through the ropes")
            $"flip {BoxingAnims.TFlip} {BoxingAnims.FlipCrouchMs} {BoxingAnims.FlipAirMs} {BoxingAnims.FlipLandMs} {BoxingAnims.FlipHeight} {south + FlipOutside} {south - FlipInside}\n" +
            // (the rematch, fought on a variable of its own with the bout's values -- RaceTrackStory.OtringalGrid QRematch; RACEMOD.CPP BoutVarAt)
            $"rematch {QRematch}\n" +
            // (the ring's props drawn whole, no brick of the table redrawn over them: brown triangles of the table's bricks cut across the
            // canvas and the ropes by the north side's spectators -- the user, 2026-12-01; RACEMOD.CPP RaceMod_NoRecover, by the props' entity.
            // And the table under them -- its cells' x0 z0 x1 z1 and its top: the canvas drawn again over whoever stands behind it, where the
            // table's brown bricks were pasted over them and it: the user, 2026-12-11, "During the boxing there's like rectangular shadows on
            // the boxing ring ... they're still there" -- RACEMOD.CPP RaceMod_RedrawOver)
            $"norecover {CasinoRing.Scene} {props} {CasinoRing.X0 * 512} {CasinoRing.Z0 * 512} {(CasinoRing.X1 + 1) * 512} {(CasinoRing.Z1 + 1) * 512} {Top}\n");
        b.Log.Add($"the Casino's ring: Bruno is scene {CasinoRing.Scene}'s actor {brunoIndex}; the bout's places, Twinsen ({RingTwinsen.X}, {RingTwinsen.Z}), " +
                  $"Bruno ({RingBruno.X}, {RingBruno.Z}) on the ring's floor ({Top}) -- BOXRING.TXT; {RingCrowd.Length} in the crowd");
        return true;
    }

    // The Casino's doors lead to the ring while the bout is paid for and not over (Q_GRID 3, 4): each door's zone into the Casino on its
    // switch, a copy of it into the ring on another, off; a helper turns them by Q_GRID (from Golum's room upstairs, and from the Lower
    // City's street -- the race build moves an outside scene's zones about: the doors by where they lead)
    private static void CasinoRingDoors(IslandBeatsA b)
    {
        foreach (var scene in new[] { GolumScene, LowerCityStreet })
        {
            if (!b.Store.SceneExists(scene)) continue;
            b.Edit(scene, $"the Casino's door{(scene == LowerCityStreet ? "s" : "")} into the ring (scene {CasinoRing.Scene}) while the bout is paid for and not over", model =>
            {
                var doors = model.Zones.Where(z => z.Type == 0 && z.Num == CasinoRing.Casino).ToList();
                if (doors.Count == 0) throw new NotTheGames($"no door into the Casino (scene {CasinoRing.Casino})");
                if (model.Zones.Any(z => z.Type == 0 && z.Info is { Length: > 4 } info && (info[4] == CasinoDoorSwitch || info[4] == RingDoorSwitch)))
                    throw new NotTheGames($"switch {CasinoDoorSwitch} or {RingDoorSwitch} is another door's already");
                foreach (var door in doors)
                {
                    var info = door.Info.ToArray();
                    if (info.Length < 8) Array.Resize(ref info, 8);
                    info[4] = CasinoDoorSwitch;
                    door.Info = info;
                    var ring = new SceneZoneModel
                    {
                        Type = 0, Num = CasinoRing.Scene, X0 = door.X0, X1 = door.X1, Y0 = door.Y0, Y1 = door.Y1, Z0 = door.Z0, Z1 = door.Z1,
                        Info = info.ToArray(),
                    };
                    ring.Info[4] = RingDoorSwitch;
                    ring.Info[7] &= ~1;
                    model.Zones.Add(ring);
                }
                return IslandBeatsA.Add(model, RaceTrackScenes.InvisibleHelper(0, 0, 0), $@"void comportement_0()
{{
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    if (({GridBoxPaid} <= var_game({QGrid}) && {GridBoxOn} >= var_game({QGrid})) || ({GridBoxPaid} <= var_game({QRematch}) && {GridBoxOn} >= var_game({QRematch})))
    {{
        set_change_cube({CasinoDoorSwitch}, 0);
        set_change_cube({RingDoorSwitch}, 1);
    }}
    else
    {{
        set_change_cube({RingDoorSwitch}, 0);
        set_change_cube({CasinoDoorSwitch}, 1);
    }}
}}
");
            });
        }
    }
}

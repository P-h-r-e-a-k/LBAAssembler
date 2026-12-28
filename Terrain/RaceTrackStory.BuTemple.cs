using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;
using LBAAssembler.Terrain.BuTemple;
using Bu = LBAAssembler.Terrain.BuTemple.BuTemple;

namespace LBAAssembler.Terrain;

// The Temple of Bù's three rooms' story (the rooms themselves, their bricks and doors: BuTemple, laid before the story's edits; the
// user, 2026-12-27: "Let's plan a full re-design of all areas of the temple of Bu, it needs to have a driveable path for Twinsen to go
// all the way through to a spaceport at the end ... Perhaps we add a busy spaceship repair station in the Esmer base"; the plan of
// 2026-12-27, all eleven of its decisions as recommended):
//   - scene 12, Bù Yard: the loadmaster at the Launch Bay's barrier (chapter 4, the moon not yet reached: "Ready to load?" asked in the
//     car -- yes, and the barrier lifts, a rover goes up the cargo ramp ahead of him, and the car stopped in the hold is the lift-off:
//     bars, the hold's door shut, the tannoy's count, white, the narration, the saucer's inside (scene 115) as before. On foot he
//     offers to have the car fetched: the buggy as a prop driven up into the hold, Twinsen walking after it. The freighter is too big
//     for the moon base's pad: the loadmaster says its cargo tender takes him and his car down from orbit -- the saucer the moon's
//     arrival has him drive out of); the black car leaving its box for the hold ahead of him; the yard hand's clue (game variable 311);
//     the yard chief's side job (CouplingVar: 1 asked, 2 Twinsen has the coupling, 3 delivered -- BuLuckVar 306 set, the Emerald Moon's
//     race begun with a golden Gazogem, RACEMOD.CPP start_item_when=); the saucer on bay 2's hoist, the gantry crane, the cargo tug, the
//     tannoy, some twenty people each with a word on Action; the first arrival's look along the hull (YardPanVar).
//   - scene 11, the Undercroft: the sweeper past the sand blower, customs' weighbridge and barrier (a question asked in the car once a
//     visit, any answer lifts it; walkers go round), the cargo lift and its porter, the storekeeper in the Old Crypt (the coupling),
//     the conveyor's crates, the Blast Door opening to whoever comes up to it.
//   - scene 10, the Temple Road: the keeper at his lodge (postcards for Dottie's flask hunt; his hint to the sun plates), the School of
//     Magic's students at the painting and the dig, the miner stranded in his cart (the flask hunt's), the Great Doors opening to the
//     car's weight on their plates, the three sun plates and the Sanctum's gate (SanctumVar, the achievement), the Esmers' foreman by
//     the Lower Gate.
// Nobody in the three rooms is armed or hostile; nothing that moves stops or hurts; nobody is HAL, Zoe or Baldino.
internal static partial class RaceTrackStory
{
    // (the game's own saucer in the ORIGINAL scene 12, copied for the moon's: RaceTrackStory.Emerald)
    private const int HangarScene = 12, HangarSaucer = 6;
    // (305, the old remodel's strike, is retired and never used again: a game saved with it set must earn nothing new)
    internal const int BuLuckVar = 306, BuLuckItem = 11, SanctumVar = 397, CouplingVar = 398, YardPanVar = 399;
    private const int BuTalk = 1500;

    // a scene of the three being cast: who is added, each with a life and a track, named so scripts can name each other ({a:name})
    private sealed class BuStage(IslandBeatsA b, SceneModel model)
    {
        public readonly SceneModel Model = model;
        private readonly List<(int Index, string Life, string? Track)> parts = new();
        private readonly Dictionary<string, int> names = new();
        public int Var = 50;
        public int Add(SceneActorModel? actor, string life, string? track = null, string? name = null)
        {
            if (actor is null) return -1;
            actor.Life = new byte[] { 0 }; actor.Track = new byte[] { 0 };
            GiveVoice(actor, b.Store);
            var index = SceneOps.AddActor(Model, actor);
            parts.Add((index, life, track));
            if (name is not null) names[name] = index;
            return index;
        }
        public void Name(string name, int index) => names[name] = index;
        public int Pt(double x, double y, double z) => SceneOps.AddTrackPoint(Model, new SceneTrackPoint((int)x, (int)y, (int)z));
        public void Sense(int number, double x0, double x1, double z0, double z1, int y0, int y1) =>
            Model.Zones.Add(new SceneZoneModel { Type = 2, Num = number, X0 = (int)x0, X1 = (int)x1, Z0 = (int)z0, Z1 = (int)z1, Y0 = y0, Y1 = y1, Info = new int[8] });
        private string Fill(string script) => System.Text.RegularExpressions.Regex.Replace(script, @"\{a:([^}]+)\}", m =>
            names.TryGetValue(m.Groups[1].Value, out var i) ? i.ToString() : throw new System.IO.InvalidDataException($"no actor named {m.Groups[1].Value}"));
        public Action<SceneScripts> Done(string? heroLife = null)
        {
            // (the last of the room's, his life run after theirs: a press nobody squarely faced has answered goes to the wider angle -- BuTalker)
            Add(RaceTrackScenes.InvisibleHelper(0, 512, 0), $@"void comportement_0()
{{
    if ({MoonWider} == var_cube({BuTurn}))
    {{
        set_var_cube({BuTurn}, {MoonAsked});
    }}
    else if (0 == var_cube({BuTurn}) && 1 == action())
    {{
        set_var_cube({BuTurn}, {MoonWider});
    }}
}}
");
            return scripts =>
            {
                foreach (var (index, life, track) in parts)
                {
                    if (index < 0) continue;
                    scripts.SetText(index, ScriptKind.Life, Fill(life));
                    scripts.SetText(index, ScriptKind.Track, Fill(track ?? "label(0);\nstop();\n"));
                }
                if (heroLife is not null) scripts.SetText(0, ScriptKind.Life, Fill(heroLife));
            };
        }
    }

    // someone who answers Action on foot with `words` (statements); `always`: what they do every frame besides
    // (one answer to a press, from the one he faces, as on the moon -- RaceTrackStory.MoonBase, MoonTurn's values: at the canteen the cook and
    // the two off their shift had each answered it, one after another, 2026-12-28. BuTurn: a variable none of the three scenes uses)
    private const int BuTurn = 78;
    private static string BuTalker(string words, string always = "", int reach = BuTalk) => $@"void comportement_0()
{{
{always}    if (0 == action() && {MoonWider} != var_cube({BuTurn}))
    {{
        set_var_cube({BuTurn}, 0);
    }}
    if (1 == action() || {MoonWider} == var_cube({BuTurn}))
    {{
        if ({reach} > distance(0) && {MoonAsked} != var_cube({BuTurn}) && {AnswerFacing} > angle_obj(0) && ({MoonWider} == var_cube({BuTurn}) || {MoonSquare} > angle_obj(0)) && {Driving} != comportement_hero())
        {{
            set_var_cube({BuTurn}, {MoonAsked});
{words}
        }}
    }}
}}
";
    // two lines in turn (a cube variable of the scene's)
    private static string BuTurns(BuStage s, int first, int second)
    {
        var v = s.Var++;
        return $"            if (0 == var_cube({v}))\n            {{\n                message({first});\n                set_var_cube({v}, 1);\n            }}\n            else\n            {{\n                message({second});\n                set_var_cube({v}, 0);\n            }}";
    }
    private const string BuStill = "void comportement_0()\n{\n}\n";

    private static void BuTempleStory(IslandBeatsA b)
    {
        if (BuLines.Length != Enum.GetValues<BuLine>().Length) throw new InvalidOperationException("the Temple of Bù's lines and their names don't match");
        if (new[] { Bu.RoadScene, Bu.UndercroftScene, Bu.YardScene }.Any(s => !b.Store.SceneExists(s))) { b.Log.Add("the Temple of Bù's story left out: no scene 10, 11 or 12"); return; }
        var first = GroupB.AddLines(b.GameDirectory, DesertTexts, BuLines, b.Log, "the Temple of Bù's");
        int Say(BuLine l) => first + (int)l;
        foreach (var said in new[] { BuLine.TanWelcome, BuLine.TanCoupling, BuLine.TanMoon, BuLine.TanCount })
            GroupB.MarkSay(b.GameDirectory, DesertTexts, Say(said), b.Log, $"the tannoy's {said}");
        var props = BuProps.Entity(b.GameDirectory);
        b.Log.AddRange(BuProps.Log);
        var table = Lba2EntityTable.Load(b.GameDirectory);
        // one of the game's people by their body (BODY.HQR), standing at a cell: solid, and none to be pushed about (no CHECK_OBJ_COL -- as Stella
        // Entities' people). They were all walked through till the user, 2026-12-28: "Some of the NPCs inside the temple of Bu don't appear to
        // have collission". (A car goes through anyone in its way as it is: RACEMOD.CPP RaceMod_CarThrough)
        SceneActorModel? Person(int bodyHqr, double cx, double cz, int y, int beta)
        {
            if (table?.KindForBody(bodyHqr) is not { } kind) { b.Log.Add($"the Temple of Bù: nobody with body {bodyHqr} in the game's entities -- left out"); return null; }
            var a = SceneOps.BlankActor(SceneGame.Lba2, (int)(cx * 512), y, (int)(cz * 512), kind.Entity);
            a.Body = kind.Body > 127 ? (sbyte)kind.Body : kind.Body; a.Anim = 0; a.Beta = beta; a.Flags = 0x1000; a.Armor = 51; a.LifePoints = -1; a.Move = 0; a.HitForce = 0;
            return a;
        }
        SceneActorModel Prop(int generic, double x, double y, double z, int beta = 0, bool stops = false, bool moves = false) =>
            BuProps.Actor(b.GameDirectory, generic, (int)x, (int)y, (int)z, beta, stops, moves);
        var helper = new BuHelp(b, Say, Person, Prop);
        BuYardStory(helper);
        BuUndercroftStory(helper);
        BuRoadStory(helper);
    }
    private sealed record BuHelp(IslandBeatsA B, Func<BuLine, int> Say, Func<int, double, double, int, int, SceneActorModel?> Person, Func<int, double, double, double, int, bool, bool, SceneActorModel> Prop);
    private static double BuC(double cell) => cell * 512;

    // ---- scene 12: Bù Yard and the Launch Bay
    private const int YardOffered = 40, YardBoarding = 41, YardBlackGone = 42, YardFetched = 43, YardCarStill = 44, YardBarrierUp = 45, YardHoldZone = 1;
    // the race file's word for the yard's cut scenes: the car stands still with him in it while the variable is on (set_dir_obj(0, NO_MOVE)
    // takes him out of it, and a game saved on the first arrival's look began with him walking about the gallery)
    // (and in the Sanctum while its bars go up, braking to a stop: the camera is on them)
    internal static string YardCarLine() => $"car_still={Bu.YardScene} {YardCarStill}\ncar_still={Bu.RoadScene} {SunCarStill} 7000";
    private static void BuYardStory(BuHelp h)
    {
        var (b, Say, Person, Prop) = h;
        var officer = Copy(b.Originals, MoonBase, BaseMechanic);
        const int Y = Bu.YardY, HoldY = Bu.HoldY;
        const string open = "4 == chapter() && 0 == var_game(261)";   // (261: MoonInCar, the moon reached)
        b.Edit(Bu.YardScene, $"Bù Yard: the loadmaster and the boarding from the driver's seat (on to scene {MoonStart}), the black car, the yard hand's clue ({ClueTemple}), the chief's side job ({CouplingVar}, {BuLuckVar}), the hoist's saucer, the crane, the tug, the tannoy, the yard's people, the look along the hull ({YardPanVar})", model =>
        {
            var s = new BuStage(b, model);
            var roomCar = model.Actors.FindIndex(a => a.Entity == CarEntity);
            double ramp = BuC(19.5), doorZ = BuC(Bu.HullZ1 + 1) + 60;
            s.Sense(YardHoldZone, BuC(17), BuC(22) - 1, BuC(14), BuC(17) + 150, HoldY - 100, HoldY + 1500);

            // the hold's door: two leaves on the rail outside, shut over the cargo ramp's head at the lift-off
            foreach (var (name, side) in new[] { ("leafW", -1), ("leafE", 1) })
            {
                var away = s.Pt(ramp + side * 1960, HoldY, doorZ); var shut = s.Pt(ramp + side * 640, HoldY, doorZ);
                s.Add(Prop(BuProps.HoldLeaf, ramp + side * 1960, HoldY, doorZ, 0, false, true), BuStill, $"label(0);\npos_point({away});\nstop();\n\nlabel(1);\nspeed(900);\ngoto_point_3d({shut});\n\nlabel(2);\nstop();\n", name);
            }
            // the barrier's boom: down across the Launch Bay till the loadmaster's word
            s.Add(Prop(BuProps.BoomDown, ramp, Y, BuC(Bu.BarrierZ) + 256, 0, true, false), $@"void comportement_0()
{{
    if (1 <= var_cube({YardBoarding}))
    {{
        obj_col(0);
        set_armure({WalkOverArmour});
        body({BuProps.BoomUp});
        set_comportement(comportement_1);
    }}
}}

void comportement_1()
{{
}}
", null, "boom");

            // the Esmers' two moon rovers, cargo for the base: one waits, one goes up the ramp ahead of him at the loadmaster's word
            SceneActorModel Car(int body, double x, double z, int beta)
            {
                var car = SceneOps.BlankActor(SceneGame.Lba2, (int)x, Y, (int)z, RaceTrackBaldinoCar.RacerEntity);
                car.Body = body; car.Beta = beta; car.Flags = 0x1000u; car.Move = 3; car.LifePoints = -1; car.Armor = WalkOverArmour; car.HitForce = 0;
                return car;
            }
            int foot = s.Pt(ramp, Y, BuC(26)), rampFoot = s.Pt(ramp, Y, BuC(23)), rampHead = s.Pt(ramp, HoldY, BuC(19)), holdWest = s.Pt(BuC(17.9), HoldY, BuC(15.6)), holdDeep = s.Pt(BuC(19.5), HoldY, BuC(14.8));
            string Aboard(int speed, int to) => $"speed({speed});\ngoto_point_3d({foot});\ngoto_point_3d({rampFoot});\ngoto_point_3d({rampHead});\ngoto_point_3d({to});\n";
            s.Add(Car(8, BuC(13.5), BuC(36.5), 1024), BuStill);
            s.Add(Car(8, BuC(13.5), BuC(33.5), 1024), BuStill, $"label(0);\nstop();\n\nlabel(1);\n{Aboard(1700, holdWest)}\nlabel(10);\nstop();\n", "rover");

            // the black car: in its box till Twinsen comes down the Yard Road, then up the ramp ahead of him and gone (chapter 4, once)
            s.Add(Car(RaceTrackCharacterCars.MaskedGeneric, Bu.BlackBox.X, Bu.BlackBox.Z, 2048), $@"void comportement_0()
{{
    if (1 == var_cube({YardBlackGone}))
    {{
        invisible(1);
        suicide();
    }}
    if ({open})
    {{
    }}
    else
    {{
        invisible(1);
        suicide();
    }}
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    if (9500 > distance(0))
    {{
        set_var_cube({YardBlackGone}, 1);
        set_track(label_1);
        set_comportement(comportement_2);
    }}
}}

void comportement_2()
{{
    if (10 == l_track())
    {{
        invisible(1);
        suicide();
    }}
}}
", $"label(0);\nstop();\n\nlabel(1);\nspeed(2600);\ngoto_point_3d({s.Pt(BuC(21), Y, BuC(33))});\n{Aboard(2600, holdDeep)}\nlabel(10);\nstop();\n");

            // Twinsen's buggy as a prop, for a racer who comes on foot: fetched from the Yard Road up into the hold at the loadmaster's word
            var buggy = Citadel.CitadelProps.Actor(HangarProps.FreighterBuggy, (int)BuC(30), Y, (int)BuC(44.5), 3072);
            if (HangarProps.Entity(b.GameDirectory) is var hangarEntity && hangarEntity >= 0) buggy.Entity = hangarEntity;
            buggy.Move = 3; buggy.Armor = WalkOverArmour; buggy.Flags |= (1u << 14) | (1u << 19);
            s.Add(buggy, $@"void comportement_0()
{{
    invisible(1);
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    if (1 == var_cube({YardFetched}))
    {{
        invisible(0);
        set_track(label_1);
        set_comportement(comportement_2);
    }}
}}

void comportement_2()
{{
}}
", $"label(0);\nstop();\n\nlabel(1);\nspeed(2000);\nbeta(3072);\ngoto_point_3d({s.Pt(ramp, Y, BuC(44.5))});\nbeta(2048);\ngoto_point_3d({rampFoot});\ngoto_point_3d({rampHead});\ngoto_point_3d({s.Pt(BuC(20.2), HoldY, BuC(15.8))});\n\nlabel(10);\nstop();\n", "buggy");

            // the loadmaster by the barrier
            var master = officer?.Clone() ?? Person(46, 22.6, 31.6, Y, 0);
            if (master is not null)
            {
                (master.X, master.Y, master.Z) = ((int)BuC(22.6), Y, (int)BuC(31.6));
                master.Beta = 0; master.Move = 0; master.Armor = 51; master.Flags &= ~1u; master.LifePoints = -1;
                if (officer is not null) master.Body = MechanicWithTool;
            }
            s.Add(master, $@"void comportement_0()
{{
    if (0 == var_cube({YardOffered}) && 3100 > distance(0))
    {{
        set_var_cube({YardOffered}, 1);
        if ({open})
        {{
            set_comportement(comportement_1);
        }}
    }}
    if (1 == var_cube({YardOffered}) && 5200 < distance(0))
    {{
        set_var_cube({YardOffered}, 0);
    }}
    swif (1 == action())
    {{
        if ({BuTalk} > distance(0) && {Driving} != comportement_hero())
        {{
            set_comportement(comportement_1);
        }}
    }}
}}

void comportement_1()
{{
    if (4 > chapter())
    {{
        message({Say(BuLine.LoadClosed)});
    }}
    else if ({open})
    {{
        if (0 != var_cube({YardBoarding}))
        {{
            if (1 == var_cube({YardFetched}))
            {{
                message({Say(BuLine.LoadGoFoot)});
            }}
            else
            {{
                message({Say(BuLine.LoadGo)});
            }}
        }}
        else if ({Driving} == comportement_hero())
        {{
            add_choice({Say(BuLine.LoadYes)});
            add_choice({Say(BuLine.LoadNo)});
            ask_choice({Say(BuLine.LoadOffer)});
            if ({Say(BuLine.LoadYes)} == choice())
            {{
                set_var_cube({YardBoarding}, 1);
                set_track_obj({{a:rover}}, label_1);
                message({Say(BuLine.LoadGo)});
            }}
            else
            {{
                message({Say(BuLine.LoadLater)});
            }}
        }}
        else
        {{
            add_choice({Say(BuLine.LoadYes)});
            add_choice({Say(BuLine.LoadNo)});
            ask_choice({Say(BuLine.LoadFoot)});
            if ({Say(BuLine.LoadYes)} == choice())
            {{
                set_var_cube({YardBoarding}, 1);
                set_var_cube({YardFetched}, 1);
                {(roomCar >= 0 ? $"kill_obj({roomCar});" : "")}
                set_track_obj({{a:rover}}, label_1);
                message({Say(BuLine.LoadGoFoot)});
            }}
            else
            {{
                message({Say(BuLine.LoadLater)});
            }}
        }}
    }}
    else
    {{
        message({Say(BuLine.LoadBack)});
    }}
    set_comportement(comportement_0);
}}
", null, "master");

            // the tannoy on the tower: a call now and then
            var horn = Prop(BuProps.Broom, BuC(38), 3000, BuC(3.4), 0, false, false);
            s.Add(horn, $@"void comportement_0()
{{
    swif (1 == l_track())
    {{
        if (3 > var_game({CouplingVar}))
        {{
            message({Say(BuLine.TanCoupling)});
        }}
    }}
    swif (3 == l_track())
    {{
        if ({open})
        {{
            message({Say(BuLine.TanMoon)});
        }}
    }}
}}
", "label(0);\nwait_nb_second(38);\n\nlabel(1);\nwait_nb_second(2);\n\nlabel(2);\nwait_nb_second(44);\n\nlabel(3);\nwait_nb_second(2);\ngoto(label_0);\n", "horn");

            // the look along the hull, and the lift-off: one unseen director; what the picture follows on the look
            int panA = s.Pt(BuC(54.5), 2200, BuC(4)), panB = s.Pt(BuC(36), 3000, BuC(14)), panC = s.Pt(BuC(6), 3000, BuC(18)), panD = s.Pt(BuC(19.5), 1800, BuC(24));
            s.Add(Prop(BuProps.Broom, BuC(54.5), 2200, BuC(4), 0, false, true), BuStill,
                $"label(0);\nstop();\n\nlabel(1);\npos_point({panA});\nwait_nb_dizieme(12);\nspeed(2600);\ngoto_point_3d({panB});\ngoto_point_3d({panC});\nwait_nb_dizieme(10);\ngoto_point_3d({panD});\nwait_nb_dizieme(14);\n\nlabel(2);\nstop();\n", "pan");
            var director = RaceTrackScenes.InvisibleHelper((int)BuC(54.5), Bu.GalleryL * 256 + 256, (int)BuC(3));
            s.Add(director, $@"void comportement_0()
{{
    if (0 == var_game({YardPanVar}))
    {{
        set_var_game({YardPanVar}, 1);
        if ({Driving} == comportement_hero())
        {{
            set_var_cube({YardCarStill}, 1);
        }}
        else
        {{
            set_dir_obj(0, NO_MOVE);
        }}
        cinema_mode(1);
        cam_follow({{a:pan}});
        set_track_obj({{a:pan}}, label_1);
        message_obj({{a:horn}}, {Say(BuLine.TanWelcome)});
        set_comportement(comportement_1);
    }}
    else
    {{
        set_comportement(comportement_2);
    }}
}}

void comportement_1()
{{
    if (2 == l_track_obj({{a:pan}}) || 1 == action())
    {{
        cam_follow(0);
        cinema_mode(0);
        if (1 == var_cube({YardCarStill}))
        {{
            set_var_cube({YardCarStill}, 0);
        }}
        else
        {{
            set_dir_obj(0, MOVE_MANUAL);
        }}
        set_comportement(comportement_2);
    }}
}}

void comportement_2()
{{
    if (1 == var_cube({YardBoarding}) && {YardHoldZone} == zone_obj(0))
    {{
        set_var_cube({YardBoarding}, 2);
        cinema_mode(1);
        if ({Driving} != comportement_hero())
        {{
            set_dir_obj(0, NO_MOVE);
        }}
        else
        {{
            set_var_cube({YardCarStill}, 1);
        }}
        set_track_obj({{a:leafW}}, label_1);
        set_track_obj({{a:leafE}}, label_1);
        message_obj({{a:horn}}, {Say(BuLine.TanCount)});
        set_comportement(comportement_3);
    }}
}}

void comportement_3()
{{
    if (2 == l_track_obj({{a:leafW}}))
    {{
        eclair(12);
        set_comportement(comportement_4);
    }}
}}

void comportement_4()
{{
    message({Say(BuLine.Lift)});
    cinema_mode(0);
    set_var_cube({YardCarStill}, 0);
    set_dir_obj(0, MOVE_MANUAL);
    change_cube({MoonStart});
    set_comportement(comportement_5);
}}

void comportement_5()
{{
}}
", null, "director");

            // ---- the yard's work: the saucer on bay 2's hoist, the gantry crane, the cargo tug
            int hoistLow = s.Pt(Bu.Bay2.X, Y + 620, Bu.Bay2.Z), hoistHigh = s.Pt(Bu.Bay2.X, Y + 1300, Bu.Bay2.Z), hover = s.Pt(Bu.Bay2.X, Y + 1700, Bu.Bay2.Z), hoverLow = s.Pt(Bu.Bay2.X, Y + 1560, Bu.Bay2.Z);
            s.Add(Prop(BuProps.SaucerDark, Bu.Bay2.X, Y + 620, Bu.Bay2.Z, 0, false, true), $@"void comportement_0()
{{
    if (3 == var_game({CouplingVar}))
    {{
        body({BuProps.SaucerLit});
        set_track(label_5);
        set_comportement(comportement_1);
    }}
}}

void comportement_1()
{{
}}
", $"label(0);\nspeed(260);\ngoto_point_3d({hoistHigh});\nwait_nb_second(7);\ngoto_point_3d({hoistLow});\nwait_nb_second(18);\ngoto(label_0);\n\nlabel(5);\nspeed(300);\ngoto_point_3d({hover});\n\nlabel(6);\nspeed(90);\ngoto_point_3d({hoverLow});\ngoto_point_3d({hover});\ngoto(label_6);\n", "saucer");
            int craneN = s.Pt(BuC(44), Bu.CraneY, BuC(8.5)), craneS = s.Pt(BuC(44), Bu.CraneY, BuC(17));
            s.Add(Prop(BuProps.Crane, BuC(44), Bu.CraneY, BuC(8.5), 0, false, true), BuStill, $"label(0);\nwait_nb_second(6);\nspeed(420);\ngoto_point_3d({craneS});\nwait_nb_second(9);\ngoto_point_3d({craneN});\ngoto(label_0);\n");
            int tugS = s.Pt(BuC(8.5), Y, BuC(49)), tugN = s.Pt(BuC(8.5), Y, BuC(22));
            s.Add(Prop(BuProps.Tug, BuC(8.5), Y, BuC(49), 0, false, true), BuTalker($"            message({Say(BuLine.Tug)});", "", 2200),
                $"label(0);\nbeta(0);\nwait_nb_second(5);\nspeed(900);\ngoto_point_3d({tugN});\nwait_nb_second(8);\nbeta(2048);\ngoto_point_3d({tugS});\ngoto(label_0);\n");

            // ---- the yard's people
            string Line(BuLine l) => BuTalker($"            message({Say(l)});");
            string WalkStanding(int stand, params int[] points) => "label(0);\n" + string.Concat(points.Select(p => $"anim(1);\ngoto_point({p});\nanim({stand});\nwait_nb_second(5);\n")) + "goto(label_0);\n";
            string Walk(params int[] points) => WalkStanding(0, points);
            // (one who walks about: he stops at Twinsen, or anyone else in his way -- CHECK_OBJ_COL -- and goes on once it's clear)
            SceneActorModel? Walker(SceneActorModel? a) { if (a is not null) a.Flags |= 1u; return a; }
            // the yard chief on his round of the bays: the side job
            s.Add(Walker(Person(379, 49.5, 13.5, Y, 0)), BuTalker($@"            if (3 == var_game({CouplingVar}))
            {{
                message({Say(BuLine.ChiefDone)});
            }}
            else if (2 == var_game({CouplingVar}))
            {{
                message({Say(BuLine.ChiefThanks)});
                set_var_game({CouplingVar}, 3);
                set_var_game({BuLuckVar}, 1);
            }}
            else if (1 == var_game({CouplingVar}))
            {{
                message({Say(BuLine.ChiefWait)});
            }}
            else
            {{
                message({Say(BuLine.ChiefAsk)});
                set_var_game({CouplingVar}, 1);
            }}"), Walk(s.Pt(BuC(49.5), Y, BuC(28.5)), s.Pt(BuC(48.6), Y, BuC(39.5)), s.Pt(BuC(49.5), Y, BuC(13.5))));
            s.Add(Person(255, 48.4, 9.5, Y, 3072), BuTalker(BuTurns(s, Say(BuLine.Welder), Say(BuLine.WelderMore))));
            s.Add(Person(468, 43.5, 26.7, Y, 2048), Line(BuLine.MechA));
            s.Add(Person(459, 45.6, 26.7, Y, 2048), Line(BuLine.MechB));
            s.Add(Person(46, 45.5, 38, Y, 2048), Line(BuLine.TestMech));
            // (not body 120: his entity is a man sat on a ledge, his legs 500 under where he is -- in the floor here)
            s.Add(Person(61, 51.6, 55.5, Y, 3072), Line(BuLine.Painter));
            s.Add(Person(41, 33, 54.5, Y, 2048), Line(BuLine.Fitter));
            // (his entity's first animation has him sitting, its people the audience on Celebration Island's steps: he sat in the air between two
            // walks -- the user, 2026-12-28, "an NPC sitting in mid-air"; 131 is his stand)
            var apprentice = Walker(Person(68, 13.5, 49.5, Y, 0));
            if (apprentice is not null) apprentice.Anim = 131;
            s.Add(apprentice, Line(BuLine.Apprentice), WalkStanding(131, s.Pt(BuC(9.6), Y, BuC(55)), s.Pt(BuC(13.5), Y, BuC(49.5))));
            s.Add(Person(143, 7.2, 25.5, Y, 1024), Line(BuLine.FuelHand));
            s.Add(Person(119, 23.2, 38.2, Y, 1024), BuTalker($@"            if (0 == var_game({ClueTemple}))
            {{
                message({Say(BuLine.HandClue)});
                {Clue(ClueTemple)}
            }}
            else
            {{
{BuTurns(s, Say(BuLine.HandMore), Say(BuLine.HandClue))}
            }}"));
            s.Add(Person(144, 38.5, 4.4, Y, 0), Line(BuLine.Dispatcher));
            s.Add(Person(46, 27, 20.6, Y, 0), Line(BuLine.PilotA));
            s.Add(Walker(Person(143, 24.5, 21.2, Y, 1024)), Line(BuLine.PilotB), Walk(s.Pt(BuC(31.5), Y, BuC(21.2)), s.Pt(BuC(24.5), Y, BuC(21.2))));
            s.Add(Person(54, 51.2, 24.6, Y, 3072), Line(BuLine.Customer));
            s.Add(Person(142, 22.5, 59.2, Y, 2048), BuTalker(PouredBy(Say(BuLine.CookFlask), $"                message({Say(BuLine.Cook)});").TrimEnd()));
            s.Add(Person(133, 24.5, 57.3, Y, 3072), Line(BuLine.OffShiftA));
            s.Add(Person(48, 21.3, 57.8, Y, 1024), Line(BuLine.OffShiftB));
            s.Add(Walker(Person(56, 12.5, 48.6, Y, 1024)), Line(BuLine.PorterA), Walk(s.Pt(BuC(36), Y, BuC(49.6)), s.Pt(BuC(12.5), Y, BuC(48.6))));
            s.Add(Walker(Person(60, 50.6, 30, Y, 2048)), Line(BuLine.PorterB), Walk(s.Pt(BuC(50.6), Y, BuC(15)), s.Pt(BuC(50.6), Y, BuC(30))));
            return s.Done();
        });
    }

    // ---- scene 11: the Undercroft
    private const int CustomsCleared = 40, WeighZone = 1, PastBoomZone = 2;
    private static void BuUndercroftStory(BuHelp h)
    {
        var (b, Say, Person, Prop) = h;
        const int Shed = Bu.ShedY, Landing = Bu.LandingY, Hall = Bu.HallY;
        b.Edit(Bu.UndercroftScene, $"the Undercroft: the sweeper, customs' weighbridge and barrier, the cargo lift and its porter, the conveyor's crates, the storekeeper and the flux coupling ({CouplingVar}), the Blast Door", model =>
        {
            var s = new BuStage(b, model);
            string Line(BuLine l, int reach = BuTalk) => BuTalker($"            message({Say(l)});", "", reach);
            s.Sense(WeighZone, BuC(Bu.WeighX0), BuC(Bu.WeighX1 + 1) - 1, BuC(7), BuC(12) - 1, Shed - 100, Shed + 1500);
            s.Sense(PastBoomZone, BuC(Bu.CustomsBoomX + 1), BuC(Bu.CustomsBoomX + 6) - 1, BuC(7), BuC(12) - 1, Shed - 100, Shed + 1500);
            s.Add(Person(46, 14.5, 5.6, Shed, 0), Line(BuLine.Sweeper));
            // customs: the car on the plate is asked once a visit, and any answer lifts the barrier; a car coming up from the yard is waved through
            s.Add(Person(143, 24.6, 6.4, Shed, 0), $@"void comportement_0()
{{
    if (0 == var_cube({CustomsCleared}) && {Driving} == comportement_hero())
    {{
        if ({WeighZone} == zone_obj(0))
        {{
            set_var_cube({CustomsCleared}, 1);
            set_comportement(comportement_1);
        }}
        else if ({PastBoomZone} == zone_obj(0))
        {{
            set_var_cube({CustomsCleared}, 1);
        }}
    }}
    swif (1 == action())
    {{
        if ({BuTalk} > distance(0) && {Driving} != comportement_hero())
        {{
            message({Say(BuLine.CustomsFoot)});
        }}
    }}
}}

void comportement_1()
{{
    add_choice({Say(BuLine.DeclLicence)});
    add_choice({Say(BuLine.DeclHelmet)});
    add_choice({Say(BuLine.DeclNothing)});
    ask_choice({Say(BuLine.CustomsAsk)});
    message({Say(BuLine.CustomsOk)});
    set_comportement(comportement_0);
}}
");
            s.Add(Prop(BuProps.BoomDownZ, BuC(Bu.CustomsBoomX) + 256, Shed, BuC(9.5), 0, false, false), $@"void comportement_0()
{{
    if (1 == var_cube({CustomsCleared}))
    {{
        body({BuProps.BoomUpZ});
        set_comportement(comportement_1);
    }}
}}

void comportement_1()
{{
}}
");
            // the cargo lift between the Landing and the shed, its porter
            int liftLow = s.Pt(Bu.CargoLift.X, Landing + 80, Bu.CargoLift.Z), liftHigh = s.Pt(Bu.CargoLift.X, Shed - 300, Bu.CargoLift.Z);
            s.Add(Prop(BuProps.Lift, Bu.CargoLift.X, Landing + 80, Bu.CargoLift.Z, 0, false, true), BuStill, $"label(0);\nwait_nb_second(6);\nspeed(380);\ngoto_point_3d({liftHigh});\nwait_nb_second(5);\ngoto_point_3d({liftLow});\ngoto(label_0);\n");
            s.Add(Person(60, 46.6, 22.7, Landing, 0), Line(BuLine.LiftPorter));
            // the conveyor's crates, riding down beside both flights
            var way = new[] { (12.3, Shed), (17.0, Shed), (23.0, Landing), (34.0, Landing), (40.0, Hall), (45.8, Hall) }.Select(p => s.Pt(Bu.ConveyorX, p.Item2 + 205 + BuProps.CrateUp, BuC(p.Item1))).ToArray();
            for (var k = 0; k < 4; k++)
                s.Add(Prop(BuProps.Crate, Bu.ConveyorX, Shed + 205 + BuProps.CrateUp, BuC(12.3), 0, false, true), BuStill,
                    $"label(0);\npos_point({way[0]});\nwait_nb_second({1 + k * 6});\n\nlabel(1);\npos_point({way[0]});\nspeed(560);\n{string.Concat(way.Skip(1).Select(p => $"goto_point_3d({p});\n"))}goto(label_1);\n");
            // the storekeeper behind his counter in the Old Crypt: the coupling, whichever of them Twinsen meets first
            s.Add(Person(114, 41.4, 30.9, Landing, 1024), BuTalker($@"            if (3 == var_game({CouplingVar}))
            {{
                message({Say(BuLine.StoreDone)});
            }}
            else if (2 == var_game({CouplingVar}))
            {{
                message({Say(BuLine.StoreHave)});
            }}
            else if (1 == var_game({CouplingVar}))
            {{
                message({Say(BuLine.StoreFind)});
                set_var_game({CouplingVar}, 2);
            }}
            else
            {{
                message({Say(BuLine.StoreSince)});
                set_var_game({CouplingVar}, 2);
            }}", "", 2100));
            s.Add(Person(56, 58.9, 42.7, Hall, 3072), Line(BuLine.NookPorter));
            // the Blast Door: its two leaves slide apart as anyone comes up to it; open already for whoever comes in from the yard
            foreach (var side in new[] { -1, 1 })
            {
                var shut = s.Pt(BuC(52.5) + side * 645, Hall, Bu.BlastZ); var away = s.Pt(BuC(52.5) + side * 1960, Hall, Bu.BlastZ);
                s.Add(Prop(BuProps.BlastLeaf, BuC(52.5) + side * 645, Hall, Bu.BlastZ, 0, false, true), $@"void comportement_0()
{{
    if (2600 > distance(0))
    {{
        set_track(label_3);
        set_comportement(comportement_2);
    }}
    else
    {{
        set_comportement(comportement_1);
    }}
}}

void comportement_1()
{{
    if (5200 > distance(0))
    {{
        set_track(label_1);
        set_comportement(comportement_2);
    }}
}}

void comportement_2()
{{
}}
", $"label(0);\nstop();\n\nlabel(1);\nspeed(1500);\ngoto_point_3d({away});\nstop();\n\nlabel(3);\npos_point({away});\nstop();\n");
            }
            return s.Done();
        });
    }

    // ---- scene 10: the Temple Road
    private const int KeeperGreeted = 40, DoorsOpen = 41, SunStep = 42, SunCarStill = 43, DoorEastZone = 1, DoorWestZone = 2, SunZone = 3;
    private static void BuRoadStory(BuHelp h)
    {
        var (b, Say, Person, Prop) = h;
        const int Upper = Bu.UpperY, Middle = Bu.MiddleY, Lower = Bu.LowerY;
        b.Edit(Bu.RoadScene, $"the Temple Road: the keeper (his postcards), the students, the miner in his cart, the Great Doors and their plates, the three sun plates and the Sanctum ({SanctumVar}), the Esmers' foreman", model =>
        {
            var s = new BuStage(b, model);
            string Line(BuLine l, int reach = BuTalk) => BuTalker($"            message({Say(l)});", "", reach);
            // the keeper before his lodge: his word to the first racer to drive in; on Action his welcome and his hint in turn (and the
            // postcard nobody wants, on Dottie's flask hunt)
            var keeperVar = s.Var++;
            s.Add(Person(252, 4.5, 5.3, Upper, 0), BuTalker(HuntVendor($@"            if (1 == var_game({SanctumVar}) && 0 == var_cube({keeperVar}))
            {{
                message({Say(BuLine.KeeperSanctum)});
                set_var_cube({keeperVar}, 1);
            }}
            else
            {{
{BuTurns(s, Say(BuLine.KeeperFoot), Say(BuLine.KeeperHint))}
            }}"), $@"    if (0 == var_cube({KeeperGreeted}) && 2600 > distance(0) && {Driving} == comportement_hero())
    {{
        set_var_cube({KeeperGreeted}, 1);
        if (4 == chapter())
        {{
            message({Say(BuLine.KeeperCar)});
        }}
    }}
"));
            // (the students: a quetch girl, a grobo and two spheros -- body 124 and its twin 199 are Flick's)
            s.Add(Person(45, 26.5, 5.3, Upper, 0), Line(BuLine.StudentScaffold));
            s.Add(Person(126, 29.3, 5.4, Upper, 0), Line(BuLine.StudentSigns));
            s.Add(Person(43, 46.6, 22.4, Middle, 0), Line(BuLine.StudentCamp));
            s.Add(Person(42, 42.8, 22.6, Middle, 1024), Line(BuLine.StudentDig));
            s.Add(Person(379, 55, 43.6, Lower, 0), Line(BuLine.Foreman));
            // the miner in his cart at the end of his rails (the flask hunt's: how Dottie's rock fall opens)
            s.Add(Prop(BuProps.Cart, Bu.MinerCart.X, Middle, Bu.MinerCart.Z, 1024, true, false), BuStill);
            var miner = Person(222, Bu.MinerCart.X / 512.0, Bu.MinerCart.Z / 512.0, Middle + 150, 3072);
            if (miner is not null) { miner.Flags = 0; miner.Armor = WalkOverArmour; }   // (in his cart, which is solid)
            s.Add(miner, BuTalker(HuntMiner($"            message({Say(BuLine.Miner)});"), "", 1800));

            // the Great Doors: two stone leaves across the road, apart for the visit once the car stands on a plate before them
            s.Sense(DoorEastZone, BuC(Bu.PlateEastX0), BuC(Bu.PlateEastX0 + 3) - 1, BuC(Bu.DoorsZ0), BuC(Bu.DoorsZ1 + 1) - 1, Middle - 100, Middle + 1500);
            s.Sense(DoorWestZone, BuC(Bu.PlateWestX0), BuC(Bu.PlateWestX0 + 3) - 1, BuC(Bu.DoorsZ0), BuC(Bu.DoorsZ1 + 1) - 1, Middle - 100, Middle + 1500);
            double leafX = BuC(Bu.DoorsX + 2) + 150;
            foreach (var (name, side) in new[] { ("doorN", -1), ("doorS", 1) })
            {
                var z = BuC(Bu.DoorsZ0) + 1280 + side * 640;
                var away = s.Pt(leafX, Middle, z + side * 1400);
                s.Add(Prop(BuProps.StoneLeaf, leafX, Middle, z, 0, true, true), BuStill, $"label(0);\nstop();\n\nlabel(1);\nspeed(700);\ngoto_point_3d({away});\nstop();\n", name);
            }
            // the three sun plates (west to east: noon's, sunrise's, sunset's signs), their lights; parked on in the painting's order --
            // sunrise, noon, sunset -- the Sanctum's gate lifts; a wrong one puts the lights out
            int[] lightAt = { 2, 1, 3 };   // (the step each plate's light shows from)
            for (var k = 0; k < 3; k++)
            {
                s.Sense(SunZone + k, BuC(Bu.SunPlateX0[k]) + 200, BuC(Bu.SunPlateX0[k] + 3) - 200, BuC(Bu.SunPlateZ0) + 200, BuC(Bu.SunPlateZ0 + 3) - 200, Middle - 100, Middle + 1500);
                s.Add(Prop(BuProps.PlateLit, BuC(Bu.SunPlateX0[k]) + 768, Middle, BuC(Bu.SunPlateZ0) + 768, 0, false, false), $@"void comportement_0()
{{
    if ({lightAt[k]} <= var_cube({SunStep}) || 1 == var_game({SanctumVar}))
    {{
        invisible(0);
    }}
    else
    {{
        invisible(1);
    }}
}}
");
            }
            var gateUp = s.Pt(Bu.SanctumGate.X, Middle + 1500, Bu.SanctumGate.Z);
            s.Add(Prop(BuProps.Bars, Bu.SanctumGate.X, Middle, Bu.SanctumGate.Z, 0, true, true), $@"void comportement_0()
{{
    if (1 == var_game({SanctumVar}))
    {{
        obj_col(0);
        set_armure({WalkOverArmour});
        set_track(label_3);
    }}
    set_comportement(comportement_1);
}}

void comportement_1()
{{
}}
", $"label(0);\nstop();\n\nlabel(1);\nspeed(420);\ngoto_point_3d({gateUp});\n\nlabel(2);\nstop();\n\nlabel(3);\npos_point({gateUp});\nstop();\n", "bars");
            var director = RaceTrackScenes.InvisibleHelper((int)BuC(18), Middle, (int)BuC(30));
            s.Add(director, $@"void comportement_0()
{{
    if (0 == var_cube({DoorsOpen}) && {Driving} == comportement_hero())
    {{
        if ({DoorEastZone} == zone_obj(0) || {DoorWestZone} == zone_obj(0))
        {{
            set_var_cube({DoorsOpen}, 1);
            set_track_obj({{a:doorN}}, label_1);
            set_track_obj({{a:doorS}}, label_1);
        }}
    }}
    if (0 == var_game({SanctumVar}) && {Driving} == comportement_hero())
    {{
        if ({SunZone + 1} == zone_obj(0))
        {{
            if (1 != var_cube({SunStep}))
            {{
                set_var_cube({SunStep}, 1);
            }}
        }}
        else if ({SunZone} == zone_obj(0))
        {{
            if (1 == var_cube({SunStep}))
            {{
                set_var_cube({SunStep}, 2);
            }}
            else if (2 != var_cube({SunStep}))
            {{
                set_var_cube({SunStep}, 0);
            }}
        }}
        else if ({SunZone + 2} == zone_obj(0))
        {{
            if (2 == var_cube({SunStep}))
            {{
                set_var_cube({SunStep}, 3);
                set_var_game({SanctumVar}, 1);
                set_var_cube({SunCarStill}, 1);
                cinema_mode(1);
                cam_follow({{a:bars}});
                set_track_obj({{a:bars}}, label_1);
                set_comportement(comportement_1);
            }}
            else
            {{
                set_var_cube({SunStep}, 0);
            }}
        }}
    }}
}}

void comportement_1()
{{
    if (2 == l_track_obj({{a:bars}}))
    {{
        cam_follow(0);
        cinema_mode(0);
        set_var_cube({SunCarStill}, 0);
        set_armure_obj({{a:bars}}, {WalkOverArmour});
        set_comportement(comportement_0);
    }}
}}
");
            // the Sanctum's inscription, read at the sun-chariot's relief
            s.Add(Prop(BuProps.Broom, Bu.SanctumRelief.X, Middle, Bu.SanctumRelief.Z + 500, 0, false, false), Line(BuLine.Sanctum, 1300));
            return s.Done();
        });
    }
}

using System.IO;
using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;
using LBAAssembler.Terrain.Moon;

namespace LBAAssembler.Terrain;

// The Emerald Moon made alive, outside (the user, 2026-12-27: "Tomorrow we also need to look at the Emerald Moon, the place feels very flat
// currently, we need to look at making it feel more alive. It has barely any NPCs since we removed all of the enemies which doesn't help";
// 2026-12-28, of the plan: "Let's make all of the moon changes. Go with all of your suggestions for it"). Thirteen people at work round the
// base's doors, on the apron and at the start line, each with a word for whoever asks, and what they work with. Three states, by the
// chapter's own variable (QHal): HAL down and everything done by hand -- crates carried, lamps lit with a match, a door cranked open; HAL
// mended, and the lamps, the scanners, the lifter and the baggage cart run themselves again; the race won. The first time Twinsen comes
// out with HAL mended he sees it all come on (ApronVar). The models: Terrain/Moon (ApronSuit, ApronMoves, ApronThings); the lines:
// RaceTrackStory.MoonApron.Lines.cs; each scene's people: RaceTrackStory.MoonApron.Scenes.cs.
internal static partial class RaceTrackStory
{
    // how far the station has come on again: 0 dark, 1 its lamps lit, 2 the scanners turning, 3 its machines and the crew at their ease, 4 all
    // seen, 5 the winner congratulated over the horns
    internal const int ApronVar = 402;
    private const int ApronLamps = 1, ApronScanners = 2, ApronMachines = 3, ApronSeen = 4, ApronWon = 5;
    private const int ApronReach = 1200;
    private const uint ApronPersonFlags = 0x100802;          // (drawn in depth, on the ground, stopped by the bricks)
    private const int ApronStart = 229, ApronPads = 230, ApronX = 231, ApronDispatch = 232;

    // one of the outside scenes being furnished: the builder's stage with what its people and things share
    private sealed class ApronScene(IslandBeatsA b, SceneModel model, IslandFile? ile, Func<ApronLine, int> say)
    {
        public readonly BuStage S = new(b, model);
        public readonly string Game = b.GameDirectory;
        public int Talk, Blink;                               // (one answer a press; the lamps' beat)
        public int Say(ApronLine l) => say(l);
        // the ground there
        public int Ground(double x, double z) => ile is null ? 325 : (int)Math.Round(IslandOps.Altitude(ile, model.CubeX * IslandFile.CubeSize + x, model.CubeY * IslandFile.CubeSize + z) ?? 325);
        public int At(double x, double z) => S.Pt(x, Ground(x, z), z);
        // a point to walk at so as to stop at (x, z): the engine is there half a thousand units early
        public int To((double X, double Z) from, (double X, double Z) to)
        {
            double dx = to.X - from.X, dz = to.Z - from.Z, len = Math.Max(1, Math.Sqrt(dx * dx + dz * dz));
            return At(to.X + dx / len * 470, to.Z + dz / len * 470);
        }
        public static int Heading((double X, double Z) from, (double X, double Z) to) => ((int)Math.Round(Math.Atan2(to.X - from.X, to.Z - from.Z) * 2048 / Math.PI) + 4096) % 4096;

        // one of the crew; `walks`: he goes about, and nobody is stopped by him
        public SceneActorModel Person(int body, double x, double z, int beta, bool walks = false, int? y = null)
        {
            var a = SceneOps.BlankActor(SceneGame.Lba2, (int)x, y ?? Ground(x, z), (int)z, ApronCrew.Entity(Game));
            a.Body = body; a.Anim = ApronMoves.Stand; a.Beta = beta & 4095; a.Flags = ApronPersonFlags; a.Armor = walks ? WalkOverArmour : 51; a.LifePoints = -1; a.Move = 3; a.HitForce = 0;
            return a;
        }
        public SceneActorModel Thing(int generic, double x, int y, double z, int beta = 0, bool moves = false, int anim = ApronThings.Still) => ApronThings.Actor(Game, generic, (int)x, y, (int)z, beta, moves, anim);

        // on Action, near: a line -- the first of them asked the only one to answer
        public string Answer(string line, int reach = ApronReach) => $@"    swif (1 == action())
    {{
        if ({reach} > distance(0) && {Driving} != comportement_hero() && 0 == var_cube({Talk}))
        {{
            set_var_cube({Talk}, 1);
            {line}
        }}
    }}
";
        public string Line(ApronLine l) => $"message({Say(l)});";

        // Someone's life in the three states: the label of each (his place and what he does there), his line in each; `coming`: the label he
        // goes on from when HAL's machines take over before his eyes (his awake one, if he needn't walk), `comes` when he can
        public string Crew(ApronLine hand, ApronLine awake, ApronLine won, int handAt, int awakeAt, int wonAt, int coming = -1, string handDoes = "", string awakeDoes = "", string? comes = null, int reach = ApronReach) => $@"void comportement_0()
{{
    if ({HalWon} <= var_game({QHal}))
    {{
        set_track(label_{wonAt});
        set_comportement(comportement_3);
    }}
    else if ({HalMended} == var_game({QHal}) && {ApronMachines} <= var_game({ApronVar}))
    {{
        set_track(label_{awakeAt});
        set_comportement(comportement_2);
    }}
    else
    {{
        set_track(label_{handAt});
        set_comportement(comportement_1);
    }}
}}

void comportement_1()
{{
{Answer(Line(hand), reach)}{handDoes}    if ({HalMended} <= var_game({QHal}) && {ApronMachines} <= var_game({ApronVar}){(comes is null ? "" : $" && {comes}")})
    {{
{(coming < 0 && awakeAt == handAt ? "" : $"        set_track(label_{(coming < 0 ? awakeAt : coming)});\n")}        set_comportement(comportement_2);
    }}
}}

void comportement_2()
{{
{Answer(Line(awake), reach)}{awakeDoes}    if ({HalWon} <= var_game({QHal}))
    {{
{(wonAt == awakeAt ? "" : $"        set_track(label_{wonAt});\n")}        set_comportement(comportement_3);
    }}
}}

void comportement_3()
{{
{Answer(Line(won), reach)}{awakeDoes}}}
";
        // a thing dark till the station has come on so far, then alight (or turning)
        public string Comes(int stage, int body, int anim = ApronThings.Still) => $@"void comportement_0()
{{
    if ({stage} <= var_game({ApronVar}))
    {{
        body({body});
        anim({anim});
        set_comportement(comportement_1);
    }}
}}

void comportement_1()
{{
}}
";
        // a lamp that goes on and off once the station has come on
        public string Blinks(int off, int on) => $@"void comportement_0()
{{
    if ({ApronLamps} <= var_game({ApronVar}))
    {{
        set_comportement(comportement_1);
    }}
}}

void comportement_1()
{{
    swif (1 == l_track_obj({Blink}))
    {{
        body({on});
    }}
    swif (2 == l_track_obj({Blink}))
    {{
        body({off});
    }}
}}
";
    }

    private static void MoonApron(IslandBeatsA b)
    {
        if (ApronLines.Length != Enum.GetValues<ApronLine>().Length) throw new InvalidOperationException("the Moon's apron's lines and their names don't match");
        if (new[] { ApronStart, ApronPads, ApronX, ApronDispatch }.Any(s => !b.Store.SceneExists(s))) { b.Log.Add("the Moon's crew outside left out: no scene 229 to 232"); return; }
        var file = RaceTrackIsland.Emerald.IslandByte + 3;
        var first = GroupB.AddLines(b.GameDirectory, file, ApronLines, b.Log, "the Moon's crew outside's");
        int Say(ApronLine l) => first + (int)l;
        foreach (var said in new[] { ApronLine.CryHal, ApronLine.CryZx, ApronLine.TanOpen, ApronLine.TanWon }) GroupB.MarkSay(b.GameDirectory, file, Say(said), b.Log, $"the station's {said}");
        ApronCrew.Entity(b.GameDirectory); ApronThings.Entity(b.GameDirectory);
        b.Log.AddRange(ApronCrew.Log); b.Log.AddRange(ApronThings.Log);
        IslandFile? ile = null;
        try { ile = IslandFile.Load(Path.Combine(b.GameDirectory, RaceTrackIsland.Emerald.IleFile)); } catch (Exception e) when (e is IOException or InvalidDataException) { b.Log.Add($"the Moon's crew outside: the ground unread ({e.Message})"); }
        void In(int scene, string what, Action<ApronScene> furnish) => b.Edit(scene, what, model =>
        {
            var a = new ApronScene(b, model, ile, Say);
            furnish(a);
            return a.S.Done();
        });
        In(ApronPads, "the apron at work: the cargo lighter unloaded by hand or by HAL's lifter, the bowser, the baggage, the lamps, the marshal and her wands", ApronPadsScene);
        In(ApronDispatch, "the surveyor, the rover on its jacks and its mechanic, the runner between Dispatch and the square door", ApronDispatchScene);
        In(ApronX, "the X door's keeper at his crank, the sweeper, the signal mast", ApronXScene);
        In(ApronStart, "HAL's pit mechanic and the start lights' electrician on his slab", ApronStartScene);
    }

    // What every one of the four has: the unseen director -- the station come on again the first time Twinsen is out of doors with HAL
    // mended, a look over it, what's lit and turning a step at a time -- the lamps' beat, the station's horns, the saucer overhead.
    // `look`: where the picture goes for that, and which way it looks
    private static void ApronShared(ApronScene a, (int X, int Y, int Z) horns, (int X, int Y, int Z, int Beta) look, (int X, int Z) skyFrom, (int X, int Z) skyTo, int skyY, int skyWait)
    {
        var s = a.S; a.Talk = s.Var++;
        var director = RaceTrackScenes.InvisibleHelper(look.X, look.Y, look.Z); director.Move = 3;
        s.Add(director, $@"void comportement_0()
{{
    if ({HalWon} <= var_game({QHal}))
    {{
        if ({ApronSeen} > var_game({ApronVar}))
        {{
            set_var_game({ApronVar}, {ApronSeen});
        }}
        set_comportement(comportement_3);
    }}
    else if ({HalMended} == var_game({QHal}))
    {{
        if (0 == var_game({ApronVar}))
        {{
            set_comportement(comportement_1);
        }}
        else
        {{
            set_var_game({ApronVar}, {ApronSeen});
            set_comportement(comportement_3);
        }}
    }}
    else
    {{
        set_comportement(comportement_3);
    }}
}}

void comportement_1()
{{
    set_var_cube({a.Talk}, 0);
    if ({Driving} == comportement_hero())
    {{
        set_var_game({ApronVar}, {ApronSeen});
        set_comportement(comportement_3);
    }}
    else if (1 == var_game({HeroFreeVar}))
    {{
        set_dir_obj(0, NO_MOVE);
        cinema_mode(1);
        cam_follow({{a:look}});
        camera_center(0);
        set_track(label_1);
        set_comportement(comportement_2);
    }}
}}

void comportement_2()
{{
    set_var_cube({a.Talk}, 1);
    swif (2 == l_track())
    {{
        set_var_game({ApronVar}, {ApronLamps});
        sample(510);
    }}
    swif (3 == l_track())
    {{
        set_var_game({ApronVar}, {ApronScanners});
        sample(510);
    }}
    swif (4 == l_track())
    {{
        set_var_game({ApronVar}, {ApronMachines});
        sample(552);
    }}
    swif (5 == l_track())
    {{
        message_obj({{a:horn}}, {a.Say(ApronLine.TanOpen)});
    }}
    if (6 == l_track() || (2 <= l_track() && 1 == action()))
    {{
        cam_follow(0);
        camera_center(0);
        cinema_mode(0);
        set_dir_obj(0, MOVE_MANUAL);
        set_track(label_6);
        set_var_game({ApronVar}, {ApronSeen});
        set_comportement(comportement_3);
    }}
}}

void comportement_3()
{{
    set_var_cube({a.Talk}, 0);
    if ({HalMended} == var_game({QHal}) && 0 == var_game({ApronVar}))
    {{
        set_comportement(comportement_1);
    }}
}}
", "label(0);\nstop();\n\nlabel(1);\nwait_nb_dizieme(14);\n\nlabel(2);\nwait_nb_dizieme(16);\n\nlabel(3);\nwait_nb_dizieme(16);\n\nlabel(4);\nwait_nb_dizieme(14);\n\nlabel(5);\nwait_nb_dizieme(42);\n\nlabel(6);\nstop();\n", "director");
        var pan = RaceTrackScenes.InvisibleHelper(look.X, look.Y, look.Z); pan.Beta = look.Beta;
        s.Add(pan, BuStill, null, "look");
        var beat = RaceTrackScenes.InvisibleHelper(look.X, look.Y, look.Z); beat.Move = 3;
        a.Blink = s.Add(beat, BuStill, "label(1);\nwait_nb_dizieme(5);\n\nlabel(2);\nwait_nb_dizieme(9);\ngoto(label_1);\n", "beat");
        // the horns, in the station's voice: HAL calling out while he is down, now and then; the winner, once
        var h = s.Add(a.Thing(ApronThings.HornPost, horns.X, horns.Y, horns.Z), $@"void comportement_0()
{{
    if ({HalMended} > var_game({QHal}) && 1 == var_game({HeroFreeVar}))
    {{
        swif (1 == l_track())
        {{
            message({a.Say(ApronLine.CryHal)});
        }}
        swif (3 == l_track())
        {{
            message({a.Say(ApronLine.CryZx)});
        }}
    }}
    if ({HalWon} <= var_game({QHal}) && {ApronSeen} == var_game({ApronVar}) && 4 == chapter() && 1 == var_game({HeroFreeVar}))
    {{
        set_var_game({ApronVar}, {ApronWon});
        message({a.Say(ApronLine.TanWon)});
    }}
}}
", "label(0);\nwait_nb_second(11);\nwait_nb_second_rnd(14);\n\nlabel(1);\nwait_nb_second(1);\n\nlabel(2);\nwait_nb_second(16);\nwait_nb_second_rnd(16);\n\nlabel(3);\nwait_nb_second(1);\ngoto(label_0);\n", "horn");
        s.Model.Actors[h].CoulObj = HalVoice;
        // the saucer overhead
        s.Add(a.Thing(ApronThings.ShuttleA, skyFrom.X, skyY, skyFrom.Z, ApronScene.Heading(skyFrom, skyTo), true), $@"void comportement_0()
{{
    if (2 == l_track())
    {{
        swif (1 == l_track_obj({a.Blink}))
        {{
            body({ApronThings.ShuttleA});
        }}
        swif (2 == l_track_obj({a.Blink}))
        {{
            body({ApronThings.ShuttleB});
        }}
    }}
}}
", $"label(0);\nno_body();\nwait_nb_second({skyWait});\nwait_nb_second_rnd(30);\n\nlabel(1);\npos_point({s.Pt(skyFrom.X, skyY, skyFrom.Z)});\nbeta({ApronScene.Heading(skyFrom, skyTo)});\nbody({ApronThings.ShuttleA});\nspeed(3600);\n\nlabel(2);\ngoto_point_3d({s.Pt(skyTo.X, skyY + 1200, skyTo.Z)});\ngoto(label_0);\n", "over");
    }

    // The apron's things seen from the scenes round theirs (RACEMOD.CPP far_actor=): where the folder's build put them, those that light up or
    // turn by how far the station has come on (ApronVar); null with none
    internal static string? MoonApronKeys(string gameDirectory)
    {
        var island = RaceTrackIsland.Emerald;
        var keys = new System.Text.StringBuilder();
        try
        {
            var store = new SceneStore(SceneGame.Lba2, gameDirectory);
            var scenes = new[] { ApronStart, ApronPads, ApronX, ApronDispatch }.Where(store.SceneExists).Select(n => (Scene: n, Model: store.Load(n))).ToList();
            if (scenes.Count < 4) return null;
            int things = ApronThings.Find(gameDirectory), crew = ApronCrew.Find(gameDirectory);
            if (things < 0 || crew < 0) return null;
            foreach (var (scene, m) in scenes)
                foreach (var t in m.Actors.Skip(1).Where(x => x.Entity == things || x.Entity == crew))
                {
                    var kind = t.Body & 0xFF;
                    void Key(int body, int anim, int from, int to) => keys.Append($"far_actor={island.IslandByte} {scene} {t.Entity} {body} {anim} {m.CubeX * IslandFile.CubeSize + t.X} {t.Y} {m.CubeY * IslandFile.CubeSize + t.Z} {t.Beta} {ApronVar} {from} {to}\n");
                    if (t.Entity == things)
                        switch (kind)
                        {
                            case ApronThings.LighterDark: Key(kind, -1, 0, 0); Key(ApronThings.LighterLit, -1, 1, 99); break;
                            case ApronThings.MastOff: Key(kind, -1, 0, 0); Key(ApronThings.MastOn, -1, 1, 99); break;
                            case ApronThings.PadLightsOff: Key(kind, -1, 0, 0); Key(ApronThings.PadLightsOn, ApronThings.Chase, 1, 99); break;
                            case ApronThings.ScannerOff: Key(kind, -1, 0, 1); Key(ApronThings.ScannerOn, ApronThings.DishTurn, 2, 99); break;
                            case ApronThings.PumpDead: Key(kind, -1, 0, 2); Key(ApronThings.PumpOn, -1, 3, 99); break;
                            case ApronThings.StackLeft: Key(ApronThings.StackLeft + 1, -1, 0, 2); Key(ApronThings.StackLeft + 2, -1, 3, 99); break;
                            case ApronThings.StackRight + 1: Key(ApronThings.StackRight + 1, -1, 0, 99); break;
                            case ApronThings.StackBase or ApronThings.Bowser or ApronThings.Slab or ApronThings.HornPost or ApronThings.RoverOnJacks: Key(kind, -1, 0, 99); break;
                        }
                    else
                        switch (kind)
                        {
                            case ApronSuit.Electrician: Key(kind, ApronMoves.LookUp, 0, 2); Key(kind, ApronMoves.ArmsFolded, 3, 99); break;
                            case ApronSuit.Marshal: Key(kind, ApronMoves.WaveOn, 0, 99); break;
                        }
                }
        }
        catch (Exception e) when (e is IOException or InvalidDataException or ArgumentException) { return null; }
        return keys.Length == 0 ? null : keys.ToString();
    }
}

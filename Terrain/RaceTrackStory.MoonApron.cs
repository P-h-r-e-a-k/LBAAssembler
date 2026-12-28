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
    internal const int ApronLamps = 1, ApronScanners = 2, ApronMachines = 3, ApronSeen = 4, ApronWon = 5;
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

        // one of the crew; `walks`: he goes about, and nobody is stopped by him. (No move of his own: with the track's, 3, a track that has
        // come to its `stop` starts over from its first label, whatever his life has set him to)
        public SceneActorModel Person(int body, double x, double z, int beta, bool walks = false, int? y = null)
        {
            var a = SceneOps.BlankActor(SceneGame.Lba2, (int)x, y ?? Ground(x, z), (int)z, ApronCrew.Entity(Game));
            a.Body = body; a.Anim = ApronMoves.Stand; a.Beta = beta & 4095; a.Flags = ApronPersonFlags; a.Armor = walks ? WalkOverArmour : 51; a.LifePoints = -1; a.Move = 0; a.HitForce = 0;
            return a;
        }
        public SceneActorModel Thing(int generic, double x, int y, double z, int beta = 0, bool moves = false, int anim = ApronThings.Still) => ApronThings.Actor(Game, generic, (int)x, y, (int)z, beta, moves, anim);

        // on Action, near: a line -- the first of them asked the only one to answer (`also`: a condition more)
        public string Answer(string line, int reach = ApronReach, string also = "") => $@"    swif (1 == action())
    {{
        if ({reach} > distance(0) && {Driving} != comportement_hero() && 0 == var_cube({Talk}){also})
        {{
            set_var_cube({Talk}, 1);
            {line}
        }}
    }}
";
        public string Line(ApronLine l) => $"message({Say(l)});";

        // Someone's life in the three states: the label of each (his place and what he does there), his line in each; `coming`: the label he
        // goes on from when HAL's machines take over before his eyes (his awake one, if he needn't walk), `comes` when he can; `also` and
        // `then`: a condition more for his answer, what comes of it; `post`: the Moon post's parcel for him (its bit) and what he says as he
        // takes it, in place of his line (RaceTrackStory.MoonPost)
        public string Crew(ApronLine hand, ApronLine awake, ApronLine won, int handAt, int awakeAt, int wonAt, int coming = -1, string handDoes = "", string awakeDoes = "", string? comes = null, int reach = ApronReach, string also = "", string then = "", (int Bit, ApronLine Line)? post = null)
        {
            string Said(ApronLine l) => post is { } p ? PostOr(p.Bit, Say(p.Line), Line(l)) : Line(l);
            return $@"void comportement_0()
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
{Answer(Said(hand) + then, reach, also)}{handDoes}    if ({HalMended} <= var_game({QHal}) && {ApronMachines} <= var_game({ApronVar}){(comes is null ? "" : $" && {comes}")})
    {{
{(coming < 0 && awakeAt == handAt ? "" : $"        set_track(label_{(coming < 0 ? awakeAt : coming)});\n")}        set_comportement(comportement_2);
    }}
}}

void comportement_2()
{{
{Answer(Said(awake) + then, reach, also)}{awakeDoes}    if ({HalWon} <= var_game({QHal}))
    {{
{(wonAt == awakeAt ? "" : $"        set_track(label_{wonAt});\n")}        set_comportement(comportement_3);
    }}
}}

void comportement_3()
{{
{Answer(Said(won) + then, reach, also)}{awakeDoes}}}
";
        }
        // ... and that parcel by him once he has it
        public void Post(int generic, double x, double z, int beta, int bit) => S.Add(PostParcel(b, generic, (int)x, Ground(x, z), (int)z, beta, true), PostStands(PostGiven(bit)));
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
    // `last`: the last of its three pictures, this scene's own people when their machines run again (the first is the two pads, the second the
    // scanner on Dispatch's roof, out of whichever door he came -- their stand-ins are seen from every scene round them)
    private const int ApronShot = 90;
    private static readonly (int X, int Y, int Z, int Alpha, int Beta, int Far) ApronPadsShot = (248144, 900, 275376, 250, 512, 9000), ApronDishShot = (270324, 4700, 280784, 60, 500, 4500);
    private static void ApronShared(ApronScene a, (int X, int Y, int Z) horns, (int X, int Y, int Z, int Alpha, int Beta, int Far) last)
    {
        var s = a.S; a.Talk = s.Var++;
        // (each picture a camera zone of its own, off till it is wanted, round an unseen helper high over the scene)
        int ox = s.Model.CubeX * IslandFile.CubeSize, oz = s.Model.CubeY * IslandFile.CubeSize;
        var shots = new[] { ApronPadsShot with { X = ApronPadsShot.X - ox, Z = ApronPadsShot.Z - oz }, ApronDishShot with { X = ApronDishShot.X - ox, Z = ApronDishShot.Z - oz }, last };
        for (var k = 0; k < shots.Length; k++)
        {
            var (at, shot) = (2000 + 1500 * k, shots[k]);
            s.Model.Zones.Add(new SceneZoneModel
            {
                Type = 1, Num = ApronShot + k, X0 = at - 400, X1 = at + 400, Y0 = 20000, Y1 = 21000, Z0 = 1600, Z1 = 2400,
                Info = new[] { (int)Math.Floor(shot.X / 512.0), shot.Y / 256, (int)Math.Floor(shot.Z / 512.0), shot.Alpha, shot.Beta, 0, shot.Far, 8 },
            });
            var eye = RaceTrackScenes.InvisibleHelper(at, 20500, 2000); eye.Flags |= 4;
            s.Add(eye, BuStill, null, $"shot{k}");
        }
        var director = RaceTrackScenes.InvisibleHelper(4000, 21500, 4000);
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
        set_camera({ApronShot}, 1);
        set_camera({ApronShot + 1}, 1);
        set_camera({ApronShot + 2}, 1);
        cam_follow({{a:shot0}});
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
        cam_follow({{a:shot1}});
    }}
    swif (4 == l_track())
    {{
        set_var_game({ApronVar}, {ApronScanners});
        sample(510);
    }}
    swif (5 == l_track())
    {{
        cam_follow({{a:shot2}});
    }}
    swif (6 == l_track())
    {{
        set_var_game({ApronVar}, {ApronMachines});
        sample(552);
    }}
    swif (7 == l_track())
    {{
        message_obj({{a:horn}}, {a.Say(ApronLine.TanOpen)});
    }}
    if (8 == l_track())
    {{
        set_camera({ApronShot}, 0);
        set_camera({ApronShot + 1}, 0);
        set_camera({ApronShot + 2}, 0);
        cam_follow(0);
        camera_center(0);
        cinema_mode(0);
        set_dir_obj(0, MOVE_MANUAL);
        set_track(label_8);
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
", "label(1);\nwait_nb_dizieme(13);\n\nlabel(2);\nwait_nb_dizieme(26);\n\nlabel(3);\nwait_nb_dizieme(6);\n\nlabel(4);\nwait_nb_dizieme(24);\n\nlabel(5);\nwait_nb_dizieme(6);\n\nlabel(6);\nwait_nb_dizieme(14);\n\nlabel(7);\nwait_nb_dizieme(30);\n\nlabel(8);\nstop();\n", "director");
        var beat = RaceTrackScenes.InvisibleHelper(4500, 21500, 4000);
        a.Blink = s.Add(beat, "void comportement_0()\n{\n    set_track(label_1);\n    set_comportement(comportement_1);\n}\n\nvoid comportement_1()\n{\n}\n", "label(1);\nwait_nb_dizieme(5);\n\nlabel(2);\nwait_nb_dizieme(9);\ngoto(label_1);\n", "beat");
        // the horns, in the station's voice: HAL calling out while he is down, now and then; the winner, once
        var post = a.Thing(ApronThings.HornPost, horns.X, horns.Y, horns.Z); post.Move = 3;
        var h = s.Add(post, $@"void comportement_0()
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
    }

    // The apron's things seen from the scenes round theirs (RACEMOD.CPP far_actor=): where the folder's build put them, those that light up or
    // turn by how far the station has come on (ApronVar); null with none.
    // (with the petanque player's own line: a folder with the Moon's story has both)
    internal static string? MoonFarKeys(string gameDirectory) => MoonBowlerKeys(gameDirectory) is { } bowler ? bowler + MoonApronKeys(gameDirectory) : null;
    private static string? MoonApronKeys(string gameDirectory)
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
            // (the Gallery: an actor in no scene, drawn in each -- its glass last, over what is behind it)
            void Gallery(int body, int from, int to) => keys.Append($"far_actor={island.IslandByte} -1 {things} {body} -1 {7 * IslandFile.CubeSize + ApronThings.GalleryX} {ApronThings.GalleryY} {7 * IslandFile.CubeSize + ApronThings.GalleryZ} 0 {ApronVar} {from} {to}\n");
            Gallery(ApronThings.GalleryLegs, 0, 99); Gallery(ApronThings.GalleryRoom, 0, 99); Gallery(ApronThings.GalleryInside, 0, 99); Gallery(ApronThings.GalleryDark, 0, 0); Gallery(ApronThings.GalleryLit, 1, 99); Gallery(ApronThings.GalleryGlass, 0, 99);
            // (the saucer overhead: up out of the south-west, over the start, away to the north-east and orbit -- and the next one down)
            keys.Append($"far_flight={island.IslandByte} {things} {ApronThings.ShuttleA} {ApronThings.ShuttleB} 215000 9000 300000 258000 10000 268000 322000 25000 225000 22000 80000 {ApronVar} {ApronMachines} 99\n");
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

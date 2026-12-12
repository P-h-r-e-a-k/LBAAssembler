using System.IO;
using System.Numerics;
using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// Golum's throne room (the user, 2026-11-30: "Golum sat in a redesigned back room. Massive throne surrounded by gold zilitos piled
// everywhere"; 2026-12-01: it replaces the Casino's jackpot room, scene 133 -- the terrace up the stairs behind the Casino's left arch,
// scene 135): Golum, the owner of the Casino Gloum, on a massive throne against the room's west wall, facing the way Twinsen comes in
// from the Casino's stairs (the corridor from the east), a velvet runner from the corridor's mouth to his dais, gold zlitos heaped along
// every wall. The bodies, Golum's own and his sitting: GolumProps (Terrain/GolumThroneRoom.cs).
//   - The jackpot room's wheel of fortune (actor 2) and its host, the grey gloom (actor 3), gone from the room in every chapter -- the
//     throne stands where the wheel did -- and Twinsen's own Action there (the wheel's spin from its podium, his "What should I do?" by the
//     host) with them. The rest of the room as the game has it: its doors (to the Casino's stairs, to the Lower City), its podium (the
//     little wooden desk, a heap of coins on it now).
//   - Its doors to the stairs no trap: the game's jackpot room was one -- the arch at the Casino's stairs' top (scene 135's actor 32)
//     opened with a little key (and kept it), the corridor's door (133's actor 5) shut behind Twinsen and opened again only for one who
//     had another, the way out the jackpot's fight (thrown out to the Lower City, 89), which the story has never had (no one attacks
//     Twinsen). Now the arch opens to anyone who walks into it, keyless, and the corridor's door stays open: up the stairs and back down
//     in every chapter. (The room's other door, to the Lower City, is beyond the west wall's gate over nothing -- the fight's way out,
//     its floor the fragment the fight's end put there: as before, out of reach.)
//   - The props in every chapter; Golum while `when` holds (gone otherwise), seated (GolumProps.GolumSit; talking, GolumTalk -- his
//     set_anim_dial, so he talks as he sits), his speech bubble at his head (BUBBLES.TXT). Action by him (from the dais's foot, within
//     GolumReach): `talk`, the caller's -- a script's statements (message(...); and whatever else his words need).
internal static partial class RaceTrackStory
{
    private const int GolumScene = 133, JackpotWheel = 2, JackpotHost = 3, JackpotWheelEntity = 285, JackpotHostEntity = 206;
    // the corridor's door to the stairs (133) and the arch at the stairs' top (135, the Casino: RaceTrackStory.Otringal's CasinoScene)
    private const int CorridorDoor = 5, StairsArch = 32;
    // how near Twinsen is to talk to him: from in front of the dais (its front 900 from him) or beside it
    private const int GolumReach = 2600;
    // (the walk in, his word due -- `due`: the corridor's middle, then in front of the dais, 3,900 from Golum, turned to him (west); the
    // hero's track's labels for it; the scene's var_cubes counting its time -- the game's own in this room are 0 to 5 -- and how long it
    // may take, in tens of frames, before it ends where he stands)
    private static readonly (int X, int Z)[] GolumWalkIn = { (25600, 23552), (22800, 23700) };
    private const int GolumWalkLabel = 60, GolumWalkedLabel = 61, GolumWalkFacing = 3072, GolumWalkTick = 40, GolumWalkWait = 41, GolumWalkGiveUp = 100;
    // the room's floor, and the throne's place: its dais's back to the west wall's balustrade (x 17,920), its middle on the corridor's way
    // in from the east, as far north as the podium (x 17,920-18,944, z up to 22,528) leaves room for
    private const int GolumFloor = 1792;
    private static readonly Vector3 ThroneAt = new(18920, GolumFloor, 24000);
    // the gold, each prop's place (y the floor's, or the podium's top), its turn: along the north wall either side of the stairs' way, the
    // podium, the west wall south of the dais, the south wall, the east wall south of the corridor; the dais's front corners; coins spilled
    private static readonly (int Generic, int X, int Y, int Z, int Beta)[] GoldAt =
    {
        (GolumProps.HeapMedium3, 18440, GolumFloor, 20960, 0),
        (GolumProps.HeapLarge, 19950, GolumFloor, 21080, 0),
        (GolumProps.ChestSouth, 21300, GolumFloor, 21000, 0),
        (GolumProps.HeapLarge2, 22800, GolumFloor, 21050, 0),
        (GolumProps.Stacks, 22000, GolumFloor, 21950, 0),
        (GolumProps.HeapSmall, 23150, GolumFloor, 22450, 1024),
        (GolumProps.HeapSmall2, 18432, 2304, 22272, 0),
        (GolumProps.HeapSmall, 20250, GolumFloor, 22450, 0),
        (GolumProps.Stacks, 20250, GolumFloor, 25700, 2048),
        (GolumProps.ChestEast, 18760, GolumFloor, 26000, 0),
        (GolumProps.HeapLarge3, 18600, GolumFloor, 28030, 0),
        (GolumProps.HeapMedium, 20300, GolumFloor, 28170, 2048),
        (GolumProps.Stacks2, 21600, GolumFloor, 28250, 0),
        (GolumProps.HeapMedium2, 23050, GolumFloor, 28170, 2048),
        (GolumProps.ChestSouth, 23030, GolumFloor, 26300, 0),
    };
    // (walked over: drawn first, no box)
    private static readonly (int Generic, int X, int Z)[] SpillAt =
    {
        (GolumProps.Spill, 20900, 22600), (GolumProps.Spill2, 21700, 25450), (GolumProps.Spill, 19700, 26900),
    };

    // The room (scene 133): its props, Golum (`when`: a script's test, the chapters he's there; `talk`: what Action by him says and does;
    // `watch`: statements of his life's every frame -- the bout's end), the wheel and its host gone. Golum's actor's index in the scene:
    // the log says it.
    // (`due`: a script's test, his watch's word due -- then, as Twinsen comes in by the corridor, he's walked in to where Golum is on
    // screen first, the bars down (cinema_mode), and only there Golum's word, then Twinsen his own again: the user, 2026-12-11, "After the
    // boxing when Twinsen enters the back room the Casino owner talks before being on screen, let's wait for Twinsen to be close enough, we
    // can script Twinsen from entering the room until he's walked close enough for the Casino owner to be on screen, and have the dialogue
    // then too, before giving control back". He comes in at the corridor's east end, (27,648, 23,040) -- the ring's and the Casino's way up --
    // and Golum, 8,700 west of him, is off the screen's left edge.)
    private static void GolumThroneRoom(IslandBeatsA b, string when, string talk, string watch = "", string due = "")
    {
        if (!b.Store.SceneExists(GolumScene)) { b.Log.Add($"Golum's throne room left out: no scene {GolumScene}"); return; }
        int props;
        Vector3? head;
        try
        {
            (props, var propsLine) = GolumProps.Install(b.GameDirectory);
            b.Log.Add(propsLine);
            (head, var golumLine) = GolumProps.InstallGolum(b.GameDirectory);
            b.Log.Add(golumLine);
        }
        catch (Exception e) when (e is InvalidDataException or InvalidOperationException or IOException or IndexOutOfRangeException or ArgumentException)
        {
            b.Log.Add($"WARNING: Golum's throne room left out: {e.Message}");
            return;
        }
        if (props < 0 || head is not { } headAt) { b.Log.Add($"Golum's throne room left out: no props' entity ({props}) or no Golum"); return; }
        const string Still = "void comportement_0()\n{\n}\n";

        // the jackpot room's wheel of fortune and its host gone (the throne where the wheel stood), and Twinsen's Action at them
        b.Edit(GolumScene, "Golum's throne room: the jackpot room's wheel of fortune and its host gone, and Twinsen's spin of it and his word by the host", model =>
        {
            if (model.Actors.Count <= JackpotHost || model.Actors[JackpotWheel].Entity != JackpotWheelEntity || model.Actors[JackpotHost].Entity != JackpotHostEntity)
                throw new NotTheGames($"actors {JackpotWheel} and {JackpotHost} aren't the wheel (entity {JackpotWheelEntity}) and its host (entity {JackpotHostEntity})");
            return scripts =>
            {
                foreach (var a in new[] { JackpotWheel, JackpotHost })
                    scripts.SetText(a, ScriptKind.Life, Loose(scripts.GetText(a, ScriptKind.Life), "void comportement_0()\n{", "void comportement_0()\n{\n    if (0 <= chapter())\n    {\n        suicide();\n    }\n    else"));
                var hero = scripts.GetText(0, ScriptKind.Life);
                hero = Loose(hero, "if (0 == var_cube(0) && 1500 > distance_message(3))", "if (0 > chapter() && 0 == var_cube(0) && 1500 > distance_message(3))");
                hero = Loose(hero, "if (0 == var_cube(1) && 0 == zone() && (3500 < beta() || 500 > beta()))", "if (0 > chapter() && 0 == var_cube(1) && 0 == zone() && (3500 < beta() || 500 > beta()))");
                scripts.SetText(0, ScriptKind.Life, hero);
            };
        });

        // the doors to the stairs open: the corridor's (133) up as the scene starts, whichever way Twinsen came in, never shut behind him; the
        // arch at the stairs' top (135) opened by walking into it, no little key asked nor taken
        b.Edit(GolumScene, "Golum's throne room: the corridor's door to the Casino's stairs open, never shut behind Twinsen", model =>
        {
            if (model.Actors.Count <= CorridorDoor || model.Actors[CorridorDoor].Entity != -1)
                throw new NotTheGames($"actor {CorridorDoor} isn't the corridor's door");
            return scripts => scripts.SetText(CorridorDoor, ScriptKind.Life, Loose(scripts.GetText(CorridorDoor, ScriptKind.Life),
                "if (3 == zone_obj(0))\n{\nset_door_up(1024);\nset_track(label_20);\n}", "set_door_up(1024);"));
        });
        if (b.Store.SceneExists(CasinoScene))
            b.Edit(CasinoScene, "the arch at the top of the Casino's stairs, up to Golum's throne room: opened by walking into it, no little key", model =>
            {
                if (model.Actors.Count <= StairsArch || model.Actors[StairsArch].Entity != -1)
                    throw new NotTheGames($"actor {StairsArch} isn't the stairs' arch's door");
                return scripts => scripts.SetText(StairsArch, ScriptKind.Life, Loose(scripts.GetText(StairsArch, ScriptKind.Life),
                    "if (0 < nb_little_keys() && 32 == col_obj(0))\n{\nuse_one_little_key();", "if (32 == col_obj(0))\n{"));
            });

        // the throne, the runner, the gold, Golum
        b.Edit(GolumScene, $"Golum's throne room: his throne on its dais under its canopy, a velvet runner, the gold heaped along the walls (entity {props}); Golum on the throne while {when}", model =>
        {
            var adds = new List<Action<SceneScripts>>();
            SceneActorModel Prop(int generic, Vector3 at, int beta = 0, bool walkOver = false)
            {
                var a = Citadel.CitadelProps.Actor(generic, (int)MathF.Round(at.X), (int)MathF.Round(at.Y), (int)MathF.Round(at.Z), beta);
                a.Entity = props; a.Move = 3; a.HitForce = 0;
                if (walkOver) a.Armor = WalkOverArmour;
                return a;
            }
            foreach (var piece in new[] { GolumProps.Canopy, GolumProps.Dais, GolumProps.ThroneBack, GolumProps.ThroneSeat, GolumProps.ThroneNearArm })
                adds.Add(IslandBeatsA.Add(model, Prop(piece, ThroneAt), Still));
            var runnerAt = ThroneAt + GolumProps.Turn(new Vector3(0, 0, GolumProps.LowFront + 5), GolumProps.ThroneBeta);
            adds.Add(IslandBeatsA.Add(model, Prop(GolumProps.Runner, runnerAt, GolumProps.ThroneBeta, walkOver: true), Still));
            foreach (var (generic, x, y, z, beta) in GoldAt)
                adds.Add(IslandBeatsA.Add(model, Prop(generic, new Vector3(x, y, z), beta), Still));
            foreach (var (generic, x, z) in SpillAt)
                adds.Add(IslandBeatsA.Add(model, Prop(generic, new Vector3(x, GolumFloor, z), 0, walkOver: true), Still));

            // Golum: the grey gloom's entity, his own body, sitting; not pushed by the throne he sits in nor falling through it (no
            // collisions, no falling), no shadow; the host's voice colour
            // (the walk in: down the corridor's middle -- its floor z cells 45 and 46 -- and into the room, Golum then on screen, facing him)
            var walkIn = model.TrackPoints.Count;
            foreach (var (x, z) in GolumWalkIn) model.TrackPoints.Add(new SceneTrackPoint(x, GolumFloor, z));
            var place = ThroneAt + GolumProps.Turn(GolumProps.GolumAt, GolumProps.ThroneBeta);
            var golum = SceneOps.BlankActor(SceneGame.Lba2, (int)MathF.Round(place.X), (int)MathF.Round(place.Y), (int)MathF.Round(place.Z), GolumProps.GloomEntity);
            golum.Body = unchecked((sbyte)GolumProps.GolumBody); golum.Anim = GolumProps.GolumSit; golum.Beta = GolumProps.ThroneBeta;
            golum.Flags = 1u << 12; golum.Move = 0; golum.LifePoints = -1; golum.Armor = 51;
            golum.CoulObj = model.Actors.Count > JackpotHost && model.Actors[JackpotHost].CoulObj is > 0 and < 15 ? model.Actors[JackpotHost].CoulObj : DefaultVoice;
            var index = model.Actors.Count;
            // (his speech bubble at his head as he sits, a little over it -- his head's place turned with him)
            var bubble = GolumProps.Turn(headAt, GolumProps.ThroneBeta) + new Vector3(0, 230, 0);
            SpeechBubbleAt(b.GameDirectory, GolumScene, index, ((int)MathF.Round(bubble.X), (int)MathF.Round(bubble.Y), (int)MathF.Round(bubble.Z)));
            // (his talking animation his sitting one's: the engine plays a speaker's set_anim_dial animation while he talks, the standing
            // talk by default -- it stood Lyra up out of her lounger, RaceTrackStory.Eggs.Otringal)
            var walk = due.Length == 0 ? "" : $@"
// (his word due: Twinsen walked in first -- held, the bars down -- then the word, then Twinsen his own; a walk held up somewhere ends
// after a while all the same)
void comportement_2()
{{
    add_var_cube({GolumWalkTick}, 1);
    if (10 < var_cube({GolumWalkTick}))
    {{
        set_var_cube({GolumWalkTick}, 0);
        add_var_cube({GolumWalkWait}, 1);
    }}
    if ({GolumWalkedLabel} == l_track_obj(0) || {GolumWalkGiveUp} < var_cube({GolumWalkWait}))
    {{
        set_track_obj(0, label_{GolumWalkedLabel});
{watch}        cinema_mode(0);
        set_dir_obj(0, MOVE_MANUAL);
        set_comportement(comportement_1);
    }}
}}
";
            var start = due.Length == 0 ? "        set_comportement(comportement_1);" : $@"        if ({due})
        {{
            set_dir_obj(0, NO_MOVE);
            cinema_mode(1);
            set_var_cube({GolumWalkTick}, 0);
            set_var_cube({GolumWalkWait}, 0);
            set_track_obj(0, label_{GolumWalkLabel});
            set_comportement(comportement_2);
        }}
        else
        {{
            set_comportement(comportement_1);
        }}";
            var addGolum = IslandBeatsA.Add(model, golum, $@"void comportement_0()
{{
    set_anim_dial({GolumProps.GolumTalk});
    if ({when})
    {{
{start}
    }}
    else
    {{
        suicide();
    }}
}}
{walk}
void comportement_1()
{{
{watch}    swif (1 == action())
    {{
        if ({GolumReach} > distance(0) && {Driving} != comportement_hero())
        {{
{talk}
        }}
    }}
}}
");
            b.Log.Add($"Golum's throne room: Golum is scene {GolumScene}'s actor {index} (entity {GolumProps.GloomEntity}, body {GolumProps.GolumBody}, animation {GolumProps.GolumSit}, talking {GolumProps.GolumTalk}) at {place.X:0}, {place.Y:0}, {place.Z:0}, his bubble {bubble.X:0}, {bubble.Y:0}, {bubble.Z:0} from him");
            return scripts =>
            {
                foreach (var add in adds) add(scripts);
                addGolum(scripts);
                scripts.SetText(index, ScriptKind.Track, $"label(0);\nanim({GolumProps.GolumSit});\nstop();\n");
                if (due.Length > 0)
                {
                    // (Twinsen's walk in: his track's labels after the game's own -- 10, 11, 19 to 21)
                    var steps = string.Concat(Enumerable.Range(walkIn, GolumWalkIn.Length).Select(k => $"goto_point({k});\n"));
                    scripts.SetText(0, ScriptKind.Track, scripts.GetText(0, ScriptKind.Track).TrimEnd() + $@"

label({GolumWalkLabel});
anim(1);
{steps}anim(0);
beta({GolumWalkFacing});

label({GolumWalkedLabel});
stop();
");
                }
            };
        });
    }
}

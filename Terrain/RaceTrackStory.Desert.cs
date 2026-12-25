using System.IO;
using System.Text.RegularExpressions;
using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// The race mod's story on the White Leaf Desert, chapter 3 (docs/LBRA_WALKTHROUGH.md; the build notes: docs/LBRA_STORY_SCRIPT.md), and
// what the story's islands of "group A" share (the Desert, the Emerald Moon, Otringal, the Island of the Francos: IslandBeatsA).
//   - Arriving: on the island's outside scenes the radio rings (once a chapter: "Answer it from your inventory"), and the radio used from
//     the inventory is Baldino's call -- his tip for the track; the car update itself is the race file's best setup. (Chapter 2's town
//     circuit win leaves the game at chapter 2: arriving on the Desert makes it 3.)
//   - Flick, the marshal, at her plinth by the start line: the Dean has shut the track over three exam pages (Q_PAGES 1).
//   - The Dean in the School of Magic (scene 27; the game's own Dean is out of sight in the story, a copy of him talks): bring them back
//     (Q_PAGES 2), Zoe's word on where they blew; the three pages lie on the road at 30, 55 and 80 % of the lap -- driven over or walked
//     to, in lap order (Q_PAGES 3, 4, 5); back to him: the Wizard's Diploma (item 30, Q_PAGES 6), which opens the track (the race file's
//     gate=215 6).
//   - Baldino at the racers' garage by the start line (RaceTrackStory.Garage.cs): the sand filters and his tip, and he races too -- his
//     house (scene 38) empty, the game's own Baldino out of sight there (2026-12-20).
//   - Won (the race file's win=215 7): out of the car (by the start line, each speaker's own voice; in another outside scene, the radio's
//     controller says the same lines) -- Flick, the racer, Moya's clue of the oil on the last bend and
//     the black car, Zoe, and Baldino taking him to the Esmers' hangar (inc_chapter: 4; change_cube(12)) -- the freighter to the moon there
//     (RaceTrackStory.Hangar.cs; scene 229, the Emerald Moon's start).
internal static partial class RaceTrackStory
{
    // Q_PAGES (docs/LBRA_STORY_PLAN.md 3.1): 1 Flick has told, 2 the Dean has, 3-5 the pages found, 6 the diploma, 7 the race won, 8 told
    public const int QPages = 215, PagesDiploma = 6, PagesWon = 7, PagesDone = 8;
    // Twinsen's magic level up with the School's diploma, and again with the Desert's race won -- 3 by Otringal (the user, 2026-11-14:
    // "increment Twinsen's magic level after he gets the diploma from the school of magic, and again when he wins the Desert race, his magic
    // level should be 3 when he gets to Otringal"); never down, whatever came first
    private const int MagicDiploma = 2, MagicWon = 3;
    // the group's two spare game variables: the chapter whose radio call was answered, and the chapter whose ringing was shown
    // (not 235-237: the game keeps which videos have been seen in their bits, PLAYACF.CPP FLAG_ACF -- 2026-11-04)
    public const int RadioAnsweredA = 234, RadioRangA = 240;
    // (rung, it waits to be answered: the call only when Twinsen uses the portable radio from his inventory -- it answered itself after some
    // 20 seconds till the user, 2026-11-30: "Twinsen regularly gets Baldino's line even when he doesn't answer the phone or trigger the
    // phone, it should only happen when using the 'portable radio' from the inventory")
    private const int Diploma = 30, DeanScene = 27, DeanActor = 8, BaldinoHouse = 38, BaldinoActor = 2;
    // (the freighter lands at the moon's landing pad: Twinsen inside the saucer there with his car -- RaceTrackStory.Emerald, MoonArrival;
    // till 2026-11-17 the track's start scene, 229)
    private const int MoonStart = ShuttleInside;
    // the game's own: the variable of its Dino-Fly's cure (1 sent to Ker'aooc, 2 his assistant has answered, 3 the School's hall seen)
    // and the holomap's arrow to Ker'aooc's house; Ker'aooc's house, its assistant; the Pearl of Incandescence's cave
    private const int CuredDinoFly = 62, KeraoocArrow = 35, KeraoocHouse = 35, KeraoocAssistant = 2, PearlCave = 113, PearlClam = 5;
    // Kash's tomb on the clam's raised floor: its facing, its middle (x, z; the floor's height the clam's), how near Action reads it (it is
    // long: from its side, its middle is that far). A quarter turn from the clam's own facing (the user, 2026-11-19, "spin the tomb around",
    // then 2026-11-20, "Fully turn the Tomb 90 degrees from it's original position please"): along the floor's depth, its head to the back
    // wall between the two slates, its foot -- the helmet's end -- towards the stairs up from the cave, the name on its lid read from the
    // camera. The floor is 2,048 deep (z 1,024-3,072) to the tomb's 1,910 with its plinth (CitadelProps.TombLong; "slightly longer", the
    // user, 2026-11-20, than the 1,760 it was first turned at): its head 455 into the wall (the half-turned tomb's back was 336 in, unseen),
    // 593 left between its foot and the stairs' head -- Twinsen's box is 250 either way, so some 340 to walk across its foot in (at 1,960
    // and 336 in, 174: he stuck at its corner).
    private const int KashTombBeta = 3072, KashTombX = 5732, KashTombZ = 1524, KashTombReach = 1700;
    // The candlesticks either side, level with the tomb's foot end (the user, 2026-11-20: "move the candles to either side, so the left one
    // is flush with the wall, and the right one where the right wall would be"): the left one's foot against the left wall (x 3,584), the
    // right one's at the raised floor's right-hand edge (x 7,680), where a wall would stand -- their feet 150 round
    private static readonly (int X, int Z)[] KashCandleAt = { (3584 + 150, 2174), (7680 - 150, 2174) };
    // The speedrun records' slates on the cave's back wall either side of the tomb, where its stone divers stood (KashTombCave): LBA1's on
    // the left, LBA2's on the right (x, z of each, the floor's height the tomb's); how near Action reads one; the cube variables each keeps
    // while Twinsen is that near it (the tomb's Action not answered then: the right one is within its reach); the game variable the plaque
    // is shown by (RACEMOD.CPP plaque=: 1 LBA1's, 2 LBA2's, 0 closed -- the engine sets it back as the plaque is closed)
    private static readonly (int X, int Z)[] SlateAt = { (3996, 1030), (7468, 1030) };
    private const int SlateReach = 700, SlateNearFirst = 60;
    public const int PlaqueVar = 272;
    // the records, as speedrun.com's Any% boards (Regular) have them on 2026-11-20: every runner who has held the world record, with their
    // best world record, fastest first
    private static readonly (string Title, (string Name, string Time)[] Rows)[] SlateRecords =
    {
        ("LBA1 any% WR's", new[]
        {
            ("Roxer", "26:26"), ("banta546", "28:09"), ("Kash_Lba", "28:28"), ("Freem4n", "37:22"), ("amnesti", "52:59"), ("serializer", "57:09"),
        }),
        ("LBA2 any% WR's", new[]
        {
            ("EPmager", "22:35"), ("Amaneko", "24:10"), ("Roxer", "24:34"), ("Kuky_Bro", "26:50"), ("Kash_Lba", "28:10"), ("MarbrieTV", "49:52"),
            ("Sentinel59", "49:58"), ("kHeinzen", "53:26"), ("Talabarbe", "55:31"),
        }),
    };
    // The race file's lines (the story's file): a plaque each, shown while PlaqueVar is its number
    internal static IEnumerable<string> SlatePlaqueLines()
    {
        for (var k = 0; k < SlateRecords.Length; k++)
        {
            yield return $"plaque={PlaqueVar} {k + 1} {SlateRecords[k].Title}";
            foreach (var (name, time) in SlateRecords[k].Rows) yield return $"plaque_row={name} {time}";
        }
    }
    // (where the Dean stands in the School's hall, the game's and the 1996 demo's alike)
    private static readonly (int X, int Z) DeanAt = (15104, 5040);
    // The exam pages as Twinsen carries them (the user, 2026-11-06: "Add the pages to the inventory as one item with a count, 1/2/3 for how
    // many he has found ... gone when handed to the Dean"; and "once the Dean has told Twinsen where his missing papers are, mark each
    // location on the holomap ... cleared as it's found"). The inventory's 40 slots are all the game's (a save keeps exactly 40), so the
    // pages take one the race build has no use for, as the gloves took 7: 6, the pyramid key, which only the neighbour on Citadel Island
    // gave -- the story took that out (Chapters.cs, the neighbour's design sheet). Its game variable is how many pages he has (1-3; 0 once
    // the Dean has them), its box counts them (the race file's inv_count=, RACEMOD.CPP), its model the burgomaster's note's (OBJFIX.HQR 38
    // copied into 6: a scroll of paper), its found message, name and description (file 2's 6, 106 and 206) the pages' -- each moved out of
    // its voiced place, as the gloves' were. The arrows: three holomap positions no scene of the build has (from 224 on), labelled "An exam
    // page", on from the Dean's word (Q_PAGES 2), each off as its page is found.
    public const int PagesSlot = 6;
    // which pages are found, one bit each in one game variable (the user, 2026-11-08: "Can we use a single byte flag for the pages, we
    // could use a single bit for each page"): page 1 adds 1, page 2 adds 2, page 3 adds 4. The scripts have no bit tests, only
    // comparisons, so "page k not found yet" is the values 0-7 without its bit, one equality each. A spare game variable (75:
    // RaceTrackStory.Eggs.cs's list)
    private const int PagesFoundVar = 75;
    // (the pages lie on the road from the Desert chapter's start, picked up in any order before the Dean has told of them too: the user,
    // 2026-11-08, "If they're missing they're missing, we should be able to collect them without speaking to the dean first". Q_PAGES moves
    // with them only once he has: telling of them, he counts those already found -- Q_PAGES 2 and one more each -- and all three found, the
    // diploma there and then)
    private static string PagesBeforeDean() =>
        $@"if (1 == var_game({PagesFoundVar}) || 2 == var_game({PagesFoundVar}) || 4 == var_game({PagesFoundVar}))
                {{
                    set_var_game({QPages}, 3);
                }}
                else if (3 == var_game({PagesFoundVar}) || 5 == var_game({PagesFoundVar}) || 6 == var_game({PagesFoundVar}))
                {{
                    set_var_game({QPages}, 4);
                }}";
    private static string PageNotFound(int k) =>
        string.Join(" || ", Enumerable.Range(0, 8).Where(v => (v & (1 << k)) == 0).Select(v => $"{v} == var_game({PagesFoundVar})"));
    private const int PagesModelLike = 38, FirstFreeArrow = 224, LastArrow = 254;
    private static readonly string[][] PagesItemTexts =
    {
        new[] { "You found one of the Dean's exam pages.", "Exam pages", "The Dean's exam pages, blown along the road by the racers' engines. He wants all three back." },
        new[] { "Tu as trouvé une des pages d'examen du Doyen.", "Pages d'examen", "Les pages d'examen du Doyen, emportées le long de la route par les moteurs des pilotes. Il les veut toutes les trois." },
        new[] { "Du hast eine der Prüfungsseiten des Dekans gefunden.", "Prüfungsseiten", "Die Prüfungsseiten des Dekans, von den Motoren der Rennfahrer die Straße entlang geweht. Er will alle drei zurück." },
        new[] { "Has encontrado una de las páginas de examen del Decano.", "Páginas de examen", "Las páginas de examen del Decano, llevadas por la carretera por los motores de los pilotos. Las quiere de vuelta las tres." },
        new[] { "Hai trovato una delle pagine d'esame del Rettore.", "Pagine d'esame", "Le pagine d'esame del Rettore, portate via lungo la strada dai motori dei piloti. Le rivuole tutte e tre." },
        new[] { "Encontraste uma das páginas de exame do Reitor.", "Páginas de exame", "As páginas de exame do Reitor, levadas pela estrada pelos motores dos pilotos. Ele quer as três de volta." },
    };
    private static readonly string[] PageArrowLabel =
    {
        "An exam page", "Une page d'examen", "Eine Prüfungsseite", "Una página de examen", "Una pagina d'esame", "Uma página de exame",
    };
    // the School's door from the canyon outside (scene 61, and the game's other scene of that cube, 201): its zone, as the game has it, and
    // how far out it reaches now and where in the School's entrance (scene 28) it lands Twinsen (its Info2: his x in the zone is added)
    private const int SchoolOutside = 61, SchoolOutsideToo = 201, SchoolEntrance = 28, SchoolDoorReach = 10240, SchoolDoorLanding = 10752 - 768;
    private static bool IsSchoolDoor(SceneZoneModel z) => z.Type == 0 && z.Num == SchoolEntrance && z.X0 == 9216 && z.X1 == 9728 && z.Info[2] == 10752;
    // (and the entrance's door back out to it, which lands Twinsen at x 9728 plus his z in it: now SchoolOutLanding plus)
    private const int SchoolOutLanding = SchoolDoorReach + 256;
    private static bool IsSchoolWayOut(SceneZoneModel z) => z.Type == 0 && z.Num == SchoolOutside && z.X0 == 26624 && z.Info[0] == 9728;

    // The race file's story keys of the group's islands (RaceCarEngineFile.EngineFile, in the story): their gates and what a win sets.
    internal static string? RaceKeysA(RaceTrackIsland island) =>
        island == RaceTrackIsland.Desert ? $"gate={TrophyShown} 1 Flick: show me your island winner's trophy!\ngate={QPages} 6 Flick: the Dean has shut the track!\ngate={Citadel.CitadelOveralls.GlovesSlot} {Citadel.CitadelOveralls.GearBoth} Flick: no helmet, no race!\n{TowGate}win={QPages} {PagesWon}\ninv_count={PagesSlot}\ndrive_marks={DriveMarksVar} {DriveMarks}\ndrive_in={TempleScene} {TempleOfBuDrive.Lower} {HangarScene} {SeaCave}\n" + GarageRaceLines()
        : island == RaceTrackIsland.Emerald ? $"gate={QHal} {HalMended} Lyra: HAL won't switch on the start lights!\nwin={QHal} {HalWon}\nno_suit=1\nfoot_body={Citadel.CitadelOveralls.HelmetBody}\nwin_pull=1 {HalPullVar} 1 {HalPullDelay}\nstart_item_when={BuLuckVar} 1 {BuLuckItem}\n" + MoonHelmetHooks()
        : island == RaceTrackIsland.Otringal ? OtringalRaceKeys
        : island == RaceTrackIsland.Knartas ? $"gate={QFuel} {FuelOpen} De La Fontaine: not yet, Twinsen!\nwin={QFuel} {FuelWon}\n"
        : null;

    // The group's islands' story, before their people are retold (RaceTrackService.Story). `report`: the island's track, `scenes`: what its
    // scenes were given.
    internal static List<string> ApplyGroupA(string gameDirectory, RaceTrackReport report, RaceTrackIsland island, RaceTrackScenes.Result scenes)
    {
        try
        {
            if (island == RaceTrackIsland.Desert) return ApplyDesert(gameDirectory, report, scenes);
            if (island == RaceTrackIsland.Emerald) return ApplyEmerald(gameDirectory, report, scenes);
            if (island == RaceTrackIsland.Otringal) return ApplyOtringal(gameDirectory, report, scenes);
            if (island == RaceTrackIsland.Knartas) return ApplyFrancos(gameDirectory, report, scenes);
        }
        catch (Exception e) when (e is NotTheGames or InvalidDataException or IOException or ArgumentException)
        {
            return new List<string> { $"{island.Name}: the story left out: {e.Message}" };
        }
        return new List<string>();
    }

    // What an island's beats share: its scenes (as built, and before any build), each edited once and saved together, the log.
    private sealed class IslandBeatsA(string gameDirectory, RaceTrackIsland island, List<string> log)
    {
        public readonly SceneStore Store = new(SceneGame.Lba2, gameDirectory);
        public SceneStore? originals;
        public SceneStore Originals => originals ??= RaceTrackService.OriginalScenes(Store);
        private readonly Dictionary<int, SceneModel> models = new();
        public readonly List<string> Log = log;
        public readonly RaceTrackIsland Island = island;
        public readonly string GameDirectory = gameDirectory;
        private SceneModel Model(int scene) => models.TryGetValue(scene, out var m) ? m : models[scene] = Store.Load(scene);

        // RaceTrackStory.Apply's Edit: the scene's actors and zones changed, then its scripts, compiled; left out (and logged) otherwise
        // (whether it was made)
        public bool Edit(int scene, string what, Func<SceneModel, Action<SceneScripts>> edit)
        {
            try
            {
                var model = SceneSerializer.Parse(SceneGame.Lba2, SceneSerializer.Write(Model(scene)));
                var scriptEdit = edit(model);
                var scripts = SceneScripts.Load(SceneSerializer.Write(model), scene);
                scriptEdit(scripts);
                var built = scripts.Build();
                if (!built.Ok) { Log.Add($"scene {scene}: {what}: left out, the scripts would not compile: {string.Join("; ", built.Errors)}"); return false; }
                models[scene] = SceneSerializer.Parse(SceneGame.Lba2, built.Record!);
                Log.Add($"scene {scene}: {what}");
                return true;
            }
            catch (Exception e) when (e is NotTheGames or ScriptCompileException or InvalidDataException or ArgumentException or SceneEditException)
            {
                Log.Add($"scene {scene}: {what} left out: {(e is NotTheGames ? "the script isn't the game's own: " : "")}{e.Message}");
                return false;
            }
        }

        // someone added to a scene with a life script of their own
        public static Action<SceneScripts> Add(SceneModel model, SceneActorModel actor, string life)
        {
            actor.Life = new byte[] { 0 }; actor.Track = new byte[] { 0 };
            GiveVoice(actor);
            var index = SceneOps.AddActor(model, actor);
            return scripts =>
            {
                scripts.SetText(index, ScriptKind.Life, life);
                scripts.SetText(index, ScriptKind.Track, "label(0);\nstop();\n");
            };
        }

        // the island's outside scene whose cube holds an island cell (-1: none)
        public int SceneAt(double x, double z)
        {
            foreach (var s in Island.Scenes)
            {
                if (!Store.SceneExists(s)) continue;
                var m = Store.Load(s);
                if (m.CubeMode == 1 && m.CubeX == (int)Math.Floor(x / 64) && m.CubeY == (int)Math.Floor(z / 64)) return s;
            }
            return -1;
        }

        public IEnumerable<int> OutsideScenes => Island.Scenes.Where(s => Store.SceneExists(s) && Store.Load(s).CubeMode == 1);

        // A game person's script out of sight while `when` holds when the scene starts (a copy of them talks in the story; `elsewhere`: they
        // are in another scene, and no copy here)
        public void Hide(int scene, int actor, string when, string who, string? elsewhere = null) => Edit(scene, $"the game's {who} out of sight while {when} ({elsewhere ?? "a copy talks for the story"})", _ => scripts =>
        {
            var life = scripts.GetText(actor, ScriptKind.Life);
            scripts.SetText(actor, ScriptKind.Life, Loose(life, "void comportement_0()\n{", $@"void comportement_0()
{{
    if ({when})
    {{
        suicide();
    }}
    else"));
        });

        public void Save() => Store.SaveMany(models.Select(m => new SceneChange(m.Key, m.Value, null)).ToList(), allowErrors: true);
    }

    // An island's new lines at the end of its text file (island + 3), in every language; the first one's id, or -1 when they're there
    // already (a second pass over the same files)
    private static int AddIslandTexts(string gameDirectory, int island, string[][] lines, List<string> log, string name)
    {
        var textPath = Path.Combine(gameDirectory, "TEXT.HQR");
        var text = HqrArchive.Open(textPath);
        var languages = Lba2TextBank.Languages(textPath);
        var file = island + 3;
        var english = Lba2TextBank.Load(text, 0, file);
        var firstWords = System.Text.Encoding.Latin1.GetString(Dos.GetBytes(lines[0][0]));
        if (english.Texts.Any(t => t.Value == firstWords)) { log.Add($"{name}: the story's lines are there already"); return -1; }
        var first = NextId(text, languages, file);
        var hqr = File.ReadAllBytes(textPath);
        for (var lang = 0; lang < languages; lang++)
        {
            var bank = Lba2TextBank.Load(text, lang, file);
            AddTexts(bank, first, Lba2TextBank.NormalAttribute, lines, lang < lines[0].Length ? lang : 0);
            hqr = bank.WriteInto(hqr);
        }
        File.WriteAllBytes(textPath, hqr);
        log.Add($"{name}: the story's {lines.Length} lines are texts {first}-{first + lines.Length - 1} of file {file}, in all {languages} languages");
        return first;
    }

    // The radio, on every outside scene of an island in its chapter (`chapter`): it rings once (the line), and used from the inventory it
    // is Baldino's call (`call`, his lines). `arrive`: what the first scene of the island does on arrival, before (the chapter put right);
    // `extra`: more of its script each frame (the Desert's after-race lines, away from the start scene).
    private static string RadioController(int chapter, int ringing, int[] call, string arrive = "", string extra = "") => $@"void comportement_0()
{{
{arrive}    set_comportement(comportement_1);
}}

void comportement_1()
{{
    if ({chapter} == chapter() && 0 < var_game({Radio}) && {chapter} != var_game({RadioAnsweredA}))
    {{
        if ({chapter} != var_game({RadioRangA}) && {Driving} != comportement_hero())
        {{
            set_var_game({RadioRangA}, {chapter});
            message({ringing});
        }}
        if (1 == use_inventory({Radio}))
        {{
            set_var_game({RadioAnsweredA}, {chapter});
{string.Concat(call.Select(c => $"            message({c});\n"))}        }}
    }}
{extra}}}
";

    // Where the race's people stand to speak after it: beside the start line, a few cells past it, off the roads (or on it, at worst)
    private static (double X, double Z, double Y, int Beta) AfterRaceSpot(RaceTrackReport report)
    {
        var s = report.StartLine[0];
        return Beside(report, s, -4, 1, new[] { 1, -1 }) ?? (s.X, s.Z, s.Y, 0);
    }

    // An invisible voice (a dialog's colour: who is speaking) at a place in the scene
    private static SceneActorModel Voice(SceneModel model, (double X, double Z, double Y, int Beta) at, int colour) =>
        RaceTrackScenes.InvisibleHelper(Math.Clamp(RaceTrackScenes.CubeLocal(at.X, model.CubeX), 0, IslandFile.CubeSize - 1), (int)Math.Round(at.Y),
            Math.Clamp(RaceTrackScenes.CubeLocal(at.Z, model.CubeY), 0, IslandFile.CubeSize - 1), colour);

    // A talker at the flag marshal's place by a track's start line (Chapters.cs Marshal, for any island)
    private static void MarshalA(IslandBeatsA b, RaceTrackReport track, string when, string talk, string who, string extra = "")
    {
        if (track.Marshal is not { Length: >= 10 } m) { b.Log.Add($"{who} at the start line left out: no flag marshal there"); return; }
        double x = m[6] / 512.0, z = m[7] / 512.0;
        var scene = b.SceneAt(x, z);
        if (scene < 0) { b.Log.Add($"{who} at the start line left out: no scene at cell ({x:0.#}, {z:0.#})"); return; }
        var y = track.GroundAfter?.Invoke(x, z) ?? m[8];
        // (and where she stands on the road for the start -- marshal_start=, m[11..14] -- before the race: the talker at her room's place
        // alone was 6.4 cells from her there on the Desert, out of reach, and she seemed not to answer -- the user, 2026-11-20, "The race
        // marshall on desert island doesn't respond when Twinsen attempts to talk to her". Each reach under half the way between the two,
        // so one answers at a time)
        (double X, double Z, double Y)? road = m.Length >= 15 && b.SceneAt(m[11] / 512.0, m[12] / 512.0) == scene ? (m[11] / 512.0, m[12] / 512.0, m[13]) : null;
        var apart = road is { } r0 ? Math.Sqrt((r0.X - x) * (r0.X - x) + (r0.Z - z) * (r0.Z - z)) * 512 : double.MaxValue;
        if (apart < 600) road = null;
        var reach = (int)Math.Min(1800, road is null ? 1800 : apart / 2 - 50);
        b.Edit(scene, $"{who}, the marshal, talks at the start line (cell {x:0.#}, {z:0.#}{(road is { } rr ? $", and on the road at the line, cell {rr.X:0.#}, {rr.Z:0.#}" : "")})", model =>
        {
            var marshal = RaceTrackScenes.InvisibleHelper(RaceTrackScenes.CubeLocal(x, model.CubeX), (int)Math.Round(Math.Max(y, m[8])), RaceTrackScenes.CubeLocal(z, model.CubeY), 9);
            var add = IslandBeatsA.Add(model, marshal, Talker(when, talk, reach, extra));
            if (road is not { } r) return add;
            var onRoad = RaceTrackScenes.InvisibleHelper(RaceTrackScenes.CubeLocal(r.X, model.CubeX), (int)Math.Round(r.Y), RaceTrackScenes.CubeLocal(r.Z, model.CubeY), 9);
            var addRoad = IslandBeatsA.Add(model, onRoad, Talker(when, talk, reach));
            return scripts => { add(scripts); addRoad(scripts); };
        });
    }

    // A place on the lap's road at a fraction of it (from the start line), on the ground: not on a raised road nor in a jump's gap
    private static (double X, double Z, double Y)? OnLap(RaceTrackReport report, double fraction)
    {
        var n = report.LapX.Length;
        if (n == 0 || report.LapY.Length != n) return null;
        for (var k = 0; k < n / 10; k++)
        {
            var i = ((int)(fraction * n) + k) % n;
            if (report.LapRaised?[i] == true || report.LapArc?[i] == true) continue;
            return (report.LapX[i], report.LapZ[i], report.LapY[i]);
        }
        return null;
    }

    // ---- the White Leaf Desert --------------------------------------------------------------------------------------------------------
    private enum DesertLine
    {
        Ringing, BaldinoRadio, FlickShut, FlickPages, FlickOpen, DeanShut, ZoePages, ZoeWhere, Page1, Page2, Page3, DeanAll,
        BaldinoTuned, BaldinoRacing, FlickWon, RacerNext, MoyaOil, ZoeOil, BaldinoRocket,
        // (the easter eggs: RaceTrackStory.Eggs.Desert.cs)
        PageEgg, DeanNotMine, FlickNoIdea, FlickBox, RunesUnread, RunesRecord, RunesExcept, DeanBu,
        // (the sweep of 2026-11-05)
        HallWelcome, BaldinoRadioWorks, BaldinoNoCall,
        // (the racing helmet, 2026-11-08: Citadel/CitadelOveralls)
        FlickHelmet,
        // (the racers' garage, 2026-11-08: RaceTrackStory.Garage.cs)
        BaldinoFilters, ZoeFitted, ZoeNoFilters, ZoeReady,
        // (Zoe as companion's hints -- RaceTrackStory.Companion.cs, 2026-11-11)
        ZoeHintDean, ZoeHintPages, ZoeHintFilters, ZoeHintHelmet, ZoeHintRace,
        // (the Esmers' hangar, the way to the moon -- RaceTrackStory.Hangar.cs, 2026-11-14)
        HangarOffer, HangarYes, HangarNo, HangarBoard, HangarLater, HangarLift, HangarClosed,
        // (the Temple of Bu's gate: the racing licence -- RaceTrackStory.Licence.cs, 2026-11-14)
        GateLicence, GateNoLicence, GateInCar, TempleThrough,
        // (the island winner's trophy shown to Flick -- the user, 2026-11-16)
        FlickTrophy,
        // (the racing licence, the Desert race's prize -- the user, 2026-11-17)
        FlickLicence,
        // (the racers in their cars in the garage tent, each a word of their own and where they're from -- the user, 2026-11-17: the Desert
        // track's racer, then the LBA1 entrants by their Generic order: RaceTrackStory.Garage, RacerLines)
        RacerTalk, BobTalk, GrapTalk, RabbibunnyTalk, HipsterTalk, PainterTalk,
        // (Kash's tomb in the sea cave, his helmet on it -- the user, 2026-11-18: KashTomb)
        KashReads, KashTakes, KashRests,
        // (Mr. Paul at the Desert quay's car ferry: the ticket shown from the car -- RaceTrackStory.Ferry, 2026-11-19)
        FerryTicketOk, FerryNoTicket,
        // (the speedrun records' slates either side of Kash's tomb -- the user, 2026-11-19: KashTombCave, RACEMOD.CPP plaque=)
        KashSlate,
        // (the garage tent's mechanics at the raised cars, its racers after the race -- the user, 2026-11-20: RaceTrackStory.Garage)
        MechanicLift, RacerAfter,
        // (the hovercraft hire on the beach -- RaceTrackStory.Hovercraft, the user, 2026-11-20)
        HireAsk, HireYes, HireNo, HireGo, HireNoMoney, HireLater, HireOut, HirePrice,
        // (Moya called by her bell won't carry him any more: MoyaRefuses, the user, 2026-11-23)
        MoyaNotACow,
        // (Flick with the diploma shown while a racer's still beached at the Temple bend, and once he's towed out -- the user, 2026-11-30,
        // "We need to change the race marshall's line on Desert island, she tells Twinsen to line up when he's ready despite there being a
        // stuck car in the sand": RaceTrackStory.Tow)
        FlickTowFirst, FlickTowDone,
        // (Zoe and the sand filters' spanner -- the user, 2026-11-30, "Zoe: Sure Twinsen I can fit the sand filters but I need a special
        // spanner that I don't have": RaceTrackStory.SpannerChain)
        ZoeNeedSpanner, ZoeWaitSpanner, ZoeSpannerFit,
        // (the helmet asked around the island: the Desert's own racer in the garage tent and Baldino point to the old hydroglider man on
        // the beach, who tells the legend of Kash -- the user, 2026-12-01: HelmetTrail; since 2026-12-14 to the one who beats Kash's record
        // round his buoys, RaceTrackStory.Hovercraft)
        RacerHelmet, BaldinoHelmet, HireKash,
    }
    // (asking after a helmet: Flick has said no helmet, no race, and he has no helmet yet -- the gear's slot short of both)
    private static string HelmetTrail => $"1 == var_game({HelmetTold}) && {Citadel.CitadelOveralls.GearBoth} > var_game({Citadel.CitadelOveralls.GlovesSlot})";
    // TROPHY_SHOWN (a wide game variable: the story's 256 on): 1 once Flick has seen Citadel Island's winner's trophy at the Desert's line --
    // the race's gate till then (RaceKeysA). The trophy is the errands' slot's third thing (RaceTrackStory.Errands, ErrandTrophy).
    public const int TrophyShown = 260;
    // (how near her plinth -- in his car at the line, or on foot -- Flick sees the trophy)
    private const int TrophySeen = 3000;
    private static readonly string[][] DesertLines =
    {
        new[]
        {
            "The radio is ringing. Answer it from your inventory.",
            "La radio sonne. Réponds depuis ton inventaire.",
            "Das Funkgerät klingelt. Nimm den Anruf in deinem Inventar an.",
            "La radio está sonando. Contesta desde tu inventario.",
            "La radio sta squillando. Rispondi dal tuo inventario.",
            "O rádio está a tocar. Atende a partir do teu inventário.",
        },
        new[]
        {
            "Hello? Twinsen? That's it, I'm at the racers' garage, the big striped tent past the start line. Come and see me before you race: your car's going to want sand filters.",
            "Allô ? Twinsen ? Ça y est, je suis au garage des pilotes, la grande tente rayée après la ligne de départ. Passe me voir avant la course : ta voiture va avoir besoin de filtres à sable.",
            "Hallo? Twinsen? So, ich bin in der Werkstatt der Fahrer, dem großen gestreiften Zelt hinter der Startlinie. Komm vor dem Rennen bei mir vorbei: Dein Auto wird Sandfilter brauchen.",
            "¿Hola? ¿Twinsen? Ya está, estoy en el taller de los pilotos, la gran carpa a rayas pasada la línea de salida. Ven a verme antes de la carrera: tu coche va a necesitar filtros de arena.",
            "Pronto? Twinsen? Ecco, sono all'officina dei piloti, la grande tenda a strisce dopo la linea di partenza. Passa a trovarmi prima della gara: la tua macchina avrà bisogno di filtri per la sabbia.",
            "Estou? Twinsen? Pronto, estou na oficina dos pilotos, a grande tenda às riscas depois da linha de partida. Passa por cá antes da corrida: o teu carro vai precisar de filtros de areia.",
        },
        new[]
        {
            "Twinsen! Good to see you again. Bad news: my Dean has shut the track, and poured oil all over it by the School so nobody can drive it. The engines blew his students' exam papers all over the island. Three pages. He's at the School, and he's in a mood.",
            "Twinsen ! Content de te revoir. Mauvaise nouvelle : mon Doyen a fermé le circuit, et il a versé de l'huile partout près de l'École pour que personne ne puisse rouler. Les moteurs ont éparpillé les copies d'examen de ses élèves dans toute l'île. Trois pages. Il est à l'École, et il est de mauvaise humeur.",
            "Twinsen! Schön, dich wiederzusehen. Schlechte Nachrichten: Mein Dekan hat die Strecke gesperrt und bei der Schule überall Öl verschüttet, damit keiner mehr fahren kann. Die Motoren haben die Prüfungsblätter seiner Schüler über die ganze Insel geweht. Drei Seiten. Er ist in der Schule, und er hat schlechte Laune.",
            "¡Twinsen! Me alegro de verte. Malas noticias: mi Decano ha cerrado el circuito, y ha echado aceite por todas partes junto a la Escuela para que nadie pueda conducir. Los motores han esparcido los exámenes de sus alumnos por toda la isla. Tres páginas. Está en la Escuela, y está de mal humor.",
            "Twinsen! Che piacere rivederti. Brutte notizie: il mio Rettore ha chiuso la pista, e ha versato olio dappertutto vicino alla Scuola perché nessuno possa guidarci. I motori hanno sparso i compiti d'esame dei suoi studenti per tutta l'isola. Tre pagine. È alla Scuola, ed è di cattivo umore.",
            "Twinsen! Que bom ver-te outra vez. Más notícias: o meu Reitor fechou a pista, e despejou óleo por todo o lado junto à Escola para ninguém conseguir conduzir. Os motores espalharam os exames dos alunos dele pela ilha toda. Três páginas. Está na Escola, e está de mau humor.",
        },
        new[]
        {
            "Twinsen! No flag yet, I'm afraid: the track stays shut till the Dean at the School of Magic has his three pages back. He means it.",
            "Twinsen ! Pas encore de drapeau, désolée : le circuit reste fermé tant que le Doyen de l'École de Magie n'a pas récupéré ses trois pages. Il ne plaisante pas.",
            "Twinsen! Noch keine Flagge, leider: Die Strecke bleibt gesperrt, bis der Dekan der Zauberschule seine drei Seiten zurückhat. Er meint es ernst.",
            "¡Twinsen! Todavía no hay bandera, lo siento: el circuito sigue cerrado hasta que el Decano de la Escuela de Magia recupere sus tres páginas. Va en serio.",
            "Twinsen! Ancora niente bandiera, mi spiace: la pista resta chiusa finché il Rettore della Scuola di Magia non riavrà le sue tre pagine. Fa sul serio.",
            "Twinsen! Ainda não há bandeira, lamento: a pista fica fechada até o Reitor da Escola de Magia ter as três páginas de volta. Ele não está a brincar.",
        },
        new[]
        {
            "The Dean's diploma! Then the track is open. Line up whenever you're ready.",
            "Le diplôme du Doyen ! Alors le circuit est ouvert. Mets-toi en place quand tu veux.",
            "Das Diplom des Dekans! Dann ist die Strecke offen. Stell dich auf, wann immer du bereit bist.",
            "¡El diploma del Decano! Entonces el circuito está abierto. Colócate cuando quieras.",
            "Il diploma del Rettore! Allora la pista è aperta. Mettiti in griglia quando vuoi.",
            "O diploma do Reitor! Então a pista está aberta. Alinha quando quiseres.",
        },
        new[]
        {
            "Shut it is! Three pages, gone with the wind of your engines. That oil on the track is mine, and it stays. Bring my papers back and... very well, I'll have it cleaned off.",
            "Fermé, et bien fermé ! Trois pages, envolées avec le vent de vos moteurs. L'huile sur le circuit, c'est moi, et elle reste. Rapportez mes copies et... bon, très bien, je la ferai nettoyer.",
            "Gesperrt ist gesperrt! Drei Seiten, vom Wind eurer Motoren davongeweht. Das Öl auf der Strecke war ich, und es bleibt. Bring meine Blätter zurück und... na gut, dann lasse ich es wegputzen.",
            "¡Cerrado está! Tres páginas, volando con el viento de vuestros motores. El aceite de la pista es cosa mía, y se queda. Tráeme mis exámenes y... está bien, haré que lo limpien.",
            "Chiusa e basta! Tre pagine, volate via col vento dei vostri motori. L'olio sulla pista è opera mia, e resta lì. Riportami i compiti e... va bene, lo farò pulire.",
            "Fechada está! Três páginas, levadas pelo vento dos vossos motores. O óleo na pista fui eu, e fica lá. Traz-me os exames de volta e... está bem, mando limpá-lo.",
        },
        new[]
        {
            "The pages blew along the road. If we drive the course we'll find them, and learn the bends while we're at it.",
            "Les pages se sont envolées le long de la route. Si on fait le tour du circuit, on les trouvera, et on apprendra les virages en même temps.",
            "Die Seiten sind die Straße entlang geweht. Wenn wir die Strecke abfahren, finden wir sie und lernen nebenbei die Kurven.",
            "Las páginas volaron a lo largo de la carretera. Si recorremos el circuito las encontraremos, y de paso aprenderemos las curvas.",
            "Le pagine sono volate lungo la strada. Se facciamo il giro del circuito le troveremo, e intanto impareremo le curve.",
            "As páginas voaram ao longo da estrada. Se dermos a volta ao circuito encontramo-las, e aprendemos as curvas pelo caminho.",
        },
        new[]
        {
            "One by the first dunes, one past the Temple, one near the last bend. Drive the lap the way the race goes.",
            "Une près des premières dunes, une après le Temple, une près du dernier virage. Fais le tour dans le sens de la course.",
            "Eine bei den ersten Dünen, eine hinter dem Tempel, eine nahe der letzten Kurve. Fahr die Runde in Rennrichtung.",
            "Una junto a las primeras dunas, otra pasado el Templo, otra cerca de la última curva. Recorre la vuelta en el sentido de la carrera.",
            "Una vicino alle prime dune, una dopo il Tempio, una vicino all'ultima curva. Fai il giro nel senso della gara.",
            "Uma junto às primeiras dunas, outra depois do Templo, outra perto da última curva. Dá a volta no sentido da corrida.",
        },
        new[]
        {
            "A page: Chapter 1, Levitation for Beginners.",
            "Une page : Chapitre 1, la Lévitation pour les débutants.",
            "Eine Seite: Kapitel 1, Schweben für Anfänger.",
            "Una página: Capítulo 1, Levitación para principiantes.",
            "Una pagina: Capitolo 1, Levitazione per principianti.",
            "Uma página: Capítulo 1, Levitação para principiantes.",
        },
        new[]
        {
            "Another page: Turning Sand into Slightly Different Sand.",
            "Une autre page : Transformer le sable en un sable légèrement différent.",
            "Noch eine Seite: Wie man Sand in etwas anderen Sand verwandelt.",
            "Otra página: Convertir arena en una arena ligeramente distinta.",
            "Un'altra pagina: Trasformare la sabbia in una sabbia leggermente diversa.",
            "Outra página: Transformar areia numa areia ligeiramente diferente.",
        },
        new[]
        {
            "The last page: Why Wizards Should Not Drive.",
            "La dernière page : Pourquoi les mages ne devraient pas conduire.",
            "Die letzte Seite: Warum Zauberer nicht Auto fahren sollten.",
            "La última página: Por qué los magos no deberían conducir.",
            "L'ultima pagina: Perché i maghi non dovrebbero guidare.",
            "A última página: Porque é que os feiticeiros não devem conduzir.",
        },
        new[]
        {
            "All three! Very well. The oil's being cleaned off the track as we speak. Here: a diploma. It says you may use the School's grounds, which include the track. Don't let it go to your head.",
            "Les trois ! Très bien. On nettoie l'huile du circuit en ce moment même. Tenez : un diplôme. Il dit que vous pouvez utiliser les terrains de l'École, circuit compris. Que ça ne vous monte pas à la tête.",
            "Alle drei! Na gut. Das Öl wird gerade von der Strecke geputzt. Hier: ein Diplom. Darauf steht, dass du das Gelände der Schule benutzen darfst, und dazu gehört die Strecke. Lass es dir nicht zu Kopf steigen.",
            "¡Las tres! Muy bien. Ya están limpiando el aceite de la pista. Toma: un diploma. Dice que puedes usar los terrenos de la Escuela, circuito incluido. Que no se te suba a la cabeza.",
            "Tutte e tre! Molto bene. Stanno già pulendo l'olio dalla pista. Ecco: un diploma. Dice che puoi usare i terreni della Scuola, pista compresa. Che non ti monti la testa.",
            "As três! Muito bem. Já estão a limpar o óleo da pista. Toma: um diploma. Diz que podes usar os terrenos da Escola, pista incluída. Não te subas à cabeça.",
        },
        new[]
        {
            "Zoe's fitted the filters? Good. And I've given you a longer top gear for the long straights. And a word of advice: the champion brakes late at the Temple bend. Brake later.",
            "Zoé a posé les filtres ? Parfait. Et je t'ai mis une dernière vitesse plus longue pour les grandes lignes droites. Et un conseil : le champion freine tard au virage du Temple. Freine plus tard.",
            "Zoe hat die Filter eingebaut? Gut. Und ich habe dir einen längeren höchsten Gang für die langen Geraden gegeben. Und ein Rat: Der Champion bremst spät in der Tempelkurve. Brems später.",
            "¿Zoe ha puesto los filtros? Bien. Y te he puesto una marcha larga más larga para las rectas. Y un consejo: el campeón frena tarde en la curva del Templo. Frena más tarde.",
            "Zoe ha montato i filtri? Bene. E ti ho dato una marcia alta più lunga per i rettilinei. E un consiglio: il campione frena tardi alla curva del Tempio. Frena più tardi.",
            "A Zoe montou os filtros? Ótimo. E pus-te uma mudança de cima mais longa para as retas. E um conselho: o campeão trava tarde na curva do Templo. Trava mais tarde.",
        },
        new[]
        {
            "I'm racing too, of course. I need to see how my work goes against my work.",
            "Je cours aussi, bien sûr. Il faut que je voie ce que donne mon travail contre mon travail.",
            "Ich fahre natürlich auch mit. Ich muss sehen, wie sich meine Arbeit gegen meine Arbeit schlägt.",
            "Yo también corro, claro. Tengo que ver qué tal va mi trabajo contra mi trabajo.",
            "Corro anch'io, naturalmente. Devo vedere come se la cava il mio lavoro contro il mio lavoro.",
            "Eu também corro, claro. Tenho de ver como o meu trabalho se porta contra o meu trabalho.",
        },
        new[]
        {
            // (the user, 2026-11-18: "Twinsen wins the Twinsun cup, earning the right to represent Twinsun on Zeelich")
            "Twinsen wins the Twinsun Cup, earning the right to represent Twinsun on Zeelich!",
            "Twinsen remporte la Coupe de Twinsun et gagne le droit de représenter Twinsun sur Zeelich !",
            "Twinsen gewinnt den Twinsun-Pokal und damit das Recht, Twinsun auf Zeelich zu vertreten!",
            "¡Twinsen gana la Copa de Twinsun y se gana el derecho a representar a Twinsun en Zeelich!",
            "Twinsen vince la Coppa di Twinsun e si guadagna il diritto di rappresentare Twinsun su Zeelich!",
            "O Twinsen ganha a Taça de Twinsun e conquista o direito de representar Twinsun em Zeelich!",
        },
        new[]
        {
            "Next year, Twinsen.",
            "L'année prochaine, Twinsen.",
            "Nächstes Jahr, Twinsen.",
            "El año que viene, Twinsen.",
            "L'anno prossimo, Twinsen.",
            "Para o ano, Twinsen.",
        },
        new[]
        {
            "There was oil on the last bend this morning. That wasn't there yesterday. A black car came through at night, slow, like it was looking for something.",
            "Il y avait de l'huile dans le dernier virage ce matin. Elle n'y était pas hier. Une voiture noire est passée cette nuit, lentement, comme si elle cherchait quelque chose.",
            "Heute Morgen war Öl in der letzten Kurve. Gestern war es noch nicht da. Ein schwarzes Auto kam nachts vorbei, langsam, als würde es etwas suchen.",
            "Esta mañana había aceite en la última curva. Ayer no estaba. Un coche negro pasó de noche, despacio, como si buscara algo.",
            "Stamattina c'era dell'olio sull'ultima curva. Ieri non c'era. Una macchina nera è passata di notte, piano, come se cercasse qualcosa.",
            "Esta manhã havia óleo na última curva. Ontem não estava lá. Um carro preto passou de noite, devagar, como se andasse à procura de alguma coisa.",
        },
        new[]
        {
            "Looking for something on a race track... or putting something on one.",
            "Chercher quelque chose sur un circuit... ou y mettre quelque chose.",
            "Etwas auf einer Rennstrecke suchen... oder etwas auf eine legen.",
            "Buscar algo en un circuito... o poner algo en él.",
            "Cercare qualcosa su una pista... o metterci qualcosa.",
            "Procurar alguma coisa numa pista... ou pôr lá alguma coisa.",
        },
        new[]
        {
            "You think you're fast? The Cup goes on to the Emerald Moon, and up there the moon base's own computer races -- HAL, never beaten. The Esmers' freighter takes cars to the moon -- show your racing licence at the Temple of Bù, by the track.",
            "Tu te crois rapide ? La Coupe continue sur la Lune d'Émeraude, et là-haut c'est l'ordinateur de la base lunaire qui court -- HAL, jamais battu. Le cargo des Esmers emmène les voitures sur la lune -- montre ta licence de course au Temple de Bù, près de la piste.",
            "Du hältst dich für schnell? Der Pokal geht weiter auf den Smaragdmond, und dort oben fährt der Computer der Mondbasis selbst -- HAL, noch nie geschlagen. Der Frachter der Esmer bringt Autos zum Mond -- zeig deine Rennlizenz am Tempel von Bü an der Strecke.",
            "¿Te crees rápido? La Copa sigue en la Luna Esmeralda, y allí arriba corre el propio ordenador de la base lunar: HAL, nunca vencido. El carguero de los Esmers lleva coches a la luna: enseña tu licencia de carreras en el Templo de Bú, junto a la pista.",
            "Ti credi veloce? La Coppa prosegue sulla Luna di Smeraldo, e lassù corre il computer stesso della base lunare: HAL, mai battuto. Il cargo degli Esmer porta le auto sulla luna: mostra la tua licenza di corsa al Tempio di Bù, vicino alla pista.",
            "Achas que és rápido? A Taça continua na Lua Esmeralda, e lá em cima corre o próprio computador da base lunar -- o HAL, nunca vencido. O cargueiro dos Esmers leva carros para a lua -- mostra a tua licença de corrida no Templo de Bu, junto à pista.",
        },
        // (the easter eggs, from PageEgg on: RaceTrackStory.Eggs.Desert.cs)
        new[]
        {
            "A page: How to Pass Your Exams Without Studying. Step 1: let racing cars blow everyone else's papers away.",
            "Une page : Comment réussir ses examens sans réviser. Étape 1 : laisser les voitures de course emporter les copies des autres.",
            "Eine Seite: Wie man Prüfungen besteht, ohne zu lernen. Schritt 1: Rennwagen die Blätter aller anderen wegwehen lassen.",
            "Una página: Cómo aprobar los exámenes sin estudiar. Paso 1: dejar que los coches de carreras se lleven los papeles de los demás.",
            "Una pagina: Come superare gli esami senza studiare. Passo 1: lasciare che le auto da corsa portino via i fogli di tutti gli altri.",
            "Uma página: Como passar nos exames sem estudar. Passo 1: deixar os carros de corrida levar os papéis de todos os outros.",
        },
        new[]
        {
            "That's not one of mine. ...Whose is it? Flick!",
            "Ce n'est pas une des miennes. ...À qui est-elle ? Flick !",
            "Das ist keine von meinen. ...Wem gehört die? Flick!",
            "Esa no es mía. ...¿De quién es? ¡Flick!",
            "Questa non è mia. ...Di chi è? Flick!",
            "Essa não é minha. ...De quem é? Flick!",
        },
        new[]
        {
            "I have no idea what you mean.",
            "Je ne vois pas du tout de quoi tu parles.",
            "Ich habe keine Ahnung, wovon du sprichst.",
            "No tengo ni idea de qué me hablas.",
            "Non ho idea di cosa tu stia parlando.",
            "Não faço ideia do que estás a falar.",
        },
        new[]
        {
            "...Here. A clover box. For nothing at all. Nothing happened.",
            "...Tiens. Une boîte à trèfle. Pour rien du tout. Il ne s'est rien passé.",
            "...Hier. Eine Kleeblattbox. Einfach so. Es ist nichts passiert.",
            "...Toma. Una caja de trébol. Por nada en especial. Aquí no ha pasado nada.",
            "...Tieni. Una scatola per quadrifogli. Per niente. Non è successo niente.",
            "...Toma. Uma caixa de trevo. Por nada. Não aconteceu nada.",
        },
        new[]
        {
            "Twinsen can't read the runes. If only he still had the Book of Bù.",
            "Twinsen ne sait pas lire les runes. S'il avait encore le Livre de Bù...",
            "Twinsen kann die Runen nicht lesen. Hätte er nur noch das Buch von Bü.",
            "Twinsen no sabe leer las runas. Si aún tuviera el Libro de Bú...",
            "Twinsen non sa leggere le rune. Se solo avesse ancora il Libro di Bù...",
            "O Twinsen não consegue ler as runas. Se ao menos ainda tivesse o Livro de Bu...",
        },
        new[]
        {
            "Here raced the chariot of Bù. Lap record: 1 minute 2 seconds. Nobody will ever beat it.",
            "Ici courut le char de Bù. Record du tour : 1 minute 2 secondes. Nul ne le battra jamais.",
            "Hier fuhr der Streitwagen von Bü. Rundenrekord: 1 Minute 2 Sekunden. Niemand wird ihn je schlagen.",
            "Aquí corrió el carro de Bú. Récord de vuelta: 1 minuto 2 segundos. Nadie lo batirá jamás.",
            "Qui corse il carro di Bù. Record sul giro: 1 minuto e 2 secondi. Nessuno lo batterà mai.",
            "Aqui correu o carro de Bu. Recorde da volta: 1 minuto e 2 segundos. Ninguém o vai bater.",
        },
        new[]
        {
            "...except Twinsen.",
            "...sauf Twinsen.",
            "...außer Twinsen.",
            "...excepto Twinsen.",
            "...tranne Twinsen.",
            "...exceto o Twinsen.",
        },
        new[]
        {
            "A lap in under a minute and two seconds? Bù's own record! The School owes you 50 kashes.",
            "Un tour en moins d'une minute et deux secondes ? Le record de Bù lui-même ! L'École vous doit 50 kashes.",
            "Eine Runde in weniger als einer Minute und zwei Sekunden? Büs eigener Rekord! Die Schule schuldet dir 50 Kashes.",
            "¿Una vuelta en menos de un minuto y dos segundos? ¡El récord del mismísimo Bú! La Escuela te debe 50 kashes.",
            "Un giro in meno di un minuto e due secondi? Il record di Bù in persona! La Scuola ti deve 50 kashes.",
            "Uma volta em menos de um minuto e dois segundos? O recorde do próprio Bu! A Escola deve-te 50 kashes.",
        },
        // (the sweep of 2026-11-05: the 1996 demo's School hall greets Twinsen with a text the game's Desert file hasn't (11); Baldino's
        // greeting, as the radio call was answered or not -- his tune, BaldinoTuned, after it)
        new[]
        {
            "Welcome to the School of Magic! Mind your step: we're still picking up after the Dean's exam papers.",
            "Bienvenue à l'École de Magie ! Attention où vous mettez les pieds : on ramasse encore les copies d'examen du Doyen.",
            "Willkommen in der Zauberschule! Pass auf, wo du hintrittst: Wir sammeln immer noch die Prüfungsblätter des Dekans auf.",
            "¡Bienvenido a la Escuela de Magia! Cuidado dónde pisas: todavía estamos recogiendo los exámenes del Decano.",
            "Benvenuto alla Scuola di Magia! Attento a dove metti i piedi: stiamo ancora raccogliendo i compiti d'esame del Rettore.",
            "Bem-vindo à Escola de Magia! Cuidado onde pões os pés: ainda estamos a apanhar os exames do Reitor.",
        },
        new[]
        {
            "Twinsen! My radio works then.",
            "Twinsen ! Ma radio marche, alors.",
            "Twinsen! Mein Funkgerät funktioniert also.",
            "¡Twinsen! Así que mi radio funciona.",
            "Twinsen! Allora la mia radio funziona.",
            "Twinsen! Então o meu rádio funciona.",
        },
        new[]
        {
            "Twinsen! You never answered my call. Never mind: you found the house.",
            "Twinsen ! Tu n'as jamais répondu à mon appel. Peu importe : tu as trouvé la maison.",
            "Twinsen! Du bist nie an mein Funkgerät gegangen. Egal: Du hast das Haus gefunden.",
            "¡Twinsen! Nunca contestaste a mi llamada. No importa: has encontrado la casa.",
            "Twinsen! Non hai mai risposto alla mia chiamata. Non importa: hai trovato la casa.",
            "Twinsen! Nunca atendeste a minha chamada. Não faz mal: encontraste a casa.",
        },
        new[]
        {
            // (a new safety rule: every racer must wear a helmet -- the user, 2026-11-20; where to find one, asked around the island since
            // 2026-12-02 -- the user: "instead Twinsen has to ask around until somebody hints of a legendary racer whose body was laid to
            // rest in a cave facing the sea", and "NPCs should offer a bread crumb trail by default rather than an exact answer")
            "There's a new safety rule, Twinsen: all racers must wear a helmet. No helmet, no race! I've none to lend you -- ask around, someone on this island will know where a racer could find one.",
            "Il y a une nouvelle règle de sécurité, Twinsen : tous les pilotes doivent porter un casque. Pas de casque, pas de course ! Je n'en ai pas à te prêter -- renseigne-toi, quelqu'un sur cette île saura où un pilote peut en trouver un.",
            "Es gibt eine neue Sicherheitsregel, Twinsen: Alle Rennfahrer müssen einen Helm tragen. Ohne Helm kein Rennen! Ich habe keinen zu verleihen -- hör dich um, irgendwer auf dieser Insel weiß, wo ein Rennfahrer einen finden kann.",
            "Hay una nueva norma de seguridad, Twinsen: todos los pilotos deben llevar casco. ¡Sin casco no hay carrera! No tengo ninguno que prestarte... pregunta por ahí, alguien en esta isla sabrá dónde puede encontrar uno un piloto.",
            "C'è una nuova regola di sicurezza, Twinsen: tutti i piloti devono indossare il casco. Niente casco, niente corsa! Non ne ho da prestarti... chiedi in giro, qualcuno su quest'isola saprà dove un pilota può trovarne uno.",
            "Há uma nova regra de segurança, Twinsen: todos os pilotos têm de usar capacete. Sem capacete não há corrida! Não tenho nenhum para te emprestar -- pergunta por aí, alguém nesta ilha saberá onde um piloto pode arranjar um.",
        },
        new[]
        {
            "Twinsen! My radio works, then. Here: sand filters for your car. Give them to Zoe, she'll fit them. Without them the sand chokes your engine before you're halfway round.",
            "Twinsen ! Ma radio marche, alors. Tiens : des filtres à sable pour ta voiture. Donne-les à Zoé, elle les posera. Sans eux, le sable étouffe ton moteur avant la moitié du tour.",
            "Twinsen! Mein Funkgerät funktioniert also. Hier: Sandfilter für dein Auto. Gib sie Zoe, sie baut sie ein. Ohne sie erstickt der Sand deinen Motor, bevor du die halbe Runde geschafft hast.",
            "¡Twinsen! Así que mi radio funciona. Toma: filtros de arena para tu coche. Dáselos a Zoe, ella los pondrá. Sin ellos, la arena ahoga el motor antes de media vuelta.",
            "Twinsen! Allora la mia radio funziona. Tieni: filtri per la sabbia per la tua macchina. Dalli a Zoe, li monterà lei. Senza, la sabbia soffoca il motore prima di metà giro.",
            "Twinsen! Então o meu rádio funciona. Toma: filtros de areia para o teu carro. Dá-os à Zoe, ela monta-os. Sem eles, a areia sufoca o motor antes de meia volta.",
        },
        new[]
        {
            "Baldino's sand filters? Give them here... There. Fitted. No more sand in your engine, love.",
            "Les filtres à sable de Baldino ? Donne-les-moi... Voilà. Posés. Plus de sable dans ton moteur, mon chéri.",
            "Baldinos Sandfilter? Gib her... So. Eingebaut. Kein Sand mehr in deinem Motor, Liebling.",
            "¿Los filtros de arena de Baldino? Dámelos... Ya está. Puestos. Se acabó la arena en tu motor, cariño.",
            "I filtri per la sabbia di Baldino? Dammeli... Ecco. Montati. Niente più sabbia nel tuo motore, tesoro.",
            "Os filtros de areia do Baldino? Dá cá... Pronto. Montados. Acabou-se a areia no teu motor, querido.",
        },
        new[]
        {
            "This sand gets everywhere. Your engine won't last a lap without sand filters: Baldino has some, he's here in the tent.",
            "Ce sable se met partout. Ton moteur ne tiendra pas un tour sans filtres à sable : Baldino en a, il est ici, sous la tente.",
            "Dieser Sand kommt überall hin. Ohne Sandfilter hält dein Motor keine Runde durch: Baldino hat welche, er ist hier im Zelt.",
            "Esta arena se mete por todas partes. Tu motor no aguantará una vuelta sin filtros de arena: Baldino tiene, está aquí, en la carpa.",
            "Questa sabbia va dappertutto. Il tuo motore non reggerà un giro senza filtri per la sabbia: Baldino ne ha, è qui nella tenda.",
            "Esta areia mete-se em todo o lado. O teu motor não aguenta uma volta sem filtros de areia: o Baldino tem alguns, está aqui na tenda.",
        },
        new[]
        {
            "Filters in, tyres checked. Your car's ready, Twinsen. Go and win!",
            "Filtres posés, pneus vérifiés. Ta voiture est prête, Twinsen. Va gagner !",
            "Filter drin, Reifen geprüft. Dein Auto ist bereit, Twinsen. Geh und gewinn!",
            "Filtros puestos, neumáticos revisados. Tu coche está listo, Twinsen. ¡Ve y gana!",
            "Filtri montati, gomme controllate. La tua macchina è pronta, Twinsen. Vai e vinci!",
            "Filtros montados, pneus verificados. O teu carro está pronto, Twinsen. Vai e ganha!",
        },
        new[]
        {
            "Flick says the Dean has shut the track. Let's go and see him at the School of Magic.",
            "Flick dit que le Doyen a fermé la piste. Allons le voir à l'École de Magie.",
            "Flick sagt, der Dekan hat die Strecke gesperrt. Besuchen wir ihn in der Zauberschule.",
            "Flick dice que el Decano ha cerrado la pista. Vamos a verlo a la Escuela de Magia.",
            "Flick dice che il Rettore ha chiuso la pista. Andiamo a trovarlo alla Scuola di Magia.",
            "O Flick diz que o Reitor fechou a pista. Vamos vê-lo à Escola de Magia.",
        },
        new[]
        {
            "The Dean's exam pages blew all over the track. Find all three and take them back to him.",
            "Les pages d'examen du Doyen se sont envolées sur la piste. Trouve-les toutes les trois et rapporte-les-lui.",
            "Die Prüfungsblätter des Dekans sind über die ganze Strecke geweht. Finde alle drei und bring sie ihm zurück.",
            "Las hojas de examen del Decano volaron por toda la pista. Encuentra las tres y llévaselas.",
            "Le pagine d'esame del Rettore sono volate su tutta la pista. Trovale tutte e tre e riportagliele.",
            "As folhas de exame do Reitor voaram por toda a pista. Encontra as três e leva-lhas.",
        },
        new[]
        {
            "The sand will choke the engine. Baldino has sand filters in the racers' garage tent.",
            "Le sable va étouffer le moteur. Baldino a des filtres à sable sous la tente des pilotes.",
            "Der Sand erstickt den Motor. Baldino hat Sandfilter im Werkstattzelt der Fahrer.",
            "La arena ahogará el motor. Baldino tiene filtros de arena en la carpa de los pilotos.",
            "La sabbia soffocherà il motore. Baldino ha dei filtri per la sabbia nella tenda dei piloti.",
            "A areia vai sufocar o motor. O Baldino tem filtros de areia na tenda dos pilotos.",
        },
        new[]
        {
            "No helmet, no race. Somebody on this island must know where a racer could find one -- let's ask around.",
            "Pas de casque, pas de course. Quelqu'un sur cette île doit savoir où un pilote peut en trouver un -- renseignons-nous.",
            "Kein Helm, kein Rennen. Irgendwer auf dieser Insel muss wissen, wo ein Rennfahrer einen finden kann -- hören wir uns um.",
            "Sin casco no hay carrera. Alguien en esta isla tiene que saber dónde puede encontrar uno un piloto... preguntemos por ahí.",
            "Niente casco, niente corsa. Qualcuno su quest'isola deve sapere dove un pilota può trovarne uno... chiediamo in giro.",
            "Sem capacete, sem corrida. Alguém nesta ilha deve saber onde um piloto pode arranjar um -- vamos perguntar por aí.",
        },
        new[]
        {
            "Everything's ready, Twinsen. Let's go and win the desert race!",
            "Tout est prêt, Twinsen. Allons gagner la course du désert !",
            "Alles ist bereit, Twinsen. Gewinnen wir das Wüstenrennen!",
            "Todo está listo, Twinsen. ¡Vamos a ganar la carrera del desierto!",
            "È tutto pronto, Twinsen. Andiamo a vincere la corsa del deserto!",
            "Está tudo pronto, Twinsen. Vamos ganhar a corrida do deserto!",
        },
        new[]
        {
            "The freighter for the Emerald Moon is ready. Shall we load your car?",
            "Le cargo pour la Lune d'Émeraude est prêt. On charge ta voiture ?",
            "Der Frachter zum Smaragdmond ist bereit. Sollen wir dein Auto einladen?",
            "El carguero a la Luna Esmeralda está listo. ¿Cargamos tu coche?",
            "Il cargo per la Luna di Smeraldo è pronto. Carichiamo la tua auto?",
            "O cargueiro para a Lua Esmeralda está pronto. Carregamos o teu carro?",
        },
        new[]
        {
            "Load it. To the moon!",
            "Chargez-la. En route pour la lune !",
            "Ladet es ein. Auf zum Mond!",
            "Cargadlo. ¡A la luna!",
            "Caricatela. Si va sulla luna!",
            "Carreguem-no. Para a lua!",
        },
        new[]
        {
            "Not yet.",
            "Pas encore.",
            "Noch nicht.",
            "Todavía no.",
            "Non ancora.",
            "Ainda não.",
        },
        new[]
        {
            "Your car's going aboard. Up the pad's ramp and through the hatch -- we lift off as soon as you're in.",
            "Ta voiture monte à bord. Grimpe la rampe de la plate-forme et passe l'écoutille -- on décolle dès que tu es dedans.",
            "Dein Auto kommt an Bord. Die Rampe zur Plattform hinauf und durch die Luke -- wir starten, sobald du drin bist.",
            "Tu coche sube a bordo. Sube la rampa de la plataforma y entra por la escotilla: despegamos en cuanto estés dentro.",
            "La tua auto sale a bordo. Su per la rampa della piattaforma e dentro il portello: decolliamo appena sei dentro.",
            "O teu carro vai a bordo. Sobe a rampa da plataforma e entra pela escotilha -- descolamos assim que estiveres lá dentro.",
        },
        new[]
        {
            "Take your time. The freighter doesn't fly without its passenger.",
            "Prends ton temps. Le cargo ne part pas sans son passager.",
            "Lass dir Zeit. Der Frachter fliegt nicht ohne seinen Passagier.",
            "Tómate tu tiempo. El carguero no despega sin su pasajero.",
            "Fai con calma. Il cargo non parte senza il suo passeggero.",
            "Não tenhas pressa. O cargueiro não parte sem o seu passageiro.",
        },
        new[]
        {
            "The hatch closes. The freighter shudders, rises from its pad and climbs away towards the Emerald Moon.",
            "L'écoutille se ferme. Le cargo tremble, quitte sa plate-forme et s'élève vers la Lune d'Émeraude.",
            "Die Luke schließt sich. Der Frachter bebt, hebt von seiner Plattform ab und steigt dem Smaragdmond entgegen.",
            "La escotilla se cierra. El carguero tiembla, se eleva de su plataforma y asciende hacia la Luna Esmeralda.",
            "Il portello si chiude. Il cargo trema, si stacca dalla piattaforma e sale verso la Luna di Smeraldo.",
            "A escotilha fecha-se. O cargueiro estremece, ergue-se da plataforma e sobe rumo à Lua Esmeralda.",
        },
        new[]
        {
            "No more flights to the moon today, friend.",
            "Plus de vols pour la lune aujourd'hui, l'ami.",
            "Heute keine Flüge mehr zum Mond, Freund.",
            "Hoy no hay más vuelos a la luna, amigo.",
            "Niente più voli per la luna oggi, amico.",
            "Hoje não há mais voos para a lua, amigo.",
        },
        new[]
        {
            "Racing licence? ... All in order. Drive on in through the Temple of Bù -- our hangar's at the bottom of its halls.",
            "Licence de course ? ... Tout est en ordre. Entre en voiture dans le Temple de Bù -- notre hangar est au fond de ses salles.",
            "Rennlizenz? ... Alles in Ordnung. Fahr nur hinein in den Tempel von Bü -- unser Hangar liegt am Ende seiner Hallen.",
            "¿Licencia de carreras? ... Todo en orden. Entra con el coche en el Templo de Bú: nuestro hangar está al fondo de sus salas.",
            "Licenza di corsa? ... Tutto in ordine. Entra pure in auto nel Tempio di Bù: il nostro hangar è in fondo alle sue sale.",
            "Licença de corrida? ... Está tudo em ordem. Entra de carro no Templo de Bu -- o nosso hangar fica no fundo das suas salas.",
        },
        new[]
        {
            "No racing licence, no way through. The Cup gives one to the winner of the Desert Island race.",
            "Pas de licence de course, pas de passage. La Coupe en donne une au vainqueur de la course de l'île du Désert.",
            "Ohne Rennlizenz kein Durchgang. Der Pokal gibt eine dem Sieger des Rennens auf der Wüsteninsel.",
            "Sin licencia de carreras no se pasa. La Copa da una al ganador de la carrera de la isla del Desierto.",
            "Niente licenza di corsa, niente passaggio. La Coppa ne dà una al vincitore della corsa dell'isola del Deserto.",
            "Sem licença de corrida não se passa. A Taça dá uma ao vencedor da corrida da ilha do Deserto.",
        },
        new[]
        {
            "Racers come through here in their cars, with their racing licence. Bring yours round.",
            "Les pilotes passent ici en voiture, avec leur licence de course. Amène la tienne.",
            "Rennfahrer kommen hier mit ihrem Auto und ihrer Rennlizenz durch. Bring deins her.",
            "Los pilotos pasan por aquí en su coche, con su licencia de carreras. Trae el tuyo.",
            "I piloti passano di qui in macchina, con la loro licenza di corsa. Porta la tua.",
            "Os pilotos passam por aqui de carro, com a licença de corrida. Traz o teu.",
        },
        new[]
        {
            "The Esmers wave the car through the Temple of Bù's gates, down its old halls, to their hangar far below.",
            "Les Esmers font passer la voiture par les portes du Temple de Bù, le long de ses vieilles salles, jusqu'à leur hangar tout en bas.",
            "Die Esmer winken das Auto durch die Tore des Tempels von Bü, seine alten Hallen hinab, zu ihrem Hangar tief unten.",
            "Los Esmers hacen pasar el coche por las puertas del Templo de Bú, por sus viejas salas, hasta su hangar allá abajo.",
            "Gli Esmer fanno passare l'auto dai cancelli del Tempio di Bù, giù per le sue antiche sale, fino al loro hangar laggiù.",
            "Os Esmers fazem passar o carro pelos portões do Templo de Bu, pelas suas velhas salas, até ao hangar lá em baixo.",
        },
        // (the island winner's trophy shown to Flick: the user, 2026-11-16)
        new[]
        {
            "Citadel Island's winner? Let me see your trophy... That's the one. Welcome to the race of Twinsun's best, Twinsen!",
            "Le vainqueur de l'île de la Citadelle ? Montre-moi ton trophée... C'est bien lui. Bienvenue à la course des meilleurs de Twinsun, Twinsen !",
            "Der Sieger der Zitadelleninsel? Zeig mal deinen Pokal... Das ist er. Willkommen beim Rennen der Besten von Twinsun, Twinsen!",
            "¿El ganador de la isla de la Ciudadela? Déjame ver tu trofeo... Es ese. ¡Bienvenido a la carrera de los mejores de Twinsun, Twinsen!",
            "Il vincitore dell'isola della Cittadella? Fammi vedere il trofeo... È proprio lui. Benvenuto alla corsa dei migliori di Twinsun, Twinsen!",
            "O vencedor da ilha da Cidadela? Deixa-me ver o teu troféu... É esse mesmo. Bem-vindo à corrida dos melhores de Twinsun, Twinsen!",
        },
        // (the Desert race won: the Cup's racing licence, for the Emerald Moon's and Zeelich's races -- the user, 2026-11-17, "the racing
        // licence needs to be for winning the Desert Island race. Winning the Citadel race grants the right to participate in the Desert
        // Island race for the chance to race Emerald Moon and Zeelich")
        new[]
        {
            "And here's the Cup's racing licence, Twinsen -- you've earned it. The races on the Emerald Moon and Zeelich are open to you now. Keep it with you: some gates won't open without it.",
            "Et voici la licence de course de la Coupe, Twinsen -- tu l'as bien méritée. Les courses de la Lune d'Émeraude et de Zeelich te sont ouvertes. Garde-la sur toi : certaines barrières ne s'ouvrent pas sans elle.",
            "Und hier ist die Rennlizenz des Pokals, Twinsen -- die hast du dir verdient. Die Rennen auf dem Smaragdmond und auf Zeelich stehen dir jetzt offen. Behalte sie bei dir: Manche Tore öffnen sich nicht ohne sie.",
            "Y aquí tienes la licencia de carreras de la Copa, Twinsen: te la has ganado. Las carreras de la Luna Esmeralda y de Zeelich ya están abiertas para ti. Llévala contigo: algunas barreras no se abren sin ella.",
            "Ed ecco la licenza di corsa della Coppa, Twinsen: te la sei meritata. Le corse sulla Luna di Smeraldo e su Zeelich ora ti sono aperte. Tienila con te: certi cancelli non si aprono senza.",
            "E aqui está a licença de corrida da Taça, Twinsen -- mereceste-a. As corridas da Lua Esmeralda e de Zeelich estão agora abertas para ti. Guarda-a contigo: há barreiras que não abrem sem ela.",
        },
        // (the racers in the garage tent -- the user, 2026-11-17: "Let's add dialog to our Desert racers when they're in the garage tent,
        // perhaps something a little quirky and a mention of which island they're from")
        new[]
        {
            "White Leaf born and bred. Out here you learn to read the dunes like a map -- and to spit sand at whoever's behind you. That'll be you, Twinsen.",
            "Né et élevé dans le désert de la Feuille Blanche. Ici, on apprend à lire les dunes comme une carte -- et à cracher du sable sur celui qui est derrière. Ce sera toi, Twinsen.",
            "Geboren und aufgewachsen in der Weißblattwüste. Hier lernt man, die Dünen wie eine Karte zu lesen -- und dem Hintermann Sand ins Gesicht zu spucken. Das wirst du sein, Twinsen.",
            "Nacido y criado en el desierto de la Hoja Blanca. Aquí aprendes a leer las dunas como un mapa... y a escupir arena al que va detrás. Ese serás tú, Twinsen.",
            "Nato e cresciuto nel deserto della Foglia Bianca. Qui impari a leggere le dune come una mappa... e a sputare sabbia a chi ti sta dietro. Cioè a te, Twinsen.",
            "Nascido e criado no deserto da Folha Branca. Aqui aprende-se a ler as dunas como um mapa -- e a cuspir areia em quem vem atrás. Vais ser tu, Twinsen.",
        },
        new[]
        {
            "Bob Vortix, Principal Island's astronomer. I steer by the stars -- which is tricky in broad daylight. If I'm heading for the sea, do shout.",
            "Bob Vortix, astronome de l'île Principale. Je me guide aux étoiles -- pas simple en plein jour. Si je fonce vers la mer, crie-le-moi.",
            "Bob Vortix, Astronom der Hauptinsel. Ich steuere nach den Sternen -- am helllichten Tag gar nicht so einfach. Falls ich aufs Meer zuhalte, ruf bitte.",
            "Bob Vortix, astrónomo de la isla Principal. Me guío por las estrellas... lo cual es complicado a pleno día. Si voy derecho al mar, avísame a gritos.",
            "Bob Vortix, astronomo dell'isola Principale. Mi oriento con le stelle... il che è difficile in pieno giorno. Se punto dritto verso il mare, urla.",
            "Bob Vortix, astrónomo da ilha Principal. Guio-me pelas estrelas -- o que é complicado em pleno dia. Se eu for direito ao mar, grita.",
        },
        new[]
        {
            "Lieutenant Grap, Rebellion Island! We built this SUV out of FunFrock's old tanks. It still salutes every time I reverse.",
            "Lieutenant Grap, île de la Rébellion ! On a construit ce 4x4 avec les vieux chars de FunFrock. Il fait encore le salut militaire chaque fois que je recule.",
            "Leutnant Grap, Rebellionsinsel! Wir haben diesen Geländewagen aus FunFrocks alten Panzern gebaut. Er salutiert immer noch, wenn ich rückwärts fahre.",
            "¡Teniente Grap, isla de la Rebelión! Construimos este todoterreno con los viejos tanques de FunFrock. Todavía hace el saludo militar cada vez que doy marcha atrás.",
            "Tenente Grap, isola della Ribellione! Abbiamo costruito questo fuoristrada con i vecchi carri armati di FunFrock. Fa ancora il saluto ogni volta che faccio retromarcia.",
            "Tenente Grap, ilha da Rebelião! Construímos este todo-o-terreno com os velhos tanques do FunFrock. Ainda faz continência sempre que faço marcha-atrás.",
        },
        new[]
        {
            "All the way down from the Hamalayi Mountains! Snow up there, sand down here -- and nothing to nibble in between. Don't tell anyone, but I've started on my spoiler.",
            "Descendu tout droit des monts Hamalayi ! De la neige là-haut, du sable ici -- et rien à grignoter entre les deux. Ne le dis à personne, mais j'ai commencé à manger mon aileron.",
            "Den ganzen Weg runter aus dem Hamalayi-Gebirge! Oben Schnee, hier unten Sand -- und dazwischen nichts zum Knabbern. Verrat's keinem, aber ich hab schon an meinem Heckflügel genagt.",
            "¡Bajado directamente de las montañas Hamalayi! Nieve allá arriba, arena aquí abajo... y nada que mordisquear entre medias. No se lo digas a nadie, pero ya he empezado con mi alerón.",
            "Sceso fin quaggiù dai monti Hamalayi! Neve lassù, sabbia quaggiù... e niente da sgranocchiare nel mezzo. Non dirlo a nessuno, ma ho già cominciato a rosicchiare lo spoiler.",
            "Desci das montanhas Hamalayi! Neve lá em cima, areia cá em baixo -- e nada para roer pelo meio. Não digas a ninguém, mas já comecei a comer o meu aileron.",
        },
        new[]
        {
            "Tippet Island, man. I was racing disco cars before it was cool. Actually, it was never cool. That's why I did it.",
            "Île Tippet, mec. Je faisais la course en voiture disco avant que ce soit à la mode. En fait, ça n'a jamais été à la mode. C'est pour ça que je le faisais.",
            "Tippet-Insel, Mann. Ich bin Disco-Autos gefahren, bevor es cool war. Eigentlich war es nie cool. Genau deshalb hab ich's gemacht.",
            "Isla Tippet, tío. Yo corría en coches disco antes de que estuviera de moda. Bueno, nunca estuvo de moda. Por eso lo hacía.",
            "Isola Tippet, amico. Correvo con le auto disco prima che fosse di moda. A dire il vero non è mai stato di moda. Per questo lo facevo.",
            "Ilha Tippet, meu. Eu corria em carros disco antes de ser fixe. Na verdade, nunca foi fixe. Foi por isso que o fiz.",
        },
        new[]
        {
            "From Brundle Island! I was going to paint my car green, but I ran out of green. So I painted it every other colour instead. Mind the wet bits.",
            "De l'île Brundle ! Je voulais peindre ma voiture en vert, mais je n'avais plus de vert. Alors je l'ai peinte de toutes les autres couleurs. Attention, c'est encore frais.",
            "Von der Brundle-Insel! Eigentlich wollte ich mein Auto grün streichen, aber das Grün war alle. Also hab ich's in allen anderen Farben gestrichen. Vorsicht, frisch gestrichen.",
            "¡De la isla Brundle! Iba a pintar mi coche de verde, pero se me acabó el verde. Así que lo pinté de todos los demás colores. Cuidado, que está fresco.",
            "Dall'isola Brundle! Volevo dipingere la macchina di verde, ma il verde era finito. Così l'ho dipinta di tutti gli altri colori. Attento, è ancora fresca.",
            "Da ilha Brundle! Ia pintar o carro de verde, mas acabou-se o verde. Então pintei-o de todas as outras cores. Cuidado, que ainda está fresco.",
        },
        // Kash's tomb: Twinsen reads it; takes the helmet; after
        new[]
        {
            "\"Here lies Kash, champion of Twinsun. He raced as the sea runs: never once looking back.\"",
            "« Ici repose Kash, champion de Twinsun. Il courait comme court la mer : sans jamais regarder en arrière. »",
            "„Hier ruht Kash, Champion von Twinsun. Er fuhr, wie das Meer läuft: ohne je zurückzuschauen.“",
            "«Aquí yace Kash, campeón de Twinsun. Corría como corre el mar: sin mirar nunca atrás.»",
            "«Qui riposa Kash, campione di Twinsun. Correva come corre il mare: senza mai voltarsi indietro.»",
            "«Aqui jaz Kash, campeão de Twinsun. Corria como corre o mar: sem nunca olhar para trás.»",
        },
        new[]
        {
            "His helmet, left here for the next racer worthy of it. I'll wear it well, Kash. I promise.",
            "Son casque, laissé ici pour le prochain pilote qui en sera digne. Je le porterai dignement, Kash. Promis.",
            "Sein Helm, hier zurückgelassen für den nächsten Fahrer, der seiner würdig ist. Ich werde ihn in Ehren tragen, Kash. Versprochen.",
            "Su casco, dejado aquí para el próximo piloto digno de él. Lo llevaré con honor, Kash. Te lo prometo.",
            "Il suo casco, lasciato qui per il prossimo pilota che ne sarà degno. Lo porterò con onore, Kash. Te lo prometto.",
            "O capacete dele, deixado aqui para o próximo piloto digno dele. Vou usá-lo com honra, Kash. Prometo.",
        },
        new[]
        {
            "Rest well, Kash. I'll race the way you did.",
            "Repose en paix, Kash. Je courrai comme tu courais.",
            "Ruhe in Frieden, Kash. Ich fahre so, wie du gefahren bist.",
            "Descansa en paz, Kash. Correré como tú corrías.",
            "Riposa in pace, Kash. Correrò come correvi tu.",
            "Descansa em paz, Kash. Vou correr como tu corrias.",
        },
        // (Mr. Paul at the Desert quay's car ferry: the ticket shown from the car -- RaceTrackStory.Ferry)
        new[]
        {
            "Ticket? ... Right you are, Twinsen. Drive her aboard, nice and slow, and stop in the middle of the deck.",
            "Ton billet ? ... Parfait, Twinsen. Monte à bord en voiture, tout doucement, et arrête-toi au milieu du pont.",
            "Fahrkarte? ... In Ordnung, Twinsen. Fahr ihn an Bord, ganz langsam, und halt mitten auf dem Deck.",
            "¿El billete? ... Perfecto, Twinsen. Sube el coche a bordo, despacito, y para en medio de la cubierta.",
            "Il biglietto? ... Perfetto, Twinsen. Porta l'auto a bordo, piano piano, e fermati in mezzo al ponte.",
            "O bilhete? ... Muito bem, Twinsen. Entra a bordo com o carro, devagarinho, e para no meio do convés.",
        },
        new[]
        {
            "No ticket, no crossing, Twinsen. The ferry office in Port-Ludo sells them.",
            "Pas de billet, pas de traversée, Twinsen. Le bureau du ferry de Port-Ludo en vend.",
            "Ohne Fahrkarte keine Überfahrt, Twinsen. Das Fährbüro in Port-Ludo verkauft welche.",
            "Sin billete no hay travesía, Twinsen. La oficina del ferry de Port-Ludo los vende.",
            "Niente biglietto, niente traversata, Twinsen. L'ufficio del traghetto di Port-Ludo li vende.",
            "Sem bilhete, sem travessia, Twinsen. O escritório do ferry de Port-Ludo vende-os.",
        },
        new[]
        {
            "It appears to be a list of famous racers, along with their best times. I wonder which track this refers to.",
            "On dirait une liste de pilotes célèbres, avec leurs meilleurs temps. Je me demande de quel circuit il s'agit.",
            "Sieht aus wie eine Liste berühmter Rennfahrer mit ihren Bestzeiten. Ich frage mich, welche Strecke damit gemeint ist.",
            "Parece una lista de pilotos famosos, con sus mejores tiempos. Me pregunto a qué circuito se refiere.",
            "Sembra un elenco di piloti famosi, con i loro tempi migliori. Mi chiedo a quale percorso si riferisca.",
            "Parece uma lista de pilotos famosos, com os seus melhores tempos. Pergunto-me a que pista se refere.",
        },
        // (the garage tent's mechanics at the raised cars, and its racers once the race is run -- the user, 2026-11-20: "We should make sure
        // Twinsen can speak to all of them")
        new[]
        {
            "Mind your head under the lift, Twinsen! We're changing this one's gearbox before the race.",
            "Attention à ta tête sous le pont, Twinsen ! On change la boîte de vitesses de celle-ci avant la course.",
            "Pass auf deinen Kopf unter der Hebebühne auf, Twinsen! Wir wechseln bei dem hier vor dem Rennen das Getriebe.",
            "¡Cuidado con la cabeza bajo el elevador, Twinsen! Le estamos cambiando la caja de cambios a este antes de la carrera.",
            "Attento alla testa sotto il ponte, Twinsen! Stiamo cambiando il cambio a questa prima della gara.",
            "Cuidado com a cabeça debaixo do elevador, Twinsen! Estamos a mudar a caixa de velocidades a este antes da corrida.",
        },
        new[]
        {
            "What a race that was, Twinsen! I'll be back for the next one.",
            "Quelle course, Twinsen ! Je reviendrai pour la prochaine.",
            "Was für ein Rennen, Twinsen! Beim nächsten bin ich wieder dabei.",
            "¡Menuda carrera, Twinsen! Volveré para la próxima.",
            "Che gara, Twinsen! Tornerò per la prossima.",
            "Que corrida, Twinsen! Volto para a próxima.",
        },
        // (the hovercraft hire: the man's offer, Twinsen's two answers, the man's replies)
        new[]
        {
            "Fancy a hovercraft? Ten kashes and she's yours to take out on the sea, as long as you like. Bring her back here when you're done.",
            "Un hovercraft, ça te tente ? Dix kashes et il est à toi sur la mer, aussi longtemps que tu veux. Ramène-le ici quand tu as fini.",
            "Lust auf ein Hovercraft? Zehn Kashes, und es gehört dir auf dem Meer, so lange du willst. Bring es hierher zurück, wenn du fertig bist.",
            "¿Te apetece un aerodeslizador? Diez kashes y es tuyo en el mar, todo el tiempo que quieras. Tráelo aquí cuando termines.",
            "Ti va un hovercraft? Dieci kashes ed è tuo sul mare, quanto vuoi. Riportalo qui quando hai finito.",
            "Apetece-te um hovercraft? Dez kashes e é teu no mar, o tempo que quiseres. Traz-mo de volta aqui quando acabares.",
        },
        new[]
        {
            "Hire one, 10 kashes",
            "En louer un, 10 kashes",
            "Eins mieten, 10 Kashes",
            "Alquilar uno, 10 kashes",
            "Noleggiarne uno, 10 kashes",
            "Alugar um, 10 kashes",
        },
        new[]
        {
            "No thanks",
            "Non merci",
            "Nein danke",
            "No, gracias",
            "No, grazie",
            "Não, obrigado",
        },
        new[]
        {
            "Hop in! She skims the water like a dream. Out over the sea you can reach the island across from the hacienda, or the old sea caves under the cliffs.",
            "Monte ! Il file sur l'eau comme un rêve. Par la mer tu peux rejoindre l'île en face de l'hacienda, ou les vieilles grottes marines sous les falaises.",
            "Steig ein! Es gleitet übers Wasser wie ein Traum. Übers Meer erreichst du die Insel gegenüber der Hacienda oder die alten Meeresgrotten unter den Klippen.",
            "¡Sube! Se desliza sobre el agua como un sueño. Por el mar puedes llegar a la isla frente a la hacienda, o a las viejas grutas marinas bajo los acantilados.",
            "Sali! Scivola sull'acqua che è un sogno. Per mare puoi raggiungere l'isola di fronte all'hacienda, o le vecchie grotte marine sotto le scogliere.",
            "Sobe! Desliza na água que é um sonho. Pelo mar chegas à ilha em frente à hacienda, ou às velhas grutas marinhas debaixo das falésias.",
        },
        new[]
        {
            "Ten kashes, I'm afraid. Come back when you have them.",
            "Dix kashes, j'en ai peur. Reviens quand tu les auras.",
            "Zehn Kashes, leider. Komm wieder, wenn du sie hast.",
            "Diez kashes, me temo. Vuelve cuando los tengas.",
            "Dieci kashes, temo. Torna quando li avrai.",
            "Dez kashes, receio. Volta quando os tiveres.",
        },
        new[]
        {
            "Any time! They'll be here.",
            "Quand tu veux ! Ils seront là.",
            "Jederzeit! Sie sind hier.",
            "¡Cuando quieras! Estarán aquí.",
            "Quando vuoi! Saranno qui.",
            "Quando quiseres! Estão aqui.",
        },
        new[]
        {
            "You've got one already! Have fun out there, and bring her back here when you're done.",
            "Tu en as déjà un ! Amuse-toi bien, et ramène-le ici quand tu as fini.",
            "Du hast doch schon eins! Viel Spaß da draußen, und bring es hierher zurück, wenn du fertig bist.",
            "¡Ya tienes uno! Diviértete, y tráelo aquí cuando termines.",
            "Ne hai già uno! Divertiti, e riportalo qui quando hai finito.",
            "Já tens um! Diverte-te, e traz-mo de volta aqui quando acabares.",
        },
        // (the question the two answers went with: short -- a long one paged before them. Unused since 2026-12-14: the hire and the buoy course
        // are asked together, the man's HydroLine.TrialChoose)
        new[]
        {
            "Ten kashes. What do you say?",
            "Dix kashes. Qu'en dis-tu ?",
            "Zehn Kashes. Was meinst du?",
            "Diez kashes. ¿Qué me dices?",
            "Dieci kashes. Che ne dici?",
            "Dez kashes. Que me dizes?",
        },
        new[]
        {
            "Oh, Twinsen, it's you. Let me guess, you want to ride me. What do you think I am, some sort of cow you can abuse for your own personal needs? I'm not interested.",
            "Oh, Twinsen, c'est toi. Laisse-moi deviner, tu veux monter sur mon dos. Tu me prends pour quoi, une vache que tu peux exploiter pour tes besoins personnels ? Ça ne m'intéresse pas.",
            "Oh, Twinsen, du bist es. Lass mich raten, du willst auf mir reiten. Was glaubst du, was ich bin, eine Kuh, die du für deine eigenen Zwecke ausnutzen kannst? Kein Interesse.",
            "Oh, Twinsen, eres tú. Déjame adivinar, quieres montarte en mí. ¿Qué te crees que soy, una vaca de la que puedes abusar para tus propias necesidades? No me interesa.",
            "Oh, Twinsen, sei tu. Fammi indovinare, vuoi salirmi in groppa. Per chi mi hai preso, una mucca da sfruttare per i tuoi comodi? Non mi interessa.",
            "Oh, Twinsen, és tu. Deixa-me adivinhar, queres montar-me. O que achas que eu sou, uma vaca de que podes abusar para as tuas necessidades? Não estou interessada.",
        },
        new[]
        {
            "The Dean's diploma! Then the track's open -- but I can't drop the flag yet. A racer's beached in the sand at the Temple bend. Tow him out with your car, then line up.",
            "Le diplôme du Doyen ! Alors le circuit est ouvert -- mais je ne peux pas encore donner le départ. Un pilote est ensablé au virage du Temple. Sors-le de là avec ta voiture, et ensuite mets-toi en place.",
            "Das Diplom des Dekans! Dann ist die Strecke offen -- aber ich kann die Flagge noch nicht senken. In der Tempelkurve steckt ein Fahrer im Sand fest. Schlepp ihn mit deinem Wagen raus, dann stell dich auf.",
            "¡El diploma del Decano! Entonces el circuito está abierto... pero aún no puedo dar la salida. Un piloto se ha quedado atascado en la arena en la curva del Templo. Sácalo con tu coche y luego colócate.",
            "Il diploma del Rettore! Allora la pista è aperta... ma non posso ancora dare il via. Un pilota è insabbiato alla curva del Tempio. Tiralo fuori con la tua macchina, poi mettiti in griglia.",
            "O diploma do Reitor! Então a pista está aberta... mas ainda não posso dar a partida. Um piloto ficou atolado na areia na curva do Templo. Reboca-o com o teu carro e depois alinha.",
        },
        new[]
        {
            "The Temple bend's clear -- nicely towed, Twinsen. Line up whenever you're ready.",
            "Le virage du Temple est dégagé -- joli remorquage, Twinsen. Mets-toi en place quand tu veux.",
            "Die Tempelkurve ist frei -- gut abgeschleppt, Twinsen. Stell dich auf, wann immer du bereit bist.",
            "La curva del Templo está despejada... buen remolque, Twinsen. Colócate cuando quieras.",
            "La curva del Tempio è libera... bel traino, Twinsen. Mettiti in griglia quando vuoi.",
            "A curva do Templo está livre... belo reboque, Twinsen. Alinha quando quiseres.",
        },
        // (Zoe and the sand filters' spanner -- RaceTrackStory.SpannerChain: she needs one, she has the filters safe, she fits them)
        new[]
        {
            "Sure, Twinsen, I can fit the sand filters, but I need a special spanner that I don't have. Leave the filters with me -- and try Citadel Cycles back home: they've every tool going.",
            "Bien sûr, Twinsen, je peux poser les filtres à sable, mais il me faut une clé spéciale que je n'ai pas. Laisse-moi les filtres -- et essaie Citadel Cycles, chez nous : ils ont tous les outils.",
            "Klar, Twinsen, ich kann die Sandfilter einbauen, aber ich brauche einen Spezialschlüssel, den ich nicht habe. Lass die Filter bei mir -- und versuch's bei Citadel Cycles daheim: Die haben jedes Werkzeug.",
            "Claro, Twinsen, puedo montar los filtros de arena, pero necesito una llave especial que no tengo. Déjame los filtros... y prueba en Citadel Cycles, en casa: tienen todas las herramientas.",
            "Certo, Twinsen, posso montare i filtri per la sabbia, ma mi serve una chiave speciale che non ho. Lasciami i filtri... e prova da Citadel Cycles, a casa: hanno ogni attrezzo.",
            "Claro, Twinsen, posso montar os filtros de areia, mas preciso de uma chave especial que não tenho. Deixa-me os filtros... e experimenta a Citadel Cycles, lá em casa: têm todas as ferramentas.",
        },
        new[]
        {
            "Your filters are safe with me. All I need is that special spanner.",
            "Tes filtres sont en sécurité avec moi. Il ne me manque que cette clé spéciale.",
            "Deine Filter sind bei mir sicher. Mir fehlt nur dieser Spezialschlüssel.",
            "Tus filtros están a salvo conmigo. Solo me falta esa llave especial.",
            "I tuoi filtri sono al sicuro con me. Mi serve solo quella chiave speciale.",
            "Os teus filtros estão seguros comigo. Só me falta aquela chave especial.",
        },
        new[]
        {
            "That's the spanner! A turn here, a turn there... There: the sand filters are on. No more sand in your engine, love.",
            "C'est bien la clé ! Un tour ici, un tour là... Voilà : les filtres à sable sont posés. Plus de sable dans ton moteur, mon chéri.",
            "Das ist der Schlüssel! Eine Drehung hier, eine Drehung da... So: Die Sandfilter sind drin. Kein Sand mehr in deinem Motor, Liebling.",
            "¡Esa es la llave! Una vuelta aquí, otra allá... Listo: los filtros de arena están puestos. Se acabó la arena en tu motor, cariño.",
            "È proprio la chiave! Un giro qui, un giro là... Ecco: i filtri per la sabbia sono montati. Niente più sabbia nel tuo motore, tesoro.",
            "É essa a chave! Uma volta aqui, outra ali... Pronto: os filtros de areia estão montados. Acabou-se a areia no teu motor, querido.",
        },
        // (the Desert's own racer in the garage tent, asked after a helmet)
        new[]
        {
            "A helmet? Every racer on this island still talks about Kash's. The old fellow who hires out the hydrogliders on the beach saw him race -- ask him.",
            "Un casque ? Tous les pilotes de cette île parlent encore de celui de Kash. Le vieux qui loue les hydroglisseurs sur la plage l'a vu courir -- demande-lui.",
            "Ein Helm? Jeder Rennfahrer auf dieser Insel redet noch immer von Kashs Helm. Der Alte, der am Strand die Gleitboote verleiht, hat ihn noch fahren sehen -- frag ihn.",
            "¿Un casco? Todos los pilotos de esta isla siguen hablando del de Kash. El viejo que alquila los hidrodeslizadores en la playa lo vio correr... pregúntale a él.",
            "Un casco? Tutti i piloti di quest'isola parlano ancora di quello di Kash. Il vecchio che noleggia gli idroscivolanti sulla spiaggia l'ha visto correre... chiedi a lui.",
            "Um capacete? Todos os pilotos desta ilha ainda falam do do Kash. O velhote que aluga os hidrodeslizadores na praia viu-o correr -- pergunta-lhe.",
        },
        // (Baldino at his house, asked after a helmet)
        new[]
        {
            "Helmets aren't my line, Twinsen -- I make rockets! But the old hydroglider man on the beach talks of nothing but the great racers of the past.",
            "Les casques, ce n'est pas mon rayon, Twinsen -- moi, je fais des fusées ! Mais le vieux des hydroglisseurs, sur la plage, ne parle que des grands pilotes d'autrefois.",
            "Helme sind nicht mein Fach, Twinsen -- ich baue Raketen! Aber der alte Gleitboot-Verleiher am Strand redet von nichts anderem als den großen Rennfahrern von früher.",
            "Los cascos no son lo mío, Twinsen... ¡yo hago cohetes! Pero el viejo de los hidrodeslizadores de la playa no habla más que de los grandes pilotos de antaño.",
            "I caschi non sono il mio campo, Twinsen... io costruisco razzi! Ma il vecchio degli idroscivolanti sulla spiaggia non parla d'altro che dei grandi piloti di un tempo.",
            "Capacetes não são comigo, Twinsen -- eu faço foguetões! Mas o velhote dos hidrodeslizadores, na praia, não fala de outra coisa senão dos grandes pilotos de antigamente.",
        },
        // (the hydroglider man: the legend of Kash -- told once Kash's record round his buoys is beaten, RaceTrackStory.Hovercraft's trial)
        new[]
        {
            "There was only ever one racing helmet worth wearing: Kash's, the greatest racer Twinsun ever had. When he died they laid him to rest in a cave facing the sea, his helmet on his tomb for the next racer worthy of it.",
            "Il n'y a jamais eu qu'un seul casque de course qui vaille la peine : celui de Kash, le plus grand pilote que Twinsun ait jamais eu. À sa mort, on l'a déposé dans une grotte face à la mer, son casque sur sa tombe, pour le prochain pilote qui en serait digne.",
            "Es gab nur einen Rennhelm, der es wert war: Kashs, der größte Rennfahrer, den Twinsun je hatte. Als er starb, hat man ihn in einer Grotte mit Blick aufs Meer zur Ruhe gebettet, seinen Helm auf seinem Grab, für den nächsten Rennfahrer, der ihn verdient.",
            "Solo hubo un casco de carreras que valiera la pena: el de Kash, el mejor piloto que ha tenido Twinsun. Cuando murió lo enterraron en una cueva frente al mar, con su casco sobre la tumba, para el próximo piloto que lo merezca.",
            "C'è stato un solo casco da corsa che valesse la pena: quello di Kash, il più grande pilota che Twinsun abbia mai avuto. Quando morì lo deposero in una grotta di fronte al mare, col suo casco sulla tomba, per il prossimo pilota che ne fosse degno.",
            "Só houve um capacete de corrida que valesse a pena: o do Kash, o maior piloto que Twinsun alguma vez teve. Quando morreu, deixaram-no numa gruta virada para o mar, com o capacete em cima do túmulo, para o próximo piloto que o merecesse.",
        },
    };

    // Moya the turtle, called by her bell (scene 55, by the small oasis; 203, across the harbour): she no longer carries Twinsen -- he has
    // the hovercraft -- so come to the shore she tells him so from the water and turns round and swims off, never surfacing to be ridden
    // (her track: label 7 the shore, 8-13 surfacing, 24 on the way back; comportement_2 takes her home and hides her for the next ring).
    // The user, 2026-11-23: "Let's change Moya the turtles lines on Desert Island when Twinsen summons her with a bell to 'Oh, Twinsen,
    // it's you, let me guess, you want to ride me, what do you think I am, some sort of cow you can abuse for your own personal needs. I'm
    // not interested.' - After this Moya should then turn around and swim off. Moya is no longer needed for the story as we now have the
    // hydroglyder"
    // The sea cave of Kash's tomb (scene 113): the game's own check over its spike pit (zone 10) froze Twinsen and turned him round unless he
    // hovered there going forwards -- stopped or backwards on the hoverboard he was frozen again every pass of his script, the board set
    // down on the spikes, and their blows kept him there till he died (the user, 2026-11-23: "Twinsen gets softlocked in the cave of the
    // tomb if he attemps to use the hoverboard backwards over the spikes"). On the hoverboard any way he goes is his own; off it, the
    // game's check as it was.
    private static readonly System.Text.RegularExpressions.Regex SpikeCheck = new(@"if \(4 != comportement_hero\(\) \|\| 1 != anim\(\)\)");
    // Thrown back by the spikes on foot the first time, Twinsen says what it would take: they can't be jumped, and nobody on the road to the
    // helmet said so (the full playthrough, 2026-12-24). The way of putting it is Baldino's own of his Hoverboard, "it glides you along
    // just above the ground", which he told him of on the island.
    private const int SpikesTold = 62;
    private static readonly string[][] SpikeLines =
    {
        new[]
        {
            "Too far to jump, and nothing but spikes to land on. I'd need something that glides along just above the ground.",
            "Trop loin pour sauter, et rien que des piques pour atterrir. Il me faudrait quelque chose qui glisse juste au-dessus du sol.",
            "Zu weit zum Springen, und nichts als Stacheln zum Landen. Ich bräuchte etwas, das knapp über dem Boden gleitet.",
            "Demasiado lejos para saltar, y solo hay pinchos donde caer. Necesitaría algo que se deslice justo por encima del suelo.",
            "Troppo lontano per saltare, e solo spuntoni su cui atterrare. Mi servirebbe qualcosa che scivoli appena sopra il suolo.",
            "Longe de mais para saltar, e só há espigões onde cair. Precisava de alguma coisa que deslizasse mesmo rente ao chão.",
        },
    };
    private static readonly System.Text.RegularExpressions.Regex SpikesThrow = new(@"set_track\(label_10\);");
    private static void SeaCaveHover(IslandBeatsA b)
    {
        if (!b.Store.SceneExists(SeaCave)) return;
        var spikes = GroupB.AddLines(b.GameDirectory, DesertTexts, SpikeLines, b.Log, "Kash's cave's spikes' (the Desert)");
        b.Edit(SeaCave, "the sea cave's spike pit: on the hoverboard Twinsen goes any way he likes over it (backwards and stopped were frozen for good)", _ => scripts =>
        {
            var life = scripts.GetText(0, ScriptKind.Life);
            if (!SpikeCheck.IsMatch(life)) { b.Log.Add($"the sea cave's spike pit left as it was: Twinsen's check over it (scene {SeaCave}) isn't the game's"); return; }
            life = SpikeCheck.Replace(life, "if (4 != comportement_hero())", 1);
            // (and come in at the wheel of the hovercraft -- the cave driven into, SeaCaveRamp: the game's own arrival, made for the raft, gave
            // him his walk back as he came, and that took him out of it over the water, where he drowned)
            if (ArrivalWalk.IsMatch(life))
            {
                // (label 12 is where the throw back ends too: his word on the spikes there, once a visit)
                var told = SpikesThrow.IsMatch(life);
                life = ArrivalWalk.Replace(life, "swif (12 == l_track())\n    {\n        if (12 != comportement_hero())\n        {\n            set_dir(MOVE_MANUAL);\n        }\n" +
                    (told ? $"        if (1 == var_cube({SpikesTold}))\n        {{\n            set_var_cube({SpikesTold}, 2);\n            message({spikes});\n        }}\n" : "") + "    }", 1);
                if (told) life = SpikesThrow.Replace(life, $"set_track(label_10);\n                if (0 == var_cube({SpikesTold}))\n                {{\n                    set_var_cube({SpikesTold}, 1);\n                }}", 1);
                else b.Log.Add($"the sea cave's spikes unspoken of: no throw back (label 10) in Twinsen's script (scene {SeaCave})");
            }
            else b.Log.Add($"the sea cave's arrival left as it was: Twinsen's walk given back as he comes in (scene {SeaCave}) isn't the game's");
            scripts.SetText(0, ScriptKind.Life, life);
        });
    }
    private static readonly System.Text.RegularExpressions.Regex ArrivalWalk = new(@"swif \(12 == l_track\(\)\)\s*\{\s*set_dir\(MOVE_MANUAL\);\s*\}");

    private const int MoyaEntity = 149;
    private static readonly int[] MoyaBellScenes = { 55, 203 };
    // (and the harbour's bell, scene 64 -- the user, 2026-11-23: "The turtle appears in two places, once by the harbour and once the other
    // side of the village near where dinofly lands": there her track comes in to label 3, surfaces (4-8) and waits (9) for her old word;
    // 15-19 turn her round and swim her back, comportement_5 hiding her for the next ring)
    private const int MoyaHarbour = 64;
    // (the game's "Oh, hi Twinsen ! If you want to take a little sea trip, jump on my back!!", text 39 of the Desert's)
    private const string MoyaOldWord = "message(39);";
    private static readonly System.Text.RegularExpressions.Regex MoyaArrivesAtHarbour = new(
        @"swif \(3 == l_track\(\)\)\s*\{\s*set_var_cube\(3, 0\);\s*flow_obj\(\d+, 51\);\s*\}");
    private static readonly System.Text.RegularExpressions.Regex MoyaArrives = new(
        @"if \(7 == l_track\(\)\)\s*\{\s*set_track\(label_8\);\s*flow_obj\(\d+, 51\);\s*set_comportement\(comportement_1\);\s*\}");
    private static void MoyaRefuses(IslandBeatsA b, int line)
    {
        if (b.Store.SceneExists(MoyaHarbour))
            b.Edit(MoyaHarbour, "Moya, called by the harbour's bell: not interested -- she turns round and swims off", model =>
            {
                var moya = model.Actors.FindIndex(a => a.Entity == MoyaEntity);
                if (moya < 0) { b.Log.Add($"Moya left as she was in scene {MoyaHarbour}: no turtle (entity {MoyaEntity})"); return _ => { }; }
                return scripts =>
                {
                    var life = scripts.GetText(moya, ScriptKind.Life);
                    if (!MoyaArrivesAtHarbour.IsMatch(life)) { b.Log.Add($"Moya left as she was in scene {MoyaHarbour}: her arrival by the bell isn't the game's"); return; }
                    // (and her old word wherever else she'd say it -- spoken to from the shore: "jump on my back!!" -- hers now)
                    life = life.Replace(MoyaOldWord, $"message({line});");
                    scripts.SetText(moya, ScriptKind.Life, MoyaArrivesAtHarbour.Replace(life, $@"swif (3 == l_track())
    {{
        message({line});
        set_var_cube(0, 0);
        set_track(label_15);
        set_comportement(comportement_5);
    }}", 1));
                };
            });
        foreach (var scene in MoyaBellScenes)
        {
            if (!b.Store.SceneExists(scene)) continue;
            b.Edit(scene, "Moya, called by her bell: not interested -- she turns round and swims off", model =>
            {
                var moya = model.Actors.FindIndex(a => a.Entity == MoyaEntity);
                if (moya < 0) { b.Log.Add($"Moya left as she was in scene {scene}: no turtle (entity {MoyaEntity})"); return _ => { }; }
                return scripts =>
                {
                    var life = scripts.GetText(moya, ScriptKind.Life);
                    if (!MoyaArrives.IsMatch(life)) { b.Log.Add($"Moya left as she was in scene {scene}: her arrival at the shore isn't the game's"); return; }
                    life = life.Replace(MoyaOldWord, $"message({line});");
                    scripts.SetText(moya, ScriptKind.Life, MoyaArrives.Replace(life, $@"if (7 == l_track())
    {{
        message({line});
        set_var_cube(1, 1);
        set_var_cube(6, 0);
        set_track(label_24);
        set_comportement(comportement_2);
    }}", 1));
                };
            });
        }
    }

    // The exam pages' item and their arrows (PagesSlot): the slot's texts and model, and an arrow at each page's place (island cells; null:
    // none). Returns each page's arrow, -1 where it has none. A second pass over the same files finds the texts there already and only
    // places the arrows again.
    private static int[] PagesInstall(string gameDirectory, SceneStore store, (double X, double Z, double Y)?[] places, List<string> log)
    {
        var textPath = Path.Combine(gameDirectory, "TEXT.HQR");
        var text = HqrArchive.Open(textPath);
        var languages = Lba2TextBank.Languages(textPath);
        var labelWords = System.Text.Encoding.Latin1.GetString(Dos.GetBytes(PageArrowLabel[0]));
        var label = Lba2TextBank.Load(text, 0, HolomapTexts).Texts.FirstOrDefault(t => t.Value == labelWords)?.Id ?? -1;
        if (label < 0)
        {
            label = NextId(text, languages, HolomapTexts);
            var hqr = File.ReadAllBytes(textPath);
            for (var lang = 0; lang < languages; lang++)
            {
                var words = lang < PageArrowLabel.Length ? lang : 0;
                var bank = Lba2TextBank.Load(text, lang, HolomapTexts);
                bank.Texts.Add(new Lba2TextBank.Text { Id = label, Attribute = LabelAttribute, Bytes = Dos.GetBytes(PageArrowLabel[words]) });
                // (the slot's found message, name and description: each of the game's moved to an id nothing asks for, keeping its place --
                // and so its voice, and every later text's -- and the pages' at the end, unvoiced)
                var item = new[] { PagesSlot, 100 + PagesSlot, 200 + PagesSlot };
                for (var k = 0; k < item.Length; k++)
                {
                    var own = bank.Find(item[k]);
                    var attribute = own?.Attribute ?? Lba2TextBank.NormalAttribute;
                    if (own is not null) own.Id = Retired + item[k];
                    bank.Texts.Add(new Lba2TextBank.Text { Id = item[k], Attribute = attribute, Bytes = Dos.GetBytes(PagesItemTexts[words][k]) });
                }
                hqr = bank.WriteInto(hqr);
            }
            File.WriteAllBytes(textPath, hqr);
            log.Add($"the exam pages: item {PagesSlot}'s texts (file {HolomapTexts}: {PagesSlot}, {100 + PagesSlot}, {200 + PagesSlot}) and the arrows' label ({label}), in all {languages} languages");
        }
        var objfix = Path.Combine(gameDirectory, "OBJFIX.HQR");
        // (unless 38 is the racing licence's card already: its install kept the note's scroll here first -- LicenceCard)
        var note = HqrArchive.Open(objfix).Read(PagesModelLike);
        if (!note.AsSpan().SequenceEqual(LicenceCard.Bytes(gameDirectory))) HqrWriter.ReplaceInFile(objfix, PagesSlot, note);
        log.Add($"the exam pages: OBJFIX.HQR entry {PagesSlot} (the pyramid key's) is entry {PagesModelLike}'s scroll of paper");

        var arrows = Enumerable.Repeat(-1, places.Length).ToArray();
        var free = Enumerable.Range(FirstFreeArrow, LastArrow - FirstFreeArrow + 1).Where(p => p != StartArrow && p != TownArrow && !store.SceneExists(p)).ToList();
        var holoPath = Path.Combine(gameDirectory, RaceTrackHolomap.File);
        var table = HqrArchive.Open(holoPath).Read(12);
        var desert = (50 + SchoolOutside) * ArrowRecordSize;
        for (var k = 0; k < places.Length; k++)
        {
            if (places[k] is not { } at) continue;
            if (k >= free.Count) { log.Add($"the exam pages: no holomap position left for page {k + 1}'s arrow"); continue; }
            var record = (50 + free[k]) * ArrowRecordSize;
            if (table.Length < record + ArrowRecordSize) { log.Add("the exam pages: the holomap's arrow table is shorter than the game's own -- no arrows"); break; }
            void Put(int field, int value) => System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(table.AsSpan(record + field * 4), value);
            Put(0, (int)Math.Round(at.X * 512)); Put(1, (int)Math.Round(at.Y)); Put(2, (int)Math.Round(at.Z * 512));
            for (var f = 3; f < 6; f++) Put(f, System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(table.AsSpan(desert + f * 4)));
            Put(6, label);
            table[record + 28] = 0xFF;                                  // no inventory object
            table[record + 29] = 0;                                     // off until a script puts it on
            table[record + 30] = 0;                                     // planet Twinsun
            table[record + 31] = (byte)RaceTrackIsland.Desert.IslandByte;
            arrows[k] = free[k];
        }
        File.WriteAllBytes(holoPath, HqrWriter.ReplaceEntry(File.ReadAllBytes(holoPath), 12, HqrWriter.StoredEntry(table)));
        log.Add($"the exam pages' holomap arrows: {string.Join(", ", arrows.Select((a, k) => $"page {k + 1} {a}"))}");
        return arrows;
    }

    private static List<string> ApplyDesert(string gameDirectory, RaceTrackReport report, RaceTrackScenes.Result scenes)
    {
        var log = new List<string>();
        if (report.StartLine.Count == 0 || scenes.StartScene < 0) { log.Add("the Desert: no story, its track has no start line"); return log; }
        var first = AddIslandTexts(gameDirectory, RaceTrackIsland.Desert.IslandByte, DesertLines, log, "the Desert");
        if (first < 0) return log;
        int Say(DesertLine line) => first + (int)line;
        var b = new IslandBeatsA(gameDirectory, RaceTrackIsland.Desert, log);
        // (Dottie's coffee flask hunt's Desert lines, before the scenes whose people say them -- RaceTrackStory.CoffeeHunt.cs)
        CoffeeHuntDesertLines(b);
        // (the School of Magic's hearts gone -- the game's: taken only while Twinsen is hurt, so at full health they stood there like scenery,
        // the user, 2026-12-01: "they appear to just be scenery objects and uncollectable. Let's just remove them" -- whichever school the
        // build has, the 1996 demo's or the game's: every actor of its two rooms whose touch heals him)
        foreach (var school in new[] { 27, 28 })
            if (b.Store.SceneExists(school))
                b.Edit(school, "the School of Magic's hearts gone", _ => scripts =>
                {
                    var gone = 0;
                    for (var a = 1; a < scripts.ActorCount; a++)
                    {
                        var life = scripts.GetText(a, ScriptKind.Life);
                        if (!life.Contains("add_life_point_obj(0,", StringComparison.Ordinal)) continue;
                        scripts.SetText(a, ScriptKind.Life, Loose(life, "void comportement_0()\n{", "void comportement_0()\n{\n    if (0 <= chapter())\n    {\n        suicide();\n    }\n    else"));
                        gone++;
                    }
                    log.Add($"scene {school}: {gone} heart(s) gone");
                });
        // (the hair dryer for Baldino's rheostat, the Hoverboard his: the salesman in the village, Baldino at the tent and at home --
        // RaceTrackStory.HairDryer)
        var dryerFirst = GroupB.AddLines(gameDirectory, DesertTexts, DryerDesertLines, log, "the hair dryer's (the Desert)");
        var dryer = BaldinoDryer(dryerFirst);
        HairDryerDesert(b, dryerFirst);
        // (the racer stuck in the sand at the Temple bend, towed out: RaceTrackStory.Tow.cs -- placed with the eggs, below, once the lap's known)
        var towFirst = GroupB.AddLines(gameDirectory, DesertTexts, TowLines, log, "the tow's (the Desert)");
        // (what he calls to Twinsen at the wheel said over his head, the game going on, or the engine leaves it out as the car goes by: the
        // full playthrough, 2026-12-24)
        foreach (var called in new[] { TowLine.Hooked, TowLine.CallOut })
            GroupB.MarkSay(gameDirectory, DesertTexts, towFirst + (int)called, log, $"the tow's {called}");
        // (Zoe's word as she gives Twinsen the black car's case file, after the race: RaceTrackStory.CaseFile.cs)
        var caseFirst = GroupB.AddLines(gameDirectory, DesertTexts, CaseLines, log, "the case file's (the Desert)");
        // (the Temple of Bú remodelled: the Cup's departure lounge, its skeletons -- RaceTrackStory.TempleRemodel, after its drive's edits)
        var templeFirst = GroupB.AddLines(gameDirectory, DesertTexts, TempleLines, log, "the Temple of Bú's remodel's (the Desert)");
        // (the warden's shout at a passing car said over his head, the game going on: RaceTrackStory.TempleRemodel)
        GroupB.MarkSay(gameDirectory, DesertTexts, templeFirst + (int)TempleLine.WardenShout, log, "the Temple of Bú's warden's shout");
        // (won, Baldino takes him to the Esmers' hangar: the freighter to the moon -- RaceTrackStory.Hangar.cs)
        // (and the Temple of Bu's gate on the way: the racing licence, the car driven there -- RaceTrackStory.Licence.cs)
        TempleGate(b, report, scenes.StartScene, Say);
        TempleDrive(b);
        TempleRemodel(b, templeFirst);
        // (the cave on the islet across from the Hacienda shut by a rock fall since 11-17; now the coffee flask hunt's: its rubble's note, Dottie's
        // red wedge, the rocks rolled aside and the way into her caves -- RaceTrackStory.DottieIslet, the caves DottieCave.DottieCaves)
        DottieIslet(b);
        // (Moya at her bells: she won't carry him -- MoyaRefuses)
        MoyaRefuses(b, Say(DesertLine.MoyaNotACow));
        // (the sea cave's spike pit: the hoverboard free over it -- SeaCaveHover)
        SeaCaveHover(b);
        Hangar(b, HangarScene, 4, MoonStart, new HangarLines(Say(DesertLine.HangarOffer), Say(DesertLine.HangarYes), Say(DesertLine.HangarNo),
            Say(DesertLine.HangarBoard), Say(DesertLine.HangarLater), Say(DesertLine.HangarLift), Say(DesertLine.HangarClosed)));
        // (Zoe as companion's hints on the Desert: the Dean, his pages, the sand filters, the helmet, the race -- RaceTrackStory.Companion.cs)
        CompanionTalks[RaceTrackIsland.Desert.IleFile] = $@"            if (2 > var_game({QPages}) && 7 != var_game({PagesFoundVar}))
            {{
                message({Say(DesertLine.ZoeHintDean)});
            }}
            else if ({PagesDiploma} > var_game({QPages}) && 7 != var_game({PagesFoundVar}))
            {{
                message({Say(DesertLine.ZoeHintPages)});
            }}
            else if ({PagesDiploma} > var_game({QPages}))
            {{
                message({Say(DesertLine.ZoeHintDean)});
            }}
            else if ({FiltersGiven} == var_game({QFilters}))
            {{
                message({Say(DesertLine.ZoeWaitSpanner)});
            }}
            else if ({FiltersFitted} > var_game({QFilters}))
            {{
                message({Say(DesertLine.ZoeHintFilters)});
            }}
            else if ({Citadel.CitadelOveralls.GearBoth} > var_game({Citadel.CitadelOveralls.GlovesSlot}))
            {{
                message({Say(DesertLine.ZoeHintHelmet)});
            }}
            else
            {{
                message({Say(DesertLine.ZoeHintRace)});
            }}";
        const string desert = "4 > chapter()";

        // the radio, on every outside scene: arriving from Citadel Island (the game still at chapter 2, the town circuit's) is chapter 3.
        // (And the game's variable 62 back to 0, its arrow to Ker'aooc's house cleared: on Citadel the game's people sent Twinsen to the
        // healing wizard for the Dino-Fly -- the pharmacist's customer, the umbrella's owner, Mr. Paul's missus -- setting it to 1, and at
        // 1 the people of Port-Ludo's plaza (scene 60) talk of nothing else. The sweep of 2026-11-05.)
        foreach (var scene in b.OutsideScenes.ToList())
            b.Edit(scene, scene == scenes.StartScene ? "the radio rings in chapter 3: Baldino's call" : "the radio rings in chapter 3: Baldino's call; after a win out of the car here, the after-race lines and the rocket",
                model => IslandBeatsA.Add(model, RaceTrackScenes.InvisibleHelper(IslandFile.CubeSize / 2, 0, IslandFile.CubeSize / 2, 4),
                RadioController(3, Say(DesertLine.Ringing), new[] { Say(DesertLine.BaldinoRadio) }, $"    if (2 == chapter())\n    {{\n        inc_chapter();\n        if (1 == var_game({CuredDinoFly}))\n        {{\n            set_var_game({CuredDinoFly}, 0);\n            clr_holo_pos({KeraoocArrow});\n        }}\n    }}\n",
                    // (out of the car after a win away from the start scene: the same lines, said without their speakers' voices)
                    scene == scenes.StartScene ? "" : $@"    if ({PagesWon} == var_game({QPages}) && {Driving} != comportement_hero())
    {{
        set_var_game({QPages}, {PagesDone});
        message({Say(DesertLine.FlickWon)});
        message({Say(DesertLine.FlickLicence)});
        found_object({LicenceSlot});
        set_var_game({LicenceSlot}, 1);
        if (0 == var_game({Translator}))
        {{
            found_object({Translator});
            set_var_game({Translator}, 1);
            set_used_inventory({Translator});
        }}
        message({Say(DesertLine.RacerNext)});
        message({Say(DesertLine.MoyaOil)});
        {Clue(ClueOil)}
        message_zoe({Say(DesertLine.ZoeOil)});
{CaseHandover(caseFirst)}        message({Say(DesertLine.BaldinoRocket)});
{BuAfterRace(Say)}        if (4 > chapter())
        {{
            inc_chapter();
        }}
    }}
")));

        // Flick at her plinth: the track shut (Q_PAGES 1), still shut, open
        // (and first, Citadel Island's winner's trophy: she sees it, he's in the race of Twinsun's best)
        MarshalA(b, report, desert, FlickEggs(Say) + $@"            if (0 == var_game({TrophyShown}) && {ErrandTrophy} == var_game({ErrandSlot}))
            {{
                message({Say(DesertLine.FlickTrophy)});
                set_var_game({TrophyShown}, 1);
            }}
            if (0 == var_game({QPages}))
            {{
                message({Say(DesertLine.FlickShut)});
                set_var_game({QPages}, 1);
            }}
            else if (6 > var_game({QPages}))
            {{
                message({Say(DesertLine.FlickPages)});
            }}
            else if ({PagesWon} > var_game({QPages}) && {Citadel.CitadelOveralls.GearBoth} <= var_game({Citadel.CitadelOveralls.GlovesSlot}))
            {{
                {FlickOpenLine(Say)}
            }}
            if ({Citadel.CitadelOveralls.GearBoth} > var_game({Citadel.CitadelOveralls.GlovesSlot}))
            {{
                message({Say(DesertLine.FlickHelmet)});
                set_var_game({HelmetTold}, 1);
            }}", "Flick",
            // (and the trophy seen as Twinsen comes up to her, in his car or on foot: talked to, she only answers him on foot, and driving up to
            // the line her gate turned him back with "show me your trophy" and nothing more -- the user, 2026-11-17, "Flick on the start line
            // on Desert island says to show her our winners trophy but doesn't seem to react to it")
            $@"    if (0 == var_game({TrophyShown}) && {ErrandTrophy} == var_game({ErrandSlot}) && {TrophySeen} > distance(0))
    {{
        message({Say(DesertLine.FlickTrophy)});
        set_var_game({TrophyShown}, 1);
    }}
");

        // the hovercraft hire on the beach (RaceTrackStory.Hovercraft)
        // (and his buoy course, the hydroglider's time trial for the record that tells of Kash's helmet: HydroCourse, the man's own lines)
        var hydroFirst = GroupB.AddLines(gameDirectory, DesertTexts, HydroLines, log, "the hydroglider trial's (the Desert)");
        HovercraftHire(b, Say, hydroFirst, desert);

        // the three pages' places on the road, at 30, 55 and 80 % of the lap (each found driving over it or walking to it, in lap order),
        // and the pages as Twinsen carries them: the item and the arrows (PagesInstall)
        var pages = new[] { (0.30, DesertLine.Page1), (0.55, DesertLine.Page2), (0.80, DesertLine.Page3) };
        var pagePlaces = pages.Select(p => OnLap(report, p.Item1)).ToArray();
        var pageArrows = PagesInstall(gameDirectory, b.Store, pagePlaces, log);
        var arrowsOn = string.Concat(pageArrows.Select((a, k) => (a, k)).Where(x => x.a >= 0).Select(x => $"\n                if ({PageNotFound(x.k)})\n                {{\n                    set_holo_pos({x.a});\n                }}"));

        // the Dean in the School of Magic: a copy of the game's own talks (the game's is out of sight on the Desert's chapters). The hall is
        // the 1996 demo's when the build put it in (Demo96Rooms): its Dean, another actor there, is the one copied -- the actor at the
        // Dean's place, as the scene now has it.
        var deanActor = b.Store.SceneExists(DeanScene) && b.Store.Load(DeanScene).Actors.FindIndex(a => a.X == DeanAt.X && a.Z == DeanAt.Z) is >= 0 and var found ? found : DeanActor;
        if (Copy(b.Store, DeanScene, deanActor) is { } dean)
        {
            b.Hide(DeanScene, deanActor, desert, "Dean");
            b.Edit(DeanScene, "the Dean: the three pages (Q_PAGES 2), the Wizard's Diploma (item 30, Q_PAGES 6)", model => IslandBeatsA.Add(model, dean, Talker(desert, DeanEggs(Say) + $@"            if (5 == var_game({QPages}) || (2 > var_game({QPages}) && 7 == var_game({PagesFoundVar})))
            {{
                message({Say(DesertLine.DeanAll)});
                set_var_game({PagesSlot}, 0);
                found_object({Diploma});
                set_var_game({Diploma}, 1);
                set_var_game({QPages}, 6);
                if ({MagicDiploma} > magic_level())
                {{
                    set_magic_level({MagicDiploma});
                }}
            }}
            else if (2 > var_game({QPages}))
            {{
                message({Say(DesertLine.DeanShut)});
                message_zoe({Say(DesertLine.ZoePages)});
                set_var_game({QPages}, 2);{arrowsOn}
                {PagesBeforeDean()}
            }}
            else if (5 > var_game({QPages}))
            {{
                message({Say(DesertLine.DeanShut)});
                message_zoe({Say(DesertLine.ZoeWhere)});
            }}
            else
            {{
                message({Say(DesertLine.DeanAll)});
            }}")));
        }
        else log.Add($"the Dean left out: no actor {deanActor} in scene {DeanScene}");

        // The School hall's welcome the first time Twinsen comes in (the walkthrough's). The 1996 demo's greeter (actor 10 of the hall) said it
        // only once the switch at the far wall (actor 7: the chest Twinsen opens with Action in zone 5, facing it) had been worked, and in
        // the same breath opened the gate (actor 8) up to the Dean's floor and set the game's variable 61 to 1 (which unlocks the entrance
        // hall's upper door too) -- the welcome waited for the chest, not for Twinsen coming in (the sweep of 2026-11-05, ch03
        // 08_school_hall). Now it is said 0.7 s after coming in while 61 is 0, and that first visit is done there (61 = 1: the gate and the
        // greeter gone on the next one, the upper door open, as the demo has them after the chest), with the game's variable 62 at 3 (the
        // Dino-Fly's errand: the School found, which the greeting set too); the chest still opens the gate this time.
        b.Edit(DeanScene, "the School's hall: the welcome as Twinsen first comes in, the hall's switch still opening the gate to the Dean", _ => scripts =>
        {
            var greeter = Enumerable.Range(0, scripts.ActorCount).Where(a =>
            {
                try { var t = scripts.GetText(a, ScriptKind.Life); return t.Contains("l_track_obj(7)") && t.Contains("message(11);"); }
                catch (InvalidOperationException) { return false; }
            }).ToList();
            if (greeter.Count != 1) throw new NotTheGames($"the demo's greeter: {greeter.Count} actors say the welcome when the switch is worked");
            var life = scripts.GetText(greeter[0], ScriptKind.Life);
            life = Loose(life, @"if (100 == l_track_obj(7))
        {
            set_track(label_0);
            set_comportement(comportement_1);
        }", @"set_track(label_0);
        set_comportement(comportement_1);");
            life = Loose(life, @"if (1 == l_track())
    {
        if (3 > var_game(62))
        {
            set_var_game(62, 3);
        }
        set_var_game(61, 1);
        set_track_obj(8, label_0);
        message(11);
        suicide();
    }", $@"if (1 == l_track())
    {{
        if (3 > var_game(62))
        {{
            set_var_game(62, 3);
        }}
        set_var_game(61, 1);
        message({Say(DesertLine.HallWelcome)});
        set_comportement(comportement_2);
    }}
}}

void comportement_2()
{{
    if (100 == l_track_obj(7))
    {{
        set_track_obj(8, label_0);
        suicide();
    }}");
            scripts.SetText(greeter[0], ScriptKind.Life, life);
        });

        // The game's people of the School and the town, put right (the sweep of 2026-11-05): in the School's hall, the 1996 demo's greeting
        // on Twinsen's first visit (its text 11, which the game's Desert file hasn't: the story's welcome) and Twinsen's third "hello" (102,
        // none either: the game's 100), and the student's "he's in a terrible mood about his exam papers" (69) no longer once the diploma is
        // given (the game's variable 61 stays at 1 after the first visit); in Ker'aooc's house, the umbrella shown to his assistant is not
        // hers (IslandRetell's 286) and stays with Twinsen; in the Pearl of Incandescence's cave, Twinsen's second look round is the game's
        // 337 (it said 327, which is no text: the game's own slip).
        b.Edit(DeanScene, "the School's hall: the demo's greeting and Twinsen's hello in the game's texts, the student quiet about the exam papers once the diploma is given", _ => scripts =>
        {
            for (var a = 0; a < scripts.ActorCount; a++)
            {
                string life;
                try { life = scripts.GetText(a, ScriptKind.Life); } catch (InvalidOperationException) { continue; }
                var now = life.Replace("message(11);", $"message({Say(DesertLine.HallWelcome)});").Replace("message(102);", "message(100);");
                now = Regex.Replace(now, @"if \(2 > var_game\(61\)\)(\s*\{\s*message\(69\);)", $"if (2 > var_game(61) && {PagesDiploma} > var_game({QPages}))$1");
                if (now != life) scripts.SetText(a, ScriptKind.Life, now);
            }
        });
        b.Edit(KeraoocHouse, "Ker'aooc's assistant: the umbrella isn't hers, Twinsen keeps it", _ => scripts =>
            scripts.SetText(KeraoocAssistant, ScriptKind.Life, Loose(scripts.GetText(KeraoocAssistant, ScriptKind.Life),
                "oneif (1 == use_inventory(20))\n{\nset_var_game(20, 0);\nmessage(286);", "oneif (1 == use_inventory(20))\n{\nmessage(286);")));
        // The giant clam there keeps the racing helmet now, in the pearl's place (item 5 -- Citadel/CitadelOveralls; the Desert race's gate
        // wants it): opened as the game opens it, Action by it and it's Twinsen's. Not shut for good by what the story has no use for --
        // the Ball of Sendell (variable 3) or the Ring of Lightning (19, the story's errands' slot now: the tin of bait would have shut
        // it) -- and no word to the game's quest after it (83).
        // Kash's tomb in its place (the user, 2026-11-18: "The place Twinsen currently discovers the helmet we need to redesign, let's redesign
        // it as a tomb of a famous Twinsun racer Kash. Let's make this place sombre and respectful to the dead. Let's have a tomb with Kash's
        // helmet placed on top that Twinsen can find. We should give Twinsen some hints about the famous racer Kash and that his body was laid
        // to rest in a cave that looks out upon the sea"): the clam gone; on its raised floor between the statues the tomb
        // (Citadel/CitadelProps.KashTomb), his helmet on the lid, a candlestick either end. Action by it: Twinsen reads it out; the helmet
        // still there, he takes it -- the racing gear's second kind, as the clam gave it -- and after, a word to Kash. The hints: Flick's,
        // Zoe's, the gate's, the helmet's own texts, and a Desert islander's (IslandRetell.Desert, the game's 627 -- the clam's -- retold).
        CarFerryDesertQuay((s, w, e) => b.Edit(s, w, e), IslandBeatsA.Add, l => Say(l));
        FerryEveryChapter((s, w, e) => b.Edit(s, w, e), DesertQuay, AltDesertQuay);
        // (and the ferry at its berth seen from every cube about: RaceTrackStory.Ferry.cs DesertFerryDecor)
        log.AddRange(DesertFerryDecor(gameDirectory));
        DesertFerryAwayScenes((s, w, e) => b.Edit(s, w, e), b.Store.SceneExists);
        b.Edit(PearlCave, "Kash's tomb in the sea cave, in the giant clam's place: the inscription, his helmet on it (Action takes it: the racing gear), a candlestick either end; Twinsen's look round a text of the game's (337, not 327)", model =>
        {
            var clamAt = model.Actors.ElementAtOrDefault(PearlClam) ?? throw new NotTheGames($"no clam (actor {PearlClam})");
            int x = KashTombX, y = clamAt.Y, z = KashTombZ;
            var gear = $"{Citadel.CitadelOveralls.GearBoth} > var_game({Citadel.CitadelOveralls.GlovesSlot})";
            var tomb = Citadel.CitadelProps.Actor(Citadel.CitadelProps.KashTomb, x, y, z, KashTombBeta);
            var tombEdit = IslandBeatsA.Add(model, tomb, $@"void comportement_0()
{{
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    swif (1 == action())
    {{
        if ({KashTombReach} > distance(0) && {Driving} != comportement_hero() && 0 == var_cube({SlateNearFirst}) && 0 == var_cube({SlateNearFirst + 1}))
        {{
            message_obj(0, {Say(DesertLine.KashReads)});
            if ({gear})
            {{
                message_obj(0, {Say(DesertLine.KashTakes)});
                set_var_game({Citadel.CitadelOveralls.GlovesSlot}, {Citadel.CitadelOveralls.GearBoth});
                found_object({Citadel.CitadelOveralls.GlovesSlot});
            }}
            else
            {{
                message_obj(0, {Say(DesertLine.KashRests)});
            }}
        }}
    }}
}}
");
            var helmet = Citadel.CitadelProps.Actor(Citadel.CitadelProps.KashHelmet, x, y, z, KashTombBeta);
            var helmetEdit = IslandBeatsA.Add(model, helmet, $@"void comportement_0()
{{
    if ({gear})
    {{
        set_comportement(comportement_1);
    }}
    else
    {{
        suicide();
    }}
}}

void comportement_1()
{{
    if ({Citadel.CitadelOveralls.GearBoth} <= var_game({Citadel.CitadelOveralls.GlovesSlot}))
    {{
        suicide();
    }}
}}
");
            var candleEdits = KashCandleAt.Select(at =>
            {
                var candle = Citadel.CitadelProps.Actor(Citadel.CitadelProps.TombCandle, at.X, y, at.Z);
                return IslandBeatsA.Add(model, candle, "void comportement_0()\n{\n}\n");
            }).ToList();
            var slateEdits = SlateAt.Select((at, k) =>
            {
                var slate = Citadel.CitadelProps.Actor(Citadel.CitadelProps.RecordSlate, at.X, y, at.Z, 0);
                return IslandBeatsA.Add(model, slate, $@"void comportement_0()
{{
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    if ({SlateReach} > distance(0))
    {{
        set_var_cube({SlateNearFirst + k}, 1);
    }}
    else
    {{
        set_var_cube({SlateNearFirst + k}, 0);
    }}
    swif (1 == action())
    {{
        if ({SlateReach} > distance(0) && {Driving} != comportement_hero())
        {{
            message_obj(0, {Say(DesertLine.KashSlate)});
            set_var_game({PlaqueVar}, {k + 1});
        }}
    }}
}}
");
            }).ToList();
            return scripts =>
            {
                foreach (var e in slateEdits) e(scripts);
                var hero = Loose(scripts.GetText(0, ScriptKind.Life), "message(327);", "message(337);");
                hero = Loose(hero, "if (21 == l_track_obj(5) && 0 == var_game(169) && 0 == var_game(19) && 0 == var_game(3) && 2500 > distance_message(5))\n{\nset_var_game(169, 1);\nset_var_game(83, 11);\n}", "");
                scripts.SetText(0, ScriptKind.Life, hero);
                scripts.SetText(PearlClam, ScriptKind.Life, "void comportement_0()\n{\n    suicide();\n}\n");
                tombEdit(scripts); helmetEdit(scripts);
                foreach (var e in candleEdits) e(scripts);
            };
        });

        // the three pages on the road, at 30, 55 and 80 % of the lap: driven over or walked to, in any order (the user, 2026-11-08: "can we
        // have these count in any order and go into inventory") -- each a page lying on the road to be seen (CitadelProps.Page), once the
        // Dean has told of them; found, one more in Twinsen's inventory (item PagesSlot's count, and Q_PAGES with it: 3, 4, then 5 -- all
        // three), its own arrow off, and gone -- shown going into it, the game's found-object box (the user, 2026-11-16: "I'm not seeing the
        // dean's cards/notes going into our inventory, they should visibly go into our inventory even if we haven't spoken to the dean
        // yet"). Which pages are found is a bit each in one variable (PagesFoundVar); the lines go by how many are found,
        // not by which. On the road at its height, and never under the ground there ("check that they're all above ground")
        // (no line said as one is found -- the found-object box and its count in the inventory only: a message stops the game, and a page is
        // often found driving over it -- the user, 2026-11-17, "The deans exam papers need to go into the inventory and display an object
        // found notification, let's not have the text telling Twinsen he's found one of the deans papers as this pauses game play". The
        // lines Page1-3 stay in the island's texts, unsaid, so the lines after keep their numbers)
        for (var k = 0; k < pages.Length; k++)
        {
            var fraction = pages[k].Item1;
            var arrowOff = pageArrows[k] >= 0 ? $"\n            clr_holo_pos({pageArrows[k]});" : "";
            if (pagePlaces[k] is not { } at) { log.Add($"page {k + 1} left out: no ground on the lap there"); continue; }
            var scene = b.SceneAt(at.X, at.Z);
            if (scene < 0) { log.Add($"page {k + 1} left out: no scene at cell ({at.X:0.#}, {at.Z:0.#})"); continue; }
            var ground = report.GroundAfter?.Invoke(at.X, at.Z) ?? at.Y;
            var y = Math.Max(at.Y, ground) + 8;
            if (ground > at.Y + 16) log.Add($"page {k + 1}: the lap's line ({at.Y:0}) under the ground there ({ground:0}) -- on the ground");
            var bit = 1 << k;
            var pageLife = $@"void comportement_0()
{{
    if ({desert} && ({PageNotFound(k)}))
    {{
        set_comportement(comportement_1);
    }}
    else
    {{
        suicide();
    }}
}}

void comportement_1()
{{
    if ({PagesDiploma} <= var_game({QPages}))
    {{
        invisible(1);
    }}
    else
    {{
        invisible(0);
        if (1400 > distance(0))
        {{
            add_var_game({PagesFoundVar}, {bit});
            if (2 <= var_game({QPages}))
            {{
                add_var_game({QPages}, 1);
            }}
            add_var_game({PagesSlot}, 1);
            found_object({PagesSlot});{arrowOff}
            invisible(1);
            suicide();
        }}
    }}
}}
";
            int PageX(SceneModel model) => Math.Clamp(RaceTrackScenes.CubeLocal(at.X, model.CubeX), 0, IslandFile.CubeSize - 1);
            int PageZ(SceneModel model) => Math.Clamp(RaceTrackScenes.CubeLocal(at.Z, model.CubeY), 0, IslandFile.CubeSize - 1);
            b.Edit(scene, $"exam page {k + 1} on the road at cell ({at.X:0.#}, {at.Z:0.#}, height {y:0}) ({fraction:0%} of the lap): found in any order (bit {bit} of variable {PagesFoundVar})", model =>
            {
                var page = Citadel.CitadelProps.Actor(Citadel.CitadelProps.Page, PageX(model), (int)Math.Round(y), PageZ(model), 700 * k);
                page.CoulObj = 9;
                return IslandBeatsA.Add(model, page, pageLife);
            });
            // (and seen from the cubes beside its own: a copy in each of their scenes, one cube past the edge toward it -- the race file's
            // cube_shift_marks=, the height's band over CubeShift, as the racers' garage is -- found there as well; the user, 2026-11-14: "make
            // sure that the deans missing pages are visible from all connected areas")
            var pageCube = ((int)Math.Floor(at.X / 64), (int)Math.Floor(at.Z / 64));
            var byCube = b.OutsideScenes.ToDictionary(s => (b.Store.Load(s).CubeX, b.Store.Load(s).CubeY));
            foreach (var (dx, dz, band) in new[] { (-1, 0, 0), (0, -1, 1), (1, 0, 2), (0, 1, 3) })
            {
                if (!byCube.TryGetValue((pageCube.Item1 + dx, pageCube.Item2 + dz), out var beside)) continue;
                if (y < 0 || y >= CubeShiftBand) { log.Add($"page {k + 1}: too high ({y:0}) to be seen from scene {beside}"); continue; }
                var shown = (int)Math.Round(y) + CubeShift + band * CubeShiftBand;
                b.Edit(beside, $"exam page {k + 1} seen from the cube beside it (scene {scene}'s, past this one's edge)", model =>
                {
                    var there = b.Store.Load(scene);
                    var page = Citadel.CitadelProps.Actor(Citadel.CitadelProps.Page, PageX(there), shown, PageZ(there), 700 * k);
                    page.CoulObj = 9;
                    return IslandBeatsA.Add(model, page, pageLife);
                });
            }
        }

        // Baldino at his house: a copy of the game's own, the car's tune and his tip -- his greeting as his radio call was answered or not
        // (the sweep of 2026-11-05: "My radio works then" whether it was or not)
        // (and at the racers' garage before the race is won -- never in both: RaceTrackStory.Garage.cs)
        DesertGarage(gameDirectory, b, report, Say, desert, Copy(b.Originals, BaldinoHouse, BaldinoActor), scenes.StartScene, log, dryer, towFirst + (int)TowLine.Out);
        // (the Dean's oil over the road by the School while his pages are lost: RaceTrackStory.DeanOil)
        DeanOil(gameDirectory, b, report, log);
        // (the memory viewer -- item 24, the game's in Baldino's house for the taking (its actor 4), walked into or taken by Action -- out of the
        // house: the user, 2026-11-17, "Twinsen gets given the memory viewer which is an optional object and can be purchased by him on
        // otringal, so we don't need it given to him". The souvenir shop on Otringal, scene 147, still sells it for 30 zlitos)
        b.Edit(BaldinoHouse, "the memory viewer not lying in Baldino's house: only the Otringal souvenir shop's, bought", _ => scripts =>
        {
            var hero = scripts.GetText(0, ScriptKind.Life);
            hero = Loose(hero, "if (4 == col_obj(0))\n{\nkill_obj(4);\nset_var_game(24, 1);\nfound_object(24);\n}", "");
            hero = Loose(hero, "else if (800 > distance_message(4))\n{\nkill_obj(4);\nset_var_game(24, 1);\nfound_object(24);\n}", "");
            hero = Loose(hero, "set_comportement(comportement_1);", "kill_obj(4);\nset_comportement(comportement_1);");
            scripts.SetText(0, ScriptKind.Life, hero);
        });
        // (the game's own Baldino out of sight in his house, and no copy of him there: he is at the racers' garage by the start line, his
        // sand filters and his tip from him there -- the user, 2026-12-20: "We should prevent Baldino still being in scene 38, as he's by
        // the start line of the race track anyway, so it makes no sense for him to be in two places"; in the story he races for Proxima
        // Island, the first game's, and doesn't live on the Desert)
        if (Copy(b.Originals, BaldinoHouse, BaldinoActor) is not null) b.Hide(BaldinoHouse, BaldinoActor, desert, "Baldino", "he is at the racers' garage by the start line, no copy here");
        else log.Add($"Baldino's house left as it is: no actor {BaldinoActor} in scene {BaldinoHouse}");

        // won: out of the car by the start line -- Flick, the racer, Moya's clue, Zoe, and Baldino's rocket to the moon
        var racerColour = Copy(b.Originals, RaceTrackScenes.RacerScene, 4)?.CoulObj ?? 2;
        var baldinoColour = Copy(b.Originals, BaldinoHouse, BaldinoActor)?.CoulObj ?? 4;
        b.Edit(scenes.StartScene, "after a win: Flick, the racer, Moya's clue (the oil, the black car), Zoe, and Baldino's rocket to the Emerald Moon (inc_chapter, scene 229)", model =>
        {
            var spot = AfterRaceSpot(report);
            if ((int)Math.Floor(spot.X / 64) != model.CubeX || (int)Math.Floor(spot.Z / 64) != model.CubeY) spot = (model.CubeX * 64 + 32, model.CubeY * 64 + 32, report.StartLine[0].Y, 0);
            var racer = model.Actors.Count; var moya = racer + 1; var bal = racer + 2;
            var edits = new List<Action<SceneScripts>>
            {
                IslandBeatsA.Add(model, Voice(model, spot, racerColour), "void comportement_0()\n{\n}\n"),
                IslandBeatsA.Add(model, Voice(model, spot, 2), "void comportement_0()\n{\n}\n"),
                IslandBeatsA.Add(model, Voice(model, spot, baldinoColour), "void comportement_0()\n{\n}\n"),
                IslandBeatsA.Add(model, Voice(model, spot, 9), $@"void comportement_0()
{{
    set_comportement(comportement_1);
}}

void comportement_1()
{{
    if ({PagesWon} == var_game({QPages}) && {Driving} != comportement_hero())
    {{
        set_var_game({QPages}, {PagesDone});
        message({Say(DesertLine.FlickWon)});
        message({Say(DesertLine.FlickLicence)});
        found_object({LicenceSlot});
        set_var_game({LicenceSlot}, 1);
        if (0 == var_game({Translator}))
        {{
            found_object({Translator});
            set_var_game({Translator}, 1);
            set_used_inventory({Translator});
        }}
        message_obj({racer}, {Say(DesertLine.RacerNext)});
        // (said by the racer -- Moya races no more, and no one heard her say it: the user, 2026-12-01)
        message_obj({racer}, {Say(DesertLine.MoyaOil)});
        {Clue(ClueOil)}
        message_zoe({Say(DesertLine.ZoeOil)});
{CaseHandover(caseFirst)}        message_obj({bal}, {Say(DesertLine.BaldinoRocket)});
        if ({MagicWon} > magic_level())
        {{
            set_magic_level({MagicWon});
        }}
{BuAfterRace(Say)}        if (4 > chapter())
        {{
            inc_chapter();
        }}
    }}
}}
"),
            };
            return scripts => { foreach (var e in edits) e(scripts); };
        });

        // The School's door from the canyon (the user, 2026-11-06: the gate "can't be walked into"; the road's side of it, the gates, is
        // RaceTrackIsland.GateSill): its zone (x 9216-9728) lies behind the doorway, which stops Twinsen walking in at x 9826 (headless,
        // 2026-11-07, and the playthrough's ch03 06_school_outside, which teleported into it). It reaches a cell out now, in front of the
        // doorway (to x 10240), and lands him 768 further from the entrance's door back out: the zone turns him a quarter round (Info3
        // 1), so his x in the zone (walking in, its far side: 1024) is his z in scene 28 past its Info2 -- with Info2 as it was, z 11776,
        // on that door (z 11264-11776), and he went straight back out. Now z 9984-11008: 11008 walking in, where scene 28 starts him.
        foreach (var scene in new[] { SchoolOutside, SchoolOutsideToo })
            if (b.Store.SceneExists(scene) && b.Store.Load(scene).Zones.Any(IsSchoolDoor))
                b.Edit(scene, $"the School's door reaches out in front of its doorway (to x {SchoolDoorReach}) and lands Twinsen clear of the way back out", model =>
                {
                    foreach (var door in model.Zones.Where(IsSchoolDoor)) { door.X1 = SchoolDoorReach; door.Info[2] = SchoolDoorLanding; }
                    return _ => { };
                });
        // (and the way back out lands him in front of the door's new reach, not in it: x 9728 plus his z in the entrance's door (0-512, turned
        // a quarter round), in the zone as it reaches now, took him straight back in)
        if (b.Store.SceneExists(SchoolEntrance) && b.Store.Load(SchoolEntrance).Zones.Any(IsSchoolWayOut))
            b.Edit(SchoolEntrance, $"the School's way out lands Twinsen in front of its door's reach outside (x {SchoolOutLanding} on)", model =>
            {
                foreach (var door in model.Zones.Where(IsSchoolWayOut)) door.Info[0] = SchoolOutLanding;
                return _ => { };
            });

        // (the easter eggs: the fourth page, Bù's stone -- RaceTrackStory.Eggs.Desert.cs)
        DesertEggs(b, report, Say, desert);
        DesertTow(b, report, towFirst);
        // (Dottie's coffee flask hunt's Desert stops in the game's people's scripts: the bar's cook, the Hacienda's owner, the bath's lockers)
        CoffeeHuntDesert(b);
        b.Save();
        log.Add($"the Desert's race file: gate={QPages} 6 (the diploma), win={QPages} {PagesWon}");
        return log;
    }
}

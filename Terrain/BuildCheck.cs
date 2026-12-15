using System.Buffers.Binary;
using System.IO;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// The build's check (the user, 2026-12-15: "I've had a report of the hairdryer salesman being invisible, but still responding if Twinsen
// talks to him. This is possibly related to the report we had a while ago of the tractor not appearing on Polar Island, we should update
// the installer to detect if something isn't correctly created from the source data to prevent these issues"): once a build has made the
// game, what it made from the player's own files looked over as the engine will use it --
//   - the entity table (RESS.HQR 44): each body and animation record of each entity names an entry of BODY.HQR / ANIM.HQR that is there,
//     isn't empty and reads as a body / an animation (the engine stops on a missing or empty one, "entry N can't be read": BOOT_EXIT.CPP
//     ErrorHQRGet; one that doesn't read may crash it);
//   - each actor of each scene: its entity in the table (the engine puts Twinsen's, entity 0, in place of one past it: DISKFUNC.CPP), its
//     body there (an entity with neither the actor's body nor a normal body, 0, is drawn as nothing while its scripts run on: OBJECT.CPP
//     InitBody), that body and the actor's animation sound;
//   - ISLANDCARS.TXT: each island's own car's body, animation and parked body (RACEMOD.CPP IslandCar);
//   - the race files' bodies and animations (RaceFiles: drive_as=, chase_car=, haunt=, twinsen_body=, twinsen_casual=, hovercraft=,
//     marshal=, and the race game's menu's car lines);
//   - and the two things players have seen go wrong: LBA1's hair dryer salesman in the villages of Citadel Island and the Desert, there
//     and as himself (HairDryerSalesman), and LBA1's digger as Polar Island's car (RaceTrackCharacterCars.InstallDigger).
// What the game's own files have wrong themselves -- the same problem in the files as they were before the build, *.before-racetrack --
// isn't the build's, and isn't said.
// Mended where that is safe: an actor the engine would draw as nothing, as Twinsen or not at all for a crash gets a stand-in (the cycle
// shop's owner, the story's hair dryer salesman without LBA1) -- a character is never invisible --; the salesman given his own entity
// again (made again when it isn't there); Polar Island's car pointed at the digger the build made, or made again -- else its line taken
// out (Twinsen drives his own car there), and that is left for the player to be told. Race files are only said: the engine falls back to
// the buggy's own for each of their bodies it can't find (RACEMOD.CPP).
// Each problem is a line of the build's log starting with Tag: what, where, why, and what was done.
internal static class BuildCheck
{
    public const string Tag = "CHECK:";

    // One thing found wrong: what (and where), why, and what was done (Mended: put right or a stand-in put in)
    public sealed record Problem(string What, string Why, string Done, bool Mended)
    {
        public override string ToString() => $"{Tag} {What}: {Why} -- {Done}";
    }

    // Whether a line of a log is the check's: a problem, or what a check found (BugReport sends setup.log's)
    public static bool IsCheckLine(string line)
    {
        var l = line.TrimStart();
        return l.StartsWith(Tag, StringComparison.Ordinal) || l.StartsWith("the build's check", StringComparison.Ordinal)
            || l.StartsWith("the race files' check", StringComparison.Ordinal) || l.StartsWith("the game's check", StringComparison.Ordinal);
    }

    public sealed class Result
    {
        public List<Problem> Problems { get; } = new();
        public List<string> Log { get; } = new();
        public int Left => Problems.Count(p => !p.Mended);
        internal void Add(string what, string why, string done, bool mended)
        {
            var p = new Problem(what, why, done, mended);
            Problems.Add(p);
            Log.Add(p.ToString());
        }
    }

    // ---- the game's files, as the engine reads them

    private sealed class Files
    {
        public readonly string Directory;
        public HqrArchive Bodies = null!, Anims = null!;
        public int BodyCount, AnimCount;
        public byte[] Table = Array.Empty<byte>();
        public Lba2EntityTable Entities = null!;
        public int EntityCount;
        private readonly string suffix;
        private readonly Dictionary<int, string?> bodyWhy = new(), animWhy = new();

        private Files(string directory, string suffix) { Directory = directory; this.suffix = suffix; }

        // The folder's files (`suffix`: the build's kept originals, ".before-racetrack"), or null when they can't be read
        public static Files? Open(string directory, string suffix = "")
        {
            string At(string f) => Path.Combine(directory, f + suffix);
            if (!File.Exists(At("BODY.HQR")) || !File.Exists(At("ANIM.HQR")) || !File.Exists(At("RESS.HQR"))) return null;
            var f = new Files(directory, suffix);
            f.Load();
            return f;
        }

        public void Load()
        {
            string At(string name) => Path.Combine(Directory, name + suffix);
            Bodies = HqrArchive.Open(At("BODY.HQR"));
            Anims = HqrArchive.Open(At("ANIM.HQR"));
            BodyCount = HqrArchive.CountEntries(At("BODY.HQR"));
            AnimCount = HqrArchive.CountEntries(At("ANIM.HQR"));
            Table = HqrArchive.Open(At("RESS.HQR")).Read(44);
            Entities = Lba2EntityTable.Parse(Table);
            EntityCount = Entities.Entities.Count;
            bodyWhy.Clear(); animWhy.Clear();
        }

        // Why BODY.HQR entry `index` can't be drawn, or null when it can
        public string? Body(int index)
        {
            if (bodyWhy.TryGetValue(index, out var why)) return why;
            why = index < 0 || index >= BodyCount ? $"BODY.HQR has no entry {index} (it has {BodyCount})"
                : !Bodies.IsValid(index) ? $"BODY.HQR entry {index} is empty"
                : BodyRead(index);
            bodyWhy[index] = why;
            return why;
        }

        private string? BodyRead(int index)
        {
            try
            {
                var body = LbaBodyStudio.Body.Read(Bodies.Read(index), 2, allowStatic: true);
                return body.Vertices.Count == 0 ? $"BODY.HQR entry {index} has no points" : null;
            }
            catch (Exception e) when (e is InvalidDataException or ArgumentException or IndexOutOfRangeException or OverflowException)
            {
                return $"BODY.HQR entry {index} isn't a body ({e.Message})";
            }
        }

        // Why ANIM.HQR entry `index` can't be played, or null when it can: its keyframes as the engine reads them (8 bytes of header, each
        // keyframe 8 bytes and 8 a bone)
        public string? Anim(int index)
        {
            if (animWhy.TryGetValue(index, out var why)) return why;
            if (index < 0 || index >= AnimCount) why = $"ANIM.HQR has no entry {index} (it has {AnimCount})";
            else if (!Anims.IsValid(index)) why = $"ANIM.HQR entry {index} is empty";
            else
            {
                try
                {
                    var d = Anims.Read(index);
                    if (d.Length < 8) why = $"ANIM.HQR entry {index} is {d.Length} bytes";
                    else
                    {
                        int frames = BinaryPrimitives.ReadUInt16LittleEndian(d), bones = BinaryPrimitives.ReadUInt16LittleEndian(d.AsSpan(2)), loop = BinaryPrimitives.ReadUInt16LittleEndian(d.AsSpan(4));
                        if (frames < 1 || bones < 1 || bones > 64) why = $"ANIM.HQR entry {index} isn't an animation ({frames} keyframes of {bones} bones)";
                        else if (d.Length < 8 + frames * (8 + 8 * bones)) why = $"ANIM.HQR entry {index} is cut short ({d.Length} bytes for {frames} keyframes of {bones} bones)";
                        else if (loop >= frames) why = $"ANIM.HQR entry {index} loops from keyframe {loop} of {frames}";
                    }
                }
                catch (Exception e) when (e is InvalidDataException or ArgumentException or IndexOutOfRangeException or OverflowException)
                {
                    why = $"ANIM.HQR entry {index} doesn't read ({e.Message})";
                }
            }
            animWhy[index] = why;
            return why;
        }

        public Lba2EntityTable.Entity? Entity(int id) => id >= 0 && id < EntityCount ? Entities.Entities[id] : null;

        // Why a scene's actor of `entity` with body `body` and animation `anim` can't be drawn as it is meant to be, or null when it can. The
        // engine's way: an entity past the table is entity 0's (DISKFUNC.CPP), the body its generic number else 0 (InitBody), the animation
        // its generic number (an entity without it plays none: not a problem of its look).
        public string? Actor(int entity, int body, int anim)
        {
            var e = Entity(entity);
            if (e is null) return $"its entity {entity} isn't in the entity table ({EntityCount} entities): the game draws Twinsen in its place";
            var index = Entities.BodyOf(entity, body);
            if (index is null) return $"its entity {entity} has neither its body {body} nor a normal body (0): the game draws nothing, its scripts running on";
            if (Body(index.Value) is { } why) return $"its body {body} of entity {entity}: {why} -- the game would stop with an error there, or crash";
            foreach (var a in e.Anims.Where(a => a.Generic == anim))
                if (Anim(a.Anim) is { } bad) return $"its animation {anim} of entity {entity}: {bad} -- the game would stop with an error there, or crash";
            return null;
        }
    }

    // ---- the check

    // Checks the game folder a build has made (`islands`: the build's, `story`: those built with the story) and mends what it safely can
    // (`mend`). The build's own originals, *.before-racetrack, tell the game's own problems from the build's.
    public static Result Run(string gameDirectory, IReadOnlyCollection<RaceTrackIsland> islands, IReadOnlyCollection<RaceTrackIsland> story, bool mend = true)
    {
        var result = new Result();
        var files = Files.Open(gameDirectory);
        if (files is null) { result.Add("the game folder", "BODY.HQR, ANIM.HQR or RESS.HQR isn't there", "not mended", false); return result; }
        Files? before = null;
        try { before = Files.Open(gameDirectory, RaceTrackService.BackupSuffix); }
        catch (Exception e) when (e is IOException or InvalidDataException or ArgumentException) { result.Log.Add($"the build's check: the originals don't read ({e.Message}): every problem is said"); }

        Entities(files, before, result);
        Scenes(gameDirectory, files, before, islands, story, result, mend);
        IslandCars(gameDirectory, files, islands, result, mend);
        Lba1Parts(islands, story, result);
        result.Log.Insert(0, result.Problems.Count == 0
            ? $"the build's check: {files.EntityCount} entities, every actor of every scene and the islands' own cars -- nothing wrong"
            : $"the build's check: {result.Problems.Count} problems, {result.Problems.Count(p => p.Mended)} mended:");
        return result;
    }

    // Every record of every entity
    private static void Entities(Files files, Files? before, Result result)
    {
        foreach (var e in files.Entities.Entities)
        {
            var was = before?.Entity(e.Id);
            foreach (var (generic, body) in e.Bodies)
            {
                if (files.Body(body) is not { } why) continue;
                // (the game's own: the same record, the same problem, before the build)
                if (was is not null && was.Bodies.Contains((generic, body)) && before!.Body(body) is not null) continue;
                result.Add($"entity {e.Id}'s body {generic}", why, "said only (each actor of it is looked at below)", false);
            }
            foreach (var (generic, anim) in e.Anims)
            {
                if (files.Anim(anim) is not { } why) continue;
                if (was is not null && was.Anims.Contains((generic, anim)) && before!.Anim(anim) is not null) continue;
                result.Add($"entity {e.Id}'s animation {generic}", why, "said only (each actor of it is looked at below)", false);
            }
        }
    }

    // The stand-in for a character that can't be drawn: the cycle shop's owner (the baggage hall's actor 9 in the game's own scenes) as the
    // story's hair dryer salesman is without LBA1 -- or any entity with a sound normal body and standing animation
    private static (int Entity, int Body, int Anim)? StandIn(Files files, SceneStore? originals)
    {
        if (originals is not null)
            try
            {
                if (originals.SceneExists(5) && originals.Load(5).Actors.ElementAtOrDefault(Citadel.CitadelCycleShop.ClerkActor) is { } clerk
                    && files.Actor(clerk.Entity, 0, 0) is null)
                    return (clerk.Entity, 0, 0);
            }
            catch (Exception e) when (e is IOException or InvalidDataException or ArgumentException) { }
        foreach (var e in files.Entities.Entities.Skip(1))
            if (e.Anims.Any(a => a.Generic == 0) && files.Actor(e.Id, 0, 0) is null) return (e.Id, 0, 0);
        return null;
    }

    // Every actor of every scene; the hair dryer salesman as himself
    private static void Scenes(string gameDirectory, Files files, Files? before, IReadOnlyCollection<RaceTrackIsland> islands, IReadOnlyCollection<RaceTrackIsland> story,
        Result result, bool mend)
    {
        var store = new SceneStore(SceneGame.Lba2, gameDirectory);
        SceneStore? originals = before is not null && File.Exists(Path.Combine(gameDirectory, "SCENE.HQR" + RaceTrackService.BackupSuffix))
            ? new SceneStore(SceneGame.Lba2, gameDirectory, "SCENE.HQR" + RaceTrackService.BackupSuffix) : null;
        // (the game's own problems: an actor of that entity and body, so, in the scene before the build)
        var own = new HashSet<(int Scene, int Entity, int Body, string Why)>();
        if (originals is not null)
            for (var s = 0; s < originals.SceneCount; s++)
            {
                if (!originals.SceneExists(s)) continue;
                try
                {
                    foreach (var a in originals.Load(s).Actors.Skip(1))
                        if (Drawn(a) && before!.Actor(a.Entity, a.Body & 0xFF, a.Anim) is { } why) own.Add((s, a.Entity, a.Body & 0xFF, why));
                }
                catch (Exception e) when (e is IOException or InvalidDataException or ArgumentException) { }
            }
        (int Entity, int Body, int Anim)? standIn = null;
        var standInLooked = false;
        // (the salesman: his entity as a build makes it, when LBA1 is there to know him by; -1 none -- then the cycle shop's owner is him)
        // (-2: placed, but his entity isn't in the folder and isn't to be made again -- `mend` off)
        var salesman = story.Count > 0 ? SalesmanEntity(gameDirectory, result, mend) : -1;
        var count = store.SceneCount;
        var salesmanSeen = new HashSet<int>();
        for (var s = 0; s < count; s++)
        {
            if (!store.SceneExists(s)) continue;
            SceneModel model;
            try { model = store.Load(s); }
            catch (Exception e) when (e is IOException or InvalidDataException or ArgumentException)
            {
                result.Add($"scene {s}", $"it doesn't read ({e.Message})", "not mended", false);
                continue;
            }
            var changed = new List<string>();
            for (var n = 1; n < model.Actors.Count; n++)
            {
                var a = model.Actors[n];
                if (!Drawn(a)) continue;
                var body = a.Body & 0xFF;
                if (SalesmanAt(s, a)) salesmanSeen.Add(s);
                // the salesman given his own entity again
                if (salesman == -2 && SalesmanAt(s, a))
                {
                    var whom = files.Actor(a.Entity, body, a.Anim) ?? "drawn as whatever that entity is";
                    result.Add($"scene {s}'s actor {n}, the hair dryer salesman", $"he is entity {a.Entity}, not his own (not in the game's files): {whom}", "not mended", false);
                    continue;
                }
                if (salesman >= 0 && SalesmanAt(s, a) && a.Entity != salesman)
                {
                    var why = $"he is entity {a.Entity}, not his own ({salesman})";
                    if (mend) { a.Entity = salesman; a.Body = 0; a.Anim = HairDryerSalesman.Stand; changed.Add($"actor {n}"); }
                    result.Add($"scene {s}'s actor {n}, the hair dryer salesman", why, mend ? $"his own entity {salesman} given back" : "not mended", mend);
                    continue;
                }
                if (files.Actor(a.Entity, body, a.Anim) is not { } problem) continue;
                if (own.Contains((s, a.Entity, body, problem))) continue;
                if (!standInLooked) { standIn = StandIn(files, originals); standInLooked = true; }
                if (mend && standIn is { } stand)
                {
                    result.Add($"scene {s}'s actor {n}", problem, $"a stand-in put in (entity {stand.Entity}, the cycle shop's owner)", true);
                    a.Entity = stand.Entity; a.Body = stand.Body; a.Anim = stand.Anim;
                    changed.Add($"actor {n}");
                }
                else result.Add($"scene {s}'s actor {n}", problem, standIn is null ? "not mended: no entity sound enough to stand in" : "not mended", false);
            }
            if (changed.Count == 0) continue;
            try { store.Save(s, model, allowErrors: true); }
            catch (Exception e) when (e is IOException or InvalidDataException or ArgumentException or InvalidOperationException)
            {
                result.Add($"scene {s}", $"mended ({string.Join(", ", changed)}) but it didn't save ({e.Message})", "not mended", false);
            }
        }
        SalesmanMissing(store, story, salesmanSeen, result);
    }

    // The salesman missing from a village the story was built for -- its edit stopped (LBA1's files that didn't make him, before
    // 2026-12-15): on the Desert, Baldino's rheostat waits for a hair dryer nobody sells. Not mended (his scripts are the story's): said
    private static void SalesmanMissing(SceneStore store, IReadOnlyCollection<RaceTrackIsland> story, HashSet<int> seen, Result result)
    {
        foreach (var p in RaceTrackStory.SalesmanActors())
            if (story.Any(i => i.IleFile == p.Island.IleFile) && store.SceneExists(p.Scene) && !seen.Contains(p.Scene))
                result.Add($"scene {p.Scene}", "the hair dryer salesman isn't there: the build left him out" +
                    (p.Island == RaceTrackIsland.Desert ? " (no hair dryer for Baldino's rheostat)" : ""), "not mended", false);
    }

    // Whether the engine draws an actor with a body of its entity: not a sprite, a body (its generic number a byte, 255 none: the engine
    // reads it as one, OBJECT.CPP InitBody), and not a helper out of sight with no entity (INVISIBLE, entity -1)
    private static bool Drawn(SceneActorModel a) => !a.IsSprite && (a.Body & 0xFF) != 255 && !((a.Flags & 0x200) != 0 && a.Entity < 0);

    // The hair dryer salesman's entity in the folder (HairDryerSalesman: his body's bytes), made again when it isn't there (`mend`; else -2);
    // -1 without LBA1, or with him placed nowhere
    private static int SalesmanEntity(string gameDirectory, Result result, bool mend)
    {
        try
        {
            if (!HairDryerSalesman.Lba1Here()) return -1;
            // (only where the story put him: a village with his actor)
            var store = new SceneStore(SceneGame.Lba2, gameDirectory);
            var placed = RaceTrackStory.SalesmanActors().Any(p => store.SceneExists(p.Scene) && store.Load(p.Scene).Actors.Skip(1).Any(a => SalesmanAt(p.Scene, a)));
            if (!placed) return -1;
            var entity = HairDryerSalesman.Existing(gameDirectory);
            if (entity >= 0) return entity;
            if (!mend)
            {
                result.Add("the hair dryer salesman (LBA1's)", "his entity, body and animations aren't in the game's files", "not mended", false);
                return -2;
            }
            var (made, line) = HairDryerSalesman.Install(gameDirectory);
            result.Add("the hair dryer salesman (LBA1's)", "his entity, body and animations aren't in the game's files", made >= 0 ? $"made again: {line}" : $"not mended: {line}", made >= 0);
            return made;
        }
        catch (Exception e) when (e is IOException or InvalidDataException or ArgumentException or InvalidOperationException)
        {
            result.Add("the hair dryer salesman (LBA1's)", $"his body doesn't make from LBA1's files ({e.Message})", "not mended: the cycle shop's owner stands in for him", false);
            return -1;
        }
    }

    // Whether an actor of scene `scene` is the salesman the story put there (his first door, his words' colour, on his track)
    private static bool SalesmanAt(int scene, SceneActorModel a) =>
        a.CoulObj == RaceTrackStory.SalesmanWordsColour && a.Move == 3 && RaceTrackStory.SalesmanActors().Any(p => p.Scene == scene && p.X == a.X && p.Y == a.Y && p.Z == a.Z);

    // LBA1's folder in use (LBA1_DIR: the setup's copy, lba1\) with the five files Polar Island is built from -- an LBA1 folder by
    // Lba1Game.IsInstalled -- but not those LBA1's people and the digger are made from: what the build left out for it, said, so the player
    // is told (the user's friend's Steam LBA1, 2026-12-15, setup 2026.11.20: 5 files, no BODY.HQR -- "The digger: not made -- no LBA1 folder
    // to take it from", Twinsen's own car on Polar Island, and nothing said). Not mended here: the setup looks for them where LBA1's
    // releases keep them (GameInstall.Lba1Files)
    internal static readonly string[] Lba1Made = { "BODY.HQR", "ANIM.HQR", "FILE3D.HQR" };
    private static void Lba1Parts(IReadOnlyCollection<RaceTrackIsland> islands, IReadOnlyCollection<RaceTrackIsland> story, Result result)
    {
        var lba1 = RaceTrackService.Lba1Folder();
        if (string.IsNullOrEmpty(lba1) || !LBAAssembler.Lba1.Lba1Game.IsInstalled(lba1)) return;
        var missing = Lba1Made.Where(f => !File.Exists(Path.Combine(lba1, f))).ToList();
        if (missing.Count == 0) return;
        bool No(string file) => missing.Contains(file);
        var left = new List<string>();
        // (InstallDigger and InstallLba1Entrants: LBA1's BODY.HQR; the salesman, HairDryerSalesman: its BODY.HQR and ANIM.HQR; the Temple of
        // Bú's creatures, LBA1's actors: FILE3D.HQR)
        if (No("BODY.HQR") && islands.Any(i => i.Dream)) left.Add("Polar Island's digger (Twinsen drives his own car there)");
        if (No("BODY.HQR")) left.Add("the Desert race's drivers from LBA1's islands");
        if (No("BODY.HQR") && story.Count > 0) left.Add("the Desert beach's hovercraft for hire");
        if ((No("BODY.HQR") || No("ANIM.HQR")) && story.Count > 0) left.Add("the hair dryer salesman (the cycle shop's owner sells the dryers)");
        if (No("FILE3D.HQR") && islands.Any(i => i.IleFile.Equals(Temple.TempleIsland.IleFile, StringComparison.OrdinalIgnoreCase)))
            left.Add("the Temple of Bú's creatures from LBA1");
        if (left.Count == 0) return;
        result.Add("LBA1's files", $"Little Big Adventure's folder ({lba1}) has the files Polar Island is made from, but not {string.Join(", ", missing)}",
                   $"not mended: left out -- {string.Join("; ", left)}. Choose the LBA1 folder that has them: the setup also looks in its Common, " +
                   "CommonClassic and Speedrun\\Windows folders, the folders under it and LBA1's CD image there", false);
    }

    // ISLANDCARS.TXT: each island's own car; Polar Island's the digger the build made (RACECARS.JSON's), when LBA1 is there
    private static void IslandCars(string gameDirectory, Files files, IReadOnlyCollection<RaceTrackIsland> islands, Result result, bool mend)
    {
        var path = Path.Combine(gameDirectory, RaceTrackCharacterCars.IslandCarsFile);
        var polarBuilt = islands.Any(i => i.Dream);
        var lba1 = RaceTrackService.Lba1Folder();
        var lba1Here = !string.IsNullOrEmpty(lba1) && File.Exists(Path.Combine(lba1, "BODY.HQR")) && File.Exists(Path.Combine(lba1, "RESS.HQR"));
        string? Wrong(int island, int body, int anim, int parked)
        {
            var why = files.Body(body) ?? files.Anim(anim) ?? (parked >= 0 ? files.Body(parked) : null);
            if (why is not null) return why;
            if (island != RaceTrackCharacterCars.PolarIslandNumber) return null;
            var digger = RaceTrackCharacterCars.Catalogue(gameDirectory).FirstOrDefault(e => e.Number == RaceTrackCharacterCars.DiggerNumber);
            return digger is null ? (lba1Here ? "no digger in RACECARS.JSON" : null)
                : digger.Body != body ? $"its body is BODY.HQR entry {body}, the digger's is {digger.Body}" : null;
        }
        var lines = File.Exists(path) ? File.ReadAllLines(path) : Array.Empty<string>();
        var polarLine = false;
        foreach (var line in lines)
        {
            if (!line.StartsWith("island_car=")) continue;
            var v = line["island_car=".Length..].Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(x => int.TryParse(x, out var k) ? k : int.MinValue).ToArray();
            if (v.Length < 3 || v.Contains(int.MinValue)) { result.Add($"{RaceTrackCharacterCars.IslandCarsFile}'s \"{line}\"", "it doesn't read", "said only", false); continue; }
            int island = v[0], body = v[1], anim = v[2], parked = v.Length >= 5 ? v[4] : -1;
            polarLine |= island == RaceTrackCharacterCars.PolarIslandNumber;
            if (Wrong(island, body, anim, parked) is not { } why) continue;
            var what = island == RaceTrackCharacterCars.PolarIslandNumber ? "Polar Island's car (LBA1's digger)" : $"island {island}'s own car";
            if (!mend) { result.Add(what, why, "not mended", false); continue; }
            var (done, ok) = MendIslandCar(gameDirectory, files, island, polarBuilt && lba1Here, lba1, Wrong);
            result.Add(what, why, done, ok);
        }
        // (the digger made, the line missing: the build's InstallDigger found no racer's driving animation, or wrote none)
        if (!polarLine && polarBuilt && lba1Here && RaceTrackCharacterCars.Catalogue(gameDirectory).Any(e => e.Number == RaceTrackCharacterCars.DiggerNumber))
        {
            var what = "Polar Island's car (LBA1's digger)";
            if (!mend) result.Add(what, $"{RaceTrackCharacterCars.IslandCarsFile} has no line for it: Twinsen drives his own car there", "not mended", false);
            else
            {
                var (done, ok) = MendIslandCar(gameDirectory, files, RaceTrackCharacterCars.PolarIslandNumber, true, lba1, Wrong);
                result.Add(what, $"{RaceTrackCharacterCars.IslandCarsFile} has no line for it: Twinsen drives his own car there", done, ok);
            }
        }
        // (no digger at all, with LBA1 there to make it from)
        else if (polarBuilt && lba1Here && !RaceTrackCharacterCars.Catalogue(gameDirectory).Any(e => e.Number == RaceTrackCharacterCars.DiggerNumber))
        {
            var what = "Polar Island's car (LBA1's digger)";
            if (!mend) result.Add(what, "the build didn't make it: Twinsen drives his own car there", "not mended", false);
            else
            {
                var (done, ok) = MendIslandCar(gameDirectory, files, RaceTrackCharacterCars.PolarIslandNumber, true, lba1, Wrong);
                result.Add(what, "the build didn't make it: Twinsen drives his own car there", done, ok);
            }
        }
    }

    // Polar Island's car pointed at the digger the build made (RACECARS.JSON's, its parked body two on: RaceTrackCharacterCars.InstallDigger)
    // when that is sound -- an ISLANDCARS.TXT kept from an install before names some other body --, else made again where `remake`; checked
    // again, and taken out of ISLANDCARS.TXT if it is still wrong -- Twinsen drives his own car there, never a body that isn't the island's car
    // (and that isn't mended: the island's car is missing, as players have found the digger -- said to the player)
    private static (string Done, bool Ok) MendIslandCar(string gameDirectory, Files files, int island, bool remake, string lba1, Func<int, int, int, int, string?> wrong)
    {
        var said = "";
        if (island == RaceTrackCharacterCars.PolarIslandNumber
            && RaceTrackCharacterCars.Catalogue(gameDirectory).FirstOrDefault(e => e.Number == RaceTrackCharacterCars.DiggerNumber) is { } made
            && made.Small == made.Body + 1 && RaceTrackCharacterCars.RacerDrive(gameDirectory) is { } drive
            && wrong(island, made.Body, drive, made.Body + 2) is null)
        {
            RaceTrackCharacterCars.SetIslandCar(gameDirectory, island, made.Body, drive, RaceTrackCharacterCars.DiggerStoryAccel, made.Body + 2);
            return ($"pointed at the digger the build made (BODY.HQR entry {made.Body}, parked {made.Body + 2})", true);
        }
        if (remake && island == RaceTrackCharacterCars.PolarIslandNumber)
        {
            said = string.Join("; ", RaceTrackCharacterCars.InstallDigger(gameDirectory, lba1));
            files.Load();
            var path = Path.Combine(gameDirectory, RaceTrackCharacterCars.IslandCarsFile);
            var line = File.Exists(path) ? File.ReadAllLines(path).FirstOrDefault(l => l.StartsWith($"island_car={island} ")) : null;
            var v = line?["island_car=".Length..].Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(x => int.TryParse(x, out var k) ? k : -1).ToArray();
            if (v is { Length: >= 3 } && wrong(island, v[1], v[2], v.Length >= 5 ? v[4] : -1) is null) return ($"made again ({said})", true);
        }
        RaceTrackCharacterCars.SetIslandCar(gameDirectory, island, -1, 0, 0);
        return ($"not mended: {(File.Exists(Path.Combine(gameDirectory, RaceTrackCharacterCars.IslandCarsFile)) ? "its line taken out, " : "")}Twinsen drives his own car there{(said.Length > 0 ? $" (made again, still wrong: {said})" : "")}", false);
    }

    // ---- the race files

    // The race files' bodies and animations (race files, the race game's RACEGAME.TXT): each that the game can't find said. Only said: the
    // engine draws the buggy's own for each (RACEMOD.CPP: drive_as: no body, twinsen_body: the buggy has no body ...).
    public static Result RaceFiles(string gameDirectory, IEnumerable<string> raceFiles)
    {
        var result = new Result();
        var files = Files.Open(gameDirectory);
        if (files is null) { result.Add("the game folder", "BODY.HQR, ANIM.HQR or RESS.HQR isn't there", "not mended", false); return result; }
        var checkedLines = 0;
        foreach (var file in raceFiles.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (!File.Exists(file)) continue;
            var name = Path.GetFileName(file);
            foreach (var raw in File.ReadLines(file))
            {
                var eq = raw.IndexOf('=');
                if (eq <= 0 || raw.StartsWith('#')) continue;
                var key = raw[..eq];
                var value = raw[(eq + 1)..];
                foreach (var why in LineProblems(files, key, value))
                {
                    result.Add($"{name}'s {key}= line \"{(raw.Length > 90 ? raw[..90] + "..." : raw)}\"", why,
                        key is "drive_as" or "car" or "gridcar" or "twinsen_body" or "twinsen_casual" ? "said only (the game falls back to the buggy's own)" : "said only", false);
                }
                checkedLines++;
            }
        }
        result.Log.Insert(0, result.Problems.Count == 0 ? $"the race files' check: {checkedLines} lines -- every body and animation they name is there"
                                                         : $"the race files' check: {result.Problems.Count} problems:");
        return result;
    }

    private static int[] Numbers(string value, int most = 16) =>
        value.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(most).Select(x => int.TryParse(x, out var k) ? k : int.MinValue).TakeWhile(k => k != int.MinValue).ToArray();

    // What is wrong with a race file's (or the menu's) line, by its key
    private static IEnumerable<string> LineProblems(Files files, string key, string value)
    {
        var v = Numbers(value);
        string? Body(int i) => i < v.Length ? files.Body(v[i]) : null;
        string? Anim(int i) => i < v.Length ? files.Anim(v[i]) : null;
        string? Generic(int entity, int g, string what) => files.Entity(entity) is not { } e ? $"entity {entity} isn't in the entity table"
            : e.Bodies.Where(b => b.Generic == g).Select(b => (int?)b.Body).FirstOrDefault() is not { } body ? $"entity {entity} has no {what} {g}"
            : files.Body(body);
        string? GenericAnim(int entity, int g) => files.Entity(entity) is not { } e ? $"entity {entity} isn't in the entity table"
            : e.Anims.Where(a => a.Generic == g).Select(a => (int?)a.Anim).FirstOrDefault() is not { } anim ? $"entity {entity} has no animation {g}"
            : files.Anim(anim);
        switch (key)
        {
            // (drive_as=<BODY.HQR> <ANIM.HQR> [<BODY.HQR shrunk>])
            case "drive_as":
                if (v.Length >= 2) { if (Body(0) is { } a) yield return a; if (Anim(1) is { } b) yield return b; if (v.Length >= 3 && v[2] >= 0 && Body(2) is { } c) yield return c; }
                break;
            // (chase_car=<BODY.HQR> <ANIM.HQR> <entity>)
            case "chase_car":
                if (v.Length >= 3) { if (Body(0) is { } a) yield return a; if (Anim(1) is { } b) yield return b; if (files.Entity(v[2]) is null) yield return $"entity {v[2]} isn't in the entity table"; }
                break;
            // (haunt=<ghost BODY.HQR> <icon BODY.HQR>)
            case "haunt":
                if (v.Length >= 2) { if (Body(0) is { } a) yield return a; if (Body(1) is { } b) yield return b; }
                break;
            // (twinsen_body= / twinsen_casual=: his buggy's bodies, generic numbers of the buggy's entity -- 0 or 255 none)
            case "twinsen_body" or "twinsen_casual":
                foreach (var g in v.Take(3).Where(g => g is > 0 and < 255))
                    if (Generic(CitadelOverallsBuggyEntity, g, "body") is { } a) yield return a;
                break;
            // (hovercraft=<var> <island> <entity> <body> <parked> <anim> ...: generic numbers of the entity)
            case "hovercraft":
                if (v.Length >= 6)
                {
                    if (Generic(v[2], v[3], "body") is { } a) yield return a;
                    if (Generic(v[2], v[4], "body") is { } b) yield return b;
                    if (GenericAnim(v[2], v[5]) is { } c) yield return c;
                }
                break;
            // (marshal=<entity> <body> <ready> <raise> <drop> <wave> ...)
            case "marshal":
                if (v.Length >= 6)
                {
                    if (Generic(v[0], v[1], "body") is { } a) yield return a;
                    for (var k = 2; k < 6; k++) if (GenericAnim(v[0], v[k]) is { } b) yield return b;
                }
                break;
            // (the race game's menu: car= and gridcar= -- name|drive_as's numbers, or twinsen_body=...|stars|options, page=<BODY> <ANIM>)
            case "car" or "gridcar":
            {
                var parts = value.Split('|');
                if (parts.Length >= 2)
                {
                    if (parts[1].StartsWith("twinsen_body=")) { foreach (var p in LineProblems(files, "twinsen_body", parts[1]["twinsen_body=".Length..])) yield return p; }
                    else foreach (var p in LineProblems(files, "drive_as", parts[1])) yield return p;
                }
                foreach (var page in parts.Where(p => p.StartsWith("page=")))
                    foreach (var p in LineProblems(files, "drive_as", page["page=".Length..])) yield return p;
                break;
            }
        }
    }

    // (the hero's buggy's entity, whose bodies twinsen_body= names: Citadel.CitadelOveralls.BuggyEntity)
    private const int CitadelOverallsBuggyEntity = Citadel.CitadelOveralls.BuggyEntity;
}

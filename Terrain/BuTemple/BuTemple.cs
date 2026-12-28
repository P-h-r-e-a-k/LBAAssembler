using System.Buffers.Binary;
using System.IO;
using LBAAssembler.Assets;
using LBAAssembler.Grids;
using LBAAssembler.LbaScript;
using LBAAssembler.Maps;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain.BuTemple;

// The Temple of Bù built anew (the user, 2026-12-27: "Let's plan a full re-design of all areas of the temple of Bu, it needs to have a
// driveable path for Twinsen to go all the way through to a spaceport at the end. Let's roughly preserve the same overall footprint of
// the scenes but this doesn't have to be exact. Perhaps we add a busy spaceship repair station in the Esmer base" and "We don't need to
// keep any of the 10 things I approved previously, this needs to be a full re-design"; the plan of 2026-12-27, approved the same day).
// Three rooms laid from nothing in the game's three scenes, each on a grid and a block library of its own, every brick of them modelled,
// lit and drawn (BuRoom, BrickBake), driven through from the Desert's door to the freighter's hold by one road five cells wide that only
// ever goes down, a layer a cell, until the hold's own ramp:
//   - scene 10, the Temple Road: three terraces of the old temple (BuTemple.Road.cs);
//   - scene 11, the Undercroft: the Esmers' cargo road under it (BuTemple.Undercroft.cs);
//   - scene 12, Bù Yard and the Launch Bay: the Esmers' repair yard, built round the freighter Moonhauler (BuTemple.Yard.cs).
// The scenes keep their numbers (the Desert's door, the well, the baths' passage, drive_in=, the saves), nothing else of the game's: no
// actor, zone, point or brick. The game's own grids stay in LBA_BKG.HQR, unused.
internal static partial class BuTemple
{
    public const int RoadScene = 10, UndercroftScene = 11, YardScene = 12;
    // the scenes outside that lead in: the Desert's (and its unused twin), the roof's well, the baths' passage, the game's spaceship
    public const int DesertScene = 67, DesertTwin = 206, WellScene = 127, PassageScene = 32, SpaceshipScene = 114;

    public static List<string> Install(string gameDirectory)
    {
        var log = new List<string>();
        try { return Build(gameDirectory, log); }
        catch (Exception e) when (e is InvalidDataException or IOException or InvalidOperationException or ArgumentException or IndexOutOfRangeException)
        {
            log.Add($"WARNING: the Temple of Bù's rooms left out: {e.Message}");
            return log;
        }
    }

    private static List<string> Build(string gameDirectory, List<string> log)
    {
        var scenePath = Path.Combine(gameDirectory, "SCENE.HQR");
        var bkgPath = Path.Combine(gameDirectory, "LBA_BKG.HQR");
        var store = new SceneStore(SceneGame.Lba2, gameDirectory);
        var rooms = new[] { RoadScene, UndercroftScene, YardScene };
        if (rooms.Any(s => !store.SceneExists(s))) { log.Add("WARNING: the Temple of Bù's rooms left out: no scene 10, 11 or 12"); return log; }
        var scenes = HqrFile.Parse(File.ReadAllBytes(scenePath));

        var bkg = HqrFile.Parse(File.ReadAllBytes(bkgPath));
        var header = new MapBricks.BkgHeader(bkg.Read(0));
        var table = bkg.Read(header.Brk + header.MaxBrk);
        byte[]? Brick(int b) => b >= 0 && b < header.MaxBrk && !bkg.IsEmpty(header.Brk + b) ? bkg.Read(header.Brk + b) : null;
        // the colours the rooms are drawn in: those the game's own three rooms' bricks use, in the palette the rooms are shown in
        var raws = rooms.ToDictionary(s => s, s => bkg.Read(header.Gri + table[s * 2 + 1]));
        var types = rooms.ToDictionary(s => s, s => table[s * 2]);
        var own = new List<GphImage>();
        var sounds = new Dictionary<int, int>();
        foreach (var s in rooms)
        {
            var library = bkg.Read(header.Bll + raws[s][0]);
            var tally = new Dictionary<int, int>();
            foreach (var e in Enumerable.Range(1, GridPaint.BlockCount(library)).SelectMany(b => GridPaint.Entries(library, b)))
            {
                if (e.Brick >= 0 && Brick(e.Brick) is { Length: >= 4 } bytes) own.Add(GphImage.Decode(bytes));
                if (e.Shape == 1 && e.Sound != 0) tally[e.Sound] = tally.GetValueOrDefault(e.Sound) + 1;
            }
            // (its floors' sound under a foot: the one most of the game's room's solid cells have)
            sounds[s] = tally.Count == 0 ? 0 : tally.MaxBy(t => t.Value).Key;
        }
        var palette = HqrArchive.Open(Path.Combine(gameDirectory, "RESS.HQR")).Read(0);
        var colours = new BrickBake.Colours(palette, own);

        var firstLibrary = header.Brk - header.Bll;
        if (firstLibrary + rooms.Length > 256) { log.Add("WARNING: the Temple of Bù's rooms left out: LBA_BKG.HQR has no room for three more block libraries"); return log; }
        foreach (var _ in rooms) { bkg.InsertAt(header.Brk, new byte[4]); header.Brk += 1; }
        var before = header.MaxBrk;
        int AddBrick(byte[] bytes)
        {
            if (header.MaxBrk + 1 > MapBricks.RaceEngineMaxBricks) throw new InvalidDataException($"LBA_BKG.HQR has {MapBricks.RaceEngineMaxBricks} bricks already: the engine holds no more.");
            bkg.InsertAt(header.Brk + header.MaxBrk, bytes);
            header.MaxBrk += 1;
            return header.MaxBrk - 1;
        }

        // ---- the props' bodies, the lines, the rooms themselves
        var cast = new Cast(gameDirectory, store, log);
        var built = new[] { Road(cast), Undercroft(cast), Yard(cast) };
        var grids = new Dictionary<int, byte[]>();
        var libraries = new Dictionary<int, byte[]>();
        foreach (var room in built)
        {
            var laid = room.Lay(colours, sounds[room.Scene], AddBrick);
            grids[room.Scene] = Lba2GridBackend.FromLba1Shape(raws[room.Scene], laid.GridShape);
            libraries[room.Scene] = laid.Library;
            log.Add($"the Temple of Bù's {room.Name} (scene {room.Scene}): {room.Shapes.Count} shapes and {room.Lamps.Count} lamps drawn into {laid.Cells} cells in {laid.Seconds:0.0} s, " +
                    $"{laid.Bricks} bricks of its own, {laid.Kinds} kinds of cell, {laid.Firm.Count} cells closed under what stands in them, its grid {laid.GridShape.Length} bytes");
        }
        for (var k = 0; k < rooms.Length; k++)
        {
            var library = libraries[rooms[k]];
            bkg.SetStored(header.Bll + firstLibrary + k, library);
            if (header.MaxBll < (uint)library.Length) header.MaxBll = (uint)library.Length;
        }

        var records = new Dictionary<int, byte[]>();
        foreach (var room in built)
        {
            var record = BuildScene(room, store, log);
            if (record is null) return log;
            records[room.Scene] = record;
        }

        // ---- saved: the grids after the others, the scenes in their slots
        var gridNumbers = new Dictionary<int, int>();
        for (var k = 0; k < rooms.Length; k++)
        {
            var gridNumber = header.Grm - header.Gri;
            if (gridNumber > 255) { log.Add("WARNING: the Temple of Bù's rooms left out: LBA_BKG.HQR has 256 grids already"); return log; }
            var grid = grids[rooms[k]];
            var library = libraries[rooms[k]];
            grid[0] = (byte)(firstLibrary + k);
            bkg.InsertAt(header.Grm, grid);
            header.Grm += 1; header.Bll += 1; header.Brk += 1;
            if (header.MaxGri < (uint)grid.Length) header.MaxGri = (uint)grid.Length;
            var (brickBytes, usedBricks) = MapBricks.UsedBrickBytes(grid, library, b => b < header.MaxBrk && !bkg.IsEmpty(header.Brk + b) ? BinaryPrimitives.ReadUInt32LittleEndian(bkg.ExtentOf(header.Brk + b)) : 0);
            if (header.MaxBrickCube < (uint)((usedBricks + 1) * 4 + brickBytes)) header.MaxBrickCube = (uint)((usedBricks + 1) * 4 + brickBytes);
            if (header.MaxMaskCube < (uint)((usedBricks + 1) * 4 + brickBytes + usedBricks * 64)) header.MaxMaskCube = (uint)((usedBricks + 1) * 4 + brickBytes + usedBricks * 64);
            gridNumbers[rooms[k]] = gridNumber;
        }
        bkg.SetStored(0, header.Bytes);
        table = bkg.Read(header.Brk + header.MaxBrk);
        foreach (var s in rooms) { table[s * 2] = types[s]; table[s * 2 + 1] = (byte)gridNumbers[s]; }
        bkg.SetStored(header.Brk + header.MaxBrk, table);
        foreach (var s in rooms)
        {
            scenes.SetStored(s + 1, records[s]);
            if (records[s].Length > BinaryPrimitives.ReadInt32LittleEndian(scenes.Read(0)))
            { var size = new byte[4]; BinaryPrimitives.WriteInt32LittleEndian(size, records[s].Length); scenes.SetStored(0, size); }
        }
        new FileTransaction().Write(bkgPath, bkg.ToBytes()).Write(scenePath, scenes.ToBytes()).Commit();
        log.Add($"the Temple of Bù: scenes {string.Join(", ", rooms.Select(s => $"{s} (grid {gridNumbers[s]})"))}, libraries {firstLibrary}-{firstLibrary + rooms.Length - 1}, " +
                $"{header.MaxBrk - before} bricks drawn ({header.MaxBrk} of {MapBricks.RaceEngineMaxBricks} in the file now)");

        // ---- the ways in from outside
        WaysIn(store, log);
        return log;
    }

    // ---- a room's scene: the game's own header (its island, its light), Twinsen and the engine's penguin's slot, everything else new
    private static byte[]? BuildScene(BuRoom room, SceneStore store, List<string> log)
    {
        var model = store.Load(room.Scene).Clone();
        model.Actors.RemoveRange(1, model.Actors.Count - 1);
        model.Zones.Clear();
        model.TrackPoints.Clear();
        var hero = model.Hero;
        (hero.X, hero.Y, hero.Z, hero.Beta) = room.Start;
        hero.Life = new byte[] { 0 }; hero.Track = new byte[] { 0 };
        SceneOps.AddActor(model, RaceTrackScenes.InvisibleHelper(room.Start.X, room.Start.Y, room.Start.Z));
        foreach (var p in room.Points) SceneOps.AddTrackPoint(model, p);
        foreach (var z in room.Zones) model.Zones.Add(z);
        var tags = new Dictionary<string, int>();
        foreach (var c in room.Actors)
        {
            c.Actor.Life = new byte[] { 0 }; c.Actor.Track = new byte[] { 0 };
            var index = SceneOps.AddActor(model, c.Actor);
            if (c.Tag is not null) tags[c.Tag] = index;
        }
        // a car of the room's own, the island's car's actor: where Twinsen leaves it (BUGGY.CPP InitBuggy -- unseen while he drives it or
        // it is parked in another scene); it starts where the room does
        var islandCar = store.SceneExists(RaceTrackStory.CarFrom) ? store.Load(RaceTrackStory.CarFrom).Actors.FirstOrDefault(a => a.Entity == RaceTrackStory.CarEntity) : null;
        var carIndex = -1;
        if (islandCar is null) log.Add($"WARNING: the Temple of Bù's {room.Name}: no car of its own, scene {RaceTrackStory.CarFrom} has none (entity {RaceTrackStory.CarEntity})");
        else
        {
            var car = islandCar.Clone();
            (car.X, car.Y, car.Z, car.Beta) = room.Start;
            car.Life = new byte[] { 0 }; car.Track = new byte[] { 0 };
            carIndex = SceneOps.AddActor(model, car);
            tags["car"] = carIndex;
        }
        if (model.Actors.Count > SceneValidator.MaxObjects) { log.Add($"WARNING: the Temple of Bù's {room.Name} left out: {model.Actors.Count} actors, the engine's scene holds {SceneValidator.MaxObjects}"); return null; }
        string Fill(string script) => System.Text.RegularExpressions.Regex.Replace(script, @"\{a:([^}]+)\}", m =>
            tags.TryGetValue(m.Groups[1].Value, out var i) ? i.ToString() : throw new InvalidDataException($"the Temple of Bù's {room.Name}: no actor tagged {m.Groups[1].Value}"));
        var scripts = SceneScripts.Load(SceneSerializer.Write(model), room.Scene);
        scripts.SetText(0, ScriptKind.Life, Fill(room.HeroLife)); scripts.SetText(0, ScriptKind.Track, BuRoom.Stop);
        scripts.SetText(1, ScriptKind.Life, BuRoom.Still); scripts.SetText(1, ScriptKind.Track, BuRoom.Stop);
        for (var i = 0; i < room.Actors.Count; i++)
        {
            scripts.SetText(i + 2, ScriptKind.Life, Fill(room.Actors[i].Life));
            scripts.SetText(i + 2, ScriptKind.Track, Fill(room.Actors[i].Track));
        }
        if (carIndex >= 0) { scripts.SetText(carIndex, ScriptKind.Life, Fill(room.CarLife)); scripts.SetText(carIndex, ScriptKind.Track, BuRoom.Stop); }
        var result = scripts.Build();
        if (!result.Ok) { log.AddRange(result.Errors.Select(e => $"WARNING: the Temple of Bù's {room.Name} left out: {e}")); return null; }
        log.Add($"the Temple of Bù's {room.Name}: scene {room.Scene}, {model.Actors.Count} actors, {model.Zones.Count} zones, {model.TrackPoints.Count} points");
        return result.Record!;
    }

    // ---- the doors of the scenes outside that lead in, each to its new place (a door puts him at its Info point plus where in the
    // door's zone he stood)
    private static void WaysIn(SceneStore store, List<string> log)
    {
        void Lead(int scene, int into, (int X, int Y, int Z) to, string what)
        {
            if (!store.SceneExists(scene)) { log.Add($"the Temple of Bù: no scene {scene} ({what})"); return; }
            var model = store.Load(scene);
            var doors = model.Zones.Where(z => z.Type == 0 && z.Num == into).ToList();
            if (doors.Count == 0) { log.Add($"the Temple of Bù: scene {scene} ({what}) has no door into scene {into}"); return; }
            foreach (var z in doors) (z.Info[0], z.Info[1], z.Info[2]) = (to.X, to.Y, to.Z);
            store.SaveMany(new List<SceneChange> { new(scene, model, null) }, allowErrors: true);
            log.Add($"the Temple of Bù: scene {scene} ({what}) leads into scene {into} at ({to.X}, {to.Y}, {to.Z})");
        }
        Lead(DesertScene, RoadScene, DesertArrival, "the Desert's door");
        Lead(DesertTwin, RoadScene, DesertArrival, "the Desert's door's unused twin");
        Lead(WellScene, RoadScene, WellArrival, "the well in the roof");
        Lead(PassageScene, YardScene, PassageArrival, "the passage from the baths");
        Lead(SpaceshipScene, YardScene, SpaceshipArrival, "the game's spaceship's inside, which nothing leads into");
    }
}

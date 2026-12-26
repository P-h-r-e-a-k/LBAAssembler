using System.Buffers.Binary;
using System.IO;
using LBAAssembler.Assets;
using LBAAssembler.Grids;
using LBAAssembler.Lba1;
using LBAAssembler.LbaScript;
using LBAAssembler.Maps;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain.Library;

// Dottie's Reading Room: the School of Magic's training room (scene 33, through the door at the back of the hall, scene 27 -- the blowgun's
// targets and the training's script gone) made the School's small library, stop 10 of the coffee flask hunt (RaceTrackStory.CoffeeHunt; the
// user, 2026-12-21, on the plan's v3: "Let's start please"; the plan: "School of Magic, room 33 REMODELLED into a small cosy library | a
// book with a coffee ring on its cover"). One room laid anew in the scene's own slot, on its own header (its light, its palette, its
// island), a grid of its own on the School's block library and a few blocks of its own.
// Until 2026-12-26 it was a panelled parlour of our own bodies -- a fireplace, armchairs, rugs, green paper: "looks a bit busy, a lot of the
// objects render very flat, and it doesn't really blend in to the rest of the school of magic" (the user). Now:
//   - the room is laid from the hall's own bricks (DottieLibrary.Room), its bookcases and the table's books drawn into bricks of the same
//     kind (DottieLibrary.Cases, BrickBake); nothing in it is a body but THE book;
//   - THE book (BookActor) on the table's east end: "Rally Pace Notes for Beginners" with a coffee ring on its cover and the
//     corner of Dottie's note 11 showing from it. Action facing it (the hero's own script, the game's distance_message: what he faces,
//     near): before the hunt reaches it, its title; at stop 10 (HuntNotes 10) the note found -- his line, then the hunt's variable 382
//     set to 11 and 389 to 1, the engine showing the note itself from the shared texts as if read from Dottie's book; after it, that the
//     note's in his pocket (the book's body without the note's corner from then on);
//   - the hall's side: the door into here opens whenever Twinsen stands before it (the training room's door opened only on his way back
//     out of it, or for the Dean's lesson), he comes in on the floor's new height; a brass plaque by it, "Dottie's Reading Room" (Action
//     before it reads it).
internal static partial class DottieLibrary
{
    public const int Scene = 33, Hall = 27;
    // the Desert's text file (RaceTrackStory's DesertTexts)
    private const int DesertTexts = 5;
    // the palette the School is shown in (RESS.HQR)
    private const int RoomPalette = 42;
    // the School's block library, the retail game's (the hall and the training room; the hall may have the 1996 demo's own since, Demo96Rooms)
    private const int SchoolLibrary = 1, SchoolBlocks = 219;
    // the coffee flask hunt's variables (RaceTrackStory.CoffeeHunt): the last note Twinsen has; the engine's "show the note now" (it shows
    // note HuntNotes from the shared texts, as if read from Dottie's book, and puts this back to 0); this stop's note
    public const int HuntNotes = RaceTrackStory.HuntNotes, ShowNote = RaceTrackStory.PaceNoteShow, ThisNote = 11;

    private const int Size = 64, Height = 25;
    public const int FloorLayer = 1, FloorY = (FloorLayer + 1) * 256;
    // the floor's cells, inclusive; its edges (the back walls' faces west and north, the rims' inner edges east and south)
    public const int RoomX0 = 4, RoomX1 = 15, RoomZ0 = 6, RoomZ1 = 14;
    public const int WestFace = RoomX0 * 512, NorthFace = RoomZ0 * 512, EastEdge = (RoomX1 + 1) * 512, SouthEdge = (RoomZ1 + 1) * 512;
    // the walls' coping (over ten layers of wall), the rims' (a layer over the floor)
    public const int TopLayer = FloorLayer + 11, RimTop = FloorLayer + 1;
    // the doorway: cells DoorZ0..DoorZ1 of the east rim (x RoomX1 + 1), across from the hall's door (three cells wide too)
    public const int DoorZ0 = 9, DoorZ1 = 11;
    public static readonly (int X0, int X1, int Z0, int Z1) DoorZone = (EastEdge, EastEdge + 511, DoorZ0 * 512, (DoorZ1 + 1) * 512 - 1);
    // how far in from the doorway he comes (the hall's zone is 512 deep: he lands 280-790 inside the room's edge)
    private const int ComeIn = 280;

    // ---- THE book on the table's east end, its actor; how near (the game's distance_message: in front of him, within this) Action finds it
    public static readonly (int X, int Y, int Z) BookAt = ((TableX + TableWide) * 512 - 330, (TableTopLayer + 1) * 256, TableZ * 512 + 640);
    public const int BookActor = 2, BookReach = 1000;
    // the hall's plaque by its door into here (on the hall's west wall, x HallWall, facing east), and Action's zone before it
    public const int HallWall = 11264, PlaqueZ = 6912;

    // (an actor's flag: never pre-clipped)
    internal const uint NoPreClip = 1u << 19;
    internal const string Still = "void comportement_0()\n{\n}\n", Stop = "label(0);\nstop();\n";

    public static List<string> Install(string gameDirectory)
    {
        var log = new List<string>();
        try { return Build(gameDirectory, log); }
        catch (Exception e) when (e is InvalidDataException or IOException or InvalidOperationException or ArgumentException or IndexOutOfRangeException)
        {
            log.Add($"Dottie's Reading Room left out: {e.Message}");
            return log;
        }
    }

    private static List<string> Build(string gameDirectory, List<string> log)
    {
        var scenePath = Path.Combine(gameDirectory, "SCENE.HQR");
        var bkgPath = Path.Combine(gameDirectory, "LBA_BKG.HQR");
        var store = new SceneStore(SceneGame.Lba2, gameDirectory);
        if (!store.SceneExists(Scene) || !store.SceneExists(Hall)) { log.Add($"Dottie's Reading Room left out: no scene {Scene} or {Hall}"); return log; }
        var hallDoor = store.Load(Hall).Zones.FirstOrDefault(z => z.Type == 0 && z.Num == Scene);
        if (hallDoor is null) { log.Add($"Dottie's Reading Room left out: the School's hall (scene {Hall}) has no door into scene {Scene}"); return log; }
        var scenes = HqrFile.Parse(File.ReadAllBytes(scenePath));

        log.AddRange(LibraryProps.Install(gameDirectory));
        var propEntity = LibraryProps.Entity(gameDirectory);
        if (propEntity < 0) { log.Add("Dottie's Reading Room left out: its bodies could not be made"); return log; }

        // ---- the grid: the training room's, emptied, the room laid in a copy of it; its library the hall's, copied, its own blocks added
        var bkg = HqrFile.Parse(File.ReadAllBytes(bkgPath));
        var header = new MapBricks.BkgHeader(bkg.Read(0));
        var table = bkg.Read(header.Brk + header.MaxBrk);
        var type = table[Scene * 2];
        var raw = bkg.Read(header.Gri + table[Scene * 2 + 1]);
        var shape = Lba2GridBackend.ToLba1Shape(raw);
        var was = Lba1GridCodec.Decode(shape);
        var firstLibrary = header.Brk - header.Bll;
        if (firstLibrary + 1 > 256) { log.Add("Dottie's Reading Room left out: LBA_BKG.HQR has no room for another block library"); return log; }
        var library = bkg.Read(header.Bll + SchoolLibrary);
        if (LibraryCount(library) != SchoolBlocks) { log.Add($"Dottie's Reading Room left out: LBA_BKG.HQR's library {SchoolLibrary} has {LibraryCount(library)} blocks, not the School's {SchoolBlocks}"); return log; }
        bkg.InsertAt(header.Brk, library);
        header.Brk += 1;
        byte[]? Brick(int b) => b >= 0 && b < header.MaxBrk && !bkg.IsEmpty(header.Brk + b) ? bkg.Read(header.Brk + b) : null;
        int AddBrick(byte[] bytes)
        {
            if (header.MaxBrk + 1 > MapBricks.RaceEngineMaxBricks) throw new InvalidDataException($"LBA_BKG.HQR has {MapBricks.RaceEngineMaxBricks} bricks already: the engine holds no more.");
            bkg.InsertAt(header.Brk + header.MaxBrk, bytes);
            header.MaxBrk += 1;
            return header.MaxBrk - 1;
        }
        var (grid, note) = LayRoom(was, raw, shape, ref library, Brick, AddBrick, IslandMapRenderer.LoadPaletteEntry(gameDirectory, RoomPalette));
        log.Add($"{note}; its library {LibraryCount(library)} blocks, {SchoolBlocks} of them the School's");
        bkg.SetStored(header.Bll + firstLibrary, library);
        if (header.MaxBll < (uint)library.Length) header.MaxBll = (uint)library.Length;

        // ---- the lines into the Desert's text file; the scene
        var firstLine = RaceTrackStory.GroupB.AddLines(gameDirectory, DesertTexts, Lines, log, "Dottie's Reading Room's");
        var record = BuildScene(store, propEntity, hallDoor, l => firstLine + (int)l, log);
        if (record is null) return log;

        // ---- saved: the grid after the others, the scene in its slot
        var gridNumber = header.Grm - header.Gri;
        if (gridNumber > 255) { log.Add("Dottie's Reading Room left out: LBA_BKG.HQR has 256 grids already"); return log; }
        grid[0] = (byte)firstLibrary;
        bkg.InsertAt(header.Grm, grid);
        header.Grm += 1; header.Bll += 1; header.Brk += 1;
        if (header.MaxGri < (uint)grid.Length) header.MaxGri = (uint)grid.Length;
        var (brickBytes, usedBricks) = MapBricks.UsedBrickBytes(grid, library, b => b < header.MaxBrk && !bkg.IsEmpty(header.Brk + b) ? BinaryPrimitives.ReadUInt32LittleEndian(bkg.ExtentOf(header.Brk + b)) : 0);
        if (header.MaxBrickCube < (uint)((usedBricks + 1) * 4 + brickBytes)) header.MaxBrickCube = (uint)((usedBricks + 1) * 4 + brickBytes);
        if (header.MaxMaskCube < (uint)((usedBricks + 1) * 4 + brickBytes + usedBricks * 64)) header.MaxMaskCube = (uint)((usedBricks + 1) * 4 + brickBytes + usedBricks * 64);
        bkg.SetStored(0, header.Bytes);
        table = bkg.Read(header.Brk + header.MaxBrk);
        table[Scene * 2] = type; table[Scene * 2 + 1] = (byte)gridNumber;
        bkg.SetStored(header.Brk + header.MaxBrk, table);
        var entry = Scene + 1;
        scenes.SetStored(entry, record);
        if (record.Length > BinaryPrimitives.ReadInt32LittleEndian(scenes.Read(0)))
        { var size = new byte[4]; BinaryPrimitives.WriteInt32LittleEndian(size, record.Length); scenes.SetStored(0, size); }
        new FileTransaction().Write(bkgPath, bkg.ToBytes()).Write(scenePath, scenes.ToBytes()).Commit();
        log.Add($"Dottie's Reading Room: scene {Scene} (grid {gridNumber}), library {firstLibrary}, its book's entity {propEntity}, the book actor {BookActor} at ({BookAt.X}, {BookAt.Z})");

        // ---- the hall's side: its door, its plaque
        HallSide(gameDirectory, propEntity, firstLine + (int)Line.Plaque, log);
        return log;
    }

    // ---- the scene: the training room's header, the hero and the engine's penguin slot (actor 1) kept, everything else new
    private static byte[]? BuildScene(SceneStore store, int propEntity, SceneZoneModel hallDoor, Func<Line, int> say, List<string> log)
    {
        var model = store.Load(Scene).Clone();
        // (the training's whooshes gone: the room is quiet)
        foreach (var slot in model.Ambient) { slot.Sample = -1; slot.Repeat = 1; slot.Round = 0; slot.Frequency = 4096; slot.Volume = 110; }
        if (model.Actors.Count > 2) model.Actors.RemoveRange(2, model.Actors.Count - 2);
        var camera = model.Zones.FirstOrDefault(z => z.Type == 1);
        model.Zones.Clear();
        model.TrackPoints.Clear();
        var texts = new Dictionary<int, (string Life, string Track)>();
        var hero = model.Hero;
        (hero.X, hero.Y, hero.Z, hero.Beta) = (EastEdge - 500, FloorY, (DoorZ0 + DoorZ1 + 1) * 256, 3072);
        hero.Life = new byte[] { 0 }; hero.Track = new byte[] { 0 };
        SceneOps.AddTrackPoint(model, new SceneTrackPoint(EastEdge - 500, FloorY, (DoorZ0 + DoorZ1 + 1) * 256));

        // the camera: the whole room in one view, its middle over the floor's
        camera ??= new SceneZoneModel { Type = 1, Num = 0, Info = new[] { 0, 0, 0, 0, 0, 0, 0, 1 } };
        (camera.X0, camera.X1, camera.Y0, camera.Y1, camera.Z0, camera.Z1) = (0, Size * 512 - 1, 0, FloorY + 3000, 0, Size * 512 - 1);
        camera.Info[0] = (WestFace + EastEdge) / 2 / 512; camera.Info[1] = FloorLayer + 3; camera.Info[2] = (NorthFace + SouthEdge) / 2 / 512;
        model.Zones.Add(camera);
        // the doorway's zone: back out into the hall before its door, walking east as he went (no turn); his place along the doorway kept,
        // his height over the zone's foot carried over onto the hall's floor (its door zone's foot)
        const int zoneFoot = FloorY - 100;
        model.Zones.Add(new SceneZoneModel
        {
            Type = 0, Num = Hall, X0 = DoorZone.X0, X1 = DoorZone.X1, Z0 = DoorZone.Z0, Z1 = DoorZone.Z1, Y0 = zoneFoot, Y1 = FloorY + 1500,
            Info = new[] { hallDoor.X1 + 136, hallDoor.Y0 + 10 - (FloorY - zoneFoot), hallDoor.Z0 + ((hallDoor.Z1 - hallDoor.Z0) - (DoorZone.Z1 - DoorZone.Z0)) / 2, 0, 0, 0, 0, 1 },
        });

        // THE book, the room's only body
        var thing = Citadel.CitadelProps.Actor(LibraryProps.CoffeeBook, BookAt.X, BookAt.Y, BookAt.Z, 0);
        thing.Entity = propEntity; thing.Life = new byte[] { 0 }; thing.Track = new byte[] { 0 };
        thing.Flags |= NoPreClip;
        var book = SceneOps.AddActor(model, thing);
        if (book != BookActor) { log.Add($"Dottie's Reading Room left out: the book is actor {book}, not {BookActor}"); return null; }

        // ---- THE book: without the note's corner once he has it
        texts[book] = ($@"void comportement_0()
{{
    if ({ThisNote} <= var_game({HuntNotes}))
    {{
        body({LibraryProps.CoffeeBookRead});
        set_comportement(comportement_2);
    }}
    else
    {{
        set_comportement(comportement_1);
    }}
}}

void comportement_1()
{{
    if ({ThisNote} <= var_game({HuntNotes}))
    {{
        body({LibraryProps.CoffeeBookRead});
        set_comportement(comportement_2);
    }}
}}

void comportement_2()
{{
}}
", Stop);

        // ---- Twinsen: Action facing the book. Before stop 10 its title; at stop 10 the note -- his line, then the note given as every stop
        // gives one (RaceTrackStory's NoteGiven: the hunt's last note 11, then ShowNote 1, last -- the engine shows note HuntNotes and puts
        // ShowNote back to 0); after, it's had
        texts[0] = ($@"void comportement_0()
{{
    swif (1 == action())
    {{
        if ({BookReach} > distance_message({BookActor}))
        {{
            if ({ThisNote - 1} == var_game({HuntNotes}))
            {{
                message({say(Line.NoteFound)});
                {RaceTrackStory.LibraryNoteGiven(ThisNote)}
            }}
            else
            {{
                if ({ThisNote - 1} < var_game({HuntNotes}))
                {{
                    message({say(Line.NoteHad)});
                }}
                else
                {{
                    message({say(Line.Title)});
                }}
            }}
        }}
    }}
}}
", Stop);

        if (model.Actors.Count > SceneValidator.MaxObjects) { log.Add($"Dottie's Reading Room left out: {model.Actors.Count} actors, the engine's scene holds {SceneValidator.MaxObjects}"); return null; }
        var built = SceneScripts.Load(SceneSerializer.Write(model), Scene);
        foreach (var (actor, (life, track)) in texts) { built.SetText(actor, ScriptKind.Life, life); built.SetText(actor, ScriptKind.Track, track); }
        var result = built.Build();
        if (!result.Ok) { log.AddRange(result.Errors.Select(e => $"Dottie's Reading Room left out: {e}")); return null; }
        log.Add($"Dottie's Reading Room: scene {Scene}, {model.Actors.Count} actors");
        return result.Record!;
    }

    // ---- the School's hall (scene 27): its door into here opens whenever Twinsen stands before it (the door's two halves, actors of the
    // game's, waited for the hall's variable 2 as well, set only as he came back out of the training room or by the Dean for a lesson); he
    // comes in on the room's floor (it is a layer higher than the training room's), a little inside its doorway; a brass plaque by the
    // door, Action before it reads it
    private static void HallSide(string gameDirectory, int propEntity, int plaqueLine, List<string> log)
    {
        var store = new SceneStore(SceneGame.Lba2, gameDirectory);
        RaceTrackStory.GroupB.EditScene(store, Hall, log, $"the School's hall: its door into Dottie's Reading Room (scene {Scene}) open to Twinsen, its plaque", model =>
        {
            var door = model.Zones.First(z => z.Type == 0 && z.Num == Scene);
            door.Info[0] = EastEdge - ComeIn - (door.X1 - door.X0);
            door.Info[1] = FloorY + 10;
            door.Info[2] = DoorZone.Z0 + ((DoorZone.Z1 - DoorZone.Z0) - (door.Z1 - door.Z0)) / 2;
            var floor = door.Y0;
            var plaque = Citadel.CitadelProps.Actor(LibraryProps.Plaque, HallWall, floor, PlaqueZ, 1024);
            plaque.Entity = propEntity; plaque.Life = new byte[] { 0 }; plaque.Track = new byte[] { 0 };
            var plaqueActor = SceneOps.AddActor(model, plaque);
            model.Zones.Add(new SceneZoneModel
            {
                Type = 5, Num = plaqueLine, X0 = HallWall, X1 = HallWall + 700, Y0 = floor - 100, Y1 = floor + 1800, Z0 = PlaqueZ - 300, Z1 = PlaqueZ + 300,
                // (read facing west, towards the wall: the zone's west edge's corners -- OBJECT.CPP GereZoneMessage's 8)
                Info = new[] { 12, 0, 8, 0, 0, 0, 0, 1 },
            });
            return scripts =>
            {
                const string waited = "0 == zone_obj(0) && 1 == var_cube(2)";
                var halves = 0;
                for (var a = 0; a < scripts.ActorCount; a++)
                {
                    string life;
                    try { life = scripts.GetText(a, ScriptKind.Life); } catch (InvalidOperationException) { continue; }
                    if (!life.Contains(waited)) continue;
                    scripts.SetText(a, ScriptKind.Life, life.Replace(waited, "0 == zone_obj(0)"));
                    halves++;
                }
                if (halves != 2) throw new InvalidDataException($"the training room's door: {halves} halves wait for the hall's variable 2, not 2");
                scripts.SetText(plaqueActor, ScriptKind.Life, Still);
                scripts.SetText(plaqueActor, ScriptKind.Track, Stop);
            };
        });
    }

    // ---- block libraries (BallroomRoom's): a table of offsets, each block's entry its size and per cell its shape, sound and brick + 1
    private static int LibraryCount(byte[] library) => library.Length < 4 ? 0 : (int)(BinaryPrimitives.ReadUInt32LittleEndian(library) / 4);
    private static byte[] AppendEntry(byte[] library, byte[] entry)
    {
        var count = LibraryCount(library);
        var body = library.AsSpan(count * 4).ToArray();
        var result = new byte[(count + 1) * 4 + body.Length + entry.Length];
        for (var i = 0; i < count; i++) BinaryPrimitives.WriteUInt32LittleEndian(result.AsSpan(i * 4), BinaryPrimitives.ReadUInt32LittleEndian(library.AsSpan(i * 4)) + 4);
        BinaryPrimitives.WriteUInt32LittleEndian(result.AsSpan(count * 4), (uint)((count + 1) * 4 + body.Length));
        body.CopyTo(result, (count + 1) * 4);
        entry.CopyTo(result, (count + 1) * 4 + body.Length);
        return result;
    }
}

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
// targets and the training's script gone) made a small cosy library, stop 10 of the coffee flask hunt (RaceTrackStory.CoffeeHunt; the
// user, 2026-12-21, on the plan's v3: "Let's start please"; the plan: "School of Magic, room 33 REMODELLED into a small cosy library | a
// book with a coffee ring on its cover"). One room laid anew in the scene's own slot, on its own header (its light, its palette, its
// island), a grid and a block library of its own (every block painted, DottieLibrary.Floors), its things on an entity of their own
// (LibraryProps):
//   - the floor oak parquet in a basket weave, a stone hearth before the fire, a red Persian rug before it under the fireside chairs, a
//     blue one under the reading table; the fire's, the lamps' and the window's light pooled on it;
//   - the walls, north and west: an oak skirting, a panelled oak dado and its rail, green striped paper, a picture rail and a cream
//     cornice; the open sides south and east (towards the camera) a low oak rim, the doorway a gap in the east one, a post either side;
//   - the north wall: a bookcase, the fireplace -- its fire lit, Dottie's rally cup on the mantel, her rally map over it -- a bookcase, a
//     fern in the corner by the door; the west wall: two bookcases (the second with its ladder), the leaded window and its seat, a third;
//   - by the fire a wing chair and a club chair, the coffee table between them, a footstool, the standard lamp; the reading table under
//     the window's light with its banker's lamp, its books, its two chairs; the globe in the corner;
//   - THE book (BookActor) on the reading table's east end: "Rally Pace Notes for Beginners" with a coffee ring on its cover and the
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
    // the coffee flask hunt's variables (RaceTrackStory.CoffeeHunt): the last note Twinsen has; the engine's "show the note now" (it shows
    // note HuntNotes from the shared texts, as if read from Dottie's book, and puts this back to 0); this stop's note
    public const int HuntNotes = RaceTrackStory.HuntNotes, ShowNote = RaceTrackStory.PaceNoteShow, ThisNote = 11;

    private const int Size = 64, Height = 25;
    public const int FloorLayer = 1, FloorY = (FloorLayer + 1) * 256;
    // the floor's cells, inclusive; its edges (the back walls' faces west and north, the rims' inner edges east and south)
    public const int RoomX0 = 4, RoomX1 = 13, RoomZ0 = 6, RoomZ1 = 15;
    public const int WestFace = RoomX0 * 512, NorthFace = RoomZ0 * 512, EastEdge = (RoomX1 + 1) * 512, SouthEdge = (RoomZ1 + 1) * 512;
    // the walls' top layer (10 over the floor: 2,560), the rims from a layer under the floor to one over it
    public const int TopLayer = FloorLayer + 10, RimFoot = FloorLayer - 1, RimTop = FloorLayer + 1;
    // the doorway: cells DoorZ0..DoorZ1 of the east rim (x RoomX1 + 1), across from the hall's door (its zone z 4,608-6,143 brings him in
    // along 4,096-5,631)
    public const int DoorZ0 = 8, DoorZ1 = 10;
    public static readonly (int X0, int X1, int Z0, int Z1) DoorZone = (EastEdge, EastEdge + 511, DoorZ0 * 512, (DoorZ1 + 1) * 512 - 1);
    // how far in from the doorway he comes (the hall's zone is 512 deep: he lands 280-790 inside the room's edge)
    private const int ComeIn = 280;

    // ---- where things are (units). The reading table's middle; THE book on its east end (LibraryProps.BookDX, BookDZ from it), its actor;
    // how near (the game's distance_message: in front of him, within this) Action finds it
    public static readonly (int X, int Z) Table = (4300, 6900);
    public static readonly (int X, int Y, int Z) BookAt = (Table.X + LibraryProps.BookDX, FloorY, Table.Z + LibraryProps.BookDZ);
    public const int BookActor = 4, BookReach = 1000;
    public const int FireX = 4608;
    public static readonly (int X, int Z) WingChair = (3500, 4300), ClubChair = (5750, 4300), SideTable = (4620, 4550), Footstool = (4060, 3990),
        FloorLamp = (2660, 3720), Globe = (2450, 7910), Plant = (6800, 3420), ChairNorth = (4000, 6250), ChairWest = (3150, 6900);
    public const int WindowZ = 5872;
    // the hall's plaque by its door into here (on the hall's west wall, x HallWall, facing east), and Action's zone before it
    public const int HallWall = 11264, PlaqueZ = 6912;

    // (actor flags: drawn into the background as bricks are; never pre-clipped)
    internal const uint ObjBackground = 1u << 13, NoPreClip = 1u << 19;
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

        // ---- the grid: the training room's, emptied, the room laid in a copy, a library of its own (every block painted)
        var bkg = HqrFile.Parse(File.ReadAllBytes(bkgPath));
        var header = new MapBricks.BkgHeader(bkg.Read(0));
        var table = bkg.Read(header.Brk + header.MaxBrk);
        var type = table[Scene * 2];
        var raw = bkg.Read(header.Gri + table[Scene * 2 + 1]);
        var shape = Lba2GridBackend.ToLba1Shape(raw);
        var was = Lba1GridCodec.Decode(shape);
        var firstLibrary = header.Brk - header.Bll;
        if (firstLibrary + 1 > 256) { log.Add("Dottie's Reading Room left out: LBA_BKG.HQR has no room for another block library"); return log; }
        var oldLibrary = bkg.Read(header.Bll + raw[0]);
        bkg.InsertAt(header.Brk, oldLibrary);
        header.Brk += 1;
        byte[]? Brick(int b) => b >= 0 && b < header.MaxBrk && !bkg.IsEmpty(header.Brk + b) ? bkg.Read(header.Brk + b) : null;
        int AddBrick(byte[] bytes)
        {
            if (header.MaxBrk + 1 > MapBricks.RaceEngineMaxBricks) throw new InvalidDataException($"LBA_BKG.HQR has {MapBricks.RaceEngineMaxBricks} bricks already: the engine holds no more.");
            bkg.InsertAt(header.Brk + header.MaxBrk, bytes);
            header.MaxBrk += 1;
            return header.MaxBrk - 1;
        }
        // (the painted bricks' shape: the training room library's brick with the most pixels a cube's width across -- a whole cube)
        GphImage? cube = null;
        var seen = new HashSet<int>();
        for (var b = 1; b <= GridPaint.BlockCount(oldLibrary); b++)
            foreach (var e in GridPaint.Entries(oldLibrary, b))
                if (seen.Add(e.Brick) && Brick(e.Brick) is { Length: >= 4 } bytes && GphImage.Decode(bytes) is { Width: 48 } image &&
                    (cube is null || image.Opaque.Count(o => o) > cube.Opaque.Count(o => o)))
                    cube = image;
        if (cube is null) { log.Add("Dottie's Reading Room left out: the training room's library has no brick a cube's shape"); return log; }
        var library = Array.Empty<byte>();
        var painted = new Dictionary<string, int>();
        // (each block's footsteps: wood on the boards and the rugs, stone on the hearth -- the low nibble; no floor code, the high one)
        int Painted(string key, Func<ArcadeCarpet.BrickFace, float, float, byte> colour, int sound)
        {
            if (painted.TryGetValue(key, out var have)) return have;
            if (LibraryCount(library) >= 255) throw new InvalidDataException("the reading room's library is full (255 blocks): fewer grounds or shades");
            var brick = AddBrick(Citadel.CitadelMuseum.EncodeBrick(ArcadeCarpet.PaintBrick(cube, colour)));
            library = AppendEntry(library, new byte[] { 1, 1, 1, 1, (byte)(sound & 0x0F), (byte)((brick + 1) & 255), (byte)((brick + 1) >> 8) });
            return painted[key] = LibraryCount(library);
        }
        var (grid, note) = LayRoom(was, raw, shape, Painted);
        log.Add($"{note}; its library {LibraryCount(library)} blocks, all painted");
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
        log.Add($"Dottie's Reading Room: scene {Scene} (grid {gridNumber}), library {firstLibrary} ({painted.Count} painted blocks), props entity {propEntity}, the book actor {BookActor} at ({BookAt.X}, {BookAt.Z})");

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

        // the room's things: the table, what is on it and THE book first (a box shared, drawn in this order), then the rest
        var placed = 0;
        int Place(int generic, int x, int y, int z, int beta, bool backdrop = false)
        {
            var a = Citadel.CitadelProps.Actor(generic, x, y, z, beta);
            a.Entity = propEntity; a.Life = new byte[] { 0 }; a.Track = new byte[] { 0 };
            a.Flags |= NoPreClip;
            if (backdrop) a.Flags |= ObjBackground;
            var index = SceneOps.AddActor(model, a);
            texts[index] = (Still, Stop);
            placed++;
            return index;
        }
        Place(LibraryProps.ReadingTable, Table.X, FloorY, Table.Z, 0);
        Place(LibraryProps.TableTop, Table.X, FloorY, Table.Z, 0);
        var book = Place(LibraryProps.CoffeeBook, BookAt.X, BookAt.Y, BookAt.Z, 0);
        if (book != BookActor) { log.Add($"Dottie's Reading Room left out: the book is actor {book}, not {BookActor}"); return null; }
        // (the walls' things: drawn into the background -- nothing ever stands behind them)
        Place(LibraryProps.BookcaseN1, 3288, FloorY, NorthFace, 0, true);
        Place(LibraryProps.Fireplace, FireX, FloorY, NorthFace, 0, true);
        Place(LibraryProps.BookcaseN2, 5928, FloorY, NorthFace, 0, true);
        Place(LibraryProps.BookcaseW1, WestFace, FloorY, 3592, 1024, true);
        Place(LibraryProps.BookcaseW2, WestFace, FloorY, 4632, 1024, true);
        Place(LibraryProps.Window, WestFace, FloorY, WindowZ, 1024, true);
        Place(LibraryProps.BookcaseW3, WestFace, FloorY, 7112, 1024, true);
        Place(LibraryProps.Plant, Plant.X, FloorY, Plant.Z, 0);
        Place(LibraryProps.FloorLamp, FloorLamp.X, FloorY, FloorLamp.Z, 0);
        Place(LibraryProps.WingChair, WingChair.X, FloorY, WingChair.Z, LibraryProps.WingBeta);
        Place(LibraryProps.ClubChair, ClubChair.X, FloorY, ClubChair.Z, LibraryProps.ClubBeta);
        Place(LibraryProps.Footstool, Footstool.X, FloorY, Footstool.Z, 0);
        Place(LibraryProps.SideTable, SideTable.X, FloorY, SideTable.Z, 0);
        Place(LibraryProps.TableChair, ChairNorth.X, FloorY, ChairNorth.Z, LibraryProps.ChairNorthBeta);
        Place(LibraryProps.TableChairWest, ChairWest.X, FloorY, ChairWest.Z, LibraryProps.ChairWestBeta);
        Place(LibraryProps.Globe, Globe.X, FloorY, Globe.Z, 0);
        // (the doorway's posts on the rim either side of its gap)
        Place(LibraryProps.DoorPost, EastEdge + 256, FloorY + 256, DoorZone.Z0 - 130, 0);
        Place(LibraryProps.DoorPost, EastEdge + 256, FloorY + 256, DoorZone.Z1 + 131, 0);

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
        log.Add($"Dottie's Reading Room: scene {Scene}, {placed} things placed, {model.Actors.Count} actors");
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

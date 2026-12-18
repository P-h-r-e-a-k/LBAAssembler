using System.Buffers.Binary;
using System.IO;
using LBAAssembler.Assets;
using LBAAssembler.Grids;
using LBAAssembler.Lba1;
using LBAAssembler.LbaScript;
using LBAAssembler.Maps;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain.Beacon;

// Old Tock's clock tower (scene 410): inside the tower on Beacon Head's rise (the user, 2026-12-17: "we could have Twinsen have to get
// clockwork wings to take part in the flight-school") -- the old clockmaker's workshop under the clock's works, where he builds wings for
// folk born without them. One room, warm and busy, laid anew in a scene of its own (as the ballroom is: BallroomRoom), on the header of
// the Queen's throne room (Source: a Mosquibee interior -- its light, its grid's format, a brick a cube's shape the painted bricks take):
//   - the floor (ClockTowerRoom.Floors.cs): old boards, a rug before Tock's bench, the light from the clock's face pooled on the boards
//     before the door with the hands' shadows in it, the bench lamp's pool; the back walls north and west: a panelled dado, the tower's
//     stone over it, a beam along the top; the open sides south and east (towards the camera) a low rim of stone capped in oak;
//   - the door: a gap of two cells in the north wall, under the clock (the tower's door on Beacon Head is on its north face, under its
//     clock): in from Beacon Head walking south, out walking north (no turn either way);
//   - the clock's works (TowerWorks, an entity of their own, animated): the movement on the north wall west of the door -- its wheels
//     turning, its escape wheel stepping each tick -- its pendulum swinging under it, its weights on their chains; the lead-off from it
//     to the back of the clock's face, a round window high in the north wall over the door, its numerals reversed, the day's light
//     through it; over the gallery in the north-west corner the great flat wheels turning (TowerProps);
//   - Tock's bench, his wings on their stand by it (the clockwork wings, ClockworkWings: on a tailor's dummy until he gives them), shelves
//     and walls of clocks and cuckoo clocks, a longcase clock, a cabinet of drawers, his tools on the wall, a ladder up to the gallery;
//   - Old Tock (ClockTowerRoom.Tock.cs) at his bench, and his part of the wings' quest (BeaconDesign.QuestVar); the tick of the works.
internal static partial class ClockTowerRoom
{
    public const int Scene = BeaconDesign.TowerScene, Source = 104, MosquibeeIsland = 7;

    private const int Size = 64, Height = 25;
    public const int FloorLayer = 1, FloorY = (FloorLayer + 1) * 256;
    // the floor's cells, inclusive; its edges (the back walls' faces west and north, the rims' inner edges east and south)
    public const int RoomX0 = 10, RoomX1 = 25, RoomZ0 = 10, RoomZ1 = 23;
    public const int WestFace = RoomX0 * 512, NorthFace = RoomZ0 * 512, EastEdge = (RoomX1 + 1) * 512, SouthEdge = (RoomZ1 + 1) * 512;
    // the walls' top layer (15 over the floor: 3,840), the rims from a layer under the floor to one over it
    public const int TopLayer = FloorLayer + 15, RimFoot = FloorLayer - 1, RimTop = FloorLayer + 1;
    public const int WallHeight = (TopLayer - FloorLayer) * 256;

    // ---- the door: a gap of two cells in the north wall (x DoorCellX and the next), its lintel DoorLintel layers over the floor's -- open
    // 6 layers (1,536) under it: the engine tests the hero's whole height in the cells he walks into (GRILLE.CPP WorldColBrickFull, his
    // box 1,240 high: 5 layers over the one at his feet), and a lintel a layer lower stopped him short of the door, 2026-12-17
    public const int DoorCellX = 17, DoorLintel = 7;
    public const int DoorX = (DoorCellX + 1) * 512;
    // its zone back out to Beacon Head (the wall's two cells, 1,024 across by 512 deep); where Twinsen comes in from it, facing south
    public static readonly (int X0, int X1, int Z0, int Z1) DoorZone = (DoorX - 512, DoorX + 511, NorthFace - 512, NorthFace - 1);
    public static readonly (int X, int Y, int Z) DoorArrival = (DoorX, FloorY, NorthFace + 700);
    // where Twinsen comes in from Beacon Head (scene 408's door zone at the tower's north door) -- x, y, z, beta (south, into the room)
    public static readonly (int X, int Y, int Z, int Beta) FromOutside = (DoorArrival.X, DoorArrival.Y, DoorArrival.Z, 0);
    // the back of the clock's face: a round window over the door, its middle this high over the floor, its glass this wide
    public const int DialY = FloorY + 2780, DialRadius = 880;

    // ---- Beacon Head's side: the tower's north door (its shaft's middle BeaconDesign.ClockTower, its decor's box 1,100 from it each way,
    // the door 720 across in the middle of its north face): a zone just outside the box, before the door, into here
    private const int TowerBox = 1100, OutsideDoorHalf = 380, OutsideDoorDepth = 320;

    public static bool Built(string gameDirectory)
    {
        var store = new SceneStore(SceneGame.Lba2, gameDirectory);
        return store.SceneExists(Scene) && store.Load(Scene).Island == MosquibeeIsland;
    }

    // (actor flags: drawn into the background as bricks are; never pre-clipped as a big body may be off the screen by its middle)
    internal const uint ObjBackground = 1u << 13, NoPreClip = 1u << 19;
    internal const string Still = "void comportement_0()\n{\n}\n", Stop = "label(0);\nstop();\n";

    public static List<string> Install(string gameDirectory)
    {
        var log = new List<string>();
        try { return Build(gameDirectory, log); }
        catch (Exception e) when (e is InvalidDataException or IOException or InvalidOperationException or ArgumentException or IndexOutOfRangeException)
        {
            log.Add($"Old Tock's clock tower left out: {e.Message}");
            return log;
        }
    }

    private static List<string> Build(string gameDirectory, List<string> log)
    {
        var scenePath = Path.Combine(gameDirectory, "SCENE.HQR");
        var bkgPath = Path.Combine(gameDirectory, "LBA_BKG.HQR");
        var store = new SceneStore(SceneGame.Lba2, gameDirectory);
        if (!store.SceneExists(Source)) { log.Add($"Old Tock's clock tower left out: no Mosquibee throne room (scene {Source}) to take its header from"); return log; }
        if (!store.SceneExists(BeaconDesign.Scene)) { log.Add($"Old Tock's clock tower left out: no Beacon Head (scene {BeaconDesign.Scene}) for its door"); return log; }
        var scenes = HqrFile.Parse(File.ReadAllBytes(scenePath));
        if (Scene + 1 < scenes.Count && !scenes.IsEmpty(Scene + 1)) { log.Add($"Old Tock's clock tower left out: scene {Scene} is already another part of the build's"); return log; }

        log.AddRange(TowerProps.Install(gameDirectory));
        var propEntity = TowerProps.Entity(gameDirectory);
        var works = TowerWorks.Install(gameDirectory);
        log.AddRange(works.Log);
        if (propEntity < 0 || works.Entity < 0) { log.Add("Old Tock's clock tower left out: its bodies could not be made"); return log; }
        var tock = TockActor(gameDirectory, store, log, out var walks);
        if (tock is null) return log;
        var sounds = TowerSounds.Install(gameDirectory);
        log.Add($"Old Tock's clock tower's sounds: the works' tick and tock {sounds.Tick}, a cuckoo {sounds.Cuckoo}, a key winding {sounds.Winding}");

        // ---- the grid: the throne room's, emptied, the room laid in a copy, a library of its own (every block painted)
        var bkg = HqrFile.Parse(File.ReadAllBytes(bkgPath));
        var header = new MapBricks.BkgHeader(bkg.Read(0));
        var table = bkg.Read(header.Brk + header.MaxBrk);
        var type = table[Source * 2];
        var raw = bkg.Read(header.Gri + table[Source * 2 + 1]);
        var shape = Lba2GridBackend.ToLba1Shape(raw);
        var was = Lba1GridCodec.Decode(shape);
        var firstLibrary = header.Brk - header.Bll;
        if (firstLibrary + 1 > 256) { log.Add("Old Tock's clock tower left out: LBA_BKG.HQR has no room for another block library"); return log; }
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
        // (the painted bricks' shape: the throne room library's brick with the most pixels a cube's width across -- a whole cube -- and its
        // walking sound)
        GphImage? cube = null;
        var sound = 0;
        var seen = new HashSet<int>();
        for (var b = 1; b <= GridPaint.BlockCount(oldLibrary); b++)
            foreach (var e in GridPaint.Entries(oldLibrary, b))
                if (seen.Add(e.Brick) && Brick(e.Brick) is { Length: >= 4 } bytes && GphImage.Decode(bytes) is { Width: 48 } image &&
                    (cube is null || image.Opaque.Count(o => o) > cube.Opaque.Count(o => o)))
                { cube = image; sound = e.Sound; }
        if (cube is null) { log.Add("Old Tock's clock tower left out: the throne room's library has no brick a cube's shape"); return log; }
        var library = Array.Empty<byte>();
        var painted = new Dictionary<string, int>();
        int Painted(string key, Func<ArcadeCarpet.BrickFace, float, float, byte> colour)
        {
            if (painted.TryGetValue(key, out var have)) return have;
            if (LibraryCount(library) >= 255) throw new InvalidDataException("the tower's library is full (255 blocks): fewer grounds or shades");
            var brick = AddBrick(Citadel.CitadelMuseum.EncodeBrick(ArcadeCarpet.PaintBrick(cube, colour)));
            library = AppendEntry(library, new byte[] { 1, 1, 1, 1, (byte)sound, (byte)((brick + 1) & 255), (byte)((brick + 1) >> 8) });
            return painted[key] = LibraryCount(library);
        }
        var (grid, note) = LayRoom(was, raw, shape, Painted);
        log.Add($"{note}; its library {LibraryCount(library)} blocks, all painted");
        bkg.SetStored(header.Bll + firstLibrary, library);
        if (header.MaxBll < (uint)library.Length) header.MaxBll = (uint)library.Length;

        // ---- the scene: Tock's lines into the Mosquibees' text file
        var firstLine = RaceTrackStory.GroupB.AddLines(gameDirectory, BeaconDesign.Texts, Lines, log, "Old Tock's");
        RaceTrackStory.GroupB.MarkSay(gameDirectory, BeaconDesign.Texts, firstLine + (int)Line.ComeIn, log, "Old Tock's welcome");
        var record = BuildScene(store, propEntity, works.Entity, tock, walks, sounds, l => firstLine + (int)l, log);
        if (record is null) return log;

        // ---- saved: the grid after the others, the scene in its slot
        var gridNumber = header.Grm - header.Gri;
        if (gridNumber > 255) { log.Add("Old Tock's clock tower left out: LBA_BKG.HQR has 256 grids already"); return log; }
        grid[0] = (byte)firstLibrary;
        bkg.InsertAt(header.Grm, grid);
        header.Grm += 1; header.Bll += 1; header.Brk += 1;
        if (header.MaxGri < (uint)grid.Length) header.MaxGri = (uint)grid.Length;
        var (brickBytes, usedBricks) = MapBricks.UsedBrickBytes(grid, library, b => b < header.MaxBrk && !bkg.IsEmpty(header.Brk + b) ? BinaryPrimitives.ReadUInt32LittleEndian(bkg.ExtentOf(header.Brk + b)) : 0);
        if (header.MaxBrickCube < (uint)((usedBricks + 1) * 4 + brickBytes)) header.MaxBrickCube = (uint)((usedBricks + 1) * 4 + brickBytes);
        if (header.MaxMaskCube < (uint)((usedBricks + 1) * 4 + brickBytes + usedBricks * 64)) header.MaxMaskCube = (uint)((usedBricks + 1) * 4 + brickBytes + usedBricks * 64);
        bkg.SetStored(0, header.Bytes);
        table = bkg.Read(header.Brk + header.MaxBrk);
        if (table.Length < (Scene + 1) * 2) Array.Resize(ref table, (Scene + 1) * 2);
        table[Scene * 2] = type; table[Scene * 2 + 1] = (byte)gridNumber;
        bkg.SetStored(header.Brk + header.MaxBrk, table);
        var entry = Scene + 1;
        while (scenes.Count <= entry) scenes.Slots.Add(new HqrFile.Slot());
        scenes.SetStored(entry, record);
        if (record.Length > BinaryPrimitives.ReadInt32LittleEndian(scenes.Read(0)))
        { var size = new byte[4]; BinaryPrimitives.WriteInt32LittleEndian(size, record.Length); scenes.SetStored(0, size); }
        new FileTransaction().Write(bkgPath, bkg.ToBytes()).Write(scenePath, scenes.ToBytes()).Commit();
        log.Add($"Old Tock's clock tower: scene {Scene} (grid {gridNumber}), library {firstLibrary} ({painted.Count} painted blocks), props entity {propEntity}, the works' entity {works.Entity}");

        // ---- Beacon Head's side: the tower's door into here
        AddOutsideDoor(gameDirectory, log);
        return log;
    }

    // Beacon Head (scene 408): a door zone at the tower's north door. He walks south into it (it lies just outside the tower's box, before the
    // door) and comes in at the room's door walking south still -- no turn, his offset along the door kept; the room's zone sends him back
    // out before it at BeaconDesign.ClockTowerFront, walking north.
    private static void AddOutsideDoor(string gameDirectory, List<string> log)
    {
        var store = new SceneStore(SceneGame.Lba2, gameDirectory);
        var ct = BeaconDesign.ClockTower;
        int x0 = (int)ct.X - OutsideDoorHalf, x1 = (int)ct.X + OutsideDoorHalf, z1 = (int)ct.Y - TowerBox - 1, z0 = z1 - OutsideDoorDepth;
        var ground = (int)Math.Round(BeaconDesign.HighestIn(x0, z0, x1, z1 + 1));
        RaceTrackStory.GroupB.EditScene(store, BeaconDesign.Scene, log, $"the clock tower's door into scene {Scene} (x {x0}..{x1}, z {z0}..{z1})", model =>
        {
            model.Zones.RemoveAll(z => z.Type == 0 && z.Num == Scene);
            model.Zones.Add(new SceneZoneModel
            {
                Type = 0, Num = Scene, X0 = x0, X1 = x1, Z0 = z0, Z1 = z1, Y0 = ground - 700, Y1 = ground + 2400,
                // (in at the room's door, as far along it as he was along this; his height over the zone's foot puts him over the floor:
                // he lands)
                Info = new[] { FromOutside.X - OutsideDoorHalf, FloorY - 650, FromOutside.Z - 60, 0, 0, 0, 0, 1 },
            });
            return _ => { };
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

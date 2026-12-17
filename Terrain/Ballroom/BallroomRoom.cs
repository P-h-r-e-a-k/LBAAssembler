using System.Buffers.Binary;
using System.IO;
using LBAAssembler.Assets;
using LBAAssembler.Grids;
using LBAAssembler.Lba1;
using LBAAssembler.LbaScript;
using LBAAssembler.Maps;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain.Ballroom;

// The secret ballroom under Celebration Island's statue (the user, 2026-12-08: "let's model a large formal ball room, this is to be a secret
// area in CELEBRA2.ILE This area should feature all of the things typical of a formal ball room, complete with NPCs from both planets dancing
// around the room to the music with a partner"). Its way in: a stone in the north wall of the Dark Monk's temple at the statue's foot (scene
// 93, BallroomDoor), beside the plaque whose words say the races were to fraternize -- carved with two dancers, it sinks into the floor when
// Twinsen pushes it, and a passage leads down to the ballroom's doors.
//
// One scene of its own (Scene), Celebration Island's (its text file, 3 + 5), the temple's (Source) header -- its light, its grid's format, a
// brick a cube's shape the painted bricks take -- its grid emptied and laid anew with a library of its own, every block painted
// (BallroomRoom.Floors.cs):
//   - the floor (its main level layer FloorLayer, its top FloorY): cells x RoomX0-RoomX1, z RoomZ0-RoomZ1 -- the dance floor's parquet and
//     its inlaid medallion in the middle (DanceFloor), a border round it, marble round that, a carpet from the doors, the bandstand raised
//     against the west wall (BandArea);
//   - the back walls, north and west: tall, painted (skirting, panelled dado, the wall's silk, frieze, cornice) -- the windows, mirrors,
//     pilasters, drapes and the doorcase are props in front of them (BallroomProps);
//   - the open sides, south and east (towards the camera): a low panelled rim, solid above it;
//   - the doors: a gap of two cells in the north wall (DoorCellX), its zone back up the passage to the temple.
// Its things (BallroomRoom.Props.cs, BallroomProps), its dancers and people (BallroomDancers, BallroomRoom.People.cs); the couples are carried
// round the floor by the engine (RACEMOD.CPP's dance_couple=, from the game folder's BALLROOM.TXT: BallroomRoom.WriteDanceFile).
internal static partial class BallroomRoom
{
    public const int Scene = 405, Source = 93, CelebrationIsland = 5;
    // (Celebration Island's text file: the room's people's lines, and the temple's)
    public const int CelebrationTexts = 3 + CelebrationIsland;

    private const int Size = 64, Height = 25;
    public const int FloorLayer = 1;
    public const int FloorY = (FloorLayer + 1) * 256;
    // the floor's cells, inclusive; its edges (the back walls' faces west and north, the rims' inner edges east and south)
    public const int RoomX0 = 6, RoomX1 = 53, RoomZ0 = 8, RoomZ1 = 47;
    public const int WestFace = RoomX0 * 512, NorthFace = RoomZ0 * 512, EastEdge = (RoomX1 + 1) * 512, SouthEdge = (RoomZ1 + 1) * 512;
    // (the walls' top layer: a grand hall's height, 15 layers -- 3,840 -- over the floor; the rims from a layer under the floor to one over it)
    public const int TopLayer = FloorLayer + 15, RimFoot = FloorLayer - 1, RimTop = FloorLayer + 1;
    public const int WallHeight = (TopLayer - FloorLayer) * 256;
    // how far a cell may rise or sink, in layers
    public const int MinRise = -1, MaxRise = 4;

    // An area of the floor, in cells (inclusive); its edges in units
    public sealed record Area(int X0, int X1, int Z0, int Z1)
    {
        public int Left => X0 * 512; public int Right => (X1 + 1) * 512; public int Back => Z0 * 512; public int Front => (Z1 + 1) * 512;
        public int MidX => (Left + Right) / 2; public int MidZ => (Back + Front) / 2;
        public bool Has(int x, int z) => x >= X0 && x <= X1 && z >= Z0 && z <= Z1;
    }
    public static readonly Area Room = new(RoomX0, RoomX1, RoomZ0, RoomZ1);
    // the dance floor (its middle the room's: the line x 15,360, z 14,336), 30 cells by 24
    public static readonly Area DanceFloor = new(15, 44, 16, 39);
    // the bandstand against the west wall, raised BandRise layers (its front edge a step down, BandStep), facing east over the floor
    public static readonly Area BandArea = new(6, 12, 19, 36);
    public const int BandRise = 2;
    public static int BandTop => FloorY + BandRise * 256;

    // ---- the doors: a gap of two cells in the north wall, x DoorCellX and the next; its middle (x) the line between them
    public const int DoorCellX = 29;
    public const int DoorX = (DoorCellX + 1) * 512;
    // its zone back up the passage to the temple (1024 across by 512 deep, from the wall's face in); where Twinsen comes in, facing south
    public static readonly (int X0, int X1, int Z0, int Z1) DoorZone = (DoorX - 512, DoorX + 511, NorthFace - 512, NorthFace - 1);
    public static readonly (int X, int Y, int Z) DoorArrival = (DoorX, FloorY, NorthFace + 700);
    // the cells in front of the doors (three deep), kept level and clear for walking in and out
    public static bool BeforeTheDoors(int x, int z) => z <= RoomZ0 + 2 && x >= DoorCellX - 1 && x <= DoorCellX + 2;

    // ---- the line of dance: the couples carried round the dance floor anticlockwise (as seen from above: down the west side, along the
    // south, up the east, back along the north) on a rounded oblong inside it -- its middle, its half-lengths (to the straight sides' lines),
    // its corners' radius, every couple's pace along it (units a second) and its turn (milliseconds a turn about its middle, clockwise:
    // the waltz's natural turn, a turn every four bars -- a turn every two would want strides longer than the dancers' legs to keep their
    // feet from sliding)
    public static readonly (int X, int Z) LineMiddle = (DanceFloor.MidX, DanceFloor.MidZ);
    // (the waltz's tempo: 150 beats a minute, three to a bar -- BallroomMusic plays it, the dancers' and musicians' animations go by it)
    public const int BeatMs = 400, BarMs = 3 * BeatMs;
    public const int LineHalfX = 5600, LineHalfZ = 4200, LineCorner = 2400, LinePace = 420, TurnMs = 4 * BarMs;
    // The spots inside the line of dance where a couple too short in the leg for the line's going (BallroomDancers.OnSpot) turns on its own,
    // slowly -- a turn every eight bars -- as slower couples keep to a ballroom's middle: either side of the floor's compass star
    public const int SpotTurnMs = 8 * BarMs;
    public static readonly (int X, int Z)[] DanceSpots = { (LineMiddle.X - 2700, LineMiddle.Z + 500), (LineMiddle.X + 2700, LineMiddle.Z - 500) };
    // (each partner's place this far from the couple's middle: a closed hold)
    public const int HoldReach = 120;

    // ---- what the room places
    public enum Kind
    {
        Prop,       // a body of the ballroom's props' entity (BallroomProps), sorted among the people
        Backdrop,   // the same drawn into the background as bricks are (a wall piece: nobody walks behind it)
        Stop,       // a box with nothing drawn (BallroomProps.Stops.cs), placed invisible: it stops him where a body's own box can't
    }
    // A thing placed: what, where its origin stands (y: FloorY on the floor's main level), facing (0 south, 1024 east, 2048 north, 3072
    // west), its animation, its life and track scripts (null: still -- "{actor:Tag}" in them is the actor placed with that Tag, "{point:n}"
    // a point the room's Context.Point gave)
    public sealed record Placement(Kind Kind, int Generic, int X, int Y, int Z, int Beta = 0, int Anim = 0, string? Life = null, string? Track = null,
        string? Tag = null);
    // What the room's placing is given: the props' entity, a track point's maker (its index)
    public sealed class Context
    {
        public required int PropEntity { get; init; }
        public required Func<int, int, int, int> Point { get; init; }
        public int Floor => FloorY;
        // the top of a cell's ground (its rise counted)
        public int TopAt(int cellX, int cellZ) => FloorY + CellOf(cellX, cellZ).Rise * 256;
    }

    internal const string Still = "void comportement_0()\n{\n}\n", Stop = "label(0);\nstop();\n";
    // (actor flags: drawn into the background as bricks are, never pre-clipped as a big body may be off the screen by its middle)
    private const uint ObjBackground = 1u << 13, NoPreClip = 1u << 19;

    public static List<string> Install(string gameDirectory)
    {
        var log = new List<string>();
        var scenePath = Path.Combine(gameDirectory, "SCENE.HQR");
        var bkgPath = Path.Combine(gameDirectory, "LBA_BKG.HQR");
        var store = new SceneStore(SceneGame.Lba2, gameDirectory);
        if (!store.SceneExists(Source)) { log.Add($"The ballroom left out: no Dark Monk's temple (scene {Source})"); return log; }
        var scenes = HqrFile.Parse(File.ReadAllBytes(scenePath));
        if (Scene + 1 < scenes.Count && !scenes.IsEmpty(Scene + 1)) { log.Add($"The ballroom left out: scene {Scene} is already another part of the build's"); return log; }
        log.AddRange(BallroomProps.Install(gameDirectory));
        log.Add(BallroomMusic.Install(gameDirectory, log) ? $"The ballroom's waltz: {BallroomMusic.MusicFile}" : $"The ballroom's waltz left out: {BallroomMusic.MusicFile} couldn't be written");
        var propEntity = BallroomProps.Entity(gameDirectory);
        var cast = BallroomDancers.Install(gameDirectory);
        log.AddRange(cast.Log);

        // ---- the grid: the temple's, emptied, the room laid in a copy, a library of its own (every block painted)
        var bkg = HqrFile.Parse(File.ReadAllBytes(bkgPath));
        var header = new MapBricks.BkgHeader(bkg.Read(0));
        var table = bkg.Read(header.Brk + header.MaxBrk);
        var type = table[Source * 2];
        var raw = bkg.Read(header.Gri + table[Source * 2 + 1]);
        var shape = Lba2GridBackend.ToLba1Shape(raw);
        var temple = Lba1GridCodec.Decode(shape);
        var firstLibrary = header.Brk - header.Bll;
        if (firstLibrary + 1 > 256) { log.Add("The ballroom left out: LBA_BKG.HQR has no room for another block library"); return log; }
        var templeLibrary = bkg.Read(header.Bll + raw[0]);
        bkg.InsertAt(header.Brk, templeLibrary);
        header.Brk += 1;
        byte[]? Brick(int b) => b >= 0 && b < header.MaxBrk && !bkg.IsEmpty(header.Brk + b) ? bkg.Read(header.Brk + b) : null;
        int AddBrick(byte[] bytes)
        {
            if (header.MaxBrk + 1 > MapBricks.RaceEngineMaxBricks) throw new InvalidDataException($"LBA_BKG.HQR has {MapBricks.RaceEngineMaxBricks} bricks already: the engine holds no more.");
            bkg.InsertAt(header.Brk + header.MaxBrk, bytes);
            header.MaxBrk += 1;
            return header.MaxBrk - 1;
        }
        // (the painted bricks' shape: the temple library's brick with the most pixels a cube's width across -- a whole cube, its top and sides)
        GphImage? cube = null;
        var seen = new HashSet<int>();
        for (var b = 1; b <= GridPaint.BlockCount(templeLibrary); b++)
            foreach (var e in GridPaint.Entries(templeLibrary, b))
                if (seen.Add(e.Brick) && Brick(e.Brick) is { Length: >= 4 } bytes && GphImage.Decode(bytes) is { Width: 48 } image &&
                    (cube is null || image.Opaque.Count(o => o) > cube.Opaque.Count(o => o)))
                    cube = image;
        if (cube is null) { log.Add("The ballroom left out: the temple's library has no brick a cube's shape"); return log; }
        var sound = GridPaint.Entries(templeLibrary, TempleFloorBlock).FirstOrDefault().Sound;
        var library = Array.Empty<byte>();
        var painted = new Dictionary<string, int>();
        var brickOf = new Dictionary<int, int>();
        int Painted(string key, Func<ArcadeCarpet.BrickFace, float, float, byte> colour)
        {
            if (painted.TryGetValue(key, out var have)) return have;
            if (LibraryCount(library) >= 255) throw new InvalidDataException("The ballroom: its library is full (255 blocks): fewer grounds or shades");
            var brick = AddBrick(Citadel.CitadelMuseum.EncodeBrick(ArcadeCarpet.PaintBrick(cube, colour)));
            library = AppendEntry(library, PaintedEntry(brick, sound));
            brickOf[LibraryCount(library)] = brick;
            return painted[key] = LibraryCount(library);
        }
        // (a block's twin with the same brick drawn, its collision a slope rising west -- shape 5, OBJECT.CPP's ReajustPos: walked up as a
        // ramp, seen as the step it is)
        var sloped = new Dictionary<int, int>();
        int Sloped(int block)
        {
            if (sloped.TryGetValue(block, out var have)) return have;
            if (LibraryCount(library) >= 255) throw new InvalidDataException("The ballroom: its library is full (255 blocks): fewer grounds or shades");
            var entry = PaintedEntry(brickOf[block], sound);
            entry[3] = SlopeWest;
            library = AppendEntry(library, entry);
            return sloped[block] = LibraryCount(library);
        }
        byte[] grid;
        string note;
        try { (grid, note) = LayRoom(temple, raw, shape, Painted, Sloped); }
        catch (InvalidDataException e) { log.Add($"The ballroom left out: {e.Message}"); return log; }
        log.Add($"{note}; its library {LibraryCount(library)} blocks, all painted");
        bkg.SetStored(header.Bll + firstLibrary, library);
        if (header.MaxBll < (uint)library.Length) header.MaxBll = (uint)library.Length;

        // ---- the scene: the temple's header (its light), the people's lines into Celebration Island's text file
        var firstLine = RaceTrackStory.GroupB.AddLines(gameDirectory, CelebrationTexts, Lines, log, "The ballroom's people's");
        var built = BuildScene(store, propEntity, cast, i => firstLine + i, log);
        if (built is null) return log;
        var (record, dance) = built.Value;

        // ---- saved: the grid after the others, the scene in its slot; the couples' file for the engine
        var gridNumber = header.Grm - header.Gri;
        if (gridNumber > 255) { log.Add("The ballroom left out: LBA_BKG.HQR has 256 grids already"); return log; }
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
        new FileTransaction().Write(bkgPath, bkg.ToBytes()).Write(scenePath, scenes.ToBytes()).Write(Path.Combine(gameDirectory, DanceFile), System.Text.Encoding.ASCII.GetBytes(dance)).Commit();
        log.Add($"The ballroom: scene {Scene} (grid {gridNumber}), library {firstLibrary} ({painted.Count} painted blocks), props entity {propEntity}, {DanceFile} written");

        // ---- its way in: the temple's sinking stone and the passage down (BallroomDoor)
        log.AddRange(BallroomDoor.Install(gameDirectory, firstLine));
        return log;
    }

    // ---- the room's grid: the temple's emptied, the floor's cells, the walls, the doors' gap, the rims
    // (a brick's collision shape: a slope rising towards the west, a layer over its cell -- OBJECT.CPP ReajustPos, case 5)
    private const byte SlopeWest = 5;
    // the way up onto the bandstand: the gap in its balustrade behind the conductor's podium (BallroomProps.Band.Balustrade: the podium's
    // half, 330, and 560 either side: Twinsen past it either way), the step's and the stage's edge's top bricks there walked up as slopes
    public const int WayUpHalf = 330 + 560;

    private static (byte[] Grid, string Note) LayRoom(byte[] temple, byte[] raw, byte[] shape, Func<string, Func<ArcadeCarpet.BrickFace, float, float, byte>, int> painted, Func<int, int> sloped)
    {
        int At(int x, int y, int z) => ((z * Size + x) * Height + y) * 2;
        var room = new byte[temple.Length];
        void Put(int x, int y, int z, int block, int pos) { room[At(x, y, z)] = (byte)block; room[At(x, y, z) + 1] = (byte)pos; }
        void Solid(int x, int y, int z) => Put(x, y, z, 0, 1);

        // the floor: each cell its ground at its rise, a column of bricks under its top down to its lowest neighbour's, lit by the room's glows
        var tops = new int[Size, Size];
        for (var z = RoomZ0; z <= RoomZ1; z++)
            for (var x = RoomX0; x <= RoomX1; x++)
                tops[x, z] = FloorLayer + CellOf(x, z).Rise;
        var floorCells = 0;
        var light = LightMap();
        for (var z = RoomZ0; z <= RoomZ1; z++)
            for (var x = RoomX0; x <= RoomX1; x++)
            {
                var cell = CellOf(x, z);
                var top = tops[x, z];
                var lowest = top;
                for (var dz = -1; dz <= 1; dz++)
                    for (var dx = -1; dx <= 1; dx++)
                        if (Room.Has(x + dx, z + dz)) lowest = Math.Min(lowest, tops[x + dx, z + dz] + 1);
                for (var y = Math.Max(0, Math.Min(lowest, FloorLayer)); y <= top; y++)
                {
                    var (key, paint) = Paint(cell, x, z, top - y, light[x, z]);
                    Put(x, y, z, painted(key, paint), 0);
                }
                floorCells++;
            }
        // the way up onto the bandstand, in its balustrade's gap: the step's top and the stage edge's top sloped (each a layer: the floor to
        // the step, the step to the stage) -- Twinsen walks up to the conductor and on among the players
        for (var z = (Podium.Z - WayUpHalf) / 512; z <= (Podium.Z + WayUpHalf) / 512; z++)
            foreach (var x in new[] { BandArea.X1 + 1, BandArea.X1 })
            {
                var at = At(x, tops[x, z], z);
                room[at] = (byte)sloped(room[at]);
            }
        // the back walls, north (z RoomZ0 - 1) and west (x RoomX0 - 1): painted from the floor's foot to the top, the doors' gap open
        var walls = 0;
        void WallColumn(int x, int z, bool north, bool west)
        {
            for (var y = 0; y <= TopLayer; y++) Put(x, y, z, painted(WallKey(y, x, z, north, west), Wall(y, x, z, north, west)), 0);
            walls++;
        }
        for (var x = RoomX0 - 1; x <= RoomX1 + 1; x++)
        {
            if (x == DoorCellX || x == DoorCellX + 1) continue;
            WallColumn(x, RoomZ0 - 1, true, x == RoomX0 - 1);
        }
        for (var z = RoomZ0; z <= RoomZ1 + 1; z++) WallColumn(RoomX0 - 1, z, false, true);
        // the doors' gap: its floor the carpet's, solid over its lintel (DoorLintel layers over the floor)
        for (var x = DoorCellX; x <= DoorCellX + 1; x++)
        {
            for (var y = 0; y <= FloorLayer; y++)
            {
                var (key, paint) = Paint(new Cell(Ground.Carpet), x, RoomZ0 - 1, FloorLayer - y, -0.5f);
                Put(x, y, RoomZ0 - 1, painted(key, paint), 0);
            }
            for (var y = FloorLayer + DoorLintel; y <= TopLayer; y++) Put(x, y, RoomZ0 - 1, painted(WallKey(y, x, RoomZ0 - 1, true, false), Wall(y, x, RoomZ0 - 1, true, false)), 0);
        }
        // the rims, south and east: a low panelled rim from under the floor to a layer over it, solid above it to the walls' top
        var rims = 0;
        void RimColumn(int x, int z, bool south, bool east)
        {
            for (var y = RimFoot; y <= RimTop; y++) Put(x, y, z, painted($"rim{RimTop - y}{(south ? 1 : 0)}{(east ? 1 : 0)}{x & 1}{z & 1}", Rim(RimTop - y, south, east, x, z)), 0);
            for (var y = RimTop + 1; y <= TopLayer; y++) Solid(x, y, z);
            rims++;
        }
        for (var x = RoomX0 - 1; x <= RoomX1; x++) RimColumn(x, RoomZ1 + 1, true, false);
        for (var z = RoomZ0 - 1; z <= RoomZ1; z++) RimColumn(RoomX1 + 1, z, false, true);
        RimColumn(RoomX1 + 1, RoomZ1 + 1, true, true);

        var edits = new List<Lba1GridCell>();
        for (var z = 0; z < Size; z++)
            for (var x = 0; x < Size; x++)
                for (var y = 0; y < Height; y++)
                    if (room[At(x, y, z)] != temple[At(x, y, z)] || room[At(x, y, z) + 1] != temple[At(x, y, z) + 1] || room[At(x, y, z)] != 0)
                        edits.Add(new Lba1GridCell(x, y, z, room[At(x, y, z)], room[At(x, y, z) + 1]));
        // (the used-block bitmap the engine loads bricks by, emptied first: the temple's names the temple's library's blocks, and the room's
        // library is its own -- a bit past its last block and the engine reads a block that isn't there)
        var blank = (byte[])shape.Clone();
        Array.Clear(blank, blank.Length - 32, 32);
        var grid = Lba2GridBackend.FromLba1Shape(raw, Lba1GridEdit.SetCells(blank, edits));
        return (grid, $"The ballroom: {floorCells} cells of floor, {walls} wall columns, {rims} rim columns, {edits.Count} cells");
    }
    // (the doors' gap open this many layers over the floor)
    public const int DoorLintel = 9;

    // ---- the scene: Twinsen in at the doors, their zone, the room's things, its dancers, its musicians and its people
    private static (byte[] Record, string Dance)? BuildScene(SceneStore store, int propEntity, BallroomDancers.Made cast, Func<int, int> lineOf, List<string> log)
    {
        var model = store.Load(Source).Clone();
        model.Island = CelebrationIsland;
        // (its music the orchestra's waltz -- BallroomMusic, a file of the game folder's played by RACEMOD.CPP scene_music= -- in place of
        // the temple's, and none of the temple's ambient sounds: no sample in any slot)
        model.Music = -1;
        foreach (var a in model.Ambient) { a.Sample = -1; a.Repeat = 0; }
        model.Actors.RemoveRange(1, model.Actors.Count - 1);
        model.Zones.Clear();
        model.TrackPoints.Clear();
        var texts = new Dictionary<int, (string Life, string Track)>();
        // (actor 1 the engine's penguin's slot: an invisible helper, never a prop, and never a script that has to run -- the engine
        // makes it dead at each scene's load (RestartMecaPingouin), so its life is never played; reference_actor1_penguin_slot)
        texts[SceneOps.AddActor(model, RaceTrackScenes.InvisibleHelper(DoorX, FloorY, NorthFace + 1500))] = (Still, Stop);
        var hero = model.Hero;
        (hero.X, hero.Y, hero.Z, hero.Beta) = (DoorArrival.X, DoorArrival.Y, DoorArrival.Z, 0);
        hero.Life = new byte[] { 0 }; hero.Track = new byte[] { 0 };
        SceneOps.AddTrackPoint(model, new SceneTrackPoint(DoorX, FloorY, NorthFace + 1500));   // (point 0 unused: a goto to it never arrives)

        // the doors' zone: back up the passage into the temple, before its open stone (BallroomDoor.Arrival), facing south
        var (tx, ty, tz) = BallroomDoor.Arrival;
        model.Zones.Add(new SceneZoneModel
        {
            Type = 0, Num = Source, X0 = DoorZone.X0, X1 = DoorZone.X1, Z0 = DoorZone.Z0, Z1 = DoorZone.Z1, Y0 = FloorY - 100, Y1 = FloorY + 1500,
            Info = new[] { tx, ty, tz, BallroomDoor.ArrivalTurns, 0, 0, 0, 1 },
        });

        // the room's things
        var context = new Context { PropEntity = propEntity, Point = (x, y, z) => SceneOps.AddTrackPoint(model, new SceneTrackPoint(x, y, z)) };
        var placed = new List<(int Actor, Placement P)>();
        var parts = new List<(string, IEnumerable<Placement>)> { ("props", propEntity < 0 ? Enumerable.Empty<Placement>() : PropPlacements(context)) };
        foreach (var (part, things) in parts)
        {
            var n = 0;
            foreach (var p in things)
            {
                var a = Citadel.CitadelProps.Actor(p.Generic, p.X, p.Y, p.Z, p.Beta);
                a.Entity = propEntity; a.Anim = p.Anim; a.Life = new byte[] { 0 }; a.Track = new byte[] { 0 };
                if (p.Kind == Kind.Backdrop) a.Flags |= ObjBackground | NoPreClip;
                if (p.Kind == Kind.Stop) a.Flags |= RaceTrackScenes.InvisibleFlag;
                if (p.Track is not null) a.Move = 3;
                var actor = SceneOps.AddActor(model, a);
                placed.Add((actor, p));
                n++;
            }
            log.Add($"The ballroom's {part}: {n} placed");
        }
        var tags = placed.Where(t => t.P.Tag is not null).ToDictionary(t => t.P.Tag!, t => t.Actor);
        string Fill(string script) => System.Text.RegularExpressions.Regex.Replace(script, @"\{actor:([^}]+)\}", m =>
            tags.TryGetValue(m.Groups[1].Value, out var i) ? i.ToString() : throw new InvalidDataException($"The ballroom: no actor tagged {m.Groups[1].Value}"));
        foreach (var (actor, p) in placed) texts[actor] = (Fill(p.Life ?? Still), Fill(p.Track ?? Stop));

        // the couples (carried round by the engine), the musicians, the people
        var dance = AddDancers(model, texts, cast, lineOf);
        var people = AddPeople(model, texts, cast, lineOf);

        // ---- the scripts
        texts[0] = (TalkTurn, Stop);      // (Twinsen's own life, the first played each frame: gives the turn to talk back -- TalkTurn)
        if (model.Actors.Count > SceneValidator.MaxObjects) { log.Add($"The ballroom left out: {model.Actors.Count} actors, the engine's scene holds {SceneValidator.MaxObjects}"); return null; }
        var built = SceneScripts.Load(SceneSerializer.Write(model), Scene);
        foreach (var (actor, (life, track)) in texts) { built.SetText(actor, ScriptKind.Life, life); built.SetText(actor, ScriptKind.Track, track); }
        var result = built.Build();
        if (!result.Ok) { log.AddRange(result.Errors.Select(e => $"The ballroom left out: {e}")); return null; }
        log.Add($"The ballroom: scene {Scene}, {placed.Count} things placed, {dance.Couples} couples, {people} people, {model.Actors.Count} actors");
        return (result.Record!, dance.File);
    }

    // ---- block libraries: a table of offsets (a uint a block), each block's entry its size (dx, dy, dz) and per cell its shape, sound and
    // brick + 1 (GridPaint)
    private static int LibraryCount(byte[] library) => library.Length < 4 ? 0 : (int)(BinaryPrimitives.ReadUInt32LittleEndian(library) / 4);
    private static byte[] PaintedEntry(int brick, int sound) => new byte[] { 1, 1, 1, 1, (byte)sound, (byte)((brick + 1) & 255), (byte)((brick + 1) >> 8) };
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
    // (the temple's floor tile's block: the painted bricks' walking sound -- the temple's floor, scene 93's cells at layer 0, block 13)
    private const int TempleFloorBlock = 13;
}

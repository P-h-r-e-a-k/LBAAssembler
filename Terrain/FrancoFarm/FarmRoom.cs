using System.Buffers.Binary;
using System.IO;
using LBAAssembler.Assets;
using LBAAssembler.Grids;
using LBAAssembler.Lba1;
using LBAAssembler.LbaScript;
using LBAAssembler.Maps;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain.FrancoFarm;

// The Francos' underground farm (the user, 2026-12-08: "a new underground location for the island of the franco's ... a large farm area
// complete with milking parlour, instead of cows however let's milk ants ... some crops growing under artificial lights ... an egg laying area
// using '375: Mechanic owl' ... mechanical eggs"; 2026-12-08: "Let's remake the farm with 3 different floors, each floor around the curent
// size. Let's also add in an elevator perhaps similar to the one in the wannies mines ... that carries the manure from the animals back up to
// the top room where it's used to help fertilise the hydroponics"). Three caverns one over another, each a scene of its own:
//   - the grow floor (Level.Grow, scene Scene), the top: the farm's door from the Francos' tunnels (FrancoTunnels, scene 394; FarmLinks) in
//     its north wall; the hydroponics under their lamps, the fertiliser plant at the lift's head (FarmRoom.Grow.cs);
//   - the owl floor (Level.Owls, scene OwlScene), the middle: the game's mechanical owls laying mechanical eggs (FarmRoom.Owls.cs);
//   - the ant floor (Level.Ants, scene AntScene), the bottom: the dairy ants, their milking parlour, the dairy, the pens and the muck
//     (FarmRoom.Ants.cs);
//   - the manure lift, a paternoster after the Wannies' mine's (scene 122), up through all three in the north-west corner (LiftArea:
//     FarmRoom.Lift.cs): loaded at the ant floor, emptied at the grow floor;
//   - the stairs: the way up a doorway in the north wall (the owls' up to the grow floor at StairsACellX, the ants' up to the owls' at
//     StairsBCellX); the way down a stairwell in the floor before the north wall (Well: the grow floor's down to the owls', the owls'
//     down to the ants'), its steps going down south, toward the camera, where they are seen;
//   - the barley field (Level.Field, scene FieldScene), a fourth cavern beside the grow floor: through the gate at the east end of the
//     grow floor's main aisle (a gap in its rim), in by a doorway in the field's west wall (FarmRoom.Field.cs) -- its rows of barley under
//     the lamps, and the ten clockwork hens let loose in it (the user, 2026-12-14; the engine's RACEHENS.CPP runs the round).
// The Wannies' mine (scene 118) is only their container -- its header's light and music, its grid's format, its library's rock for the
// caverns' walls -- each floor's grid emptied and laid anew (one library for the three, the mine's and the farm's painted blocks):
//   - the floor (its main level layer FloorLayer, its top FloorY): cells x RoomX0-RoomX1, z RoomZ0-RoomZ1, each cell its floor's Cell --
//     its ground (painted: FarmRoom.Floors.cs) and its rise, in layers, over or under the main level (a pit, a plinth, a raised bed);
//     lit by its floor's glows (pools of light under the lamps), darker along the back walls;
//   - the back walls, north and west: the mine's rock wall, its columns copied cell by cell (as the tunnels' are);
//   - the open sides, south and east (towards the camera): a low rim of rock-painted bricks, solid above it;
//   - the openings: gaps of two cells in the north wall, a doorway in each (a prop), its zone to where it leads; a way down has no gap:
//     its stairwell is a pit in the floor out from the wall, its zone on the pit's landing.
internal static partial class FarmRoom
{
    public enum Level { Grow, Owls, Ants, Field }
    public static readonly Level[] Levels = { Level.Grow, Level.Owls, Level.Ants, Level.Field };
    // (Scene: the grow floor's, the tunnels' gate leads there)
    public const int Scene = 399, OwlScene = 388, AntScene = 389, FieldScene = 387, Source = 118;
    public static int SceneOf(Level l) => l switch { Level.Grow => Scene, Level.Owls => OwlScene, Level.Field => FieldScene, _ => AntScene };
    public static string NameOf(Level l) => l switch { Level.Grow => "grow floor", Level.Owls => "owl floor", Level.Field => "barley field", _ => "ant floor" };

    private const int Size = 64, Height = 25;
    public const int FloorLayer = 2;
    public const int FloorY = (FloorLayer + 1) * 256;
    // the floor's cells, inclusive; its edges (the back walls' faces west and north, the rims' inner edges east and south)
    public const int RoomX0 = 6, RoomX1 = 53, RoomZ0 = 10, RoomZ1 = 45;
    public const int WestFace = RoomX0 * 512, NorthFace = RoomZ0 * 512, EastEdge = (RoomX1 + 1) * 512, SouthEdge = (RoomZ1 + 1) * 512;
    // (the rims: from two layers under the floor to one over it; solid above them up to TopLayer)
    private const int TopLayer = FloorLayer + 14, RimFoot = FloorLayer - 2, RimTop = FloorLayer + 1;
    // how far a cell may rise or sink, in layers (a pit's floor no lower than the grid's bottom layer)
    public const int MinRise = -FloorLayer, MaxRise = 4;

    // An area of the floor, in cells (inclusive); its edges in units
    public sealed record Area(int X0, int X1, int Z0, int Z1)
    {
        public int Left => X0 * 512; public int Right => (X1 + 1) * 512; public int Back => Z0 * 512; public int Front => (Z1 + 1) * 512;
        public int MidX => (Left + Right) / 2; public int MidZ => (Back + Front) / 2;
        public bool Has(int x, int z) => x >= X0 && x <= X1 && z >= Z0 && z <= Z1;
    }
    public static readonly Area Room = new(RoomX0, RoomX1, RoomZ0, RoomZ1);
    // the manure lift's corner, the same cells on every floor (FarmRoom.Lift.cs places in it; the floors keep out of it)
    public static readonly Area LiftArea = new(6, 13, 10, 15);

    // ---- the openings in the north wall: two cells each, x CellX and the next; its middle (x) the line between them
    // the farm's door from the tunnels (the grow floor's): its zone back to the tunnels (1024 across by 512 deep, from the wall's face in);
    // where Twinsen comes in from the tunnels (the corner his offset in their door zone is added to), facing south
    public const int DoorCellX = 23;
    public const int DoorX = (DoorCellX + 1) * 512;
    public static readonly (int X0, int X1, int Z0, int Z1) DoorZone = (DoorX - 512, DoorX + 511, NorthFace - 512, NorthFace - 1);
    public static readonly (int X, int Y, int Z) DoorArrival = (DoorX - 512, FloorY, NorthFace + 300);
    // the stairs: A between the grow floor and the owls', B between the owls' and the ants'
    public const int StairsACellX = 44, StairsBCellX = 48;
    // (the stairwells' west cells: the grow floor's between the racks and the tables, the owls' between the way up and the repair bench)
    public const int WellACellX = 43, WellBCellX = 47;
    public static int MidOf(int cellX) => (cellX + 1) * 512;
    // where Twinsen comes out of a way up's doorway from the floor above, a few steps in from it facing south (as he went down the stairwell)
    public static (int X, int Z) StairsArrival(int cellX) => (MidOf(cellX), NorthFace + 800);

    // ---- a way down: a stairwell in the floor out from the north wall (the user, 2026-12-14: "stairs going downwards still aren't
    // visible" -- they went down north into a doorway in the wall, and from this camera, high in the south-east, nothing under the floor
    // behind the wall's face can be seen: the floor's edge is in front of it. And steps going down north or west in the room are seen
    // edge on: a slope of one in two away from the camera, which looks down 0.8 for each unit it looks north and west, shows 3/8 of
    // itself. Steps going down SOUTH (or east) lie open to it, their risers facing it.) So: a pit two cells across (WellAcross, x from its
    // opening's CellX), its head two cells out from the wall (WellHeadZ: the floor between, where the doorway was, is the way to it);
    // two cells of steps going down south a layer each (the grid's slope, one in two: WellFlights), then a landing a cell long two layers
    // down (WellDepth); the zone to the floor below from the last of the steps on -- the floor's edges hide his legs there, and he is
    // gone as he goes on down.
    // A rail along its west, east and south sides; a board on the wall behind its head (FarmProps.Stairs.cs).
    public const int WellAcross = 2, WellFlights = 2, WellCells = WellFlights + 1, WellDepth = WellFlights * 256, WellFloorY = FloorY - WellDepth;
    public const int WellHeadCellZ = RoomZ0 + 2, WellHeadZ = WellHeadCellZ * 512;
    public const int WellWidth = WellAcross * 512, WellStepsLength = WellFlights * 512, WellLength = WellCells * 512;
    // (its zone: from the last step of the lower flight on, WellZoneBack before the landing -- he stops 250 short of the pit's end, the
    // rail's box and his own, so the zone can't be the landing's far half; where he comes up into it from the floor below: on the lower
    // flight WellArriveBack before the landing, facing north up the steps, at the slope's height there)
    private const int WellZoneBack = 100, WellArriveBack = 330;
    // which part of a way down's stairwell a cell is: -1 none, 0.. its flights from the top, WellFlights its landing
    public static int WellPart(Level l, int x, int z)
    {
        if (z < WellHeadCellZ || z >= WellHeadCellZ + WellCells) return -1;
        foreach (var o in OpeningsOf(l))
            if (o.What == Opening.StairsDown && x >= o.CellX && x < o.CellX + WellAcross) return z - WellHeadCellZ;
        return -1;
    }

    public enum Opening { TunnelDoor, StairsUp, StairsDown }
    // A floor's openings: which, its first cell (a way down: its stairwell's west cell), where it leads
    public static IEnumerable<(Opening What, int CellX, Level? To)> OpeningsOf(Level l)
    {
        switch (l)
        {
            case Level.Grow:
                yield return (Opening.TunnelDoor, DoorCellX, null);
                yield return (Opening.StairsDown, WellACellX, Level.Owls);
                break;
            case Level.Owls:
                yield return (Opening.StairsUp, StairsACellX, Level.Grow);
                yield return (Opening.StairsDown, WellBCellX, Level.Ants);
                break;
            case Level.Ants:
                yield return (Opening.StairsUp, StairsBCellX, Level.Owls);
                break;
            // (the field: none in its north wall -- its doorway is in its west wall, FarmRoom.Field.cs)
        }
    }
    // the cells in front of an opening (two deep), kept level and clear for walking in and out; and those round a stairwell
    public static bool BeforeAnOpening(Level l, int x, int z) => OpeningsOf(l).Any(o => x >= o.CellX - 1 && x <= o.CellX + 2 &&
        z <= (o.What == Opening.StairsDown ? WellHeadCellZ + WellCells : RoomZ0 + 2));

    // ---- what the floors place
    public enum Kind
    {
        Prop,       // a body of the farm's props' entity (FarmProps), sorted among the people
        Backdrop,   // the same drawn into the background as bricks are (a wall piece: nobody walks behind it)
        Ant,        // a dairy ant (FarmAnimals.Ant's entity), Generic its body
        Owl,        // a mechanical owl (FarmAnimals.InstallOwl's entity), Generic its body
        Stop,       // a box with nothing drawn (FarmProps.Stops.cs), placed invisible: it stops him where a body's own box can't
        Hen,        // a clockwork hen (FarmAnimals.InstallHen's entity), Generic its look: the barley field's, moved by the engine
    }
    // A thing placed: what, where its origin stands (y: FloorY on the floor's main level), facing (0 south, 1024 east, 2048 north, 3072
    // west), its animation, its life and track scripts (null: still -- "{actor:Tag}" in them is the actor placed with that Tag, "{point:n}"
    // a point the floor's Context.Point gave), whether it carries what stands on it (a moving platform: CarrierFlag)
    public sealed record Placement(Kind Kind, int Generic, int X, int Y, int Z, int Beta = 0, int Anim = 0, string? Life = null, string? Track = null,
        string? Tag = null, bool Carrier = false, bool WalkOver = false);
    // What a floor's placing is given: which floor, the entities, a track point's maker (its index), the floor's main level
    public sealed class Context
    {
        public required Level Level { get; init; }
        public required int PropEntity { get; init; }
        public required int AntEntity { get; init; }
        public required int OwlEntity { get; init; }
        public int HenEntity { get; init; } = -1;
        public required Func<int, int, int, int> Point { get; init; }
        // (a line's text: the scene's own -- the field's gate's stop says Twinsen's)
        public Func<FarmLine, int>? Say { get; init; }
        public int Floor => FloorY;
        // the top of a cell's ground (its rise counted)
        public int TopAt(int cellX, int cellZ) => FloorY + CellOf(Level, cellX, cellZ).Rise * 256;
    }

    private const string Still = "void comportement_0()\n{\n}\n", Stop = "label(0);\nstop();\n";
    // (actor flags: drawn into the background as bricks are, never pre-clipped as a big body may be off the screen by its middle)
    private const uint ObjBackground = 1u << 13, NoPreClip = 1u << 19, ChecksActors = 1u << 0;

    public static List<string> Install(string gameDirectory)
    {
        var log = new List<string>();
        var scenePath = Path.Combine(gameDirectory, "SCENE.HQR");
        var bkgPath = Path.Combine(gameDirectory, "LBA_BKG.HQR");
        var store = new SceneStore(SceneGame.Lba2, gameDirectory);
        if (!store.SceneExists(Source)) { log.Add($"The farm left out: no Wannies' mine (scene {Source})"); return log; }
        var scenes = HqrFile.Parse(File.ReadAllBytes(scenePath));
        foreach (var l in Levels)
            if (SceneOf(l) + 1 < scenes.Count && !scenes.IsEmpty(SceneOf(l) + 1)) { log.Add($"The farm left out: scene {SceneOf(l)} (its {NameOf(l)}) is already another part of the build's"); return log; }
        log.AddRange(FarmProps.Install(gameDirectory));
        var propEntity = FarmProps.Entity(gameDirectory);
        var (antEntity, antLog) = FarmAnimals.InstallAnt(gameDirectory);
        var (owlEntity, owlLog) = FarmAnimals.InstallOwl(gameDirectory);
        log.Add(antLog); log.Add(owlLog);
        // (the clockwork hens, loose in the barley field: their entity, their peck, the parts they burst into -- FarmAnimals.Hen*.cs)
        var (henEntity, henLog) = FarmAnimals.InstallHen(gameDirectory);
        log.Add(henLog);
        if (henEntity >= 0) log.Add(FarmAnimals.InstallHenPeck(gameDirectory, henEntity));
        log.Add(FarmAnimals.InstallHenParts(gameDirectory));
        log.AddRange(RedPistol.Install(gameDirectory));
        // (the gardener's pour over the salad bed without the game's step aside: FarmRoom.Idle.cs)
        log.Add(InstallGardenerIdle(gameDirectory));

        // ---- the grids: the mine's, emptied, each floor laid in a copy
        var bkg = HqrFile.Parse(File.ReadAllBytes(bkgPath));
        var header = new MapBricks.BkgHeader(bkg.Read(0));
        var table = bkg.Read(header.Brk + header.MaxBrk);
        var type = table[Source * 2];
        var raw = bkg.Read(header.Gri + table[Source * 2 + 1]);
        var shape = Lba2GridBackend.ToLba1Shape(raw);
        var mine = Lba1GridCodec.Decode(shape);

        // a library of each floor's own (a grid's cell names its block in a byte: the mine's library has some 190 blocks, too many to add
        // the floors' painted ones to): the mine's blocks its walls use, copied as they are wanted, and its painted blocks; the bricks after
        // the game's, a painting the floors share made once
        var firstLibrary = header.Brk - header.Bll;
        if (firstLibrary + Levels.Length > 256) { log.Add($"The farm left out: LBA_BKG.HQR has no room for {Levels.Length} more block libraries"); return log; }
        var mineLibrary = bkg.Read(header.Bll + raw[0]);
        foreach (var _ in Levels) { bkg.InsertAt(header.Brk, mineLibrary); header.Brk += 1; }
        byte[]? Brick(int b) => b >= 0 && b < header.MaxBrk && !bkg.IsEmpty(header.Brk + b) ? bkg.Read(header.Brk + b) : null;
        int AddBrick(byte[] bytes)
        {
            if (header.MaxBrk + 1 > MapBricks.RaceEngineMaxBricks) throw new InvalidDataException($"LBA_BKG.HQR has {MapBricks.RaceEngineMaxBricks} bricks already: the engine holds no more.");
            bkg.InsertAt(header.Brk + header.MaxBrk, bytes);
            header.MaxBrk += 1;
            return header.MaxBrk - 1;
        }
        // (the painted bricks' shape: the library's brick with the most pixels a cube's width across -- a whole cube, its top and sides)
        GphImage? cube = null;
        var seen = new HashSet<int>();
        for (var b = 1; b <= GridPaint.BlockCount(mineLibrary); b++)
            foreach (var e in GridPaint.Entries(mineLibrary, b))
                if (seen.Add(e.Brick) && Brick(e.Brick) is { Length: >= 4 } bytes && GphImage.Decode(bytes) is { Width: 48 } image &&
                    (cube is null || image.Opaque.Count(o => o) > cube.Opaque.Count(o => o)))
                    cube = image;
        if (cube is null) { log.Add("The farm left out: the mine's library has no brick a cube's shape"); return log; }
        var sound = GridPaint.Entries(mineLibrary, FloorBlock).FirstOrDefault().Sound;
        var bricks = new Dictionary<string, int>();
        var grids = new Dictionary<Level, byte[]>();
        var libraries = new Dictionary<Level, byte[]>();
        var paintedCount = 0;
        foreach (var l in Levels)
        {
            var library = Array.Empty<byte>();
            var mineMap = new Dictionary<int, int>();
            var painted = new Dictionary<string, int>();
            int Add(byte[] entry)
            {
                if (LibraryCount(library) >= 255) throw new InvalidDataException($"The farm's {NameOf(l)}: its library is full (255 blocks): fewer grounds or shades");
                library = AppendEntry(library, entry);
                return LibraryCount(library);
            }
            // (a block of one cell, its brick painted whole; the same painting asked for again, the same block)
            int Painted(string key, Func<ArcadeCarpet.BrickFace, float, float, byte> colour)
            {
                if (painted.TryGetValue(key, out var have)) return have;
                if (!bricks.TryGetValue(key, out var brick)) bricks[key] = brick = AddBrick(Citadel.CitadelMuseum.EncodeBrick(ArcadeCarpet.PaintBrick(cube, colour)));
                return painted[key] = Add(PaintedEntry(brick, sound));
            }
            // (a block of the mine's, copied into the floor's library the first time a wall wants it)
            int Mine(int block) => block == 0 ? 0 : mineMap.TryGetValue(block, out var have) ? have : mineMap[block] = Add(EntryOf(mineLibrary, block));
            var (grid, note) = LayFloor(l, mine, raw, shape, Painted, Mine);
            grids[l] = grid;
            libraries[l] = library;
            paintedCount += painted.Count;
            log.Add($"{note}; its library {LibraryCount(library)} blocks ({mineMap.Count} of the mine's, {painted.Count} painted)");
        }
        for (var k = 0; k < Levels.Length; k++)
        {
            var library = libraries[Levels[k]];
            bkg.SetStored(header.Bll + firstLibrary + k, library);
            if (header.MaxBll < (uint)library.Length) header.MaxBll = (uint)library.Length;
        }

        // ---- the scenes: the mine's header (its light, its music) each; the people's lines into the Francos' text file once
        var firstLine = RaceTrackStory.GroupB.AddLines(gameDirectory, FrancoTexts, Lines.Concat(HenLines).Concat(PistolLines).Concat(KeyLines).ToArray(), log, "The farm's people's");
        var records = new Dictionary<Level, byte[]>();
        foreach (var l in Levels)
        {
            var record = BuildScene(l, store, new Context
            {
                Level = l, PropEntity = propEntity, AntEntity = antEntity, OwlEntity = owlEntity, HenEntity = henEntity,
                Point = (_, _, _) => throw new InvalidOperationException("set per scene"),
            }, i => firstLine + i, log);
            if (record is null) return log;
            records[l] = record;
        }

        // ---- saved: the grids after the others, the scenes in their slots
        var gridNumbers = new Dictionary<Level, int>();
        foreach (var l in Levels)
        {
            var gridNumber = header.Grm - header.Gri;
            if (gridNumber > 255) { log.Add("The farm left out: LBA_BKG.HQR has 256 grids already"); return log; }
            var grid = grids[l];
            var library = libraries[l];
            grid[0] = (byte)(firstLibrary + Array.IndexOf(Levels, l));
            bkg.InsertAt(header.Grm, grid);
            header.Grm += 1; header.Bll += 1; header.Brk += 1;
            if (header.MaxGri < (uint)grid.Length) header.MaxGri = (uint)grid.Length;
            var (brickBytes, usedBricks) = MapBricks.UsedBrickBytes(grid, library, b => b < header.MaxBrk && !bkg.IsEmpty(header.Brk + b) ? BinaryPrimitives.ReadUInt32LittleEndian(bkg.ExtentOf(header.Brk + b)) : 0);
            if (header.MaxBrickCube < (uint)((usedBricks + 1) * 4 + brickBytes)) header.MaxBrickCube = (uint)((usedBricks + 1) * 4 + brickBytes);
            if (header.MaxMaskCube < (uint)((usedBricks + 1) * 4 + brickBytes + usedBricks * 64)) header.MaxMaskCube = (uint)((usedBricks + 1) * 4 + brickBytes + usedBricks * 64);
            gridNumbers[l] = gridNumber;
        }
        bkg.SetStored(0, header.Bytes);
        table = bkg.Read(header.Brk + header.MaxBrk);
        foreach (var l in Levels)
        {
            var s = SceneOf(l);
            if (table.Length < (s + 1) * 2) Array.Resize(ref table, (s + 1) * 2);
            table[s * 2] = type; table[s * 2 + 1] = (byte)gridNumbers[l];
        }
        bkg.SetStored(header.Brk + header.MaxBrk, table);
        foreach (var l in Levels)
        {
            var entry = SceneOf(l) + 1;
            while (scenes.Count <= entry) scenes.Slots.Add(new HqrFile.Slot());
            scenes.SetStored(entry, records[l]);
            if (records[l].Length > BinaryPrimitives.ReadInt32LittleEndian(scenes.Read(0)))
            { var size = new byte[4]; BinaryPrimitives.WriteInt32LittleEndian(size, records[l].Length); scenes.SetStored(0, size); }
        }
        new FileTransaction().Write(bkgPath, bkg.ToBytes()).Write(scenePath, scenes.ToBytes()).Commit();
        // (the field's round is the engine's: what is where, in the game folder's HENFIELD.TXT -- RACEHENS.CPP)
        log.Add(WriteHenField(gameDirectory));
        log.Add($"The Francos' farm: scenes {string.Join(", ", Levels.Select(l => $"{SceneOf(l)} ({NameOf(l)}, grid {gridNumbers[l]})"))}, libraries {firstLibrary}-{firstLibrary + Levels.Length - 1} " +
                $"(the Wannies' mine's {raw[0]}'s blocks its walls use and {paintedCount} painted, {bricks.Count} bricks painted), props entity {propEntity}, ants {antEntity}, owls {owlEntity}");
        return log;
    }

    // ---- a floor's grid: the mine's emptied, the floor's cells, its walls, its openings, its rims
    private static (byte[] Grid, string Note) LayFloor(Level level, byte[] mine, byte[] raw, byte[] shape, Func<string, Func<ArcadeCarpet.BrickFace, float, float, byte>, int> painted,
        Func<int, int> mineBlock)
    {
        int At(int x, int y, int z) => ((z * Size + x) * Height + y) * 2;
        var room = new byte[mine.Length];
        void Put(int x, int y, int z, int block, int pos) { room[At(x, y, z)] = (byte)block; room[At(x, y, z) + 1] = (byte)pos; }
        void Solid(int x, int y, int z) => Put(x, y, z, 0, 1);

        // the floor: each cell its ground at its rise, a column of bricks under its top down to its lowest neighbour's (a pit's walls are
        // its neighbours' columns' sides), lit by the floor's glows
        var tops = new int[Size, Size];
        for (var z = RoomZ0; z <= RoomZ1; z++)
            for (var x = RoomX0; x <= RoomX1; x++)
                tops[x, z] = FloorLayer + CellOf(level, x, z).Rise;   // (a stairwell's cells: the pit's floor, WellDepth down)
        var floorCells = 0;
        var light = LightMap(level);
        for (var z = RoomZ0; z <= RoomZ1; z++)
            for (var x = RoomX0; x <= RoomX1; x++)
            {
                var cell = CellOf(level, x, z);
                var top = tops[x, z];
                var lowest = top;
                for (var dz = -1; dz <= 1; dz++)
                    for (var dx = -1; dx <= 1; dx++)
                        if (Room.Has(x + dx, z + dz)) lowest = Math.Min(lowest, tops[x + dx, z + dz] + 1);
                var shade = light[x, z];
                for (var y = Math.Max(0, lowest); y <= top; y++)
                {
                    var down = top - y;
                    var (key, paint) = Paint(cell, x & 1, z & 1, down, shade);
                    Put(x, y, z, painted(key, paint), 0);
                }
                floorCells++;
                // (a stairwell's flight: over the pit's floor the grid's slope, nothing drawn -- its steps are a body, FarmProps.Stairs.cs:
                // shape 4 is high at its north edge and a layer lower at its south; solid under it)
                var part = WellPart(level, x, z);
                if (part >= 0 && part < WellFlights)
                {
                    var slope = FloorLayer - part;
                    for (var y = top + 1; y < slope; y++) Solid(x, y, z);
                    Put(x, slope, z, 0, 4);
                }
            }
        // the back walls: the mine's rock wall, its columns copied -- the north wall a row of the east arm's north wall's columns, the west
        // wall a column of the north arm's west wall's, each shifted to the farm's floor; the openings' cells left open (their doorways props)
        List<(int Y, int Block, int Pos)> Column(int x, int z, int shift)
        {
            var list = new List<(int, int, int)>();
            for (var y = 0; y < Height; y++)
            {
                var at = At(x, y, z);
                if (mine[at] == 0 && mine[at + 1] == 0) continue;
                if (y + shift >= 0 && y + shift < Height) list.Add((y + shift, mine[at], mine[at + 1]));
            }
            return list;
        }
        int Mod(int a, int m) => ((a % m) + m) % m;
        var walls = 0;
        void Stack(int x, int z, List<(int Y, int Block, int Pos)> column)
        {
            foreach (var (y, block, pos) in column) if (y > FloorLayer || block == 0) Put(x, y, z, mineBlock(block), pos);
            // (and solid up to the walls' top wherever the rock stops short: nobody climbs over)
            for (var y = FloorLayer + 1; y <= TopLayer; y++) if (room[At(x, y, z)] == 0 && room[At(x, y, z) + 1] == 0) Solid(x, y, z);
            walls++;
        }
        var gaps = OpeningsOf(level).Where(o => o.What != Opening.StairsDown).SelectMany(o => new[] { o.CellX, o.CellX + 1 }).ToHashSet();
        for (var x = RoomX0 - 1; x <= RoomX1 + 1; x++)
        {
            if (gaps.Contains(x)) continue;
            Stack(x, RoomZ0 - 1, Column(x == RoomX1 + 1 ? EwEnd : EwX + Mod(x, EwRepeat), EwZ, FloorLayer - EwFloor));
        }
        for (var z = RoomZ0; z <= RoomZ1 + 1; z++)
        {
            // (the field's doorway in its west wall: its two cells left open, their floor the concrete, solid over the lintel)
            if (level == Level.Field && (z == FieldDoorCellZ || z == FieldDoorCellZ + 1))
            {
                var (key, paint) = Paint(new Cell(Ground.Concrete), 1, z & 1, 0, -1);
                Put(RoomX0 - 1, FloorLayer, z, painted(key, paint), 0);
                for (var y = FloorLayer + 9; y <= TopLayer; y++) Solid(RoomX0 - 1, y, z);
                continue;
            }
            Stack(RoomX0 - 1, z, Column(NsX, NsZ + Mod(z, NsRepeat), FloorLayer - NsFloor));
        }
        // the openings' cells: their floor the concrete, their sides the rock; solid over their lintels (a stairwell has none: the wall
        // whole behind it)
        foreach (var (what, cellX, _) in OpeningsOf(level))
        {
            if (what == Opening.StairsDown) continue;
            for (var x = cellX; x <= cellX + 1; x++)
            {
                var (key, paint) = Paint(new Cell(Ground.Concrete), x & 1, 1, 0, -1);
                Put(x, FloorLayer, RoomZ0 - 1, painted(key, paint), 0);
                for (var y = FloorLayer + 9; y <= TopLayer; y++) Solid(x, y, RoomZ0 - 1);
            }
        }
        // the rims, south and east: rock-painted bricks from under the floor to a layer over it, solid above them to the walls' top
        var rims = 0;
        void RimColumn(int x, int z, bool south, bool east)
        {
            for (var y = RimFoot; y <= RimTop; y++) Put(x, y, z, painted($"rim{RimTop - y}{(south ? 1 : 0)}{(east ? 1 : 0)}", Rim(RimTop - y, south, east)), 0);
            // (the walls' ends stand on the rims' ends, at the south-west and the north-east corner: their rock kept over the rim. It was
            // emptied with the rest, and the wall stopped a cell short of the rim, black between -- the user, 2026-12-31)
            for (var y = RimTop + 1; y <= TopLayer; y++) if (room[At(x, y, z)] == 0) Solid(x, y, z);
            rims++;
        }
        for (var x = RoomX0 - 1; x <= RoomX1; x++) RimColumn(x, RoomZ1 + 1, true, false);
        for (var z = RoomZ0 - 1; z <= RoomZ1; z++)
        {
            // (the grow floor's gate to the barley field: a gap in the east rim at the main aisle's end, boards across it at the floor's
            // level, a brick of the rim's rock under them)
            if (level == Level.Grow && (z == GateCellZ || z == GateCellZ + 1))
            {
                var (key, paint) = Paint(new Cell(Ground.Planks, 0, Ground.Concrete), 0, z & 1, 0, 0);
                Put(RoomX1 + 1, FloorLayer, z, painted(key, paint), 0);
                for (var y = RimFoot; y < FloorLayer; y++) Put(RoomX1 + 1, y, z, painted($"rim{RimTop - y}01", Rim(RimTop - y, false, true)), 0);
                // (and the boards on out of the gap, a cell into the dark: a way on, not a ledge)
                Put(RoomX1 + 2, FloorLayer, z, painted(key, paint), 0);
                rims++;
                continue;
            }
            RimColumn(RoomX1 + 1, z, false, true);
        }
        RimColumn(RoomX1 + 1, RoomZ1 + 1, true, true);

        var edits = new List<Lba1GridCell>();
        for (var z = 0; z < Size; z++)
            for (var x = 0; x < Size; x++)
                for (var y = 0; y < Height; y++)
                    if (room[At(x, y, z)] != mine[At(x, y, z)] || room[At(x, y, z) + 1] != mine[At(x, y, z) + 1] || room[At(x, y, z)] != 0)
                        edits.Add(new Lba1GridCell(x, y, z, room[At(x, y, z)], room[At(x, y, z) + 1]));
        // (the used-block bitmap the engine loads bricks by, emptied first: the mine's names the mine's library's blocks, and the floor's
        // library is its own -- a bit past its last block and the engine reads a block that isn't there)
        var blank = (byte[])shape.Clone();
        Array.Clear(blank, blank.Length - 32, 32);
        var grid = Lba2GridBackend.FromLba1Shape(raw, Lba1GridEdit.SetCells(blank, edits));
        return (grid, $"The farm's {NameOf(level)}: {floorCells} cells of floor, {walls} wall columns, {rims} rim columns, {edits.Count} cells");
    }

    // ---- a floor's scene: Twinsen in at its first opening, its openings' zones, its things, its people
    private static byte[]? BuildScene(Level level, SceneStore store, Context template, Func<int, int> lineOf, List<string> log)
    {
        var model = store.Load(Source).Clone();
        model.Island = RaceTrackIsland.Knartas.IslandByte;
        // (its ambience -- the user, 2026-12-13: "Revisit all of the soundscapes, see which we can improve, or new sounds we can add": the
        // mine's drips stay, and the floor's own work is heard beside them, a loop in the next slot -- PlaceSounds: the hydroponics' water
        // and lamps, the owls' clockwork, the parlour's pulsators and pump)
        var (work, workVolume, workName) = level switch
        {
            Level.Grow => (PlaceSounds.InstallHydroponics(store.Directory), 32, "the hydroponics' water and lamps"),
            Level.Owls => (PlaceSounds.InstallClockwork(store.Directory), 42, "the owls' clockwork"),
            Level.Field => (PlaceSounds.InstallHydroponics(store.Directory), 24, "the lamps' hum and the water (the hydroponics')"),
            _ => (PlaceSounds.InstallParlour(store.Directory), 34, "the milking parlour's pulsators and pump"),
        };
        if (work >= 0 && model.Ambient.FirstOrDefault(a => a.Sample < 0) is { } workSlot)
        {
            workSlot.Sample = work; workSlot.Repeat = 0; workSlot.Round = 1; workSlot.Frequency = 4096; workSlot.Volume = workVolume;
            log.Add($"The farm's {NameOf(level)}'s ambience: {workName}, sample {work}, looped at {workVolume} of 127 beside the mine's");
        }
        model.Actors.RemoveRange(1, model.Actors.Count - 1);
        model.Zones.Clear();
        model.TrackPoints.Clear();
        var texts = new Dictionary<int, (string Life, string Track)>();
        var first = OpeningsOf(level).FirstOrDefault();
        var startX = level == Level.Field ? WestFace + 2600 : first.What == Opening.TunnelDoor ? DoorX : StairsArrival(first.CellX).X;
        // (actor 1 the engine's penguin's slot: an invisible helper, never a prop -- reference_actor1_penguin_slot)
        texts[SceneOps.AddActor(model, RaceTrackScenes.InvisibleHelper(startX, FloorY, NorthFace + 1500))] = (Still, Stop);
        var hero = model.Hero;
        (hero.X, hero.Y, hero.Z, hero.Beta) = level == Level.Field ? (WestFace + 700, FloorY, FieldDoorZ, 1024) : (startX, FloorY, NorthFace + 700, 0);
        hero.Life = new byte[] { 0 }; hero.Track = new byte[] { 0 };
        SceneOps.AddTrackPoint(model, new SceneTrackPoint(startX, FloorY, NorthFace + 1500));   // (point 0 unused: a goto to it never arrives)
        // the field's gate and doorway: the grow floor's gate in its east rim to the field's doorway in its west wall, and back -- he
        // walks out east and comes in walking east, out west and in walking west (no turn; his offset in the zone added to the corner)
        if (level == Level.Grow)
            model.Zones.Add(new SceneZoneModel
            {
                Type = 0, Num = FieldScene, X0 = EastEdge + 60, X1 = EastEdge + 511, Z0 = GateCellZ * 512, Z1 = (GateCellZ + 2) * 512 - 1, Y0 = FloorY - 100, Y1 = FloorY + 1500,
                Info = new[] { WestFace + 300, FloorY - 100, FieldDoorCellZ * 512, 0, 0, 0, 0, 1 },
            });
        if (level == Level.Field)
            model.Zones.Add(new SceneZoneModel
            {
                Type = 0, Num = Scene, X0 = WestFace - 512, X1 = WestFace - 60, Z0 = FieldDoorCellZ * 512, Z1 = (FieldDoorCellZ + 2) * 512 - 1, Y0 = FloorY - 100, Y1 = FloorY + 1500,
                Info = new[] { EastEdge - 300 - 452, FloorY - 100, GateCellZ * 512, 0, 0, 0, 0, 1 },
            });

        // the openings' zones: the tunnel door back into the tunnels; the stairs, no turn either way (his offset in the zone is added to
        // the Info point):
        //   - a way up, the doorway's gap in the north wall: he walks in north, and comes up onto the landing of the upper floor's
        //     stairwell still facing north, up its steps -- as far across it as he was across the doorway;
        //   - a way down, the stairwell's last step and its landing: he walks in south, and comes out of the lower floor's doorway walking
        //     south, as far across it as he was across the steps.
        foreach (var (what, cellX, to) in OpeningsOf(level))
        {
            var mid = MidOf(cellX);
            if (what == Opening.TunnelDoor)
            {
                var (tx, ty, tz) = FarmLinks.TunnelSide;
                model.Zones.Add(new SceneZoneModel
                {
                    Type = 0, Num = FrancoTunnels.Scene, X0 = DoorZone.X0, X1 = DoorZone.X1, Z0 = DoorZone.Z0, Z1 = DoorZone.Z1, Y0 = FloorY - 100, Y1 = FloorY + 1500,
                    Info = new[] { tx, ty - 70, tz, FarmLinks.TunnelTurns, 0, 0, 0, 1 },
                });
                continue;
            }
            if (what == Opening.StairsUp)
            {
                // (he enters at the zone's south edge, his offset (dx, ~490): he comes up at (Info0 + dx, Info2 + ~490), a little over the
                // slope there)
                var well = OpeningsOf(to!.Value).First(o => o.What == Opening.StairsDown && o.To == level).CellX * 512;
                model.Zones.Add(new SceneZoneModel
                {
                    Type = 0, Num = SceneOf(to.Value), X0 = mid - 512, X1 = mid + 511, Z0 = NorthFace - 512, Z1 = NorthFace - 1, Y0 = FloorY - 100, Y1 = FloorY + 1500,
                    Info = new[] { well, WellFloorY + WellArriveBack / 2 + 20 - 100, WellHeadZ + WellStepsLength - WellArriveBack - 490, 0, 0, 0, 0, 1 },
                });
                continue;
            }
            // (he enters at the zone's north edge, his offset (dx, ~0): he comes out at (Info0 + dx, Info2 + ~0), as far over the floor as
            // he was over the landing -- half the zone's way back; only from the pit: the zone's top is under the floor's level)
            var (ax, az) = StairsArrival(OpeningsOf(to!.Value).First(o => o.What == Opening.StairsUp && o.To == level).CellX);
            var landing = WellHeadZ + WellStepsLength;
            model.Zones.Add(new SceneZoneModel
            {
                Type = 0, Num = SceneOf(to.Value), X0 = cellX * 512, X1 = cellX * 512 + WellWidth - 1, Z0 = landing - WellZoneBack, Z1 = landing + 511, Y0 = WellFloorY - 100, Y1 = WellFloorY + 400,
                Info = new[] { ax - WellWidth / 2, FloorY - 100, az, 0, 0, 0, 0, 1 },
            });
        }

        // the floor's things
        var context = new Context
        {
            Level = level, PropEntity = template.PropEntity, AntEntity = template.AntEntity, OwlEntity = template.OwlEntity, HenEntity = template.HenEntity,
            Point = (x, y, z) => SceneOps.AddTrackPoint(model, new SceneTrackPoint(x, y, z)),
            Say = l => lineOf((int)l),
        };
        var placed = new List<(int Actor, Placement P)>();
        var skipped = new List<string>();
        var parts = new List<(string, IEnumerable<Placement>)> { ("doorways", DoorwayPlacements(context)) };
        if (level != Level.Field) parts.Add(("lift", LiftPlacements(context)));
        parts.Add(level switch
        {
            Level.Grow => ("hydroponics", GrowPlacements(context).Concat(FieldGatePlacements(context))),
            Level.Owls => ("owl house", OwlPlacements(context)),
            Level.Field => ("barley, lamps and hens", FieldPlacements(context)),
            _ => ("ant byre", AntPlacements(context)),
        });
        foreach (var (part, things) in parts)
        {
            var n = 0;
            foreach (var p in things)
            {
                var entity = p.Kind switch { Kind.Ant => template.AntEntity, Kind.Owl => template.OwlEntity, Kind.Hen => template.HenEntity, _ => template.PropEntity };
                if (entity < 0) { skipped.Add($"{part}: {p.Kind} {p.Generic}"); continue; }
                var a = Citadel.CitadelProps.Actor(p.Kind == Kind.Ant ? DairyAnt.Facing(p.Generic, p.Beta) : p.Generic, p.X, p.Y, p.Z, p.Beta);
                a.Entity = entity; a.Anim = p.Anim; a.Life = new byte[] { 0 }; a.Track = new byte[] { 0 };
                if (p.Kind == Kind.Backdrop) a.Flags |= ObjBackground | NoPreClip;
                if (p.Kind == Kind.Stop) a.Flags |= RaceTrackScenes.InvisibleFlag;
                if (p.Carrier) { a.Flags |= RaceTrackScenes.CarrierFlag; a.Move = 3; }
                // (a thing lying flat on the floor -- the muck yard's hose: walked over, drawn before whoever stands on it)
                if (p.WalkOver) a.Armor = RaceTrackStory.WalkOverArmour;
                // (the ants and the owls stop him, each at its body's box, as the props do -- the user, 2026-12-31: "we also need to make sure
                // all NPCs including the ants have collision"; walked through until then, but for the brooder. One that walks about is
                // stopped by him in turn, and goes on when he is out of its way)
                if (p.Kind is Kind.Ant or Kind.Owl)
                {
                    a.Move = p.Track is null ? 0 : 3;
                    if (p.Track is not null && p.Track.Contains("goto_point(")) a.Flags |= ChecksActors;
                }
                else if (p.Track is not null) a.Move = 3;
                // (a hen: walked through, never in his way; hit by anything -- its life kept, the engine bursts it: RACEHENS.CPP)
                if (p.Kind == Kind.Hen) { a.Armor = RaceTrackStory.WalkOverArmour; a.LifePoints = 50; a.Move = 0; }
                var actor = SceneOps.AddActor(model, a);
                placed.Add((actor, p));
                n++;
            }
            log.Add($"The farm's {NameOf(level)}, its {part}: {n} placed");
        }
        if (skipped.Count > 0) log.Add($"The farm's {NameOf(level)}: {skipped.Count} things left out, their entity not made ({string.Join("; ", skipped.Take(6))}{(skipped.Count > 6 ? " ..." : "")})");
        var tags = placed.Where(t => t.P.Tag is not null).ToDictionary(t => t.P.Tag!, t => t.Actor);
        string Fill(string script) => System.Text.RegularExpressions.Regex.Replace(script, @"\{actor:([^}]+)\}", m =>
            tags.TryGetValue(m.Groups[1].Value, out var i) ? i.ToString() : throw new InvalidDataException($"The farm: no actor tagged {m.Groups[1].Value}"));
        foreach (var (actor, p) in placed) texts[actor] = (Fill(p.Life ?? Still), Fill(p.Track ?? Stop));

        // the people
        var people = AddPeople(level, model, texts, l => lineOf((int)l));
        if (level == Level.Field) people += AddFieldGardener(model, texts, l => lineOf((int)l));
        // (the field: what the engine's round needs to know, kept for HENFIELD.TXT)
        if (level == Level.Field) NoteField(placed);

        // ---- the scripts
        texts[0] = (Still, Stop);
        if (model.Actors.Count > SceneValidator.MaxObjects) { log.Add($"The farm left out: its {NameOf(level)} has {model.Actors.Count} actors, the engine's scene holds {SceneValidator.MaxObjects}"); return null; }
        var built = SceneScripts.Load(SceneSerializer.Write(model), SceneOf(level));
        foreach (var (actor, (life, track)) in texts) { built.SetText(actor, ScriptKind.Life, life); built.SetText(actor, ScriptKind.Track, track); }
        var result = built.Build();
        if (!result.Ok) { log.AddRange(result.Errors.Select(e => $"The farm left out: its {NameOf(level)}: {e}")); return null; }
        log.Add($"The farm's {NameOf(level)}: scene {SceneOf(level)}, {placed.Count} things placed, {people} people, {model.Actors.Count} actors");
        return result.Record!;
    }

    // ---- block libraries: a table of offsets (a uint a block), each block's entry its size (dx, dy, dz) and per cell its shape, sound and
    // brick + 1 (GridPaint)
    private static int LibraryCount(byte[] library) => library.Length < 4 ? 0 : (int)(BinaryPrimitives.ReadUInt32LittleEndian(library) / 4);
    private static byte[] EntryOf(byte[] library, int block)
    {
        var at = (int)BinaryPrimitives.ReadUInt32LittleEndian(library.AsSpan((block - 1) * 4));
        var length = 3 + library[at] * library[at + 1] * library[at + 2] * 4;
        return library.AsSpan(at, length).ToArray();
    }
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

    // the mine's stretches the walls are copied from (FrancoTunnels': the north arm's west wall, its rows' repeat and floor layer; the east
    // arm's north wall), and its floor tile's block (the painted bricks' walking sound)
    private const int NsX = 21, NsZ = 15, NsRepeat = 5, NsFloor = 14, EwX = 39, EwZ = 25, EwRepeat = 3, EwFloor = 6, EwEnd = 44, FloorBlock = 12;   // (EwEnd: the mine's column its rock slopes down to nothing in, the north wall's end on the rim)
}

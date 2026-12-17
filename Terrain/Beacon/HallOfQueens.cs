using System.Buffers.Binary;
using LBAAssembler.Assets;
using LBAAssembler.Grids;
using LBAAssembler.Lba1;
using LBAAssembler.LbaScript;
using LBAAssembler.Maps;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain.Beacon;

// The Hall of Queens (scene 409; the user, 2026-12-17: "let's have statues of just the heads in glass cases, similar to the talking heads in
// the film the return to oz. Number 4 will just be a spooky corridor for Twinsen to walk through between other areas"): a long, dim corridor
// under the sea from the shrine on the plateau's sand (scene 102) to its doorway on Beacon Head (scene 408). A scene of its own, laid anew
// in a Mosquibee room's header (Source: its light, its grid's format), every brick painted (HallOfQueens.Floors.cs):
//   - the way down from the shrine: its doorway at the top of a stair in the north-east (the shrine's wax and wicker round it, HallProps
//     ShrineArch), a landing, four steps down south to the corridor's east end -- the runner down them;
//   - the corridor, east to west: 46 cells by 7, the stone walls north and west (the camera's back), a low rim south and east; the queens'
//     cases along it, tall ones on the north wall, low ones on the south side (glass all round: seen from behind, they hide nobody), each
//     head turning to watch him while he is near and whispering as he passes (once a visit, over her head: the game goes on); the eldest's
//     grand case at the west end, by the doorway out to Beacon Head (BeaconArch) -- the first time he comes by her, her eyes snap open and
//     she shrieks (a cut-scene: the bars, him held, her shriek's sound; game variable ShriekVar), after that a word (HallOfQueens.Scene.cs);
//   - Action by any queen: a line of her own;
//   - candelabra flickering, glow-worm lanterns on the north wall, cobwebs, honey urns, dust, the worn runner; a cold draught (HallSounds);
// and outside, the ways in: the shrine and its sign on the plateau (scene 102), its door zone in; a door zone in Beacon Head's doorway (408).
// Neither door takes the car: scenes past 255 count as the outside for the engine (CubeArrowFlags), so each door is shut while he drives.
internal static partial class HallOfQueens
{
    public const int Scene = BeaconDesign.HallScene, Source = 149, Island = 7, BeaconScene = BeaconDesign.HallScene - 1;
    // the shriek heard (game variable: 0 not yet, 1 heard)
    public const int ShriekVar = 374;
    private const int Size = 64, Height = 25;
    public const int FloorLayer = 1, FloorY = (FloorLayer + 1) * 256;

    // ---- the plan (cells, inclusive): the corridor; its back walls (north, west) and rims (south, east)
    public const int X0 = 5, X1 = 50, Z0 = 29, Z1 = 35;
    public const int NorthWallZ = Z0 - 1, WestWallX = X0 - 1, SouthRimZ = Z1 + 1, EastRimX = X1 + 1;
    public const int NorthFace = Z0 * 512, WestFace = X0 * 512, SouthEdge = (Z1 + 1) * 512;
    // the way down from the shrine: the passage north of the corridor's east end (PX0-PX1), its landing (PZ0-LandingZ1, LandingLayer),
    // the steps (a layer each, down to the floor), the passage's west wall and north wall (its doorway's gap NorthDoorX0, two cells)
    public const int PX0 = 47, PX1 = 50, PZ0 = 19, LandingZ1 = 21, Steps = 4, PassWallX = PX0 - 1, PassNorthZ = PZ0 - 1;
    public const int LandingLayer = FloorLayer + Steps, LandingY = (LandingLayer + 1) * 256;
    public const int NorthDoorX0 = 48, WestDoorZ0 = 32;
    // the walls' height in layers over the floor (or the landing); the doorways' gaps open to their lintels' course
    private const int WallUp = 14, WestDoorOpen = 10, NorthDoorOpen = 11, TopLayer = LandingLayer + WallUp + 2;
    // the runner: the corridor's band (z, px from the grid's cell 0 -- from z 31.5 to 33.5), the passage's (x 48 to 50)
    private const int CorrBand0 = 31 * 48 + 24, PassBand0 = NorthDoorX0 * 48;

    // where Twinsen comes in (x, y, z, beta: 0 south, 1024 east, 2048 north, 3072 west): from the shrine on the plateau (scene 102's door
    // zone), on the landing under its doorway, walking south down the stairs; from Beacon Head's doorway (scene 408's), inside the west
    // doorway walking east. (The doors' zones add his place along the door: these are the middles.)
    public static readonly (int X, int Y, int Z, int Beta) FromShrine = (NorthDoorX0 * 512 + 512, LandingY, 20 * 512 + 256, 0),
        FromBeacon = (3400, FloorY, WestDoorZ0 * 512 + 512, 1024);
    // the change-cube zones' ids (Info4: set_change_cube's), shut while he drives
    private const int ShrineDoorId = 91, BeaconDoorId = 92;
    private const int Driving = 12;

    public static bool Built(string gameDirectory)
    {
        var path = Path.Combine(gameDirectory, "SCENE.HQR");
        if (!File.Exists(path)) return false;
        var scenes = HqrFile.Parse(File.ReadAllBytes(path));
        return Scene + 1 < scenes.Count && !scenes.IsEmpty(Scene + 1);
    }

    public static List<string> Install(string gameDirectory)
    {
        var log = new List<string>();
        try { return Build(gameDirectory, log); }
        catch (Exception e) when (e is InvalidDataException or IOException or InvalidOperationException or ArgumentException or IndexOutOfRangeException)
        {
            log.Add($"The Hall of Queens left out: {e.Message}");
            return log;
        }
    }

    private static List<string> Build(string gameDirectory, List<string> log)
    {
        var scenePath = Path.Combine(gameDirectory, "SCENE.HQR");
        var bkgPath = Path.Combine(gameDirectory, "LBA_BKG.HQR");
        var store = new SceneStore(SceneGame.Lba2, gameDirectory);
        if (Built(gameDirectory)) { log.Add($"The Hall of Queens: scene {Scene} is built already"); return log; }
        if (!store.SceneExists(Source) || !store.SceneExists(BeaconDesign.ShrineScene) || !store.SceneExists(BeaconScene))
        { log.Add($"The Hall of Queens left out: no scene {Source} (its header), {BeaconDesign.ShrineScene} (the plateau) or {BeaconScene} (Beacon Head)"); return log; }

        log.AddRange(HallProps.Install(gameDirectory));
        var propEntity = HallProps.Entity(gameDirectory);
        if (propEntity < 0) { log.Add("The Hall of Queens left out: its bodies could not be made"); return log; }

        // ---- the grid: the source room's emptied, the hall laid anew in it, a library of its own (every block a painted brick)
        var bkg = HqrFile.Parse(File.ReadAllBytes(bkgPath));
        var header = new MapBricks.BkgHeader(bkg.Read(0));
        var table = bkg.Read(header.Brk + header.MaxBrk);
        var type = table[Source * 2];
        var raw = bkg.Read(header.Gri + table[Source * 2 + 1]);
        var shape = Lba2GridBackend.ToLba1Shape(raw);
        var was = Lba1GridCodec.Decode(shape);
        var firstLibrary = header.Brk - header.Bll;
        if (firstLibrary + 1 > 256) { log.Add("The Hall of Queens left out: LBA_BKG.HQR has no room for another block library"); return log; }
        var oldLibrary = bkg.Read(header.Bll + raw[0]);
        bkg.InsertAt(header.Brk, oldLibrary); header.Brk += 1;
        byte[]? Brick(int b) => b >= 0 && b < header.MaxBrk && !bkg.IsEmpty(header.Brk + b) ? bkg.Read(header.Brk + b) : null;
        int AddBrick(byte[] bytes)
        {
            if (header.MaxBrk + 1 > MapBricks.RaceEngineMaxBricks) throw new InvalidDataException($"LBA_BKG.HQR has {MapBricks.RaceEngineMaxBricks} bricks already: the engine holds no more.");
            bkg.InsertAt(header.Brk + header.MaxBrk, bytes);
            header.MaxBrk += 1;
            return header.MaxBrk - 1;
        }
        // (the painted bricks' shape: the source library's brick with the most pixels a cube's width across -- a whole cube)
        GphImage? cube = null;
        var seen = new HashSet<int>();
        var sound = 0;
        for (var b = 1; b <= GridPaint.BlockCount(oldLibrary); b++)
            foreach (var e in GridPaint.Entries(oldLibrary, b))
                if (seen.Add(e.Brick) && Brick(e.Brick) is { Length: >= 4 } bytes && GphImage.Decode(bytes) is { Width: 48 } image &&
                    (cube is null || image.Opaque.Count(o => o) > cube.Opaque.Count(o => o)))
                { cube = image; sound = e.Sound; }
        if (cube is null) { log.Add($"The Hall of Queens left out: scene {Source}'s library has no brick a cube's shape"); return log; }

        var library = Array.Empty<byte>();
        var painted = new Dictionary<string, int>();
        // (a block: its collision -- 1 a whole cube, SlopeNorth a step walked down as a ramp, drawn as the step it is -- its sound, its brick)
        int Painted(string key, Func<ArcadeCarpet.BrickFace, float, float, byte> colour, byte collision)
        {
            key = $"{key}|{collision}";
            if (painted.TryGetValue(key, out var have)) return have;
            if (LibraryCount(library) >= 255) throw new InvalidDataException("the hall's library is full (255 blocks): fewer grounds or shades");
            var brick = AddBrick(Citadel.CitadelMuseum.EncodeBrick(ArcadeCarpet.PaintBrick(cube, colour)));
            library = AppendEntry(library, new byte[] { 1, 1, 1, collision, (byte)sound, (byte)((brick + 1) & 255), (byte)((brick + 1) >> 8) });
            return painted[key] = LibraryCount(library);
        }
        var (grid, note) = Lay(was, raw, shape, Painted);
        log.Add($"{note}; its library {LibraryCount(library)} blocks, all painted");
        bkg.SetStored(header.Bll + firstLibrary, library);
        if (header.MaxBll < (uint)library.Length) header.MaxBll = (uint)library.Length;

        // ---- the lines (the whispers and the eldest's word after the shriek said over the speaker's head), the sounds
        var first = RaceTrackStory.GroupB.AddLines(gameDirectory, BeaconDesign.Texts, QueenLines, log, "The Hall of Queens'");
        foreach (var line in Said) RaceTrackStory.GroupB.MarkSay(gameDirectory, BeaconDesign.Texts, first + (int)line, log, $"the Hall of Queens' {line}");
        int Say(QueenLine l) => first + (int)l;
        var draught = HallSounds.InstallDraught(gameDirectory);
        var shriek = HallSounds.InstallShriek(gameDirectory);

        var record = BuildHall(store, propEntity, Say, draught, shriek, log);
        if (record is null) return log;
        var plateau = BuildPlateau(store, propEntity, Say(QueenLine.Sign), log);
        if (plateau is null) return log;
        var beacon = BuildBeacon(store, log);
        if (beacon is null) return log;

        // ---- saved: the grid after the others, the hall in its new slot, the plateau and Beacon Head in theirs -- all at once
        var gridNumber = header.Grm - header.Gri;
        if (gridNumber > 255) { log.Add("The Hall of Queens left out: LBA_BKG.HQR has 256 grids already"); return log; }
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
        var scenes = HqrFile.Parse(File.ReadAllBytes(scenePath));
        while (scenes.Count <= Scene + 1) scenes.Slots.Add(new HqrFile.Slot());
        foreach (var (number, bytes) in new[] { (Scene, record), (BeaconDesign.ShrineScene, plateau), (BeaconScene, beacon) })
        {
            scenes.SetStored(number + 1, bytes);
            if (bytes.Length > BinaryPrimitives.ReadInt32LittleEndian(scenes.Read(0)))
            { var size = new byte[4]; BinaryPrimitives.WriteInt32LittleEndian(size, bytes.Length); scenes.SetStored(0, size); }
        }
        new FileTransaction().Write(bkgPath, bkg.ToBytes()).Write(scenePath, scenes.ToBytes()).Commit();
        log.Add($"The Hall of Queens: scene {Scene} (grid {gridNumber}, library {firstLibrary}, {painted.Count} bricks painted), props entity {propEntity}, " +
                $"lines {first}-{first + QueenLines.Length - 1} of text file {BeaconDesign.Texts}, sounds {draught} (the draught) and {shriek} (the shriek), game variable {ShriekVar} (the shriek heard)");
        return log;
    }

    // ---- the grid
    // (a brick's collision shape: a slope rising towards the north, a layer over its cell -- OBJECT.CPP ReajustPos, case 4)
    private const byte Whole = 1, SlopeNorth = 4;
    // the floor's top layer at a cell (-1 none: outside the hall)
    public static int FloorTop(int x, int z)
    {
        if (x >= X0 && x <= X1 && z >= Z0 && z <= Z1) return FloorLayer;
        if (x >= PX0 && x <= PX1 && z >= PZ0 && z <= NorthWallZ)
        {
            if (z <= LandingZ1 + 1) return LandingLayer;               // the landing, and the first step's top level with it
            var s = z - (LandingZ1 + 1);                                // (the steps, each a layer lower)
            return s < Steps ? LandingLayer - s : FloorLayer;
        }
        if (x == WestWallX && z >= WestDoorZ0 && z <= WestDoorZ0 + 1) return FloorLayer;        // the west doorway's gap
        if (z == PassNorthZ && x >= NorthDoorX0 && x <= NorthDoorX0 + 1) return LandingLayer;   // the shrine's doorway's gap
        return -1;
    }
    private static bool IsStep(int x, int z) => x >= PX0 && x <= PX1 && z >= LandingZ1 + 1 && z < LandingZ1 + 1 + Steps;

    // the pools of light on the floor: before each case (its teal), under the lanterns (their green), round the candelabra (amber)
    private static IEnumerable<Glow> Glows()
    {
        foreach (var q in Queens)
        {
            if (q.Grand) yield return new Glow(q.CaseX, q.CaseZ + 900, 2000, Tint.Ghost);
            else if (q.North) yield return new Glow(q.CaseX, NorthFace + 900, 1500, Tint.Ghost);
            else yield return new Glow(q.CaseX, SouthEdge - 900, 1400, Tint.Ghost);
        }
        foreach (var (x, _, z) in Lanterns) yield return new Glow(x, z + 700, 1300, Tint.Worm);
        foreach (var (x, _, z) in Candelabra) yield return new Glow(x, z, 1300, Tint.Amber);
    }
    private static (Tint Tint, int Level) LightAt(List<Glow> glows, int x, int z)
    {
        float cx = x * 512 + 256, cz = z * 512 + 256, best = 0;
        var tint = Tint.None;
        foreach (var g in glows)
        {
            var d = MathF.Sqrt((cx - g.X) * (cx - g.X) + (cz - g.Z) * (cz - g.Z));
            if (d >= g.Reach) continue;
            var t = 1 - d / g.Reach;
            if (t > best) { best = t; tint = g.Tint; }
        }
        return best > 0.55f ? (tint, 2) : best > 0.18f ? (tint, 1) : (Tint.None, 0);
    }

    private static (byte[] Grid, string Note) Lay(byte[] was, byte[] raw, byte[] shape, Func<string, Func<ArcadeCarpet.BrickFace, float, float, byte>, byte, int> painted)
    {
        int At(int x, int y, int z) => ((z * Size + x) * Height + y) * 2;
        var room = new byte[was.Length];
        void Put(int x, int y, int z, int block) { room[At(x, y, z)] = (byte)block; room[At(x, y, z) + 1] = 0; }
        void Solid(int x, int y, int z) { room[At(x, y, z)] = 0; room[At(x, y, z) + 1] = 1; }
        var glows = Glows().ToList();

        // the floor: each cell its look, a column down to the grid's foot; the steps' tops walked as slopes, their risers painted
        var floorCells = 0;
        for (var z = 0; z < Size; z++)
            for (var x = 0; x < Size; x++)
            {
                var top = FloorTop(x, z);
                if (top < 0) continue;
                var (tint, level) = IsStep(x, z) || top == LandingLayer ? (Tint.None, 0) : LightAt(glows, x, z);
                int? corr = z >= 31 && z <= 33 && x >= WestWallX && x <= PX1 ? z * 48 - CorrBand0 : null;
                int? pass = x >= NorthDoorX0 && x <= NorthDoorX0 + 1 && z >= PassNorthZ && z <= 31 ? x * 48 - PassBand0 : null;
                var passEnd = z == 31 ? 24 : 48;
                var wear = (int)(Hash(x, z * 3) % 2);
                var edge = z == Z0 && x <= PassWallX ? 1 : x == X0 || x == PX0 && z < Z0 ? 2 : 0;
                var look = new Look(x & 1, z & 1, tint, level, corr, pass, passEnd, wear, edge, IsStep(x, z));
                Put(x, top, z, painted($"f{look}", FloorPaint(look), IsStep(x, z) ? SlopeNorth : Whole));
                var under = new Look(x & 1, 0, Tint.None, 0, null, null, 48, 0, 0, false);
                for (var y = 0; y < top; y++) Put(x, y, z, painted($"u{under}", FloorPaint(under), Whole));
                floorCells++;
            }

        // the back walls: the corridor's north (z NorthWallZ) and west (x WestWallX), the passage's west (x PassWallX) and north
        // (z PassNorthZ); each column from the grid's foot to its top, its courses counted from the floor beside it; the doorways' gaps
        // open to their lintels; solid over every wall to the top
        var walls = 0;
        void WallColumn(int x, int z, int floorTop, int openTo, Tint tint, int level)
        {
            // (a doorway's gap: its floor the floor's, laid already)
            var foot = new WallLook(1, WallUp, Tint.None, 0, false);
            if (openTo == 0) for (var y = 0; y <= floorTop; y++) Put(x, y, z, painted($"w{foot}", WallPaint(foot), Whole));
            for (var up = openTo; up < WallUp; up++)
            {
                var lit = up >= 1 && up <= 4 ? (tint, up <= 2 ? level : Math.Max(0, level - 1)) : (Tint.None, 0);
                var w = new WallLook(up, WallUp, lit.Item2 > 0 ? lit.Item1 : Tint.None, lit.Item2, false);
                Put(x, floorTop + 1 + up, z, painted($"w{w}", WallPaint(w), Whole));
            }
            for (var y = floorTop + 1 + WallUp; y <= TopLayer; y++) Solid(x, y, z);
            walls++;
        }
        // (behind each case on the north wall its teal)
        (Tint, int) Behind(int x)
        {
            foreach (var q in Queens.Where(q => q.North))
            {
                var d = Math.Abs(x * 512 + 256 - q.CaseX);
                if (d < (q.Grand ? 600 : 400)) return (Tint.Ghost, 2);
                if (d < (q.Grand ? 1100 : 900)) return (Tint.Ghost, 1);
            }
            return (Tint.None, 0);
        }
        for (var x = WestWallX; x <= PassWallX; x++) { var (t, l) = Behind(x); WallColumn(x, NorthWallZ, FloorLayer, 0, t, l); }
        for (var z = Z0; z < SouthRimZ; z++) WallColumn(WestWallX, z, FloorLayer, z >= WestDoorZ0 && z <= WestDoorZ0 + 1 ? WestDoorOpen : 0, Tint.None, 0);
        for (var z = PassNorthZ + 1; z < NorthWallZ; z++) WallColumn(PassWallX, z, Math.Max(FloorLayer, FloorTop(PX0, z)), 0, Tint.None, 0);
        for (var x = PassWallX; x <= EastRimX; x++) WallColumn(x, PassNorthZ, LandingLayer, x >= NorthDoorX0 && x <= NorthDoorX0 + 1 ? NorthDoorOpen : 0, Tint.None, 0);

        // the rims on the open sides, south (z SouthRimZ) and east (x EastRimX): a course over the floor beside them, solid over it
        var rims = 0;
        void RimColumn(int x, int z, int floorTop)
        {
            for (var y = 0; y <= floorTop + 1; y++) Put(x, y, z, painted($"r{Math.Min(floorTop + 1 - y, 2)}", RimPaint(Math.Min(floorTop + 1 - y, 2)), Whole));
            for (var y = floorTop + 2; y <= TopLayer; y++) Solid(x, y, z);
            rims++;
        }
        for (var x = WestWallX; x <= EastRimX; x++) RimColumn(x, SouthRimZ, FloorLayer);
        for (var z = PZ0; z < SouthRimZ; z++) RimColumn(EastRimX, z, Math.Max(FloorLayer, FloorTop(PX1, z)));

        var edits = new List<Lba1GridCell>();
        for (var z = 0; z < Size; z++)
            for (var x = 0; x < Size; x++)
                for (var y = 0; y < Height; y++)
                    if (room[At(x, y, z)] != was[At(x, y, z)] || room[At(x, y, z) + 1] != was[At(x, y, z) + 1] || room[At(x, y, z)] != 0)
                        edits.Add(new Lba1GridCell(x, y, z, room[At(x, y, z)], room[At(x, y, z) + 1]));
        // (the used-block bitmap the engine loads bricks by, emptied first: the source's names its own library's blocks)
        var blank = (byte[])shape.Clone();
        Array.Clear(blank, blank.Length - 32, 32);
        var grid = Lba2GridBackend.FromLba1Shape(raw, Lba1GridEdit.SetCells(blank, edits));
        return (grid, $"The Hall of Queens' grid: {floorCells} cells of floor (the corridor {X1 - X0 + 1} by {Z1 - Z0 + 1}, a stair of {Steps} steps down from the shrine's doorway), {walls} wall columns, {rims} rim columns, {edits.Count} cells");
    }

    // ---- block libraries (as the hot spring's): a table of offsets, each block's entry its size and per cell its shape, sound and brick + 1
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

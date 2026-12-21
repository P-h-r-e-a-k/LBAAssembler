using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LBAAssembler.Assets;
using LBAAssembler.Grids;
using LBAAssembler.Lba1;
using LBAAssembler.LbaScript;
using LBAAssembler.Maps;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain.DottieCave;

// Dottie's caves, the coffee flask hunt's last two stops (the user, 2026-12-20, plan v3: "Cave 183, REDESIGNED: three valves, Mild, Medium,
// Strong -- turn them in order: the door to the camp opens (a wrong order just hisses and resets)"; "Cave 184, REDESIGNED: Dottie's old camp
// -- a map table, a gramophone, her tin chest -- open the chest: the last note and THE FLASK, full"; 2026-12-21: "Let's start please").
// The two rooms behind the islet across from the Hacienda (scene 73, its rock fall and Dottie's red wedge: RaceTrackStory.DottieIslet),
// both laid anew on the game's own two grids' shapes, every brick painted here (DottieCaves.Paint.cs), the game's actors (its guards, its
// bonuses, the protection spell's pickup in 184 -- the sand filters' square now) all gone:
//   - the valve grotto (183): a sandstone cave the sea seeps into, the causeway in from the islet's mouth at its south side; on its north
//     wall Dottie's valve wall -- three standpipes, their tags one, two and three coffee beans (Strong, Mild and Medium, west to east: not
//     in their order), her copper boiler, the note she painted on the rock (note 16) -- and the doorway to her camp, an iron grate in it,
//     her PIT STOP sign over it. Turned in the order her note gives (Mild, Medium, Strong) the boiler clunks and swings the grate open;
//     in another order the boiler hisses its steam and the valves spin back shut;
//   - Dottie's old camp (184): through the doorway's tunnel, a cave lived in -- her map table with the stage maps over it and its chair, a
//     gramophone on a crate, her stove and coffee pot, a camp bed, pennants and a rally poster, lanterns -- and her tin chest against the
//     north wall: opened, the last note (17) and the flask (the Dissidents' ring's square, 16), full.
// Their numbers (game variables): RaceTrackStory.CoffeeHunt -- HuntNotes 382 (the last note Twinsen has), DottieCave 387 (0 the rock fall,
// 1 open, 2 the camp's grate open, 3 the chest opened), FlaskDrinks 383. A note found is shown by the engine itself, as read from her book:
// a lead-in line here, then RaceTrackStory.NoteGiven: 382 set to the note's number and PaceNoteShow (389) to 1, last.
internal static partial class DottieCaves
{
    public const int Islet = 73, Grotto = 183, Camp = 184, DesertTexts = 5;
    // the hunt's numbers (RaceTrackStory.CoffeeHunt's; a note given with its NoteGiven: 382 the note, then 389 = 1, which the engine shows
    // and puts back to 0)
    private const int HuntNotes = RaceTrackStory.HuntNotes, FlaskDrinks = RaceTrackStory.FlaskDrinks, DottieCave = RaceTrackStory.DottieCave,
        FlaskSlot = RaceTrackStory.FlaskSlot, FlaskFull = RaceTrackStory.FlaskFull, CampOpen = RaceTrackStory.CampOpen, ChestOpened = RaceTrackStory.ChestOpened;

    private const int Size = 64, Height = 25;
    public const int FloorLayer = 2, FloorY = (FloorLayer + 1) * 256;
    private const int TopLayer = FloorLayer + 13, RimFoot = FloorLayer - 2, RimTop = FloorLayer + 1;

    // A cave's plan (cells, inclusive): its floor; its way in, a causeway out of its south side (PassX0-PassX1, to PassZ1); a doorway in its
    // north wall (GapX0-GapX1, -1: none) and the tunnel behind it north to TunnelZ0
    public sealed record Plan(int Scene, int X0, int X1, int Z0, int Z1, int PassX0, int PassX1, int PassZ1, int GapX0 = -1, int GapX1 = -1, int TunnelZ0 = 0)
    {
        public int WestFace => X0 * 512;
        public int NorthFace => Z0 * 512;
        public int EastEdge => (X1 + 1) * 512;
        public int SouthEdge => (Z1 + 1) * 512;
        public int PassMidX => (PassX0 + PassX1 + 1) * 256;
    }
    public static readonly Plan GrottoPlan = new(Grotto, 14, 33, 20, 35, 23, 24, 43, 29, 30, 15);
    public static readonly Plan CampPlan = new(Camp, 18, 33, 18, 31, 25, 26, 38);

    // ---- the ways between them (units): each door zone, and where it puts Twinsen in the next scene (as the engine does: the zone's Info
    // point plus his offset in the zone, turned Info[3] quarter turns)
    // the islet's mouth into the grotto: he walks south into the rocks' gap and comes in walking north up the causeway (two turns)
    public const int IsletDoorX0 = 21350, IsletDoorX1 = 22150, IsletDoorZ0 = 19000, IsletDoorZ1 = 19455, IsletSwitch = 1;
    public static int[] IsletDoorInfo => new[] { 12688, FloorY, 21800, 2, IsletSwitch, 0, 0, 0 };
    // the grotto's causeway's end out to the islet: he walks south into it and comes out before the mouth walking north (two turns)
    public static int GrottoOutZ0 => (GrottoPlan.PassZ1) * 512;
    public static readonly int[] GrottoOutInfo = { 22258, 300, 18700, 2, 0, 0, 0, 1 };
    // the grotto's tunnel into the camp (switched on once the grate is open: CampSwitch): north into it, in walking north up the camp's way in
    public const int CampSwitch = 2;
    public const int TunnelDoorZ0 = 17 * 512, TunnelDoorZ1 = 18 * 512 + 255;
    public static readonly int[] TunnelDoorInfo = { 12800, FloorY, 18133, 0, CampSwitch, 0, 0, 0 };
    // the camp's way out, back to the grotto: south into it, out before the doorway walking south
    public static int CampOutZ0 => CampPlan.PassZ1 * 512;
    public static readonly int[] CampOutInfo = { 14900, FloorY, 10700, 0, 0, 0, 0, 1 };

    // ---- the grotto's things (units): the valve wall on the north wall's face, its stands 1,536 apart -- Strong, Mild, Medium, west to east
    public static readonly int ValveZ = GrottoPlan.NorthFace + 300;
    public static readonly (int X, int Generic, string Name)[] Valves =
    {
        (11008, DottieCaveProps.ValveMild, "Mild"), (12544, DottieCaveProps.ValveMedium, "Medium"), (9472, DottieCaveProps.ValveStrong, "Strong"),
    };
    public static readonly (int X, int Z) BoardAt = (7936, GrottoPlan.NorthFace), BoilerAt = (13950, GrottoPlan.NorthFace + 520), FrameAt = (15360, GrottoPlan.NorthFace),
        GrateHinge = (14805, GrottoPlan.NorthFace + 80);
    public static readonly (int X, int Z) ChestAt = (13300, CampPlan.NorthFace + 320), TableAt = (11000, 12000);

    public enum Kind { Prop, Backdrop }
    public sealed record Placement(Kind Kind, int Generic, int X, int Y, int Z, int Beta = 0, string? Tag = null);

    private const string Still = "void comportement_0()\n{\n}\n", Stop = "label(0);\nstop();\n";
    private const uint ObjBackground = 1u << 13, NoPreClip = 1u << 19;

    public static List<string> Install(string gameDirectory)
    {
        var log = new List<string>();
        try { return Build(gameDirectory, log); }
        catch (Exception e) when (e is InvalidDataException or IOException or InvalidOperationException or ArgumentException or IndexOutOfRangeException or ScriptCompileException)
        {
            log.Add($"Dottie's caves left out: {e.Message}");
            return log;
        }
    }

    private static List<string> Build(string gameDirectory, List<string> log)
    {
        var scenePath = Path.Combine(gameDirectory, "SCENE.HQR");
        var bkgPath = Path.Combine(gameDirectory, "LBA_BKG.HQR");
        var store = new SceneStore(SceneGame.Lba2, gameDirectory);
        if (!store.SceneExists(Grotto) || !store.SceneExists(Camp) || !store.SceneExists(Islet)) { log.Add($"Dottie's caves left out: no scene {Grotto}, {Camp} or {Islet}"); return log; }
        var oldGrotto = store.Load(Grotto);
        var oldCamp = store.Load(Camp);
        if (!oldGrotto.Zones.Any(z => z.Type == 0 && z.Num == Islet) || !oldCamp.Zones.Any(z => z.Type == 0 && z.Num == Grotto))
        { log.Add($"Dottie's caves left out: scenes {Grotto} and {Camp} aren't the game's caves (built already?)"); return log; }

        log.AddRange(DottieCaveProps.Install(gameDirectory));
        var propEntity = DottieCaveProps.Entity(gameDirectory);
        if (propEntity < 0) { log.Add("Dottie's caves left out: their bodies could not be made"); return log; }
        var sounds = DottieCaveSounds.Install(gameDirectory);

        // ---- the two grids: the game's own, emptied and laid anew, each with a library of its own (every block a painted brick)
        var bkg = HqrFile.Parse(File.ReadAllBytes(bkgPath));
        var header = new MapBricks.BkgHeader(bkg.Read(0));
        var table = bkg.Read(header.Brk + header.MaxBrk);
        var firstLibrary = header.Brk - header.Bll;
        if (firstLibrary + 2 > 256) { log.Add("Dottie's caves left out: LBA_BKG.HQR has no room for two more block libraries"); return log; }
        var plans = new[] { GrottoPlan, CampPlan };
        var raws = plans.Select(p => bkg.Read(header.Gri + table[p.Scene * 2 + 1])).ToArray();
        var types = plans.Select(p => table[p.Scene * 2]).ToArray();
        var oldLibrary = bkg.Read(header.Bll + raws[0][0]);
        bkg.InsertAt(header.Brk, oldLibrary); bkg.InsertAt(header.Brk + 1, oldLibrary); header.Brk += 2;
        byte[]? Brick(int b) => b >= 0 && b < header.MaxBrk && !bkg.IsEmpty(header.Brk + b) ? bkg.Read(header.Brk + b) : null;
        int AddBrick(byte[] bytes)
        {
            if (header.MaxBrk + 1 > MapBricks.RaceEngineMaxBricks) throw new InvalidDataException($"LBA_BKG.HQR has {MapBricks.RaceEngineMaxBricks} bricks already: the engine holds no more.");
            bkg.InsertAt(header.Brk + header.MaxBrk, bytes);
            header.MaxBrk += 1;
            return header.MaxBrk - 1;
        }
        // (the painted bricks' shape: the grotto's library's brick with the most pixels a cube's width across -- a whole cube -- and its sound)
        GphImage? cube = null;
        var seen = new HashSet<int>();
        var sound = 0;
        for (var b = 1; b <= GridPaint.BlockCount(oldLibrary); b++)
            foreach (var e in GridPaint.Entries(oldLibrary, b))
                if (seen.Add(e.Brick) && Brick(e.Brick) is { Length: >= 4 } bytes && GphImage.Decode(bytes) is { Width: 48 } image &&
                    (cube is null || image.Opaque.Count(o => o) > cube.Opaque.Count(o => o)))
                { cube = image; sound = e.Sound; }
        if (cube is null) { log.Add("Dottie's caves left out: the grotto's library has no brick a cube's shape"); return log; }
        // (a painting is one brick whichever cave has it; each cave's library its blocks)
        var bricks = new Dictionary<string, int>();
        var grids = new byte[2][];
        var libraries = new byte[2][];
        for (var k = 0; k < 2; k++)
        {
            var library = Array.Empty<byte>();
            var blocks = new Dictionary<string, int>();
            int Painted(string key, Func<ArcadeCarpet.BrickFace, float, float, byte> colour, bool solid)
            {
                if (blocks.TryGetValue(key, out var have)) return have;
                if (LibraryCount(library) >= 255) throw new InvalidDataException($"cave {plans[k].Scene}'s library is full (255 blocks): fewer grounds or shades");
                if (!bricks.TryGetValue(key, out var brick)) bricks[key] = brick = AddBrick(Citadel.CitadelMuseum.EncodeBrick(ArcadeCarpet.PaintBrick(cube, colour)));
                library = AppendEntry(library, new byte[] { 1, 1, 1, (byte)(solid ? 1 : 0), (byte)sound, (byte)((brick + 1) & 255), (byte)((brick + 1) >> 8) });
                return blocks[key] = LibraryCount(library);
            }
            var shape = Lba2GridBackend.ToLba1Shape(raws[k]);
            var (grid, note) = Lay(plans[k], Lba1GridCodec.Decode(shape), raws[k], shape, Painted);
            log.Add($"{note}; its library {LibraryCount(library)} blocks, all painted");
            grids[k] = grid;
            libraries[k] = library;
            bkg.SetStored(header.Bll + firstLibrary + k, library);
            if (header.MaxBll < (uint)library.Length) header.MaxBll = (uint)library.Length;
        }

        // ---- the scenes, their lines into the Desert's text file
        var firstLine = RaceTrackStory.GroupB.AddLines(gameDirectory, DesertTexts, Lines, log, "Dottie's caves'");
        int Say(Line l) => firstLine + (int)l;
        var grottoRecord = BuildGrotto(store, oldGrotto, propEntity, sounds, Say, log);
        var campRecord = BuildCamp(store, oldCamp, propEntity, sounds, Say, log);
        if (grottoRecord is null || campRecord is null) return log;

        // ---- saved: the grids after the others, the scenes in their slots
        var gridNumber = header.Grm - header.Gri;
        if (gridNumber + 1 > 255) { log.Add("Dottie's caves left out: LBA_BKG.HQR has no room for two more grids"); return log; }
        for (var k = 0; k < 2; k++)
        {
            grids[k][0] = (byte)(firstLibrary + k);
            bkg.InsertAt(header.Grm, grids[k]);
            header.Grm += 1; header.Bll += 1; header.Brk += 1;
            if (header.MaxGri < (uint)grids[k].Length) header.MaxGri = (uint)grids[k].Length;
            var (brickBytes, usedBricks) = MapBricks.UsedBrickBytes(grids[k], libraries[k], b => b < header.MaxBrk && !bkg.IsEmpty(header.Brk + b) ? BinaryPrimitives.ReadUInt32LittleEndian(bkg.ExtentOf(header.Brk + b)) : 0);
            if (header.MaxBrickCube < (uint)((usedBricks + 1) * 4 + brickBytes)) header.MaxBrickCube = (uint)((usedBricks + 1) * 4 + brickBytes);
            if (header.MaxMaskCube < (uint)((usedBricks + 1) * 4 + brickBytes + usedBricks * 64)) header.MaxMaskCube = (uint)((usedBricks + 1) * 4 + brickBytes + usedBricks * 64);
        }
        bkg.SetStored(0, header.Bytes);
        table = bkg.Read(header.Brk + header.MaxBrk);
        for (var k = 0; k < 2; k++) { table[plans[k].Scene * 2] = types[k]; table[plans[k].Scene * 2 + 1] = (byte)(gridNumber + k); }
        bkg.SetStored(header.Brk + header.MaxBrk, table);
        var scenes = HqrFile.Parse(File.ReadAllBytes(scenePath));
        foreach (var (number, bytes) in new[] { (Grotto, grottoRecord), (Camp, campRecord) })
        {
            scenes.SetStored(number + 1, bytes);
            if (bytes.Length > BinaryPrimitives.ReadInt32LittleEndian(scenes.Read(0)))
            { var size = new byte[4]; BinaryPrimitives.WriteInt32LittleEndian(size, bytes.Length); scenes.SetStored(0, size); }
        }
        new FileTransaction().Write(bkgPath, bkg.ToBytes()).Write(scenePath, scenes.ToBytes()).Commit();
        log.Add($"Dottie's caves: scenes {Grotto} and {Camp} (grids {gridNumber} and {gridNumber + 1}, libraries {firstLibrary} and {firstLibrary + 1}, {bricks.Count} bricks painted), props entity {propEntity}; " +
                $"sounds: rumble {sounds.Rumble}, hiss {sounds.Hiss}, squeak {sounds.Squeak}, clunk {sounds.Clunk}, creak {sounds.Creak}");
        return log;
    }

    // ---- a cave's grid
    private static (byte[] Grid, string Note) Lay(Plan p, byte[] was, byte[] raw, byte[] shape, Func<string, Func<ArcadeCarpet.BrickFace, float, float, byte>, bool, int> painted)
    {
        int At(int x, int y, int z) => ((z * Size + x) * Height + y) * 2;
        var room = new byte[was.Length];
        void Put(int x, int y, int z, int block) { room[At(x, y, z)] = (byte)block; room[At(x, y, z) + 1] = 0; }
        void Solid(int x, int y, int z) { room[At(x, y, z)] = 0; room[At(x, y, z) + 1] = 1; }
        void Ground(int x, int z, Cell cell, float shade)
        {
            var (key, paint) = Paint(cell, x & 1, z & 1, 0, shade);
            Put(x, FloorLayer, z, painted(key, paint, true));
        }
        var light = LightMap(p);
        int floorCells = 0, walls = 0, rims = 0;
        // the floor: each cell its ground (flat: the caves' floors are level -- the rock's beds and the rugs are painted)
        for (var z = p.Z0; z <= p.Z1; z++)
            for (var x = p.X0; x <= p.X1; x++) { Ground(x, z, CellOf(p, x, z), light[x, z]); floorCells++; }
        // the back walls, north and west: sandstone in beds, each column its own height (the roof's line ragged), solid over it
        int WallHigh(int along, int salt) => 8 + (int)(Hash(along / 2 + salt * 31, salt) % 4) + (along % 5 == 0 ? 1 : 0);
        void Wall(int x, int z, int high, int px, int from = 0)
        {
            for (var up = from; up < high; up++)
            {
                var (key, paint) = WallPaint(up, high, px);
                Put(x, FloorLayer + 1 + up, z, painted(key, paint, true));
            }
            var (fk, fp) = WallPaint(0, high, px);
            if (from == 0) Put(x, FloorLayer, z, painted(fk, fp, true));
            for (var y = FloorLayer + 1 + high; y <= TopLayer; y++) Solid(x, y, z);
            walls++;
        }
        bool Gap(int x) => x >= p.GapX0 && x <= p.GapX1;
        for (var x = p.X0 - 1; x <= p.X1 + 1; x++)
        {
            if (!Gap(x)) { Wall(x, p.Z0 - 1, WallHigh(x, 1), x & 1); continue; }
            // (the doorway: its floor through the wall, open DoorHigh layers, the rock over it its lintel)
            Ground(x, p.Z0 - 1, new Cell(Floor.Boards), -0.5f);
            for (var y = FloorLayer + 1; y <= FloorLayer + DoorHigh; y++) Put(x, y, p.Z0 - 1, 0);
            Wall(x, p.Z0 - 1, DoorHigh + 3, x & 1, DoorHigh);
        }
        for (var z = p.Z0; z <= p.Z1 + 1; z++) Wall(p.X0 - 1, z, WallHigh(z, 2), z & 1);
        // the tunnel behind the doorway: boards on its floor, rock either side and at its end, a roof over it no one sees
        if (p.GapX0 >= 0)
            for (var z = p.TunnelZ0 - 1; z <= p.Z0 - 2; z++)
                for (var x = p.GapX0 - 1; x <= p.GapX1 + 1; x++)
                {
                    if (z >= p.TunnelZ0 && Gap(x))
                    {
                        Ground(x, z, new Cell(Floor.Boards), -1.5f);
                        for (var y = FloorLayer + 1; y <= FloorLayer + DoorHigh; y++) Put(x, y, z, 0);
                        for (var y = FloorLayer + DoorHigh + 1; y <= TopLayer; y++) Solid(x, y, z);
                    }
                    else Wall(x, z, DoorHigh + 3, (x + z) & 1);
                }
        // the open sides, south and east: a low rim of rock, solid over it; the causeway through the south one; beyond them the cave's
        // outer ground (the grotto's the sea come in, the camp's dark sand) a layer down, solid over it
        bool Causeway(int x) => x >= p.PassX0 && x <= p.PassX1;
        void RimColumn(int x, int z, bool south, bool east)
        {
            for (var y = RimFoot; y <= RimTop; y++) Put(x, y, z, painted($"rim{RimTop - y}{(south ? 1 : 0)}{(east ? 1 : 0)}", Rim(RimTop - y, south, east), true));
            for (var y = RimTop + 1; y <= TopLayer; y++) Solid(x, y, z);
            rims++;
        }
        void Beyond(int x, int z)
        {
            if (x < 0 || x >= Size || z < 0 || z >= Size) return;
            var (key, paint) = Paint(new Cell(p.Scene == Grotto ? Floor.Sea : Floor.Dark), x & 1, z & 1, 0, 0);
            Put(x, FloorLayer - 1, z, painted(key, paint, true));
            for (var y = FloorLayer; y <= TopLayer; y++) Solid(x, y, z);
        }
        for (var x = p.X0 - 1; x <= p.X1 + 1; x++) if (!Causeway(x)) RimColumn(x, p.Z1 + 1, true, x == p.X1 + 1);
        for (var z = p.Z0 - 1; z <= p.Z1; z++) RimColumn(p.X1 + 1, z, false, true);
        // (the causeway: its floor from the cave to the zone at its end, a rim either side and across its end)
        for (var z = p.Z1 + 1; z <= p.PassZ1; z++)
        {
            for (var x = p.PassX0; x <= p.PassX1; x++)
            {
                var shade = 0.4f + 1.6f * (z - p.Z1) / (p.PassZ1 - p.Z1);   // (the daylight from the mouth, brighter towards it)
                Ground(x, z, new Cell(p.Scene == Grotto ? Floor.Causeway : Floor.Sand), Math.Min(shade, 2));
                for (var y = FloorLayer + 1; y <= TopLayer; y++) room[At(x, y, z)] = 0;
            }
            if (z > p.Z1 + 1) { RimColumn(p.PassX0 - 1, z, false, false); RimColumn(p.PassX1 + 1, z, false, true); }
        }
        for (var x = p.PassX0 - 1; x <= p.PassX1 + 1; x++) RimColumn(x, p.PassZ1 + 1, true, x == p.PassX1 + 1);
        for (var d = 2; d <= 4; d++)
        {
            for (var x = p.X0 - 1; x <= p.X1 + d; x++) if (x < p.PassX0 - 1 || x > p.PassX1 + 1) Beyond(x, p.Z1 + d);
            for (var z = p.Z0 - 1; z <= p.Z1 + 1; z++) Beyond(p.X1 + d, z);
        }
        for (var z = p.Z1 + 5; z <= p.PassZ1 + 3; z++)
            for (var x = p.PassX0 - 4; x <= p.PassX1 + 4; x++)
                if (x < p.PassX0 - 1 || x > p.PassX1 + 1 || z > p.PassZ1 + 1) Beyond(x, z);

        var edits = new List<Lba1GridCell>();
        for (var z = 0; z < Size; z++)
            for (var x = 0; x < Size; x++)
                for (var y = 0; y < Height; y++)
                    if (room[At(x, y, z)] != was[At(x, y, z)] || room[At(x, y, z) + 1] != was[At(x, y, z) + 1] || room[At(x, y, z)] != 0)
                        edits.Add(new Lba1GridCell(x, y, z, room[At(x, y, z)], room[At(x, y, z) + 1]));
        // (the used-block bitmap the engine loads bricks by, emptied first: the game's names its own library's blocks)
        var blank = (byte[])shape.Clone();
        Array.Clear(blank, blank.Length - 32, 32);
        var grid = Lba2GridBackend.FromLba1Shape(raw, Lba1GridEdit.SetCells(blank, edits));
        return (grid, $"Dottie's {(p.Scene == Grotto ? "valve grotto" : "camp")} (scene {p.Scene}): {floorCells} cells of floor, {walls} wall columns, {rims} rim columns, {edits.Count} cells");
    }
    // how high the camp's doorway is open (layers over the floor)
    private const int DoorHigh = 9;

    // ---- block libraries (as HotSpringRoom's): a table of offsets, each block's entry its size and per cell its shape, sound and brick + 1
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

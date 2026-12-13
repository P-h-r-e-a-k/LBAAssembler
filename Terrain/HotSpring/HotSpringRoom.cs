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

namespace LBAAssembler.Terrain.HotSpring;

// Volcano Island's hot spring, where the dissidents' hide-out was (the user, 2026-12-13: "Your hot spring idea for volcano island let's
// implement it. Let's have it replace the current only indoor scene" -- the idea: "A hot-spring sauna run by a grumpy fire spirit, with a
// 'how long can you stand it' challenge"; and "The original indoor area on volcano island was quite small but we can make our new area
// larger"). Scene 129 itself, the island's one room, laid anew -- the hide-out's old cave, the same lava warming it (chapter 11's story
// has it cracking; its dissident and Mosquibee are copied out of the game's own scene, RaceTrackStory.Volcano, before this is built):
//   - the cave (its grid the hide-out's emptied; every brick painted here, HotSpringRoom.Floors.cs): 36 cells by 28, its floor basalt in
//     cracked slabs, rock walls north and west, the open sides south and east a low rim of rock with the lava running beyond it;
//   - three pools sunk a layer into the floor, each hotter than the last: the warm pool (deep blue, the big one by the west wall), the
//     hot pool (turquoise, south of it) and the hottest, over the lava's vent (its water milky, all but white, and boiling; the
//     floor round it veined with lava), the spirit's own -- water every one, by its colour (the user, 2026-12-13: "Let's have the hot
//     springs be a water colour"); duckboards from the door between them; a reed mat and the towels by the door; rock benches; the
//     sauna in the north-east corner (HotSpringProps);
//   - the way in: the island's door into the hide-out (scene 131's zone) leads in here through the north wall's cave mouth, and the
//     cave mouth leads back out before that door;
//   - its keeper, a fire spirit on a plinth beside his pool (HotSpringSpirit: a body and animations of his own), grumpy and harmless,
//     and his challenge (the spirit's script, below): spoken to, he tells Twinsen to get into the hottest pool, and counts for as long
//     as he stays -- the gauge beside the pool climbing a notch every five seconds, a knock every second, steam off the water; out by
//     the pool's steps ends it, and he gives his verdict by the time. From TopUp seconds the spring puts Twinsen's life and magic
//     right; from Great, once, a clover box; at Most the spirit orders him out. Nothing here hurts him. The best time is kept (game
//     variable BestVar, seconds), marked on the gauge.
internal static partial class HotSpringRoom
{
    public const int Scene = 129, Outside = 131, IslandTexts = 3 + 11;
    private const int Size = 64, Height = 25;
    public const int FloorLayer = 4, FloorY = (FloorLayer + 1) * 256;
    public const int RoomX0 = 8, RoomX1 = 43, RoomZ0 = 8, RoomZ1 = 35;
    public const int WestFace = RoomX0 * 512, NorthFace = RoomZ0 * 512, EastEdge = (RoomX1 + 1) * 512, SouthEdge = (RoomZ1 + 1) * 512;
    private const int TopLayer = FloorLayer + 13, RimFoot = FloorLayer - 2, RimTop = FloorLayer + 1;

    // the cave mouth in the north wall: DoorCells cells from DoorCellX, its middle DoorX (the island's door zone is 1,536 along)
    public const int DoorCellX = 24, DoorCells = 3, DoorX = DoorCellX * 512 + DoorCells * 256;
    // the areas (cells, inclusive)
    public static readonly (int X0, int X1, int Z0, int Z1) WarmPool = (11, 18, 11, 17), HotPool = (12, 17, 22, 28), FiercePool = (30, 35, 19, 24),
        Plinth = (38, 39, 20, 21), Sauna = (36, 43, 8, 14), Walk1 = (24, 26, 8, 20), Walk2 = (27, 34, 16, 17), Walk3 = (27, 35, 12, 13), Mat = (20, 22, 9, 11);
    // the lamps (units)
    public static readonly (int X, int Z)[] Lamps = { (22 * 512, 14 * 512 + 256), (20 * 512 + 256, 20 * 512), (28 * 512, 27 * 512), (37 * 512, 17 * 512), (10 * 512, 31 * 512) };

    // ---- the challenge: game variables (the story's own run from 256; 353 the duvet's and 354 the cloud's were the last), scene variables
    public const int BestVar = 356, PrizeVar = 357, MetVar = 358;
    private const int Count = 12, NewBest = 13, Wet = 14;
    // the seconds: the spring's top-up from TopUp, the prize from Great, ordered out at Most; the gauge's notch every NotchSeconds
    public const int TopUp = 20, Great = 30, Most = 60, NotchSeconds = 5, Notches = Most / NotchSeconds;
    // the scenario zones: the hottest pool's water, and its steps (the pool's north row), which put him back up on the floor
    private const int PoolZone = 1, StepsZone = 2;
    private const int TalkReach = 1500;
    // the game's particle flows (RESS 45): 62 a hundred pale grey-blue dots drifting slowly up (steam), 12 a narrow rising thread of gold
    // (embers)
    private const int SteamFlow = 62, EmberFlow = 12;

    public enum Line { Intro, Again, AgainProud, Unasked, Dipped, Few, Tourist, Twenty, Thirty, FortyFive, Out, Prize, Sign }

    private const string Still = "void comportement_0()\n{\n}\n", Stop = "label(0);\nstop();\n";
    private const uint ObjBackground = 1u << 13, NoPreClip = 1u << 19;

    public enum Kind { Prop, Backdrop, Flat }
    public sealed record Placement(Kind Kind, int Generic, int X, int Y, int Z, int Beta = 0, string? Tag = null);

    public static List<string> Install(string gameDirectory)
    {
        var log = new List<string>();
        try { return Build(gameDirectory, log); }
        catch (Exception e) when (e is InvalidDataException or IOException or InvalidOperationException or ArgumentException or IndexOutOfRangeException)
        {
            log.Add($"The hot spring left out: {e.Message}");
            return log;
        }
    }

    private static List<string> Build(string gameDirectory, List<string> log)
    {
        var scenePath = Path.Combine(gameDirectory, "SCENE.HQR");
        var bkgPath = Path.Combine(gameDirectory, "LBA_BKG.HQR");
        var store = new SceneStore(SceneGame.Lba2, gameDirectory);
        if (!store.SceneExists(Scene) || !store.SceneExists(Outside)) { log.Add($"The hot spring left out: no hide-out (scene {Scene}) or no island outside it (scene {Outside})"); return log; }
        var outside = store.Load(Outside);
        var door = outside.Zones.FirstOrDefault(z => z.Type == 0 && z.Num == Scene);
        if (door is null) { log.Add($"The hot spring left out: scene {Outside} has no door into scene {Scene}"); return log; }
        var old = store.Load(Scene);
        var back = old.Zones.FirstOrDefault(z => z.Type == 0 && z.Num == Outside);
        if (back is null) { log.Add($"The hot spring left out: scene {Scene} has no door back out to scene {Outside} (built already?)"); return log; }
        var have = HotSpringSpirit.Find(gameDirectory);
        if (have >= 0 && old.Actors.Any(a => a.Entity == have)) { log.Add($"The hot spring: scene {Scene} is it already"); return log; }

        log.AddRange(HotSpringProps.Install(gameDirectory));
        var propEntity = HotSpringProps.Entity(gameDirectory);
        var spirit = HotSpringSpirit.Install(gameDirectory);
        log.AddRange(spirit.Log);
        if (propEntity < 0 || spirit.Entity < 0) { log.Add("The hot spring left out: its bodies could not be made"); return log; }

        // ---- the grid: the hide-out's, emptied and laid anew, a library of its own (every block a painted brick)
        var bkg = HqrFile.Parse(File.ReadAllBytes(bkgPath));
        var header = new MapBricks.BkgHeader(bkg.Read(0));
        var table = bkg.Read(header.Brk + header.MaxBrk);
        var type = table[Scene * 2];
        var raw = bkg.Read(header.Gri + table[Scene * 2 + 1]);
        var shape = Lba2GridBackend.ToLba1Shape(raw);
        var was = Lba1GridCodec.Decode(shape);
        var firstLibrary = header.Brk - header.Bll;
        if (firstLibrary + 1 > 256) { log.Add("The hot spring left out: LBA_BKG.HQR has no room for another block library"); return log; }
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
        // (the painted bricks' shape: the hide-out's library's brick with the most pixels a cube's width across -- a whole cube)
        GphImage? cube = null;
        var seen = new HashSet<int>();
        var sound = 0;
        for (var b = 1; b <= GridPaint.BlockCount(oldLibrary); b++)
            foreach (var e in GridPaint.Entries(oldLibrary, b))
                if (seen.Add(e.Brick) && Brick(e.Brick) is { Length: >= 4 } bytes && GphImage.Decode(bytes) is { Width: 48 } image &&
                    (cube is null || image.Opaque.Count(o => o) > cube.Opaque.Count(o => o)))
                { cube = image; sound = e.Sound; }
        if (cube is null) { log.Add("The hot spring left out: the hide-out's library has no brick a cube's shape"); return log; }

        var library = Array.Empty<byte>();
        var painted = new Dictionary<string, int>();
        int Painted(string key, Func<ArcadeCarpet.BrickFace, float, float, byte> colour)
        {
            if (painted.TryGetValue(key, out var have)) return have;
            if (LibraryCount(library) >= 255) throw new InvalidDataException("the cave's library is full (255 blocks): fewer grounds or shades");
            var brick = AddBrick(Citadel.CitadelMuseum.EncodeBrick(ArcadeCarpet.PaintBrick(cube, colour)));
            library = AppendEntry(library, new byte[] { 1, 1, 1, 1, (byte)sound, (byte)((brick + 1) & 255), (byte)((brick + 1) >> 8) });
            return painted[key] = LibraryCount(library);
        }
        var (grid, note) = Lay(was, raw, shape, Painted);
        log.Add($"{note}; its library {LibraryCount(library)} blocks, all painted");
        bkg.SetStored(header.Bll + firstLibrary, library);
        if (header.MaxBll < (uint)library.Length) header.MaxBll = (uint)library.Length;

        // ---- the scene, its lines into the island's text file
        var firstLine = RaceTrackStory.GroupB.AddLines(gameDirectory, IslandTexts, Lines, log, "The hot spring's");
        var record = BuildScene(store, old, back, propEntity, spirit, l => firstLine + (int)l, log);
        if (record is null) return log;

        // ---- the island's side: its door leads in through the cave mouth (he walks into it west and comes in walking south: three
        // quarter turns, his offset (dx, dz) in the door's zone coming out (dz, -dx)); a sign by the door
        var outsideRecord = BuildOutside(store, outside, door, propEntity, firstLine + (int)Line.Sign, log);
        if (outsideRecord is null) return log;

        // ---- saved: the grid after the others, the scenes in their slots
        var gridNumber = header.Grm - header.Gri;
        if (gridNumber > 255) { log.Add("The hot spring left out: LBA_BKG.HQR has 256 grids already"); return log; }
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
        var scenes = HqrFile.Parse(File.ReadAllBytes(scenePath));
        foreach (var (number, bytes) in new[] { (Scene, record), (Outside, outsideRecord) })
        {
            scenes.SetStored(number + 1, bytes);
            if (bytes.Length > BinaryPrimitives.ReadInt32LittleEndian(scenes.Read(0)))
            { var size = new byte[4]; BinaryPrimitives.WriteInt32LittleEndian(size, bytes.Length); scenes.SetStored(0, size); }
        }
        new FileTransaction().Write(bkgPath, bkg.ToBytes()).Write(scenePath, scenes.ToBytes()).Commit();
        log.Add($"Volcano Island's hot spring: scene {Scene} (grid {gridNumber}, library {firstLibrary}, {painted.Count} bricks painted), props entity {propEntity}, the fire spirit entity {spirit.Entity}; " +
                $"game variables {BestVar} (the best time, seconds), {PrizeVar} (the prize given), {MetVar} (the spirit met)");
        return log;
    }

    // ---- the cave's grid
    private static (byte[] Grid, string Note) Lay(byte[] was, byte[] raw, byte[] shape, Func<string, Func<ArcadeCarpet.BrickFace, float, float, byte>, int> painted)
    {
        int At(int x, int y, int z) => ((z * Size + x) * Height + y) * 2;
        var room = new byte[was.Length];
        void Put(int x, int y, int z, int block) { room[At(x, y, z)] = (byte)block; room[At(x, y, z) + 1] = 0; }
        void Solid(int x, int y, int z) { room[At(x, y, z)] = 0; room[At(x, y, z) + 1] = 1; }
        bool Inside(int x, int z) => x >= RoomX0 && x <= RoomX1 && z >= RoomZ0 && z <= RoomZ1;

        // the floor: each cell its ground at its rise, a column under its top down to its lowest neighbour's
        var tops = new int[Size, Size];
        for (var z = RoomZ0; z <= RoomZ1; z++)
            for (var x = RoomX0; x <= RoomX1; x++)
                tops[x, z] = FloorLayer + CellOf(x, z).Rise;
        var light = LightMap();
        var floorCells = 0;
        for (var z = RoomZ0; z <= RoomZ1; z++)
            for (var x = RoomX0; x <= RoomX1; x++)
            {
                var cell = CellOf(x, z);
                var top = tops[x, z];
                var lowest = top;
                for (var dz = -1; dz <= 1; dz++)
                    for (var dx = -1; dx <= 1; dx++)
                        if (Inside(x + dx, z + dz)) lowest = Math.Min(lowest, tops[x + dx, z + dz] + 1);
                for (var y = Math.Max(0, lowest); y <= top; y++)
                {
                    var (key, paint) = Paint(cell, x & 1, z & 1, top - y, light[x, z]);
                    Put(x, y, z, painted(key, paint));
                }
                floorCells++;
            }
        // the back walls, north and west: rock, each column its own height (the cave's roof line ragged), solid over it; the cave mouth's
        // cells open up to its lintel
        int WallHigh(int along, int salt) => 8 + (int)(Hash(along / 2 + salt * 31, salt) % 4) + (along % 5 == 0 ? 1 : 0);
        var walls = 0;
        void Wall(int x, int z, int high, int px, bool glow)
        {
            for (var up = 0; up < high; up++)
            {
                var (key, paint) = WallPaint(up, high, px, glow);
                Put(x, FloorLayer + 1 + up, z, painted(key, paint));
            }
            // (its foot, level with the floor: seen where the floor before it is sunk)
            var (fk, fp) = WallPaint(0, high, px, false);
            Put(x, FloorLayer, z, painted(fk, fp));
            for (var y = FloorLayer + 1 + high; y <= TopLayer; y++) Solid(x, y, z);
            walls++;
        }
        for (var x = RoomX0 - 1; x <= RoomX1 + 1; x++)
        {
            if (x >= DoorCellX && x < DoorCellX + DoorCells)
            {
                var (key, paint) = Paint(new Cell(Ground.Boards), x & 1, 1, 0, -1);
                Put(x, FloorLayer, RoomZ0 - 1, painted(key, paint));
                for (var y = FloorLayer + 8; y <= TopLayer; y++) Solid(x, y, RoomZ0 - 1);
                continue;
            }
            Wall(x, RoomZ0 - 1, WallHigh(x, 1), x & 1, x > Sauna.X0 - 3);
        }
        for (var z = RoomZ0; z <= RoomZ1 + 1; z++) Wall(RoomX0 - 1, z, WallHigh(z, 2), z & 1, z > HotPool.Z0);
        // the open sides, south and east: a low rim of rock, solid above it; beyond it the lava, two cells of it, two layers down
        var rims = 0;
        void RimColumn(int x, int z, bool south, bool east)
        {
            for (var y = RimFoot; y <= RimTop; y++) Put(x, y, z, painted($"rim{RimTop - y}{(south ? 1 : 0)}{(east ? 1 : 0)}", Rim(RimTop - y, south, east)));
            for (var y = RimTop + 1; y <= TopLayer; y++) Solid(x, y, z);
            rims++;
        }
        void LavaCell(int x, int z)
        {
            var (key, paint) = Paint(new Cell(Ground.Lava, 0, Ground.Lava), x & 1, z & 1, 0, 0);
            Put(x, RimFoot, z, painted(key, paint));
            for (var y = RimFoot + 1; y <= TopLayer; y++) Solid(x, y, z);
        }
        for (var x = RoomX0 - 1; x <= RoomX1; x++) RimColumn(x, RoomZ1 + 1, true, false);
        for (var z = RoomZ0 - 1; z <= RoomZ1; z++) RimColumn(RoomX1 + 1, z, false, true);
        RimColumn(RoomX1 + 1, RoomZ1 + 1, true, true);
        for (var d = 2; d <= 3; d++)
        {
            for (var x = RoomX0 - 1; x <= RoomX1 + 3; x++) LavaCell(x, RoomZ1 + d);
            for (var z = RoomZ0 - 1; z <= RoomZ1 + 1; z++) LavaCell(RoomX1 + d, z);
        }

        var edits = new List<Lba1GridCell>();
        for (var z = 0; z < Size; z++)
            for (var x = 0; x < Size; x++)
                for (var y = 0; y < Height; y++)
                    if (room[At(x, y, z)] != was[At(x, y, z)] || room[At(x, y, z) + 1] != was[At(x, y, z) + 1] || room[At(x, y, z)] != 0)
                        edits.Add(new Lba1GridCell(x, y, z, room[At(x, y, z)], room[At(x, y, z) + 1]));
        // (the used-block bitmap the engine loads bricks by, emptied first: the hide-out's names its own library's blocks)
        var blank = (byte[])shape.Clone();
        Array.Clear(blank, blank.Length - 32, 32);
        var grid = Lba2GridBackend.FromLba1Shape(raw, Lba1GridEdit.SetCells(blank, edits));
        return (grid, $"The hot spring's cave: {floorCells} cells of floor, {walls} wall columns, {rims} rim columns, {edits.Count} cells");
    }

    // ---- the cave's scene
    private static byte[]? BuildScene(SceneStore store, SceneModel old, SceneZoneModel back, int propEntity, HotSpringSpirit.Made spirit, Func<Line, int> say, List<string> log)
    {
        var model = old.Clone();
        // (its ambience: the hide-out's own stays in its slot, the spring's water and steam a loop in the next)
        var bubble = PlaceSounds.InstallSpring(store.Directory);
        if (bubble >= 0 && model.Ambient.FirstOrDefault(a => a.Sample < 0) is { } slot)
        {
            slot.Sample = bubble; slot.Repeat = 0; slot.Round = 1; slot.Frequency = 4096; slot.Volume = 44;
            log.Add($"The hot spring's ambience: the pools bubbling and the steam's hiss, sample {bubble}, looped at 44 of 127 beside the cave's own");
        }
        var tick = PlaceSounds.InstallSpringKnock(store.Directory);
        var ding = PlaceSounds.InstallSpringNotch(store.Directory);
        model.Actors.RemoveRange(1, model.Actors.Count - 1);
        model.Zones.Clear();
        model.TrackPoints.Clear();
        var texts = new Dictionary<int, (string Life, string Track)>();
        // (actor 1 the engine's penguin's slot: an invisible helper, never a prop)
        var helper = SceneOps.AddActor(model, RaceTrackScenes.InvisibleHelper(DoorX, FloorY, NorthFace + 1500));
        var hero = model.Hero;
        (hero.X, hero.Y, hero.Z, hero.Beta) = (DoorX, FloorY, NorthFace + 700, 0);
        hero.Life = new byte[] { 0 }; hero.Track = new byte[] { 0 };
        int Point(int x, int y, int z) => SceneOps.AddTrackPoint(model, new SceneTrackPoint(x, y, z));
        Point(DoorX, FloorY, NorthFace + 1500);   // (point 0 unused: a goto to it never arrives)

        // the cave mouth back out to the island (he walks into it north, and comes out before the island's door walking east: one
        // quarter turn, his offset (dx, dz) in this zone coming out (-dz, dx))
        model.Zones.Add(new SceneZoneModel
        {
            Type = 0, Num = Outside, X0 = DoorCellX * 512, X1 = (DoorCellX + DoorCells) * 512 - 1, Z0 = NorthFace - 512, Z1 = NorthFace - 1, Y0 = FloorY - 100, Y1 = FloorY + 1500,
            Info = new[] { back.Info[0] + 511 + 200, back.Info[1], back.Info[2] - (back.X1 - back.X0), 1, 0, 0, 0, 1 },
        });
        // the hottest pool's water and its steps (scenario zones, under the floor's level: nobody on the floor is in them)
        int px0 = FiercePool.X0 * 512, px1 = (FiercePool.X1 + 1) * 512 - 1, stepsZ = FiercePool.Z0 * 512;
        model.Zones.Add(new SceneZoneModel { Type = 2, Num = StepsZone, X0 = px0, X1 = px1, Z0 = stepsZ, Z1 = stepsZ + 400, Y0 = FloorY - 400, Y1 = FloorY - 60, Info = new[] { 0, 0, 0, 0, 0, 0, 0, 0 } });
        model.Zones.Add(new SceneZoneModel { Type = 2, Num = PoolZone, X0 = px0, X1 = px1, Z0 = stepsZ + 401, Z1 = (FiercePool.Z1 + 1) * 512 - 1, Y0 = FloorY - 400, Y1 = FloorY - 60, Info = new[] { 0, 0, 0, 0, 0, 0, 0, 0 } });
        int poolMidX = (px0 + px1 + 1) / 2, poolMidZ = (FiercePool.Z0 + FiercePool.Z1 + 1) * 256;
        var outPoint = Point(poolMidX, FloorY, stepsZ - 700);
        var steam = new[] { Point(poolMidX - 500, FloorY - 200, poolMidZ - 300), Point(poolMidX + 600, FloorY - 200, poolMidZ + 500), Point(poolMidX - 100, FloorY - 200, poolMidZ + 900) };

        // (the helper's script: the pools steam on their own -- a wisp off one or another every few seconds, a frame's chance each; the
        // hotter the pool the more of it, and the hottest from three places: its steam says its heat, its water's colour a water's)
        var wisps = new[]
        {
            Point((WarmPool.X0 + WarmPool.X1 + 1) * 256 - 600, FloorY - 200, (WarmPool.Z0 + WarmPool.Z1 + 1) * 256), Point((WarmPool.X0 + WarmPool.X1 + 1) * 256 + 900, FloorY - 200, (WarmPool.Z0 + WarmPool.Z1 + 1) * 256 + 500),
            Point((HotPool.X0 + HotPool.X1 + 1) * 256, FloorY - 200, (HotPool.Z0 + HotPool.Z1 + 1) * 256 - 400), Point((HotPool.X0 + HotPool.X1 + 1) * 256 + 300, FloorY - 200, (HotPool.Z0 + HotPool.Z1 + 1) * 256 + 700),
            steam[0], steam[2], steam[1],
        };
        texts[helper] = ("void comportement_0()\n{\n" + string.Concat(wisps.Select((p, i) => $"    if (1 > rnd(250))\n    {{\n        if ({(i < 2 ? 40 : i < 4 ? 80 : 170)} > rnd(250))\n        {{\n            flow_point({p}, {SteamFlow});\n        }}\n    }}\n")) + "}\n", Stop);

        // the things
        var placed = new List<(int Actor, Placement P)>();
        foreach (var p in Things())
        {
            var a = Citadel.CitadelProps.Actor(p.Generic, p.X, p.Y, p.Z, p.Beta);
            a.Entity = propEntity; a.Life = new byte[] { 0 }; a.Track = new byte[] { 0 };
            if (p.Kind == Kind.Backdrop) a.Flags |= ObjBackground | NoPreClip;
            if (p.Kind == Kind.Flat) a.Armor = RaceTrackStory.WalkOverArmour;
            placed.Add((SceneOps.AddActor(model, a), p));
        }
        foreach (var (actor, _) in placed) texts[actor] = (Still, Stop);
        var gauge = placed.First(t => t.P.Tag == "gauge").Actor;
        var marker = placed.First(t => t.P.Tag == "marker").Actor;
        var (gx, gz) = GaugeAt;

        // the gauge: its column a notch up every NotchSeconds of the count (the spirit's script counts; the gauge's own
        // only reads the count and wears the body for it)
        var gaugeLife = "void comportement_0()\n{\n" + string.Concat(Enumerable.Range(0, Notches + 1).Select(n => n == 0
            ? $"    swif (0 == var_cube({Count}))\n    {{\n        body({HotSpringProps.Gauge});\n    }}\n"
            : $"    swif ({n * NotchSeconds} == var_cube({Count}))\n    {{\n        body({HotSpringProps.Gauge + n});\n{(ding >= 0 ? $"        sample({ding});\n" : "")}    }}\n")) + "}\n";
        texts[gauge] = (gaugeLife, Stop);
        // the best time's marker on the gauge: put at its height (a point each second would be sixty: one each notch and half notch)
        var marks = Enumerable.Range(0, Notches * 2 + 1).Select(h => Point(gx, FloorY + HotSpringProps.GaugeFoot + h * HotSpringProps.GaugeNotch / 2, gz)).ToArray();
        var markerLife = "void comportement_0()\n{\n" + string.Concat(marks.Select((p, h) => h == 0 ? $"    pos_point({p});\n"
            : $"    if ({(h * NotchSeconds + 1) / 2} <= var_game({BestVar}))\n    {{\n        pos_point({p});\n    }}\n")) + "    set_comportement(comportement_1);\n}\nvoid comportement_1()\n{\n" +
            $"    if (1 == var_cube({NewBest}))\n    {{\n        set_var_cube({NewBest}, 0);\n        set_comportement(comportement_0);\n    }}\n}}\n";
        texts[marker] = (markerLife, Stop);

        // the spirit, on his plinth, facing his pool
        var s = SceneOps.BlankActor(SceneGame.Lba2, SpiritAt.X, FloorY + 256, SpiritAt.Z, spirit.Entity);
        s.Body = HotSpringSpirit.BodyGeneric; s.Anim = HotSpringSpirit.Idle; s.Beta = 3072; s.Flags = 0x0803;
        s.Armor = 51; s.LifePoints = -1; s.Move = 3; s.CoulObj = RaceTrackStory.DefaultVoice;
        s.Life = new byte[] { 0 }; s.Track = new byte[] { 0 };
        var spiritActor = SceneOps.AddActor(model, s);
        string Knock() => (tick >= 0 ? $"        sample({tick});\n" : "") + $"        flow_point({steam[0]}, {SteamFlow});\n";
        // (the best time, the count's own second: a test each, the script having no way to compare two variables)
        var best = string.Concat(Enumerable.Range(1, Most).Select(k =>
            $"        if ({k} == var_cube({Count}))\n        {{\n            if ({k} > var_game({BestVar}))\n            {{\n                set_var_game({BestVar}, {k});\n                set_var_cube({NewBest}, 1);\n            }}\n        }}\n"));
        string Verdict(string indent) =>
            $"{indent}if ({Great} <= var_cube({Count}))\n{indent}{{\n{indent}    full_point();\n" +
            $"{indent}    if (45 <= var_cube({Count}))\n{indent}    {{\n{indent}        message({say(Line.FortyFive)});\n{indent}    }}\n{indent}    else\n{indent}    {{\n{indent}        message({say(Line.Thirty)});\n{indent}    }}\n" +
            $"{indent}    if (0 == var_game({PrizeVar}))\n{indent}    {{\n{indent}        set_var_game({PrizeVar}, 1);\n{indent}        message({say(Line.Prize)});\n{indent}        inc_clover_box();\n{indent}    }}\n{indent}}}\n" +
            $"{indent}else\n{indent}{{\n" +
            $"{indent}    if ({TopUp} <= var_cube({Count}))\n{indent}    {{\n{indent}        full_point();\n{indent}        message({say(Line.Twenty)});\n{indent}    }}\n{indent}    else\n{indent}    {{\n" +
            $"{indent}        if (10 <= var_cube({Count}))\n{indent}        {{\n{indent}            message({say(Line.Tourist)});\n{indent}        }}\n{indent}        else\n{indent}        {{\n" +
            $"{indent}            if (3 <= var_cube({Count}))\n{indent}            {{\n{indent}                message({say(Line.Few)});\n{indent}            }}\n{indent}            else\n{indent}            {{\n{indent}                message({say(Line.Dipped)});\n{indent}            }}\n" +
            $"{indent}        }}\n{indent}    }}\n{indent}}}\n";
        var spiritLife = $@"void comportement_0()
{{
    if ({PoolZone} == zone_obj(0))
    {{
        if (0 == var_game({MetVar}))
        {{
            set_var_game({MetVar}, 1);
            message({say(Line.Unasked)});
        }}
        set_var_cube({Count}, 0);
        set_track(label_3);
        anim({HotSpringSpirit.Stoke});
        flow_point({steam[1]}, {SteamFlow});
        set_comportement(comportement_1);
    }}
    swif (1 == action())
    {{
        if ({TalkReach} > distance(0))
        {{
            if (0 == var_game({MetVar}))
            {{
                set_var_game({MetVar}, 1);
                message({say(Line.Intro)});
            }}
            else
            {{
                if ({TopUp} <= var_game({BestVar}))
                {{
                    message({say(Line.AgainProud)});
                }}
                else
                {{
                    message({say(Line.Again)});
                }}
            }}
        }}
    }}
}}
void comportement_1()
{{
    swif (1 == l_track())
    {{
        add_var_cube({Count}, 1);
{Knock()}        flow_obj({spiritActor}, {EmberFlow});
    }}
    swif (2 == l_track())
    {{
        add_var_cube({Count}, 1);
{Knock().Replace($"flow_point({steam[0]}", $"flow_point({steam[2]}")}    }}
    if ({Most} <= var_cube({Count}))
    {{
        set_track(label_0);
        anim({HotSpringSpirit.Idle});
{best}        full_point();
        message({say(Line.Out)});
        if (0 == var_game({PrizeVar}))
        {{
            set_var_game({PrizeVar}, 1);
            message({say(Line.Prize)});
            inc_clover_box();
        }}
        set_comportement(comportement_2);
    }}
    else
    {{
        if ({PoolZone} != zone_obj(0))
        {{
            set_track(label_0);
            anim({HotSpringSpirit.Idle});
{best}{Verdict("            ")}            set_comportement(comportement_0);
        }}
    }}
}}
void comportement_2()
{{
    if ({PoolZone} != zone_obj(0))
    {{
        set_comportement(comportement_0);
    }}
}}
";
        // (his track the seconds: two labels turn about, a second each -- his script counts them; the first second from label 3)
        var seconds = "label(0);\nstop();\nlabel(1);\nwait_nb_dizieme(10);\nlabel(2);\nwait_nb_dizieme(10);\ngoto(label_1);\nlabel(3);\nwait_nb_dizieme(10);\ngoto(label_1);\n";
        texts[spiritActor] = (spiritLife, seconds);

        // Twinsen: the pool's steps put him back up on the floor before them, facing away from the pool
        // (Twinsen's own: the steps lead him out only once he has been in the water -- on his way down them into it they are steps)
        texts[0] = ($"void comportement_0()\n{{\n    if ({PoolZone} == zone())\n    {{\n        set_var_cube({Wet}, 1);\n    }}\n    if ({StepsZone} == zone())\n    {{\n        if (1 == var_cube({Wet}))\n        {{\n            set_var_cube({Wet}, 0);\n            pos_point({outPoint});\n            beta(2048);\n        }}\n    }}\n}}\n", Stop);

        if (model.Actors.Count > SceneValidator.MaxObjects) { log.Add($"The hot spring left out: {model.Actors.Count} actors, the engine's scene holds {SceneValidator.MaxObjects}"); return null; }
        var built = SceneScripts.Load(SceneSerializer.Write(model), Scene);
        foreach (var (actor, (life, track)) in texts) { built.SetText(actor, ScriptKind.Life, life); built.SetText(actor, ScriptKind.Track, track); }
        var result = built.Build();
        if (!result.Ok) { log.AddRange(result.Errors.Select(e => $"The hot spring left out: {e}")); return null; }
        log.Add($"The hot spring: scene {Scene}, {placed.Count} things placed, the fire spirit actor {spiritActor}, {model.Actors.Count} actors, {model.TrackPoints.Count} points");
        return result.Record!;
    }

    // where the spirit stands (his plinth's middle), where the gauge stands (north-east of the hottest pool, by its steps)
    public static (int X, int Z) SpiritAt => ((Plinth.X0 + Plinth.X1 + 1) * 256, (Plinth.Z0 + Plinth.Z1 + 1) * 256);
    public static (int X, int Z) GaugeAt => (37 * 512, 18 * 512);

    // ---- the island outside: the door's zone leads in here; a sign beside the door, read with Action
    private const int SignReach = 1400;
    private static byte[]? BuildOutside(SceneStore store, SceneModel outside, SceneZoneModel door, int propEntity, int signLine, List<string> log)
    {
        var model = outside.Clone();
        var zone = model.Zones.First(z => z.Type == 0 && z.Num == Scene);
        zone.Info = new[] { DoorCellX * 512, FloorY, NorthFace + 300 + (zone.X1 - zone.X0), 3, 0, 0, 0, 1 };
        // (the sign: on the ground a few steps before the door, towards the car's way down from the lap; its face to whoever comes)
        int sx = door.X1 + 1500, sz = door.Z1 + 500, sy = door.Y0;
        var a = Citadel.CitadelProps.Actor(HotSpringProps.Sign, sx, sy, sz, 1024);
        a.Entity = propEntity; a.Life = new byte[] { 0 }; a.Track = new byte[] { 0 };
        a.Flags |= 0x0002 | 0x0800;   // (it stands on the ground: brick collision, falls to it)
        var sign = SceneOps.AddActor(model, a);
        if (model.Actors.Count > SceneValidator.MaxObjects) { log.Add($"The hot spring left out: scene {Outside} has no room for its sign"); return null; }
        var built = SceneScripts.Load(SceneSerializer.Write(model), Outside);
        built.SetText(sign, ScriptKind.Life, $"void comportement_0()\n{{\n    swif (1 == action())\n    {{\n        if ({SignReach} > distance(0))\n        {{\n            message({signLine});\n        }}\n    }}\n}}\n");
        built.SetText(sign, ScriptKind.Track, Stop);
        var result = built.Build();
        if (!result.Ok) { log.AddRange(result.Errors.Select(e => $"The hot spring left out: scene {Outside}: {e}")); return null; }
        log.Add($"The hot spring's sign: scene {Outside}'s actor {sign} at ({sx}, {sy}, {sz}); the island's door leads into the cave mouth");
        return result.Record!;
    }

    // ---- block libraries (as FrancoFarm.FarmRoom's): a table of offsets, each block's entry its size and per cell its shape, sound and
    // brick + 1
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

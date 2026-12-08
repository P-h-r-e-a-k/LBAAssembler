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
// using '375: Mechanic owl' as inspiration in place of hens ... mechanical eggs"). Scene Scene, a cavern under the village, its door in its
// north wall out to the Francos' tunnels (FrancoTunnels, scene 394; FarmLinks). The Wannies' mine (scene 118) is only its container -- its
// header's light and music, its grid's format, its library's rock for the cavern's walls -- the grid emptied and laid anew:
//   - the floor (layer FloorLayer, its top FloorY): cells x RoomX0-RoomX1, z RoomZ0-RoomZ1, bricks of the farm's own painted per section --
//     straw in the egg-laying house, washed concrete in the parlour and along the aisles, dark soil in the grow room;
//   - the back walls, north and west: the mine's rock wall, its columns copied cell by cell (as the tunnels' are), the sections' own walls
//     stood in front of it as props (FarmProps.Walls);
//   - the open sides, south and east (towards the camera): a low rim of rock-painted bricks, solid above it;
//   - the door: a gap of two cells in the north wall (DoorCellX), the farm's door in it, its zone back into the tunnels;
//   - the sections, west to east: the egg-laying house (HenHouse: FarmRoom.Hens.cs), the aisle from the door, the milking parlour (Parlour:
//     FarmRoom.Parlour.cs), the grow room (GrowRoom: FarmRoom.Crops.cs); along the south, the farmyard (Yard); the people (FarmRoom.People.cs).
internal static partial class FarmRoom
{
    public const int Scene = 399, Source = 118;
    private const int Size = 64, Height = 25;
    public const int FloorLayer = 2;
    public const int FloorY = (FloorLayer + 1) * 256;
    // the floor's cells, inclusive; its edges (the back walls' faces west and north, the rims' inner edges east and south)
    public const int RoomX0 = 6, RoomX1 = 53, RoomZ0 = 10, RoomZ1 = 45;
    public const int WestFace = RoomX0 * 512, NorthFace = RoomZ0 * 512, EastEdge = (RoomX1 + 1) * 512, SouthEdge = (RoomZ1 + 1) * 512;
    // (the rims: from two layers under the floor to one over it; solid above them up to TopLayer)
    private const int TopLayer = FloorLayer + 14, RimFoot = FloorLayer - 2, RimTop = FloorLayer + 1;

    // An area of the floor, in cells (inclusive); its edges in units
    public sealed record Area(int X0, int X1, int Z0, int Z1)
    {
        public int Left => X0 * 512; public int Right => (X1 + 1) * 512; public int Back => Z0 * 512; public int Front => (Z1 + 1) * 512;
        public int MidX => (Left + Right) / 2; public int MidZ => (Back + Front) / 2;
        public bool Has(int x, int z) => x >= X0 && x <= X1 && z >= Z0 && z <= Z1;
    }
    // the sections, west to east, and the farmyard along the south: keep the aisle and the yard's middle clear for walking
    public static readonly Area HenHouse = new(6, 20, 10, 39), Aisle = new(21, 26, 10, 39), Parlour = new(27, 40, 10, 39), GrowRoom = new(41, 53, 10, 39),
        Yard = new(6, 53, 40, 45);

    // the door: its gap in the north wall, cells x DoorCellX and the next; the zone in it back to the tunnels (1024 across by 512 deep, from
    // the wall's face in); where Twinsen comes in from the tunnels (the corner his offset in their door zone is added to), facing south
    public const int DoorCellX = 23;
    public const int DoorX = (DoorCellX + 1) * 512;
    public static readonly (int X0, int X1, int Z0, int Z1) DoorZone = (DoorX - 512, DoorX + 511, NorthFace - 512, NorthFace - 1);
    public static readonly (int X, int Y, int Z) DoorArrival = (DoorX - 512, FloorY, NorthFace + 300);

    // ---- what the sections place
    public enum Kind
    {
        Prop,       // a body of the farm's props' entity (FarmProps), sorted among the people
        Backdrop,   // the same drawn into the background as bricks are (a wall piece: nobody walks behind it)
        Ant,        // a dairy ant (FarmAnimals.Ant's entity), Generic its body
        Hen,        // a clockwork hen (FarmAnimals.Hen's entity), Generic its body
    }
    // A thing placed: what, where its origin stands (y: FloorY on the floor), facing (0 south, 1024 east, 2048 north, 3072 west), its
    // animation, its life and track scripts (null: still -- "{actor:Tag}" in them is the actor placed with that Tag, "{point:n}" a point the
    // section's Context.Point gave), whether it carries what stands on it (a moving platform: CarrierFlag)
    public sealed record Placement(Kind Kind, int Generic, int X, int Y, int Z, int Beta = 0, int Anim = 0, string? Life = null, string? Track = null,
        string? Tag = null, bool Carrier = false);
    // What a section's placing is given: the entities, a track point's maker (its index), the floor
    public sealed class Context
    {
        public required int PropEntity { get; init; }
        public required int AntEntity { get; init; }
        public required int HenEntity { get; init; }
        public required Func<int, int, int, int> Point { get; init; }
        public int Floor => FloorY;
    }

    private const string Still = "void comportement_0()\n{\n}\n", Stop = "label(0);\nstop();\n";
    // (actor flags: drawn into the background as bricks are, never pre-clipped as a big body may be off the screen by its middle)
    private const uint ObjBackground = 1u << 13, NoPreClip = 1u << 19;

    public static List<string> Install(string gameDirectory)
    {
        var log = new List<string>();
        var scenePath = Path.Combine(gameDirectory, "SCENE.HQR");
        var bkgPath = Path.Combine(gameDirectory, "LBA_BKG.HQR");
        var store = new SceneStore(SceneGame.Lba2, gameDirectory);
        if (!store.SceneExists(Source)) { log.Add($"The farm left out: no Wannies' mine (scene {Source})"); return log; }
        var scenes = HqrFile.Parse(File.ReadAllBytes(scenePath));
        if (Scene + 1 < scenes.Count && !scenes.IsEmpty(Scene + 1)) { log.Add($"The farm left out: scene {Scene} is already another part of the build's"); return log; }
        log.AddRange(FarmProps.Install(gameDirectory));
        var propEntity = FarmProps.Entity(gameDirectory);
        var (antEntity, antLog) = FarmAnimals.InstallAnt(gameDirectory);
        var (henEntity, henLog) = FarmAnimals.InstallHen(gameDirectory);
        log.Add(antLog); log.Add(henLog);

        // ---- the grid: the mine's emptied, the cavern laid in it
        var bkg = HqrFile.Parse(File.ReadAllBytes(bkgPath));
        var header = new MapBricks.BkgHeader(bkg.Read(0));
        var table = bkg.Read(header.Brk + header.MaxBrk);
        var type = table[Source * 2];
        var raw = bkg.Read(header.Gri + table[Source * 2 + 1]);
        var shape = Lba2GridBackend.ToLba1Shape(raw);
        var mine = Lba1GridCodec.Decode(shape);
        int At(int x, int y, int z) => ((z * Size + x) * Height + y) * 2;
        var room = new byte[mine.Length];
        void Put(int x, int y, int z, int block, int pos) { room[At(x, y, z)] = (byte)block; room[At(x, y, z) + 1] = (byte)pos; }
        void Solid(int x, int y, int z) => Put(x, y, z, 0, 1);

        // a library of the farm's own: the mine's, the farm's painted blocks after its own; its bricks after the game's
        var libraryNumber = header.Brk - header.Bll;
        if (libraryNumber > 255) { log.Add("The farm left out: LBA_BKG.HQR has 256 block libraries already"); return log; }
        var library = bkg.Read(header.Bll + raw[0]);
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
        // (the painted bricks' shape: the library's brick with the most pixels a cube's width across -- a whole cube, its top and sides)
        GphImage? cube = null;
        var seen = new HashSet<int>();
        for (var b = 1; b <= GridPaint.BlockCount(library); b++)
            foreach (var e in GridPaint.Entries(library, b))
                if (seen.Add(e.Brick) && Brick(e.Brick) is { Length: >= 4 } bytes && GphImage.Decode(bytes) is { Width: 48 } image &&
                    (cube is null || image.Opaque.Count(o => o) > cube.Opaque.Count(o => o)))
                    cube = image;
        if (cube is null) { log.Add("The farm left out: the mine's library has no brick a cube's shape"); return log; }
        var sound = GridPaint.Entries(library, FloorBlock).FirstOrDefault().Sound;
        var painted = new Dictionary<string, int>();
        // (a block of one cell, its brick painted whole; the same painting asked for again, the same block)
        int Painted(string key, Func<ArcadeCarpet.BrickFace, float, float, byte> colour)
        {
            if (painted.TryGetValue(key, out var have)) return have;
            var number = GridPaint.BlockCount(library) + 1;
            library = GridPaint.AppendBlock(library, 1, 1, 1, AddBrick(Citadel.CitadelMuseum.EncodeBrick(ArcadeCarpet.PaintBrick(cube, colour))), 1, sound);
            return painted[key] = number;
        }

        // the floor: each cell its section's floor, one of four bricks by its place in a 2 by 2 tile
        var floorCells = 0;
        for (var z = RoomZ0; z <= RoomZ1; z++)
            for (var x = RoomX0; x <= RoomX1; x++)
            {
                var (kind, paint) = FloorOf(x, z);
                Put(x, FloorLayer, z, Painted($"{kind}{x & 1}{z & 1}", paint), 0);
                floorCells++;
            }
        // the back walls: the mine's rock wall, its columns copied -- the north wall a row of the east arm's north wall's columns, the west
        // wall a column of the north arm's west wall's, each shifted to the farm's floor; the door's two cells left open (its frame a prop)
        var mineGrid = mine;
        List<(int Y, int Block, int Pos)> Column(int x, int z, int shift)
        {
            var list = new List<(int, int, int)>();
            for (var y = 0; y < Height; y++)
            {
                var at = At(x, y, z);
                if (mineGrid[at] == 0 && mineGrid[at + 1] == 0) continue;
                if (y + shift >= 0 && y + shift < Height) list.Add((y + shift, mineGrid[at], mineGrid[at + 1]));
            }
            return list;
        }
        int Mod(int a, int m) => ((a % m) + m) % m;
        var walls = 0;
        void Stack(int x, int z, List<(int Y, int Block, int Pos)> column)
        {
            foreach (var (y, block, pos) in column) if (y > FloorLayer || block == 0) Put(x, y, z, block, pos);
            // (and solid up to the walls' top wherever the rock stops short: nobody climbs over)
            for (var y = FloorLayer + 1; y <= TopLayer; y++) if (room[At(x, y, z)] == 0 && room[At(x, y, z) + 1] == 0) Solid(x, y, z);
            walls++;
        }
        for (var x = RoomX0 - 1; x <= RoomX1 + 1; x++)
        {
            if (x == DoorCellX || x == DoorCellX + 1) continue;
            Stack(x, RoomZ0 - 1, Column(EwX + Mod(x, EwRepeat), EwZ, FloorLayer - EwFloor));
        }
        for (var z = RoomZ0; z <= RoomZ1 + 1; z++) Stack(RoomX0 - 1, z, Column(NsX, NsZ + Mod(z, NsRepeat), FloorLayer - NsFloor));
        // the door's cells: its floor the aisle's concrete, its sides the rock; solid over its lintel
        for (var x = DoorCellX; x <= DoorCellX + 1; x++)
        {
            Put(x, FloorLayer, RoomZ0 - 1, Painted($"concrete{x & 1}1", Concrete), 0);
            for (var y = FloorLayer + 9; y <= TopLayer; y++) Solid(x, y, RoomZ0 - 1);
        }
        // the rims, south and east: rock-painted bricks from under the floor to a layer over it, solid above them to the walls' top
        var rims = 0;
        void RimColumn(int x, int z, bool south, bool east)
        {
            for (var y = RimFoot; y <= RimTop; y++) Put(x, y, z, Painted($"rim{RimTop - y}{(south ? 1 : 0)}{(east ? 1 : 0)}", Rim(RimTop - y, south, east)), 0);
            for (var y = RimTop + 1; y <= TopLayer; y++) Solid(x, y, z);
            rims++;
        }
        for (var x = RoomX0 - 1; x <= RoomX1; x++) RimColumn(x, RoomZ1 + 1, true, false);
        for (var z = RoomZ0 - 1; z <= RoomZ1; z++) RimColumn(RoomX1 + 1, z, false, true);
        RimColumn(RoomX1 + 1, RoomZ1 + 1, true, true);

        bkg.SetStored(header.Bll + libraryNumber, library);
        if (header.MaxBll < (uint)library.Length) header.MaxBll = (uint)library.Length;
        var edits = new List<Lba1GridCell>();
        for (var z = 0; z < Size; z++)
            for (var x = 0; x < Size; x++)
                for (var y = 0; y < Height; y++)
                    if (room[At(x, y, z)] != mine[At(x, y, z)] || room[At(x, y, z) + 1] != mine[At(x, y, z) + 1])
                        edits.Add(new Lba1GridCell(x, y, z, room[At(x, y, z)], room[At(x, y, z) + 1]));
        var grid = Lba2GridBackend.FromLba1Shape(raw, Lba1GridEdit.SetCells(shape, edits));
        grid[0] = (byte)libraryNumber;
        var gridNumber = header.Grm - header.Gri;
        if (gridNumber > 255) { log.Add("The farm left out: LBA_BKG.HQR has 256 grids already"); return log; }

        // ---- the scene: the mine's header (its light, its music), Twinsen in from the tunnels at the door
        var model = store.Load(Source).Clone();
        model.Island = RaceTrackIsland.Knartas.IslandByte;
        model.Actors.RemoveRange(1, model.Actors.Count - 1);
        model.Zones.Clear();
        model.TrackPoints.Clear();
        var texts = new Dictionary<int, (string Life, string Track)>();
        // (actor 1 the engine's penguin's slot: an invisible helper, never a prop -- reference_actor1_penguin_slot)
        texts[SceneOps.AddActor(model, RaceTrackScenes.InvisibleHelper(DoorX, FloorY, NorthFace + 1500))] = (Still, Stop);
        var hero = model.Hero;
        (hero.X, hero.Y, hero.Z, hero.Beta) = (DoorX, FloorY, NorthFace + 700, 0);
        hero.Life = new byte[] { 0 }; hero.Track = new byte[] { 0 };
        SceneOps.AddTrackPoint(model, new SceneTrackPoint(DoorX, FloorY, NorthFace + 1500));   // (point 0 unused: a goto to it never arrives)
        // the door back into the tunnels
        var (tx, ty, tz) = FarmLinks.TunnelSide;
        model.Zones.Add(new SceneZoneModel
        {
            Type = 0, Num = FrancoTunnels.Scene, X0 = DoorZone.X0, X1 = DoorZone.X1, Z0 = DoorZone.Z0, Z1 = DoorZone.Z1, Y0 = FloorY - 100, Y1 = FloorY + 1500,
            Info = new[] { tx, ty - 70, tz, FarmLinks.TunnelTurns, 0, 0, 0, 1 },
        });

        // the sections' things
        var context = new Context
        {
            PropEntity = propEntity, AntEntity = antEntity, HenEntity = henEntity,
            Point = (x, y, z) => SceneOps.AddTrackPoint(model, new SceneTrackPoint(x, y, z)),
        };
        var placed = new List<(int Actor, Placement P)>();
        var skipped = new List<string>();
        foreach (var (section, things) in new[] { ("walls", WallPlacements(context)), ("egg-laying house", HenPlacements(context)), ("parlour", ParlourPlacements(context)),
                                                  ("grow room", CropPlacements(context)), ("farmyard", YardPlacements(context)) })
        {
            var n = 0;
            foreach (var p in things)
            {
                var entity = p.Kind switch { Kind.Ant => antEntity, Kind.Hen => henEntity, _ => propEntity };
                if (entity < 0) { skipped.Add($"{section}: {p.Kind} {p.Generic}"); continue; }
                var a = Citadel.CitadelProps.Actor(p.Generic, p.X, p.Y, p.Z, p.Beta);
                a.Entity = entity; a.Anim = p.Anim; a.Life = new byte[] { 0 }; a.Track = new byte[] { 0 };
                if (p.Kind == Kind.Backdrop) a.Flags |= ObjBackground | NoPreClip;
                if (p.Carrier) { a.Flags |= RaceTrackScenes.CarrierFlag; a.Move = 3; }
                if (p.Kind is Kind.Ant or Kind.Hen) { a.Armor = RaceTrackStory.WalkOverArmour; a.Move = p.Track is null ? 0 : 3; }
                else if (p.Track is not null) a.Move = 3;
                var actor = SceneOps.AddActor(model, a);
                placed.Add((actor, p));
                n++;
            }
            log.Add($"The farm's {section}: {n} placed");
        }
        if (skipped.Count > 0) log.Add($"The farm: {skipped.Count} things left out, their entity not made ({string.Join("; ", skipped.Take(6))}{(skipped.Count > 6 ? " ..." : "")})");
        var tags = placed.Where(t => t.P.Tag is not null).ToDictionary(t => t.P.Tag!, t => t.Actor);
        string Fill(string script) => System.Text.RegularExpressions.Regex.Replace(script, @"\{actor:([^}]+)\}", m =>
            tags.TryGetValue(m.Groups[1].Value, out var i) ? i.ToString() : throw new InvalidDataException($"The farm: no actor tagged {m.Groups[1].Value}"));
        foreach (var (actor, p) in placed) texts[actor] = (Fill(p.Life ?? Still), Fill(p.Track ?? Stop));

        // the people: their lines into the Francos' text file
        var firstLine = RaceTrackStory.GroupB.AddLines(gameDirectory, FrancoTexts, Lines, log, "The farm's people's");
        AddPeople(model, texts, l => firstLine + (int)l);

        // ---- the scripts
        texts[0] = (Still, Stop);
        if (model.Actors.Count > 100) { log.Add($"The farm left out: {model.Actors.Count} actors, the engine's scene holds 100"); return log; }
        var built = SceneScripts.Load(SceneSerializer.Write(model), Scene);
        foreach (var (actor, (life, track)) in texts) { built.SetText(actor, ScriptKind.Life, life); built.SetText(actor, ScriptKind.Track, track); }
        var result = built.Build();
        if (!result.Ok) { log.AddRange(result.Errors.Select(e => $"The farm left out: {e}")); return log; }

        // ---- saved: the grid after the others, the scene in its slot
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
        scenes.SetStored(entry, result.Record!);
        if (result.Record!.Length > BinaryPrimitives.ReadInt32LittleEndian(scenes.Read(0)))
        { var size = new byte[4]; BinaryPrimitives.WriteInt32LittleEndian(size, result.Record.Length); scenes.SetStored(0, size); }
        new FileTransaction().Write(bkgPath, bkg.ToBytes()).Write(scenePath, scenes.ToBytes()).Commit();
        log.Add($"The Francos' farm: scene {Scene} (grid {gridNumber}, library {libraryNumber}, the Wannies' mine's {raw[0]} and {painted.Count} painted blocks; " +
                $"{floorCells} cells of floor, {walls} wall columns, {rims} rim columns, {edits.Count} cells), the door to the tunnels at x {DoorX}, " +
                $"{placed.Count} things placed (props entity {propEntity}, ants {antEntity}, hens {henEntity}), {Cast.Length} people, {model.Actors.Count} actors");
        return log;
    }

    // the mine's stretches the walls are copied from (FrancoTunnels': the north arm's west wall, its rows' repeat and floor layer; the east
    // arm's north wall), and its floor tile's block (the painted bricks' walking sound)
    private const int NsX = 21, NsZ = 15, NsRepeat = 5, NsFloor = 14, EwX = 39, EwZ = 25, EwRepeat = 3, EwFloor = 6, FloorBlock = 12;
}

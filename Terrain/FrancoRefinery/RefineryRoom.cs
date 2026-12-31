using System.IO;
using System.Numerics;
using System.Threading.Tasks;
using LBAAssembler.Assets;
using LBAAssembler.Grids;
using LBAAssembler.Lba1;
using LBAAssembler.Scenes;
using LBAAssembler.Terrain.BuTemple;

namespace LBAAssembler.Terrain.FrancoRefinery;

// One jet of steam in a hall: its zone's number and box, whether it blows from the start, the way it blows him (0 0: back the way he came;
// else that way, for as long as he is in it), whether the discreet mood goes under it, and the columns seen of it (the engine's RACESTEAM.CPP)
internal sealed record SteamJet(int Number, float X0, float X1, float Y0, float Y1, float Z0, float Z1, bool On, int Dx, int Dz, bool Under, int Size, params (float X, float Y, float Z)[] Columns)
{
    public IEnumerable<string> Lines(int scene)
    {
        yield return $"steam_zone={scene} {Number} {Dx} {Dz} {(Under ? 1 : 0)}";
        foreach (var c in Columns) yield return $"steam_jet={scene} {Number} {(int)c.X} {(int)c.Y} {(int)c.Z} {Size}";
    }
}

// One room of the Francos' refinery as it is put together (Refinery): the plate, the panels, the stairs, the railings and the lamps of
// the refinery's own block library (LBA_BKG.HQR's 14, the 1997 rooms'), laid cell by cell, and in between what that library hasn't --
// boilers, vats, the organ, the still, dials, belts, benches -- modelled, lit and drawn into bricks of the same kind (BrickBake), so that
// both look like one place. The game's own bricks near a modelled thing take its shadow.
//   - Units: a cell 512 by 512, a layer 256. A floor "at height L" has its top at L * 256, its brick in layer L - 1.
//   - The camera looks from the south-east: tall things stand north and west of where anyone goes.
//   - Any brick within an actor's height over a floor stops it there (GRILLE.CPP WorldColBrickFull), whatever its code: what hangs on a
//     wall by a way is drawn into the wall's own bricks (OnWall), what is painted on a floor into the floor's (OnFloor).
internal sealed class RefineryRoom
{
    public const int Size = 64, Height = 25, Cell = 512, Layer = 256;
    // the block library's blocks (1997's numbers)
    public const int PlateDark = 19, Plate = 20, NozzlePlate = 21, PanelEast = 27, PanelSouth = 28, PanelSouthDark = 52, PanelEastDark = 53, PlateThick = 72, PlateThickDark = 139,
        LowPanelEast = 73, LowPanelSouth = 124, Post = 40, PostDark = 174, Coping = 29, CopingZ = 131, CopingX = 132, CopingZDark = 133, CopingXDark = 134,
        StairSouth = 129, StairEast = 130, StairWest = 128, Grating = 88, GratingZ = 153, LipSouth = 90, LipNorth = 92, LipEast = 93,
        RailZSouth = 110, RailZMid = 111, RailZNorth = 112, RailZ = 113, RailXWest = 114, RailXMid = 115, RailXEast = 116, RailX = 117, LampPost = 166, Barrel = 167;

    public readonly int Scene;
    public readonly string Name;
    private readonly byte[] library;
    private readonly (byte Block, byte Pos)[] laid = new (byte, byte)[Size * Height * Size];
    // what stops where nothing is drawn, and in a cell of a modelled thing (0 nothing, 1 a cube)
    private readonly byte[] stops = new byte[Size * Height * Size];
    public readonly List<Shape> Shapes = new();
    // lamps that light the modelled things alone (a boiler's fire on what stands before it)
    public readonly List<BrickBake.PointLamp> Lamps = new();
    // the shapes drawn into the wall behind them (how far behind them the cell is looked for), or into the floor under them
    private const float WallDeep = 230, FloorDeep = 60;
    public RefineryRoom(int scene, string name, byte[] library) => (Scene, Name, this.library) = (scene, name, library);

    public static int At(int x, int y, int z) => (z * Size + x) * Height + y;
    public static float C(double cell) => (float)(cell * Cell);
    public static int U(double cell) => (int)(cell * Cell);
    public static int Y(double height) => (int)(height * Layer);

    // ---- the library's blocks
    public void Set(int x, int y, int z, int block, int pos)
    {
        if ((uint)x < Size && (uint)y < Height && (uint)z < Size) laid[At(x, y, z)] = ((byte)block, (byte)pos);
    }
    public void Clear(int x0, int x1, int y0, int y1, int z0, int z1)
    {
        for (var z = z0; z <= z1; z++) for (var x = x0; x <= x1; x++) for (var y = Math.Max(0, y0); y <= Math.Min(Height - 1, y1); y++) { laid[At(x, y, z)] = default; stops[At(x, y, z)] = 0; }
    }
    public void Block(int block, int x, int y, int z)
    {
        if (GridPaint.PlaceCells(library, block, x, y, z) is not { } cells) throw new InvalidDataException($"the refinery's {Name}: block {block} doesn't fit at ({x}, {y}, {z})");
        foreach (var c in cells) Set(c.X, c.Y, c.Z, c.Block, c.Pos);
    }
    // cells of the game's own room (Lba1GridCodec.Decode's), as they are: its door frames
    public void Copy(byte[] cells, int x0, int x1, int y0, int y1, int z0, int z1)
    {
        for (var z = z0; z <= z1; z++)
            for (var x = x0; x <= x1; x++)
                for (var y = y0; y <= y1; y++)
                {
                    var i = At(x, y, z);
                    (laid[i], stops[i]) = cells[i * 2] != 0 ? ((cells[i * 2], cells[i * 2 + 1]), (byte)0) : (default, cells[i * 2 + 1]);
                }
    }
    // one of a block's `d` cells for place `i` of `n`: its ends at the ends, its middle between them
    private static int Part(int i, int n, int d) => d == 1 ? 0 : i == 0 ? 0 : i == n - 1 ? d - 1 : d == 2 ? 0 : 1 + (i - 1) % (d - 2);
    // a block stretched over the cells x0-x1, y0-y1, z0-z1 (inclusive): its edges at the edges
    public void Stretch(int block, int x0, int x1, int y0, int y1, int z0, int z1)
    {
        var info = GridPaint.Info(library, block) ?? throw new InvalidDataException($"the refinery's {Name}: no block {block}");
        for (var z = z0; z <= z1; z++)
            for (var y = y0; y <= y1; y++)
                for (var x = x0; x <= x1; x++)
                    Set(x, y, z, block, Part(x - x0, x1 - x0 + 1, info.Dx) + info.Dx * (Part(y - y0, y1 - y0 + 1, info.Dy) + info.Dy * Part(z - z0, z1 - z0 + 1, info.Dz)));
    }
    // n cells in runs of three, the last one or two of two where three don't go in
    private static IEnumerable<(int From, int To)> Runs(int a, int b)
    {
        for (var at = a; at <= b;)
        {
            var left = b - at + 1;
            var n = left <= 3 ? left : left == 4 ? 2 : 3;
            yield return (at, at + n - 1);
            at += n;
        }
    }
    // a floor of plates three cells square, its top at height L, solid under it down to layer `foot`
    public void Floor(int x0, int x1, int z0, int z1, int L, bool dark = false, int foot = 0)
    {
        foreach (var (az, bz) in Runs(z0, z1))
            foreach (var (ax, bx) in Runs(x0, x1)) Stretch(dark ? PlateDark : Plate, ax, bx, L - 1, L - 1, az, bz);
        Stop(x0, x1, foot, L - 2, z0, z1);
    }
    // a wall's face: panels three cells wide and six layers high from the top down, looking south (a row of cells along x) ...
    public void FaceSouth(int x0, int x1, int z, int y0, int y1, bool dark = false)
    {
        foreach (var (ax, bx) in Runs(x0, x1))
            foreach (var (ay, by) in Up(y0, y1)) Stretch(by - ay < 3 ? LowPanelSouth : dark ? PanelSouthDark : PanelSouth, ax, bx, ay, by, z, z);
    }
    // ... or east (a row along z)
    public void FaceEast(int x, int z0, int z1, int y0, int y1, bool dark = false)
    {
        foreach (var (az, bz) in Runs(z0, z1))
            foreach (var (ay, by) in Up(y0, y1)) Stretch(by - ay < 3 ? LowPanelEast : dark ? PanelEastDark : PanelEast, x, x, ay, by, az, bz);
    }
    private static IEnumerable<(int From, int To)> Up(int y0, int y1)
    {
        for (var top = y1; top >= y0;)
        {
            var left = top - y0 + 1;
            var n = left <= 7 ? left : left is 8 or 9 ? left - 3 : 6;
            yield return (top - n + 1, top);
            top -= n;
        }
    }
    // an upright post one cell square, seen from the south and the east
    public void Pillar(int x, int z, int y0, int y1, bool cap = true, bool dark = false)
    {
        foreach (var (ay, by) in Up(y0, cap ? y1 - 1 : y1)) Stretch(dark ? PostDark : Post, x, x, ay, by, z, z);
        if (cap) Set(x, y1, z, Coping, 0);
    }
    // the back walls of a room, their tops coped: the north one (its face looks south) and the west one
    public void WallNorth(int x0, int x1, int z, int y0, int y1, bool dark = false)
    {
        FaceSouth(x0, x1, z, y0, y1 - 1, dark);
        foreach (var (ax, bx) in Runs(x0, x1)) Stretch(dark ? CopingXDark : CopingX, ax, bx, y1, y1, z, z);
    }
    public void WallWest(int x, int z0, int z1, int y0, int y1, bool dark = false)
    {
        FaceEast(x, z0, z1, y0, y1 - 1, dark);
        foreach (var (az, bz) in Runs(z0, z1)) Stretch(dark ? CopingZDark : CopingZ, x, x, y1, y1, az, bz);
    }
    // a rim along a floor's open edge, its top level with the floor (height L), and what is under it
    public void RimX(int x0, int x1, int z, int L, int foot)
    {
        foreach (var (ax, bx) in Runs(x0, x1)) Stretch(CopingX, ax, bx, L - 1, L - 1, z, z);
        if (L - 2 >= foot) FaceSouth(x0, x1, z, foot, L - 2);
    }
    public void RimZ(int x, int z0, int z1, int L, int foot)
    {
        foreach (var (az, bz) in Runs(z0, z1)) Stretch(CopingZ, x, x, L - 1, L - 1, az, bz);
        if (L - 2 >= foot) FaceEast(x, z0, z1, foot, L - 2);
    }
    public void RimCorner(int x, int z, int L, int foot)
    {
        Set(x, L - 1, z, Coping, 0);
        if (L - 2 >= foot) Pillar(x, z, foot, L - 2, false);
    }
    // a cable railing standing on height L along x or along z (its posts every third cell)
    public void RailAlongX(int x0, int x1, int z, int L)
    {
        for (var x = x0; x <= x1; x++)
        {
            var block = x == x0 ? RailXWest : x == x1 ? RailXEast : (x - x0) % 3 == 0 && x1 - x > 1 ? RailXMid : RailX;
            for (var k = 0; k < 3; k++) Set(x, L + k, z, block, k);
        }
    }
    public void RailAlongZ(int x, int z0, int z1, int L)
    {
        for (var z = z0; z <= z1; z++)
        {
            var block = z == z1 ? RailZSouth : z == z0 ? RailZNorth : (z - z0) % 3 == 0 && z1 - z > 1 ? RailZMid : RailZ;
            for (var k = 0; k < 3; k++) Set(x, L + k, z, block, k);
        }
    }
    // stairs, a layer a cell: falling east from height `high` (at x0's west) ...
    public void StairsEast(int x0, int x1, int z0, int z1, int high, int foot)
    {
        for (var x = x0; x <= x1; x++) Step(StairEast, x, x, z0, z1, high - 1 - (x - x0), foot);
    }
    // ... falling west to `low` (at x0's west) ...
    public void StairsWest(int x0, int x1, int z0, int z1, int low, int foot)
    {
        for (var x = x0; x <= x1; x++) Step(StairWest, x, x, z0, z1, low + (x - x0), foot);
    }
    // ... falling south from `high` (at z0's north)
    public void StairsSouth(int x0, int x1, int z0, int z1, int high, int foot)
    {
        for (var z = z0; z <= z1; z++) Step(StairSouth, x0, x1, z, z, high - 1 - (z - z0), foot);
    }
    private void Step(int block, int x0, int x1, int z0, int z1, int layer, int foot)
    {
        Stretch(block, x0, x1, layer, layer, z0, z1);
        Stop(x0, x1, foot, layer - 1, z0, z1);
    }
    public void Lamp(int x, int L, int z) => Block(LampPost, x, L, z);

    // ---- what stops with nothing seen there (a cell of the library's or of a modelled thing stops by itself, or as `Stop` says)
    public void Stop(int x0, int x1, int y0, int y1, int z0, int z1, byte code = 1)
    {
        for (var z = z0; z <= z1; z++) for (var x = x0; x <= x1; x++) for (var y = Math.Max(0, y0); y <= Math.Min(Height - 1, y1); y++) stops[At(x, y, z)] = code;
    }
    // cells one goes through although a modelled thing is drawn in them: a hole's dark and its frame (the bricks over it still stop who
    // stands -- WorldColBrickFull --, not who crawls, COL_BASSE)
    private const byte Through = 255;
    public void Pass(int x0, int x1, int y0, int y1, int z0, int z1) => Stop(x0, x1, y0, y1, z0, z1, Through);

    // ---- what is modelled
    public Shape Add(Surface skin, params Prim[] and) { var s = new Shape(skin, and); Shapes.Add(s); return s; }
    public Shape Cut(Surface skin, Prim[] and, params Prim[] not) { var s = new Shape(skin, and, not); Shapes.Add(s); return s; }
    public Shape Glow(Surface skin, float glow, params Prim[] and) { var s = new Shape(skin, and, null, (_, _) => glow); Shapes.Add(s); return s; }
    // the shapes `make` adds are drawn into the wall's bricks behind them, or the floor's under them: nobody walks into them
    public void OnWall(Action make) => Sunk(make, WallDeep);
    public void OnFloor(Action make) => Sunk(make, FloorDeep);
    private void Sunk(Action make, float deep) { var from = Shapes.Count; make(); for (var i = from; i < Shapes.Count; i++) Shapes[i].Sink = deep; }

    // ---- the scene
    public const string Still = "void comportement_0()\n{\n}\n", Halt = "label(0);\nstop();\n";
    public sealed record Cast(SceneActorModel Actor, string Life, string Track, string? Tag);
    public readonly List<Cast> Actors = new();
    public readonly List<SceneZoneModel> Zones = new();
    public readonly List<SceneTrackPoint> Points = new() { new SceneTrackPoint(0, 0, 0) };   // (point 0 unused: a goto to it never arrives)
    public (int X, int Y, int Z, int Beta) Start;
    public string HeroLife = Still, HeroTrack = Halt;
    public void Put(SceneActorModel? actor, string life = Still, string? track = null, string? tag = null) { if (actor is not null) Actors.Add(new Cast(actor, life, track ?? Halt, tag)); }
    public int Point(double x, double y, double z) { Points.Add(new SceneTrackPoint((int)x, (int)y, (int)z)); return Points.Count - 1; }
    public void Zone(int type, int number, double x0, double x1, double y0, double y1, double z0, double z1, params int[] info)
    {
        var all = new int[8];
        info.CopyTo(all, 0);
        Zones.Add(new SceneZoneModel { Type = type, Num = number, X0 = (int)x0, X1 = (int)x1, Y0 = (int)y0, Y1 = (int)y1, Z0 = (int)z0, Z1 = (int)z1, Info = all });
    }
    public void Sense(int number, double x0, double x1, double y0, double y1, double z0, double z1) => Zone(2, number, x0, x1, y0, y1, z0, z1);
    // a jet of the hall's into its scene: its zone (Refinery.JetsOf has them all, for the race file as well)
    public void Add(SteamJet j) => Zone(8, j.Number, j.X0, j.X1, j.Y0, j.Y1, j.Z0, j.Z1, 0, j.On ? 1 : 0, 5, 0, 0, 0, 0, 1);

    // ---- laid: its bricks drawn, its grid and its block library made
    public sealed record Laid(byte[] GridShape, byte[] Library, int Bricks, int Kinds, int Cells, int Shaded, double Seconds);

    public Laid Lay(BrickBake.Colours colours, Func<int, byte[]?> brick, Func<byte[], int> addBrick)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var entries = new Dictionary<(int, int), (int Shape, int Sound, int Brick)>();
        foreach (var block in laid.Select(c => (int)c.Block).Distinct().Where(b => b > 0))
            foreach (var e in GridPaint.Entries(library, block)) entries[(block, e.Pos)] = (e.Shape, e.Sound, e.Brick);
        var decoded = new Dictionary<int, GphImage?>();
        GphImage? Picture(int number)
        {
            if (number < 0) return null;
            if (!decoded.TryGetValue(number, out var image)) decoded[number] = image = brick(number) is { Length: >= 4 } bytes ? GphImage.Decode(bytes) : null;
            return image;
        }
        // the modelled things' light: with the room's own floors and walls round them (unseen: they are the library's bricks)
        var bake = new BrickBake(colours, new Vector3(-1e6f));
        var alone = new BrickBake(colours, new Vector3(-1e6f));
        foreach (var s in Shapes) { bake.Add(s); alone.Add(s); }
        foreach (var s in Solids(entries)) bake.Add(s);
        bake.Lamps.AddRange(Lamps);
        bake.Ready();
        alone.Ready();
        var pictures = Shapes.Count == 0 ? new() : bake.Bricks(0, 0, 0, Size - 1, Height - 1, Size - 1);
        // the library's bricks in the things' shadow, near them only
        var near = new List<(int X, int Y, int Z, GphImage Image)>();
        for (var z = 0; z < Size; z++) for (var x = 0; x < Size; x++) for (var y = 0; y < Height; y++)
        {
            var c = laid[At(x, y, z)];
            if (c.Block == 0 || Picture(entries[(c.Block, c.Pos)].Brick) is not { } image) continue;
            Vector3 low = new(x * Cell - 700, y * Layer - 700, z * Cell - 700), high = new(x * Cell + Cell + 700, y * Layer + Layer + 700, z * Cell + Cell + 700);
            if (Shapes.Any(s => s.Low.X < high.X && s.Top.X > low.X && s.Low.Y < high.Y && s.Top.Y > low.Y && s.Low.Z < high.Z && s.Top.Z > low.Z)) near.Add((x, y, z, image));
        }
        var shadows = new GphImage?[near.Count];
        Parallel.For(0, near.Count, i => shadows[i] = alone.Shade(near[i].Image, near[i].X, near[i].Y, near[i].Z));
        var shaded = new Dictionary<int, GphImage>();
        for (var i = 0; i < near.Count; i++) if (shadows[i] is { } dark) shaded[At(near[i].X, near[i].Y, near[i].Z)] = dark;

        var numberOf = new Dictionary<string, int>();
        var kindOf = new Dictionary<(int, int, int), int>();
        var kinds = new List<(int Shape, int Sound, int Brick)>();
        var cells = new byte[Size * Size * Height * 2];
        var used = new byte[32];
        int count = 0, made = 0;
        var alike = new Dictionary<(int, int, int, int, ulong), List<GphImage>>();
        for (var z = 0; z < Size; z++)
            for (var x = 0; x < Size; x++)
                for (var y = 0; y < Height; y++)
                {
                    var i = At(x, y, z);
                    var c = laid[i];
                    var own = c.Block == 0 ? (Shape: stops[i] switch { 0 => 1, Through => 0, var s => (int)s }, Sound: 0, Brick: -1) : entries[(c.Block, c.Pos)];
                    var under = shaded.TryGetValue(i, out var dark) ? dark : null;
                    int number;
                    if (pictures.TryGetValue((x, y, z), out var over))
                    {
                        var image = c.Block == 0 ? over : Over(under ?? Picture(own.Brick), over);
                        number = Number(image);
                    }
                    else if (under is not null) number = Number(under);
                    else if (c.Block != 0) number = own.Brick;
                    else { cells[i * 2 + 1] = stops[i] == Through ? (byte)0 : stops[i]; continue; }
                    // (a cell of the library's with no picture of its own -- hidden inside a block -- stops all the same)
                    if (number < 0) { cells[i * 2 + 1] = 1; continue; }
                    var key = (own.Shape, own.Sound, number);
                    if (!kindOf.TryGetValue(key, out var kind)) { kindOf[key] = kind = kinds.Count; kinds.Add(key); }
                    var block = kind / 256 + 1;
                    if (block > 255) throw new InvalidDataException($"the refinery's {Name}: more kinds of cell than a block library holds");
                    cells[i * 2] = (byte)block; cells[i * 2 + 1] = (byte)(kind % 256);
                    used[block >> 3] |= (byte)(0x80 >> (block & 7));
                    count++;
                }
        int Number(GphImage image)
        {
            var bytes = Citadel.CitadelMuseum.EncodeBrick(Same(image));
            var key = Convert.ToBase64String(bytes);
            if (!numberOf.TryGetValue(key, out var n)) { numberOf[key] = n = addBrick(bytes); made++; }
            return n;
        }
        // (a picture all but the same as one before it -- a few specks of the dither -- is that one, as BuRoom's)
        GphImage Same(GphImage image)
        {
            const int Specks = 6;
            var mask = 14695981039346656037UL;
            foreach (var o in image.Opaque) mask = (mask ^ (o ? 1UL : 0UL)) * 1099511628211UL;
            var key = (image.Width, image.Height, (int)image.OffsetX, (int)image.OffsetY, mask);
            if (!alike.TryGetValue(key, out var list)) alike[key] = list = new List<GphImage>();
            foreach (var other in list)
            {
                var specks = 0;
                for (var q = 0; q < image.Pixels.Length && specks <= Specks; q++)
                {
                    if (!image.Opaque[q] || image.Pixels[q] == other.Pixels[q]) continue;
                    specks = (colours.Of(image.Pixels[q]) - colours.Of(other.Pixels[q])).LengthSquared() > 30 * 30 ? Specks + 1 : specks + 1;
                }
                if (specks <= Specks) return other;
            }
            list.Add(image);
            return image;
        }

        var blocks = (kinds.Count + 255) / 256;
        var made14 = new List<byte>(new byte[blocks * 4]);
        for (var b = 0; b < blocks; b++)
        {
            System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(made14).Slice(b * 4), (uint)made14.Count);
            made14.AddRange(new byte[] { 16, 1, 16 });
            for (var p = 0; p < 256; p++)
            {
                var (shape, sound, n) = b * 256 + p < kinds.Count ? kinds[b * 256 + p] : (0, 0, -1);
                made14.AddRange(new[] { (byte)shape, (byte)sound, (byte)(n + 1), (byte)((n + 1) >> 8) });
            }
        }
        var body = new List<byte>(new byte[Size * Size * 2]);
        var columns = new Dictionary<string, int>();
        for (var z = 0; z < Size; z++)
            for (var x = 0; x < Size; x++)
            {
                var column = Lba1GridEdit.EncodeColumn(cells, x, z);
                var key = Convert.ToBase64String(column);
                if (!columns.TryGetValue(key, out var offset)) { columns[key] = offset = body.Count; body.AddRange(column); }
                if (offset > ushort.MaxValue) throw new InvalidDataException($"the refinery's {Name}: its grid has outgrown a grid's 64 KiB of columns");
                body[(x + z * Size) * 2] = (byte)offset; body[(x + z * Size) * 2 + 1] = (byte)(offset >> 8);
            }
        body.AddRange(used);
        return new Laid(body.ToArray(), made14.ToArray(), made, kinds.Count, count, shaded.Count, watch.Elapsed.TotalSeconds);
    }

    // the library's solid cells as boxes, unseen, for the light of what stands among them: columns of cells run together
    private IEnumerable<Shape> Solids(Dictionary<(int, int), (int Shape, int Sound, int Brick)> entries)
    {
        for (var z = 0; z < Size; z++)
            for (var x = 0; x < Size; x++)
                for (var y = 0; y < Height; y++)
                {
                    bool Full(int at) => at < Height && laid[At(x, at, z)].Block is var b && b != 0 && b is not (>= 110 and <= 117) and not LampPost and not Barrel;
                    if (!Full(y)) continue;
                    var top = y;
                    while (Full(top + 1)) top++;
                    // (a stair's step: half its cell)
                    var step = laid[At(x, top, z)].Block is StairSouth or StairEast or StairWest ? 128 : 0;
                    yield return new Shape(Tex.Plain(0, 0, 0), new Prim[] { PBox.Of(x * Cell + 1, y * Layer, z * Cell + 1, (x + 1) * Cell - 1, (top + 1) * Layer - 1 - step, (z + 1) * Cell - 1, 0) }) { Unseen = true };
                    y = top;
                }
    }

    // one picture of a cell over another
    private static GphImage Over(GphImage? under, GphImage over)
    {
        if (under is null) return over;
        int x0 = Math.Min(under.OffsetX, over.OffsetX), y0 = Math.Min(under.OffsetY, over.OffsetY);
        int x1 = Math.Max(under.OffsetX + under.Width, over.OffsetX + over.Width), y1 = Math.Max(under.OffsetY + under.Height, over.OffsetY + over.Height);
        var both = new GphImage(x1 - x0, y1 - y0) { OffsetX = (sbyte)x0, OffsetY = (sbyte)y0 };
        foreach (var image in new[] { under, over })
            for (var y = 0; y < image.Height; y++)
                for (var x = 0; x < image.Width; x++)
                    if (image.Opaque[y * image.Width + x]) both.Set(x + image.OffsetX - x0, y + image.OffsetY - y0, image.Pixels[y * image.Width + x]);
        return both;
    }
}

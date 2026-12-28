using System.IO;
using System.Numerics;
using LBAAssembler.Assets;
using LBAAssembler.Lba1;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain.BuTemple;

// One room of the Temple of Bù as it is put together (BuTemple): what is seen of it (shapes, drawn into bricks by BrickBake in the room's
// own lamps), what stops a walker or the car in each cell (Col: 0 nothing, 1 a cube, 4 a slope high at its north edge -- the engine's
// own codes), and who and what is in its scene (actors with their scripts, zones, points).
//   - Units: a cell 512 by 512, a layer 256. A floor "at layer L" has its top at (L + 1) * 256, its brick in layer L.
//   - The camera looks from the south-east: tall things stand north and west of where anyone goes.
//   - Any brick within an actor's height over a floor stops who walks there (GRILLE.CPP WorldColBrickFull), whatever its code: what hangs over
//     a way is six layers up or more, or is not there.
internal sealed class BuRoom
{
    public const int Size = 64, Height = 25, Cell = 512, Layer = 256;
    public const byte Cube = 1, SlopeSouth = 4;
    public readonly int Scene;
    public readonly string Name;
    public readonly byte[] Col = new byte[Size * Height * Size];
    public readonly List<BrickBake.Solid> Shapes = new();
    public readonly List<BrickBake.PointLamp> Lamps = new();
    public float SkyPart = 1, KeyPart = 1, Dark;
    public BuRoom(int scene, string name) => (Scene, Name) = (scene, name);

    public static int At(int x, int y, int z) => (z * Size + x) * Height + y;
    public static int TopOf(int layer) => (layer + 1) * Layer;
    public static int Mid(int cell) => cell * Cell + Cell / 2;
    public byte Code(int x, int y, int z) => (uint)x < Size && (uint)y < Height && (uint)z < Size ? Col[At(x, y, z)] : (byte)0;

    // ---- what stops
    public void Block(int x0, int x1, int y0, int y1, int z0, int z1, byte code = Cube)
    {
        for (var z = Math.Max(0, z0); z <= Math.Min(Size - 1, z1); z++)
            for (var x = Math.Max(0, x0); x <= Math.Min(Size - 1, x1); x++)
                for (var y = Math.Max(0, y0); y <= Math.Min(Height - 1, y1); y++) Col[At(x, y, z)] = code;
    }
    public void Open(int x0, int x1, int y0, int y1, int z0, int z1) => Block(x0, x1, y0, y1, z0, z1, 0);

    // ---- what is seen
    public Shape Add(Surface skin, params Prim[] and) { var s = new Shape(skin, and); Shapes.Add(s); return s; }
    public Shape Cut(Surface skin, Prim[] and, Prim[] not, Func<Vector3, Vector3, float>? glow = null) { var s = new Shape(skin, and, not, glow); Shapes.Add(s); return s; }
    public Shape Glow(Surface skin, float glow, params Prim[] and) { var s = new Shape(skin, and, null, (_, _) => glow); Shapes.Add(s); return s; }
    // a shape lit of itself where `where` says, in the colour `lit` there (windows, boards' letters, a furnace's mouth)
    public Shape Lit(Surface skin, Func<Vector3, Vector3, bool> where, Vector3 lit, float glow, Prim[] and, Prim[]? not = null)
    {
        var s = new Shape((p, n) => where(p, n) ? lit : skin(p, n), and, not, (p, n) => where(p, n) ? glow : 0);
        Shapes.Add(s);
        return s;
    }
    public void Lamp(float x, float y, float z, Vector3 colour, float reach) => Lamps.Add(new BrickBake.PointLamp(new Vector3(x, y, z), colour, reach));

    // a box over whole cells (inclusive), from the top of layer `under` (-1: the room's bottom) to the top of layer `top`
    public static PBox Cells(int x0, int x1, int z0, int z1, int under, int top, float round = 10) =>
        PBox.Of(x0 * Cell, TopOf(under), z0 * Cell, (x1 + 1) * Cell, TopOf(top), (z1 + 1) * Cell, round);

    // A floor: cells x0-x1, z0-z1 (inclusive) at layer L, solid down to the room's bottom
    public void Floor(int x0, int x1, int z0, int z1, int layer, Surface skin, int foot = 0)
    {
        Add(skin, PBox.Of(x0 * Cell, foot * Layer, z0 * Cell, (x1 + 1) * Cell, TopOf(layer), (z1 + 1) * Cell, 6));
        Block(x0, x1, foot, layer, z0, z1);
    }

    // A ramp falling south a layer a cell: from the floor at layer `high` at its north edge (cell row z0) down to the floor
    // (high - cells) at its south edge (row z1)
    public void RampSouth(int x0, int x1, int z0, int z1, int high, Surface skin)
    {
        var cells = z1 - z0 + 1;
        float top = TopOf(high), low = top - cells * Layer, north = z0 * Cell, south = (z1 + 1) * Cell;
        var slant = Vector3.Normalize(new Vector3(0, south - north, top - low));
        Add(skin, PBox.Of(x0 * Cell, 0, north, (x1 + 1) * Cell, top, south, 6), PHalf.Of(new Vector3(0, top, north), slant));
        for (var i = 0; i < cells; i++)
        {
            Block(x0, x1, 0, high - i - 1, z0 + i, z0 + i);
            Block(x0, x1, high - i, high - i, z0 + i, z0 + i, SlopeSouth);
        }
    }

    // ---- the scene
    public const string Still = "void comportement_0()\n{\n}\n", Stop = "label(0);\nstop();\n";
    public sealed record Cast(SceneActorModel Actor, string Life, string Track, string? Tag);
    public readonly List<Cast> Actors = new();
    public readonly List<SceneZoneModel> Zones = new();
    public readonly List<SceneTrackPoint> Points = new() { new SceneTrackPoint(0, 0, 0) };   // (point 0 unused: a goto to it never arrives)
    public (int X, int Y, int Z, int Beta) Start;
    public string HeroLife = Still;
    // the room's own car's script (BuTemple.BuildScene adds the car, tagged "car")
    public string CarLife = RaceTrackStory.CaveCarLife;
    // (actor 0 is Twinsen, 1 the engine's penguin's slot: the first added here is 2)
    public int Next => Actors.Count + 2;
    public int Add(SceneActorModel actor, string life = Still, string track = Stop, string? tag = null)
    {
        Actors.Add(new Cast(actor, life, track, tag));
        return Actors.Count + 1;
    }
    public int Point(int x, int y, int z) { Points.Add(new SceneTrackPoint(x, y, z)); return Points.Count - 1; }
    public void Door(int toScene, int x0, int x1, int z0, int z1, int floorY, (int X, int Y, int Z) arrive, int high = 1500)
    {
        Zones.Add(new SceneZoneModel
        {
            Type = 0, Num = toScene, X0 = x0, X1 = x1, Z0 = z0, Z1 = z1, Y0 = floorY - 100, Y1 = floorY + high,
            Info = new[] { arrive.X, arrive.Y - 100, arrive.Z, 0, 0, 0, 0, 1 },
        });
    }
    // a zone a script asks about (zone_obj): its number
    public void Sense(int number, int x0, int x1, int z0, int z1, int y0, int y1) =>
        Zones.Add(new SceneZoneModel { Type = 2, Num = number, X0 = x0, X1 = x1, Z0 = z0, Z1 = z1, Y0 = y0, Y1 = y1, Info = new int[8] });

    // What is drawn standing on a floor and fills most of a cell of it stops there too, layer by layer, whatever Col says: a brick alone stops
    // who walks at it, not who jumps on it -- he falls in and stands inside it (the user, 2026-12-28, of the cistern's altar: "This block
    // appears to have no collission on the top"). The cells it closed.
    public List<(int X, int Y, int Z)> Firm()
    {
        var closed = new List<(int, int, int)>();
        var solids = Shapes.OfType<Shape>().Where(s => s.Sink <= 0).ToList();
        foreach (var s in solids) s.Bound();
        const int Side = 6;
        for (var z = 0; z < Size; z++)
            for (var x = 0; x < Size; x++)
            {
                Vector3 low = new(x * Cell, 0, z * Cell), high = new((x + 1) * Cell, Height * Layer, (z + 1) * Cell);
                var here = solids.Where(s => s.Low.X < high.X && s.Top.X > low.X && s.Low.Z < high.Z && s.Top.Z > low.Z).ToList();
                if (here.Count == 0) continue;
                for (var y = 1; y < Height; y++)
                {
                    if (Code(x, y, z) != 0 || Code(x, y - 1, z) != Cube) continue;
                    var full = 0;
                    for (var k = 0; k < Side * Side; k++)
                    {
                        var at = new Vector3((x + (k % Side + 0.5f) / Side) * Cell, (y + 0.5f) * Layer, (z + (k / Side + 0.5f) / Side) * Cell);
                        if (here.Any(s => s.Has(at))) full++;
                    }
                    if (full * 100 < Side * Side * 45) continue;
                    Col[At(x, y, z)] = Cube;
                    closed.Add((x, y, z));
                }
            }
        return closed;
    }

    // ---- laid: the room's bricks drawn, its grid and its block library made
    public sealed record Laid(byte[] GridShape, byte[] Library, int Bricks, int NewBricks, int Kinds, int Cells, List<(int X, int Y, int Z)> Firm, double Seconds);

    public Laid Lay(BrickBake.Colours colours, int sound, Func<byte[], int> addBrick)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var firm = Firm();
        var bake = new BrickBake(colours, new Vector3(-1e6f)) { SkyPart = SkyPart, KeyPart = KeyPart, Dark = Dark };
        bake.Lamps.AddRange(Lamps);
        foreach (var s in Shapes) bake.Add(s);
        bake.Ready();
        var pictures = bake.Bricks(0, 0, 0, Size - 1, Height - 1, Size - 1);

        // each cell's kind: what stops in it, its sound, its brick (0: none) -- the same picture one brick, the same kind one entry
        var brickOf = new Dictionary<string, int>();
        var kindOf = new Dictionary<(int Shape, int Brick), int>();
        var kinds = new List<(int Shape, int Brick)>();
        var cells = new byte[Size * Size * Height * 2];
        var used = new byte[32];
        var count = 0;
        var made = 0;
        // (a picture all but the same as one before it -- a few specks of the dither fallen otherwise, as they do from one cell of a plain
        // floor to the next -- is that one: the same brick)
        var alike = new Dictionary<(int, int, int, int, ulong), List<GphImage>>();
        GphImage Same(GphImage image)
        {
            const int Specks = 8;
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
        for (var z = 0; z < Size; z++)
            for (var x = 0; x < Size; x++)
                for (var y = 0; y < Height; y++)
                {
                    var code = Col[At(x, y, z)];
                    var at = At(x, y, z) * 2;
                    if (!pictures.TryGetValue((x, y, z), out var image))
                    {
                        cells[at + 1] = code;   // (nothing drawn: the cell's second byte is what stops there)
                        continue;
                    }
                    var bytes = Citadel.CitadelMuseum.EncodeBrick(Same(image));
                    var key = Convert.ToBase64String(bytes);
                    if (!brickOf.TryGetValue(key, out var brick)) { brickOf[key] = brick = addBrick(bytes) + 1; made++; }
                    if (!kindOf.TryGetValue((code, brick), out var kind)) { kindOf[(code, brick)] = kind = kinds.Count; kinds.Add((code, brick)); }
                    var block = kind / 256 + 1;
                    if (block > 255) throw new InvalidDataException($"{Name}: more kinds of cell than a block library holds");
                    cells[at] = (byte)block; cells[at + 1] = (byte)(kind % 256);
                    used[block >> 3] |= (byte)(0x80 >> (block & 7));
                    count++;
                }

        // the library: blocks of 256 cells (16 by 1 by 16), each cell of one a kind
        var blocks = (kinds.Count + 255) / 256;
        var library = new List<byte>(new byte[blocks * 4]);
        for (var b = 0; b < blocks; b++)
        {
            System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(library).Slice(b * 4), (uint)library.Count);
            library.AddRange(new byte[] { 16, 1, 16 });
            for (var p = 0; p < 256; p++)
            {
                var (shape, brick) = b * 256 + p < kinds.Count ? kinds[b * 256 + p] : (0, 0);
                library.AddRange(new[] { (byte)shape, (byte)(brick == 0 ? 0 : sound), (byte)brick, (byte)(brick >> 8) });
            }
        }

        // the grid: a table of each column's place, the columns (the same column once), the blocks used
        var body = new List<byte>(new byte[Size * Size * 2]);
        var columns = new Dictionary<string, int>();
        for (var z = 0; z < Size; z++)
            for (var x = 0; x < Size; x++)
            {
                var column = Lba1GridEdit.EncodeColumn(cells, x, z);
                var key = Convert.ToBase64String(column);
                if (!columns.TryGetValue(key, out var offset)) { columns[key] = offset = body.Count; body.AddRange(column); }
                if (offset > ushort.MaxValue) throw new InvalidDataException($"{Name}: its grid has outgrown a grid's 64 KiB of columns");
                body[(x + z * Size) * 2] = (byte)offset; body[(x + z * Size) * 2 + 1] = (byte)(offset >> 8);
            }
        body.AddRange(used);
        return new Laid(body.ToArray(), library.ToArray(), brickOf.Count, made, kinds.Count, count, firm, watch.Elapsed.TotalSeconds);
    }
}

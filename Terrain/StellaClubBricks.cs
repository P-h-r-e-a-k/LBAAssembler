using System.Buffers.Binary;
using System.IO;
using LBAAssembler.Assets;
using LBAAssembler.Grids;
using LBAAssembler.Maps;

namespace LBAAssembler.Terrain;

// Stella Entities' own bricks (the quality sweep, 2026-12-09: the club's back corridor and its way in from the lift were Rick's bar's stone
// foot under his cloud wall painted the night -- a bare dado, a ragged top, crenellated kerb blocks along the open sides). A block library
// of the club's own, as the ballroom's (BallroomRoom.Floors): Rick's octagon floor tile carried over as it is (the hall's floor), and every
// other block painted (ArcadeCarpet.PaintBrick: a cube's top by (u, v) 0-48, u along x and v along z; a side by (along, down)):
//   - the walls, the hall's round wall's own courses in bricks (CitadelProps.BuildClubWall): a dark wood skirting, the dark stone wainscot
//     in four courses of ashlar, a brass bead, the polished wood chair rail, the night over it -- deep blue, a star here and there -- then a
//     frieze of crimson velvet between gilt fillets, a little gold lozenge every half cell, and a moulded wood cornice with a brass bead;
//     the wall's top a wood coping. A face that looks out of the room (no floor before it) is plain dark stone, a cut wall's;
//   - the carpet: crimson, a small gold lozenge every half cell, a gold border wherever it stops (a runner's edges, a booth's walls);
//   - the rims along the open sides: a low wall of the dark stone, its top polished, a brass nosing along its inner edge.
// In the interiors' palette, ramp by ramp (16 colours each, dark to light): 1 the dark browns, 3 the greys, 4 the reds, 6 the olive-golds
// (gilding at 8-13), 12 the navy blues.
internal sealed class StellaClubBricks
{
    private static readonly ArcadeCarpet.BrickFace Top = ArcadeCarpet.BrickFace.Top, South = ArcadeCarpet.BrickFace.South;

    // the walls' height in layers over the floor (3,072), a layer's rows on a brick's side, the walls' rows
    public const int WallLayers = 12, LayerRows = 15, Rows = WallLayers * LayerRows;
    // (a doorway's lintel from this layer over the floor: 2,048 clear under it, as the ballroom's doors)
    public const int LintelFrom = 8;

    private readonly HqrFile bkg;
    private readonly MapBricks.BkgHeader header;
    private readonly GphImage cube;
    private readonly int sound;
    private readonly Dictionary<string, int> painted = new();
    private byte[] library = Array.Empty<byte>();
    // the library's number (the grids' first byte), the floor tile's block in it (3 x 1 x 3, Rick's own positions)
    public int Library { get; }
    public int Tile { get; private set; }
    public int Count => painted.Count;
    public byte[] Bytes => library;

    private StellaClubBricks(HqrFile bkg, MapBricks.BkgHeader header, GphImage cube, int sound, int number)
    { this.bkg = bkg; this.header = header; this.cube = cube; this.sound = sound; Library = number; }

    // The club's library begun, after the file's last (the header's counts kept): Rick's floor tile (`tile`, a block of his library
    // `rick`) its first block. Null (the log says why) when the file has no room or his library no brick a cube's shape.
    public static StellaClubBricks? Begin(HqrFile bkg, MapBricks.BkgHeader header, byte[] rick, int tile, List<string> log)
    {
        var number = header.Brk - header.Bll;
        if (number + 1 > 256) { log.Add("Stella Entities' own bricks left out: LBA_BKG.HQR has no room for another block library"); return null; }
        byte[]? Brick(int b) => b >= 0 && b < header.MaxBrk && !bkg.IsEmpty(header.Brk + b) ? bkg.Read(header.Brk + b) : null;
        // (the painted bricks' shape: his library's brick a cube's width across with the most pixels -- a whole cube, its top and sides)
        GphImage? cube = null;
        var seen = new HashSet<int>();
        for (var b = 1; b <= GridPaint.BlockCount(rick); b++)
            foreach (var e in GridPaint.Entries(rick, b))
                if (seen.Add(e.Brick) && Brick(e.Brick) is { Length: >= 4 } bytes && GphImage.Decode(bytes) is { Width: 48 } image &&
                    (cube is null || image.Opaque.Count(o => o) > cube.Opaque.Count(o => o)))
                    cube = image;
        if (cube is null) { log.Add("Stella Entities' own bricks left out: Rick's library has no brick a cube's shape"); return null; }
        var entries = GridPaint.Entries(rick, tile).OrderBy(e => e.Pos).ToList();
        var info = GridPaint.Info(rick, tile);
        if (info is null || entries.Count == 0) { log.Add($"Stella Entities' own bricks left out: Rick's library has no floor tile (block {tile})"); return null; }
        // (the library's place kept by an empty one till Store: the grids and bricks added meanwhile move the entries after it)
        bkg.InsertAt(header.Brk, new byte[4]);
        header.Brk += 1;
        var made = new StellaClubBricks(bkg, header, cube, entries[0].Sound, number);
        var entry = new List<byte> { (byte)info.Value.Dx, (byte)info.Value.Dy, (byte)info.Value.Dz };
        foreach (var e in entries) { entry.Add((byte)e.Shape); entry.Add((byte)e.Sound); entry.Add((byte)((e.Brick + 1) & 255)); entry.Add((byte)((e.Brick + 1) >> 8)); }
        made.Tile = made.Append(entry.ToArray());
        return made;
    }

    // The library into the file (after the last block is painted), the header's largest library kept
    public void Store()
    {
        bkg.SetStored(header.Bll + Library, library);
        if (header.MaxBll < (uint)library.Length) header.MaxBll = (uint)library.Length;
    }

    private int Blocks => library.Length < 4 ? 0 : (int)(BinaryPrimitives.ReadUInt32LittleEndian(library) / 4);
    private int Append(byte[] entry)
    {
        var count = Blocks;
        if (count >= 255) throw new InvalidDataException("Stella Entities' own bricks: the library is full (255 blocks)");
        var body = library.AsSpan(count * 4).ToArray();
        var result = new byte[(count + 1) * 4 + body.Length + entry.Length];
        for (var i = 0; i < count; i++) BinaryPrimitives.WriteUInt32LittleEndian(result.AsSpan(i * 4), BinaryPrimitives.ReadUInt32LittleEndian(library.AsSpan(i * 4)) + 4);
        BinaryPrimitives.WriteUInt32LittleEndian(result.AsSpan(count * 4), (uint)((count + 1) * 4 + body.Length));
        body.CopyTo(result, (count + 1) * 4);
        entry.CopyTo(result, (count + 1) * 4 + body.Length);
        library = result;
        return count + 1;
    }

    // A painted block (one cube), made once for its key. `covered`: a brick stands on it -- the one row of its top that shows under that
    // brick's foot (along its south and east edges) is its sides' own top row, so a wall's face runs unbroken from layer to layer
    public int Painted(string key, Func<ArcadeCarpet.BrickFace, float, float, byte> paint, bool covered = false)
    {
        if (painted.TryGetValue(key, out var have)) return have;
        // (PaintBrick gives the south face's last column of pixels to the east face, `along` 48 or more: it is the south face's here -- a
        // wall running east-west, each brick's east face against the next, showed a line of that hidden face's colour down every joint)
        byte colour(ArcadeCarpet.BrickFace face, float a, float b)
        {
            if (face == ArcadeCarpet.BrickFace.East && a > 47.6f) return paint(South, 47.5f, b);
            if (covered && face == Top && Math.Max(a, b) > 46.4f) return b >= a ? paint(South, a, 0) : paint(ArcadeCarpet.BrickFace.East, b, 0);
            return paint(face, a, b);
        }
        if (header.MaxBrk + 1 > MapBricks.RaceEngineMaxBricks) throw new InvalidDataException($"LBA_BKG.HQR has {MapBricks.RaceEngineMaxBricks} bricks already: the engine holds no more.");
        bkg.InsertAt(header.Brk + header.MaxBrk, Citadel.CitadelMuseum.EncodeBrick(ArcadeCarpet.PaintBrick(cube, colour)));
        header.MaxBrk += 1;
        var brick = header.MaxBrk - 1;
        return painted[key] = Append(new byte[] { 1, 1, 1, 1, (byte)sound, (byte)((brick + 1) & 255), (byte)((brick + 1) >> 8) });
    }

    // ---- the cells' blocks
    // a wall's brick at `layer` over the floor (0 the skirting's) of a wall `layers` high, in cell (x, z): its east face and its south face
    // each towards the room (`eastIn`, `southIn`: floor before it) or out of it
    public int Wall(int layer, int x, int z, bool eastIn, bool southIn, int layers = WallLayers)
    {
        int px = x & 1, pz = z & 1;
        // (the night's bricks: one of four scatters of stars, by the cell and its layer; the rest by their place in two cells)
        var night = layer * LayerRows >= NightFrom && (layer + 1) * LayerRows <= NightTo(layers);
        var variant = night ? (int)(Hash(x * 31 + layer * 7, z * 17 + layer) % 4) : 0;
        var top = layer == layers - 1;
        // (the wainscot's blocks and boards are two cells long: its bricks by the cell's place in two; the frieze's and the cornice's not)
        var paired = (layer + 1) * LayerRows <= NightFrom + LayerRows && !night;
        if (!paired) px = pz = 0;
        var key = night ? $"n{variant}{(eastIn ? 1 : 0)}{(southIn ? 1 : 0)}" : $"w{layer}of{layers}{(eastIn ? 1 : 0)}{(southIn ? 1 : 0)}{(southIn ? px : 0)}{(eastIn ? pz : 0)}";
        return Painted(key, (face, a, d) =>
        {
            if (face == Top) return top ? Coping(a, d, eastIn, southIn) : C(1, 3);
            var inside = face == South ? southIn : eastIn;
            var row = layer * LayerRows + LayerRows - 1 - Math.Clamp((int)d, 0, LayerRows - 1);
            if (!inside) return CutStone(a, row, face == South ? 0 : -1);
            var along = a + (face == South ? px : pz) * 48;
            // (the night the same on both faces, as the hall's round wall; the rest a step darker on the east face)
            var colour = Decor(row, along, variant, layers);
            return row >= NightFrom && row < NightTo(layers) ? colour : Step(colour, face == South ? 0 : -1);
        }, covered: !top);
    }

    // a carpet's brick, the floor's: its edges (north, south, west, east) where the carpet stops
    public int Carpet(int x, int z, bool n, bool s, bool w, bool e)
    {
        // (the pattern comes round every half cell: one brick for every cell with the same edges)
        return Painted($"c{(n ? 1 : 0)}{(s ? 1 : 0)}{(w ? 1 : 0)}{(e ? 1 : 0)}", (face, a, b) =>
            face == Top ? CarpetTop(a, b, n, s, w, e) : C(3, 2));
    }

    // a rim's brick: `level` 0 its top layer, 1 the one under it; the sides the floor is on (its brass nosing's)
    public int Rim(int level, int x, int z, bool floorN, bool floorS, bool floorW, bool floorE)
    {
        int px = x & 1, pz = z & 1;
        return Painted($"r{level}{(floorN ? 1 : 0)}{(floorS ? 1 : 0)}{(floorW ? 1 : 0)}{(floorE ? 1 : 0)}{px}{pz}", (face, a, b) =>
        {
            if (face == Top)
            {
                if (level > 0) return C(3, 3);
                // (the nosing: three rows of brass along each side the floor is on; the far edges lit, the stone mottled)
                var edge = 99f;
                if (floorN) edge = Math.Min(edge, b); if (floorS) edge = Math.Min(edge, 48 - b);
                if (floorW) edge = Math.Min(edge, a); if (floorE) edge = Math.Min(edge, 48 - a);
                if (edge < 1.2f) return C(6, 8);
                if (edge < 2.6f) return C(6, 12);
                if (edge < 4f) return C(6, 9);
                if (edge < 5f) return C(3, 2);
                if ((!floorS && b > 46) || (!floorE && a > 46)) return C(3, 8);
                return Hash((int)(a / 3), (int)(b / 3)) % 4 == 0 ? C(3, 5) : C(3, 6);
            }
            var lit = face == South ? 0 : -1;
            var along = a + (face == South ? px : pz) * 48;
            if (level == 0)
            {
                if (b < 1) return Step(C(3, 8), lit);
                if (b < 2) return Step(C(3, 6), lit);
                if (b >= 14) return Step(C(3, 1), lit);
                if (along % 96 < 1) return Step(C(3, 1), lit);
                if (along % 96 < 2) return Step(C(3, 5), lit);
                return Step(Hash((int)(along / 96), (int)b / 4) % 5 == 0 ? C(3, 3) : C(3, 4), lit);
            }
            if (b >= 12) return Step(C(3, 1), lit);
            if ((along + 48) % 96 < 1) return Step(C(3, 1), lit);
            return Step(C(3, 3), lit);
        }, covered: level > 0);
    }

    // ---- the paintings
    private static byte C(int ramp, int step) => (byte)(ramp * 16 + step);
    // a colour moved by whole steps along its ramp, kept on it (1-15: step 0 is the ramp's black)
    private static byte Step(int colour, int steps) => (byte)(colour / 16 * 16 + Math.Clamp(colour % 16 + steps, 1, 15));
    private static uint Hash(int a, int b)
    {
        unchecked
        {
            var h = (uint)(a * 374761393 + b * 668265263);
            h = (h ^ (h >> 13)) * 1274126177;
            return h ^ (h >> 16);
        }
    }

    // the wall's rows from the floor up: the skirting to SkirtTop, the ashlar to StoneTop (four courses, CourseRows each), the brass bead,
    // the chair rail to NightFrom, the night to the frieze (a layer under the cornice's), the cornice the top layer
    private const int SkirtTop = 9, CourseRows = 13, StoneTop = 62, BeadTop = 65, NightFrom = 73;
    private static int NightTo(int layers) => (layers - 2) * LayerRows;

    private static byte Decor(int row, float along, int variant, int layers)
    {
        if (row < SkirtTop)
        {
            // the skirting: dark wood, its top edge lit, a board's joint every two cells
            if (row == SkirtTop - 1) return C(1, 8);
            if (row == SkirtTop - 2) return C(1, 6);
            if (along % 96 < 1) return C(1, 2);
            return Hash((int)(along / 6), row / 2) % 6 == 0 ? C(1, 3) : C(1, 4);
        }
        if (row <= StoneTop)
        {
            // the ashlar: courses CourseRows high, a block two cells long, each course's joints a cell along from the one under it; a
            // block's top edge and left edge lit, its foot and its joint dark, each block a tone of its own
            if (row == SkirtTop) return C(3, 1);
            var c = (row - SkirtTop - 1) / CourseRows;
            var r = (row - SkirtTop - 1) % CourseRows;
            var at = (along + (c & 1) * 48) % 96;
            if (r == 0 || at < 2) return C(3, 1);
            if (r == CourseRows - 1) return C(3, 6);
            if (at < 4) return C(3, 6);
            var block = (int)((along + (c & 1) * 48) / 96) + (c & 1);
            var tone = (int)(Hash(block * 3 + c * 5, c) % 3);
            // (a little wear: a darker fleck here and there)
            var fleck = Hash((int)(along / 2) + c * 11, r * 7 + block) % 23 == 0 ? -1 : 0;
            return C(3, 3 + tone + fleck);
        }
        if (row <= BeadTop) return row == StoneTop + 1 ? C(6, 7) : row == StoneTop + 2 ? C(6, 12) : C(6, 9);
        if (row < NightFrom)
        {
            // the chair rail: polished wood, a rounded nose -- lit along its upper half, dark under it
            return (row - BeadTop) switch { 1 => C(1, 3), 2 => C(1, 5), 3 => C(1, 7), 4 => C(1, 10), 5 => C(1, 11), 6 => C(1, 8), _ => C(1, 5) };
        }
        var nightTo = NightTo(layers);
        if (row < nightTo)
        {
            // the night: deep blue, a star here and there -- white or pale gold, now and then one of five dots
            var h = Hash((int)along * 3 + variant * 131, row * 5 + variant * 17);
            if (h % 331 == 0) return 15;
            if (h % 517 == 1) return C(6, 15);
            if (variant % 2 == 1)
            {
                // (the bigger star: a plus of five, in the brick's own layer)
                int dx = (int)along % 48 - (9 + variant * 9), dy = row % LayerRows - 7;
                if (dx == 0 && dy == 0) return 15;
                if ((Math.Abs(dx) == 1 && dy == 0) || (dx == 0 && Math.Abs(dy) == 1)) return C(12, 9);
            }
            return C(12, 0);
        }
        var f = row - nightTo;
        if (f < LayerRows)
        {
            // the frieze: gilt fillets, crimson velvet between, a gold lozenge every half cell
            if (f == 0 || f == LayerRows - 1) return C(6, 7);
            if (f == 1 || f == LayerRows - 2) return C(6, 11);
            if (f == 2 || f == LayerRows - 3) return C(4, 1);
            float da = along % 24 - 12, dr = f - 7;
            var lozenge = Math.Abs(da) * 0.75f + Math.Abs(dr);
            if (lozenge < 2.6f) return C(6, 12);
            if (lozenge < 3.6f) return C(6, 8);
            return Hash((int)along, f) % 7 == 0 ? C(4, 4) : C(4, 3);
        }
        // the cornice: a cove in shade under a moulded wood crown, a brass bead near its top
        var k = f - LayerRows;
        return k switch
        {
            < 3 => C(1, 3), < 6 => C(1, 5), 6 => C(1, 9), < 11 => C(1, 6), 11 => C(1, 9), 12 => C(6, 8), 13 => C(6, 12), _ => C(1, 8),
        };
    }

    // a face out of the room: dark stone, rough, a course's joint each layer
    private static byte CutStone(float along, int row, int lit)
    {
        if (row % LayerRows == 0) return C(3, 1);
        var h = Hash((int)(along / 2) + row * 3, row + (int)along);
        return Step(h % 9 == 0 ? C(3, 3) : h % 5 == 0 ? C(3, 1) : C(3, 2), lit);
    }

    // the wall's top: a wood coping, its edges towards the room lit, its far edges in shade
    private static byte Coping(float u, float v, bool eastIn, bool southIn)
    {
        if ((southIn && v > 45) || (eastIn && u > 45)) return C(1, 9);
        if ((southIn && v > 42) || (eastIn && u > 42)) return C(1, 7);
        if (v < 2 || u < 2) return C(1, 3);
        return Hash((int)(u / 5), (int)(v / 5)) % 5 == 0 ? C(1, 4) : C(1, 5);
    }

    // the carpet: crimson pile, a gold lozenge every half cell (staggered row to row), and where it stops a border -- its bound edge, a
    // gold band, a dark line
    private static byte CarpetTop(float u, float v, bool n, bool s, bool w, bool e)
    {
        var edge = 99f;
        if (n) edge = Math.Min(edge, v); if (s) edge = Math.Min(edge, 48 - v);
        if (w) edge = Math.Min(edge, u); if (e) edge = Math.Min(edge, 48 - u);
        if (edge < 1.2f) return C(4, 2);
        if (edge < 2.2f) return C(6, 8);
        if (edge < 4.2f) return Hash((int)u, (int)v) % 3 == 0 ? C(6, 12) : C(6, 10);
        if (edge < 5.2f) return C(6, 7);
        if (edge < 6.4f) return C(4, 1);
        float tu = u, tv = v;
        var rowOf = (int)MathF.Floor((tv + 6) / 12);
        float a = (tu + (rowOf & 1) * 12 + 12) % 24 - 12, b = (tv + 6) % 12 - 6;
        var lozenge = Math.Abs(a) + Math.Abs(b) * 1.4f;
        if (edge > 9 && lozenge < 2.2f) return C(6, 11);
        if (edge > 9 && lozenge < 3.4f) return C(4, 7);
        var pile = Hash((int)tu, (int)tv);
        return pile % 6 == 0 ? C(4, 5) : pile % 11 == 0 ? C(4, 3) : C(4, 4);
    }
}

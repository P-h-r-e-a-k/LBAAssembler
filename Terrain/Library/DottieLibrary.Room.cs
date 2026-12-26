using System.IO;
using LBAAssembler.Assets;
using LBAAssembler.Grids;
using LBAAssembler.Lba1;

namespace LBAAssembler.Terrain.Library;

// The reading room in bricks: the School's own. Its block library (1997's, the hall's and the training room's) copied, the room laid
// from it as the retail hall is laid (scene 27's grid): framed stone slabs, the star's by the doorway as before the hall's great door; rough
// stone walls ten layers high under a coping, the north one with the hall's green leaded windows and a scroll, the west one with its star
// window and a bench under it; the open sides a low coping, two squat pillars with the training room's iron crowns at the doorway; a plank
// table with a candle, an iron candle stand. What the School's library hasn't -- the bookcases, the books on the table -- is modelled,
// lit and drawn into bricks of the same kind (BrickBake, DottieLibrary.Cases), and the floor, the walls and the table take its shadows.
internal static partial class DottieLibrary
{
    // the School's blocks (LBA_BKG.HQR, the hall's block library)
    private const int WallA = 1, WallB = 2, Slab = 92, SlabWorn = 112, SlabStar = 6, Pier = 57, PierDark = 56, CopingX = 16, CopingZ = 17, WallCopingX = 18,
        WallCopingZ = 19, Stud = 149, Crown = 99, GreenWindow = 173, StarWindow = 98, Bench = 101, PlankTable = 94, CandleStand = 95, Candle = 123, Scroll = 97;
    // (a wall's ten layers, the piece of its block in each, as the hall's columns go)
    private static readonly int[] LayersA = { 3, 4, 1, 2, 3, 4, 5, 6, 3, 4 }, LayersB = { 4, 5, 6, 1, 2, 3, 4, 5, 6, 3 };

    // ---- where things stand (cells): the bookcases (two cells wide, one deep), the windows, the table
    private static readonly int[] CasesNorth = { 5, 9 }, CasesWest = { 7, 12 }, WindowsNorth = { 7, 11 };
    private const int ScrollX = 13, StarZ = 9, TableX = 8, TableZ = 10, TableWide = 4, TableDeep = 2, TableLayers = 3, CaseLayers = 8;
    private const int TableTopLayer = FloorLayer + TableLayers;

    // The room laid: its grid, and `library` (the hall's) with its own blocks added
    private static (byte[] Grid, string Note) LayRoom(byte[] was, byte[] raw, byte[] shape, ref byte[] library, Func<int, byte[]?> brick, Func<byte[], int> addBrick, byte[] palette)
    {
        int At(int x, int y, int z) => ((z * Size + x) * Height + y) * 2;
        var room = new byte[was.Length];
        void Cell(int x, int y, int z, int block, int pos) { room[At(x, y, z)] = (byte)block; room[At(x, y, z) + 1] = (byte)pos; }
        var school = library;
        void Put(int block, int x, int y, int z)
        {
            if (GridPaint.PlaceCells(school, block, x, y, z) is not { } cells) throw new InvalidDataException($"the School's block {block} isn't there");
            foreach (var c in cells) Cell(c.X, c.Y, c.Z, c.Block, c.Pos);
        }
        // (nothing to see, nobody through)
        void Solid(int x, int y, int z) { room[At(x, y, z)] = 0; room[At(x, y, z) + 1] = 1; }

        // ---- the floor: slabs three cells square, the worn ones in a chequer, the star's in at the doorway
        for (var z = RoomZ0; z <= RoomZ1; z++)
            for (var x = RoomX0; x <= RoomX1; x++) Solid(x, 0, z);
        for (var z = RoomZ0; z < RoomZ1; z += 3)
            for (var x = RoomX0; x < RoomX1; x += 3)
                Put(x + 3 > RoomX1 && z == DoorZ0 ? SlabStar : ((x - RoomX0 + z - RoomZ0) / 3 & 1) == 0 ? Slab : SlabWorn, x, FloorLayer, z);

        // ---- the back walls, north and west
        void Wall(int x, int z, int turn, bool north)
        {
            for (var y = 0; y <= FloorLayer; y++) Solid(x, y, z);
            var a = turn % 3 == 0;
            for (var y = 0; y < 10; y++) Cell(x, FloorLayer + 1 + y, z, a ? WallA : WallB, (a ? LayersA : LayersB)[y]);
            Cell(x, TopLayer, z, x == RoomX0 - 1 && z == RoomZ0 - 1 ? Stud : north ? WallCopingX : WallCopingZ, x == RoomX0 - 1 && z == RoomZ0 - 1 ? 0 : north ? turn + 1 & 1 : turn & 1);
        }
        for (var x = RoomX0 - 1; x <= RoomX1 + 1; x++) Wall(x, RoomZ0 - 1, x, true);
        for (var z = RoomZ0; z <= RoomZ1 + 1; z++) Wall(RoomX0 - 1, z, z, false);
        foreach (var x in WindowsNorth) Put(GreenWindow, x, FloorLayer + 1, RoomZ0 - 1);
        Put(Scroll, ScrollX, FloorLayer + 3, RoomZ0 - 1);
        Put(StarWindow, RoomX0 - 1, FloorLayer + 3, StarZ);

        // ---- the open sides, south and east: a coping a layer over the floor on dark stone, nobody over it; the doorway in the east one,
        // its pillars
        void Rim(int x, int z, bool south, bool door)
        {
            for (var y = 0; y < 2; y++) Cell(x, y, z, south ? Pier : PierDark, y);
            if (door) { Cell(x, FloorLayer, z, CopingZ, z & 1); return; }
            if (south && x > RoomX1) Cell(x, RimTop, z, Stud, 0);
            else Cell(x, RimTop, z, south ? CopingX : CopingZ, (south ? x : z) & 1);
            for (var y = RimTop + 1; y <= TopLayer; y++) Solid(x, y, z);
        }
        for (var x = RoomX0; x <= RoomX1 + 1; x++) Rim(x, RoomZ1 + 1, true, false);
        for (var z = RoomZ0; z <= RoomZ1; z++) Rim(RoomX1 + 1, z, false, z >= DoorZ0 && z <= DoorZ1);
        foreach (var z in new[] { DoorZ0 - 1, DoorZ1 + 1 })
        {
            for (var y = 0; y < 2; y++) Cell(RoomX1 + 1, RimTop + y, z, Pier, y);
            Cell(RoomX1 + 1, RimTop + 2, z, Stud, 0);
            Cell(RoomX1 + 1, RimTop + 3, z, Crown, 0);
        }

        // ---- the School's furniture
        Put(Bench, RoomX0, FloorLayer + 1, StarZ);
        Put(CandleStand, RoomX0, FloorLayer + 1, RoomZ1);
        Put(PlankTable, TableX, FloorLayer + 1, TableZ);
        Put(Candle, TableX, TableTopLayer + 1, TableZ + 1);

        // ---- the room's own: modelled, lit, drawn into bricks
        GphImage? Picture(int number) => number >= 0 && brick(number) is { Length: >= 4 } bytes ? GphImage.Decode(bytes) : null;
        var entries = Enumerable.Range(1, GridPaint.BlockCount(school)).SelectMany(b => GridPaint.Entries(school, b)).Select(e => e.Brick).Distinct().ToArray();
        var colours = new BrickBake.Colours(palette, entries.Select(Picture).OfType<GphImage>());
        var topOf = GridPaint.Entries(school, PlankTable).ToDictionary(e => e.Pos, e => e.Brick);
        var grain = new BrickBake.Grain((i, k) => Picture(topOf[i + TableWide * (TableLayers - 1 + TableLayers * k)]), TableWide, TableDeep, 6, colours);
        var bake = new BrickBake(colours, new System.Numerics.Vector3(WestFace, FloorY, NorthFace));
        Furnish(bake, grain);
        bake.Ready();

        var own = library;
        int blocks = 0, baked = 0, shaded = 0;
        // a block over the cells (x0, y0, z0) to (x1, y1, z1), each cell's brick `of` it (null: the cell as it is)
        void Block(int x0, int y0, int z0, int x1, int y1, int z1, Func<int, int, int, (byte[] Picture, int Sound)?> of, bool solid)
        {
            int dx = x1 - x0 + 1, dy = y1 - y0 + 1, dz = z1 - z0 + 1, number = LibraryCount(own) + 1;
            if (number > 255 || dx * dy * dz > 256) throw new InvalidDataException("the reading room's library is full");
            var entry = new byte[3 + dx * dy * dz * 4];
            (entry[0], entry[1], entry[2]) = ((byte)dx, (byte)dy, (byte)dz);
            for (int k = 0, p = 0; k < dz; k++)
                for (var j = 0; j < dy; j++)
                    for (var i = 0; i < dx; i++, p++)
                    {
                        entry[3 + p * 4] = 1;
                        if (of(x0 + i, y0 + j, z0 + k) is not { } cell)
                        {
                            if (solid) Cell(x0 + i, y0 + j, z0 + k, number, p);
                            continue;
                        }
                        var n = addBrick(cell.Picture) + 1;
                        (entry[4 + p * 4], entry[5 + p * 4], entry[6 + p * 4]) = ((byte)cell.Sound, (byte)n, (byte)(n >> 8));
                        Cell(x0 + i, y0 + j, z0 + k, number, p);
                    }
            own = AppendEntry(own, entry);
            blocks++;
        }
        void Baked(int x0, int y0, int z0, int x1, int y1, int z1, bool solid)
        {
            var bricks = bake.Bricks(x0, y0, z0, x1, y1, z1);
            baked += bricks.Count;
            Block(x0, y0, z0, x1, y1, z1, (x, y, z) => bricks.TryGetValue((x, y, z), out var image) ? (Citadel.CitadelMuseum.EncodeBrick(image), 0) : null, solid);
        }
        // (the shadows first: they are cast on the School's bricks)
        void Shaded(int x0, int y0, int z0, int x1, int y1, int z1) => Block(x0, y0, z0, x1, y1, z1, (x, y, z) =>
        {
            var block = room[At(x, y, z)];
            if (block == 0) return null;
            var e = GridPaint.Entries(school, block).ElementAtOrDefault(room[At(x, y, z) + 1]);
            if (Picture(e.Brick) is not { } image || bake.Shade(image, x, y, z) is not { } dark) return null;
            shaded++;
            return (Citadel.CitadelMuseum.EncodeBrick(dark), e.Sound);
        }, false);
        Shaded(RoomX0, FloorLayer, RoomZ0, RoomX1, FloorLayer, RoomZ1);
        Shaded(RoomX0, FloorLayer + 1, RoomZ0 - 1, RoomX1, TopLayer - 1, RoomZ0 - 1);
        Shaded(RoomX0 - 1, FloorLayer + 1, RoomZ0, RoomX0 - 1, TopLayer - 1, RoomZ1);
        Shaded(TableX, TableTopLayer, TableZ, TableX + TableWide - 1, TableTopLayer, TableZ + TableDeep - 1);
        foreach (var x in CasesNorth) Baked(x, FloorLayer + 1, RoomZ0, x + 1, FloorLayer + CaseLayers, RoomZ0, true);
        foreach (var z in CasesWest) Baked(RoomX0, FloorLayer + 1, z, RoomX0, FloorLayer + CaseLayers, z + 1, true);
        Baked(TableX + 1, TableTopLayer + 1, TableZ, TableX + TableWide - 1, TableTopLayer + 1, TableZ + TableDeep - 1, false);
        library = own;

        var edits = new List<Lba1GridCell>();
        for (var z = 0; z < Size; z++)
            for (var x = 0; x < Size; x++)
                for (var y = 0; y < Height; y++)
                    if (room[At(x, y, z)] != was[At(x, y, z)] || room[At(x, y, z) + 1] != was[At(x, y, z) + 1] || room[At(x, y, z)] != 0)
                        edits.Add(new Lba1GridCell(x, y, z, room[At(x, y, z)], room[At(x, y, z) + 1]));
        // (the used-block bitmap emptied first: the training room's)
        var blank = (byte[])shape.Clone();
        Array.Clear(blank, blank.Length - 32, 32);
        var grid = Lba2GridBackend.FromLba1Shape(raw, Lba1GridEdit.SetCells(blank, edits));
        return (grid, $"Dottie's Reading Room: {edits.Count} cells of the School's blocks, {blocks} blocks of its own ({baked} bricks drawn, {shaded} of the School's in their shadow)");
    }
}

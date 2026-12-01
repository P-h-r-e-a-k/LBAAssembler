using System.Buffers.Binary;
using System.IO;
using LBAAssembler.Grids;
using LBAAssembler.Lba1;
using LBAAssembler.Maps;

namespace LBAAssembler.Terrain;

// The Casino with its middle made a boxing ring (the user, 2026-12-01: "The boxing ring is to be a repurpose of the large square area in
// the casino -- Twinsen enters the remodelled back room with the casino looking normal, then comes out and it's been turned into a boxing
// ring"; "make a second copy of the casino scene with the central square redressed as a boxing ring please"): scene Scene, a copy of the
// Casino (scene 135) as the story leaves it, on a grid of its own -- the Casino's, its middle changed. The square in the Casino's middle is
// a table half a storey high, Golum's ball game: a ball rolls out of the hole in its middle into one of the four gaps in its railing, by
// the four slot cabinets the bets are placed at; a scoreboard at its south-west corner. Here:
//   - the four gaps and the middle's hole filled (each a copy of the table's column beside it), the railing taken off -- the edge's
//     cells closed by the invisible wall the railing's top had over it, so nobody walks onto the ring's apron;
//   - the four slot cabinets and the scoreboard gone, the Casino's floor where they stood (each the floor's column beside it).
// The ring's props, the crowd and Bruno are the story's (RaceTrackStory.CasinoRing.cs: the ball game's actors out, Twinsen's bets at its
// cabinets with them), and so is the way in -- the Casino's doors lead here while the bout is paid for and not yet fought.
internal static class CasinoRing
{
    public const int Scene = 402, Casino = 135;
    private const int Size = 64, Height = 25;
    // the table: its cells, its top layer (y 768-1024: the ring's floor at 1024), the railing's layers over its edge
    public const int X0 = 19, X1 = 27, Z0 = 14, Z1 = 22, TopLayer = 3, Top = (TopLayer + 1) * 256;
    private const int RailLow = 4, RailHigh = 5, RailFirst = 107, RailLast = 114;
    // the table's middle (the ring's), the Casino's floor round it
    public const int MiddleX = (X0 + X1 + 1) * 256, MiddleZ = (Z0 + Z1 + 1) * 256, Floor = 512;
    // (each changed column, from the column it copies: the table's gaps and hole from the table beside them; the cabinets and the
    // scoreboard from the floor beside them; the scoreboard's corner of the table from the table's edge beside it)
    private static readonly (int X, int Z, int FromX, int FromZ)[] Copies =
    {
        (23, 14, 22, 14), (19, 18, 19, 17), (27, 18, 27, 17), (23, 22, 22, 22), (23, 18, 23, 19),
        (23, 13, 22, 13), (18, 18, 17, 18), (28, 18, 29, 18), (23, 23, 22, 23), (18, 22, 17, 22), (19, 23, 20, 23),
        (19, 22, 19, 21),
    };
    // (the game's: a slot cabinet north of the table, the railing's north-west corner)
    private const int NorthCabinet = 105, CornerRail = 109;

    // The scene and its grid, after the Casino's story (its scene as the story saves it); the build's log
    public static (List<string> Log, bool Made) Install(string gameDirectory)
    {
        var log = new List<string>();
        var scenePath = Path.Combine(gameDirectory, "SCENE.HQR");
        var bkgPath = Path.Combine(gameDirectory, "LBA_BKG.HQR");
        var scenes = HqrFile.Parse(File.ReadAllBytes(scenePath));
        if (Casino + 1 >= scenes.Count || scenes.IsEmpty(Casino + 1)) { log.Add($"The Casino's ring left out: no Casino (scene {Casino})"); return (log, false); }
        if (Scene + 1 < scenes.Count && !scenes.IsEmpty(Scene + 1)) { log.Add($"The Casino's ring left out: scene {Scene} is already another part of the build's"); return (log, false); }
        var bkg = HqrFile.Parse(File.ReadAllBytes(bkgPath));
        var header = new MapBricks.BkgHeader(bkg.Read(0));
        var table = bkg.Read(header.Brk + header.MaxBrk);
        var type = table[Casino * 2];
        var raw = bkg.Read(header.Gri + table[Casino * 2 + 1]);
        var shape = Lba2GridBackend.ToLba1Shape(raw);
        var cells = Lba1GridCodec.Decode(shape);
        int At(int x, int y, int z) => ((z * Size + x) * Height + y) * 2;
        if (cells[At(23, 2, 13)] != NorthCabinet || cells[At(X0, RailLow, Z0)] != CornerRail)
        { log.Add("The Casino's ring left out: the Casino's grid isn't the game's (its slot cabinet or its railing moved)"); return (log, false); }

        var ring = (byte[])cells.Clone();
        foreach (var (x, z, fx, fz) in Copies)
            for (var y = 0; y < Height; y++) { ring[At(x, y, z)] = cells[At(fx, y, fz)]; ring[At(x, y, z) + 1] = cells[At(fx, y, fz) + 1]; }
        // the railing off, the edge closed: its two layers the invisible wall over them
        for (var x = X0; x <= X1; x++)
            for (var z = Z0; z <= Z1; z++)
            {
                if (x != X0 && x != X1 && z != Z0 && z != Z1) continue;
                for (var y = RailLow; y <= RailHigh; y++) { ring[At(x, y, z)] = 0; ring[At(x, y, z) + 1] = 1; }
            }
        var edits = new List<Lba1GridCell>();
        for (var z = 0; z < Size; z++)
            for (var x = 0; x < Size; x++)
                for (var y = 0; y < Height; y++)
                    if (ring[At(x, y, z)] != cells[At(x, y, z)] || ring[At(x, y, z) + 1] != cells[At(x, y, z) + 1])
                        edits.Add(new Lba1GridCell(x, y, z, ring[At(x, y, z)], ring[At(x, y, z) + 1]));
        var grid = Lba2GridBackend.FromLba1Shape(raw, Lba1GridEdit.SetCells(shape, edits));
        grid[0] = raw[0];
        var gridNumber = header.Grm - header.Gri;
        if (gridNumber > 255) { log.Add("The Casino's ring left out: LBA_BKG.HQR has 256 grids already"); return (log, false); }
        bkg.InsertAt(header.Grm, grid);
        header.Grm += 1; header.Bll += 1; header.Brk += 1;
        if (header.MaxGri < (uint)grid.Length) header.MaxGri = (uint)grid.Length;
        table = bkg.Read(header.Brk + header.MaxBrk);
        if (table.Length < (Scene + 1) * 2) Array.Resize(ref table, (Scene + 1) * 2);
        table[Scene * 2] = type; table[Scene * 2 + 1] = (byte)gridNumber;
        bkg.SetStored(header.Brk + header.MaxBrk, table);
        bkg.SetStored(0, header.Bytes);

        // the scene: the Casino's record as it is (its people, its doors, its scripts -- the story's changes to the ring's are the story's)
        var record = scenes.Read(Casino + 1);
        while (scenes.Count <= Scene + 1) scenes.Slots.Add(new HqrFile.Slot());
        scenes.SetStored(Scene + 1, record);
        if (record.Length > BinaryPrimitives.ReadInt32LittleEndian(scenes.Read(0)))
        { var size = new byte[4]; BinaryPrimitives.WriteInt32LittleEndian(size, record.Length); scenes.SetStored(0, size); }
        new FileTransaction().Write(bkgPath, bkg.ToBytes()).Write(scenePath, scenes.ToBytes()).Commit();
        log.Add($"the Casino's ring: scene {Scene}, the Casino (scene {Casino}) with its ball game's table made a ring (grid {gridNumber}: {edits.Count} cells -- " +
                "its gaps and hole filled, its railing off, its slot cabinets and scoreboard gone)");
        return (log, true);
    }
}

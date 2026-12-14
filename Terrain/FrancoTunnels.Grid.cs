using System.Buffers.Binary;
using System.IO;
using LBAAssembler.Grids;
using LBAAssembler.Lba1;
using LBAAssembler.Maps;

namespace LBAAssembler.Terrain;

// The tunnels' grid (FrancoTunnels): each tunnel cut into the rock rather than laid along a chasm's ledge (the user, 2026-12-08: "We need to
// improve the existing tunnes on the island of the franco's also to make them more tunnel like" -- the first ones, 2026-11-16, were the
// Wannies' mine's walkways copied, its cliffs falling away into the dark under them and a fence along their edges: bridges, not tunnels).
//   - the far side (west of a north-south tunnel, north of an east-west one): the mine's tall rock wall, its columns copied cell by cell
//     (its lamps with them), its ledge along a north-south tunnel's;
//   - the floor: the mine's beaten earth, a layer thick -- nothing under it, no cliff;
//   - the near side (east, south: towards the camera): a low ridge of the Mosquibees' rock (the passages of scenes 149 and 176: the same
//     dark rock, its blocks copied into a library of the tunnels' own), solid but unseen above it, so nobody climbs out;
//   - the ends: a north or west end the far wall turned across, a south or east one the low ridge; the doors at the ends their own
//     dressing (FrancoTunnels.Props);
//   - where tunnels meet, floor;
//   - under each lift's plate (FrancoTunnels), the floor's cells invisible and solid: the plate flush in the floor.
internal static partial class FrancoTunnels
{
    // the near side's ridge (the Mosquibees' library, 12: its rock drapes) -- along z (a north-south tunnel's east side) and along x
    private const int MosquibeeLibraryScene = 176;
    private const int RidgeAlongZ = 171, RidgeAlongX = 166, RidgeAlongX2 = 178;
    // the mine's own blocks: its floor's tile (4 by 4), the rock lip along a walkway's edge (along z, along x), an unseen solid cell
    private const int FloorBlock = 12, LipAlongZ = 89, LipAlongX = 88, Unseen = 205;
    // (a rock pillar, 1 by 8 by 1: the mine's own at the end of a run of wall -- the walls' blocks have no face of their own at their ends)
    private const int Pillar = 3;
    // (the solid cells above the walls and ridges go up to this layer: no jumping out)
    private const int SolidTop = Height - 1;

    private enum Part { Floor, Wall, Ledge, Near }

    // The tunnels' grid: the mine's (scene 118's) grid's format and library, the library copied (the tunnels' own, the Mosquibees' rock
    // added) -- the grid's bytes, its library's number and a line for the log; null with the reason when there's no room
    private static (byte[] Grid, int Library, byte Type, string Log)? BuildGrid(HqrFile bkg, MapBricks.BkgHeader header, List<string> log)
    {
        var table = bkg.Read(header.Brk + header.MaxBrk);
        if (table.Length < (Mine + 1) * 2) { log.Add("The Francos' tunnels left out: no Wannies' mine (scene 118)"); return null; }
        var type = table[Mine * 2];
        var raw = bkg.Read(header.Gri + table[Mine * 2 + 1]);
        var shape = Lba2GridBackend.ToLba1Shape(raw);
        var mine = Lba1GridCodec.Decode(shape);
        int At(int x, int y, int z) => ((z * Size + x) * Height + y) * 2;
        int Mod(int a, int m) => ((a % m) + m) % m;

        // ---- the library: the mine's, the Mosquibees' rock ridges after it
        var libraryNumber = header.Brk - header.Bll;
        if (libraryNumber > 255) { log.Add("The Francos' tunnels left out: LBA_BKG.HQR has 256 block libraries already"); return null; }
        var library = bkg.Read(header.Bll + raw[0]);
        var mosquibeeGrid = table.Length >= (MosquibeeLibraryScene + 1) * 2 ? bkg.Read(header.Gri + table[MosquibeeLibraryScene * 2 + 1]) : null;
        var mosquibees = mosquibeeGrid is { Length: > 0 } ? bkg.Read(header.Bll + mosquibeeGrid[0]) : null;
        var copied = new Dictionary<int, int>();
        int Copy(int block)
        {
            if (copied.TryGetValue(block, out var have)) return have;
            if (mosquibees is null || GridPaint.Info(mosquibees, block) is not { } info) return copied[block] = -1;
            var entries = GridPaint.Entries(mosquibees, block).ToList();
            library = GridPaint.AppendBlock(library, info.Dx, info.Dy, info.Dz, entries[0].Brick, entries[0].Shape, entries[0].Sound);
            var number = GridPaint.BlockCount(library);
            foreach (var e in entries) library = GridPaint.SetEntry(library, number, e.Pos, e.Brick, e.Shape, e.Sound);
            return copied[block] = number;
        }
        int ridgeZ = Copy(RidgeAlongZ), ridgeX = Copy(RidgeAlongX), ridgeX2 = Copy(RidgeAlongX2);
        if (ridgeZ < 0 || ridgeX < 0) { log.Add("The Francos' tunnels left out: no Mosquibees' rock (scene 176's library)"); return null; }
        var ridgeZInfo = GridPaint.Info(library, ridgeZ)!.Value;
        var ridgeXInfo = GridPaint.Info(library, ridgeX)!.Value;

        // a column of the mine's, its layers moved by `shift`, only from the floor's layer up (nothing hangs under the tunnels): (layer, block,
        // place) of every cell with something (an empty cell with collision too)
        List<(int Y, int Block, int Pos)> Column(int x, int z, int shift)
        {
            var list = new List<(int, int, int)>();
            for (var y = 0; y < Height; y++)
            {
                var at = At(x, y, z);
                if (mine[at] == 0 && mine[at + 1] == 0) continue;
                if (y + shift >= FloorLayer && y + shift < Height) list.Add((y + shift, mine[at], mine[at + 1]));
            }
            return list;
        }
        var ns = FloorLayer - NsFloor;
        List<(int, int, int)> NsColumn(int d, int z) => Column(NsX + d, NsZ + Mod(z, NsRepeat), ns);
        List<(int, int, int)> EwColumn(int x, int d) => Column(EwX + Mod(x, EwRepeat), EwZ + d, FloorLayer - EwFloor);
        List<(int, int, int)> Tile(int x, int z) => new() { (FloorLayer, FloorBlock, Mod(x + 1, 4) + 4 * Mod(z, 4)) };
        // the near side's ridge: along z (a north-south tunnel's east side, an east end) or along x, from the floor's layer, solid over it
        List<(int, int, int)> Ridge(bool alongZ, int x, int z)
        {
            var list = new List<(int, int, int)>();
            var info = alongZ ? ridgeZInfo : ridgeXInfo;
            var block = alongZ ? ridgeZ : (ridgeX2 > 0 && Mod(x / 3, 2) == 1 ? ridgeX2 : ridgeX);
            var (i, k) = alongZ ? (0, Mod(z, info.Dz)) : (Mod(x, info.Dx), 0);
            for (var j = 0; j < info.Dy; j++) list.Add((FloorLayer + j, block, i + info.Dx * (j + info.Dy * k)));
            for (var y = FloorLayer + info.Dy; y <= SolidTop; y++) list.Add((y, Unseen, 0));
            return list;
        }

        // ---- each tunnel's cells, what they are; where they meet, the floor first, then a wall, a ledge, the near side
        var parts = new Dictionary<(int X, int Z), (Part Part, List<(int Y, int Block, int Pos)> Column)>();
        var ewWalls = new HashSet<(int X, int Z)>();
        void Set(int x, int z, Part part, List<(int, int, int)> column, bool ew = false)
        {
            if (parts.TryGetValue((x, z), out var have) && have.Part <= part) return;
            parts[(x, z)] = (part, column);
            if (ew) ewWalls.Add((x, z)); else ewWalls.Remove((x, z));
        }
        foreach (var t in Tunnels)
            for (var a = t.From; a <= t.To; a++)
            {
                var capFar = a == t.From && t.CapFrom;   // a north or a west end: the far wall across
                var capNear = a == t.To && t.CapTo;      // a south or an east end: the ridge across
                for (var d = 0; d < (t.AlongZ ? 7 : 5); d++)
                {
                    var (x, z) = t.AlongZ ? (t.Cross + d, a) : (a, t.Cross + d);
                    if (capFar) Set(x, z, Part.Wall, t.AlongZ ? EwColumn(x, 0) : NsColumn(0, z), t.AlongZ);
                    else if (capNear) Set(x, z, Part.Near, Ridge(!t.AlongZ, x, z));
                    else if (t.AlongZ)
                        switch (d)
                        {
                            case 0: Set(x, z, Part.Wall, NsColumn(0, z)); break;
                            case 1: Set(x, z, Part.Ledge, NsColumn(1, z)); break;
                            case 6: Set(x, z, Part.Near, Ridge(true, x, z)); break;
                            default: Set(x, z, Part.Floor, NsColumn(d, z)); break;
                        }
                    else
                        switch (d)
                        {
                            case 0: Set(x, z, Part.Wall, EwColumn(x, 0), true); break;
                            case 4: Set(x, z, Part.Near, Ridge(false, x, z)); break;
                            default: Set(x, z, Part.Floor, EwColumn(x, d)); break;
                        }
                }
            }
        // (the corners the tunnels' meeting leaves open: the far wall's)
        foreach (var (x, z) in WallCorners) Set(x, z, Part.Wall, EwColumn(x, 0), true);
        // (a floor where tunnels meet: the mine's own tile, whatever the tunnel there had on it)
        var floors = 0;
        foreach (var key in parts.Keys.ToList())
            if (parts[key].Part == Part.Floor)
            {
                floors++;
                var col = parts[key].Column;
                if (col.All(c => c.Y != FloorLayer || c.Item2 != FloorBlock)) parts[key] = (Part.Floor, Tile(key.X, key.Z));
            }
        // a far wall in front of another tunnel (the camera looks from the south-east, 30 degrees down: a wall nine layers tall hides the floor
        // a few cells north-west of it -- the refinery's upper stub's north wall hid Twinsen in the refinery's tunnel, the long tunnel's
        // the refinery tunnel's foot, the farm branch's west wall the long tunnel, the north hut's stub's the huts' tunnel): the low ridge
        // instead, so whoever walks behind it is seen over it
        var floorCells = parts.Where(p => p.Value.Part == Part.Floor).Select(p => p.Key).ToHashSet();
        bool HidesFloor(int x, int z)
        {
            for (var a = 1; a <= 7; a++)
                for (var b = 1; b <= 7; b++)
                    if (a + b <= 8 && Math.Abs(a - b) <= 2 && floorCells.Contains((x - a, z - b))) return true;
            return false;
        }
        var lowered = 0;
        foreach (var key in parts.Keys.ToList())
        {
            if (parts[key].Part != Part.Wall || !HidesFloor(key.X, key.Z)) continue;
            var alongX = ewWalls.Contains(key);
            parts[key] = (Part.Near, Ridge(!alongX, key.X, key.Z));
            ewWalls.Remove(key);
            lowered++;
        }
        // a run of wall's end that the camera sees (an east-west wall's east end, a north-south wall's south end, where no wall goes on): a
        // rock pillar, solid over it
        var pillars = 0;
        foreach (var key in parts.Keys.ToList())
        {
            if (parts[key].Part != Part.Wall) continue;
            var next = ewWalls.Contains(key) ? (key.X + 1, key.Z) : (key.X, key.Z + 1);
            if (parts.TryGetValue(next, out var n) && n.Part == Part.Wall) continue;
            var col = new List<(int, int, int)> { (FloorLayer, 0, 1) };
            for (var j = 0; j < 8; j++) col.Add((FloorLayer + 1 + j, Pillar, j));
            for (var y = FloorLayer + 9; y <= SolidTop; y++) col.Add((y, Unseen, 0));
            parts[key] = (Part.Wall, col);
            pillars++;
        }
        // the lifts' plates' cells (the two by two round each one's middle, a cells' corner): the floor's layer an invisible solid cell, so
        // the plate in it (FrancoTunnels: its top a hair over the floor's) is what is seen, flush with the floor, with nothing drawn over it
        // and nothing to fall into when it is up
        var liftCells = 0;
        foreach (var (lx, lz) in Lifts)
            for (var z = lz - 1; z <= lz; z++)
                for (var x = lx - 1; x <= lx; x++)
                    if (parts.TryGetValue((x, z), out var under) && under.Part == Part.Floor)
                    {
                        parts[(x, z)] = (Part.Floor, new List<(int, int, int)> { (FloorLayer, 0, 1) });
                        liftCells++;
                    }
        if (liftCells != Lifts.Length * 4) log.Add($"WARNING: the Francos' tunnels: {Lifts.Length * 4 - liftCells} of the lifts' cells aren't the tunnels' floor");
        // the farm's gate: its two cells of the ledge floor, open to the wall's face (the gate in them, FarmGate)
        foreach (var z in new[] { FarmGateRow, FarmGateRow + 1 })
            parts[(FarmCross + 1, z)] = (Part.Floor, Tile(FarmCross + 1, z));

        var edits = new List<Lba1GridCell>();
        for (var z = 0; z < Size; z++)
            for (var x = 0; x < Size; x++)
            {
                var stack = parts.TryGetValue((x, z), out var p) ? p.Column : null;
                for (var y = 0; y < Height; y++)
                {
                    var cell = stack?.FirstOrDefault(c => c.Y == y);
                    edits.Add(cell is { } k && (k.Block != 0 || k.Pos != 0) ? new Lba1GridCell(x, y, z, k.Block, k.Pos) : new Lba1GridCell(x, y, z, 0, 0));
                }
            }
        var grid = Lba2GridBackend.FromLba1Shape(raw, Lba1GridEdit.SetCells(shape, edits));
        grid[0] = (byte)libraryNumber;
        bkg.InsertAt(header.Brk, library);
        header.Brk += 1;
        if (header.MaxBll < (uint)library.Length) header.MaxBll = (uint)library.Length;
        return (grid, libraryNumber, type, $"library {libraryNumber} (the Wannies' mine's {raw[0]}, the Mosquibees' rock blocks {string.Join(", ", copied.Where(c => c.Value > 0).Select(c => $"{c.Key} as {c.Value}"))}), {floors} cells of floor, {lowered} cells of far wall low where they'd hide another tunnel, {pillars} pillars at the walls' ends");
    }
}

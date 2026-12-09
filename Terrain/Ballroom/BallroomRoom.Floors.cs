namespace LBAAssembler.Terrain.Ballroom;

// The ballroom's floor, walls and rims, painted brick by brick (ArcadeCarpet.PaintBrick: the top by (u, v) 0-48 from its back corner -- u
// along x, v along z -- a side by (along, down)). In the interiors' palette (RESS.HQR 42), ramp by ramp (16 colours each, dark to light):
// 1 the dark browns (walnut), 2 the tans to cream (oak, ivory), 3 the greys to white, 4 the reds, 5 the red-browns to peach (cherry), 6 the
// olive-golds (gilding at 9-13), 13 the lavender greys, 14 the warm greys.
//   - Each cell says its ground and rise (Cell): the dance floor's parquet (a 2 by 2 cell tile of Versailles squares), its border, the inlaid
//     star in its middle (each cell its own painting: a medallion of MedallionReach), marble round the floor, the carpet from the doors, the
//     bandstand's boards.
//   - Light: the chandeliers' pools (Glows) brighten the floor under them, a step darker away from them and along the back walls; a cell's
//     shade between whole steps dithered (a 4 by 4 Bayer pattern).
//   - The walls: skirting, a panelled dado (a panel every two cells), the dado rail, the wall's silk (an ivory damask), a gilded frieze, the
//     cornice; their faces towards the room lit (the north wall's south face, the west wall's east face).
internal static partial class BallroomRoom
{
    private static readonly ArcadeCarpet.BrickFace Top = ArcadeCarpet.BrickFace.Top, South = ArcadeCarpet.BrickFace.South;

    public enum Ground
    {
        Parquet,    // oak Versailles squares, each of three planks, the squares' planks crossing
        Border,     // a walnut band round the dance floor, a gilded fillet along its inner edge
        Medallion,  // the inlaid star in the dance floor's middle (marquetry: maple, walnut, cherry, a gilded ring)
        Marble,     // cream marble in large squares, grey veins, the joints fine
        Carpet,     // the crimson carpet from the doors, a gold border
        Stage,      // the bandstand's polished boards
    }
    // A cell: its ground on top, its rise in layers over (or under) the floor's main level
    public readonly record struct Cell(Ground Top, int Rise = 0);
    // A pool of light on the floor: its middle (units), its reach (units), its strength at the middle (ramp steps)
    public readonly record struct Glow(int X, int Z, int Reach, float Steps = 2);

    // the inlaid star's reach (units) about the line of dance's middle
    public const int MedallionReach = 2048;
    // the chandeliers over the dance floor (BallroomProps hangs one over each), their height (the crystal's bottom)
    public static readonly (int X, int Z)[] Chandeliers = { (LineMiddle.X - 5632, LineMiddle.Z), LineMiddle, (LineMiddle.X + 5632, LineMiddle.Z) };
    public const int ChandelierHeight = FloorY + 2900;

    // A cell: the bandstand's, the dance floor's, the doors' carpet, else marble at the main level
    public static Cell CellOf(int x, int z)
    {
        if (BandArea.Has(x, z)) return new Cell(Ground.Stage, BandRise);
        if (x == BandArea.X1 + 1 && z >= BandArea.Z0 && z <= BandArea.Z1) return new Cell(Ground.Stage, 1);
        if (DanceFloor.Has(x, z))
        {
            if (InMedallion(x, z)) return new Cell(Ground.Medallion);
            if (x == DanceFloor.X0 || x == DanceFloor.X1 || z == DanceFloor.Z0 || z == DanceFloor.Z1) return new Cell(Ground.Border);
            return new Cell(Ground.Parquet);
        }
        if (x >= DoorCellX && x <= DoorCellX + 1 && z < DanceFloor.Z0) return new Cell(Ground.Carpet);
        return new Cell(Ground.Marble);
    }
    // (a cell with any of its corners within the medallion's reach)
    private static bool InMedallion(int x, int z)
    {
        foreach (var (cx, cz) in new[] { (x * 512, z * 512), (x * 512 + 512, z * 512), (x * 512, z * 512 + 512), (x * 512 + 512, z * 512 + 512) })
        {
            float dx = cx - LineMiddle.X, dz = cz - LineMiddle.Z;
            if (dx * dx + dz * dz < (float)MedallionReach * MedallionReach) return true;
        }
        return false;
    }

    private static IEnumerable<Glow> Glows => Chandeliers.Select(c => new Glow(c.X, c.Z, 5200, 1.6f))
        .Append(new Glow(BandArea.MidX + 400, BandArea.MidZ, 3600, 1.2f))
        .Append(new Glow(DoorX, NorthFace + 600, 2400, 0.8f));

    // Each cell's shade in ramp steps (-2 to 2): a step under the grounds' own colours, the glows' pools over it, darker along the back walls
    private static float[,] LightMap()
    {
        var glows = Glows.ToList();
        var map = new float[Size, Size];
        for (var z = RoomZ0; z <= RoomZ1; z++)
            for (var x = RoomX0; x <= RoomX1; x++)
            {
                float cx = x * 512 + 256, cz = z * 512 + 256, s = -1;
                foreach (var g in glows)
                {
                    var d = MathF.Sqrt((cx - g.X) * (cx - g.X) + (cz - g.Z) * (cz - g.Z));
                    if (d < g.Reach) { var t = 1 - d / g.Reach; s += g.Steps * t * t * (3 - 2 * t); }
                }
                if (z == RoomZ0 || x == RoomX0) s -= 0.75f; else if (z == RoomZ0 + 1 || x == RoomX0 + 1) s -= 0.35f;
                map[x, z] = Math.Clamp(s, -2, 1.5f);
            }
        return map;
    }

    private static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
    // a colour moved by whole steps along its ramp, kept on it (1-15: step 0 is the ramp's black)
    private static byte Step(int colour, int steps) => (byte)(colour / 16 * 16 + Math.Clamp(colour % 16 + steps, 1, 15));
    private static byte C(int ramp, int step) => (byte)(ramp * 16 + step);

    // A cell's brick: its key (the same painting, the same block) and its painting. `down` 0 the cell's top brick, more the bricks under it
    // (all side); `shade` the cell's light in steps (in half steps; a half dithered)
    private static (string Key, Func<ArcadeCarpet.BrickFace, float, float, byte> Paint) Paint(Cell cell, int x, int z, int down, float shade)
    {
        var q = (int)MathF.Round(shade * 2);
        int px = x & 1, pz = z & 1;
        var key = cell.Top switch
        {
            // (the medallion's cells each their own; the border's by its side; the rest by their place in a 2 by 2 tile)
            Ground.Medallion when down == 0 => $"med{x}_{z}q{q}",
            Ground.Border when down == 0 => $"bor{BorderSide(x, z)}{px}{pz}q{q}",
            _ => down == 0 ? $"{cell.Top}{px}{pz}q{q}" : $"{cell.Top}side{px}{pz}d{Math.Min(down, 2)}",
        };
        int whole = (int)MathF.Floor(q / 2f), frac = q - whole * 2;
        return (key, (face, a, b) =>
        {
            var i = ((int)b & 3) * 4 + ((int)a & 3);
            var steps = whole + (Bayer[i] < frac * 8 ? 1 : 0);
            if (face == Top && down == 0) return Step(TopOf(cell.Top, x, z, a, b), steps);
            // (the sides: a raised cell's -- the bandstand's front -- panelled walnut with a gilded nosing; the south face lit, the east in shade)
            var lit = face == South ? 0 : -2;
            if (down == 0 && b < 2f) return C(6, 11 + (face == South ? 0 : -2));
            var along = a + (face == South ? px : pz) * 48;
            var c = along % 24 < 1.5f || along % 24 > 22.5f ? C(1, 4) : b > 16 ? C(1, 5) : C(1, 7);
            return Step(c, lit - Math.Min(down, 2));
        });
    }
    // (the border's side: N, S, W, E, or a corner's two)
    private static string BorderSide(int x, int z) =>
        (z == DanceFloor.Z0 ? "N" : z == DanceFloor.Z1 ? "S" : "") + (x == DanceFloor.X0 ? "W" : x == DanceFloor.X1 ? "E" : "");

    private static uint Hash(int a, int b)
    {
        unchecked
        {
            var h = (uint)(a * 374761393 + b * 668265263);
            h = (h ^ (h >> 13)) * 1274126177;
            return h ^ (h >> 16);
        }
    }

    // ---- the grounds' tops: (u, v) 0-48 across the cell (u along x, v along z)
    private static byte TopOf(Ground g, int x, int z, float u, float v)
    {
        // (the place in the 2 by 2 tile: 0-96 across)
        float tu = u + (x & 1) * 48, tv = v + (z & 1) * 48;
        switch (g)
        {
            case Ground.Parquet:
            {
                // Versailles-like squares 24 across, four to a cell; in each three planks 8 wide, along x in one square and along z in the
                // next; each plank a tone of its own; a dark joint between, its far lip lit (the boards' bevel)
                int si = (int)(tu / 24), sj = (int)(tv / 24);
                float su = tu % 24, sv = tv % 24;
                if (su < 0.9f || sv < 0.9f) return C(1, 5);
                var alongX = ((si + sj) & 1) == 0;
                var across = alongX ? sv : su;
                var plank = (int)(across / 8);
                if (across % 8 < 0.8f) return C(1, 6);
                if (across % 8 < 1.6f) return C(2, 11);
                var tone = (int)(Hash(si * 3 + plank + x * 7, sj + z * 11) % 3);
                var grain = Hash((int)((alongX ? su : sv) / 5) + plank * 13, (int)(across * 2) + si) % 7 == 0 ? -1 : 0;
                return C(2, 8 + tone + grain);
            }
            case Ground.Border:
            {
                // walnut, the grain along the band; a gilded fillet 3 wide along its inner edge (towards the floor's middle), a dark line
                // outside it
                var side = BorderSide(x, z);
                var inner = 48f;
                if (side.Contains('N')) inner = Math.Min(inner, 48 - v);
                if (side.Contains('S')) inner = Math.Min(inner, v);
                if (side.Contains('W')) inner = Math.Min(inner, 48 - u);
                if (side.Contains('E')) inner = Math.Min(inner, u);
                if (inner < 2.5f) return C(6, 11);
                if (inner < 3.5f) return C(1, 2);
                var along = side.Contains('N') || side.Contains('S') ? u + x * 48 : v + z * 48;
                return Hash((int)(along / 7), (int)(inner / 3)) % 5 == 0 ? C(1, 5) : C(1, 6);
            }
            case Ground.Medallion:
                return Medallion(x * 512 + u * 512 / 48f - LineMiddle.X, z * 512 + v * 512 / 48f - LineMiddle.Z);
            case Ground.Marble:
            {
                // squares of a whole cell, cream, each its own tone; fine grey joints; veins wandering across
                if (u < 0.8f || v < 0.8f) return C(14, 9);
                var tone = (int)(Hash(x, z) % 3);
                var vein = MathF.Abs(MathF.Sin((tu * 0.21f + tv * 0.13f) + MathF.Sin(tv * 0.17f + x) * 1.7f + z));
                if (vein < 0.06f) return C(14, 10);
                if (vein < 0.12f && Hash((int)tu, (int)tv) % 3 == 0) return C(14, 12);
                return C(2, 13 + (tone == 2 ? 1 : 0) - (tone == 0 && Hash((int)(tu / 4), (int)(tv / 4)) % 4 == 0 ? 1 : 0));
            }
            case Ground.Carpet:
            {
                // crimson, a gold border 4 wide along the runner's outer edges (x DoorCellX's west, the next's east), a dark line inside it;
                // a small gold lozenge every half cell
                var edge = (x == DoorCellX) ? u : 48 - u;
                if (edge < 4) return C(6, 11);
                if (edge < 5) return C(4, 3);
                float a = (u + 12) % 24 - 12, b = (tv + 12) % 24 - 12;
                if (MathF.Abs(a) + MathF.Abs(b) < 4) return C(6, 10);
                if (MathF.Abs(a) + MathF.Abs(b) < 5) return C(4, 5);
                return C(4, 7 + (int)(Hash((int)(tu / 3), (int)(tv / 3)) % 2));
            }
            default:
            {
                // the bandstand's boards along z (the bandstand's front edge runs along z), 12 wide, a joint between
                var b = tu % 12;
                if (b < 0.8f) return C(5, 4);
                return C(5, 8 + (int)(Hash((int)(tu / 12), (int)((tv + Hash((int)(tu / 12), 3) % 48) / 48)) % 2));
            }
        }
    }

    // The inlaid star (dx, dz: units from the medallion's middle): an eight-pointed compass star, its long points north, south, east and
    // west, each point's halves maple and walnut (lit and shaded), on a cherry field inside a gilded ring, a gilded boss at its middle
    private static byte Medallion(float dx, float dz)
    {
        var r = MathF.Sqrt(dx * dx + dz * dz);
        var R = (float)MedallionReach;
        if (r > R) return C(2, 9);
        if (r > R * 0.93f) return C(6, 11);
        if (r > R * 0.9f) return C(1, 3);
        if (r < R * 0.07f) return C(6, 12);
        if (r < R * 0.1f) return C(1, 3);
        var angle = MathF.Atan2(dz, dx);
        if (angle < 0) angle += MathF.Tau;
        var sector = angle / (MathF.PI / 4);
        var k = (int)MathF.Round(sector) % 8;
        var off = sector - MathF.Round(sector);   // -0.5 .. 0.5 from the point's axis
        var tip = (k % 2 == 0) ? R * 0.86f : R * 0.56f;
        var valley = R * 0.2f;
        var reach = tip + (valley - tip) * MathF.Abs(off) * 2;
        if (r < reach)
        {
            // (a thin dark line down each point's middle)
            if (MathF.Abs(off) * r < 9) return C(1, 3);
            return off > 0 ? C(2, 14) : C(1, 7);
        }
        // the field, with a thin gilded ring at the short points' reach
        if (MathF.Abs(r - R * 0.6f) < 14) return C(6, 10);
        return C(5, 7);
    }

    // ---- the walls: a column's brick at layer y (its visible face the south one on the north wall, the east one on the west wall)
    private static string WallKey(int y, int x, int z, bool north, bool west) =>
        $"wall{y}{(north && west ? "c" : "")}{(north ? x & 1 : z & 1)}";
    private static Func<ArcadeCarpet.BrickFace, float, float, byte> Wall(int y, int x, int z, bool north, bool west)
    {
        var k = y - FloorLayer - 1;           // the layer over the floor (0 the skirting's)
        var odd = (north ? x & 1 : z & 1) == 1;
        return (face, a, d) =>
        {
            var lit = face == South ? 0 : -1;
            if (face == Top) return y == TopLayer ? C(1, 3) : C(2, 12);
            // (along the wall 0-96 over the two cells of a panel; down within the layer 0-~20)
            var along = a + (odd ? 48 : 0);
            byte c;
            if (k < 0) c = C(1, 3);                                              // under the floor
            else if (k == 0) c = d < 3 ? C(6, 11) : d < 4 ? C(1, 3) : C(1, 5);  // skirting: walnut, a gilded bead on top
            else if (k <= 2)
            {
                // the dado: a raised panel a cell and a half across in each two cells, its frame walnut, the panel's field cherry, a gilded
                // bead round it; its top and left edges lit, bottom and right in shade
                var py = (k - 1) * 20 + d;   // 0-40 down the dado
                float pa = along % 96;
                var inPanel = pa > 10 && pa < 86 && py > 6 && py < 36;
                var onBead = inPanel && (pa < 12 || pa > 84 || py < 8 || py > 34);
                if (onBead) c = (pa < 12 || py < 8) ? C(6, 12) : C(6, 8);
                else if (inPanel) c = C(5, 6 + (int)(Hash((int)(pa / 9), (int)(py / 3)) % 2));
                else c = C(1, 6);
            }
            else if (k == 3) c = d < 4 ? C(6, 12) : d < 6 ? C(6, 8) : C(2, 12);  // the dado rail, gilded, then the silk
            else if (k >= 13)
            {
                // the frieze (13): egg and dart, gilded on cream; the cornice (14): white with a gilded bead and its shadow under it
                if (k == 13) { var e = along % 12; c = d < 2 || d > 18 ? C(6, 9) : (e > 2 && e < 9 && d > 5 && d < 16) ? C(6, 12) : C(2, 13); }
                else c = d < 6 ? C(3, 14) : d < 8 ? C(6, 11) : d < 14 ? C(3, 13) : C(2, 9);
            }
            else
            {
                // the wall's silk: ivory, a damask lozenge 24 across in a paler sheen, a fine vertical stripe every 12
                var sy = (k - 4) * 20 + d;
                float da = (along % 24) - 12, dd = (sy % 24) - 12;
                var lozenge = MathF.Abs(da) / 12 + MathF.Abs(dd) / 12;
                c = lozenge > 0.82f && lozenge < 0.95f ? C(2, 14) : along % 12 < 0.8f ? C(2, 11) : C(2, 13);
            }
            return Step(c, lit);
        };
    }

    // The rim along the open sides: a low panelled walnut rim, its top a gilded rail. `level` 0 its top layer, 1 and 2 under it
    private static Func<ArcadeCarpet.BrickFace, float, float, byte> Rim(int level, bool south, bool east, int x, int z) => (face, a, b) =>
    {
        if (face == Top) return level == 0 ? (a < 6 || b < 6 ? C(6, 12) : C(6, 10)) : C(1, 4);
        var lit = face == South ? 0 : -2;
        if (level == 0 && b < 3) return Step(C(6, 11), lit);
        var along = a + (face == South ? x & 1 : z & 1) * 48;
        var c = along % 48 < 2 ? C(1, 3) : level == 0 ? C(1, 7) : C(1, 5);
        return Step(c, lit - level);
    };
}

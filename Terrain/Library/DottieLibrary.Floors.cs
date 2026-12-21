using LBAAssembler.Grids;
using LBAAssembler.Lba1;

namespace LBAAssembler.Terrain.Library;

// The reading room's floor, walls and rims, painted brick by brick (ArcadeCarpet.PaintBrick: a top by (u, v) 0-48 from its back corner --
// u along x, v along z -- a side by (along, down)), in the interiors' palette (RESS.HQR 42): 1 the dark browns, 2 the tans to cream, 3 the
// greys, 4 the reds, 6 the olive-golds, 8 the greens, 10 the teals, 12 the blues, 14 the warm greys.
//   - The floor: oak parquet in a basket weave (three strips to a square, the squares turned in a chequer), each strip its own tone; the
//     hearth's stone slabs before the fire, scorched at its mouth; a red Persian rug before the hearth (a navy border with gold
//     lozenges, a cream guard stripe, a gold medallion in the field, fringes at its ends), a teal rug under the reading table (a cream
//     border and a red line, a lattice of small lozenges); the doorway's oak threshold.
//   - The light: the fire's warm pool before the hearth, the standard lamp's, the banker's lamp's, the window's spill; the corners and the
//     foot of the walls darker.
//   - The walls: an oak skirting, a dado of raised oak panels and its rail, green striped paper over it, a cream frieze with a red and
//     gold stencil and the picture rail, a cream cornice with its dentils; the rims (the open sides) oak, panelled, capped.
internal static partial class DottieLibrary
{
    private static readonly ArcadeCarpet.BrickFace Top = ArcadeCarpet.BrickFace.Top, South = ArcadeCarpet.BrickFace.South;
    private const int Wood = 1, Stone = 4;

    // ---- the floor's features (units): the hearth's stone, the rugs
    public static readonly (int X0, int Z0, int X1, int Z1) Hearth = (FireX - 900, NorthFace, FireX + 900, NorthFace + 760),
        HearthRug = (3150, 3960, 6080, 5060), TableRug = (2950, 5960, 5650, 7860);

    private enum Ground { Parquet, Hearth, HearthRug, TableRug }
    private static Ground GroundAt(float px, float pz)
    {
        static bool In((int X0, int Z0, int X1, int Z1) r, float x, float z) => x >= r.X0 && x < r.X1 && z >= r.Z0 && z < r.Z1;
        if (In(Hearth, px, pz)) return Ground.Hearth;
        if (In(HearthRug, px, pz)) return Ground.HearthRug;
        if (In(TableRug, px, pz)) return Ground.TableRug;
        return Ground.Parquet;
    }
    // (a cell any of whose points is on a feature: a painting of its own)
    private static bool Plain(int x, int z)
    {
        for (var j = 0; j <= 8; j++)
            for (var i = 0; i <= 8; i++)
                if (GroundAt(x * 512 + i * 63.9f, z * 512 + j * 63.9f) != Ground.Parquet) return false;
        return true;
    }

    // a cell's light in ramp steps: a step under the floor's own; the fire's pool, the lamps', the window's; the corners darker
    private static float ShadeOf(int x, int z)
    {
        float cx = x * 512 + 256, cz = z * 512 + 256, s = -1.0f;
        void Glow(float gx, float gz, float reach, float steps)
        {
            var d = MathF.Sqrt((cx - gx) * (cx - gx) + (cz - gz) * (cz - gz));
            if (d < reach) { var t = 1 - d / reach; s += steps * t * t * (3 - 2 * t); }
        }
        Glow(FireX, NorthFace + 700, 2900, 1.8f);
        Glow(FloorLamp.X, FloorLamp.Z, 1600, 0.9f);
        Glow(Table.X - 480, Table.Z - 150, 1400, 0.7f);
        Glow(WestFace + 600, WindowZ, 2000, 0.8f);
        if (z == RoomZ0 || x == RoomX0) s -= 0.4f;
        if (z == RoomZ1 || x == RoomX1) s -= 0.3f;
        return Math.Clamp(s, -2.5f, 1.5f);
    }

    private static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
    private static byte Step(int colour, int steps) => (byte)(colour / 16 * 16 + Math.Clamp(colour % 16 + steps, 1, 15));
    private static byte C(int ramp, int step) => (byte)(ramp * 16 + step);
    private static uint Hash(int a, int b)
    {
        unchecked
        {
            var h = (uint)(a * 374761393 + b * 668265263);
            h = (h ^ (h >> 13)) * 1274126177;
            return h ^ (h >> 16);
        }
    }

    // ---- the room's grid
    private static (byte[] Grid, string Note) LayRoom(byte[] was, byte[] raw, byte[] shape, Func<string, Func<ArcadeCarpet.BrickFace, float, float, byte>, int, int> painted)
    {
        int At(int x, int y, int z) => ((z * Size + x) * Height + y) * 2;
        var room = new byte[was.Length];
        void Put(int x, int y, int z, int block) { room[At(x, y, z)] = (byte)block; room[At(x, y, z) + 1] = 0; }
        void Solid(int x, int y, int z) { room[At(x, y, z)] = 0; room[At(x, y, z) + 1] = 1; }

        // the floor: a brick under each cell's top down to the ground layer
        var floorCells = 0;
        for (var z = RoomZ0; z <= RoomZ1; z++)
            for (var x = RoomX0; x <= RoomX1; x++)
            {
                for (var y = 0; y <= FloorLayer; y++)
                {
                    var (key, paint, sound) = Floor(x, z, FloorLayer - y);
                    Put(x, y, z, painted(key, paint, sound));
                }
                floorCells++;
            }
        // the back walls, north (z RoomZ0 - 1, to the east rim's end) and west (x RoomX0 - 1, to the south rim's)
        var walls = 0;
        void WallColumn(int x, int z, bool north)
        {
            for (var y = 0; y <= TopLayer; y++) Put(x, y, z, painted(WallKey(y, x, z, north), Wall(y, x, z, north), Wood));
            walls++;
        }
        for (var x = RoomX0 - 1; x <= RoomX1 + 1; x++) WallColumn(x, RoomZ0 - 1, true);
        for (var z = RoomZ0; z <= RoomZ1 + 1; z++) WallColumn(RoomX0 - 1, z, false);
        // the rims, south and east: low oak panelling capped, solid above to the walls' top; the doorway's gap in the east one, its
        // threshold
        var rims = 0;
        void RimColumn(int x, int z, bool south, bool east)
        {
            for (var y = RimFoot; y <= RimTop; y++) Put(x, y, z, painted($"rim{RimTop - y}{(south ? 1 : 0)}{(east ? 1 : 0)}{x & 1}{z & 1}", Rim(RimTop - y, south, east, x, z), Wood));
            for (var y = RimTop + 1; y <= TopLayer; y++) Solid(x, y, z);
            rims++;
        }
        for (var x = RoomX0; x <= RoomX1; x++) RimColumn(x, RoomZ1 + 1, true, false);
        for (var z = RoomZ0; z <= RoomZ1; z++)
        {
            if (z >= DoorZ0 && z <= DoorZ1)
            {
                for (var y = 0; y <= FloorLayer; y++) Put(RoomX1 + 1, y, z, painted($"sill{FloorLayer - y}{z - DoorZ0}", Threshold(FloorLayer - y, z - DoorZ0), Wood));
                continue;
            }
            RimColumn(RoomX1 + 1, z, false, true);
        }
        RimColumn(RoomX1 + 1, RoomZ1 + 1, true, true);

        var edits = new List<Lba1GridCell>();
        for (var z = 0; z < Size; z++)
            for (var x = 0; x < Size; x++)
                for (var y = 0; y < Height; y++)
                    if (room[At(x, y, z)] != was[At(x, y, z)] || room[At(x, y, z) + 1] != was[At(x, y, z) + 1] || room[At(x, y, z)] != 0)
                        edits.Add(new Lba1GridCell(x, y, z, room[At(x, y, z)], room[At(x, y, z) + 1]));
        // (the used-block bitmap emptied first: the training room's names its own library's blocks, this library is the room's own)
        var blank = (byte[])shape.Clone();
        Array.Clear(blank, blank.Length - 32, 32);
        var grid = Lba2GridBackend.FromLba1Shape(raw, Lba1GridEdit.SetCells(blank, edits));
        return (grid, $"Dottie's Reading Room: {floorCells} cells of floor, {walls} wall columns, {rims} rim columns, {edits.Count} cells");
    }

    // A floor cell's brick: its key, its painting, its footsteps. `down` 0 the cell's top brick, more the bricks under it (sides)
    private static (string Key, Func<ArcadeCarpet.BrickFace, float, float, byte> Paint, int Sound) Floor(int x, int z, int down)
    {
        var shade = ShadeOf(x, z);
        var q = (int)MathF.Round(shade * 2);
        var plain = Plain(x, z);
        var middle = GroundAt(x * 512 + 256, z * 512 + 256);
        var key = down > 0 ? $"under{Math.Min(down, 1)}" : plain ? $"p{x & 1}{z & 1}q{q}" : $"c{x}_{z}q{q}";
        int whole = (int)MathF.Floor(q / 2f), frac = q - whole * 2;
        return (key, (face, a, b) =>
        {
            if (face == Top && down == 0)
            {
                var i = ((int)b & 3) * 4 + ((int)a & 3);
                var steps = whole + (Bayer[i] < frac * 8 ? 1 : 0);
                return Step(TopOf(x * 512 + a * 512 / 48f, z * 512 + b * 512 / 48f, x, z, a, b), steps);
            }
            // (the sides, under the floor: dark joists)
            return Step(C(1, 4), (face == South ? -1 : -2) - Math.Min(down, 2));
        }, middle == Ground.Hearth ? Stone : Wood);
    }

    // ---- the grounds' tops, at a point of the floor (px, pz), in its cell (x, z) at (u, v) 0-48
    private static byte TopOf(float px, float pz, int x, int z, float u, float v)
    {
        switch (GroundAt(px, pz))
        {
            case Ground.Hearth:
            {
                // stone slabs a half cell square, their joints staggered row by row; scorched before the fire's mouth
                var row = (int)((pz - Hearth.Z0) / 256);
                var gx = px - Hearth.X0 + (row & 1) * 128;
                float su = gx % 256, sv = (pz - Hearth.Z0) % 256;
                if (su < 10 || sv < 10) return C(14, 4);
                var tone = (int)(Hash((int)(gx / 256), row) % 3);
                var c = C(14, 8 + tone);
                if (Hash((int)(su / 32) + row * 13, (int)(sv / 32) + (int)(gx / 256) * 7) % 9 == 0) c = C(14, 7 + tone);
                var dx = (px - FireX) / 420f;
                var dz = (pz - NorthFace - 380) / 260f;
                var scorch = dx * dx + dz * dz;
                if (scorch < 1) c = Step(c, scorch < 0.4f ? -4 : -2);
                return c;
            }
            case Ground.HearthRug:
                return Persian(px - HearthRug.X0, pz - HearthRug.Z0, HearthRug.X1 - HearthRug.X0, HearthRug.Z1 - HearthRug.Z0);
            case Ground.TableRug:
                return TealRug(px - TableRug.X0, pz - TableRug.Z0, TableRug.X1 - TableRug.X0, TableRug.Z1 - TableRug.Z0);
            default:
            {
                // basket weave: squares a quarter cell (128), each three strips, along x where the chequer is even, along z where odd
                int sx = (int)MathF.Floor(px / 128), sz = (int)MathF.Floor(pz / 128);
                float lu = px - sx * 128, lv = pz - sz * 128;
                var along = ((sx + sz) & 1) == 0;
                var across = along ? lv : lu;
                var lengthwise = along ? lu : lv;
                var strip = (int)(across / 42.67f);
                var at = across - strip * 42.67f;
                if (at < 4 || lengthwise < 3) return C(1, 4);
                if (at < 7) return C(1, 11);
                var tone = (int)(Hash(sx * 3 + strip, sz) % 4);
                var grain = Hash((int)(lengthwise / 18) + sx * 5, (int)(at / 6) + strip + sz * 3) % 6 == 0 ? -1 : 0;
                return C(1, 8 + tone + grain);
            }
        }
    }

    // the Persian rug (w by h units, ru along x, rv along z): fringes at its two ends, a navy border with gold lozenges and red between, a
    // cream guard stripe, a red field with a small pattern, a gold medallion in a navy ring in its middle, navy corners
    private static byte Persian(float ru, float rv, float w, float h)
    {
        var pile = (int)(Hash((int)(ru / 22), (int)(rv / 22)) % 2);
        if (ru < 50 || w - ru < 50) return ((int)(rv / 18) & 1) == 0 ? C(2, 12) : C(2, 10);
        ru -= 50; w -= 100;
        var edge = MathF.Min(MathF.Min(ru, w - ru), MathF.Min(rv, h - rv));
        if (edge < 30) return C(12, 3);
        if (edge < 190)
        {
            // the border: along its length, lozenges every 160 units
            var along = MathF.Min(rv, h - rv) < MathF.Min(ru, w - ru) ? ru : rv;
            var l = along % 160 - 80;
            var m = edge - 110;
            var d = MathF.Abs(l) / 70 + MathF.Abs(m) / 60;
            if (d < 0.45f) return C(4, 7);
            if (d < 0.8f) return C(6, 8 + pile);
            if (edge < 45 || edge > 175) return C(6, 6);
            return C(12, 4 + pile);
        }
        if (edge < 225) return C(2, 12);
        if (edge < 240) return C(12, 3);
        // the field: the medallion, the corners, the small pattern
        float cx = ru - w / 2, cz = rv - h / 2;
        var r = MathF.Abs(cx) / (w * 0.24f) + MathF.Abs(cz) / (h * 0.36f);
        if (r < 0.3f) return C(4, 7);
        if (r < 0.5f) return C(6, 9 + pile);
        if (r < 0.62f) return C(12, 4);
        if (r < 0.7f) return C(2, 11);
        float fx = MathF.Min(ru, w - ru) - 240, fz = MathF.Min(rv, h - rv) - 240;
        if (fx / 380 + fz / 220 < 1) return fx / 380 + fz / 220 < 0.85f ? C(12, 4) : C(6, 7);
        if (((int)(ru / 60) + (int)(rv / 60)) % 3 == 0 && MathF.Abs(ru % 60 - 30) < 8 && MathF.Abs(rv % 60 - 30) < 8) return C(6, 7);
        return C(4, 5 + pile);
    }

    // the table's rug: a cream border with a red line in it, a teal field with a lattice of small lozenges, a darker teal round its edge
    private static byte TealRug(float ru, float rv, float w, float h)
    {
        var pile = (int)(Hash((int)(ru / 24) + 7, (int)(rv / 24)) % 2);
        var edge = MathF.Min(MathF.Min(ru, w - ru), MathF.Min(rv, h - rv));
        if (edge < 25) return C(2, 8);
        if (edge < 120) return (edge > 64 && edge < 80) ? C(4, 6) : C(2, 11 + pile);
        if (edge < 170) return C(10, 3);
        float lu = (ru % 150) - 75, lv = (rv % 150) - 75;
        var d = MathF.Abs(lu) + MathF.Abs(lv);
        if (MathF.Abs(d - 75) < 6) return C(10, 8);
        if (d < 16) return C(4, 7);
        return C(10, 5 + pile);
    }

    // ---- the walls: a column's brick at layer y (its visible face the south one on the north wall, the east one on the west wall)
    // layer k over the floor: 0 the skirting, 1-3 the dado (its rail at the top of 3), 4-7 the paper, 8 the frieze and the picture rail, 9
    // the cornice
    private static string WallKey(int y, int x, int z, bool north) => $"wall{y}{(north ? "n" : "w")}{(north ? x : z) & 1}";
    private static Func<ArcadeCarpet.BrickFace, float, float, byte> Wall(int y, int x, int z, bool north)
    {
        var k = y - FloorLayer - 1;
        var along0 = north ? x : z;
        return (face, a, d) =>
        {
            var lit = face == South ? 0 : -1;
            if (face == Top) return y == TopLayer ? C(1, 3) : C(2, 9);
            var ga = a + (along0 & 1) * 48;
            byte c;
            if (k < 0) c = C(1, 2);
            else if (k == 0) c = d < 2 ? C(1, 10) : d < 3.5f ? C(1, 4) : C(1, 6 + (int)(Hash((int)(ga / 10), 1) % 2));
            else if (k <= 3)
            {
                // raised panels a cell wide, the dado's three layers high: the frame, the bevels (lit at the top and left), the field
                var vt = (3 - k) * 20 + d;
                var pa = a;
                if (vt < 3) c = C(1, 11);
                else if (vt < 5) c = C(1, 4);
                else if (vt < 11 || vt > 56 || pa < 5 || pa > 43) c = C(1, 7);
                else if (vt < 14 || pa < 8) c = C(1, 10);
                else if (vt > 53 || pa > 40) c = C(1, 5);
                else c = C(1, 8 + (Hash((int)(pa / 7) + along0 * 7, (int)(vt / 5)) % 5 == 0 ? -1 : 0));
            }
            else if (k <= 7)
            {
                // the paper: green stripes, a gold line between, a small sprig in the pale stripe
                var sp = ga % 16;
                if (sp < 7) c = C(8, 3);
                else if (sp < 8) c = C(6, 7);
                else
                {
                    var vy = (7 - k) * 20 + d;
                    c = ((int)(vy / 10) & 1) == ((int)(ga / 16) & 1) && MathF.Abs(sp - 12) < 1.6f && vy % 10 > 3 && vy % 10 < 7 ? C(6, 8) : C(8, 5);
                }
                if (k == 4 && d > 17) c = C(8, 2);
            }
            else if (k == 8)
            {
                // the frieze: cream, a stencilled band (red lozenges between gold dots), the picture rail at its foot
                if (d > 17) c = C(1, 4);
                else if (d > 15) c = C(1, 10);
                else
                {
                    var l = ga % 16 - 8;
                    var m = d - 8;
                    var dd = MathF.Abs(l) / 5 + MathF.Abs(m) / 4;
                    c = dd < 1 ? C(4, 6) : (MathF.Abs(l) > 6.5f && MathF.Abs(m) < 1.5f) ? C(6, 8) : C(2, 11);
                }
            }
            else
            {
                // the cornice: its lit top edge, a shadow, a moulding, the dentils
                if (d < 3) c = C(2, 13);
                else if (d < 5) c = C(2, 7);
                else if (d < 9) c = C(2, 12);
                else if (d < 13) c = ga % 6 < 3 ? C(2, 12) : C(2, 7);
                else c = C(2, 10);
            }
            return Step(c, lit);
        };
    }

    // the rim along the open sides: oak, panelled, its cap moulded. `level` 0 its top layer, 1 and 2 under it
    private static Func<ArcadeCarpet.BrickFace, float, float, byte> Rim(int level, bool south, bool east, int x, int z) => (face, a, b) =>
    {
        if (face == Top) return level == 0 ? (a < 4 || b < 4 ? C(1, 11) : C(1, 8 + (int)(Hash((int)(a / 12) + x, (int)(b / 12) + z) % 2))) : C(1, 5);
        var lit = face == South ? 0 : -1;
        if (level == 0 && b < 3) return Step(C(1, 11), lit);
        if (level == 0 && b < 5) return Step(C(1, 4), lit);
        if (level == 2 && b > 16) return Step(C(1, 2), lit);
        // (raised panels, one to a cell, two layers high under the cap)
        var vt = level * 20 + b - 5;
        if (vt < 3 || vt > 50 || a < 5 || a > 43) return Step(C(1, 7), lit - level / 2);
        if (vt < 6 || a < 8) return Step(C(1, 10), lit);
        if (vt > 47 || a > 40) return Step(C(1, 5), lit);
        return Step(C(1, 8), lit - level / 2);
    };

    // the doorway's threshold: an oak saddle across it, its grain along z; under it dark joists
    private static Func<ArcadeCarpet.BrickFace, float, float, byte> Threshold(int down, int along) => (face, a, b) =>
    {
        if (face == Top && down == 0)
        {
            if (a < 3 || a > 45) return C(1, 5);
            if (a < 6) return C(1, 11);
            return C(1, 8 + (int)(Hash((int)(a / 6), (int)((b + along * 48) / 20)) % 3));
        }
        return Step(C(1, 4), (face == South ? -1 : -2) - Math.Min(down, 2));
    };
}

using LBAAssembler.Grids;
using LBAAssembler.Lba1;

namespace LBAAssembler.Terrain.Beacon;

// The workshop's floor, walls and rims, painted brick by brick (ArcadeCarpet.PaintBrick: a top by (u, v) 0-48 from its back corner -- u
// along x, v along z -- a side by (along, down)), in the interiors' palette (RESS.HQR 42): 1 the dark browns, 2 the tans to cream, 3 the greys,
// 4 the reds, 5 the red-browns to peach, 6 the olive-golds (brass), 10 the teals, 12 the blues, 14 the warm greys.
//   - The floor: old oak boards along x, each its own tone, their ends staggered, a nail at each end; the rug before Tock's bench (a red
//     ground, an ochre border, a row of lozenges); a stone step in the door's gap.
//   - The light: the clock's face lets the day in high in the north wall -- its round pool on the boards south of the door, the iron ring
//     of its frame and the hands' two shadows across it; the bench lamp's warm pool; the far corners and the foot of the walls darker.
//   - The walls: a skirting, a dado of upright boards and its rail, the tower's stone over it (warm grey ashlar, the courses staggered, each
//     stone its own tone), a beam along the top; the faces towards the room lit. The rims (the open sides): low stone capped in oak.
internal static partial class ClockTowerRoom
{
    private static readonly ArcadeCarpet.BrickFace Top = ArcadeCarpet.BrickFace.Top, South = ArcadeCarpet.BrickFace.South;

    public enum Ground { Boards, Rug, Step }
    public readonly record struct Cell(Ground Top);

    // ---- where things are (units): Tock's bench (its middle; he stands at its east end, facing along it), the wings' stand north of him,
    // the rug before the bench, the window's pool of light on the boards (its middle, its half-widths across and along)
    public static readonly (int X, int Z) Bench = (7400, 7900);
    public static readonly (int X, int Z) Stand = (8550, 6750);
    public const int RugX0 = 13, RugX1 = 16, RugZ0 = 17, RugZ1 = 19;
    public static readonly (int X, int Z) Pool = (DoorX + 80, NorthFace + 2700);
    public const float PoolHalfX = 820, PoolHalfZ = 1050;
    // (the clock's hands as their shadows fall: the hour hand towards the pool's south-west, the minute hand towards its south-east, in
    // the floor's own angles -- the light comes down from the north through the face, so the shadow's north is the face's top)
    private const float HourAngle = 2.35f, MinuteAngle = 0.45f;

    public static Cell CellOf(int x, int z)
    {
        if (z < RoomZ0) return new Cell(Ground.Step);
        if (x >= RugX0 && x <= RugX1 && z >= RugZ0 && z <= RugZ1) return new Cell(Ground.Rug);
        return new Cell(Ground.Boards);
    }

    // a cell's shade in ramp steps: a step under the boards' own, the lamp's pool, the window's spill round its pool, the corners darker
    private static float ShadeOf(int x, int z)
    {
        float cx = x * 512 + 256, cz = z * 512 + 256, s = -1.1f;
        void Glow(float gx, float gz, float reach, float steps)
        {
            var d = MathF.Sqrt((cx - gx) * (cx - gx) + (cz - gz) * (cz - gz));
            if (d < reach) { var t = 1 - d / reach; s += steps * t * t * (3 - 2 * t); }
        }
        Glow(Bench.X, Bench.Z - 150, 2600, 1.3f);
        Glow(Pool.X, Pool.Z, 3600, 1.0f);
        Glow(EastEdge - 1500, NorthFace + 1200, 2600, 0.5f);
        if (z == RoomZ0 || x == RoomX0) s -= 0.6f; else if (z == RoomZ0 + 1 || x == RoomX0 + 1) s -= 0.25f;
        if (z >= RoomZ1 - 1 && x >= RoomX1 - 1) s -= 0.4f;
        return Math.Clamp(s, -2.5f, 1.5f);
    }
    // (in the window's pool: the light's extra steps at a point of the floor, 0 outside it; its ring and the hands' shadows dark)
    private static float PoolAt(float x, float z)
    {
        float dx = (x - Pool.X) / PoolHalfX, dz = (z - Pool.Z) / PoolHalfZ;
        var r = MathF.Sqrt(dx * dx + dz * dz);
        if (r > 1) return 0;
        // the ring of the dial's iron frame, its numerals' small marks inside it (twelve, dark)
        if (r > 0.9f) return -0.4f;
        var a = MathF.Atan2(dz, dx);
        if (r > 0.78f && r < 0.86f)
        {
            var k = (a / (MathF.Tau / 12) % 1 + 1) % 1;
            if (k < 0.12f || k > 0.88f) return 0.2f;
        }
        // the hands: the hour hand short and broad, the minute hand long and fine; their arbor's dot
        float Hand(float angle, float length, float width)
        {
            float ux = MathF.Cos(angle), uz = MathF.Sin(angle);
            var along = dx * ux + dz * uz;
            var across = MathF.Abs(-dx * uz + dz * ux);
            return along > -0.08f && along < length && across < width * (1 - 0.6f * Math.Max(0, along) / length) ? 1 : 0;
        }
        if (r < 0.06f || Hand(HourAngle, 0.5f, 0.07f) > 0 || Hand(MinuteAngle, 0.8f, 0.045f) > 0) return 0.25f;
        return 2.2f - r * 0.6f;
    }
    private static bool InPool(int x, int z)
    {
        // (a cell any of whose quarter points is in the pool: such a cell is a painting of its own)
        for (var j = 0; j <= 4; j++)
            for (var i = 0; i <= 4; i++)
            {
                float px = x * 512 + i * 128, pz = z * 512 + j * 128;
                float dx = (px - Pool.X) / PoolHalfX, dz = (pz - Pool.Z) / PoolHalfZ;
                if (dx * dx + dz * dz < 1) return true;
            }
        return false;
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
    private static (byte[] Grid, string Note) LayRoom(byte[] was, byte[] raw, byte[] shape, Func<string, Func<ArcadeCarpet.BrickFace, float, float, byte>, int> painted)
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
                    var (key, paint) = Paint(CellOf(x, z), x, z, FloorLayer - y, ShadeOf(x, z));
                    Put(x, y, z, painted(key, paint));
                }
                floorCells++;
            }
        // the back walls, north (z RoomZ0 - 1) and west (x RoomX0 - 1), the door's gap open
        var walls = 0;
        void WallColumn(int x, int z, bool north, bool west, int from = 0)
        {
            for (var y = from; y <= TopLayer; y++) Put(x, y, z, painted(WallKey(y, x, z, north, west), Wall(y, x, z, north, west)));
            walls++;
        }
        for (var x = RoomX0 - 1; x <= RoomX1 + 1; x++)
        {
            if (x == DoorCellX || x == DoorCellX + 1) continue;
            WallColumn(x, RoomZ0 - 1, true, x == RoomX0 - 1);
        }
        for (var z = RoomZ0; z <= RoomZ1 + 1; z++) WallColumn(RoomX0 - 1, z, false, true);
        // the door's gap: its step, the wall over its lintel; behind it the day (Beacon Head's grass and sky, seen through it)
        for (var x = DoorCellX; x <= DoorCellX + 1; x++)
        {
            for (var y = 0; y <= FloorLayer; y++)
            {
                var (key, paint) = Paint(new Cell(Ground.Step), x, RoomZ0 - 1, FloorLayer - y, 0);
                Put(x, y, RoomZ0 - 1, painted(key, paint));
            }
            for (var y = FloorLayer + DoorLintel + 1; y <= TopLayer; y++) Put(x, y, RoomZ0 - 1, painted(WallKey(y, x, RoomZ0 - 1, true, false), Wall(y, x, RoomZ0 - 1, true, false)));
            Put(x, FloorLayer + DoorLintel, RoomZ0 - 1, painted($"lintel{x & 1}", Lintel(x & 1)));
            for (var y = 0; y <= FloorLayer + DoorLintel; y++) Put(x, y, RoomZ0 - 2, painted($"day{y}{x & 1}", Day(y - FloorLayer - 1, x & 1)));
        }
        // the rims, south and east: low stone capped in oak, solid above to the walls' top
        var rims = 0;
        void RimColumn(int x, int z, bool south, bool east)
        {
            for (var y = RimFoot; y <= RimTop; y++) Put(x, y, z, painted($"rim{RimTop - y}{(south ? 1 : 0)}{(east ? 1 : 0)}{x & 1}{z & 1}", Rim(RimTop - y, south, east, x, z)));
            for (var y = RimTop + 1; y <= TopLayer; y++) Solid(x, y, z);
            rims++;
        }
        for (var x = RoomX0 - 1; x <= RoomX1; x++) RimColumn(x, RoomZ1 + 1, true, false);
        for (var z = RoomZ0 - 1; z <= RoomZ1; z++) RimColumn(RoomX1 + 1, z, false, true);
        RimColumn(RoomX1 + 1, RoomZ1 + 1, true, true);

        var edits = new List<Lba1GridCell>();
        for (var z = 0; z < Size; z++)
            for (var x = 0; x < Size; x++)
                for (var y = 0; y < Height; y++)
                    if (room[At(x, y, z)] != was[At(x, y, z)] || room[At(x, y, z) + 1] != was[At(x, y, z) + 1] || room[At(x, y, z)] != 0)
                        edits.Add(new Lba1GridCell(x, y, z, room[At(x, y, z)], room[At(x, y, z) + 1]));
        // (the used-block bitmap emptied first: the source's names its own library's blocks, this library is the room's own)
        var blank = (byte[])shape.Clone();
        Array.Clear(blank, blank.Length - 32, 32);
        var grid = Lba2GridBackend.FromLba1Shape(raw, Lba1GridEdit.SetCells(blank, edits));
        return (grid, $"Old Tock's clock tower: {floorCells} cells of floor, {walls} wall columns, {rims} rim columns, {edits.Count} cells");
    }

    // A cell's brick: its key and its painting. `down` 0 the cell's top brick, more the bricks under it (sides); `shade` its light in steps
    private static (string Key, Func<ArcadeCarpet.BrickFace, float, float, byte> Paint) Paint(Cell cell, int x, int z, int down, float shade)
    {
        var q = (int)MathF.Round(shade * 2);
        int px = x & 1, pz = z & 1;
        var pool = down == 0 && cell.Top == Ground.Boards && InPool(x, z);
        var key = pool ? $"pool{x}_{z}" : cell.Top switch
        {
            Ground.Rug when down == 0 => $"rug{x - RugX0}{z - RugZ0}q{q}",
            Ground.Step => $"step{px}d{Math.Min(down, 1)}",
            _ => down == 0 ? $"{cell.Top}{px}{pz}q{q}" : $"side{Math.Min(down, 1)}{px}",
        };
        int whole = (int)MathF.Floor(q / 2f), frac = q - whole * 2;
        return (key, (face, a, b) =>
        {
            var i = ((int)b & 3) * 4 + ((int)a & 3);
            var steps = whole + (Bayer[i] < frac * 8 ? 1 : 0);
            if (face == Top && down == 0)
            {
                var c = TopOf(cell.Top, x, z, a, b);
                if (!pool) return Step(c, steps);
                // (in the pool: its light over the cell's own, dithered)
                var extra = PoolAt(x * 512 + a * 512 / 48f, z * 512 + b * 512 / 48f) + shade;
                var w = (int)MathF.Floor(extra);
                return Step(c, w + (Bayer[i] < (extra - w) * 16 ? 1 : 0));
            }
            // (the sides, under the floor: dark joists, the south face lit)
            var lit = face == South ? -1 : -3;
            return Step(cell.Top == Ground.Step ? C(14, 6) : C(1, 5), lit - Math.Min(down, 2));
        });
    }

    // ---- the grounds' tops: (u, v) 0-48 across the cell (u along x, v along z)
    private static byte TopOf(Ground g, int x, int z, float u, float v)
    {
        switch (g)
        {
            case Ground.Boards:
            {
                // boards along x, 8 wide (six to a cell), each row's joints at its own place along x; each board its own tone; a dark
                // joint between rows, its far lip lit; a nail at each end; a knot now and then (a tile of 2 by 2 cells: its key's)
                var row = (int)(v / 8) + (z & 1) * 6;
                var gu = u + (x & 1) * 48 + Hash(row, 7) % 96;
                var board = (int)(gu / 96);
                float bu = gu % 96, bv = v % 8;
                if (bv < 0.8f) return C(1, 2);
                if (bv < 1.5f) return C(1, 9);
                if (bu < 0.8f) return C(1, 2);
                if ((bu > 2.5f && bu < 4) && bv > 3 && bv < 5) return C(3, 4);
                var tone = (int)(Hash(board, row) % 4);
                if (Hash(board * 3 + 1, row) % 11 == 0)
                {
                    float kx = bu - (20 + Hash(board, row * 5) % 50), ky = bv - 4.5f;
                    if (kx * kx * 0.25f + ky * ky < 2.2f) return C(1, 3);
                }
                var grain = Hash((int)(bu / 6) + board * 17, (int)(bv * 2) + row) % 5 == 0 ? -1 : 0;
                return C(1, 7 + tone + grain);
            }
            case Ground.Rug:
            {
                // a woven rug over RugX0..RugX1 by RugZ0..RugZ1: an ochre border with a dark line in, a red ground, a row of lozenges down
                // its length (along x), small cream crosses between them
                float ru = (x - RugX0) * 48 + u, rv = (z - RugZ0) * 48 + v;
                float w = (RugX1 - RugX0 + 1) * 48, h = (RugZ1 - RugZ0 + 1) * 48;
                var edge = Math.Min(Math.Min(ru, w - ru), Math.Min(rv, h - rv));
                if (edge < 1.5f) return C(1, 4);
                if (edge < 6) return ((int)((ru + rv) / 3) & 1) == 0 ? C(6, 8) : C(6, 6);
                if (edge < 7.5f) return C(1, 3);
                float lu = (ru % 36) - 18, lv = rv - h / 2;
                var d = MathF.Abs(lu) / 15 + MathF.Abs(lv) / 26;
                if (d < 0.35f) return C(6, 9);
                if (d < 0.55f) return C(1, 4);
                if (d < 0.75f) return C(6, 7);
                if (d < 0.85f) return C(4, 4);
                if (MathF.Abs(lv) > 30 && ((int)(ru / 6) + (int)(rv / 6)) % 4 == 0 && MathF.Abs(ru % 6 - 3) < 1.5f) return C(2, 12);
                return C(4, 7 + (int)(Hash((int)(ru / 3), (int)(rv / 3)) % 2));
            }
            default:
            {
                // the door's step: worn grey stone, two slabs, a dark joint
                if (u < 0.8f || v < 1) return C(14, 4);
                return C(14, 8 + (int)(Hash((int)(u / 6) + x * 9, (int)(v / 6)) % 2) + (v > 30 ? 1 : 0));
            }
        }
    }

    // ---- the walls: a column's brick at layer y (its visible face the south one on the north wall, the east one on the west wall)
    // layer k over the floor: 0 the skirting, 1-3 the dado (its rail at the top of 3), 4-12 the tower's stone, 13 the beam, 14 over it
    private static string WallKey(int y, int x, int z, bool north, bool west)
    {
        var k = y - FloorLayer - 1;
        var along = north ? x : z;
        return $"wall{y}{(north && west ? "c" : north ? "n" : "w")}{along & 1}";
    }
    private static Func<ArcadeCarpet.BrickFace, float, float, byte> Wall(int y, int x, int z, bool north, bool west)
    {
        var k = y - FloorLayer - 1;
        var along0 = north ? x : z;
        return (face, a, d) =>
        {
            var lit = face == South ? 0 : -1;
            if (face == Top) return y == TopLayer ? C(1, 2) : C(14, 7);
            byte c;
            if (k < 0) c = C(1, 2);
            else if (k == 0) c = d < 2 ? C(1, 9) : d < 3 ? C(1, 3) : C(1, 6);            // the skirting, its top lit
            else if (k <= 3)
            {
                // upright boards 12 wide, a dark groove and a lit edge; the rail across the top of the dado
                if (k == 3 && d < 3) c = C(1, 10);
                else if (k == 3 && d < 5) c = C(1, 4);
                else if (k == 3 && d > 18) c = C(1, 3);
                else
                {
                    var ga = a + ((along0 & 1) == 1 ? 48 : 0);
                    var bu = ga % 12;
                    c = bu < 0.9f ? C(1, 3) : bu < 1.8f ? C(1, 9) : C(1, 6 + (int)(Hash((int)(ga / 12), 3) % 3));
                }
            }
            else if (k <= 12)
            {
                // ashlar: a course a layer high, stones a cell long, each course's joints half a stone along; each stone its own tone,
                // its top edge lit (the light from over the room), a dark joint under it
                var ga = a + (along0 & 1) * 48 + (k & 1) * 24;
                var stone = (int)(ga / 48);
                var su = ga % 48;
                if (d < 1.2f || d > 19.5f || su < 1.2f) c = C(14, 3);
                else
                {
                    var tone = (int)(Hash(stone % 2 + k * 31, k) % 4);
                    c = C(14, 6 + tone);
                    if (d < 3) c = C(14, 9 + Math.Min(tone, 3));
                    else if (Hash((int)(su / 5) + stone * 7, (int)(d / 4) + k * 3) % 13 == 0) c = C(14, 5 + tone / 2);
                }
                // (higher up the stone darker: the tower's dim height)
                if (k >= 10) c = Step(c, -1);
            }
            else if (k == 13) c = d < 2 ? C(1, 8) : d > 18 ? C(1, 2) : C(1, 5 + (int)(Hash((int)((a + (along0 & 1) * 48) / 9), (int)(d / 6)) % 2));
            else c = C(1, 2);
            return Step(c, lit);
        };
    }

    // over the door's gap: an oak lintel, its pegs
    private static Func<ArcadeCarpet.BrickFace, float, float, byte> Lintel(int odd) => (face, a, d) =>
    {
        if (face == Top) return C(14, 7);
        var lit = face == South ? 0 : -1;
        var ga = a + odd * 48;
        if (d > 15) return Step(C(1, 3), lit);
        if (MathF.Abs(ga % 32 - 16) < 2 && MathF.Abs(d - 8) < 2) return Step(C(1, 3), lit);
        return Step(C(1, d < 2 ? 9 : 6 + (int)(Hash((int)(ga / 8), (int)(d / 5)) % 2)), lit);
    };

    // seen through the door's gap: the day outside -- grass at the foot (Beacon Head's turf), the sky over it pale towards the ground
    private static Func<ArcadeCarpet.BrickFace, float, float, byte> Day(int k, int odd) => (face, a, d) =>
    {
        if (face == Top) return C(8, 8);
        var h = k * 20 + d;
        if (h < 4) return C(8, 7 + (int)(Hash((int)(a / 3) + odd * 16, (int)d) % 3));
        if (h < 12) return C(8, 9 + (int)(Hash((int)(a / 2) + odd * 24, (int)d) % 2));
        return C(12, Math.Clamp(13 - (int)((h - 12) / 18), 8, 13));
    };

    // the rim along the open sides: grey stone, capped in oak. `level` 0 its top layer, 1 and 2 under it
    private static Func<ArcadeCarpet.BrickFace, float, float, byte> Rim(int level, bool south, bool east, int x, int z) => (face, a, b) =>
    {
        if (face == Top) return level == 0 ? (a < 5 || b < 5 ? C(1, 9) : C(1, 7)) : C(14, 5);
        var lit = face == South ? 0 : -2;
        if (level == 0 && b < 5) return Step(b < 1.5f ? C(1, 9) : C(1, 6), lit);
        var along = a + (face == South ? x & 1 : z & 1) * 48 + (level & 1) * 24;
        var c = along % 48 < 1.5f || b > 19 ? C(14, 3) : C(14, 6 + (int)(Hash((int)(along / 48), level + (x & 1) + (z & 1)) % 3));
        return Step(c, lit - level);
    };
}

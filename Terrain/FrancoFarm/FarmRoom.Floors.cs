namespace LBAAssembler.Terrain.FrancoFarm;

// The farm's floors and rims, painted brick by brick (ArcadeCarpet.PaintBrick: the top by (u, v) 0-48 from its back corner -- u along x,
// v along z -- a side by (along, down)). In the interiors' palette (RESS.HQR 42): ramp 1 the earth browns, 3 the greys, 4 the reds, 5 the
// red-browns, 6 the straw golds, 14 the warm greys.
//   - Each floor's cells say their ground and rise (Cell: the floors' own GrowGround, OwlGround, AntGround; the lift's LiftGround first);
//     a ground's pattern repeats over a tile of 2 by 2 cells (the cell's place in it, x & 1 and z & 1), so it doesn't repeat cell by cell.
//   - Relief, so the floor doesn't read flat: joints sunk (a dark groove, its lip lit on the far side), boards and tiles each a shade of
//     their own, a raised cell's sides lit on the south face and in shade on the east (as the game's own bricks are).
//   - Light: each floor's glows (Glow: a lamp's pool, its reach and its strength in ramp steps) brighten the cells under them, the floor
//     a step darker away from them and darker still along the back walls; a cell's shade between whole steps is dithered (a 4 by 4 Bayer
//     pattern), so a pool fades out instead of stepping.
internal static partial class FarmRoom
{
    private static readonly ArcadeCarpet.BrickFace Top = ArcadeCarpet.BrickFace.Top, South = ArcadeCarpet.BrickFace.South;

    public enum Ground
    {
        Concrete,   // washed concrete slabs, 2 cells square, sunk joints
        Straw,      // straw strewn on packed earth
        Soil,       // dark tilled soil in ridges
        Tiles,      // white glazed tiles, grey grout (the dairy's)
        Planks,     // boards along x, gaps between
        Grating,    // steel grating over the dark
        Rubber,     // black studded rubber matting
        Dung,       // the ants' muck, wet and lumpy
        Gravel,     // grey-brown gravel
        Brick,      // red brick courses (a raised bed's or a plinth's sides)
        Checker,    // steel checker plate
        Water,      // dark still water (a tank's, a channel's)
        Hazard,     // yellow and black stripes: the floor at the head of a stairwell's steps
    }
    // A cell of a floor: its ground on top, its rise in layers over (or under) the floor's main level, its sides' ground (null: its top's)
    public readonly record struct Cell(Ground Top, int Rise = 0, Ground? Side = null);
    // A pool of light on a floor: its middle (units), its reach (units), its strength at the middle (ramp steps)
    public readonly record struct Glow(int X, int Z, int Reach, float Steps = 2);

    // A floor's cell: the lift's (its corner's), else the floor's own, else washed concrete at the main level; never sunk at the room's
    // edges (the walls and rims have nothing under the floor's level), never off the main level before an opening; a stairwell's cells
    // (FarmRoom.WellPart) the pit's floor
    public static Cell CellOf(Level level, int x, int z)
    {
        if (WellPart(level, x, z) >= 0) return new Cell(Ground.Concrete, -WellFlights, Ground.Brick);
        var cell = (level == Level.Field ? null : LiftGround(level, x, z)) ??
                   (level switch { Level.Grow => GrowGround(x, z), Level.Owls => OwlGround(x, z), Level.Field => FieldGround(x, z), _ => AntGround(x, z) }) ?? new Cell(Ground.Concrete);
        var rise = Math.Clamp(cell.Rise, MinRise, MaxRise);
        if (rise < 0 && (x == RoomX0 || x == RoomX1 || z == RoomZ0 || z == RoomZ1)) rise = 0;
        if (BeforeAnOpening(level, x, z)) rise = 0;
        // (the cells at the head of a stairwell's steps striped, plain to see from across the room -- the user, 2026-12-11: "I found the
        // stairway down from the first scene, it's just not very obvious, we need to improve it")
        if (z == WellHeadCellZ - 1 && OpeningsOf(level).Any(o => o.What == Opening.StairsDown && x >= o.CellX && x < o.CellX + WellAcross))
            return new Cell(Ground.Hazard, 0, cell.Side ?? Ground.Concrete);
        // (the pit's west side, the one the camera sees: the floor's edge there on a retaining wall of brick)
        if (rise == 0 && OpeningsOf(level).Any(o => o.What == Opening.StairsDown && x == o.CellX - 1) && WellPart(level, x + 1, z) >= 0)
            return cell with { Rise = 0, Side = Ground.Brick };
        return cell with { Rise = rise };
    }

    private static IEnumerable<Glow> GlowsOf(Level level) => level == Level.Field ? FieldGlows
        : DoorwayGlows(level).Concat(LiftGlows(level)).Concat(level switch { Level.Grow => GrowGlows.Concat(FieldGateGlows), Level.Owls => OwlGlows, _ => AntGlows });

    // Each cell's shade in ramp steps (-2 to 2): a step under the ground's own colours, the glows' pools over it, darker along the back
    // walls
    private static float[,] LightMap(Level level)
    {
        var glows = GlowsOf(level).ToList();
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
                map[x, z] = Math.Clamp(s, -2, 2);
            }
        return map;
    }

    private static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
    // a colour moved by whole steps along its ramp, kept on it (1-15: step 0 is the ramp's black)
    private static byte Step(int colour, int steps) => (byte)(colour / 16 * 16 + Math.Clamp(colour % 16 + steps, 1, 15));

    // A cell's brick: its key (the same painting, the same block) and its painting. `down` 0 the cell's top brick (its top its ground's,
    // its sides its side's), more the bricks under it (all side); `shade` the cell's light in steps (in half steps; a half dithered)
    private static (string Key, Func<ArcadeCarpet.BrickFace, float, float, byte> Paint) Paint(Cell cell, int px, int pz, int down, float shade)
    {
        var q = (int)MathF.Round(shade * 2);
        var side = cell.Side ?? cell.Top;
        var key = down == 0 ? $"{cell.Top}/{side}{px}{pz}q{q}" : $"{side}{px}{pz}d{Math.Min(down, 2)}q{q}";
        int whole = (int)MathF.Floor(q / 2f), frac = q - whole * 2;
        return (key, (face, a, b) =>
        {
            // (the step: the whole part, one more where the Bayer pattern's threshold is under the fraction)
            var i = ((int)b & 3) * 4 + ((int)a & 3);
            var steps = whole + (Bayer[i] < frac * 8 ? 1 : 0);
            if (face == Top && down == 0) return Step(TopOf(cell.Top, a, b, px, pz), steps);
            // (the sides: the south face lit, the east in shade; deeper bricks darker; a raised cell's top edge a lit lip)
            var c = SideOf(side, face, a, b, px, pz, down);
            var lit = face == South ? 0 : -2;
            if (down == 0 && b < 1.5f) lit += 2;
            return Step(c, Math.Min(steps, 0) + lit - Math.Min(down, 2));
        });
    }

    private static uint Hash(int a, int b)
    {
        unchecked
        {
            var h = (uint)(a * 374761393 + b * 668265263);
            h = (h ^ (h >> 13)) * 1274126177;
            return h ^ (h >> 16);
        }
    }

    // ---- the grounds' tops: (u, v) 0-48 across the cell (u along x, v along z), (px, pz) its place in the 2 by 2 tile
    private static byte TopOf(Ground g, float u, float v, int px, int pz)
    {
        // (the tile's coordinates: 0-96 across the 2 by 2 cells)
        float tu = u + px * 48, tv = v + pz * 48;
        switch (g)
        {
            case Ground.Concrete:
            {
                // slabs a tile square: the joint along the tile's west and north edges sunk (dark), its far lip lit; a slab's tone its own,
                // a fine speckle, a stain here and there
                if (tu < 1.4f || tv < 1.4f) return 3 * 16 + 3;
                if (tu < 2.6f || tv < 2.6f) return 3 * 16 + 9;
                var slab = (int)(Hash(px, pz) % 3);
                var h = Hash((int)tu, (int)tv);
                if (Hash((int)(tu / 9), (int)(tv / 7)) % 37 == 0) return 14 * 16 + 5;
                return (h % 23) switch { 0 => 3 * 16 + 5, 1 => 3 * 16 + 9, 2 => 14 * 16 + 7, _ => (byte)(3 * 16 + 6 + (slab == 2 ? 1 : 0)) };
            }
            case Ground.Straw:
            {
                // short stalks lying one way on half the tile's cells, the other way on the rest, in four golds over shadowed gaps
                var across = (px ^ pz) == 0;
                var (a, b) = across ? (u, v) : (v, u);
                var h = Hash((int)(a / 2) + px * 24 + pz * 97, (int)((b + (int)(a / 2) * 3) / 7) + pz * 7);
                return (h % 16) switch
                {
                    0 => 1 * 16 + 3,
                    1 => 6 * 16 + 5,
                    2 or 3 => 6 * 16 + 7,
                    4 or 5 or 6 => 6 * 16 + 8,
                    7 or 8 or 9 or 10 => 6 * 16 + 9,
                    11 or 12 => 6 * 16 + 10,
                    _ => 6 * 16 + 11,
                };
            }
            case Ground.Soil:
            {
                // ridges along x, 12 across: each ridge's north slope lit, its furrow dark; clods; a pale stone
                var r = tv % 12;
                if (Hash((int)tu, (int)tv) % 71 == 0) return 14 * 16 + 7;
                var clod = Hash((int)(tu / 3), (int)(tv / 3)) % 4;
                if (r < 2) return 1 * 16 + 2;
                if (r < 6) return (byte)(1 * 16 + 5 + (clod == 0 ? 1 : 0));
                if (r < 10) return (byte)(1 * 16 + 4 - (clod == 1 ? 1 : 0));
                return 1 * 16 + 3;
            }
            case Ground.Tiles:
            {
                // tiles 12 square, grout between; each tile's back edges lit and front edges shaded (glazed and slightly domed)
                float a = tu % 12, b = tv % 12;
                if (a < 1 || b < 1) return 3 * 16 + 7;
                if (a < 2 || b < 2) return 3 * 16 + 13;
                if (a > 10.5f || b > 10.5f) return 3 * 16 + 10;
                return (byte)(3 * 16 + 11 + (Hash((int)(tu / 12), (int)(tv / 12)) % 5 == 0 ? 1 : 0));
            }
            case Ground.Planks:
            {
                // boards 8 wide along x, a gap between; each board's own tone; the grain; nails at the board ends
                var row = (int)(tv / 8);
                var b = tv % 8;
                if (b < 1) return 6 * 16 + 1;
                if (b < 1.8f) return 6 * 16 + 7;
                var offset = Hash(row, 7) % 48;
                var along = (tu + offset) % 48;
                if (along < 1) return 6 * 16 + 1;
                if ((along > 2 && along < 3.2f) && (b > 2.5f && b < 3.5f || b > 5.5f && b < 6.5f)) return 3 * 16 + 9;
                var tone = (int)(Hash(row, (int)((tu + offset) / 48)) % 3);
                var grain = Hash((int)(along / 6), (int)(b * 2)) % 5 == 0 ? -1 : 0;
                return (byte)(6 * 16 + 4 + tone + grain);
            }
            case Ground.Grating:
            {
                // bars every 6 along both ways over the dark; each bar's top edge lit
                float a = tu % 6, b = tv % 6;
                if (a < 1.5f || b < 1.5f) return a < 0.6f || b < 0.6f ? (byte)(3 * 16 + 10) : (byte)(3 * 16 + 7);
                return 3 * 16 + 1;
            }
            case Ground.Rubber:
            {
                // black matting, raised round studs 6 apart (their back half lit)
                float a = tu % 6 - 3, b = tv % 6 - 3;
                var d = a * a + b * b;
                if (d < 2.2f) return a + b < 0 ? (byte)(3 * 16 + 5) : (byte)(3 * 16 + 3);
                return 3 * 16 + 2;
            }
            case Ground.Dung:
            {
                // lumps in dark browns, their wet tops glinting, the odd straw
                var h = Hash((int)(tu / 4), (int)(tv / 4));
                float a = tu % 4 - 2, b = tv % 4 - 2;
                if (Hash((int)tu, (int)(tv / 3)) % 41 == 0) return 6 * 16 + 8;
                if (h % 3 == 0 && a * a + b * b < 2) return a + b < -0.5f ? (byte)(1 * 16 + 7) : (byte)(1 * 16 + 4);
                return (byte)(1 * 16 + 2 + h % 2);
            }
            case Ground.Gravel:
            {
                var h = Hash((int)(tu / 2), (int)(tv / 2));
                return (h % 7) switch { 0 => 1 * 16 + 5, 1 => 14 * 16 + 8, 2 => 14 * 16 + 4, 3 => 3 * 16 + 6, _ => 14 * 16 + 6 };
            }
            case Ground.Brick:
            {
                // a brick paving, courses of 8 along x, each course's joints a half brick on
                var row = (int)(tv / 8);
                float b = tv % 8, a = (tu + (row % 2) * 8) % 16;
                if (b < 1 || a < 1) return 14 * 16 + 5;
                return (byte)(5 * 16 + 4 + Hash(row, (int)((tu + (row % 2) * 8) / 16)) % 3);
            }
            case Ground.Hazard:
            {
                // stripes 8 wide at 45 degrees, yellow and near black; a steel lip along the cell's south edge, where the steps drop away
                if (v > 45f) return 3 * 16 + 9;
                return ((int)((tu + tv) / 8) & 1) == 0 ? (byte)(6 * 16 + 9) : (byte)(3 * 16 + 2);
            }
            case Ground.Checker:
            {
                // checker plate: raised diamonds in two directions on a steel ground
                float a = tu % 8, b = tv % 8;
                var first = (int)(tu / 8 + tv / 8) % 2 == 0;
                var along = first ? Math.Abs(a - b) : Math.Abs(a + b - 8);
                if (along < 1.2f && a > 1.5f && a < 6.5f) return first ? (byte)(3 * 16 + 10) : (byte)(3 * 16 + 4);
                return 3 * 16 + 7;
            }
            default:
            {
                // still dark water: ripples of lighter teal now and then
                var h = Hash((int)(tu / 6), (int)(tv / 2));
                return h % 9 == 0 ? (byte)(10 * 16 + 4) : (byte)(10 * 16 + 2);
            }
        }
    }

    // ---- the grounds' sides: `a` along the face 0-48, `d` down it 0-~20; `down` the brick's place under the cell's top
    private static byte SideOf(Ground g, ArcadeCarpet.BrickFace face, float a, float d, int px, int pz, int down)
    {
        var along = a + (face == South ? px : pz) * 48;
        switch (g)
        {
            case Ground.Tiles:
                // tiles 12 square up the face, grout between
                return along % 12 < 1 || d % 8 < 0.8f ? (byte)(3 * 16 + 7) : (byte)(3 * 16 + 11);
            case Ground.Brick:
            {
                var row = (int)(d / 5) + down * 4;
                var x = (along + (row % 2) * 8) % 16;
                if (d % 5 < 0.9f || x < 1) return 14 * 16 + 5;
                return (byte)(5 * 16 + 5 + Hash(row, (int)((along + (row % 2) * 8) / 16)) % 2);
            }
            case Ground.Planks:
                // boards on end: dark gaps every 8 along, the end grain
                return along % 8 < 1 ? (byte)(6 * 16 + 1) : (byte)(6 * 16 + 4 + (Hash((int)(along / 8), down) % 2));
            case Ground.Soil:
            case Ground.Dung:
                return (byte)(1 * 16 + 3 + Hash((int)(along / 3), (int)(d / 3)) % 2);
            case Ground.Straw:
                return d < 3 ? (byte)(6 * 16 + 7) : (byte)(1 * 16 + 4);
            case Ground.Grating:
            case Ground.Checker:
                // a steel channel's face: a lit top flange, the web, bolts
                if (d < 2.5f) return 3 * 16 + 9;
                if (along % 16 > 7 && along % 16 < 9 && d > 8 && d < 10) return 3 * 16 + 10;
                return 3 * 16 + 6;
            case Ground.Rubber:
                return d < 2 ? (byte)(3 * 16 + 4) : (byte)(3 * 16 + 2);
            case Ground.Water:
                return 10 * 16 + 1;
            default:
                // concrete (and gravel's kerb): a lit arris at the top, the face, the shuttering's lines every 12 down, a stain
                if (d < 1.5f) return 3 * 16 + 9;
                if ((d + down * 20) % 12 < 0.8f) return 3 * 16 + 4;
                return Hash((int)(along / 5), (int)(d / 4) + down * 9) % 19 == 0 ? (byte)(14 * 16 + 5) : (byte)(3 * 16 + 6);
        }
    }

    // The rim along the open sides: the cavern's rock, a low ridge a layer over the floor. `level` 0 its top layer (its top rock lit, its
    // face craggy), 1 and 2 under it (the rock's face darker, the foot near black)
    private static Func<ArcadeCarpet.BrickFace, float, float, byte> Rim(int level, bool south, bool east) => (face, a, b) =>
    {
        var h = Hash((int)(a / 4) + level * 13 + (south ? 7 : 0), (int)(b / 3) + (east ? 5 : 0));
        if (face == Top) return (h % 4) switch { 0 => 1 * 16 + 6, 1 => 1 * 16 + 7, 2 => 14 * 16 + 5, _ => 1 * 16 + 5 };
        var shade = level == 0 ? 4 : level == 1 ? 3 : 2;
        if (level == 0 && b < 2) return (byte)(1 * 16 + 7);
        return (byte)(1 * 16 + shade - (int)(h % 2));
    };
}

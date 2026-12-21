using System;
using System.Collections.Generic;
using System.Linq;

namespace LBAAssembler.Terrain.DottieCave;

// Dottie's caves, painted brick by brick (ArcadeCarpet.PaintBrick: a brick's top by (u, v) 0-48 from its back corner -- u along x, v along
// z -- a side by (along, down)), in the interiors' palette (RESS 42): ramp 14 the sandstone's warm greys, 2 its tans and the sand's creams,
// 1 the boards' browns and 6 their golds, 4 the camp's rug's reds, 10 the sea's teals, 8 the weed on the wet rock.
//   - Each cell says its ground (CellOf); a ground's pattern repeats over 2 by 2 cells.
//   - The grotto: sandstone flags worn smooth, sand blown in from the mouth over them towards the causeway, the causeway's rock wet and
//     weeded, the sea beyond the rims; boards in the doorway and the tunnel to the camp.
//   - The camp: packed sand, boards along the north wall where her chest and stove stand, a red rug under the map table.
//   - The walls: sandstone in beds, tan and grey, a dark seam between, darker up into the roof.
//   - Light: the lanterns' pools of it, warm, the daylight down the grotto's causeway, the stove's glow; a cell's shade between whole
//     steps of its ramp dithered, so the pools fade out.
internal static partial class DottieCaves
{
    private static readonly ArcadeCarpet.BrickFace Top = ArcadeCarpet.BrickFace.Top, South = ArcadeCarpet.BrickFace.South;

    public enum Floor { Slab, Sand, Causeway, Boards, Rug, Sea, Dark, Rock }
    // (a rug's cell: where it is in the rug -- the rug is drawn whole, not as a tile)
    public readonly record struct Cell(Floor Top, Floor? Side = null, int Rx = 0, int Rz = 0);
    // a pool of light on the floor: its middle and reach (units), its strength at the middle (ramp steps)
    public readonly record struct Glow(int X, int Z, int Reach, float Steps = 2);

    private static bool In((int X0, int X1, int Z0, int Z1) a, int x, int z) => x >= a.X0 && x <= a.X1 && z >= a.Z0 && z <= a.Z1;
    // the camp's rug (under the map table and its chair) and its boards (along the north wall, before the chest and the stove)
    public static readonly (int X0, int X1, int Z0, int Z1) CampRug = (19, 23, 21, 26), CampBoards = (22, 33, 18, 19);

    public static Cell CellOf(Plan p, int x, int z)
    {
        if (p.Scene == Grotto)
        {
            // (sand blown in from the mouth: thick by the causeway, in drifts along the rims, none by the valve wall)
            var fromMouth = MathF.Sqrt(MathF.Pow((x - (p.PassX0 + p.PassX1) / 2f) * 1.2f, 2) + MathF.Pow(p.Z1 + 1 - z, 2));
            var drift = fromMouth + 1.4f * MathF.Sin(x * 0.9f + z * 0.4f) + (Hash(x, z) % 3);
            if (drift < 5.5f || z == p.Z1 && Hash(x, 7) % 3 != 0) return new Cell(Floor.Sand);
            return new Cell(Floor.Slab);
        }
        if (In(CampRug, x, z)) return new Cell(Floor.Rug, null, x - CampRug.X0, z - CampRug.Z0);
        if (In(CampBoards, x, z)) return new Cell(Floor.Boards);
        return new Cell(Floor.Sand);
    }

    private static IEnumerable<Glow> Glows(Plan p)
    {
        foreach (var t in p.Scene == Grotto ? GrottoThings() : CampThings())
            if (t.Generic == DottieCaveProps.Lantern)
            {
                // (the lamp hangs 260 out from its post, the way it is turned)
                var (dx, dz) = (t.Beta / 1024 % 4) switch { 0 => (0, 260), 1 => (260, 0), 2 => (0, -260), _ => (-260, 0) };
                yield return new Glow(t.X + dx, t.Z + dz, 2600, 2.2f);
            }
        if (p.Scene == Grotto)
        {
            yield return new Glow(p.PassMidX, p.SouthEdge + 1500, 3200, 2.4f);
            yield return new Glow(BoilerAt.X, BoilerAt.Z + 300, 1500, 1f);
        }
        else
        {
            yield return new Glow(16100, CampPlan.NorthFace + 700, 1700, 1.8f);
            yield return new Glow(ChestAt.X, ChestAt.Z + 600, 1600, 1f);
            yield return new Glow(p.PassMidX, p.SouthEdge + 800, 2000, 1.2f);
        }
    }

    // each cell's shade in ramp steps (-2 to 2): a step and a half under the ground's own colours, the glows over it, darker along the back
    // walls
    private static float[,] LightMap(Plan p)
    {
        var glows = Glows(p).ToList();
        var map = new float[Size, Size];
        for (var z = 0; z < Size; z++)
            for (var x = 0; x < Size; x++)
            {
                float cx = x * 512 + 256, cz = z * 512 + 256, s = -1.5f;
                foreach (var g in glows)
                {
                    var d = MathF.Sqrt((cx - g.X) * (cx - g.X) + (cz - g.Z) * (cz - g.Z));
                    if (d < g.Reach) { var t = 1 - d / g.Reach; s += g.Steps * t * t * (3 - 2 * t); }
                }
                if (z == p.Z0 || x == p.X0) s -= 0.5f;
                map[x, z] = Math.Clamp(s, -2, 2);
            }
        return map;
    }

    private static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
    // a colour moved by whole steps along its ramp, kept on it (1-15); row 15's specials are left as they are
    private static byte Step(int colour, int steps) => colour >= 240 ? (byte)colour : (byte)(colour / 16 * 16 + Math.Clamp(colour % 16 + steps, 1, 15));

    private static uint Hash(int a, int b)
    {
        unchecked
        {
            var h = (uint)(a * 374761393 + b * 668265263);
            h = (h ^ (h >> 13)) * 1274126177;
            return h ^ (h >> 16);
        }
    }

    // A cell's brick: its key (the same painting, the same block) and its painting; `down` 0 the cell's top brick, more under it; `shade`
    // the cell's light in steps
    private static (string Key, Func<ArcadeCarpet.BrickFace, float, float, byte> Paint) Paint(Cell cell, int px, int pz, int down, float shade)
    {
        var q = (int)MathF.Round(shade * 2);
        var side = cell.Side ?? Floor.Rock;
        var key = down == 0 ? (cell.Top == Floor.Rug ? $"Rug{cell.Rx},{cell.Rz}q{q}" : $"{cell.Top}/{side}{px}{pz}q{q}") : $"{side}{px}{pz}d{Math.Min(down, 2)}q{q}";
        int whole = (int)MathF.Floor(q / 2f), frac = q - whole * 2;
        return (key, (face, a, b) =>
        {
            var i = ((int)b & 3) * 4 + ((int)a & 3);
            var steps = whole + (Bayer[i] < frac * 8 ? 1 : 0);
            if (face == Top && down == 0) return Step(cell.Top == Floor.Rug ? RugAt(a, b, cell.Rx, cell.Rz) : TopOf(cell.Top, a, b, px, pz), steps);
            var c = SideOf(side, face, a, b, px, pz, down);
            var lit = face == South ? 0 : -2;
            if (down == 0 && b < 1.5f) lit += 2;
            return Step(c, Math.Min(steps, 0) + lit - Math.Min(down, 2));
        });
    }

    // ---- the grounds' tops: (u, v) 0-48 across the cell, (px, pz) its place in the 2 by 2 tile
    private static byte TopOf(Floor g, float u, float v, int px, int pz)
    {
        float tu = u + px * 48, tv = v + pz * 48;
        switch (g)
        {
            case Floor.Slab:
            {
                // sandstone flags, worn smooth: joints along a warped lattice, sand in them; each flag its own tone, its far lip lit, a
                // ripple of the stone's bedding across it
                var wu = tu + 3 * MathF.Sin(tv * 0.11f + px) + 2 * MathF.Sin(tv * 0.27f);
                var wv = tv + 3 * MathF.Sin(tu * 0.13f + pz * 2) + 2 * MathF.Sin(tu * 0.23f + 1);
                float ju = wu % 32, jv = wv % 24;
                var joint = Math.Min(ju, jv);
                if (joint < 1.2f) return 14 * 16 + 2;
                if (joint < 2.2f) return 2 * 16 + 5;
                if (ju > 30.6f || jv > 22.6f) return 14 * 16 + 9;
                var flag = (int)(Hash((int)(wu / 32) + px * 3, (int)(wv / 24) + pz * 5) % 3);
                var h = Hash((int)tu, (int)tv);
                if (h % 29 == 0) return 14 * 16 + 4;
                var bed = (wu * 0.3f + wv * 0.8f + 2 * MathF.Sin(wu * 0.2f)) % 11;
                return (byte)(14 * 16 + 6 + flag + (bed < 1.4f ? -1 : 0) + (h % 13 == 0 ? 1 : 0));
            }
            case Floor.Sand:
            {
                // blown sand: ripples across it (their lee shadowed, their crests lit), grains here and there
                var r = (tu * 0.35f + tv + 3 * MathF.Sin(tu * 0.15f + px) + 2 * MathF.Sin(tv * 0.09f)) % 9;
                var h = Hash((int)tu, (int)tv);
                if (h % 23 == 0) return 2 * 16 + 4;
                if (h % 37 == 0) return 14 * 16 + 5;
                if (r < 1.2f) return 2 * 16 + 9;
                if (r < 2.4f) return 2 * 16 + 4;
                return (byte)(2 * 16 + 6 + (r > 6 ? 1 : 0));
            }
            case Floor.Causeway:
            {
                // the causeway's rock, wet from the sea: dark worn stone, puddles glinting, weed at its edges
                var h = Hash((int)(tu / 4), (int)(tv / 3));
                float a = tu % 4, b = tv % 3;
                var edge = Math.Min(u, 48 - u);
                if (edge < 3 + 2 * MathF.Sin(tv * 0.4f) && (px == 0 && u < 24 || px == 1 && u > 24)) return (byte)(8 * 16 + 3 + Hash((int)tu, (int)tv) % 2);
                var pool = MathF.Sin(tu * 0.17f + 1) + MathF.Sin(tv * 0.13f + 2 * MathF.Sin(tu * 0.05f));
                if (pool > 1.4f) return (byte)(Hash((int)tu, (int)tv) % 7 == 0 ? 11 * 16 + 11 : 11 * 16 + 6);
                return (byte)(14 * 16 + 4 + h % 3 + (a + b < 2 ? 1 : 0));
            }
            case Floor.Boards:
            {
                // boards along z, 12 wide, dark joints, a nail where they cross the bearers
                var col = (int)(tu / 12);
                var a = tu % 12;
                if (a < 1.2f) return 1 * 16 + 2;
                if (a < 2) return 6 * 16 + 8;
                var along = (tv + Hash(col, 3) % 48) % 48;
                if (along < 1) return 1 * 16 + 3;
                if (tv % 24 > 11 && tv % 24 < 12.6f && a > 5 && a < 6.6f) return 3 * 16 + 4;
                var tone = (int)(Hash(col, (int)((tv + Hash(col, 3) % 48) / 48)) % 3);
                return (byte)(1 * 16 + 7 + tone + (Hash((int)(a * 2), (int)(along / 5)) % 7 == 0 ? -1 : 0));
            }
            case Floor.Sea:
            {
                // the sea come in under the rock: teal, ripples running in from the mouth, flecks of foam
                var r = (tv + 4 * MathF.Sin(tu * 0.13f + pz) + 2 * MathF.Sin(tu * 0.31f)) % 11;
                var h = Hash((int)(tu / 3), (int)(tv / 2));
                if (h % 41 == 0) return 3 * 16 + 14;
                if (r < 1.3f) return 10 * 16 + 10;
                if (r < 2.4f) return 10 * 16 + 8;
                return (byte)(10 * 16 + 5 + (r > 8 ? -1 : 0) + (h % 7 == 0 ? 1 : 0));
            }
            case Floor.Dark:
            {
                var h = Hash((int)(tu / 3), (int)(tv / 3));
                return (byte)(14 * 16 + 1 + h % 2);
            }
            default:
            {
                // rough rock: lumps, each lit on its far side
                var h = Hash((int)(tu / 5), (int)(tv / 4));
                float a = tu % 5, b = tv % 4;
                if (Hash((int)tu, (int)tv) % 37 == 0) return 14 * 16 + 2;
                return (byte)(14 * 16 + 5 + h % 3 + (a + b < 2.5f ? 1 : 0));
            }
        }
    }

    // the camp's rug, red over its 5 by 6 cells: a gold border, a blue line inside it, diamonds down its field; (rx, rz) the cell's place in it
    private static byte RugAt(float u, float v, int rx, int rz)
    {
        float ru = rx * 48 + u, rv = rz * 48 + v;
        float wu = (CampRug.X1 - CampRug.X0 + 1) * 48, wv = (CampRug.Z1 - CampRug.Z0 + 1) * 48;
        var edge = Math.Min(Math.Min(ru, wu - ru), Math.Min(rv, wv - rv));
        // (the fringe at its two short ends, the border, the line, the field)
        if ((rv < 4 || rv > wv - 4) && (int)ru % 3 == 0) return 2 * 16 + 9;
        if (edge < 4) return 2 * 16 + 7;
        if (edge < 12) return (byte)(((int)(ru + rv) / 4 % 2 == 0) ? 6 * 16 + 9 : 6 * 16 + 7);
        if (edge < 15) return 12 * 16 + 5;
        // diamonds down the middle, a smaller one either side
        float mu = wu / 2, mv = rv % 72 - 36;
        var d = MathF.Abs(ru - mu) / 1.1f + MathF.Abs(mv);
        if (d < 10) return 6 * 16 + 10;
        if (d < 15) return 12 * 16 + 6;
        if (d < 19) return 4 * 16 + 2;
        var side = MathF.Abs(MathF.Abs(ru - mu) - wu * 0.3f) + MathF.Abs((rv + 36) % 72 - 36);
        if (side < 9) return 2 * 16 + 9;
        return (byte)(4 * 16 + 5 + (Hash((int)ru / 2, (int)rv / 2) % 9 == 0 ? -1 : 0));
    }

    // ---- the grounds' sides: `a` along the face 0-48, `d` down it; `down` the brick's place under the cell's top
    private static byte SideOf(Floor g, ArcadeCarpet.BrickFace face, float a, float d, int px, int pz, int down)
    {
        var along = a + (face == South ? px : pz) * 48;
        switch (g)
        {
            case Floor.Boards:
                if (d < 3) return (byte)((int)(along / 12) % 2 == 0 ? 1 * 16 + 9 : 1 * 16 + 7);
                return (byte)(1 * 16 + 4 + (Hash((int)(along / 9), (int)d) % 5 == 0 ? -1 : 0));
            default:
            {
                // sandstone in beds: tan and grey by turns, a dark seam between, lumps in them
                var y = d + down * 15 + 2 * MathF.Sin(along * 0.15f);
                var bed = y % 12;
                if (bed < 1.1f) return 14 * 16 + 1;
                var tan = (int)(y / 12) % 2 == 0;
                var h = Hash((int)(along / 6), (int)(y / 4));
                return (byte)((tan ? 2 * 16 + 4 : 14 * 16 + 5) + h % 2 + (bed < 2.4f ? 1 : 0));
            }
        }
    }

    // The walls' sandstone, a column's brick `up` layers over the floor of a wall `high` layers tall there: its beds, darker up into the
    // roof's dark; its top brick's top the rock's own
    private static (string Key, Func<ArcadeCarpet.BrickFace, float, float, byte> Paint) WallPaint(int up, int high, int px)
    {
        var dark = up >= high - 1 ? 3 : up >= high - 3 ? 2 : up >= 4 ? 1 : 0;
        return ($"wall{up % 3}d{dark}{px}", (face, a, b) =>
        {
            if (face == Top) return Step(TopOf(Floor.Rock, a, b, px, 0), -2 - dark);
            var c = SideOf(Floor.Rock, face, a, b, px, px, up % 3);
            return Step(c, (face == South ? 0 : -2) - dark);
        });
    }

    // The rims' rock at the caves' open sides (south and east), from under the floor to a layer over it
    private static Func<ArcadeCarpet.BrickFace, float, float, byte> Rim(int down, bool south, bool east) => (face, a, b) =>
    {
        if (face == Top) return Step(TopOf(Floor.Rock, a, b, south ? 1 : 0, east ? 1 : 0), 0);
        var c = SideOf(Floor.Rock, face, a, b, 0, 0, down);
        return Step(c, (face == South ? 0 : -1) - (down >= 2 ? 1 : 0));
    };
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace LBAAssembler.Terrain.HotSpring;

// The hot spring's cave, painted brick by brick (ArcadeCarpet.PaintBrick: a brick's top by (u, v) 0-48 from its back corner -- u along x,
// v along z -- a side by (along, down)). In the game's own palette: ramp 13 the basalt's mauve greys, 3 its plain greys, 14 the warm
// greys of worn stone, 1 the wood's browns and 6 its golds, 12 the warm pool's blues, 10 the hot pool's turquoise and, at its pale
// end with ramp 11's milky blue-greys and white, the hottest pool's, 5 the lava's reds through orange to cream, row 15's five flame
// colours its white heat.
//   - Each cell says its ground and its rise in layers over (or under) the floor (CellOf); a ground's pattern repeats over 2 by 2 cells.
//   - A pool's cell is its water: the brick its surface, a layer under the floor, with no hold in it -- Twinsen goes through it into the
//     basin (HotSpringRoom.Lay); whole rectangles, as the race file's pool= says them.
//   - Relief: the basalt in cracked slabs, their joints sunk and their far lips lit; the duckboards' slats with gaps between; the pools'
//     water in rings of ripples, paler where the steam lies -- each pool's water a water's colour (the user, 2026-12-13: "Let's have
//     the hot springs be a water colour"), told apart by how pale and how troubled it is: the warm pool deep blue and calm, the hot
//     one turquoise, its ripples closer, the hottest milky and all but white, boiling -- rings of bubbles all over it; the lava in
//     plates of dark crust drifting on the glow.
//   - Light: the lava lights the cave from below -- each Glow a pool of light on the floor, warm; a cell's shade between whole steps of
//     its ramp is dithered, so the pools of light fade out.
internal static partial class HotSpringRoom
{
    private static readonly ArcadeCarpet.BrickFace Top = ArcadeCarpet.BrickFace.Top, South = ArcadeCarpet.BrickFace.South;

    public enum Ground
    {
        Basalt,     // the cave's floor: dark slabs of basalt, cracked
        Wet,        // the same wet, round the pools: darker, glinting
        Boards,     // duckboards: slats along x, gaps between
        Planks,     // the sauna's floor: boards along z, tight
        Reed,       // a woven reed mat
        Warm,       // the warm pool's water: deep blue, calm
        Hot,        // the hot pool's: turquoise, steaming
        Fierce,     // the hottest pool's: milky pale blue, boiling -- bubbles all over it
        Vein,       // basalt with a vein of lava glowing in its cracks
        Lava,       // the lava itself: bright, crusted
        Rock,       // rough rock (the walls, the rims, a plinth)
    }
    // A cell: its ground on top, its rise in layers over (or under) the floor, its sides' ground (null: Rock)
    public readonly record struct Cell(Ground Top, int Rise = 0, Ground? Side = null);
    // A pool of light on the floor: its middle and reach (units), its strength at the middle (ramp steps)
    public readonly record struct Glow(int X, int Z, int Reach, float Steps = 2);

    private static bool In((int X0, int X1, int Z0, int Z1) a, int x, int z) => x >= a.X0 && x <= a.X1 && z >= a.Z0 && z <= a.Z1;
    // (a pool is its whole rectangle -- the engine's water is a rectangle, pool=: no cell of floor in it, no water out of it)
    private static bool Pool((int X0, int X1, int Z0, int Z1) a, int x, int z) => In(a, x, z);
    public static bool Water(int x, int z) => Pool(WarmPool, x, z) || Pool(HotPool, x, z) || Pool(FiercePool, x, z);
    private static bool Beside((int X0, int X1, int Z0, int Z1) a, int x, int z) => In((a.X0 - 1, a.X1 + 1, a.Z0 - 1, a.Z1 + 1), x, z);

    public static Cell CellOf(int x, int z)
    {
        // (the way in: level, the duckboards from the bridge)
        if (z >= DoorCellZ - 1 && z <= DoorCellZ + DoorCells && x >= RoomX1 - 1) return new Cell(z >= DoorCellZ && z < DoorCellZ + DoorCells ? Ground.Boards : Ground.Basalt);
        if (Pool(WarmPool, x, z)) return new Cell(Ground.Warm, -1, Ground.Wet);
        if (Pool(HotPool, x, z)) return new Cell(Ground.Hot, -1, Ground.Wet);
        if (Pool(FiercePool, x, z)) return new Cell(Ground.Fierce, -1, Ground.Vein);
        // the spirit's plinth, a step of rock over the floor
        if (In(Plinth, x, z)) return new Cell(Ground.Rock, 1);
        // the sauna's corner: boards
        if (In(Sauna, x, z)) return new Cell(Ground.Planks);
        // the duckboards: from the bridge west across the cave, north between the pools, a spur to the hottest pool's steps and one
        // past the spirit to the sauna
        if (In(Walk1, x, z) || In(Walk2, x, z) || In(Walk3, x, z) || In(Walk4, x, z)) return new Cell(Ground.Boards);
        if (In(Mat, x, z)) return new Cell(Ground.Reed);
        // round the hottest pool the lava shows in the floor's cracks; round the others the stone is wet
        if (Beside(FiercePool, x, z)) return new Cell(Ground.Vein);
        if (Beside(WarmPool, x, z) || Beside(HotPool, x, z)) return new Cell(Ground.Wet);
        // (a few veins of their own, out on the floor)
        if (Hash(x * 7 + 3, z * 13 + 1) % 23 == 0 && z > RoomZ0 + 3) return new Cell(Ground.Vein);
        return new Cell(Ground.Basalt);
    }

    // the lava's light: under the hottest pool, along the lava at the cave's open sides, and the lamps'
    private static IEnumerable<Glow> Glows
    {
        get
        {
            yield return new Glow((FiercePool.X0 + FiercePool.X1 + 1) * 256, (FiercePool.Z0 + FiercePool.Z1 + 1) * 256, 3600, 3f);
            for (var x = RoomX0 + 3; x <= RoomX1; x += 7) yield return new Glow(x * 512, SouthEdge, 2300, 1.6f);
            for (var z = RoomZ0 + 3; z <= RoomZ1; z += 7) yield return new Glow(EastEdge, z * 512, 2300, 1.6f);
            foreach (var (lx, lz) in Lamps) yield return new Glow(lx, lz, 1900, 1.8f);
            yield return new Glow(EastEdge - 300, DoorZ, 1700, 1.6f);
        }
    }

    // Each cell's shade in ramp steps (-2 to 2): a step under the ground's own colours, the glows over it, darker along the back walls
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
                map[x, z] = Math.Clamp(s, -2, 2);
            }
        return map;
    }

    private static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
    // a colour moved by whole steps along its ramp, kept on it (1-15); row 15's flame colours are left as they are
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

    // A cell's brick: its key (the same painting, the same block) and its painting. `down` 0 the cell's top brick, more the bricks under
    // it (all side); `shade` the cell's light in steps
    private static (string Key, Func<ArcadeCarpet.BrickFace, float, float, byte> Paint) Paint(Cell cell, int px, int pz, int down, float shade)
    {
        var q = (int)MathF.Round(shade * 2);
        var side = cell.Side ?? Ground.Rock;
        // (the lava gives its own light: never shaded down; the hottest pool's water is as pale as it is everywhere -- lit up it would
        // be all white, shaded down no paler than the hot pool's)
        var own = cell.Top is Ground.Lava;
        var milky = cell.Top is Ground.Fierce;
        var key = down == 0 ? $"{cell.Top}/{side}{px}{pz}q{q}" : $"{side}{px}{pz}d{Math.Min(down, 2)}q{q}";
        int whole = (int)MathF.Floor(q / 2f), frac = q - whole * 2;
        return (key, (face, a, b) =>
        {
            var i = ((int)b & 3) * 4 + ((int)a & 3);
            var steps = whole + (Bayer[i] < frac * 8 ? 1 : 0);
            if (face == Top && down == 0) return Step(TopOf(cell.Top, a, b, px, pz), milky ? 0 : own ? Math.Max(steps, 0) : steps);
            var c = SideOf(side, face, a, b, px, pz, down);
            var lit = face == South ? 0 : -2;
            if (down == 0 && b < 1.5f) lit += 2;
            return Step(c, Math.Min(steps, 0) + lit - Math.Min(down, 2));
        });
    }

    // ---- the grounds' tops: (u, v) 0-48 across the cell, (px, pz) its place in the 2 by 2 tile
    private static byte TopOf(Ground g, float u, float v, int px, int pz)
    {
        float tu = u + px * 48, tv = v + pz * 48;
        switch (g)
        {
            case Ground.Basalt:
            case Ground.Wet:
            case Ground.Vein:
            {
                // slabs of no one size: a joint where a warped lattice's lines run, sunk and dark, its far lip lit; each slab a tone of
                // its own, pitted; wet, a tone darker with a glint; veined, the joints glow -- white heat at their middles
                var wu = tu + 5 * MathF.Sin(tv * 0.13f + px) + 3 * MathF.Sin(tv * 0.29f);
                var wv = tv + 5 * MathF.Sin(tu * 0.11f + pz * 2) + 3 * MathF.Sin(tu * 0.31f + 1);
                float ju = wu % 32, jv = wv % 24;
                var joint = Math.Min(ju, jv);
                if (g == Ground.Vein)
                {
                    if (joint < 1.1f) return (byte)(Hash((int)tu / 3, (int)tv / 3) % 3 == 0 ? 15 * 16 + 4 : 15 * 16 + 2);
                    if (joint < 2.4f) return 5 * 16 + 8;
                    if (joint < 3.8f) return 5 * 16 + 4;
                }
                else
                {
                    if (joint < 1.3f) return 13 * 16 + 1;
                    if (joint < 2.4f) return (byte)(g == Ground.Wet ? 13 * 16 + 6 : 13 * 16 + 7);
                }
                var slab = (int)(Hash((int)(wu / 32) + px * 3, (int)(wv / 24) + pz * 5) % 3);
                var h = Hash((int)tu, (int)tv);
                if (g == Ground.Wet)
                {
                    if (h % 29 == 0) return 11 * 16 + 9;
                    return (byte)(13 * 16 + 2 + slab + (h % 11 == 0 ? 1 : 0));
                }
                if (h % 31 == 0) return 13 * 16 + 2;
                if (h % 17 == 0) return 3 * 16 + 5;
                return (byte)(13 * 16 + 3 + slab + (g == Ground.Vein ? 0 : h % 13 == 0 ? 1 : 0));
            }
            case Ground.Boards:
            {
                // slats 8 wide along x, a dark gap between (the wet floor under them); each slat's own tone, its grain, its far edge lit
                var row = (int)(tv / 8);
                var b = tv % 8;
                if (b < 1.6f) return 13 * 16 + 1;
                if (b < 2.6f) return 6 * 16 + 8;
                if (b > 7f) return 1 * 16 + 4;
                var tone = (int)(Hash(row, px + 9) % 3);
                var grain = Hash((int)(tu / 7), row * 5 + (int)(b * 2)) % 6 == 0 ? -1 : 0;
                // (the bearers under them show at the tile's ends: two nails a slat)
                if ((tu % 48 > 5 && tu % 48 < 6.5f) && b > 4 && b < 5.5f) return 3 * 16 + 4;
                return (byte)(1 * 16 + 9 + tone + grain);
            }
            case Ground.Planks:
            {
                // boards 12 wide along z, tight joints, pale scrubbed wood
                var col = (int)(tu / 12);
                var a = tu % 12;
                if (a < 1) return 1 * 16 + 4;
                if (a < 1.8f) return 6 * 16 + 10;
                var along = (tv + Hash(col, 3) % 48) % 48;
                if (along < 1) return 1 * 16 + 5;
                var tone = (int)(Hash(col, (int)((tv + Hash(col, 3) % 48) / 48)) % 3);
                return (byte)(6 * 16 + 6 + tone + (Hash((int)(a * 2), (int)(along / 5)) % 7 == 0 ? -1 : 0));
            }
            case Ground.Reed:
            {
                // a weave: strands over and under, three golds; a dark red border line at the tile's edge
                if (tu < 2 || tv < 2) return 4 * 16 + 5;
                var over = ((int)(tu / 4) + (int)(tv / 4)) % 2 == 0;
                var fine = over ? (int)tu % 4 : (int)tv % 4;
                return (byte)(6 * 16 + (over ? 9 : 7) + (fine == 0 ? -2 : fine == 1 ? 1 : 0));
            }
            case Ground.Warm:
            {
                // deep, still water, blue: wide slow rings of ripples about the tile's middle, a glint here and there
                float dx = tu - 48, dz = tv - 48;
                var r = MathF.Sqrt(dx * dx + dz * dz) + 3 * MathF.Sin(tu * 0.2f) + 2 * MathF.Sin(tv * 0.27f + 1);
                var ring = r % 14;
                var h = Hash((int)(tu / 5), (int)(tv / 2));
                if (h % 37 == 0) return 12 * 16 + 13;
                if (ring < 1.2f) return 12 * 16 + 12;
                if (ring < 2.6f) return 12 * 16 + 10;
                if (ring > 12.4f) return 12 * 16 + 7;
                return (byte)(12 * 16 + 8 + (h % 5 == 0 ? 1 : 0));
            }
            case Ground.Hot:
            {
                // hotter: turquoise, paler, its ripples closer and crossed by a second set from the tile's corner; the steam's pale drift
                // lying across them
                float dx = tu - 48, dz = tv - 48;
                var r = MathF.Sqrt(dx * dx + dz * dz) + 3 * MathF.Sin(tu * 0.2f) + 2 * MathF.Sin(tv * 0.27f + 1);
                var ring = r % 9;
                var cross = (MathF.Sqrt(tu * tu + tv * tv) + 2 * MathF.Sin(tu * 0.31f)) % 17;
                var h = Hash((int)(tu / 5), (int)(tv / 2));
                if (h % 13 == 0) return 11 * 16 + 14;
                if (ring < 1.2f) return 10 * 16 + 15;
                if (ring < 2.4f || cross < 1.2f) return 10 * 16 + 13;
                if (ring > 7.8f) return 10 * 16 + 10;
                return (byte)(10 * 16 + 11 + (h % 4 == 0 ? 1 : 0));
            }
            case Ground.Fierce:
            {
                // the hottest: water still, and plainly water -- milky with the spring's minerals, pale blue all but white, and boiling:
                // bubbles all over it, each a white ring with the water's blue in its middle and a glint on its far side, no two of a
                // size; between them tight ripples running out from the tile's middle, and the milk in pale drifts
                int gu = (int)(tu / 16), gv = (int)(tv / 16);
                var hb = Hash(gu * 5 + 1, gv * 7 + 2);
                if (hb % 4 != 0)
                {
                    float bu = gu * 16 + 5 + hb % 7, bv = gv * 16 + 5 + (hb >> 4) % 7, size = 2.2f + (hb >> 8) % 5 * 0.55f;
                    var d = MathF.Sqrt((tu - bu) * (tu - bu) + (tv - bv) * (tv - bv));
                    if (d < size - 1) return (byte)(tu < bu && tv < bv ? 3 * 16 + 15 : 10 * 16 + 12);
                    if (d < size) return 3 * 16 + 15;
                    if (d < size + 1 && tu + tv > bu + bv) return 10 * 16 + 11;
                }
                float dx = tu - 48, dz = tv - 48;
                var r = MathF.Sqrt(dx * dx + dz * dz) + 3 * MathF.Sin(tu * 0.23f) + 2 * MathF.Sin(tv * 0.19f + 2);
                var ring = r % 7;
                if (ring < 1.1f) return 11 * 16 + 15;
                if (ring > 5.9f) return 10 * 16 + 12;
                // (the milk: soft pale drifts, wide of the ripples, each edged in a dither)
                var drift = MathF.Sin(tu * MathF.PI / 24 + 1) + MathF.Sin(tv * MathF.PI / 16 + 2 * MathF.Sin(tu * MathF.PI / 48));
                if (drift > 1.15f || drift > 0.8f && Bayer[((int)tv & 3) * 4 + ((int)tu & 3)] < 8) return 11 * 16 + 15;
                return 10 * 16 + 14;
            }
            case Ground.Lava:
            {
                // plates of dark crust on the glow: the cracks between them white-hot, the plates' edges red
                var wu = tu + 6 * MathF.Sin(tv * 0.17f) + 2 * MathF.Sin(tv * 0.41f + px);
                var wv = tv + 6 * MathF.Sin(tu * 0.15f + 1) + 2 * MathF.Sin(tu * 0.37f + pz);
                var joint = Math.Min(wu % 19, wv % 15);
                if (joint < 1.5f) return 15 * 16 + 5;
                if (joint < 3f) return 15 * 16 + 3;
                if (joint < 4.6f) return 15 * 16 + 1;
                if (joint < 6f) return 5 * 16 + 7;
                return (byte)(4 * 16 + 4 + Hash((int)(wu / 19), (int)(wv / 15)) % 3);
            }
            default:
            {
                // rough rock: lumps, each lit on its far side, pits
                var h = Hash((int)(tu / 5), (int)(tv / 4));
                float a = tu % 5, b = tv % 4;
                if (Hash((int)tu, (int)tv) % 37 == 0) return 13 * 16 + 1;
                return (byte)(13 * 16 + 3 + h % 3 + (a + b < 2.5f ? 1 : 0));
            }
        }
    }

    // ---- the grounds' sides: `a` along the face 0-48, `d` down it; `down` the brick's place under the cell's top
    private static byte SideOf(Ground g, ArcadeCarpet.BrickFace face, float a, float d, int px, int pz, int down)
    {
        var along = a + (face == South ? px : pz) * 48;
        switch (g)
        {
            case Ground.Wet:
            {
                // a pool's side: wet stone, a pale line of scale where the water stands, dark under it
                if (d < 2.2f) return 14 * 16 + 9;
                if (d < 3.4f) return 13 * 16 + 2;
                return (byte)(13 * 16 + 4 + Hash((int)(along / 6), (int)(d / 3)) % 2);
            }
            case Ground.Vein:
            {
                // the hottest pool's side: basalt, the lava in its cracks, brighter the deeper
                var crack = (along + 3 * MathF.Sin(d * 0.6f)) % 13;
                if (crack < 1.2f) return (byte)(d > 6 ? 15 * 16 + 4 : 15 * 16 + 2);
                if (crack < 2.4f) return 5 * 16 + 7;
                return (byte)(13 * 16 + 4 + Hash((int)(along / 5), (int)(d / 3)) % 2);
            }
            case Ground.Lava:
                return (byte)(d < 2 ? 15 * 16 + 2 : 5 * 16 + 6);
            case Ground.Boards:
            {
                // the bridge's edge: the boards' ends over a heavy beam, the lava's light under it
                if (d < 3) return (byte)((int)(along / 8) % 2 == 0 ? 1 * 16 + 9 : 1 * 16 + 7);
                if (d < 4) return 1 * 16 + 2;
                if (d > 13) return 5 * 16 + 6;
                return (byte)(1 * 16 + 5 + (Hash((int)(along / 9), (int)d) % 5 == 0 ? -1 : 0));
            }
            default:
            {
                // rock in beds: a dark seam every so often, lumps between
                var bed = (d + down * 15 + 2 * MathF.Sin(along * 0.2f)) % 9;
                if (bed < 1.1f) return 13 * 16 + 1;
                var h = Hash((int)(along / 6), (int)((d + down * 15) / 4));
                return (byte)(13 * 16 + 4 + h % 3 + (bed < 2.4f ? 1 : 0));
            }
        }
    }

    // The walls' rock, a column's brick `up` layers over the floor of a wall `high` layers tall there: beds of basalt, darker up into
    // the roof's dark, the lava's glow on its foot; its top brick's top the rock's own
    private static (string Key, Func<ArcadeCarpet.BrickFace, float, float, byte> Paint) WallPaint(int up, int high, int px, bool glow)
    {
        var dark = up >= high - 1 ? 2 : up >= high - 3 ? 1 : 0;
        var warm = glow && up <= 1;
        return ($"wall{Math.Min(up, 3)}d{dark}{px}{(warm ? 1 : 0)}", (face, a, b) =>
        {
            if (face == Top) return Step(TopOf(Ground.Rock, a, b, px, 0), -1 - dark);
            var c = SideOf(Ground.Rock, face, a, b, px, px, up % 3);
            // (a vein of lava low in the wall, here and there)
            if (warm && (a + px * 48 + 4 * MathF.Sin(b * 0.5f)) % 29 < 1.4f) return (byte)(up == 0 ? 15 * 16 + 3 : 5 * 16 + 7);
            return Step(c, (face == South ? 0 : -2) - dark + (warm ? 1 : 0));
        });
    }

    // The rims' rock at the cave's open sides (south and east), from under the floor to a layer over it; and the lava beyond them
    private static Func<ArcadeCarpet.BrickFace, float, float, byte> Rim(int down, bool south, bool east) => (face, a, b) =>
    {
        if (face == Top) return Step(TopOf(Ground.Rock, a, b, south ? 1 : 0, east ? 1 : 0), 1);
        var c = SideOf(Ground.Rock, face, a, b, 0, 0, down);
        // (the lava's light up its outer face)
        return Step(c, (face == South ? 0 : -1) + (down >= 2 ? 2 : down == 1 ? 1 : 0));
    };
}

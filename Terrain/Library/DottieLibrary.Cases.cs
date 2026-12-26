using System.Numerics;
using static LBAAssembler.Terrain.BrickBake;

namespace LBAAssembler.Terrain.Library;

// What the School's library hasn't: its bookcases and the things on its table, as solids for BrickBake. The wood is the hall's own tables'
// (Grain, off their bricks). The books are few and big -- a book three to six pixels across, as the game's own row of them (block 178) --
// and go in sets of one binding, so that a shelf reads as a shelf from across the room.
internal static partial class DottieLibrary
{
    private const float CaseWide = 1024, CaseHigh = 2000, CaseDeep = 400, Side = 58, ShelfThick = 34;
    private static readonly float[] ShelfTops = { 120, 585, 1050, 1515 };

    // the bindings: the reds, browns, greens and teals the School's own bricks have
    private static readonly Vector3[] Bindings =
    {
        new(122, 26, 24), new(98, 62, 36), new(46, 74, 52), new(66, 40, 26), new(32, 78, 92), new(150, 116, 76), new(84, 22, 26), new(64, 62, 74),
    };
    private static readonly Vector3 Gilt = new(204, 164, 92), PageEdge = new(196, 170, 134), Ink = new(70, 56, 46);

    private static uint Hash(int a, int b)
    {
        unchecked
        {
            var h = (uint)(a * 374761393 + b * 668265263);
            h = (h ^ (h >> 13)) * 1274126177;
            return h ^ (h >> 16);
        }
    }
    private static float Rand(int a, int b) => (Hash(a, b) & 0xFFFF) / 65535f;

    private static void Furnish(BrickBake bake, Grain grain)
    {
        var seed = 0;
        foreach (var x in CasesNorth) Bookcase(bake, grain, new Vector3(x * 512, FloorY, NorthFace), 0, 11 + 12 * seed++);
        foreach (var z in CasesWest) Bookcase(bake, grain, new Vector3(WestFace, FloorY, (z + 2) * 512), MathF.PI / 2, 11 + 12 * seed++);
        TableThings(bake, grain);

        // ---- the School's own furniture, for its shadows on the floor and the walls (its bricks are the hall's)
        Skin none = (_, _) => Vector3.Zero;
        void Shadow(float x0, float y0, float z0, float x1, float y1, float z1) => bake.Add(new Box
        { Centre = new Vector3(x0 + x1, y0 + y1, z0 + z1) / 2, Half = new Vector3(x1 - x0, y1 - y0, z1 - z0) / 2, Paint = none, Unseen = true });
        float tx = TableX * 512, tz = TableZ * 512, top = (TableTopLayer + 1) * 256;
        Shadow(tx, top - 90, tz + 20, tx + TableWide * 512, top - 2, tz + TableDeep * 512 - 20);
        foreach (var x in new[] { tx + 300, tx + TableWide * 512 - 400 })
            foreach (var z in new[] { tz + 90, tz + TableDeep * 512 - 190 }) Shadow(x, FloorY, z, x + 100, top - 90, z + 100);
        Shadow(WestFace + 130, FloorY + 330, StarZ * 512 + 20, WestFace + 400, FloorY + 400, (StarZ + 3) * 512 - 20);
        foreach (var z in new[] { StarZ * 512 + 180, (StarZ + 3) * 512 - 260 }) Shadow(WestFace + 170, FloorY, z, WestFace + 360, FloorY + 330, z + 80);
        Vector3 stand = new(RoomX0 * 512 + 256, FloorY, RoomZ1 * 512 + 256), candle = new(TableX * 512 + 256, top, TableZ * 512 + 768);
        bake.Add(new Frustum { Centre = stand, Foot = 170, Head = 40, Tall = 200, Paint = none, Unseen = true });
        bake.Add(new Frustum { Centre = stand + Vector3.UnitY * 200, Foot = 40, Head = 40, Tall = 1000, Paint = none, Unseen = true });
        bake.Add(new Frustum { Centre = candle, Foot = 120, Head = 170, Tall = 50, Paint = none, Unseen = true });
        bake.Add(new Frustum { Centre = candle + Vector3.UnitY * 50, Foot = 50, Head = 50, Tall = 330, Paint = none, Unseen = true });
    }

    // ---- a bookcase, `foot` its back's left end on the floor (as seen from before it), turned by `beta`
    private static void Bookcase(BrickBake bake, Grain grain, Vector3 foot, float beta, int seed)
    {
        Vector3 ax = new(MathF.Cos(beta), 0, -MathF.Sin(beta)), az = new(MathF.Sin(beta), 0, MathF.Cos(beta));
        Vector3 World(float x, float y, float z) => foot + ax * x + Vector3.UnitY * y + az * z;
        Box Piece(float x0, float y0, float z0, float x1, float y1, float z1, Skin paint, Vector3? round = null, float lean = 0)
        {
            var box = new Box { Centre = World((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), Half = new Vector3(x1 - x0, y1 - y0, z1 - z0) / 2, Paint = paint };
            if (round is { } r) box.Round = r;
            box.Turned(beta, lean);
            return bake.Add(box);
        }
        var board = seed * 16;
        // (planks: the case's back, its sides, the plinth, the shelves, the top and the board over it)
        Piece(Side, 60, 4, CaseWide - Side, CaseHigh - 60, 24, Wood(grain, 1, board++, 0.42f));
        foreach (var x in new[] { 4f, CaseWide - Side - 4 }) Piece(x, 0, 0, x + Side, CaseHigh - 40, CaseDeep, Wood(grain, 1, board++, 1.12f));
        Piece(Side, 0, 40, CaseWide - Side, ShelfTops[0] - ShelfThick, CaseDeep - 26, Wood(grain, 0, board++, 0.9f));
        foreach (var y in ShelfTops) Piece(Side - 4, y - ShelfThick, 20, CaseWide - Side + 4, y, CaseDeep - 8, Wood(grain, 0, board++, 1.15f));
        Piece(3, CaseHigh - 100, 0, CaseWide - 3, CaseHigh - 46, CaseDeep + 14, Wood(grain, 0, board++, 1.05f));
        // (none of it past the case's own cells: what is past them isn't drawn)
        Piece(0, CaseHigh - 46, 0, CaseWide, CaseHigh, CaseDeep + 40, Wood(grain, 0, board, 1.25f));

        var bottleShelf = 1 + (int)(Hash(seed, 77) % 2);
        for (var k = 0; k < ShelfTops.Length; k++)
        {
            float x = Side + 8, end = CaseWide - Side - 8, y = ShelfTops[k], clear = (k + 1 < ShelfTops.Length ? ShelfTops[k + 1] - ShelfThick : CaseHigh - 100) - y;
            var s = seed * 5 + k;
            // (where the row opens: a bottle of the School's stands there on one shelf, a pile lies there on another, elsewhere a book leans)
            var opening = x + 180 + 380 * Rand(s, 3);
            var kind = k == bottleShelf ? 0 : k == (bottleShelf + 1) % 4 ? 1 : 2;
            for (var set = 0; x < end - 70 && set < 12; set++)
            {
                if (x >= opening)
                {
                    opening = float.MaxValue;
                    if (kind == 0) { Bottle(bake, World(x + 100, y, CaseDeep - 170), Hash(seed, 5) % 2 == 0); x += 205; }
                    else if (kind == 1)
                    {
                        float up = y;
                        for (var i = 0; i < 3; i++)
                        {
                            float thick = 78 + 16 * Rand(s, i + 20), long1 = 270 + 34 * Rand(s, i + 30), off = 26 * Rand(s, i + 40);
                            Piece(x + off, up, CaseDeep - 40 - 230, x + off + long1, up + thick, CaseDeep - 34 - 10 * i, Lying(Bindings[Hash(s, i + 50) % Bindings.Length], thick, s + i), new Vector3(5, thick / 2, 5));
                            up += thick;
                        }
                        x += 322;
                    }
                    else
                    {
                        float thick = 84, tall = clear * 0.8f, lean = 0.2f;
                        // (leaning left on the row: its foot's left corner out by the lean)
                        var out1 = tall * MathF.Sin(lean) * 0.92f;
                        var c = new Vector3(thick / 2 * MathF.Cos(lean) - tall / 2 * MathF.Sin(lean), thick / 2 * MathF.Sin(lean) + tall / 2 * MathF.Cos(lean), 0);
                        if (x + out1 + thick + 10 < end)
                        {
                            bake.Add(new Box
                            {
                                Centre = World(x + out1 + c.X, y + c.Y, CaseDeep - 34 - 140), Half = new Vector3(thick, tall, 270) / 2, Round = new Vector3(thick / 2, 6, 4),
                                Paint = Standing(Bindings[Hash(s, 61) % Bindings.Length], thick, tall, s),
                            }.Turned(beta, lean));
                            x += out1 + thick + 14;
                        }
                    }
                    continue;
                }
                // (a set: two to five volumes of a binding, a height and a thickness)
                var volumes = 2 + (int)(Hash(s, set * 3 + 1) % 4);
                float th = 74 + 34 * Rand(s, set * 3 + 2), ht = clear * (0.70f + 0.20f * Rand(s, set * 5 + 4)), front = CaseDeep - 30 - 24 * Rand(s, set * 7 + 5);
                var cloth = Bindings[Hash(s, set * 11 + 6) % Bindings.Length];
                for (var v = 0; v < volumes && x + th <= end && x < opening + 60; v++)
                {
                    Piece(x, y, front - 260, x + th - 2, y + ht, front, Standing(cloth * (0.92f + 0.16f * Rand(s, set * 13 + v)), th, ht, s * 7 + set), new Vector3(th / 2, 6, 4));
                    x += th;
                }
            }
        }
    }

    // ---- the skins
    // a board's wood: its grain along the axis `along` (0 x, 1 y), its ends darker
    private static Skin Wood(Grain grain, int along, int board, float tone) => (at, facing) =>
    {
        Vector3 f = Vector3.Abs(facing);
        var through = f.X >= f.Y && f.X >= f.Z ? 0 : f.Y >= f.Z ? 1 : 2;
        if (through == along) return grain.At(at.Z * 0.6f, at[along == 0 ? 1 : 0], board) * tone * 0.8f;
        return grain.At(at[along], at[3 - along - through] + 40 * through, board) * tone;
    };
    // a book standing, its spine to the front: gilt bands on it (or raised ones), a darker title's label on some sets, the pages at its head
    private static Skin Standing(Vector3 cloth, float thick, float tall, int set)
    {
        var kind = Hash(set, 5) % 3;
        return (at, facing) =>
        {
            if (facing.Y > 0.75f) return MathF.Abs(at.X) > thick / 2 - 9 ? cloth : PageEdge * (0.9f + 0.12f * ((int)MathF.Floor(at.X / 9) & 1));
            var c = cloth * (0.94f + 0.12f * Rand((int)(at.X / 14) + set * 31, (int)(at.Y / 14)));
            if (facing.Z < 0.4f) return c;
            float down = tall / 2 - at.Y;
            if (kind < 2 && ((down > 34 && down < 52) || (tall - down > 34 && tall - down < 52))) return Gilt;
            if (kind == 0 && down > 84 && down < 150) return new Vector3(48, 30, 24);
            if (kind == 1 && ((down > 100 && down < 116) || (tall - down > 100 && tall - down < 116))) return cloth * 0.55f;
            if (kind == 2 && down > 70 && down < 88) return cloth * 1.7f;
            return c;
        };
    }
    // a book lying, its spine to the front
    private static Skin Lying(Vector3 cloth, float thick, int seed) => (at, facing) =>
    {
        if (MathF.Abs(facing.X) > 0.75f && MathF.Abs(at.Y) < thick / 2 - 9) return PageEdge * (0.9f + 0.12f * ((int)MathF.Floor(at.Y / 9) & 1));
        if (facing.Z > 0.4f && MathF.Abs(MathF.Abs(at.X) - 92) < 8) return Gilt;
        return cloth * (0.94f + 0.12f * Rand((int)(at.X / 14) + seed * 31, (int)(at.Z / 14)));
    };

    // a bottle as on the hall's tables: a round flask or a tall one of blue glass, its stopper
    private static void Bottle(BrickBake bake, Vector3 foot, bool round)
    {
        Skin glass = (at, facing) => new Vector3(58, 104, 118) * (facing.X < -0.15f && facing.Y > 0.1f ? 1.7f : 1), cork = (_, _) => new Vector3(120, 92, 62);
        Vector3 Up(float y) => foot + Vector3.UnitY * y;
        if (round)
        {
            bake.Add(new Frustum { Centre = Up(0), Foot = 84, Head = 88, Tall = 24, Paint = glass });
            bake.Add(new Frustum { Centre = Up(24), Foot = 88, Head = 28, Tall = 130, Paint = glass });
        }
        else bake.Add(new Frustum { Centre = Up(0), Foot = 62, Head = 62, Tall = 150, Paint = glass });
        if (!round) bake.Add(new Frustum { Centre = Up(150), Foot = 62, Head = 26, Tall = 40, Paint = glass });
        bake.Add(new Frustum { Centre = Up(round ? 154 : 190), Foot = 26, Head = 26, Tall = 70, Paint = glass });
        bake.Add(new Frustum { Centre = Up(round ? 224 : 260), Foot = 38, Head = 38, Tall = 14, Paint = glass });
        bake.Add(new Ball { Centre = Up(round ? 258 : 294), Radius = 30, Paint = cork });
    }

    // ---- on the table, between the candle and THE book: three books in a pile, one lying open
    private static void TableThings(BrickBake bake, Grain grain)
    {
        float top = (TableTopLayer + 1) * 256;
        Vector3 pile = new(TableX * 512 + 880, top, TableZ * 512 + 300);
        float up = 0;
        foreach (var (wide, thick, deep, cloth, turn) in new[] { (380f, 74f, 280f, 1, 0.10f), (350f, 62f, 262f, 4, -0.12f), (300f, 66f, 230f, 0, 0.22f) })
        {
            bake.Add(new Box { Centre = pile + Vector3.UnitY * (up + thick / 2), Half = new Vector3(wide, thick, deep) / 2, Round = new Vector3(5, thick / 2, 5), Paint = Lying(Bindings[cloth], thick, cloth) }.Turned(turn));
            up += thick;
        }
        // (its boards, its two halves of pages falling away from the middle, the lines of print)
        Vector3 open = new(TableX * 512 + 1090, top, TableZ * 512 + 740);
        const float askew = 0.16f;
        bake.Add(new Box { Centre = open + Vector3.UnitY * 9, Half = new Vector3(268, 9, 180), Paint = (_, _) => Bindings[3] }.Turned(askew));
        foreach (var s in new[] { -1f, 1f })
        {
            Skin page = (at, facing) =>
            {
                if (facing.Y < 0.7f) return PageEdge;
                float line = (at.Z + 166) % 42;
                var print = MathF.Abs(at.X) < 100 && MathF.Abs(at.Z) < 138 && line > 14 && line < 28 && at.X * s < 60 + 40 * Rand((int)((at.Z + 166) / 42), s > 0 ? 3 : 4);
                return print ? Ink * 1.6f : new Vector3(222, 200, 166);
            };
            var half = bake.Add(new Box { Half = new Vector3(126, 16, 166), Round = Vector3.Zero, Paint = page });
            half.Turned(askew, -s * 0.10f);
            half.Centre = open + half.AxisX * (s * 127) + Vector3.UnitY * 34;
        }
    }
}

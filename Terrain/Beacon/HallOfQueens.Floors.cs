namespace LBAAssembler.Terrain.Beacon;

// The Hall of Queens' bricks, painted (ArcadeCarpet.PaintBrick: a brick's top by (u, v) 0-48 from its back corner -- u along x, v along
// z -- a side by (along, down)), in the interiors' palette: ramp 13 the hall's plum-grey stone, dark; 6 the honey wax and its gold; 4 the
// runner's old red velvet; 9 the cases' ghostly teal glow on the floor and the walls behind them, 8 the glow-worm lanterns' green, 6 the
// candles' amber; 14 the warm grey of the dust.
//   - the floor: flags cut to a honeycomb's shape (rows of long hexagons, dark joints), each its own tone, dust in the corners and along the
//     walls; pools of light before the cases, under the lanterns and round the candelabra, dithered out from their middles;
//   - the runner: worn red velvet the length of the hall and up the stairs to the shrine's door, a gold border, a row of little wax-gold
//     hexagons down its middle, threadbare where the feet go, its edges frayed;
//   - the walls: courses of the same stone in long hexagonal blocks, a skirting of wax at the foot, a frieze of honeycomb wax at the height
//     of the cases' crests, darker up into the dark; behind each case the stone lit its teal;
//   - the rims on the open sides (south and east): a course of the stone over the floor, a wax cap on it;
//   - the stairs: each step's top flags or runner, its riser the stone with a brass nosing (the runner's riser its velvet, a brass rod at
//     its foot).
internal static partial class HallOfQueens
{
    private static readonly ArcadeCarpet.BrickFace Top = ArcadeCarpet.BrickFace.Top, South = ArcadeCarpet.BrickFace.South;

    // the tints a pool of light gives: none, the cases' ghostly teal (ramp 9), the lanterns' glow-worm green (8), the candles' amber (6)
    public enum Tint { None, Ghost, Worm, Amber }
    public readonly record struct Glow(int X, int Z, int Reach, Tint Tint);

    // A floor cell's look (its key: the same look, the same block). The runner: `Corr` the corridor's band's across-offset at the cell's
    // v 0 (px; null none), `Pass` the passage's at its u 0, `PassEnd` the v its band ends at (the corridor's takes over); Wear its
    // threadbare variant; Edge the cell's dust by a wall (1 the north, 2 the west)
    public readonly record struct Look(int Px, int Pz, Tint Tint, int Level, int? Corr, int? Pass, int PassEnd, int Wear, int Edge, bool Riser);

    private static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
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
    // a colour of the stone (ramp 13) moved into a tint's ramp at `level` (1 or 2): some pixels by the dither, a step brighter
    private static byte Tinted(byte c, Tint tint, int level, int a, int b)
    {
        if (tint == Tint.None || level <= 0 || c >= 240) return c;
        var share = level == 1 ? 6 : 11;
        if (Bayer[(b & 3) * 4 + (a & 3)] >= share) return c;
        var k = c % 16;
        var ramp = tint switch { Tint.Ghost => 9, Tint.Worm => 8, _ => 6 };
        return (byte)(ramp * 16 + Math.Clamp(k + level - 1 + (tint == Tint.Amber ? 1 : 0), 1, 13));
    }

    // ---- the floor's top
    private static Func<ArcadeCarpet.BrickFace, float, float, byte> FloorPaint(Look look) => (face, a, b) =>
    {
        int ia = (int)a, ib = (int)b;
        if (face == Top)
        {
            // the runner where its bands lie: the corridor's (across z) before the passage's (across x)
            if (look.Corr is int co && b + co >= 0 && b + co < RunnerWide) return Tinted(Runner(a, b + co, look.Wear, false), look.Tint, look.Level, ia, ib);
            if (look.Pass is int po && b < look.PassEnd && a + po >= 0 && a + po < RunnerWide) return Tinted(Runner(b, a + po, look.Wear, false), look.Tint, look.Level, ia, ib);
            return Tinted(Flags(a + look.Px * 48, b + look.Pz * 48, look.Edge, a, b), look.Tint, look.Level, ia, ib);
        }
        // a step's riser (its top brick's south face): the runner's velvet over its foot's brass rod, or the stone under a brass nosing
        if (look.Riser && face == South)
        {
            if (look.Pass is int po && a + po >= 0 && a + po < RunnerWide)
            {
                if (b > 12.5f) return 6 * 16 + 8;
                if (b > 11.5f) return 6 * 16 + 4;
                return Runner(b * 1.5f, a + po, look.Wear, true);
            }
            if (b < 1.5f) return 6 * 16 + 7;
            if (b < 2.5f) return 6 * 16 + 3;
            return Ashlar(a + look.Px * 48, b, 0, 0);
        }
        return Step(Ashlar(a + look.Px * 48, b, 1, 0), face == South ? -1 : -2);
    };

    // the flags: rows 12 high of long hexagons 16 wide, every other row half a flag along; (tu, tv) over a 2 by 2 tile
    private static byte Flags(float tu, float tv, int edge, float a, float b)
    {
        var row = (int)(tv / 12);
        var fv = tv - row * 12;
        var shift = row % 2 == 1 ? 8 : 0;
        var col = (int)((tu + shift) / 16);
        var fu = (tu + shift) - col * 16;
        var corner = Math.Min(fu, 16 - fu) + Math.Min(fv, 12 - fv) * 0.9f;
        if (fv < 1 || fu < 1 || corner < 2.6f) return 13 * 16 + 1;
        // (the joint's far lip lit: the flag's near edge to the camera)
        if (fv > 11 || fu > 15) return 13 * 16 + 4;
        var h = Hash((int)tu, (int)tv);
        // dust: thick along the walls, a little everywhere
        var dust = edge == 1 ? (b < 14 ? 9 : 31) : edge == 2 ? (a < 14 ? 9 : 31) : 37;
        if (h % (uint)dust == 0) return (byte)(14 * 16 + 4 + h % 2);
        var tone = (int)(Hash(col % 6 + 1, row % 8 + 7) % 3);
        // (a crack across a flag here and there)
        if (Hash(col % 6 + 3, row % 8) % 9 == 0 && MathF.Abs(fu - 3 - fv * 0.8f) < 0.6f) return 13 * 16 + 1;
        return (byte)(13 * 16 + 2 + tone + (h % 11 == 0 ? 1 : 0));
    }

    // the runner: `along` it, `across` 0 to RunnerWide (px); worn (`wear` its variant) where the feet go; `riser` its velvet down a step
    public const int RunnerWide = 96;
    private static byte Runner(float along, float across, int wear, bool riser)
    {
        var s = across / RunnerWide;
        var h = Hash((int)(along * 3) + wear * 97, (int)(across * 2));
        // the frayed edge, the gold border with its dark line, the field
        if (s < 0.035f || s > 0.965f) return (byte)(h % 3 == 0 ? 13 * 16 + 2 : 4 * 16 + 1);
        if (s < 0.06f || s > 0.94f) return 4 * 16 + 2;
        if (s < 0.13f || s > 0.87f) return (byte)(MathF.Abs(s - 0.095f) < 0.012f || MathF.Abs(s - 0.905f) < 0.012f ? 6 * 16 + 3 : 6 * 16 + 5 + (h % 9 == 0 ? -1 : 0));
        // the worn middle: threadbare patches, the weave showing (pale, grey dots)
        var w = MathF.Sin(along * 0.11f + wear * 2.1f) + MathF.Sin(along * 0.27f + across * 0.08f + wear) * 0.7f + (1 - MathF.Abs(s - 0.5f) * 2.4f);
        var worn = !riser && w > 1.25f;
        // the row of hexagons down its middle, every 24 along, diamonds between
        var m = (along % 24) - 12;
        var c = (s - 0.5f) * RunnerWide;
        var hex = MathF.Max(MathF.Abs(c) * 0.866f + MathF.Abs(m) * 0.5f, MathF.Abs(m));
        if (MathF.Abs(hex - 7) < 1.1f) return worn ? (byte)(6 * 16 + 3) : (byte)(6 * 16 + 5);
        if (hex < 3) return worn ? (byte)(4 * 16 + 4) : (byte)(6 * 16 + 4);
        var d = MathF.Abs((along + 12) % 24 - 12) + MathF.Abs(c);
        if (MathF.Abs(m) > 9 && d < 4) return 4 * 16 + 5;
        // (the outer field's little pattern: dots in a lattice)
        if (MathF.Abs(c) > 18 && (int)along % 8 == 0 && (int)MathF.Abs(c) % 8 == 0) return 4 * 16 + 5;
        if (worn) return (byte)(h % 4 == 0 ? 14 * 16 + 5 : 4 * 16 + 4 + (h % 3 == 0 ? 1 : 0));
        return (byte)(4 * 16 + 3 + (h % 13 == 0 ? -1 : 0));
    }

    // ---- the stone in courses: long hexagonal blocks 24 along, a course a brick high, every other course half a block along; `up` the
    // course's number (its offset), `dark` steps darker
    private const float Course = 15;
    private static byte Ashlar(float along, float d, int up, int dark)
    {
        var shift = up % 2 == 1 ? 12 : 0;
        var k = (int)MathF.Floor((along + shift) / 24);
        var fa = (along + shift) - k * 24;
        if (d < 1) return 13 * 16 + 1;
        // (the block's pointed ends: the joint runs in to the course's middle and out again -- outside it the next block's end, as dark)
        var slant = MathF.Abs(d - Course / 2) * 0.55f;
        if (fa < slant + 0.9f || 24 - fa < slant + 0.9f) return 13 * 16 + 1;
        var h = Hash((int)(along * 2), (int)(d * 2) + up * 31);
        var tone = (int)(Hash(k + 5, up + 11) % 3);
        if (d < 2) return Step(13 * 16 + 5, -dark);
        if (h % 23 == 0) return Step(13 * 16 + 1, 0);
        return Step(13 * 16 + 2 + tone + (h % 9 == 0 ? 1 : 0), -dark);
    }

    // ---- the walls: a column's brick `up` layers over the floor in a wall `high` layers tall; `tint`/`level` the light on it (a case's)
    public readonly record struct WallLook(int Up, int High, Tint Tint, int Level, bool Passage);
    private const int FriezeUp = 7;
    private static Func<ArcadeCarpet.BrickFace, float, float, byte> WallPaint(WallLook w) => (face, a, b) =>
    {
        int ia = (int)a, ib = (int)b;
        if (face == Top) return Step(Flags(a, b, 0, a, b), -1 - (w.Up >= w.High - 1 ? 1 : 0));
        var dark = w.Up >= FriezeUp + 1 ? Math.Min(4, (w.Up - FriezeUp) / 2 + 1) : 0;
        byte c;
        if (w.Up == 0)
        {
            // the skirting: wax, a lit moulding along its top, a dark line under it, hexagons inlaid
            if (b < 1.5f) c = 6 * 16 + 8;
            else if (b < 2.5f) c = 6 * 16 + 2;
            else
            {
                var m = a % 24 - 12;
                var hex = MathF.Max(MathF.Abs(b - 8.5f) * 0.866f * 1.6f + MathF.Abs(m) * 0.5f, MathF.Abs(m));
                c = MathF.Abs(hex - 6) < 0.9f ? (byte)(6 * 16 + 5) : b > 13.5f ? (byte)(6 * 16 + 2) : (byte)(6 * 16 + 3);
            }
        }
        else if (w.Up == FriezeUp)
        {
            // the frieze: a band of honeycomb wax between two lit edges
            if (b < 1.5f || b > 13.5f) c = 6 * 16 + 7;
            else if (b < 2.5f || b > 12.5f) c = 6 * 16 + 2;
            else
            {
                var col = (int)(a / 8);
                var fa = a - col * 8;
                var fb = b - 2.5f + (col % 2 == 1 ? 2.5f : 0);
                var cell = fb % 5;
                var wall = fa < 1 || cell < 0.9f || MathF.Min(fa, 8 - fa) + MathF.Min(cell, 5 - cell) < 2.2f;
                c = wall ? (byte)(6 * 16 + 2) : (byte)(6 * 16 + 5 + (Hash(col, (int)(fb / 5)) % 3 == 0 ? 1 : 0));
            }
        }
        else
        {
            c = Ashlar(a, b, w.Up, dark);
            // (wax run down from the frieze over the course under it, here and there)
            if (w.Up == FriezeUp - 1 && Hash((int)(a / 3), 77) % 11 == 0 && b < 3 + Hash((int)(a / 3), 78) % 9) c = 6 * 16 + 4;
        }
        if (face != South) c = Step(c, -1);
        return Tinted(c, w.Tint, w.Level, ia, ib);
    };

    // ---- the rims: a course of the stone over the floor, a wax cap; under it the stone in shade
    private static Func<ArcadeCarpet.BrickFace, float, float, byte> RimPaint(int down) => (face, a, b) =>
    {
        if (face == Top)
        {
            if (down > 0) return 13 * 16 + 1;
            var h = Hash((int)a, (int)b);
            return (byte)(b < 3 || a < 3 ? 6 * 16 + 6 : 6 * 16 + 4 + (h % 7 == 0 ? 1 : 0));
        }
        if (down == 0 && b < 2) return 6 * 16 + 5;
        return Step(Ashlar(a, b + down * 3, down + 1, 0), (face == South ? 0 : -1) - Math.Min(down, 2));
    };
}

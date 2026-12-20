using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// Bù's rune tablet, modelled (the user, 2026-12-19, of the White Leaf Desert's easter egg -- RaceTrackStory.Eggs.Desert.cs -- whose stone
// was the lava's floating block, BODY 316, a dark box: "The black plinth I asked you to remove ... Twinsen is currently standing next to
// it", then, asked: "Model a real rune tablet"). A stele of ochre sandstone on a grey-brown foot course, as tall as LBA1's runic stone on Fortress Island: its
// head arched, every edge bevelled, its face (toward +z, the way an actor at beta 0 looks) framed round a sunk panel of four rows of runes
// cut darker into it, and in the arch a roundel with the chariot of Bù's wheel in relief -- rim, six spokes, hub. Each face has corners of
// its own (HotelKit.Face): lit as the plane it is, its edges catch their own shade. Colours from the game's palette (RESS.HQR 0, which the
// island's outside scenes draw bodies in): ramp 6 the sandstone, ramp 14 the foot course's stone, as the marshal's plinth has it.
internal static class BuRuneTablet
{
    private const string What = "Bù's rune tablet";
    public const int Generic = 1;
    private static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;
    private static readonly Finish Face = new(96 + 4, 0.8f), Side = new(96 + 3, 0.8f), Bevel = new(96 + 5, 0.75f), Sunk = new(96 + 2, 0.7f),
        Reveal = new(96 + 1, 0.7f), Rune = new(96 + 0, 0.3f), Relief = new(96 + 5, 0.8f), Disc = new(96 + 1, 0.6f),
        Foot = new(224 + 2, 0.8f), FootTop = new(224 + 4, 0.7f), FootBevel = new(224 + 3, 0.75f);

    // the foot course: half across, half deep, high, its top edges' chamfer
    private const float FootHalfX = 280, FootHalfZ = 135, FootHigh = 56, FootChamfer = 12;
    // the stele: half across, half thick, its shaft's top (the arch's middle), the edges' bevel
    private const float HalfX = 200, HalfZ = 56, ShaftTop = 470, EdgeBevel = 11;
    // the panel of runes: half across, bottom and top, how deep it is sunk, its reveals' slope
    private const float PanelHalf = 148, PanelBottom = 118, PanelTop = 400, PanelDeep = 9, PanelSlope = 9;
    // the roundel in the arch: its middle's height, its sunk disc's radius, the wheel's rim (inside, outside), hub, spokes' half width
    private const float RoundelY = 545, DiscR = 78, RimIn = 52, RimOut = 64, HubR = 14, SpokeHalf = 5, Proud = 6;
    // the runes: a row's glyphs, the rows' tops, a glyph's size, a stroke's half width, how proud of the panel it stands (darker: cut)
    private const float GlyphW = 34, GlyphH = 52, GlyphPitch = 47, RowPitch = 70, StrokeHalf = 4.5f, StrokeProud = 1.5f;
    // The whole of it as big as LBA1's runic stone on Fortress Island, as our Polar Island has it (PolarProps: block 115 of LBA1's scene
    // 93, 3,174 high, about 2,600 across at its foot -- polarpreview): modelled to the measures above, the arch's top at ShaftTop + HalfX,
    // and scaled up to that height (the user, 2026-12-20: "The new runic stone we've added is far too small, let's make it the same size
    // as the one we ported from LBA1 for Fortress Island, that in our mod connects to Polar Island")
    private const float FortressStoneHigh = 3174;
    public const float Scale = FortressStoneHigh / (ShaftTop + HalfX);
    // (its reach, scaled: half across the foot course, half deep, how high -- RaceTrackStory.Eggs.Desert places it by these)
    public const float HalfAcross = FootHalfX * Scale, HalfDeep = FootHalfZ * Scale, High = FortressStoneHigh;

    // The body, and its box (the foot course's and the stele's reach: a walker stops at it)
    public static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build, short[]? Box)> Own =>
        new[] { (Generic, What, (Func<byte[], Body>)Build, (short[]?)new short[] { (short)-HalfAcross, 0, (short)-HalfDeep, (short)HalfAcross, (short)High, (short)HalfDeep }) };

    public static (int Entity, string Log) Install(string gameDirectory, bool lookOnly = false) => Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own, lookOnly);

    public static Body Build(byte[] header)
    {
        var m = new CarMesh(What, new[] { -1 }) { Limit = Body.RacingLimit };
        FootCourse(m);
        Stele(m);
        m.ScaleAll(Scale);
        return m.ToBody(header);
    }

    // a block with its top edges chamfered: the top inset by the chamfer, four slopes, four sides
    private static void FootCourse(CarMesh m)
    {
        float x = FootHalfX, z = FootHalfZ, h = FootHigh, c = FootChamfer;
        Vector3 P(float px, float py, float pz) => new(px, py, pz);
        HotelKit.Face(m, FootTop, Y, P(-x + c, h, -z + c), P(x - c, h, -z + c), P(x - c, h, z - c), P(-x + c, h, z - c));
        HotelKit.Face(m, FootBevel, Z + Y, P(-x, h - c, z), P(x, h - c, z), P(x - c, h, z - c), P(-x + c, h, z - c));
        HotelKit.Face(m, FootBevel, -Z + Y, P(-x, h - c, -z), P(x, h - c, -z), P(x - c, h, -z + c), P(-x + c, h, -z + c));
        HotelKit.Face(m, FootBevel, X + Y, P(x, h - c, -z), P(x, h - c, z), P(x - c, h, z - c), P(x - c, h, -z + c));
        HotelKit.Face(m, FootBevel, -X + Y, P(-x, h - c, -z), P(-x, h - c, z), P(-x + c, h, z - c), P(-x + c, h, -z + c));
        HotelKit.Face(m, Foot, Z, P(-x, 0, z), P(x, 0, z), P(x, h - c, z), P(-x, h - c, z));
        HotelKit.Face(m, Foot, -Z, P(-x, 0, -z), P(x, 0, -z), P(x, h - c, -z), P(-x, h - c, -z));
        HotelKit.Face(m, Foot, X, P(x, 0, -z), P(x, 0, z), P(x, h - c, z), P(x, h - c, -z));
        HotelKit.Face(m, Foot, -X, P(-x, 0, -z), P(-x, 0, z), P(-x, h - c, z), P(-x, h - c, -z));
    }

    // The stele's outline seen from the front (x across, y up), round from its bottom left: the shaft's sides, the arch over them --
    // `inset` in from it all round
    private static List<Vector2> Outline(float inset)
    {
        var o = new List<Vector2> { new(-HalfX + inset, FootHigh), new(HalfX - inset, FootHigh) };
        const int Arch = 12;
        for (var k = 0; k <= Arch; k++)
        {
            var a = MathF.PI * k / Arch;
            o.Add(new Vector2(MathF.Cos(a) * (HalfX - inset), ShaftTop + MathF.Sin(a) * (HalfX - inset)));
        }
        return o;
    }

    private static void Stele(CarMesh m)
    {
        var outer = Outline(0);
        var inner = Outline(EdgeBevel);
        int n = outer.Count;
        float zf = HalfZ, zb = -HalfZ, zs = HalfZ - EdgeBevel;
        // (the sides round the outline, between the bevels; a segment's outward normal)
        for (var k = 0; k < n; k++)
        {
            var a = outer[k];
            var b = outer[(k + 1) % n];
            if (k == n - 1) continue; // (the bottom, on the foot course)
            var d = b - a;
            var outward = Vector3.Normalize(new Vector3(d.Y, -d.X, 0));
            HotelKit.Face(m, Side, outward, new(a.X, a.Y, -zs), new(b.X, b.Y, -zs), new(b.X, b.Y, zs), new(a.X, a.Y, zs));
            // (the bevels front and back: from the side's edge in to the face's)
            var ia = inner[k];
            var ib = inner[(k + 1) % n];
            HotelKit.Face(m, Bevel, outward + Z, new(a.X, a.Y, zs), new(b.X, b.Y, zs), new(ib.X, ib.Y, zf), new(ia.X, ia.Y, zf));
            HotelKit.Face(m, Side, outward - Z, new(a.X, a.Y, -zs), new(b.X, b.Y, -zs), new(ib.X, ib.Y, zb), new(ia.X, ia.Y, zb));
        }
        // (the back: plain, a fan of quads from the inner outline's bottom middle)
        var bottomMid = new Vector3(0, FootHigh, zb);
        for (var k = 1; k + 1 < n; k++)
            HotelKit.Face(m, Side, -Z, bottomMid, new(inner[k].X, inner[k].Y, zb), new(inner[k + 1].X, inner[k + 1].Y, zb));
        HotelKit.Face(m, Side, -Z, bottomMid, new(inner[n - 1].X, inner[n - 1].Y, zb), new(inner[0].X, inner[0].Y, zb));
        FrontFace(m, inner, zf);
    }

    // The front: the frame round the panel (below it, beside it), the arch's field round the roundel, the panel sunk with its runes, the
    // roundel
    private static void FrontFace(CarMesh m, List<Vector2> inner, float z)
    {
        float w = HalfX - EdgeBevel, bottom = FootHigh;
        Vector3 F(float x, float y) => new(x, y, z);
        // below the panel, and its two sides up to the panel's top
        HotelKit.Face(m, Face, Z, F(-w, bottom), F(w, bottom), F(w, PanelBottom), F(-w, PanelBottom));
        HotelKit.Face(m, Face, Z, F(-w, PanelBottom), F(-PanelHalf, PanelBottom), F(-PanelHalf, PanelTop), F(-w, PanelTop));
        HotelKit.Face(m, Face, Z, F(PanelHalf, PanelBottom), F(w, PanelBottom), F(w, PanelTop), F(PanelHalf, PanelTop));
        // the field over the panel, round the roundel's disc: rays from the roundel's middle out to the field's edge (the panel's top
        // line, the shaft's sides, the arch), a quad between each two
        var field = new List<Vector2> { new(-w, PanelTop), new(w, PanelTop) };
        field.AddRange(inner.Where(p => p.Y > PanelTop + 0.5f));
        field.Add(new Vector2(-w, PanelTop));
        var c = new Vector2(0, RoundelY);
        const int Rays = 32;
        Vector2 Edge(float a)
        {
            var dir = new Vector2(MathF.Cos(a), MathF.Sin(a));
            var best = float.MaxValue;
            for (var k = 0; k + 1 < field.Count; k++)
            {
                Vector2 p = field[k], q = field[k + 1], e = q - p;
                var den = dir.X * e.Y - dir.Y * e.X;
                if (MathF.Abs(den) < 1e-6f) continue;
                var t = ((p.X - c.X) * e.Y - (p.Y - c.Y) * e.X) / den;
                var s = ((p.X - c.X) * dir.Y - (p.Y - c.Y) * dir.X) / den;
                if (t > 0 && s >= -1e-4f && s <= 1 + 1e-4f) best = MathF.Min(best, t);
            }
            return c + dir * best;
        }
        for (var k = 0; k < Rays; k++)
        {
            float a0 = MathF.Tau * k / Rays, a1 = MathF.Tau * (k + 1) / Rays;
            Vector2 i0 = c + new Vector2(MathF.Cos(a0), MathF.Sin(a0)) * DiscR, i1 = c + new Vector2(MathF.Cos(a1), MathF.Sin(a1)) * DiscR;
            Vector2 o0 = Edge(a0), o1 = Edge(a1);
            HotelKit.Face(m, Face, Z, F(i0.X, i0.Y), F(o0.X, o0.Y), F(o1.X, o1.Y), F(i1.X, i1.Y));
        }
        Panel(m, z);
        Roundel(m, c, z);
    }

    // the panel: its four reveals sloping in to its floor, and the runes on the floor
    private static void Panel(CarMesh m, float z)
    {
        float back = z - PanelDeep, a0 = -PanelHalf, a1 = PanelHalf, b0 = PanelBottom, b1 = PanelTop, s = PanelSlope;
        Vector3 P(float x, float y, float pz) => new(x, y, pz);
        HotelKit.Face(m, Reveal, Y + Z, P(a0, b0, z), P(a1, b0, z), P(a1 - s, b0 + s, back), P(a0 + s, b0 + s, back));
        HotelKit.Face(m, Sunk, -Y + Z, P(a0, b1, z), P(a1, b1, z), P(a1 - s, b1 - s, back), P(a0 + s, b1 - s, back));
        HotelKit.Face(m, Reveal, X + Z, P(a0, b0, z), P(a0, b1, z), P(a0 + s, b1 - s, back), P(a0 + s, b0 + s, back));
        HotelKit.Face(m, Sunk, -X + Z, P(a1, b0, z), P(a1, b1, z), P(a1 - s, b1 - s, back), P(a1 - s, b0 + s, back));
        HotelKit.Face(m, Sunk, Z, P(a0 + s, b0 + s, back), P(a1 - s, b0 + s, back), P(a1 - s, b1 - s, back), P(a0 + s, b1 - s, back));
        // the runes: four rows, six a row, centred on the panel's floor
        var rows = new[] { "HERRAN", "TEKART", "OFBUDE", "LAPIME" };
        var floor = back + StrokeProud;
        for (var r = 0; r < rows.Length; r++)
        {
            var top = b1 - s - 14 - r * RowPitch;
            var text = rows[r];
            var left = -(text.Length - 1) * GlyphPitch / 2 - GlyphW / 2;
            for (var g = 0; g < text.Length; g++)
                foreach (var stroke in Glyphs[text[g]])
                    for (var k = 0; k + 1 < stroke.Length; k++)
                    {
                        var a = new Vector2(left + g * GlyphPitch + stroke[k].X * GlyphW, top - GlyphH + stroke[k].Y * GlyphH);
                        var b = new Vector2(left + g * GlyphPitch + stroke[k + 1].X * GlyphW, top - GlyphH + stroke[k + 1].Y * GlyphH);
                        Stroke(m, Rune, a, b, floor);
                    }
        }
    }

    // a stroke on a flat face at `z`, facing +z: a bar a stroke wide from a to b, its ends run on half a width (the joins closed)
    private static void Stroke(CarMesh m, Finish f, Vector2 a, Vector2 b, float z, float half = StrokeHalf)
    {
        var d = b - a;
        if (d.LengthSquared() < 1e-4f) return;
        var u = Vector2.Normalize(d);
        var v = new Vector2(-u.Y, u.X) * half;
        a -= u * half; b += u * half;
        HotelKit.Face(m, f, Z, new(a.X - v.X, a.Y - v.Y, z), new(b.X - v.X, b.Y - v.Y, z), new(b.X + v.X, b.Y + v.Y, z), new(a.X + v.X, a.Y + v.Y, z));
    }

    // the roundel: a disc sunk into the arch's field, its reveal sloping in; on it the wheel in relief -- the rim a ring of bevelled
    // segments, six spokes, the hub a low point
    private static void Roundel(CarMesh m, Vector2 c, float z)
    {
        const int N = 24;
        float back = z - PanelDeep, rim = back + Proud;
        Vector3 P(float r, float a, float pz) => new(c.X + MathF.Cos(a) * r, c.Y + MathF.Sin(a) * r, pz);
        for (var k = 0; k < N; k++)
        {
            float a0 = MathF.Tau * k / N, a1 = MathF.Tau * (k + 1) / N, am = (a0 + a1) / 2;
            var inward = -new Vector3(MathF.Cos(am), MathF.Sin(am), 0);
            HotelKit.Face(m, Reveal, inward + Z, P(DiscR, a0, z), P(DiscR, a1, z), P(DiscR - PanelSlope, a1, back), P(DiscR - PanelSlope, a0, back));
            // the disc's floor: between the reveal and the rim, and inside the rim
            HotelKit.Face(m, Disc, Z, P(RimOut, a0, back), P(DiscR - PanelSlope, a0, back), P(DiscR - PanelSlope, a1, back), P(RimOut, a1, back));
            HotelKit.Face(m, Disc, Z, P(HubR, a0, back), P(RimIn, a0, back), P(RimIn, a1, back), P(HubR, a1, back));
            // the rim: its top, its outer and inner slopes
            const float B = 3;
            HotelKit.Face(m, Relief, Z, P(RimIn + B, a0, rim), P(RimOut - B, a0, rim), P(RimOut - B, a1, rim), P(RimIn + B, a1, rim));
            HotelKit.Face(m, Reveal, -inward + Z, P(RimOut - B, a0, rim), P(RimOut, a0, back), P(RimOut, a1, back), P(RimOut - B, a1, rim));
            HotelKit.Face(m, Sunk, inward + Z, P(RimIn + B, a0, rim), P(RimIn, a0, back), P(RimIn, a1, back), P(RimIn + B, a1, rim));
        }
        // the spokes: six bars from the hub to the rim, on the disc
        for (var k = 0; k < 6; k++)
        {
            var a = MathF.Tau * k / 6 + MathF.PI / 2;
            var dir = new Vector2(MathF.Cos(a), MathF.Sin(a));
            Stroke(m, Relief, c + dir * (HubR + 2), c + dir * (RimIn - 3), rim - 2, SpokeHalf);
        }
        // the hub: a low four-sided point
        var tip = new Vector3(c.X, c.Y, rim + 4);
        for (var k = 0; k < 4; k++)
        {
            float a0 = MathF.Tau * k / 4, a1 = MathF.Tau * (k + 1) / 4, am = (a0 + a1) / 2;
            HotelKit.Face(m, Relief, new Vector3(MathF.Cos(am), MathF.Sin(am), 0) + Z * 2, P(HubR, a0, back), P(HubR, a1, back), tip);
        }
    }

    // The runes' strokes, each a line of points in its glyph's box (0..1 across, 0..1 up): elder futhark's shapes, by the letter they
    // stand for
    private static readonly Dictionary<char, Vector2[][]> Glyphs = new()
    {
        ['H'] = new[] { L(0.2f, 0, 0.2f, 1), L(0.8f, 0, 0.8f, 1), L(0.2f, 0.62f, 0.8f, 0.38f) },
        ['E'] = new[] { L(0.2f, 0, 0.2f, 1), L(0.8f, 0, 0.8f, 1), L(0.2f, 1, 0.5f, 0.62f, 0.8f, 1) },
        ['R'] = new[] { L(0.25f, 0, 0.25f, 1), L(0.25f, 1, 0.75f, 0.76f, 0.25f, 0.52f, 0.78f, 0) },
        ['A'] = new[] { L(0.25f, 0, 0.25f, 1), L(0.25f, 1, 0.75f, 0.74f), L(0.25f, 0.74f, 0.75f, 0.48f) },
        ['N'] = new[] { L(0.5f, 0, 0.5f, 1), L(0.2f, 0.66f, 0.8f, 0.36f) },
        ['T'] = new[] { L(0.5f, 0, 0.5f, 1), L(0.15f, 0.7f, 0.5f, 1, 0.85f, 0.7f) },
        ['K'] = new[] { L(0.72f, 1, 0.28f, 0.5f, 0.72f, 0) },
        ['O'] = new[] { L(0.5f, 1, 0.82f, 0.66f, 0.5f, 0.32f, 0.18f, 0.66f, 0.5f, 1), L(0.5f, 0.32f, 0.12f, 0), L(0.5f, 0.32f, 0.88f, 0) },
        ['F'] = new[] { L(0.25f, 0, 0.25f, 1), L(0.25f, 0.56f, 0.78f, 0.84f), L(0.25f, 0.82f, 0.7f, 1.04f) },
        ['B'] = new[] { L(0.28f, 0, 0.28f, 1), L(0.28f, 1, 0.74f, 0.75f, 0.28f, 0.5f, 0.74f, 0.25f, 0.28f, 0) },
        ['U'] = new[] { L(0.22f, 0, 0.22f, 1, 0.8f, 0.68f, 0.8f, 0) },
        ['D'] = new[] { L(0.15f, 0, 0.15f, 1, 0.85f, 0, 0.85f, 1, 0.15f, 0) },
        ['L'] = new[] { L(0.3f, 0, 0.3f, 1), L(0.3f, 1, 0.75f, 0.7f) },
        ['P'] = new[] { L(0.22f, 0, 0.22f, 1), L(0.22f, 1, 0.62f, 0.8f, 0.82f, 0.94f), L(0.22f, 0, 0.62f, 0.2f, 0.82f, 0.06f) },
        ['I'] = new[] { L(0.5f, 0, 0.5f, 1) },
        ['M'] = new[] { L(0.15f, 0, 0.15f, 1, 0.85f, 0.55f), L(0.85f, 0, 0.85f, 1, 0.15f, 0.55f) },
    };
    private static Vector2[] L(params float[] xy) => Enumerable.Range(0, xy.Length / 2).Select(k => new Vector2(xy[2 * k], xy[2 * k + 1])).ToArray();
}

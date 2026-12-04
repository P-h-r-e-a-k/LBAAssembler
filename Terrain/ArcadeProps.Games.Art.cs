using System.Numerics;

namespace LBAAssembler.Terrain;

// The kit the arcade's games are modelled with (ArcadeProps.Games.cs): flat art on any plane -- polygons, discs, the arcs of rings, stars,
// the arcade's pixel lettering -- each laid a hair proud of what it is on (the engine draws a body's polygons farthest corner first: a
// part inside a bigger face's outline comes after it); parts built square and turned into place; slabs of a profile with bevelled
// sides (BuildCabinet's way); prisms, blades, beams, ribbons and ramps; legs with their levellers.
internal static partial class ArcadeProps
{
    // A plane to lay art on: At(a, b) the place a across and b up it, N the way it faces (given, not worked out: a mirrored plane draws
    // the same art turned round, as a cabinet's two sides are), Up(d) the same plane d proud of it
    private readonly record struct GamePlane(Vector3 O, Vector3 R, Vector3 U, Vector3 N)
    {
        public Vector3 At(float a, float b) => O + R * a + U * b;
        public GamePlane Up(float d) => this with { O = O + N * d };
        public static GamePlane Facing(Vector3 origin, Vector3 right, Vector3 up) => new(origin, right, up, Vector3.Normalize(Vector3.Cross(right, up)));
    }

    // A convex polygon on the plane, its corners round it in order (either way), shared, cut into quads fanned from its first corner;
    // unlit (a lamp, a print lit from behind) or lit (paint: its light share `light`)
    private static void GameFill(CarMesh m, GamePlane p, int colour, bool lit, float light, IReadOnlyList<(float A, float B)> pts)
    {
        m.Light = light;
        var hs = new int[pts.Count];
        float ca = 0, cb = 0;
        for (var i = 0; i < pts.Count; i++) { hs[i] = m.P(0, p.At(pts[i].A, pts[i].B)); ca += pts[i].A; cb += pts[i].B; }
        var towards = p.At(ca / pts.Count, cb / pts.Count) + p.N * 1000;
        for (var k = 1; k + 1 < hs.Length; k += 2)
            m.In(k + 2 < hs.Length ? new[] { hs[0], hs[k], hs[k + 1], hs[k + 2] } : new[] { hs[0], hs[k], hs[k + 1] }, colour, towards, !lit);
    }
    private static void GameFlat(CarMesh m, GamePlane p, int colour, params (float A, float B)[] pts) => GameFill(m, p, colour, false, 1, pts);
    private static void GamePaint(CarMesh m, GamePlane p, Finish f, params (float A, float B)[] pts) => GameFill(m, p, f.Colour, true, f.Light, pts);
    private static void GameRect(CarMesh m, GamePlane p, int colour, float a0, float b0, float a1, float b1) => GameFlat(m, p, colour, (a0, b0), (a1, b0), (a1, b1), (a0, b1));
    private static void GameRect(CarMesh m, GamePlane p, Finish f, float a0, float b0, float a1, float b1) => GamePaint(m, p, f, (a0, b0), (a1, b0), (a1, b1), (a0, b1));

    // Points round an ellipse centred (a, b): n of them for a whole turn, or n + 1 from deg0 to deg1 (0 along +a, 90 along +b)
    private static (float A, float B)[] GameRound(float a, float b, float ra, float rb, int n, float deg0 = 0, float deg1 = 360)
    {
        var whole = MathF.Abs(deg1 - deg0) >= 359.9f;
        return Enumerable.Range(0, whole ? n : n + 1).Select(k =>
        {
            var t = (deg0 + (deg1 - deg0) * k / n) * MathF.PI / 180;
            return (a + ra * MathF.Cos(t), b + rb * MathF.Sin(t));
        }).ToArray();
    }
    private static void GameDisc(CarMesh m, GamePlane p, int colour, float a, float b, float r, int n = 8, float squash = 1, float phase = 0) =>
        GameFill(m, p, colour, false, 1, GameRound(a, b, r, r * squash, n, phase, phase + 360));
    private static void GameDisc(CarMesh m, GamePlane p, Finish f, float a, float b, float r, int n = 8, float squash = 1, float phase = 0) =>
        GameFill(m, p, f.Colour, true, f.Light, GameRound(a, b, r, r * squash, n, phase, phase + 360));

    // A band of a ring round (a, b), r0 to r1 out, from deg0 to deg1 in `steps` (its points shared; r0 0: a fan of slices), each step in
    // colourOf(k)'s colour if given (a roulette wheel's pockets; less than 0 left out); unlit, or lit (paint) with its light share `light`
    private static void GameBand(CarMesh m, GamePlane p, int colour, float a, float b, float r0, float r1, float deg0, float deg1, int steps, Func<int, int>? colourOf = null, float squash = 1, float light = -1)
    {
        var lit = light >= 0;
        m.Light = lit ? light : 1;
        var towards = p.At(a, b) + p.N * 1000;
        int Pt(float r, int k) { var t = (deg0 + (deg1 - deg0) * k / steps) * MathF.PI / 180; return m.P(0, p.At(a + r * MathF.Cos(t), b + r * squash * MathF.Sin(t))); }
        var outer = Enumerable.Range(0, steps + 1).Select(k => Pt(r1, k)).ToArray();
        var inner = r0 > 0 ? Enumerable.Range(0, steps + 1).Select(k => Pt(r0, k)).ToArray() : null;
        var hub = r0 > 0 ? -1 : m.P(0, p.At(a, b));
        for (var k = 0; k < steps; k++)
        {
            var c = colourOf?.Invoke(k) ?? colour;
            if (c < 0) continue;
            m.In(inner is null ? new[] { hub, outer[k], outer[k + 1] } : new[] { inner[k], inner[k + 1], outer[k + 1], outer[k] }, c, towards, unlit: !lit);
        }
    }

    // A lamp's glow as a lit finish: its colour a little down its ramp, taking little light (a pop bumper's ring, a lit button's cap -- bright
    // whichever way it faces)
    private static Finish GameGlow(int lamp, float light = 0.25f)
    {
        var row = lamp / 16;
        var low = row == 15 ? 241 : row == 0 ? 1 : row * 16;
        return new Finish(Math.Max(low, lamp - 2), light);
    }

    // A star of `spikes` points round (a, b), r out to its tips (its middle a polygon, a spike on each side)
    private static void GameStar(CarMesh m, GamePlane p, int colour, float a, float b, float r, int spikes = 5, float inner = 0.45f, float deg = 90)
    {
        var towards = p.At(a, b) + p.N * 1000;
        int At(float rr, float k) { var t = (deg + 360f * k / spikes) * MathF.PI / 180; return m.P(0, p.At(a + rr * MathF.Cos(t), b + rr * MathF.Sin(t))); }
        var ins = Enumerable.Range(0, spikes).Select(k => At(r * inner, k + 0.5f)).ToArray();
        for (var k = 1; k + 1 < spikes; k += 2)
            m.In(k + 2 < spikes ? new[] { ins[0], ins[k], ins[k + 1], ins[k + 2] } : new[] { ins[0], ins[k], ins[k + 1] }, colour, towards, unlit: true);
        for (var k = 0; k < spikes; k++) m.In(new[] { ins[(k + spikes - 1) % spikes], At(r, k), ins[k] }, colour, towards, unlit: true);
    }

    // `text` in the arcade's pixel font (ARCADE.CPP's PixGlyph, Glyph here) on the plane, centred on a, its foot at b, each pixel px square
    // (grown, or shrunk, by `grow` at every side: a glow round it); its glyphs' runs joined into rectangles, their corners shared
    private static float GameTextWide(string text, float px) => (text.Length * 6 - 1) * px;
    private static void GameText(CarMesh m, GamePlane p, string text, float px, float a, float b, int colour, float grow = 0)
    {
        var left = a - GameTextWide(text, px) / 2;
        var towards = p.At(a, b) + p.N * 1000;
        var lattice = new Dictionary<(float, float), int>();
        int Pt(float x, float y) { if (!lattice.TryGetValue((x, y), out var h)) lattice[(x, y)] = h = m.P(0, p.At(x, y)); return h; }
        for (var k = 0; k < text.Length; k++)
        {
            if (Glyph(text[k]) is not { } g) continue;
            var used = new bool[7, 5];
            for (var r = 0; r < 7; r++)
                for (var c = 0; c < 5; c++)
                {
                    if (used[r, c] || (g[r] >> (4 - c) & 1) == 0) continue;
                    var c1 = c;
                    while (c1 + 1 < 5 && !used[r, c1 + 1] && (g[r] >> (4 - (c1 + 1)) & 1) == 1) c1++;
                    var r1 = r;
                    bool Row(int rr) { for (var cc = c; cc <= c1; cc++) if (used[rr, cc] || (g[rr] >> (4 - cc) & 1) == 0) return false; return true; }
                    while (r1 + 1 < 7 && Row(r1 + 1)) r1++;
                    for (var rr = r; rr <= r1; rr++) for (var cc = c; cc <= c1; cc++) used[rr, cc] = true;
                    float x0 = left + (k * 6 + c) * px - grow, x1 = left + (k * 6 + c1 + 1) * px + grow, y1 = b + (7 - r) * px + grow, y0 = b + (7 - r1 - 1) * px - grow;
                    m.In(new[] { Pt(x0, y0), Pt(x1, y0), Pt(x1, y1), Pt(x0, y1) }, colour, towards, unlit: true);
                }
        }
    }

    // A part built square (x, y, z) and set at `origin` with its axes along x, y and z (a turn: no mirror -- each face keeps facing out)
    private static void GamePlace(CarMesh m, Vector3 origin, Vector3 x, Vector3 y, Vector3 z, Action build)
    {
        var from = m.Count;
        build();
        m.MoveFrom(from, v => origin + x * v.X + y * v.Y + z * v.Z);
    }

    // A slab: its outline `zy` (z, y) round anticlockwise (z to the right, y up: its foot from the back to the front first), from x0 to x1;
    // each side's panel inset `bevel`, the bevels round it in `mould` (none along an edge facing down: under it, never seen), the faces
    // between the sides each in edge(i)'s finish (edge i from zy[i] to zy[i+1]; null left open). `back`: the side at x1 a plain panel, no
    // bevels (against a wall). Returns the side panels' outline (the art's).
    private static Vector2[] GameSlab(CarMesh m, Vector2[] zy, float x0, float x1, float bevel, Finish side, Finish mould, Func<int, Finish?> edge, bool back = false)
    {
        int n = zy.Length;
        var normals = Enumerable.Range(0, n).Select(i => { var d = zy[(i + 1) % n] - zy[i]; return Vector2.Normalize(new Vector2(d.Y, -d.X)); }).ToArray();
        var inset = new Vector2[n];
        for (var i = 0; i < n; i++)
        {
            int p = (i + n - 1) % n;
            inset[i] = Meet(normals[p], Vector2.Dot(normals[p], zy[i]) - bevel, normals[i], Vector2.Dot(normals[i], zy[i]) - bevel);
        }
        static Vector3 V(float x, Vector2 q) => new(x, q.Y, q.X);
        foreach (var (s, x, xi) in new[] { (-1f, x0, x0 + bevel), (1f, x1, x1 - bevel) })
        {
            var plain = back && s > 0;
            var outline = plain ? zy : inset;
            m.Light = side.Light;
            var hs = outline.Select(q => m.P(0, V(x, q))).ToArray();
            foreach (var (a, b, c) in EarClip(outline)) m.In(new[] { hs[a], hs[b], hs[c] }, side.Colour, V(x, outline[a]) + s * X * 1000);
            if (plain) continue;
            for (var i = 0; i < n; i++)
            {
                if (normals[i].Y < -0.7f) continue;
                var j = (i + 1) % n;
                HotelKit.Face(m, mould, new Vector3(s, normals[i].Y, normals[i].X), V(x, inset[i]), V(x, inset[j]), V(xi, zy[j]), V(xi, zy[i]));
            }
        }
        float e0 = x0 + bevel, e1 = back ? x1 : x1 - bevel;
        for (var i = 0; i < n; i++)
        {
            if (edge(i) is not { } f) continue;
            var j = (i + 1) % n;
            HotelKit.Face(m, f, new Vector3(0, normals[i].Y, normals[i].X), V(e0, zy[i]), V(e1, zy[i]), V(e1, zy[j]), V(e0, zy[j]));
        }
        return inset;
    }

    // A prism standing `height` (from `lift`) off the plane on a convex outline: its top in `top`, its sides each their own corners, lit as
    // the planes they are (`sides` false: only the top -- a decal's thickness)
    private static void GamePrism(CarMesh m, GamePlane p, IReadOnlyList<(float A, float B)> outline, float height, Finish top, Finish side, float lift = 0)
    {
        GameFill(m, p.Up(lift + height), top.Colour, true, top.Light, outline);
        var centre = p.At(outline.Average(q => q.A), outline.Average(q => q.B)) + p.N * (lift + height / 2);
        GamePlane lo = p.Up(lift), hi = p.Up(lift + height);
        m.Light = side.Light;
        for (var i = 0; i < outline.Count; i++)
        {
            var (a0, b0) = outline[i];
            var (a1, b1) = outline[(i + 1) % outline.Count];
            m.Out(new[] { m.P(0, lo.At(a0, b0)), m.P(0, lo.At(a1, b1)), m.P(0, hi.At(a1, b1)), m.P(0, hi.At(a0, b0)) }, side.Colour, centre);
        }
    }

    // A thin blade standing on the plane from (a0, b0) to (a1, b1): its two long sides and its top (a lane's guide, a rail)
    private static void GameBlade(CarMesh m, GamePlane p, float a0, float b0, float a1, float b1, float height, float thick, Finish f, Finish? top = null)
    {
        var d = Vector2.Normalize(new Vector2(a1 - a0, b1 - b0));
        var n = new Vector2(-d.Y, d.X) * thick / 2;
        var outline = new (float, float)[] { (a0 + n.X, b0 + n.Y), (a1 + n.X, b1 + n.Y), (a1 - n.X, b1 - n.Y), (a0 - n.X, b0 - n.Y) };
        GameFill(m, p.Up(height), (top ?? f).Colour, true, (top ?? f).Light, outline);
        var centre = p.At((a0 + a1) / 2, (b0 + b1) / 2) + p.N * height / 2;
        GamePlane hi = p.Up(height);
        m.Light = f.Light;
        foreach (var (i, j) in new[] { (0, 1), (2, 3) })
            m.Out(new[] { m.P(0, p.At(outline[i].Item1, outline[i].Item2)), m.P(0, p.At(outline[j].Item1, outline[j].Item2)), m.P(0, hi.At(outline[j].Item1, outline[j].Item2)), m.P(0, hi.At(outline[i].Item1, outline[i].Item2)) }, f.Colour, centre);
    }

    // A wall along a path on the plane, `height` tall: its face towards the path's left (its inner side, round a curve) and its top, their
    // points shared along it (a curved wall lit smoothly round)
    private static void GameRibbon(CarMesh m, GamePlane p, IReadOnlyList<(float A, float B)> path, float height, float thick, Finish f, bool bothFaces = false)
    {
        m.Light = f.Light;
        int count = path.Count;
        var rows = new int[count][];
        for (var k = 0; k < count; k++)
        {
            var (pa, pb) = path[Math.Max(0, k - 1)];
            var (na, nb) = path[Math.Min(count - 1, k + 1)];
            var d = Vector2.Normalize(new Vector2(na - pa, nb - pb));
            var left = new Vector2(-d.Y, d.X);
            var (a, b) = path[k];
            Vector2 inner = new Vector2(a, b) + left * thick / 2, outer = new Vector2(a, b) - left * thick / 2;
            rows[k] = new[] { m.P(0, p.At(inner.X, inner.Y)), m.P(0, p.Up(height).At(inner.X, inner.Y)), m.P(0, p.Up(height).At(outer.X, outer.Y)), bothFaces ? m.P(0, p.At(outer.X, outer.Y)) : -1 };
        }
        for (var k = 0; k + 1 < count; k++)
        {
            var (a, b) = path[k];
            var (a1, b1) = path[k + 1];
            var d = Vector2.Normalize(new Vector2(a1 - a, b1 - b));
            var left = new Vector2(-d.Y, d.X);
            var mid = p.At((a + a1) / 2, (b + b1) / 2) + p.N * height / 2;
            m.In(new[] { rows[k][0], rows[k + 1][0], rows[k + 1][1], rows[k][1] }, f.Colour, mid + (p.R * left.X + p.U * left.Y) * 1000);
            m.In(new[] { rows[k][1], rows[k + 1][1], rows[k + 1][2], rows[k][2] }, f.Colour, mid + p.N * 1000);
            if (bothFaces) m.In(new[] { rows[k][2], rows[k + 1][2], rows[k + 1][3], rows[k][3] }, f.Colour, mid - (p.R * left.X + p.U * left.Y) * 1000);
        }
    }

    // A ramp (a pinball's): a channel along a path of (a, b, height over the plane), `wide` across: its floor and its two walls `wall` high,
    // each wall its inner face, its top and its outer face; its points shared along it (lit smoothly, as moulded plastic is)
    private static void GameRamp(CarMesh m, GamePlane p, IReadOnlyList<(float A, float B, float H)> path, float wide, float wall, Finish floor, Finish side)
    {
        int count = path.Count;
        var rows = new int[count][];
        Vector3 At(Vector2 q, float h) => p.At(q.X, q.Y) + p.N * h;
        for (var k = 0; k < count; k++)
        {
            var (pa, pb, _) = path[Math.Max(0, k - 1)];
            var (na, nb, _) = path[Math.Min(count - 1, k + 1)];
            var d = Vector2.Normalize(new Vector2(na - pa, nb - pb));
            var left = new Vector2(-d.Y, d.X);
            var (a, b, h) = path[k];
            var c = new Vector2(a, b);
            m.Light = floor.Light;
            int fl = m.P(0, At(c + left * wide / 2, h)), fr = m.P(0, At(c - left * wide / 2, h));
            m.Light = side.Light;
            int lt = m.P(0, At(c + left * wide / 2, h + wall)), lo = m.P(0, At(c + left * (wide / 2 + 10), h + wall)), lb = m.P(0, At(c + left * (wide / 2 + 10), h - 6));
            int rt = m.P(0, At(c - left * wide / 2, h + wall)), ro = m.P(0, At(c - left * (wide / 2 + 10), h + wall)), rb = m.P(0, At(c - left * (wide / 2 + 10), h - 6));
            rows[k] = new[] { fl, fr, lt, lo, lb, rt, ro, rb };
        }
        for (var k = 0; k + 1 < count; k++)
        {
            int[] r0 = rows[k], r1 = rows[k + 1];
            var (a, b, h) = path[k];
            var (a1, b1, h1) = path[k + 1];
            var d = Vector2.Normalize(new Vector2(a1 - a, b1 - b));
            var left = p.R * -d.Y + p.U * d.X;
            var mid = p.At((a + a1) / 2, (b + b1) / 2) + p.N * ((h + h1) / 2);
            m.In(new[] { r0[0], r1[0], r1[1], r0[1] }, floor.Colour, mid + p.N * 1000);
            // (the left wall: in, over, out; the right the same)
            m.In(new[] { r0[0], r1[0], r1[2], r0[2] }, side.Colour, mid - left * 1000);
            m.In(new[] { r0[2], r1[2], r1[3], r0[3] }, side.Colour, mid + p.N * 1000);
            m.In(new[] { r0[3], r1[3], r1[4], r0[4] }, side.Colour, mid + left * 2000);
            m.In(new[] { r0[1], r1[1], r1[5], r0[5] }, side.Colour, mid + left * 1000);
            m.In(new[] { r0[5], r1[5], r1[6], r0[6] }, side.Colour, mid + p.N * 1000);
            m.In(new[] { r0[6], r1[6], r1[7], r0[7] }, side.Colour, mid - left * 2000);
        }
    }

    // A bar from a to b, w across and h deep (h along `up` squared to the bar), its faces hard; bevelled if asked
    private static void GameBeam(CarMesh m, Vector3 a, Vector3 b, float w, float h, Finish f, Vector3? up = null, float bevel = 0)
    {
        var len = Vector3.Distance(a, b);
        var z = (b - a) / len;
        var x = Vector3.Normalize(Vector3.Cross(up ?? (MathF.Abs(z.Y) > 0.9f ? Z : Y), z));
        var y = Vector3.Cross(z, x);
        GamePlace(m, a, x, y, z, () =>
        {
            if (bevel > 0) HotelKit.BevelBox(m, new Vector3(0, 0, len / 2), new Vector3(w, h, len), bevel, f);
            else HotelKit.HardBox(m, new Vector3(0, 0, len / 2), new Vector3(w, h, len), f);
        });
    }

    // A tapered leg standing on its leveller: the leveller's hex foot and stem, then the leg's four faces (each its own corners), square,
    // r0 across at its foot and r1 at `top`
    private static void GameLeg(CarMesh m, Vector3 foot, float top, float r0, float r1, Finish leg, Finish leveller)
    {
        HotelKit.Turned(m, foot, new[] { (34f, 0f), (34f, 16f), (14f, 26f) }, 5, leveller, 0.5f);
        float y0 = foot.Y + 40;
        Vector3 P(float sx, float sz, bool up) => foot + new Vector3(sx * (up ? r1 : r0), (up ? top : y0) - foot.Y, sz * (up ? r1 : r0));
        foreach (var (ax, az, bx, bz, n) in new[] { (-1, 1, 1, 1, Z), (1, 1, 1, -1, X), (1, -1, -1, -1, -Z), (-1, -1, -1, 1, -X) })
            HotelKit.Face(m, leg, n, P(ax, az, false), P(bx, bz, false), P(bx, bz, true), P(ax, az, true));
    }

    // A round push button (a lamp in it if lit) standing off a face at c along `axis`: its chrome bezel, its cap
    private static void GameButton(CarMesh m, Vector3 c, Vector3 axis, float r, Finish bezel, Finish cap, int n = 6)
    {
        var u = Vector3.Normalize(Vector3.Cross(axis, MathF.Abs(axis.Y) > 0.9f ? X : Y));
        var v = Vector3.Cross(axis, u);
        HotelKit.Lathe(m, c, axis, u, v, new[] { (r * 1.4f, 0f), (r * 1.4f, r * 0.35f), (r, r * 0.6f), (0f, r * 1.05f) }, n, k => k < 2 ? bezel : cap);
    }
}

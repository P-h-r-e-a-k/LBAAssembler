using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// The velodrome's models, its island's objects: every surface a grid of textured, smoothly lit polygons with its own true normals, made from
// the same shapes the engine has him walk and ride on (Deck, and VELOMAP.TXT's lines of it). Everything is seen from inside the hall only:
// the wall, the roof, the columns and the stands have no backs, and what stands out from the wall -- its columns, its entablature, its foot's ledge,
// its doors -- is left out while the view is behind it (Part.Behind), so a view that stands outside the wall looks in through it.
internal static partial class DomeVelodrome
{
    // a corner: where (the oval's frame: a, up, b), which way its surface looks there, and its light when it has one of its own
    private readonly record struct Corner(double A, double Y, double B, double Na, double Ny, double Nb, double Level = -1);

    // A part of the hall on one page, cut into bodies of at most MostPoints corners as it is made (Cut: a new one here, so that each is a compact
    // piece the engine can leave out when it is out of view)
    private const int MostPoints = 900;
    private sealed class Part(string name, Page page)
    {
        public readonly string Name = name;
        public readonly Page Page = page;
        public readonly List<(List<Corner> Corners, List<Face> Faces, List<uint> Textures, (double A, double B, double R)? Hides)> Bodies = new();
        private readonly Dictionary<Corner, int> known = new();
        private readonly Dictionary<uint, int> handles = new();

        public void Cut() { known.Clear(); handles.Clear(); open = false; hides = null; }
        private bool open;
        // ... a piece of the wall's dressing, `k` of the wall's parts round it and `r` out from the middle: not drawn by the engine while the
        // view is further out that way than it (VELOMAP.TXT's hide lines, RACEHALL.INC RaceMod_HallHides)
        public void Behind(double k, double r) { Cut(); var (a, b) = WallAt(k, 1); hides = (a, b, r); }
        private (double A, double B, double R)? hides;

        // a polygon of 3 or 4 corners, its texture's texels at each; facing as its corners' normals do. Drawn with its picture in true perspective
        // (Lba2Type 18, textured and smoothly lit): stretched straight across the screen, as the game's own are, the boards' joints ran in waves
        // under a view as near as the bike's. Not `plain` ones, all of one colour
        public void Add(ReadOnlySpan<Corner> c, ReadOnlySpan<(double U, double V)> uv, uint texture, bool plain = false)
        {
            if (open && Bodies[^1].Corners.Count + c.Length > MostPoints) { var was = hides; Cut(); hides = was; }
            if (!open) { Bodies.Add((new(), new(), new(), hides)); open = true; }
            var (corners, faces, textures, _) = Bodies[^1];
            if (!handles.TryGetValue(texture, out var handle)) { handle = handles[texture] = textures.Count; textures.Add(texture); }
            var ids = new int[c.Length];
            var coords = new int[c.Length * 2];
            // (within the page's 256: whole repeats taken off)
            double mu = (texture >> 16 & 0xFF) + 1, mv = (texture >> 24) + 1, u0 = double.MaxValue, v0 = double.MaxValue;
            foreach (var t in uv) { u0 = Math.Min(u0, t.U); v0 = Math.Min(v0, t.V); }
            u0 = Math.Floor(u0 / mu + 1e-6) * mu; v0 = Math.Floor(v0 / mv + 1e-6) * mv;
            for (var i = 0; i < c.Length; i++)
            {
                if (!known.TryGetValue(c[i], out ids[i])) { ids[i] = known[c[i]] = corners.Count; corners.Add(c[i]); }
                coords[i * 2] = (int)Math.Clamp(Math.Round((uv[i].U - u0) * 256), 0, 65535);
                coords[i * 2 + 1] = (int)Math.Clamp(Math.Round((uv[i].V - v0) * 256), 0, 65535);
            }
            // (wound to face its normals, in the world's frame)
            Vector3 W(Corner q) { var (x, z) = World(q.A, q.B); return new((float)x, (float)q.Y, (float)z); }
            Vector3 p0 = W(c[0]), n = Vector3.Cross(W(c[1]) - p0, W(c[2]) - p0);
            if (c.Length == 4) n += Vector3.Cross(W(c[2]) - p0, W(c[3]) - p0);
            double na = 0, ny = 0, nb = 0;
            foreach (var q in c) { na += q.Na; ny += q.Ny; nb += q.Nb; }
            var out_ = new Vector3((float)(na * Ax - nb * Az), (float)ny, (float)(na * Az + nb * Ax));
            if (n.LengthSquared() < 1) return;
            if (Vector3.Dot(n, out_) < 0)
            {
                Array.Reverse(ids);
                var back = new int[coords.Length];
                for (var i = 0; i < ids.Length; i++) (back[i * 2], back[i * 2 + 1]) = (coords[(ids.Length - 1 - i) * 2], coords[(ids.Length - 1 - i) * 2 + 1]);
                coords = back;
            }
            // (begun at its squarest corner: the engine tells a face's front from its back by its first three, and one whose first three lie on a
            // line -- a square of the floor cut along the wall -- it never draws)
            if (ids.Length == 4)
            {
                var p = ids.Select(i => W(corners[i])).ToArray();
                var first = Enumerable.Range(0, 4).MaxBy(i => Vector3.Cross(p[(i + 1) % 4] - p[i], p[(i + 2) % 4] - p[(i + 1) % 4]).LengthSquared());
                ids = Enumerable.Range(0, 4).Select(i => ids[(first + i) % 4]).ToArray();
                coords = Enumerable.Range(0, 8).Select(i => coords[(first * 2 + i) % 8]).ToArray();
            }
            faces.Add(new Face(ids, 0, Texture: new FaceTexture(handle, coords), Lba2Type: plain ? -1 : 18));
        }
        public void Quad(Corner c0, Corner c1, Corner c2, Corner c3, uint texture, (double, double) t0, (double, double) t1, (double, double) t2, (double, double) t3) =>
            Add([c0, c1, c2, c3], [t0, t1, t2, t3], texture);
        // ... of one plain colour
        public void Plain(Corner c0, Corner c1, Corner c2, Corner c3, Paint paint)
        {
            var (entry, u, v) = Page.Swatch(paint);
            Add([c0, c1, c2, c3], [(u, v), (u + 1.6, v), (u + 1.6, v + 1.6), (u, v + 1.6)], entry, true);
        }
        public void Plain3(Corner c0, Corner c1, Corner c2, Paint paint)
        {
            var (entry, u, v) = Page.Swatch(paint);
            Add([c0, c1, c2], [(u, v), (u + 1.6, v), (u + 1.6, v + 1.6)], entry, true);
        }
        // a flat four-cornered face looking `n`, plain: its corners in order round it
        public void Flat((double A, double Y, double B) p0, (double A, double Y, double B) p1, (double A, double Y, double B) p2, (double A, double Y, double B) p3, (double A, double Y, double B) n, Paint paint)
        {
            Corner C((double A, double Y, double B) p) => new(p.A, p.Y, p.B, n.A, n.Y, n.B);
            Plain(C(p0), C(p1), C(p2), C(p3), paint);
        }
    }

    // ------------------------------------------------------------------------------------------------ round the oval
    // A station of the oval: where on its spine, its way out from there, how far round (the boards' joints: 0 to 1 a repeat, whole numbers the
    // repeats' ends), and the strip across the boards that starts there (0 none, 1 the finish line, 2 the 200 m line, 3 the pursuit line)
    private sealed record Station(double Spine, double Na, double Nb, double Repeat, int Strip, bool Gate)
    {
        public (double A, double B) At(double d) => (Spine + Na * d, Nb * d);
    }
    private const int TurnParts = 32, TurnRepeats = 4, StraightRepeats = 4;
    private const double StraightPiece = 620, FinishHalf = 150, LineHalf = 28, PursuitHalf = 34;

    private static List<Station> Round()
    {
        var list = new List<Station>();
        void Straight(int side)
        {
            // (`along` from -Lu to Lu the way round: to +a on the near side, to -a on the far)
            var lines = new List<(double At, double Half, int Strip)> { (0, PursuitHalf, 3) };
            if (side < 0) lines.Add((-FinishA, FinishHalf, 1)); else lines.Add((LineA200, LineHalf, 2));
            var cuts = new SortedSet<double> { -Lu, -GateHalf, GateHalf };
            for (var k = 1; k <= StraightRepeats; k++) cuts.Add(-Lu + 2 * Lu * k / StraightRepeats);
            foreach (var (at, half, _) in lines) { cuts.Add(at - half); cuts.Add(at + half); }
            var ends = cuts.ToList();
            for (var i = 0; i + 1 < ends.Count; i++)
            {
                if (ends[i + 1] - ends[i] < 1) continue;
                var n = Math.Max(1, (int)Math.Ceiling((ends[i + 1] - ends[i]) / StraightPiece));
                for (var k = 0; k < n; k++)
                {
                    double at = ends[i] + (ends[i + 1] - ends[i]) * k / n, mid = at + (ends[i + 1] - ends[i]) / n / 2;
                    var strip = lines.FirstOrDefault(l => Math.Abs(mid - l.At) < l.Half).Strip;
                    list.Add(new Station(side * at, 0, side, (at + Lu) / (2 * Lu) * StraightRepeats, strip, Math.Abs(mid) < GateHalf));
                }
            }
        }
        void Turn(int side)
        {
            for (var k = 0; k < TurnParts; k++)
            {
                var t = Math.PI * k / TurnParts;
                list.Add(new Station(side * Lu, side * Math.Sin(t), side * Math.Cos(t), (double)k / TurnParts * TurnRepeats, 0, false));
            }
        }
        Straight(1); Turn(1); Straight(-1); Turn(-1);
        return list;
    }

    private static double DeckAt(double a, double b) { Oval(a, b, out var d, out var psi, out _); return Deck(d, Bank(psi), out _); }
    private static Corner OnDeck(Station s, double d)
    {
        var (a, b) = s.At(d);
        // (the slope of the boards, found a little inside where they end)
        const double e = 6;
        var (ia, ib) = s.At(Math.Min(d, R3 - 2 * e));
        double ga = (DeckAt(ia + e, ib) - DeckAt(ia - e, ib)) / (2 * e), gb = (DeckAt(ia, ib + e) - DeckAt(ia, ib - e)) / (2 * e), l = Math.Sqrt(1 + ga * ga + gb * gb);
        return new Corner(a, DeckAt(a, b), b, -ga / l, 1 / l, -gb / l);
    }

    private static readonly double[] BoardCuts = { 0, Fillet / 2, Fillet, 420, 840, 1300, 1800, 2400, 3000, Wd };

    private static List<Part> Model(byte[] palette)
    {
        Paintings(palette);
        var parts = new List<Part>();
        Part New(string name, Page page) { var p = new Part(name, page); parts.Add(p); return p; }
        var round = Round();
        var count = round.Count;
        Station Next(int i) => round[(i + 1) % count];

        // ---- the boards, and the lines across them
        var track = New("the boards", boards);
        var lines = New("the lines across the boards", marks);
        for (var i = 0; i < count; i++)
        {
            Station s = round[i], n = Next(i);
            if (i % 12 == 0) track.Cut();
            double v0 = s.Repeat % 1 * 256, v1 = n.Repeat % 1 * 256;
            if (v1 < v0 + 1e-6) v1 = 256;
            for (var k = 0; k + 1 < BoardCuts.Length; k++)
            {
                double d0 = R2 + BoardCuts[k], d1 = R2 + BoardCuts[k + 1], u0 = BoardCuts[k] / Wd * 255.98, u1 = BoardCuts[k + 1] / Wd * 255.98;
                Corner c0 = OnDeck(s, d0), c1 = OnDeck(s, d1), c2 = OnDeck(n, d1), c3 = OnDeck(n, d0);
                if (s.Strip == 0) track.Quad(c0, c1, c2, c3, 0xFFFF0000u, (u0, v0), (u1, v0), (u1, v1 * 0.99995), (u0, v1 * 0.99995));
                else
                {
                    var (top, rows) = s.Strip switch { 1 => (64, FinishRows), 2 => (96, LineRows), _ => (100, LineRows) };
                    lines.Quad(c0, c1, c2, c3, Entry(0, top, 256, rows), (u0, 0.05), (u1, 0.05), (u1, rows - 0.05), (u0, rows - 0.05));
                }
            }
        }

        // ---- inside them: the cote d'azur up to the boards' foot, the band, its dark edge, the infield's white line
        var inner = New("the bands inside the boards", things);
        var ringCuts = new[] { R0 - InfieldLine, R0, R0 + 40, R1, R1 + (R2 - Fillet - R1) / 2, R2 - Fillet, R2 - Fillet / 2, R2 };
        for (var i = 0; i < count; i++)
        {
            Station s = round[i], n = Next(i);
            if (i % 24 == 0) inner.Cut();
            for (var k = 0; k + 1 < ringCuts.Length; k++)
            {
                double d0 = ringCuts[k], d1 = ringCuts[k + 1];
                Corner c0 = OnDeck(s, d0), c1 = OnDeck(s, d1), c2 = OnDeck(n, d1), c3 = OnDeck(n, d0);
                if (k < 2) { inner.Plain(c0, c1, c2, c3, k == 0 ? new Paint(3, 14) : new Paint(3, 3)); continue; }
                (double, double) T(Corner c) => (c.A / 16 + 4096, c.B / 16 + 4096);
                inner.Quad(c0, c1, c2, c3, k == 2 ? Band : Azure, T(c0), T(c1), T(c2), T(c3));
            }
        }
        Infield(New("the infield", things), round);
        Fence(New("the fence", things), round);
        Floor(New("the hall's floor", slate), round);
        foreach (var s in Stands) Stand(New(s.Name, things), s);
        PodiumSteps(New("the podium", things));
        Wall(New("the wall", stars), New("the wall's foot and its doors", things));
        Columns(New("the columns", things));
        Vault(New("the dome", vault));
        return parts;
    }

    // the infield: green, the Dome's name and its middle line; its round ends rings about the spine's ends
    private const double InfieldLine = 50;
    private static void Infield(Part p, List<Station> round)
    {
        const double edge = R0 - InfieldLine, lineHalf = 26;
        double nameRight = NameLeft + NameSplit * NamePixel, nameBottom = NameTop + 7 * NamePixel;
        Corner C(double a, double b) => new(a, FIn, b, 0, 1, 0);
        (double, double) T(Corner c) => (c.A / 16 + 4096, c.B / 16 + 4096);
        // the middle: on the straights' own stations, and where the name's letters start, part and end
        var cuts = new SortedSet<double>(round.Where(s => s.Na == 0).Select(s => Math.Round(s.Spine, 3))) { Lu, NameLeft, -NameLeft, nameRight, Lu - 300, 300 - Lu };
        var xs = cuts.ToList();
        xs = xs.Where((x, i) => i == 0 || x - xs[i - 1] > 0.01).ToList();
        var ys = new[] { -edge, NameTop, nameBottom, -lineHalf, lineHalf, 1000, edge };
        for (var i = 0; i + 1 < xs.Count; i++)
        {
            if (i % 12 == 0) p.Cut();
            for (var k = 0; k + 1 < ys.Length; k++)
            {
                double a0 = xs[i], a1 = xs[i + 1], b0 = ys[k], b1 = ys[k + 1];
                Corner c0 = C(a0, b0), c1 = C(a1, b0), c2 = C(a1, b1), c3 = C(a0, b1);
                if (k == 3 && a0 > 299 - Lu && a1 < Lu - 299) p.Plain(c0, c1, c2, c3, new Paint(3, 14));
                else if (k == 1 && a0 >= NameLeft - 0.1 && a1 <= 0.1 - NameLeft)
                {
                    var second = a0 > nameRight - 0.1;
                    double U(double a) => Math.Max(0.01, (a - (second ? nameRight : NameLeft)) / NamePixel * NameTexel);
                    p.Quad(c0, c1, c2, c3, second ? NameB : NameA, (U(a0), 0.02), (U(a1), 0.02), (U(a1), 7 * NameTexel - 0.02), (U(a0), 7 * NameTexel - 0.02));
                }
                else p.Quad(c0, c1, c2, c3, Green, T(c0), T(c1), T(c2), T(c3));
            }
        }
        // the ends
        foreach (var side in new[] { 1, -1 })
        {
            p.Cut();
            var turn = round.Where(s => s.Na != 0 && Math.Sign(s.Spine) == side || s.Na == 0 && Math.Abs(s.Spine - side * Lu) < 1).ToList();
            for (var k = 0; k < TurnParts; k++)
            {
                Station S(int j) { var t = Math.PI * j / TurnParts; return new Station(side * Lu, side * Math.Sin(t), side * Math.Cos(t), 0, 0, false); }
                Station s = S(k), n = S(k + 1);
                var rings = new[] { 0, 660, 1320, edge };
                for (var r = 0; r + 1 < rings.Length; r++)
                {
                    Corner At(Station q, double d) { var (a, b) = q.At(d); return C(a, b); }
                    Corner c0 = At(s, rings[r]), c1 = At(s, rings[r + 1]), c2 = At(n, rings[r + 1]), c3 = At(n, rings[r]);
                    if (r == 0) p.Add([c0, c1, c2], [T(c0), T(c1), T(c2)], Green);
                    else p.Quad(c0, c1, c2, c3, Green, T(c0), T(c1), T(c2), T(c3));
                }
            }
        }
    }

    // ------------------------------------------------------------------------------------------------ the fence on the boards' top edge
    // (white boards facing the track, a red band along their top; posts and two rails over them; its outer face round the turns down to the
    // floor, in the sponsors' colours with a white band)
    private static readonly Paint KickWhite = new(3, 14), KickRed = new(4, 9), RailPaint = new(3, 12), PostPaint = new(3, 9);
    private static readonly Paint[] Panels = { new(12, 6), new(4, 7), new(6, 11), new(11, 5) };
    private static void Fence(Part p, List<Station> round)
    {
        var count = round.Count;
        const double outer = R3 + Ft, dc = R3 + Ft / 2;
        double Top(Station s, double d) { var (a, b) = s.At(d); Oval(a, b, out _, out var psi, out _); return TopEdge(Bank(psi)); }
        Corner C(Station s, double d, double y, double no, double ny) { var (a, b) = s.At(d); return new(a, y, b, s.Na * no, ny, s.Nb * no); }
        void Strip(Station s, Station n, double d0, double y0, double e0, double d1, double y1, double e1, double no, double ny, Paint paint) =>
            p.Plain(C(s, d0, y0, no, ny), C(s, d1, y1, no, ny), C(n, d1, e1, no, ny), C(n, d0, e0, no, ny), paint);
        for (var i = 0; i < count; i++)
        {
            Station s = round[i], n = round[(i + 1) % count];
            if (i % 8 == 0) p.Cut();
            double t0 = Top(s, dc), t1 = Top(n, dc);
            if (s.Gate)
            {
                // (the gate's sill)
                Strip(s, n, R3, t0, t1, outer, t0, t1, 0, 1, new Paint(3, 7));
                continue;
            }
            Strip(s, n, R3, t0 - 20, t1 - 20, R3, t0 + KickH - 70, t1 + KickH - 70, -1, 0, KickWhite);
            Strip(s, n, R3, t0 + KickH - 70, t1 + KickH - 70, R3, t0 + KickH, t1 + KickH, -1, 0, KickRed);
            Strip(s, n, R3, t0 + KickH, t1 + KickH, outer, t0 + KickH, t1 + KickH, 0, 1, KickRed);
            Strip(s, n, outer, t0 + KickH - 70, t1 + KickH - 70, outer, t0 + KickH, t1 + KickH, 1, 0, KickRed);
            Strip(s, n, outer, t0 - 20, t1 - 20, outer, t0 + KickH - 70, t1 + KickH - 70, 1, 0, KickWhite);
            // (the outer face: a panel every four stations, the white band across them)
            if (s.Na != 0 || n.Na != 0)
            {
                var panel = Panels[i / 4 % 4];
                double[] up = { FOut - 20, FOut + 410, FOut + 590, FOut + 1500, 1e9 };
                for (var k = 0; k + 1 < up.Length; k++)
                {
                    double y0 = Math.Min(up[k], t0 - 20), y1 = Math.Min(up[k + 1], t0 - 20), e0 = Math.Min(up[k], t1 - 20), e1 = Math.Min(up[k + 1], t1 - 20);
                    if (y1 - y0 < 1 && e1 - e0 < 1) continue;
                    // (lit by the way it looks alone, the same all the way up: with the corners' own shadows too, so few of them so far apart,
                    // the panels had spikes of shade up them)
                    Corner P(Station q, double y) => C(q, outer, y, 1, 0) with { Level = LevelOf(Around * 0.8 + Direct * Math.Max(0, q.Na * Lamps.A + q.Nb * Lamps.B)) };
                    p.Plain(P(s, y0), P(s, y1), P(n, e1), P(n, e0), k == 1 ? new Paint(3, 14) : panel);
                }
            }
            // the rails: tubes of six sides
            foreach (var high in new[] { Rail1, Rail2 })
                for (var k = 0; k < 6; k++)
                {
                    Corner R(Station q, double top, int j)
                    {
                        double ang = Math.PI * 2 * j / 6, o = Math.Cos(ang), u = Math.Sin(ang);
                        return C(q, dc + o * RailR, top + high + u * RailR, o, u);
                    }
                    p.Plain(R(s, t0, k), R(s, t0, k + 1), R(n, t1, k + 1), R(n, t1, k), RailPaint);
                }
        }
        // the posts: every PostGap along the straights and round the turns; the gates' own, a ball on each
        p.Cut();
        void Post(Station s, double half, double high, bool ball)
        {
            var y = Top(s, dc) + KickH - 10;
            var to = Top(s, dc) + high;
            // (square to the fence: `t` along it, `o` out)
            double ta = -s.Nb, tb = s.Na;
            var (ma, mb) = s.At(dc);
            (double, double, double) At(double t, double o, double yy) => (ma + ta * t + s.Na * o, yy, mb + tb * t + s.Nb * o);
            (double, double, double) Way(double t, double o) => (ta * t + s.Na * o, 0, tb * t + s.Nb * o);
            for (var k = 0; k < 4; k++)
            {
                var (t, o) = k switch { 0 => (1, 0), 1 => (0, 1), 2 => (-1, 0), _ => (0, -1) };
                double t0 = (t - o) * half, o0 = (o + t) * half, t1 = (t + o) * half, o1 = (o - t) * half;
                p.Flat(At(t0, o0, y), At(t1, o1, y), At(t1, o1, to), At(t0, o0, to), Way(t, o), PostPaint);
            }
            p.Flat(At(-half, -half, to), At(half, -half, to), At(half, half, to), At(-half, half, to), (0, 1, 0), PostPaint);
            if (!ball) return;
            const int around = 8, rings = 4;
            const double r = 62;
            Corner B(int i, int j)
            {
                double lon = Math.PI * 2 * i / around, lat = Math.PI * (j / (double)rings - 0.5), c = Math.Cos(lat), na = c * Math.Cos(lon), nb = c * Math.Sin(lon), ny = Math.Sin(lat);
                return new(ma + na * r, to + r - 8 + ny * r, mb + nb * r, na, ny, nb);
            }
            for (var i = 0; i < around; i++)
                for (var j = 0; j < rings; j++)
                    if (j == rings - 1) p.Plain3(B(i, j), B(i + 1, j), B(0, rings), RailPaint);
                    else if (j == 0) p.Plain3(B(0, 0), B(i + 1, 1), B(i, 1), RailPaint);
                    else p.Plain(B(i, j), B(i + 1, j), B(i + 1, j + 1), B(i, j + 1), RailPaint);
        }
        foreach (var side in new[] { 1, -1 })
        {
            p.Cut();
            for (var k = (int)Math.Floor(Lu / PostGap); k >= 1; k--)
                foreach (var w in new[] { 1, -1 })
                    if (k * PostGap > GateHalf + 200) Post(new Station(w * k * PostGap, 0, side, 0, 0, false), PostHalf, PostH, false);
            foreach (var w in new[] { 1, -1 }) Post(new Station(w * (GateHalf + 45), 0, side, 0, 0, false), 42, PostH, true);
            var n = (int)Math.Round(Math.PI * dc / PostGap);
            for (var k = 0; k <= n; k++) { var t = Math.PI * k / n; Post(new Station(side * Lu, side * Math.Sin(t), side * Math.Cos(t), 0, 0, false), PostHalf, PostH, false); }
        }
    }

    // ------------------------------------------------------------------------------------------------ the floor round the bowl
    // (squares of a cell, those the bowl's rim or the wall cuts cut to them)
    private static void Floor(Part p, List<Station> round)
    {
        const double cell = 512;
        var rim = round.Select(s => s.At(R3 + Ft)).ToList();
        var wall = Enumerable.Range(0, WallParts).Select(k => WallAt(k, Rw + 30)).ToList();
        var groups = new Dictionary<(int, int), List<List<(double A, double B)>>>();
        for (var i = -32; i < 32; i++)
            for (var j = -32; j < 32; j++)
            {
                double a0 = i * cell, b0 = j * cell, ma = a0 + cell / 2, mb = b0 + cell / 2;
                if (Math.Sqrt(ma * ma + mb * mb) > Rw + 500) continue;
                Oval(ma, mb, out var d, out _, out _);
                if (d < R3 + Ft - 500) continue;
                // (under the stands, past their first row: nothing seen)
                if (Stands.Any(s => s.Side * mb > StandFront + cell && ma > s.A0 + cell && ma < s.A1 - cell)) continue;
                var poly = new List<(double A, double B)> { (a0, b0), (a0 + cell, b0), (a0 + cell, b0 + cell), (a0, b0 + cell) };
                if (Math.Sqrt(ma * ma + mb * mb) > Rw - 500) poly = Inside(poly, wall);
                var pieces = d > R3 + Ft + 500 ? new List<List<(double A, double B)>> { poly } : Beyond(poly, rim);
                var key = ((int)Math.Floor(i / 8.0), (int)Math.Floor(j / 8.0));
                if (!groups.TryGetValue(key, out var list)) groups[key] = list = new();
                list.AddRange(pieces.Where(q => q.Count >= 3));
            }
        foreach (var (_, polys) in groups.OrderBy(g => g.Key))
        {
            p.Cut();
            foreach (var poly in polys)
            {
                double ca = poly.Average(q => q.A), cb = poly.Average(q => q.B);
                // (each square of 4 cells one of the page's four)
                int sa = (int)Math.Floor(ca / 2048), sb = (int)Math.Floor(cb / 2048);
                var n = (int)(Hash(sa, sb, 3) % 4);
                var texture = Entry(n % 2 * 128, n / 2 * 128, 128, 128);
                Corner C((double A, double B) q) => new(q.A, FOut, q.B, 0, 1, 0);
                (double, double) T((double A, double B) q) => (Math.Clamp((q.A - sa * 2048) / 16, 0, 127.98), Math.Clamp((q.B - sb * 2048) / 16, 0, 127.98));
                for (var k = 1; k + 1 < poly.Count; k += 2)
                {
                    if (k + 2 < poly.Count) p.Quad(C(poly[0]), C(poly[k]), C(poly[k + 1]), C(poly[k + 2]), texture, T(poly[0]), T(poly[k]), T(poly[k + 1]), T(poly[k + 2]));
                    else p.Add([C(poly[0]), C(poly[k]), C(poly[k + 1])], [T(poly[0]), T(poly[k]), T(poly[k + 1])], texture);
                }
            }
        }
    }

    // a convex polygon on the left of the line from `p` to `q` (or its right), cut
    private static List<(double A, double B)> Half(List<(double A, double B)> poly, (double A, double B) p, (double A, double B) q, bool left)
    {
        double Side((double A, double B) r) => ((q.A - p.A) * (r.B - p.B) - (q.B - p.B) * (r.A - p.A)) * (left ? 1 : -1);
        var result = new List<(double A, double B)>();
        for (var i = 0; i < poly.Count; i++)
        {
            var (r, s) = (poly[i], poly[(i + 1) % poly.Count]);
            double sr = Side(r), ss = Side(s);
            if (sr >= 0) result.Add(r);
            if (sr > 0 && ss < 0 || sr < 0 && ss > 0) { var t = sr / (sr - ss); result.Add((r.A + (s.A - r.A) * t, r.B + (s.B - r.B) * t)); }
        }
        return Clean(result);
    }
    private static List<(double A, double B)> Clean(List<(double A, double B)> poly)
    {
        var result = poly.Where((q, i) => { var n = poly[(i + 1) % poly.Count]; return Math.Abs(q.A - n.A) + Math.Abs(q.B - n.B) > 0.5; }).ToList();
        double area = 0;
        for (var i = 0; i < result.Count; i++) { var (q, n) = (result[i], result[(i + 1) % result.Count]); area += q.A * n.B - n.A * q.B; }
        return Math.Abs(area) < 40 ? new() : result;
    }
    private static bool Left(List<(double A, double B)> shape)
    {
        double area = 0;
        for (var i = 0; i < shape.Count; i++) { var (q, n) = (shape[i], shape[(i + 1) % shape.Count]); area += q.A * n.B - n.A * q.B; }
        return area > 0;
    }
    // ... inside a convex shape, and outside one: pieces, each convex
    private static List<(double A, double B)> Inside(List<(double A, double B)> poly, List<(double A, double B)> shape)
    {
        var left = Left(shape);
        for (var i = 0; i < shape.Count && poly.Count > 0; i++) poly = Half(poly, shape[i], shape[(i + 1) % shape.Count], left);
        return poly;
    }
    private static List<List<(double A, double B)>> Beyond(List<(double A, double B)> poly, List<(double A, double B)> shape)
    {
        var left = Left(shape);
        var pieces = new List<List<(double A, double B)>>();
        for (var i = 0; i < shape.Count && poly.Count > 0; i++)
        {
            var (p, q) = (shape[i], shape[(i + 1) % shape.Count]);
            // (the straights' pieces are one line: cut by the first of them only)
            if (Math.Abs(p.A - q.A) + Math.Abs(p.B - q.B) < 1) continue;
            var beyond = Half(poly, p, q, !left);
            if (beyond.Count >= 3) pieces.Add(beyond);
            poly = Half(poly, p, q, left);
        }
        return pieces;
    }

    // ------------------------------------------------------------------------------------------------ the stands
    private const double StandPiece = 920;
    private static void Stand(Part p, StandAt s)
    {
        var n = Math.Max(1, (int)Math.Ceiling((s.A1 - s.A0) / StandPiece));
        double A(int i) => s.A0 + (s.A1 - s.A0) * i / n;
        double B(double q) => s.Side * (StandFront + q);
        (double, double) T(double u, double v) => (u / 16 + 4096, v / 16 + 4096);
        for (var j = 0; j < Rows; j++)
        {
            if (j % 2 == 0) p.Cut();
            double q0 = j * RowD, q1 = q0 + RowD, y0 = FOut + j * RowR, y1 = y0 + RowR;
            for (var i = 0; i < n; i++)
            {
                double a0 = A(i), a1 = A(i + 1);
                Corner F(double a, double y) => new(a, y, B(q0), 0, 0, -s.Side);
                Corner U(double a, double q) => new(a, y1, B(q), 0, 1, 0);
                p.Quad(F(a0, y0), F(a1, y0), F(a1, y1), F(a0, y1), Concrete, T(a0, y0), T(a1, y0), T(a1, y1), T(a0, y1));
                p.Quad(U(a0, q0), U(a1, q0), U(a1, q1), U(a0, q1), Concrete, T(a0, q0), T(a1, q0), T(a1, q1), T(a0, q1));
            }
            // (the ends: each row's from the floor up, in two)
            foreach (var (a, way) in new[] { (s.A0, -1), (s.A1, 1) })
                for (var h = 0; h < (j + 1) * RowR; h += 640)
                {
                    double y2 = FOut + h, y3 = Math.Min(y1, y2 + 640);
                    Corner E(double q, double y) => new(a, y, B(q), way, 0, 0);
                    p.Quad(E(q0, y2), E(q1, y2), E(q1, y3), E(q0, y3), Concrete, T(q0, y2), T(q1, y2), T(q1, y3), T(q0, y3));
                }
        }
        // the landing behind the last row, out to the dome's wall: its floor, its ends, a course of the wall's stone along its back -- and its
        // back under it, toward the wall: the view behind him as he comes in at the door is from out there, and the stand isn't hollow
        {
            p.Cut();
            double q0 = Rows * RowD, y = FOut + Rows * RowR;
            double Back(double a) => Math.Sqrt((Rw - 30) * (Rw - 30) - a * a) - StandFront;
            // (each face lit by the way it looks alone: with the corners' own shadows, far apart as they are, its light had steps across it)
            double Lit(double na, double ny, double nb) => LevelOf(Around * 0.8 * (0.8 + 0.2 * ny) + Direct * 0.8 * Math.Max(0, na * Lamps.A + ny * Lamps.Y + nb * Lamps.B));
            for (var i = 0; i < n; i++)
            {
                double a0 = A(i), a1 = A(i + 1), b0 = Back(a0), b1 = Back(a1);
                Corner U(double a, double q) => new(a, y, B(q), 0, 1, 0) { Level = Lit(0, 1, 0) };
                var deepest = Math.Max(b0, b1) - q0;
                var deep = Math.Max(1, (int)Math.Ceiling(deepest / 900));
                for (var k = 0; k < deep; k++)
                {
                    double f0 = (double)k / deep, f1 = (k + 1.0) / deep, p0 = q0 + (b0 - q0) * f0, p1 = q0 + (b1 - q0) * f0, p2 = q0 + (b1 - q0) * f1, p3 = q0 + (b0 - q0) * f1;
                    p.Quad(U(a0, p0), U(a1, p1), U(a1, p2), U(a0, p3), Concrete, T(a0, p0), T(a1, p1), T(a1, p2), T(a0, p3));
                }
                Corner W(double a, double q, double up) { double bb = B(q), l = Math.Sqrt(a * a + bb * bb); return new(a, up, bb, -a / l, 0, -bb / l); }
                p.Quad(W(a0, b0, y), W(a1, b1, y), W(a1, b1, y + 590), W(a0, b0, y + 590), Stone, (a0 / 16 + 1024, 64), (a1 / 16 + 1024, 64), (a1 / 16 + 1024, 27), (a0 / 16 + 1024, 27));
                for (var h = 0; h < Rows * RowR; h += 640)
                {
                    double y2 = FOut + h, y3 = Math.Min(y, y2 + 640);
                    Corner O(double a, double q, double up) { double bb = B(q), l = Math.Sqrt(a * a + bb * bb); return new(a, up, bb, a / l, 0, bb / l) { Level = Lit(0, 0, s.Side) }; }
                    p.Quad(O(a0, b0, y2), O(a1, b1, y2), O(a1, b1, y3), O(a0, b0, y3), Concrete, T(a0, y2), T(a1, y2), T(a1, y3), T(a0, y3));
                }
            }
            foreach (var (a, way) in new[] { (s.A0, -1), (s.A1, 1) })
                for (var h = 0; h < Rows * RowR; h += 640)
                {
                    double y2 = FOut + h, y3 = Math.Min(y, y2 + 640), back = Back(a);
                    Corner E(double q, double up) => new(a, up, B(q), way, 0, 0) { Level = Lit(way, 0, 0) };
                    p.Quad(E(q0, y2), E(back, y2), E(back, y3), E(q0, y3), Concrete, T(q0, y2), T(back, y2), T(back, y3), T(q0, y3));
                }
        }
        // the seats: a bucket each -- a pan, a back curved round and leaning, a foot. SLATE across the far stand's in yellow
        double mid = (s.A0 + s.A1) / 2;
        var last = (int)Math.Floor(((s.A1 - s.A0) / 2 - 150 - SeatHalf) / SeatPitch);
        for (var j = 0; j < Rows; j++)
        {
            p.Cut();
            for (var k = -last; k <= last; k++)
            {
                if (k == 0) p.Cut();
                var yellow = s.Word.Length > 0 && Lettered(s.Word, k + 14, 7 - j);
                var paint = yellow ? new Paint(6, 12) : new Paint(12, 8);
                double a = mid + k * SeatPitch, q0 = j * RowD, y = FOut + (j + 1) * RowR;
                // (across it `x` -1 to 1, back from its row's edge)
                Corner S(double x, double q, double yy, double nx, double nq, double ny)
                {
                    var l = Math.Sqrt(nx * nx + nq * nq + ny * ny);
                    return new(a + x * SeatHalf, y + yy, B(q0 + q), nx / l, ny / l, s.Side * nq / l);
                }
                double front = 0.23 * RowD, back = 0.60 * RowD;
                // the pan, its front edge turned down
                p.Plain(S(-1, front, 232, -0.2, -0.4, 1), S(1, front, 232, 0.2, -0.4, 1), S(1, back, 222, -0.3, 0, 1), S(-1, back, 222, 0.3, 0, 1), paint);
                p.Plain(S(-1, front, 232, -0.2, -0.4, 1), S(1, front, 232, 0.2, -0.4, 1), S(1, front + 20, 180, 0.2, -1, 0), S(-1, front + 20, 180, -0.2, -1, 0), paint);
                // the back: two halves either side of its middle, which lies further back
                foreach (var w in new[] { -1, 1 })
                {
                    Corner Edge(double yy, double q, double ny) => S(w, q - 34, yy, -w * 0.55, -1, ny);
                    Corner Mid(double yy, double q, double ny) => S(0, q + 6, yy, 0, -1, ny);
                    p.Plain(Edge(210, back, 0.25), Mid(210, back, 0.25), Mid(560, back + 64, 0.35), Edge(520, back + 64, 0.35), paint);
                    // (and behind)
                    Corner EdgeB(double yy, double q) => S(w, q - 20, yy, w * 0.55, 1, -0.1);
                    Corner MidB(double yy, double q) => S(0, q + 22, yy, 0, 1, -0.1);
                    p.Plain(EdgeB(210, back), MidB(210, back), MidB(560, back + 64), EdgeB(520, back + 64), paint);
                }
                // the foot
                p.Plain(S(-0.3, back - 90, 0, 0, -1, 0.1), S(0.3, back - 90, 0, 0, -1, 0.1), S(0.3, back - 90, 212, 0, -1, 0.1), S(-0.3, back - 90, 212, 0, -1, 0.1), PostPaint);
            }
        }
    }

    // ------------------------------------------------------------------------------------------------ the winners' podium
    private static void PodiumSteps(Part p)
    {
        for (var k = 0; k < Podium.Length; k++)
        {
            var s = Podium[k];
            double a0 = s.A - PodiumHalf, a1 = s.A + PodiumHalf, b = PodiumHalf, y0 = FIn, y1 = FIn + s.High;
            var side = k switch { 0 => new Paint(6, 11), 1 => new Paint(3, 10), _ => new Paint(1, 13) };
            // (its white top, a cell each way)
            for (var i = 0; i < 2; i++)
                for (var j = 0; j < 2; j++)
                {
                    double x0 = a0 + i * PodiumHalf, x1 = x0 + PodiumHalf, z0 = -b + j * PodiumHalf, z1 = z0 + PodiumHalf;
                    p.Flat((x0, y1, z0), (x1, y1, z0), (x1, y1, z1), (x0, y1, z1), (0, 1, 0), new Paint(3, 13));
                }
            // (its front and its back, its number on each; its sides)
            foreach (var w in new[] { 1, -1 })
            {
                Corner C(double a, double y) => new(a, y, w * b, 0, 0, w);
                double high = s.High / 16;
                p.Quad(C(w > 0 ? a0 : a1, y1), C(w > 0 ? a1 : a0, y1), C(w > 0 ? a1 : a0, y0), C(w > 0 ? a0 : a1, y0), Steps[k], (0.02, 0.02), (63.98, 0.02), (63.98, high - 0.02), (0.02, high - 0.02));
                var x = w > 0 ? a1 : a0;
                p.Flat((x, y0, -b), (x, y0, b), (x, y1, b), (x, y1, -b), (w, 0, 0), side);
            }
        }
    }

    // ------------------------------------------------------------------------------------------------ the dome's wall, its doors, its columns
    // round the hall in WallParts flat pieces, a column at every other corner (9 degrees apart) but at the doors, whose two pieces are one
    // flat one with the arch in it. Angles the world's (the doors' are), places the oval's frame
    private const int WallParts = 80, WallRepeats = 20, DressParts = 4;
    private static (double A, double B) WallAt(double k, double r)
    {
        var phi = k * 2 * Math.PI / WallParts;
        return Local(Xc + Math.Cos(phi) * r, Zc + Math.Sin(phi) * r);
    }
    private static int DoorPart(int door) => (int)Math.Round((DoorAngles[door] + 2 * Math.PI) % (2 * Math.PI) / (2 * Math.PI) * WallParts) % WallParts;
    // a corner on the wall's circle at `k` parts round, `r` out, looking in (or `up`, `way` in)
    private static Corner OnWall(double k, double r, double y, double way = 1, double up = 0, double level = -1)
    {
        var (a, b) = WallAt(k, r);
        double l = Math.Sqrt(a * a + b * b), n = Math.Sqrt(way * way + up * up);
        return new(a, y, b, -a / l * way / n, up / n, -b / l * way / n, level);
    }
    // (the sky's own light: painted as it is)
    private const double Own = 12;

    private static void Wall(Part sky, Part foot)
    {
        double[] up = { BaseTop, BaseTop + 1400, BaseTop + 2760, Hw };
        double V(double y) => Math.Clamp((Hw - y) / (Hw - BaseTop) * 255.98, 0, 255.98);
        double U(double k) => k * 256.0 * WallRepeats / WallParts;
        bool AtDoor(int k) => Enumerable.Range(0, DoorAngles.Length).Any(d => k == DoorPart(d) || k == (DoorPart(d) + WallParts - 1) % WallParts);
        for (var k = 0; k < WallParts; k++)
        {
            if (k % 10 == 0) sky.Cut();
            if (k % DressParts == 0) foot.Behind(k + DressParts / 2.0, Rw - 150);
            if (AtDoor(k)) continue;
            for (var i = 0; i + 1 < up.Length; i++)
                sky.Quad(OnWall(k, Rw, up[i], level: Own), OnWall(k + 1, Rw, up[i], level: Own), OnWall(k + 1, Rw, up[i + 1], level: Own), OnWall(k, Rw, up[i + 1], level: Own), 0xFFFF0000u,
                    (U(k), V(up[i])), (U(k + 1) - 0.02, V(up[i])), (U(k + 1) - 0.02, V(up[i + 1])), (U(k), V(up[i + 1])));
            // its foot: two courses of stone, a ledge along the top
            double w = Rw * 2 * Math.PI / WallParts / 16;
            foot.Quad(OnWall(k, Rw - 30, FOut), OnWall(k + 1, Rw - 30, FOut), OnWall(k + 1, Rw - 30, BaseTop - 50), OnWall(k, Rw - 30, BaseTop - 50), Stone,
                (k * w, 64), (k * w + w, 64), (k * w + w, 27), (k * w, 27));
            foot.Plain(OnWall(k, Rw - 60, BaseTop - 50), OnWall(k + 1, Rw - 60, BaseTop - 50), OnWall(k + 1, Rw - 60, BaseTop), OnWall(k, Rw - 60, BaseTop), new Paint(14, 12));
            foot.Plain(OnWall(k, Rw - 60, BaseTop, 0, 1), OnWall(k + 1, Rw - 60, BaseTop, 0, 1), OnWall(k + 1, Rw + 10, BaseTop, 0, 1), OnWall(k, Rw + 10, BaseTop, 0, 1), new Paint(14, 12));
        }
        for (var d = 0; d < DoorAngles.Length; d++) { foot.Behind(DoorPart(d), Rw - 150); Door(sky, foot, d, up, V, U); }
        // the entablature: a band round the hall over the columns, a gilt line along it
        double e0 = Ycap + 310, e1 = Ycap + 630, r1 = Rw - 230;
        for (var k = 0; k < WallParts; k++)
        {
            if (k % DressParts == 0) foot.Behind(k + DressParts / 2.0, r1 - 50);
            foot.Plain(OnWall(k, r1, e0, 0, -1), OnWall(k + 1, r1, e0, 0, -1), OnWall(k + 1, Rw, e0, 0, -1), OnWall(k, Rw, e0, 0, -1), new Paint(3, 10));
            double[] ys = { e0, e0 + 130, e0 + 185, e1 };
            for (var i = 0; i < 3; i++)
                foot.Plain(OnWall(k, r1, ys[i]), OnWall(k + 1, r1, ys[i]), OnWall(k + 1, r1, ys[i + 1]), OnWall(k, r1, ys[i + 1]), i == 1 ? new Paint(6, 11) : new Paint(3, 10));
            foot.Plain(OnWall(k, r1, e1, 0, 1), OnWall(k + 1, r1, e1, 0, 1), OnWall(k + 1, Rw, e1, 0, 1), OnWall(k, Rw, e1, 0, 1), new Paint(3, 10));
        }
    }

    // a door in the wall: a flat piece two of the wall's wide with its arch, a gilt moulding round it, its sides going back, and at their end
    // the dark of the way out or the shut door's leaves
    private static void Door(Part sky, Part foot, int door, double[] up, Func<double, double> V, Func<double, double> U)
    {
        var at = DoorPart(door);
        // (across it -- `t` along the wall, the way the angle grows -- and out)
        var (pa, pb) = WallAt(at - 1, Rw); var (qa, qb) = WallAt(at + 1, Rw);
        double half = Math.Sqrt((qa - pa) * (qa - pa) + (qb - pb) * (qb - pb)) / 2, ca = (pa + qa) / 2, cb = (pb + qb) / 2, ta = (qa - pa) / 2 / half, tb = (qb - pb) / 2 / half;
        double l = Math.Sqrt(ca * ca + cb * cb), oa = ca / l, ob = cb / l;
        Corner P(double t, double y, double out_, double nt, double ny, double no, double level = -1) =>
            new(ca + ta * t + oa * out_, y, cb + tb * t + ob * out_, ta * nt + oa * no, ny, tb * nt + ob * no, level);
        double us = U(at - 1), ue = U(at + 1);
        double Us(double t) => us + (ue - us) * (t + half) / (2 * half);
        void Skin(double t0, double y0, double t1, double y1, double t2, double y2, double t3, double y3)
        {
            Corner C(double t, double y) => P(t, y, 0, 0, 0, -1, Own);
            sky.Quad(C(t0, y0), C(t1, y1), C(t2, y2), C(t3, y3), 0xFFFF0000u, (Us(t0), V(y0)), (Us(t1), V(y1)), (Us(t2), V(y2)), (Us(t3), V(y3)));
        }
        sky.Cut();
        const double rise = FOut + DoorRise;
        foreach (var w in new[] { -1, 1 })
        {
            // the foot either side, the sky over it up to the arch's spring, then round the arch to the top
            Corner S(double t, double y) => P(t, y, -30, 0, 0, -1);
            // (a little past the corner it shares with the next piece, behind it: nothing shows between the two)
            double a = w * (half + 20), b = w * DoorHalf;
            foot.Quad(S(a, FOut), S(b, FOut), S(b, BaseTop - 50), S(a, BaseTop - 50), Stone, (a / 16 + 128, 64), (b / 16 + 128, 64), (b / 16 + 128, 27), (a / 16 + 128, 27));
            Corner L(double t, double y) => P(t, y, -60, 0, 0, -1);
            foot.Plain(L(a, BaseTop - 50), L(b, BaseTop - 50), L(b, BaseTop), L(a, BaseTop), new Paint(14, 12));
            foot.Plain(P(a, BaseTop, -60, 0, 1, 0), P(b, BaseTop, -60, 0, 1, 0), P(b, BaseTop, 10, 0, 1, 0), P(a, BaseTop, 10, 0, 1, 0), new Paint(14, 12));
            Skin(a, BaseTop, b, BaseTop, b, rise, a, rise);
            const int parts = 6;
            for (var k = 0; k < parts; k++)
            {
                double g0 = Math.PI / 2 * k / parts, g1 = Math.PI / 2 * (k + 1) / parts;
                double x0 = b * Math.Cos(g0), y0 = rise + DoorHalf * Math.Sin(g0), x1 = b * Math.Cos(g1), y1 = rise + DoorHalf * Math.Sin(g1);
                // (out to the side as far as the arch's shoulder, then up)
                if (k < parts / 2) Skin(x0, y0, x1, y1, a, rise + (k + 1.0) / (parts / 2) * 900, a, rise + k / (parts / 2.0) * 900);
                else
                {
                    double f0 = (k - parts / 2) / (parts / 2.0), f1 = (k + 1 - parts / 2) / (parts / 2.0);
                    Skin(x0, y0, x1, y1, a * (1 - f1), rise + 900, a * (1 - f0), rise + 900);
                    // (on up to the dome, a little past where that starts: round, and this flat)
                    Skin(a * (1 - f1), rise + 900, a * (1 - f0), rise + 900, a * (1 - f0), Hw + 150, a * (1 - f1), Hw + 150);
                }
            }
        }
        // the arch's outline, its moulding, its sides going back
        var outline = new List<(double T, double Y, double Nt, double Ny)> { (-DoorHalf, FOut, -1, 0), (-DoorHalf, FOut + 850, -1, 0), (-DoorHalf, rise, -1, 0) };
        const int arc = 12;
        for (var k = 1; k < arc; k++) { var g = Math.PI - Math.PI * k / arc; outline.Add((DoorHalf * Math.Cos(g), rise + DoorHalf * Math.Sin(g), Math.Cos(g), Math.Sin(g))); }
        outline.Add((DoorHalf, rise, 1, 0)); outline.Add((DoorHalf, FOut + 850, 1, 0)); outline.Add((DoorHalf, FOut, 1, 0));
        var deep = door == Shut ? ShutDepth : Recess;
        var gilt = new Paint(6, 11);
        for (var k = 0; k + 1 < outline.Count; k++)
        {
            var (o, n) = (outline[k], outline[k + 1]);
            Corner M((double T, double Y, double Nt, double Ny) q, double wide, double out_, double nr, double no) => P(q.T + q.Nt * wide, q.Y + q.Ny * wide, out_, q.Nt * nr, q.Ny * nr, no);
            foot.Plain(M(o, 0, -90, 0, -1), M(o, 90, -90, 0, -1), M(n, 90, -90, 0, -1), M(n, 0, -90, 0, -1), gilt);
            foot.Plain(M(o, 90, -90, 1, 0), M(o, 90, 0, 1, 0), M(n, 90, 0, 1, 0), M(n, 90, -90, 1, 0), gilt);
            foot.Plain(M(o, 0, -90, -1, 0), M(o, 0, 0, -1, 0), M(n, 0, 0, -1, 0), M(n, 0, -90, -1, 0), gilt);
            foot.Plain(M(o, 0, 0, -1, 0), M(o, 0, deep, -1, 0), M(n, 0, deep, -1, 0), M(n, 0, 0, -1, 0), new Paint(14, 8));
        }
        // the end: from the middle of its sill round the outline
        for (var k = 0; k + 1 < outline.Count; k++)
        {
            var (o, n) = (outline[k], outline[k + 1]);
            Corner B(double t, double y) => P(t, y, deep, 0, 0, -1, door == Shut ? -1 : 2);
            if (door == Shut)
            {
                (double, double) T(double t, double y) => (Math.Clamp(32 + t / DoorTexel, 0.05, 63.9), 140 - (y - FOut) / DoorTexel);
                foot.Add([B(0, FOut + 850), B(o.T, o.Y), B(n.T, n.Y)], [T(0, FOut + 850), T(o.T, o.Y), T(n.T, n.Y)], DoorLeaves);
            }
            else foot.Plain3(B(0, FOut + 850), B(o.T, o.Y), B(n.T, n.Y), new Paint(3, 1));
        }
        {
            Corner B(double t, double y) => P(t, y, deep, 0, 0, -1, door == Shut ? -1 : 2);
            (double, double) T(double t, double y) => (Math.Clamp(32 + t / DoorTexel, 0.05, 63.9), Math.Min(139.9, 140 - (y - FOut) / DoorTexel));
            if (door == Shut) foot.Add([B(0, FOut + 850), B(-DoorHalf, FOut), B(DoorHalf, FOut)], [T(0, FOut + 850), T(-DoorHalf, FOut), T(DoorHalf, FOut)], DoorLeaves);
            else foot.Plain3(B(0, FOut + 850), B(-DoorHalf, FOut), B(DoorHalf, FOut), new Paint(3, 1));
        }
    }

    // the columns: a plinth, a ring, a marble shaft, a gilt capital flaring to its slab -- their half that faces the hall
    private static void Columns(Part p)
    {
        for (var n = 0; n < WallParts / 2; n++)
        {
            var k = n * 2;
            if (Enumerable.Range(0, DoorAngles.Length).Any(d => DoorPart(d) == k)) continue;
            p.Behind(k, ColAt - 250);
            var (ma, mb) = WallAt(k, ColAt);
            double l = Math.Sqrt(ma * ma + mb * mb), ia = -ma / l, ib = -mb / l, ta = -ib, tb = ia;
            // (`t` across, `i` in toward the hall)
            Corner C(double t, double i, double y, double nt, double ni, double ny)
            {
                var m = Math.Sqrt(nt * nt + ni * ni + ny * ny);
                return new(ma + ta * t + ia * i, y, mb + tb * t + ib * i, (ta * nt + ia * ni) / m, ny / m, (tb * nt + ib * ni) / m);
            }
            void Slab(double half, double y0, double y1, Paint paint, bool top)
            {
                foreach (var (nt, ni) in new[] { (1, 0), (0, 1), (-1, 0) })
                {
                    double t0 = nt == 0 ? half : nt * half, i0 = nt == 0 ? half : half, t1 = nt == 0 ? -half : nt * half, i1 = nt == 0 ? half : -half;
                    p.Plain(C(t0, i0, y0, nt, ni, 0), C(t1, i1, y0, nt, ni, 0), C(t1, i1, y1, nt, ni, 0), C(t0, i0, y1, nt, ni, 0), paint);
                }
                var (y, ny) = top ? (y1, 1) : (y0, -1);
                p.Plain(C(half, half, y, 0, 0, ny), C(-half, half, y, 0, 0, ny), C(-half, -half, y, 0, 0, ny), C(half, -half, y, 0, 0, ny), paint);
            }
            // a surface turned about its middle: its radius and height up it, six sides of its half
            void Turned((double R, double Y, double Nr, double Ny)[] rings, Paint? paint)
            {
                const int sides = 6;
                for (var s = 0; s < sides; s++)
                    for (var j = 0; j + 1 < rings.Length; j++)
                    {
                        Corner R(int q, int h)
                        {
                            double g = Math.PI * q / sides, t = Math.Cos(g), i = Math.Sin(g);
                            var (r, y, nr, ny) = rings[h];
                            return C(t * r, i * r, y, t * nr, i * nr, ny);
                        }
                        if (paint is { } c) p.Plain(R(s, j), R(s + 1, j), R(s + 1, j + 1), R(s, j + 1), c);
                        else
                        {
                            (double, double) T(int q, int h) => (q * 6 + n * 7, (Ycap - rings[h].Y) / 20);
                            p.Quad(R(s, j), R(s + 1, j), R(s + 1, j + 1), R(s, j + 1), Marble, T(s, j), T(s + 1, j), T(s + 1, j + 1), T(s, j + 1));
                        }
                    }
            }
            Slab(245, FOut, FOut + 150, new Paint(3, 11), true);
            Turned(new[] { (ColR + 10.0, FOut + 148, 1.0, -0.4), (ColR + 48.0, FOut + 185, 1, 0.1), (ColR + 4.0, FOut + 224, 0.7, 0.7) }, new Paint(3, 12));
            Turned(new[] { ((double)ColR, FOut + 222, 1.0, 0.0), (ColR - 2, FOut + 1400, 1, 0.01), (ColR - 8, FOut + 2650, 1, 0.01), (ColR - 16.0, Ycap, 1, 0.01) }, null);
            Turned(new[] { (ColR - 6.0, Ycap - 2, 1.0, 0.0), (ColR + 14, Ycap + 90, 1, -0.3), (ColR + 46, Ycap + 180, 1, -0.6), (ColR + 112.0, Ycap + 256, 0.8, -0.8) }, new Paint(6, 11));
            Slab(280, Ycap + 255, Ycap + 315, new Paint(6, 11), false);
        }
    }

    // the dome over it all: from the wall's top in to the middle, the night going on over it
    private const double VaultRise = 7200;
    private static void Vault(Part p)
    {
        const int rings = 8, parts = WallParts / 2;
        (double R, double Y) At(int j) { var g = Math.PI / 2 * j / rings; return (Rw * Math.Cos(g), Hw + VaultRise * Math.Sin(g)); }
        for (var j = 0; j < rings; j++)
        {
            var (r0, y0) = At(j); var (r1, y1) = At(j + 1);
            for (var k = 0; k < parts; k++)
            {
                if (k % 20 == 0) p.Cut();
                Corner C(double q, double r, double y)
                {
                    var (a, b) = WallAt(q * 2, r);
                    return new(a, y, b, -a / Rw, -0.5, -b / Rw, Own);
                }
                // (low round the wall the picture runs round with it; higher up it lies flat over the hall)
                (double, double) T(Corner c, double q, double r, double y) => j < 3 ? (q * 256.0 * WallRepeats / parts / 2, (y - Hw) / 24 + 512) : (c.A / 24 + 4096, c.B / 24 + 4096);
                Corner c0 = C(k, r0, y0), c1 = C(k + 1, r0, y0), c2 = C(k + 1, r1, y1), c3 = C(k, r1, y1);
                if (j == rings - 1) p.Add([c0, c1, c2], [T(c0, k, r0, y0), T(c1, k + 1, r0, y0), T(c2, k, r1, y1)], 0xFFFF0000u);
                else p.Quad(c0, c1, c2, c3, 0xFFFF0000u, T(c0, k, r0, y0), T(c1, k + 1, r0, y0), T(c2, k + 1, r1, y1), T(c3, k, r1, y1));
            }
        }
    }
}

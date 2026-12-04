using System.Numerics;

namespace LBAAssembler.Terrain;

// The prizes' kit (ArcadeProps.Prizes.cs): blocks seen from the front, flat art drawn on a face with its points shared (lettering, price
// tags' digits, stars), neon tubes, and the prizes themselves -- the plush toys (Grobo elephants, rabbibunnies, Dinoflies, Twinsen and
// Zoe dolls), balls, magic balls, toy race cars, clover-leaf keyrings and boxed toys. Each is built square, facing +z, standing on the
// shelf at `at`; a west-wall piece is turned to face +x when it is done (PrizeFaceEast).
internal static partial class ArcadeProps
{
    // ---- turning, blocks

    // A body modelled facing +z turned to face +x, for the west wall: +z goes to +x, +x to -z -- a turn, so each face keeps its winding
    private static void PrizeFaceEast(CarMesh m) => m.MoveFrom(0, v => new Vector3(v.Z, v.Y, -v.X));

    // A part built square -- x across, y up, z towards `facing` -- set at `origin`: `build` makes it, then its points are turned into place
    private static void PrizePlace(CarMesh m, Vector3 origin, Vector3 facing, Action build)
    {
        var from = m.Count;
        build();
        facing = Vector3.Normalize(new Vector3(facing.X, 0, facing.Z));
        var across = Vector3.Cross(Y, facing);
        m.MoveFrom(from, v => origin + across * v.X + Y * v.Y + facing * v.Z);
    }

    // A block's top, its front (+z) and its sides -- `sides` -1 only its left (-x), +1 only its right, 0 both, 2 neither; its back only if
    // asked, no underside (on a shelf, by a wall: never seen)
    private static void PrizeBlock(CarMesh m, Vector3 c, Vector3 size, Finish f, Finish? top = null, Finish? front = null, int sides = 0, bool back = false)
    {
        var h = size / 2;
        Vector3 P(float x, float y, float z) => c + new Vector3(x * h.X, y * h.Y, z * h.Z);
        HotelKit.Face(m, top ?? f, Y, P(-1, 1, -1), P(1, 1, -1), P(1, 1, 1), P(-1, 1, 1));
        HotelKit.Face(m, front ?? f, Z, P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1));
        if (sides is 0 or -1) HotelKit.Face(m, f, -X, P(-1, -1, -1), P(-1, 1, -1), P(-1, 1, 1), P(-1, -1, 1));
        if (sides is 0 or 1) HotelKit.Face(m, f, X, P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1));
        if (back) HotelKit.Face(m, f, -Z, P(-1, -1, -1), P(1, -1, -1), P(1, 1, -1), P(-1, 1, -1));
    }

    // A block whose front edges are chamfered `b` -- its top's front and side edges, its front's upright edges, a facet at each front corner:
    // each face its own corners, so each catches its own light. `sides` as PrizeBlock's (a side not drawn keeps its edges square)
    private static void PrizeBevel(CarMesh m, Vector3 c, Vector3 size, float b, Finish f, Finish? top = null, Finish? front = null, int sides = 0, bool back = false)
    {
        var h = size / 2;
        float x0 = c.X - h.X, x1 = c.X + h.X, y0 = c.Y - h.Y, y1 = c.Y + h.Y, z0 = c.Z - h.Z, z1 = c.Z + h.Z, yb = y1 - b, zb = z1 - b;
        bool left = sides is 0 or -1, right = sides is 0 or 1;
        float l = left ? x0 + b : x0, r = right ? x1 - b : x1;
        Vector3 V(float x, float y, float z) => new(x, y, z);
        HotelKit.Face(m, top ?? f, Y, V(l, y1, z0), V(r, y1, z0), V(r, y1, zb), V(l, y1, zb));
        HotelKit.Face(m, f, new(0, 1, 1), V(l, y1, zb), V(r, y1, zb), V(r, yb, z1), V(l, yb, z1));
        HotelKit.Face(m, front ?? f, Z, V(l, y0, z1), V(r, y0, z1), V(r, yb, z1), V(l, yb, z1));
        foreach (var s in new[] { -1, 1 })
        {
            if (s < 0 ? !left : !right) continue;
            float xe = s < 0 ? x0 : x1, xi = xe - s * b;
            HotelKit.Face(m, f, new(s, 1, 0), V(xi, y1, z0), V(xi, y1, zb), V(xe, yb, zb), V(xe, yb, z0));
            HotelKit.Face(m, f, new(s, 1, 1), V(xi, y1, zb), V(xe, yb, zb), V(xi, yb, z1));
            HotelKit.Face(m, f, new(s, 0, 1), V(xe, y0, zb), V(xe, yb, zb), V(xi, yb, z1), V(xi, y0, z1));
            HotelKit.Face(m, f, s * X, V(xe, y0, z0), V(xe, yb, z0), V(xe, yb, zb), V(xe, y0, zb));
        }
        if (back) HotelKit.Face(m, f, -Z, V(x0, y0, z0), V(x1, y0, z0), V(x1, y1, z0), V(x0, y1, z0));
    }

    // A ball stretched to `radii` and turned by `turn`: its points shared, lit smoothly round it (`n` round, `rings` pole to pole)
    private static void PrizeBlob(CarMesh m, Vector3 c, Vector3 radii, Finish f, int n = 6, int rings = 3, Quaternion? turn = null)
    {
        var from = m.Count;
        HotelKit.Orb(m, Vector3.Zero, 1, f, n, rings);
        var q = turn ?? Quaternion.Identity;
        m.MoveFrom(from, v => c + Vector3.Transform(v * radii, q));
    }

    // a ball's axis turned from up to `dir` (a disc's face, a horn's point)
    private static Quaternion PrizeAim(Vector3 dir) => CarDriver.Between(Y, dir);

    // A slab: `outline` (x, y, anticlockwise seen from the front) from z0 back to z1 at its front, its front edge bevelled `b` -- the face
    // inset by b, a band sloping back to the outline. `round` true at an outline point: the slab smooth through it (the band's points
    // shared there, lit as a curve), else a sharp corner. The face's points shared (one plane).
    private static void PrizeSlab(CarMesh m, Vector2[] outline, float z0, float z1, float b, Finish side, Finish face, Finish? bevel = null, Func<int, bool>? round = null, bool back = false)
    {
        var n = outline.Length;
        var normals = Enumerable.Range(0, n).Select(i => { var d = outline[(i + 1) % n] - outline[i]; return Vector2.Normalize(new Vector2(d.Y, -d.X)); }).ToArray();
        var inset = new Vector2[n];
        for (var i = 0; i < n; i++)
        {
            var p = (i + n - 1) % n;
            var det = normals[p].X * normals[i].Y - normals[p].Y * normals[i].X;
            inset[i] = MathF.Abs(det) < 0.02f ? outline[i] - Vector2.Normalize(normals[p] + normals[i]) * b
                : Meet(normals[p], Vector2.Dot(normals[p], outline[i]) - b, normals[i], Vector2.Dot(normals[i], outline[i]) - b);
        }
        bool Round(int i) => round?.Invoke(i) ?? false;
        Vector3 V(Vector2 p, float z) => new(p.X, p.Y, z);
        float zb = z1 - b;
        // (each band: its points at each outline point shared with the next band's where the slab is round there)
        void Band(Finish f, Func<int, Vector3> a, Func<int, Vector3> c, Func<int, Vector3> normal)
        {
            m.Light = f.Light;
            int[]? firstPair = null;
            int[]? prev = null;
            for (var i = 0; i < n; i++)
            {
                var j = (i + 1) % n;
                int[] start = prev is not null && Round(i) ? prev : new[] { m.P(0, a(i)), m.P(0, c(i)) };
                if (i == 0) firstPair = start;
                int[] end = j == 0 && Round(0) && firstPair is not null ? firstPair : new[] { m.P(0, a(j)), m.P(0, c(j)) };
                var hs = new[] { start[0], end[0], end[1], start[1] };
                var mid = (a(i) + a(j) + c(i) + c(j)) / 4;
                m.In(hs, f.Colour, mid + normal(i) * 1000);
                prev = end;
            }
        }
        Band(side, i => V(outline[i], z0), i => V(outline[i], zb), i => new Vector3(normals[i], 0));
        if (b > 0) Band(bevel ?? side, i => V(outline[i], zb), i => V(inset[i], z1), i => Vector3.Normalize(new Vector3(normals[i], 1)));
        m.Light = face.Light;
        var fh = inset.Select(p => m.P(0, V(p, z1))).ToArray();
        foreach (var (a, bb, c) in EarClip(inset))
            m.In(new[] { fh[a], fh[bb], fh[c] }, face.Colour, V((inset[a] + inset[bb] + inset[c]) / 3, z1) + Z * 1000);
        if (back)
        {
            m.Light = side.Light;
            var bh = outline.Select(p => m.P(0, V(p, z0))).ToArray();
            foreach (var (a, bb, c) in EarClip(outline))
                m.In(new[] { bh[a], bh[bb], bh[c] }, side.Colour, V((outline[a] + outline[bb] + outline[c]) / 3, z0) - Z * 1000);
        }
    }

    // a rounded rectangle's outline (anticlockwise), its corners `r` round in `k` steps each
    private static Vector2[] PrizeRoundRect(float x0, float y0, float x1, float y1, float r, int k = 3)
    {
        var list = new List<Vector2>();
        foreach (var (cx, cy, a0) in new[] { (x1 - r, y0 + r, -90f), (x1 - r, y1 - r, 0f), (x0 + r, y1 - r, 90f), (x0 + r, y0 + r, 180f) })
            for (var s = 0; s <= k; s++)
            {
                var a = (a0 + 90f * s / k) * MathF.PI / 180;
                list.Add(new Vector2(cx + r * MathF.Cos(a), cy + r * MathF.Sin(a)));
            }
        return list.ToArray();
    }

    // ---- flat art: unlit polygons on a plane, their corners shared (one plane, drawn as they are: sharing changes nothing seen); `on(u, v,
    // layer)` the place on the plane, each layer a hair proud of the last
    private sealed class PrizeFlat(CarMesh m, Func<float, float, int, Vector3> on, Vector3 normal)
    {
        private readonly Dictionary<(int, int, int), int> cache = new();
        public CarMesh Mesh => m;
        public static PrizeFlat Facing(CarMesh m, float z) => new(m, (u, v, layer) => new Vector3(u, v, z + layer * 1.5f), Z);
        private int Pt(float u, float v, int layer)
        {
            var key = ((int)MathF.Round(u * 4), (int)MathF.Round(v * 4), layer);
            if (!cache.TryGetValue(key, out var h)) cache[key] = h = m.P(0, on(u, v, layer));
            return h;
        }
        public void Poly(int colour, int layer, params (float U, float V)[] at)
        {
            var hs = at.Select(a => Pt(a.U, a.V, layer)).ToArray();
            var centre = at.Aggregate(Vector3.Zero, (s, a) => s + on(a.U, a.V, layer)) / at.Length;
            m.In(hs, colour, centre + normal * 1000, unlit: true);
        }
        public void Rect(int colour, float u0, float v0, float u1, float v1, int layer = 1) => Poly(colour, layer, (u0, v0), (u1, v0), (u1, v1), (u0, v1));
        // a star of `points` points, its tips r out, its waist ri, turned `turn` degrees: its middle shared by every spoke
        public void Star(int colour, float cu, float cv, float r, float ri, int points = 5, float turn = 90, int layer = 1)
        {
            for (var k = 0; k < points; k++)
            {
                float a = (turn + 360f * k / points) * MathF.PI / 180, a0 = a - MathF.PI / points, a1 = a + MathF.PI / points;
                Poly(colour, layer, (cu, cv), (cu + ri * MathF.Cos(a0), cv + ri * MathF.Sin(a0)), (cu + r * MathF.Cos(a), cv + r * MathF.Sin(a)),
                    (cu + ri * MathF.Cos(a1), cv + ri * MathF.Sin(a1)));
            }
        }
        // a round disc in `n` sides, fanned from its middle
        public void Disc(int colour, float cu, float cv, float r, int n = 8, int layer = 1)
        {
            for (var k = 0; k < n; k += 2)
            {
                float a0 = MathF.Tau * k / n, a1 = MathF.Tau * (k + 1) / n, a2 = MathF.Tau * (k + 2) / n;
                Poly(colour, layer, (cu, cv), (cu + r * MathF.Cos(a0), cv + r * MathF.Sin(a0)), (cu + r * MathF.Cos(a1), cv + r * MathF.Sin(a1)), (cu + r * MathF.Cos(a2), cv + r * MathF.Sin(a2)));
            }
        }
        // a line of text centred on cu, its foot at v, in the arcade's 5 x 7 font (`small`: a 3 x 5 font of digits), each pixel `px`
        // (`grow`: each pixel run grown that much each way -- a glow round the letters, drawn on the layer under them)
        public float Write(string text, float px, float cu, float v, int colour, int layer = 2, bool small = false, float grow = 0)
        {
            int cols = small ? 3 : 5, rows = small ? 5 : 7, step = cols + 1;
            var width = (text.Length * step - 1) * px;
            var left = cu - width / 2;
            for (var k = 0; k < text.Length; k++)
            {
                Func<int, int, bool>? lit = null;
                if (small && text[k] is >= '0' and <= '9') { var g = PrizeDigits[text[k] - '0']; lit = (r, c) => (g[r] >> (2 - c) & 1) == 1; }
                else if (!small && Glyph(text[k]) is { } g5) lit = (r, c) => (g5[r] >> (4 - c) & 1) == 1;
                if (lit is null) continue;
                foreach (var (c0, r0, c1, r1) in PrizeRuns(lit, cols, rows))
                    Rect(colour, left + (k * step + c0) * px - grow, v + (rows - r1 - 1) * px - grow, left + (k * step + c1 + 1) * px + grow, v + (rows - r0) * px + grow, layer);
            }
            return width;
        }
    }

    // (a 3 x 5 font of digits for the price tags, a row a byte, its three pixels the low bits, the left one first)
    private static readonly byte[][] PrizeDigits =
    {
        new byte[] { 7, 5, 5, 5, 7 }, new byte[] { 2, 6, 2, 2, 2 }, new byte[] { 7, 1, 7, 4, 7 }, new byte[] { 7, 1, 7, 1, 7 }, new byte[] { 5, 5, 7, 1, 1 },
        new byte[] { 7, 4, 7, 1, 7 }, new byte[] { 7, 4, 7, 5, 7 }, new byte[] { 7, 1, 1, 1, 1 }, new byte[] { 7, 5, 7, 5, 7 }, new byte[] { 7, 5, 7, 1, 7 },
    };

    // A glyph's lit pixels joined into rectangles (a row's run, grown down while the rows under it have the same): (first column, first row,
    // last column, last row), rows counted from the top
    private static IEnumerable<(int C0, int R0, int C1, int R1)> PrizeRuns(Func<int, int, bool> lit, int cols, int rows)
    {
        var used = new bool[rows, cols];
        for (var r = 0; r < rows; r++)
            for (var c = 0; c < cols; c++)
            {
                if (used[r, c] || !lit(r, c)) continue;
                var c1 = c;
                while (c1 + 1 < cols && !used[r, c1 + 1] && lit(r, c1 + 1)) c1++;
                var r1 = r;
                bool Row(int rr) { for (var cc = c; cc <= c1; cc++) if (used[rr, cc] || !lit(rr, cc)) return false; return true; }
                while (r1 + 1 < rows && Row(r1 + 1)) r1++;
                for (var rr = r; rr <= r1; rr++) for (var cc = c; cc <= c1; cc++) used[rr, cc] = true;
                yield return (c, r, c1, r1);
            }
    }

    // A ticket on a flat face: its card `w` x `h` centred at (cu, cv), a notch cut into each end -- the arcade's tickets, a tier's price
    // band told by its colour (digits small enough for a tag would be a speck at the game's scale)
    private static void PrizeTicket(PrizeFlat art, float cu, float cv, float w, float h, int card, int layer = 1)
    {
        float x0 = cu - w / 2, x1 = cu + w / 2, y0 = cv - h / 2, y1 = cv + h / 2, n = h * 0.35f;
        art.Rect(card, x0 + n, y0, x1 - n, y1, layer);
        art.Poly(card, layer, (x0, y0), (x0 + n, y0), (x0 + n, cv));
        art.Poly(card, layer, (x0 + n, cv), (x0 + n, y1), (x0, y1));
        art.Poly(card, layer, (x1 - n, y0), (x1, y0), (x1 - n, cv));
        art.Poly(card, layer, (x1 - n, cv), (x1, y1), (x1 - n, y1));
    }

    // ---- neon: a tube along a path (x, y on the plane z, facing +z), its half round showing -- `facets` faces from one side over the
    // top to the other, each its colour (the middle ones the hot core) -- and its glow, a flat band `glow` wide on the plane behind it.
    // Drawn as they are. The path's points each a ring of the tube's, shared by the lengths either side (a bend smooth).
    private static void PrizeTube(CarMesh m, Vector2[] path, float z, float r, int[] facets, int glowColour, float glow, bool closed = false)
    {
        var n = path.Length;
        Vector2 Tangent(int i)
        {
            Vector2 a = closed || i > 0 ? path[i] - path[(i + n - 1) % n] : path[1] - path[0];
            Vector2 b = closed || i < n - 1 ? path[(i + 1) % n] - path[i] : path[n - 1] - path[n - 2];
            return Vector2.Normalize(Vector2.Normalize(a) + Vector2.Normalize(b));
        }
        // (the side's offset, lengthened at a bend so the tube keeps its width)
        Vector2 Side(int i)
        {
            var t = Tangent(i);
            var s = new Vector2(-t.Y, t.X);
            Vector2 seg = i < n - 1 || closed ? path[(i + 1) % n] - path[i] : path[i] - path[i - 1];
            var segSide = Vector2.Normalize(new Vector2(-seg.Y, seg.X));
            var k = MathF.Max(0.6f, Vector2.Dot(s, segSide));
            return s / k;
        }
        var k2 = facets.Length;
        if (glow > 0)
        {
            var g = Enumerable.Range(0, n).Select(i => (L: m.P(0, new Vector3(path[i] + Side(i) * glow / 2, z)), R: m.P(0, new Vector3(path[i] - Side(i) * glow / 2, z)))).ToArray();
            for (var i = 0; i < (closed ? n : n - 1); i++)
            {
                var j = (i + 1) % n;
                m.In(new[] { g[i].L, g[j].L, g[j].R, g[i].R }, glowColour, new Vector3((path[i] + path[j]) / 2, z + 1000), unlit: true);
            }
        }
        var rings = Enumerable.Range(0, n).Select(i => Enumerable.Range(0, k2 + 1).Select(f =>
        {
            var a = MathF.PI * f / k2;
            var at = path[i] + Side(i) * r * MathF.Cos(a);
            return m.P(0, new Vector3(at, z + 2 + r * MathF.Sin(a)));
        }).ToArray()).ToArray();
        for (var i = 0; i < (closed ? n : n - 1); i++)
        {
            var j = (i + 1) % n;
            for (var f = 0; f < k2; f++)
            {
                var a = MathF.PI * (f + 0.5f) / k2;
                var s = Side(i);
                var outward = Vector3.Normalize(new Vector3(Vector2.Normalize(s) * MathF.Cos(a), MathF.Sin(a)));
                var mid = new Vector3((path[i] + path[j]) / 2, z + 2) + outward * r;
                m.In(new[] { rings[i][f], rings[i][f + 1], rings[j][f + 1], rings[j][f] }, facets[f], mid + outward * 1000, unlit: true);
            }
        }
        // (its ends: an electrode's dark cap where the tube turns into the board)
        if (!closed)
            foreach (var (i, sgn) in new[] { (0, -1f), (n - 1, 1f) })
            {
                var t = Tangent(i) * sgn;
                var tip = m.P(0, new Vector3(path[i] + t * r * 0.8f, z + 2 + r * 0.5f));
                for (var f = 0; f < k2; f++)
                    m.In(new[] { rings[i][f], rings[i][f + 1], tip }, PrizeElectrode, new Vector3(path[i] + t * r, z + 2) + new Vector3(t, 0.3f) * 1000, unlit: true);
            }
    }

    // an arc's points: round (cx, cy) at radius r from a0 to a1 degrees in `steps`
    private static IEnumerable<Vector2> PrizeArc(float cx, float cy, float r, float a0, float a1, int steps)
        => Enumerable.Range(0, steps + 1).Select(s => { var a = (a0 + (a1 - a0) * s / steps) * MathF.PI / 180; return new Vector2(cx + r * MathF.Cos(a), cy + r * MathF.Sin(a)); });

    // ---- the prizes, each standing at `at` (its foot's middle on the shelf), `h` tall, facing +z. The little plush (PrizeLittle) the
    // big ones' shapes in fewer points -- five-sided balls, ears and wings flat faces -- so a tier holds a row of them

    // A little plush: its body, its head, and by kind its ears, trunk or wings, its eyes. kind: 0 a Grobo, 1 a rabbibunny, 2 a Dinofly
    private static void PrizeLittle(CarMesh m, Vector3 at, float h, int kind, Finish fur, Finish? extra = null)
    {
        PrizeBlob(m, at + new Vector3(0, 0.27f * h, 0), new Vector3(0.27f, 0.27f, 0.24f) * h, fur, 5, 3);
        var head = at + new Vector3(0, kind == 1 ? 0.6f * h : 0.66f * h, 0.05f * h);
        var hr = kind == 1 ? new Vector3(0.2f, 0.18f, 0.18f) * h : new Vector3(0.22f, 0.2f, 0.2f) * h;
        PrizeBlob(m, head, hr, fur, 5, 3, Quaternion.CreateFromAxisAngle(Y, MathF.PI / 5));
        var e = extra ?? fur;
        foreach (var s in new[] { -1f, 1f })
        {
            switch (kind)
            {
                case 0:   // (the ears out flat, a little forward)
                    HotelKit.Face(m, e, Vector3.Normalize(new Vector3(s * 0.2f, 0.1f, 1)), head + new Vector3(s * 0.16f * h, 0.12f * h, 0.02f * h), head + new Vector3(s * 0.42f * h, 0.1f * h, -0.03f * h),
                        head + new Vector3(s * 0.38f * h, -0.12f * h, 0.0f), head + new Vector3(s * 0.17f * h, -0.08f * h, 0.06f * h));
                    break;
                case 1:   // (the long ears up, the pink inside)
                    HotelKit.Face(m, e, Vector3.Normalize(new Vector3(s * 0.1f, 0.15f, 1)), head + new Vector3(s * 0.04f * h, 0.14f * h, 0), head + new Vector3(s * 0.14f * h, 0.16f * h, 0),
                        head + new Vector3(s * 0.2f * h, 0.52f * h, -0.04f * h), head + new Vector3(s * 0.09f * h, 0.5f * h, -0.04f * h));
                    break;
                default:  // (the wings up behind)
                    HotelKit.Face(m, e, Vector3.Normalize(new Vector3(s * 0.2f, 0.3f, 1)), at + new Vector3(s * 0.18f * h, 0.4f * h, -0.06f * h), at + new Vector3(s * 0.6f * h, 0.72f * h, -0.12f * h),
                        at + new Vector3(s * 0.46f * h, 0.3f * h, -0.12f * h));
                    break;
            }
        }
        if (kind == 0)
        {
            var axis = Vector3.Normalize(new Vector3(0, -0.7f, 1));
            HotelKit.Lathe(m, head + new Vector3(0, -0.05f * h, 0.15f * h), axis, X, Vector3.Normalize(Vector3.Cross(axis, X)), new[] { (0.06f * h, 0f), (0f, 0.2f * h) }, 4, _ => fur);
        }
        PrizeEyes(m, head, hr, 0.08f * h, 0.04f * h, 0.024f * h);
    }

    // A little doll: Twinsen's tunic or Zoe's dress, a big head, the hair
    private static void PrizeLittleDoll(CarMesh m, Vector3 at, float h, bool zoe)
    {
        HotelKit.Lathe(m, at, Y, X, Z, new[] { (0.2f * h, 0f), (0.1f * h, 0.46f * h), (0f, 0.48f * h) }, 5, _ => zoe ? DollDress : DollTunic);
        var head = at + new Vector3(0, 0.66f * h, 0.02f * h);
        var hr = new Vector3(0.2f, 0.2f, 0.19f) * h;
        PrizeBlob(m, head, hr, DollSkin, 5, 3, Quaternion.CreateFromAxisAngle(Y, MathF.PI / 5));
        PrizeBlob(m, head + new Vector3(0, zoe ? 0.02f * h : 0.07f * h, -0.04f * h), new Vector3(0.215f, zoe ? 0.22f : 0.16f, 0.18f) * h, zoe ? DollHairDark : DollHair, 5, 2);
        PrizeEyes(m, head, hr, 0.075f * h, -0.02f * h, 0.024f * h);
    }

    // the plush's colours (a fur low in its ramp, the light's share kept small: a plush's front on the west wall is in its own shade)
    private static readonly Finish PlushGrobo = new(3 * 16 + 9, 0.45f), PlushGroboPale = new(11 * 16 + 9, 0.3f), PlushBunny = new(2 * 16 + 11, 0.45f),
        PlushBunnyPink = new(4 * 16 + 13, 0.25f), PlushBunnyLemon = new(6 * 16 + 11, 0.4f), PlushDino = new(9 * 16 + 9, 0.5f), PlushDinoWing = new(6 * 16 + 8, 0.6f),
        PlushDinoBlue = new(12 * 16 + 9, 0.5f), DollTunic = new(12 * 16 + 8, 0.6f), DollSkin = new(2 * 16 + 4, 0.55f), DollHair = new(16 + 9, 0.5f),
        DollDress = new(4 * 16 + 8, 0.6f), DollHairDark = new(16 + 4, 0.5f), PlushMint = new(8 * 16 + 10, 0.4f), PlushLilac = new(13 * 16 + 9, 0.5f);
    private const int PrizeInk = 3 * 16 + 0, PrizeEye = 3 * 16 + 0, PrizeWhite = 3 * 16 + 15, PrizePink = 4 * 16 + 14, PrizeElectrode = 3 * 16 + 2;

    // two eyes on a head (its middle c, its radii): small black diamonds on its face, `apart` from the middle, `up` above it
    // (none on a plush too small for them to show: under 12 units an eye is a speck at the game's scale)
    private static void PrizeEyes(CarMesh m, Vector3 c, Vector3 radii, float apart, float up, float size, int colour = PrizeEye)
    {
        if (size < 12) return;
        foreach (var s in new[] { -1f, 1f })
        {
            float x = s * apart, y = up;
            var q = 1 - (x / radii.X) * (x / radii.X) - (y / radii.Y) * (y / radii.Y);
            var p = c + new Vector3(x, y, radii.Z * MathF.Sqrt(MathF.Max(0.05f, q)) + 2);
            var nrm = Vector3.Normalize(new Vector3(x / (radii.X * radii.X), y / (radii.Y * radii.Y), (p.Z - c.Z) / (radii.Z * radii.Z)));
            var u = Vector3.Normalize(Vector3.Cross(Y, nrm)); var v = Vector3.Cross(nrm, u);
            HotelKit.Unlit(m, colour, nrm, p - v * size, p + u * size * 0.7f, p + v * size, p - u * size * 0.7f);
        }
    }

    // A Grobo elephant sitting: its round body, its head, its ears out flat either side, its trunk curling down in front
    private static void PrizeGrobo(CarMesh m, Vector3 at, float h, Finish fur, Finish? ears = null)
    {
        PrizeBlob(m, at + new Vector3(0, 0.3f * h, 0), new Vector3(0.31f, 0.3f, 0.26f) * h, fur, 6, 3);
        var head = at + new Vector3(0, 0.68f * h, 0.05f * h);
        var hr = new Vector3(0.24f, 0.22f, 0.21f) * h;
        PrizeBlob(m, head, hr, fur, 6, 3);
        foreach (var s in new[] { -1f, 1f })
        {
            var turn = Quaternion.CreateFromAxisAngle(Y, -s * 0.35f);
            var c = head + new Vector3(s * 0.25f * h, 0.03f * h, -0.06f * h);
            PrizeBlob(m, c, new Vector3(0.16f, 0.045f, 0.19f) * h, fur, 6, 2, turn * Quaternion.CreateFromAxisAngle(X, MathF.PI / 2));
            // (the ear's pink inside, on its front)
            if (ears is { } inner)
            {
                Vector3 E(float x, float y) => c + Vector3.Transform(new Vector3(x * h, y * h, 0.052f * h), turn);
                HotelKit.Face(m, inner, Vector3.Transform(Z, turn), E(-0.09f, 0), E(0, -0.12f), E(0.09f, 0), E(0, 0.12f));
            }
        }
        var axis = Vector3.Normalize(new Vector3(0, -0.75f, 1));
        var v = Vector3.Normalize(Vector3.Cross(axis, X));
        HotelKit.Lathe(m, head + new Vector3(0, -0.04f * h, 0.16f * h), axis, X, v, new[] { (0.075f * h, 0f), (0.055f * h, 0.13f * h), (0.045f * h, 0.22f * h), (0f, 0.23f * h) }, 5, _ => fur);
        PrizeEyes(m, head, hr, 0.09f * h, 0.05f * h, 0.035f * h);
    }

    // A rabbibunny: its body, its head, its long ears up (each with its pink inside), its eyes and nose
    private static void PrizeBunny(CarMesh m, Vector3 at, float h, Finish fur)
    {
        PrizeBlob(m, at + new Vector3(0, 0.24f * h, 0), new Vector3(0.24f, 0.24f, 0.21f) * h, fur, 6, 3);
        var head = at + new Vector3(0, 0.55f * h, 0.03f * h);
        var hr = new Vector3(0.2f, 0.18f, 0.18f) * h;
        PrizeBlob(m, head, hr, fur, 6, 3);
        foreach (var s in new[] { -1f, 1f })
        {
            var tilt = Quaternion.CreateFromAxisAngle(Z, -s * 0.22f);
            var c = head + new Vector3(s * 0.1f * h, 0.3f * h, -0.02f * h);
            PrizeBlob(m, c, new Vector3(0.065f, 0.19f, 0.04f) * h, fur, 5, 3, tilt);
            var up = Vector3.Transform(Y, tilt);
            var side = Vector3.Transform(X, tilt);
            var f = c + Z * (0.045f * h);
            HotelKit.Unlit(m, PrizePink, Z, f - up * 0.13f * h, f + side * 0.025f * h, f + up * 0.12f * h, f - side * 0.025f * h);
        }
        PrizeEyes(m, head, hr, 0.08f * h, 0.03f * h, 0.035f * h);
        var nose = head + new Vector3(0, -0.04f * h, hr.Z + 3);
        HotelKit.Unlit(m, PrizePink, Z, nose + new Vector3(-0.025f * h, 0.015f * h, 0), nose + new Vector3(0.025f * h, 0.015f * h, 0), nose + new Vector3(0, -0.02f * h, 0));
    }

    // A Dinofly: its long body and head, a horn, its wings spread up behind either side
    private static void PrizeDinofly(CarMesh m, Vector3 at, float h, Finish skin, Finish wing)
    {
        PrizeBlob(m, at + new Vector3(0, 0.27f * h, 0), new Vector3(0.22f, 0.25f, 0.27f) * h, skin, 6, 3);
        var head = at + new Vector3(0, 0.63f * h, 0.12f * h);
        var hr = new Vector3(0.16f, 0.15f, 0.21f) * h;
        PrizeBlob(m, head, hr, skin, 6, 3);
        HotelKit.Lathe(m, head + new Vector3(0, 0.12f * h, -0.06f * h), Vector3.Normalize(new Vector3(0, 1, -0.6f)), X, Vector3.Normalize(Vector3.Cross(Vector3.Normalize(new Vector3(0, 1, -0.6f)), X)),
            new[] { (0.05f * h, 0f), (0f, 0.16f * h) }, 4, _ => wing);
        foreach (var s in new[] { -1f, 1f })
        {
            Vector3 root = at + new Vector3(s * 0.15f * h, 0.42f * h, -0.05f * h), tip = at + new Vector3(s * 0.62f * h, 0.78f * h, -0.12f * h),
                low = at + new Vector3(s * 0.5f * h, 0.3f * h, -0.14f * h), mid = at + new Vector3(s * 0.48f * h, 0.52f * h, -0.06f * h);
            var nrm = Vector3.Normalize(new Vector3(s * 0.15f, 0.2f, 1));
            HotelKit.Face(m, wing, nrm, root, tip, mid);
            HotelKit.Face(m, wing, nrm + new Vector3(0, -0.3f, 0), root, mid, low);
        }
        PrizeEyes(m, head, hr, 0.08f * h, 0.05f * h, 0.035f * h);
    }

    // A doll of Twinsen (his blue tunic, his ponytail) or Zoe (her red dress, her dark hair down her back): a big head on a small body,
    // its arms, its feet
    private static void PrizeDoll(CarMesh m, Vector3 at, float h, bool zoe)
    {
        var clothes = zoe ? DollDress : DollTunic;
        HotelKit.Lathe(m, at, Y, X, Z, new[] { (0.2f * h, 0f), (0.19f * h, 0.12f * h), (0.13f * h, 0.42f * h), (0.07f * h, 0.5f * h), (0f, 0.5f * h) }, 6, _ => clothes);
        foreach (var s in new[] { -1f, 1f })
        {
            PrizeBlob(m, at + new Vector3(s * 0.17f * h, 0.32f * h, 0.02f * h), new Vector3(0.05f, 0.13f, 0.05f) * h, clothes, 4, 2, Quaternion.CreateFromAxisAngle(Z, s * 0.4f));
            PrizeBlob(m, at + new Vector3(s * 0.08f * h, 0.02f * h, 0.09f * h), new Vector3(0.06f, 0.035f, 0.08f) * h, DollHairDark, 4, 2);
        }
        var head = at + new Vector3(0, 0.68f * h, 0.02f * h);
        var hr = new Vector3(0.2f, 0.2f, 0.19f) * h;
        PrizeBlob(m, head, hr, DollSkin, 6, 3);
        // (the hair: a cap over the head's top and back; Twinsen's ponytail, Zoe's hair down to her shoulders)
        var hair = zoe ? DollHairDark : DollHair;
        PrizeBlob(m, head + new Vector3(0, 0.06f * h, -0.035f * h), new Vector3(0.215f, 0.17f, 0.18f) * h, hair, 6, 2);
        if (zoe) PrizeBlob(m, head + new Vector3(0, -0.1f * h, -0.08f * h), new Vector3(0.22f, 0.17f, 0.12f) * h, hair, 6, 2);
        else PrizeBlob(m, head + new Vector3(0, 0.06f * h, -0.25f * h), new Vector3(0.06f, 0.06f, 0.1f) * h, hair, 4, 2, Quaternion.CreateFromAxisAngle(X, 0.6f));
        PrizeEyes(m, head, hr, 0.075f * h, -0.02f * h, 0.035f * h);
    }

    // a ball: plain, or a magic ball (its gold, a highlight)
    private static void PrizeBall(CarMesh m, Vector3 at, float r, Finish f, int n = 6)
    {
        HotelKit.Orb(m, at + Y * r, r, f, n, 3);
    }

    // A boxed toy: the carton bevelled (its top's and front's edges catching the light), its window showing what is inside (`inside`: one bold
    // shape on the window), a band across its top front
    // (`bevel` false: a plain box, for one at the back behind the front row)
    private static void PrizeCarton(CarMesh m, Vector3 at, Vector3 size, Finish box, int window, int band, int side, Action<PrizeFlat, float, float, float, float>? inside = null, bool bevel = true)
    {
        if (bevel) PrizeBevel(m, at + Y * (size.Y / 2), size, MathF.Min(size.X, size.Y) * 0.07f, box, sides: side);
        else PrizeBlock(m, at + Y * (size.Y / 2), size, box, sides: side);
        var art = PrizeFlat.Facing(m, at.Z + size.Z / 2 + 1);
        float x0 = at.X - size.X / 2, x1 = at.X + size.X / 2, y0 = at.Y, y1 = at.Y + size.Y;
        float wx0 = x0 + size.X * 0.15f, wx1 = x1 - size.X * 0.15f, wy0 = y0 + size.Y * 0.12f, wy1 = y1 - size.Y * 0.3f;
        art.Rect(window, wx0, wy0, wx1, wy1, 1);
        art.Rect(band, x0 + size.X * 0.15f, y1 - size.Y * 0.24f, x1 - size.X * 0.15f, y1 - size.Y * 0.1f, 1);
        inside?.Invoke(art, wx0, wy0, wx1, wy1);
    }

    // A toy race car side on, its nose to the right: its body, its cockpit's bubble, two wheels seen
    private static void PrizeToyCar(CarMesh m, Vector3 at, float len, Finish paint, int side)
    {
        float hgt = len * 0.22f, w = len * 0.42f;
        PrizeBevel(m, at + new Vector3(0, len * 0.08f + hgt / 2, 0), new Vector3(len, hgt, w), len * 0.05f, paint, sides: side);
        PrizeBlob(m, at + new Vector3(-len * 0.05f, len * 0.08f + hgt, 0), new Vector3(len * 0.18f, len * 0.1f, w * 0.32f), PrizeCanopy, 5, 2);
        foreach (var x in new[] { -0.3f, 0.32f })
            PrizeBlob(m, at + new Vector3(x * len, len * 0.11f, w / 2), new Vector3(len * 0.11f, len * 0.05f, len * 0.11f), PrizeTyre, 6, 2, Quaternion.CreateFromAxisAngle(X, MathF.PI / 2));
    }
    private static readonly Finish PrizeCanopy = new(10 * 16 + 9, 0.6f), PrizeTyre = new(3 * 16 + 0, 0.35f);

    // A clover-leaf keyring, big and bold, hanging at `at` (its ring's top) facing +z: the gold ring, the clover's four round leaves round
    // their middle, its stalk
    private static void PrizeKeyring(CarMesh m, Vector3 at, float s, Finish leaf)
    {
        PrizeBlob(m, at - Y * (0.12f * s), new Vector3(0.12f, 0.12f, 0.03f) * s, KeyGold, 6, 2, Quaternion.CreateFromAxisAngle(X, MathF.PI / 2));
        var c = at - Y * (0.62f * s);
        for (var k = 0; k < 4; k++)
        {
            var a = (45 + 90 * k) * MathF.PI / 180;
            var d = new Vector3(MathF.Cos(a), MathF.Sin(a), 0);
            PrizeBlob(m, c + d * (0.2f * s), new Vector3(0.19f, 0.06f, 0.17f) * s, leaf, 5, 2,
                Quaternion.CreateFromAxisAngle(Z, a - MathF.PI / 2) * Quaternion.CreateFromAxisAngle(X, MathF.PI / 2));
        }
        HotelKit.Face(m, leaf, Z, c + new Vector3(-0.03f * s, -0.15f * s, 0.05f * s), c + new Vector3(0.03f * s, -0.15f * s, 0.05f * s), c + new Vector3(0.12f * s, -0.45f * s, 0.05f * s), c + new Vector3(0.07f * s, -0.47f * s, 0.05f * s));
    }
    private static readonly Finish KeyGold = new(6 * 16 + 7, 0.75f);
}

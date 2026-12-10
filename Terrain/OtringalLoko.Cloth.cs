using System.Numerics;

namespace LBAAssembler.Terrain;

// Loko's printed cloth (his shirt's body and its sleeves): a surface with areas marked on it -- the print's flamingos and leaves, the open
// neck, the collar, the strap -- cut into polygons so that every area is polygons of the surface's own, side by side with the cloth round
// it and sharing its points. Nothing lies on anything: the engine draws a body's polygons in the order of their depth (painter's), and a
// motif lying on a face of the shirt can be sorted behind it.
internal static partial class OtringalLoko
{
    // A piece of cloth over (u, t): u once round it (0 and 1 the same line, the seam), t from its hem (0) up to its top (Height); `around`
    // about how far round it is, for a domain as wide as the cloth. Areas are outlines in (u, t), each a colour; an area with a Group has
    // points of its own (a layer: the collar, the strap, the skin in the open neck), stood off the cloth by its Lift, with a wall down from
    // its edge where it stands apart from what is beside it. Build cuts the whole into triangles through every area's outline (a Delaunay
    // triangulation of all the points, each outline's edges then forced in by flipping the edges across them), joins pairs of them into
    // quads where they lie flat enough, and makes the polygons.
    private sealed class Cloth(CarMesh m, Func<float, float, (Vector3 P, int Bone)> surface, Func<float, float, Vector3> inside, float height, float around, float light)
    {
        public sealed class Region
        {
            public int[] Outline = [];
            public int Colour;
            public string? Group;
            public Func<float, float, float>? Lift;
            public Func<float, float, Vector3>? Shift;
            public float Light = -1;
            public int Wall = -1;
        }
        private sealed class Pt { public float U, T; public double X, Y; public int Twin = -1; }

        public float Height => height;
        private readonly List<Pt> pts = new();
        private readonly Dictionary<(int, int), int> index = new();
        private readonly HashSet<(int, int)> constraints = new();
        private readonly List<Region> regions = new();

        // ---- the surface ---------------------------------------------------------------------------------------------------------------
        public Vector3 Pos(float u, float t) => surface(u - MathF.Floor(u), Math.Clamp(t, 0, height)).P;
        private (Vector3 Su, Vector3 St) Tangents(float u, float t)
        {
            const float du = 0.002f;
            var dt = MathF.Min(1.5f, height / 4);
            float t0 = MathF.Max(0, t - dt), t1 = MathF.Min(height, t + dt);
            return ((Pos(u + du, t) - Pos(u - du, t)) / (2 * du), (Pos(u, t1) - Pos(u, t0)) / (t1 - t0));
        }
        public Vector3 Normal(float u, float t)
        {
            var (su, st) = Tangents(u, t);
            var n = Vector3.Normalize(Vector3.Cross(su, st));
            return Vector3.Dot(n, Pos(u, t) - inside(u, t)) < 0 ? -n : n;
        }
        // From (u, t), the way `v` along the cloth (what of it lies in the cloth there): where
        public (float U, float T) Along(float u, float t, Vector3 v)
        {
            var (su, st) = Tangents(u, t);
            var e1 = Vector3.Normalize(su);
            var e2 = Vector3.Normalize(st - e1 * Vector3.Dot(st, e1));
            return Local(u, t, Vector3.Dot(v, e1), Vector3.Dot(v, e2));
        }
        // From (u, t), `across` units along the cloth towards greater u and `up` units up it, square to that: where
        public (float U, float T) Local(float u, float t, float across, float up)
        {
            var (su, st) = Tangents(u, t);
            var e1 = Vector3.Normalize(su);
            var e2 = Vector3.Normalize(st - e1 * Vector3.Dot(st, e1));
            var dt = up / Vector3.Dot(st, e2);
            var du = (across - dt * Vector3.Dot(st, e1)) / su.Length();
            return (u + du, t + dt);
        }
        // (the same in two steps, the second from halfway: truer for a long way over a curved part)
        public (float U, float T) Walk(float u, float t, float across, float up)
        {
            var half = Local(u, t, across / 2, up / 2);
            var (su, st) = Tangents(half.U, Math.Clamp(half.T, 0, height));
            var e1 = Vector3.Normalize(su);
            var e2 = Vector3.Normalize(st - e1 * Vector3.Dot(st, e1));
            var dt = up / Vector3.Dot(st, e2);
            return (u + (across - dt * Vector3.Dot(st, e1)) / su.Length(), t + dt);
        }

        // ---- points and areas ------------------------------------------------------------------------------------------------------------
        private const double Jitter = 0.03;
        private int AddRaw(float u, float t)
        {
            var key = ((int)MathF.Round(u * 100000), (int)MathF.Round(t * 50));
            if (index.TryGetValue(key, out var have)) return have;
            var k = pts.Count;
            // (a hair off its place for the triangulation alone -- along the edge for a point on the cloth's edge -- so that no four points
            // lie on one circle and no three of the inside on one line)
            var edgeU = u == 0 || u == 1;
            var edgeT = t == 0 || t == height;
            pts.Add(new Pt { U = u, T = t, X = u * around + (edgeU ? 0 : Jitter * Noise(k * 7 + 1)), Y = t + (edgeT ? 0 : Jitter * Noise(k * 13 + 5)) });
            index[key] = k;
            return k;
        }
        public int Add(float u, float t)
        {
            if (MathF.Abs(u) < 2e-4f) u = 0;
            if (MathF.Abs(u - 1) < 2e-4f) u = 1;
            if (MathF.Abs(t) < 0.05f) t = 0;
            if (MathF.Abs(t - height) < 0.05f) t = height;
            if (u < 0 || u > 1 || t < 0 || t > height) throw new InvalidOperationException($"Loko's cloth: a point off it ({u:0.###}, {t:0.#})");
            var k = AddRaw(u, t);
            if ((u == 0 || u == 1) && pts[k].Twin < 0)
            {
                var twin = AddRaw(1 - u, t);
                pts[k].Twin = twin; pts[twin].Twin = k;
            }
            return k;
        }
        private static (int, int) Key(int a, int b) => a < b ? (a, b) : (b, a);
        public Region Area(IEnumerable<(float U, float T)> outline, int colour)
        {
            var ids = outline.Select(p => Add(p.U, p.T)).ToArray();
            for (var k = 0; k < ids.Length; k++) if (ids[k] != ids[(k + 1) % ids.Length]) constraints.Add(Key(ids[k], ids[(k + 1) % ids.Length]));
            var region = new Region { Outline = ids, Colour = colour };
            regions.Add(region);
            return region;
        }

        private static double Orient(double ax, double ay, double bx, double by, double cx, double cy) => (bx - ax) * (cy - ay) - (by - ay) * (cx - ax);
        private static bool Crosses((double X, double Y) a, (double X, double Y) b, (double X, double Y) c, (double X, double Y) d)
            => Orient(a.X, a.Y, b.X, b.Y, c.X, c.Y) * Orient(a.X, a.Y, b.X, b.Y, d.X, d.Y) < 0 && Orient(c.X, c.Y, d.X, d.Y, a.X, a.Y) * Orient(c.X, c.Y, d.X, d.Y, b.X, b.Y) < 0;
        private static bool InPolygon(IReadOnlyList<(double X, double Y)> poly, double x, double y)
        {
            var inPoly = false;
            for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
                if ((poly[i].Y > y) != (poly[j].Y > y) && x < (poly[j].X - poly[i].X) * (y - poly[i].Y) / (poly[j].Y - poly[i].Y) + poly[i].X) inPoly = !inPoly;
            return inPoly;
        }
        private static double SegmentDistance((double X, double Y) p, (double X, double Y) a, (double X, double Y) b)
        {
            double dx = b.X - a.X, dy = b.Y - a.Y;
            var l2 = dx * dx + dy * dy;
            var s = l2 < 1e-12 ? 0 : Math.Clamp(((p.X - a.X) * dx + (p.Y - a.Y) * dy) / l2, 0, 1);
            double ex = p.X - a.X - s * dx, ey = p.Y - a.Y - s * dy;
            return Math.Sqrt(ex * ex + ey * ey);
        }
        private (double X, double Y) D(int k) => (pts[k].X, pts[k].Y);

        // Whether an outline is clear of everything marked so far and of the cloth's edges, by `gap` (the domain's units, about the
        // cloth's): none of its edges near an edge marked, none of it in an area, no area in it
        public bool Clear(IReadOnlyList<(float U, float T)> outline, float gap, float edgeGap)
        {
            var poly = outline.Select(p => ((double)p.U * around, (double)p.T)).ToList();
            foreach (var (x, y) in poly)
                if (x < edgeGap || x > around - edgeGap || y < edgeGap || y > height - edgeGap) return false;
            foreach (var (a, b) in constraints)
            {
                var (pa, pb) = (D(a), D(b));
                for (var k = 0; k < poly.Count; k++)
                {
                    var (qa, qb) = (poly[k], poly[(k + 1) % poly.Count]);
                    if (Crosses(pa, pb, qa, qb)) return false;
                    if (SegmentDistance(pa, qa, qb) < gap || SegmentDistance(pb, qa, qb) < gap || SegmentDistance(qa, pa, pb) < gap) return false;
                }
            }
            foreach (var r in regions)
            {
                var other = r.Outline.Select(D).ToList();
                if (InPolygon(other, poly[0].Item1, poly[0].Item2) || InPolygon(poly, other[0].X, other[0].Y)) return false;
            }
            return true;
        }

        // The points of a grid over the cloth, where there is room for one: the cloth's own shape between the areas
        public void Grid(IEnumerable<float> us, IEnumerable<float> ts, float room)
        {
            foreach (var t in ts)
                foreach (var u in us)
                {
                    var p = ((double)u * around, (double)t);
                    var edge = u == 0 || u == 1 || t == 0 || t == height;
                    if (pts.Any(q => Math.Abs(q.X - p.Item1) < room && Math.Abs(q.Y - p.Item2) < room && (q.X - p.Item1) * (q.X - p.Item1) + (q.Y - p.Item2) * (q.Y - p.Item2) < room * room)) continue;
                    if (!edge && constraints.Any(c => SegmentDistance(p, D(c.Item1), D(c.Item2)) < room * 0.6)) continue;
                    Add(u, t);
                }
        }

        // ---- the cut --------------------------------------------------------------------------------------------------------------------
        private List<int[]> Triangulate()
        {
            var n = pts.Count;
            var x = pts.Select(p => p.X).ToList(); var y = pts.Select(p => p.Y).ToList();
            double far = 30 * Math.Max(around, height);
            x.AddRange(new[] { -far, around + far, around + far, -far }); y.AddRange(new[] { -far, -far, height + far, height + far });
            var tris = new List<int[]> { new[] { n, n + 1, n + 2 }, new[] { n, n + 2, n + 3 } };
            bool InCircle(int[] t, int p)
            {
                double ax = x[t[0]] - x[p], ay = y[t[0]] - y[p], bx = x[t[1]] - x[p], by = y[t[1]] - y[p], cx = x[t[2]] - x[p], cy = y[t[2]] - y[p];
                return (ax * ax + ay * ay) * (bx * cy - cx * by) - (bx * bx + by * by) * (ax * cy - cx * ay) + (cx * cx + cy * cy) * (ax * by - bx * ay) > 0;
            }
            for (var p = 0; p < n; p++)
            {
                var bad = tris.Where(t => InCircle(t, p)).ToList();
                var edges = new HashSet<(int, int)>();
                foreach (var t in bad) for (var k = 0; k < 3; k++) edges.Add((t[k], t[(k + 1) % 3]));
                tris.RemoveAll(bad.Contains);
                foreach (var (a, b) in edges) if (!edges.Contains((b, a))) tris.Add(new[] { a, b, p });
            }
            // every outline's edge forced in: one a point lies on is cut at the point first
            var wanted = new List<(int, int)>();
            foreach (var (a, b) in constraints)
            {
                var on = Enumerable.Range(0, n).Where(k => k != a && k != b && SegmentDistance(D(k), D(a), D(b)) < 0.25
                    && (x[k] - x[a]) * (x[b] - x[a]) + (y[k] - y[a]) * (y[b] - y[a]) > 0 && (x[k] - x[b]) * (x[a] - x[b]) + (y[k] - y[b]) * (y[a] - y[b]) > 0)
                    .OrderBy(k => (x[k] - x[a]) * (x[k] - x[a]) + (y[k] - y[a]) * (y[k] - y[a])).ToList();
                var chain = new List<int> { a }; chain.AddRange(on); chain.Add(b);
                for (var k = 0; k + 1 < chain.Count; k++) wanted.Add(Key(chain[k], chain[k + 1]));
            }
            var fixedEdges = new HashSet<(int, int)>(wanted);
            bool Cross(int a, int b, int c, int d) => Crosses((x[a], y[a]), (x[b], y[b]), (x[c], y[c]), (x[d], y[d]));
            foreach (var (a, b) in wanted)
            {
                if (tris.Any(t => t.Contains(a) && t.Contains(b))) continue;
                var queue = new Queue<(int, int)>();
                foreach (var t in tris)
                    for (var k = 0; k < 3; k++)
                    {
                        int c = t[k], d = t[(k + 1) % 3];
                        if (c < d && c != a && c != b && d != a && d != b && Cross(a, b, c, d)) queue.Enqueue((c, d));
                    }
                var turns = 0;
                while (queue.Count > 0)
                {
                    if (++turns > 20000) throw new InvalidOperationException($"Loko's cloth: an outline's edge won't go in, ({pts[a].U:0.###}, {pts[a].T:0.#}) to ({pts[b].U:0.###}, {pts[b].T:0.#})");
                    var (c, d) = queue.Dequeue();
                    if (fixedEdges.Contains(Key(c, d))) throw new InvalidOperationException($"Loko's cloth: two outlines cross, at ({pts[c].U:0.###}, {pts[c].T:0.#})");
                    var t1 = tris.FindIndex(t => Enumerable.Range(0, 3).Any(k => t[k] == c && t[(k + 1) % 3] == d));
                    var t2 = tris.FindIndex(t => Enumerable.Range(0, 3).Any(k => t[k] == d && t[(k + 1) % 3] == c));
                    if (t1 < 0 || t2 < 0) continue;
                    var e = tris[t1].First(v => v != c && v != d);
                    var f = tris[t2].First(v => v != c && v != d);
                    // (the two triangles a quad that isn't convex: this edge can't be flipped yet)
                    if (!Cross(c, d, e, f)) { queue.Enqueue((c, d)); continue; }
                    tris[t1] = new[] { e, f, d }; tris[t2] = new[] { f, e, c };
                    if (Orient(x[e], y[e], x[f], y[f], x[d], y[d]) < 0) { tris[t1] = new[] { f, e, d }; tris[t2] = new[] { e, f, c }; }
                    if (e != a && e != b && f != a && f != b && Cross(a, b, e, f)) queue.Enqueue(Key(e, f));
                }
            }
            // (what is on the cloth: not the frame's)
            return tris.Where(t => t.All(v => v < n)).Where(t =>
            {
                double cx = (x[t[0]] + x[t[1]] + x[t[2]]) / 3, cy = (y[t[0]] + y[t[1]] + y[t[2]]) / 3;
                return cx > 0 && cx < around && cy > 0 && cy < height && Math.Abs(Orient(x[t[0]], y[t[0]], x[t[1]], y[t[1]], x[t[2]], y[t[2]])) > 1e-6;
            }).ToList();
        }

        // What Build made: each edge of the top and of the hem, in u's order -- its two points (the layer's that is there) and its colour
        public readonly List<(int A, int B, float U, int Colour, string? Group)> Top = new(), Hem = new();
        public int Points, Polygons;

        public void Build(int colour)
        {
            // the cloth's edges are edges of the cut
            foreach (var side in new Func<Pt, bool>[] { p => p.T == 0, p => p.T == height, p => p.U == 0, p => p.U == 1 })
            {
                var on = Enumerable.Range(0, pts.Count).Where(k => side(pts[k])).OrderBy(k => pts[k].X + pts[k].Y).ToList();
                for (var k = 0; k + 1 < on.Count; k++) constraints.Add(Key(on[k], on[k + 1]));
            }
            var tris = Triangulate();
            var polys = regions.Select(r => r.Outline.Select(D).ToList()).ToList();
            // each triangle's area (the last marked that it is in: an area in an area is marked after it) and its layer
            var area = new int[tris.Count]; var layer = new int[tris.Count];
            for (var k = 0; k < tris.Count; k++)
            {
                var t = tris[k];
                double cx = (pts[t[0]].X + pts[t[1]].X + pts[t[2]].X) / 3, cy = (pts[t[0]].Y + pts[t[1]].Y + pts[t[2]].Y) / 3;
                area[k] = -1; layer[k] = -1;
                for (var r = 0; r < regions.Count; r++)
                    if (InPolygon(polys[r], cx, cy)) { area[k] = r; if (regions[r].Group is not null) layer[k] = r; }
            }
            int Canon(int p) => pts[p].Twin >= 0 ? Math.Min(p, pts[p].Twin) : p;
            var handles = new Dictionary<(int, string?), int>();
            var before = m.Count;
            int Handle(int p, int ofLayer)
            {
                var region = ofLayer < 0 ? null : regions[ofLayer];
                var key = (Canon(p), region?.Group);
                if (handles.TryGetValue(key, out var h)) return h;
                var (u, t) = (pts[Canon(p)].U, pts[p].T);
                var (at, bone) = surface(u, t);
                if (region?.Lift is { } lift) at += Normal(u, t) * lift(u, t);
                if (region?.Shift is { } shift) at += shift(u, t);
                var was = m.Light;
                m.Light = region is { Light: >= 0 } ? region.Light : light;
                handles[key] = h = m.P(bone, at);
                m.Light = was;
                return h;
            }
            Vector3 Middle(int k) => tris[k].Aggregate(Vector3.Zero, (s, p) => s + m.At(Handle(p, layer[k]))) / 3;
            Vector3 Out(int k)
            {
                var t = tris[k];
                float u = (pts[t[0]].U + pts[t[1]].U + pts[t[2]].U) / 3, tt = (pts[t[0]].T + pts[t[1]].T + pts[t[2]].T) / 3;
                return Normal(u, tt);
            }
            // the triangles by their edges (a seam's edge is one edge: its two sides' triangles are neighbours)
            var byEdge = new Dictionary<(int, int), List<int>>();
            for (var k = 0; k < tris.Count; k++)
                for (var e = 0; e < 3; e++)
                {
                    var key = Key(Canon(tris[k][e]), Canon(tris[k][(e + 1) % 3]));
                    if (!byEdge.TryGetValue(key, out var list)) byEdge[key] = list = new();
                    list.Add(k);
                }
            // pairs of triangles of one colour and layer joined into quads where the two lie nearly flat and the quad is convex: the
            // squarest first
            var pairs = new List<(float Score, int A, int B, int[] Quad)>();
            foreach (var (edge, list) in byEdge)
            {
                if (list.Count != 2) continue;
                int a = list[0], b = list[1];
                if (layer[a] != layer[b] || Colour(a) != Colour(b)) continue;
                var ha = tris[a].Select(p => Handle(p, layer[a])).ToArray(); var hb = tris[b].Select(p => Handle(p, layer[b])).ToArray();
                var shared = ha.Where(hb.Contains).ToArray();
                if (shared.Length != 2) continue;
                var apex = ha.First(h => !shared.Contains(h)); var other = hb.First(h => !shared.Contains(h));
                // (round the quad: a's apex, the shared corner after it in a's order, b's apex, the other shared corner)
                var i = Array.IndexOf(ha, apex);
                var quad = new[] { apex, ha[(i + 1) % 3], other, ha[(i + 2) % 3] };
                var q = quad.Select(m.At).ToArray();
                Vector3 na = Vector3.Normalize(Vector3.Cross(q[1] - q[0], q[3] - q[0])), nb = Vector3.Normalize(Vector3.Cross(q[3] - q[2], q[1] - q[2]));
                if (Vector3.Dot(na, nb) < 0.955f) continue;
                var nq = Vector3.Normalize(na + nb);
                var worst = 0f; var convex = true;
                for (var c = 0; c < 4; c++)
                {
                    Vector3 e0 = Vector3.Normalize(q[(c + 1) % 4] - q[c]), e1 = Vector3.Normalize(q[(c + 3) % 4] - q[c]);
                    var sin = Vector3.Dot(Vector3.Cross(e0, e1), nq); var cos = Vector3.Dot(e0, e1);
                    if (sin < 0.26f) convex = false;
                    worst = MathF.Max(worst, MathF.Abs(cos));
                }
                if (convex) pairs.Add((worst, a, b, quad));
            }
            int Colour(int k) => area[k] < 0 ? colour : regions[area[k]].Colour;
            var done = new bool[tris.Count];
            foreach (var (_, a, b, quad) in pairs.OrderBy(p => p.Score))
            {
                if (done[a] || done[b]) continue;
                done[a] = done[b] = true;
                m.In(quad, Colour(a), (Middle(a) + Middle(b)) / 2 + (Out(a) + Out(b)) * 50);
                Polygons++;
            }
            for (var k = 0; k < tris.Count; k++)
            {
                if (done[k]) continue;
                m.In(tris[k].Select(p => Handle(p, layer[k])).ToArray(), Colour(k), Middle(k) + Out(k) * 100);
                Polygons++;
            }
            // a wall where two layers stand apart along an edge: from the higher's edge down to the lower's, facing the lower's side
            foreach (var (edge, list) in byEdge)
            {
                if (list.Count != 2 || layer[list[0]] == layer[list[1]]) continue;
                int ka = list[0], kb = list[1];
                var ends = tris[ka].Where(p => tris[kb].Any(q => Canon(q) == Canon(p))).ToArray();
                if (ends.Length != 2) continue;
                int a0 = Handle(ends[0], layer[ka]), a1 = Handle(ends[1], layer[ka]), b0 = Handle(ends[0], layer[kb]), b1 = Handle(ends[1], layer[kb]);
                bool same0 = Vector3.Distance(m.At(a0), m.At(b0)) < 0.6f, same1 = Vector3.Distance(m.At(a1), m.At(b1)) < 0.6f;
                if (same0 && same1) continue;
                // (the higher: further out along the cloth's normal at the edge)
                var n = Normal((pts[ends[0]].U + pts[ends[1]].U) / 2, (pts[ends[0]].T + pts[ends[1]].T) / 2);
                var aHigher = Vector3.Dot(m.At(a0) + m.At(a1) - m.At(b0) - m.At(b1), n) > 0;
                var (high, low) = aHigher ? (ka, kb) : (kb, ka);
                var wallOf = layer[high] >= 0 ? regions[layer[high]] : regions[layer[low]];
                var wall = wallOf.Wall >= 0 ? wallOf.Wall : wallOf.Colour;
                var hs = same0 ? new[] { a0, a1, b1 } : same1 ? new[] { a0, a1, b0 } : new[] { a0, a1, b1, b0 };
                m.In(hs, wall, Middle(low) + Out(low) * 4);
                Polygons++;
            }
            // the top's and the hem's edges
            foreach (var (edges, at) in new[] { (Top, height), (Hem, 0f) })
                for (var k = 0; k < tris.Count; k++)
                    for (var e = 0; e < 3; e++)
                    {
                        int a = tris[k][e], b = tris[k][(e + 1) % 3];
                        if (pts[a].T != at || pts[b].T != at) continue;
                        if (pts[a].U > pts[b].U) (a, b) = (b, a);
                        edges.Add((Handle(a, layer[k]), Handle(b, layer[k]), (pts[a].U + pts[b].U) / 2, Colour(k), layer[k] < 0 ? null : regions[layer[k]].Group));
                    }
            Top.Sort((p, q) => p.U.CompareTo(q.U)); Hem.Sort((p, q) => p.U.CompareTo(q.U));
            Points = m.Count - before;
        }
    }

    // ---- the print's motifs: outlines in units, x across and y up, about the motif's middle -- each part a colour ------------------------
    private sealed record Motif(string Name, float Radius, (int Colour, (float X, float Y)[] Outline)[] Parts);

    // a flamingo, facing its right: its body, its wing's end darker, its neck up to its head, its beak; one leg
    private static Motif Flamingo(bool leg)
    {
        (float, float) T = (-42, 4), U = (-20, -15), L1 = (-5, -17), F = (-3, -50), L2 = (3, -17.5f), B = (12, -18), C = (29, -4), N1 = (27, 16), N4 = (9, 22), S = (-17, 21);
        (float, float) N2 = (34, 42), N3 = (21, 49), K = (53, 37), H = (45, 60), H2 = (27, 66), W = (-6, 3);
        var parts = new List<(int, (float, float)[])>
        {
            (PinkDeep, new[] { T, U, W, S }),
            (Pink, leg ? new[] { U, L1, L2, B, C, N1, N4, S, W } : new[] { U, B, C, N1, N4, S, W }),
            (Pink, new[] { N4, N1, N2, N3 }),
            (Pink, new[] { N3, N2, H, H2 }),
            (Gold, new[] { N2, K, H }),
        };
        if (leg) parts.Add((Pink, new[] { L1, F, L2 }));
        return new("flamingo", 62, parts.ToArray());
    }
    // a palm's frond: leaflets fanned from its foot, their tips out and the notches between them in
    private static Motif Frond(int colour, int tips, float spread, float length)
    {
        var foot = (0f, -length * 0.45f);
        var outline = new List<(float, float)> { foot };
        for (var k = 0; k < tips; k++)
        {
            // (from its right round to its left: anticlockwise)
            var a = Rad(90 - spread + 2 * spread * k / (tips - 1));
            var reach = length * (1 - 0.22f * MathF.Abs(k - (tips - 1) / 2f) / ((tips - 1) / 2f));
            outline.Add((foot.Item1 + reach * MathF.Cos(a), foot.Item2 + reach * MathF.Sin(a)));
            if (k + 1 < tips)
            {
                var between = Rad(90 - spread + 2 * spread * (k + 0.5f) / (tips - 1));
                outline.Add((foot.Item1 + length * 0.36f * MathF.Cos(between), foot.Item2 + length * 0.36f * MathF.Sin(between)));
            }
        }
        return new("frond", length * 0.6f, new[] { (colour, outline.ToArray()) });
    }
    // a broad leaf, its two halves either side of its rib a shade apart
    private static Motif BroadLeaf(int dark, int lit, float length, float width)
    {
        (float, float) tip = (4, length / 2), foot = (-3, -length / 2), r1 = (width / 2 + 3, length * 0.16f), r2 = (width / 2 - 3, -length * 0.24f), l1 = (-width / 2 + 2, length * 0.2f), l2 = (-width / 2 - 2, -length * 0.2f);
        return new("leaf", length * 0.52f, new[] { (lit, new[] { foot, r2, r1, tip }), (dark, new[] { tip, l1, l2, foot }) });
    }
    // a yellow sprig: three prongs up from a stalk
    private static Motif Sprig(int colour, float size)
    {
        var s = size / 100;
        var outline = new (float, float)[] { (0, -50), (7, -8), (31, 36), (10, 12), (0, 52), (-10, 12), (-31, 36), (-7, -8) };
        return new("sprig", size * 0.55f, new[] { (colour, outline.Select(p => (p.Item1 * s, p.Item2 * s)).ToArray()) });
    }
    // a blade: one long leaf, a little bent
    private static Motif Blade(int colour, float length)
    {
        var s = length / 100;
        var outline = new (float, float)[] { (-4, -50), (11, -6), (6, 50), (-11, 4) };
        return new("blade", length * 0.5f, new[] { (colour, outline.Select(p => (p.Item1 * s, p.Item2 * s)).ToArray()) });
    }

    // A motif marked on a cloth at (u, t), turned `turn` degrees (anticlockwise) from the cloth's up, `scale` its size, mirrored or not --
    // if it is clear of all marked before it by `gap`. Each of its points is where its outline's is on the cloth itself.
    private static bool Print(Cloth cloth, Motif motif, float u, float t, float turn, float scale, bool mirror, float gap = 7, float edgeGap = 10)
    {
        float cos = MathF.Cos(Rad(turn)), sin = MathF.Sin(Rad(turn));
        (float U, float T) On((float X, float Y) p)
        {
            var x = (mirror ? -p.X : p.X) * scale; var y = p.Y * scale;
            return cloth.Walk(u, t, x * cos - y * sin, x * sin + y * cos);
        }
        var parts = motif.Parts.Select(part => (part.Colour, Outline: (mirror ? part.Outline.Reverse() : part.Outline).Select(On).ToList())).ToList();
        foreach (var (_, outline) in parts)
            if (outline.Any(p => p.U < 0.004f || p.U > 0.996f || p.T < 1 || p.T > cloth.Height - 1)) return false;
        // (clear of the rest: the whole motif's hull would do, but its parts are few)
        foreach (var (_, outline) in parts) if (!cloth.Clear(outline, gap, edgeGap)) return false;
        foreach (var (colour, outline) in parts) cloth.Area(outline, colour);
        return true;
    }
}

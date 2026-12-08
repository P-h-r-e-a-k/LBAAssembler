using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.FrancoFarm;

// The order the lift's polygons are drawn in. An interior's body is drawn far to near by each polygon's farthest corner in x + z, its
// height left out (LIB386 PRLIISO.CPP's sort key, AFF_OBJ.CPP TestZFar3/4): a long polygon -- the screw conveyor's casing, a girder, a
// rail -- counts as far as its far end and is drawn under whatever stands behind its near end, and a column's narrow web is drawn over
// the wide flange in front of it. The camera of an interior never turns (the same iso view everywhere, a body never turned: the lift's
// actors face south and the buckets hang level), so each body's order is worked out here once for that view: wherever two of its
// polygons cover the same place on the screen, the one nearer the camera there is drawn after the other (a loop of three or more, which no
// order can draw right, broken at its farthest polygon). The body is written to be drawn in that order as it stands (MASK_OBJECT_NO_SORT),
// one block of quads (a triangle a quad with its last corner twice; a polygon drawn in its colour as it is lit by a point normal of no
// length instead, which the light leaves alone: CarMesh's Light 0) so no block of them is drawn apart from the others.
internal static partial class FarmProps
{
    internal static partial class LiftKit
    {
        // (the engine's iso projection, PRLIISO.CPP, in pixels at 640 x 480; and how near the camera a place is)
        private static Vector2 Screen(Vector3 p) => new((p.X - p.Z) * 3 / 64, ((p.X + p.Z) * 6 - 15 * p.Y) / 256);
        private static float Nearness(Vector3 p) => p.X + 0.8f * p.Y + p.Z;

        public static void DrawInOrder(Body body)
        {
            var v = body.Vertices;
            var faces = body.Faces;
            var n = faces.Count;
            var shape = new Vector2[n][];
            var plane = new Vector3[n];   // nearness on the screen: a x + b y + c
            var key = new float[n];
            var shown = new bool[n];
            var box = new (float X0, float Y0, float X1, float Y1)[n];
            for (var i = 0; i < n; i++)
            {
                var pts = faces[i].Points.Distinct().ToArray();
                var s = pts.Select(p => Screen(v[p])).ToArray();
                shape[i] = s;
                key[i] = pts.Min(p => v[p].X + v[p].Z);
                // the engine's test of a polygon's face (AFF_OBJ.CPP TestVisible): its first three corners' turn on the screen
                if (s.Length < 3) continue;
                Vector2 a = s[0], b = s[1], c = s[2];
                shown[i] = (b.X - a.X) * (a.Y - c.Y) - (b.Y - a.Y) * (a.X - c.X) >= 0 && Math.Abs(Area(s)) > 1e-3f;
                if (!shown[i]) continue;
                box[i] = (s.Min(q => q.X), s.Min(q => q.Y), s.Max(q => q.X), s.Max(q => q.Y));
                // the plane's nearness from three of its corners (the first, and the two making the widest triangle with it)
                var best = (0f, 1, 2);
                for (var j = 1; j < s.Length; j++)
                    for (var k = j + 1; k < s.Length; k++)
                    {
                        var ar = Math.Abs((s[j].X - s[0].X) * (s[k].Y - s[0].Y) - (s[j].Y - s[0].Y) * (s[k].X - s[0].X));
                        if (ar > best.Item1) best = (ar, j, k);
                    }
                var (_, jj, kk) = best;
                plane[i] = Plane(s[0], Nearness(v[pts[0]]), s[jj], Nearness(v[pts[jj]]), s[kk], Nearness(v[pts[kk]]));
            }
            // which must be drawn before which (and over how much of the screen: a loop is broken where it costs the least)
            var after = new List<(int Near, float Area)>[n];
            var before = new int[n];
            var weight = new float[n];
            for (var i = 0; i < n; i++) after[i] = new List<(int, float)>();
            for (var i = 0; i < n; i++)
            {
                if (!shown[i]) continue;
                for (var j = i + 1; j < n; j++)
                {
                    if (!shown[j]) continue;
                    if (box[i].X1 <= box[j].X0 || box[j].X1 <= box[i].X0 || box[i].Y1 <= box[j].Y0 || box[j].Y1 <= box[i].Y0) continue;
                    var common = Clip(shape[i], shape[j]);
                    var area = Math.Abs(Area(common));
                    if (common.Length < 3 || area < 0.05f) continue;
                    var mid = common.Aggregate(Vector2.Zero, (t, q) => t + q) / common.Length;
                    float di = plane[i].X * mid.X + plane[i].Y * mid.Y + plane[i].Z, dj = plane[j].X * mid.X + plane[j].Y * mid.Y + plane[j].Z;
                    if (Math.Abs(di - dj) < 0.5f) continue;
                    var (far, near) = di < dj ? (i, j) : (j, i);
                    after[far].Add((near, area));
                    before[near]++;
                    weight[near] += area;
                }
            }
            // drawn far to near, the farthest by the engine's own key first where nothing else decides
            var order = new List<int>(n);
            var done = new bool[n];
            var ready = new PriorityQueue<int, (float, int)>();
            for (var i = 0; i < n; i++) if (shown[i] && before[i] == 0) ready.Enqueue(i, (key[i], i));
            var left = shown.Count(s => s);
            while (left > 0)
            {
                int i;
                if (ready.Count > 0) i = ready.Dequeue();
                else
                {
                    // (a loop: drawn first, the polygon covered least by those left that should have been drawn before it)
                    i = Enumerable.Range(0, n).Where(k => shown[k] && !done[k]).MinBy(k => (weight[k], key[k], k));
                    if (Environment.GetEnvironmentVariable("LIFT_POINTS") is not null)
                        Console.Error.WriteLine($"  loop broken at #{i} ({before[i]} before it): {string.Join(" ", faces[i].Points.Distinct().Select(p => $"({v[p].X:0},{v[p].Y:0},{v[p].Z:0})"))}");
                }
                if (done[i]) continue;
                done[i] = true; left--;
                order.Add(i);
                foreach (var (k, area) in after[i])
                {
                    weight[k] -= area;
                    if (!done[k] && --before[k] == 0) ready.Enqueue(k, (key[k], k));
                }
            }
            // the ones never seen first (their place doesn't matter), then the rest in order; all quads, all lit (Light 0: as they are)
            var all = Enumerable.Range(0, n).Where(k => !shown[k]).Concat(order).ToList();
            body.Faces = all.Select(k =>
            {
                var f = faces[k];
                var pts = f.Points.Length == 3 ? new[] { f.Points[0], f.Points[1], f.Points[2], f.Points[2] } : f.Points;
                return f with { Points = pts, Material = f.Material == 0 ? -1 : f.Material };
            }).ToList();
            // drawn as it stands (Body writes the header's info word as it is for a body it calls static; the animated bit kept)
            body.Static = true;
            var info = BitConverter.ToInt32(body.Header, 0);
            BitConverter.GetBytes((info & 255) | 256 | 512).CopyTo(body.Header, 0);
        }

        private static float Area(Vector2[] s)
        {
            var a = 0f;
            for (var i = 0; i < s.Length; i++) { var p = s[i]; var q = s[(i + 1) % s.Length]; a += p.X * q.Y - q.X * p.Y; }
            return a / 2;
        }
        // the plane through three (screen place, nearness): its nearness a x + b y + c
        private static Vector3 Plane(Vector2 p, float dp, Vector2 q, float dq, Vector2 r, float dr)
        {
            float x1 = q.X - p.X, y1 = q.Y - p.Y, z1 = dq - dp, x2 = r.X - p.X, y2 = r.Y - p.Y, z2 = dr - dp;
            var det = x1 * y2 - x2 * y1;
            var a = (z1 * y2 - z2 * y1) / det;
            var b = (x1 * z2 - x2 * z1) / det;
            return new Vector3(a, b, dp - a * p.X - b * p.Y);
        }
        // the part of convex polygon s inside convex polygon c (Sutherland-Hodgman)
        private static Vector2[] Clip(Vector2[] s, Vector2[] c)
        {
            var sign = Area(c) >= 0 ? 1f : -1f;
            var output = s.ToList();
            for (var e = 0; e < c.Length && output.Count > 0; e++)
            {
                Vector2 a = c[e], b = c[(e + 1) % c.Length];
                float Side(Vector2 p) => sign * ((b.X - a.X) * (p.Y - a.Y) - (b.Y - a.Y) * (p.X - a.X));
                var input = output; output = new List<Vector2>();
                for (var i = 0; i < input.Count; i++)
                {
                    Vector2 p = input[i], q = input[(i + 1) % input.Count];
                    float sp = Side(p), sq = Side(q);
                    if (sp >= 0) output.Add(p);
                    if ((sp >= 0) != (sq >= 0)) output.Add(p + (q - p) * (sp / (sp - sq)));
                }
            }
            return output.ToArray();
        }
    }
}

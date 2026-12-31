using System.Numerics;
using System.Text;
using LbaBodyStudio;

namespace ScriptRoundTrip;

// zvcheck --routes, the draw order against Twinsen: where his box and a prop's put them in the wrong order when drawn (the user, 2026-12-11:
// "Some of the object draw order in the Farm is wrong causing Twinsen to appear behind objects instead of in front of them").
//   - Twinsen stood at the places the walk reaches (every DrawStep along x and z), his box (sporty's) on the floor there;
//   - each drawn prop (a body not INVISIBLE, a prop's entity or a still body; a backdrop -- OBJ_BACKGROUND -- marked so) by its body as drawn
//     standing still (posed, turned by its beta), its faces sampled every ~SampleStep, its lines and spheres too;
//   - where the two overlap on the screen (the interior camera's projection: x - z across, (x + z) / 2 - 1.25 y down, in 512ths of a cell's
//     24 x 12 pixels), each sampled point of the prop there is in front of him or behind him along the camera's ray (1, 0.8, 1) through it --
//     the truth;
//   - the order the engine draws them in: SORT.CPP TreeInsert's for an interior with the two boxes (Twinsen first, the prop inserted after:
//     vb = max(his min - its max) - max(its min - his max) on the three axes; vb > 0 the prop first, he over it; vb < 0 it after him, over him).
//     A backdrop always first: painted into the room, he is over it wherever he stands (2026-12-31).
// A place counts HIDES-HIM when the prop is drawn after him but only parts of it behind him overlap him (he shows behind it -- the user's
// complaint), SHOWS-THROUGH when it is drawn first though parts in front of him overlap him (he shows in front of what should hide him), MIXED
// when parts in front and behind both overlap him (no order is right for a painter: a prop he walks into or under). Per prop: the counts, the
// first places of each, its box and its drawn extent.
internal static partial class ZvCheckCommand
{
    private const int DrawStep = 64, SampleStep = 80, DrawNear = 2000;

    private static void DrawOrder(Context ctx, List<Row> rows, List<(int X, int Y, int Z)> reached, StringBuilder o)
    {
        var (hx0, hy0, hz0, hx1, hy1, hz1) = ctx.Hero;
        var places = reached.Where(p => p.X % DrawStep == 0 && p.Z % DrawStep == 0).ToList();
        o.AppendLine($"== draw order against Twinsen: {places.Count} of the places he stands (every {DrawStep}), each drawn prop's faces sampled every {SampleStep}");
        static (float X, float Y) Screen(Vector3 p) => ((p.X - p.Z) * 24f / 512, (p.X + p.Z) * 12f / 512 - p.Y * 15f / 256);
        var view = new Vector3(1, 0.8f, 1);
        var totalHides = 0;
        foreach (var r in rows)
        {
            if (!r.HasBox || r.Body is null || (r.Actor.Flags & Invisible) != 0 || !r.Prop) continue;
            var a = r.Actor;
            var w = Turned(Posed(ctx, r, out _), a.X, a.Y, a.Z, a.Beta);
            var pts = Samples(r.Body, w);
            if (pts.Count == 0) continue;
            var screen = pts.Select(Screen).ToArray();
            float dx0 = pts.Min(p => p.X), dx1 = pts.Max(p => p.X), dy0 = pts.Min(p => p.Y), dy1 = pts.Max(p => p.Y), dz0 = pts.Min(p => p.Z), dz1 = pts.Max(p => p.Z);
            float sx0 = screen.Min(s => s.X), sx1 = screen.Max(s => s.X), sy0 = screen.Min(s => s.Y), sy1 = screen.Max(s => s.Y);
            var q = r.Box;
            var backdrop = (a.Flags & ObjBackgroundFlag) != 0;
            int hides = 0, shows = 0, mixed = 0, near = 0;
            var hideAt = new List<string>(); var showAt = new List<string>();
            foreach (var (x, y, z) in places)
            {
                // (near its drawing or its box)
                var gap = Math.Max(Math.Max(dx0 - (x + hx1), (x + hx0) - dx1), Math.Max(dz0 - (z + hz1), (z + hz0) - dz1));
                var boxGap = Math.Max(Math.Max(q.X0 - (x + hx1), (x + hx0) - q.X1), Math.Max(q.Z0 - (z + hz1), (z + hz0) - q.Z1));
                if (Math.Min(gap, boxGap) > DrawNear) continue;
                // his box on the screen
                var corners = new List<(float X, float Y)>();
                foreach (var cx in new[] { x + hx0, x + hx1 }) foreach (var cy in new[] { y + hy0, y + hy1 }) foreach (var cz in new[] { z + hz0, z + hz1 })
                    corners.Add(Screen(new Vector3(cx, cy, cz)));
                float hsx0 = corners.Min(c => c.X), hsx1 = corners.Max(c => c.X), hsy0 = corners.Min(c => c.Y), hsy1 = corners.Max(c => c.Y);
                if (hsx1 <= sx0 || hsx0 >= sx1 || hsy1 <= sy0 || hsy0 >= sy1) continue;
                near++;
                bool front = false, behind = false;
                for (var k = 0; k < pts.Count && !(front && behind); k++)
                {
                    var s = screen[k];
                    if (s.X <= hsx0 || s.X >= hsx1 || s.Y <= hsy0 || s.Y >= hsy1) continue;
                    // (along the ray through the point, where his box is: before it -- toward the camera -- or after)
                    var p = pts[k];
                    float t0 = float.NegativeInfinity, t1 = float.PositiveInfinity;
                    foreach (var (pc, vc, lo, hi) in new[] { (p.X, view.X, x + hx0, x + hx1), (p.Y, view.Y, y + hy0, y + hy1), (p.Z, view.Z, z + hz0, z + hz1) })
                    {
                        float ta = (lo - pc) / vc, tb = (hi - pc) / vc;
                        t0 = Math.Max(t0, Math.Min(ta, tb)); t1 = Math.Min(t1, Math.Max(ta, tb));
                    }
                    if (t0 > t1) continue;          // the ray misses his box: his outline's corner, not him
                    if (t1 < 0) front = true;       // his box behind the point: the point hides him
                    else if (t0 > 0) behind = true; // his box in front of it
                }
                if (!front && !behind) continue;
                int dxa = q.X0 - (x + hx1), dya = q.Y0 - (y + hy1), dza = q.Z0 - (z + hz1);
                int dxb = (x + hx0) - q.X1, dyb = (y + hy0) - q.Y1, dzb = (z + hz0) - q.Z1;
                var vb = Math.Max(dxb, Math.Max(dyb, dzb)) - Math.Max(dxa, Math.Max(dya, dza));
                // (a backdrop is painted into the room before anyone: SORT.CPP SortPainted -- he is over it wherever he stands)
                if (backdrop) vb = 1;
                var propAfter = vb < 0;
                if (front && behind) mixed++;
                else if (behind && propAfter) { hides++; if (hideAt.Count < 4) hideAt.Add($"({x},{y},{z})"); }
                else if (front && !propAfter && vb != 0) { shows++; if (showAt.Count < 4) showAt.Add($"({x},{y},{z})"); }
            }
            if (hides == 0 && shows == 0) continue;
            totalHides += hides;
            o.AppendLine($"prop {r.Index}{(backdrop ? " (backdrop)" : "")} -- {r.Name}: body generic {a.Body & 0xFF} at ({a.X},{a.Y},{a.Z}) beta {a.Beta}");
            o.AppendLine(FormattableString.Invariant(
                $"    box x {q.X0}..{q.X1} y {q.Y0}..{q.Y1} z {q.Z0}..{q.Z1}; drawn x {dx0:0}..{dx1:0} y {dy0:0}..{dy1:0} z {dz0:0}..{dz1:0}"));
            o.AppendLine($"    of {near} places he overlaps it on the screen: HIDES-HIM {hides}{(hideAt.Count > 0 ? " e.g. " + string.Join(" ", hideAt) : "")}" +
                         $"; SHOWS-THROUGH {shows}{(showAt.Count > 0 ? " e.g. " + string.Join(" ", showAt) : "")}; mixed {mixed}");
        }
        o.AppendLine($"   HIDES-HIM places in all: {totalHides}");
    }

    // The body's surface as points: its vertices, its faces filled every SampleStep (a fan from the first point), its lines, its spheres' rims.
    private static List<Vector3> Samples(Body body, Vector3[] w)
    {
        var result = new List<Vector3>(w);
        void Tri(Vector3 a, Vector3 b, Vector3 c)
        {
            var n = (int)Math.Ceiling(Math.Max(Vector3.Distance(a, b), Math.Max(Vector3.Distance(b, c), Vector3.Distance(a, c))) / SampleStep);
            if (n < 2) { result.Add((a + b + c) / 3); return; }
            for (var i = 0; i <= n; i++)
                for (var j = 0; j <= n - i; j++)
                {
                    float u = i / (float)n, v = j / (float)n;
                    result.Add(a + (b - a) * u + (c - a) * v);
                }
        }
        foreach (var f in body.Faces)
            for (var k = 1; k + 1 < f.Points.Length; k++) Tri(w[f.Points[0]], w[f.Points[k]], w[f.Points[k + 1]]);
        foreach (var l in body.Lines)
        {
            var n = Math.Max(1, (int)(Vector3.Distance(w[l.A], w[l.B]) / SampleStep));
            for (var i = 0; i <= n; i++) result.Add(Vector3.Lerp(w[l.A], w[l.B], i / (float)n));
        }
        foreach (var s in body.Spheres)
        {
            var c = w[s.Point];
            for (var k = 0; k < 8; k++)
            {
                var ang = k * MathF.Tau / 8;
                result.Add(c + new Vector3(MathF.Cos(ang) * s.Radius, 0, MathF.Sin(ang) * s.Radius));
            }
            result.Add(c + new Vector3(0, s.Radius, 0)); result.Add(c - new Vector3(0, s.Radius, 0));
        }
        return result;
    }
}

using System.Numerics;
using LBAAssembler.Terrain.Palace;

namespace LBAAssembler.Terrain.Ballroom;

// A neck for a head that floats over its body. A Mosquibee's head is on a bone of its own (on a one-point bone on its body's top, the
// one the waltz leans it by), and in the game nothing joins the two: the head's underside is some fifty units over the body's top and
// well in front of it, which in the game's own animations no one sees, but which the waltz's leaning and turning show from every side.
// The neck made here joins them: a tube from inside the body's top to inside the head's underside, leaning forward with the head, its
// foot on the body, its middle on the leaning bone and its top on the head, so that it bends as they move apart. Dressed on it:
//   - a gentleman (in tails): a white wing collar round the neck, its two points turned down in front, a white bow tie under them, and
//     his coat's collar standing up round the back and sides of it, higher at the back, nearly to his head;
//   - a lady (in a gown): a lace ruff at the neck's foot, standing out over her gown's top and rising a little behind, and a black
//     velvet choker with a gilt drop on her slender neck.
// Every surface is of shared points round the neck's line, lit round its curve; the colours are the interiors' palette's.
internal static partial class BallroomDancers
{
    // The neck's line: its foot (inside the body's top) and its top (inside the head's underside), its radius; the bones its foot, its
    // middle and its top are on
    private sealed record NeckLine(Vector3 Foot, Vector3 Top, float R, int Body, int Mid, int Head)
    {
        public Vector3 At(float t) => Vector3.Lerp(Foot, Top, t);
        public Vector3 Axis => Vector3.Normalize(Top - Foot);
        // (round the line: 0 degrees at its front (+z), 90 at +x)
        public (Vector3 U, Vector3 V) Across()
        {
            var d = Axis;
            var u = Vector3.UnitZ - d * d.Z;
            u = u.LengthSquared() < 1e-4f ? Vector3.UnitZ : Vector3.Normalize(u);
            return (u, Vector3.Cross(d, u));
        }
        public Vector3 Round(float t, float deg, float r)
        {
            var (u, v) = Across();
            var a = deg * MathF.PI / 180;
            return At(t) + (u * MathF.Cos(a) + v * MathF.Sin(a)) * r;
        }
    }

    // A body whose head floats over it (no neck in its rig, no arms -- a Mosquibee's): the line a neck goes on; null for everyone else
    private static NeckLine? FloatingNeck(PalaceTorturers.Parts p, Rig r, Vector3[] w, List<Poly> polys)
    {
        if (r.Neck >= 0 || r.Head <= 0 || r.Head == r.Hips || r.Head == r.Torso) return null;
        if (r.ArmL.Any(b => b >= 0) || r.ArmR.Any(b => b >= 0)) return null;
        List<Vector3> PointsOn(Func<int, bool> bone) => polys.Where(q => bone(p.Points[q.Points[0]].Bone)).SelectMany(q => q.Points).Distinct().Select(i => w[i]).ToList();
        var head = PointsOn(b => b == r.Head);
        var body = PointsOn(b => b == r.Hips || b == r.Torso);
        if (head.Count == 0 || body.Count == 0) return null;
        var headLow = head.Min(v => v.Y);
        var bodyTop = body.Max(v => v.Y);
        if (headLow - bodyTop < 10) return null;
        static Vector3 Mean(IEnumerable<Vector3> vs) { var l = vs.ToList(); return l.Aggregate(Vector3.Zero, (a, b) => a + b) / l.Count; }
        // (the body's top and the head's underside -- its keel's middle)
        var crown = Mean(body.Where(v => v.Y > bodyTop - 4));
        var under = Mean(head.Where(v => v.Y < headLow + 6));
        // (slender: a little over a quarter of the head's half width)
        var radius = head.Max(v => MathF.Abs(v.X)) * 0.27f;
        // (its foot sunk into the body's top; its top into the head's underside, a little back from the keel's middle)
        var foot = crown - new Vector3(0, 30, 0);
        var top = under + new Vector3(0, 18, -0.15f * (under.Z - crown.Z));
        var mid = r.Torso != r.Hips && r.Torso != r.Head ? r.Torso : r.Hips;
        return new NeckLine(foot, top, radius, r.Hips, mid, r.Head);
    }

    // The neck and what's worn on it: `gown` a lady's ruff and choker, otherwise a gentleman's wing collar, white tie and coat collar
    private static void Neck(GridGirl.Edit e, NeckLine n, int skin, int coat, bool gown)
    {
        const int Round = 8;
        float Deg(int k, int round) => k * 360f / round;
        int BoneAt(float t) => t < 0.45f ? n.Body : t < 0.8f ? n.Mid : n.Head;
        int[] RingAt(float t, float r, int round = Round, int bone = -1) =>
            e.Add(bone >= 0 ? bone : BoneAt(t), Enumerable.Range(0, round).Select(k => n.Round(t, Deg(k, round), r)).ToArray());
        // (the sides between two rings, each facing out from the neck's line -- in, for a lining -- tipped along it as the rings step)
        void Band(int[] a, int[] b, int colour, float tip = 0, bool inward = false)
        {
            for (var k = 0; k < a.Length; k++)
            {
                var q = new[] { a[k], a[(k + 1) % a.Length], b[(k + 1) % b.Length], b[k] };
                var mid = q.Select(e.World).Aggregate(Vector3.Zero, (s, v) => s + v) / 4;
                var c = n.Foot + n.Axis * Vector3.Dot(mid - n.Foot, n.Axis);
                var outward = Vector3.Normalize(mid - c) + n.Axis * tip;
                e.Face(q, colour, inward ? -outward : outward);
            }
        }

        // ---- the neck: from inside the body's top, narrowing a little up its middle, to inside the head
        var rings = new[] { RingAt(0, n.R * 1.5f), RingAt(0.35f, n.R), RingAt(0.62f, n.R * 0.9f), RingAt(1, n.R) };
        for (var i = 0; i + 1 < rings.Length; i++) Band(rings[i], rings[i + 1], skin);

        if (gown)
        {
            // ---- the choker: a band of black velvet round the neck's middle, its edges bevelled, a gilt drop at its front
            var choker = new[] { RingAt(0.53f, n.R * 0.88f), RingAt(0.555f, n.R * 1.07f), RingAt(0.685f, n.R * 1.07f), RingAt(0.71f, n.R * 0.88f) };
            Band(choker[0], choker[1], Black, -0.8f);
            Band(choker[1], choker[2], Black);
            Band(choker[2], choker[3], Black, 0.8f);
            var front = n.Round(0.62f, 0, n.R * 1.07f + 1);
            var (u, _) = n.Across();
            Dome(e, n.Mid, front, u, 7, 5, Brass);
            Dome(e, n.Mid, n.Round(0.5f, 0, n.R * 1.05f + 1) - n.Axis * 2, u, 5, 6, Brass);

            // ---- the ruff: lace standing out round the neck's foot, its edge scalloped (out and in, up and down), tipped halfway between
            // the neck's lean and level, so that it rises a little behind; a top and an underside, and the edge between them
            const int Frills = 12;
            var tilt = Vector3.Normalize(n.Axis + Vector3.UnitY);
            var fu = Vector3.UnitZ - tilt * tilt.Z;
            fu = Vector3.Normalize(fu);
            var fv = Vector3.Cross(tilt, fu);
            var at = n.At(0.3f);
            Vector3 Lace(int k, float r, float lift)
            {
                var a = k * MathF.Tau / Frills;
                return at + (fu * MathF.Cos(a) + fv * MathF.Sin(a)) * r + tilt * lift;
            }
            var reach = n.R * 2.05f;
            var dip = n.R * 1.7f;
            var topIn = e.Add(n.Body, Enumerable.Range(0, Frills).Select(k => Lace(k, n.R * 0.95f, 2)).ToArray());
            var topOut = e.Add(n.Body, Enumerable.Range(0, Frills).Select(k => Lace(k, k % 2 == 0 ? reach : dip, k % 2 == 0 ? 9 : 3)).ToArray());
            var lowIn = e.Add(n.Body, Enumerable.Range(0, Frills).Select(k => Lace(k, n.R * 0.95f, -5)).ToArray());
            var lowOut = e.Add(n.Body, Enumerable.Range(0, Frills).Select(k => Lace(k, k % 2 == 0 ? reach : dip, k % 2 == 0 ? 3 : -3)).ToArray());
            for (var k = 0; k < Frills; k++)
            {
                var k1 = (k + 1) % Frills;
                var a = (k + 0.5f) * MathF.Tau / Frills;
                var outward = fu * MathF.Cos(a) + fv * MathF.Sin(a);
                // (each frill's top leaning up and out, its underside down and out -- the pleats lit apart, one frill to the next)
                var pleat = (k % 2 == 0 ? 0.25f : -0.25f) * Vector3.Cross(tilt, outward);
                e.Face(new[] { topIn[k], topIn[k1], topOut[k1], topOut[k] }, ShirtWhite, tilt + outward * 0.35f + pleat);
                e.Face(new[] { lowIn[k], lowIn[k1], lowOut[k1], lowOut[k] }, ShirtWhite, -tilt + outward * 0.35f + pleat);
                e.Face(new[] { topOut[k], topOut[k1], lowOut[k1], lowOut[k] }, ShirtWhite, outward);
            }
            return;
        }

        // ---- the wing collar: a white band round the neck, its top edge turned in, its two points turned down in front
        var collar = new[] { RingAt(0.28f, n.R * 1.1f), RingAt(0.66f, n.R * 1.08f), RingAt(0.69f, n.R * 0.94f) };
        Band(collar[0], collar[1], ShirtWhite);
        Band(collar[1], collar[2], ShirtWhite, 1.2f);
        foreach (var s in new[] { 1f, -1f })
        {
            var wing = e.Add(n.Mid, new[] { n.Round(0.66f, s * 6, n.R * 1.12f), n.Round(0.66f, s * 34, n.R * 1.12f), n.Round(0.47f, s * 24, n.R * 1.24f) });
            var (u, v) = n.Across();
            var a = s * 20 * MathF.PI / 180;
            e.Face(wing, ShirtWhite, u * MathF.Cos(a) + v * MathF.Sin(a) + n.Axis * 0.3f);
        }
        // (the white tie under the points)
        TieBow(e, n.Body, n.Round(0.33f, 0, n.R * 1.1f + 7), n.R * 0.62f, ShirtWhite);

        // ---- the coat's collar: standing round the back and sides from the coat's top, higher behind -- nearly to the head -- open in
        // front over the wing collar; rolled over at its top edge, its inside the coat's too
        const int Columns = 13;
        float Back(float deg) => (1 - MathF.Cos(deg * MathF.PI / 180)) / 2;
        var degs = Enumerable.Range(0, Columns).Select(j => 48 + j * (360f - 96) / (Columns - 1)).ToArray();
        int[] Row(Func<float, float> t, float r, int bone) => e.Add(bone, degs.Select(d => n.Round(t(d), d, r)).ToArray());
        var rows = new[]
        {
            Row(_ => 0.02f, n.R * 1.85f, n.Body),
            Row(d => 0.38f + 0.14f * Back(d), n.R * 1.38f, n.Body),
            Row(d => 0.56f + 0.26f * Back(d), n.R * 1.26f, n.Mid),
            Row(d => 0.58f + 0.26f * Back(d), n.R * 1.14f, n.Mid),
            Row(_ => 0.36f, n.R * 1.14f, n.Body),
        };
        for (var i = 0; i + 1 < rows.Length; i++)
            for (var j = 0; j + 1 < Columns; j++)
            {
                var q = new[] { rows[i][j], rows[i][j + 1], rows[i + 1][j + 1], rows[i + 1][j] };
                var mid = q.Select(e.World).Aggregate(Vector3.Zero, (s, v) => s + v) / 4;
                var c = n.Foot + n.Axis * Vector3.Dot(mid - n.Foot, n.Axis);
                var outward = Vector3.Normalize(mid - c);
                // (outside, its top edge facing up, its inside facing in)
                var want = i switch { 0 => outward + n.Axis * 0.3f, 1 => outward, 2 => n.Axis + outward * 0.2f, _ => -outward };
                e.Face(q, coat, want);
            }
        // (its two front edges: the collar's thickness, facing forward round the neck)
        foreach (var j in new[] { 0, Columns - 1 })
        {
            var d = degs[j] * MathF.PI / 180;
            var (u, v) = n.Across();
            var tangent = -u * MathF.Sin(d) + v * MathF.Cos(d);
            var facing = j == 0 ? -tangent : tangent;
            e.Face(new[] { rows[1][j], rows[2][j], rows[3][j], rows[4][j] }, coat, facing);
        }
    }
}

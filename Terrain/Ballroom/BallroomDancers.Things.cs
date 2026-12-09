using System.Numerics;

namespace LBAAssembler.Terrain.Ballroom;

// What the ballroom's people hold, modelled on their bones: the string players' violins, viola, cello and double bass with their bows, the
// flute, the clarinet, the conductor's baton, the gallery's French horns (and the risers their players stand on); a lady's fan, a glass of
// something sparkling, the waiter's tray of glasses, the master of ceremonies' staff. Each is made where it is in the body's pose (its first
// keyframe's: a violin under the chin, a cello between the knees) and bound to the bone it moves with -- the violin to the chest, the bow
// to the hand, the cello to the body as a whole -- so the animation carries it. Round things are rings of points joined by quads (each lit
// across its curve), flat ones rounded at their edges.
internal static partial class BallroomDancers
{
    // A maker of things in a posed body's space, bound to its bones: points given where the pose has them go to the bone's standing place
    internal sealed class Maker
    {
        private readonly GridGirl.Edit e;
        private readonly Skeleton k;
        public readonly Skeleton.Posed S;
        public Maker(GridGirl.Edit e, Skeleton k, Skeleton.Posed s) { this.e = e; this.k = k; S = s; }
        // (the same maker for another pose of the body: things placed as that pose has them)
        public Maker At(Skeleton.Posed s) => new(e, k, s);

        // (an index handed out may move as more points go into its bone: Edit keeps the arrays it handed out up to date)
        public int[] Add(int bone, IEnumerable<Vector3> posed) => e.Add(bone, posed.Select(v => k.Standing(S, bone, v)).ToArray());

        // A polygon facing `facing` (posed)
        public void Face(int[] points, int colour, Vector3 facing, int bone)
        {
            if (facing.LengthSquared() < 1e-6f) facing = Vector3.UnitY;
            e.Face(points, colour, k.StandingDirection(S, bone, facing));
        }

        // A ring of n round `centre`, in the plane of u and v (unit, posed), radii ru and rv
        public int[] Ring(int bone, Vector3 centre, Vector3 u, Vector3 v, float ru, float rv, int n, float turn = 0) =>
            Add(bone, Enumerable.Range(0, n).Select(j =>
            {
                var a = (j + turn) * MathF.Tau / n;
                return centre + u * (ru * MathF.Cos(a)) + v * (rv * MathF.Sin(a));
            }));

        // The sides between two rings of as many points (ring a's centre ca, b's cb), each facing out from the line between the centres
        public void Tube(int bone, int[] a, Vector3[] pa, int[] b, Vector3[] pb, Vector3 ca, Vector3 cb, int colour)
        {
            var axis = cb - ca;
            if (axis.LengthSquared() < 1e-6f) axis = Vector3.UnitY;
            axis = Vector3.Normalize(axis);
            for (var j = 0; j < a.Length; j++)
            {
                var j2 = (j + 1) % a.Length;
                var mid = (pa[j] + pa[j2] + pb[j] + pb[j2]) / 4;
                var c = (ca + cb) / 2;
                var outward = mid - c - axis * Vector3.Dot(mid - c, axis);
                // (a ring shrunk to nothing -- a tip -- faces along the axis too)
                Face(new[] { a[j], a[j2], b[j2], b[j] }, colour, outward, bone);
            }
        }

        public void Cap(int bone, int[] ring, int colour, Vector3 facing)
        {
            for (var j = 1; j + 1 < ring.Length; j += 2)
                Face(j + 2 < ring.Length ? new[] { ring[0], ring[j], ring[j + 1], ring[j + 2] } : new[] { ring[0], ring[j], ring[j + 1] }, colour, facing, bone);
        }

        public void Sphere(int bone, Vector3 posed, int radius, int colour) => e.AddSphere(bone, k.Standing(S, bone, posed), radius, colour);

        // A loft along `along` from `start`: at each section (t from 0 to length, its half-width across u, half-depth along v, its colour),
        // a ring of n; the ends capped. Round things -- a flute, a baton, a violin's body (its sections its outline's width) -- are lofts
        public void Loft(int bone, Vector3 start, Vector3 along, Vector3 u, Vector3 v, (float T, float W, float D, int Colour)[] sections, int n,
            bool capStart = true, bool capEnd = true, Vector3? shiftV = null)
        {
            along = Vector3.Normalize(along); u = Vector3.Normalize(u); v = Vector3.Normalize(v);
            var rings = new List<(int[] Ids, Vector3[] P, Vector3 C)>();
            foreach (var (t, w, d, _) in sections)
            {
                var c = start + along * t;
                var pts = Enumerable.Range(0, n).Select(j =>
                {
                    var a = j * MathF.Tau / n;
                    return c + u * (MathF.Max(w, 0.5f) * MathF.Cos(a)) + v * (MathF.Max(d, 0.5f) * MathF.Sin(a));
                }).ToArray();
                rings.Add((Add(bone, pts), pts, c));
            }
            for (var i = 0; i + 1 < rings.Count; i++)
                Tube(bone, rings[i].Ids, rings[i].P, rings[i + 1].Ids, rings[i + 1].P, rings[i].C, rings[i + 1].C, sections[i].Colour);
            if (capStart) Cap(bone, rings[0].Ids, sections[0].Colour, -along);
            if (capEnd) Cap(bone, rings[^1].Ids, sections[^1].Colour, along);
        }

        // A thin straight stick from a to b, four-sided (a bow's stick, a string, a staff)
        public void Stick(int bone, Vector3 a, Vector3 b, float r, int colour, Vector3 up)
        {
            var along = b - a;
            var u = Vector3.Normalize(Vector3.Cross(along, up));
            if (float.IsNaN(u.X)) u = Vector3.Normalize(Vector3.Cross(along, Vector3.UnitX));
            var v = Vector3.Normalize(Vector3.Cross(u, along));
            Loft(bone, a, along, u, v, new[] { (0f, r, r, colour), (along.Length(), r, r, colour) }, 4);
        }
    }

    // A frame (three unit axes) for an instrument: along it, its top's facing, and across (right-handed)
    private static (Vector3 Along, Vector3 Up, Vector3 Across) Axes(Vector3 along, Vector3 up)
    {
        along = Vector3.Normalize(along);
        var across = Vector3.Normalize(Vector3.Cross(up, along));
        up = Vector3.Normalize(Vector3.Cross(along, across));
        return (along, up, across);
    }

    // ---- the string family: the body (an outline of two bouts and a waist, its top and back arched), the neck and its black fingerboard,
    // the pegbox and scroll; `tail` the body's end (the endpin's or chin rest's), `along` towards the scroll, `up` the top's facing; its
    // length from tail to scroll. The bridge and f-holes at this size are a dark line or two. Returns where the strings are bowed (on the
    // top, between the bridge and the fingerboard's end) and where the neck is held (by the left hand)
    internal static (Vector3 Bowed, Vector3 Neck, Vector3 Up) StringInstrument(Maker m, int bone, Vector3 tail, Vector3 along, Vector3 up, float length,
        float waist = 1, int varnish = Walnut)
    {
        var (a, u, x) = Axes(along, up);
        var bodyLen = length * 0.6f;
        var w = length * 0.18f * waist;
        var d = length * 0.045f + 10;
        // (the outline: the lower bout widest, the waist's C-bouts, the upper bout; the top arched, a little deeper in the middle)
        var outline = new (float T, float W)[] { (0, 0.45f), (0.06f, 0.86f), (0.2f, 1f), (0.34f, 0.92f), (0.46f, 0.62f), (0.56f, 0.66f), (0.68f, 0.86f), (0.82f, 0.82f), (0.94f, 0.62f), (1f, 0.3f) };
        // (shifted: the body's middle a little under the top -- its back flatter than the arched top)
        var start = tail - u * (d * 0.2f);
        m.Loft(bone, start, a, x, u, outline.Select(o => (o.T * bodyLen, w * o.W, d * (0.55f + 0.45f * o.W), varnish)).ToArray(), 10);
        // the neck from the body's top end, the fingerboard over it reaching back over the top, the pegbox and the scroll
        var neckFrom = tail + a * (bodyLen * 0.94f) + u * (d * 0.35f);
        var neckLen = length * 0.3f;
        m.Loft(bone, neckFrom, a, x, u, new[] { (0f, w * 0.18f, d * 0.4f, varnish), (neckLen, w * 0.13f, d * 0.32f, varnish) }, 6);
        var boardFrom = tail + a * (bodyLen * 0.62f) + u * (d * 1.05f);
        m.Loft(bone, boardFrom, a, x, u, new[] { (0f, w * 0.19f, 4f, Ebony), (bodyLen * 0.32f + neckLen, w * 0.13f, 4f, Ebony) }, 4);
        var scroll = neckFrom + a * (neckLen + length * 0.06f) + u * (d * 0.2f);
        m.Sphere(bone, scroll, (int)MathF.Max(6, length * 0.035f), varnish + 2);
        // the bridge: a thin pale slab across the top
        var bridge = tail + a * (bodyLen * 0.38f) + u * (d * 1.05f);
        m.Stick(bone, bridge - x * (w * 0.32f), bridge + x * (w * 0.32f), MathF.Max(3, length * 0.008f), Ivory, a);
        // the tailpiece: black, from the end to the bridge
        m.Stick(bone, tail + a * (bodyLen * 0.05f) + u * (d * 1.0f), bridge - a * (bodyLen * 0.04f), MathF.Max(4, w * 0.12f), Ebony, u);
        var bowed = tail + a * (bodyLen * 0.5f) + u * (d * 1.2f);
        var neck = neckFrom + a * (neckLen * 0.7f) - u * (d * 0.3f);
        return (bowed, neck, u);
    }

    // A bow: from the frog (by the hand) to the tip, its stick a little off the hair; `dir` from the frog to the tip, `side` the stick's way
    internal static void Bow(Maker m, int bone, Vector3 frog, Vector3 dir, Vector3 side, float length)
    {
        dir = Vector3.Normalize(dir);
        var tip = frog + dir * length;
        var lift = MathF.Max(6, length * 0.025f);
        m.Stick(bone, frog + side * lift, tip + side * (lift * 0.5f), MathF.Max(3, length * 0.006f), 18, side);
        // (the hair: pale, a flat ribbon from the frog to the tip)
        var across = Vector3.Normalize(Vector3.Cross(dir, side));
        var r = MathF.Max(3, length * 0.006f);
        var ids = m.Add(bone, new[] { frog - across * r, frog + across * r, tip + across * r, tip - across * r });
        m.Face(ids, Ivory + 3, -side, bone);
        m.Face(new[] { ids[3], ids[2], ids[1], ids[0] }, Ivory + 3, side, bone);
        // the frog: a small black block at the hand
        m.Loft(bone, frog - dir * 10, dir, across, side, new[] { (0f, r * 2.2f, lift, Ebony), (length * 0.06f, r * 2.2f, lift, Ebony) }, 4);
    }

    // A flute: silver, from the lip plate's end (at the mouth) to its foot; its keys a row of small spheres
    internal static void Flute(Maker m, int bone, Vector3 head, Vector3 dir, Vector3 up, float length)
    {
        var (a, u, x) = Axes(dir, up);
        var r = MathF.Max(8, length * 0.017f);
        m.Loft(bone, head - a * 20, a, x, u, new[] { (0f, r, r, Silver), (length * 0.3f, r, r, Silver), (length, r * 0.95f, r * 0.95f, Silver) }, 6);
        for (var k = 0; k < 5; k++) m.Sphere(bone, head + a * (length * (0.4f + 0.11f * k)) + u * r, (int)MathF.Max(4, r * 0.6f), Silver + 4);
    }

    // A clarinet: black, from the mouthpiece (at the mouth) down to its flared bell; silver rings and keys
    internal static void Clarinet(Maker m, int bone, Vector3 mouth, Vector3 dir, Vector3 up, float length)
    {
        var (a, u, x) = Axes(dir, up);
        var r = MathF.Max(9, length * 0.02f);
        m.Loft(bone, mouth, a, x, u, new[]
        {
            (0f, r * 0.5f, r * 0.5f, Ebony), (length * 0.08f, r, r, Ebony), (length * 0.12f, r * 1.2f, r * 1.2f, Silver), (length * 0.16f, r, r, Ebony),
            (length * 0.82f, r * 1.05f, r * 1.05f, Ebony), (length * 0.92f, r * 1.5f, r * 1.5f, Ebony), (length, r * 2.6f, r * 2.6f, Ebony),
        }, 6, capEnd: true);
        for (var k = 0; k < 4; k++) m.Sphere(bone, mouth + a * (length * (0.3f + 0.13f * k)) + u * r, (int)MathF.Max(4, r * 0.5f), Silver + 4);
    }

    // A baton: a slim white stick from a cork grip (in the hand)
    internal static void Baton(Maker m, int bone, Vector3 grip, Vector3 dir, float length)
    {
        dir = Vector3.Normalize(dir);
        var side = Vector3.Normalize(Vector3.Cross(dir, Vector3.UnitX));
        if (float.IsNaN(side.X)) side = Vector3.UnitY;
        var across = Vector3.Normalize(Vector3.Cross(side, dir));
        m.Loft(bone, grip - dir * 30, dir, across, side, new[] { (0f, 9f, 9f, Ivory), (40f, 11f, 11f, Ivory), (60f, 5f, 5f, ShirtWhite), (length, 2f, 2f, ShirtWhite) }, 5);
    }

    // A champagne glass: a flute's bowl on its stem and foot, the wine pale gold in it
    internal static void Glass(Maker m, int bone, Vector3 foot, Vector3 up, float height)
    {
        var (a, u, x) = Axes(up, Math.Abs(up.Z) < 0.9f ? Vector3.UnitZ : Vector3.UnitX);
        m.Loft(bone, foot, a, x, u, new[]
        {
            (0f, height * 0.22f, height * 0.22f, Silver + 2), (height * 0.04f, height * 0.06f, height * 0.06f, Silver + 2), (height * 0.42f, height * 0.04f, height * 0.04f, Silver + 2),
            (height * 0.5f, height * 0.12f, height * 0.12f, Gold + 4), (height, height * 0.17f, height * 0.17f, Gold + 4),
        }, 6);
    }

    // A round silver tray, level, a little rim; four glasses on it
    internal static void Tray(Maker m, int bone, Vector3 middle, float radius, float glass)
    {
        var x = Vector3.UnitX; var z = Vector3.UnitZ;
        m.Loft(bone, middle - Vector3.UnitY * 6, Vector3.UnitY, x, z, new[] { (0f, radius * 0.92f, radius * 0.92f, Silver), (8f, radius, radius, Silver), (14f, radius, radius, Silver + 1) }, 10);
        foreach (var (dx, dz) in new[] { (0.45f, 0.2f), (-0.4f, 0.35f), (0.1f, -0.5f), (-0.35f, -0.35f) })
            Glass(m, bone, middle + new Vector3(dx * radius, 8, dz * radius), Vector3.UnitY, glass);
    }

    // An open lady's fan: pleats spread from its rivet (in the hand) through `dir`, `spread` degrees across, facing `facing`
    internal static void Fan(Maker m, int bone, Vector3 rivet, Vector3 dir, Vector3 facing, float length, int colour)
    {
        var (a, f, x) = Axes(dir, facing);
        const int Pleats = 8;
        const float Spread = 120;
        var inner = new List<int>(); var outer = new List<int>();
        var pIn = new List<Vector3>(); var pOut = new List<Vector3>();
        for (var k = 0; k <= Pleats; k++)
        {
            var ang = (-Spread / 2 + Spread * k / Pleats) * MathF.PI / 180;
            var ray = a * MathF.Cos(ang) + x * MathF.Sin(ang);
            // (a pleat's ridge a little forward, its valley back: lit, they read as folds)
            var off = f * (k % 2 == 0 ? 6 : -6);
            pIn.Add(rivet + ray * (length * 0.35f) + off * 0.4f); pOut.Add(rivet + ray * length + off);
        }
        inner.AddRange(m.Add(bone, pIn)); outer.AddRange(m.Add(bone, pOut));
        for (var k = 0; k < Pleats; k++)
        {
            var q = new[] { inner[k], inner[k + 1], outer[k + 1], outer[k] };
            var n = Vector3.Cross(pOut[k] - pIn[k], pIn[k + 1] - pIn[k]);
            if (Vector3.Dot(n, f) < 0) n = -n;
            m.Face(q, colour, n, bone);
            m.Face(q.Reverse().ToArray(), colour, -n, bone);
        }
        // its sticks: dark, from the rivet to the paper
        m.Stick(bone, rivet, rivet + a * (length * 0.36f), 5, Walnut, f);
    }

    // The master of ceremonies' staff: tall, black, a gilt knob on top and a gilt ferrule
    internal static void Staff(Maker m, int bone, Vector3 foot, Vector3 up, float height)
    {
        var (a, u, x) = Axes(up, Vector3.UnitZ);
        m.Loft(bone, foot, a, x, u, new[] { (0f, 9f, 9f, Gold), (40f, 11f, 11f, Gold), (50f, 12f, 12f, Ebony), (height - 30, 13f, 13f, Ebony), (height - 20, 15f, 15f, Gold) }, 6);
        m.Sphere(bone, foot + a * (height + 14), 30, Gold + 3);
    }

    // ---- a French horn, as its player on the gallery holds it: brass tubing wound in a coil before the chest; the silver mouthpiece at
    // the lips and the leadpipe down from it into the valves -- three rotary valves inside the coil on one side, their levers for that
    // side's hand's fingers -- and the tubing out of the coil's side widening into the bell, flared, out to the other side, the other hand
    // in it. (A horn's bell is to its player's right; on the gallery a music stand stands there, so these are held the other way round,
    // the bell to the left.) Where it goes (posed): the mouthpiece's rim at the lips; the coil's middle, the way out of its front face and
    // its radius; the side the bell goes out to; the bell's mouth's middle; where round the coil the bell's tubing leaves it (degrees:
    // 0 its top, 90 the bell's side -- 150 for a bell held down by the hip, less for one raised: "bells up")
    internal sealed record HornPlan(Vector3 Lips, Vector3 Centre, Vector3 Facing, Vector3 BellSide, float Radius, Vector3 BellMouth, float Exit = 150)
    {
        public Vector3 N => Vector3.Normalize(Facing);
        public Vector3 Up { get { var u = Vector3.UnitY - N * N.Y; return u.LengthSquared() < 1e-4f ? Vector3.UnitZ : Vector3.Normalize(u); } }
        // (across the coil, towards the bell's side; the valves are on the other)
        public Vector3 R { get { var r = Vector3.Cross(Up, N); return Vector3.Dot(r, BellSide) < 0 ? -r : r; } }
        public float Tube => MathF.Max(7, Radius * 0.12f);
        // (a place round the coil: 0 degrees its top, 90 the bell's side; `outward` along its facing)
        public Vector3 Round(float deg, float rad, float outward = 0)
        {
            var a = deg * MathF.PI / 180;
            return Centre + (Up * MathF.Cos(a) + R * MathF.Sin(a)) * rad + N * outward;
        }
        public Vector3[] Valves => new[] { 0.32f, 0.06f, -0.2f }.Select(h => Centre - R * (Radius * 0.48f) + Up * (Radius * h) + N * (Tube * 0.3f)).ToArray();
        public Vector3 LeverTip(Vector3 valve) => valve - R * (Radius * 0.4f) + Up * (Radius * 0.12f) + N * (Tube * 1.9f);
        // (where the fingers go: on the levers' tips)
        public Vector3 Levers => Valves.Select(LeverTip).Aggregate(Vector3.Zero, (a, b) => a + b) / 3 + N * Tube;
        public Vector3 BellAxis => Vector3.Normalize(BellMouth - Round(Exit, Radius * 0.9f));
        public float BellRadius => Radius * 0.92f;
        public Vector3 FlareFrom => BellMouth - BellAxis * (Radius * 0.74f);
        // (where the other hand goes: in the bell's throat, against its lower side)
        public Vector3 InBell
        {
            get
            {
                var down = Vector3.UnitY - BellAxis * BellAxis.Y;
                down = down.LengthSquared() < 1e-4f ? Vector3.Zero : -Vector3.Normalize(down);
                return FlareFrom + BellAxis * (Radius * 0.5f) + down * (BellRadius * 0.25f);
            }
        }
    }

    internal static void FrenchHorn(Maker m, int bone, HornPlan h)
    {
        var n = h.N; var up = h.Up; var aside = -h.R;   // (towards the valves' side)
        var radius = h.Radius;
        var tube = h.Tube;

        // the coil: two wraps of tubing side by side, the inner one a little smaller and in front
        foreach (var (rad, off) in new[] { (radius, -tube * 1.05f), (radius * 0.84f, tube * 1.05f) })
            Pipe(m, bone, Enumerable.Range(0, 16).Select(j => h.Round(j * 22.5f, rad, off)).ToList(), Enumerable.Repeat(tube, 16).ToList(), Brass, 5, closed: true, start: n);

        // the valves: three rotary casings in a column inside the coil on the valves' side, their axes through the coil, their caps lighter;
        // a lever from each, out to that side and a little up, for the fingers
        var valves = h.Valves;
        foreach (var v in valves)
        {
            m.Loft(bone, v - n * (tube * 1.6f), n, up, aside, new[] { (0f, tube * 1.3f, tube * 1.3f, Brass), (tube * 2.6f, tube * 1.3f, tube * 1.3f, Brass), (tube * 3.1f, tube * 1.05f, tube * 1.05f, Gold) }, 6);
            m.Stick(bone, v + n * (tube * 1.6f), h.LeverTip(v), MathF.Max(2.5f, tube * 0.3f), Gold, up);
        }
        // (the valves joined to the coil: from the lowest down into the coil's side, from the top one out into the inner wrap)
        Pipe(m, bone, Bend(valves[2] - up * (tube * 1.3f), valves[2] - up * (radius * 0.3f), h.Round(-120, radius, -tube * 1.05f), 4), Enumerable.Repeat(tube * 0.9f, 4).ToList(), Brass, 5);
        Pipe(m, bone, Bend(valves[0] + aside * (tube * 1.2f), valves[0] + aside * (radius * 0.3f) + up * (radius * 0.2f), h.Round(-40, radius * 0.84f, tube * 1.05f), 4), Enumerable.Repeat(tube * 0.9f, 4).ToList(), Brass, 5);

        // the mouthpiece at the lips, its cup and stem, and the leadpipe from it down into the top valve, bowing out to the valves' side
        var into = valves[0] + up * (tube * 1.4f);
        var dir = Vector3.Normalize(into - h.Lips);
        var mouthLen = radius * 0.42f;
        var (ma, mu, mx) = Axes(dir, up);
        m.Loft(bone, h.Lips, ma, mx, mu, new[] { (0f, tube * 0.95f, tube * 0.95f, Silver), (mouthLen * 0.25f, tube * 0.7f, tube * 0.7f, Silver), (mouthLen * 0.55f, tube * 0.4f, tube * 0.4f, Silver), (mouthLen, tube * 0.5f, tube * 0.5f, Silver) }, 6);
        var lead = Bend(h.Lips + dir * (mouthLen * 0.9f), Vector3.Lerp(h.Lips, into, 0.55f) + aside * (radius * 0.22f) + n * (tube * 1.5f), into, 6);
        Pipe(m, bone, lead, Enumerable.Range(0, 6).Select(i => tube * (0.55f + 0.35f * i / 5f)).ToList(), Brass, 5);

        // the bell: the tubing out of the coil a little past where it leaves, widening as it bends out round the coil towards the bell's
        // mouth, then flaring
        var throatFrom = h.Round(h.Exit + 15, radius, -tube * 1.05f);
        var flareFrom = h.FlareFrom;
        var outward = throatFrom - h.Centre; outward = Vector3.Normalize(outward - n * Vector3.Dot(outward, n));
        var throat = Bend(throatFrom, Vector3.Lerp(throatFrom, flareFrom, 0.5f) + outward * (radius * 0.25f), flareFrom, 5);
        Pipe(m, bone, throat, Enumerable.Range(0, 5).Select(i => tube * (1f + 0.6f * i / 4f)).ToList(), Brass, 6);
        var bell = h.BellRadius;
        var flare = new (float T, float R)[] { (0, tube * 1.6f), (radius * 0.3f, tube * 2.3f), (radius * 0.52f, bell * 0.42f), (radius * 0.66f, bell * 0.7f), (radius * 0.74f, bell) };
        Flare(m, bone, flareFrom, h.BellAxis, up, flare, Brass, BrassShade, 10);
    }

    // A low walnut riser under a player's feet, for a short one to be seen over a balustrade: a box from `low` to `high` (posed corners;
    // its top at high's y), its top's edges bevelled -- its sides and top lit as they face. (No bottom: it stands on the floor)
    internal static void Riser(Maker m, int bone, Vector3 low, Vector3 high, float bevel)
    {
        Vector3[] Ring(float y, float inset) => new[]
        {
            new Vector3(low.X + inset, y, low.Z + inset), new Vector3(high.X - inset, y, low.Z + inset),
            new Vector3(high.X - inset, y, high.Z - inset), new Vector3(low.X + inset, y, high.Z - inset),
        };
        var foot = m.Add(bone, Ring(low.Y, 0));
        var edge = m.Add(bone, Ring(high.Y - bevel, 0));
        var top = m.Add(bone, Ring(high.Y, bevel));
        // (round from the north side's: -z, +x, +z, -x)
        var sides = new[] { -Vector3.UnitZ, Vector3.UnitX, Vector3.UnitZ, -Vector3.UnitX };
        for (var j = 0; j < 4; j++)
        {
            var j2 = (j + 1) % 4;
            m.Face(new[] { foot[j], foot[j2], edge[j2], edge[j] }, RiserWood, sides[j], bone);
            m.Face(new[] { edge[j], edge[j2], top[j2], top[j] }, RiserWood, sides[j] + Vector3.UnitY, bone);
        }
        m.Face(top, RiserWood, Vector3.UnitY, bone);
    }

    // A quadratic bend from a through b (its control point) to c: `count` points along it
    private static List<Vector3> Bend(Vector3 a, Vector3 b, Vector3 c, int count) =>
        Enumerable.Range(0, count).Select(i => { var t = i / (float)(count - 1); return (1 - t) * (1 - t) * a + 2 * (1 - t) * t * b + t * t * c; }).ToList();

    // A tube along a path (posed points), `round` round, each ring square to the path there (its radius `radii`'s), each ring's first point
    // carried on from the last's so that the tube doesn't twist; `closed`: the last ring joined to the first (a coil); `start` the first
    // ring's first point's way out
    private static void Pipe(Maker m, int bone, List<Vector3> path, List<float> radii, int colour, int round, bool closed = false, Vector3? start = null)
    {
        var count = path.Count;
        var rings = new List<(int[] Ids, Vector3[] P, Vector3 C)>();
        var u = Vector3.Zero;
        for (var i = 0; i < count; i++)
        {
            var along = closed ? path[(i + 1) % count] - path[(i + count - 1) % count]
                : i == 0 ? path[1] - path[0] : i == count - 1 ? path[i] - path[i - 1] : path[i + 1] - path[i - 1];
            along = Vector3.Normalize(along);
            var want = i == 0 ? start ?? (MathF.Abs(along.Y) < 0.9f ? Vector3.UnitY : Vector3.UnitX) : u;
            u = want - along * Vector3.Dot(want, along);
            u = u.LengthSquared() < 1e-6f ? Vector3.Normalize(Vector3.Cross(along, Vector3.UnitX)) : Vector3.Normalize(u);
            var v = Vector3.Cross(along, u);
            var c = path[i];
            var rad = radii[i];
            var pts = Enumerable.Range(0, round).Select(j => c + (u * MathF.Cos(j * MathF.Tau / round) + v * MathF.Sin(j * MathF.Tau / round)) * rad).ToArray();
            rings.Add((m.Add(bone, pts), pts, c));
        }
        for (var i = 0; i + 1 < count; i++) m.Tube(bone, rings[i].Ids, rings[i].P, rings[i + 1].Ids, rings[i + 1].P, rings[i].C, rings[i + 1].C, colour);
        if (closed) m.Tube(bone, rings[^1].Ids, rings[^1].P, rings[0].Ids, rings[0].P, rings[^1].C, rings[0].C, colour);
        else
        {
            // (an open end capped: a pipe's end into something else, or seen)
            m.Cap(bone, rings[0].Ids, colour, path[0] - path[1]);
            m.Cap(bone, rings[^1].Ids, colour, path[^1] - path[^2]);
        }
    }

    // A bell's flare along `axis` from `from`: its sections (how far along, its radius) a ring each, the outside lit as a trumpet's is --
    // facing out and back along the flare's slope -- the inside, a little within, darker and facing in and forward, the rim between them
    private static void Flare(Maker m, int bone, Vector3 from, Vector3 axis, Vector3 up, (float T, float R)[] sections, int outside, int inside, int round)
    {
        axis = Vector3.Normalize(axis);
        var u = up - axis * Vector3.Dot(up, axis);
        u = Vector3.Normalize(u);
        var v = Vector3.Cross(axis, u);
        Vector3 At(float t, float rad, int j) => from + axis * t + (u * MathF.Cos(j * MathF.Tau / round) + v * MathF.Sin(j * MathF.Tau / round)) * rad;
        var thick = MathF.Max(2.5f, sections[0].R * 0.25f);
        var outer = sections.Select(s => m.Add(bone, Enumerable.Range(0, round).Select(j => At(s.T, s.R, j)))).ToList();
        // (the inside from the flare's second section on: in its throat it can't be seen)
        var inner = sections.Skip(1).Select(s => m.Add(bone, Enumerable.Range(0, round).Select(j => At(s.T - thick * 0.5f, MathF.Max(1, s.R - thick), j)))).ToList();
        for (var i = 0; i + 1 < sections.Length; i++)
        {
            var dt = sections[i + 1].T - sections[i].T;
            var dr = sections[i + 1].R - sections[i].R;
            for (var j = 0; j < round; j++)
            {
                var j2 = (j + 1) % round;
                var a = (j + 0.5f) * MathF.Tau / round;
                var radial = u * MathF.Cos(a) + v * MathF.Sin(a);
                var slope = Vector3.Normalize(radial * dt - axis * dr);
                m.Face(new[] { outer[i][j], outer[i][j2], outer[i + 1][j2], outer[i + 1][j] }, outside, slope, bone);
                if (i >= 1) m.Face(new[] { inner[i - 1][j2], inner[i - 1][j], inner[i][j], inner[i][j2] }, inside, -slope, bone);
            }
        }
        // (the rim: from the outside's last ring round to the inside's, facing forward out of the bell)
        for (var j = 0; j < round; j++)
        {
            var j2 = (j + 1) % round;
            var a = (j + 0.5f) * MathF.Tau / round;
            var radial = u * MathF.Cos(a) + v * MathF.Sin(a);
            m.Face(new[] { outer[^1][j], outer[^1][j2], inner[^1][j2], inner[^1][j] }, outside, axis + radial * 0.3f, bone);
        }
    }
}

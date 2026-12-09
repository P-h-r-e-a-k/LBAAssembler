using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Ballroom;

// The ballroom's modelling kit (after HotelKit and the Stella club's ClubKit, the same rules: a hard face with corners of its own, a round
// thing sharing its points, a bevel on every edge the camera sees, lit finishes low on their ramps and lit strongly):
//   - the finishes: gilding (the olive-golds), walnut, crimson velvet, ivory paint, white linen, silver, crystal, black lacquer, the palms'
//     greens; the glows drawn as they are (the candles' flames, the night sky and its stars, the mirrors' glass);
//   - Sweep: a moulding's profile swept along a path -- round an arched window, up a fluted shaft, round a pedestal's three faces --
//     smooth along a curve, mitred at a corner;
//   - Tube: a tube bent along a path (a candle arm, a cabriole leg, a cord, a frond's rib);
//   - candles and flames, crystal drops, tassels, cabriole legs, swagged valances and their tails;
//   - Finish: a body culled for the one way the interiors' camera sees it (it never turns: from the south-east, above), so its hidden
//     faces' points go to the parts it shows.
internal static partial class BallroomProps
{
    private static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;

    // ---- the finishes (each base low enough on its ramp that the light's nine steps keep it there: colour % 16 + light * 9 <= 15)
    private static readonly Finish Gilt = new(6 * 16 + 4, 1f), GiltDeep = new(6 * 16 + 2, 1f), GiltPale = new(6 * 16 + 6, 1f),
        Walnut = new(1 * 16 + 3, 1f), WalnutDeep = new(1 * 16 + 1, 1f), Cherry = new(5 * 16 + 3, 1f),
        Velvet = new(4 * 16 + 2, 0.85f), VelvetDeep = new(4 * 16 + 1, 0.85f), Damask = new(4 * 16 + 3, 0.9f),
        Ivory = new(2 * 16 + 6, 1f), IvoryShade = new(2 * 16 + 4, 1f), Linen = new(3 * 16 + 9, 0.66f), LinenShade = new(3 * 16 + 7, 0.8f),
        Silver = new(3 * 16 + 4, 1f), Crystal = new(11 * 16 + 6, 1f), Wax = new(2 * 16 + 10, 0.55f),
        Lacquer = new(3 * 16 + 0, 0.75f), LacquerUnder = new(3 * 16 + 1, 0.7f), CreamMarble = new(2 * 16 + 5, 1f), PaleMarble = new(14 * 16 + 5, 1f);
    // (drawn as they are: the flames, a sparkle on the crystal, the gold's glints, the sky's blues and its stars)
    private const int FlameYellow = 15 * 16 + 4, FlameAmber = 15 * 16 + 3, FlameWhite = 15 * 16 + 12, Sparkle = 3 * 16 + 15, Glint = 6 * 16 + 13,
        SkyDeep = 12 * 16 + 1, SkyMid = 12 * 16 + 2, SkyLow = 12 * 16 + 3, SkyGlow = 12 * 16 + 4, Star = 15 * 16 + 13, StarGold = 6 * 16 + 14, Moon = 2 * 16 + 14;

    private static CarMesh Mesh(string name) => new(name, new[] { -1 }) { Limit = 1100 };

    // ---- the way to the interiors' camera, in a body's own axes as it is placed: at beta 0 (the room's axes), turned a quarter east
    // (beta 1024: the west wall's pieces, their front east), west (3072) or north (2048). (The camera's view: x - z across the screen,
    // x + z - 0.8 y down it -- PRLIISO.CPP; the way with neither is (1, 0.8, 1), towards it.)
    private static Vector3 CameraWay(int beta)
    {
        var a = beta * MathF.Tau / 4096;
        // (a body turned by beta: its own x goes to (cos, 0, -sin), its own z to (sin, 0, cos) in the room's axes)
        var room = new Vector3(1, 0.8f, 1);
        return new Vector3(room.X * MathF.Cos(a) - room.Z * MathF.Sin(a), room.Y, room.X * MathF.Sin(a) + room.Z * MathF.Cos(a));
    }

    // The body made: the faces the camera never sees (as placed at `beta`) and their points left out, the rest kept
    private static Body Done(CarMesh m, byte[] header, int beta = 0)
    {
        var way = Vector3.Normalize(CameraWay(beta));
        m.CullUnseen(n => n.LengthSquared() < 1e-9f || Vector3.Dot(Vector3.Normalize(n), way) > -0.04f);
        return m.ToBody(header);
    }

    // A place turned by beta about the origin (as an actor turned by beta turns its body: its z to (sin, 0, cos))
    private static Vector3 Turn(Vector3 v, int beta)
    {
        var a = beta * MathF.Tau / 4096;
        float c = MathF.Cos(a), s = MathF.Sin(a);
        return new Vector3(v.X * c + v.Z * s, v.Y, -v.X * s + v.Z * c);
    }
    // The points made by `build` turned by beta and moved to `at` (a chair turned to its musician, a leaf round its stem)
    private static void Placed(CarMesh m, Vector3 at, int beta, Action build)
    {
        var from = m.Count;
        build();
        m.MoveFrom(from, v => at + Turn(v, beta));
    }

    // ---- Sweep: a moulding. `profile` -- (O, H): O out from the path in its plane, H along `normal` -- walked with the solid on its
    // left (each band then faces to the walk's right), swept along `path` (points in a plane facing `normal`; out is the path's way
    // crossed with `normal`: round an opening anticlockwise as seen from `normal`'s side, out is away from the opening). Its rings are shared
    // along the path (lit smoothly round a curve) except where the path turns more than `sharp` degrees: a mitred corner, each side its own
    // points. An entry given twice makes a sharp edge across. Each band in the finish `finish` gives it (by its index in the profile).
    private static void Sweep(CarMesh m, Vector3[] path, Vector3 normal, (float O, float H)[] profile, Func<int, Finish> finish, bool closed = false, float sharp = 35)
    {
        var n = path.Length;
        var segments = closed ? n : n - 1;
        Vector3 Way(int s) => Vector3.Normalize(path[(s + 1) % n] - path[s]);
        Vector3 Out(int s) => Vector3.Normalize(Vector3.Cross(Way(s), normal));
        var into = new int[n][];
        var from = new int[n][];
        var cos = MathF.Cos(sharp * MathF.PI / 180);
        for (var i = 0; i < n; i++)
        {
            int a = closed ? (i - 1 + n) % n : i - 1, b = closed ? i : (i < n - 1 ? i : -1);
            Vector3 mitre;
            var corner = false;
            if (a >= 0 && b >= 0)
            {
                Vector3 oa = Out(a), ob = Out(b);
                mitre = (oa + ob) / MathF.Max(0.15f, 1 + Vector3.Dot(oa, ob));
                corner = Vector3.Dot(Way(a), Way(b)) < cos;
            }
            else mitre = Out(a >= 0 ? a : b);
            var at = path[i];
            int[] Ring() => profile.Select((p, k) => { m.Light = finish(Math.Min(k, profile.Length - 2)).Light; return m.P(0, at + mitre * p.O + normal * p.H); }).ToArray();
            into[i] = Ring();
            from[i] = corner ? Ring() : into[i];
        }
        for (var s = 0; s < segments; s++)
        {
            int[] ra = from[s], rb = into[(s + 1) % n];
            var o = Out(s);
            for (var k = 0; k + 1 < profile.Length; k++)
            {
                float dO = profile[k + 1].O - profile[k].O, dH = profile[k + 1].H - profile[k].H;
                if (dO == 0 && dH == 0) continue;
                var face = Vector3.Normalize(o * dH - normal * dO);
                var hs = new[] { ra[k], rb[k], rb[k + 1], ra[k + 1] };
                var mid = hs.Aggregate(Vector3.Zero, (t, h) => t + m.At(h)) / 4;
                m.In(hs, finish(k).Colour, mid + face * 1000);
            }
        }
    }
    private static void Sweep(CarMesh m, Vector3[] path, Vector3 normal, (float O, float H)[] profile, Finish f, bool closed = false, float sharp = 35)
        => Sweep(m, path, normal, profile, _ => f, closed, sharp);

    // The end of an open Sweep at `at` (its out `outward`): its section closed into a face, fanned from its middle, facing `facing`
    private static void SweepEnd(CarMesh m, Vector3 at, Vector3 outward, Vector3 normal, Vector3 facing, (float O, float H)[] profile, Finish f)
    {
        var pts = profile.Distinct().Select(p => at + outward * p.O + normal * p.H).ToArray();
        var c = pts.Aggregate(Vector3.Zero, (s, v) => s + v) / pts.Length;
        m.Light = f.Light;
        var hub = m.P(0, c);
        var hs = pts.Select(v => m.P(0, v)).ToArray();
        for (var k = 0; k < hs.Length; k++) m.In(new[] { hub, hs[k], hs[(k + 1) % hs.Length] }, f.Colour, c + facing * 1000);
    }

    // A straight moulding along a wall (its face z `z`) from x0 to x1 at height y: `profile` (O up the wall from y, H out of it), its ends
    // closed. Walk the profile from its top on the wall out over its face and down back to the wall (the solid, the wall, on the left).
    private static void Rail(CarMesh m, float x0, float x1, float y, float z, (float O, float H)[] profile, Func<int, Finish> finish)
    {
        // (the path runs -x so out -- the way crossed with z -- is up: O up the wall)
        var path = new[] { new Vector3(x1, y, z), new Vector3(x0, y, z) };
        Sweep(m, path, Z, profile, finish);
        SweepEnd(m, path[0], Y, Z, X, profile, finish(0));
        SweepEnd(m, path[1], Y, Z, -X, profile, finish(0));
    }
    private static void Rail(CarMesh m, float x0, float x1, float y, float z, (float O, float H)[] profile, Finish f) => Rail(m, x0, x1, y, z, profile, _ => f);

    // ---- Tube: a tube bent along `path`, rings of `n` round it of radius r(i) at each point, shared along it (lit smoothly round and along,
    // its frame carried along so it doesn't twist); its ends domed shut on a point a little beyond, unless left open
    private static void Tube(CarMesh m, Vector3[] path, Func<int, float> r, int n, Finish f, bool closeA = true, bool closeB = true, float phase = 0.5f)
    {
        m.Light = f.Light;
        var rings = new int[path.Length][];
        var u = Vector3.Zero;
        for (var i = 0; i < path.Length; i++)
        {
            var t = Vector3.Normalize(path[Math.Min(i + 1, path.Length - 1)] - path[Math.Max(i - 1, 0)]);
            if (i == 0) u = Vector3.Normalize(Vector3.Cross(t, MathF.Abs(t.Y) > 0.9f ? X : Y));
            else
            {
                var carried = u - t * Vector3.Dot(u, t);
                u = carried.LengthSquared() < 1e-6f ? Vector3.Normalize(Vector3.Cross(t, MathF.Abs(t.Y) > 0.9f ? X : Y)) : Vector3.Normalize(carried);
            }
            var v = Vector3.Cross(t, u);
            rings[i] = m.Loop(0, path[i], u * r(i), v * r(i), n, phase);
        }
        for (var i = 0; i + 1 < path.Length; i++) m.Skin(rings[i], rings[i + 1], _ => f.Colour, (path[i] + path[i + 1]) / 2);
        if (closeA)
        {
            var t = Vector3.Normalize(path[0] - path[1]);
            m.Cap(rings[0], m.P(0, path[0] + t * r(0) * 0.6f), f.Colour, path[0] - t * r(0));
        }
        if (closeB)
        {
            var last = path.Length - 1;
            var t = Vector3.Normalize(path[last] - path[last - 1]);
            m.Cap(rings[last], m.P(0, path[last] + t * r(last) * 0.6f), f.Colour, path[last] - t * r(last));
        }
    }
    private static void Tube(CarMesh m, Vector3[] path, float r, int n, Finish f, bool closeA = true, bool closeB = true) => Tube(m, path, _ => r, n, f, closeA, closeB);

    // A smooth curve through `pts` (Catmull-Rom), `per` steps between each two: a candle arm's S, a frond's arch
    private static Vector3[] Curve(Vector3[] pts, int per)
    {
        var list = new List<Vector3>();
        for (var i = 0; i + 1 < pts.Length; i++)
        {
            Vector3 p0 = pts[Math.Max(i - 1, 0)], p1 = pts[i], p2 = pts[i + 1], p3 = pts[Math.Min(i + 2, pts.Length - 1)];
            for (var k = 0; k < per; k++)
            {
                float t = (float)k / per, t2 = t * t, t3 = t2 * t;
                list.Add(0.5f * (2 * p1 + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (-p0 + 3 * p1 - 3 * p2 + p3) * t3));
            }
        }
        list.Add(pts[^1]);
        return list.ToArray();
    }

    // ---- the lights' and the trimmings' small things

    // A candle standing at `foot`: ivory wax, its top's rim softened; its flame on top
    private static void Candle(CarMesh m, Vector3 foot, float h, float r, int n = 6)
    {
        HotelKit.Turned(m, foot, new[] { (0f, 0f), (r, 0f), (r, h * 0.94f), (r * 0.7f, h), (0f, h) }, n, Wax);
        Flame(m, foot + Y * (h + 6), r * 2.6f, r * 0.75f);
    }

    // A flame at `at` (its foot): a tongue of four sides round, drawn as it glows -- amber round, yellow up its lit sides, a white heart's
    // tip
    private static void Flame(CarMesh m, Vector3 at, float h, float r)
    {
        var bottom = m.P(0, at);
        var tip = m.P(0, at + Y * h);
        var ring = Enumerable.Range(0, 4).Select(k => { var a = k * MathF.Tau / 4 + MathF.PI / 4; return m.P(0, at + new Vector3(MathF.Cos(a) * r, h * 0.3f, MathF.Sin(a) * r)); }).ToArray();
        var centre = at + Y * (h * 0.3f);
        for (var k = 0; k < 4; k++)
        {
            m.Out(new[] { ring[k], ring[(k + 1) % 4], tip }, k % 2 == 0 ? FlameYellow : FlameWhite, centre, unlit: true);
            m.Out(new[] { ring[(k + 1) % 4], ring[k], bottom }, FlameAmber, centre, unlit: true);
        }
    }

    // A crystal drop hanging from `top`: a long bipyramid of four facets round, cut to catch the light -- most facets lit crystal, now and
    // then one a sparkle drawn as it is
    private static void Drop(CarMesh m, Vector3 top, float len, float r, int seed = 0)
    {
        m.Light = Crystal.Light;
        var a = m.P(0, top);
        var b = m.P(0, top - Y * len);
        var ring = Enumerable.Range(0, 4).Select(k => { var t = (k + 0.5f) * MathF.Tau / 4 + seed * 0.7f; return m.P(0, top + new Vector3(MathF.Cos(t) * r, -len * 0.38f, MathF.Sin(t) * r)); }).ToArray();
        var c = top - Y * (len * 0.38f);
        for (var k = 0; k < 4; k++)
        {
            var sparkle = (k + seed) % 4 == 0;
            m.Out(new[] { ring[k], ring[(k + 1) % 4], a }, sparkle ? Sparkle : Crystal.Colour, c, unlit: sparkle);
            m.Out(new[] { ring[(k + 1) % 4], ring[k], b }, (k + seed) % 4 == 2 ? Sparkle : Crystal.Colour, c, unlit: (k + seed) % 4 == 2);
        }
    }

    // A faceted bead (a crystal's, a pearl's): six points, eight facets
    private static void Bead(CarMesh m, Vector3 c, float r, Finish f, bool sparkle = false)
    {
        m.Light = f.Light;
        var top = m.P(0, c + Y * r);
        var bottom = m.P(0, c - Y * r);
        var ring = Enumerable.Range(0, 4).Select(k => { var a = k * MathF.Tau / 4 + MathF.PI / 4; return m.P(0, c + new Vector3(MathF.Cos(a) * r, 0, MathF.Sin(a) * r)); }).ToArray();
        for (var k = 0; k < 4; k++)
        {
            m.Out(new[] { ring[k], ring[(k + 1) % 4], top }, sparkle && k == 1 ? Sparkle : f.Colour, c, unlit: sparkle && k == 1);
            m.Out(new[] { ring[(k + 1) % 4], ring[k], bottom }, f.Colour, c);
        }
    }

    // A tassel hanging from `top`: a gilt knob, a waist, a skirt of fringe flaring to its foot (six round)
    private static void Tassel(CarMesh m, Vector3 top, float len, float r, Finish f, int n = 6)
        => HotelKit.Lathe(m, top, -Y, X, Z, new[]
        {
            (0f, 0f), (r * 0.4f, 0f), (r * 0.75f, len * 0.13f), (r * 0.4f, len * 0.28f), (r * 0.55f, len * 0.34f), (r, len * 0.9f), (r * 0.75f, len), (0f, len),
        }, n, _ => f);

    // A cabriole leg from `top` down `h` to the floor: its knee swelling out towards `out`, its ankle drawn in, its foot turned out in a
    // scroll on a pad -- a tube of `n` round, lit smoothly down its curves
    private static void Cabriole(CarMesh m, Vector3 top, Vector3 outward, float h, float r, Finish f, int n = 5)
    {
        var path = new[]
        {
            top, top + outward * r * 1.1f - Y * h * 0.2f, top + outward * r * 0.25f - Y * h * 0.58f, top - outward * r * 0.25f - Y * h * 0.84f,
            top + outward * r * 0.55f - Y * (h - r * 0.55f), top + outward * r * 1.1f - Y * (h - r * 0.3f),
        };
        float[] rs = { r * 0.95f, r * 1.15f, r * 0.7f, r * 0.55f, r * 0.75f, r * 0.55f };
        Tube(m, path, i => rs[i], n, f, closeA: false);
    }

    // A swagged valance from `from` to `to` (along a wall, its cloth bellying towards `front`): `swags` swags hanging `drop` in each one's
    // middle (a third less at the joins), bellied `belly` out there, a gold fringe along the hem; its points shared, lit as soft cloth is.
    // A gilt rosette over each join.
    private static void Swags(CarMesh m, Vector3 from, Vector3 to, float drop, int swags, float belly, Vector3 front, Finish cloth, Finish fringe, int perSwag = 4)
    {
        var cols = swags * perSwag + 1;
        float[] down = { 0, 0.4f, 0.75f, 1f };
        var rows = new int[down.Length + 1][];
        float Sag(float t) { var w = t * swags - MathF.Floor(t * swags); return MathF.Sin(MathF.PI * w); }
        for (var r = 0; r <= down.Length; r++)
        {
            m.Light = r < down.Length ? cloth.Light : fringe.Light;
            rows[r] = Enumerable.Range(0, cols).Select(j =>
            {
                var t = (float)j / (cols - 1);
                var s = Sag(j == cols - 1 ? 0.9999f : t);
                var f = r < down.Length ? down[r] : 1f;
                var d = f * drop * (0.62f + 0.38f * s) + (r == down.Length ? drop * 0.16f : 0);
                var o = r == 0 ? 0 : belly * s * MathF.Min(1, f * 1.5f);
                return m.P(0, from + (to - from) * t - Y * d + front * o);
            }).ToArray();
        }
        for (var r = 0; r < down.Length; r++)
            for (var j = 0; j + 1 < cols; j++)
            {
                var hs = new[] { rows[r][j], rows[r][j + 1], rows[r + 1][j + 1], rows[r + 1][j] };
                var mid = hs.Aggregate(Vector3.Zero, (s, h) => s + m.At(h)) / 4;
                m.In(hs, r == down.Length - 1 ? fringe.Colour : cloth.Colour, mid + front * 1000 + Y * (r == 0 ? 400 : 0));
            }
    }

    // A tail (a jabot) hanging at a valance's end: cloth in `pleats` folds from `outer` to `inner` along the top, cascading longest at the
    // outer edge (`drop`) and shortest at the inner, lined with gold at its hem
    private static void Tail(CarMesh m, Vector3 outer, Vector3 inner, float drop, int pleats, float depth, Vector3 front, Finish cloth)
        => HotelKit.Drape(m, outer, inner, drop, pleats, depth, front, cloth, new[] { 1f, 0.7f, 0.42f, 0.2f }, 0, 4);

    // A rosette (a gilt boss): a low dome of petals, its face `facing`
    private static void Rosette(CarMesh m, Vector3 c, Vector3 facing, float r, Finish f)
    {
        var u = Vector3.Normalize(Vector3.Cross(facing, MathF.Abs(facing.Y) > 0.9f ? X : Y));
        var v = Vector3.Cross(facing, u);
        HotelKit.Lathe(m, c, facing, u, v, new[] { (r, 0f), (r * 0.95f, r * 0.3f), (r * 0.6f, r * 0.45f), (r * 0.45f, r * 0.42f), (r * 0.3f, r * 0.62f), (0f, r * 0.7f) }, 8, _ => f);
    }
}

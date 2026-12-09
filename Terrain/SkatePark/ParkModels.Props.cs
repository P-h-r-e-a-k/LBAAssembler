using System.Numerics;
using LbaBodyStudio;
using LBAAssembler.Terrain.Snow;

namespace LBAAssembler.Terrain.SkatePark;

// The park's props (M4.4 -- the user, 2026-12-02: "let's make it resemble a real skatepark in look and feel"): floodlight towers round
// the street side and the Pit (their lamps aimed at what they light), benches facing the action, oil-drum bins, a line of cones, the
// mine's carts left about (one by the track's buffer stop), a speaker stack, a soda machine. Each a body, shared by its kind; placed on
// open floor clear of the skate lines (the models collide with nothing -- a prop in a line would be ridden through). In cells; each
// prop's way (`Face`: the cell it looks towards).
internal static partial class ParkModels
{
    private sealed record Prop(string Name, string Kind, double X, double Z, double FaceX, double FaceZ);
    private static readonly Prop[] Props =
    {
        // floodlight towers: the plaza's two north corners, the rail garden's two south ones, the Deck, the Pit's middle and its south-east,
        // between the Timber Line and the bowl
        new("a floodlight tower by the plaza's north-west corner", "tower", 26.5, 20.5, 41, 28),
        new("a floodlight tower by the plaza's north-east corner", "tower", 55.5, 20.5, 45, 30),
        new("a floodlight tower by the rail garden's south-west corner", "tower", 26.5, 56.5, 42, 47),
        new("a floodlight tower by the rail garden's south-east corner", "tower", 57.5, 56.5, 45, 47),
        new("a floodlight tower on the Deck", "tower", 67, 7.2, 80, 22),
        new("a floodlight tower over the Pit", "tower", 91.5, 40, 100, 31),
        new("a floodlight tower by the Pit's south-east corner", "tower", 121.5, 40, 106, 33),
        new("a floodlight tower between the Timber Line and the bowl", "tower", 93.5, 59, 104, 51),
        // benches, their backs to the lava or the rock
        new("a bench on the pit plaza", "bench", 78, 39.5, 78, 30),
        new("a bench on the pit plaza", "bench", 85, 39.5, 85, 30),
        new("a bench by the moat", "bench", 30, 35.2, 30, 28),
        new("a bench on the junction", "bench", 69.5, 39.5, 69.5, 30),
        new("a bench by the office", "bench", 17, 40.6, 17, 30),
        new("a bench by the bowl", "bench", 121.2, 50, 112, 50),
        // oil-drum bins
        new("an oil-drum bin", "drum red", 27.3, 34.2, 0, 0),
        new("an oil-drum bin", "drum blue", 55.3, 34.4, 0, 0),
        new("an oil-drum bin", "drum green", 73.2, 39.6, 0, 0),
        new("an oil-drum bin", "drum red", 89.8, 39.6, 0, 0),
        new("an oil-drum bin", "drum blue", 121.8, 46.5, 0, 0),
        new("an oil-drum bin", "drum green", 13.6, 56.4, 0, 0),
        new("an oil-drum bin", "drum red", 61, 57.3, 0, 0),
        // a line of cones down the junction's west side
        new("a traffic cone", "cone", 58, 25, 0, 0), new("a traffic cone", "cone", 58.4, 28, 0, 0),
        new("a traffic cone", "cone", 58, 31, 0, 0), new("a traffic cone", "cone", 58.4, 34, 0, 0),
        // the mine's carts: one by the track's buffer stop, two left on the floors with a dead bush in them
        new("a mine cart by the track's end", "cart", 11.4, 6.9, 30, 6.9),
        new("a mine cart full of earth", "cart planted", 60.5, 38.6, 70, 38.6),
        new("a mine cart full of earth", "cart planted", 89, 58.6, 80, 58.6),
        // the speaker stack on the junction's east edge, facing the Pit; the soda machine by the office
        new("a speaker stack", "speakers", 73.3, 34.5, 85, 34.5),
        new("a soda machine", "soda", 25.6, 41.2, 35, 41.2),
    };

    private static void ParkProps(Dictionary<Tex, (int X, int Y)> place, byte[] palette, ParkDesign design, List<Piece> pieces, List<string> log)
    {
        int C(int r, int g, int b) => SnowColour.Nearest(palette, r, g, b);
        var bodies = new Dictionary<string, Body>
        {
            ["tower"] = Tower(place, C(112, 114, 118), C(48, 48, 50), C(248, 240, 200)),
            ["bench"] = Bench(place, C(150, 108, 66)),
            ["drum red"] = Drum(place, C(150, 52, 32), C(96, 30, 20)),
            ["drum blue"] = Drum(place, C(84, 100, 116), C(48, 60, 72)),
            ["drum green"] = Drum(place, C(70, 104, 70), C(40, 64, 44)),
            ["cone"] = Cone(place, C(232, 112, 32), C(228, 226, 218), C(40, 38, 36)),
            ["cart"] = Cart(place, C(112, 72, 40), C(40, 38, 36), -1),
            ["cart planted"] = Cart(place, C(112, 72, 40), C(40, 38, 36), C(70, 54, 36)),
            ["speakers"] = Speakers(place, C),
            ["soda"] = Soda(place, C),
        };
        foreach (var p in Props)
        {
            var body = bodies[p.Kind];
            float wx = (float)(p.X * 512), wz = (float)(p.Z * 512);
            var y = (float)GroundAt(design, p.X, p.Z);
            var beta = p.FaceX == 0 && p.FaceZ == 0 ? (int)(p.X * 977 + p.Z * 331) & 4095
                : (int)MathF.Round(MathF.Atan2((float)(p.FaceX - p.X), (float)(p.FaceZ - p.Z)) * 4096 / MathF.Tau) & 4095;
            var west = p.X < 64;
            pieces.Add(Place(p.Name, body, wx - (west ? 0 : 64 * 512), y, wz, beta, west));
        }
        log.Add($"the park's props: {Props.Length} ({string.Join(", ", Props.GroupBy(p => p.Kind.Split(' ')[0]).Select(g => $"{g.Count()} {g.Key switch { "speakers" => "speaker stack", "soda" => "soda machine", var k => k }}{(g.Count() == 1 ? "" : g.Key == "bench" ? "es" : "s")}"))}), " +
                $"{bodies.Count} bodies ({string.Join(", ", bodies.Select(b => $"{b.Key} {b.Value.Vertices.Count}"))} points)");
    }

    // the ground's height at a place (cells): between the design's points, as the island draws it
    private static double GroundAt(ParkDesign d, double cx, double cz)
    {
        cx = Math.Clamp(cx, 0, ParkDesign.Width - 1e-3); cz = Math.Clamp(cz, 0, ParkDesign.Depth - 1e-3);
        int ix = (int)cx, iz = (int)cz;
        double fx = cx - ix, fz = cz - iz;
        return d.Heights[ix, iz] * (1 - fx) * (1 - fz) + d.Heights[ix + 1, iz] * fx * (1 - fz) + d.Heights[ix, iz + 1] * (1 - fx) * fz + d.Heights[ix + 1, iz + 1] * fx * fz;
    }

    // A block of plain colour, each face its own corners (crisp edges): from `lo` to `hi`, its bottom left open
    private static void Block(Mesh m, Vector3 lo, Vector3 hi, int colour, bool bottom = false)
    {
        Vector3 P(int x, int y, int z) => new(x == 0 ? lo.X : hi.X, y == 0 ? lo.Y : hi.Y, z == 0 ? lo.Z : hi.Z);
        foreach (var (n, corners) in new (Vector3, (int, int, int)[])[]
        {
            (Vector3.UnitY, new[] { (0, 1, 0), (1, 1, 0), (1, 1, 1), (0, 1, 1) }),
            (-Vector3.UnitZ, new[] { (0, 0, 0), (1, 0, 0), (1, 1, 0), (0, 1, 0) }),
            (Vector3.UnitZ, new[] { (0, 0, 1), (1, 0, 1), (1, 1, 1), (0, 1, 1) }),
            (-Vector3.UnitX, new[] { (0, 0, 0), (0, 0, 1), (0, 1, 1), (0, 1, 0) }),
            (Vector3.UnitX, new[] { (1, 0, 0), (1, 0, 1), (1, 1, 1), (1, 1, 0) }),
            (-Vector3.UnitY, new[] { (0, 0, 0), (1, 0, 0), (1, 0, 1), (0, 0, 1) }),
        })
        {
            if (n.Y < 0 && !bottom) continue;
            m.Plain(corners.Select(c => m.P(P(c.Item1, c.Item2, c.Item3))).ToArray(), colour, n);
        }
    }

    // A ring-to-ring frustum along y: radius r0 at y0 to r1 at y1, `sides` round (shared: smooth), its top closed
    private static void Frustum(Mesh m, Vector3 at, float y0, float r0, float y1, float r1, int sides, int colour, bool top = true)
    {
        var a = Enumerable.Range(0, sides).Select(k => m.P(at + new Vector3(r0 * MathF.Cos(MathF.Tau * k / sides), y0, r0 * MathF.Sin(MathF.Tau * k / sides)))).ToArray();
        var b = Enumerable.Range(0, sides).Select(k => m.P(at + new Vector3(r1 * MathF.Cos(MathF.Tau * k / sides), y1, r1 * MathF.Sin(MathF.Tau * k / sides)))).ToArray();
        for (var k = 0; k < sides; k++)
        {
            int k1 = (k + 1) % sides;
            var t = MathF.Tau * (k + 0.5f) / sides;
            m.Plain(new[] { a[k], a[k1], b[k1], b[k] }, colour, new Vector3(MathF.Cos(t), (r0 - r1) / Math.Max(1, y1 - y0), MathF.Sin(t)));
        }
        if (top && r1 > 0)
        {
            // (a fan of triangles round its middle: faces are three or four corners)
            var mid = m.P(at + new Vector3(0, y1, 0));
            for (var k = 0; k < sides; k++) m.Plain(new[] { b[(k + 1) % sides], b[k], mid }, colour, Vector3.UnitY);
        }
    }

    // A floodlight tower, facing +z: a steel mast on a base plate, a ladder's rails up its back, a crossbar at the top with three lamps
    // tilted down at the ground ahead -- dark housings, bright glass
    private const float TowerHigh = 4600;
    private static Body Tower(Dictionary<Tex, (int X, int Y)> place, int steel, int housing, int glass)
    {
        var m = new Mesh(place);
        Tube(m, Line(new Vector3(0, -60, 0), new Vector3(0, TowerHigh, 0)), 70, 8, steel);
        Frustum(m, Vector3.Zero, -20, 260, 40, 230, 8, steel);
        // (the ladder up its back)
        foreach (var side in new[] { -1f, 1f })
            Tube(m, Line(new Vector3(side * 110, 300, -110), new Vector3(side * 110, TowerHigh - 300, -110)), 14, 4, steel, caps: false);
        // the crossbar and the lamps on it
        Tube(m, new[] { new Vector3(-760, TowerHigh, 40), new Vector3(760, TowerHigh, 40) }, 34, 6, steel);
        foreach (var x in new[] { -560f, 0f, 560f })
        {
            // (a lamp: a box tilted 35 degrees down at the ground ahead, its glass the front face)
            var tilt = Matrix4x4.CreateRotationX(MathF.PI / 180 * 35);
            Vector3 L(float lx, float ly, float lz) => Vector3.Transform(new Vector3(lx, ly, lz), tilt) + new Vector3(x, TowerHigh - 60, 120);
            float w = 220, h = 160, d = 170;
            var c = new[] { L(-w, -h, -d), L(w, -h, -d), L(w, h, -d), L(-w, h, -d), L(-w, -h, d), L(w, -h, d), L(w, h, d), L(-w, h, d) };
            int[] Q(params int[] i) => i.Select(k => m.P(c[k])).ToArray();
            var front = Vector3.Transform(Vector3.UnitZ, tilt);
            var up = Vector3.Transform(Vector3.UnitY, tilt);
            m.Plain(Q(4, 5, 6, 7), glass, front);
            m.Plain(Q(0, 1, 2, 3), housing, -front);
            m.Plain(Q(3, 2, 6, 7), housing, up);
            m.Plain(Q(0, 1, 5, 4), housing, -up);
            m.Plain(Q(0, 3, 7, 4), housing, -Vector3.UnitX);
            m.Plain(Q(1, 2, 6, 5), housing, Vector3.UnitX);
        }
        return m.Body();
    }

    // A bench, facing +z: a plank seat and a plank back on two concrete legs
    private static Body Bench(Dictionary<Tex, (int X, int Y)> place, int wood)
    {
        var m = new Mesh(place);
        const float Half = 620;
        foreach (var x in new[] { -Half + 90, Half - 90 })
            BoxInto(m, new Vector3(x - 50, 0, -170), new Vector3(x + 50, 300, 150), Tex.Smooth);
        BoxInto(m, new Vector3(-Half, 300, -190), new Vector3(Half, 340, 170), Tex.Planks);
        BoxInto(m, new Vector3(-Half, 380, -210), new Vector3(Half, 560, -180), Tex.Planks);
        foreach (var x in new[] { -Half + 90, Half - 90 })
            Block(m, new Vector3(x - 20, 300, -215), new Vector3(x + 20, 560, -185), wood);
        return m.Body();
    }

    // a block textured with `tex` (u, v in world units on each face), each face its own corners
    private static void BoxInto(Mesh m, Vector3 lo, Vector3 hi, Tex tex)
    {
        var s = hi - lo;
        Vector3 P(int x, int y, int z) => new(x == 0 ? lo.X : hi.X, y == 0 ? lo.Y : hi.Y, z == 0 ? lo.Z : hi.Z);
        foreach (var (n, corners, w, h) in new (Vector3, (int, int, int)[], float, float)[]
        {
            (Vector3.UnitY, new[] { (0, 1, 0), (1, 1, 0), (1, 1, 1), (0, 1, 1) }, s.X, s.Z),
            (-Vector3.UnitZ, new[] { (0, 0, 0), (1, 0, 0), (1, 1, 0), (0, 1, 0) }, s.X, s.Y),
            (Vector3.UnitZ, new[] { (0, 0, 1), (1, 0, 1), (1, 1, 1), (0, 1, 1) }, s.X, s.Y),
            (-Vector3.UnitX, new[] { (0, 0, 0), (0, 0, 1), (0, 1, 1), (0, 1, 0) }, s.Z, s.Y),
            (Vector3.UnitX, new[] { (1, 0, 0), (1, 0, 1), (1, 1, 1), (1, 1, 0) }, s.Z, s.Y),
        })
            m.Textured(corners.Select(c => m.P(P(c.Item1, c.Item2, c.Item3))).ToArray(), new[] { (0f, 0f), (w, 0f), (w, h), (0f, h) }, tex, n);
    }

    // An oil drum used as a bin: a ribbed steel cylinder, a darker rim and a dark mouth
    private static Body Drum(Dictionary<Tex, (int X, int Y)> place, int paint, int rim)
    {
        var m = new Mesh(place);
        const float R = 200, H = 620;
        Frustum(m, Vector3.Zero, -20, R, H * 0.33f, R, 12, paint, top: false);
        Frustum(m, Vector3.Zero, H * 0.33f, R + 8, H * 0.37f, R + 8, 12, rim, top: false);
        Frustum(m, Vector3.Zero, H * 0.37f, R, H * 0.66f, R, 12, paint, top: false);
        Frustum(m, Vector3.Zero, H * 0.66f, R + 8, H * 0.70f, R + 8, 12, rim, top: false);
        Frustum(m, Vector3.Zero, H * 0.70f, R, H, R, 12, paint, top: false);
        Frustum(m, Vector3.Zero, H, R, H + 14, R - 18, 12, rim, top: false);
        Frustum(m, Vector3.Zero, H + 14, R - 18, H - 80, R - 30, 12, rim, top: true);
        return m.Body();
    }

    // A traffic cone: an orange cone with a white band, on a square foot
    private static Body Cone(Dictionary<Tex, (int X, int Y)> place, int orange, int white, int foot)
    {
        var m = new Mesh(place);
        Block(m, new Vector3(-170, 0, -170), new Vector3(170, 30, 170), foot);
        Frustum(m, Vector3.Zero, 30, 130, 200, 96, 10, orange, top: false);
        Frustum(m, Vector3.Zero, 200, 96, 280, 80, 10, white, top: false);
        Frustum(m, Vector3.Zero, 280, 80, 470, 22, 10, orange, top: true);
        return m.Body();
    }

    // A mine cart, facing +z along its rails: a tub wider at the top on a frame and four wheels; `earth` >= 0: full of earth with a dead
    // bush in it
    private static Body Cart(Dictionary<Tex, (int X, int Y)> place, int steel, int dark, int earth)
    {
        var m = new Mesh(place);
        // the wheels and the frame
        foreach (var x in new[] { -213f, 213f })
            foreach (var z in new[] { -300f, 300f })
                Tube(m, new[] { new Vector3(x - 30, 110, z), new Vector3(x + 30, 110, z) }, 110, 10, dark);
        Block(m, new Vector3(-260, 170, -460), new Vector3(260, 230, 460), dark);
        // the tub: four sloping sides, a floor, a rim
        float b = 300, t = 380, bl = 440, tl = 520, y0 = 230, y1 = 760;
        var c = new[] { new Vector3(-b, y0, -bl), new Vector3(b, y0, -bl), new Vector3(b, y0, bl), new Vector3(-b, y0, bl),
                        new Vector3(-t, y1, -tl), new Vector3(t, y1, -tl), new Vector3(t, y1, tl), new Vector3(-t, y1, tl) };
        int[] Q(params int[] i) => i.Select(k => m.P(c[k])).ToArray();
        m.Plain(Q(0, 1, 5, 4), steel, new Vector3(0, 0.2f, -1));
        m.Plain(Q(1, 2, 6, 5), steel, new Vector3(1, 0.15f, 0));
        m.Plain(Q(2, 3, 7, 6), steel, new Vector3(0, 0.2f, 1));
        m.Plain(Q(3, 0, 4, 7), steel, new Vector3(-1, 0.15f, 0));
        // (its inside, seen over the rim: the same sides facing in, and its floor -- or the earth heaped in it)
        m.Plain(Q(4, 5, 1, 0), dark, new Vector3(0, 0.2f, 1));
        m.Plain(Q(5, 6, 2, 1), dark, new Vector3(-1, 0.2f, 0));
        m.Plain(Q(6, 7, 3, 2), dark, new Vector3(0, 0.2f, -1));
        m.Plain(Q(7, 4, 0, 3), dark, new Vector3(1, 0.2f, 0));
        if (earth >= 0)
        {
            Frustum(m, new Vector3(0, 0, 0), y1 - 60, t - 20, y1 + 60, 120, 8, earth);
            // (a dead bush: a few bare twigs)
            var rng = new Random(5);
            for (var k = 0; k < 6; k++)
            {
                var a = MathF.Tau * k / 6 + (float)rng.NextDouble() * 0.5f;
                var top = new Vector3(MathF.Cos(a) * 260, y1 + 380 + (float)rng.NextDouble() * 200, MathF.Sin(a) * 260);
                Tube(m, new[] { new Vector3(0, y1 + 40, 0), top }, 14, 4, dark, caps: false);
            }
        }
        else
            m.Plain(Q(3, 2, 1, 0), dark, Vector3.UnitY);
        foreach (var (i0, i1) in new[] { (4, 5), (5, 6), (6, 7), (7, 4) })
            Tube(m, new[] { c[i0], c[i1] }, 22, 4, dark, caps: false);
        return m.Body();
    }

    // A colour some steps down its ramp of 16, for a face that looks up: the light takes a lit face up its ramp and a colour near its
    // ramp's top runs over into the next ramp's dark end under the full light (the soda machine's top came out near black, its steel
    // handles dark red)
    private static int Down(int colour, int steps) => (colour & ~15) | Math.Max(0, (colour & 15) - steps);

    // A cabinet: a block from `lo` to `hi`, its four upright edges and its top's edges cut at 45 degrees by `b`, each face its own corners
    // (crisp: each its own shade; the cut edges and the top lower in the colour's ramp: Down); its bottom open, and its front (+z) too if
    // `front` is false -- for a front of its own faces
    private static void Cabinet(Mesh m, Vector3 lo, Vector3 hi, float b, int colour, bool front = true)
    {
        (float X, float Z)[] Ring(float inset)
        {
            float x0 = lo.X + inset, x1 = hi.X - inset, z0 = lo.Z + inset, z1 = hi.Z - inset;
            return new[] { (x0 + b, z0), (x1 - b, z0), (x1, z0 + b), (x1, z1 - b), (x1 - b, z1), (x0 + b, z1), (x0, z1 - b), (x0, z0 + b) };
        }
        var mid = (lo + hi) / 2;
        var foot = Ring(0); var top = Ring(b);
        for (var k = 0; k < 8; k++)
        {
            int k1 = (k + 1) % 8;
            var outward = new Vector3((foot[k].X + foot[k1].X) / 2 - mid.X, 0, (foot[k].Z + foot[k1].Z) / 2 - mid.Z);
            if (front || k != 4)
                m.Plain(new[] { m.P(new Vector3(foot[k].X, lo.Y, foot[k].Z)), m.P(new Vector3(foot[k1].X, lo.Y, foot[k1].Z)), m.P(new Vector3(foot[k1].X, hi.Y - b, foot[k1].Z)), m.P(new Vector3(foot[k].X, hi.Y - b, foot[k].Z)) },
                    colour, outward);
            m.Plain(new[] { m.P(new Vector3(foot[k].X, hi.Y - b, foot[k].Z)), m.P(new Vector3(foot[k1].X, hi.Y - b, foot[k1].Z)), m.P(new Vector3(top[k1].X, hi.Y, top[k1].Z)), m.P(new Vector3(top[k].X, hi.Y, top[k].Z)) },
                Down(colour, 3), Vector3.Normalize(outward) + Vector3.UnitY);
        }
        foreach (var q in new[] { new[] { 7, 0, 1, 2 }, new[] { 7, 2, 3, 6 }, new[] { 6, 3, 4, 5 } })
            m.Plain(q.Select(k => m.P(new Vector3(top[k].X, hi.Y, top[k].Z))).ToArray(), Down(colour, 6), Vector3.UnitY);
    }

    // A flat panel in the plane z = `z`, facing +z, from (x0, y0) to (x1, y1), with rectangular holes left in it: strips round them and
    // nothing behind what stands in a hole (a whole panel behind a small thing is sorted over it, a polygon at a time, as the view turns)
    private static void Holed(Mesh m, float x0, float y0, float x1, float y1, float z, int colour, params (float X0, float Y0, float X1, float Y1)[] holes)
    {
        var ys = holes.SelectMany(h => new[] { h.Y0, h.Y1 }).Append(y0).Append(y1).Where(v => v >= y0 && v <= y1).Distinct().OrderBy(v => v).ToArray();
        for (var r = 0; r + 1 < ys.Length; r++)
        {
            float a = ys[r], b = ys[r + 1], midY = (a + b) / 2;
            void Strip(float xa, float xb) => m.Plain(new[] { m.P(new Vector3(xa, a, z)), m.P(new Vector3(xb, a, z)), m.P(new Vector3(xb, b, z)), m.P(new Vector3(xa, b, z)) }, colour, Vector3.UnitZ);
            var x = x0;
            foreach (var h in holes.Where(h => midY > h.Y0 && midY < h.Y1).OrderBy(h => h.X0))
            {
                if (h.X0 > x) Strip(x, h.X0);
                x = Math.Max(x, h.X1);
            }
            if (x < x1) Strip(x, x1);
        }
    }

    // The four sloping faces between a rectangle at z = `za` and a smaller or larger one at z = `zb` (a frame's bevel, a recess's sides, a
    // button's shoulders), looking out towards +z
    private static void Bevel(Mesh m, (float X0, float Y0, float X1, float Y1) a, float za, (float X0, float Y0, float X1, float Y1) b, float zb, int colour)
    {
        static Vector3[] Corners((float X0, float Y0, float X1, float Y1) r, float z) => new[] { new Vector3(r.X0, r.Y0, z), new Vector3(r.X1, r.Y0, z), new Vector3(r.X1, r.Y1, z), new Vector3(r.X0, r.Y1, z) };
        var p = Corners(a, za); var q = Corners(b, zb);
        for (var k = 0; k < 4; k++)
        {
            int k1 = (k + 1) % 4;
            // (the one of the four that looks up: lower in its ramp)
            var n = Vector3.Cross(p[k1] - p[k], q[k1] - p[k]);
            if (n.Z < 0) n = -n;
            m.Plain(new[] { m.P(p[k]), m.P(p[k1]), m.P(q[k1]), m.P(q[k]) }, n.Y > 0.3f * n.Length() ? Down(colour, 6) : colour, Vector3.UnitZ);
        }
    }

    private static (float X0, float Y0, float X1, float Y1) Inset((float X0, float Y0, float X1, float Y1) r, float by) => (r.X0 + by, r.Y0 + by, r.X1 - by, r.Y1 - by);

    private static void Panel(Mesh m, (float X0, float Y0, float X1, float Y1) r, float z, int colour) =>
        m.Plain(new[] { m.P(new Vector3(r.X0, r.Y0, z)), m.P(new Vector3(r.X1, r.Y0, z)), m.P(new Vector3(r.X1, r.Y1, z)), m.P(new Vector3(r.X0, r.Y1, z)) }, colour, Vector3.UnitZ);

    // A loudspeaker in a baffle (the plane z = `z`, facing +z), filling the square of half-side `s` round (x, y) -- none of the baffle
    // behind it: from the square's outline up a rolled rubber surround to its crest, down the cone to its dust cap's dome; its rings' points
    // shared (round: one shade running into the next)
    private static void Driver(Mesh m, float x, float y, float z, float s, int rubber, int cone, int cap)
    {
        const int Sides = 8;
        int[] Ring(Func<int, float> r, float dz) => Enumerable.Range(0, Sides).Select(k =>
        {
            var a = MathF.Tau * k / Sides;
            return m.P(new Vector3(x + r(k) * MathF.Cos(a), y + r(k) * MathF.Sin(a), z + dz));
        }).ToArray();
        var edge = Ring(k => k % 2 == 0 ? s : s * MathF.Sqrt(2), 0);
        var crest = Ring(_ => s * 0.93f, 34);
        var lip = Ring(_ => s * 0.80f, 28);
        var throat = Ring(_ => s * 0.30f, 4);
        var tip = m.P(new Vector3(x, y, z + 22));
        for (var k = 0; k < Sides; k++)
        {
            int k1 = (k + 1) % Sides;
            m.Plain(new[] { edge[k], edge[k1], crest[k1], crest[k] }, rubber, Vector3.UnitZ);
            m.Plain(new[] { crest[k], crest[k1], lip[k1], lip[k] }, rubber, Vector3.UnitZ);
            m.Plain(new[] { lip[k], lip[k1], throat[k1], throat[k] }, cone, Vector3.UnitZ);
            m.Plain(new[] { throat[k], throat[k1], tip }, cap, Vector3.UnitZ);
        }
    }

    // A speaker stack, facing +z: a bass bin on four castors with a carrying handle on each side, a top box on it; each a cabinet with
    // its edges cut, its front a frame round a baffle set back in it -- the bass bin's one big cone, the top box's cone and its horn (a
    // rim, the flare running in to a dark throat)
    private static Body Speakers(Dictionary<Tex, (int X, int Y)> place, Func<int, int, int, int> C)
    {
        var m = new Mesh(place);
        int shell = C(26, 26, 28), frame = C(54, 54, 58), cloth = C(38, 38, 42), rubber = C(66, 66, 70), cone = C(92, 92, 94), cap = C(140, 140, 146), steel = C(150, 152, 158);
        const float B = 26;
        // (a cabinet from (x0, y0) to (x1, y1), its front at z1: the frame, the baffle 30 back, what stands in the baffle)
        void Box(float x0, float y0, float x1, float y1, float z1, (float X, float Y, float S)[] cones, (float X0, float Y0, float X1, float Y1)? horn)
        {
            Cabinet(m, new Vector3(x0, y0, -z1), new Vector3(x1, y1, z1), B, shell, front: false);
            var open = (X0: x0 + B, Y0: y0, X1: x1 - B, Y1: y1 - B);
            var inner = Inset(open, 34);
            Holed(m, open.X0, open.Y0, open.X1, open.Y1, z1, frame, inner);
            var back = Inset(inner, 16);
            var zb = z1 - 30;
            Bevel(m, inner, z1, back, zb, shell);
            var holes = cones.Select(c => (c.X - c.S, c.Y - c.S, c.X + c.S, c.Y + c.S)).ToList();
            if (horn is { } h0) holes.Add(h0);
            Holed(m, back.X0, back.Y0, back.X1, back.Y1, zb, cloth, holes.ToArray());
            foreach (var c in cones) Driver(m, c.X, c.Y, zb, c.S, rubber, cone, cap);
            if (horn is { } h)
            {
                var rim = Inset(h, 10);
                Bevel(m, h, zb, rim, zb + 26, frame);
                var throat = (X0: (h.X0 + h.X1) / 2 - 18, Y0: (h.Y0 + h.Y1) / 2 - 40, X1: (h.X0 + h.X1) / 2 + 18, Y1: (h.Y0 + h.Y1) / 2 + 40);
                Bevel(m, rim, zb + 26, throat, zb + 2, cone);
                Panel(m, throat, zb + 2, shell);
            }
        }
        foreach (var x in new[] { -250f, 250f })
            foreach (var z in new[] { -170f, 170f })
                Tube(m, new[] { new Vector3(x - 22, 42, z), new Vector3(x + 22, 42, z) }, 42, 6, shell);
        Box(-330, 70, 330, 640, 250, new[] { (0f, 342f, 215f) }, null);
        Box(-280, 640, 280, 1080, 220, new[] { (-70f, 847f, 130f) }, (84f, 730f, 196f, 964f));
        foreach (var side in new[] { -1f, 1f })
            Tube(m, new[] { new Vector3(side * 330, 400, -90), new Vector3(side * 372, 400, -90), new Vector3(side * 372, 400, 90), new Vector3(side * 330, 400, 90) }, 12, 4, Down(steel, 6), caps: false);
        return m.Body();
    }

    // A soda machine, facing +z: a red cabinet with its edges cut on a dark kick plate; its front its own faces round what is set in it
    // -- a lit header standing proud (cream with a red band), a glazed window set back with three shelves of cans in it (each can a
    // round of three faces), a steel panel beside it with four buttons in the cans' colours and the coin slot, the hatch below, set back
    private static Body Soda(Dictionary<Tex, (int X, int Y)> place, Func<int, int, int, int> C)
    {
        var m = new Mesh(place);
        int red = C(176, 40, 36), white = C(228, 224, 214), dark = C(30, 34, 40), steel = C(150, 152, 158), shadow = C(60, 22, 22);
        int[] cans = { C(200, 60, 40), C(60, 130, 70), C(70, 100, 170), C(214, 170, 50), C(220, 120, 40) };
        const float Z = 262, B = 26;
        Block(m, new Vector3(-316, 0, -256), new Vector3(316, 90, 244), dark);
        Cabinet(m, new Vector3(-340, 90, -280), new Vector3(340, 1300, Z), B, red, front: false);
        var header = (X0: -284f, Y0: 1110f, X1: 284f, Y1: 1244f);
        var window = (X0: -284f, Y0: 520f, X1: 104f, Y1: 1070f);
        var panel = (X0: 144f, Y0: 520f, X1: 284f, Y1: 1070f);
        var hatch = (X0: -220f, Y0: 150f, X1: 220f, Y1: 340f);
        Holed(m, -340 + B, 90, 340 - B, 1300 - B, Z, red, header, window, panel, hatch);
        // the header: a light box standing proud
        var face = Inset(header, 12);
        Bevel(m, header, Z, face, Z + 22, steel);
        Panel(m, (face.X0, face.Y0, face.X1, face.Y0 + 38), Z + 22, white);
        Panel(m, (face.X0, face.Y0 + 38, face.X1, face.Y0 + 72), Z + 22, red);
        Panel(m, (face.X0, face.Y0 + 72, face.X1, face.Y1), Z + 22, white);
        // the window: set back, three shelves, five cans on each
        var back = Inset(window, 14);
        float zb = Z - 34, rowHigh = (back.Y1 - back.Y0) / 3, canWide = (back.X1 - back.X0) / 5;
        Bevel(m, window, Z, back, zb, dark);
        for (var r = 0; r < 3; r++)
        {
            var y = back.Y0 + r * rowHigh;
            Panel(m, (back.X0, y, back.X1, y + 16), zb, steel);
            // (the cans: a strip of three faces a can, its points shared along it -- each can round, its neighbour's shade running on)
            var low = new List<int>(); var high = new List<int>();
            for (var k = 0; k <= 15; k++)
            {
                float x = back.X0 + (k / 3) * canWide + (k % 3) switch { 0 => 0f, 1 => canWide * 0.25f, _ => canWide * 0.75f };
                if (k == 15) x = back.X1;
                var z = k % 3 == 0 ? zb + 2 : zb + 22;
                low.Add(m.P(new Vector3(x, y + 16, z))); high.Add(m.P(new Vector3(x, y + 16 + rowHigh * 0.66f, z)));
            }
            for (var k = 0; k < 15; k++) m.Plain(new[] { low[k], low[k + 1], high[k + 1], high[k] }, cans[(k / 3 + r * 2) % cans.Length], Vector3.UnitZ);
            Panel(m, (back.X0, y + 16 + rowHigh * 0.66f, back.X1, y + rowHigh), zb, dark);
        }
        // the panel: a steel plate standing a little proud, four buttons and the coin slot in it
        var plate = Inset(panel, 10);
        Bevel(m, panel, Z, plate, Z + 10, steel);
        var buttons = Enumerable.Range(0, 4).Select(k => (X0: plate.X0 + 20, Y0: plate.Y1 - 120 - k * 100f, X1: plate.X1 - 20, Y1: plate.Y1 - 50 - k * 100f)).ToArray();
        var slot = (X0: (plate.X0 + plate.X1) / 2 - 14, Y0: plate.Y0 + 24, X1: (plate.X0 + plate.X1) / 2 + 14, Y1: plate.Y0 + 78);
        Holed(m, plate.X0, plate.Y0, plate.X1, plate.Y1, Z + 10, steel, buttons.Append(slot).ToArray());
        for (var k = 0; k < buttons.Length; k++)
        {
            var top = Inset(buttons[k], 8);
            Bevel(m, buttons[k], Z + 10, top, Z + 22, white);
            Panel(m, top, Z + 22, cans[k]);
        }
        Panel(m, slot, Z + 10, dark);
        // the hatch: set back, dark
        var well = Inset(hatch, 16);
        Bevel(m, hatch, Z, well, Z - 40, shadow);
        Panel(m, well, Z - 40, dark);
        return m.Body();
    }
}

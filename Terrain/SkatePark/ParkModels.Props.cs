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
            ["speakers"] = Speakers(place, C(26, 26, 28), C(92, 92, 94)),
            ["soda"] = Soda(place, C(176, 40, 36), C(228, 224, 214), C(30, 34, 40)),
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

    // A speaker stack, facing +z: two cabinets, a bass bin under a top box, their cones
    private static Body Speakers(Dictionary<Tex, (int X, int Y)> place, int black, int grey)
    {
        var m = new Mesh(place);
        Block(m, new Vector3(-330, 0, -250), new Vector3(330, 640, 250), black);
        Block(m, new Vector3(-280, 640, -220), new Vector3(280, 1080, 220), black);
        foreach (var (x, y, r) in new[] { (0f, 320f, 230f), (-120f, 900f, 110f), (130f, 900f, 70f), (130f, 760f, 50f) })
        {
            var ring = Enumerable.Range(0, 10).Select(k => m.P(new Vector3(x + r * MathF.Cos(MathF.Tau * k / 10), y + r * MathF.Sin(MathF.Tau * k / 10), (y < 640 ? 250 : 220) + 4))).ToArray();
            var mid = m.P(new Vector3(x, y, (y < 640 ? 250 : 220) - 40));
            for (var k = 0; k < 10; k++) m.Plain(new[] { ring[k], ring[(k + 1) % 10], mid }, grey, Vector3.UnitZ);
        }
        return m.Body();
    }

    // A soda machine, facing +z: a red cabinet, a white front panel with a dark window and a slot
    private static Body Soda(Dictionary<Tex, (int X, int Y)> place, int red, int white, int dark)
    {
        var m = new Mesh(place);
        Block(m, new Vector3(-340, 0, -280), new Vector3(340, 1300, 280), red);
        Block(m, new Vector3(-280, 520, 280), new Vector3(280, 1220, 292), white);
        Block(m, new Vector3(-240, 720, 292), new Vector3(120, 1160, 298), dark);
        Block(m, new Vector3(160, 760, 292), new Vector3(240, 1000, 298), dark);
        Block(m, new Vector3(-200, 140, 280), new Vector3(200, 300, 300), dark);
        return m.Body();
    }
}

using System.Numerics;
using LbaBodyStudio;
using LBAAssembler.Terrain.Snow;

namespace LBAAssembler.Terrain.SkatePark;

// The places a park's people gather (2026-12-24: "few places for people" -- a snack hatch, a stand, a repair bench), and the lava's
// kerbs:
//   - the snack hatch: a shack of corrugated tin against the north ledge's wall, off the junction -- a plywood counter with a timber
//     top under an open hatch, a rusty roof out over it with a bare bulb, shelves of cans behind, a cup in neon tube on the roof's edge,
//     two stools;
//   - the stand: three tiers of plank seats on a steel frame beside the mini ramp, facing it;
//   - the repair bench by the snack hatch: a timber bench with a vice, a deck on it with its trucks off, a board of plywood behind with
//     a deck and tools hung on it;
//   - the kerbs: a course of kerb stones painted yellow and black along both edges of the lava moat and the lava channel --
//     the gaps are built, with a painted edge to take off from.
// The models collide with nothing; none stands in a skate line.
internal static partial class ParkModels
{
    private const int PlacesPage = 3;
    private static readonly (double X, double Z) Snack = (61.0, 7.15), Workbench = (57.0, 7.9), Stand = (24.3, 47.5);

    private static void ParkPlaces(Dictionary<Tex, (int X, int Y)> place, byte[] palette, List<Piece> pieces, List<string> log)
    {
        int C(int r, int g, int b) => SnowColour.Nearest(palette, r, g, b);
        var floor = (float)ParkDesign.Floor;
        var counts = new List<string>();
        OnPage(PlacesPage, () =>
        {
            var hut = SnackHatch(place, C);
            Put(pieces, "the snack hatch", hut.Shack, Snack.X * 512, floor, Snack.Z * 512, 0);
            Put(pieces, "the snack hatch's counter", hut.Counter, Snack.X * 512, floor, Snack.Z * 512 + SnackDeep, 0);
            var bench = RepairBench(place, C);
            Put(pieces, "the repair bench", bench, Workbench.X * 512, floor, Workbench.Z * 512, 0);
            var stand = StandBody(place, C(96, 98, 104));
            Put(pieces, "the stand by the mini ramp", stand, Stand.X * 512, floor, Stand.Z * 512, 3072);
            counts.Add($"the snack hatch {hut.Shack.Vertices.Count} + {hut.Counter.Vertices.Count} points, the repair bench {bench.Vertices.Count}, the stand {stand.Vertices.Count}");
            // the kerbs: pieces of four cells along each long edge (its own +z out from the lava)
            var kerb = Kerb(place, C, 2048);
            var n = 0;
            foreach (var t in new[] { ParkDesign.LavaMoat, ParkDesign.LavaChannel })
                for (var x = t.X0; x < t.X1 - 0.01; x += 4)
                {
                    var len = Math.Min(4, t.X1 - x);
                    var body = Math.Abs(len - 4) < 0.01 ? kerb : Kerb(place, C, (float)(len * 512));
                    Put(pieces, $"the lava's kerb at ({x + len / 2:0.#}, {t.Z0})", body, (x + len / 2) * 512, floor, t.Z0 * 512, 2048);
                    Put(pieces, $"the lava's kerb at ({x + len / 2:0.#}, {t.Z1})", body, (x + len / 2) * 512, floor, t.Z1 * 512, 0);
                    n += 2;
                }
            counts.Add($"{n} pieces of kerb along the lava ({kerb.Vertices.Count} points)");
        });
        log.Add($"the park's places: {string.Join("; ", counts)}");
    }

    // A piece of kerb, its own frame: x along it, z out from the trench's edge (0) -- a course of kerb stones KerbWide wide and KerbUp
    // high, their top painted in blocks of yellow and black a quarter of a cell long, a chamfer down to the floor on the park's side and
    // a face down into the trench on the lava's. (It was a striped strip 7 over the floor: its slanting stripes, a few pixels wide from
    // the riding view and in and out of the ground under them, lay there as loose yellow triangles)
    private const float KerbWide = 230, KerbUp = 46, KerbBlock = 256;
    private static Body Kerb(Dictionary<Tex, (int X, int Y)> place, Func<int, int, int, int> C, float length)
    {
        var m = new Mesh(place);
        int yellow = C(214, 170, 40), black = C(44, 42, 42);
        // the top's blocks
        var n = Math.Max(1, (int)MathF.Round(length / KerbBlock));
        var top = new int[n + 1, 2];
        for (var i = 0; i <= n; i++)
        {
            top[i, 0] = m.P(new Vector3(-length / 2 + length * i / n, KerbUp, 14));
            top[i, 1] = m.P(new Vector3(-length / 2 + length * i / n, KerbUp, KerbWide - 36));
        }
        for (var i = 0; i < n; i++)
            m.Plain(new[] { top[i, 0], top[i + 1, 0], top[i + 1, 1], top[i, 1] }, i % 2 == 0 ? yellow : black, Vector3.UnitY);
        // the stones' sides: the chamfer to the floor, the face into the trench (a joint every cell: the panel's board line)
        var s = Math.Max(1, (int)MathF.Round(length / 1024));
        var rows = new (float Z, float Y)[] { (KerbWide, -4), (KerbWide - 36, KerbUp), (14, KerbUp), (-70, -80) };
        var ids = new int[s + 1, rows.Length];
        for (var i = 0; i <= s; i++)
            for (var r = 0; r < rows.Length; r++) ids[i, r] = m.P(new Vector3(-length / 2 + length * i / s, rows[r].Y, rows[r].Z));
        for (var i = 0; i < s; i++)
        {
            float u0 = length * i / s, u1 = length * (i + 1) / s;
            m.Textured(new[] { ids[i, 0], ids[i + 1, 0], ids[i + 1, 1], ids[i, 1] }, new[] { (u0, 0f), (u1, 0f), (u1, 60f), (u0, 60f) }, Tex.Smooth, new Vector3(0, 1, 1));
            m.Textured(new[] { ids[i, 2], ids[i + 1, 2], ids[i + 1, 3], ids[i, 3] }, new[] { (u0, 0f), (u1, 0f), (u1, 150f), (u0, 150f) }, Tex.Panel, new Vector3(0, 1, -1));
        }
        return m.Body();
    }

    // The snack hatch, its own frame: x across (its middle 0), y up from the floor, z out from the wall behind it (0) to its front
    // (SnackDeep), the counter and what stands at it a body of their own round the front's middle
    private const float SnackWide = 2560, SnackDeep = 1300, SnackHigh = 1500, CounterHigh = 620;
    private static (Body Shack, Body Counter) SnackHatch(Dictionary<Tex, (int X, int Y)> place, Func<int, int, int, int> C)
    {
        float w = SnackWide / 2, d = SnackDeep, h = SnackHigh;
        var m = new Mesh(place);
        // the walls of tin (the front's above the hatch a band of yellow and black), timber posts at the front's corners
        BoxInto(m, new Vector3(-w, 0, 0), new Vector3(w, h, 50), Tex.Tin);
        BoxInto(m, new Vector3(-w, 0, 50), new Vector3(-w + 50, h, d), Tex.Tin);
        BoxInto(m, new Vector3(w - 50, 0, 50), new Vector3(w, h, d), Tex.Tin);
        BoxInto(m, new Vector3(-w, h - 240, d - 50), new Vector3(w, h, d), Tex.Hazard);
        foreach (var x in new[] { -w, w - 110 })
            BoxInto(m, new Vector3(x, 0, d - 60), new Vector3(x + 110, h - 240, d + 10), Tex.Timber);
        // the shelves on the back wall, cans and bottles along them
        var cans = new[] { C(176, 48, 40), C(70, 130, 96), C(214, 170, 60), C(84, 100, 150), C(226, 222, 210) };
        foreach (var (y, k0) in new[] { (760f, 0), (1060f, 2) })
        {
            BoxInto(m, new Vector3(-w + 160, y - 30, 50), new Vector3(w - 160, y, 230), Tex.Timber);
            for (var k = 0; k < 7; k++)
            {
                var x = -w + 300 + k * (SnackWide - 600) / 6;
                Block(m, new Vector3(x - 45, y, 90), new Vector3(x + 45, y + (k % 3 == 1 ? 190 : 120), 180), cans[(k + k0) % cans.Length]);
            }
        }
        // the roof: rusty sheet from high at the back out over the counter, its underside the same; a bare bulb under its front
        {
            Vector3 a = new(-w - 120, h + 330, -40), b = new(w + 120, h + 330, -40), c = new(w + 120, h + 40, d + 560), e = new(-w - 120, h + 40, d + 560);
            var len = Vector3.Distance(b, c);
            foreach (var (up, lift) in new[] { (1f, 0f), (-1f, -24f) })
            {
                var q = new[] { a, b, c, e }.Select(p => m.P(p + new Vector3(0, lift, 0))).ToArray();
                m.Textured(q, new[] { (0f, 0f), (SnackWide + 240, 0f), (SnackWide + 240, len), (0f, len) }, up > 0 ? Tex.Rust : Tex.Tin, new Vector3(0, up, up * 0.3f));
            }
            Tube(m, new[] { new Vector3(0, h + 60, d + 200), new Vector3(0, h - 120, d + 200) }, 8, 4, C(40, 38, 36), caps: false);
            var bulb = C(255, 236, 170);
            var top = m.P(new Vector3(0, h - 110, d + 200)); var low = m.P(new Vector3(0, h - 220, d + 200));
            var ring = Enumerable.Range(0, 6).Select(k => m.P(new Vector3(48 * MathF.Cos(MathF.Tau * k / 6), h - 165, d + 200 + 48 * MathF.Sin(MathF.Tau * k / 6)))).ToArray();
            for (var k = 0; k < 6; k++)
            {
                var o = new Vector3(MathF.Cos(MathF.Tau * (k + 0.5f) / 6), 0, MathF.Sin(MathF.Tau * (k + 0.5f) / 6));
                m.Glow(new[] { ring[k], ring[(k + 1) % 6], top }, bulb, o + Vector3.UnitY);
                m.Glow(new[] { ring[(k + 1) % 6], ring[k], low }, bulb, o - Vector3.UnitY);
            }
        }
        // the cup in neon on the roof's edge: a beaker's outline, its lid, a straw
        {
            float z = d + 40, y = h + 130;
            int cup = C(250, 120, 90), straw = C(150, 236, 170);
            Tube(m, new[] { new Vector3(-150, y + 300, z), new Vector3(-100, y, z), new Vector3(100, y, z), new Vector3(150, y + 300, z), new Vector3(-150, y + 300, z) }, 20, 5, cup, caps: false, glow: true);
            Tube(m, new[] { new Vector3(-30, y + 300, z), new Vector3(60, y + 470, z), new Vector3(170, y + 500, z) }, 16, 5, straw, caps: false, glow: true);
        }
        var shack = m.Body();
        // the counter (round the front's middle): plywood under a timber top, cups and a tray on it; two stools before it
        var c2 = new Mesh(place);
        BoxInto(c2, new Vector3(-w + 110, 0, -50), new Vector3(w - 110, CounterHigh, 0), Tex.Ply);
        BoxInto(c2, new Vector3(-w - 30, CounterHigh, -200), new Vector3(w + 30, CounterHigh + 50, 200), Tex.Timber);
        Block(c2, new Vector3(-700, CounterHigh + 50, -40), new Vector3(-360, CounterHigh + 66, 130), C(96, 98, 104));
        foreach (var (x, colour) in new[] { (-620f, cans[0]), (-470f, cans[2]), (380f, cans[4]), (800f, cans[1]) })
            Frustum(c2, new Vector3(x, 0, 60), CounterHigh + (x < 0 ? 66 : 50), 30, CounterHigh + (x < 0 ? 66 : 50) + 110, 40, 6, colour);
        foreach (var x in new[] { -520f, 480f })
        {
            Tube(c2, new[] { new Vector3(x, 0, 520), new Vector3(x, 400, 520) }, 26, 5, C(96, 98, 104), caps: false);
            Frustum(c2, new Vector3(x, 0, 520), 0, 130, 14, 130, 8, C(96, 98, 104));
            Frustum(c2, new Vector3(x, 0, 520), 400, 150, 450, 150, 8, C(150, 52, 32));
        }
        return (shack, c2.Body());
    }

    // The repair bench, facing +z: a timber top on four legs, a steel vice at its right end, a deck on it with its trucks off beside
    // it; behind, a board of plywood on two posts with a deck, a spanner and a saw hung on it
    private static Body RepairBench(Dictionary<Tex, (int X, int Y)> place, Func<int, int, int, int> C)
    {
        var m = new Mesh(place);
        int steel = C(112, 114, 118), dark = C(40, 38, 36);
        const float Half = 560, Top = 470;
        BoxInto(m, new Vector3(-Half, Top - 50, -190), new Vector3(Half, Top, 190), Tex.Timber);
        foreach (var x in new[] { -Half + 40, Half - 110 })
            foreach (var z in new[] { -170f, 100f })
                BoxInto(m, new Vector3(x, 0, z), new Vector3(x + 70, Top - 50, z + 70), Tex.Timber);
        BoxInto(m, new Vector3(-Half + 40, 150, -150), new Vector3(Half - 40, 180, 150), Tex.Ply);
        // (the vice: its body, its jaws, its handle)
        Block(m, new Vector3(Half - 200, Top, 40), new Vector3(Half - 60, Top + 90, 160), steel);
        Block(m, new Vector3(Half - 210, Top + 90, 30), new Vector3(Half - 150, Top + 150, 170), steel);
        Block(m, new Vector3(Half - 110, Top + 90, 30), new Vector3(Half - 50, Top + 150, 170), steel);
        Tube(m, new[] { new Vector3(Half - 130, Top + 50, 160), new Vector3(Half - 130, Top + 50, 250) }, 10, 4, dark);
        // (the deck on the bench, grip up, and its trucks)
        Block(m, new Vector3(-420, Top, -70), new Vector3(140, Top + 14, 90), C(40, 40, 44));
        foreach (var x in new[] { 200f, 290f })
        {
            Block(m, new Vector3(x, Top, -120), new Vector3(x + 50, Top + 40, 20), steel);
            foreach (var z in new[] { -140f, 20f })
                Tube(m, new[] { new Vector3(x + 25, Top + 26, z), new Vector3(x + 25, Top + 26, z + 30) }, 26, 6, C(235, 225, 190));
        }
        // (the board behind: plywood on two posts, a deck hung nose up, a spanner, a saw)
        foreach (var x in new[] { -Half + 40, Half - 110 })
            BoxInto(m, new Vector3(x, Top, -190), new Vector3(x + 70, 1380, -150), Tex.Timber);
        BoxInto(m, new Vector3(-Half, 640, -150), new Vector3(Half, 1380, -125), Tex.Ply);
        Block(m, new Vector3(-400, 700, -125), new Vector3(-240, 1300, -110), C(176, 48, 40));
        Block(m, new Vector3(-60, 760, -125), new Vector3(-20, 1180, -112), steel);
        Block(m, new Vector3(-100, 1180, -125), new Vector3(20, 1260, -112), steel);
        Block(m, new Vector3(150, 900, -125), new Vector3(430, 1010, -114), steel);
        Block(m, new Vector3(150, 1010, -125), new Vector3(250, 1150, -110), C(150, 108, 66));
        return m.Body();
    }

    // The stand, its own frame: x along it, its front at z 0 and its tiers going back (-z) and up -- three rows of plank seats with a
    // foot board each, on steel frames
    private static Body StandBody(Dictionary<Tex, (int X, int Y)> place, int steel)
    {
        var m = new Mesh(place);
        const float Half = 1280, Rise = 290, Go = 420;
        for (var i = 0; i < 3; i++)
        {
            float y = 300 + i * Rise, z = -i * Go;
            BoxInto(m, new Vector3(-Half, y - 36, z - 330), new Vector3(Half, y, z - 60), Tex.Planks);
            if (i > 0) BoxInto(m, new Vector3(-Half, y - Rise - 30, z - 50), new Vector3(Half, y - Rise, z + 90), Tex.Planks);
        }
        float back = -3 * Go + 40, topY = 300 + 2 * Rise;
        foreach (var x in new[] { -Half + 60, -Half / 3, Half / 3, Half - 60 })
        {
            // (a frame: a post under each seat's back, the raker up under them, the back's rail post)
            for (var i = 0; i < 3; i++)
                Tube(m, new[] { new Vector3(x, 0, -i * Go - 300), new Vector3(x, 300 + i * Rise - 36, -i * Go - 300) }, 20, 4, steel, caps: false);
            Tube(m, new[] { new Vector3(x, 240, -80), new Vector3(x, 240 + 2 * Rise, -80 - 2 * Go) }, 18, 4, steel, caps: false);
            Tube(m, new[] { new Vector3(x, 0, back), new Vector3(x, topY + 420, back) }, 20, 4, steel, caps: false);
        }
        Tube(m, Line(new Vector3(-Half, topY + 420, back), new Vector3(Half, topY + 420, back)), 20, 5, steel);
        Tube(m, Line(new Vector3(-Half, topY + 200, back), new Vector3(Half, topY + 200, back)), 14, 4, steel);
        return m.Body();
    }
}

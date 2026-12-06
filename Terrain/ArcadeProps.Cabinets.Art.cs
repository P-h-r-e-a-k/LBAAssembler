using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// The arcade cabinets' looks (ArcadeProps.Cabinets.cs builds them): each machine's colours, its side art, its marquee, its attract screen,
// its control panel; then the twin racer and the stools. Colours are the game's palette (RESS.HQR's, every row a ramp dark to light): a lit
// colour's base low enough in its ramp for the light (its share times about nine steps) to stay in it; glowing things drawn as they are.
// At the game's scale a unit is about 0.047 of a pixel: every picture here is a few big, bold shapes, and lettering 40 units a pixel or more
// (a 700-wide marquee holds three letters) -- so a marquee carries a short word or a picture, never a whole title.
internal static partial class ArcadeProps
{
    private static IEnumerable<CabLook> CabLooks => new[]
    {
        CabEncounterLook(), CabSaucerLook(), CabRabbibunnyLook(), CabGroboLook(), CabMosquibeeLook(), CabEsmerLook(), CabFunfrockLook(),
        CabCloverLook(), CabWannieLook(), CabDinoflyLook(), CabZeelichLook(), CabGobblerLook(), CabMagicBallLook(),
    };

    // ---- drawing helpers on any canvas

    // an oval turned `deg` degrees
    private static void CabOval(CabCanvas c, int colour, float cx, float cy, float rx, float ry, float deg = 0, int n = 10) =>
        c.Poly(colour, CabOvalPts(cx, cy, rx, ry, deg, n));

    // its outline (anticlockwise)
    private static Vector2[] CabOvalPts(float cx, float cy, float rx, float ry, float deg = 0, int n = 10)
    {
        var t = deg * MathF.PI / 180;
        Vector2 ax = new(MathF.Cos(t), MathF.Sin(t)), ay = new(-MathF.Sin(t), MathF.Cos(t));
        return Enumerable.Range(0, n).Select(j => { var a = (j + 0.5f) * MathF.Tau / n; return new Vector2(cx, cy) + ax * rx * MathF.Cos(a) + ay * ry * MathF.Sin(a); }).ToArray();
    }

    // bands across an oval (at `at`, fractions of its length either side of its middle, `w` wide), each clipped to the oval: a striped body
    private static void CabOvalBands(CabCanvas c, int colour, float cx, float cy, float rx, float ry, float deg, int n, float w, params float[] at)
    {
        var oval = CabOvalPts(cx, cy, rx, ry, deg, n);
        var t = deg * MathF.PI / 180;
        Vector2 ax = new(MathF.Cos(t), MathF.Sin(t)), ay = new(-MathF.Sin(t), MathF.Cos(t)), o = new(cx, cy);
        foreach (var f in at)
        {
            var m = o + ax * rx * f;
            var band = new List<Vector2> { m - ax * w / 2 - ay * ry * 1.2f, m + ax * w / 2 - ay * ry * 1.2f, m + ax * w / 2 + ay * ry * 1.2f, m - ax * w / 2 + ay * ry * 1.2f };
            var cut = CabClip(band, oval);
            if (cut.Count >= 3) c.Poly(colour, cut.ToArray());
        }
    }

    // a band w wide along a line of points, its joins mitred (one quad a stretch)
    private static void CabRibbon(CabCanvas c, int colour, float w, params Vector2[] pts)
    {
        var n = pts.Length;
        var left = new Vector2[n];
        var right = new Vector2[n];
        for (var i = 0; i < n; i++)
        {
            var d0 = i > 0 ? Vector2.Normalize(pts[i] - pts[i - 1]) : Vector2.Normalize(pts[1] - pts[0]);
            var d1 = i < n - 1 ? Vector2.Normalize(pts[i + 1] - pts[i]) : d0;
            var t = Vector2.Normalize(d0 + d1);
            var nrm = new Vector2(-t.Y, t.X);
            var k = MathF.Min(2.5f, 1 / MathF.Max(0.3f, Vector2.Dot(nrm, new Vector2(-d0.Y, d0.X))));
            left[i] = pts[i] + nrm * w / 2 * k;
            right[i] = pts[i] - nrm * w / 2 * k;
        }
        for (var i = 0; i + 1 < n; i++) c.Poly(colour, left[i], right[i], right[i + 1], left[i + 1]);
    }

    // an arc of a band: centre, radius, from a0 to a1 degrees, w wide, in n stretches
    private static void CabArcBand(CabCanvas c, int colour, float cx, float cy, float r, float a0, float a1, float w, int n = 6) =>
        CabRibbon(c, colour, w, Enumerable.Range(0, n + 1).Select(j => { var a = (a0 + (a1 - a0) * j / n) * MathF.PI / 180; return new Vector2(cx + r * MathF.Cos(a), cy + r * MathF.Sin(a)); }).ToArray());

    // a saucer: its hull, its dome, its lamps (s wide; small: a plain hull and dome)
    private static void CabSaucerArt(CabCanvas c, float cx, float cy, float s, int hull, int dome, int lamp, bool small = false)
    {
        c.Disc(hull, cx, cy, s / 2, s * 0.14f, small ? 6 : 12, small ? 0 : 0.5f);
        c.L++;
        if (small) { c.Quad(dome, cx - s * 0.2f, cy + s * 0.06f, cx + s * 0.2f, cy + s * 0.06f, cx + s * 0.1f, cy + s * 0.24f, cx - s * 0.1f, cy + s * 0.24f); c.L--; return; }
        c.Poly(dome, Enumerable.Range(0, 7).Select(j => { var a = MathF.PI * j / 6; return new Vector2(cx + s * 0.22f * MathF.Cos(a), cy + s * 0.04f + s * 0.2f * MathF.Sin(a)); }).ToArray());
        foreach (var x in new[] { -0.3f, 0, 0.3f }) c.Disc(lamp, cx + x * s, cy - s * 0.02f, s * 0.05f, -1, 6);
        c.L--;
    }

    // ---- 40: Encounter HD. Blue enamel, the yellow T-moulding; the sides a night over the hills, the cottage on them, its window lit, the
    // moon and the stars, a yellow sweep up them; the marquee "HD" in yellow by the cottage; the screen the game's own look: the location's
    // picture (the sky, the hills, the cottage) over its lines of text
    private static CabLook CabEncounterLook() => new()
    {
        Generic = CabEncounter, Name = "Encounter HD's cabinet", Style = CabClassic, W = 700, D = 860, H = 1900,
        Side = new(197, 0.85f), Inside = new(196, 0.6f), Mould = new(105, 0.6f), Front = new(197, 0.85f), Top = new(198, 0.8f),
        Cp = new(50, 0.55f), CpEdge = new(197, 0.85f), Trim = new(104, 0.6f), Strip = 207,
        MarqueeBack = 48, Title = new[] { "HD" }, TitleInk = new[] { 244 }, TitleShadow = 72, TitleAt = 0.64f, TitlePx = 40,
        ButtonInk = new[] { 74, 108 }, Ball = new(69, 0.7f), Lamp = 75,
        SideArt = s =>
        {
            s.Light = 0.45f;
            s.L = 1;
            CabRibbon(s, 105, 120, new(-520, 380), new(-150, 760), new(60, 1230), new(140, 1960));
            s.L = 2;
            s.Disc(136, -300, 60, 470, 360, 14);
            s.L = 3;
            s.Disc(138, 230, -120, 470, 420, 14);
            s.L = 4;
            s.Rect(59, -370, 400, -170, 540);
            s.Tri(72, -400, 540, -140, 540, -270, 660);
            s.L = 5;
            s.Light = -1;
            s.Rect(244, -300, 430, -240, 500);
            s.L = 2;
            s.Disc(110, -250, 1580, 120, -1, 12);
            s.L = 3;
            s.Disc(197, -200, 1610, 100, -1, 12);
            s.L = 2;
            foreach (var (z, y) in new[] { (-330f, 1150f), (-60f, 1800f), (-120f, 1400f), (-360f, 1860f) }) s.Star(62, z, y, 55, 18, 4);
        },
        MarqueeArt = c =>
        {
            var h = c.Ht;
            c.Disc(110, 0.2f, h * 0.7f, 0.05f, -1, 10);
            c.Rect(61, 0.06f, h * 0.16f, 0.22f, h * 0.44f);
            c.Tri(73, 0.03f, h * 0.44f, 0.25f, h * 0.44f, 0.14f, h * 0.66f);
            c.L = 2;
            c.Rect(244, 0.12f, h * 0.24f, 0.16f, h * 0.34f);
        },
        ScreenArt = CabEncounterScreen,
        CpArt = c => { c.Light = 0.5f; c.Rect(105, 0, 0, 1, 0.07f); },
    };

    private static void CabEncounterScreen(CabCanvas c)
    {
        var h = c.Ht;
        c.Rect(202, 0.03f, h * 0.46f, 0.97f, h * 0.96f);
        c.L = 2;
        c.Quad(135, 0.03f, h * 0.46f, 0.97f, h * 0.46f, 0.97f, h * 0.6f, 0.03f, h * 0.68f);
        c.Rect(61, 0.4f, h * 0.56f, 0.62f, h * 0.74f);
        c.Tri(73, 0.36f, h * 0.74f, 0.66f, h * 0.74f, 0.51f, h * 0.88f);
        c.L = 3;
        c.Rect(244, 0.47f, h * 0.6f, 0.55f, h * 0.68f);
        c.L = 2;
        foreach (var (y, w, ink) in new[] { (0.36f, 0.8f, 109), (0.26f, 0.62f, 61), (0.16f, 0.72f, 61), (0.06f, 0.4f, 61) })
            c.Rect(ink, 0.06f, h * y, 0.06f + w, h * (y + 0.06f));
    }

    // ---- 41: Saucer Siege (the arcade's own, ARCGAMES/SHOOTER.CPP). A black cabinet, cyan moulding; on its sides a saucer beaming down over
    // a ringed violet planet among the stars; a great saucer alone on the marquee; the screen upright: rows of saucers over the gun
    private static CabLook CabSaucerLook() => new()
    {
        Generic = CabSaucer, Name = "Saucer Siege's cabinet", Style = CabClassic, W = 760, D = 860, H = 1950, Portrait = true,
        Side = new(50, 0.7f), Inside = new(49, 0.5f), Mould = new(172, 0.35f), Front = new(50, 0.7f), Top = new(51, 0.7f),
        Cp = new(49, 0.5f), CpEdge = new(171, 0.4f), Trim = new(171, 0.4f), Strip = 174,
        MarqueeBack = 48,
        ButtonInk = new[] { 76, 174 }, Ball = new(171, 0.4f), Lamp = 174,
        SideArt = s =>
        {
            // (each overlapping shape its own layer: two on one layer fight over their pixels)
            s.Light = -1;
            s.L = 1;
            s.Disc(1, -400, 420, 260, -1, 12);
            s.Light = 0.45f;
            s.L = 2;
            s.Quad(167, -170, 1120, 40, 1120, 250, 20, -250, 20);
            s.L = 3;
            s.Band(218, -720, 280, -60, 580, 60);
            s.L = 4;
            CabSaucerArt(s, -70, 1210, 640, 57, 174, 245);
            s.Light = -1;
            s.L = 2;
            foreach (var (z, y) in new[] { (-330f, 1620f), (60f, 1770f), (-200f, 1880f), (120f, 1450f), (-380f, 1000f) }) s.Star(62, z, y, 50, 16, 4);
        },
        MarqueeArt = c => { var h = c.Ht; CabSaucerArt(c, 0.5f, h * 0.5f, 0.95f, 166, 168, 169); },
        ScreenArt = c =>
        {
            var h = c.Ht;
            int[] rows = { 174, 77, 141 };
            for (var r = 0; r < 3; r++)
                for (var k = 0; k < 3; k++)
                    CabSaucerArt(c, 0.2f + 0.3f * k + (r % 2) * 0.06f, h * (0.88f - 0.13f * r), 0.24f, rows[r], 61, 245, small: true);
            c.L = 1;
            foreach (var x in new[] { 0.2f, 0.5f, 0.8f }) c.Rect(137, x - 0.09f, h * 0.17f, x + 0.09f, h * 0.24f);
            c.Tri(141, 0.4f, h * 0.04f, 0.6f, h * 0.04f, 0.5f, h * 0.12f);
            c.Rect(246, 0.49f, h * 0.27f, 0.51f + 0.02f, h * 0.4f);
        },
        CpArt = c => { c.Light = 0.4f; c.Rect(1, 0, 0, 1, 0.07f); },
    };

    // ---- 42: Rabbibunny Run. A slim green cabinet, white moulding; on its sides a cream rabbibunny racing over the meadow under the sun, a
    // carrot ahead; the marquee the bunny's head and ears in the sky; on the screen the runner's platforms
    private static CabLook CabRabbibunnyLook() => new()
    {
        Generic = CabRabbibunny, Name = "Rabbibunny Run's cabinet", Style = CabSlim, W = 640, D = 820, H = 1980,
        Side = new(135, 0.8f), Inside = new(134, 0.6f), Mould = new(60, 0.3f), Front = new(136, 0.75f), Top = new(136, 0.75f),
        Cp = new(59, 0.4f), CpEdge = new(135, 0.8f), Trim = new(59, 0.4f), Strip = 207,
        MarqueeBack = 204, ButtonInk = new[] { 79, 244 }, Ball = new(88, 0.4f), Lamp = 244, Buttons = 2,
        SideArt = s =>
        {
            s.Light = -1;
            s.L = 1;
            s.Disc(244, -180, 1660, 150, -1, 12);
            for (var r = 0; r < 6; r++)
            {
                var a = r * MathF.Tau / 6 + 0.3f;
                Vector2 d = new(MathF.Cos(a), MathF.Sin(a)), n = new(-d.Y, d.X);
                var p = new Vector2(-180, 1660);
                s.Poly(107, p + d * 175 + n * 40, p + d * 175 - n * 40, p + d * 270);
            }
            s.Light = 0.45f;
            s.Disc(139, -350, 20, 560, 420, 14);
            s.L = 2;
            s.Disc(138, 250, -80, 380, 380, 12);
            // the rabbibunny: body, head, ears (pink inside), legs, tail, eye
            s.L = 3;
            CabOval(s, 42, -90, 860, 240, 120, 12);
            s.Disc(42, 140, 990, 100, 88, 10);
            CabOval(s, 42, 90, 1220, 42, 160, 12, 10);
            CabOval(s, 42, 190, 1200, 42, 160, -18, 10);
            CabOval(s, 42, -320, 700, 130, 44, 35, 8);
            CabOval(s, 42, 80, 720, 130, 40, -40, 8);
            s.L = 4;
            CabOval(s, 76, 90, 1230, 18, 110, 12, 8);
            CabOval(s, 76, 190, 1210, 18, 110, -18, 8);
            s.Light = -1;
            s.Disc(62, -330, 920, 60, -1, 8);
            s.Disc(48, 180, 1010, 20, -1, 6);
            // the carrot ahead of it
            s.L = 2;
            s.Light = 0.4f;
            s.Tri(88, 240, 1320, 330, 1320, 300, 1040);
            s.Tri(137, 250, 1320, 280, 1440, 300, 1320);
            s.Tri(137, 290, 1320, 340, 1420, 330, 1320);
        },
        MarqueeArt = c =>
        {
            var h = c.Ht;
            c.Rect(140, 0, 0, 1, h * 0.22f);
            c.Disc(245, 0.88f, h * 0.72f, 0.07f, -1, 10);
            c.L = 2;
            c.Disc(46, 0.5f, h * 0.38f, 0.1f, 0.09f, 10);
            CabOval(c, 46, 0.44f, h * 0.78f, 0.032f, 0.13f, 14, 8);
            CabOval(c, 46, 0.56f, h * 0.78f, 0.032f, 0.13f, -14, 8);
            c.L = 3;
            CabOval(c, 78, 0.44f, h * 0.8f, 0.014f, 0.09f, 14, 6);
            CabOval(c, 78, 0.56f, h * 0.8f, 0.014f, 0.09f, -14, 6);
            c.Disc(48, 0.46f, h * 0.44f, 0.014f, -1, 6);
            c.Disc(48, 0.54f, h * 0.44f, 0.014f, -1, 6);
            c.Disc(78, 0.5f, h * 0.36f, 0.02f, -1, 6);
            c.L = 2;
            foreach (var x in new[] { 0.14f, 0.3f }) { c.Tri(90, x - 0.04f, h * 0.62f, x + 0.04f, h * 0.62f, x, h * 0.16f); c.Tri(140, x - 0.03f, h * 0.62f, x, h * 0.84f, x + 0.03f, h * 0.62f); }
        },
        ScreenArt = c =>
        {
            var h = c.Ht;
            c.Rect(203, 0.02f, h * 0.2f, 0.98f, h * 0.97f);
            c.Rect(137, 0.02f, h * 0.03f, 0.98f, h * 0.2f);
            c.L = 2;
            c.Disc(244, 0.84f, h * 0.8f, 0.07f, -1, 8);
            foreach (var (x0, x1, y) in new[] { (0.1f, 0.38f, 0.42f), (0.5f, 0.8f, 0.58f), (0.62f, 0.94f, 0.3f) })
            {
                c.Rect(101, x0, h * y, x1, h * (y + 0.06f));
                c.Tri(90, (x0 + x1) / 2 - 0.03f, h * (y + 0.17f), (x0 + x1) / 2 + 0.03f, h * (y + 0.17f), (x0 + x1) / 2, h * (y + 0.07f));
            }
            c.Disc(46, 0.24f, h * 0.53f, 0.06f, 0.05f, 8);
            c.Rect(46, 0.22f, h * 0.58f, 0.25f, h * 0.7f);
        },
        CpArt = c => { c.Light = 0.4f; c.Rect(137, 0, 0, 1, 0.06f); },
    };

    // ---- 43: Grobo Grove. A widebody in wood brown, its moulding gold; on its sides a grobo under the grove's trees, fruit in the
    // canopy; the marquee the grobo's head between palms against the sunset; on the screen the jungle; two players
    private static CabLook CabGroboLook() => new()
    {
        Generic = CabGrobo, Name = "Grobo Grove's cabinet", Style = CabWide, W = 920, D = 880, H = 1880, Players = 2,
        Side = new(22, 0.8f), Inside = new(21, 0.6f), Mould = new(103, 0.6f), Front = new(23, 0.8f), Top = new(24, 0.75f),
        Cp = new(135, 0.6f), CpEdge = new(103, 0.6f), Trim = new(103, 0.6f), Strip = 109,
        MarqueeBack = 90, ButtonInk = new[] { 142, 244 }, Ball = new(105, 0.45f), Lamp = 243,
        SideArt = s =>
        {
            s.Light = 0.45f;
            s.L = 1;
            s.Rect(19, -600, 0, 400, 150);
            s.Band(19, -330, 100, -300, 1500, 90);
            s.Band(19, 110, 100, 130, 1300, 80);
            s.L = 2;
            s.Disc(134, -330, 1600, 280, 230, 8);
            s.Disc(134, 180, 1380, 200, 160, 8);
            s.L = 3;
            s.Disc(135, 30, 1640, 260, 200, 8);
            // the grobo: body, legs, head, ear, trunk, tusk, eye
            s.L = 3;
            // (all of it back off the boards' front: the kick panel's edge would cut its trunk)
            CabOval(s, 185, -190, 640, 240, 200, 0, 10);
            s.Rect(185, -370, 160, -260, 520);
            s.Rect(185, -80, 160, 30, 520);
            s.Disc(185, 80, 820, 140, 130, 8);
            CabRibbon(s, 185, 70, new(140, 760), new(150, 620), new(120, 480), new(70, 420));
            s.L = 4;
            CabOval(s, 186, 10, 830, 90, 130, 10, 8);
            s.Light = -1;
            s.Tri(61, 110, 700, 165, 690, 125, 600);
            s.Disc(48, 130, 870, 24, -1, 6);
            s.Light = 0.45f;
            s.L = 4;
            foreach (var (z, y) in new[] { (-220f, 1450f), (60f, 1560f), (-420f, 1520f) }) s.Disc(89, z, y, 56, -1, 6);
        },
        MarqueeArt = c =>
        {
            var h = c.Ht;
            c.Rect(243, 0, 0, 1, h * 0.35f);
            c.L = 2;
            // palms at the ends
            foreach (var x in new[] { 0.1f, 0.9f })
            {
                c.Band(20, x, 0, x + (x < 0.5f ? 0.03f : -0.03f), h * 0.7f, 0.035f);
                c.L = 3;
                for (var l = 0; l < 4; l++) { var a = MathF.PI * (0.1f + 0.27f * l); c.Tri(133, x, h * 0.7f, x + 0.13f * MathF.Cos(a), h * 0.7f + h * 0.32f * MathF.Sin(a) - h * 0.1f, x + 0.11f * MathF.Cos(a + 0.3f), h * 0.7f + h * 0.3f * MathF.Sin(a + 0.3f)); }
                c.L = 2;
            }
            // the grobo's head: ears, face, trunk, tusks, eyes
            CabOval(c, 186, 0.38f, h * 0.55f, 0.08f, h * 0.32f, -10, 8);
            CabOval(c, 186, 0.62f, h * 0.55f, 0.08f, h * 0.32f, 10, 8);
            c.L = 3;
            c.Disc(188, 0.5f, h * 0.58f, 0.1f, h * 0.3f, 10);
            c.L = 4;
            CabRibbon(c, 188, 0.06f, new(0.5f, h * 0.4f), new(0.5f, h * 0.18f), new(0.55f, h * 0.06f));
            c.Tri(62, 0.44f, h * 0.36f, 0.47f, h * 0.36f, 0.42f, h * 0.18f);
            c.Tri(62, 0.53f, h * 0.36f, 0.56f, h * 0.36f, 0.58f, h * 0.18f);
            c.Disc(48, 0.46f, h * 0.66f, 0.014f, -1, 6);
            c.Disc(48, 0.54f, h * 0.66f, 0.014f, -1, 6);
        },
        ScreenArt = c =>
        {
            var h = c.Ht;
            c.Rect(134, 0.02f, h * 0.03f, 0.98f, h * 0.97f);
            c.L = 2;
            foreach (var (x, y, r) in new[] { (0.15f, 0.85f, 0.15f), (0.45f, 0.9f, 0.14f), (0.8f, 0.84f, 0.16f) }) c.Disc(139, x, h * y, r, h * 0.16f, 8);
            c.Rect(20, 0.13f, h * 0.03f, 0.19f, h * 0.7f);
            c.Rect(20, 0.77f, h * 0.03f, 0.83f, h * 0.68f);
            c.Rect(105, 0.02f, h * 0.03f, 0.98f, h * 0.12f);
            c.L = 3;
            c.Disc(188, 0.45f, h * 0.3f, 0.12f, h * 0.15f, 8);
            c.Disc(188, 0.58f, h * 0.38f, 0.06f, -1, 8);
            foreach (var (x, y) in new[] { (0.3f, 0.66f), (0.62f, 0.72f), (0.9f, 0.56f) }) c.Disc(244, x, h * y, 0.03f, -1, 6);
        },
        CpArt = c => { c.Light = 0.45f; c.Rect(103, 0, 0, 1, 0.05f); c.Rect(103, 0.49f, 0, 0.51f, c.Ht); },
    };

    // ---- 44: Mosquibee Swarm. The curved cabinet in honey yellow, bold black stripes across its sides and a giant mosquibee on them, its
    // swarm behind; "BZZ" on the marquee; the screen upright: the swarm over the swatter
    private static CabLook CabMosquibeeLook() => new()
    {
        Generic = CabMosquibee, Name = "Mosquibee Swarm's cabinet", Style = CabCurved, W = 760, D = 860, H = 2000, Portrait = true, Buttons = 3,
        Side = new(104, 0.6f), Inside = new(101, 0.6f), Mould = new(50, 0.5f), Front = new(50, 0.6f), Top = new(104, 0.6f),
        Cp = new(50, 0.55f), CpEdge = new(104, 0.6f), Trim = new(104, 0.6f), Strip = 245,
        MarqueeBack = 48, Title = new[] { "BZZ" }, TitleInk = new[] { 245 }, TitleShadow = 85, TitlePx = 40,
        ButtonInk = new[] { 245, 74, 245 }, Ball = new(49, 0.5f), Lamp = 244,
        SideArt = s =>
        {
            // a broad black stripe at the foot and one over the top
            s.Light = 0.3f;
            s.L = 1;
            s.Band(49, -700, 100, 600, 400, 150);
            s.Band(49, -700, 1700, 600, 1950, 150);
            // the mosquibee climbing forward: its two wings back over it, the abdomen striped yellow, the thorax, the head with its great
            // red eye, the proboscis, two legs, the stinger
            s.Light = -1;
            s.L = 2;
            CabOval(s, 207, -200, 1315, 195, 80, 132, 10);
            s.L = 3;
            CabOval(s, 175, -95, 1350, 182, 72, 98, 10);
            s.Light = 0.3f;
            s.L = 4;
            CabOval(s, 49, -230, 830, 230, 140, 55, 12);
            s.Disc(49, -70, 1060, 115, -1, 10);
            s.Disc(49, 30, 1170, 85, -1, 10);
            s.Band(49, 90, 1130, 170, 980, 40);
            s.Band(49, -60, 960, -20, 760, 40);
            s.Band(49, -120, 950, -130, 740, 40);
            s.Tri(49, -362 - 25, 642 + 17, -362 + 25, 642 - 17, -362 - 63, 642 - 90);
            s.Light = -1;
            s.L = 5;
            CabOvalBands(s, 245, -230, 830, 230, 140, 55, 12, 64, -0.3f, 0.25f);
            s.Disc(74, 55, 1195, 44, -1, 8);
        },
        ScreenArt = c =>
        {
            var h = c.Ht;
            c.Rect(168, 0.02f, h * 0.02f, 0.98f, h * 0.98f);
            c.L = 2;
            foreach (var (x, y) in new[] { (0.25f, 0.84f), (0.7f, 0.78f), (0.45f, 0.62f), (0.22f, 0.44f) })
            {
                c.Disc(245, x, h * y, 0.1f, 0.075f, 6);
                c.L = 3;
                c.Rect(48, x - 0.02f, h * y - 0.075f, x + 0.03f, h * y + 0.075f);
                c.L = 2;
            }
            c.Disc(74, 0.66f, h * 0.24f, 0.14f, 0.11f, 8);
            c.Rect(61, 0.64f, h * 0.02f, 0.68f, h * 0.13f);
        },
        CpArt = c => { c.Light = 0.3f; for (var k = 0; k < 5; k++) c.Quad(104, 0.05f + k * 0.2f, 0, 0.13f + k * 0.2f, 0, 0.18f + k * 0.2f, c.Ht, 0.1f + k * 0.2f, c.Ht); },
    };

    // ---- 45: Esmer Empire. Teal blue, its moulding sea green; on its sides an Esmer warship darting forward under a ringed violet world,
    // the empire's eye in its triangle below; the marquee the eye between two ships; the screen the armada
    private static CabLook CabEsmerLook() => new()
    {
        Generic = CabEsmer, Name = "Esmer Empire's cabinet", Style = CabClassic, W = 720, D = 860, H = 1950, Buttons = 3,
        Side = new(165, 0.85f), Inside = new(165, 0.6f), Mould = new(155, 0.4f), Front = new(166, 0.8f), Top = new(167, 0.75f),
        Cp = new(196, 0.6f), CpEdge = new(155, 0.4f), Trim = new(155, 0.4f), Strip = 175,
        MarqueeBack = 196, ButtonInk = new[] { 174, 142, 175 }, Ball = new(155, 0.4f), Lamp = 142,
        SideArt = s =>
        {
            s.Light = 0.45f;
            s.L = 1;
            s.Rect(169, -600, 30, 400, 130);
            s.Rect(167, -600, 180, 400, 240);
            s.Light = -1;
            s.Disc(1, -330, 1690, 230, -1, 14);
            s.Light = 0.4f;
            s.L = 2;
            s.Band(218, -700, 1540, 60, 1820, 50);
            // the warship: its dart, its fin, the glow of its engine
            s.L = 2;
            s.Light = 0.45f;
            s.Poly(186, new(-430, 1010), new(170, 1150), new(-430, 1290));
            s.L = 3;
            s.Poly(184, new(-380, 1290), new(-160, 1190), new(-300, 1380));
            s.Light = -1;
            s.Disc(174, -420, 1150, 60, -1, 8);
            // the empire's eye
            s.L = 2;
            s.Light = 0.45f;
            s.Tri(137, -360, 370, 110, 370, -125, 800);
            s.Light = -1;
            s.L = 3;
            CabOval(s, 48, -125, 520, 100, 60, 0, 10);
            s.L = 4;
            s.Disc(174, -125, 520, 36, -1, 8);
        },
        MarqueeArt = c =>
        {
            var h = c.Ht;
            c.Tri(141, 0.34f, h * 0.12f, 0.66f, h * 0.12f, 0.5f, h * 0.9f);
            c.L = 2;
            CabOval(c, 48, 0.5f, h * 0.4f, 0.09f, h * 0.15f, 0, 10);
            c.L = 3;
            c.Disc(174, 0.5f, h * 0.4f, 0.035f, -1, 8);
            c.L = 2;
            c.Poly(187, new(0.04f, h * 0.35f), new(0.28f, h * 0.5f), new(0.04f, h * 0.65f));
            c.Poly(187, new(0.96f, h * 0.35f), new(0.72f, h * 0.5f), new(0.96f, h * 0.65f));
        },
        ScreenArt = c =>
        {
            var h = c.Ht;
            c.Rect(195, 0.02f, h * 0.02f, 0.98f, h * 0.98f);
            c.L = 2;
            c.Disc(1, 0.82f, h * 0.18f, 0.2f, -1, 12);
            foreach (var (x, y) in new[] { (0.2f, 0.8f), (0.45f, 0.62f), (0.25f, 0.44f) }) c.Poly(141, new(x, h * y), new(x + 0.2f, h * (y + 0.07f)), new(x + 0.2f, h * (y - 0.07f)));
            c.Rect(175, 0.55f, h * 0.79f, 0.75f, h * 0.82f);
            c.Poly(61, new(0.92f, h * 0.55f), new(0.74f, h * 0.48f), new(0.74f, h * 0.62f));
        },
        CpArt = c => { c.Light = 0.4f; c.Rect(155, 0, 0, 1, 0.06f); },
    };

    // ---- 46: Funfrock's Fortress. A widebody in dark red and steel; on its sides the fortress (its wall, its towers, their windows lit),
    // a searchlight sweeping the sky, Funfrock's emblem -- his F in a black roundel ringed in yellow; "FF" on the marquee between
    // battlements; on the screen the fortress at night under the sights; two light guns
    private static CabLook CabFunfrockLook() => new()
    {
        Generic = CabFunfrock, Name = "Funfrock's Fortress's cabinet", Style = CabWide, W = 900, D = 880, H = 1880, Players = 2,
        Controls = CabControls.Guns,
        Side = new(68, 0.75f), Inside = new(67, 0.6f), Mould = new(57, 0.5f), Front = new(52, 0.75f), Top = new(53, 0.75f),
        Cp = new(52, 0.7f), CpEdge = new(57, 0.5f), Trim = new(57, 0.5f), Strip = 109, RoundSpeakers = false,
        MarqueeBack = 48, Title = new[] { "FF" }, TitleInk = new[] { 244 }, TitleShadow = 72, TitlePx = 44,
        Ball = new(86, 0.5f), Lamp = 244,
        SideArt = s =>
        {
            s.Light = -1;
            s.L = 1;
            s.Quad(109, -330, 1180, -250, 1180, 300, 1900, 60, 1900);
            s.Light = 0.45f;
            s.L = 2;
            s.Rect(54, -480, 0, 300, 560);
            for (var k = 0; k < 5; k++) s.Rect(54, -460 + k * 150, 560, -380 + k * 150, 640);
            s.L = 3;
            s.Rect(53, -420, 0, -240, 1180);
            s.Rect(53, 40, 0, 200, 860);
            foreach (var (z0, z1, y) in new[] { (-420f, -240f, 1180f), (40f, 200f, 860f) })
                for (var k = 0; k < 2; k++) s.Rect(53, z0 + k * 120, y, z0 + k * 120 + 60, y + 80);
            s.Light = -1;
            s.L = 4;
            foreach (var (z, y) in new[] { (-350f, 980f), (-350f, 760f), (100f, 680f), (-160f, 300f), (60f, 300f) }) s.Rect(244, z - 22, y - 36, z + 22, y + 36);
            // the emblem
            s.L = 2;
            s.Disc(244, -150, 1520, 200, -1, 14);
            s.L = 3;
            s.Disc(48, -150, 1520, 170, -1, 14);
            s.L = 4;
            s.TextBoth(74, "F", 44, -150, 1520 - 3.5f * 44);
        },
        MarqueeArt = c =>
        {
            var h = c.Ht;
            foreach (var x0 in new[] { 0.0f, 0.84f })
            {
                c.Rect(56, x0 + 0.02f, 0, x0 + 0.14f, h * 0.5f);
                c.Rect(56, x0 + 0.02f, h * 0.5f, x0 + 0.06f, h * 0.62f);
                c.Rect(56, x0 + 0.1f, h * 0.5f, x0 + 0.14f, h * 0.62f);
                c.L = 2;
                c.Rect(244, x0 + 0.06f, h * 0.22f, x0 + 0.1f, h * 0.38f);
                c.L = 1;
            }
        },
        ScreenArt = c =>
        {
            var h = c.Ht;
            c.Rect(197, 0.02f, h * 0.02f, 0.98f, h * 0.98f);
            c.L = 2;
            c.Rect(56, 0.02f, h * 0.02f, 0.98f, h * 0.4f);
            c.Rect(55, 0.15f, h * 0.4f, 0.35f, h * 0.75f);
            for (var k = 0; k < 6; k++) c.Rect(56, 0.04f + k * 0.16f, h * 0.4f, 0.12f + k * 0.16f, h * 0.48f);
            c.L = 3;
            foreach (var (x, y) in new[] { (0.25f, 0.6f), (0.6f, 0.25f), (0.82f, 0.25f) }) c.Rect(244, x - 0.03f, h * (y - 0.05f), x + 0.03f, h * (y + 0.05f));
            c.L = 4;
            c.Rect(74, 0.58f, h * 0.48f, 0.62f, h * 0.74f);
            c.Rect(74, 0.48f, h * 0.59f, 0.72f, h * 0.63f);
        },
        CpArt = c => { c.Light = 0.45f; c.Rect(68, 0, 0, 1, 0.07f); },
    };

    // ---- 47: Clover Quest. A slim white cabinet, its moulding and kick green; on its sides a four-leaf clover under a rainbow, gold
    // coins at its foot; the marquee the clover on green; on the screen the quest's map
    private static CabLook CabCloverLook() => new()
    {
        Generic = CabClover, Name = "Clover Quest's cabinet", Style = CabSlim, W = 640, D = 820, H = 1960,
        Side = new(59, 0.4f), Inside = new(57, 0.4f), Mould = new(135, 0.65f), Front = new(135, 0.75f), Top = new(59, 0.4f),
        Cp = new(135, 0.65f), CpEdge = new(59, 0.4f), Trim = new(135, 0.65f), Strip = 143,
        MarqueeBack = 137, ButtonInk = new[] { 142, 244 }, Ball = new(135, 0.6f), Lamp = 142,
        SideArt = s =>
        {
            s.Light = 0.45f;
            s.L = 1;
            CabArcBand(s, 73, -60, 1180, 470, 10, 170, 64, 5);
            CabArcBand(s, 105, -60, 1180, 406, 10, 170, 64, 5);
            CabArcBand(s, 201, -60, 1180, 342, 10, 170, 64, 5);
            // the clover: four leaves of two lobes each, its stem (under them)
            CabRibbon(s, 133, 48, new(-80, 820), new(-40, 520), new(40, 260));
            s.L = 2;
            for (var l = 0; l < 4; l++)
            {
                var a = (45 + 90 * l) * MathF.PI / 180;
                Vector2 d = new(MathF.Cos(a), MathF.Sin(a)), n = new(-d.Y, d.X), c0 = new(-80, 820);
                var tip = c0 + d * 200;
                s.Disc(135, tip.X + n.X * 60, tip.Y + n.Y * 60, 80, -1, 6);
                s.Disc(135, tip.X - n.X * 60, tip.Y - n.Y * 60, 80, -1, 6);
                s.Poly(135, c0, tip + n * 120 + d * 10, tip - n * 120 + d * 10);
            }
            s.L = 3;
            s.Disc(137, -80, 820, 50, -1, 6);
            // the coins
            s.Light = -1;
            s.L = 2;
            foreach (var (z, y) in new[] { (-260f, 170f), (100f, 200f) })
            {
                s.Disc(107, z, y, 70, -1, 8);
                s.L = 3;
                s.Disc(105, z, y, 44, -1, 6);
                s.L = 2;
            }
        },
        MarqueeArt = c =>
        {
            var h = c.Ht;
            for (var l = 0; l < 4; l++)
            {
                var a = (45 + 90 * l) * MathF.PI / 180;
                c.Disc(142, 0.5f + 0.075f * MathF.Cos(a), h * 0.55f + 0.075f * MathF.Sin(a), 0.06f, -1, 8);
            }
            c.L = 2;
            c.Band(134, 0.5f, h * 0.5f, 0.56f, h * 0.05f, 0.02f);
            foreach (var x in new[] { 0.15f, 0.85f })
            {
                c.Disc(107, x, h * 0.5f, 0.08f, -1, 10);
                c.L = 3;
                c.Disc(105, x, h * 0.5f, 0.05f, -1, 8);
                c.L = 2;
            }
        },
        ScreenArt = c =>
        {
            var h = c.Ht;
            c.Rect(136, 0.02f, h * 0.02f, 0.98f, h * 0.98f);
            c.L = 2;
            CabRibbon(c, 41, 0.07f, new(0.05f, h * 0.2f), new(0.35f, h * 0.35f), new(0.5f, h * 0.7f), new(0.9f, h * 0.8f));
            foreach (var (x, y) in new[] { (0.15f, 0.7f), (0.75f, 0.35f), (0.85f, 0.15f), (0.3f, 0.82f) }) c.Disc(133, x, h * y, 0.08f, -1, 8);
            c.L = 3;
            c.Disc(142, 0.62f, h * 0.55f, 0.05f, -1, 6);
            c.Disc(107, 0.9f, h * 0.8f, 0.05f, -1, 6);
            c.Disc(74, 0.35f, h * 0.35f, 0.04f, -1, 6);
        },
        CpArt = c => { c.Light = 0.4f; c.Rect(59, 0, 0, 1, 0.06f); },
    };

    // ---- 48: Burrow Bound (the arcade's own, ARCGAMES/MINE.CPP). The curved cabinet in rust, black in front, gold moulding; on its sides
    // the Wannies' mine: the lava river at the foot with a raft on it, the rails and a wagon of stones over it, the rock wall at the top
    // and a burrow in it, its lamp lit and two eyes shining inside; on the marquee the row of burrows over the lava; the screen upright:
    // the game's own lanes, the burrows, the lava with its rafts, the ledge, the rails with their wagons, the boardwalk and the wannie
    private static CabLook CabWannieLook() => new()
    {
        Generic = CabWannie, Name = "Burrow Bound's cabinet", Style = CabCurved, W = 760, D = 860, H = 2040, Portrait = true,
        Side = new(84, 0.7f), Inside = new(83, 0.6f), Mould = new(106, 0.45f), Front = new(50, 0.6f), Top = new(85, 0.7f),
        Cp = new(50, 0.55f), CpEdge = new(106, 0.45f), Trim = new(106, 0.45f), Strip = 243,
        MarqueeBack = 227,
        ButtonInk = new[] { 243, 74 }, Ball = new(106, 0.45f), Lamp = 243,
        SideArt = s =>
        {
            // (every point counts twice, once on each board: the body's 1100 points)
            // the lava, glowing
            s.Light = -1;
            s.L = 1;
            s.Rect(242, -720, 0, 720, 420);
            s.L = 2;
            foreach (var (z, y, w) in new[] { (-520f, 110f, 320f), (-60f, 280f, 420f), (380f, 120f, 300f) }) s.Disc(244, z, y, w / 2, 30, 6);
            // the raft on it: three logs and a cross-plank
            s.Light = 0.45f;
            s.L = 3;
            foreach (var y in new[] { 150f, 205f, 260f }) s.Band(102, -380, y, 60, y, 50);
            s.L = 4;
            s.Rect(98, -180, 125, -144, 290);
            // the rock floor and the rails
            s.L = 1;
            s.Rect(227, -720, 420, 720, 1120);
            s.L = 2;
            foreach (var z in new[] { -520f, 330f, 560f }) s.Rect(100, z - 26, 560, z + 26, 760);
            s.L = 3;
            foreach (var y in new[] { 600f, 720f }) s.Band(59, -720, y, 720, y, 22);
            // a wagon of stones on them
            s.L = 4;
            s.Quad(101, -300, 700, 120, 700, 160, 960, -340, 960);
            s.L = 5;
            s.Rect(99, -320, 900, 140, 940);
            s.Disc(229, -170, 990, 90, 60, 6);
            s.Disc(231, 20, 995, 80, 55, 6);
            s.Disc(49, -220, 690, 62, -1, 8);
            s.Disc(49, 40, 690, 62, -1, 8);
            // the rock wall and its burrow, its lamp lit and two eyes inside
            s.L = 1;
            s.Rect(230, -720, 1120, 720, 2100);
            s.L = 3;
            s.Rect(48, -270, 1140, 110, 1420);
            s.Disc(48, -80, 1420, 190, 170, 10);
            s.Light = -1;
            s.L = 4;
            s.Disc(245, -150, 1380, 24, 34, 4);
            s.Disc(245, -10, 1380, 24, 34, 4);
            s.L = 3;
            s.Disc(243, -80, 1720, 70, -1, 8);
            s.L = 4;
            s.Disc(245, -80, 1720, 38, -1, 6);
        },
        MarqueeArt = c =>
        {
            var h = c.Ht;
            c.Rect(242, 0, 0, 1, h * 0.28f);
            c.L = 2;
            c.Disc(244, 0.5f, h * 0.14f, 0.3f, h * 0.05f, 6);
            for (var k = 0; k < 5; k++)
            {
                var x = 0.1f + 0.2f * k;
                c.Rect(48, x - 0.06f, h * 0.36f, x + 0.06f, h * 0.62f);
                c.Disc(48, x, h * 0.62f, 0.06f, h * 0.12f, 6);
            }
            c.L = 3;
            c.Disc(245, 0.48f, h * 0.55f, 0.01f, h * 0.03f, 4);
            c.Disc(245, 0.52f, h * 0.55f, 0.01f, h * 0.03f, 4);
        },
        ScreenArt = c =>
        {
            var h = c.Ht;
            c.Rect(48, 0.02f, h * 0.02f, 0.98f, h * 0.98f);
            c.L = 2;
            c.Rect(100, 0.02f, h * 0.02f, 0.98f, h * 0.1f);
            c.Rect(51, 0.02f, h * 0.1f, 0.98f, h * 0.44f);
            c.Rect(57, 0.02f, h * 0.44f, 0.98f, h * 0.5f);
            c.Rect(242, 0.02f, h * 0.5f, 0.98f, h * 0.82f);
            c.Rect(229, 0.02f, h * 0.82f, 0.98f, h * 0.98f);
            c.L = 3;
            foreach (var r in new[] { 0.2f, 0.32f }) c.Rect(59, 0.02f, h * r, 0.98f, h * (r + 0.006f));
            foreach (var (x, y) in new[] { (0.25f, 0.2f), (0.7f, 0.2f), (0.45f, 0.32f) }) c.Rect(101, x - 0.06f, h * (y + 0.006f), x + 0.06f, h * (y + 0.05f));
            foreach (var (x, y, w) in new[] { (0.3f, 0.55f, 0.3f), (0.7f, 0.65f, 0.35f), (0.35f, 0.74f, 0.3f) }) c.Rect(102, x - w / 2, h * y, x + w / 2, h * (y + 0.04f));
            for (var k = 0; k < 5; k++) c.Rect(48, 0.09f + 0.18f * k, h * 0.84f, 0.19f + 0.18f * k, h * 0.93f);
            c.L = 4;
            c.Disc(214, 0.5f, h * 0.07f, 0.035f, h * 0.025f, 6);
        },
        CpArt = c => { c.Light = 0.45f; c.Rect(106, 0, 0, 1, 0.06f); },
    };

    // ---- 49: Dinofly Skies. Sky blue, white moulding, white kick; on its sides a green dinofly soaring between big clouds, the sun over
    // it; "SKY" on the marquee; the screen upright: the dinofly over the clouds
    private static CabLook CabDinoflyLook() => new()
    {
        Generic = CabDinofly, Name = "Dinofly Skies's cabinet", Style = CabClassic, W = 760, D = 860, H = 1920, Portrait = true,
        Side = new(199, 0.75f), Inside = new(198, 0.6f), Mould = new(60, 0.3f), Front = new(59, 0.4f), Top = new(200, 0.7f),
        Cp = new(59, 0.4f), CpEdge = new(199, 0.75f), Trim = new(59, 0.4f), Strip = 207,
        MarqueeBack = 202, Title = new[] { "SKY" }, TitleInk = new[] { 62 }, TitleShadow = 196, TitlePx = 40,
        ButtonInk = new[] { 62, 243 }, Ball = new(88, 0.4f), Lamp = 243,
        SideArt = s =>
        {
            s.Light = -1;
            s.L = 1;
            s.Disc(244, -320, 1740, 120, -1, 12);
            s.Light = 0.2f;
            foreach (var (z, y, k) in new[] { (-250f, 420f, 1f), (-280f, 1420f, 0.8f), (60f, 1760f, 0.7f) })
            {
                s.Disc(205, z, y, 150 * k, 100 * k, 8);
                s.Disc(205, z + 150 * k, y - 20 * k, 110 * k, 80 * k, 8);
                s.Disc(205, z - 150 * k, y - 30 * k, 100 * k, 70 * k, 8);
            }
            // the dinofly: wings, body, tail, head, beak, eye
            s.Light = 0.45f;
            s.L = 2;
            s.Tri(138, -150, 950, -320, 1380, 40, 1010);
            s.Tri(136, -150, 880, -330, 560, 20, 860);
            s.L = 3;
            CabOval(s, 137, -100, 920, 210, 80, 12, 10);
            CabRibbon(s, 137, 50, new(-280, 860), new(-400, 800), new(-460, 700));
            s.Disc(137, 130, 990, 74, -1, 10);
            s.Light = -1;
            s.L = 4;
            s.Tri(243, 180, 1020, 300, 980, 190, 950);
            s.Disc(48, 150, 1010, 16, -1, 6);
        },
        MarqueeArt = c =>
        {
            var h = c.Ht;
            c.Disc(206, 0.16f, h * 0.4f, 0.13f, h * 0.24f, 8);
            c.Disc(206, 0.84f, h * 0.6f, 0.13f, h * 0.24f, 8);
        },
        ScreenArt = c =>
        {
            var h = c.Ht;
            c.Rect(203, 0.02f, h * 0.5f, 0.98f, h * 0.98f);
            c.Rect(201, 0.02f, h * 0.02f, 0.98f, h * 0.5f);
            c.L = 2;
            foreach (var (x, y) in new[] { (0.28f, 0.84f), (0.72f, 0.6f), (0.3f, 0.12f) }) c.Disc(61, x, h * y, 0.2f, 0.08f, 8);
            c.L = 3;
            c.Tri(140, 0.5f, h * 0.3f, 0.3f, h * 0.18f, 0.5f, h * 0.24f);
            c.Tri(140, 0.5f, h * 0.3f, 0.7f, h * 0.18f, 0.5f, h * 0.24f);
            CabOval(c, 137, 0.5f, h * 0.24f, 0.04f, 0.1f, 0, 8);
            c.Tri(243, 0.47f, h * 0.32f, 0.53f, h * 0.32f, 0.5f, h * 0.36f);
            foreach (var (x, y) in new[] { (0.3f, 0.7f), (0.7f, 0.82f) }) c.Disc(74, x, h * y, 0.05f, -1, 6);
        },
        CpArt = c => { c.Light = 0.6f; c.Rect(199, 0, 0, 1, 0.06f); },
    };

    // ---- 50: Zeelich Zap. A black widebody, cyan moulding; on its sides lightning bolts in yellow and cyan crack down past the ringed
    // violet world of Zeelich; "ZAP" on the marquee; on the screen the bolt among the enemies; two players
    private static CabLook CabZeelichLook() => new()
    {
        Generic = CabZeelich, Name = "Zeelich Zap's cabinet", Style = CabWide, W = 940, D = 880, H = 1900, Players = 2,
        Side = new(49, 0.6f), Inside = new(49, 0.5f), Mould = new(171, 0.4f), Front = new(49, 0.6f), Top = new(50, 0.6f),
        Cp = new(49, 0.5f), CpEdge = new(171, 0.4f), Trim = new(171, 0.4f), Strip = 175,
        MarqueeBack = 48, Title = new[] { "ZAP" }, TitleInk = new[] { 245 }, TitleShadow = 1, TitlePx = 48,
        ButtonInk = new[] { 245, 174 }, Ball = new(171, 0.4f), Lamp = 174,
        SideArt = s =>
        {
            s.Light = -1;
            s.L = 1;
            s.Disc(1, -270, 1480, 250, -1, 14);
            s.Light = 0.35f;
            s.L = 2;
            s.Band(219, -640, 1330, 120, 1640, 50);
            s.Light = -1;
            s.L = 3;
            CabRibbon(s, 245, 80, new(60, 1300), new(-110, 940), new(60, 900), new(-170, 340), new(-120, 20));
            CabRibbon(s, 174, 60, new(-430, 1080), new(-300, 780), new(-390, 740), new(-250, 380));
            s.L = 2;
            foreach (var (z, y) in new[] { (-380f, 1850f), (110f, 1100f), (-60f, 1820f), (180f, 620f), (-420f, 300f) }) s.Star(62, z, y, 48, 14, 4);
        },
        ScreenArt = c =>
        {
            var h = c.Ht;
            c.Rect(48, 0.02f, h * 0.02f, 0.98f, h * 0.98f);
            c.L = 2;
            c.Disc(1, 0.2f, h * 0.78f, 0.13f, -1, 10);
            CabRibbon(c, 245, 0.05f, new(0.55f, h * 0.95f), new(0.45f, h * 0.6f), new(0.58f, h * 0.55f), new(0.48f, h * 0.1f));
            foreach (var (x, y) in new[] { (0.78f, 0.75f), (0.85f, 0.4f), (0.25f, 0.35f) }) c.Quad(174, x, h * (y - 0.08f), x + 0.06f, h * y, x, h * (y + 0.08f), x - 0.06f, h * y);
        },
        CpArt = c => { c.Light = 0.4f; c.Rect(171, 0, 0, 1, 0.05f); c.Rect(171, 0.49f, 0, 0.51f, c.Ht); },
    };

    // ---- 51: Kash Gobbler (the arcade's own, ARCGAMES/MAZE.CPP). A slim cabinet in the School of Magic's night blue, gold moulding; on its
    // sides the sphero (his round body, his snout and his tuft) after a row of kashes, the school's green ghost in its pointed hood after
    // him, the maze's walls at the foot; on the marquee the sphero and his kashes; the screen upright: a hall of the maze, its kashes, the
    // sphero and a ghost
    private static CabLook CabGobblerLook() => new()
    {
        Generic = CabGobbler, Name = "Kash Gobbler's cabinet", Style = CabSlim, W = 660, D = 820, H = 1980, Portrait = true,
        Side = new(194, 0.8f), Inside = new(193, 0.6f), Mould = new(105, 0.6f), Front = new(194, 0.8f), Top = new(195, 0.8f),
        Cp = new(50, 0.55f), CpEdge = new(105, 0.6f), Trim = new(105, 0.6f), Strip = 111,
        MarqueeBack = 193, ButtonInk = new[] { 107, 73 }, Ball = new(105, 0.5f), Lamp = 107,
        SideArt = s =>
        {
            // (every point counts twice, once on each board: the body's 1100 points)
            s.Light = -1;
            s.L = 1;
            foreach (var (z0, y0, z1, y1) in new[] { (-400f, 300f, 250f, 330f), (-400f, 180f, -40f, 210f), (60f, 180f, 250f, 210f) }) s.Rect(182, z0, y0, z1, y1);
            CabSphero(s, -250, 1300, 160, true);
            s.L = 2;
            foreach (var z in new[] { 70f, 190f })
            {
                s.Disc(104, z, 1290, 50, -1, 8);
                s.L = 3;
                s.Disc(107, z, 1290, 30, -1, 6);
                s.L = 2;
            }
            CabGhost(s, -180, 520, 280, 135, 244);
        },
        MarqueeArt = c =>
        {
            var h = c.Ht;
            CabSphero(c, 0.22f, h * 0.48f, h * 0.32f, true);
            c.L = 2;
            foreach (var x in new[] { 0.5f, 0.64f, 0.78f, 0.92f }) c.Disc(107, x, h * 0.48f, h * 0.11f, -1, 6);
        },
        ScreenArt = c =>
        {
            var h = c.Ht;
            c.Rect(193, 0.02f, h * 0.02f, 0.98f, h * 0.98f);
            c.L = 2;
            foreach (var (x0, y0, x1, y1) in new[] { (0.06f, 0.06f, 0.94f, 0.08f), (0.06f, 0.92f, 0.94f, 0.94f), (0.06f, 0.08f, 0.08f, 0.92f), (0.92f, 0.08f, 0.94f, 0.92f), (0.3f, 0.42f, 0.7f, 0.44f), (0.3f, 0.56f, 0.7f, 0.58f) })
                c.Rect(183, x0, h * y0, x1, h * y1);
            foreach (var y in new[] { 0.2f, 0.75f })
                foreach (var x in new[] { 0.45f, 0.6f, 0.75f, 0.85f })
                    c.Rect(107, x - 0.012f, h * y - 0.012f, x + 0.012f, h * y + 0.012f);
            c.L = 3;
            CabSphero(c, 0.26f, h * 0.2f, 0.05f, false);
            CabGhost(c, 0.62f, h * 0.7f, 0.12f, 73, -1);
        },
        CpArt = c => { c.Light = 0.45f; c.Rect(105, 0, 0, 1, 0.06f); },
    };

    // A sphero facing right, as LBA's are: his round teal body on two short legs, his snout out in front with his mouth open under it,
    // the orange tuft on his crown and his eye (detail: the tuft, the legs and the eye; without, for the screen's small one)
    private static void CabSphero(CabCanvas c, float x, float y, float r, bool detail)
    {
        var l = c.L;
        if (detail)
        {
            foreach (var dx in new[] { -0.35f, 0.25f }) c.Rect(165, x + r * dx - r * 0.13f, y - r * 1.2f, x + r * dx + r * 0.13f, y - r * 0.7f);
            c.L = l + 1;
        }
        c.Disc(167, x, y, r, -1, detail ? 12 : 8);
        c.L = l + 2;
        c.Tri(169, x + r * 0.7f, y + r * 0.35f, x + r * 0.75f, y - r * 0.25f, x + r * 1.75f, y + r * 0.1f);
        c.Tri(48, x + r * 0.62f, y - r * 0.3f, x + r * 1.25f, y - r * 0.15f, x + r * 0.7f, y - r * 0.65f);
        if (detail)
        {
            c.Tri(242, x - r * 0.25f, y + r * 0.9f, x + r * 0.2f, y + r * 0.95f, x - r * 0.45f, y + r * 1.6f);
            c.Disc(246, x + r * 0.35f, y + r * 0.45f, r * 0.18f, -1, 6);
            c.L = l + 3;
            c.Disc(48, x + r * 0.42f, y + r * 0.45f, r * 0.08f, -1, 4);
        }
        c.L = l;
    }

    // The School of Magic's ghost: its hood rising to two points, wider to its ragged hem; its eyes when eye >= 0 (x, y its hem's middle, h its height)
    private static void CabGhost(CabCanvas c, float x, float y, float h, int ink, int eye)
    {
        var l = c.L;
        float w = h * 0.5f, top = y + h * 0.78f;
        c.L = l + 1;
        c.Quad(ink, x - w * 0.55f, top, x + w * 0.55f, top, x + w, y, x - w, y);
        c.Tri(ink, x - w * 0.55f, top, x - w * 0.15f, top, x - w * 0.6f, y + h);
        c.Tri(ink, x + w * 0.15f, top, x + w * 0.55f, top, x + w * 0.6f, y + h);
        foreach (var k in new[] { -0.66f, 0f, 0.66f }) c.Tri(ink, x + w * (k - 0.34f), y, x + w * (k + 0.34f), y, x + w * k, y - h * 0.14f);
        if (eye >= 0)
        {
            c.L = l + 2;
            foreach (var dx in new[] { -0.22f, 0.22f }) c.Disc(eye, x + w * dx, y + h * 0.6f, h * 0.06f, -1, 4);
        }
        c.L = l;
    }

    // ---- 52: Magic Ball Mania. The curved cabinet in violet grey, its moulding pink; on its sides the magic ball blazing at the top of
    // its bounces (a pink trail), the bricks it breaks at the foot, sparkles; a glowing violet marquee with the ball on it; on the screen
    // the wall of bricks over the paddle; a trackball
    private static CabLook CabMagicBallLook() => new()
    {
        Generic = CabMagicBall, Name = "Magic Ball Mania's cabinet", Style = CabCurved, W = 720, D = 860, H = 2000, Controls = CabControls.Trackball,
        Side = new(214, 0.75f), Inside = new(213, 0.6f), Mould = new(75, 0.35f), Front = new(213, 0.75f), Top = new(215, 0.7f),
        Cp = new(50, 0.55f), CpEdge = new(75, 0.35f), Trim = new(75, 0.35f), Strip = 79,
        MarqueeBack = 1, ButtonInk = new[] { 78, 245 }, Ball = new(104, 0.5f), Lamp = 78,
        SideArt = s =>
        {
            s.Light = 0.45f;
            s.L = 1;
            int[] bricks = { 73, 105, 201 };
            for (var r = 0; r < 2; r++)
                for (var k = 0; k < 5; k++)
                    s.Rect(bricks[(r + k) % 3], -440 + k * 150 + r * 75, 60 + r * 80, -310 + k * 150 + r * 75, 130 + r * 80);
            s.Light = -1;
            CabRibbon(s, 78, 46, new(-390, 330), new(-200, 1050), new(-20, 520), new(120, 1350));
            s.L = 2;
            foreach (var (z, y) in new[] { (-200f, 1050f), (-20f, 520f) }) s.Disc(243, z, y, 70, -1, 10);
            s.Disc(243, -80, 1520, 190, -1, 14);
            s.L = 3;
            s.Disc(245, -130, 1580, 90, -1, 10);
            s.L = 4;
            s.Disc(246, -160, 1620, 36, -1, 8);
            s.L = 3;
            foreach (var (z, y) in new[] { (-380f, 1780f), (160f, 1700f), (-360f, 1250f), (200f, 900f) }) s.Star(246, z, y, 60, 14, 4);
        },
        MarqueeArt = c =>
        {
            var h = c.Ht;
            c.Disc(243, 0.5f, h * 0.5f, 0.17f, -1, 14);
            foreach (var x in new[] { 0.16f, 0.84f }) c.Disc(78, x, h * 0.45f, 0.08f, -1, 10);
            c.L = 2;
            c.Disc(245, 0.46f, h * 0.58f, 0.08f, -1, 10);
            c.L = 3;
            c.Disc(246, 0.44f, h * 0.64f, 0.03f, -1, 6);
        },
        ScreenArt = c =>
        {
            var h = c.Ht;
            c.Rect(48, 0.02f, h * 0.02f, 0.98f, h * 0.98f);
            int[] inks = { 74, 107, 141, 203 };
            c.L = 2;
            for (var r = 0; r < 4; r++)
                for (var k = 0; k < 5; k++)
                    c.Rect(inks[r], 0.05f + k * 0.185f, h * (0.82f - r * 0.1f), 0.21f + k * 0.185f, h * (0.9f - r * 0.1f));
            c.Rect(61, 0.38f, h * 0.06f, 0.62f, h * 0.12f);
            c.Disc(245, 0.55f, h * 0.3f, 0.04f, -1, 8);
        },
        CpArt = c => { c.Light = 0.35f; c.Rect(75, 0, 0, 1, 0.06f); },
    };

    // ---- 53: the twin sit-down racer, Twinsun Grand Prix. At the back (-z) the screen pod: its side boards in racing livery (a white
    // stripe and a red one sweeping up them, the number 1 in its roundel, chequers along the foot), its two screens side by side deep in
    // their bezels under the hood -- a chequered band along the hood's front, the light strip under it -- the header over all lit with
    // "TWINSUN" in big letters; its foot's speakers and coin door. Before it the platform (chequers along its front), on it each player's
    // steering wheel on its column out of the pod's dash, the gear lever beside it, the pedals, and the bucket seat facing the screens
    private static Body CabBuildRacer(byte[] header)
    {
        var m = new CarMesh("the arcade's twin racer, Twinsun Grand Prix", new[] { -1 }) { Limit = 1100 };
        const float half = RacerWide / 2, zb = -RacerDeep / 2, zf = RacerDeep / 2, h = RacerTall, inner = half - CabBoard, plat = 130;
        Finish livery = new(197, 0.85f), liveryIn = new(196, 0.6f), mould = new(58, 0.5f), dark = new(49, 0.5f), bezel = new(48, 0.45f),
            steel = new(55, 0.75f), front = new(197, 0.85f), seatRed = new(70, 0.65f), seatBlue = new(198, 0.7f), black = new(49, 0.6f);
        // the pod: its boards and body (z, y)
        float zp = -430;
        var board = new Vector2[]
        {
            new(zb, 0), new(zp, 0), new(zp, 640), new(-250, 720), new(-250, 790), new(-460, 900), new(-580, 1430), new(-330, 1500),
            new(-300, h), new(zb + 30, h), new(zb, h - 30),
        };
        CabBoards(m, board, half, livery, liveryIn, mould);
        var art = new CabSides(m, board, half) { Light = 0.45f };
        art.L = 1;
        art.Band(61, -1100, 300, -200, 1500, 110);
        art.Band(72, -1100, 140, -250, 1240, 70);
        art.Light = -1;
        art.L = 2;
        art.Disc(62, -760, 1520, 190, -1, 12);
        art.L = 3;
        art.TextBoth(48, "1", 44, -760, 1520 - 3.5f * 44);
        var body = new (Vector2 P, CabK K)[]
        {
            (new(zb + 14, 0), CabK.Floor), (new(zp - 30, 0), CabK.Kick), (new(zp - 30, 650), CabK.Dark), (new(-280, 724), CabK.Plain),
            (new(-280, 778), CabK.Top), (new(-490, 892), CabK.Screen), (new(-610, 1426), CabK.Under), (new(-360, 1494), CabK.Speaker),
            (new(-356, 1600), CabK.Marquee), (new(-330, h - 34), CabK.Plain), (new(-360, h - 6), CabK.Top),
            (new(zb + 14, h - 6), CabK.Back),
        };
        for (var i = 0; i < body.Length; i++)
        {
            var (p, kind) = body[i];
            var q = body[(i + 1) % body.Length].P;
            if (kind == CabK.Floor) continue;
            var edge = i;
            CabEdge(m, p, q, len =>
            {
                switch (kind)
                {
                    case CabK.Kick:
                        // the pod's foot towards the seats: its speakers either side, the coin door in the middle
                        CabRect(m, front, -inner, 0, inner, len);
                        foreach (var sx in new[] { -1f, 1f })
                            CabLathe(m, new Vector3(sx * 560, 420, 0), Vector3.UnitZ, Vector3.UnitX, Vector3.UnitY,
                                new[] { (130f, 0f), (108f, 12f), (0f, 4f) }, 8, b => b < 1 ? mould : new Finish(48, 0.45f));
                        CabPlate(m, 0, 380, 140, 160, 10, 5, steel);
                        foreach (var sx in new[] { -1f, 1f })
                        {
                            CabGlow(m, 75, sx * 60 - 34, 400, sx * 60 + 34, 500, 10.6f);
                            CabGlow(m, 48, sx * 60 - 8, 414, sx * 60 + 8, 486, 11.2f);
                        }
                        break;
                    case CabK.Plain when edge == 3:
                        CabRect(m, black, -inner, 0, inner, len);
                        break;
                    case CabK.Top when edge == 4:
                        // the dash's top
                        CabRect(m, black, -inner, 0, inner, len);
                        break;
                    case CabK.Screen:
                        CabRacerScreens(m, inner, len, bezel);
                        break;
                    case CabK.Under:
                        CabRect(m, dark, -inner, 0, inner, len);
                        CabGlow(m, 207, -inner + 60, len * 0.7f, inner - 60, len * 0.7f + 26, 0.8f);
                        break;
                    case CabK.Speaker:
                    {
                        // the hood's front: a chequered band
                        CabRect(m, new Finish(61, 0.2f), -inner, 0, inner, len);
                        var c = new CabFlat(m, 0.8f) { Light = -1 };
                        var cols = (int)(2 * inner / len);
                        var sq = 2 * inner / cols;
                        for (var k = 0; k < cols; k += 2) c.Rect(48, -inner + k * sq, 0, -inner + (k + 1) * sq, len);
                        break;
                    }
                    case CabK.Marquee:
                    {
                        // the header: lit white, "TWINSUN" in red on it, a chequered flag at each end
                        CabRect(m, dark, -inner, 0, inner, len);
                        float mw = inner - 10, m0 = 18, mh = len - 36;
                        var c = new CabFlat(m, 1.5f, 1.1f) { Origin = new(-mw, m0), Scale = 2 * mw, Ht = mh / (2 * mw), L = 0 };
                        c.Rect(246, 0, 0, 1, c.Ht);
                        c.L = 2;
                        var px = 40 / c.Scale;
                        c.Text(72, "TWINSUN", px, 0.5f, c.Ht / 2 - 3.5f * px);
                        Citadel.CitadelProps.ClubFrame(m, new Vector3(0, m0 + mh / 2, 0), mw, mh / 2, new[] { (-5f, 8f), (10f, 0f) }, mould);
                        break;
                    }
                    case CabK.Plain:
                        CabRect(m, front, -inner, 0, inner, len);
                        break;
                    case CabK.Top:
                        CabRect(m, new Finish(198, 0.8f), -inner, 0, inner, len);
                        break;
                    case CabK.Back:
                        CabRect(m, dark, -inner, 0, inner, len);
                        CabPlate(m, 0, len * 0.4f, inner - 200, len * 0.25f, 8, 6, new Finish(50, 0.5f));
                        break;
                    default:
                        CabRect(m, dark, -inner, 0, inner, len);
                        break;
                }
            });
        }
        // the platform before the pod: bevelled, chequers along its front, a red stripe along its sides
        HotelKit.HardBox(m, new Vector3(0, plat / 2, (zp + zf) / 2 + 2), new Vector3(RacerWide - 20, plat, zf - zp - 16), new Finish(52, 0.75f), new Finish(51, 0.7f));
        CabOn(m, new Vector3(0, 0, zf - 6), Vector3.UnitX, Vector3.UnitY, () =>
        {
            var c = new CabFlat(m, 0.8f) { Light = -1 };
            c.Rect(62, -half + 30, 18, half - 30, plat - 26);
            c.L = 2;
            const float sq = (RacerWide - 60) / 12;
            for (var k = 0; k < 12; k += 2) c.Rect(48, -half + 30 + k * sq, 18, -half + 30 + (k + 1) * sq, plat - 26);
        });
        // each player's place: the steering wheel on its column, the gear lever, the pedals, the bucket seat
        foreach (var sx in new[] { -1f, 1f })
        {
            var x = sx * 440;
            var axis = Vector3.Normalize(new Vector3(0, 0.55f, 1));
            var hub = new Vector3(x, 900, -110);
            HotelKit.Rod(m, new Vector3(x, 770, -300), hub - axis * 30, 28, new Finish(52, 0.7f), 4);
            CabRacerWheel(m, hub, axis);
            // the gear lever: its boot on the dash, the lever, the knob
            var gear = new Vector3(x + sx * 280, 790, -300);
            CabLathe(m, gear, Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ, new[] { (44f, 0f), (14f, 44f) }, 4, _ => black);
            HotelKit.Rod(m, gear + new Vector3(0, 40, 0), gear + new Vector3(0, 200, 60), 12, new Finish(56, 0.8f), 3);
            HotelKit.Orb(m, gear + new Vector3(0, 214, 66), 36, new Finish(70, 0.6f), 6, 2);
            // the pedals: two steel plates leaning back on the platform's top
            foreach (var px in new[] { -80f, 80f })
            {
                var p0 = new Vector3(x + px, plat, -190);
                var t = new Vector3(0, 0.8f, -0.6f);
                HotelKit.Face(m, new Finish(57, 0.6f), new Vector3(0, 0.6f, 0.8f), p0 + new Vector3(-50, 0, 0), p0 + new Vector3(50, 0, 0), p0 + new Vector3(50, 0, 0) + t * 170, p0 + new Vector3(-50, 0, 0) + t * 170);
            }
            // the seat: its pedestal, the squab, the back leaning back, its bolsters and the headrest
            var seat = sx < 0 ? seatRed : seatBlue;
            HotelKit.HardBox(m, new Vector3(x, plat + 100, 560), new Vector3(360, 200, 380), new Finish(52, 0.7f));
            HotelKit.Cushion(m, new Vector3(x, plat + 250, 520), new Vector3(200, 55, 210), 4, seat, 8, 4);
            // (the back built upright round its middle, then leant back -- away from the wheel -- into its place)
            var from = m.Count;
            HotelKit.Cushion(m, Vector3.Zero, new Vector3(210, 330, 66), 4, seat, 8, 4);
            HotelKit.Cushion(m, new Vector3(0, 380, 0), new Vector3(110, 70, 55), 4, new Finish(49, 0.6f), 6, 3);
            var lean = Matrix4x4.CreateRotationX(0.28f);
            var at = new Vector3(x, plat + 600, 790);
            m.MoveFrom(from, v => at + Vector3.Transform(v, lean));
        }
        return m.ToBody(header);
    }

    // The racer's two screens side by side in the pod's screen face: the bezel round both, each glass deep in its own walls, each showing
    // the race (the sky, the track narrowing away, the other car ahead)
    private static void CabRacerScreens(CarMesh m, float inner, float len, Finish bezel)
    {
        float g0 = 60, g1 = len - 40, gh = g1 - g0, gw = MathF.Min(gh * 2 / 3, inner / 2 - 50), gc = (g0 + g1) / 2, wall = 30, deep = 26;
        gh = MathF.Min(gh, gw * 1.5f);
        float ix = gw + wall, iy0 = gc - gh / 2 - wall, iy1 = gc + gh / 2 + wall, cx = inner / 2;
        // (the bezel's face: round the two openings, as five pieces)
        CabRect(m, bezel, -inner, 0, inner, iy0);
        CabRect(m, bezel, -inner, iy1, inner, len);
        CabRect(m, bezel, -inner, iy0, -cx - ix, iy1);
        CabRect(m, bezel, -cx + ix, iy0, cx - ix, iy1);
        CabRect(m, bezel, cx + ix, iy0, inner, iy1);
        foreach (var sx in new[] { -1f, 1f })
        {
            Citadel.CitadelProps.ClubFrame(m, new Vector3(sx * cx, gc, 0), gw, gh / 2, new[] { (0f, -deep), (wall, 0f) }, bezel);
            var c = new CabFlat(m, -deep + 0.6f, 1.1f) { Origin = new(sx * cx - gw, gc - gh / 2), Scale = 2 * gw, Ht = gh / (2 * gw), L = 0 };
            var ht = c.Ht;
            c.Rect(203, 0, ht * 0.5f, 1, ht);
            c.Rect(137, 0, 0, 1, ht * 0.5f);
            c.L = 1;
            c.Quad(53, 0.05f, 0, 0.95f, 0, 0.56f, ht * 0.5f, 0.44f, ht * 0.5f);
            c.L = 2;
            c.Rect(sx < 0 ? 201 : 74, 0.36f + sx * 0.06f, ht * 0.14f, 0.64f + sx * 0.06f, ht * 0.32f);
        }
    }

    // A steering wheel: its rim (a ring of round section), the hub, three spokes, facing along `axis`
    private static void CabRacerWheel(CarMesh m, Vector3 hub, Vector3 axis)
    {
        var u = Vector3.UnitX;
        var v = Vector3.Normalize(Vector3.Cross(axis, u));
        const float r = 170, t = 24;
        // (the rim's section a triangle all round: its face to the driver rounded over two bands, its back flat)
        CabLathe(m, hub, axis, u, v, new[] { (r + t, -t / 2), (r, t), (r - t, -t / 2) }, 8, _ => new Finish(49, 0.6f), phase: 0.5f, closed: true);
        CabLathe(m, hub - axis * 10, axis, u, v, new[] { (52f, 0f), (0f, 30f) }, 8, _ => new Finish(72, 0.5f));
        foreach (var deg in new[] { 0f, 180f })
        {
            var a = deg * MathF.PI / 180;
            var d = u * MathF.Cos(a) + v * MathF.Sin(a);
            var n = Vector3.Cross(axis, d);
            var p0 = hub + d * 46 + axis * 6;
            var p1 = hub + d * (r - 10) + axis * 2;
            HotelKit.Face(m, new Finish(56, 0.8f), axis, p0 - n * 20, p1 - n * 16, p1 + n * 16, p0 + n * 20);
        }
    }

    // ---- 54-55: a round arcade stool: its domed foot, the chrome pole, the foot ring on three spokes, the chrome pan and the padded seat
    // on it, a white piping round its edge
    private static Body CabBuildStool(byte[] header, string name, int seat, int piping)
    {
        var m = new CarMesh(name, new[] { -1 }) { Limit = 1100 };
        Finish chrome = new(56, 0.8f), pad = new(seat, 0.65f), pipe = new(piping, 0.4f);
        var r = StoolWide / 2;
        CabLathe(m, Vector3.Zero, Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ, new[] { (r - 10, 0f), (r - 12, 14f), (r - 50, 32f), (60f, 46f), (34f, 52f) }, 14, _ => chrome);
        CabLathe(m, Vector3.Zero, Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ, new[] { (30f, 52f), (30f, 286f), (40f, 298f), (30f, 310f), (30f, 560f) }, 10, _ => chrome);
        var ring = Enumerable.Range(0, 5).Select(j => { var a = -MathF.PI / 2 + MathF.Tau * j / 4; return (140 + 14 * MathF.Cos(a), 298 + 14 * MathF.Sin(a)); }).ToArray();
        CabLathe(m, Vector3.Zero, Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ, ring, 16, _ => chrome, phase: 0);
        foreach (var k in new[] { 0, 1, 2 })
        {
            var a = (k + 0.25f) * MathF.Tau / 3;
            var d = new Vector3(MathF.Cos(a), 0, MathF.Sin(a));
            HotelKit.Rod(m, new Vector3(0, 298, 0) + d * 26, new Vector3(0, 298, 0) + d * 132, 9, chrome, 5);
        }
        CabLathe(m, Vector3.Zero, Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ, new[] { (30f, 556f), (120f, 590f), (r - 18, 604f) }, 14, _ => chrome);
        CabLathe(m, Vector3.Zero, Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ,
            new[] { (r - 16, 604f), (r - 2, 618f), (r, 634f), (r - 4, 650f), (r - 24, 676f), (r - 70, 692f), (60f, 699f), (0f, StoolTall) }, 14,
            b => b == 1 ? pipe : pad);
        return m.ToBody(header);
    }
}

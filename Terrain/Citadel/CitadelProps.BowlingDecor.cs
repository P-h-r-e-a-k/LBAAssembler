using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Citadel;

// The bowling alley's dressing, its seedy dark (the user, 2026-11-15: "make the whole place dark and seedy. Feel free to do some research for
// dark seedy places" -- dive bars: dim lamps over the lanes, neon that flickers because nobody pays to fix it, sticky worn floors): a neon
// bowling pin and ball over the lanes, a neon BAR over the bar, dim lamps hung over the lanes, a scoreboard over each played lane's pins,
// a ball return for each lane's Sphero to wait in, kegs and crates.
// Modelled again for the quality sweep (2026-12-09, CitadelProps.BowlingKit): each was a box or a cone of a few polygons. The signs are
// sign boxes now -- a moulded iron frame standing off the wall round a dark panel, the glass tubes on holders before it, a transformer
// and its cable, rods and eyes to hang by; the lamps turned enamel shades with brass rims and necks; the keg staves, hoops, a bung and
// a tap; the crate slats on corner posts with the empties' necks standing in it; the ball return a hooded machine with chrome rails.
// Each keeps its measures and its place, and the box it stood in (AlleyBox).
internal static partial class CitadelProps
{
    public const int NeonPin = 35, NeonBar = 36, HangingLamp = 37, Scoreboard = 38, Keg = 39, Crate = 58, BallReturn = 59;
    // (the palette's ramps, 16 shades each: 6 gold-yellow, 4 red, 10 cyan, 3 grey. A tube's bright face and the dimmer glass either
    // side of it; a dead tube's grey glass)
    private const int NeonYellow = 6 * 16 + 14, NeonYellowDim = 6 * 16 + 11, NeonPink = 4 * 16 + 13, NeonPinkDim = 4 * 16 + 10, NeonCyan = 10 * 16 + 13, NeonCyanDim = 10 * 16 + 10,
        NeonDead = 3 * 16 + 5, NeonDeadDim = 3 * 16 + 3, DigitRed = 4 * 16 + 12, DigitRedDim = 4 * 16 + 8;

    // A sign's box on a wall or hung, facing +z: an iron frame round (x0, y0)-(x1, y1) from its back (zBack) out to its face (zFace) and
    // in over its edge to the dark panel (zPanel), a domed bolt at each corner of its face
    private static void AlleySignBox(CarMesh m, float x0, float y0, float x1, float y1, float zBack, float zPanel, float zFace, float wide = 62)
    {
        AlleyFrame(m, x0, y0, x1, y1, new[] { (0f, zBack), (0f, zFace - 16), (16f, zFace), (wide - 16, zFace), (wide, zPanel) }, k => k == 2 ? AlleySteelF : AlleyIronF, 800);
        HotelKit.Face(m, AlleyBlackF, AZ, new(x0 + wide, y0 + wide, zPanel), new(x1 - wide, y0 + wide, zPanel), new(x1 - wide, y1 - wide, zPanel), new(x0 + wide, y1 - wide, zPanel));
        // (its back, for whoever sees it from behind)
        HotelKit.Face(m, AlleyIronDarkF, -AZ, new(x0, y0, zBack), new(x1, y0, zBack), new(x1, y1, zBack), new(x0, y1, zBack));
        foreach (var (x, y) in new[] { (x0 + wide / 2, y0 + wide / 2), (x1 - wide / 2, y0 + wide / 2), (x1 - wide / 2, y1 - wide / 2), (x0 + wide / 2, y1 - wide / 2) })
            AlleyStud(m, new Vector3(x, y, zFace), AZ, 15, AlleyBrassDarkF, 5);
    }

    // A dot of neon (a finger hole, an olive): a little glowing dome on the tubes' plane
    private static void AlleyNeonDot(CarMesh m, float x, float y, float z, float r, int bright, int dim)
    {
        var mid = m.P(0, new Vector3(x, y, z + r * 0.6f));
        var ring = Enumerable.Range(0, 6).Select(k => m.P(0, new Vector3(x + r * MathF.Cos(k * MathF.Tau / 6), y + r * MathF.Sin(k * MathF.Tau / 6), z))).ToArray();
        for (var k = 0; k < 6; k++) m.Out(new[] { mid, ring[k], ring[(k + 1) % 6] }, k % 2 == 0 ? bright : dim, new Vector3(x, y, z - 50), unlit: true);
    }

    // A rod a sign hangs by, from an eye on the sign's top (x, y0) up into the dark (y1)
    private static void AlleyHangingRod(CarMesh m, float x, float y0, float y1, float z)
    {
        HotelKit.Turned(m, new Vector3(x, y0, z), new[] { (0f, 0f), (36f, 0f), (36f, 16f), (16f, 30f), (12f, 64f) }, 6, AlleyIronF);
        AlleyTube(m, new[] { new Vector3(x, y0 + 60, z), new Vector3(x, y1, z) }, 11, AlleyIronDarkF, 4);
    }

    // The neon over the lanes, on the back wall (facing +z, the room; the wall 40 behind it): a bowling pin's outline in yellow, two
    // pink bands round its neck, a ball beside it in pink with its three finger holes, a broken line of tubes under them -- the middle
    // one dead
    public static Body BuildNeonPin(byte[] header)
    {
        var m = new CarMesh("the alley's neon pin", new[] { -1 }) { Limit = 1100 };
        const float Panel = -6, Tubes = 22, T = 40;
        AlleySignBox(m, -1100, -50, 1100, 1450, -40, Panel, 30);
        // the pin: its outline one tube round, from its foot's right corner up over its head and down again
        var half = new[] { new Vector2(170, 0), new Vector2(230, 300), new Vector2(200, 560), new Vector2(95, 820), new Vector2(150, 1010), new Vector2(110, 1180) };
        var pin = half.Append(new Vector2(0, 1240)).Concat(half.Reverse().Select(p => new Vector2(-p.X, p.Y))).Select(p => new Vector2(p.X - 450, p.Y + 90)).ToArray();
        AlleyNeon(m, Tubes, T, NeonYellow, NeonYellowDim, true, pin);
        foreach (var y in new[] { 880f, 950f }) AlleyNeon(m, Tubes, 30, NeonPink, NeonPinkDim, false, new Vector2(-520, y + 90), new Vector2(-380, y + 90));
        // the ball: a ring, three dots
        var ring = Enumerable.Range(0, 16).Select(k => new Vector2(390 + 300 * MathF.Cos(k * MathF.PI / 8), 440 + 300 * MathF.Sin(k * MathF.PI / 8))).ToArray();
        AlleyNeon(m, Tubes, T, NeonPink, NeonPinkDim, true, ring);
        foreach (var (x, y) in new[] { (310, 490), (470, 540), (400, 350) }) AlleyNeonDot(m, x, y, Tubes, 34, NeonPink, NeonPinkDim);
        // the line under them, in three: the middle tube dead, its glass grey
        AlleyNeon(m, Tubes, 30, NeonPink, NeonPinkDim, false, new Vector2(-980, 46), new Vector2(-300, 46));
        AlleyNeon(m, Tubes, 30, NeonDead, NeonDeadDim, false, new Vector2(-190, 46), new Vector2(160, 46));
        AlleyNeon(m, Tubes, 30, NeonPink, NeonPinkDim, false, new Vector2(330, 46), new Vector2(980, 46));
        // the holders the glass stands on
        foreach (var (x, y) in new[] { (-960, 46), (-320, 46), (-170, 46), (140, 46), (350, 46), (960, 46), (-450, 1330), (-655, 500), (-245, 500), (-610, 90), (-290, 90),
                                       (390, 140), (390, 740), (90, 440), (690, 440) })
            AlleyHolder(m, x, y, Panel, Tubes);
        // the transformer in the corner, its cable down to the ball's ring
        HotelKit.BevelBox(m, new Vector3(850, 1250, Panel + 38), new Vector3(250, 130, 76), 14, AlleyIronF, AlleySteelF);
        foreach (var x in new[] { 760f, 940f }) AlleyStud(m, new Vector3(x, 1250, Panel + 76), AZ, 14, AlleyBrassDarkF, 5);
        AlleyTube(m, new[] { new Vector3(790, 1185, Panel + 16), new Vector3(760, 1000, Panel + 14), new Vector3(640, 820, Panel + 14), new Vector3(560, 700, Panel + 16) }, 11, AlleyBlackF, 4);
        return m.ToBody(header);
    }

    // The neon over the bar, hung from the dark by two rods: BAR in cyan block letters and a cocktail glass in pink, its olive yellow,
    // facing +z
    public static Body BuildNeonBar(byte[] header)
    {
        var m = new CarMesh("the neon BAR", new[] { -1 }) { Limit = 1100 };
        const float Panel = -8, Tubes = 18, T = 38;
        AlleySignBox(m, -750, -80, 1050, 680, -45, Panel, 26, 56);
        foreach (var x in new[] { -400f, 700f }) AlleyHangingRod(m, x, 680, 2400, -10);
        const float W = 280, H = 460;
        void Tube(params Vector2[] at) => AlleyNeon(m, Tubes, T, NeonCyan, NeonCyanDim, false, at);
        // B
        var b = -620f;
        Tube(new Vector2(b, 70), new Vector2(b, 70 + H), new Vector2(b + W * 0.8f, 70 + H), new Vector2(b + W, 70 + H * 0.8f), new Vector2(b + W * 0.8f, 70 + H * 0.52f), new Vector2(b, 70 + H * 0.52f));
        Tube(new Vector2(b + W * 0.8f, 70 + H * 0.52f), new Vector2(b + W, 70 + H * 0.26f), new Vector2(b + W * 0.8f, 70), new Vector2(b, 70));
        // A
        var a = -250f;
        Tube(new Vector2(a, 70), new Vector2(a + W / 2, 70 + H), new Vector2(a + W, 70));
        Tube(new Vector2(a + W * 0.22f, 70 + H * 0.4f), new Vector2(a + W * 0.78f, 70 + H * 0.4f));
        // R
        var r = 120f;
        Tube(new Vector2(r, 70), new Vector2(r, 70 + H), new Vector2(r + W * 0.8f, 70 + H), new Vector2(r + W, 70 + H * 0.78f), new Vector2(r + W * 0.8f, 70 + H * 0.52f), new Vector2(r, 70 + H * 0.52f));
        Tube(new Vector2(r + W * 0.45f, 70 + H * 0.52f), new Vector2(r + W, 70));
        // the glass: a bowl, a stem, a foot; an olive in it
        AlleyNeon(m, Tubes, 32, NeonPink, NeonPinkDim, true, new Vector2(560, 560), new Vector2(720, 330), new Vector2(880, 560));
        AlleyNeon(m, Tubes, 32, NeonPink, NeonPinkDim, false, new Vector2(720, 300), new Vector2(720, 110));
        AlleyNeon(m, Tubes, 32, NeonPink, NeonPinkDim, false, new Vector2(620, 90), new Vector2(820, 90));
        AlleyNeonDot(m, 740, 490, Tubes, 34, NeonYellow, NeonYellowDim);
        // the holders, at the letters' feet and heads
        foreach (var (x, y) in new[] { (b, 70f), (b, 530f), (a, 70f), (a + W, 70f), (a + W / 2, 530f), (r, 70f), (r, 530f), (r + W, 70f), (560f, 560f), (880f, 560f), (720f, 110f) })
            AlleyHolder(m, x, y, Panel, Tubes);
        return m.ToBody(header);
    }

    // A lamp hung over a lane or a table: its cord up into the dark, a green enamel shade, its rolled rim and its neck brass, a dim
    // bulb under it
    public static Body BuildHangingLamp(byte[] header)
    {
        var m = new CarMesh("a hanging lamp", new[] { -1 });
        AlleyLampAt(m, Vector3.Zero, 12);
        return m.ToBody(header);
    }
    private static void AlleyLampAt(CarMesh m, Vector3 at, int sides)
    {
        AlleyTube(m, new[] { at + new Vector3(0, 290, 0), at + new Vector3(0, 2600, 0) }, 9, AlleyBlackF, 4);
        // (turned: the rim's roll, the shade's slope up to its shoulder, the neck, the cap the cord goes into)
        var profile = new (float, float)[] { (250, 34), (262, 42), (262, 58), (250, 66), (118, 196), (86, 216), (62, 224), (62, 262), (46, 274), (16, 282), (0, 296) };
        HotelKit.Lathe(m, at, AY, AX, AZ, profile, sides, k => k is < 3 or > 5 ? AlleyBrassDarkF : AlleyEnamelF);
        AlleyGlowOrb(m, at + new Vector3(0, 30, 0), 52, AlleyBulb, AlleyBulbHot, 6);
    }

    // A scoreboard over a played lane's pins, hung by two rods: a cabinet of dark iron, its three frames parted by chrome bars, the
    // last frames in red tubes (an X, a 9 and a spare's slash)
    public static Body BuildScoreboard(byte[] header)
    {
        var m = new CarMesh("a lane's scoreboard", new[] { -1 }) { Limit = 1100 };
        const float Panel = 14, Tubes = 20;
        AlleySignBox(m, -750, -320, 750, 320, -40, Panel, 40, 56);
        foreach (var x in new[] { -600f, 600f }) AlleyHangingRod(m, x, 320, 2200, 0);
        // the bars between the frames
        foreach (var x in new[] { -215f, 195f })
            AlleyBeam(m, new Vector3(x, -250, Panel + 8), new Vector3(x, 250, Panel + 8), AX, 26, 16, 5, AlleyChromeF);
        void Tube(params Vector2[] at) => AlleyNeon(m, Tubes, 36, DigitRed, DigitRedDim, false, at);
        // X
        Tube(new Vector2(-560, 180), new Vector2(-300, -180));
        Tube(new Vector2(-560, -180), new Vector2(-300, 180));
        // 9
        Tube(new Vector2(80, -180), new Vector2(80, 180), new Vector2(-120, 180), new Vector2(-120, 20), new Vector2(80, 20));
        // /
        Tube(new Vector2(300, -180), new Vector2(520, 180));
        return m.ToBody(header);
    }

    // A keg, standing: bellied staves, one a shade darker than the next, four iron hoops, its head let in under the chime, a bung in its
    // belly and a brass tap low on its front
    public static Body BuildKeg(byte[] header)
    {
        var m = new CarMesh("a keg", new[] { -1 });
        const int N = 12;
        Finish staveA = new(1 * 16 + 4, 1f), staveB = new(1 * 16 + 5, 1f);
        // the staves up to the chime, the chime's edge, down inside it to the head
        var profile = new (float, float)[] { (186, 0), (196, 14), (217, 130), (229, 260), (217, 390), (196, 506), (188, 520), (172, 520), (166, 496), (0, 496) };
        AlleyLathe(m, Vector3.Zero, AY, AX, AZ, profile, N, (k, j) => k >= 8 ? AlleyOakF : k >= 6 ? AlleyOakDarkF : j % 2 == 0 ? staveA : staveB);
        // the hoops, a hair proud of the staves
        foreach (var (y, r0, r1) in new[] { (36f, 204f, 209f), (128f, 221f, 225f), (358f, 226f, 222f), (450f, 211f, 205f) })
            HotelKit.Lathe(m, new Vector3(0, y, 0), AY, AX, AZ, new[] { (r0 + 2, 0f), (r0 + 7, 4f), (r1 + 7, 32f), (r1 + 2, 36f) }, N, _ => AlleyIronF);
        // the bung in the belly (toward +x), the tap low on the front (+z): its body, its spout turned down, its handle across the top
        HotelKit.Lathe(m, new Vector3(226, 260, 0), AX, AY, AZ, new[] { (30f, 0f), (30f, 10f), (22f, 18f), (0f, 20f) }, 6, _ => AlleyCreamF);
        var tap = new Vector3(0, 96, 204);
        HotelKit.Lathe(m, tap, AZ, AX, AY, new[] { (30f, 0f), (30f, 12f), (18f, 20f), (18f, 66f), (24f, 70f), (24f, 84f), (0f, 88f) }, 6, _ => AlleyBrassF);
        AlleyTube(m, new[] { tap + new Vector3(0, 0, 60), tap + new Vector3(0, -40, 66), tap + new Vector3(0, -62, 66) }, 11, AlleyBrassF, 5, closed: true);
        AlleyBeam(m, tap + new Vector3(-36, 34, 44), tap + new Vector3(36, 34, 44), AY, 18, 14, 4, AlleyBrassDarkF);
        AlleyBeam(m, tap + new Vector3(0, 16, 44), tap + new Vector3(0, 30, 44), AX, 14, 14, 0, AlleyBrassDarkF, capA: false, capB: false);
        return m.ToBody(header);
    }

    // A crate of empties: slats on four corner posts, the dark between them, the bottles' necks standing in it (one gone)
    public static Body BuildCrate(byte[] header)
    {
        var m = new CarMesh("a crate", new[] { -1 }) { Limit = 1100 };
        const float H = 290, Post = 50, Slat = H - 12, Back = Slat - 12, In = Slat - 24, Top = 440, Floor = 262, Between = H - Post;
        const int Bays = 3;
        foreach (var (n, u) in new[] { (AZ, AX), (AX, AZ), (-AZ, AX), (-AX, AZ) })
        {
            // the dark behind the slats' gaps, and the wall's inside over the bottles, between the posts (in bays: the engine draws
            // a body's faces in the order of their farthest corners, and a wall in one piece would be drawn before the bottles behind it)
            foreach (var gap in new[] { 120f, 260f })
                HotelKit.Face(m, AlleyBlackF, n, n * Back - u * Between + AY * gap, n * Back + u * Between + AY * gap, n * Back + u * Between + AY * (gap + 46), n * Back - u * Between + AY * (gap + 46));
            AlleyBays(m, AlleyPineDarkF, -n, n * In - u * Between + AY * Floor, n * In + u * Between + AY * Floor, n * In + u * Between + AY * 406, n * In - u * Between + AY * 406, Bays);
            // three slats between the posts: each its face and its top edge's chamfer, and the top one's top behind it
            for (var k = 0; k < 3; k++)
            {
                float y0 = 20 + k * 140, y1 = y0 + 106;
                var f = k == 1 ? AlleyPineDarkF : AlleyPineF;
                AlleyBays(m, f, n, n * Slat - u * Between + AY * y0, n * Slat + u * Between + AY * y0, n * Slat + u * Between + AY * (y1 - 10), n * Slat - u * Between + AY * (y1 - 10), Bays);
                AlleyBays(m, f, n + AY, n * Slat - u * Between + AY * (y1 - 10), n * Slat + u * Between + AY * (y1 - 10), n * (Slat - 10) + u * Between + AY * y1, n * (Slat - 10) - u * Between + AY * y1, Bays);
                if (k == 2) AlleyBays(m, f, AY, n * (Slat - 10) - u * Between + AY * y1, n * (Slat - 10) + u * Between + AY * y1, n * In + u * Between + AY * y1, n * In - u * Between + AY * y1, Bays);
            }
            // (a hand hole in the top slat)
            HotelKit.Unlit(m, 3 * 16 + 0, n, n * (Slat + 2) - u * 64 + AY * 338, n * (Slat + 2) + u * 64 + AY * 338, n * (Slat + 2) + u * 64 + AY * 372, n * (Slat + 2) - u * 64 + AY * 372);
        }
        // the corner posts, each in three lengths, a slat's height each (so the nearest post is drawn after the slats that end behind it)
        foreach (var (sx, sz) in new[] { (-1f, -1f), (1f, -1f), (-1f, 1f), (1f, 1f) })
            AlleyPost(m, new Vector3(sx * (H - Post / 2), 0, sz * (H - Post / 2)), Post / 2, new[] { 0f, 130, 270, Top }, 8, AlleyOakWarmF, AlleyEndGrainF);
        // the bottles on the dark of the crate's floor: a shoulder, a long neck and a crown cap each
        HotelKit.Face(m, AlleyBlackF, AY, new(-In, Floor, -In), new(In, Floor, -In), new(In, Floor, In), new(-In, Floor, In));
        var bottle = 0;
        foreach (var z in new[] { -150f, 0f, 150f })
            foreach (var x in new[] { -150f, 0f, 150f })
            {
                // (none in the corner nearest the camera: it would stand behind the corner post)
                if (x > 0 && z > 0) continue;
                var glass = bottle++ % 3 == 1 ? AlleyGlassBrownF : AlleyGlassGreenF;
                AlleyLathe(m, new Vector3(x, 0, z), AY, AX, AZ,
                    new[] { (55f, Floor + 2f), (55f, Floor + 66f), (21f, Floor + 112f), (17f, Floor + 154f), (24f, Floor + 160f), (0f, Floor + 178f) },
                    6, (band, _) => band >= 3 ? AlleyGoldF : glass, 0.5f);
            }
        return m.ToBody(header);
    }

    // A lane's ball return (RACEMOD.CPP's rack: the lane's Spheros wait on it): a low dark housing, the hood at its back end the balls
    // come up through -- red enamel, a chrome lip round its dark mouth -- and two chrome rails along it on stanchions, turned down into
    // the housing at their front ends
    public static Body BuildBallReturn(byte[] header)
    {
        var m = new CarMesh("a ball return", new[] { -1 }) { Limit = 1100 };
        const float Z0 = -560, Z1 = 550, Deck = 110, Mouth = -356;
        // the housing
        HotelKit.BevelBox(m, new Vector3(0, Deck / 2, (Z0 + Z1) / 2), new Vector3(700, Deck, Z1 - Z0), 22, AlleyIronF, AlleyBlackF);
        // the hood: an arch across the housing's back end, its top lit round, its front a chrome lip round the mouth
        const int Arc = 8;
        Vector3 Outer(int k, float z) { var a = MathF.PI * k / Arc; return new Vector3(330 * MathF.Cos(a), Deck - 4 + 134 * MathF.Sin(a), z); }
        Vector3 Inner(int k) { var a = MathF.PI * k / Arc; return new Vector3(215 * MathF.Cos(a), Deck - 4 + 88 * MathF.Sin(a), Mouth); }
        m.Light = AlleyRedF.Light;
        var back = Enumerable.Range(0, Arc + 1).Select(k => m.P(0, Outer(k, Z0 + 14))).ToArray();
        var front = Enumerable.Range(0, Arc + 1).Select(k => m.P(0, Outer(k, Mouth))).ToArray();
        for (var k = 0; k < Arc; k++) m.Out(new[] { back[k], back[k + 1], front[k + 1], front[k] }, AlleyRedF.Colour, new Vector3(0, Deck, (Z0 + Mouth) / 2));
        for (var k = 0; k < Arc; k++)
        {
            HotelKit.Face(m, AlleyChromeF, AZ, Outer(k, Mouth), Outer(k + 1, Mouth), Inner(k + 1), Inner(k));
            HotelKit.Face(m, AlleyRedDeepF, -AZ, Outer(k, Z0 + 14), Outer(k + 1, Z0 + 14), new Vector3(0, Deck, Z0 + 14));
            HotelKit.Unlit(m, 3 * 16 + 0, AZ, Inner(k), Inner(k + 1), new Vector3(0, Deck - 4, Mouth));
        }
        // the rails: chrome tubes on stanchions, a piece between each pair, down into the deck at the front
        foreach (var s in new[] { -1f, 1f })
        {
            var x = s * 300;
            var stations = new[] { Mouth + 30f, -60f, 220f, 470f };
            AlleyTube(m, stations.Select(z => new Vector3(x, 172, z)).Append(new Vector3(x, 150, 520)).Append(new Vector3(x, Deck - 6, 532)).Prepend(new Vector3(x, 172, Mouth - 6)).ToArray(), 26, AlleyChromeF, 6);
            foreach (var z in stations.Skip(1))
                HotelKit.Turned(m, new Vector3(x, Deck, z), new[] { (30f, 0f), (30f, 8f), (15f, 18f), (15f, 44f) }, 6, AlleySteelF);
        }
        // the deck's rubber track between the rails, a strip a hair over the deck, and a maker's plate on the housing's side
        AlleyBays(m, new Finish(3 * 16 + 1, 0.5f), AY, new(-170, Deck + 1, Mouth), new(-170, Deck + 1, Z1 - 40), new(170, Deck + 1, Z1 - 40), new(170, Deck + 1, Mouth), 3);
        HotelKit.BevelBox(m, new Vector3(354, 56, 140), new Vector3(8, 50, 200), 3, AlleyBrassDarkF);
        return m.ToBody(header);
    }
}

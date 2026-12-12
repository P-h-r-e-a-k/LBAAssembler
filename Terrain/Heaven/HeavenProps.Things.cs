using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Heaven;

// The cloud's things: the lift's top, the throne, the gates, the harp, the side table; the platform's panel.
internal static partial class HeavenProps
{
    // ---- the lift's top: the platform's lift come up through the cloud. A gold cab on a plinth -- turned posts at its corners, pearl
    // panels and a cage of bars round its sides and back, a cornice and a dome with a finial -- its cage door (the front, +z) folded
    // open to either side, a brass panel with UP and DOWN lamps on its right-hand door post; sunk in a ring of cloud, open at the door.
    private const int LiftHalf = 400;
    private static Body BuildLift(byte[] header)
    {
        var m = Mesh("the lift's top");
        const float W = LiftHalf, Top = 1480;
        // the ring of cloud round its foot (none before the door)
        for (var k = 0; k < 9; k++)
        {
            var a = MathF.PI / 2 + (k + 1) * MathF.Tau / 10;
            var s = 250 + 50 * MathF.Sin(k * 2.3f);
            Blob(m, V(MathF.Cos(a) * (W + 230), s * 0.3f, MathF.Sin(a) * (W + 230)), s, s * 0.6f, s * 0.9f, CloudWhite, 8, 5, 1, a);
        }
        // the plinth, its carpet
        HotelKit.BevelBox(m, V(0, 35, 0), V(2 * W + 90, 70, 2 * W + 90), 18, Gilt, Carpet);
        // the posts
        foreach (var (sx, sz) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) })
            HotelKit.Post(m, V(sx * W, 70, sz * W), Top - 70, 30, 2, Gilt, 6);
        // the sides and the back: a pearl panel, a rail, bars up to the cornice
        foreach (var side in new[] { 0, 1, 2 })
        {
            // (0 the west side, 1 the east, 2 the back)
            Vector3 At(float along, float y, float outBy = 0) => side == 2 ? V(along, y, -W - outBy) : V((side == 0 ? -1 : 1) * (W + outBy), y, along);
            var size = side == 2 ? V(2 * W - 80, 520, 36) : V(36, 520, 2 * W - 80);
            HotelKit.BevelBox(m, At(0, 70 + 260), size, 10, PearlWhite);
            HotelKit.Rod(m, At(-W + 30, 620), At(W - 30, 620), 20, Gilt, 5);
            for (var k = 0; k < 5; k++)
            {
                var along = (k - 2) * (2 * W - 160) / 5.2f;
                Bar(m, At(along, 630), At(along, Top - 10), 11, GiltDeep);
            }
        }
        // the door: its halves folded back against the posts, three bars each and a cross
        foreach (var s in new[] { -1f, 1f })
        {
            for (var k = 0; k < 3; k++) Bar(m, V(s * (W - 60 - k * 42), 80, W), V(s * (W - 60 - k * 42), Top - 10, W), 10, GiltDeep);
            Bar(m, V(s * (W - 50), 400, W + 6), V(s * (W - 154), 760, W + 6), 8, Gilt);
            Bar(m, V(s * (W - 154), 400, W + 6), V(s * (W - 50), 760, W + 6), 8, Gilt);
            Bar(m, V(s * (W - 50), 800, W + 6), V(s * (W - 154), 1160, W + 6), 8, Gilt);
            Bar(m, V(s * (W - 154), 800, W + 6), V(s * (W - 50), 1160, W + 6), 8, Gilt);
        }
        // the cornice and the dome, its finial
        HotelKit.BevelBox(m, V(0, Top + 45, 0), V(2 * W + 150, 90, 2 * W + 150), 26, Gilt, GiltPale);
        HotelKit.Turned(m, V(0, Top + 90, 0), new[]
        {
            (W + 10, 0f), (W - 10, 60f), (W - 80, 170f), (W - 190, 260f), (W - 310, 315f), (60f, 345f), (40f, 380f), (70f, 430f), (70f, 470f), (30f, 520f), (0f, 600f),
        }, 12, Gilt);
        // the panel on the right-hand door post: a brass plate, UP's lamp green, DOWN's red
        var plate = V(W + 10, 860, W + 52);
        HotelKit.BevelBox(m, plate, V(150, 270, 36), 10, BrassDeep);
        HotelKit.Face(m, GiltPale, Z, plate + V(-52, -112, 19), plate + V(52, -112, 19), plate + V(52, 112, 19), plate + V(-52, 112, 19));
        Lamp(m, LampGreen, Z, plate + V(-34, 24, 21), plate + V(34, 24, 21), plate + V(0, 88, 21));
        Lamp(m, LampRed, Z, plate + V(-34, -24, 21), plate + V(0, -88, 21), plate + V(34, -24, 21));
        return m.ToBody(header);
    }

    // ---- the throne: carved from cloud and gold. A seat of cloud, a blue velvet cushion on it, arms of rolled cloud each ending in
    // a gold scroll; a high arched back, blue velvet in a gold frame, a gold sun over its top; a gold post either side of the back, a
    // pearl on each; cloud heaped round its foot. God sits in it (HeavenGod: his own body, his feet on his footstool before it).
    public const float SeatTop = 560, ArmTop = 705;
    private static Body BuildThrone(byte[] header)
    {
        var m = Mesh("God's throne");
        // the cloud round its foot: behind and beside it
        foreach (var (x, z, s, k) in new[] { (-470f, -330f, 330f, 1), (470f, -330f, 320f, 2), (0f, -470f, 360f, 3), (-560f, 80f, 260f, 4), (560f, 90f, 270f, 5), (-470f, 360f, 190f, 6), (470f, 360f, 200f, 7) })
            Blob(m, V(x, s * 0.32f, z), s, s * 0.62f, s * 0.85f, CloudWhite, 8, 5, 1, k * 0.9f);
        // the seat: a block of cloud, round at its edges; the cushion
        HotelKit.Cushion(m, V(0, 265, 20), V(400, 265, 330), 4f, CloudWhite, 12, 5);
        HotelKit.Cushion(m, V(0, SeatTop - 40, 50), V(300, 46, 270), 3.2f, Velvet, 12, 4);
        // the arms: rolls of cloud, a gold scroll at each one's front
        foreach (var s in new[] { -1f, 1f })
        {
            HotelKit.Cushion(m, V(s * 395, ArmTop - 150, 30), V(105, 150, 320), 2.6f, CloudWhite, 10, 5);
            HotelKit.Lathe(m, V(s * 395 - s * 112, ArmTop - 75, 345), X * s, Y, Z, new[]
            {
                (0f, 0f), (78f, 0f), (92f, 30f), (92f, 194f), (78f, 224f), (0f, 224f),
            }, 10, _ => Gilt);
            HotelKit.Orb(m, V(s * 395, ArmTop - 75, 345), 36, GiltPale, 6, 4);
        }
        // the back: its outline (up the east side, round the arch, down the west), velvet in front, swelling a little; cloud behind;
        // a gold frame round it
        const float BackZ = -300, BackHalf = 330, Shoulder = 1680;
        var outline = new List<Vector3> { V(BackHalf, 420, BackZ) };
        for (var k = 0; k <= 10; k++) { var a = MathF.PI * k / 10; outline.Add(V(BackHalf * MathF.Cos(a), Shoulder + BackHalf * MathF.Sin(a), BackZ)); }
        outline.Add(V(-BackHalf, 420, BackZ));
        var front = outline.Select(p => p + Z * 60).ToArray();
        m.Light = Velvet.Light;
        var hub = m.P(0, V(0, 1250, BackZ + 110));
        var rim = front.Select(p => m.P(0, p)).ToArray();
        var inner = front.Select(p => m.P(0, V(p.X * 0.72f, 1250 + (p.Y - 1250) * 0.78f, BackZ + 100))).ToArray();
        for (var k = 0; k < rim.Length; k++)
        {
            var next = (k + 1) % rim.Length;
            m.In(new[] { rim[k], rim[next], inner[next], inner[k] }, Velvet.Colour, m.At(rim[k]) + Z * 1000);
            m.In(new[] { inner[k], inner[next], hub }, (k % 2 == 0 ? Velvet : VelvetDeep).Colour, m.At(inner[k]) + Z * 1000);
        }
        m.Light = CloudWhite.Light;
        var backHub = m.P(0, V(0, 1250, BackZ - 40));
        var backRim = outline.Select(p => m.P(0, p - Z * 10)).ToArray();
        for (var k = 0; k < backRim.Length; k++) m.In(new[] { backRim[k], backRim[(k + 1) % backRim.Length], backHub }, CloudWhite.Colour, m.At(backRim[k]) - Z * 1000);
        Tube(m, front.Select(p => p + Z * 8).ToArray(), 46, 6, Gilt);
        // the sun over the arch: a boss and its rays
        var crown = V(0, Shoulder + BackHalf + 40, BackZ + 60);
        HotelKit.Orb(m, crown, 92, GiltPale, 8, 4);
        for (var k = 0; k < 9; k++)
        {
            var a = MathF.PI * (k - 4) / 9.5f;
            var way = V(MathF.Sin(a), MathF.Cos(a), 0);
            var across = V(way.Y, -way.X, 0);
            var len = k % 2 == 0 ? 330 : 210;
            HotelKit.Lathe(m, crown + way * 70, way, across * 1.0f, Z * 0.55f, new[] { (44f, 0f), (30f, len * 0.5f), (0f, (float)len) }, 4, _ => k % 2 == 0 ? Gilt : GiltPale, 0.5f);
        }
        // the posts beside the back, a pearl on each
        foreach (var s in new[] { -1f, 1f })
        {
            HotelKit.Post(m, V(s * 420, 0, BackZ + 30), 1500, 40, 3, Gilt, 8);
            HotelKit.Orb(m, V(s * 420, 1500 + 150, BackZ + 30), 88, PearlWhite, 8, 5);
        }
        return m.ToBody(header);
    }

    // ---- the pearly gates: a pearl-white pillar, gold at its foot and its head, a great pearl on top, cloud at its foot; its leaf of
    // gold bars hung on it, swung open to the north (away from who comes up the path) -- its top rail rising to the gates' middle, a
    // pearl on every bar, a ring in its scroll. `side`: -1 the west gate (its leaf on its east), 1 the east.
    private const int GateApart = 1600, GatePost = 150, GateLeafNorth = 900, GateLeafIn = 420;
    private static Body BuildGate(byte[] header, int side)
    {
        var m = Mesh("a pearly gate");
        float s = side;
        Heap(m, V(s * 150, 0, 60), 250, 210, 3, 40 + side);
        HotelKit.BevelBox(m, V(0, 45, 0), V(330, 90, 330), 22, Gilt);
        HotelKit.BevelBox(m, V(0, 90 + 690, 0), V(250, 1380, 250), 30, PearlWhite);
        HotelKit.BevelBox(m, V(0, 1470 + 40, 0), V(340, 80, 340), 24, Gilt, GiltPale);
        HotelKit.Turned(m, V(0, 1550, 0), new[] { (95f, 0f), (70f, 40f), (60f, 70f) }, 8, Gilt);
        HotelKit.Orb(m, V(0, 1610 + 150, 0), 160, PearlWhite, 10, 6);
        // the leaf: from its hinge on the post's inner side, swung open -- a little short of square to the path, so its bars show
        var hinge = V(-s * 135, 0, -100);
        var open = 72 * MathF.PI / 180;
        var way = V(-s * MathF.Cos(open), 0, -MathF.Sin(open));
        const float Long = 860;
        float TopAt(float t) => 1080 + 420 * t * t;
        Vector3 On(float t, float y) => hinge + way * (30 + (Long - 30) * t) + Y * y;
        Bar(m, On(0, 170), On(1, 170), 20, Gilt);
        Bar(m, On(0, 760), On(1, 760), 14, Gilt);
        Tube(m, Enumerable.Range(0, 6).Select(k => On(k / 5f, TopAt(k / 5f))).ToArray(), 20, 5, Gilt, 10, 10);
        for (var k = 0; k <= 6; k++)
        {
            var t = k / 6f;
            Bar(m, On(t, 110), On(t, TopAt(t) + 70), k == 0 || k == 6 ? 20 : 13, k % 2 == 0 ? Gilt : GiltDeep);
            HotelKit.Orb(m, On(t, TopAt(t) + 70 + 26), k == 6 ? 44 : 30, PearlWhite, 6, 4);
        }
        // the scroll: a ring between the rails
        var c = On(0.5f, 470);
        var ring = Enumerable.Range(0, 11).Select(k => { var a = k * MathF.Tau / 10; return c + way * (MathF.Cos(a) * 190) + Y * (MathF.Sin(a) * 190); }).ToArray();
        Tube(m, ring, 14, 4, GiltPale, -1, -1);
        HotelKit.Orb(m, c, 60, PearlWhite, 8, 4);
        return m.ToBody(header);
    }

    // ---- a golden harp on a puff of cloud: its pillar, its neck's curve, its sound box sloping back, pale strings
    private static Body BuildHarp(byte[] header)
    {
        var m = Mesh("a golden harp");
        Heap(m, V(0, 0, 0), 230, 230, 4, 77);
        const float Foot = 150;
        // (in its own plane: x across, the pillar at +x, the sound box sloping up from the foot at -x)
        var pillarFoot = V(250, Foot, 0); var pillarTop = V(270, Foot + 1050, 0);
        var boxFoot = V(200, Foot + 20, 0); var boxTop = V(-250, Foot + 900, 0);
        HotelKit.BevelBox(m, V(215, Foot + 12, 0), V(230, 44, 170), 12, GiltDeep);
        HotelKit.Turned(m, pillarFoot, new[] { (0f, 0f), (46f, 0f), (50f, 30f), (30f, 80f), (26f, 500f), (26f, 930f), (40f, 980f), (52f, 1020f), (40f, 1060f), (0f, 1090f) }, 8, Gilt);
        // the sound box: a tapering bar
        var along = Vector3.Normalize(boxTop - boxFoot);
        var across = Vector3.Normalize(Vector3.Cross(along, Z));
        HotelKit.Lathe(m, boxFoot, along, across, Z, new[] { (0f, 0f), (70f, 0f), (62f, 500f), (40f, 1000f), (0f, 1000f) }.Select(p => (p.Item1, p.Item2 * (boxTop - boxFoot).Length() / 1000)).ToArray(),
            6, _ => Gilt, 0.5f);
        // the neck: a curve from the box's top over to the pillar's head
        var neck = new[] { boxTop, V(-180, Foot + 1010, 0), V(-20, Foot + 960, 0), V(140, Foot + 1010, 0), pillarTop + V(0, 10, 0) };
        Tube(m, neck, new[] { 30f, 30f, 28f, 30f, 34f }, 6, GiltPale, 14, 14);
        HotelKit.Orb(m, pillarTop + V(10, 70, 0), 46, GiltPale, 6, 4);
        // the strings: thin strips from the neck down to the box, drawn pale, seen from both sides
        for (var k = 0; k < 9; k++)
        {
            var t = (k + 0.7f) / 9.6f;
            var top = Vector3.Lerp(neck[1], neck[4], t) + V(0, -24 + 40 * MathF.Sin(t * MathF.PI * 1.6f) * -1, 0);
            top = V(top.X, Foot + 985 - 50 * MathF.Sin(t * MathF.PI), 0);
            var x = top.X;
            // (down to where the sound box is at that x)
            var u = Math.Clamp((x - boxFoot.X) / (boxTop.X - boxFoot.X), 0, 1);
            var bottom = Vector3.Lerp(boxFoot, boxTop, u) + across * 20;
            if (top.Y - bottom.Y < 60) continue;
            m.Flat(0, StringPale, V(x - 5, bottom.Y, 0), V(x + 5, bottom.Y, 0), V(x + 5, top.Y, 0), V(x - 5, top.Y, 0));
        }
        return m.ToBody(header);
    }

    // ---- his side table: a round pearl top on a gold stem and foot; his teacup on its saucer, his paper folded beside it
    private static Body BuildTable(byte[] header)
    {
        var m = Mesh("God's side table");
        const float Top = 600;
        HotelKit.Turned(m, V(0, 0, 0), new[]
        {
            (0f, 0f), (150f, 0f), (150f, 26f), (60f, 60f), (34f, 120f), (28f, 300f), (46f, 340f), (28f, 380f), (28f, Top - 70), (70f, Top - 36), (0f, Top - 36),
        }, 8, Gilt);
        HotelKit.Turned(m, V(0, Top - 36, 0), new[] { (0f, 0f), (190f, 0f), (205f, 14f), (205f, 30f), (192f, 40f), (0f, 40f) }, 12, PearlWhite);
        var t = Top + 4;
        // the saucer, the cup (its tea), its handle
        var cup = V(-70, t, 50);
        HotelKit.Turned(m, cup, new[] { (0f, 0f), (40f, 0f), (74f, 10f), (78f, 16f), (0f, 16f) }, 10, PearlWhite);
        HotelKit.Turned(m, cup + Y * 10, new[] { (26f, 0f), (34f, 14f), (50f, 50f), (54f, 76f), (48f, 76f) }, 10, PearlWhite);
        HotelKit.Turned(m, cup + Y * 76, new[] { (54f, 0f), (57f, 5f), (48f, 5f) }, 10, Gilt);
        var ring = Enumerable.Range(0, 10).Select(k => cup + V(0, 68, 0) + V(MathF.Cos(k * MathF.Tau / 10) * 43, 0, MathF.Sin(k * MathF.Tau / 10) * 43)).ToArray();
        var hub = m.P(0, cup + V(0, 70, 0));
        var hs = ring.Select(p => m.P(0, p)).ToArray();
        for (var k = 0; k < hs.Length; k++) m.In(new[] { hub, hs[k], hs[(k + 1) % hs.Length] }, Tea, cup + Y * 1000, unlit: true);
        Tube(m, new[] { cup + V(50, 62, 0), cup + V(82, 58, 0), cup + V(88, 36, 0), cup + V(60, 22, 0) }, 7, 4, PearlWhite, -1, -1);
        // the paper, folded: its columns of print
        var paper = V(60, t + 12, -40);
        HotelKit.BevelBox(m, paper, V(170, 24, 230), 6, Paper);
        for (var k = 0; k < 5; k++)
            Lamp(m, Print, Y, paper + V(-66, 13, -92 + k * 40), paper + V(66 - (k % 2) * 30, 13, -92 + k * 40), paper + V(66 - (k % 2) * 30, 13, -72 + k * 40), paper + V(-66, 13, -72 + k * 40));
        return m.ToBody(header);
    }

    // ---- the Elevator Platform's lift's panel (scene 120, by the game's lift door: the one thing there that shows the lift has an
    // UP). A brass pedestal -- a turned post on a round foot -- its head a sloping plate with two lamps: UP green, DOWN red. In the
    // colours every palette has (the platform's own palette draws it).
    private static Body BuildPlatformPanel(byte[] header)
    {
        var m = Mesh("the platform's lift's panel");
        HotelKit.Turned(m, V(0, 0, 0), new[]
        {
            (0f, 0f), (96f, 0f), (96f, 20f), (70f, 44f), (30f, 70f), (24f, 300f), (36f, 330f), (24f, 360f), (24f, 600f), (40f, 640f), (0f, 640f),
        }, 8, Brass);
        // the head: a box tipped back, its face up and to the front
        var from = m.Count;
        HotelKit.BevelBox(m, V(0, 0, 0), V(190, 300, 60), 14, BrassDeep);
        HotelKit.Face(m, Iron, Z, V(-70, -125, 31), V(70, -125, 31), V(70, 125, 31), V(-70, 125, 31));
        Lamp(m, LampGreen, Z, V(-44, 22, 33), V(44, 22, 33), V(0, 102, 33));
        Lamp(m, LampRed, Z, V(-44, -22, 33), V(0, -102, 33), V(44, -22, 33));
        var tip = 28 * MathF.PI / 180;
        m.MoveFrom(from, v => V(v.X, 750 + v.Y * MathF.Cos(tip) + v.Z * MathF.Sin(tip), -v.Y * MathF.Sin(tip) + v.Z * MathF.Cos(tip) + 10));
        return m.ToBody(header);
    }
}

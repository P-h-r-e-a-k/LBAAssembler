using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Ballroom;

// The ballroom's way in (BallroomDoor), in the Dark Monk's temple (scene 93):
//   - TempleStone: the stone that fills the cut-away passage in the temple's north wall, two cells across, OpeningLayers high, its front
//     on the wall's face -- the temple's grey-green granite, carved in relief with two dancers, one of each world, hand in hand; it sinks
//     into the floor when pushed. Its origin at its bottom middle, its front +z, TempleStoneDepth deep (centred on its origin's z);
//   - TemplePassage: the passage behind it, the first steps down into the dark (north, -z), lamp-lit, its back on z 0 the wall's cell's
//     back edge, its front at z 512 (the wall's face).
internal static partial class BallroomProps
{
    public const int TempleStone = 1, TemplePassage = 2;
    public const int TempleStoneDepth = 240;

    private static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> TempleBodies => new (int, string, Func<byte[], Body>)[]
    {
        (TempleStone, "the temple's sinking stone", BuildTempleStone),
        (TemplePassage, "the passage down to the ballroom", BuildTemplePassage),
    };

    private static short[]? TempleBox(int generic) => generic switch
    {
        TempleStone => new short[] { -512, 0, -TempleStoneDepth / 2, 512, BallroomDoor.OpeningLayers * 256, TempleStoneDepth / 2 },
        // (the passage: look only, out of reach -- nobody stands on it)
        TemplePassage => new short[] { -512, -32000, -512, 512, -31990, 0 },
        _ => null,
    };

    // (the temple's stone: its walls a dark grey granite flecked with blue-green -- the greys' ramp low, now and then a slate's; the
    // carving's ground cut back darker, the figures standing out paler where the light catches them; the temple's own bronze and the
    // turquoise of its plaques' discs)
    private static readonly Finish TempleSlab = new(3 * 16 + 2, 0.8f), TempleFrame = new(3 * 16 + 3, 0.8f), TempleFrameLight = new(3 * 16 + 4, 0.8f),
        TempleFrameDeep = new(3 * 16 + 1, 0.8f), TempleGround = new(3 * 16 + 1, 0.7f), Carved = new(3 * 16 + 4, 0.7f), CarvedLight = new(3 * 16 + 5, 0.75f),
        CarvedDeep = new(3 * 16 + 3, 0.65f), TempleBronze = new(6 * 16 + 2, 0.8f), TempleBronzeDeep = new(6 * 16 + 1, 0.7f),
        Turquoise = new(10 * 16 + 7, 0.75f), TurquoiseDeep = new(10 * 16 + 3, 0.8f), BeeEye = new(10 * 16 + 4, 0.8f);

    // a fleck of the granite, picked by its place: mostly the dark greys, now and then a slate's blue-green of the same depth
    private static Func<int, int, int> Granite(int seed) => (i, j) =>
    {
        var h = (uint)(i * 73856093) ^ (uint)(j * 19349663) ^ (uint)(seed * 83492791);
        h = (h ^ (h >> 13)) * 1274126177u;
        int[] tones = { 3 * 16 + 1, 3 * 16 + 2, 3 * 16 + 1, 3 * 16 + 1, 11 * 16 + 2, 3 * 16 + 2, 3 * 16 + 1, 3 * 16 + 2 };
        return tones[(h >> 9) & 7];
    };

    // ---- the stone: a slab, its front a stile round a moulded frame, the frame round a sunk panel; in the panel two dancers carved
    // standing hand in hand on a ledge -- a Quetch lady of Twinsun in a ball gown (her hair up, puffed sleeves, a fan in her other hand)
    // and a Mosquibee of Zeelich in a tail coat (his antennae, his great eyes, his wings, a hand on his hip) -- and over their joined
    // hands the temple's own sign, a turquoise disc in a bronze ring, rayed like a sun
    private const float StoneHalf = 500, StoneHigh = BallroomDoor.OpeningLayers * 256, StoneFront = 100, PanelGround = 60, PanelHalf = 360,
        PanelFoot = 160, PanelTop = 1870, Ledge = 215;

    private static Body BuildTempleStone(byte[] header)
    {
        var m = Mesh("the temple's sinking stone");
        const float back = -TempleStoneDepth / 2f, b = 16;
        // the slab: its east side (a chamfer down its front edge) and its top (dark: in the lintel's shadow) -- its other sides never seen
        HotelKit.Face(m, TempleSlab, X, new(StoneHalf, 0, back), new(StoneHalf, StoneHigh, back), new(StoneHalf, StoneHigh, StoneFront - b), new(StoneHalf, 0, StoneFront - b));
        HotelKit.Face(m, TempleFrame, X + Z, new(StoneHalf, 0, StoneFront - b), new(StoneHalf, StoneHigh, StoneFront - b), new(StoneHalf - b, StoneHigh, StoneFront), new(StoneHalf - b, 0, StoneFront));
        HotelKit.Face(m, new Finish(3 * 16 + 1, 0.3f), Y, new(-StoneHalf, StoneHigh, back), new(StoneHalf, StoneHigh, back), new(StoneHalf, StoneHigh, StoneFront), new(-StoneHalf, StoneHigh, StoneFront));
        // its front round the frame: the stiles and the rails, flecked
        const float outX = PanelHalf + 80, outFoot = PanelFoot - 80, outTop = PanelTop + 80, right = StoneHalf - b;
        HotelKit.Tiles(m, TempleSlab, Z, new(-StoneHalf, 0, StoneFront), new(-outX, 0, StoneFront), new(-outX, StoneHigh, StoneFront), new(-StoneHalf, StoneHigh, StoneFront), 1, 6, Granite(1));
        HotelKit.Tiles(m, TempleSlab, Z, new(outX, 0, StoneFront), new(right, 0, StoneFront), new(right, StoneHigh, StoneFront), new(outX, StoneHigh, StoneFront), 1, 6, Granite(2));
        HotelKit.Tiles(m, TempleSlab, Z, new(-outX, 0, StoneFront), new(outX, 0, StoneFront), new(outX, outFoot, StoneFront), new(-outX, outFoot, StoneFront), 5, 1, Granite(3));
        HotelKit.Tiles(m, TempleSlab, Z, new(-outX, outTop, StoneFront), new(outX, outTop, StoneFront), new(outX, StoneHigh, StoneFront), new(-outX, StoneHigh, StoneFront), 5, 1, Granite(4));

        // the frame round the panel (O out from the panel's edge, H out from its ground): from the stile up over a bevelled crown, down a
        // cavetto, over a bead, down an ogee to the ground
        var frame = new (float O, float H)[]
        {
            (80, 40), (80, 48), (72, 58), (60, 60), (48, 60), (40, 52), (30, 48), (24, 54), (16, 52), (10, 40), (4, 22), (0, 0),
        };
        Sweep(m, new[] { new Vector3(PanelHalf, PanelFoot, PanelGround), new Vector3(PanelHalf, PanelTop, PanelGround), new Vector3(-PanelHalf, PanelTop, PanelGround), new Vector3(-PanelHalf, PanelFoot, PanelGround) }, Z,
            frame, k => k is 1 or 2 or 6 ? TempleFrameLight : k is 4 or 5 or 9 or 10 ? TempleFrameDeep : TempleFrame, closed: true);
        // the panel's ground, cut back and flecked; the ledge the dancers stand on
        HotelKit.Tiles(m, TempleGround, Z, new(-PanelHalf, PanelFoot, PanelGround), new(PanelHalf, PanelFoot, PanelGround), new(PanelHalf, PanelTop, PanelGround), new(-PanelHalf, PanelTop, PanelGround), 4, 9, Granite(5));
        Plate(m, Box2(-PanelHalf, PanelFoot, PanelHalf, Ledge), PanelGround, 24, 10, Carved, CarvedLight);

        TwinsunLady(m, new Vector2(-165, 0));
        ZeelichGentleman(m, new Vector2(178, 0));
        // their joined hands, raised between them
        Dome(m, new Vector3(0, 1442, PanelGround), 34, 1.1f, 42, CarvedLight, 6);

        // the temple's sign over their hands: a bronze ring round a turquoise disc, a four-lobed knot on it, five rays
        var sign = new Vector3(0, 1700, PanelGround);
        HotelKit.Lathe(m, sign, Z, X, Y, new[] { (100f, 0f), (100f, 16f), (92f, 28f), (82f, 32f), (74f, 24f), (70f, 18f), (60f, 26f), (36f, 33f), (0f, 36f) }, 8,
            k => k is 1 or 2 ? TempleBronze : k < 5 ? TempleBronzeDeep : Turquoise);
        foreach (var (dx, dy) in new[] { (26f, 0f), (0f, 26f), (-26f, 0f), (0f, -26f) })
            Dome(m, sign + new Vector3(dx, dy, 30), 15, 1, 10, TurquoiseDeep, 5);
        foreach (var deg in new[] { 0f, 42f, 90f, 138f, 180f })
        {
            var a = deg * MathF.PI / 180;
            Vector2 Ray(float r, float da) => new(sign.X + MathF.Cos(a + da) * r, sign.Y + MathF.Sin(a + da) * r);
            var len = deg == 90 ? 158f : 172f;
            Plate(m, new[] { Ray(112, -0.15f), Ray(len, 0), Ray(112, 0.15f) }, PanelGround, 12, 5, Carved, CarvedLight);
        }
        return Done(m, header);
    }

    // the lady of Twinsun (her middle's x `at`): a bell skirt from her waist to the ledge, a frill at its hem; a bodice, puffed sleeves;
    // her head, her hair up in a bun; her inner arm up to the joined hands, her outer arm down and out holding a fan
    private static void TwinsunLady(CarMesh m, Vector2 at)
    {
        float x = at.X, g = PanelGround;
        HotelKit.Lathe(m, new Vector3(x, 1050, g), -Y, X, Z * 0.3f,
            new[] { (46f, 0f), (80f, 70f), (128f, 280f), (166f, 560f), (184f, 750f), (190f, 820f), (0f, 832f) }, 10,
            k => k == 2 ? CarvedDeep : k == 4 ? CarvedLight : Carved);
        HotelKit.Lathe(m, new Vector3(x, 1040, g), Y, X, Z * 0.45f, new[] { (44f, 0f), (60f, 90f), (70f, 150f), (72f, 200f), (50f, 240f), (0f, 252f) }, 8, _ => Carved);
        foreach (var s in new[] { -1f, 1f }) Dome(m, new Vector3(x + s * 66, 1236, g + 10), 30, 1, 34, CarvedLight, 6);
        Dome(m, new Vector3(x - 40, 1432, g), 34, 1, 30, CarvedDeep, 6);
        Dome(m, new Vector3(x, 1372, g), 64, 1.12f, 52, Carved, 8);
        // her arms: the inner one up to the joined hands, the outer one down and out to her fan
        Tube(m, Curve(new[] { new Vector3(x + 62, 1238, g + 14), new Vector3(x + 112, 1330, g + 16), new Vector3(x + 150, 1432, g + 16) }, 2), 22, 4, Carved);
        Tube(m, Curve(new[] { new Vector3(x - 62, 1238, g + 14), new Vector3(x - 118, 1140, g + 16), new Vector3(x - 132, 1036, g + 16) }, 2), 22, 4, Carved);
        // (the fan: a pleated sector open up and out from her hand)
        var hand = new Vector2(x - 134, 1024);
        var fan = new List<Vector2> { hand };
        for (var k = 0; k <= 4; k++)
        {
            var a = (110 + k * 22) * MathF.PI / 180;
            fan.Add(hand + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 96);
        }
        Plate(m, fan.ToArray(), g + 10, 14, 5, CarvedLight, Carved);
    }

    // the gentleman of Zeelich, a Mosquibee (his middle's x `at`): his legs in trousers, shoes; coat-tails behind them, his coat, the
    // shirt's front; his round head, two great eyes, his proboscis, his antennae; his wings from his back; his inner arm up to the joined
    // hands, his outer hand on his hip
    private static void ZeelichGentleman(CarMesh m, Vector2 at)
    {
        float x = at.X, g = PanelGround;
        Plate(m, new Vector2[] { new(x - 58, 990), new(x - 82, 640), new(x - 30, 608), new(x + 30, 608), new(x + 82, 640), new(x + 58, 990) }, g, 12, 6, CarvedDeep, Carved);
        foreach (var s in new[] { -1f, 1f })
        {
            Tube(m, Curve(new[] { new Vector3(x + s * 26, 1000, g + 22), new Vector3(x + s * 30, 620, g + 22), new Vector3(x + s * 28, 262, g + 20) }, 2), i => 28 - i * 1.6f, 5, Carved);
            Tube(m, new[] { new Vector3(x + s * 28, 244, g + 22), new Vector3(x + s * 60, 230, g + 24) }, 18, 4, CarvedDeep);
        }
        HotelKit.Lathe(m, new Vector3(x, 980, g), Y, X, Z * 0.45f, new[] { (52f, 0f), (64f, 90f), (76f, 200f), (80f, 260f), (46f, 300f), (0f, 310f) }, 8, _ => Carved);
        HotelKit.Face(m, CarvedLight, Z, new(x - 20, 1270, g + 38), new(x + 20, 1270, g + 38), new(x, 1160, g + 40));
        // his head: round, two great eyes on its front, the proboscis below them; the antennae curling up and out, a knob on each
        Dome(m, new Vector3(x, 1380, g), 62, 1.08f, 48, Carved, 8);
        foreach (var s in new[] { -1f, 1f })
        {
            Dome(m, new Vector3(x + s * 26, 1394, g + 30), 25, 1.15f, 22, BeeEye, 6);
            Tube(m, Curve(new[] { new Vector3(x + s * 14, 1436, g + 20), new Vector3(x + s * 30, 1520, g + 16), new Vector3(x + s * 54, 1582, g + 14) }, 2), 9, 3, Carved);
            Dome(m, new Vector3(x + s * 56, 1588, g + 14), 17, 1, 14, CarvedLight, 5);
        }
        Tube(m, new[] { new Vector3(x, 1354, g + 40), new Vector3(x + 4, 1300, g + 34) }, 8, 3, CarvedDeep);
        // his wings from his back, out on his far side: two long panes, a vein down each
        foreach (var (c, dir, len, wide) in new[] { (new Vector2(x + 110, 1390), new Vector2(0.38f, 0.92f), 150f, 38f), (new Vector2(x + 118, 1262), new Vector2(0.93f, 0.36f), 62f, 26f) })
        {
            var a = Vector2.Normalize(dir);
            var bb = new Vector2(-a.Y, a.X);
            Plate(m, Enumerable.Range(0, 8).Select(k => { var t = k * MathF.Tau / 8; return c + a * MathF.Cos(t) * len + bb * MathF.Sin(t) * wide; }).ToArray(), g, 9, 5, CarvedLight, Carved);
            var v0 = c - a * len * 0.8f;
            var v1 = c + a * len * 0.8f;
            HotelKit.Face(m, CarvedDeep, Z, new(v0.X - bb.X * 4, v0.Y - bb.Y * 4, g + 10), new(v1.X - bb.X * 3, v1.Y - bb.Y * 3, g + 10), new(v1.X + bb.X * 3, v1.Y + bb.Y * 3, g + 10), new(v0.X + bb.X * 4, v0.Y + bb.Y * 4, g + 10));
        }
        // his arms: the inner one up to the joined hands, the outer one's hand on his hip, the elbow out
        Tube(m, Curve(new[] { new Vector3(x - 64, 1240, g + 14), new Vector3(x - 118, 1335, g + 16), new Vector3(x - 158, 1432, g + 16) }, 2), 22, 4, Carved);
        Tube(m, Curve(new[] { new Vector3(x + 66, 1240, g + 16), new Vector3(x + 124, 1130, g + 20), new Vector3(x + 70, 1040, g + 30) }, 2), 22, 4, Carved);
    }

    // a low dome on the stone's face (a head, a bun, a knot of hands): its foot an oval `r` across and `tall` times as high, rising `h`
    private static void Dome(CarMesh m, Vector3 foot, float r, float tall, float h, Finish f, int n)
        => HotelKit.Lathe(m, foot, Z, X, Y * tall, new[] { (r, 0f), (r * 0.93f, h * 0.38f), (r * 0.72f, h * 0.72f), (r * 0.4f, h * 0.94f), (0f, h) }, n, _ => f);

    private static Vector2[] Box2(float x0, float y0, float x1, float y1) => new Vector2[] { new(x0, y0), new(x1, y0), new(x1, y1), new(x0, y1) };

    // A flat carved shape standing `h` out of the stone's face (z `z0`): its outline (convex, anticlockwise seen from the front), its face
    // drawn in `bevel` from its edge -- the face and its sloping sides each catching their own light
    private static void Plate(CarMesh m, Vector2[] outline, float z0, float h, float bevel, Finish face, Finish side)
    {
        var n = outline.Length;
        var c = outline.Aggregate(Vector2.Zero, (s, p) => s + p) / n;
        var top = outline.Select(p => { var d = c - p; var l = d.Length(); return l < 1e-3f ? p : p + d / l * MathF.Min(bevel, l * 0.5f); }).ToArray();
        m.Light = side.Light;
        var lo = outline.Select(p => m.P(0, new Vector3(p.X, p.Y, z0))).ToArray();
        m.Light = face.Light;
        var hi = top.Select(p => m.P(0, new Vector3(p.X, p.Y, z0 + h))).ToArray();
        for (var k = 0; k < n; k++)
        {
            var j = (k + 1) % n;
            var e = outline[j] - outline[k];
            if (e.LengthSquared() < 1e-3f) continue;
            var o = Vector2.Normalize(new Vector2(e.Y, -e.X));
            var normal = new Vector3(o.X * h, o.Y * h, bevel);
            var mid = (m.At(lo[k]) + m.At(lo[j]) + m.At(hi[j]) + m.At(hi[k])) / 4;
            m.In(new[] { lo[k], lo[j], hi[j], hi[k] }, side.Colour, mid + Vector3.Normalize(normal) * 1000);
        }
        var front = new Vector3(c.X, c.Y, z0 + h);
        if (n <= 4) m.In(hi, face.Colour, front + Z * 1000);
        else
        {
            var hub = m.P(0, front);
            for (var k = 0; k < n; k++) m.In(new[] { hub, hi[k], hi[(k + 1) % n] }, face.Colour, front + Z * 1000);
        }
    }

    // ---- the passage behind the stone. What the camera sees of it through the opening is fixed by the bricks round it: a ray from the
    // camera comes in going 1 west, 1 north and 0.8 down; the east jamb (x 512) leaves only what's west of it (x <= z), the lintel what's
    // under its line (y <= 2048 - 0.8 (512 - z)), and the stone bench left east of the opening (x 512-1024, z 512-1536, three layers high)
    // hides everything low (y + 0.8 (512 - x) < 768): the steps themselves are hidden behind it, whatever the stairs. Through the opening's
    // west half the camera sees the opening's west side (z 0 to 512, the temple's wall cell x 14 -- which has no bricks low down and none
    // whose east face is drawn: black, so it's drawn here, the temple's granite, darker going in); through its east half, past the wall's
    // back, the passage's west wall from z 0 to -512 above y -51 (and nothing else: every ray there meets it). That's drawn (a backdrop
    // isn't masked by the bricks, so only that): granite blocks in courses, lit by a lamp on the wall and dark away from it, a stepped dado
    // along the wall's foot going down with the stairs, and a bronze handrail on brackets sloping down beside them from the landing in the
    // opening into the dark
    private const float WallX = -512, SeenFoot = -46, LampZ = -210, LampY = 960;
    private static float SeenTop(float z) => 2048 - 0.8f * (512 - z) - 8;

    private static Body BuildTemplePassage(byte[] header)
    {
        var m = Mesh("the passage down to the ballroom");
        // the opening's west side: the temple's granite in flecks, as light as its walls at the front, darker going in; the floor's edge
        // along its foot (what's seen of it past the bench: 64 wide)
        for (var i = 0; i < 4; i++)
            for (var j = 0; j < 12; j++)
            {
                float za = i * 128, zb = za + 128, ya = j * 176, yb = ya + 176;
                // (grey, a step lighter at the front; now and then a step darker, or the slate's blue-green of the same depth)
                var h = ((uint)(i * 73856093) ^ (uint)(j * 19349663)) * 2654435761u >> 29;
                var colour = h == 0 ? 11 * 16 + 4 + i : h < 3 ? 3 * 16 + 1 + i : 3 * 16 + 2 + i;
                Clipped(m, colour, WallX, new[] { new Vector2(zb, ya), new Vector2(za, ya), new Vector2(za, yb), new Vector2(zb, yb) }, 0, 512);
            }
        HotelKit.Unlit(m, 3 * 16 + 3, Y, new(WallX, 0, 0), new(WallX + 64, 0, 0), new(WallX + 64, 0, 512), new(WallX, 0, 512));
        // (the joints between the blocks: the wall behind them, near black)
        Clipped(m, 3 * 16 + 0, WallX - 3, new[] { new Vector2(0, SeenFoot), new Vector2(-512, SeenFoot), new Vector2(-512, 2000), new Vector2(0, 2000) });
        // the blocks: courses 128 high, each block 256 long, every other course set over by half a block; each lit by how near the lamp
        // it is (warm greys round it, the dark greys beyond, near black at the far end low down)
        for (var row = 0; row < 14; row++)
        {
            float y0 = -64 + row * 128, y1 = y0 + 128;
            var shift = row % 2 == 0 ? 0 : 128;
            for (var z1 = (float)shift; z1 > -512; z1 -= 256)
            {
                float za = MathF.Max(z1 - 256, -512) + 5, zb = MathF.Min(z1, 0) - 5;
                if (zb - za < 20) continue;
                var mid = new Vector2((za + zb) / 2, (y0 + y1) / 2);
                var d = Vector2.Distance(mid * new Vector2(1, 0.85f), new Vector2(LampZ, LampY * 0.85f));
                var h = (uint)(row * 7919 + (int)z1 * 31) * 2654435761u >> 28;
                var colour = d < 200 ? 14 * 16 + 9 : d < 330 ? 14 * 16 + 7 : d < 470 ? 14 * 16 + 5 : d < 620 ? 14 * 16 + 3 : d < 800 ? 3 * 16 + 2 : 3 * 16 + 1;
                if (h < 5 && colour > 3 * 16 + 1) colour--;
                Clipped(m, colour, WallX, new[] { new Vector2(zb, y0 + 5), new Vector2(za, y0 + 5), new Vector2(za, y1 - 5), new Vector2(zb, y1 - 5) });
            }
        }
        // the lamp's glow on the wall round it, brightest at the lamp
        foreach (var (r, colour, off) in new[] { (120f, 14 * 16 + 11, 2f), (70f, 6 * 16 + 9, 4f) })
        {
            var ring = Enumerable.Range(0, 8).Select(k => new Vector3(WallX + off, LampY + 90 + MathF.Sin(k * MathF.Tau / 8) * r * 1.3f, LampZ + MathF.Cos(k * MathF.Tau / 8) * r)).ToArray();
            for (var k = 0; k < 8; k += 2) HotelKit.Unlit(m, colour, X, new Vector3(WallX + off, LampY + 90, LampZ), ring[k], ring[k + 1], ring[(k + 2) % 8]);
        }

        // the dado along the wall's foot, stepping down with the stairs (rise 96, going 192; the first tread's nosing at z 64, in the
        // opening): a band of darker stone standing out of the wall, its top bevelled
        for (var k = 1; k <= 3; k++)
        {
            float zn = 64 - 192 * (k - 1), zf = zn - 192, top = -96 * k + 250;
            float za = MathF.Max(zf, -512), zb = MathF.Min(zn, 0);
            if (top < SeenFoot + 10) break;
            HotelKit.Face(m, TempleFrameDeep, X, new(WallX + 22, SeenFoot, zb), new(WallX + 22, top - 14, zb), new(WallX + 22, top - 14, za), new(WallX + 22, SeenFoot, za));
            HotelKit.Face(m, TempleFrame, X + Y, new(WallX + 22, top - 14, zb), new(WallX + 8, top, zb), new(WallX + 8, top, za), new(WallX + 22, top - 14, za));
        }

        // the handrail: bronze, level along the landing in the opening, then down beside the stairs into the dark, on three brackets
        const float RailX = WallX + 34;
        float RailY(float z) => z >= 70 ? 800 : 800 - (70 - z) * 0.5f;
        var rail = Curve(new[] { new Vector3(RailX, RailY(300), 300), new Vector3(RailX, RailY(150), 150), new Vector3(RailX, RailY(40), 40), new Vector3(RailX, RailY(-200), -200), new Vector3(RailX, RailY(-440), -440) }, 2);
        Tube(m, rail, 15, 4, TempleBronze);
        foreach (var z in new[] { 230f, -40f, -380f })
        {
            Tube(m, new[] { new Vector3(WallX, RailY(z) - 70, z), new Vector3(RailX - 10, RailY(z) - 60, z), new Vector3(RailX, RailY(z) - 16, z) }, 9, 4, TempleBronzeDeep);
            Rosette(m, new Vector3(WallX + 2, RailY(z) - 70, z), X, 26, TempleBronze);
        }

        // the lamp: a bronze bracket out of the wall, a cup on it, a glass chimney round its flame, drawn as it shines
        var lamp = new Vector3(WallX, LampY, LampZ);
        Rosette(m, lamp + new Vector3(2, -60, 0), X, 40, TempleBronze);
        Tube(m, new[] { lamp + new Vector3(8, -60, 0), lamp + new Vector3(90, -46, 0), lamp + new Vector3(140, 10, 0) }, 14, 4, TempleBronze);
        HotelKit.Turned(m, lamp + new Vector3(146, 10, 0), new[] { (0f, 0f), (40f, 0f), (58f, 30f), (34f, 56f), (0f, 56f) }, 6, TempleBronze);
        HotelKit.Lathe(m, lamp + new Vector3(146, 56, 0), Y, X, Z, new[] { (44f, 0f), (66f, 64f), (52f, 160f), (32f, 210f), (0f, 212f) }, 6,
            k => new Finish(k == 1 ? FlameYellow : FlameAmber, 0f));
        Flame(m, lamp + new Vector3(146, 70, 0), 90, 20);
        return Done(m, header);
    }

    // A face on the passage's west wall (its plane x `x`, facing east), its corners (z, y) cut to what's seen of it through the opening
    // (above `foot` -- SeenFoot, the bench's line, unless given -- under the lintel's line SeenTop, z from `z0` to `z1`) and drawn in its
    // colour as it is
    private static void Clipped(CarMesh m, int colour, float x, Vector2[] corners, float foot = SeenFoot, float z1 = 0, float z0 = -512)
    {
        static IEnumerable<Vector2> Cut(IReadOnlyList<Vector2> poly, Func<Vector2, float> side)
        {
            for (var k = 0; k < poly.Count; k++)
            {
                Vector2 a = poly[k], b = poly[(k + 1) % poly.Count];
                float sa = side(a), sb = side(b);
                if (sa >= 0) yield return a;
                if ((sa >= 0) != (sb >= 0)) yield return a + (b - a) * (sa / (sa - sb));
            }
        }
        var poly = (IReadOnlyList<Vector2>)corners;
        foreach (var side in new Func<Vector2, float>[] { p => p.Y - foot, p => SeenTop(p.X) - p.Y, p => z1 - p.X, p => p.X - z0 })
            poly = Cut(poly, side).ToList();
        if (poly.Count < 3) return;
        var pts = poly.Select(p => new Vector3(x, p.Y, p.X)).ToArray();
        for (var k = 1; k + 1 < pts.Length; k += 2)
        {
            if (k + 2 < pts.Length) HotelKit.Unlit(m, colour, X, pts[0], pts[k], pts[k + 1], pts[k + 2]);
            else HotelKit.Unlit(m, colour, X, pts[0], pts[k], pts[k + 1]);
        }
    }
}

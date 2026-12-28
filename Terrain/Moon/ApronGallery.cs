using System.Numerics;
using LBAAssembler.Terrain.Beacon;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Moon;

// The Gallery (the plan of 2026-12-28, "Things" F; the user: "Let's make all of the moon changes"): a glazed tube on stilts west of the pit
// lane, its floor level with the track, where whoever is on the Moon without a suit watches the race -- a room of steel hoops with a rail
// and a counter along its glass, six seats, a plant at each end, a rounded nose to the north and a ribbed way down to a hatch in the
// station's roof at the south, so nobody goes outside to it. Dark till HAL runs the station's lamps again.
// Its bodies are drawn with the background (RACEMOD.CPP far_actor=), from every scene round it and in its own: nobody gets up there to walk
// into it. Its people are the crowd's (GalleryPeople).
internal static partial class ApronThings
{
    public const int GalleryLegs = 42, GalleryGlass = 43, GalleryDark = 44, GalleryLit = 45, GalleryRoom = 46, GalleryInside = 47;
    // where its floor's middle is (scene 229's units)
    public const int GalleryX = 21300, GalleryY = 5000, GalleryZ = 26500;
    // a seat's foot place: its pan's front to the glass (east, +x); the seats along the room
    public const float SeatX = -330;
    public static readonly float[] SeatZ = { -1490, -1000, -510, 130, 620, 1110 };

    private const float GalleryHalf = 1800, Bay = 600, NoseLong = 900, NoseY = 820, DoorY = 760;
    // the room's section, from the floor's front edge up over the head and down to its back edge (x, y)
    private static readonly Vector2[] Section =
    {
        new(860, 0), new(940, 330), new(965, 720), new(915, 1120), new(770, 1470), new(520, 1760), new(180, 1920),
        new(-200, 1930), new(-540, 1790), new(-790, 1510), new(-930, 1120), new(-970, 700), new(-940, 330), new(-860, 0),
    };
    private const int GlassFrom = 1, GlassTo = 9;       // (the section's stretches that are glass: from over the sill in front, over the roof, to the back wall's top)
    private static readonly Finish Shell = new(3 * 16 + 7, 0.8f), ShellDark = new(3 * 16 + 4, 0.7f), Deck = new(3 * 16 + 6, 0.8f), Leaf = new(7 * 16 + 4, 0.8f), LeafDark = new(7 * 16 + 2, 0.7f),
        Carpet = new(10 * 16 + 5, 0.8f), CarpetDark = new(10 * 16 + 1, 0.45f), Wall = new(3 * 16 + 6, 0.8f), WallDark = new(3 * 16 + 1, 0.55f), Brass = new(6 * 16 + 5, 0.9f);

    private static Vector3 At(int k, float z, float off = 0)
    {
        var p = Section[k];
        if (off != 0) { var n = Vector2.Normalize(p - new Vector2(0, NoseY)); p += n * off; }
        return V(p.X, p.Y, z);
    }
    // the way a stretch of the section faces, outwards
    private static Vector3 Outward(int k)
    {
        var d = Section[(k + 1) % Section.Length] - Section[k];
        return Vector3.Normalize(V(d.Y, -d.X, 0));
    }

    private static Body GalleryLegsBody(byte[] header)
    {
        var m = Mesh("the Gallery's legs");
        // ---- under it: the floor's slab, an orange band along it, two beams, the cross beams its legs hold
        TowerKit.BevelBox(m, 0, V(0, -90, 0), V(1800, 180, GalleryHalf * 2 + 40), 40, Deck, bottom: true);
        foreach (var s in new[] { -1f, 1f })
        {
            for (var b = 0; b < 6; b++) TowerKit.Face(m, 0, Orange, X * s, V(s * 902, -120, -1790 + b * 600), V(s * 902, -120, -1210 + b * 600), V(s * 902, -62, -1210 + b * 600), V(s * 902, -62, -1790 + b * 600));
            ModelKit.Beam(m, V(s * 500, -290, -GalleryHalf + 60), V(s * 500, -290, GalleryHalf - 60), X, 170, 230, 24, ShellDark);
        }
        // the legs, splayed, to where the ground is under each; a collar half way, a pad on the ground; rods across and crossed along
        var ground = new Dictionary<(float, float), float> { [(-1, -1)] = -4285, [(1, -1)] = -4440, [(-1, 1)] = -4380, [(1, 1)] = -4535 };
        Vector3 Knee(float sx, float sz, float y) { var t = (y + 400) / (-4400 + 400); return V(sx * (560 + 340 * t), y, sz * 1150); }
        foreach (var sz in new[] { -1f, 1f })
        {
            ModelKit.Beam(m, V(-860, -470, sz * 1150), V(860, -470, sz * 1150), Z, 200, 190, 30, ShellDark);
            foreach (var sx in new[] { -1f, 1f })
            {
                var g = ground[(sx, sz)];
                TowerKit.Rod(m, 0, Knee(sx, sz, -480), Knee(sx, sz, g - 40), 88, Deck, 10);
                var down = Vector3.Normalize(Knee(sx, sz, g) - Knee(sx, sz, -400));
                foreach (var y in new[] { -1500f, -2900f }) TowerKit.Lathe(m, 0, Knee(sx, sz, y), down, X, Vector3.Cross(down, X), new[] { (92f, -80f), (128f, -60f), (128f, 60f), (92f, 80f) }, 10, k => k == 1 ? Orange : SteelDark);
                TowerKit.Lathe(m, 0, V(Knee(sx, sz, g).X, g - 60, sz * 1150), Y, X, Z, new[] { (330f, 0f), (330f, 90f), (280f, 130f), (150f, 160f), (120f, 260f) }, 12, k => k == 1 ? Orange : SteelDark);
            }
            foreach (var y in new[] { -1500f, -2900f }) TowerKit.Rod(m, 0, Knee(-1, sz, y), Knee(1, sz, y), 38, Steel, 6);
            TowerKit.Rod(m, 0, Knee(-1, sz, -1500), Knee(1, sz, -2900), 24, Steel, 5); TowerKit.Rod(m, 0, Knee(1, sz, -1500), Knee(-1, sz, -2900), 24, Steel, 5);
        }
        foreach (var sx in new[] { -1f, 1f }) { TowerKit.Rod(m, 0, Knee(sx, -1, -560), Knee(sx, 1, -1500), 24, Steel, 5); TowerKit.Rod(m, 0, Knee(sx, 1, -560), Knee(sx, -1, -1500), 24, Steel, 5); TowerKit.Rod(m, 0, Knee(sx, -1, -1500), Knee(sx, 1, -1500), 34, Steel, 6); }


        // ---- the ribbed way down from its south end to the hatch on the station's roof
        var way = new List<Vector3>();
        for (var i = 0; i <= 18; i++)
        {
            var t = i / 18f; var a = V(0, DoorY, GalleryHalf); var b = V(0, DoorY, GalleryHalf + 900); var c = V(0, -60, GalleryHalf + 820); var d = V(0, -120, GalleryHalf + 1750); var u = 1 - t;
            way.Add(a * u * u * u + b * 3 * u * u * t + c * 3 * u * t * t + d * t * t * t);
        }
        ModelKit.Tube(m, way, i => i % 2 == 0 ? 520 : 590, 12, i => i % 6 == 2 ? Orange : i % 2 == 0 ? Shell : ShellDark, false, false);
        TowerKit.Lathe(m, 0, V(0, -800, GalleryHalf + 1750), Y, X, Z, new[] { (900f, 0f), (900f, 330f), (840f, 380f), (840f, 480f), (840f, 1160f), (760f, 1300f), (560f, 1400f), (240f, 1450f), (0f, 1455f) }, 16, k => k switch { 0 or 1 => ShellDark, 2 => Orange, 3 => Shell, 4 => Orange, _ => Deck });

        return m.ToBody(header);
    }
    private static Body GalleryRoomBody(byte[] header)
    {
        var m = Mesh("the Gallery's room");
        // ---- the hoops, and what runs along them: a rail at the sill, one at the shoulder each side, the ridge's beam, one behind
        for (var k = 0; k <= 6; k++)
        {
            var z = -GalleryHalf + k * Bay;
            ModelKit.Tube(m, Enumerable.Range(0, Section.Length).Select(i => At(i, z, 8)).ToArray(), k is 0 or 6 ? 58 : 40, 5, k is 0 or 6 ? Orange : Shell, false, false);
        }
        foreach (var (k, r) in new[] { (1, 34f), (4, 26f), (9, 26f), (12, 34f) }) TowerKit.Rod(m, 0, At(k, -GalleryHalf, 6), At(k, GalleryHalf, 6), r, Shell, 6);
        ModelKit.Beam(m, V(0, 1925, -GalleryHalf), V(0, 1925, GalleryHalf), X, 190, 80, 18, Shell);
        // the sill in front and the wall behind, outside: panels with a rim, the front's with an orange band
        for (var b = 0; b < 6; b++)
        {
            float z0 = -GalleryHalf + b * Bay + 44, z1 = z0 + Bay - 88;
            foreach (var k in new[] { 0, 10, 11, 12 })
            {
                var n = Outward(k);
                TowerKit.Face(m, 0, k == 11 ? Shell : ShellDark, n, At(k, z0), At(k, z1), At(k + 1, z1), At(k + 1, z0));
                // (a panel raised on the wall's)
                if (k == 11) { var c = (At(k, z0) + At(k + 1, z1)) / 2; var v = Vector3.Normalize(At(k + 1, z0) - At(k, z0)); HotelKit.RaisedPanel(m, c + n * 2, Z, v, n, 200, 120, 26, 14, 16, Shell, ShellDark); }
            }
            var up = Vector3.Normalize(At(1, 0) - At(0, 0)); var o = Outward(0);
            TowerKit.Face(m, 0, Orange, o, At(0, z0) + up * 120 + o * 4, At(0, z1) + up * 120 + o * 4, At(0, z1) + up * 230 + o * 4, At(0, z0) + up * 230 + o * 4);
        }

        // ---- the nose: the section drawn in to a hub, its foot and its back in steel, ribs along it, the rest glass
        var turns = new[] { 0f, 24f, 48f, 70f, 84f };
        Vector3 Nose(int k, float deg, float off = 0)
        {
            var (s, c) = MathF.SinCos(deg * MathF.PI / 180); var p = At(k, 0, off);
            return V(p.X * c, NoseY + (p.Y - NoseY) * c, -GalleryHalf - (NoseLong + off) * s);
        }
        foreach (var k in new[] { 0, 10, 11, 12, 13 })
            for (var i = 0; i + 1 < turns.Length; i++)
            {
                var q = new[] { Nose(k, turns[i]), Nose((k + 1) % 14, turns[i]), Nose((k + 1) % 14, turns[i + 1]), Nose(k, turns[i + 1]) };
                var mid = (q[0] + q[1] + q[2] + q[3]) / 4;
                TowerKit.Face(m, 0, i % 2 == 0 ? ShellDark : Deck, Vector3.Normalize(mid - V(0, NoseY, -GalleryHalf)), q);
            }
        foreach (var k in new[] { 1, 4, 6, 9, 12 }) ModelKit.Tube(m, turns.Select(t => Nose(k, t, 6)).ToArray(), 30, 6, Shell, false, false);
        ModelKit.Tube(m, Enumerable.Range(0, 15).Select(k => Nose(k % 14, 48, 6)).ToArray(), 28, 6, Shell, false, false);
        TowerKit.Lathe(m, 0, V(0, NoseY, -GalleryHalf - NoseLong * 0.985f), -Z, X, Y, new[] { (190f, -40f), (190f, 20f), (150f, 60f), (90f, 74f), (0f, 74f) }, 12, k => k <= 1 ? Orange : SteelDark);

        // ---- the south end's wall, a round door in it
        const float doorR = 560;
        Vector3 Round(int k, float r, float z) { var d = Vector2.Normalize(Section[k % 14] - new Vector2(0, DoorY)); return V(d.X * r, DoorY + d.Y * r, z); }
        for (var k = 0; k < 14; k++)
            foreach (var (z, n, f) in new[] { (GalleryHalf + 12, Z, Deck), (GalleryHalf - 12, -Z, Wall) })
                TowerKit.Face(m, 0, f, n, At(k, z), At((k + 1) % 14, z), Round(k + 1, doorR, z), Round(k, doorR, z));
        foreach (var (z, d) in new[] { (GalleryHalf - 14, -Z), (GalleryHalf + 14, Z) }) TowerKit.Lathe(m, 0, V(0, DoorY, z), d, X, Y, new[] { (doorR + 90, 0f), (doorR + 74, 46f), (doorR + 10, 46f), (doorR - 6, -20f) }, 20, _ => Orange);
        TowerKit.Disc(m, 0, V(0, DoorY, GalleryHalf - 8), -Z, X, doorR, 20, SteelDark);
        TowerKit.Face(m, 0, Black, -Z, V(-10, DoorY - doorR + 10, GalleryHalf - 16), V(10, DoorY - doorR + 10, GalleryHalf - 16), V(10, DoorY + doorR - 10, GalleryHalf - 16), V(-10, DoorY + doorR - 10, GalleryHalf - 16));
        return m.ToBody(header);
    }
    private static Body GalleryInsideBody(byte[] header)
    {
        var m = Mesh("the Gallery's seats");
        // ---- inside: the seats, the rail and the counter along the glass, a plant at each end, a telescope at the nose
        foreach (var z in SeatZ) GallerySeat(m, V(SeatX, 0, z));
        for (var k = 0; k <= 6; k++) { var z = (-GalleryHalf + k * Bay) * 0.955f; TowerKit.Rod(m, 0, V(690, 0, z), V(690, 540, z), 20, Steel, 6); }
        TowerKit.Rod(m, 0, V(690, 300, -1720), V(690, 300, 1720), 14, Steel, 6);
        TowerKit.BevelBox(m, 0, V(720, 556, 0), V(190, 44, 3480), 14, Teal, bottom: true);
        foreach (var (z, f) in new[] { (-1290f, Red), (240f, Yellow), (900f, White) })
        {
            TowerKit.Lathe(m, 0, V(700, 578, z), Y, X, Z, new[] { (34f, 0f), (38f, 78f), (31f, 78f), (29f, 60f), (0f, 60f) }, 7, k => k >= 3 ? LeatherBrown : f);
            ModelKit.Tube(m, new[] { V(700, 646, z + 36), V(700, 640, z + 62), V(700, 606, z + 62), V(700, 598, z + 34) }, 7, 5, f, false, false);
        }
        foreach (var z in new[] { -1560f, 1480f }) Plant(m, V(-660, 0, z), z < 0 ? 0.4f : 1.9f);
        // (the telescope: three legs, a brass tube looking up over the track, its eyepiece down at someone sitting)
        var head = V(330, 760, -1660);
        foreach (var a in new[] { 0.5f, 2.6f, 4.7f }) TowerKit.Rod(m, 0, head, V(330 + 210 * MathF.Cos(a), 0, -1660 + 130 * MathF.Sin(a)), 15, SteelDark, 5);
        var look = Vector3.Normalize(V(1, 0.55f, -0.25f)); var sideways = Vector3.Normalize(Vector3.Cross(Y, look));
        TowerKit.Lathe(m, 0, head + Y * 30 - look * 270, look, sideways, Vector3.Cross(look, sideways), new[] { (0f, 0f), (26f, 0f), (30f, 60f), (44f, 80f), (44f, 330f), (58f, 340f), (58f, 560f), (68f, 566f), (68f, 610f), (0f, 600f) }, 10, k => k is 1 or 2 or 6 or 7 ? SteelDark : k == 8 ? Black : Brass);
        TowerKit.Orb(m, 0, head, 40, SteelDark, 8, 4);
        // the lamps' shades, hung from the ridge
        foreach (var z in LampsZ)
        {
            TowerKit.Rod(m, 0, V(0, 1890, z), V(0, 1760, z), 9, SteelDark, 4);
            TowerKit.Lathe(m, 0, V(0, 1770, z), -Y, X, Z, new[] { (36f, 0f), (60f, 24f), (156f, 98f), (146f, 100f), (40f, 36f) }, 10, k => k >= 2 ? White : Teal);
        }
        return m.ToBody(header);
    }
    private static readonly Finish LeatherBrown = new(1 * 16 + 2, 0.6f);
    private static readonly float[] LampsZ = { -1240, -620, 0, 620, 1240 };

    // a seat, its foot at `at`, facing the glass (+x): one moulded shell, pan and back, on a turned foot -- its shape GalleryPeople.Chair's
    private static void GallerySeat(CarMesh m, Vector3 at)
    {
        // (its section: forwards, up)
        var line = new (float F, float Y)[] { (352, 262), (340, 312), (300, 328), (160, 306), (60, 322), (26, 380), (4, 500), (-20, 672), (-58, 690) };
        const int across = 4; const float half = 208;
        int[,] Grid(int n, float off, float inset)
        {
            var g = new int[line.Length, n + 1];
            for (var i = 0; i < line.Length; i++)
            {
                var p = line[Math.Max(0, i - 1)]; var q = line[Math.Min(line.Length - 1, i + 1)];
                var up = Vector2.Normalize(new Vector2(q.Y - p.Y, p.F - q.F));          // (forwards, up: over the pan up, on the back forwards)
                for (var j = 0; j <= n; j++)
                {
                    var u = 2f * j / n - 1; var side = u * u * 36;
                    var w = half * (i == 0 || i >= line.Length - 2 ? 0.84f : i == 1 || i == line.Length - 3 ? 0.96f : 1) - inset;
                    g[i, j] = m.P(0, at + V(line[i].F + up.X * (side - off), line[i].Y + up.Y * (side - off), u * w));
                }
            }
            return g;
        }
        m.Light = Teal.Light; var top = Grid(across, 0, 0);
        m.Light = 0.6f; var under = Grid(1, 34, 8);
        for (var i = 0; i + 1 < line.Length; i++)
        {
            var d = new Vector2(line[i + 1].F - line[i].F, line[i + 1].Y - line[i].Y); var n = Vector3.Normalize(V(d.Y, -d.X, 0));
            for (var j = 0; j < across; j++) { var q = new[] { top[i, j], top[i + 1, j], top[i + 1, j + 1], top[i, j + 1] }; m.In(q, i is >= 2 and <= 7 && j is 1 or 2 ? 5 * 16 : Teal.Colour, m.At(q[0]) + n * 1000); }
            for (var j = 0; j < 1; j++) { var q = new[] { under[i, j], under[i + 1, j], under[i + 1, j + 1], under[i, j + 1] }; m.In(q, TealDark.Colour, m.At(q[0]) - n * 1000); }
        }
        m.Light = 1;
        TowerKit.Lathe(m, 0, at + X * 150, Y, X, Z, new[] { (150f, 0f), (150f, 14f), (40f, 44f), (38f, 280f) }, 8, _ => Steel);
    }

    // a plant in a pot: long leaves arching out of it, each a blade with a fold down its middle, seen from both sides
    private static void Plant(CarMesh m, Vector3 at, float turn)
    {
        TowerKit.Lathe(m, 0, at, Y, X, Z, new[] { (150f, 0f), (185f, 250f), (205f, 256f), (205f, 300f), (172f, 300f), (168f, 262f), (0f, 262f) }, 10, k => k >= 5 ? LeatherBrown : k is 2 or 3 ? White : Orange);
        for (var l = 0; l < 8; l++)
        {
            var a = turn + l * 2.4f; var (s, c) = MathF.SinCos(a); var outw = V(c, 0, s); var side = V(-s, 0, c);
            float reach = 210 + 34 * (l % 4), high = 640 + 90 * ((l * 5) % 7) - reach * 0.6f;
            Vector3 On(float t) => at + Y * (270 + high * (1 - (1 - t) * (1 - t)) - 260 * t * t * t) + outw * (24 + reach * t * MathF.Sqrt(t));
            float Wide(float t) => 58 * MathF.Sin(MathF.PI * (0.12f + 0.88f * t)) * (1 - 0.35f * t) + 4;
            const int cuts = 3;
            for (var i = 0; i < cuts; i++)
            {
                float t0 = i / (float)cuts, t1 = (i + 1f) / cuts;
                foreach (var w in new[] { -1f, 1f })
                {
                    var n = Vector3.Normalize(Y - outw * 0.4f + side * w * -0.5f);
                    var q = i == cuts - 1 ? new[] { On(t0), On(t0) + side * w * Wide(t0) + Y * 16, On(t1) } : new[] { On(t0), On(t0) + side * w * Wide(t0) + Y * 16, On(t1) + side * w * Wide(t1) + Y * 16, On(t1) };
                    m.Light = w < 0 ? Leaf.Light : LeafDark.Light;
                    var hs = q.Select(p => m.P(0, p)).ToArray(); m.In(hs, w < 0 ? Leaf.Colour : LeafDark.Colour, q[0] + n * 1000); m.In(hs, LeafDark.Colour, q[0] - n * 1000);
                }
            }
        }
    }

    // The glass: nearly nothing to see but what the light does on it -- over the roof and round the nose a tint, on the panes in front and
    // behind two slanting streaks each (what is behind them turns their colour) and a bright short line in a corner. Drawn after the people.
    private static Body GalleryGlassBody(byte[] header)
    {
        var m = Mesh("the Gallery's glass");
        void Pane(Vector3 n, params Vector3[] at)
        {
            m.Light = 1; var hs = at.Select(p => m.P(0, p)).ToArray();
            if (Vector3.Dot(Vector3.Cross(at[1] - at[0], at[2] - at[0]), n) < 0) Array.Reverse(hs);
            m.Raw(hs, 12 * 16, CarMesh.SeeThrough);
        }
        for (var b = 0; b < 6; b++)
        {
            float z0 = -GalleryHalf + b * Bay + 40, z1 = z0 + Bay - 80, w = z1 - z0;
            for (var k = 5; k <= 7; k++) Pane(Outward(k), At(k, z0), At(k, z1), At(k + 1, z1), At(k + 1, z0));
            // (a streak runs up from pane to pane, leaning as it goes)
            foreach (var (from, wide) in new[] { (0.10f, 0.15f), (0.33f, 0.06f) })
                foreach (var ks in new[] { new[] { 1, 2, 3, 4 }, new[] { 9, 8 } })
                {
                    float lean = 0.12f, a = from + (b % 2) * 0.06f;
                    foreach (var k in ks)
                    {
                        // (its foot always the lower edge)
                        var (lo, hi) = At(k, 0).Y < At(k + 1, 0).Y ? (k, k + 1) : (k + 1, k);
                        Pane(Outward(k), At(lo, z0 + w * a), At(lo, z0 + w * (a + wide)), At(hi, z0 + w * (a + wide + lean)), At(hi, z0 + w * (a + lean)));
                        a += lean;
                    }
                }
            // (the bright line, at the shoulder's pane)
            var o = Outward(3); Vector3 In(float u, float v) => Vector3.Lerp(At(3, z0 + w * u, 3), At(4, z0 + w * u, 3), v);
            foreach (var (u, l) in new[] { (0.70f, 0.20f), (0.78f, 0.12f) })
                TowerKit.Unlit(m, 0, 3 * 16 + 12, o, In(u, 0.55f), In(u + 0.022f, 0.55f), In(u + l + 0.022f, 0.86f), In(u + l, 0.86f));
        }
        var turns = new[] { 0f, 24f, 48f, 70f, 84f };
        for (var k = GlassFrom; k <= GlassTo; k++)
            for (var i = 0; i + 1 < turns.Length; i++)
            {
                Vector3 P(int j, float deg) { var (s, c) = MathF.SinCos(deg * MathF.PI / 180); var p = At(j, 0); return V(p.X * c, NoseY + (p.Y - NoseY) * c, -GalleryHalf - NoseLong * s); }
                var q = new[] { P(k, turns[i]), P(k + 1, turns[i]), P(k + 1, turns[i + 1]), P(k, turns[i + 1]) };
                Pane(Vector3.Normalize((q[0] + q[2]) / 2 - V(0, NoseY, -GalleryHalf)), q);
            }
        return m.ToBody(header);
    }

    // What changes with the station's lamps: the bulbs, the ridge's strip, the markers along the sill, the nose's and the hatch's lamps -- and
    // the carpet and the wall behind the seats, dark or with the light on them
    private static Body GalleryLamps(byte[] header, bool lit)
    {
        var m = Mesh(lit ? "the Gallery's lamps, lit" : "the Gallery's lamps, out");
        foreach (var z in LampsZ)
        {
            var bulb = new[] { (0f, 0f), (44f, 14f), (62f, 50f), (44f, 92f), (0f, 108f) };
            if (lit) Glow(m, 0, V(0, 1734, z), -Y, X, Z, bulb.Skip(1).ToArray(), 9, k => k == 2 ? LampWhite : 245);
            else TowerKit.Lathe(m, 0, V(0, 1734, z), -Y, X, Z, bulb, 9, _ => new Finish(LampOut, 0.7f));
        }
        for (var b = 0; b < 6; b++)
        {
            float z0 = -GalleryHalf + b * Bay, zm = z0 + Bay / 2;
            // (the strip under the ridge)
            TowerKit.Unlit(m, 0, lit ? 245 : 3 * 16 + 3, -Y, V(-46, 1882, z0 + 70), V(46, 1882, z0 + 70), V(46, 1882, z0 + Bay - 70), V(-46, 1882, z0 + Bay - 70));
            // (the marker on the sill, outside: amber)
            Lamp(m, 0, At(0, zm) + V(24, 172, 0), Outward(0), 34, lit ? LampAmber : -1);
            // the carpet in two strips, the seats' darker, a pale line between
            var (near, far) = lit ? (Carpet, new Finish(10 * 16 + 3, 0.8f)) : (CarpetDark, CarpetDark);
            TowerKit.Face(m, 0, near, Y, V(60, 6, z0), V(850, 6, z0), V(850, 6, z0 + Bay), V(60, 6, z0 + Bay));
            TowerKit.Face(m, 0, far, Y, V(-850, 6, z0), V(20, 6, z0), V(20, 6, z0 + Bay), V(-850, 6, z0 + Bay));
            TowerKit.Face(m, 0, lit ? White : WallDark, Y, V(20, 6, z0), V(60, 6, z0), V(60, 6, z0 + Bay), V(20, 6, z0 + Bay));
            // the wall behind the seats, inside, and the sill's inside
            foreach (var k in new[] { 10, 11, 12, 0 }) TowerKit.Face(m, 0, k == 0 ? (lit ? ShellDark : WallDark) : k == 11 ? (lit ? Orange : WallDark) : lit ? Wall : WallDark, -Outward(k), At(k, z0, -14), At(k, z0 + Bay, -14), At(k + 1, z0 + Bay, -14), At(k + 1, z0, -14));
        }
        Lamp(m, 0, V(0, NoseY, -GalleryHalf - NoseLong * 0.985f - 70), -Z, 88, lit ? LampRed : -1);
        Lamp(m, 0, V(0, 648, GalleryHalf + 1750), Y, 90, lit ? LampGreen : -1);
        // (a round window in the door, light behind it)
        TowerKit.Disc(m, 0, V(260, 860, GalleryHalf - 20), -Z, X, 120, 12, SteelDark); TowerKit.Disc(m, 0, V(260, 860, GalleryHalf - 26), -Z, X, 92, 12, SteelDark, lit ? 245 : 3 * 16 + 1);
        return m.ToBody(header);
    }
}

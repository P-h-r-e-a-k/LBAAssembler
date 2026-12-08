using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// The tunnels' timber (1-39): a mine's square sets -- two posts on footing stones, a cap across the passage on them, knee braces under the
// cap, iron plates bolted over the joints, lagging boards laid over the cap and stood behind the far post against the rock -- every few
// cells along each tunnel (FrancoTunnels.Sets), a work lamp hung from every other cap (a green enamel shade, its bulb glowing), the
// power cables hung along the far posts from set to set, the water main on brackets under the caps. Then the doors' portals: the
// refinery's lower door (its tunnel's north end) and the west hut's (its stub's west end), heavy frames round a dark doorway with a lantern
// each side and the place's sign; the refinery's upper door and the north hut's at their stubs' east ends, a portal set with the sign on
// its far post.
// A set is built across its passage: along x for a north-south tunnel (its far post west, x < 0), along z for an east-west one (its far
// post north, z < 0), its middle on the passage's floor -- the cable and the main run from it to the next set's place (+z, +x).
internal static partial class TunnelProps
{
    public const int SetFirst = 1, Portal140 = 30, Portal171 = 31, PortalRefineryEast = 32, PortalHutEast = 33;
    // a set's shape: across x (a north-south tunnel's) or z, a lamp on it or not, how far the next set is (cells; 0: none -- the cable and
    // the main end at its far post)
    public sealed record SetSpec(bool AcrossX, bool Lamp, float NextCells);
    // the sets' shapes, numbered in the order FrancoTunnels.Sets first asks for each
    public static readonly SetSpec[] SetSpecs = FrancoTunnels.Sets.Select(s => new SetSpec(s.AlongZ, s.Lamp, s.Next)).Distinct().ToArray();
    public static int SetGeneric(bool acrossX, bool lamp, float next) => SetFirst + Array.IndexOf(SetSpecs, new SetSpec(acrossX, lamp, next));

    // the sets' sizes: the posts' middles either side of the passage's (a north-south tunnel 4 cells and its ledge wide, an east-west one 3),
    // the cap's underside and its depth, the post's section
    public const float NsHalf = 1134, EwHalf = 768, CapUnder = 1700, CapDeep = 200, PostW = 220, PostD = 200;

    internal static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> TimberBodies =>
        SetSpecs.Select((s, k) => (SetFirst + k, $"a square set across a{(s.AcrossX ? " north-south" : "n east-west")} tunnel{(s.Lamp ? ", its work lamp" : "")}{(s.NextCells > 0 ? $", the cables on {s.NextCells} cells" : "")}",
                (Func<byte[], Body>)(h => BuildSet(h, s))))
            .Append((Portal140, "the refinery's lower door, the tunnel's north end", h => BuildPortal(h, true, NsHalf, Sign.Refinery)))
            .Append((Portal171, "the west hut's door, the stub's west end", h => BuildPortal(h, false, EwHalf, Sign.Hut)))
            .Append((PortalRefineryEast, "the refinery's upper door, the stub's east end", h => BuildEndSet(h, Sign.Refinery)))
            .Append((PortalHutEast, "the north hut's door, the stub's east end", h => BuildEndSet(h, Sign.Hut)));

    // a set's box: the cap's slab across the passage, from the floor up (it sorts against Twinsen by where it stands along the tunnel);
    // nobody bumps into it (FrancoTunnels places it walked through: the posts stand at the passage's edges, the cap over his head)
    public static short[]? TimberBox(int generic)
    {
        if (generic >= SetFirst && generic < SetFirst + SetSpecs.Length)
        {
            var s = SetSpecs[generic - SetFirst];
            var half = (short)((s.AcrossX ? NsHalf : EwHalf) + 200);
            return s.AcrossX ? new short[] { (short)-half, 0, -120, half, 1950, 120 } : new short[] { -120, 0, (short)-half, 120, 1950, half };
        }
        return generic switch
        {
            Portal140 => new short[] { -1400, 0, 0, 1400, 2500, 200 },
            Portal171 => new short[] { 0, 0, -1100, 200, 2500, 1100 },
            PortalRefineryEast or PortalHutEast => new short[] { -160, 0, (short)-(EwHalf + 200), 160, 2100, (short)(EwHalf + 200) },
            _ => null,
        };
    }

    // ---- a square set
    private static Body BuildSet(byte[] header, SetSpec s)
    {
        var m = new CarMesh("a square set", new[] { -1 }) { Limit = 1100 };
        var half = s.AcrossX ? NsHalf : EwHalf;
        // (built across x, the tunnel along z; an east-west tunnel's built with its front -- the camera's side -- at -z, then turned a
        // quarter: x -> z, its far post north, -z -> +x, its front east and the next set east)
        var from = m.Count;
        SetFrame(m, half, s.Lamp, s.NextCells * 512, s.AcrossX ? 1 : -1, 17 + (int)(s.NextCells * 7) + (s.AcrossX ? 0 : 3));
        if (!s.AcrossX) m.MoveFrom(from, v => new Vector3(-v.Z, v.Y, v.X));
        return Culled(m).ToBody(header);
    }

    // the frame across x, its far post at -half; `fz` the camera's side along z (its iron and the lamp's flex there) and the way to the
    // next set, `next` on; `seed` varies its boards
    private static void SetFrame(CarMesh m, float half, bool lamp, float next, float fz, int seed)
    {
        const float capTop = CapUnder + CapDeep;
        float R(int k, float span) => (float)((Hash(seed, k) % 1000) / 1000.0 * span);
        var front = Z * fz;
        // the footing stones, the posts on them
        foreach (var sx in new[] { -1f, 1f })
        {
            HotelKit.BevelBox(m, new Vector3(sx * half, 30, 0), new Vector3(PostW + 110, 60, PostD + 100), 18, Stone);
            Post(m, new Vector3(sx * half, 60, 0), CapUnder, PostW, PostD, 26, sx < 0 ? Timber : TimberDark);
        }
        // the cap across, its ends past the posts
        AlongX(m, -half - PostW / 2 - 90, half + PostW / 2 + 90, CapUnder + CapDeep / 2, 0, CapDeep, CapDeep + 20, 28, Timber);
        // the knee braces, post to cap
        foreach (var sx in new[] { -1f, 1f })
        {
            var low = new Vector3(sx * (half - PostW / 2 - 10), CapUnder - 430, 0);
            var high = new Vector3(sx * (half - PostW / 2 - 400), CapUnder - 10, 0);
            Beam(m, low, high, Z, 130, 110, 16, TimberDark, EndGrain);
        }
        // the iron over the joints: a plate on the cap's face where each post meets it, two bolts through it, one through each brace's foot
        foreach (var sx in new[] { -1f, 1f })
        {
            var x = sx * half;
            HotelKit.HardBox(m, new Vector3(x, CapUnder + 20, fz * (CapDeep / 2 + 18)), new Vector3(PostW + 70, 300, 16), Iron);
            Bolt(m, new Vector3(x - 55, CapUnder + 110, fz * (CapDeep / 2 + 26)), front, 20);
            Bolt(m, new Vector3(x + 55, CapUnder - 70, fz * (CapDeep / 2 + 26)), front, 20);
            Bolt(m, new Vector3(sx * (half - PostW / 2 - 70), CapUnder - 360, fz * 62), front, 16);
        }
        // the lagging over the cap: boards laid along the tunnel, uneven, short (a deck of them over the passage hid Twinsen under it)
        var boards = (int)MathF.Round(half * 2 / 260);
        for (var k = 0; k < boards; k++)
        {
            var x = -half + 60 + k * (half * 2 - 120) / Math.Max(1, boards - 1);
            float z0 = -200 - R(k, 70), z1 = 190 + R(k + 50, 80);
            AlongZ(m, z0, z1, capTop + 22, x, 40, 190 - R(k + 9, 30), 8, k % 3 == 1 ? BoardOld : Board, EndGrain);
        }
        // the lagging behind the far post, against the rock: three boards stood on edge along the tunnel
        foreach (var (y, k) in new[] { (380f, 0), (900f, 1), (1420f, 2) })
            AlongZ(m, -430 - R(k + 20, 90), 410 + R(k + 30, 90), y, -half - PostW / 2 - 30, 200, 44, 8, k == 1 ? BoardOld : Board, EndGrain);
        // the water main under the cap on the far side: its bracket bolted to the post, a flange at the set, the pipe on to the next set
        var mainAt = new Vector3(-half + PostW / 2 + 70, CapUnder - 170, 0);
        HotelKit.HardBox(m, new Vector3(-half + PostW / 2 + 40, CapUnder - 170, 0), new Vector3(80, 30, 120), Iron);
        HotelKit.Lathe(m, mainAt - Z * 25, Z, X, Y, new[] { (0f, 0f), (88f, 0f), (88f, 50f), (0f, 50f) }, 8, _ => PipeRed);
        if (next > 0) Tube(m, new[] { mainAt, mainAt + front * next }, 56, PipeRed, 6);
        else Tube(m, new[] { mainAt - front * 400, mainAt }, 56, PipeRed, 6);
        // the cables: hooks on the far post, two cables hung on them, sagging to the next set's
        foreach (var (y, r, sag) in new[] { (1330f, 17f, 130f), (1180f, 12f, 170f) })
        {
            var hook = new Vector3(-half + PostW / 2 + 22, y, fz * 30);
            Beam(m, hook - X * 20, hook + X * 26, Z, 22, 22, 0, Iron);
            if (next > 0) Sagging(m, hook + X * 10, hook + X * 10 + front * next, sag, r, Rubber, 7, 4);
        }
        // the work lamp under the cap's middle: its conduit, a junction box, the green enamel shade, the bulb glowing
        if (lamp)
        {
            var top = new Vector3(120, CapUnder, 0);
            HotelKit.BevelBox(m, top - Y * 50, new Vector3(110, 100, 110), 14, Iron);
            Beam(m, top - Y * 100, top - Y * 230, Z, 28, 28, 6, Iron);
            HotelKit.Lathe(m, top - Y * 230, -Y, X, Z, new[] { (0f, 0f), (40f, 0f), (46f, 30f), (125f, 95f), (132f, 108f), (118f, 108f) }, 8, _ => Enamel);
            GlowOrb(m, top - Y * 380, 50, Bulb, BulbHot, 6, 1.25f);
            // (the lamp's flex along the cap to the far post's cables)
            Sagging(m, top + new Vector3(-60, -40, fz * 115), new Vector3(-half + 120, CapUnder - 40, fz * 115), 50, 10, Rubber, 5, 4);
        }
    }

    // ---- the doors' portals
    public enum Sign { Refinery, Hut, Farm }

    // A heavy portal at a tunnel's end, its face to the camera: across x facing +z (the refinery's lower door: its tunnel's north end) or
    // across z facing +x (the west hut's: its stub's west end), its posts' middles `half` from the doorway's, on the end wall's face
    // (the body's origin, z 0 / x 0). Double posts, a doubled cap, braces; the doorway dark; a lantern each side; the place's sign over it.
    private static Body BuildPortal(byte[] header, bool acrossX, float half, Sign sign)
    {
        var m = new CarMesh("a door's portal", new[] { -1 }) { Limit = 1100 };
        var from = m.Count;
        const float under = 1980, deep = 240;
        // (built across x facing +z, at z 0 the wall's face)
        // the doorway's dark, back against the wall
        Glow(m, Dark, Z, new Vector3(-half + 60, 0, 8), new Vector3(half - 60, 0, 8), new Vector3(half - 60, under, 8), new Vector3(-half + 60, under, 8));
        foreach (var sx in new[] { -1f, 1f })
        {
            HotelKit.BevelBox(m, new Vector3(sx * half, 35, 150), new Vector3(420, 70, 300), 20, Stone);
            Post(m, new Vector3(sx * half, 70, 150), under, 280, 260, 34, Timber);
            // the post's iron shoe and a strap halfway up
            HotelKit.HardBox(m, new Vector3(sx * half, 170, 150), new Vector3(300, 200, 280), Iron);
            HotelKit.HardBox(m, new Vector3(sx * half, 1100, 150), new Vector3(296, 70, 276), Iron);
            Bolt(m, new Vector3(sx * half, 1100, 292), Z, 20);
            // the knee braces
            Beam(m, new Vector3(sx * (half - 150), under - 520, 150), new Vector3(sx * (half - 560), under - 10, 150), Z, 150, 130, 18, TimberDark, EndGrain);
            // a lantern on the post's face: its bracket, the cage's roof, the glass glowing
            var lan = new Vector3(sx * half, 1450, 290 + 70);
            Beam(m, lan - Z * 80 + Y * 120, lan + Y * 120, X, 26, 26, 0, Iron);
            HotelKit.Lathe(m, lan + Y * 120, -Y, X, Z, new[] { (0f, -40f), (30f, -30f), (80f, 10f), (70f, 20f) }, 6, _ => Iron);
            GlowOrb(m, lan, 58, Bulb, BulbHot, 6, 1.5f);
            HotelKit.Turned(m, lan - Y * 110, new[] { (0f, 0f), (62f, 0f), (62f, 26f), (0f, 26f) }, 6, Iron);
        }
        // the caps, doubled, their ends past the posts; iron plates over the joints
        AlongX(m, -half - 260, half + 260, under + 110, 150, 220, 280, 30, Timber);
        AlongX(m, -half - 200, half + 200, under + 330, 150, 200, 250, 26, TimberDark);
        foreach (var sx in new[] { -1f, 1f })
        {
            HotelKit.HardBox(m, new Vector3(sx * half, under + 200, 300), new Vector3(330, 360, 16), Iron);
            foreach (var (dx, dy) in new[] { (-80f, 80f), (80f, 80f), (-80f, -80f), (80f, -80f) })
                Bolt(m, new Vector3(sx * half + dx, under + 200 + dy, 308), Z, 18);
        }
        // the sign over the doorway
        SignBoard(m, new Vector3(0, under + 640, 220), 620, 300, sign);
        if (!acrossX) m.MoveFrom(from, v => new Vector3(v.Z, v.Y, -v.X));
        return Culled(m).ToBody(header);
    }

    // A portal set at an east-west stub's east end (the refinery's upper door, the north hut's): a heavy set across z, its doorway on the
    // far side of it (beyond, the dark), the place's sign hung on its far post facing the camera (+z)
    private static Body BuildEndSet(byte[] header, Sign sign)
    {
        var m = new CarMesh("a door's portal set", new[] { -1 }) { Limit = 1100 };
        var from = m.Count;
        const float half = EwHalf, under = 1800;
        foreach (var sx in new[] { -1f, 1f })
        {
            HotelKit.BevelBox(m, new Vector3(sx * half, 35, 0), new Vector3(380, 70, 340), 20, Stone);
            Post(m, new Vector3(sx * half, 70, 0), under, 260, 260, 32, Timber);
            HotelKit.HardBox(m, new Vector3(sx * half, 160, 0), new Vector3(280, 180, 280), Iron);
            Beam(m, new Vector3(sx * (half - 140), under - 480, 0), new Vector3(sx * (half - 520), under - 10, 0), Z, 150, 130, 18, TimberDark, EndGrain);
        }
        AlongX(m, -half - 250, half + 250, under + 110, 0, 220, 280, 30, Timber);
        AlongX(m, -half - 190, half + 190, under + 330, 0, 200, 250, 26, TimberDark);
        foreach (var sx in new[] { -1f, 1f })
        {
            HotelKit.HardBox(m, new Vector3(sx * half, under + 200, 148), new Vector3(330, 360, 16), Iron);
            foreach (var (dx, dy) in new[] { (-80f, 80f), (80f, -80f) }) Bolt(m, new Vector3(sx * half + dx, under + 200 + dy, 156), Z, 18);
        }
        // the lantern over the middle
        var lan = new Vector3(0, under - 160, 60);
        Beam(m, lan + Y * 160, lan + Y * 80, Z, 26, 26, 0, Iron);
        HotelKit.Lathe(m, lan + Y * 80, -Y, X, Z, new[] { (0f, -40f), (30f, -30f), (80f, 10f), (70f, 20f) }, 6, _ => Iron);
        GlowOrb(m, lan, 56, Bulb, BulbHot, 6, 1.5f);
        // (turned: the frame across z, its face east)
        m.MoveFrom(from, v => new Vector3(v.Z, v.Y, -v.X));
        // the sign on the far post's south face, the camera's side
        SignBoard(m, new Vector3(0, 1150, -half + 150), 420, 260, sign);
        return Culled(m).ToBody(header);
    }

    private static uint Hash(int a, int b)
    {
        unchecked
        {
            var h = (uint)(a * 374761393 + b * 668265263);
            h = (h ^ (h >> 13)) * 1274126177;
            return h ^ (h >> 16);
        }
    }
}

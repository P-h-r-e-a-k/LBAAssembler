using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Beacon;

// The shrine on the plateau's sand (scene 102), the hall's way in from the Mosquibees' side, and its sign. The shrine: a skep -- the
// woven dome of a beehive of old -- of wicker coiled round in bands, two shades, bound every so often, on a hexagonal plinth of honeycomb
// wax with drips of it down its edge; its doorway an arch in its front, a rim of wax round the dark, a candle each side on a lump of wax,
// a queen's crest over it (a hexagon of wax, a brass crown, a little bee-queen's head with her antennae), a glow-worm lamp on its top.
// Its front towards +z (placed turned to face north, beta 2048); the doorway's dark at ShrineDoorZ in front of the origin.
internal static partial class HallProps
{
    // the doorway: its dark's plane this far in front of the origin, its half width and height
    public const int ShrineDoorZ = 880, ShrineDoorHalf = 440, ShrineDoorHigh = 1650;
    private const float SkepFoot = 260;

    private static Body BuildShrine(byte[] header)
    {
        var m = Mesh("the shrine of the Hall of Queens");
        // the plinth: a hexagon of honeycomb wax, a flat side to the front, a lip round its top; the drips down its sides
        HotelKit.Lathe(m, V(0, 0, 0), Y, X, Z, new (float, float)[] { (0, -200), (1080, -200), (1080, SkepFoot - 60), (1040, SkepFoot), (0, SkepFoot) }, 6,
            k => k == 1 ? WaxDark : Wax, phase: 0.5f);
        var rng = new Random(13);
        for (var k = 0; k < 6; k++)
        {
            // (each flat side's middle: drips of wax, and a few hexagonal cells pressed into it)
            var a = (k + 1) * MathF.Tau / 6 - MathF.PI / 2;
            var face = V(MathF.Cos(a), 0, MathF.Sin(a));
            var side = Vector3.Cross(Y, face);
            var mid = face * 1080 * MathF.Cos(MathF.PI / 6);
            for (var d = 0; d < 2; d++)
            {
                var along = ((float)rng.NextDouble() - 0.5f) * 700;
                var p = mid + side * along + face * 6;
                ModelKit.Tube(m, new[] { p + Y * (SkepFoot - 40), p + Y * (SkepFoot - 140 - d * 30) + face * 14, p + Y * (SkepFoot - 190 - d * 50) + face * 8 }, 18, 4, new Finish(6 * 16 + 7, 0.6f));
            }
            if (Vector3.Dot(face, Z) > 0.3f)
                foreach (var along in Vector3.Dot(face, Z) > 0.9f ? new[] { -300f, 0f, 300f } : new[] { -180f, 180f })
                    ModelKit.Plate(m, Polygon(70, 6, false), mid + side * along + Y * 60, side, Y, -20, 10, 8, WaxDark, Wax, smooth: false, back: false);
        }
        // the skep: coils of wicker round a dome, each coil a bulge between two rings, the shades turn about, a binding every fourth
        // segment across them
        const int N = 18;
        var profile = new (float R, float Y)[] { (920, SkepFoot), (935, 470), (920, 760), (875, 1060), (800, 1350), (700, 1620), (570, 1860), (420, 2060), (250, 2210), (100, 2290), (0, 2320) };
        var rings = new List<(int[] Pts, float R, float Y)>();
        for (var k = 0; k < profile.Length; k++)
        {
            var (r, y) = profile[k];
            rings.Add((r == 0 ? new[] { m.P(0, V(0, y, 0)) } : m.Loop(0, V(0, y, 0), X * r, Z * r, N, 0.5f), r, y));
        }
        // the doorway cut through the front: the segments facing +z from the foot up to the door's height left open for the porch
        bool Door(int k, int j)
        {
            var a = (j + 1) * MathF.Tau / N;   // (the segment's middle angle, from +x: Loop's phase 0.5 puts its points at (j + 0.5))
            var dir = V(MathF.Cos(a), 0, MathF.Sin(a));
            return k + 1 < profile.Length && profile[k + 1].Y <= ShrineDoorHigh + 120 && Vector3.Dot(dir, Z) > 0.82f;
        }
        for (var k = 0; k + 1 < rings.Count; k++)
        {
            var (a, ra, ya) = rings[k]; var (b, rb, yb) = rings[k + 1];
            var mid = V(0, (ya + yb) / 2 - 300, 0);
            for (var j = 0; j < N; j++)
            {
                var binding = j % 4 == 1;
                var f = binding ? new Finish(1 * 16 + 3, 0.8f) : k % 2 == 0 ? Wicker : WickerDark;
                if (b.Length == 1) { m.Out(new[] { a[j], a[(j + 1) % N], b[0] }, f.Colour, mid); continue; }
                if (Door(k, j)) continue;
                m.Light = f.Light;
                m.Out(new[] { a[j], a[(j + 1) % N], b[(j + 1) % N], b[j] }, f.Colour, mid);
            }
        }
        // the coils' bulges: a thick round rope along each ring (not at the doorway), lit along
        for (var k = 1; k + 1 < profile.Length - 2; k += 2)
        {
            var (r, y) = profile[k];
            var path = Enumerable.Range(0, N + 1).Select(j => { var a = (j + 0.5f) * MathF.Tau / N; return V(MathF.Cos(a) * (r + 8), y, MathF.Sin(a) * (r + 8)); })
                .Where(p => !(p.Z > r * 0.78f && y < ShrineDoorHigh + 120)).ToList();
            // (a coil broken by the doorway: two runs either side of it)
            var runs = new List<List<Vector3>> { new() };
            for (var i = 0; i < path.Count; i++)
            {
                if (i > 0 && Vector3.Distance(path[i], path[i - 1]) > 2 * MathF.PI * r / N * 1.5f) runs.Add(new());
                runs[^1].Add(path[i]);
            }
            foreach (var run in runs.Where(x => x.Count >= 2)) ModelKit.Tube(m, run, 34, 4, k % 2 == 0 ? WickerDark : Wicker, false, false);
        }
        // the porch: the doorway's dark, a rim of wax round it in an arch, its sides in to the skep
        var arch = Arch(ShrineDoorHalf * 2, ShrineDoorHigh - ShrineDoorHalf, 10);
        var outerArch = Arch(ShrineDoorHalf * 2 + 260, ShrineDoorHigh - ShrineDoorHalf, 10);
        HotelKit.Unlit(m, Dark, Z, V(-ShrineDoorHalf, SkepFoot, ShrineDoorZ - 260), V(ShrineDoorHalf, SkepFoot, ShrineDoorZ - 260),
            V(ShrineDoorHalf, ShrineDoorHigh + SkepFoot, ShrineDoorZ - 260), V(-ShrineDoorHalf, ShrineDoorHigh + SkepFoot, ShrineDoorZ - 260));
        // (the rim: the arch's band between the opening and the outer outline, pushed out; its inner reveal dim)
        for (var i = 0; i + 1 < arch.Length; i++)
        {
            if (i == 0) continue;   // (the threshold: open)
            var p0 = arch[i]; var p1 = arch[(i + 1) % arch.Length]; var q0 = outerArch[i]; var q1 = outerArch[(i + 1) % outerArch.Length];
            Vector3 At(Vector2 p, float z) => V(p.X, p.Y + SkepFoot, z);
            HotelKit.Face(m, Wax, Z, At(p0, ShrineDoorZ), At(p1, ShrineDoorZ), At(q1, ShrineDoorZ), At(q0, ShrineDoorZ));
            var outward = Vector3.Normalize(V((q0.X + q1.X) / 2, (q0.Y + q1.Y) / 2 - (ShrineDoorHigh - ShrineDoorHalf), 0));
            HotelKit.Face(m, WaxDark, outward, At(q0, ShrineDoorZ), At(q1, ShrineDoorZ), At(q1, ShrineDoorZ - 300), At(q0, ShrineDoorZ - 300));
            HotelKit.Face(m, WaxDark with { Light = 0.35f }, -outward, At(p0, ShrineDoorZ), At(p1, ShrineDoorZ), At(p1, ShrineDoorZ - 260), At(p0, ShrineDoorZ - 260));
        }
        // the threshold: a step of wax
        HotelKit.BevelBox(m, V(0, SkepFoot - 30, ShrineDoorZ - 100), V(ShrineDoorHalf * 2 + 300, 60, 340), 14, WaxDark, Wax);
        // the candles either side, each on a lump of wax
        foreach (var sx in new[] { -1f, 1f })
        {
            var at = V(sx * (ShrineDoorHalf + 300), SkepFoot, ShrineDoorZ + 40);
            HotelKit.Cushion(m, at + Y * 50, V(110, 60, 100), 2.2f, Wax, 8, 4);
            HotelKit.Turned(m, at + Y * 100, new (float, float)[] { (0, 0), (36, 0), (36, 240), (28, 256), (0, 256) }, 6, new Finish(2 * 16 + 7, 0.8f));
            FlameAt(m, at + Y * 356, 110, sx * 8);
        }
        // the crest over the doorway: a hexagon of wax, a brass crown, a bee-queen's head with her antennae
        var crestAt = V(0, SkepFoot + ShrineDoorHigh + 260, ShrineDoorZ - 60);
        ModelKit.Plate(m, Polygon(260, 6, false), crestAt, X, Y, -40, 20, 14, Wax, WaxDark, smooth: false);
        var crown = new[] { new Vector2(-120, 0), new Vector2(120, 0), new Vector2(120, 70), new Vector2(80, 120), new Vector2(45, 70), new Vector2(0, 140),
            new Vector2(-45, 70), new Vector2(-80, 120), new Vector2(-120, 70) }.Select(p => p + new Vector2(0, 40)).ToArray();
        ModelKit.Plate(m, crown, crestAt + Z * 20, X, Y, 0, 18, 5, Gold, Brass, smooth: false, back: false);
        HotelKit.Cushion(m, crestAt + V(0, -70, 50), V(95, 70, 40), 2.4f, new Finish(12 * 16 + 4, 0.9f), 10, 4);
        foreach (var sx in new[] { -1f, 1f })
        {
            HotelKit.Orb(m, crestAt + V(sx * 48, -55, 92), 26, new Finish(4 * 16 + 5, 0.9f), 6, 3);
            ModelKit.Tube(m, new[] { crestAt + V(sx * 30, -10, 60), crestAt + V(sx * 70, 40, 70), crestAt + V(sx * 120, 50, 75) }, 7, 4, Iron);
        }
        ModelKit.Tube(m, new[] { crestAt + V(0, -110, 85), crestAt + V(0, -150, 120), crestAt + V(0, -200, 130) }, 9, 4, new Finish(12 * 16 + 3, 0.9f));
        // the glow-worm lamp on top
        HotelKit.Turned(m, V(0, 2300, 0), new (float, float)[] { (0, 0), (90, 0), (70, 40), (20, 60), (0, 60) }, 6, Iron);
        for (var k = 0; k < 4; k++)
        {
            var a = k * MathF.Tau / 4 + 0.4f;
            Strand(m, V(MathF.Cos(a) * 80, 2340, MathF.Sin(a) * 80), V(MathF.Cos(a) * 80, 2560, MathF.Sin(a) * 80), 7, 3 * 16 + 3);
        }
        HotelKit.Turned(m, V(0, 2560, 0), new (float, float)[] { (0, 0), (110, 0), (60, 60), (10, 110), (0, 120) }, 6, Iron);
        Worms(m, V(0, 2420, 0), 120, 4, 3);
        return m.ToBody(header);
    }

    // an arch's outline (its foot's middle at the origin, `w` wide, its sides `h` high, a half circle over them), anticlockwise
    internal static Vector2[] Arch(float w, float h, int segments = 8)
    {
        var r = w / 2;
        var points = new List<Vector2> { new(-r, 0), new(r, 0) };
        for (var i = 0; i <= segments; i++)
        {
            var a = MathF.PI * i / segments;
            points.Add(new Vector2(r * MathF.Cos(a), h + r * MathF.Sin(a)));
        }
        return points.ToArray();
    }

    // ---- the sign: a post of old wood, a hexagonal board of wax on it (its face towards +z), a brass crown and a closed eye on it -- hush
    private static Body BuildSign(byte[] header)
    {
        var m = Mesh("the shrine's sign");
        HotelKit.Lathe(m, V(0, 0, 0), Y, X, Z, new (float, float)[] { (0, -100), (55, -100), (55, 1280), (40, 1320), (0, 1330) }, 6, _ => Wood);
        var c = V(0, 1080, 60);
        ModelKit.Plate(m, Polygon(280, 6, false), c, X, Y, -30, 20, 16, Wax, WaxDark, smooth: false, backBevel: true);
        var crown = new[] { new Vector2(-110, 0), new Vector2(110, 0), new Vector2(110, 60), new Vector2(72, 105), new Vector2(40, 60), new Vector2(0, 125),
            new Vector2(-40, 60), new Vector2(-72, 105), new Vector2(-110, 60) }.Select(p => p + new Vector2(0, 30)).ToArray();
        ModelKit.Plate(m, crown, c + Z * 20, X, Y, 0, 14, 4, Gold, Brass, smooth: false, back: false);
        // (the closed eye under the crown: a lid's curve and its lashes, dark)
        var eye = Enumerable.Range(0, 7).Select(k => { var t = k / 6f; return c + V(-100 + 200 * t, -70 - 40 * MathF.Sin(t * MathF.PI), 22); }).ToList();
        ModelKit.Tube(m, eye, 9, 4, new Finish(3 * 16 + 1, 0.4f));
        foreach (var t in new[] { 0.25f, 0.5f, 0.75f })
        {
            var p = c + V(-100 + 200 * t, -70 - 40 * MathF.Sin(t * MathF.PI), 22);
            Strand(m, p, p + V((t - 0.5f) * 40, -40, 0), 5, 3 * 16 + 1);
        }
        // a little roof over the board, against the weather
        HotelKit.Face(m, WoodDark, V(0, 1, 1), V(-320, 1420, 160), V(320, 1420, 160), V(320, 1520, 0), V(-320, 1520, 0));
        HotelKit.Face(m, WoodDark, V(0, 1, -1), V(-320, 1420, -160), V(320, 1420, -160), V(320, 1520, 0), V(-320, 1520, 0));
        HotelKit.Face(m, Wood, -Y, V(-320, 1420, -160), V(320, 1420, -160), V(320, 1420, 160), V(-320, 1420, 160));
        return m.ToBody(header);
    }
}

using System.Numerics;

namespace LBAAssembler.Terrain.Beacon;

// Old Tock's clockwork wings (the user, 2026-12-17: "we could have Twinsen have to get clockwork wings to take part in the flight-school"):
// wings for someone born without them, worn on the back. Their shape, for a body of any bone -- the pair on its stand in the clock tower
// (TowerProps), and the pair on Twinsen's back in his flight (drawn by the engine's flight: Add).
//   - the spring drum between the shoulder blades: a brass barrel lying along z, its back cover (+z, away from the wearer) a steel
//     ratchet wheel with its click, the winding arbor's square through it and a bow key on it -- wound, a turn of the key a few flaps;
//     the unwound pair (Unwound: the spring not in it yet) has the cover off, the barrel's dark inside showing, and no key;
//   - a padded leather back plate on its front (-z, against the wearer's back), two straps forward over the shoulders, a belt under it;
//   - a hinge each side of the drum, a wing on each: five brass ribs fanned out from it like a fan's sticks, the longest at the top -- the
//     spar, thicker -- each tipped with a little brass knob; between each two ribs a panel of amber oiled silk (seen through), its free edge
//     cut in between the tips, as a bat's is. Spread, the fan opens up and out to the side; folded, it closes down along the back, the
//     tips swept back behind the wearer.
// Its middle `at` is the drum's middle; the wings spread to +-x, their front -z. Open (spread 1) the span is some 1,420 at scale 1 (for
// Twinsen, some 1,240 tall); folded (0) they hang 650 under the hinges. Some 560 points and 420 polygons.
internal static class ClockworkWings
{
    private static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;
    private static Vector3 V(float x, float y, float z) => new(x, y, z);

    // (a colour runs up its ramp by light x 9 steps: colour % 16 + light x 9 within 15)
    private static readonly Finish Brass = new(6 * 16 + 5, 0.95f), BrassDark = new(6 * 16 + 3, 0.9f), Steel = new(3 * 16 + 4, 0.8f), SteelDark = new(3 * 16 + 2, 0.7f),
        Leather = new(1 * 16 + 5, 0.9f), LeatherDark = new(1 * 16 + 3, 0.8f), Stitch = new(2 * 16 + 6, 0.8f);
    // the oiled silk: amber, seen through (what is behind it drawn in this colour's ramp); the drum's dark inside
    private const int Silk = 6 * 16 + 10, Inside = 1 * 16 + 1;

    // the ribs from the spar (0, the top) down: each one's length, and where it points (degrees from straight down, out towards its side)
    // folded and spread
    private static readonly float[] RibLength = { 660, 615, 555, 480, 390 };
    private static readonly float[] Folded = { 26, 21, 16, 11, 6 }, Open = { 124, 101, 79, 57, 35 };
    private const float DrumR = 120, DrumFront = -65, DrumBack = 65, HingeX = 172, HingeY = 40;

    // The wings wound, at `at`, `spread` 0 (folded) to 1 (open), `scale` times as big, on `bone` of the body
    public static void Add(CarMesh m, Vector3 at, float spread, float scale = 1f, int bone = 0) => Draw(m, at, spread, scale, bone, wound: true);

    // The same before Tock has the spring for them: the drum's back cover off, no key
    public static void Unwound(CarMesh m, Vector3 at, float spread, float scale = 1f, int bone = 0) => Draw(m, at, spread, scale, bone, wound: false);

    // The same with each wing on a bone of its own (`west` the -x one's, `east` the +x one's), the drum and its plate on `bone`: a pair that
    // flaps (TowerWorks' flying pair). Each wing's bone turns about its hinge (Hinge)
    public static void AddJointed(CarMesh m, Vector3 at, float spread, float scale, int bone, int west, int east, bool wound) =>
        Draw(m, at, spread, scale, bone, wound, s => s < 0 ? west : east);
    // a wing's hinge (s -1 the -x one, 1 the +x one), for its bone's pivot
    public static Vector3 Hinge(Vector3 at, float s, float scale = 1f) => at + V(s * HingeX, HingeY, 10) * scale;

    private static void Draw(CarMesh m, Vector3 at, float spread, float scale, int bone, bool wound, Func<float, int>? sideBone = null)
    {
        sideBone ??= _ => bone;
        spread = Math.Clamp(spread, 0, 1);
        Vector3 P(float x, float y, float z) => at + V(x, y, z) * scale;
        float S(float d) => d * scale;

        // ---- the drum: a brass barrel along z, a rolled rim at each end
        TowerKit.Lathe(m, bone, P(0, 0, DrumFront), Z, X, Y,
            new[] { (0f, 0f), (S(DrumR - 22), 0f), (S(DrumR), S(14)), (S(DrumR), S(DrumBack - DrumFront - 14)), (S(DrumR - 14), S(DrumBack - DrumFront)) }, 12,
            k => k == 2 ? Brass : BrassDark);
        if (wound)
        {
            // its back cover: a ring of brass, the steel ratchet wheel proud of it, the click riding it, the arbor's square and the key
            TowerKit.Disc(m, bone, P(0, 0, DrumBack), Z, X, S(DrumR - 14), 12, Brass);
            TowerKit.Gear(m, bone, P(0, 0, DrumBack + 22), Z, X, S(70), S(92), 12, S(20), Steel, SteelDark, pointed: true);
            TowerKit.BevelBox(m, bone, P(78, 78, DrumBack + 14), V(S(80), S(26), S(26)), S(6), SteelDark);
            TowerKit.Lathe(m, bone, P(0, 0, DrumBack + 22), Z, X, Y, new[] { (S(26), 0f), (S(26), S(20)), (S(18), S(26)) }, 6, _ => Brass);
            // the key: its shank back out of the arbor, a collar, the bow -- two lobes either side, flat (x across, along z)
            TowerKit.Rod(m, bone, P(0, 0, DrumBack + 40), P(0, 0, DrumBack + 150), S(15), Brass, 6);
            TowerKit.Lathe(m, bone, P(0, 0, DrumBack + 120), Z, X, Y, new[] { (S(20), 0f), (S(28), S(8)), (S(28), S(22)), (S(20), S(30)) }, 8, _ => Brass);
            ModelKit.Plate(m, BowOutline(scale), at + Z * S(DrumBack + 150), X, Z, -S(9), S(9), S(4), Brass, BrassDark, smooth: true, back: true, bone: bone);
        }
        else
        {
            // the cover off: the barrel's dark inside, its rim's edge, the arbor alone in the middle
            TowerKit.Lathe(m, bone, P(0, 0, DrumBack - 2), -Z, X, Y, new[] { (S(DrumR - 14), 0f), (S(DrumR - 26), S(6)), (S(DrumR - 28), S(60)) }, 12, _ => BrassDark);
            TowerKit.Disc(m, bone, P(0, 0, DrumBack - 60), Z, X, S(DrumR - 28), 12, BrassDark, Inside);
            TowerKit.Rod(m, bone, P(0, 0, DrumBack - 62), P(0, 0, DrumBack + 10), S(16), Steel, 6);
        }

        // ---- the back plate (padded leather against the wearer's back), the straps forward over the shoulders and the belt
        TowerKit.BevelBox(m, bone, P(0, 10, DrumFront - 25), V(S(300), S(340), S(40)), S(14), Leather, LeatherDark);
        foreach (var s in new[] { -1f, 1f })
        {
            ModelKit.Tube(m, new[] { P(s * 112, 150, DrumFront - 30), P(s * 122, 205, DrumFront - 70), P(s * 128, 215, DrumFront - 150), P(s * 130, 175, DrumFront - 220) },
                k => S(17 - k), 5, _ => Leather, bone: bone);
            ModelKit.Tube(m, new[] { P(s * 130, -150, DrumFront - 30), P(s * 150, -160, DrumFront - 90), P(s * 158, -160, DrumFront - 170) }, _ => S(15), 5, _ => LeatherDark, bone: bone);
            // (a buckle on each shoulder strap)
            TowerKit.BevelBox(m, bone, P(s * 120, 200, DrumFront - 60), V(S(46), S(30), S(46)), S(6), Brass);
        }
        // (a stitched seam round the plate's face)
        TowerKit.Face(m, bone, Stitch, Z, P(-128, 162, DrumFront - 4), P(128, 162, DrumFront - 4), P(128, 150, DrumFront - 4), P(-128, 150, DrumFront - 4));

        // ---- each side: the arm from the drum to the hinge, the hinge, the ribs, the silk
        foreach (var s in new[] { -1f, 1f })
        {
            var hinge = P(s * HingeX, HingeY, 10);
            TowerKit.Rod(m, bone, P(s * (DrumR - 20), HingeY, 10), hinge, S(26), BrassDark, 6);
            var wing = bone;
            bone = sideBone(s);
            TowerKit.Lathe(m, bone, hinge - Z * S(40), Z, X, Y, new[] { (0f, 0f), (S(40), 0f), (S(48), S(10)), (S(48), S(70)), (S(40), S(80)), (0f, S(80)) }, 8, _ => Brass);
            var tips = new Vector3[RibLength.Length];
            for (var k = 0; k < RibLength.Length; k++)
            {
                var phi = (Folded[k] + (Open[k] - Folded[k]) * spread) * MathF.PI / 180;
                var dir = V(s * MathF.Sin(phi), -MathF.Cos(phi), 0);
                // (swept back behind the wearer as they fold)
                var back = (40 + 260 * (1 - spread)) * (0.6f + 0.4f * k / (RibLength.Length - 1f));
                var root = hinge + dir * S(36);
                var tip = hinge + dir * S(RibLength[k]) + Z * S(back);
                var mid = Vector3.Lerp(root, tip, 0.5f) + Z * S(back * 0.15f) + Y * S(12);
                tips[k] = tip;
                var thick = k == 0 ? 22f : 14f;
                ModelKit.Tube(m, new[] { root, mid, tip }, i => S(thick * (1 - 0.3f * i)), k == 0 ? 6 : 5, _ => k == 0 ? Brass : BrassDark, capA: false, capB: false, bone: bone);
                TowerKit.Orb(m, bone, tip, S(k == 0 ? 30 : 22), Brass, 6, 3);
            }
            // the silk between the ribs: from near the hinge to the tips, its free edge cut in between them
            for (var k = 0; k + 1 < RibLength.Length; k++)
            {
                var near = hinge + (Vector3.Normalize(tips[k] - hinge) + Vector3.Normalize(tips[k + 1] - hinge)) * S(30);
                var edge = Vector3.Lerp(tips[k], tips[k + 1], 0.5f);
                edge = hinge + (edge - hinge) * 0.8f;
                m.Pane(bone, Silk, near, tips[k], edge);
                m.Pane(bone, Silk, near, edge, tips[k + 1]);
            }
            bone = wing;
        }
    }

    // The key's bow: two round lobes either side of its shank (x across, y here along z from the shank's end), as a heart on its side
    private static List<Vector2> BowOutline(float scale)
    {
        var o = new List<Vector2>();
        // (anticlockwise: up the right lobe's outside and round its top, down to the notch, round the left lobe, back to the shank)
        for (var k = 0; k <= 10; k++) { var a = -MathF.PI * 0.75f + MathF.PI * 1.25f * k / 10; o.Add(new Vector2(46 + 50 * MathF.Cos(a), 54 + 50 * MathF.Sin(a)) * scale); }
        o.Add(new Vector2(0, 80) * scale);
        for (var k = 0; k <= 10; k++) { var a = MathF.PI * 0.5f + MathF.PI * 1.25f * k / 10; o.Add(new Vector2(-46 + 50 * MathF.Cos(a), 54 + 50 * MathF.Sin(a)) * scale); }
        o.Add(new Vector2(0, -8) * scale);
        return o;
    }
}

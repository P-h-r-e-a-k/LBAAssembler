using System.Numerics;
using LbaBodyStudio;
using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// Celebration Island's ways to the Dark Monk statuettes (the user, 2026-11-26/27: "Let's add a ladder to the back of the building and have
// one at the top on the book. The floating platforms that were in the lava in the retail game, let's add them back in and have one in the
// centre of the lava on a fixed block, and have others that sink below, then re-emerge, and some that move backwards and forwards for a
// timing puzzle"): the temple's ladder up its back wall to the book that is its roof, the lava's stepping slabs -- basalt, glowing where
// the lava licks them -- and the fixed block in the lava's middle. Their own entity (CitadelProps.InstallOwn). Built lit, each face at its
// own angle (the user's rule: lots of normals).
internal static class CelebrationProps
{
    public const int Ladder = 1, Step = 2, Pillar = 3, Lift = 4, LadderTop = 5;
    // the ladder: its foot at the actor's place, up its own +y LadderHigh, its rungs this far apart; against a wall on its own -z side
    public const int LadderHigh = 4900, RungGap = 250, LadderHalf = 230;
    // a stepping slab: its top at the actor's place (the box's top: a carrier carries what stands on it there), StepHalf either way, StepDeep down
    // (a cell wide: Twinsen's standing Sporty jump, measured 2026-11-27, lands 1,826-1,919 out -- from a slab's middle, 900 over the lava,
    // into the next one's middle)
    public const int StepHalf = 512, StepDeep = 420;
    // the lift in the lava's middle: a slab a little smaller (LiftHalf: out of a standing jump's reach of every shore while it is down)
    public const int LiftHalf = 448;
    // the block: its top at the actor's place, PillarHalf either way, a column down PillarDeep into the lava -- glowing only its last
    // PillarGlow, where the lava is
    public const int PillarHalf = 448, PillarDeep = 2500, PillarGlow = 520;
    private const int Lacquer = 4 * 16 + 3, LacquerDark = 4 * 16 + 1, Rope = 1 * 16 + 5, Rock = 3 * 16 + 2, RockDark = 3 * 16 + 1, RockTop = 3 * 16 + 4,
        Ember = 4 * 16 + 12, EmberHot = 6 * 16 + 13;

    private const string What = "Celebration Island's ways to the statuettes";
    private static IEnumerable<(int, string, Func<byte[], Body>, short[]?)> Own => new (int, string, Func<byte[], Body>, short[]?)[]
    {
        // (the ladder's box its own, in the room's axes as the top's is -- out from the wall the room's x, across it its z -- its whole height:
        // walked over (RaceTrackStory.WalkOverArmour), it stops no one, climbed by its zone; the drawing's sort goes by it (SORT.CPP
        // SortStanding). A speck at its foot till 2026-12-19, when the lava's block, sorted against that, was drawn over it.)
        (Ladder, "the temple's ladder", BuildLadder, new short[] { -20, 0, -LadderHalf - 50, 150, LadderHigh, LadderHalf + 50 }),
        (Step, "a stepping slab in the lava", BuildStep, new short[] { -StepHalf, -StepDeep, -StepHalf, StepHalf, 0, StepHalf }),
        (Pillar, "the block in the lava's middle", BuildPillar, new short[] { -PillarHalf, -PillarDeep, -PillarHalf, PillarHalf, 0, PillarHalf }),
        (Lift, "the lift slab in the lava", BuildLift, new short[] { -LiftHalf, -StepDeep, -LiftHalf, LiftHalf, 0, LiftHalf }),
        // (the ladder's top, at the roof's edge: a box of its own up there, in the room's axes -- placed turned a quarter, as the ladder is,
        // its own z the room's x, its own x the room's -z)
        (LadderTop, "the temple's ladder's top", BuildLadderTop, new short[] { (short)(TopOver - 60), (short)(-TopDown), (short)(-LadderHalf - 60), (short)(TopOff + 60), (short)(GrabUp + 60), (short)(LadderHalf + 60) }),
    };
    // the ladder's top: its rails' last TopDown under the roof's edge, carried GrabUp over it and bent back TopOver over the roof, TopOff off the wall
    private const float GrabUp = 450, TopOver = -260, TopOff = 90, TopDown = 700;
    // (each body by a name, for a look at it before a build: SweepMiscBodies)
    internal static IEnumerable<(string Name, Func<byte[], Body> Build)> Looks => Own.Select(o => (o.Item2, o.Item3));
    public static List<string> Install(string gameDirectory) => new() { Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own).Log };
    public static int Entity(string gameDirectory) => Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own).Entity;
    public static SceneActorModel Actor(string gameDirectory, int generic, int x, int y, int z, int beta = 0)
    {
        var a = Citadel.CitadelProps.Actor(generic, x, y, z, beta);
        if (Entity(gameDirectory) is var e && e >= 0) a.Entity = e;
        return a;
    }

    // The ladder's top, a body of its own placed at the roof's edge (its origin the ladder's top): the rails' last stretch under the edge,
    // carried on GrabUp and bent back over the edge, down to just over the roof -- a roof ladder's grab rails -- and a bar across them up
    // there. On the ladder itself, whose origin is its foot, they were never drawn from the temple's book: the actor's place far down off
    // the screen, the whole ladder was left out -- the user, 2026-11-28 and 2026-12-01, "isn't visible from the top of the book for Twinsen
    // to use it to climb back down again", "non visible from on the book". (Since 2026-12-18 the ladder is drawn from up there too: its
    // actor's NO_PRE_CLIP, RaceTrackStory.CelebrationStatuettes.)
    // Modelled 2026-12-09 (the quality sweep: square bars with the engine's spheres at their corners): the rails under the edge the
    // ladder's own (the same eight sides in the same two reds: they lie over the ladder's), a turned collar where each becomes the
    // thinner grab rail, the grab rails round tubes bent over in two curves, a foot plate where each comes down on the roof, the two
    // bars across let into them with a ball on each end, the rungs bound with rope as the ladder's are.
    private static Body BuildLadderTop(byte[] header)
    {
        var m = new CarMesh("the temple's ladder's top", new[] { -1 });
        m.Light = 0.95f;
        const float Rail = 70, RoofAbove = -330, Grab = 25, Bend = 110;
        foreach (var x in new[] { -LadderHalf, LadderHalf })
        {
            m.Light = 0.95f;
            var low = m.Loop(0, new Vector3(x, -TopDown, TopOff), new Vector3(Rail / 2, 0, 0), new Vector3(0, 0, Rail / 2), 8);
            var high = m.Loop(0, new Vector3(x, 0, TopOff), new Vector3(Rail / 2, 0, 0), new Vector3(0, 0, Rail / 2), 8);
            m.Skin(low, high, i => i % 2 == 0 ? Lacquer : LacquerDark, new Vector3(x, -TopDown / 2f, TopOff));
            // the collar on the rail's end: a bead, a neck, the grab rail out of it
            HotelKit.Lathe(m, new Vector3(x, 0, TopOff), Y, X, Z, new[] { (Rail / 2, 0f), (Rail / 2 + 9, 10f), (Rail / 2 + 9, 24f), (Rail / 2 - 2, 36f), (Grab + 4, 58f), (Grab, 70f) }, 8,
                k => k is 1 ? LacquerLit : LacquerF);
            // the grab rail: up, over in a curve, back, down in a curve to the roof
            var path = new List<Vector3> { new(x, 66, TopOff) };
            for (var k = 0; k <= 3; k++) { var a = MathF.PI / 2 * k / 3; path.Add(new Vector3(x, GrabUp - Bend + Bend * MathF.Sin(a), TopOff - Bend + Bend * MathF.Cos(a))); }
            for (var k = 0; k <= 3; k++) { var a = MathF.PI / 2 * k / 3; path.Add(new Vector3(x, GrabUp - Bend + Bend * MathF.Cos(a), TopOver + Bend - Bend * MathF.Sin(a))); }
            path.Add(new Vector3(x, RoofAbove + 16, TopOver));
            ModelKit.Tube(m, path, Grab, 8, LacquerF, false, false);
            // its foot on the roof: a plate, bevelled
            HotelKit.Lathe(m, new Vector3(x, RoofAbove, TopOver), Y, X, Z, new[] { (0f, 0f), (Grab + 26, 0f), (Grab + 26, 12f), (Grab + 14, 22f), (Grab, 24f) }, 8, k => k is 2 ? LacquerLit : LacquerDarkF);
        }
        for (var y = -RungGap; y > -TopDown; y -= RungGap) Rung(m, y, TopOff);
        // the two bars across the top, a ball on each end outside the rails
        foreach (var z in new[] { TopOff, TopOver })
        {
            ModelKit.Tube(m, new[] { new Vector3(-LadderHalf - Grab - 6, GrabUp, z), new Vector3(LadderHalf + Grab + 6, GrabUp, z) }, 15, 6, LacquerDarkF, false, false);
            foreach (var x in new[] { -LadderHalf - Grab - 14f, LadderHalf + Grab + 14 }) HotelKit.Orb(m, new Vector3(x, GrabUp, z), 22, LacquerLit, 6, 4);
        }
        return m.ToBody(header);
    }

    private static readonly Finish LacquerF = new(Lacquer, 0.95f), LacquerDarkF = new(LacquerDark, 0.95f), LacquerLit = new(Lacquer + 1, 0.95f), RopeF = new(Rope, 0.8f), RopeDark = new(Rope - 2, 0.8f);
    private static Vector3 X => Vector3.UnitX;
    private static Vector3 Y => Vector3.UnitY;
    private static Vector3 Z => Vector3.UnitZ;

    // a rung between the rails at height y, `off` from the wall: a round bar, a knot of rope round it at each rail
    private static void Rung(CarMesh m, float y, float off)
    {
        ModelKit.Tube(m, new[] { new Vector3(-LadderHalf, y, off), new Vector3(LadderHalf, y, off) }, 11, 5, LacquerF, false, false);
        foreach (var side in new[] { -1f, 1f })
            HotelKit.Lathe(m, new Vector3(side * (LadderHalf - 62), y, off), X * side, Y, Z, new[] { (11f, 0f), (22f, 13f), (11f, 26f) }, 5, k => k is 0 ? RopeF : RopeDark);
    }

    // The ladder: two red-lacquered rails, bevelled, a rung every RungGap bound with rope at each end, standing off the wall on stand-offs
    // (2026-12-09: the rungs round bars, their rope modelled: the engine's spheres were drawn through the rails under OpenGL)
    private static Body BuildLadder(byte[] header)
    {
        var m = new CarMesh("the temple's ladder", new[] { -1 });
        m.Light = 0.95f;
        const float Rail = 70, Off = 90;
        foreach (var x in new[] { -LadderHalf, LadderHalf })
        {
            m.Light = 0.95f;
            // (a rail: four long faces and the two bevels at its corners -- an octagon's section)
            var low = m.Loop(0, new Vector3(x, 0, Off), new Vector3(Rail / 2, 0, 0), new Vector3(0, 0, Rail / 2), 8);
            var high = m.Loop(0, new Vector3(x, LadderHigh, Off), new Vector3(Rail / 2, 0, 0), new Vector3(0, 0, Rail / 2), 8);
            m.Skin(low, high, i => i % 2 == 0 ? Lacquer : LacquerDark, new Vector3(x, LadderHigh / 2f, Off));
            m.Cap(high, m.P(0, new Vector3(x, LadderHigh + 50, Off)), Lacquer, new Vector3(x, LadderHigh - 30, Off));
            // (stand-offs to the wall, every few rungs)
            for (var y = 600; y < LadderHigh; y += 1500)
                m.Box(0, new Vector3(x, y, Off / 2), new Vector3(Rail * 0.7f, Rail * 0.7f, Off), LacquerDark, Lacquer);
        }
        for (var y = RungGap; y < LadderHigh - 40; y += RungGap) Rung(m, y, Off);
        if (m.Count > 550) m.Limit = 1100;
        return m.ToBody(header);
    }

    // A stepping slab: a basalt plate, its top a little domed and its edge worn, its sides glowing hot down to the lava
    private static Body BuildStep(byte[] header)
    {
        var m = new CarMesh("a stepping slab in the lava", new[] { -1 });
        Slab(m, StepHalf, StepDeep);
        return m.ToBody(header);
    }

    // The lift: a stepping slab a little smaller, the same rock -- it rises out of the lava high over it and sinks back
    private static Body BuildLift(byte[] header)
    {
        var m = new CarMesh("the lift slab in the lava", new[] { -1 });
        Slab(m, LiftHalf, StepDeep);
        return m.ToBody(header);
    }

    // The block: a column of the same rock standing high out of the lava, its top a slab like the steps' -- the statuette's
    private static Body BuildPillar(byte[] header)
    {
        var m = new CarMesh("the block in the lava's middle", new[] { -1 });
        Slab(m, PillarHalf, PillarDeep, PillarGlow);
        if (m.Count > 550) m.Limit = 1100;
        return m.ToBody(header);
    }

    // the basalt: its facets' greys (no two neighbours one), the worn top's, the rock where the heat has got into it; then the glow, drawn
    // as it is (unlit: it is its own light), a deep red down to the lava's orange and amber
    private static readonly Finish[] Basalt = { new(Rock, 0.9f), new(RockDark, 0.9f), new(Rock + 1, 0.75f), new(Rock, 0.7f), new(RockDark, 0.75f) };
    private static readonly Finish[] BasaltTop = { new(RockTop, 0.9f), new(RockTop, 0.82f), new(RockTop, 0.9f), new(RockTop + 1, 0.75f) };
    private static readonly Finish RockHot = new(4 * 16 + 1, 0.5f);
    private static readonly int[] Glow = { 4 * 16 + 5, 4 * 16 + 8, 241 };

    // A stone of the lava (2026-12-09, the quality sweep: it was an eight-sided coin of five rings, its glowing foot painted high on the
    // reds' ramp and lit off its end, pink and cream): ten corners round it, none as far out as the next and none on a circle -- a
    // squarish stone, as wide as the old one, filling more of the box Twinsen stands on -- every facet with corners of its own. From
    // the top down: the worn top in three rings of facets up to a low crown, the broken edge, the lip; down the side a ledge with an
    // undercut under it (two down the column); the rock the heat has reddened; and the glow in bands to the foot.
    // (glow: how far up from its foot its sides glow hot -- a slab's lower part, the column's only at the lava)
    private static void Slab(CarMesh m, float half, float deep, float glow = 0)
    {
        const int N = 10;
        float hx = half * 1.115f, hz = half * 0.998f;
        float[] reach = { 1.00f, 0.955f, 0.99f, 0.965f, 1.00f, 0.95f, 0.985f, 0.97f, 0.96f, 0.995f };
        float[] turn = { 0.10f, -0.16f, 0.05f, 0.20f, -0.10f, 0.12f, -0.20f, 0.08f, -0.05f, 0.15f };
        // (the worn top's corners up and down a little, so its facets lie each at its own angle)
        float[] bump = { 4, -5, 2, 6, -3, -6, 5, -2, 1, -5 };
        Vector3 At(int j, float s, float y, float rough = 1)
        {
            j = (j % N + N) % N;
            if (y > -20) y += bump[(j + (int)(s * 10)) % N] * (y > 0 ? 1 : 0.5f);
            var a = (j + 0.5f + turn[j]) * MathF.Tau / N;
            float c = MathF.Cos(a), sn = MathF.Sin(a);
            // (a superellipse: squarer than a circle)
            const float e = 2 / 2.6f;
            var k = s * (1 + (reach[j] - 1) * rough);
            return new Vector3(hx * k * MathF.Sign(c) * MathF.Pow(MathF.Abs(c), e), y, hz * k * MathF.Sign(sn) * MathF.Pow(MathF.Abs(sn), e));
        }
        var hot = glow > 0 ? glow : deep * 0.5f;
        var rockEnd = -(deep - hot);
        // the rings, top down: how far out, how high, how much of the corners' unevenness; and what each band under a ring is
        var rings = new List<(float S, float Y, float Rough)> { (0.33f, 5, 2.2f), (0.66f, 3, 1.6f), (0.89f, -10, 1.2f), (0.97f, -36, 1), (1.0f, -80, 1) };
        if (glow > 0)
        {
            rings.Add((0.975f, -460, 1.2f)); rings.Add((0.93f, -478, 1.2f)); rings.Add((0.98f, -1180, 0.8f)); rings.Add((0.94f, -1198, 0.8f));
        }
        else { rings.Add((0.985f, rockEnd * 0.6f, 1.1f)); rings.Add((0.94f, rockEnd * 0.6f - 16, 1.1f)); }
        var rock = rings.Count;
        rings.Add((0.955f, rockEnd, 1));
        rings.Add((0.95f, rockEnd - hot * 0.22f, 1));
        rings.Add((0.94f, rockEnd - hot * 0.48f, 1));
        rings.Add((0.92f, rockEnd - hot * 0.76f, 1));
        rings.Add((0.89f, -deep, 1));
        // the crown: facets round a point a little off the middle
        var top = new Vector3(hx * 0.04f, 12, -hz * 0.05f);
        for (var j = 0; j < N; j++)
            HotelKit.Face(m, BasaltTop[(j * 3) % BasaltTop.Length], Y, top, At(j, rings[0].S, rings[0].Y, rings[0].Rough), At(j + 1, rings[0].S, rings[0].Y, rings[0].Rough));
        for (var k = 0; k + 1 < rings.Count; k++)
        {
            var (s0, y0, g0) = rings[k];
            var (s1, y1, g1) = rings[k + 1];
            for (var j = 0; j < N; j++)
            {
                Vector3 a = At(j, s0, y0, g0), b = At(j + 1, s0, y0, g0), c = At(j + 1, s1, y1, g1), d = At(j, s1, y1, g1);
                var mid = (a + b + c + d) / 4;
                var outward = k < 3 ? Y : Vector3.Normalize(new Vector3(mid.X, 0, mid.Z));
                if (k > rock) HotelKit.Unlit(m, Glow[k - rock - 1], outward, a, b, c, d);
                else HotelKit.Face(m, k == rock ? RockHot : k < 3 ? BasaltTop[(j * 3 + k * 5 + 1) % BasaltTop.Length] : Basalt[(j * 7 + k * 3) % Basalt.Length], outward, a, b, c, d);
            }
        }
    }
}

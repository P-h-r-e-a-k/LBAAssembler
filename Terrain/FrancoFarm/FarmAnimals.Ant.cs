using System.Buffers.Binary;
using System.IO;
using System.Numerics;
using LBAAssembler.Characters;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.FrancoFarm;

// The dairy ants the parlour milks (the user, 2026-12-08: "instead of cows however let's milk ants loosely based on this NPC '257: Ant guy with
// backpack on Zeelich'"): an entity of their own (never the game's 182, the island's own ant guy's), their body and animations made here.
// Livestock: a six-legged ant about 700 high at its back and 1,550 long (a cow beside Twinsen's 1,238), its head the ant guy's -- round,
// brown chitin, big dark eyes, long elbowed antennae with clubbed tips -- with mandibles; its milk in a honeypot ant's swollen gaster (the
// repletes of a honeypot nest: the abdomen stretched into a pale cream ball, its dark plates islands on top and underneath), an udder and four
// teats under it; the ant guy's red cap and backpack its red collar with a brass cow bell under its neck and a red tag on its right antenna
// (a cow's ear tag). Its bones: the thorax (0, the root), the head (1) and on it the antennae (scape and flagellum each: 2-3 left, 4-5 right)
// and the mandibles (6, 7); the gaster (8, on its petiole); six legs, femur and tibia each (9-20: front left, front right, middle left, middle
// right, hind left, hind right); the bell (21, on the collar). Its bodies: Plain (0) and Milked (1: the milking cluster's four cups on its
// teats, the claw under them -- the long tubes up to the milk line are the parlour's, FarmProps.Parlour). Its animations: Stand (0: breathing,
// the antennae swaying, the head bobbing, a leg shifted now and then), Walk (1: the tripod gait -- three legs down while the other three swing),
// Chew (at the feed trough: the head down, the mandibles working) and Ring (on Action: the bell swung, the head turned, the antennae
// twitching).
// (A finish's colour runs up its ramp by light x 9 steps: (colour % 16) + light x 9 kept within 15, or its brightest faces wrap into the next
// ramp's darkest.)
internal static partial class FarmAnimals
{
    public static (int Entity, string Log) InstallAnt(string gameDirectory) => DairyAnt.Install(gameDirectory);
}

// (the ant's own: kept out of FarmAnimals, whose other half -- the hens -- is another file's)
internal static class DairyAnt
{
    public const int AntPlain = 0, AntMilked = 1, AntResting = 2;
    public const int AntStand = 0, AntWalk = 1, AntChew = 700, AntRing = 701;
    // (bones)
    private const int Thorax = 0, Head = 1, LScape = 2, LFlag = 3, RScape = 4, RFlag = 5, LMandible = 6, RMandible = 7, Gaster = 8, Bell = 21, AntBones = 22;
    private static int Femur(int leg) => 9 + 2 * leg;
    private static int Tibia(int leg) => 10 + 2 * leg;
    // (a leg's side: -1 left (-x), +1 right; legs 0, 1 the front pair, 2, 3 the middle, 4, 5 the hind)
    private static float SideOf(int leg) => leg % 2 == 0 ? -1 : 1;
    private static readonly int[] AntParents = { -1, 0, 1, 2, 1, 4, 1, 1, 0, 0, 9, 0, 11, 0, 13, 0, 15, 0, 17, 0, 19, 0 };
    // modelled big, then made this much smaller: 700 at its back
    private const float AntScale = 0.9f;
    // A box never turns with its actor, and an ant is twice as long as it is wide: a generic of its own for each of the eight ways a plain or
    // a lying one can face, the same body with its box laid along it -- its head's end 960 out, its honeypot's 760; at a slant a square
    // set forward of its middle. (Square and walked through until 2026-12-31, when the user asked for every animal to stop Twinsen: he was
    // to his waist in a head or a honeypot before the square did.) The one that walks round has a square all its ways round, a milked one
    // the old square: nobody gets among the stalls. Its heights: standing, lying with its legs folded under it.
    public const int AntWalker = 3, FacingFirst = 16;
    public static int Facing(int generic, int beta) => generic is AntPlain or AntResting ? FacingFirst + (generic == AntResting ? 8 : 0) + (((beta + 256) >> 9) & 7) : generic;
    private static readonly short[] AntBox = { -480, 0, -480, 480, 780, 480 }, WalkerBox = { -640, 0, -640, 640, 780, 640 };
    private static short[] FacingBox(bool lying, int eighth)
    {
        short high = (short)(lying ? 620 : 780), side = (short)(lying ? 400 : 480);
        int fx = eighth is 1 or 2 or 3 ? 1 : eighth is 5 or 6 or 7 ? -1 : 0, fz = eighth is 7 or 0 or 1 ? 1 : eighth is 3 or 4 or 5 ? -1 : 0;
        int fore = fx != 0 && fz != 0 ? 860 : 960, aft = fx != 0 && fz != 0 ? 540 : 760;
        (short, short) Along(int f) => f > 0 ? ((short)-aft, (short)fore) : f < 0 ? ((short)-fore, (short)aft) : ((short)-side, side);
        var ((x0, x1), (z0, z1)) = (Along(fx), Along(fz));
        return new short[] { x0, 0, z0, x1, high, z1 };
    }
    // how far a resting ant's body is let down onto its folded legs (as built: before AntScale)
    private const float RestDrop = 150;
    // (an animated body's header: the errands' and the salesman's donor)
    private const int AntHeaderDonor = 30;

    // Where the milking cluster's claw's milk tube leaves it under a milked ant (body coordinates, as built: the parlour's long milk tube runs
    // on from it)
    public static Vector3 ClawLocal => new Vector3(0, ClawY, ClawZ - 62) * AntScale;
    private const float ClawY = 52, ClawZ = -605;

    // Its bell's clank (SAMPLES.HQR, made by InstallAnt): the parlour's ants ring it on Action
    public static int AntBellSample { get; private set; } = -1;

    // ---- the body (2026-12-08, the farm in three floors: remodelled for the user's "very flat" -- lit strongly (light 0.9-1.0 from a low
    // step of each ramp, so a face turned to the light and one turned away differ by eight steps or so), the legs jointed tubes -- a coxa's
    // knob, the femur, the knee's knob, the tibia, the tarsus's two segments to the claw -- where they were single tapered tubes)
    private static readonly Finish Chitin = new(1 * 16 + 2, 1f), LegChitin = new(1 * 16 + 1, 1f), Joint = new(1 * 16 + 3, 0.95f), Face = new(1 * 16 + 3, 1f),
        Eye = new(3 * 16 + 0, 0.6f), Membrane = new(2 * 16 + 4, 1f), Plate = new(1 * 16 + 1, 1f), Teat = new(5 * 16 + 4, 1f), Collar = new(4 * 16 + 3, 1f),
        Brass = new(6 * 16 + 3, 1f), Steel = new(3 * 16 + 4, 1f), Rubber = new(3 * 16 + 1, 0.8f);
    private const int Glint = 15 * 16 + 12;
    // the head (and its eyes, mandibles and antennae) and the bell, each a size up from its first measure about where it hangs on
    private const float HeadSize = 1.15f, BellSize = 1.5f;

    public static Body BuildAnt(byte[] header, bool milked) => BuildAnt(header, milked ? AntMilked : AntPlain);

    public static Body BuildAnt(byte[] header, int which)
    {
        var milked = which == AntMilked;
        var resting = which == AntResting;
        var m = new CarMesh(milked ? "a dairy ant being milked" : resting ? "a dairy ant lying down" : "a dairy ant", AntParents) { Limit = 1100 };
        var X = Vector3.UnitX; var Y = Vector3.UnitY; var Z = Vector3.UnitZ;

        // ---- the thorax (bone 0): a hump behind the neck, a waist, the propodeum's slope down to the petiole -- rings along z, shared; the
        // waist's band a step darker (where the pronotum meets the mesonotum)
        var thorax = new (float Z, float Y, float W, float H)[]
        {
            (-110, 445, 50, 45), (-70, 460, 115, 105), (20, 478, 158, 132), (110, 462, 140, 102), (200, 470, 178, 128), (300, 485, 182, 132), (380, 485, 138, 105), (430, 485, 72, 62),
        };
        m.Light = Chitin.Light;
        var rings = thorax.Select(t => m.Loop(Thorax, new Vector3(0, t.Y, t.Z), X * t.W, Y * t.H, 8, 0.5f)).ToArray();
        for (var k = 0; k + 1 < rings.Length; k++)
            m.Skin(rings[k], rings[k + 1], _ => k == 2 ? Chitin.Colour - 1 : Chitin.Colour, new Vector3(0, (thorax[k].Y + thorax[k + 1].Y) / 2, (thorax[k].Z + thorax[k + 1].Z) / 2));
        m.Cap(rings[0], m.P(Thorax, new Vector3(0, 445, -132)), Chitin.Colour, new Vector3(0, 450, -80));
        m.Cap(rings[^1], m.P(Thorax, new Vector3(0, 487, 450)), Chitin.Colour, new Vector3(0, 485, 400));
        // the petiole's node, up between the thorax and the gaster
        Ellipsoid(m, Thorax, new Vector3(0, 492, -160), X * 58, Y * 82, Z * 42, 6, 3, _ => Joint.Colour, Joint.Light);
        // the collar round the neck (red leather, its front edge folded in)
        m.Light = Collar.Light;
        var collar = new[] { (385f, 150f, 118f), (408f, 158f, 125f), (430f, 104f, 88f) }
            .Select(c => m.Loop(Thorax, new Vector3(0, 485, c.Item1), X * c.Item2, Y * c.Item3, 8, 0.5f)).ToArray();
        m.Skin(collar[0], collar[1], _ => Collar.Colour, new Vector3(0, 485, 400));
        m.Skin(collar[1], collar[2], _ => Collar.Colour - 1, new Vector3(0, 485, 380));

        // ---- the head (bone 1), on the neck: round, its face (the clypeus) paler, two big dark eyes with a glint, its mouth parts (made
        // to an ant's measure, then the head and all on it a size up about the neck: at the parlour's distance it reads as the ant's face)
        var neck = new Vector3(0, 490, 435);
        var headFrom = m.Count;
        m.Pivot(Head, m.P(Thorax, neck));
        var headC = new Vector3(0, 525, 590);
        var headR = new Vector3(180, 168, 150);
        Ellipsoid(m, Head, headC, X * headR.X, Y * headR.Y, Z * headR.Z, 10, 6, _ => Chitin.Colour, Chitin.Light);
        Ellipsoid(m, Head, new Vector3(0, 462, 716), X * 78, Y * 52, Z * 40, 8, 3, _ => Face.Colour, Face.Light);
        foreach (var s in new[] { -1f, 1f })
        {
            var d = Vector3.Normalize(new Vector3(s * 0.68f, 0.24f, 0.70f));
            var onHead = headC + d / MathF.Sqrt(d.X * d.X / (headR.X * headR.X) + d.Y * d.Y / (headR.Y * headR.Y) + d.Z * d.Z / (headR.Z * headR.Z));
            var n = Vector3.Normalize(new Vector3(d.X / (headR.X * headR.X), d.Y / (headR.Y * headR.Y), d.Z / (headR.Z * headR.Z)));
            var across = Vector3.Normalize(Vector3.Cross(Y, n));
            var up = Vector3.Cross(n, across);
            var eye = onHead - n * 8;
            Ellipsoid(m, Head, eye, across * 64, up * 74, n * 30, 8, 3, _ => Eye.Colour, Eye.Light);
            // (the glint: up and to the front on the eye, drawn as it is)
            var g = eye + n * 31 + up * 34 + across * (s > 0 ? -14 : 14);
            m.In(new[] { m.P(Head, g), m.P(Head, g + across * 18 + up * 4), m.P(Head, g + up * 18) }, Glint, g + n * 200, unlit: true);
        }
        // the mandibles (bones 6 and 7): curved pincers under the face, closing towards each other
        foreach (var (bone, s) in new[] { (LMandible, -1f), (RMandible, 1f) })
        {
            m.Pivot(bone, m.P(Head, new Vector3(s * 62, 448, 712)));
            Tube(m, bone, new[] { new Vector3(s * 62, 448, 706), new Vector3(s * 92, 438, 790), new Vector3(s * 36, 428, 862) },
                new[] { 30f, 22f, 10f }, 5, k => k == 1 ? Joint.Colour : LegChitin.Colour, Joint.Light, start: 0, end: 12);
        }
        // the antennae (bones 2-5): the scape up and out from the face to the elbow, the flagellum on forward to its club; a red tag on the right's
        foreach (var (scape, flag, s) in new[] { (LScape, LFlag, -1f), (RScape, RFlag, 1f) })
        {
            var socket = new Vector3(s * 72, 628, 700);
            var elbow = new Vector3(s * 168, 868, 660);
            m.Pivot(scape, m.P(Head, socket));
            Tube(m, scape, new[] { socket, new Vector3(s * 120, 752, 690), elbow }, new[] { 24f, 21f, 22f }, 5, _ => LegChitin.Colour, LegChitin.Light, start: -1, end: -1);
            m.Pivot(flag, m.P(scape, elbow));
            var tip = new Vector3(s * 282, 1004, 884);
            Tube(m, flag, new[] { elbow, new Vector3(s * 214, 936, 722), new Vector3(s * 254, 986, 802), tip }, new[] { 22f, 16f, 15f, 14f }, 5, k => k == 0 ? Joint.Colour : LegChitin.Colour, LegChitin.Light, start: 12, end: -1);
            var along = Vector3.Normalize(new Vector3(s * 0.22f, 0.1f, 1));
            var side = Vector3.Normalize(Vector3.Cross(along, Y));
            Ellipsoid(m, flag, tip + along * 52, side * 30, Vector3.Cross(side, along) * 30, along * 66, 5, 3, _ => Chitin.Colour, Chitin.Light);
            if (s > 0)
            {
                // (the tag: a red card hung from the scape, facing out)
                m.Light = Collar.Light;
                m.Plate(scape, Collar.Colour + 2, new Vector3(136, 744, 664), new Vector3(136, 744, 716), new Vector3(150, 650, 722), new Vector3(150, 650, 660));
            }
        }
        m.MoveFrom(headFrom, v => neck + (v - neck) * HeadSize);

        // ---- the gaster (bone 8) on its petiole: the swollen honeypot, pale membrane between its dark plates -- the plates islands on its top
        // and underneath, the membrane showing between them and along its sides
        m.Pivot(Gaster, m.P(Thorax, new Vector3(0, 470, -165)));
        var ts = new[] { 0f, 0.05f, 0.18f, 0.31f, 0.37f, 0.48f, 0.58f, 0.64f, 0.75f, 0.84f, 0.90f, 0.955f };
        bool PlateBand(float t0, float t1) => (t0 >= 0 && t1 <= 0.05f) || (t0 >= 0.31f && t1 <= 0.37f) || (t0 >= 0.58f && t1 <= 0.64f) || (t0 >= 0.84f && t1 <= 0.90f);
        Vector3 GasterAt(float t) => new(0, 505 - 50 * t, -165 - 705 * t);
        float GasterF(float t) => MathF.Max(0.22f, MathF.Pow(MathF.Sin(MathF.PI * t), 0.7f));
        const int GN = 10;
        m.Light = Membrane.Light;
        var gr = ts.Select(t => m.Loop(Gaster, GasterAt(t), X * 365 * GasterF(t), Y * 292 * GasterF(t), GN)).ToArray();
        for (var k = 0; k + 1 < gr.Length; k++)
        {
            var plate = PlateBand(ts[k], ts[k + 1]);
            // (panel j round from +x: 1-3 the top, 6-8 underneath)
            m.Skin(gr[k], gr[k + 1], j => plate && (j is >= 1 and <= 3 or >= 6 and <= 8) ? Plate.Colour : plate && k == 0 ? Plate.Colour : Membrane.Colour,
                (GasterAt(ts[k]) + GasterAt(ts[k + 1])) / 2);
        }
        m.Cap(gr[0], m.P(Gaster, GasterAt(0) + Z * 20), Plate.Colour, GasterAt(0.05f));
        m.Cap(gr[^1], m.P(Gaster, GasterAt(1)), Plate.Colour, GasterAt(0.9f));
        // the udder under its rear, and its four teats (or the cluster's cups on them; a resting ant's tucked under it)
        Ellipsoid(m, Gaster, new Vector3(0, 205, -600), X * 105, Y * 48, Z * 100, 8, 3, _ => Teat.Colour, Teat.Light);
        foreach (var tz in new[] { -555f, -648f })
            foreach (var tx in new[] { -54f, 54f })
            {
                if (resting) continue;
                if (!milked)
                {
                    m.Light = Teat.Light;
                    var tr = new[] { (180f, 24f), (140f, 20f), (112f, 14f) }.Select(r => m.Loop(Gaster, new Vector3(tx, r.Item1, tz), X * r.Item2, Z * r.Item2, 5)).ToArray();
                    m.Skin(tr[0], tr[1], _ => Teat.Colour, new Vector3(tx, 160, tz));
                    m.Skin(tr[1], tr[2], _ => Teat.Colour, new Vector3(tx, 126, tz));
                    m.Cap(tr[2], m.P(Gaster, new Vector3(tx, 100, tz)), Teat.Colour + 1, new Vector3(tx, 120, tz));
                }
                else
                {
                    // a teat cup: its rubber liner's mouth, the steel shell down to its rounded foot
                    m.Light = Steel.Light;
                    var cr = new[] { (184f, 24f), (176f, 32f), (66f, 30f), (50f, 21f) }.Select(r => m.Loop(Gaster, new Vector3(tx, r.Item1, tz), X * r.Item2, Z * r.Item2, 6)).ToArray();
                    m.Skin(cr[0], cr[1], _ => Rubber.Colour, new Vector3(tx, 150, tz));
                    m.Skin(cr[1], cr[2], _ => Steel.Colour, new Vector3(tx, 120, tz));
                    m.Skin(cr[2], cr[3], _ => Steel.Colour, new Vector3(tx, 80, tz));
                    m.Cap(cr[3], m.P(Gaster, new Vector3(tx, 40, tz)), Steel.Colour, new Vector3(tx, 70, tz));
                }
            }
        if (milked)
        {
            // the claw: the cluster's bowl between the cups, its clear top, its milk tube's stub out behind
            Ellipsoid(m, Gaster, new Vector3(0, ClawY, ClawZ), X * 44, Y * 30, Z * 40, 8, 3, k => k == 2 ? Steel.Colour + 1 : Steel.Colour, Steel.Light);
            Tube(m, Gaster, new[] { new Vector3(0, ClawY, ClawZ - 30), new Vector3(0, ClawY, ClawZ - 62) }, new[] { 12f, 12f }, 4, _ => Rubber.Colour, Rubber.Light, start: -1, end: -1);
        }

        // ---- the bell (bone 21) hung from the collar's underside: a cow bell, flared, brass, its clapper in its mouth (made to a cow
        // bell's measure, then a size up about where it hangs: big enough to see swing)
        var hang = new Vector3(0, 364, 406);
        var bellFrom = m.Count;
        m.Pivot(Bell, m.P(Thorax, hang));
        Tube(m, Bell, new[] { new Vector3(0, 366, 406), new Vector3(0, 340, 406) }, new[] { 9f, 9f }, 4, _ => Collar.Colour, Collar.Light, start: -1, end: -1);
        m.Light = Brass.Light;
        var bell = new[] { (342f, 30f, 22f), (330f, 37f, 27f), (282f, 46f, 33f), (248f, 57f, 41f), (238f, 52f, 37f) }
            .Select(b => m.Loop(Bell, new Vector3(0, b.Item1, 406), X * b.Item2, Z * b.Item3, 6, 0.5f)).ToArray();
        for (var k = 0; k + 1 < bell.Length; k++) m.Skin(bell[k], bell[k + 1], _ => Brass.Colour, new Vector3(0, 290, 406));
        m.Cap(bell[0], m.P(Bell, new Vector3(0, 350, 406)), Brass.Colour, new Vector3(0, 300, 406));
        m.Cap(bell[^1], m.P(Bell, new Vector3(0, 262, 406)), Brass.Colour - 3, new Vector3(0, 320, 406));
        Ellipsoid(m, Bell, new Vector3(0, 244, 406), X * 13, Y * 13, Z * 13, 4, 2, _ => Brass.Colour - 2, Brass.Light);
        m.MoveFrom(bellFrom, v => hang + (v - hang) * BellSize);

        // (lying down: all but the legs let down onto them)
        if (resting) m.MoveFrom(0, v => v - Y * RestDrop);

        // ---- the legs (bones 9-20), jointed: the coxa's knob under the thorax and the femur out and up to the knee; the knee's knob and the
        // tibia down to the ankle; the tarsus's two segments along the ground to the claw (a joint's swelling between them)
        for (var leg = 0; leg < 6; leg++)
        {
            var s = SideOf(leg);
            var (c, k, a, f) = LegJoints(leg, resting);
            m.Pivot(Femur(leg), m.P(Thorax, c));
            Tube(m, Femur(leg), new[] { c, Vector3.Lerp(c, k, 0.2f), Vector3.Lerp(c, k, 0.58f) + Y * 24, k }, new[] { 50f, 34f, 45f, 32f }, 6,
                i => i == 0 ? Joint.Colour : LegChitin.Colour, LegChitin.Light, start: 26, end: -1);
            m.Pivot(Tibia(leg), m.P(Femur(leg), k));
            Tube(m, Tibia(leg), new[] { k, Vector3.Lerp(k, a, 0.14f), Vector3.Lerp(k, a, 0.55f) + X * s * 16, a }, new[] { 38f, 26f, 25f, 18f }, 6,
                i => i == 0 ? Joint.Colour : LegChitin.Colour, LegChitin.Light, start: 30, end: 6);
            Tube(m, Tibia(leg), new[] { a, Vector3.Lerp(a, f, 0.45f), f }, new[] { 15f, 13f, 8f }, 4, i => i == 0 ? LegChitin.Colour : LegChitin.Colour - 1, LegChitin.Light, start: -1, end: 16);
        }

        m.ScaleAll(AntScale);
        try { return m.ToBody(header); }
        catch (InvalidDataException e) { throw new InvalidDataException($"{e.Message} ({m.Count} points)"); }
    }

    // A leg's joints (as built): the coxa on the thorax, the knee, the ankle, the claw's tip on the ground. Standing: the knee high out to the
    // side, the tibia down to the ground, the tarsus along it (the front pair reaching forward, the hind back). Lying down: the body let down
    // RestDrop onto them, each knee folded up beside the thorax, the tarsi along the ground forward, out and back.
    private static (Vector3 Coxa, Vector3 Knee, Vector3 Ankle, Vector3 Foot) LegJoints(int leg, bool resting)
    {
        var s = SideOf(leg);
        var p = leg / 2;
        var coxaZ = new[] { 300f, 150f, 10f }[p];
        if (!resting)
            return (new Vector3(s * 85, 372, coxaZ), new Vector3(s * 335, 600, new[] { 450f, 170f, -150f }[p]),
                    new Vector3(s * 505, 88, new[] { 580f, 180f, -320f }[p]), new Vector3(s * 625, 8, new[] { 690f, 195f, -440f }[p]));
        return (new Vector3(s * 85, 372 - RestDrop, coxaZ), new Vector3(s * 280, 405, new[] { 430f, 165f, -125f }[p]),
                new Vector3(s * 360, 62, new[] { 560f, 205f, -265f }[p]), new Vector3(s * new[] { 410f, 480f, 420f }[p], 8, new[] { 730f, 240f, -445f }[p]));
    }

    // An ellipsoid of rings round `pole` (its half axes a, pole, b), its points shared: smooth. colour(k): the band between ring k and k + 1
    // (0 the bottom cap's)
    internal static void Ellipsoid(CarMesh m, int bone, Vector3 c, Vector3 a, Vector3 pole, Vector3 b, int n, int rings, Func<int, int> colour, float light)
    {
        m.Light = light;
        var bottom = m.P(bone, c - pole);
        var top = m.P(bone, c + pole);
        var r = Enumerable.Range(1, rings - 1).Select(k =>
        {
            var t = -MathF.PI / 2 + MathF.PI * k / rings;
            return m.Loop(bone, c + pole * MathF.Sin(t), a * MathF.Cos(t), b * MathF.Cos(t), n, 0.5f);
        }).ToArray();
        m.Cap(r[0], bottom, colour(0), c);
        for (var k = 0; k + 1 < r.Length; k++) m.Skin(r[k], r[k + 1], _ => colour(k + 1), c);
        m.Cap(r[^1], top, colour(rings - 1), c);
    }

    // A round tube along a path (its rings shared, turned along it without twisting), each station its radius; its ends closed to a point
    // that far out (0 flat, -1 left open). colour(k): the stretch from station k
    internal static void Tube(CarMesh m, int bone, Vector3[] path, float[] radii, int n, Func<int, int> colour, float light, float start, float end)
    {
        m.Light = light;
        var rings = new int[path.Length][];
        var tangents = new Vector3[path.Length];
        Vector3 u = default;
        for (var i = 0; i < path.Length; i++)
        {
            var t = Vector3.Normalize(path[Math.Min(i + 1, path.Length - 1)] - path[Math.Max(i - 1, 0)]);
            tangents[i] = t;
            u = i == 0 ? Vector3.Normalize(Vector3.Cross(t, MathF.Abs(t.Y) > 0.9f ? Vector3.UnitX : Vector3.UnitY)) : Vector3.Normalize(u - t * Vector3.Dot(u, t));
            var v = Vector3.Cross(t, u);
            rings[i] = m.Loop(bone, path[i], u * radii[i], v * radii[i], n);
        }
        for (var i = 0; i + 1 < path.Length; i++) m.Skin(rings[i], rings[i + 1], _ => colour(i), (path[i] + path[i + 1]) / 2);
        if (start >= 0) m.Cap(rings[0], m.P(bone, path[0] - tangents[0] * start), colour(0), path[0] + tangents[0] * radii[0]);
        if (end >= 0) m.Cap(rings[^1], m.P(bone, path[^1] + tangents[^1] * end), colour(path.Length - 2), path[^1] - tangents[^1] * radii[^1]);
    }

    // a small box on a bone, each face its own corners (lit flat: its edges show)
    private static void HardOn(CarMesh m, int bone, Vector3 c, Vector3 size, Finish f)
    {
        m.Light = f.Light;
        var h = size / 2;
        foreach (var (n, a, b) in new[] { (Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ), (Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ), (-Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ),
                                          (Vector3.UnitZ, Vector3.UnitX, Vector3.UnitY), (-Vector3.UnitZ, Vector3.UnitX, Vector3.UnitY) })
        {
            var centre = c + n * Vector3.Dot(h, Vector3.Abs(n));
            var ea = a * Vector3.Dot(h, a); var eb = b * Vector3.Dot(h, b);
            var hs = new[] { centre - ea - eb, centre + ea - eb, centre + ea + eb, centre - ea + eb }.Select(p => m.P(bone, p)).ToArray();
            m.In(hs, f.Colour, centre + n * 1000);
        }
    }

    // ---- the animations
    private static CharacterAnim.Key Pose(int ms, Dictionary<int, Vector3> turns, float stepZ = 0)
    {
        var k = new CharacterAnim.Key { Milliseconds = ms, Step = new Vector3(0, 0, stepZ), Bones = Enumerable.Range(0, AntBones).Select(_ => (0, Vector3.Zero)).ToList() };
        foreach (var (b, v) in turns) k.Bones[b] = (0, v);
        return k;
    }
    private static void Add(Dictionary<int, Vector3> d, int bone, float x, float y, float z) => d[bone] = (d.TryGetValue(bone, out var v) ? v : Vector3.Zero) + new Vector3(x, y, z);
    // (a leg swung forward -- towards its head -- and lifted, degrees; and its knee opened)
    private static void LegTo(Dictionary<int, Vector3> d, int leg, float forward, float lift, float knee = 0)
    {
        var s = SideOf(leg);
        Add(d, Femur(leg), 0, -s * forward, s * lift);
        if (knee != 0) Add(d, Tibia(leg), 0, 0, s * knee);
    }

    public static List<CharacterAnim> AntAnims()
    {
        var list = new List<CharacterAnim>();
        // standing: ten beats of 400 ms -- the gaster breathing, the head bobbing and looking about, the antennae swaying each to its own beat, the
        // mandibles working a little, the bell swinging with it; the middle right leg shifted, later the hind left
        var stand = new CharacterAnim { Generic = AntStand, Name = "stand", LoopFrame = 0 };
        for (var k = 0; k < 10; k++)
        {
            var f = k * MathF.Tau / 10;
            var d = new Dictionary<int, Vector3>();
            Add(d, Gaster, 2.2f * MathF.Sin(f), 1.2f * MathF.Sin(f + 1), 0.8f * MathF.Sin(2 * f));
            Add(d, Head, 3 * MathF.Sin(2 * f), 7 * MathF.Sin(f), 0);
            Add(d, LScape, 4 * MathF.Sin(3 * f), -7 * MathF.Sin(2 * f + 0.3f), 0);
            Add(d, RScape, 4 * MathF.Sin(3 * f + 1), 7 * MathF.Sin(2 * f + 1.8f), 0);
            Add(d, LFlag, 9 * MathF.Sin(3 * f + 2), 0, 0);
            Add(d, RFlag, 9 * MathF.Sin(3 * f + 0.5f), 0, 0);
            Add(d, LMandible, 0, -3 * MathF.Max(0, MathF.Sin(4 * f)), 0);
            Add(d, RMandible, 0, 3 * MathF.Max(0, MathF.Sin(4 * f)), 0);
            Add(d, Bell, 3 * MathF.Sin(2 * f + 0.6f), 0, 2.5f * MathF.Sin(f + 0.4f));
            if (k == 6) LegTo(d, 3, 4, 14);
            if (k == 7) LegTo(d, 3, -5, 0);
            if (k == 2) LegTo(d, 4, -4, 10);
            stand.Keys.Add(Pose(400, d));
        }
        list.Add(stand);

        // walking: the tripod gait -- the front and hind legs of one side with the middle of the other swing forward through the air while the
        // other three push back on the ground; four beats, the body moving on through each
        var walk = new CharacterAnim { Generic = AntWalk, Name = "walk", LoopFrame = 0 };
        int[] a = { 0, 3, 4 }, b = { 1, 2, 5 };
        const float Swing = 13, Lift = 16, Step = 112;
        (float Fwd, float Lift)[] aBeats = { (-Swing, 0), (0, Lift), (Swing, 0), (0, 0) };
        for (var k = 0; k < 4; k++)
        {
            var d = new Dictionary<int, Vector3>();
            foreach (var leg in a) LegTo(d, leg, aBeats[k].Fwd, aBeats[k].Lift, aBeats[k].Lift * 0.6f);
            var bk = aBeats[(k + 2) % 4];
            foreach (var leg in b) LegTo(d, leg, bk.Fwd, bk.Lift, bk.Lift * 0.6f);
            Add(d, Head, k % 2 == 0 ? 2 : -1, k < 2 ? 3 : -3, 0);
            Add(d, Gaster, k % 2 == 0 ? -1.5f : 1.5f, k < 2 ? -3 : 3, 0);
            Add(d, LScape, 12, -4, 0); Add(d, RScape, 12, 4, 0);
            Add(d, LFlag, k % 2 == 0 ? 6 : -4, 0, 0); Add(d, RFlag, k % 2 == 0 ? -4 : 6, 0, 0);
            Add(d, Bell, k % 2 == 0 ? 8 : -6, 0, k < 2 ? 4 : -4);
            walk.Keys.Add(Pose(220, d, Step));
        }
        list.Add(walk);

        // chewing at the trough: the head down into it, the mandibles opening and closing, the antennae down at the feed, feeling it
        var chew = new CharacterAnim { Generic = AntChew, Name = "chew", LoopFrame = 0 };
        for (var k = 0; k < 8; k++)
        {
            var d = new Dictionary<int, Vector3>();
            var open = k % 2 == 0 ? 14f : -2f;
            Add(d, Head, 17 + (k % 2 == 0 ? 2 : -1), k < 4 ? 3 : -3, 0);
            Add(d, LMandible, 0, -open, 0); Add(d, RMandible, 0, open, 0);
            Add(d, LScape, 24, -6 + 3 * MathF.Sin(k), 0); Add(d, RScape, 24, 6 - 3 * MathF.Cos(k), 0);
            Add(d, LFlag, 20 + 8 * MathF.Sin(k * 1.7f), 0, 0); Add(d, RFlag, 20 + 8 * MathF.Cos(k * 1.3f), 0, 0);
            Add(d, Gaster, 1.5f * MathF.Sin(k * MathF.Tau / 8), 0, 0);
            Add(d, Bell, -6 + (k % 2 == 0 ? 3 : -3), 0, 0);
            chew.Keys.Add(Pose(k == 0 ? 300 : 190, d));
        }
        list.Add(chew);

        // its bell rung (Action): the head turned up to Twinsen, the bell swinging and dying away, the antennae twitching, a front foot
        // stamped; then still again (held: the script puts it back to what it was doing)
        var ring = new CharacterAnim { Generic = AntRing, Name = "ring" };
        ring.Keys.Add(Pose(1, new()));
        var swings = new[] { 26f, -24f, 19f, -14f, 9f, -5f, 2f };
        for (var k = 0; k < swings.Length; k++)
        {
            var d = new Dictionary<int, Vector3>();
            var turn = k < 5 ? 1f : (7 - k) / 3f;
            Add(d, Head, -9 * turn, 24 * turn, 4 * turn);
            Add(d, Bell, swings[k], 0, swings[k] * 0.35f);
            var twitch = k % 2 == 0 ? 1f : -1f;
            Add(d, LScape, -14 * turn, -10 * twitch * turn, 0); Add(d, RScape, -14 * turn, 10 * twitch * turn, 0);
            Add(d, LFlag, -16 * turn + 10 * twitch, 0, 0); Add(d, RFlag, -16 * turn - 10 * twitch, 0, 0);
            Add(d, Gaster, -2 * turn, 3 * twitch * turn, 0);
            if (k == 1) LegTo(d, 1, 6, 18);
            if (k == 2) LegTo(d, 1, 3, 0);
            ring.Keys.Add(Pose(k == 0 ? 140 : 130 + 15 * k, d));
        }
        ring.Keys.Add(Pose(350, new()));
        ring.LoopFrame = ring.Keys.Count - 1;
        list.Add(ring);
        return list;
    }

    // ---- the bell's sound: a cow bell's clank, struck three times as it swings -- a hammered tin bell's inharmonic partials over a knock,
    // dying away fast (8-bit mono WAV at 22,050 Hz, as the game's own; at SAMPLES.HQR's end -- where one is already, that one)
    private static byte[] BellClank()
    {
        const int Rate = 22050;
        var n = Rate * 95 / 100;
        var s = new double[n];
        var rnd = new Random(11);
        void Strike(double at, double level)
        {
            var i0 = (int)(at * Rate);
            for (var i = i0; i < n; i++)
            {
                var t = (i - i0) / (double)Rate;
                var v = Math.Sin(2 * Math.PI * 562 * t) * Math.Exp(-t / 0.20) + 0.75 * Math.Sin(2 * Math.PI * 838 * t) * Math.Exp(-t / 0.13)
                        + 0.4 * Math.Sin(2 * Math.PI * 1283 * t) * Math.Exp(-t / 0.07) + 0.25 * Math.Sin(2 * Math.PI * 1915 * t) * Math.Exp(-t / 0.04)
                        + 0.5 * (rnd.NextDouble() * 2 - 1) * Math.Exp(-t / 0.006);
                s[i] += level * v * Math.Min(1, t / 0.0015);
            }
        }
        Strike(0, 0.55);
        Strike(0.22, 0.38);
        Strike(0.50, 0.16);
        var pcm = s.Select(v => (byte)Math.Round(128 + Math.Clamp(v, -1, 1) * 127)).ToArray();
        var wav = new MemoryStream();
        var w = new BinaryWriter(wav);
        w.Write("RIFF"u8); w.Write(36 + n); w.Write("WAVE"u8);
        w.Write("fmt "u8); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(Rate); w.Write(Rate); w.Write((short)1); w.Write((short)8);
        w.Write("data"u8); w.Write(n); w.Write(pcm);
        return wav.ToArray();
    }
    private static int PutSample(string gameDirectory, byte[] bytes)
    {
        var path = Path.Combine(gameDirectory, "SAMPLES.HQR");
        if (!File.Exists(path)) return -1;
        var count = HqrArchive.CountEntries(path);
        var samples = HqrArchive.Open(path);
        for (var k = Math.Max(0, count - 128); k < count; k++)
            if (samples.IsValid(k) && samples.Read(k).AsSpan().SequenceEqual(bytes)) return k;
        HqrWriter.AppendToFile(path, bytes);
        return count;
    }

    // ---- into the game folder: the two bodies, the four animations and the entity -- or the one this build made already, known by its plain
    // body's bytes -- and the bell's sample. Its number (-1: not made) and a line for the build's log.
    public static (int Entity, string Log) Install(string gameDirectory)
    {
        var bodyPath = Path.Combine(gameDirectory, "BODY.HQR");
        var animPath = Path.Combine(gameDirectory, "ANIM.HQR");
        var ressPath = Path.Combine(gameDirectory, "RESS.HQR");
        if (!File.Exists(bodyPath) || !File.Exists(animPath) || !File.Exists(ressPath)) return (-1, "the farm's dairy ants: no BODY.HQR, ANIM.HQR or RESS.HQR -- not made");
        AntBellSample = PutSample(gameDirectory, BellClank());
        var header = Body.Read(HqrArchive.Open(bodyPath).Read(AntHeaderDonor), 2).Header;
        var plain = BuildAnt(header, false).Write();
        var milked = BuildAnt(header, true).Write();
        var lying = BuildAnt(header, AntResting).Write();
        var table = HqrArchive.Open(ressPath).Read(44);
        var bodies = HqrArchive.Open(bodyPath);
        var bodyCount = HqrArchive.CountEntries(bodyPath);
        foreach (var e in Lba2EntityTable.Parse(table).Entities)
            if (e.Bodies.FirstOrDefault(b => b.Generic == AntPlain) is { } first && first.Body < bodyCount && bodies.Read(first.Body).AsSpan().SequenceEqual(plain)
                && e.Anims.Any(x => x.Generic == AntRing) && e.Bodies.Any(b => b.Generic == FacingFirst))
                return (e.Id, $"the farm's dairy ants: entity {e.Id} (this build's already); the bell SAMPLES.HQR {AntBellSample}");
        (table, var entity) = WithNewEntity(table);
        var file = File.ReadAllBytes(bodyPath);
        file = HqrWriter.AppendEntry(file, HqrWriter.StoredEntry(plain));
        file = HqrWriter.AppendEntry(file, HqrWriter.StoredEntry(milked));
        file = HqrWriter.AppendEntry(file, HqrWriter.StoredEntry(lying));
        File.WriteAllBytes(bodyPath, file);
        table = Citadel.CitadelProps.WithBodyBox(table, entity, AntPlain, bodyCount, AntBox);
        table = Citadel.CitadelProps.WithBodyBox(table, entity, AntMilked, bodyCount + 1, AntBox);
        table = Citadel.CitadelProps.WithBodyBox(table, entity, AntResting, bodyCount + 2, FacingBox(true, 0));
        table = Citadel.CitadelProps.WithBodyBox(table, entity, AntWalker, bodyCount, WalkerBox);
        for (var k = 0; k < 8; k++)
        {
            table = Citadel.CitadelProps.WithBodyBox(table, entity, FacingFirst + k, bodyCount, FacingBox(false, k));
            table = Citadel.CitadelProps.WithBodyBox(table, entity, FacingFirst + 8 + k, bodyCount + 2, FacingBox(true, k));
        }
        var anims = AntAnims();
        var animIndex = HqrArchive.CountEntries(animPath);
        var animFile = File.ReadAllBytes(animPath);
        for (var k = 0; k < anims.Count; k++)
        {
            animFile = HqrWriter.AppendEntry(animFile, HqrWriter.StoredEntry(anims[k].Write(AntBones)));
            table = RaceTrackJumpAnim.WithAnim(table, entity, anims[k].Generic, animIndex + k);
        }
        File.WriteAllBytes(animPath, animFile);
        HqrWriter.ReplaceInFile(ressPath, 44, table);
        NameAntBody(gameDirectory, bodyCount, "Dairy ant (the Francos' farm: a livestock ant, its honeypot gaster, red collar and cow bell)");
        NameAntBody(gameDirectory, bodyCount + 1, "Dairy ant being milked (the Francos' farm: the milking cluster on its teats)");
        NameAntBody(gameDirectory, bodyCount + 2, "Dairy ant lying down (the Francos' farm: resting in its cubicle, its legs folded under it)");
        return (entity, $"the farm's dairy ants: entity {entity} (BODY.HQR {bodyCount}-{bodyCount + 2}: {Body.Read(plain, 2).Vertices.Count}, {Body.Read(milked, 2).Vertices.Count} and " +
                        $"{Body.Read(lying, 2).Vertices.Count} points, {Body.Read(plain, 2).Faces.Count}, {Body.Read(milked, 2).Faces.Count} and {Body.Read(lying, 2).Faces.Count} polygons; " +
                        $"ANIM.HQR {animIndex}-{animIndex + anims.Count - 1}: {string.Join(", ", anims.Select(x => $"{x.Name} {x.Generic}"))}); the bell SAMPLES.HQR {AntBellSample}");
    }

    private static void NameAntBody(string gameDirectory, int body, string name) =>
        File.WriteAllText(Path.Combine(gameDirectory, HqdWriter.SidecarName("BODY.HQR")),
            HqdWriter.Describe(gameDirectory, "BODY.HQR", LBAAssembler.Scenes.SceneGame.Lba2, body, name), System.Text.Encoding.Latin1);

    // The entity table with a new entity at its end, no records yet (as the salesman's: HairDryerSalesman.WithEntityEmpty)
    private static (byte[] Table, int Entity) WithNewEntity(byte[] table)
    {
        var count = BinaryPrimitives.ReadInt32LittleEndian(table) / 4 - 1;
        var offsets = Enumerable.Range(0, count + 1).Select(i => BinaryPrimitives.ReadInt32LittleEndian(table.AsSpan(i * 4))).ToArray();
        var data = table.AsSpan(offsets[0], offsets[count] - offsets[0]).ToArray();
        var result = new byte[(count + 2) * 4 + data.Length + 1];
        for (var i = 0; i <= count; i++) BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(i * 4), offsets[i] + 4);
        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan((count + 1) * 4), offsets[count] + 4 + 1);
        data.CopyTo(result.AsSpan((count + 2) * 4));
        result[^1] = 255;
        return (result, count);
    }
}

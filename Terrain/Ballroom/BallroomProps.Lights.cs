using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Ballroom;

// The ballroom's lights (60-79):
//   - the crystal chandeliers over the dance floor (BallroomRoom.Chandeliers, one body hung three times): a cut-glass bowl at the foot with
//     its pendant drop, a gilt stem turned in knops with a crystal ball, a lower tier of eight scrolled arms and an upper tier of five,
//     each arm ending in a glass drip pan with a candle burning in it and a crystal drop hanging from it; festoons of crystal beads
//     from pan to pan and strands from the corona down to each, the corona hung with drops, and the gilt chain up into the dark over the
//     room, darkening as it goes where the walls' tops are behind it (ChandelierWest: the west one's, seen over the west wall's top lower
//     down). Its origin the pendant drop's tip (ChandelierHeight); its box round it up there, out of everyone's reach, so it is drawn over
//     whoever dances under it;
//   - a candelabrum (for the tables): a gilt foot and stem, three arms, three candles (Candelabrum, built into the tables' bodies).
internal static partial class BallroomProps
{
    public const int Chandelier = 60, ChandelierWest = 61;

    // (the lower and upper tiers: how many arms, how far out each candle stands, how high its drip pan is over the origin)
    private const int LowerArms = 8, UpperArms = 5;
    private const float LowerReach = 540, LowerPan = 620, UpperReach = 300, UpperPan = 960, ChandelierScale = 1.2f;
    // (where each one's chain, as drawn before the scale, goes up past the walls' tops on the screen and so darkens into the black: the
    // middle and east ones' over the north wall's top, the west one's over the west wall's)
    private const float ChainDark = 7400, ChainDarkWest = 5000;

    private static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> LightsBodies => new (int, string, Func<byte[], Body>)[]
    {
        (Chandelier, "a crystal chandelier of the ballroom's", h => BuildChandelier(h, ChainDark)),
        (ChandelierWest, "the ballroom's west crystal chandelier", h => BuildChandelier(h, ChainDarkWest)),
    };

    // (a chandelier's box: round its arms and up its stem, from its foot -- the actor hangs at ChandelierHeight, far over anyone's head)
    private static short[]? LightsBox(int generic) => generic switch
    {
        Chandelier or ChandelierWest => new short[] { -700, 0, -700, 700, 1700, 700 },
        _ => null,
    };

    // The chandeliers placed over the dance floor, their drops' tips at ChandelierHeight
    internal static IEnumerable<BallroomRoom.Placement> LightPlacements() => BallroomRoom.Chandeliers.Select((c, k) =>
        new BallroomRoom.Placement(BallroomRoom.Kind.Prop, k == 0 ? ChandelierWest : Chandelier, c.X, BallroomRoom.ChandelierHeight, c.Z));

    private static Body BuildChandelier(byte[] header, float chainDark)
    {
        var m = Mesh("a crystal chandelier of the ballroom's");
        // the pendant drop and the cut-glass bowl over it, a gilt rim round its top
        Drop(m, new Vector3(0, 170, 0), 170, 34, 1);
        HotelKit.Lathe(m, Y * 150, Y, X, Z, new[] { (0f, 0f), (150f, 70f), (206f, 150f), (206f, 150f), (188f, 186f), (0f, 196f) }, 8,
            k => k == 0 ? Crystal : k == 3 ? Gilt : CrystalPale, 0.5f);

        // the stem: turned in knops from the bowl up to the corona, the lower arms' plate, the crystal ball, the upper arms' plate
        HotelKit.Lathe(m, Y * 330, Y, X, Z, new[]
        {
            (120f, 0f), (56f, 30f), (38f, 90f), (66f, 140f), (36f, 190f), (34f, 250f), (110f, 270f), (124f, 300f), (36f, 320f), (30f, 380f),
            (30f, 500f), (84f, 530f), (92f, 560f), (30f, 580f), (24f, 780f), (54f, 840f), (20f, 980f),
        }, 5, k => k is 6 or 7 or 11 or 12 ? GiltPale : Gilt);
        HotelKit.Orb(m, Y * 770, 72, Crystal, 8, 4);
        m.Out(new[] { m.P(0, new Vector3(30, 790, 60)), m.P(0, new Vector3(64, 760, 30)), m.P(0, new Vector3(40, 740, 66)) }, Sparkle, Y * 770, unlit: true);

        // the lower tier: arms scrolled out and down from the plate and up to the glass drip pans; the candles; a drop under each pan
        var pans = new Vector3[LowerArms];
        for (var k = 0; k < LowerArms; k++)
        {
            var a = (k + 0.5f) * MathF.Tau / LowerArms;
            var r = new Vector3(MathF.Cos(a), 0, MathF.Sin(a));
            Vector3 At(float out_, float y) => r * out_ + Y * y;
            pans[k] = At(LowerReach, LowerPan);
            Tube(m, Curve(new[] { At(60, 616), At(250, 530), At(470, 510), At(LowerReach, LowerPan - 24) }, 1), i => 18 - i * 2f, 3, Gilt);
            Arm(m, pans[k], 54, 160, k);
        }
        // (the crystal: festoons of beads swagged from pan to pan, and strands from the corona down to each pan -- a tent of crystal over
        // the candles; at this size beads are glints, so each strand is drawn as its glints are, towards the camera)
        var corona = 1340f;
        for (var k = 0; k < LowerArms; k++)
        {
            Strand(m, pans[k] - Y * 20, pans[(k + 1) % LowerArms] - Y * 20, 150, k);
            var rim = Vector3.Normalize(new Vector3(pans[k].X, 0, pans[k].Z)) * 140 + Y * (corona - 6);
            Strand(m, rim, pans[k] + Y * 10 - Vector3.Normalize(new Vector3(pans[k].X, 0, pans[k].Z)) * 20, 60, k + 1);
        }

        // the upper tier: shorter arms from its plate, their candles
        for (var k = 0; k < UpperArms; k++)
        {
            var a = k * MathF.Tau / UpperArms + 0.3f;
            var r = new Vector3(MathF.Cos(a), 0, MathF.Sin(a));
            Vector3 At(float out_, float y) => r * out_ + Y * y;
            Tube(m, Curve(new[] { At(50, 890), At(170, 850), At(270, 880), At(UpperReach, UpperPan - 22) }, 1), i => 15 - i * 1.5f, 3, Gilt);
            Arm(m, At(UpperReach, UpperPan), 46, 130, k + 3, drop: false);
        }

        // the corona over the stem: a gilt ring flaring out, crystal drops hanging round its rim
        HotelKit.Lathe(m, Y * (corona - 50), Y, X, Z, new[] { (24f, 0f), (136f, 40f), (150f, 60f), (100f, 84f), (36f, 100f), (0f, 104f) }, 8, k => k is 1 or 3 ? GiltPale : Gilt, 0.5f);
        for (var k = 0; k < 5; k++)
        {
            var a = k * MathF.Tau / 5 + 0.25f;
            Drop(m, new Vector3(MathF.Cos(a) * 146, corona - 4, MathF.Sin(a) * 146), 120, 22, k);
        }
        // the chain up into the dark: a gilt rod, a knot on it; from chainDark up it darkens, a step at a time, to black
        var chain = new[] { (corona + 20, Gilt), (chainDark, GiltDeep), (chainDark + 300, new Finish(1 * 16 + 2, 0.5f)), (chainDark + 600, new Finish(3 * 16 + 0, 0.2f)), (chainDark + 900, new Finish(3 * 16 + 0, 0.2f)) };
        var rings = chain.Select(c => { m.Light = c.Item2.Light; return m.Loop(0, Y * c.Item1, X * 17, Z * 17, 4, 0.5f); }).ToArray();
        for (var k = 0; k + 1 < rings.Length; k++) m.Skin(rings[k], rings[k + 1], _ => chain[k].Item2.Colour, Y * ((chain[k].Item1 + chain[k + 1].Item1) / 2));
        Bead(m, Y * 2000, 30, Gilt);
        // (all of it a fifth larger than drawn: a ballroom's chandelier is as wide as a man is tall)
        m.MoveFrom(0, v => v * ChandelierScale);
        return Done(m, header);
    }

    // A candle's arm's end at `pan` (the drip pan's foot): the glass pan, the candle burning in it, a crystal drop hanging from its rim
    private static void Arm(CarMesh m, Vector3 pan, float r, float candle, int seed, bool drop = true)
    {
        HotelKit.Turned(m, pan - Y * 24, new[] { (16f, 0f), (r, 20f), (r, 30f), (0f, 32f) }, 5, CrystalPale);
        // (the candle, its flame drawn larger than a candle's own: seen from the floor, each is a point of light)
        HotelKit.Turned(m, pan + Y * 8, new[] { (0f, 0f), (17f, 0f), (17f, candle * 0.94f), (12f, candle), (0f, candle) }, 3, Wax);
        Flame(m, pan + Y * (candle + 14), 70, 22);
        if (drop) Drop(m, pan - Y * 24 + Vector3.Normalize(new Vector3(pan.X, 0, pan.Z)) * (r - 8), 110, 20, seed);
    }

    // A strand of crystal beads from `a` to `b`, sagging `sag` in its middle: drawn as the glints it throws -- a thin ribbon turned to the
    // camera, its lengths in turn white and pale slate
    private static void Strand(CarMesh m, Vector3 a, Vector3 b, float sag, int seed)
    {
        var view = Vector3.Normalize(CameraWay(0));
        var path = Enumerable.Range(0, 4).Select(i => { var t = i / 3f; return Vector3.Lerp(a, b, t) - Y * (sag * MathF.Sin(t * MathF.PI)); }).ToArray();
        var pts = new List<(Vector3 L, Vector3 R)>();
        for (var i = 0; i < path.Length; i++)
        {
            var way = Vector3.Normalize(path[Math.Min(i + 1, path.Length - 1)] - path[Math.Max(i - 1, 0)]);
            var side = Vector3.Normalize(Vector3.Cross(way, view)) * 9;
            pts.Add((path[i] - side, path[i] + side));
        }
        for (var i = 0; i + 1 < pts.Count; i++)
            HotelKit.Unlit(m, (i + seed) % 2 == 0 ? Sparkle : 11 * 16 + 12, view, pts[i].L, pts[i + 1].L, pts[i + 1].R, pts[i].R);
    }

    private static readonly Finish CrystalPale = new(11 * 16 + 7, 0.9f);
}

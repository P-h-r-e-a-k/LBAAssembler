using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Citadel;

// The props' flames, remodelled (the quality sweep, 2026-12-09: the candle's flame was an orange diamond, the fires red spiky cut-outs --
// one closed shape each, its yellow core inside it and never seen). A flame here is a tongue: a teardrop of several rings, leaning and
// swaying as it rises, in layers one inside the other --
//   - its glow: the outer layers are hollow, their polygons facing in. The engine draws a polygon only from its front, so of a hollow
//     layer only its far wall is drawn, behind what is inside it: a rim of its colour all round the layer within, from wherever it is
//     looked at -- a deep red round an orange round the core, the red alone above the core's tip;
//   - its core: a closed teardrop, banded up its height -- a pale heart low down, yellow, orange towards its tip.
// Unlit, as fire is: its own colours whatever the scene's light. A fire is several tongues of different sizes round a low glowing bed;
// each has two bodies, their tongues of other heights, leans and turns, which its track swaps: it flickers.
internal static partial class CitadelProps
{
    // a tongue's outline up its height: (how far up, 0 its foot to 1 its tip; its radius as a part of its belly's)
    private static readonly (float T, float R)[] TongueShape = { (0f, 0.34f), (0.08f, 0.74f), (0.22f, 1f), (0.4f, 0.9f), (0.6f, 0.62f), (0.8f, 0.3f), (1f, 0f) };

    // a tongue's layer: its radius and its tip's and foot's heights as parts of the tongue's, its bands' colours from the foot up (six: the
    // last the tip's), hollow (its far wall seen: a glow) or closed
    private readonly record struct FlameLayer(float Grow, float Top, float Low, int[] Colours, bool Hollow);

    // A tongue of flame on `foot`: `tall` high, `wide` across its belly, its tip `lean` (x and z) off its foot's upright, bowed `sway`
    // sideways of that on the way up, its ridges turned `turn` (radians) -- `sides` round
    private static void Tongue(CarMesh m, Vector3 foot, float tall, float wide, Vector3 lean, float sway, float turn, int sides, FlameLayer[] layers)
    {
        var side = lean.LengthSquared() > 1 ? Vector3.Normalize(new Vector3(-lean.Z, 0, lean.X)) : Vector3.UnitX;
        Vector3 Spine(float h) => foot + Vector3.UnitY * (tall * h) + lean * (h * h) + side * (sway * MathF.Sin(MathF.PI * h));
        foreach (var layer in layers)
        {
            var rings = new int[TongueShape.Length - 1][];
            for (var k = 0; k + 1 < TongueShape.Length; k++)
            {
                var (t, r) = TongueShape[k];
                var h = layer.Low + (layer.Top - layer.Low) * t;
                var centre = Spine(h);
                rings[k] = Enumerable.Range(0, sides).Select(j =>
                {
                    // (three ridges round it, twisting as they rise: a flame's licks, not a turned post)
                    var a = j * MathF.Tau / sides + turn;
                    var ridge = 1 + 0.16f * MathF.Cos(3 * a + 5 * t + turn);
                    var rr = wide / 2 * layer.Grow * r * ridge;
                    return m.P(0, centre + new Vector3(rr * MathF.Cos(a), 0, rr * MathF.Sin(a)));
                }).ToArray();
            }
            var tip = m.P(0, Spine(layer.Top));
            var inside = Spine((layer.Low + layer.Top) / 2);
            void Poly(int[] hs, int colour)
            {
                if (layer.Hollow) m.In(hs, colour, inside, unlit: true); else m.Out(hs, colour, inside, unlit: true);
            }
            for (var k = 0; k + 1 < rings.Length; k++)
                for (var j = 0; j < sides; j++)
                    Poly(new[] { rings[k][j], rings[k][(j + 1) % sides], rings[k + 1][(j + 1) % sides], rings[k + 1][j] }, layer.Colours[k]);
            for (var j = 0; j < sides; j++) Poly(new[] { rings[^1][j], rings[^1][(j + 1) % sides], tip }, layer.Colours[rings.Length - 1]);
            // (its underside: a closed layer's seen where a flame stands over its candle's wick; a hollow one's a floor, seen from above
            // through its near wall, which isn't drawn)
            var under = m.P(0, Spine(layer.Low) - Vector3.UnitY * (layer.Hollow ? 0 : MathF.Min(wide * 0.06f, tall * 0.04f)));
            for (var j = 0; j < sides; j++) Poly(new[] { rings[0][j], rings[0][(j + 1) % sides], under }, layer.Colours[0]);
        }
    }

    // The candle's flame in the house at night (the user, 2026-11-07: "we should also make sure the candle is actually lit"): one tongue
    // on the wick (its foot at 0) -- a red-orange glow round an amber one round the core, yellow with a white heart -- two shapes the
    // flame's actor flickers between (RaceTrackStory.Evening.cs): the second shorter, fuller, leaning and turned
    // (the palette's row 15: 241 red-orange, 243 amber, 244 gold, 245 yellow, 251 white)
    private static readonly FlameLayer[] CandleLayers =
    {
        new(1f, 1f, 0.02f, new[] { 241, 241, 241, 241, 241, 241 }, true),
        new(0.76f, 0.86f, 0.03f, new[] { 243, 243, 243, 243, 242, 242 }, true),
        new(0.5f, 0.7f, 0.04f, new[] { 243, 251, 245, 245, 244, 243 }, false),
    };
    public static Body BuildFlame(byte[] header) => FlameBody(header, 96, new Vector3(3, 0, 0), 2, 0f);
    public static Body BuildFlame2(byte[] header) => FlameBody(header, 82, new Vector3(9, 0, 3), -3, 1.1f);
    private static Body FlameBody(byte[] header, float tall, Vector3 lean, float sway, float turn)
    {
        var m = new CarMesh("a candle's flame", new[] { -1 });
        CandleFlame(m, new Vector3(0, 2, 0), tall, 44 * 96 / tall, lean, sway, turn);
        // (as wide and deep as the old flame of its pair: Flame, then Flame2)
        FitInto(m, x: turn == 0 ? (-22, 22) : (-19, 26), z: (-22, 22));
        return m.ToBody(header);
    }
    // (a candle's flame on a wick at `wick`: the tomb's candlesticks' too)
    private static void CandleFlame(CarMesh m, Vector3 wick, float tall, float wide, Vector3 lean, float sway, float turn) =>
        Tongue(m, wick, tall, wide, lean, sway, turn, 7, CandleLayers);

    // A fire on the floor (Baldino's old cell on the moon, alight -- the user, 2026-11-16: "add some random flames in Baldino's cell so it
    // looks like it's on fire, this will be a subtle hint to the fire extinguisher on the wall that holds the key"): tongues of flame of
    // several sizes round a tall one, over a low bed of glowing embers, in the reds and golds every one of the game's palettes has (rows
    // 4 to 6; row 15, the candle's, isn't a ramp); two of them, Fire and Fire2, flickered between (StellaEntities.CellFires)
    public const int Fire = 157, Fire2 = 158;
    // (and a big one, the same tongues three times the size, by the cell's door, seen through it from outside -- the user, 2026-11-17:
    // "let's have some large flames just by the door that are visible from outside the cell, but don't actually hurt Twinsen")
    public const int FireBig = 172, FireBig2 = 173;
    private static readonly FlameLayer[] FireLayers =
    {
        new(1f, 1f, 0f, new[] { 4 * 16 + 8, 4 * 16 + 8, 4 * 16 + 7, 4 * 16 + 7, 4 * 16 + 6, 4 * 16 + 5 }, true),
        new(0.78f, 0.84f, 0.01f, new[] { 5 * 16 + 9, 5 * 16 + 9, 5 * 16 + 8, 5 * 16 + 8, 5 * 16 + 7, 5 * 16 + 6 }, true),
        new(0.54f, 0.66f, 0.02f, new[] { 6 * 16 + 11, 6 * 16 + 14, 6 * 16 + 13, 6 * 16 + 12, 6 * 16 + 11, 6 * 16 + 10 }, false),
    };
    // (a lick: a little tongue with no room for three layers)
    private static readonly FlameLayer[] LickLayers =
    {
        new(1f, 1f, 0f, new[] { 4 * 16 + 8, 4 * 16 + 8, 4 * 16 + 7, 4 * 16 + 7, 4 * 16 + 6, 4 * 16 + 5 }, true),
        new(0.66f, 0.76f, 0.02f, new[] { 6 * 16 + 11, 6 * 16 + 13, 6 * 16 + 12, 6 * 16 + 11, 6 * 16 + 10, 5 * 16 + 8 }, false),
    };
    // (the bed: a low wide mound, its glow and its hot middle)
    private static readonly FlameLayer[] BedLayers =
    {
        new(1f, 1f, 0f, new[] { 4 * 16 + 6, 4 * 16 + 7, 4 * 16 + 7, 4 * 16 + 6, 4 * 16 + 6, 4 * 16 + 5 }, true),
        new(0.8f, 0.8f, 0f, new[] { 5 * 16 + 7, 5 * 16 + 8, 5 * 16 + 9, 6 * 16 + 10, 6 * 16 + 11, 6 * 16 + 12 }, false),
    };
    public static Body BuildFire(byte[] header) => FireBody(header, 0);
    public static Body BuildFire2(byte[] header) => FireBody(header, 1);
    public static Body BuildFireBig(byte[] header) => FireBody(header, 0, 3.0f);   // (2.2 till 2026-11-18: "more and bigger flames")
    public static Body BuildFireBig2(byte[] header) => FireBody(header, 1, 3.0f);
    private static Body FireBody(byte[] header, int phase, float scale = 1f)
    {
        var m = new CarMesh("a fire", new[] { -1 }) { Limit = 1100 };
        // (x, z, how tall, how wide, its tip's lean along x and z, its sway, its turn) -- each as Fire has it, then as Fire2
        var tongues = new (float X, float Z, float Tall, float Wide, float LeanX, float LeanZ, float Sway, float Turn)[][]
        {
            new[]
            {
                (0f, 0f, 610f, 230f, 34f, 10f, 26f, 0f),
                (-128f, 62f, 410f, 170f, -52f, 18f, -18f, 1.3f),
                (118f, -58f, 350f, 160f, 44f, -22f, 14f, 2.4f),
                (-40f, -104f, 300f, 140f, -16f, -40f, 12f, 3.6f),
                (66f, 96f, 270f, 132f, 30f, 34f, -10f, 4.9f),
            },
            new[]
            {
                (0f, 0f, 540f, 250f, -44f, -8f, -22f, 0.9f),
                (-128f, 62f, 470f, 160f, 22f, 26f, 20f, 2.0f),
                (118f, -58f, 300f, 172f, 64f, 8f, -16f, 3.3f),
                (-40f, -104f, 350f, 128f, 12f, -30f, -14f, 4.1f),
                (66f, 96f, 220f, 146f, 46f, 20f, 12f, 5.6f),
            },
        }[phase];
        // (the bed first, low and wide; then the tongues, the far ones first -- the order the engine draws equals in)
        Tongue(m, Vector3.Zero, 120 * scale, 440 * scale, new Vector3(phase == 0 ? 10 : -14, 0, 0) * scale, 0, phase * 0.7f, 8, BedLayers);
        foreach (var (x, z, tall, wide, leanX, leanZ, sway, turn) in tongues)
            Tongue(m, new Vector3(x, 0, z) * scale, tall * scale, wide * scale, new Vector3(leanX, 0, leanZ) * scale, sway * scale, turn, 6, FireLayers);
        // (licks out at its edge, and one let go over the tall tongue's tip: sparks going up)
        var licks = new (float X, float Y, float Z, float Tall, float Wide, float LeanX, float Turn)[][]
        {
            new[] { (-214f, 0f, -20f, 170f, 84f, -26f, 0.5f), (196f, 0f, 44f, 150f, 78f, 30f, 1.9f), (84f, 500f, 14f, 100f, 46f, 10f, 3.0f) },
            new[] { (-196f, 0f, 36f, 140f, 80f, -14f, 1.2f), (206f, 0f, -30f, 190f, 86f, 22f, 2.7f), (-96f, 420f, -10f, 110f, 48f, -12f, 4.4f) },
        }[phase];
        foreach (var (x, y, z, tall, wide, leanX, turn) in licks)
            Tongue(m, new Vector3(x, y, z) * scale, tall * scale, wide * scale, new Vector3(leanX, 0, 0) * scale, 0, turn, 5, LickLayers);
        // (in the old fire's extent exactly -- Fire, then Fire2; the big ones three times it but for their foot)
        FitInto(m, x: phase == 0 ? (-255 * scale, 231 * scale) : (-227 * scale, 239 * scale), y: (-6, (phase == 0 ? 620 : 540) * scale), z: (-155 * scale, 175 * scale));
        return m.ToBody(header);
    }
}

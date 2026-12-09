using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// The signal on a gantry's upright over a steam jet (RaceTrackPipes.InstallSignals; the user, 2026-10-31: "a couple of lights, one on top
// of the other, either side of our steam obstacles, green for the safe side, red for the dangerous side"), modelled (2026-12-09, the
// quality sweep: a box with two ten-sided drums through it, every polygon unlit). A signal head as wide, deep and tall as it was, the
// same both ways along the road: a dark case with its corners cut and its edges bevelled front and back, lit; on each face, red over
// green, a lamp -- a bezel ring standing off the case, a domed lens in it, a hood over its top half, longest at the top, dark inside.
// The lamp that is on is drawn as the light it is (unlit, brightest in its middle); the one that is off is dark glass, lit, with the
// sheen of its dome.
internal static class RaceTrackSignals
{
    private static Vector3 X => Vector3.UnitX;
    private static Vector3 Y => Vector3.UnitY;
    private static Vector3 Z => Vector3.UnitZ;

    // RaceTrackPipes' sizes: the head's half width and half depth, its height, how far a lamp stands out of it
    private const float Wide = 280, Deep = 117, Tall = 1235, LampOut = 58;
    private const int Red = 4 * 16, Green = 8 * 16;
    private static readonly Finish Case = new(3 * 16 + 1, 0.6f), CaseFace = new(3 * 16 + 2, 0.45f), Bezel = new(3 * 16 + 3, 0.8f), Hood = new(3 * 16 + 1, 0.8f), HoodInside = new(3 * 16 + 0, 0.3f);

    public static Body Build(bool danger)
    {
        var m = new CarMesh(danger ? "a steam jet's signal, red" : "a steam jet's signal, green", new[] { -1 });
        // the case: a tall plate with its corners cut, bevelled front and back
        const float Cut = 70, Half = Wide - 14, Thick = Deep - 21, Bevel = 22;
        var outline = new[]
        {
            new Vector2(-Half + Cut, 0), new Vector2(Half - Cut, 0), new Vector2(Half, Cut), new Vector2(Half, Tall - Cut), new Vector2(Half - Cut, Tall),
            new Vector2(-Half + Cut, Tall), new Vector2(-Half, Tall - Cut), new Vector2(-Half, Cut),
        };
        ModelKit.Plate(m, outline, Vector3.Zero, X, Y, -Thick, Thick, Bevel, CaseFace, Case, smooth: false, back: true, backBevel: true, backFace: CaseFace);
        const float LampR = 200, BezelR = 232;
        foreach (var face in new[] { 1f, -1f })
        {
            var w = Z * face;
            var u = X * face;   // (so that a lamp's left and right are the same seen from either side)
            foreach (var (high, ramp, on) in new[] { (Tall * 0.72f, Red, danger), (Tall * 0.28f, Green, !danger) })
            {
                var at = new Vector3(0, high, 0) + w * Thick;
                // the bezel: a ring standing off the case, sloping in to the lens
                HotelKit.Lathe(m, at, w, u, Y, new[] { (BezelR, 0f), (BezelR - 4, 22f), (LampR, 30f) }, 12, _ => Bezel);
                // the lens: a dome, its rings sharing their points
                const int N = 12;
                (float R, float Out)[] dome = { (LampR, 30), (LampR * 0.8f, 42), (LampR * 0.46f, 51), (0, 55) };
                var rings = dome.Select(d =>
                {
                    m.Light = 0.6f;
                    return d.R == 0 ? new[] { m.P(0, at + w * d.Out) }
                        : Enumerable.Range(0, N).Select(k => { var a = k * MathF.Tau / N; return m.P(0, at + w * d.Out + (u * MathF.Cos(a) + Y * MathF.Sin(a)) * d.R); }).ToArray();
                }).ToArray();
                // (on: the light's colour, brighter band by band to its middle; off: one dark shade of it, lit)
                var colours = !on ? new[] { ramp + 2, ramp + 2, ramp + 2 } : ramp == Red ? new[] { ramp + 9, ramp + 11, ramp + 12 } : new[] { ramp + 10, ramp + 12, ramp + 14 };
                var behind = at - w * 200;
                for (var k = 0; k < N; k++)
                {
                    var k2 = (k + 1) % N;
                    for (var i = 0; i + 2 < rings.Length; i++)
                        m.Out(new[] { rings[i][k], rings[i][k2], rings[i + 1][k2], rings[i + 1][k] }, colours[i], behind, unlit: on);
                    m.Out(new[] { rings[^2][k], rings[^2][k2], rings[^1][0] }, colours[^1], behind, unlit: on);
                }
                // the hood: a shell over the lamp's top half and a little down each side, longest at the top; its lip shared by its outside
                // and its inside
                const int Arc = 8;
                var outer = new int[Arc + 1]; var lip = new int[Arc + 1]; var inner = new int[Arc + 1];
                for (var k = 0; k <= Arc; k++)
                {
                    var a = (-18 + 216f * k / Arc) * MathF.PI / 180;
                    var dir = u * MathF.Cos(a) + Y * MathF.Sin(a);
                    var reach = 30 + (LampOut - 4) * MathF.Max(0, MathF.Sin(a));
                    m.Light = Hood.Light;
                    outer[k] = m.P(0, at + dir * (BezelR + 10));
                    lip[k] = m.P(0, at + dir * (BezelR + 2) + w * reach);
                    m.Light = HoodInside.Light;
                    inner[k] = m.P(0, at + dir * (BezelR - 6) + w * 4);
                }
                for (var k = 0; k < Arc; k++)
                {
                    var mid = at + (m.At(outer[k]) + m.At(outer[k + 1]) - 2 * at) * 0.45f + w * 20;
                    m.Out(new[] { outer[k], outer[k + 1], lip[k + 1], lip[k] }, Hood.Colour, mid);
                    m.In(new[] { lip[k], lip[k + 1], inner[k + 1], inner[k] }, HoodInside.Colour, at + w * 20);
                }
            }
        }
        var body = m.ToBody(new byte[96]);
        body.Static = true;
        return body;
    }
}

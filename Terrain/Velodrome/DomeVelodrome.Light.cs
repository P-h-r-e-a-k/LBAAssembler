using System.Numerics;
using LBAAssembler.Terrain.Temple;

namespace LBAAssembler.Terrain;

// The velodrome's light, worked out at every corner of its models and baked in (as the skate park's: SkatePark.ParkLight): the lamps' light
// from high over the right turn, the shadows it throws, and the hall's own light from all round, less where a corner or a step keeps
// it out. The hall as solid shapes for that (a distance field of its big parts: the bowl, the floor, the stands, the podium, the wall).
internal static partial class DomeVelodrome
{
    // the lamps' way (the oval's own frame: a to the right, up, b to the near side)
    private static readonly (double A, double Y, double B) Lamps = Norm(0.46, 1.0, 0.18);
    private static (double, double, double) Norm(double x, double y, double z) { var l = Math.Sqrt(x * x + y * y + z * z); return (x / l, y / l, z / l); }
    private const double Around = 0.50, Direct = 0.58;

    private static double Box2(double px, double py, double hx, double hy)
    {
        double qx = Math.Abs(px) - hx, qy = Math.Abs(py) - hy;
        return Math.Sqrt(Math.Max(qx, 0) * Math.Max(qx, 0) + Math.Max(qy, 0) * Math.Max(qy, 0)) + Math.Min(Math.Max(qx, qy), 0);
    }

    // how far the nearest solid is from a place (a, y, b); `wall`: the dome's wall with them (it shades the corners by it, and throws no shadow:
    // the lamps hang inside it)
    private static double Solid(double a, double y, double b, bool wall)
    {
        Oval(a, b, out var d, out var psi, out var ea);
        var w = Bank(psi);
        var h = Deck(d, w, out var slope);
        // the bowl and the floor round it
        var best = Math.Min(Math.Max((y - h) / Math.Sqrt(1 + slope * slope), d - (R3 + Ft)), Math.Max(y - FOut, R3 + Ft - d));
        // the fence's kickboard, but at the gates
        best = Math.Min(best, Math.Max(Box2(d - (R3 + Ft / 2), y - (TopEdge(w) + KickH / 2), Ft / 2, KickH / 2), ea <= 0 ? GateHalf - Math.Abs(a) : -1e9));
        foreach (var s in Stands)
        {
            var q = s.Side * b - StandFront;
            var k = (int)Math.Clamp(Math.Floor(q / RowD), 0, Rows - 1);
            var stand = 1e9;
            for (var j = Math.Max(0, k - 1); j <= Math.Min(Rows - 1, k + 1); j++)
            {
                double dq = -(q - j * RowD), dy = y - (FOut + (j + 1) * RowR);
                stand = Math.Min(stand, Math.Sqrt(Math.Max(dq, 0) * Math.Max(dq, 0) + Math.Max(dy, 0) * Math.Max(dy, 0)) + Math.Min(Math.Max(dq, dy), 0));
            }
            best = Math.Min(best, Math.Max(stand, Math.Max(s.A0 - a, a - s.A1)));
        }
        foreach (var p in Podium)
        {
            double qa = Math.Abs(a - p.A) - PodiumHalf, qb = Math.Abs(b) - PodiumHalf, qy = y - (FIn + p.High);
            best = Math.Min(best, Math.Max(Math.Max(qa, qb), qy));
        }
        if (wall) best = Math.Min(best, Rw - Math.Sqrt(a * a + b * b));
        return best;
    }

    private static double Shadow(double a, double y, double b)
    {
        double res = 1, t = 30;
        for (var i = 0; i < 56 && t < 7000; i++)
        {
            var h = Solid(a + Lamps.A * t, y + Lamps.Y * t, b + Lamps.B * t, false);
            if (h < 0.5) return 0;
            res = Math.Min(res, 7 * h / t);
            t += Math.Clamp(h, 14, 450);
        }
        return Math.Clamp(res, 0, 1);
    }

    private static readonly double[] OccSteps = { 35, 90, 170, 280, 420, 700 };
    private static double Occlusion(double a, double y, double b, double na, double ny, double nb)
    {
        double occ = 0;
        for (var i = 0; i < OccSteps.Length; i++)
        {
            var h = OccSteps[i];
            occ += Math.Max(0, (h - Solid(a + na * h, y + ny * h, b + nb * h, true)) / h) / (i + 1);
        }
        return Math.Clamp(1 - 0.5 * occ, 0.3, 1);
    }

    // The light at a place on a face looking `n` (1: the colours as they are painted)
    private static double LightAt(double a, double y, double b, double na, double ny, double nb)
    {
        var facing = na * Lamps.A + ny * Lamps.Y + nb * Lamps.B;
        var shadow = facing > 0.02 ? Shadow(a + na * 10, y + ny * 10, b + nb * 10) : 0;
        return Around * Occlusion(a, y, b, na, ny, nb) * (0.8 + 0.2 * ny) + Direct * Math.Max(0, facing) * shadow;
    }

    // ... as the engine's light level (0 to 15: TemplePalette's rows, 12 the colours as they are)
    private const double BrightestLevel = 14;
    private static double LevelOf(double light)
    {
        var r = TemplePalette.Ratio;
        if (light <= r[0]) return 0;
        for (var i = 0; i + 1 < r.Length; i++)
            if (light <= r[i + 1]) return Math.Min(BrightestLevel, i + (light - r[i]) / (r[i + 1] - r[i]));
        return BrightestLevel;
    }
}

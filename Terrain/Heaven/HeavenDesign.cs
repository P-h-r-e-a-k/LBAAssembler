using LBAAssembler.Terrain.Snow;

namespace LBAAssembler.Terrain.Heaven;

// The cloud over the Elevator Platform where God sits (the user's secret ideas, E:/dump/LittleBigRacingAdventure/secretideas2.txt: "Elevator
// Platform: Elevator to the clouds and God -- Lift has two buttons up/down - up goes to hidden cloud area with God sat there 'The Esmers put
// me up here so people wouldn't ask questions about the Sendells'"; the user, 2026-12-12: "The idea is for a cloud platform area with God
// sat there"): one island cube of its own (HeavenIsland), 64 x 64 cells -- a cell 512 units. x east, z south, in the cube's cells; heights
// in the game's units.
//   - A cloud platform floating in the open sky: the head of a cumulus tower, an oval top (RadiusX by RadiusZ cells, its rim a little
//     wavy) where he walks, all but flat -- it billows a hand's breadth; the light is painted on it as if it billowed more (Shade: the
//     heights the light is worked out from).
//   - Its edge: round shoulders of cloud (Billows: domes along the rim and down the sides) falling away steeply to the sea of cloud
//     tops far below, the blue sky all round. The ground past the rim is marked as a wall (Blocked: HeavenTerrain sets the game's own
//     flag on every triangle of it), so he is stopped at the rim's line.
//   - The cloud sea: puffs of cloud tops out to the cube's edge, the sky's sea beyond (HeavenPalette.Sky).
//   - The lift's top at the south end, beside the path's foot (Lift: the platform's lift come up through the cloud), Twinsen out of
//     it at Arrival, turned north;
//     a short path of gold paving up the middle to the throne at the north end (Throne: God on it, facing south, down the path), cloud
//     lapping over the paving's edges.
internal sealed class HeavenDesign
{
    public const int Size = 64;
    // the cube's place on its own map (not the Elevator Platform's (7, 7): the race-track mode knows that cube by its island)
    public const int CubeX = 3, CubeZ = 3;
    // the cloud's top where he walks; the cloud sea far under it
    public const double Floor = 4608, Sea = 300;

    public enum Kind { Cloud, Path, PathWest, PathEast, PathHead, PathFoot, Sea }

    // the cloud's top: an oval round its middle (cells; its rim a little wavy)
    public static readonly (double X, double Z) Middle = (32, 30.5);
    public const double RadiusX = 9.5, RadiusZ = 12.5;
    // the lift's top (its middle): beside the path's foot, to its west, its door east onto the paving -- not behind him as he steps
    // out: the camera looks from behind him, and a cab there hid him -- where he steps out (turned north, up the path); the throne
    // (its middle; God faces south)
    public static readonly (double X, double Z) Lift = (28.7, 34.5);
    public const int LiftBeta = 1024;
    public static readonly (double X, double Z, int Beta) Arrival = (31.1, 34.5, 2048);
    public static readonly (double X, double Z) Throne = (32, 22.5);
    // the pearly gates across the path, half-way
    public static readonly (double X, double Z) Gates = (32, 30);
    // the path of gold from the lift to the throne's steps: its half-width in cells, its ends
    public const double PathHalf = 1.5, PathNorth = 24, PathSouth = 35;

    // heights at each vertex (Size + 1 by Size + 1), the heights the light is worked out from, each cell's kind
    public readonly double[,] Heights = new double[Size + 1, Size + 1];
    public readonly double[,] Shade = new double[Size + 1, Size + 1];
    public readonly Kind[,] Kinds = new Kind[Size, Size];

    public IEnumerable<(int X, int Z)> Cubes() { yield return (CubeX, CubeZ); }

    private static double Wobble(double angle) => 1 + 0.045 * Math.Sin(3 * angle + 0.7) + 0.035 * Math.Sin(5 * angle + 2.1) + 0.02 * Math.Sin(8 * angle + 0.3);
    private static double Smooth(double t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }

    // the rim's reach from the middle at an angle (cells)
    private static double Reach(double angle)
    {
        double c = Math.Cos(angle) / RadiusX, s = Math.Sin(angle) / RadiusZ;
        return Wobble(angle) / Math.Sqrt(c * c + s * s);
    }
    // how far out a point is: 1 at the top's rim (R), and in cells past the rim (Out: negative inside)
    private static (double R, double Out) Where(double x, double z)
    {
        double dx = x - Middle.X, dz = z - Middle.Z;
        var d = Math.Sqrt(dx * dx + dz * dz);
        var reach = Reach(Math.Atan2(dz, dx));
        return (d / reach, d - reach);
    }

    // The ground past the rim is a wall to him (the game's flag for it on each triangle there)
    public static bool Blocked(double x, double z) => Where(x, z).R >= 1;
    // The rim's line: a point on it at an angle (cells), for the things stood along it
    public static (double X, double Z) Rim(double angle, double outBy = 0)
    {
        var reach = Reach(angle) + outBy;
        return (Middle.X + Math.Cos(angle) * reach, Middle.Z + Math.Sin(angle) * reach);
    }

    // ---- the edge's billows: a dome each -- its middle, its radius (cells), its height (units) over the cloud's side under it
    private readonly List<(double X, double Z, double R, double H)> billows = new();

    private void MakeBillows()
    {
        var random = new Random(40612);
        double Next(double a, double b) => a + (b - a) * random.NextDouble();
        void RingOf(double outBy, int count, (double A, double B) radius, (double A, double B) height)
        {
            for (var k = 0; k < count; k++)
            {
                var angle = (k + Next(-0.3, 0.3)) * Math.Tau / count;
                var (x, z) = Rim(angle, outBy + Next(-0.3, 0.3));
                billows.Add((x, z, Next(radius.A, radius.B), Next(height.A, height.B)));
            }
        }
        // the rim's shoulders, bulges down the tower's sides, heaps round its foot
        RingOf(1.5, 18, (2.3, 3.0), (130, 240));
        RingOf(2.7, 18, (2.2, 3.0), (900, 1500));
        RingOf(4.8, 15, (2.8, 3.8), (1200, 2000));
        RingOf(7.4, 14, (3.0, 4.2), (900, 1800));
    }

    // the cloud's side past the rim: round over the shoulder and steeply down, flaring out at its foot into the cloud sea
    private static double Under(double outBy)
    {
        // (gently at first -- the grid's cells are 512 across: a rim that dropped at once showed their corners as a saw against the sky)
        const double Shoulder = 3.2, Curve = 95, Slope = 1250;
        if (outBy <= 0) return Floor;
        var down = outBy < Shoulder ? Curve * outBy * outBy : Curve * Shoulder * Shoulder + (outBy - Shoulder) * Slope;
        var h = Floor - down;
        // (its foot flaring out into the cloud sea)
        return h > Sea + 700 ? h : Sea + 700 * Math.Exp((h - Sea - 700) / 700);
    }

    // the top's own gentle billows (-1 .. 1): broad swells and smaller puffs on them
    private static double Swell(double x, double z) => (Noise.Fbm(x / 5.5, z / 5.5, 2, 4021) - 0.5) * 2;
    private static double Puffs(double x, double z)
    {
        // (ridged noise turned over: round tops, creases between them -- a cumulus's cauliflower)
        double a = 1 - Math.Abs(Noise.Fbm(x / 3.1, z / 3.1, 2, 977) - 0.5) * 2.6, b = 1 - Math.Abs(Noise.Fbm(x / 1.45, z / 1.45, 2, 311) - 0.5) * 2.6;
        return 0.68 * a + 0.32 * b;
    }
    // how much the top lies flat here: 0 on the path and round the throne and the lift, 1 away from them
    private static double Loose(double x, double z)
    {
        var path = z > Throne.Z - 3 && z < Lift.Z + 2.5 ? Smooth((Math.Abs(x - Throne.X) - (PathHalf + 0.6)) / 2.2) : 1;
        double Round((double X, double Z) c, double flat, double fade) => Smooth((Math.Sqrt((x - c.X) * (x - c.X) + (z - c.Z) * (z - c.Z)) - flat) / fade);
        return Math.Min(path, Math.Min(Round(Throne, 3.2, 2.2), Round(Lift, 2.4, 2)));
    }

    // The ground's height (cells), and the height the light is worked out from.
    public (double Height, double Shade) At(double x, double z)
    {
        var (r, outBy) = Where(x, z);
        if (r < 1)
        {
            var loose = Loose(x, z) * Smooth(-outBy / 1.2);
            var top = Floor + 34 * Swell(x, z) * loose;
            // (painted: lit as if its puffs stood a few hundred units high)
            return (top, top + (380 * Swell(x, z) + 620 * Puffs(x, z)) * (0.25 + 0.75 * Loose(x, z)));
        }
        // (the cube's edge: down to the sea's own height, where the sky's sea takes over)
        var edge = Smooth(Math.Min(Math.Min(x, Size - x), Math.Min(z, Size - z)) / 4.0);
        var under = Under(outBy);
        var puffs = Math.Max(0, 560 * Puffs(x * 0.8 + 40, z * 0.8 + 11) + 260 * Swell(x + 9, z + 3));
        var best = under + puffs * Smooth((outBy - 3.5) / 3);
        foreach (var b in billows)
        {
            double dx = x - b.X, dz = z - b.Z;
            var q = (dx * dx + dz * dz) / (b.R * b.R);
            if (q >= 1) continue;
            best = Math.Max(best, under + b.H * (1 - q) * (1 + 0.5 * q));
        }
        // (none stands far over the top: the rim is a low round lip, the sky and the cloud sea seen over it)
        if (best > Floor) best = Floor + 200 * Math.Tanh((best - Floor) / 200);
        // (the rim itself level with the top: the billows rise from its first cell)
        var h = Floor + (best - Floor) * Smooth(outBy / 0.9);
        h = 30 + (h - 30) * edge;
        return (h, h);
    }

    private static Kind KindAt(double x, double z)
    {
        var (r, outBy) = Where(x, z);
        if (outBy >= 5) return Kind.Sea;
        if (r >= 0.97 || z < PathNorth || z > PathSouth) return Kind.Cloud;
        var across = x - Throne.X;
        if (Math.Abs(across) > PathHalf) return Kind.Cloud;
        if (z < PathNorth + 1) return Kind.PathHead;
        if (z > PathSouth - 1) return Kind.PathFoot;
        return across < -PathHalf + 1 ? Kind.PathWest : across > PathHalf - 1 ? Kind.PathEast : Kind.Path;
    }

    public static HeavenDesign Build()
    {
        var d = new HeavenDesign();
        d.MakeBillows();
        for (var z = 0; z <= Size; z++)
            for (var x = 0; x <= Size; x++)
                (d.Heights[x, z], d.Shade[x, z]) = d.At(x, z);
        for (var z = 0; z < Size; z++)
            for (var x = 0; x < Size; x++)
                d.Kinds[x, z] = KindAt(x + 0.5, z + 0.5);
        return d;
    }
}

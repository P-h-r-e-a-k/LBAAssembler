using LBAAssembler.Terrain.Snow;

namespace LBAAssembler.Terrain.Heaven;

// The cloud over the Elevator Platform where God sits (the user's secret ideas, E:/dump/LittleBigRacingAdventure/secretideas2.txt: "Elevator
// Platform: Elevator to the clouds and God -- Lift has two buttons up/down - up goes to hidden cloud area with God sat there 'The Esmers put
// me up here so people wouldn't ask questions about the Sendells'"): one island cube of its own (HeavenIsland), 64 x 64 cells -- a cell
// 512 units -- its ground a cloud: a walkable top round its middle, banks of cloud round it that stop Twinsen (the game's cliffs are walls),
// tall on the north and west (the far side from the game's camera), low on the south and east, and past them the cloud sea down to the
// cube's edge, the sky's sea beyond (HeavenTerrain.Sky). x east, z south, in the cube's cells; heights in the game's units.
//   - the lift's top in the south (Lift: the platform's lift come up through the cloud), Twinsen out of it at Arrival, facing north;
//   - a path of gold up the middle from the lift to the throne in the north (Throne: God on it, facing south, down the path).
internal sealed class HeavenDesign
{
    public const int Size = 64;
    // the cube's place on its own map (not the Elevator Platform's (7, 7): the race-track mode knows that cube by its island)
    public const int CubeX = 3, CubeZ = 3;
    // the cloud's top where he walks, the banks' tops (the far side's, the near side's), the cloud sea round them
    public const double Floor = 2048, FarBankTop = Floor + 3400, NearBankTop = Floor + 1300, Sea = 300;

    public enum Kind { Cloud, Shade, Bank, Path, Sea }

    // the cloud's top: round its middle, Radius cells (a little wavy), the banks Bank cells wide round it
    public static readonly (double X, double Z) Middle = (32, 31);
    public const double Radius = 15, Bank = 4.5;
    // the lift's top (its middle; it opens north), where he steps out (facing north), the throne (its middle; God faces south)
    public static readonly (double X, double Z) Lift = (32, 43.5);
    public static readonly (double X, double Z, int Beta) Arrival = (32, 41, 2048);
    public static readonly (double X, double Z) Throne = (32, 20);
    // the path of gold from the lift to the throne: its half-width, in cells
    public const double PathHalf = 1.5;

    // heights at each vertex (Size + 1 by Size + 1), each cell's kind
    public readonly double[,] Heights = new double[Size + 1, Size + 1];
    public readonly Kind[,] Kinds = new Kind[Size, Size];

    public IEnumerable<(int X, int Z)> Cubes() { yield return (CubeX, CubeZ); }

    private static double Wobble(double angle) => 1 + 0.06 * Math.Sin(3 * angle + 0.7) + 0.04 * Math.Sin(5 * angle + 2.1) + 0.025 * Math.Sin(9 * angle + 0.3);
    private static double Smooth(double t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }

    // how far out a point is (1 at the top's edge), and how much of the far side's height its bank takes (1 north-west, 0 south-east)
    private static (double R, double Far) Where(double x, double z)
    {
        double dx = x - Middle.X, dz = z - Middle.Z;
        var angle = Math.Atan2(dz, dx);
        var r = Math.Sqrt(dx * dx + dz * dz) / (Radius * Wobble(angle));
        // (north-west: dx and dz both negative)
        var far = Smooth((-(dx + dz) / Math.Sqrt(2) / Math.Max(1e-6, Math.Sqrt(dx * dx + dz * dz)) + 0.35) / 1.1);
        return (r, far);
    }

    // The ground's height at a vertex (cells).
    public double HeightAt(double x, double z)
    {
        var (r, far) = Where(x, z);
        var billow = Noise.Fbm(x / 5.0, z / 5.0, 3, 4021) - 0.5;
        var bankIn = 1.0; var bankOut = 1 + Bank / Radius;
        if (r < bankIn) return Floor + 30 * billow * Smooth((bankIn - r) * 6);
        var top = NearBankTop + (FarBankTop - NearBankTop) * far;
        if (r < bankOut)
        {
            // (up steeply over the bank's first cell or two -- a wall to him -- billowing over its top, then down its outside)
            var t = (r - bankIn) / (bankOut - bankIn);
            var rise = Smooth(t * 3.2);
            var fall = Smooth((t - 0.55) / 0.45);
            var crest = top + 500 * billow;
            return Floor + (crest - Floor) * rise - (crest - Sea) * fall * 0.8;
        }
        var outside = Math.Clamp((r - bankOut) * 3, 0, 1);
        var sea = Sea + 420 * (Noise.Fbm(x / 4.0, z / 4.0, 3, 77) - 0.35);
        var foot = Floor + (top - Floor) * 0.2 - (top - Sea) * 0.0;
        return foot + (sea - foot) * Smooth(outside);
    }

    private Kind KindAt(double x, double z)
    {
        var (r, _) = Where(x, z);
        if (r >= 1 + Bank / Radius) return Kind.Sea;
        if (r >= 0.985) return Kind.Bank;
        if (Math.Abs(x - Throne.X) <= PathHalf && z >= Throne.Z + 2 && z <= Lift.Z - 1) return Kind.Path;
        return Noise.Fbm(x / 3.0, z / 3.0, 2, 911) > 0.58 ? Kind.Shade : Kind.Cloud;
    }

    public static HeavenDesign Build()
    {
        var d = new HeavenDesign();
        for (var z = 0; z <= Size; z++)
            for (var x = 0; x <= Size; x++)
                d.Heights[x, z] = d.HeightAt(x, z);
        for (var z = 0; z < Size; z++)
            for (var x = 0; x < Size; x++)
                d.Kinds[x, z] = d.KindAt(x + 0.5, z + 0.5);
        return d;
    }
}

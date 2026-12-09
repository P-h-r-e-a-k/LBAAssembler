using System.Numerics;
using LbaBodyStudio;
using static LBAAssembler.Terrain.Ballroom.BallroomRoom;

namespace LBAAssembler.Terrain.Ballroom;

// The balustrade along the bandstand's front, in two halves either side of the way up behind the conductor: a cream marble plinth, gilded
// vase balusters, a walnut handrail on a gilt bead; a newel post at each end and in each half's middle -- a panelled cream pedestal, a gilt
// cap, a gilt urn with a flame of gilt leaves. In the gap between the halves a crimson runner comes down over the bandstand's edge and its
// step to the floor, gilt rods at the risers' feet. Each half's origin on the bandstand's front edge at its middle; its box its own.
internal static partial class BallroomProps
{
    public const int BalustradeNorth = 86, BalustradeSouth = 87;

    // (the way up: as wide as the podium and a little more, behind it; the balustrade's line in from the bandstand's edge; its height)
    private static int OpeningHalf => PodiumHalf + 306;
    private const float RailIn = 110, RailTop = 660;
    private static (int From, int To) NorthHalf => (BandArea.Back, Podium.Z - OpeningHalf);
    private static (int From, int To) SouthHalf => (Podium.Z + OpeningHalf, BandArea.Front);

    private static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> BalustradeBodies => new (int, string, Func<byte[], Body>)[]
    {
        (BalustradeNorth, "the bandstand's balustrade, its north half, the way up", h => BuildBalustrade(h, NorthHalf, true)),
        (BalustradeSouth, "the bandstand's balustrade, its south half", h => BuildBalustrade(h, SouthHalf, false)),
    };

    private static short[]? BalustradeBox(int generic)
    {
        if (generic is not (BalustradeNorth or BalustradeSouth)) return null;
        var (from, to) = generic == BalustradeNorth ? NorthHalf : SouthHalf;
        var half = (short)((to - from) / 2);
        return new short[] { (short)(-RailIn - 110), 0, (short)-half, (short)(-RailIn + 110), (short)RailTop, half };
    }

    private static IEnumerable<Placement> BalustradePlacements()
    {
        foreach (var (generic, (from, to)) in new[] { (BalustradeNorth, NorthHalf), (BalustradeSouth, SouthHalf) })
            yield return new(Kind.Prop, generic, BandArea.Right, BandTop, (from + to) / 2);
    }

    private static Body BuildBalustrade(byte[] header, (int From, int To) span, bool north)
    {
        var m = Mesh(north ? "the bandstand's balustrade, its north half, the way up" : "the bandstand's balustrade, its south half");
        var half = (span.To - span.From) / 2f;
        const float X0 = -RailIn, Plinth = 90, Base = 560;
        // the plinth, the handrail on its gilt bead
        HotelKit.BevelBox(m, new Vector3(X0, Plinth / 2, 0), new Vector3(170, Plinth, 2 * half), 14, CreamMarble);
        HotelKit.BevelBox(m, new Vector3(X0, Base + 20, 0), new Vector3(120, 40, 2 * half), 8, GiltPale);
        HotelKit.BevelBox(m, new Vector3(X0, RailTop - 30, 0), new Vector3(160, 60, 2 * half + 20), 16, Walnut);

        // the newels: at each end and the middle
        var newels = new[] { -half + 110, 0f, half - 110 };
        foreach (var z in newels)
        {
            var c = new Vector3(X0, 0, z);
            HotelKit.BevelBox(m, c + Y * 380, new Vector3(220, 760, 220), 18, CreamMarble);
            HotelKit.Face(m, Gilt, X, c + new Vector3(111, 160, -70), c + new Vector3(111, 160, 70), c + new Vector3(111, 600, 70), c + new Vector3(111, 600, -70));
            HotelKit.BevelBox(m, c + Y * 790, new Vector3(260, 60, 260), 12, Gilt);
            HotelKit.Turned(m, c + Y * 820, new[] { (50f, 0f), (40f, 30f), (86f, 110f), (80f, 170f), (44f, 200f), (54f, 220f), (0f, 236f) }, 6, Gilt);
            Flame(m, c + Y * 1050, 120, 34);
        }
        // the balusters between them: gilded vases, square at foot and head
        foreach (var (a, b) in new[] { (newels[0], newels[1]), (newels[1], newels[2]) })
        {
            var n = (int)MathF.Floor((b - a - 220) / 205);
            for (var k = 0; k < n; k++)
            {
                var z = a + 110 + (b - a - 220) * (k + 0.5f) / n;
                HotelKit.Turned(m, new Vector3(X0, Plinth, z), new[] { (40f, 0f), (40f, 34f), (28f, 60f), (50f, 170f), (24f, 380f), (36f, Base - Plinth - 20) }, 4, Gilt, 0.5f);
            }
        }

        // the way up, beside the north half's south end: the crimson runner down from the bandstand's top over its edge and its step to
        // the floor (a layer each), gilt rods at the risers' feet
        if (north)
        {
            float z0 = half + 100, z1 = half + 2 * OpeningHalf - 100;
            const float Rise = 256, Step = 512;
            HotelKit.Face(m, Velvet, Y, new(-260, 3, z0), new(0, 3, z0), new(0, 3, z1), new(-260, 3, z1));
            HotelKit.Face(m, VelvetDeep, X, new(4, -Rise, z0), new(4, 0, z0), new(4, 0, z1), new(4, -Rise, z1));
            HotelKit.Face(m, Velvet, Y, new(0, -Rise + 3, z0), new(Step, -Rise + 3, z0), new(Step, -Rise + 3, z1), new(0, -Rise + 3, z1));
            HotelKit.Face(m, VelvetDeep, X, new(Step + 4, -2 * Rise, z0), new(Step + 4, -Rise, z0), new(Step + 4, -Rise, z1), new(Step + 4, -2 * Rise, z1));
            foreach (var (x, y) in new[] { (12f, -Rise + 14), (Step + 12, -2 * Rise + 14) })
                Tube(m, new[] { new Vector3(x, y, z0 - 30), new Vector3(x, y, z1 + 30) }, 13, 4, GiltPale);
            // (the gilt border woven along the runner's edges)
            foreach (var z in new[] { z0 + 30, z1 - 30 })
                HotelKit.Face(m, Gilt, Y, new(-250, 5, z - 12), new(0, 5, z - 12), new(0, 5, z + 12), new(-250, 5, z + 12));
        }
        return Done(m, header);
    }
}

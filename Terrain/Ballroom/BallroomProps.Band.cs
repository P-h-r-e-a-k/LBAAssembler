using System.Numerics;
using LbaBodyStudio;
using static LBAAssembler.Terrain.Ballroom.BallroomRoom;

namespace LBAAssembler.Terrain.Ballroom;

// The bandstand's dressing (80-119), for the musicians at BallroomRoom.BandSeats:
//   - the musicians' chairs (one body, each chair turned to its musician): gilt legs and back, a crimson velvet seat and back pad; the
//     piano's bench, black lacquer, its top crimson;
//   - their music stands (one body): a gilt tripod, its pole, a tilted desk with the music open on it, before each musician but the
//     pianist (the piano has its own desk) and the conductor; the harpist's to her left, past the harp;
//   - the conductor's podium at the bandstand's front: walnut, a gilt edge, a crimson top, a brass rail round its back, the full score open
//     on its desk;
//   - the harp and the grand piano (BallroomProps.Band.Instruments.cs), the balustrade along the bandstand's front with the way up in its
//     middle (BallroomProps.Band.Balustrade.cs).
// Their boxes: the chairs' and the stands' just under the bandstand's top (nobody's stopped by them; the musicians are), the chairs' over all
// of the chairs (so they're drawn before anyone on the bandstand), the stands' east of every musician but the conductor (so they're drawn
// after the musicians they stand before); the podium's, the harp's, the piano's and the balustrade's their own.
internal static partial class BallroomProps
{
    public const int BandChairs = 80, BandStands = 81, ConductorPodium = 82;

    // (the bandstand's bodies' origin: the west wall's face at the bandstand's middle, on its top)
    private static (int X, int Z) BandOrigin => (BandArea.Left, BandArea.MidZ);
    private static Vector3 OnBand(int x, int z) => new(x - BandOrigin.X, 0, z - BandOrigin.Z);
    // (the way a beta faces, and the left hand of whoever faces it)
    private static Vector3 Forward(int beta) => Turn(Z, beta);
    private static Vector3 LeftOf(int beta) => Turn(X, beta);

    private static IEnumerable<Seat> Seated => BandSeats.Where(s => s.What is not (Instrument.Conductor or Instrument.DoubleBass));
    private static IEnumerable<Seat> WithStands => BandSeats.Where(s => s.What is not (Instrument.Conductor or Instrument.Piano));
    // (where a musician's stand stands: before them, the harpist's to her left past the harp; the stand's own front turned back to them)
    private static Vector3 StandAt(Seat s) => OnBand(s.X, s.Z) + Forward(s.Beta) * (s.What == Instrument.Harp ? 380 : 470) + LeftOf(s.Beta) * (s.What == Instrument.Harp ? 520 : 0);

    private static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> BandBodies => new (int, string, Func<byte[], Body>)[]
    {
        (BandChairs, "the musicians' chairs, the piano's bench", BuildBandChairs),
        (BandStands, "the musicians' music stands", BuildBandStands),
        (ConductorPodium, "the conductor's podium", BuildPodium),
    }.Concat(InstrumentBodies).Concat(BalustradeBodies);

    private static short[]? BandBox(int generic)
    {
        switch (generic)
        {
            case BandChairs:
            {
                // (round every chair, just under the bandstand's top)
                var pts = Seated.Select(s => OnBand(s.X, s.Z)).ToList();
                return new short[] { (short)(pts.Min(p => p.X) - 300), -260, (short)(pts.Min(p => p.Z) - 300), (short)(pts.Max(p => p.X) + 300), -10, (short)(pts.Max(p => p.Z) + 300) };
            }
            case BandStands:
            {
                // (east of every seated or standing musician, short of the podium; along all the stands)
                var pts = WithStands.Select(StandAt).ToList();
                var x = Podium.X - BandOrigin.X - PodiumHalf - 90;
                return new short[] { (short)x, -260, (short)(pts.Min(p => p.Z) - 300), (short)(x + 60), -10, (short)(pts.Max(p => p.Z) + 300) };
            }
            case ConductorPodium: return new short[] { -PodiumHalf, 0, -PodiumHalf, PodiumHalf, PodiumTop, PodiumHalf };
        }
        return InstrumentBox(generic) ?? BalustradeBox(generic);
    }

    // The bandstand's things placed
    internal static IEnumerable<BallroomRoom.Placement> BandPlacements()
    {
        yield return new(Kind.Prop, BandChairs, BandOrigin.X, BandTop, BandOrigin.Z);
        yield return new(Kind.Prop, BandStands, BandOrigin.X, BandTop, BandOrigin.Z);
        yield return new(Kind.Prop, ConductorPodium, Podium.X, BandTop, Podium.Z);
        foreach (var p in InstrumentPlacements()) yield return p;
        foreach (var p in BalustradePlacements()) yield return p;
    }

    // ---- the chairs
    private static Body BuildBandChairs(byte[] header)
    {
        var m = Mesh("the musicians' chairs, the piano's bench");
        foreach (var s in Seated)
            Placed(m, OnBand(s.X, s.Z), s.Beta, () => { if (s.What == Instrument.Piano) PianoBench(m); else MusicChair(m); });
        return Done(m, header);
    }

    // A musician's chair, its seat's middle on the sitter's place (its origin), its top at SeatTop, 420 deep, facing +z: four slender gilt legs splayed a little, a crimson
    // velvet seat, the back's two raked gilt posts, a curved top rail, a velvet pad between them
    private static void MusicChair(CarMesh m)
    {
        const float W = 200, Front = 210, Back = -210, Seat = SeatTop;
        foreach (var (x, z) in new[] { (-W + 30, Front - 30), (W - 30, Front - 30), (-W + 30, Back + 30), (W - 30, Back + 30) })
            Tube(m, new[] { new Vector3(x, Seat - 60, z), new Vector3(x * 1.08f, 0, z + (z > 0 ? 16 : -24)) }, i => i == 0 ? 19 : 11, 3, Gilt);
        HotelKit.Cushion(m, new Vector3(0, Seat - 40, (Front + Back) / 2), new Vector3(W, 40, (Front - Back) / 2), 4, Velvet, 6, 3);
        foreach (var x in new[] { -W + 26, W - 26 })
            Tube(m, new[] { new Vector3(x, Seat - 60, Back + 16), new Vector3(x * 0.95f, Seat + 470, Back - 46) }, 15, 4, Gilt);
        Tube(m, Curve(new[] { new Vector3(-W + 22, Seat + 456, Back - 44), new Vector3(0, Seat + 516, Back - 56), new Vector3(W - 22, Seat + 456, Back - 44) }, 2), 19, 4, GiltPale);
        HotelKit.Cushion(m, new Vector3(0, Seat + 220, Back - 26), new Vector3(W - 52, 170, 22), 3, Velvet, 6, 3);
    }

    // The piano's bench, the pianist's middle over it (its origin), facing +z: wide across the keyboard, black lacquer on turned legs, a
    // buttoned crimson top
    private static void PianoBench(CarMesh m)
    {
        const float W = 360, D = 210, Seat = SeatTop;
        foreach (var (x, z) in new[] { (-W + 40, -D + 40), (W - 40, -D + 40), (-W + 40, D - 40), (W - 40, D - 40) })
            HotelKit.Turned(m, new Vector3(x, 0, z), new[] { (22f, 0f), (30f, 40f), (20f, 120f), (28f, Seat - 130), (34f, Seat - 100) }, 4, Lacquer, 0.5f);
        HotelKit.BevelBox(m, new Vector3(0, Seat - 95, 0), new Vector3(2 * W, 90, 2 * D), 12, Lacquer);
        HotelKit.Cushion(m, new Vector3(0, Seat - 30, 0), new Vector3(W - 14, 30, D - 12), 4, Velvet, 6, 3);
    }

    // ---- the stands
    private static Body BuildBandStands(byte[] header)
    {
        var m = Mesh("the musicians' music stands");
        foreach (var s in WithStands)
            Placed(m, StandAt(s), (s.Beta + 2048) % 4096, () => MusicStand(m, s.What == Instrument.DoubleBass ? 1260 : 1000, 440, (int)s.What + s.X));
        return Done(m, header);
    }

    // A music stand at its foot (its origin), its desk's face +z (towards its musician): a gilt tripod, the pole, the desk tilted back with
    // a lip along its foot, the music open on it (two pages, their staves drawn as the lines of print are at this distance)
    private static void MusicStand(CarMesh m, float height, float width, int seed)
    {
        for (var k = 0; k < 3; k++)
        {
            var a = k * MathF.Tau / 3 + 0.5f;
            Tube(m, new[] { new Vector3(MathF.Cos(a) * 210, 0, MathF.Sin(a) * 210), Y * 230 }, 9, 3, GiltDeep);
        }
        Tube(m, new[] { Y * 200, Y * (height - 150) }, 11, 4, GiltDeep);
        Desk(m, Y * height, width, 330, 0.36f, seed);
    }

    // A music desk, its middle at `c`, `w` by `h`, tilted back `tilt` (radians) from upright, its face +z: the desk's front and back, a lip,
    // the music on it
    private static void Desk(CarMesh m, Vector3 c, float w, float h, float tilt, int seed)
    {
        var up = new Vector3(0, MathF.Cos(tilt), -MathF.Sin(tilt));
        var face = new Vector3(0, MathF.Sin(tilt), MathF.Cos(tilt));
        Vector3 At(float x, float y, float off = 0) => c + X * x + up * y + face * off;
        float hw = w / 2, hh = h / 2;
        HotelKit.Face(m, GiltDeep, face, At(-hw, -hh), At(hw, -hh), At(hw, hh), At(-hw, hh));
        HotelKit.Face(m, Gilt, -face, At(-hw, -hh, -10), At(hw, -hh, -10), At(hw, hh, -10), At(-hw, hh, -10));
        HotelKit.Face(m, Gilt, Vector3.Normalize(face + up), At(-hw, -hh, 0), At(hw, -hh, 0), At(hw, -hh + 10, 40), At(-hw, -hh + 10, 40));
        // (the music: two pages, a little fanned; three bands of staves across each)
        foreach (var side in new[] { -1f, 1f })
        {
            float x0 = side < 0 ? -hw + 14 : 4, x1 = side < 0 ? -4 : hw - 14;
            HotelKit.Face(m, Linen, face, At(x0, -hh + 30, 6), At(x1, -hh + 30, 6), At(x1, hh - 8, 6 + side * 4), At(x0, hh - 8, 6 + side * 4));
            for (var k = 0; k < 3; k++)
            {
                var y = -hh + 80 + k * 80 + ((seed + k) % 2) * 6;
                HotelKit.Unlit(m, 3 * 16 + 7, face, At(x0 + 14, y, 9), At(x1 - 14, y, 9), At(x1 - 14, y + 22, 9 + side * 3), At(x0 + 14, y + 22, 9 + side * 3));
            }
        }
    }

    // ---- the podium: its half width, its top PodiumTop over the bandstand
    private const short PodiumHalf = 330;

    private static Body BuildPodium(byte[] header)
    {
        var m = Mesh("the conductor's podium");
        const float H = PodiumHalf, T = PodiumTop;
        // the block in walnut, a gilt moulding round its top, a crimson carpet on it
        HotelKit.BevelBox(m, Y * ((T - 30) / 2), new Vector3(2 * H - 20, T - 30, 2 * H - 20), 14, Walnut);
        HotelKit.BevelBox(m, Y * (T - 16), new Vector3(2 * H, 32, 2 * H), 10, Gilt);
        HotelKit.Face(m, Velvet, Y, new(-H + 30, T + 1, -H + 30), new(H - 30, T + 1, -H + 30), new(H - 30, T + 1, H - 30), new(-H + 30, T + 1, H - 30));
        // (a raised panel on each side: walnut framed in gilt)
        foreach (var (n, at, u) in new[] { (X, new Vector3(H - 10, (T - 30) / 2, 0), Z), (Z, new Vector3(0, (T - 30) / 2, H - 10), X), (-X, new Vector3(-H + 10, (T - 30) / 2, 0), Z), (-Z, new Vector3(0, (T - 30) / 2, -H + 10), X) })
            HotelKit.Face(m, Cherry, n, at - u * (H - 70) - Y * 50, at + u * (H - 70) - Y * 50, at + u * (H - 70) + Y * 50, at - u * (H - 70) + Y * 50);
        // the rail round its back (east, behind the conductor) and its sides: brass posts, a rounded rail
        var rail = new[] { new Vector3(-80, T + 760, -H + 30), new Vector3(H - 30, T + 760, -H + 30), new Vector3(H - 30, T + 760, H - 30), new Vector3(-80, T + 760, H - 30) };
        Tube(m, rail, 16, 4, GiltPale);
        foreach (var p in rail) Tube(m, new[] { new Vector3(p.X, T, p.Z), p }, 13, 4, Gilt);
        // the conductor's desk at the podium's west edge facing him, the full score open on it
        Tube(m, new[] { new Vector3(-H + 60, T, 0), new Vector3(-H + 60, T + 900, 0) }, 15, 4, GiltDeep);
        HotelKit.Turned(m, new Vector3(-H + 60, T, 0), new[] { (90f, 0f), (70f, 30f), (20f, 60f) }, 6, Gilt);
        Placed(m, new Vector3(-H + 80, T + 1060, 0), 1024, () => Desk(m, Vector3.Zero, 600, 380, 0.5f, 7));
        return Done(m, header);
    }
}

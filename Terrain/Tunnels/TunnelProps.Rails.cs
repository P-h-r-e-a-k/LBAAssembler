using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// The tunnels' railway (40-59): a narrow-gauge mine line from the farm's gate (in its branch's west wall) round and up the branch, round
// into the long tunnel west, round again into the refinery tunnel's foot, to a buffer stop short of its first lift -- the farm's produce to the refinery and its stores. Steel
// rails (head, web, foot) on timber sleepers, the curves laid on a radius. Each piece flat on the floor, walked over (FrancoTunnels places
// it walked over and drawn before anything standing on it: a box no higher than the floor).
internal static partial class TunnelProps
{
    public const int RailFarm = 40, RailCurveFarm = 41, RailLong = 42, RailCurveRefinery = 43, RailRefinery = 44, RailGate = 45;
    // the line, in the tunnels' own places: the farm branch's middle (x), the long tunnel's (z), the refinery tunnel's (x); the curves' radii;
    // the gate's middle (z) and where the line ends in it; the buffer stop
    public const float FarmLineX = 21504, LongLineZ = 15616, RefineryLineX = 14848, CurveFarmR = 1536, CurveRefineryR = 1280, CurveGateR = 1024,
        GateZ = (FrancoTunnels.FarmGateRow + 1) * 512, GateEnd = FrancoTunnels.FarmGateFace - 150, BufferEnd = 12650;
    public const float Gauge = 440, SleeperEvery = 430;

    // each piece: where its origin stands (its middle), what it is
    public sealed record RailPiece(int Generic, string Name, Vector3 Origin, Vector3[] Path, bool Buffer);
    public static readonly RailPiece[] RailPieces = MakeRailPieces();
    private static RailPiece[] MakeRailPieces()
    {
        Vector3 V(float x, float z) => new(x, 0, z);
        Vector3[] Arc(Vector3 centre, float r, float a0, float a1, int n) =>
            Enumerable.Range(0, n + 1).Select(i => { var a = a0 + (a1 - a0) * i / n; return centre + new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) * r; }).ToArray();
        // (the farm curve: from heading north on the branch's line to heading west on the long tunnel's; the refinery's: from heading west to
        // heading north up the refinery tunnel)
        var c1 = V(FarmLineX - CurveFarmR, LongLineZ + CurveFarmR);
        var c2 = V(RefineryLineX + CurveRefineryR, LongLineZ - CurveRefineryR);
        // (and from heading north on the branch's line, back from the gate: round from heading west out of it)
        var c3 = V(FarmLineX - CurveGateR, GateZ - CurveGateR);
        var pieces = new (int, string, Vector3[], bool)[]
        {
            (RailGate, "the railway out of the farm's gate, round into its branch", new[] { V(GateEnd, GateZ) }.Concat(Arc(c3, CurveGateR, MathF.PI / 2, 0, 10)).ToArray(), false),
            (RailFarm, "the railway up the farm's branch", new[] { V(FarmLineX, GateZ - CurveGateR), V(FarmLineX, LongLineZ + CurveFarmR) }, false),
            (RailCurveFarm, "the railway's curve at the farm's branch", Arc(c1, CurveFarmR, 0, -MathF.PI / 2, 12), false),
            (RailLong, "the railway along the long tunnel", new[] { V(FarmLineX - CurveFarmR, LongLineZ), V(RefineryLineX + CurveRefineryR, LongLineZ) }, false),
            (RailCurveRefinery, "the railway's curve into the refinery tunnel", Arc(c2, CurveRefineryR, MathF.PI / 2, MathF.PI, 10), false),
            (RailRefinery, "the railway up the refinery tunnel to its buffer stop", new[] { V(RefineryLineX, LongLineZ - CurveRefineryR), V(RefineryLineX, BufferEnd) }, true),
        };
        return pieces.Select(p =>
        {
            var (g, name, path, buffer) = p;
            var min = path.Aggregate(new Vector3(float.MaxValue), Vector3.Min);
            var max = path.Aggregate(new Vector3(float.MinValue), Vector3.Max);
            var origin = new Vector3(MathF.Round((min.X + max.X) / 2), 0, MathF.Round((min.Z + max.Z) / 2));
            return new RailPiece(g, name, origin, path.Select(q => q - origin).ToArray(), buffer);
        }).ToArray();
    }

    internal static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> RailBodies =>
        RailPieces.Select(p => (p.Generic, p.Name, (Func<byte[], Body>)(h => BuildRail(h, p))));

    // (flat: its area, no higher than the floor -- walked over, drawn before what stands on it)
    public static short[]? RailBox(int generic)
    {
        if (RailPieces.FirstOrDefault(p => p.Generic == generic) is not { } p) return null;
        var min = p.Path.Aggregate(new Vector3(float.MaxValue), Vector3.Min) - new Vector3(450, 0, 450);
        var max = p.Path.Aggregate(new Vector3(float.MinValue), Vector3.Max) + new Vector3(450, 0, 450);
        return new short[] { (short)min.X, -16, (short)min.Z, (short)max.X, 0, (short)max.Z };
    }

    private const float SleeperTop = 36, FootTop = SleeperTop + 12, HeadUnder = FootTop + 32, HeadTop = HeadUnder + 30;

    private static Body BuildRail(byte[] header, RailPiece p)
    {
        var m = new CarMesh("the mine railway", new[] { -1 }) { Limit = 1100 };
        var path = p.Path;
        var lengths = new float[path.Length];
        for (var i = 1; i < path.Length; i++) lengths[i] = lengths[i - 1] + Vector3.Distance(path[i - 1], path[i]);
        var total = lengths[^1];
        (Vector3 At, Vector3 Along) Sample(float s)
        {
            var i = 1;
            while (i < path.Length - 1 && lengths[i] < s) i++;
            var t = (s - lengths[i - 1]) / Math.Max(1, lengths[i] - lengths[i - 1]);
            return (Vector3.Lerp(path[i - 1], path[i], Math.Clamp(t, 0, 1)), Vector3.Normalize(path[i] - path[i - 1]));
        }
        // the sleepers, evenly along it, each its own timber (a few a little askew)
        var count = (int)MathF.Floor(total / SleeperEvery);
        for (var k = 0; k <= count; k++)
        {
            var s = (total - count * SleeperEvery) / 2 + k * SleeperEvery;
            var (at, along) = Sample(s);
            var across = Vector3.Normalize(Vector3.Cross(Y, along));
            var skew = ((Hash(p.Generic, k) % 7) - 3) * 0.012f;
            across = Vector3.Normalize(across + along * skew);
            var half = Gauge / 2 + 190 + (Hash(p.Generic, k + 99) % 40);
            Beam(m, at - across * half + Y * (SleeperTop - 28), at + across * half + Y * (SleeperTop - 28), along, 170, 56, 10, k % 4 == 2 ? TimberDark : BoardOld, EndGrain);
        }
        // the rails: straight, each a head, a web and a foot of hard faces; round a curve, strips along its arc
        var straight = path.Length == 2;
        foreach (var side in new[] { -1f, 1f })
        {
            if (straight)
            {
                var along = Vector3.Normalize(path[1] - path[0]);
                var across = Vector3.Normalize(Vector3.Cross(Y, along)) * side * Gauge / 2;
                Vector3 a = path[0] + across, b = path[1] + across;
                Beam(m, a + Y * (SleeperTop + 6), b + Y * (SleeperTop + 6), Y, 100, 12, 4, Iron);
                Beam(m, a + Y * ((FootTop + HeadUnder) / 2), b + Y * ((FootTop + HeadUnder) / 2), Y, 22, HeadUnder - FootTop, 0, Iron);
                Beam(m, a + Y * ((HeadUnder + HeadTop) / 2), b + Y * ((HeadUnder + HeadTop) / 2), Y, 58, HeadTop - HeadUnder, 8, Steel, Steel);
            }
            else
            {
                var heads = new List<(Vector3 In, Vector3 Out)>();
                for (var i = 0; i < path.Length; i++)
                {
                    var along = Vector3.Normalize(path[Math.Min(i + 1, path.Length - 1)] - path[Math.Max(i - 1, 0)]);
                    var across = Vector3.Normalize(Vector3.Cross(Y, along));
                    var c = path[i] + across * side * Gauge / 2;
                    heads.Add((c - across * 29, c + across * 29));
                }
                // the head's top (polished), its two sides, the foot's top either side of the web
                Vector3 Out(int i) => Vector3.Normalize(heads[i].Out - heads[i].In);
                Strip(m, heads.Select(h => (h.In + Y * HeadTop, h.Out + Y * HeadTop)).ToArray(), SteelBright, _ => Y);
                Strip(m, heads.Select(h => (h.Out + Y * HeadTop, h.Out + Y * HeadUnder)).ToArray(), Steel, Out);
                Strip(m, heads.Select(h => (h.In + Y * HeadTop, h.In + Y * HeadUnder)).ToArray(), Steel, i => -Out(i));
                Strip(m, heads.Select(h => (h.Out + (h.Out - h.In) * 0.8f + Y * FootTop, h.In - (h.Out - h.In) * 0.8f + Y * FootTop)).ToArray(), Iron, _ => Y);
            }
        }
        // the buffer stop: two posts, a baulk across the track, its face painted in red and white, an iron plate where the carts strike
        if (p.Buffer)
        {
            var end = path[^1];
            var along = Vector3.Normalize(path[^1] - path[^2]);
            var across = Vector3.Normalize(Vector3.Cross(Y, along));
            foreach (var s in new[] { -1f, 1f })
            {
                var foot = end + across * s * (Gauge / 2 + 60) + along * 120;
                Beam(m, foot, foot + Y * 640, across, 180, 180, 22, Timber, EndGrain);
                Beam(m, foot - along * 360 + Y * 10, foot + Y * 500, across, 120, 110, 14, TimberDark, EndGrain);
            }
            var mid = end + along * 30 + Y * 480;
            Beam(m, mid - across * (Gauge / 2 + 200), mid + across * (Gauge / 2 + 200), along, 200, 190, 20, Timber, EndGrain);
            // (the stripes on its face, the camera's: towards the track -- the face back along it)
            var faceAt = mid - along * 101;
            for (var k = 0; k < 6; k++)
            {
                float a0 = -(Gauge / 2 + 180) + k * (Gauge + 360) / 6, a1 = a0 + (Gauge + 360) / 6;
                Glow(m, k % 2 == 0 ? 4 * 16 + 9 : 3 * 16 + 12, -along, faceAt + across * a0 - Y * 80, faceAt + across * a1 - Y * 80, faceAt + across * a1 + Y * 80, faceAt + across * a0 + Y * 80);
            }
        }
        return Culled(m).ToBody(header);
    }

    // a strip of quads along pairs of points (their points shared along it: smooth round a curve), the i'th facing facing(i)
    private static void Strip(CarMesh m, (Vector3 A, Vector3 B)[] pairs, Finish f, Func<int, Vector3> facing)
    {
        m.Light = f.Light;
        var hs = pairs.Select(p => (A: m.P(0, p.A), B: m.P(0, p.B))).ToArray();
        for (var i = 0; i + 1 < hs.Length; i++)
        {
            var quad = new[] { hs[i].A, hs[i].B, hs[i + 1].B, hs[i + 1].A };
            var c = (pairs[i].A + pairs[i].B + pairs[i + 1].A + pairs[i + 1].B) / 4;
            m.In(quad, f.Colour, c + facing(i) * 1000);
        }
    }
}

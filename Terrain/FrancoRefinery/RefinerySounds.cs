namespace LBAAssembler.Terrain.FrancoRefinery;

// What the refinery's halls have to be heard that the game has no sound for: the organ's five pipes -- each a note of a five-note scale, so
// that the way its wave runs is heard as well as seen, up the scale to the east and down it to the west -- the curtain's safety valve
// whistling, the Nose sniffing and its bell. Made here, 8-bit mono at 22,050 Hz as the game's own, and put at SAMPLES.HQR's end
// (PlaceSounds.Put: once, however often a folder is built).
internal static class RefinerySounds
{
    private const int Rate = 22050;
    public sealed record Made(int[] Pipes, int Whistle, int Sniff, int Bell);
    private static Made? made;
    private static string? madeIn;
    public static Made Install(string gameDirectory)
    {
        if (madeIn == gameDirectory && made is { } m) return m;
        int Put(byte[] b) => PlaceSounds.Put(gameDirectory, b);
        madeIn = gameDirectory;
        return made = new Made(Enumerable.Range(0, 5).Select(k => Put(Pipe(k))).ToArray(), Put(Whistle()), Put(Sniff()), Put(Bell()));
    }
    public static IEnumerable<(string Name, byte[] Wav)> All() =>
        Enumerable.Range(0, 5).Select(k => ($"refinery_organ_pipe_{k + 1}", Pipe(k))).Append(("refinery_safety_whistle", Whistle())).Append(("refinery_nose_sniff", Sniff())).Append(("refinery_nose_bell", Bell()));

    private static double[] Noise(int n, int seed) { var r = new Random(seed); return Enumerable.Range(0, n).Select(_ => r.NextDouble() * 2 - 1).ToArray(); }
    // (a two-pole resonator's run over a signal)
    private static double[] Ring(double[] x, double hz, double q)
    {
        double w = 2 * Math.PI * hz / Rate, r = Math.Exp(-w / (2 * q)), a1 = 2 * r * Math.Cos(w), a2 = -r * r, y1 = 0, y2 = 0;
        var y = new double[x.Length];
        for (var i = 0; i < x.Length; i++) { var v = (1 - r) * x[i] + a1 * y1 + a2 * y2; y2 = y1; y1 = v; y[i] = v; }
        return y;
    }
    // one of the organ's pipes, west to east the lower first: a stopped pipe blown by steam -- its odd harmonics, a chiff as it speaks, the
    // breath over it all along -- a little longer than the step its wave takes, so that one runs into the next
    private static byte[] Pipe(int k)
    {
        var hz = 220.0 * Math.Pow(2, new[] { 0, 2, 4, 7, 9 }[k] / 12.0);
        var n = (int)(1.0 * Rate);
        var breath = Noise(n, 500 + k);
        double[] at = Ring(breath, hz * 2, 9), over = Ring(breath, 3400, 1.2);
        double pa = at.Max(Math.Abs), po = over.Max(Math.Abs);
        var s = new double[n];
        for (var i = 0; i < n; i++)
        {
            var t = i / (double)Rate;
            var env = Math.Min(1, t / 0.045) * (t > 0.72 ? Math.Max(0, 1 - (t - 0.72) / 0.28) : 1);
            var w = 2 * Math.PI * hz * t + 0.035 * Math.Sin(2 * Math.PI * 5.2 * t);
            var tone = Math.Sin(w) + 0.28 * Math.Sin(3 * w) + 0.10 * Math.Sin(5 * w) + 0.10 * Math.Sin(2 * w);
            var chiff = Math.Exp(-t / 0.05);
            s[i] = env * (tone + (0.30 + 0.9 * chiff) * at[i] / pa + (0.16 + 0.3 * chiff) * over[i] / po);
        }
        return PlaceSounds.Wav8(s, 0.42);
    }
    // the safety valve: a kettle's two notes a third apart, sliding up as it lifts and down as it seats
    private static byte[] Whistle()
    {
        var n = (int)(1.9 * Rate);
        var hiss = Ring(Noise(n, 77), 4200, 1.1);
        var ph = hiss.Max(Math.Abs);
        double a = 0, b = 0;
        var s = new double[n];
        for (var i = 0; i < n; i++)
        {
            var t = i / (double)Rate;
            var lift = Math.Min(1, t / 0.35) * (t > 1.5 ? Math.Max(0, 1 - (t - 1.5) / 0.4) : 1);
            var hz = 1150 + 320 * Math.Sqrt(lift) + 9 * Math.Sin(2 * Math.PI * 17 * t);
            a += 2 * Math.PI * hz / Rate; b += 2 * Math.PI * hz * 1.262 / Rate;
            s[i] = lift * (Math.Sin(a) + 0.7 * Math.Sin(b) + 0.45 * hiss[i] / ph);
        }
        return PlaceSounds.Wav8(s, 0.6);
    }
    // the Nose: two short sniffs up it and a long one
    private static byte[] Sniff()
    {
        var n = (int)(1.7 * Rate);
        var air = Noise(n, 91);
        double[] low = Ring(air, 900, 2.2), high = Ring(air, 2100, 2.5);
        double pl = low.Max(Math.Abs), ph = high.Max(Math.Abs);
        var s = new double[n];
        foreach (var (at, length) in new[] { (0.02, 0.22), (0.34, 0.22), (0.70, 0.85) })
            for (var i = (int)(at * Rate); i < n; i++)
            {
                var t = (i - (int)(at * Rate)) / (double)Rate / length;
                if (t >= 1) break;
                var env = Math.Pow(Math.Sin(Math.PI * Math.Pow(t, 0.7)), 1.3);
                s[i] += env * ((1 - t) * low[i] / pl + (0.35 + 0.8 * t) * high[i] / ph);
            }
        return PlaceSounds.Wav8(s, 0.6);
    }
    // its bell: a hammer going on a brass gong, a fire bell's, five times and left to ring
    private static byte[] Bell()
    {
        var n = (int)(2.4 * Rate);
        var s = new double[n];
        (double Ratio, double Level, double Decay)[] partials = { (1, 1.0, 2.6), (1.51, 0.5, 3.8), (2.0, 0.6, 4.6), (2.74, 0.42, 7), (3.01, 0.3, 8), (4.2, 0.2, 14) };
        for (var k = 0; k < 7; k++)
        {
            var i0 = (int)(k * 0.135 * Rate);
            for (var i = i0; i < n; i++)
            {
                var t = (i - i0) / (double)Rate;
                double v = 0;
                foreach (var (ratio, level, decay) in partials) v += level * Math.Sin(2 * Math.PI * 1046 * ratio * t + ratio) * Math.Exp(-decay * t);
                s[i] += v * Math.Min(1, t / 0.001) * (k == 6 ? 1 : 0.55);
            }
        }
        var fade = (int)(0.3 * Rate);
        for (var i = 0; i < fade; i++) s[n - 1 - i] *= i / (double)fade;
        return PlaceSounds.Wav8(s, 0.75);
    }
}

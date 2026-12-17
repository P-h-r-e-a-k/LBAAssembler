using System.IO;

namespace LBAAssembler.Terrain.Beacon;

// Old Tock's clock tower's own sounds (as PlaceSounds' and made the same way: 8-bit mono WAV at 22,050 Hz, put at SAMPLES.HQR's end --
// where one is already, that one):
//   - Tick: the tower clock's beat, two seconds looped -- the escapement's heavy tick and its tock a second later (the pendulum's beat,
//     TowerWorks), each a knock of iron on steel with the wooden floor's thump under it and the stone room ringing a little after it, the
//     room's hush between; in the scene's first ambient slot, played on and on from the scene's start;
//   - Cuckoo: a cuckoo clock's call -- its little door's click, then "cu-ckoo" twice, a falling third, as the bellows' pipes sound it;
//     played now and then from the scene's ambient slots;
//   - Winding: a key wound into a spring drum -- the ratchet's clicks, quickening, the spring's creak under them (Tock fitting the spring).
internal static class TowerSounds
{
    public sealed record Made(int Tick, int Cuckoo, int Winding);
    private const int Rate = 22050;

    public static Made Install(string gameDirectory) => new(Put(gameDirectory, Tick()), Put(gameDirectory, Cuckoo()), Put(gameDirectory, Winding()));

    public static IEnumerable<(string Name, byte[] Wav)> All() => new (string, Func<byte[]>)[]
    {
        ("clock_tower_tick_tock_loop", Tick), ("clock_tower_cuckoo", Cuckoo), ("clock_tower_winding", Winding),
    }.Select(s => (s.Item1, s.Item2()));

    // ---- the sounds
    private static byte[] Tick()
    {
        const double Length = 2.0;
        var n = (int)(Length * Rate);
        var rng = new Random(4101);
        var s = new double[n];
        // (a knock: a burst of noise through two resonators -- the steel's ring high, the iron's lower -- a thump under it)
        void Knock(double at, double high, double low, double level)
        {
            var burst = new double[n];
            for (var k = 0; k < 60; k++) burst[((int)(at * Rate) + k) % n] = (rng.NextDouble() * 2 - 1) * Math.Exp(-k / 9.0);
            double[] a = Ring(burst, high, 14, wrap: true), b = Ring(burst, low, 8, wrap: true);
            for (var i = 0; i < n; i++)
            {
                var t = ((i - (int)(at * Rate)) % n + n) % n / (double)Rate;
                var thump = Math.Sin(2 * Math.PI * 95 * t) * Math.Exp(-t * 38) * 0.35;
                s[i] += level * (9 * a[i] + 7 * b[i] + thump);
            }
        }
        Knock(0.0, 2350, 820, 1.0);
        Knock(1.0, 1980, 690, 0.85);
        // (the room: a low hush, and the knocks' echo off the stone a fifth of a second on)
        var room = Low(LoopNoise(n, 4102, n / 4), 300, wrap: true);
        var echo = new double[n];
        for (var i = 0; i < n; i++) echo[i] = s[(i - (int)(0.19 * Rate) + n) % n] * 0.22;
        for (var i = 0; i < n; i++) s[i] += echo[i] + 0.35 * room[i];
        return Wav8(Low(s, 5200, wrap: true), 0.8);
    }

    private static byte[] Cuckoo()
    {
        const double Length = 2.2;
        var n = (int)(Length * Rate);
        var s = new double[n];
        var rng = new Random(4111);
        // (the door's click)
        for (var k = 0; k < 40; k++) s[k + 200] += (rng.NextDouble() * 2 - 1) * Math.Exp(-k / 6.0) * 0.6;
        // (a pipe's note: a soft fundamental, a little of its octave, a breath of noise at its start; swelling in, falling away)
        void Note(double at, double hz, double length)
        {
            for (var i = (int)(at * Rate); i < Math.Min(n, (int)((at + length) * Rate)); i++)
            {
                var t = i / (double)Rate - at;
                var env = Math.Min(1, t / 0.03) * Math.Exp(-Math.Max(0, t - 0.12) * 9);
                s[i] += env * (Math.Sin(2 * Math.PI * hz * t) + 0.18 * Math.Sin(4 * Math.PI * hz * t) + 0.05 * (rng.NextDouble() * 2 - 1));
            }
        }
        foreach (var at in new[] { 0.25, 1.05 })
        {
            Note(at, 698, 0.32);
            Note(at + 0.34, 587, 0.42);
        }
        return Wav8(Ring(s, 900, 0.6), 0.7);
    }

    private static byte[] Winding()
    {
        const double Length = 1.6;
        var n = (int)(Length * Rate);
        var rng = new Random(4121);
        var clicks = new double[n];
        // (the ratchet's clicks, quickening as the key turns faster, then slowing as the spring tightens)
        var at = 0.05;
        for (var k = 0; at < Length - 0.1; k++)
        {
            for (var j = 0; j < 30; j++) clicks[(int)(at * Rate) + j] += (rng.NextDouble() * 2 - 1) * Math.Exp(-j / 4.0);
            at += 0.16 - 0.08 * Math.Sin(Math.PI * Math.Min(1, at / (Length - 0.1)));
        }
        double[] high = Ring(clicks, 3300, 12), mid = Ring(clicks, 1500, 6);
        var creak = Ring(Noise(n, 4122), 420, 25);
        var s = new double[n];
        for (var i = 0; i < n; i++)
        {
            var t = i / (double)Rate;
            s[i] = 10 * high[i] + 6 * mid[i] + 0.5 * creak[i] * Math.Sin(Math.PI * t / Length);
        }
        return Wav8(s, 0.8);
    }

    // ---- the pieces (PlaceSounds')
    private static double[] Ring(double[] x, double hz, double q, bool wrap = false)
    {
        var w = 2 * Math.PI * hz / Rate;
        var r = Math.Exp(-w / (2 * q));
        double a1 = 2 * r * Math.Cos(w), a2 = -r * r, y1 = 0, y2 = 0;
        var y = new double[x.Length];
        for (var pass = wrap ? 0 : 1; pass < 2; pass++)
            for (var i = 0; i < x.Length; i++) { var v = (1 - r) * x[i] + a1 * y1 + a2 * y2; y2 = y1; y1 = v; y[i] = v; }
        return y;
    }
    private static double[] Low(double[] x, double hz, bool wrap = false)
    {
        var a = 1 - Math.Exp(-2 * Math.PI * hz / Rate);
        var y = new double[x.Length];
        double v = 0;
        for (var pass = wrap ? 0 : 1; pass < 2; pass++)
            for (var i = 0; i < x.Length; i++) { v += a * (x[i] - v); y[i] = v; }
        return y;
    }
    private static double[] Noise(int n, int seed)
    {
        var rng = new Random(seed);
        var x = new double[n];
        for (var i = 0; i < n; i++) x[i] = rng.NextDouble() * 2 - 1;
        return x;
    }
    private static double[] LoopNoise(int n, int seed, int fade)
    {
        var raw = Noise(n + fade, seed);
        var x = new double[n];
        for (var i = 0; i < n; i++)
        {
            if (i < fade) { var k = i / (double)fade * Math.PI / 2; x[i] = raw[i] * Math.Sin(k) + raw[n + i] * Math.Cos(k); }
            else x[i] = raw[i];
        }
        return x;
    }
    private static byte[] Wav8(double[] s, double loud)
    {
        var peak = s.Max(Math.Abs);
        if (peak < 1e-9) peak = 1;
        var pcm = s.Select(v => (byte)Math.Round(128 + Math.Clamp(v / peak * loud, -1, 1) * 127)).ToArray();
        var wav = new MemoryStream();
        var w = new BinaryWriter(wav);
        w.Write("RIFF"u8); w.Write(36 + pcm.Length); w.Write("WAVE"u8);
        w.Write("fmt "u8); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(Rate); w.Write(Rate); w.Write((short)1); w.Write((short)8);
        w.Write("data"u8); w.Write(pcm.Length); w.Write(pcm);
        return wav.ToArray();
    }
    // SAMPLES.HQR's number for `bytes`: one of its last entries already it, else appended (-1: no SAMPLES.HQR)
    private static int Put(string gameDirectory, byte[] bytes)
    {
        var path = Path.Combine(gameDirectory, "SAMPLES.HQR");
        if (!File.Exists(path)) return -1;
        var count = HqrArchive.CountEntries(path);
        var samples = HqrArchive.Open(path);
        for (var k = Math.Max(0, count - 128); k < count; k++)
            if (samples.IsValid(k) && samples.Read(k).AsSpan().SequenceEqual(bytes)) return k;
        HqrWriter.AppendToFile(path, bytes);
        return count;
    }
}

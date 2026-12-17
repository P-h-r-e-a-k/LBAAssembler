using System;
using System.IO;
using System.Linq;

namespace LBAAssembler.Terrain.Beacon;

// The Hall of Queens' own sounds (HallOfQueens), made here as the new places' are (PlaceSounds) and put at SAMPLES.HQR's end -- where one
// is already, that one; 8-bit mono WAV at 22,050 Hz, as the game's own:
//   - the draught: a cold wind along the corridor under the sea, low and hollow, swelling and falling away, a thin whistle through the
//     cases' seams now and then -- a loop (its noise's end faded into its start, its swells whole cycles of it: no seam), in one of the
//     hall's ambient slots;
//   - the shriek: the eldest queen's eyes snapping open -- a thin rising scream over a rasp, her case's glass rattling under it and ringing
//     after; played once, as her cut-scene opens.
internal static class HallSounds
{
    private const int Rate = 22050;

    public static int InstallDraught(string gameDirectory) => Put(gameDirectory, Draught());
    public static int InstallShriek(string gameDirectory) => Put(gameDirectory, Shriek());

    // The sounds by name, for listening to them outside the game (ScriptRoundTrip hallpreview sounds <folder>)
    public static (string Name, byte[] Wav)[] All() => new[] { ("hall_of_queens_draught_loop", Draught()), ("hall_of_queens_shriek", Shriek()) };

    private static byte[] Draught()
    {
        const double Length = 4.0;
        var n = (int)(Length * Rate);
        var noise = LoopNoise(n, 40901, n / 4);
        double[] low = Ring(noise, 110, 1.6, wrap: true), hollow = Ring(noise, 260, 4, wrap: true), air = Ring(noise, 1400, 0.8, wrap: true);
        double[] whistleA = Ring(noise, 1720, 60, wrap: true), whistleB = Ring(noise, 2290, 70, wrap: true);
        var s = new double[n];
        for (var i = 0; i < n; i++)
        {
            var t = i / Length / Rate;   // (0 to 1 over the loop: every swell a whole number of cycles of it)
            var swell = 0.62 + 0.28 * Math.Sin(2 * Math.PI * t - 0.6) + 0.1 * Math.Sin(2 * Math.PI * 3 * t + 1.1);
            var whistle = Math.Max(0, Math.Sin(2 * Math.PI * 2 * t - 1.9));
            s[i] = swell * (2.4 * low[i] + 0.9 * hollow[i] + 0.22 * air[i] * swell) + whistle * whistle * (5.5 * whistleA[i] + 3.2 * whistleB[i] * (1 - whistle * 0.5));
        }
        return Wav8(Low(s, 4200, wrap: true), 0.55);
    }

    private static byte[] Shriek()
    {
        const double Length = 1.6;
        var n = (int)(Length * Rate);
        var noise = Noise(n, 40902);
        var s = new double[n];
        double phase = 0, phase2 = 0;
        for (var i = 0; i < n; i++)
        {
            var t = i / (double)Rate;
            // (her voice: up from a gasp to the top of her scream in a fifth of a second, held with a wobble, falling off at its end)
            var pitch = t < 0.18 ? 520 + (1180 - 520) * Math.Pow(t / 0.18, 0.7) : 1180 - 260 * Math.Pow(Math.Max(0, t - 0.75) / 0.85, 1.4);
            pitch *= 1 + 0.035 * Math.Sin(2 * Math.PI * 7.5 * t) + 0.01 * Math.Sin(2 * Math.PI * 23 * t);
            phase += pitch / Rate; phase2 += pitch * 1.503 / Rate;
            var saw = 2 * (phase - Math.Floor(phase)) - 1;
            var saw2 = 2 * (phase2 - Math.Floor(phase2)) - 1;
            var voice = t < 0.03 ? t / 0.03 : t > 1.05 ? Math.Max(0, 1 - (t - 1.05) / 0.5) : 1;
            s[i] = voice * (0.55 * saw + 0.18 * saw2 + 0.35 * noise[i] * (0.4 + 0.6 * Math.Abs(saw)));
        }
        // (her throat: two bands over the rasp, the scream's own; then the glass)
        double[] f1 = Ring(s, 1300, 3), f2 = Ring(s, 2900, 4), f3 = Ring(s, 4100, 5);
        var glass = new double[n];
        var rng = new Random(40903);
        for (var k = 0; k < 14; k++)
        {
            // (the case's panes rattling in their frame: little knocks through the scream's first half second, each ringing on)
            var at = (int)((0.02 + k * 0.035 + rng.NextDouble() * 0.015) * Rate);
            for (var j = 0; j < 220 && at + j < n; j++) glass[at + j] += (rng.NextDouble() * 2 - 1) * Math.Exp(-j / 40.0) * (1 - k / 18.0);
        }
        double[] paneA = Ring(glass, 3150, 120), paneB = Ring(glass, 4730, 140), paneC = Ring(glass, 6020, 160);
        var y = new double[n];
        for (var i = 0; i < n; i++) y[i] = 1.2 * f1[i] + 0.9 * f2[i] + 0.45 * f3[i] + 0.25 * s[i] + 6 * paneA[i] + 4 * paneB[i] + 3 * paneC[i];
        return Wav8(Low(y, 7000), 0.9);
    }

    // ---- the pieces (as PlaceSounds')
    private static double[] Noise(int n, int seed)
    {
        var rng = new Random(seed);
        return Enumerable.Range(0, n).Select(_ => rng.NextDouble() * 2 - 1).ToArray();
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
    // (a two-pole resonator: a ringing band round hz; `wrap`: run twice, the second pass kept -- a loop's end rings on into its start)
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
    // SAMPLES.HQR's number for `bytes`: one of its last entries already it, else appended (-1: no SAMPLES.HQR -- the sound left out)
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

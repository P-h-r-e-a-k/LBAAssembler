using System;
using System.IO;
using System.Linq;

namespace LBAAssembler.Terrain.DottieCave;

// Dottie's caves' own sounds, made here as PlaceSounds' are (8-bit mono WAV at 22,050 Hz, as the game's own) and put at SAMPLES.HQR's end --
// where one is already, that one:
//   - Rumble: the islet's rock fall coming down off its wedge -- a low roll of stone, knocks of rock on rock in it, dying away;
//   - Hiss: the boiler letting its steam go, a valve turned out of turn;
//   - Squeak: a valve's wheel turned, iron on iron, its ratchet clicking;
//   - Clunk: the boiler's works dropping into place, the valves turned right;
//   - Creak: a hinge, slow -- the camp's grate swinging open, Dottie's chest's lid.
// Each short (the engine keeps 600,000 bytes of samples in memory).
internal static class DottieCaveSounds
{
    private const int Rate = 22050;
    public sealed record Made(int Rumble, int Hiss, int Squeak, int Clunk, int Creak);

    public static Made Install(string gameDirectory) =>
        new(Put(gameDirectory, Rumble()), Put(gameDirectory, Hiss()), Put(gameDirectory, Squeak()), Put(gameDirectory, Clunk()), Put(gameDirectory, Creak()));

    // a one-pole low pass over a signal (its corner `hz`)
    private static double[] Low(double[] s, double hz)
    {
        var a = Math.Exp(-2 * Math.PI * hz / Rate);
        var o = new double[s.Length];
        double y = 0;
        for (var i = 0; i < s.Length; i++) o[i] = y = (1 - a) * s[i] + a * y;
        return o;
    }
    private static double[] Noise(int n, int seed)
    {
        var rng = new Random(seed);
        return Enumerable.Range(0, n).Select(_ => rng.NextDouble() * 2 - 1).ToArray();
    }

    private static byte[] Rumble()
    {
        var n = (int)(2.2 * Rate);
        var low = Low(Low(Noise(n, 3871), 140), 220);
        var mid = Low(Noise(n, 3872), 900);
        var s = new double[n];
        var rng = new Random(3873);
        // (knocks: a burst of mid noise, sharp at its start, now and then -- thicker at first, then fewer)
        var knocks = Enumerable.Range(0, 26).Select(_ => rng.NextDouble()).Select(t => (At: (int)(Math.Pow(t, 1.6) * 1.9 * Rate), Level: 0.5 + rng.NextDouble())).ToArray();
        for (var i = 0; i < n; i++)
        {
            var t = i / (double)Rate;
            var env = Math.Min(1, t / 0.08) * Math.Exp(-t / 0.9);
            s[i] = 3.2 * low[i] * env;
        }
        foreach (var (at, level) in knocks)
            for (var k = 0; k < Rate / 8 && at + k < n; k++)
                s[at + k] += level * mid[(at * 7 + k) % n] * Math.Exp(-k / (Rate * 0.025)) * Math.Exp(-at / (double)Rate / 1.4);
        return Wav8(s, 0.92);
    }

    private static byte[] Hiss()
    {
        var n = (int)(1.4 * Rate);
        var noise = Noise(n, 4051);
        var low = Low(noise, 2500);
        var s = new double[n];
        for (var i = 0; i < n; i++)
        {
            var t = i / (double)Rate;
            var env = Math.Min(1, t / 0.03) * (t < 0.5 ? 1 : Math.Exp(-(t - 0.5) / 0.3));
            s[i] = (noise[i] - low[i]) * env * (1 + 0.15 * Math.Sin(2 * Math.PI * 9 * t));
        }
        return Wav8(s, 0.8);
    }

    private static byte[] Squeak()
    {
        var n = (int)(0.75 * Rate);
        var s = new double[n];
        var rng = new Random(4111);
        double phase = 0;
        for (var i = 0; i < n; i++)
        {
            var t = i / (double)Rate;
            // (the squeal: a pitch wandering up then down, rough with stick and slip; the ratchet's clicks under it)
            var f = 820 + 260 * Math.Sin(Math.PI * t / 0.75) + 40 * Math.Sin(2 * Math.PI * 23 * t);
            phase += 2 * Math.PI * f / Rate;
            var stick = 0.6 + 0.4 * Math.Sign(Math.Sin(2 * Math.PI * 31 * t));
            var env = Math.Min(1, t / 0.05) * Math.Min(1, (0.75 - t) / 0.12);
            s[i] = 0.35 * env * stick * (Math.Sin(phase) + 0.4 * Math.Sin(2 * phase) + 0.2 * Math.Sin(3 * phase));
        }
        for (var c = 0; c < 6; c++)
        {
            var at = (int)((0.06 + c * 0.11) * Rate);
            for (var k = 0; k < 300 && at + k < n; k++) s[at + k] += (rng.NextDouble() * 2 - 1) * Math.Exp(-k / 40.0) * 0.9;
        }
        return Wav8(s, 0.75);
    }

    private static byte[] Clunk()
    {
        var n = (int)(0.7 * Rate);
        var s = new double[n];
        var noise = Low(Noise(n, 4201), 1800);
        for (var i = 0; i < n; i++)
        {
            var t = i / (double)Rate;
            // (a click, then the clunk: a low thud and the iron's ring over it)
            var click = t < 0.012 ? noise[i] * (1 - t / 0.012) : 0;
            var t2 = t - 0.16;
            var thud = t2 >= 0 ? Math.Sin(2 * Math.PI * 70 * t2) * Math.Exp(-t2 / 0.07) + 0.8 * noise[i] * Math.Exp(-t2 / 0.02) : 0;
            var ring = t2 >= 0 ? (0.35 * Math.Sin(2 * Math.PI * 523 * t2) + 0.25 * Math.Sin(2 * Math.PI * 1311 * t2) + 0.15 * Math.Sin(2 * Math.PI * 2177 * t2)) * Math.Exp(-t2 / 0.18) : 0;
            s[i] = 1.2 * click + 1.4 * thud + ring;
        }
        return Wav8(s, 0.9);
    }

    private static byte[] Creak()
    {
        var n = (int)(1.1 * Rate);
        var s = new double[n];
        var rng = new Random(4301);
        // (a hinge: pulses of friction, each a little squeal, their rate and pitch slowly rising and falling)
        double t = 0.02;
        while (t < 1.0)
        {
            var rate = 18 + 22 * Math.Sin(Math.PI * t);
            var pitch = 380 + 220 * Math.Sin(Math.PI * t * 0.9) + rng.Next(40);
            var at = (int)(t * Rate);
            for (var k = 0; k < Rate / 30 && at + k < n; k++)
            {
                var u = k / (double)Rate;
                s[at + k] += Math.Sin(2 * Math.PI * pitch * u) * Math.Exp(-u / 0.012) + 0.3 * Math.Sin(2 * Math.PI * pitch * 2.03 * u) * Math.Exp(-u / 0.008);
            }
            t += 1.0 / rate;
        }
        var low = Low(Noise(n, 4302), 300);
        for (var i = 0; i < n; i++) s[i] += 0.6 * low[i] * Math.Min(1, i / (0.05 * Rate)) * Math.Min(1, (n - i) / (0.1 * Rate));
        return Wav8(s, 0.75);
    }

    // ---- as the game's samples (PlaceSounds')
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

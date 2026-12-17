using System.IO;

namespace LBAAssembler.Terrain.SkatePark;

// The park's own sounds (milestone 5; M4_park_spec.md: "the park's own music in place of the mine's (an upbeat track), crowd/echo
// ambience, board sounds"), made here, our own:
//   - its music: a skate-punk loop in E minor at 150 to the minute -- drums, a bass in eighths, driven power chords, and a lead hook in its
//     second half -- written as a WAV of the game folder's, played as the two scenes' music (RACEMOD.CPP scene_music=, as the Temple of
//     Bú's waltz is) and kept going from one scene to the other (the same file);
//   - the crowd: applause with a whistle or two, a sample added to SAMPLES.HQR -- the people watching cheer a goal done and a big combo
//     (RACESKATE.CPP skate_cheer=);
//   - the board: a landing's clack and a grind's scrape on the rails, two more samples (RACESKATE.CPP skate_sounds=).
// The mine's own drips and rumbles stay its ambience (ParkIsland: the second room's sounds).
internal static class ParkSounds
{
    internal const int Rate = 22050;
    private const double Beat = 60.0 / 150, Bar = Beat * 4;
    private const int Bars = 16, Rounds = 3;
    public const string MusicFile = "SKATEPARK.WAV";

    // ---- the music
    private static double Hz(int midi) => 440.0 * Math.Pow(2, (midi - 69) / 12.0);

    public static bool InstallMusic(string gameDirectory)
    {
        try
        {
            var one = Music();
            var pcm = new byte[one.Length * 2 * Rounds];
            for (var r = 0; r < Rounds; r++)
                for (var i = 0; i < one.Length; i++)
                {
                    var v = (short)Math.Round(Math.Clamp(one[i], -1, 1) * 32000);
                    pcm[(r * one.Length + i) * 2] = (byte)v;
                    pcm[(r * one.Length + i) * 2 + 1] = (byte)(v >> 8);
                }
            using var f = File.Create(Path.Combine(gameDirectory, MusicFile));
            using var w = new BinaryWriter(f);
            w.Write("RIFF"u8); w.Write(36 + pcm.Length); w.Write("WAVE"u8);
            w.Write("fmt "u8); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16);
            w.Write("data"u8); w.Write(pcm.Length); w.Write(pcm);
            return true;
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }

    private static double[] Music()
    {
        var n = (int)(Rate * Bar * Bars);
        double[] drums = new double[n], bass = new double[n], guitar = new double[n], lead = new double[n];
        var rng = new Random(1996);
        // a sound into a track from `at` seconds, `length` long -- wrapped round to the loop's start (its tail rings on across the seam)
        void Put(double[] track, double at, double length, Func<double, double> voice)
        {
            var i0 = (int)(at * Rate);
            var count = (int)(length * Rate);
            for (var k = 0; k < count; k++) track[(i0 + k) % n] += voice(k / (double)Rate);
        }
        double Noise() => rng.NextDouble() * 2 - 1;
        // (a saw and a square with their steps rounded over a sample or two -- a polynomial in place of the jump: a bare step at this
        // rate has harmonics past the rate's half, and those fold back down as tones of no key, a fizz under every note. 2026-12-13)
        static double Step(double p, double dp)
        {
            if (p < dp) { var x = p / dp; return x + x - x * x - 1; }
            if (p > 1 - dp) { var x = (p - 1) / dp; return x * x + x + x + 1; }
            return 0;
        }
        static double Saw(double t, double hz) { var p = t * hz; p -= Math.Floor(p); return 2 * p - 1 - Step(p, hz / Rate); }
        static double Square(double t, double hz)
        {
            var p = t * hz; p -= Math.Floor(p);
            var q = p + 0.5; q -= Math.Floor(q);
            return (p < 0.5 ? 1 : -1) + Step(p, hz / Rate) - Step(q, hz / Rate);
        }

        // the drums: a kick dropping in pitch, a snare of noise over a short tone, closed hats in eighths, an open one now and then, a
        // crash at each half's start; a snare fill in sixteenths at each half's end
        // (the kick shorter and with its beater's knock since 2026-12-13: a small speaker has the knock, and the boom no longer fills
        // the limiter)
        void Kick(double at) => Put(drums, at, 0.3, t => Math.Sin(2 * Math.PI * (45 * t + 75 / 22.0 * (1 - Math.Exp(-22 * t)))) * Math.Exp(-13 * t) * 0.8
                                                         + 0.3 * Math.Sin(2 * Math.PI * 1100 * t) * Math.Exp(-140 * t));
        void Snare(double at, double level = 0.55)
        {
            var noise = Enumerable.Range(0, (int)(0.2 * Rate)).Select(_ => Noise()).ToArray();
            Put(drums, at, 0.2, t => level * (0.75 * noise[Math.Min(noise.Length - 1, (int)(t * Rate))] * Math.Exp(-18 * t) + 0.45 * Math.Sin(2 * Math.PI * 190 * t) * Math.Exp(-30 * t)));
        }
        void Hat(double at, double decay, double level)
        {
            var noise = Enumerable.Range(0, (int)(0.25 * Rate)).Select(_ => Noise()).ToArray();
            // (a crude high pass: each sample less the one before)
            Put(drums, at, 0.25, t => { var i = Math.Min(noise.Length - 1, (int)(t * Rate)); return level * (noise[i] - (i > 0 ? noise[i - 1] : 0)) * 0.5 * Math.Exp(-decay * t); });
        }
        for (var b = 0; b < Bars; b++)
        {
            var at = b * Bar;
            var fill = b == 7 || b == 15;
            foreach (var s in new[] { 0, 8, 10 }) Kick(at + s * Beat / 4);
            if (!fill) { Snare(at + Beat); Snare(at + 3 * Beat); }
            else { Snare(at + Beat); for (var s = 8; s < 16; s++) Snare(at + s * Beat / 4, 0.3 + 0.04 * (s - 8)); }
            for (var s = 0; s < 8; s++) Hat(at + s * Beat / 2, s == 7 && b % 4 == 3 ? 9 : 45, s % 2 == 0 ? 0.22 : 0.15);
            if (b == 0 || b == 8) Hat(at, 3, 0.5);
        }

        // the harmony, two bars a chord: E minor, C, G, D -- then E minor, C, D, B to turn back round
        var roots = new[] { 52, 52, 48, 48, 55, 55, 50, 50, 52, 52, 48, 48, 50, 50, 47, 47 };
        for (var b = 0; b < Bars; b++)
        {
            var root = roots[b];
            var at = b * Bar;
            // the bass in eighths, an octave under the chord, a little push on the last eighth
            // (its square was an octave under that again, 37 to 49 Hz, until 2026-12-13: with the kick it put 72% of the whole tune's
            // energy under 150 Hz, where a laptop's speakers play nothing and the limiter still makes room for it)
            for (var e = 0; e < 8; e++)
            {
                var note = root - 12 + (e == 7 && b % 2 == 1 ? 7 : 0);
                var hz = Hz(note);
                Put(bass, at + e * Beat / 2, Beat / 2 * 0.95, t => (0.6 * Saw(t, hz) + 0.4 * Square(t, hz)) * Math.Min(1, t / 0.004) * Math.Exp(-3 * t));
            }
            // the power chords: palm-muted eighths in the first half, ringing in the second (root, fifth, octave; two saws a little apart)
            var chord = new[] { root, root + 7, root + 12 };
            double Chord(double t, double decay) => chord.Sum(m => Saw(t, Hz(m) * 0.997) + Saw(t, Hz(m) * 1.003)) / 6 * Math.Min(1, t / 0.003) * Math.Exp(-decay * t);
            if (b < 8)
                for (var e = 0; e < 8; e++) Put(guitar, at + e * Beat / 2, 0.2, t => Chord(t, 14));
            else
            {
                Put(guitar, at, Bar * 0.98, t => Chord(t, 1.4));
                Put(guitar, at + 2.5 * Beat, 0.2, t => Chord(t, 14));
            }
        }
        // (the guitar driven: a soft clip, then the fizz taken off -- and its top taken off before the clip too: what the clip makes of
        // the chord's high harmonics lands past the rate's half and folds back)
        LowPass(guitar, 3600);
        for (var i = 0; i < n; i++) guitar[i] = Math.Tanh(3.2 * guitar[i]);

        // the lead's hook over the second half: (bar, eighth, note, eighths long)
        var hook = new (int Bar, int Eighth, int Note, int Len)[]
        {
            (8, 0, 76, 1), (8, 1, 76, 1), (8, 2, 79, 1), (8, 3, 83, 1), (8, 4, 81, 1), (8, 5, 79, 1), (8, 6, 76, 1), (8, 7, 74, 1),
            (9, 0, 76, 3), (9, 4, 71, 1), (9, 5, 74, 1), (9, 6, 76, 2),
            (10, 0, 72, 1), (10, 1, 72, 1), (10, 2, 76, 1), (10, 3, 79, 1), (10, 4, 78, 1), (10, 5, 76, 1), (10, 6, 72, 1), (10, 7, 71, 1),
            (11, 0, 72, 3), (11, 4, 67, 1), (11, 5, 71, 1), (11, 6, 72, 2),
            (12, 0, 74, 1), (12, 1, 74, 1), (12, 2, 78, 1), (12, 3, 81, 1), (12, 4, 79, 1), (12, 5, 78, 1), (12, 6, 74, 1), (12, 7, 72, 1),
            (13, 0, 74, 3), (13, 4, 69, 1), (13, 5, 72, 1), (13, 6, 74, 2),
            (14, 0, 71, 1), (14, 1, 75, 1), (14, 2, 78, 1), (14, 3, 83, 1), (14, 4, 81, 1), (14, 5, 78, 1), (14, 6, 75, 1), (14, 7, 71, 1),
            (15, 0, 78, 2), (15, 2, 83, 2), (15, 4, 81, 2), (15, 6, 78, 1), (15, 7, 75, 1),
        };
        foreach (var (bar, eighth, note, len) in hook)
        {
            var hz = Hz(note);
            var length = len * Beat / 2 * 0.92;
            Put(lead, bar * Bar + eighth * Beat / 2, length, t =>
            {
                // (a square with a little vibrato coming in on the long notes; a quick fade at its end)
                var vib = 1 + 0.006 * Math.Sin(2 * Math.PI * 5.5 * t) * Math.Min(1, t / 0.25);
                return (0.7 * Square(t, hz * vib) + 0.3 * Saw(t, hz * vib)) * Math.Min(1, t / 0.005) * Math.Min(1, (length - t) / 0.02);
            });
        }

        // the mix: each part's fizz and boom filtered (a one-pole low pass), levels, and a soft limit
        static void LowPass(double[] x, double hz)
        {
            var a = 1 - Math.Exp(-2 * Math.PI * hz / Rate);
            double y = 0;
            for (var pass = 0; pass < 2; pass++)
                for (var i = 0; i < x.Length; i++) { y += a * (x[i] - y); if (pass == 1) x[i] = y; }
        }
        LowPass(bass, 1300);
        LowPass(guitar, 2600);
        LowPass(lead, 3800);
        var mix = new double[n];
        for (var i = 0; i < n; i++) mix[i] = 0.75 * drums[i] + 0.34 * bass[i] + 0.38 * guitar[i] + 0.2 * lead[i];
        var peak = mix.Max(Math.Abs);
        for (var i = 0; i < n; i++) mix[i] = Math.Tanh(1.3 * mix[i] / peak) / Math.Tanh(1.3) * 0.92;
        return mix;
    }

    // ---- the crowd's cheer: about two and a half seconds of applause -- hundreds of claps, thick at first and thinning -- and a whistle or
    // two rising over it; 8-bit mono at 22,050 Hz, as the game's own samples. Its number in SAMPLES.HQR (-1: no SAMPLES.HQR)
    public static int InstallCheer(string gameDirectory)
    {
        var path = Path.Combine(gameDirectory, "SAMPLES.HQR");
        if (!File.Exists(path)) return -1;
        return Append(path, Cheer());
    }

    // ---- the board's sounds: a landing's clack, and a grind's scrape (looped while he is on a rail); their numbers in SAMPLES.HQR
    public static (int Land, int Grind) InstallBoard(string gameDirectory)
    {
        var path = Path.Combine(gameDirectory, "SAMPLES.HQR");
        if (!File.Exists(path)) return (-1, -1);
        return (Append(path, Land()), Append(path, Grind()));
    }
    // The park's samples by name, for listening to them outside the game (ScriptRoundTrip placesounds <folder>)
    public static IEnumerable<(string Name, byte[] Wav)> Samples() => new[] { ("skatepark_crowd_cheer", Cheer()), ("skatepark_board_landing", Land()), ("skatepark_board_grind_loop", Grind()) };
    // (a sample into SAMPLES.HQR: its number -- the same bytes already among its last 128 entries: that one's, nothing added)
    internal static int Append(string path, byte[] bytes)
    {
        var count = HqrArchive.CountEntries(path);
        var samples = HqrArchive.Open(path);
        for (var k = Math.Max(0, count - 128); k < count; k++)
            if (samples.IsValid(k) && samples.Read(k).AsSpan().SequenceEqual(bytes)) return k;
        HqrWriter.AppendToFile(path, bytes);
        return count;
    }
    // (a two-pole resonator's run over a signal: a ringing band round hz)
    internal static double[] Ring(double[] x, double hz, double q)
    {
        var w = 2 * Math.PI * hz / Rate;
        var r = Math.Exp(-w / (2 * q));
        double a1 = 2 * r * Math.Cos(w), a2 = -r * r, y1 = 0, y2 = 0;
        var y = new double[x.Length];
        for (var i = 0; i < x.Length; i++) { var v = (1 - r) * x[i] + a1 * y1 + a2 * y2; y2 = y1; y1 = v; y[i] = v; }
        return y;
    }
    // A landing: the deck's thud, the wood's knock and the tail's crack (about a third each: a bump alone is lost on small speakers)
    private static byte[] Land()
    {
        var n = (int)(0.26 * Rate);
        const double Burst = 0.012;
        var rng = new Random(74);
        var click = Enumerable.Range(0, n).Select(i => i < Burst * Rate ? (rng.NextDouble() * 2 - 1) * Math.Exp(-i / (Burst / 3 * Rate)) : 0).ToArray();
        // (the knock and the crack ring longer and the burst that starts them is quieter since 2026-12-13: the burst alone stood at the
        // sample's full height and the rest far under it -- its loudest tenth of a second measured -20 dB, with the game's quietest tenth
        // of its samples; -13 now, with its first peak pressed down below)
        double[] knock = Ring(click, 620, 14), crack = Ring(click, 1450, 18);
        var s = new double[n];
        for (var i = 0; i < n; i++)
        {
            var t = i / (double)Rate;
            s[i] = 0.6 * Math.Sin(2 * Math.PI * (70 * t + 50 / 30.0 * (1 - Math.Exp(-30 * t)))) * Math.Exp(-26 * t) + 0.3 * click[i] + 8 * knock[i] + 14 * crack[i];
        }
        // (and its first peak pressed down softly, so the rest stands nearer it)
        var peak = s.Max(Math.Abs);
        for (var i = 0; i < n; i++) s[i] = Math.Tanh(3 * s[i] / peak);
        return Wav8(s);
    }
    // A grind: noise through the rail's ringing bands, scraping unevenly; looped (its end faded into its start)
    private static byte[] Grind()
    {
        const double Length = 1.2, Fade = 0.15;
        var n = (int)(Length * Rate);
        var m = n + (int)(Fade * Rate);
        var rng = new Random(50);
        var noise = Enumerable.Range(0, m).Select(_ => rng.NextDouble() * 2 - 1).ToArray();
        // (the scrape's grain: its loudness wandering, now and then a catch)
        var level = new double[m];
        double g = 0.7;
        for (var i = 0; i < m; i++) { if (i % 220 == 0) g = Math.Clamp(g + (rng.NextDouble() - 0.5) * 0.5, 0.35, 1); level[i] = g; }
        var x = noise.Select((v, i) => v * level[i]).ToArray();
        double[] a = Ring(x, 2100, 18), b = Ring(x, 3450, 22), c = Ring(x, 5200, 14), d = Ring(x, 900, 6);
        var full = Enumerable.Range(0, m).Select(i => 1.6 * a[i] + 1.2 * b[i] + 0.8 * c[i] + 0.9 * d[i] + 0.08 * x[i]).ToArray();
        var s = new double[n];
        var fade = (int)(Fade * Rate);
        for (var i = 0; i < n; i++) s[i] = full[i];
        for (var i = 0; i < fade; i++) { var f = i / (double)fade; s[i] = full[i] * f + full[n + i] * (1 - f); }
        return Wav8(s, 0.75);
    }
    internal static byte[] Wav8(double[] s, double loud = 0.9)
    {
        var peak = s.Max(Math.Abs);
        var pcm = s.Select(v => (byte)Math.Round(128 + Math.Clamp(v / peak * loud, -1, 1) * 127)).ToArray();
        var wav = new MemoryStream();
        var w = new BinaryWriter(wav);
        w.Write("RIFF"u8); w.Write(36 + pcm.Length); w.Write("WAVE"u8);
        w.Write("fmt "u8); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(Rate); w.Write(Rate); w.Write((short)1); w.Write((short)8);
        w.Write("data"u8); w.Write(pcm.Length); w.Write(pcm);
        return wav.ToArray();
    }

    private static byte[] Cheer()
    {
        const double Length = 2.6;
        var n = (int)(Rate * Length);
        var s = new double[n];
        var rng = new Random(403);
        // the claps: a short burst of noise each, a little ring in it (its own pitch), more of them early
        for (var c = 0; c < 420; c++)
        {
            var at = Length * Math.Pow(rng.NextDouble(), 1.6) * 0.92;
            var ring = 700 + rng.NextDouble() * 1200;
            var level = 0.25 + rng.NextDouble() * 0.35;
            var i0 = (int)(at * Rate);
            for (var k = 0; k < (int)(0.03 * Rate) && i0 + k < n; k++)
            {
                var t = k / (double)Rate;
                s[i0 + k] += level * (rng.NextDouble() * 2 - 1) * (0.6 + 0.4 * Math.Sin(2 * Math.PI * ring * t)) * Math.Exp(-160 * t);
            }
        }
        // the whistles: a rise, a hold, a fall
        foreach (var (at, from, to) in new[] { (0.15, 1700.0, 2600.0), (0.9, 1900.0, 2900.0) })
        {
            double phase = 0;
            for (var k = 0; k < (int)(0.7 * Rate); k++)
            {
                var t = k / (double)Rate;
                var hz = t < 0.2 ? from + (to - from) * t / 0.2 : t < 0.5 ? to : to - (to - from) * 0.6 * (t - 0.5) / 0.2;
                phase += 2 * Math.PI * hz / Rate;
                var i = (int)(at * Rate) + k;
                if (i < n) s[i] += 0.12 * Math.Sin(phase) * Math.Min(1, t / 0.03) * Math.Min(1, (0.7 - t) / 0.05);
            }
        }
        // (the crowd's voices under the clapping: a roar, round 450 and 800 Hz, swelling and dying with it. 2026-12-13: claps and
        // whistles alone had 78% of their energy over 1.5 kHz -- thin and sharp beside the boxing crowd's cheer, 7%; the claps' ring is
        // lower too, and the whistles half as loud)
        {
            var voices = Enumerable.Range(0, n).Select(_ => rng.NextDouble() * 2 - 1).ToArray();
            double[] low = Ring(voices, 450, 2.5), high = Ring(voices, 800, 3);
            for (var i = 0; i < n; i++)
            {
                var t = i / (double)Rate;
                var swell = Math.Min(1, t / 0.15) * Math.Exp(-0.9 * t) * (1 + 0.2 * Math.Sin(2 * Math.PI * 2.3 * t) + 0.15 * Math.Sin(2 * Math.PI * 3.7 * t + 1));
                s[i] += (1.2 * low[i] + 2.4 * high[i]) * swell;
            }
        }
        // (a fade at its end; brought up to near full)
        for (var i = 0; i < n; i++) s[i] *= Math.Min(1, (n - i) / (0.4 * Rate));
        return Wav8(s);
    }
}

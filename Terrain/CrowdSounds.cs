namespace LBAAssembler.Terrain;

// A room full of people, made (the user, 2026-12-13: "Revisit all of the soundscapes, see which we can improve, or new sounds we can add" -- the ballroom's crowd murmur and
// its applause between rounds, Stella's room ambience): nobody's recording, and no words in it.
//   - Murmur: voices talking, each one a voice's own workings -- pulses at its pitch (a man's or a woman's, falling through a phrase,
//     each syllable a little off the last), rounded as a throat's are, through two formants that wander from syllable to syllable as a
//     mouth does between vowels; syllables in phrases, a pause between phrases while somebody else talks. No consonants and no vowel
//     held to: speech's rhythm and tune with nothing said. The sum with its top taken off -- voices across a room -- so it is dark, and
//     of many voices no one of which is followed. As a loop its end is faded into its start (a run past the end under the first seconds).
//   - Applause: hands clapping, each pair at its own pace (three to five claps a second, never quite even), its own pitch (cupped hands
//     low, flat ones higher) and loudness, starting within the first moments and giving up one by one.
// Both at 22,050 a second, as doubles for whoever mixes or writes them (Ballroom/BallroomMusic, PlaceSounds).
internal static class CrowdSounds
{
    public const int Rate = 22050;

    // `seconds` of `voices` talking; `pauseMost`: the longest pause between a voice's phrases, seconds (short: everybody at once);
    // `darkHz`: where its top is taken off; `loop`: its end joined to its start. Its RMS brought to 1.
    public static double[] Murmur(double seconds, int voices, int seed, double pauseMost, double darkHz, bool loop)
    {
        var n = (int)(seconds * Rate);
        var fade = loop ? Math.Min(n / 4, 3 * Rate) : 0;
        var total = n + fade;
        var sum = new double[total];
        var rng = new Random(seed);
        for (var v = 0; v < voices; v++) Voice(sum, rng, pauseMost);
        // (dark: two low passes, one after the other)
        var a = 1 - Math.Exp(-2 * Math.PI * darkHz / Rate);
        // (and nothing under 80 Hz: a throat's pulses all push one way, which a room's air doesn't keep)
        var under = 1 - Math.Exp(-2 * Math.PI * 80.0 / Rate);
        double l1 = 0, l2 = 0, still = 0;
        for (var i = 0; i < total; i++) { l1 += a * (sum[i] - l1); l2 += a * (l1 - l2); still += under * (l2 - still); sum[i] = l2 - still; }
        var x = new double[n];
        for (var i = 0; i < n; i++)
        {
            if (i < fade) { var k = i / (double)fade * Math.PI / 2; x[i] = sum[i] * Math.Sin(k) + sum[n + i] * Math.Cos(k); }
            else x[i] = sum[i];
        }
        var rms = Math.Sqrt(x.Sum(s => s * s) / Math.Max(1, n));
        if (rms > 1e-12) for (var i = 0; i < n; i++) x[i] /= rms;
        return x;
    }

    // One voice over the whole of `sum`, added to it
    private static void Voice(double[] sum, Random rng, double pauseMost)
    {
        var woman = rng.Next(5) < 2;
        var pitch = woman ? 170 + rng.NextDouble() * 60 : 92 + rng.NextDouble() * 45;
        var reach = woman ? 1.15 : 1.0;                       // (a shorter throat: its formants higher)
        var level = 0.55 + rng.NextDouble() * 0.6;            // (near and far)
        var glottis = 1 - Math.Exp(-2 * Math.PI * 650.0 / Rate);
        var glide = 1 - Math.Exp(-1.0 / (0.035 * Rate));      // (a mouth takes a moment between vowels)
        double phase = rng.NextDouble(), pending = 0, g1 = 0, g2 = 0;
        double f1 = 500, f2 = 1300, hz = pitch;
        double a1 = 0, a2 = 0, r1 = 0, b1 = 0, b2 = 0, r2 = 0;
        double y11 = 0, y12 = 0, y21 = 0, y22 = 0;
        var at = (int)(rng.NextDouble() * pauseMost * Rate);
        while (at < sum.Length)
        {
            // a phrase: its syllables, its pitch falling from first to last
            var syllables = 3 + rng.Next(8);
            double high = pitch * (1.06 + rng.NextDouble() * 0.12), low = pitch * (0.86 + rng.NextDouble() * 0.08);
            for (var s = 0; s < syllables && at < sum.Length; s++)
            {
                var length = (int)((0.11 + rng.NextDouble() * 0.15) * Rate);
                double toF1 = (280 + rng.NextDouble() * 440) * reach, toF2 = (850 + rng.NextDouble() * 900) * reach;
                var toHz = (high + (low - high) * s / Math.Max(1, syllables - 1)) * (0.95 + rng.NextDouble() * 0.1);
                var stress = 0.5 + rng.NextDouble() * 0.5;
                for (var k = 0; k < length && at + k < sum.Length; k++)
                {
                    f1 += glide * (toF1 - f1); f2 += glide * (toF2 - f2); hz += glide * (toHz - hz);
                    if (k % 32 == 0)
                    {
                        r1 = Math.Exp(-Math.PI * 90 / Rate); a1 = 2 * r1 * Math.Cos(2 * Math.PI * f1 / Rate); a2 = -r1 * r1;
                        r2 = Math.Exp(-Math.PI * 130 / Rate); b1 = 2 * r2 * Math.Cos(2 * Math.PI * f2 / Rate); b2 = -r2 * r2;
                    }
                    // (a pulse each period, put between the two samples it falls between)
                    var e = pending; pending = 0;
                    var step = hz / Rate;
                    phase += step;
                    if (phase >= 1) { phase -= 1; var since = phase / step; e += since; pending = 1 - since; }
                    g1 += glottis * (e - g1); g2 += glottis * (g1 - g2);
                    var u = (1 - r1) * g2 + a1 * y11 + a2 * y12; y12 = y11; y11 = u;
                    var w = (1 - r2) * g2 + b1 * y21 + b2 * y22; y22 = y21; y21 = w;
                    // (a syllable: opened and closed, no edge)
                    var open = Math.Sin(Math.PI * k / length);
                    sum[at + k] += level * stress * open * (u + 0.45 * w);
                }
                at += length + (int)(rng.NextDouble() * 0.04 * Rate);
            }
            at += (int)((0.35 + rng.NextDouble() * pauseMost) * Rate);
            g1 = g2 = y11 = y12 = y21 = y22 = pending = 0;
        }
    }

    // `seconds` of `hands` pairs of hands clapping, each pair's pitch between lowHz and highHz (gloved or cupped: low); the first start
    // at once and all of them within `gather` seconds, each gives up somewhere in the last `giveUp` of the whole (0.4: from 60% through
    // on). The loudest tenth of a second's RMS brought to 1.
    public static double[] Applause(double seconds, int hands, int seed, double lowHz, double highHz, double gather, double giveUp)
    {
        var n = (int)(seconds * Rate);
        var sum = new double[n];
        var rng = new Random(seed);
        for (var h = 0; h < hands; h++)
        {
            var start = h < 3 ? 0 : rng.NextDouble() * gather;
            var stop = seconds * (1 - giveUp * rng.NextDouble()) - 0.05;
            double pace = 3.2 + rng.NextDouble() * 1.7, level = 0.4 + rng.NextDouble() * 0.6;
            double hz = lowHz + rng.NextDouble() * (highHz - lowHz), q = 1.4 + rng.NextDouble() * 1.8;
            var claps = new double[n];
            for (var at = start; at < stop; at += (1 + (rng.NextDouble() - 0.5) * 0.16) / pace)
            {
                // (softer as its pair of hands gives up)
                var strength = level * (0.8 + rng.NextDouble() * 0.4) * Math.Min(1, (stop - at) / 0.5 + 0.25);
                var i0 = (int)(at * Rate);
                for (var k = 0; k < 400 && i0 + k < n; k++) claps[i0 + k] += strength * (rng.NextDouble() * 2 - 1) * Math.Exp(-k / 90.0);
            }
            var w = 2 * Math.PI * hz / Rate;
            var r = Math.Exp(-w / (2 * q));
            double c1 = 2 * r * Math.Cos(w), c2 = -r * r, y1 = 0, y2 = 0;
            for (var i = 0; i < n; i++) { var v = (1 - r) * claps[i] + c1 * y1 + c2 * y2; y2 = y1; y1 = v; sum[i] += v; }
        }
        var loud = Loudest(sum);
        if (loud > 1e-12) for (var i = 0; i < n; i++) sum[i] /= loud;
        return sum;
    }

    // The RMS of a sound's loudest tenth of a second
    public static double Loudest(double[] x)
    {
        var window = Math.Min(x.Length, Rate / 10);
        if (window == 0) return 0;
        double run = 0, most = 0;
        for (var i = 0; i < x.Length; i++)
        {
            run += x[i] * x[i];
            if (i >= window) run -= x[i - window] * x[i - window];
            if (i >= window - 1) most = Math.Max(most, run);
        }
        return Math.Sqrt(Math.Max(0, most) / window);
    }

    public static double Rms(double[] x) => x.Length == 0 ? 0 : Math.Sqrt(x.Sum(s => s * s) / x.Length);
}

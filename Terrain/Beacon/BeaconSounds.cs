using System.IO;
using LBAAssembler.Terrain.SkatePark;

namespace LBAAssembler.Terrain.Beacon;

// The flight school's sounds, made here, our own (8-bit mono at 22,050 Hz, as the game's own samples), added to SAMPLES.HQR and named
// to the engine in BEACON.TXT (RACEGLIDE.CPP glide_sounds=<flap> <hoop> <splash> <land> <wind>):
//   - a flap: the wings' clockwork -- a quick run of ratchet clicks as the spring lets go a notch -- and the beat of air under them;
//   - a hoop: a bright little bell as he goes through one;
//   - a splash: into the sea, the flight over;
//   - a landing: his feet on the deck's planks;
//   - the wind: air going by, looped while he flies.
internal static class BeaconSounds
{
    private const int Rate = ParkSounds.Rate;

    public static (int Flap, int Hoop, int Splash, int Land, int Wind) Install(string gameDirectory)
    {
        var path = Path.Combine(gameDirectory, "SAMPLES.HQR");
        if (!File.Exists(path)) return (-1, -1, -1, -1, -1);
        return (ParkSounds.Append(path, Flap()), ParkSounds.Append(path, Hoop()), ParkSounds.Append(path, Splash()), ParkSounds.Append(path, Land()),
                ParkSounds.Append(path, Wind()));
    }
    // By name, for listening to them outside the game (ScriptRoundTrip placesounds <folder>)
    public static IEnumerable<(string Name, byte[] Wav)> Samples() => new[]
    {
        ("beacon_wings_flap", Flap()), ("beacon_hoop_bell", Hoop()), ("beacon_splash", Splash()), ("beacon_deck_landing", Land()),
        ("beacon_wind_loop", Wind()),
    };

    private static double[] Noise(int n, int seed)
    {
        var rng = new Random(seed);
        return Enumerable.Range(0, n).Select(_ => rng.NextDouble() * 2 - 1).ToArray();
    }
    // (a one-pole low pass: the noise's hiss taken off)
    private static double[] Low(double[] x, double hz)
    {
        var a = Math.Exp(-2 * Math.PI * hz / Rate);
        var y = new double[x.Length];
        double v = 0;
        for (var i = 0; i < x.Length; i++) { v = (1 - a) * x[i] + a * v; y[i] = v; }
        return y;
    }

    // A flap: seven ratchet clicks in 90 ms (the spring's notch running down), and the wings' beat -- a swell of low air, up and gone in a
    // third of a second
    private static byte[] Flap()
    {
        var n = (int)(0.42 * Rate);
        var noise = Noise(n, 368);
        var clicks = new double[n];
        for (var c = 0; c < 7; c++)
        {
            var i0 = (int)((0.004 + c * 0.013) * Rate);
            for (var k = 0; k < (int)(0.004 * Rate) && i0 + k < n; k++) clicks[i0 + k] += noise[(i0 + k * 7) % n] * Math.Exp(-k / (0.0008 * Rate)) * (1 - c * 0.08);
        }
        double[] tick = ParkSounds.Ring(clicks, 3200, 10), tock = ParkSounds.Ring(clicks, 1800, 8);
        var air = Low(noise, 520);
        var s = new double[n];
        for (var i = 0; i < n; i++)
        {
            var t = i / (double)Rate;
            // the beat: up over 0.12 s, down by 0.4
            var swell = t < 0.12 ? Math.Sin(Math.PI / 2 * t / 0.12) : Math.Exp(-(t - 0.12) * 11);
            s[i] = 6 * tick[i] + 5 * tock[i] + 0.25 * clicks[i] + 5.5 * air[i] * swell * (0.8 + 0.2 * Math.Sin(2 * Math.PI * 9 * t));
        }
        return ParkSounds.Wav8(s, 0.85);
    }

    // A hoop: a small bell -- its partials a bell's (1, 2.76, 5.4, 8.9 times its note), the higher ones gone sooner -- struck twice, the
    // second a fifth up
    private static byte[] Hoop()
    {
        var n = (int)(0.9 * Rate);
        var s = new double[n];
        foreach (var (at, hz) in new[] { (0.0, 1320.0), (0.07, 1980.0) })
            for (var i = (int)(at * Rate); i < n; i++)
            {
                var t = i / (double)Rate - at;
                s[i] += Math.Sin(2 * Math.PI * hz * t) * Math.Exp(-t * 5.5)
                        + 0.5 * Math.Sin(2 * Math.PI * hz * 2.76 * t) * Math.Exp(-t * 11)
                        + 0.25 * Math.Sin(2 * Math.PI * hz * 5.4 * t) * Math.Exp(-t * 20)
                        + 0.12 * Math.Sin(2 * Math.PI * hz * 8.9 * t) * Math.Exp(-t * 34);
            }
        return ParkSounds.Wav8(s, 0.8);
    }

    // A splash: the hit (a burst of hiss), the water thrown up and falling back (a longer, darker wash), and a few bubbles' blips
    private static byte[] Splash()
    {
        var n = (int)(1.1 * Rate);
        var noise = Noise(n, 4);
        var dark = Low(noise, 900);
        var s = new double[n];
        for (var i = 0; i < n; i++)
        {
            var t = i / (double)Rate;
            s[i] = 0.9 * noise[i] * Math.Exp(-t * 18) + 3.2 * dark[i] * (t < 0.05 ? t / 0.05 : Math.Exp(-(t - 0.05) * 3.2));
        }
        var rng = new Random(16);
        for (var b = 0; b < 9; b++)
        {
            var at = 0.15 + rng.NextDouble() * 0.7;
            var hz = 500 + rng.NextDouble() * 700;
            for (var k = 0; k < (int)(0.05 * Rate); k++)
            {
                var i = (int)(at * Rate) + k;
                if (i >= n) break;
                var t = k / (double)Rate;
                s[i] += 0.35 * Math.Sin(2 * Math.PI * (hz * t + 900 * t * t)) * Math.Exp(-t * 60);   // (a bubble's pitch rises as it goes)
            }
        }
        return ParkSounds.Wav8(s, 0.85);
    }

    // A landing on the deck: a thud and the planks' knock
    private static byte[] Land()
    {
        var n = (int)(0.3 * Rate);
        var noise = Noise(n, 1570);
        var burst = noise.Select((v, i) => i < 0.01 * Rate ? v * Math.Exp(-i / (0.003 * Rate)) : 0).ToArray();
        double[] plank = ParkSounds.Ring(burst, 240, 9), knock = ParkSounds.Ring(burst, 760, 12);
        var s = new double[n];
        for (var i = 0; i < n; i++)
        {
            var t = i / (double)Rate;
            s[i] = 0.8 * Math.Sin(2 * Math.PI * (55 * t + 40 / 25.0 * (1 - Math.Exp(-25 * t)))) * Math.Exp(-t * 20) + 0.2 * burst[i] + 10 * plank[i] + 7 * knock[i];
        }
        var peak = s.Max(Math.Abs);
        for (var i = 0; i < n; i++) s[i] = Math.Tanh(2.5 * s[i] / peak);
        return ParkSounds.Wav8(s, 0.85);
    }

    // The wind: dark noise, its loudness and colour wandering slowly; 2.4 s, looped (its end faded into its start)
    private static byte[] Wind()
    {
        const double Length = 2.4, Fade = 0.4;
        var n = (int)(Length * Rate);
        var m = n + (int)(Fade * Rate);
        var noise = Noise(m, 3600);
        double[] low = Low(noise, 380), band = ParkSounds.Ring(noise, 700, 2);
        var full = new double[m];
        for (var i = 0; i < m; i++)
        {
            var t = i / (double)Rate;
            // (two slow swells that come round again at the loop's length: 1 and 2 times round in 2.4 s)
            var gust = 0.7 + 0.2 * Math.Sin(2 * Math.PI * t / Length) + 0.1 * Math.Sin(4 * Math.PI * t / Length + 1);
            full[i] = gust * (3 * low[i] + 0.25 * band[i]);
        }
        var s = new double[n];
        var fade = (int)(Fade * Rate);
        for (var i = 0; i < n; i++) s[i] = full[i];
        for (var i = 0; i < fade; i++) { var f = i / (double)fade; s[i] = full[i] * f + full[n + i] * (1 - f); }
        return ParkSounds.Wav8(s, 0.6);
    }
}

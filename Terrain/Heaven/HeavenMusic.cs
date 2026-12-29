using System.IO;

namespace LBAAssembler.Terrain.Heaven;

// The cloud's music (the user, 2026-12-12: "yes we need some dedicated music for the cloud"): a tune of our own for the cloud over the
// Elevator Platform where God sits -- slow, calm and bright, a little playful under it (he jokes). F major with the lydian's raised fourth
// (B natural over F: the floating, dreamy colour), 66 beats a minute in four, 24 bars (about 87 s), round and round:
//   - A (bars 1-8): the choir humming "ooh" on the chords -- F, G over F, F, G over F, D minor, B flat, G minor, C -- the harp rising through
//     each bar's chord in quavers, the celesta twinkling over them, a soft bell on the first beat;
//   - B (bars 9-16): the choir opens to "aah", a soprano sings the tune over it -- climbing to E flat (the lift out of the key), C's
//     suspension falling home;
//   - A' (bars 17-24): the tune again, higher, its B natural over F at the top; a harp glissando up at the phrase's end and the last bar,
//     the bell again, the celesta's last twinkle running up into the start.
// The voices: the choir (four voices a note a few cents apart, each a voice's harmonics shaped by its vowel's formants -- "ooh", "aah"
// -- vibrato coming in on held notes, breathed in and out slowly), the soprano (the same voice alone, "ooh", sweeter), the harp (harmonics
// dying away, the high ones first), the celesta (a struck bar: its fundamental, a little of its fourth harmonic, short), a bell (a church
// bell's partials, the hum under them, ringing long), the low strings under it all (a section, held). The whole in a big hall: a long reverb
// run over the loop twice, so its tail at the end rings on into its start.
// (2026-12-13, the buzz once the choir sings "aah": measured, it was the soprano, not the choir -- 1.5 to 4 kHz held 15.7% of the whole's
// energy (the ballroom's waltz: 5.4%), all but none of it hers: her "ooh"'s first formant (350 Hz) lies under every note she sings (520 to
// 990 Hz), so her note's own pitch came out as weak as its fourth harmonic up at the third formant -- a thin, nasal reed, not a voice.
// And that band's loudness fluttered 15 to 80 times a second, seven times more in the hall than dry (0.21 of its level against 0.03):
// her vibrato sweeps those strong high harmonics across the reverb's few echoes -- a real hall has thousands. So: she tunes her first
// formant up to her note, as sopranos do (TunedLevel), and the hall is sent the sound with its top taken off (HallSendHz) -- a hall's far
// echoes are dark anyway. After: 1.5 to 4 kHz holds 2.5% and flutters by 0.05 to 0.09 of its level, 7 to 8 dB lower: the flutter 15 dB
// down. (ScriptRoundTrip heavenmusic <folder> writes it to listen to.)
// Written as a WAV of the game folder's (mono, 22,050 a second), the cloud's music (RACEMOD.CPP scene_music=).
internal static class HeavenMusic
{
    public const string MusicFile = "HEAVEN.WAV";
    private const int Rate = 22050;
    private const double Beat = 60.0 / 66, Bar = 4 * Beat;
    private const int Bars = 24;

    private static double Hz(double midi) => 440.0 * Math.Pow(2, (midi - 69) / 12.0);

    public static bool Install(string gameDirectory)
    {
        try
        {
            var music = BuildMemo.Run("heaven music", Music);
            var pcm = new byte[music.Length * 2];
            for (var i = 0; i < music.Length; i++)
            {
                var v = (short)Math.Round(Math.Clamp(music[i], -1, 1) * 32000);
                pcm[i * 2] = (byte)v;
                pcm[i * 2 + 1] = (byte)(v >> 8);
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

    // ---- the score: the chords (from a beat, so many beats, the bass's note, the choir's four), the tune, the celesta's notes
    private sealed record Chord(int Bass, int[] Tones);
    private static readonly Chord F = new(41, new[] { 53, 57, 64, 72 }), GoverF = new(41, new[] { 55, 59, 62, 67 }),
        Dm9 = new(38, new[] { 53, 57, 60, 64 }), Bbmaj7 = new(46, new[] { 53, 57, 62, 70 }), Gm9 = new(43, new[] { 53, 58, 62, 69 }),
        C9sus = new(36, new[] { 53, 58, 62, 67 }), C9 = new(36, new[] { 52, 58, 62, 67 }), CoverBb = new(46, new[] { 52, 55, 60, 64 }),
        Am7 = new(45, new[] { 55, 60, 64, 69 }), Ebmaj7 = new(39, new[] { 51, 55, 62, 70 }), Csus = new(36, new[] { 53, 55, 60, 65 }),
        C = new(36, new[] { 52, 55, 60, 64 });
    private static readonly (double Beat, double Beats, Chord Chord)[] Chords = Build(new (int Bar, double At, Chord Chord)[]
    {
        (0, 0, F), (1, 0, GoverF), (2, 0, F), (3, 0, GoverF), (4, 0, Dm9), (5, 0, Bbmaj7), (6, 0, Gm9), (7, 0, C9sus),
        (8, 0, Bbmaj7), (9, 0, CoverBb), (10, 0, Am7), (11, 0, Dm9), (12, 0, Gm9), (13, 0, C9sus), (14, 0, Ebmaj7), (15, 0, Csus), (15, 2, C),
        (16, 0, F), (17, 0, GoverF), (18, 0, Am7), (19, 0, Dm9), (20, 0, Bbmaj7), (21, 0, Gm9), (22, 0, C9sus), (22, 2, C9), (23, 0, F),
    });
    private static (double, double, Chord)[] Build((int Bar, double At, Chord Chord)[] marks)
    {
        var at = marks.Select(m => m.Bar * 4 + m.At).ToArray();
        return marks.Select((m, i) => (at[i], (i + 1 < at.Length ? at[i + 1] : Bars * 4) - at[i], m.Chord)).ToArray();
    }
    // the soprano's tune (bar, beat, MIDI number, beats): B and A'
    private static readonly (int Bar, double Beat, int Note, double Beats)[] Tune =
    {
        (8, 0, 74, 2), (8, 2, 77, 1), (8, 3, 76, 1), (9, 0, 79, 3), (9, 3, 76, 1), (10, 0, 72, 2), (10, 2, 76, 2),
        (11, 0, 77, 1), (11, 1, 76, 1), (11, 2, 74, 2), (12, 0, 70, 2), (12, 2, 74, 1), (12, 3, 77, 1), (13, 0, 79, 3), (13, 3, 77, 1),
        (14, 0, 79, 2), (14, 2, 82, 2), (15, 0, 77, 2), (15, 2, 76, 2),
        (16, 0, 72, 1), (16, 1, 77, 1), (16, 2, 81, 2), (17, 0, 83, 2), (17, 2, 81, 1), (17, 3, 79, 1), (18, 0, 76, 3), (18, 3, 72, 1),
        (19, 0, 74, 2), (19, 2, 76, 1), (19, 3, 77, 1), (20, 0, 81, 2), (20, 2, 77, 2), (21, 0, 79, 1), (21, 1, 77, 1), (21, 2, 74, 2),
        (22, 0, 77, 2), (22, 2, 76, 2), (23, 0, 77, 4),
    };
    // the celesta's twinkles (bar, beat, MIDI number)
    private static readonly (int Bar, double Beat, int Note)[] Celesta =
    {
        (0, 1, 81), (0, 1.5, 84), (0, 2, 88), (1, 1, 83), (1, 1.5, 86), (1, 2, 91), (2, 2.5, 88), (2, 3, 84),
        (3, 1, 86), (3, 1.5, 83), (3, 2, 79), (4, 2, 88), (4, 2.5, 89), (5, 1, 86), (5, 2, 81), (6, 1.5, 82), (6, 2, 86), (6, 2.5, 93),
        (7, 3, 91), (9, 3.5, 88), (11, 3.5, 88), (14, 3, 91), (14, 3.5, 94), (15, 3.5, 88), (17, 3.5, 95), (19, 3.5, 89),
        (23, 1, 84), (23, 1.5, 89), (23, 2, 93), (23, 2.5, 96),
    };
    // the harp's glissandos: from the bar's beat, up the key's scale (F G A B C D E -- the lydian's), so many notes over so many beats
    private static readonly (int Bar, double Beat, int From, int Notes, double Beats)[] Glissandos = { (15, 2, 60, 14, 2), (23, 2, 65, 14, 2) };
    private static readonly int[] Scale = { 0, 2, 4, 6, 7, 9, 11 };   // (from F)

    // ---- a voice's sound: its harmonics shaped by its vowel's formants (frequency, level in dB, bandwidth), the voice's source falling
    // off by its harmonic -- one cycle for each pitch, read at that pitch
    private sealed record Vowel((double Hz, double Db, double Width)[] Formants);
    private static readonly Vowel Ooh = new(new[] { (350.0, 0.0, 50.0), (600.0, -20.0, 60.0), (2700.0, -17.0, 170.0), (2900.0, -14.0, 180.0), (3300.0, -26.0, 200.0) });
    private static readonly Vowel Aah = new(new[] { (800.0, 0.0, 80.0), (1150.0, -6.0, 90.0), (2800.0, -24.0, 120.0), (3500.0, -30.0, 130.0), (4950.0, -50.0, 140.0) });
    private const int TableSize = 4096;
    // (a soprano's note is above her vowel's first formant, where the formant gives it next to nothing: she opens her mouth till the
    // formant sits on the note -- `tuned`: a peak of the first formant's width on the note itself, this high beside the vowel's own (1))
    private const double TunedLevel = 0.03;
    [BuildMemo.Scratch] private static readonly Dictionary<(int, Vowel, bool), double[]> Voices = new();
    private static double[] VoiceTable(int midi, Vowel vowel, bool tuned = false)
    {
        if (Voices.TryGetValue((midi, vowel, tuned), out var have)) return have;
        var f0 = Hz(midi);
        var t = new double[TableSize];
        for (var k = 1; k * f0 < 9000 && k < TableSize / 2; k++)
        {
            var f = k * f0;
            // (each formant's peak with a skirt twice its width, a floor under them: the voice's own body)
            var env = 0.015 + vowel.Formants.Sum(p => Math.Pow(10, p.Db / 20) / (1 + Math.Pow((f - p.Hz) / p.Width, 2)));
            if (tuned && f0 > vowel.Formants[0].Hz) env += TunedLevel / (1 + Math.Pow((f - f0) / vowel.Formants[0].Width, 2));
            var a = env / Math.Pow(k, 1.2);
            for (var i = 0; i < TableSize; i++) t[i] += a * Math.Sin(2 * Math.PI * k * i / TableSize);
        }
        var peak = t.Max(Math.Abs);
        for (var i = 0; i < TableSize; i++) t[i] /= peak;
        return Voices[(midi, vowel, tuned)] = t;
    }
    private static double Read(double[] table, double phase)
    {
        var p = (phase - Math.Floor(phase)) * TableSize;
        var i = (int)p;
        var f = p - i;
        return table[i] * (1 - f) + table[(i + 1) % TableSize] * f;
    }

    private static double[] Music()
    {
        var n = (int)(Rate * Bar * Bars);
        var mix = new double[n];
        // (a sound into the mix from `at` seconds, `length` long, wrapped round to the start: its tail rings on across the seam)
        void Put(double at, double length, double level, Func<double, double> voice)
        {
            var i0 = (int)(at * Rate);
            var count = (int)(length * Rate);
            for (var k = 0; k < count; k++) mix[(i0 + k) % n] += level * voice(k / (double)Rate);
        }
        var rng = new Random(406);
        // (an envelope: in over `attack`, out over `release` before `length`, a slow swell to the middle)
        static double Env(double t, double length, double attack, double release)
        {
            var a = Math.Min(1, t / attack);
            var r = Math.Clamp((length - t) / release, 0, 1);
            return a * a * (3 - 2 * a) * r * r * (3 - 2 * r);
        }

        // A sung note: `voices` voices a few cents apart (a choir's part, or one singer), each its own vibrato and its own start in the
        // cycle, the vibrato coming in after the note has begun
        Func<double, double> Sung(int midi, Vowel vowel, double length, int voices, double spread, double attack, double release, double vib, bool tuned = false)
        {
            var table = VoiceTable(midi, vowel, tuned);
            var hz = Hz(midi);
            var parts = Enumerable.Range(0, voices).Select(v => (
                F: hz * Math.Pow(2, (voices == 1 ? 0 : spread * (2.0 * v / (voices - 1) - 1) + (rng.NextDouble() - 0.5) * 2) / 1200),
                Rate: 4.6 + rng.NextDouble() * 1.2, Start: rng.NextDouble(), Wobble: rng.NextDouble() * 6)).ToArray();
            return t =>
            {
                var depth = 0.0035 * vib * Math.Clamp((t - 0.35) / 0.6, 0, 1);
                var v = 0.0;
                foreach (var p in parts)
                {
                    var phase = p.Start + p.F * t + p.F * depth * (1 - Math.Cos(2 * Math.PI * p.Rate * t)) / (2 * Math.PI * p.Rate);
                    v += Read(table, phase) * (0.9 + 0.1 * Math.Sin(2 * Math.PI * 0.37 * t + p.Wobble));
                }
                return v / voices * Env(t, length, attack, release) * (0.88 + 0.12 * Math.Sin(Math.PI * Math.Clamp(t / length, 0, 1)));
            };
        }
        // A plucked note (the harp's): harmonics dying away, the high ones first
        static double Pluck(double t, double hz, double decay, int harmonics, double bright)
        {
            var v = 0.0;
            for (var k = 1; k <= harmonics && k * hz < 10000; k++)
                v += Math.Pow(bright, k - 1) / k * Math.Sin(2 * Math.PI * hz * k * t) * Math.Exp(-t * decay * (1 + 0.6 * (k - 1)));
            return v * Math.Min(1, t / 0.004);
        }
        // The celesta: a struck bar -- its fundamental ringing, its fourth harmonic brighter and shorter, a tick at the strike
        static double Celeste(double t, double hz) =>
            (Math.Sin(2 * Math.PI * hz * t) * Math.Exp(-t * 2.2) + 0.28 * Math.Sin(2 * Math.PI * hz * 4 * t) * Math.Exp(-t * 7)
             + 0.08 * Math.Sin(2 * Math.PI * hz * 2 * t) * Math.Exp(-t * 5)) * Math.Min(1, t / 0.002);
        // A bell: a church bell's partials (the hum an octave under, the minor third, the fifth, the octave and over), ringing long, the
        // high ones dying first
        static double Bell(double t, double hz)
        {
            (double Ratio, double Level, double Decay)[] partials =
                { (0.5, 0.6, 0.35), (1.0, 1.0, 0.55), (1.19, 0.5, 0.8), (1.5, 0.35, 1.0), (2.0, 0.4, 1.3), (2.52, 0.18, 2.0), (3.0, 0.12, 2.6) };
            var v = 0.0;
            foreach (var (ratio, level, decay) in partials) v += level * Math.Sin(2 * Math.PI * hz * ratio * t) * Math.Exp(-t * decay);
            return v * Math.Min(1, t / 0.003) / 2.2;
        }
        // The low strings: a sawtooth's harmonics rolled off, a section of three a little apart, breathed in slowly
        var strings = new double[TableSize];
        for (var k = 1; k <= 14; k++)
            for (var i = 0; i < TableSize; i++) strings[i] += 1.0 / k * Math.Exp(-0.25 * k) * Math.Sin(2 * Math.PI * k * i / TableSize);
        var sPeak = strings.Max(Math.Abs);
        for (var i = 0; i < TableSize; i++) strings[i] /= sPeak;
        Func<double, double> Low(int midi, double length)
        {
            var hz = Hz(midi);
            return t =>
            {
                var v = 0.0;
                foreach (var cents in new[] { -5.0, 0.0, 6.0 }) v += Read(strings, hz * Math.Pow(2, cents / 1200) * t + cents * 0.01);
                return v / 3 * Env(t, length, 0.7, 1.0);
            };
        }

        // ---- the parts
        foreach (var (beat, beats, chord) in Chords)
        {
            var at = beat * Beat;
            var length = beats * Beat;
            var bar = (int)(beat / 4);
            var section = bar < 8 ? 0 : bar < 16 ? 1 : 2;
            // the choir: "ooh" in A, "aah" after; held over the chord, breathed into the next
            var vowel = section == 0 ? Ooh : Aah;
            foreach (var m in chord.Tones)
                Put(at, length + 1.2, section == 0 ? 0.11 : 0.13, Sung(m, vowel, length + 1.0, 4, 9, 0.6, 1.1, 0.8));
            // the low strings: the bass's note and its octave, held
            Put(at, length + 1.2, 0.13, Low(chord.Bass, length + 1.0));
            Put(at, length + 1.2, 0.07, Low(chord.Bass + 12, length + 1.0));
            // the harp: up the chord in quavers (its tones and an octave over, from the choir's lowest), one rising line a bar
            var tones = chord.Tones.Concat(chord.Tones.Select(t => t + 12)).Distinct().OrderBy(t => t).ToArray();
            for (var q = 0; q < beats * 2; q++)
            {
                var hz = Hz(tones[q % tones.Length] + (q >= tones.Length ? 12 : 0));
                Put(at + q * Beat / 2, 2.6, 0.075, t => Pluck(t, hz, 1.25, 7, 0.55));
            }
        }
        // the bell: the first beat of A and of A' (F, softly), and at B a low B flat
        foreach (var (bar, midi) in new[] { (0, 65), (8, 58), (16, 65) })
        {
            var hz = Hz(midi);
            Put(bar * Bar, 7.0, 0.16, t => Bell(t, hz));
        }
        // the celesta
        foreach (var (bar, beat, note) in Celesta)
        {
            var hz = Hz(note);
            Put(bar * Bar + beat * Beat, 2.4, 0.11, t => Celeste(t, hz));
        }
        // the harp's glissandos
        foreach (var (bar, beat, from, notes, beats) in Glissandos)
        {
            // (the key's notes from `from` up: those whose place above F is one of the scale's)
            var run = Enumerable.Range(from, 48).Where(m => Scale.Contains(((m - 65) % 12 + 12) % 12)).Take(notes).ToArray();
            for (var s = 0; s < run.Length; s++)
            {
                var hz = Hz(run[s]);
                Put(bar * Bar + (beat + s * beats / notes) * Beat, 2.2, 0.07, t => Pluck(t, hz, 1.4, 6, 0.6));
            }
        }
        // the soprano: the tune, alone, "ooh" (her formant tuned to her note: VoiceTable) -- a second voice under her at two fifths of
        // her level for warmth
        foreach (var (bar, beat, note, beats) in Tune)
        {
            var at = bar * Bar + beat * Beat;
            var length = beats * Beat * 0.98;
            Put(at, length + 0.6, 0.22, Sung(note, Ooh, length + 0.45, 1, 0, beats > 1 ? 0.12 : 0.07, 0.35, 1.3, tuned: true));
            Put(at, length + 0.6, 0.09, Sung(note, Aah, length + 0.45, 2, 6, beats > 1 ? 0.15 : 0.09, 0.35, 0.9));
        }

        // ---- the hall: a long reverb over the loop twice (the second pass kept: its tail at the end has rung on into its start); what
        // it is sent has its top taken off first (two one-pole low passes at HallSendHz): the voices' high harmonics, wavering with their
        // vibrato, flutter in so few echoes -- the grain of the buzz -- and stay out of the hall
        const double HallSendHz = 800;
        int[] combs = { 1116 / 2, 1188 / 2, 1277 / 2, 1356 / 2, 1422 / 2, 1491 / 2, 1557 / 2 + 1, 1617 / 2 };
        int[] passes = { 556 / 2, 441 / 2 + 1, 341 / 2, 225 / 2 + 1 };
        var wet = new double[n];
        var buffers = combs.Select(c => new double[c]).ToArray();
        var lows = new double[combs.Length];
        var apBuffers = passes.Select(p => new double[p]).ToArray();
        var positions = new int[combs.Length];
        var apPositions = new int[passes.Length];
        var sendStep = 1 - Math.Exp(-2 * Math.PI * HallSendHz / Rate);
        double send1 = 0, send2 = 0;
        for (var pass = 0; pass < 2; pass++)
            for (var i = 0; i < n; i++)
            {
                send1 += sendStep * (mix[i] - send1);
                send2 += sendStep * (send1 - send2);
                var input = send2 * 0.16;
                var sum = 0.0;
                for (var c = 0; c < combs.Length; c++)
                {
                    var buf = buffers[c];
                    var y = buf[positions[c]];
                    lows[c] = y * 0.6 + lows[c] * 0.4;
                    buf[positions[c]] = input + lows[c] * 0.87;
                    positions[c] = (positions[c] + 1) % buf.Length;
                    sum += y;
                }
                for (var a = 0; a < passes.Length; a++)
                {
                    var buf = apBuffers[a];
                    var y = buf[apPositions[a]];
                    buf[apPositions[a]] = sum + y * 0.5;
                    apPositions[a] = (apPositions[a] + 1) % buf.Length;
                    sum = y - sum;
                }
                if (pass == 1) wet[i] = sum;
            }
        var result = new double[n];
        for (var i = 0; i < n; i++) result[i] = mix[i] * 0.75 + wet[i] * 0.45;
        // (a gentle low pass over the whole -- the synthesis's edge off -- warmed on the loop's last second first, so its start carries on
        // from its end: no click at the seam; the level brought up to just under full, softly limited)
        var lp = 0.0;
        for (var i = n - Rate; i < n; i++) lp += (result[i] - lp) * 0.7;
        for (var i = 0; i < n; i++) { lp += (result[i] - lp) * 0.7; result[i] = lp; }
        var peak = result.Max(Math.Abs);
        for (var i = 0; i < n; i++) result[i] = Math.Tanh(result[i] / peak * 1.4) * 0.88;
        return result;
    }
}

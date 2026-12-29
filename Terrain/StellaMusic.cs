using System.IO;

namespace LBAAssembler.Terrain;

// Stella Entities' music (the user, 2026-12-14: "Need to add music to Stellla's there currently isn't any"): the club under the Emerald
// Moon's reactor had Rick's bar's header's music, the game's 23, and nothing was heard. A lounge groove of our own for a dim club with its
// dancers -- late at night, slow and sultry. C minor, 90 beats a minute in four, swung (an off-beat quaver falls at SwingAt of its beat),
// 28 bars (74.7 s), round and round:
//   - the vamp (bars 1-4): C minor 9 to A flat major 9 and back, the bass two to the bar with a pickup into each, the vibraphone's few
//     notes over it, the sax's pickup at its end;
//   - A (bars 5-12): the sax's tune -- up to the minor third and held, falling back -- over C minor 9, F minor 9, A flat major 9, D flat 9
//     (sharp eleven) home to C minor, D half-diminished and G7 (flat nine) at its end; the vibraphone answers in its rests; the bass walks;
//   - B, the bridge (bars 13-20): down the circle of fifths -- F minor 9, B flat 13, E flat major 9, A flat major 9, D half-diminished,
//     G7 -- to C minor, A flat 7 and G7; the tune higher, its top A flat over D half-diminished;
//   - A' (bars 21-28): the tune again, climbing to B flat over A flat major 9 at its end; the vibraphone's turnaround over D
//     half-diminished and G7 runs back into the vamp.
// The parts (each note made alone, then laid in at its time, wrapped round the loop's end -- a tail rings on into the start):
//   - the sax: one line, one oscillator through each phrase -- its harmonics (a soft, breathy alto: the fundamental strong, a formant
//     round 1 kHz, brighter as it gets louder) under 8.8 kHz, breath noise in it (more as a phrase starts), each phrase scooped up into
//     from under, slurred notes glided between and tongued, vibrato coming in on held notes, a long note swelling, two phrases' ends
//     falling off; laid back a little behind the beat;
//   - the bass: an upright's, plucked -- its harmonics dying away, the high ones first, a little sharp at the pluck, the thump of the
//     finger; walking quarters through A and B, a dead note now and then;
//   - the electric piano: a Rhodes's -- its tone's few harmonics (the second more for a harder note), a bell's ping at the strike,
//     the note held then damped -- four notes a chord, voiced without the root (the bass has it) and led into the next by step, rolled
//     from the bottom; comping on the swung "and"s, some chords pushed early; its tremolo three times a beat;
//   - the vibraphone: a struck bar's three partials (1, 4, 9.9), the mallet's tick, its motor's slow tremolo, damped as the next is struck;
//   - the drums, brushes: the left hand's sweep (noise, its swell into 2 and 4), the right hand's taps in the ride's pattern with
//     ghost notes and a triplet into each section, the hi-hat's foot on 2 and 4, the bass drum feathered on every beat.
// The whole in a small room (eight combs, four all-passes, run over the loop twice: its tail at the end rings on into its start; sent
// its parts with their top taken off over 2.5 kHz, a dim room's echoes being dark). Its all-passes are the ballroom's and the cloud's,
// Freeverb's, which aren't quite all-pass: each gives back some 2.3 times the power it is sent, the four some 15 dB -- so the room is
// mixed in at a quarter, its tail some 10 dB under the parts from 300 Hz to 2 kHz, 20 dB over that (measured; mixed in at 0.55 it was
// 2.4 dB under them, a wash). Then a high pass under the bass, a limiter that looks ahead (its gain worked out round the loop too) -- the
// level the ballroom's waltz's (an RMS of TargetRms, peaks under Ceiling). Written as a WAV of the game folder's (mono, 22,050 a second), the club's music
// (RACEMOD.CPP scene_music=). The patrons' murmur, the glasses and the hands of the scene's own ambient slots (PlaceSounds' Club, one
// now and then) play over it. ScriptRoundTrip stellamusic <folder> [stems] writes it, and each part alone with "stems", to listen to.
internal static class StellaMusic
{
    public const string MusicFile = "STELLA.WAV";
    private const int Rate = 22050;
    private const double Tempo = 90, Beat = 60.0 / Tempo, SwingAt = 0.63;
    private const int Bars = 28;
    private static readonly int Samples = (int)Math.Round(Bars * 4 * Beat * Rate);
    private const double TargetRms = 0.162, Ceiling = 0.72;

    public static bool Install(string gameDirectory) => Ballroom.BallroomMusic.Write(Path.Combine(gameDirectory, MusicFile), BuildMemo.Run("stella music", () => Render()));

    private static double Hz(double midi) => 440.0 * Math.Pow(2, (midi - 69) / 12.0);
    // (a bar's beat as seconds from the loop's start, its off-beat quavers swung; a beat past the bar's four runs on into the next)
    private static double Time(int bar, double beat)
    {
        var b = bar * 4 + beat;
        var whole = Math.Floor(b + 1e-9);
        return (Math.Abs(b - whole - 0.5) < 1e-6 ? whole + SwingAt : b) * Beat;
    }
    private static int Section(int bar) => bar < 4 ? 0 : bar is >= 12 and < 20 ? 2 : 1;

    // ---- the score
    // the electric piano's voicings (no root: the bass has it), each led into the next by step
    private static readonly int[] Cm9 = { 55, 58, 62, 63 }, Fm9 = { 55, 56, 60, 63 }, Fm9Up = { 56, 60, 63, 67 }, Abmaj9 = { 55, 58, 60, 63 },
        Db9 = { 55, 59, 63, 65 }, Dm7b5 = { 56, 60, 62, 65 }, G7b9 = { 56, 59, 63, 65 }, Bb13 = { 56, 60, 62, 67 }, Ebmaj9 = { 55, 58, 62, 65 },
        Ab7 = { 56, 60, 63, 66 };
    // its comping: from a bar's beat, a voicing, so many beats, how hard
    private static readonly (int Bar, double Beat, int[] Keys, double Beats, double Vel)[] Comping = Comp();
    private static (int, double, int[], double, double)[] Comp()
    {
        var list = new List<(int, double, int[], double, double)>();
        for (var b = 0; b < 3; b++) { var c = b == 1 ? Abmaj9 : Cm9; list.Add((b, 0, c, 2.4, 0.66)); list.Add((b, 2.5, c, 1.4, 0.44)); }
        list.Add((3, 0, Abmaj9, 1.9, 0.62)); list.Add((3, 2, G7b9, 1.9, 0.6));
        foreach (var a in new[] { 4, 20 })
        {
            list.Add((a, 0, Cm9, 1.2, 0.7)); list.Add((a, 1.5, Cm9, 2.3, 0.54));
            list.Add((a + 1, 0, Fm9, 1.2, 0.66)); list.Add((a + 1, 1.5, Fm9, 2.3, 0.52));
            list.Add((a + 2, 0, Cm9, 0.8, 0.64)); list.Add((a + 2, 1.5, Cm9, 0.9, 0.5)); list.Add((a + 2, 2.5, Cm9, 1.4, 0.55));
            // (A flat major pushed in early, on the "and" of four)
            list.Add((a + 3, 0, Fm9, 1.2, 0.66)); list.Add((a + 3, 1.5, Fm9, 1.8, 0.5)); list.Add((a + 3, 3.5, Abmaj9, 1.9, 0.62));
            list.Add((a + 4, 2, Abmaj9, 1.9, 0.5));
            list.Add((a + 5, 0, Db9, 1.2, 0.68)); list.Add((a + 5, 1.5, Db9, 2.3, 0.56));
            list.Add((a + 6, 0, Cm9, 1.4, 0.64)); list.Add((a + 6, 2.5, Cm9, 1.4, 0.5));
            list.Add((a + 7, 0, Dm7b5, 1.4, 0.62)); list.Add((a + 7, 2, G7b9, a == 4 ? 1.4 : 1.9, 0.62));
            // (the bridge's F minor pushed in early)
            if (a == 4) list.Add((a + 7, 3.5, Fm9Up, 2.0, 0.6));
        }
        list.Add((12, 2, Fm9Up, 1.9, 0.5));
        list.Add((13, 0, Bb13, 2.3, 0.68)); list.Add((13, 2.5, Bb13, 1.4, 0.5));
        list.Add((14, 0, Ebmaj9, 2.3, 0.66)); list.Add((14, 2.5, Ebmaj9, 0.9, 0.46)); list.Add((14, 3.5, Abmaj9, 1.9, 0.6));
        list.Add((15, 2, Abmaj9, 1.9, 0.5));
        list.Add((16, 0, Dm7b5, 1.2, 0.7)); list.Add((16, 1.5, Dm7b5, 2.3, 0.56));
        list.Add((17, 0, G7b9, 1.2, 0.7)); list.Add((17, 1.5, G7b9, 1.2, 0.54)); list.Add((17, 3, G7b9, 0.9, 0.5));
        list.Add((18, 0, Cm9, 2.4, 0.66)); list.Add((18, 2.5, Cm9, 1.4, 0.5));
        list.Add((19, 0, Ab7, 1.4, 0.62)); list.Add((19, 2, G7b9, 1.9, 0.64));
        return list.ToArray();
    }

    // the bass: the vamp's (bar, beat, MIDI number, beats), then a bar's four walking quarters from bar 5 on; its dead notes (a muted
    // pluck on a swung "and")
    private static readonly (int Bar, double Beat, int Midi, double Beats)[] BassVamp =
    {
        (0, 0, 36, 1.9), (0, 2, 43, 1.4), (0, 3.5, 33, 0.45),
        (1, 0, 32, 1.9), (1, 2, 39, 1.4), (1, 3.5, 35, 0.45),
        (2, 0, 36, 1.9), (2, 2, 31, 1.4), (2, 3.5, 33, 0.45),
        (3, 0, 32, 1.9), (3, 2, 43, 0.9), (3, 3, 37, 0.9),
    };
    private static readonly int[][] Walk =
    {
        new[] { 36, 39, 43, 42 }, new[] { 41, 44, 39, 37 }, new[] { 36, 38, 39, 40 }, new[] { 41, 36, 34, 33 },     // A
        new[] { 32, 36, 39, 38 }, new[] { 37, 41, 44, 37 }, new[] { 36, 43, 41, 39 }, new[] { 38, 41, 43, 42 },
        new[] { 41, 39, 36, 35 }, new[] { 34, 38, 41, 40 }, new[] { 39, 43, 46, 45 }, new[] { 44, 39, 36, 37 },     // B
        new[] { 38, 36, 34, 32 }, new[] { 31, 35, 38, 37 }, new[] { 36, 39, 34, 33 }, new[] { 32, 39, 31, 37 },
        new[] { 36, 43, 39, 40 }, new[] { 41, 36, 39, 37 }, new[] { 36, 34, 38, 40 }, new[] { 41, 39, 36, 33 },     // A'
        new[] { 32, 39, 43, 38 }, new[] { 37, 44, 41, 35 }, new[] { 36, 43, 39, 37 }, new[] { 38, 44, 43, 37 },
    };
    private static readonly (int Bar, double Beat)[] Dead = { (5, 3.5), (9, 1.5), (13, 2.5), (15, 1.5), (17, 2.5), (21, 3.5), (23, 1.5), (25, 2.5) };

    // the sax's tune: (bar, beat, MIDI number, beats); Fall: the phrase's end falls off; Bend: scooped (or smeared up to) from further under
    private sealed record Note(int Bar, double Beat, int Midi, double Beats, bool Fall = false, bool Bend = false);
    private static readonly Note[] Tune =
    {
        new(3, 2.5, 67, .5), new(3, 3, 71, .5), new(3, 3.5, 72, .5),
        // A
        new(4, 0, 75, 2.5), new(4, 2.5, 74, .5), new(4, 3, 72, 1),
        new(5, 0, 70, 1), new(5, 1, 68, 1.5),
        new(6, .5, 67, .5), new(6, 1, 70, .5), new(6, 1.5, 72, .5), new(6, 2, 74, 1.5), new(6, 3.5, 77, .5),
        new(7, 0, 79, 1.5), new(7, 1.5, 77, .5), new(7, 2, 75, .5), new(7, 2.5, 72, 1),
        new(8, .5, 72, .5), new(8, 1, 75, 1), new(8, 2, 79, 2),
        new(9, 0, 80, 1), new(9, 1, 79, .5), new(9, 1.5, 77, .5), new(9, 2, 75, 2),
        new(10, 0, 74, 1), new(10, 1, 72, 2, Fall: true),
        new(11, 2.5, 68, .5), new(11, 3, 72, .5), new(11, 3.5, 75, .5),
        // B
        new(12, 0, 80, 2, Bend: true), new(12, 2, 79, .5), new(12, 2.5, 77, .5), new(12, 3, 75, 1),
        new(13, 0, 74, 2.5),
        new(14, 0, 79, 2), new(14, 2, 77, .5), new(14, 2.5, 75, .5), new(14, 3, 74, 1),
        new(15, 0, 72, 2.5),
        new(16, 0, 77, 1), new(16, 1, 80, 1.5), new(16, 2.5, 79, .5), new(16, 3, 77, 1),
        new(17, 0, 75, 1.5), new(17, 1.5, 74, .5), new(17, 2, 71, 1), new(17, 3, 74, .5), new(17, 3.5, 77, .5),
        new(18, 0, 75, 3, Fall: true),
        new(19, 2.5, 67, .5), new(19, 3, 71, .5), new(19, 3.5, 72, .5),
        // A'
        new(20, 0, 75, 2.5, Bend: true), new(20, 2.5, 74, .5), new(20, 3, 72, 1),
        new(21, 0, 70, 1), new(21, 1, 68, 1.5),
        new(22, .5, 67, .5), new(22, 1, 70, .5), new(22, 1.5, 72, .5), new(22, 2, 74, 1.5), new(22, 3.5, 77, .5),
        new(23, 0, 79, 1.5), new(23, 1.5, 77, .5), new(23, 2, 75, .5), new(23, 2.5, 72, 1),
        new(24, 0, 79, 1.5), new(24, 1.5, 80, .5), new(24, 2, 82, 1), new(24, 3, 79, 1),
        new(25, 0, 80, 1.5), new(25, 1.5, 79, .5), new(25, 2, 77, .5), new(25, 2.5, 75, .5), new(25, 3, 77, 1),
        new(26, 0, 75, 1), new(26, 1, 74, .5), new(26, 1.5, 72, 2.5),
    };

    // the vibraphone: its few notes in the vamp, its answers in the tune's rests, the turnaround back into the vamp (bar, beat, MIDI, beats)
    private static readonly (int Bar, double Beat, int Midi, double Beats)[] Vibes =
    {
        (0, 0, 75, 1.5), (1, 2.5, 79, .5), (1, 3, 84, .5), (2, 0, 82, 1), (2, 1, 79, .5), (2, 1.5, 74, 1.5),
        (5, 2.5, 75, .5), (5, 3, 79, .5), (5, 3.5, 84, 1),
        (10, 3, 79, .5), (10, 3.5, 82, .5), (11, 0, 84, 1), (11, 1, 80, .5), (11, 1.5, 77, 1),
        (13, 2.5, 79, .5), (13, 3, 77, .5), (13, 3.5, 74, 1),
        (15, 2.5, 75, .5), (15, 3, 79, .5), (15, 3.5, 84, 1),
        (18, 3, 84, .5), (18, 3.5, 79, .5), (19, 0, 78, 1), (19, 1, 75, .5), (19, 1.5, 72, 1),
        (21, 2.5, 75, .5), (21, 3, 79, .5), (21, 3.5, 84, 1),
        (27, .5, 77, .5), (27, 1, 80, .5), (27, 1.5, 84, 1), (27, 2.5, 83, .5), (27, 3, 80, .5), (27, 3.5, 77, .5),
    };

    // ---- the whole: the parts, their room, the level. `stems`: each part alone, dry, as loud as it is in the mix
    public static double[] Render(List<(string Name, double[] Part)>? stems = null)
    {
        var n = Samples;
        var (kick, brushes) = DrumParts();
        (string Name, double[] Part, double Level, double Send)[] parts =
        {
            ("sax", SaxPart(), 0.30, 0.34), ("bass", BassPart(), 0.34, 0.05), ("rhodes", KeysPart(), 0.16, 0.22),
            ("vibes", VibesPart(), 0.3, 0.36), ("brushes", brushes, 1.0, 0.2), ("kick", kick, 1.0, 0.0),
        };
        var dry = new double[n];
        var send = new double[n];
        foreach (var (_, part, level, toRoom) in parts)
            for (var i = 0; i < n; i++) { dry[i] += level * part[i]; send[i] += level * toRoom * part[i]; }
        var wet = Room(send);
        var mix = new double[n];
        for (var i = 0; i < n; i++) mix[i] = dry[i] + 0.25 * wet[i];
        // (a high pass under the bass's lowest -- warmed on the loop's last second, so its start carries on from its end)
        var a = Math.Exp(-2 * Math.PI * 28.0 / Rate);
        double px = 0, py = 0;
        for (var pass = 0; pass < 2; pass++)
            for (var i = pass == 0 ? n - Rate : 0; i < n; i++)
            {
                var y = a * (py + mix[i] - px);
                px = mix[i]; py = y;
                if (pass == 1) mix[i] = y;
            }
        // the level: brought to TargetRms with the limiter holding its peaks under Ceiling (a few rounds: the limiter takes a little off)
        var scale = TargetRms / Rms(mix);
        double[] result = mix;
        for (var round = 0; round < 4; round++)
        {
            result = mix.Select(v => v * scale).ToArray();
            Limit(result, Ceiling);
            scale *= TargetRms / Rms(result);
        }
        if (stems is not null)
            foreach (var (name, part, level, _) in parts) stems.Add((name, part.Select(v => v * level * scale).ToArray()));
        return result;
    }

    private static double Rms(double[] x) => Math.Sqrt(x.Sum(v => v * v) / x.Length);

    // A limiter that looks ahead: each sample's gain the least any sample over Look either side needs, averaged over Look (so it eases
    // in before a peak), let go over Release -- all of it round the loop, its start carrying on from its end
    private static void Limit(double[] x, double ceiling)
    {
        const int Look = 88;
        const double Release = 0.08;
        var n = x.Length;
        var gain = new double[n];
        Array.Fill(gain, 1.0);
        for (var i = 0; i < n; i++)
        {
            var need = Math.Abs(x[i]) > ceiling ? ceiling / Math.Abs(x[i]) : 1;
            if (need >= 1) continue;
            for (var k = -Look; k <= Look; k++) { var j = ((i + k) % n + n) % n; if (need < gain[j]) gain[j] = need; }
        }
        var smooth = new double[n];
        const int Half = Look / 2;
        var sum = 0.0;
        for (var k = -Half; k <= Half; k++) sum += gain[((k % n) + n) % n];
        for (var i = 0; i < n; i++)
        {
            smooth[i] = sum / (2 * Half + 1);
            sum += gain[(i + Half + 1) % n] - gain[((i - Half) % n + n) % n];
        }
        var r = 1 - Math.Exp(-1 / (Release * Rate));
        var g = 1.0;
        for (var pass = 0; pass < 2; pass++)
            for (var i = 0; i < n; i++)
            {
                g = Math.Min(smooth[i], g + (1 - g) * r);
                if (pass == 1) x[i] *= g;
            }
    }

    // The room: a small one's echoes, eight combs (their highs damped) and four all-passes, run over the loop twice (the second pass
    // kept: its tail at the end has rung on into its start); what it is sent has its top taken off first
    private static double[] Room(double[] send)
    {
        var n = send.Length;
        int[] combs = { 558, 594, 638, 678, 711, 745, 779, 808 };
        int[] passes = { 278, 221, 170, 113 };
        var wet = new double[n];
        var buffers = combs.Select(c => new double[c]).ToArray();
        var lows = new double[combs.Length];
        var apBuffers = passes.Select(p => new double[p]).ToArray();
        var positions = new int[combs.Length];
        var apPositions = new int[passes.Length];
        var sendStep = 1 - Math.Exp(-2 * Math.PI * 2500 / Rate);
        double send1 = 0, send2 = 0;
        for (var pass = 0; pass < 2; pass++)
            for (var i = 0; i < n; i++)
            {
                send1 += sendStep * (send[i] - send1);
                send2 += sendStep * (send1 - send2);
                var input = send2 * 0.15;
                var sum = 0.0;
                for (var c = 0; c < combs.Length; c++)
                {
                    var buf = buffers[c];
                    var y = buf[positions[c]];
                    lows[c] = y * 0.55 + lows[c] * 0.45;
                    buf[positions[c]] = input + lows[c] * 0.78;
                    positions[c] = (positions[c] + 1) % buf.Length;
                    sum += y;
                }
                for (var p = 0; p < passes.Length; p++)
                {
                    var buf = apBuffers[p];
                    var y = buf[apPositions[p]];
                    buf[apPositions[p]] = sum + y * 0.5;
                    apPositions[p] = (apPositions[p] + 1) % buf.Length;
                    sum = y - sum;
                }
                if (pass == 1) wet[i] = sum;
            }
        return wet;
    }

    // ---- laying a note into its part from `at` seconds, wrapped round the loop's end
    private static void Lay(double[] part, double at, double[] sound, double level)
    {
        var n = part.Length;
        var i0 = (int)Math.Round(at * Rate);
        for (var k = 0; k < sound.Length; k++) part[((i0 + k) % n + n) % n] += level * sound[k];
    }
    // (a sound's last `seconds` faded out: nothing cut short)
    private static void Fade(double[] s, double seconds)
    {
        var f = Math.Min(s.Length, (int)(seconds * Rate));
        for (var i = 0; i < f; i++) s[s.Length - 1 - i] *= i / (double)f;
    }

    // A filter of two poles (RBJ's cookbook): band pass (its peak at 0 dB), low pass, high pass
    private sealed class Biquad
    {
        private readonly double b0, b1, b2, a1, a2;
        private double x1, x2, y1, y2;
        private Biquad(double b0, double b1, double b2, double a0, double a1, double a2)
        { this.b0 = b0 / a0; this.b1 = b1 / a0; this.b2 = b2 / a0; this.a1 = a1 / a0; this.a2 = a2 / a0; }
        private static (double Cos, double Alpha) W(double hz, double q) { var w = 2 * Math.PI * hz / Rate; return (Math.Cos(w), Math.Sin(w) / (2 * q)); }
        public static Biquad BandPass(double hz, double q) { var (c, al) = W(hz, q); return new(al, 0, -al, 1 + al, -2 * c, 1 - al); }
        public static Biquad LowPass(double hz, double q) { var (c, al) = W(hz, q); return new((1 - c) / 2, 1 - c, (1 - c) / 2, 1 + al, -2 * c, 1 - al); }
        public static Biquad HighPass(double hz, double q) { var (c, al) = W(hz, q); return new((1 + c) / 2, -(1 + c), (1 + c) / 2, 1 + al, -2 * c, 1 - al); }
        public double Step(double x)
        {
            var y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
            x2 = x1; x1 = x; y2 = y1; y1 = y;
            return y;
        }
    }

    // ---- the sax: each phrase (notes slurred one into the next, no rest between) one oscillator, its pitch, loudness, brightness and
    // breath worked out sample by sample
    private static double[] SaxPart()
    {
        var rng = new Random(39001);
        var part = new double[Samples];
        const double Behind = 0.016;
        var m = Tune.Length;
        double Grid(Note x) => x.Bar * 4 + x.Beat;
        var start = Tune.Select(x => Time(x.Bar, x.Beat) + Behind + (rng.NextDouble() - 0.5) * 0.012).ToArray();
        var slurred = new bool[m];
        var end = new double[m];
        for (var i = 0; i < m; i++)
        {
            var gridEnd = Grid(Tune[i]) + Tune[i].Beats;
            if (i + 1 < m && Math.Abs(Grid(Tune[i + 1]) - gridEnd) < 1e-6) { slurred[i + 1] = true; end[i] = start[i + 1]; }
            else end[i] = Time(0, gridEnd) + Behind - 0.025;
        }
        // (how hard each note: higher fuller, a swung "and" leaned on, a held note given more)
        double Velocity(Note x) => 0.82 + 0.012 * (x.Midi - 72) + (Math.Abs(x.Beat % 1 - 0.5) < 1e-9 ? 0.05 : 0) + (x.Beats >= 2 ? 0.05 : 0);
        // (a long note swells to its middle and eases off)
        static double Swell(double u, double len) => len > 0.8 ? 0.84 + 0.16 * Math.Sin(Math.PI * Math.Clamp(u / len, 0, 1)) : 1;
        // (the tone's harmonics for a note, at 17 brightnesses from soft to full)
        var tables = new Dictionary<int, double[][]>();
        double[][] TablesFor(int midi) => tables.TryGetValue(midi, out var t) ? t
            : (tables[midi] = Enumerable.Range(0, 17).Select(l => SaxWeights(Hz(midi), l / 16.0, (int)Math.Min(40, 9000 / Hz(midi - 1.5)))).ToArray());
        var breathBand = Biquad.BandPass(2300, 0.8);
        var breathLow = Biquad.LowPass(900, 0.7);
        var p0 = 0;
        while (p0 < m)
        {
            var p1 = p0;
            while (p1 + 1 < m && slurred[p1 + 1]) p1++;
            var fall = Tune[p1].Fall;
            var tail = fall ? 0.45 : 0.14;
            var i0 = (int)Math.Round(start[p0] * Rate);
            var count = (int)((end[p1] + tail - start[p0]) * Rate);
            var phase = rng.NextDouble();
            var j = p0;
            // (how hard and how swelled, eased from note to note over a hundredth of a second or so: no step at a slurred note's change)
            var level = Velocity(Tune[p0]) * Swell(0, end[p0] - start[p0]);
            var ease = 1 - Math.Exp(-1 / (0.012 * Rate));
            for (var k = 0; k < count; k++)
            {
                var t = start[p0] + k / (double)Rate;
                while (j < p1 && t >= start[j + 1]) j++;
                var note = Tune[j];
                var u = t - start[j];
                var len = end[j] - start[j];
                // the pitch: scooped up into a phrase, glided between slurred notes, vibrato on a held one, the phrase's end falling
                var midi = (double)note.Midi;
                if (j == p0) midi -= (note.Bend ? 1.0 : 0.5) * Math.Exp(-u / 0.05);
                else midi += (Tune[j - 1].Midi - note.Midi) * Math.Exp(-u / (note.Bend ? 0.06 : 0.02));
                if (len > 0.45) midi += 0.17 * Math.Clamp((u - 0.25) / 0.35, 0, 1) * Math.Sin(2 * Math.PI * 4.7 * Math.Max(0, u - 0.25));
                var falling = 0.0;
                if (j == p1 && fall) { falling = Math.Clamp((t - (end[p1] - 0.08)) / 0.42, 0, 1); midi -= 4.5 * falling * falling; }
                var hz = Hz(midi);
                phase += hz / Rate;
                // the loudness: tongued between slurred notes, a long note swelling, the phrase's end let go
                level += (Velocity(note) * Swell(u, len) - level) * ease;
                var shape = level;
                if (j != p0) shape *= 1 - 0.3 * (u / 0.012) * Math.Exp(1 - u / 0.012);
                if (j == p1)
                {
                    if (fall) shape *= Math.Pow(1 - falling, 1.5);
                    else { var r = Math.Clamp((t - end[p1]) / 0.12, 0, 1); shape *= 0.5 * (1 + Math.Cos(Math.PI * r)); }
                }
                double toneAmp = shape, airAmp = shape;
                if (j == p0) { toneAmp *= 1 - Math.Exp(-u / 0.035); airAmp *= 1 - Math.Exp(-u / 0.006); }
                // the tone: brighter as it is louder, and at the tongue's touch (rising from nothing over its first hundredth of a second);
                // its harmonics those of the pitch sounding -- between the tables of the two whole notes round it, through a glide, a
                // scoop, a fall -- at the brightness's two levels round it
                var bite = (j == p0 ? 0.12 : 0.08) * (u / 0.01) * Math.Exp(1 - u / 0.01);
                var bright = Math.Clamp(0.2 + 0.55 * toneAmp + bite, 0, 1);
                var under = (int)Math.Floor(midi);
                var over = midi - under;
                double[][] a = TablesFor(under), b = TablesFor(under + 1);
                var at = bright * 16;
                var lo = Math.Min(15, (int)at);
                var frac = at - lo;
                double[] aLo = a[lo], aHi = a[lo + 1], bLo = b[lo], bHi = b[lo + 1];
                var x = 2 * Math.PI * phase;
                double s1 = Math.Sin(x), c1 = Math.Cos(x), prev = 0, cur = s1, tone = 0;
                for (var h = 1; h < bLo.Length; h++)
                {
                    var fh = h * hz;
                    if (fh >= 8800) break;
                    var taper = fh < 5500 ? 1 : 0.5 * (1 + Math.Cos(Math.PI * (fh - 5500) / 3300));
                    var wa = aLo[h] + (aHi[h] - aLo[h]) * frac;
                    var wb = bLo[h] + (bHi[h] - bLo[h]) * frac;
                    tone += (wa + (wb - wa) * over) * taper * cur;
                    var next = 2 * c1 * cur - prev; prev = cur; cur = next;
                }
                // the breath: noise round 2.3 kHz and under 900 Hz, beating with the note, more as a phrase starts
                var white = rng.NextDouble() * 2 - 1;
                var breath = breathBand.Step(white) + 0.5 * breathLow.Step(white);
                var air = 0.3 + (j == p0 ? 0.45 * Math.Exp(-u / 0.05) : 0.12 * Math.Exp(-u / 0.03));
                part[(i0 + k) % part.Length] += toneAmp * tone + airAmp * air * breath * (0.65 + 0.35 * s1);
            }
            p0 = p1 + 1;
        }
        return part;
    }
    // A soft alto's harmonics: falling off by their number (less as it brightens), a formant round 1 kHz and a little round 2.5 kHz,
    // the fundamental stronger soft (subtone); the whole's power one
    private static double[] SaxWeights(double f0, double bright, int count)
    {
        var w = new double[count + 1];
        var tilt = 1.7 - 1.0 * bright;
        var sum = 0.0;
        for (var h = 1; h <= count; h++)
        {
            var f = h * f0;
            var formant = 0.5 + (0.6 + 0.8 * bright) * Math.Exp(-Math.Pow((f - 950) / 650, 2)) + (0.25 + 0.6 * bright) * Math.Exp(-Math.Pow((f - 2600) / 700, 2));
            w[h] = Math.Pow(h, -tilt) * formant * (h == 1 ? 1 + 0.4 * (1 - bright) : 1);
            if (f < 8800) sum += w[h] * w[h];
        }
        var norm = 1 / Math.Sqrt(sum);
        for (var h = 1; h <= count; h++) w[h] *= norm;
        return w;
    }

    // ---- the bass
    private static double[] BassPart()
    {
        var rng = new Random(39002);
        var part = new double[Samples];
        var notes = new List<(int Bar, double Beat, int Midi, double Beats, double Vel, bool Dead)>();
        foreach (var (bar, beat, midi, beats) in BassVamp) notes.Add((bar, beat, midi, beats, beat % 2 == 0 ? 0.82 : 0.72, false));
        for (var b = 0; b < Walk.Length; b++)
            for (var q = 0; q < 4; q++)
            {
                var bar = b + 4;
                var dead = Dead.Contains((bar, q + 0.5));
                // (quarters held nearly to the next, the fourth a little shorter; 2 and 4 leaned on)
                notes.Add((bar, q, Walk[b][q], dead ? 0.45 : q == 3 ? 0.82 : 0.92, q % 2 == 1 ? 0.9 : 0.82, false));
                if (dead) notes.Add((bar, q + 0.5, Walk[b][q], 0.3, 0.5, true));
            }
        foreach (var (bar, beat, midi, beats, vel, dead) in notes)
        {
            var at = Time(bar, beat) + (rng.NextDouble() - 0.5) * 0.008;
            var hold = Math.Max(0.05, Time(bar, beat + beats) - Time(bar, beat));
            var v = vel * (0.94 + 0.12 * rng.NextDouble());
            Lay(part, at, BassNote(Hz(midi), hold, v, dead, rng), v);
        }
        return part;
    }
    // An upright's plucked note: its harmonics (the finger a fifth of the way along: the second strongest), dying away -- the high ones
    // first, all of them at once for a dead note -- a little sharp at the pluck, the finger's thump; damped at `hold`
    private static double[] BassNote(double hz, double hold, double vel, bool dead, Random rng)
    {
        var n = (int)((hold + 0.15) * Rate);
        var s = new double[n];
        var count = (int)Math.Min(24, 4000 / hz);
        var amp = new double[count + 1];
        var env = new double[count + 1];
        var step = new double[count + 1];
        var tau1 = dead ? 0.045 : 1.5 * Math.Pow(55 / hz, 0.3);
        for (var h = 1; h <= count; h++)
        {
            var f = h * hz;
            amp[h] = Math.Abs(Math.Sin(Math.PI * h * 0.22)) / Math.Pow(h, 0.85) * Math.Pow(vel, 0.25 * (h - 1)) / (1 + Math.Pow(f / 1100, 2));
            env[h] = 1;
            step[h] = Math.Exp(-1 / (tau1 / (1 + 0.5 * (h - 1)) * Rate));
        }
        var thump = Biquad.LowPass(300, 0.7);
        var phase = 0.0;
        for (var i = 0; i < n; i++)
        {
            var t = i / (double)Rate;
            phase += hz * (1 + 0.006 * Math.Exp(-t / 0.04)) / Rate;
            var x = 2 * Math.PI * phase;
            double s1 = Math.Sin(x), c1 = Math.Cos(x), prev = 0, cur = s1, v = 0;
            for (var h = 1; h <= count; h++)
            {
                v += amp[h] * env[h] * cur;
                env[h] *= step[h];
                var next = 2 * c1 * cur - prev; prev = cur; cur = next;
            }
            v += (dead ? 1.6 : 0.9) * thump.Step(rng.NextDouble() * 2 - 1) * Math.Exp(-t / 0.012);
            var attack = t < 0.004 ? 0.5 - 0.5 * Math.Cos(Math.PI * t / 0.004) : 1;
            var release = t < hold ? 1 : Math.Exp(-(t - hold) / 0.03);
            s[i] = v * attack * release;
        }
        Fade(s, 0.02);
        return s;
    }

    // ---- the electric piano
    private static double[] KeysPart()
    {
        var rng = new Random(39003);
        var part = new double[Samples];
        foreach (var (bar, beat, keys, beats, vel) in Comping)
        {
            var at = Time(bar, beat) + (rng.NextDouble() - 0.5) * 0.01;
            var hold = Time(bar, beat + beats) - Time(bar, beat);
            for (var k = 0; k < keys.Length; k++)
            {
                // (rolled from the bottom; the top note a little over the rest)
                var v = vel * (0.92 + 0.16 * rng.NextDouble()) * (k == keys.Length - 1 ? 1.08 : 1);
                Lay(part, at + k * 0.006, RhodesNote(Hz(keys[k]), Math.Max(0.05, hold - k * 0.006), v), v);
            }
        }
        // (its tremolo: three times a beat, a whole number of times round the loop)
        for (var i = 0; i < part.Length; i++) part[i] *= 1 - 0.3 * (0.5 + 0.5 * Math.Sin(2 * Math.PI * 3 * i / (Beat * Rate)));
        return part;
    }
    // A Rhodes's note: the tine's tone -- its fundamental dying slowly after a quick first drop, the second harmonic more for a harder
    // note, a few more briefly -- a bell's ping at the strike (the 13th and 15th, gone in a few hundredths), held, then the damper
    private static double[] RhodesNote(double hz, double hold, double vel)
    {
        var n = (int)((hold + 0.45) * Rate);
        var s = new double[n];
        (int H, double Amp, double Tau)[] partials =
        {
            (1, 0.6, 2.6 * Math.Pow(262 / hz, 0.5)), (1, 0.4, 0.4), (2, 0.45 * vel, 1.2), (3, 0.22 * vel, 0.6), (4, 0.12 * vel * vel, 0.4),
            (5, 0.07 * vel * vel, 0.25), (6, 0.04 * vel * vel, 0.16), (13, 0.08 * vel, 0.05), (15, 0.06 * vel, 0.04),
        };
        var used = partials.Where(p => p.H * hz < 9000).ToArray();
        var env = used.Select(_ => 1.0).ToArray();
        var step = used.Select(p => Math.Exp(-1 / (p.Tau * Rate))).ToArray();
        var top = used.Max(p => p.H);
        var sines = new double[top + 1];
        var dw = 2 * Math.PI * hz / Rate;
        for (var i = 0; i < n; i++)
        {
            var t = i / (double)Rate;
            var x = dw * i;
            double s1 = Math.Sin(x), c1 = Math.Cos(x), prev = 0, cur = s1;
            for (var h = 1; h <= top; h++) { sines[h] = cur; var next = 2 * c1 * cur - prev; prev = cur; cur = next; }
            var v = 0.0;
            for (var p = 0; p < used.Length; p++) { v += used[p].Amp * env[p] * sines[used[p].H]; env[p] *= step[p]; }
            var attack = t < 0.0015 ? 0.5 - 0.5 * Math.Cos(Math.PI * t / 0.0015) : 1;
            var release = t < hold ? 1 : Math.Exp(-(t - hold) / 0.075);
            s[i] = v * attack * release;
        }
        Fade(s, 0.02);
        return s;
    }

    // ---- the vibraphone
    private static double[] VibesPart()
    {
        var rng = new Random(39004);
        var part = new double[Samples];
        var loop = Bars * 4.0;
        for (var i = 0; i < Vibes.Length; i++)
        {
            var (bar, beat, midi, beats) = Vibes[i];
            var from = bar * 4 + beat;
            // (rung on half a beat past its time with the pedal, damped as the next is struck)
            var (nb, nbeat, _, _) = Vibes[(i + 1) % Vibes.Length];
            var next = nb * 4 + nbeat + (i + 1 == Vibes.Length ? loop : 0);
            var until = Math.Min(from + beats + 0.5, next + 0.08);
            var at = Time(0, from) + (rng.NextDouble() - 0.5) * 0.008;
            var hold = Time(0, until) - Time(0, from);
            var vel = 0.62 + 0.1 * rng.NextDouble() + (beats >= 1 ? 0.06 : 0);
            Lay(part, at, VibeNote(Hz(midi), hold, vel, rng), vel);
        }
        // (its motor's tremolo: five times in two beats, a whole number of times round the loop)
        for (var i = 0; i < part.Length; i++) part[i] *= 1 - 0.35 * (0.5 + 0.5 * Math.Sin(2 * Math.PI * 2.5 * i / (Beat * Rate)));
        return part;
    }
    // A vibraphone's bar: its fundamental, the overtone two octaves up and the one near ten times it, dying away; the mallet's tick
    private static double[] VibeNote(double hz, double hold, double vel, Random rng)
    {
        var n = (int)((hold + 0.5) * Rate);
        var s = new double[n];
        (double Ratio, double Amp, double Tau)[] partials = { (1, 1, 1.9 * Math.Pow(523 / hz, 0.6)), (4, 0.2 * vel, 0.3), (9.9, 0.05 * vel, 0.05) };
        var tick = Biquad.LowPass(2500, 0.7);
        for (var i = 0; i < n; i++)
        {
            var t = i / (double)Rate;
            var v = 0.0;
            foreach (var (ratio, amp, tau) in partials)
                if (ratio * hz < 9000) v += amp * Math.Exp(-t / tau) * Math.Sin(2 * Math.PI * ratio * hz * t);
            v += 0.08 * vel * tick.Step(rng.NextDouble() * 2 - 1) * Math.Exp(-t / 0.003);
            var attack = t < 0.001 ? 0.5 - 0.5 * Math.Cos(Math.PI * t / 0.001) : 1;
            var release = t < hold ? 1 : Math.Exp(-(t - hold) / 0.1);
            s[i] = v * attack * release;
        }
        Fade(s, 0.02);
        return s;
    }

    // ---- the drums: brushes on the snare, the hi-hat's foot, the bass drum
    private const double SweepGain = 0.07, TapGain = 0.25, ChickGain = 0.09, KickGain = 0.4;
    private static (double[] Kick, double[] Brushes) DrumParts()
    {
        var rng = new Random(39005);
        var n = Samples;
        var kick = new double[n];
        var brushes = new double[n];
        // the sweep: the brush round the head, a swell into 2 and 4, a little louder in the bridge (eased from bar to bar over a beat)
        var noise = new double[n];
        for (var i = 0; i < n; i++) noise[i] = rng.NextDouble() * 2 - 1;
        var band = Biquad.BandPass(3200, 0.5);
        var top = Biquad.LowPass(7000, 0.7);
        for (var i = n - Rate / 10; i < n; i++) top.Step(band.Step(noise[i]));
        double SweepLevel(int bar) => Section(((bar % Bars) + Bars) % Bars) switch { 0 => 0.85, 2 => 1.12, _ => 1.0 };
        for (var i = 0; i < n; i++)
        {
            var x = i / (Beat * Rate);
            var bar = (int)(x / 4);
            var into = Math.Clamp(x - bar * 4, 0, 1);
            var level = SweepLevel(bar - 1) + (SweepLevel(bar) - SweepLevel(bar - 1)) * into;
            var swell = 0.35 + 0.65 * Math.Pow(Math.Sin(Math.PI * x / 2), 2);
            brushes[i] += SweepGain * level * swell * top.Step(band.Step(noise[i]));
        }
        double Jitter() => (rng.NextDouble() - 0.5) * 0.01;
        for (var bar = 0; bar < Bars; bar++)
        {
            var section = Section(bar);
            var fill = bar is 3 or 11 or 19 or 27;
            var lift = section == 2 ? 1.1 : section == 0 ? 0.8 : 1;
            // the right hand: the ride's pattern on the snare (the vamp: 2 and 4 alone), a triplet into the next section
            (double Beat, double Vel)[] taps = section == 0 ? new[] { (1.0, 0.5), (3.0, 0.52) }
                : new[] { (0.0, 0.34), (1.0, 0.66), (1.5, 0.3), (2.0, 0.38), (3.0, 0.7), (3.5, 0.32) };
            foreach (var (beat, vel) in taps)
            {
                if (fill && beat >= 3) continue;
                var v = vel * lift * (0.92 + 0.16 * rng.NextDouble());
                Lay(brushes, Time(bar, beat) + Jitter(), Tap(v, rng), TapGain * v);
            }
            if (fill)
                foreach (var (beat, vel) in bar == 27 ? new[] { (3.0, 0.3), (3 + 1 / 3.0, 0.36), (3 + 2 / 3.0, 0.44) } : new[] { (3.0, 0.36), (3 + 1 / 3.0, 0.44), (3 + 2 / 3.0, 0.58) })
                    Lay(brushes, Time(bar, beat) + Jitter(), Tap(vel, rng), TapGain * vel);
            // (ghost notes on the "and"s of 1 and 3, now and then -- more in the bridge)
            foreach (var beat in new[] { 0.5, 2.5 })
                if (rng.NextDouble() < (section == 2 ? 0.45 : section == 1 ? 0.3 : 0.15))
                {
                    var v = 0.14 + 0.08 * rng.NextDouble();
                    Lay(brushes, Time(bar, beat) + Jitter(), Tap(v, rng), TapGain * v);
                }
            // the hi-hat's foot on 2 and 4
            foreach (var beat in new[] { 1.0, 3.0 })
                Lay(brushes, Time(bar, beat) + Jitter(), Chick(rng), ChickGain * (0.9 + 0.2 * rng.NextDouble()));
            // the bass drum: feathered on every beat, a phrase's first leaned on; the bridge's on the "and" of 4; under the triplets
            for (var q = 0; q < 4; q++)
            {
                var v = q == 0 && bar % 4 == 0 ? 0.42 : 0.16;
                Lay(kick, Time(bar, q) + Jitter(), Kick(v, rng), KickGain * v);
            }
            if (bar is 13 or 15) Lay(kick, Time(bar, 3.5) + Jitter(), Kick(0.34, rng), KickGain * 0.34);
            if (fill && bar != 27) Lay(kick, Time(bar, 3 + 2 / 3.0) + Jitter(), Kick(0.36, rng), KickGain * 0.36);
        }
        return (kick, brushes);
    }
    // A brush's tap on the snare: the wires' hiss (longer for a harder one, settling after), the head's note, a soft thud
    private static double[] Tap(double vel, Random rng)
    {
        var n = (int)(0.3 * Rate);
        var s = new double[n];
        var wires = Biquad.BandPass(2600, 0.55);
        var thud = Biquad.BandPass(900, 0.7);
        var tau = 0.035 + 0.03 * vel;
        for (var i = 0; i < n; i++)
        {
            var t = i / (double)Rate;
            var white = rng.NextDouble() * 2 - 1;
            var attack = t < 0.0015 ? 0.5 - 0.5 * Math.Cos(Math.PI * t / 0.0015) : 1;
            s[i] = attack * (1.6 * wires.Step(white) * (Math.Exp(-t / tau) + 0.18 * Math.Exp(-t / 0.13))
                             + 0.35 * vel * Math.Sin(2 * Math.PI * 190 * t) * Math.Exp(-t / 0.045)
                             + 0.3 * thud.Step(white) * Math.Exp(-t / 0.02));
        }
        Fade(s, 0.03);
        return s;
    }
    // The hi-hat closed by the foot: a short hiss high up, the cymbals' clap lower, a few of their metallic partials
    private static double[] Chick(Random rng)
    {
        var n = (int)(0.12 * Rate);
        var s = new double[n];
        var hiss = Biquad.HighPass(6500, 0.7);
        var clap = Biquad.BandPass(1200, 0.8);
        var partials = new[] { 3150.0, 4730, 6210, 7980 }.Select(f => (Hz: f, Phase: rng.NextDouble() * 2 * Math.PI)).ToArray();
        for (var i = 0; i < n; i++)
        {
            var t = i / (double)Rate;
            var white = rng.NextDouble() * 2 - 1;
            var metal = partials.Sum(p => Math.Sin(2 * Math.PI * p.Hz * t + p.Phase)) * 0.08 * Math.Exp(-t / 0.015);
            var attack = t < 0.0005 ? t / 0.0005 : 1;
            s[i] = attack * (hiss.Step(white) * Math.Exp(-t / 0.02) + 0.4 * clap.Step(white) * Math.Exp(-t / 0.008) + metal);
        }
        Fade(s, 0.02);
        return s;
    }
    // The bass drum, soft: a low note falling to 46 Hz, its beater's tick
    private static double[] Kick(double vel, Random rng)
    {
        var n = (int)(0.45 * Rate);
        var s = new double[n];
        var tick = Biquad.LowPass(2000, 0.7);
        var phase = 0.0;
        for (var i = 0; i < n; i++)
        {
            var t = i / (double)Rate;
            phase += (46 + 34 * Math.Exp(-t / 0.025)) / Rate;
            var attack = t < 0.0015 ? 0.5 - 0.5 * Math.Cos(Math.PI * t / 0.0015) : 1;
            s[i] = attack * (Math.Sin(2 * Math.PI * phase) * Math.Exp(-t / 0.17) + 0.12 * (0.5 + vel) * tick.Step(rng.NextDouble() * 2 - 1) * Math.Exp(-t / 0.004));
        }
        Fade(s, 0.03);
        return s;
    }
}

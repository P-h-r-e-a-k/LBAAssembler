using System.IO;
using System.Runtime.InteropServices;

namespace LBAAssembler.Terrain.Ballroom;

// The ballroom's music: a waltz of our own, played by the orchestra on the bandstand (the user, 2026-12-08: "NPCs from both planets dancing
// around the room to the music with a partner"). D major, 150 beats a minute in three (BallroomRoom.BeatMs, BarMs -- the couples turn once
// every four bars, the dancers' and musicians' animations go by the same bar), 32 bars played twice:
//   - A (bars 1-16): the tune on the violins -- a rising arpeggio, a held top note, a falling answer -- over the waltz's "oom-pah-pah": the
//     double bass plucked on each bar's first beat, the chord on the second and third (violas and second violins, short and light);
//   - B (bars 17-24): to B minor and F sharp minor, the tune climbing, the harp's arpeggios rising under its ends;
//   - A again (bars 25-32), its turn through G minor before home, a harp run up at the last bar.
//   The second time round the flute doubles the tune an octave over the violins, and the chords swell a little.
//   The two horns in the musicians' gallery over the doors hold the chord under it all, a bar a breath: in the B section the first time
//   round, everywhere the second.
// Each part from a voice of its own: the strings a section (three voices a little apart, a sawtooth's harmonics rolled off, vibrato
// coming in on held notes), the flute (a few harmonics, breath, vibrato), the harp and the plucked bass (harmonics dying away, the high ones
// first), the horns (a brass tone's harmonics, mellow, breathed in slowly). The whole in a hall: a reverb (four combs, two all-passes) run over the loop twice, so its tail at the end rings on into its start.
// Written as a WAV of the game folder's (mono, 22,050 a second), the ballroom's music (RACEMOD.CPP scene_music=).
internal static class BallroomMusic
{
    // (the file the game plays: the recording's, made beforehand -- or our own waltz's, made by the build, when the program carries none)
    public static string MusicFile => HasRecording ? RecordingFile : OwnFile;
    public const string OwnFile = "BALLROOM.WAV", RecordingFile = "BALLROOM.OGG";
    private const int Rate = 22050;
    private const double Beat = BallroomRoom.BeatMs / 1000.0, Bar = 3 * Beat;
    private const int Bars = 32, Rounds = 2;

    private static double Hz(int midi) => 440.0 * Math.Pow(2, (midi - 69) / 12.0);

    // The room round the orchestra (the user, 2026-12-13: "Revisit all of the soundscapes, see which we can improve, or new sounds we can add" -- "a crowd murmur, plus
    // applause between rounds", both well under the waltz): 143 people in the room and only the orchestra was heard. In the music's own
    // file, not the scene's ambient samples, for two reasons: the applause has to come where the waltz ends, and only the file knows
    // where that is (a script's clock and the music's drift apart); and a sample's loop is two or three seconds, whose coming round a
    // murmur gives away, where the file's is the waltz's own 76.8.
    //   - the murmur (CrowdSounds: voices with nothing said): MurmurVoices of them, each talking in phrases and listening between, dark
    //     (nothing over MurmurDarkHz to speak of), its RMS MurmurUnder dB under the waltz's own; its end faded into its start as the
    //     waltz's is;
    //   - the applause: the waltz is its 32 bars played twice and then round again with no rest, so "between rounds" is its last two
    //     bars -- the tune's last note held over home -- and there the room claps: gloved and polite (low, soft-edged), gathering over
    //     the first half second, its loudest tenth of a second ApplauseUnder dB under the waltz's RMS, each pair of hands giving up
    //     before the loop's end -- the next round starts clean, as coming into the room does. The talk drops by half under it.
    private const int MurmurVoices = 34;
    private const double MurmurDarkHz = 1200, MurmurUnder = 20, ApplauseUnder = 9, ApplauseBars = 2;

    public static double[] Room(double[] music)
    {
        var n = music.Length;
        var waltz = CrowdSounds.Rms(music);
        var murmur = CrowdSounds.Murmur(n / (double)Rate, MurmurVoices, 405, 3.0, MurmurDarkHz, loop: true);
        var length = (int)(ApplauseBars * Bar * Rate);
        var hall = HallHands(ApplauseBars * Bar, 4051);
        double murmurLevel = waltz * Math.Pow(10, -MurmurUnder / 20), handsLevel = waltz * Math.Pow(10, -ApplauseUnder / 20);
        var room = new double[n];
        var from = n - length;
        for (var i = 0; i < n; i++)
        {
            // (the talk under the applause: down by half over a third of a second, back up by the loop's end)
            var k = i - from;
            var talk = k < 0 ? 1 : 1 - 0.5 * Math.Min(1, Math.Min(k / (0.33 * Rate), (length - k) / (0.33 * Rate)));
            room[i] = murmurLevel * murmur[i] * talk;
            if (k >= 0) room[i] += handsLevel * hall[k] * Math.Min(1, (length - k) / (0.05 * Rate));
        }
        return room;
    }

    // The room's applause, `seconds` of it at 22,050 a second (CrowdSounds.Applause: gloved and polite, low, soft-edged): no one clap
    // over the rest -- each one's spike held down against its body -- its top off and a few echoes of the hall; its loudest tenth of a
    // second's RMS 1
    private static double[] HallHands(double seconds, int seed)
    {
        var hands = CrowdSounds.Applause(seconds, 44, seed, 450, 1500, 0.5, 0.45);
        var length = hands.Length;
        var top = hands.Max(Math.Abs);
        if (top > 1e-12) for (var i = 0; i < length; i++) hands[i] = Math.Tanh(3 * hands[i] / top);
        var a = 1 - Math.Exp(-2 * Math.PI * 2400.0 / Rate);
        var lp = 0.0;
        for (var i = 0; i < length; i++) { lp += a * (hands[i] - lp); hands[i] = lp; }
        var hall = (double[])hands.Clone();
        foreach (var (ms, level) in new[] { (29.0, 0.32), (47.0, 0.26), (71.0, 0.2), (113.0, 0.14), (157.0, 0.09) })
        {
            var d = (int)(ms / 1000 * Rate);
            for (var i = d; i < length; i++) hall[i] += level * hands[i - d];
        }
        var loudest = CrowdSounds.Loudest(hall);
        if (loudest > 1e-12) for (var i = 0; i < length; i++) hall[i] /= loudest;
        return hall;
    }

    // ---- the recording (the user, 2026-12-17: "This zip contains an mp3 file we should use this for the waltz music in our ballroom. We
    // should also in the game credits when we get there add a credit as per the txt file, and include the licensing txt file in our
    // distribution"): Johann Strauss II's An der schoenen blauen Donau (The Blue Danube), Op. 314, played by Das Orchester Tsumugi under
    // Takashi Inoue, from Classicals.de -- Creative Commons Attribution 4.0. Kept as it came in music\ (the MP3 and its licence), and
    // made from it once (ScriptRoundTrip ballroomwaltz: RecordingWav, then ffmpeg to Ogg Vorbis) into music\BALLROOM.OGG, which the
    // program carries (the resource Music/BALLROOM.OGG) and the build puts into the game folder as it is: the engine streams WAV and OGG,
    // not MP3, and the WAV of ten and a half minutes would be 113 MB in every game folder, read whole as the ballroom loads, where the OGG
    // is 12 MB, decoded as it plays (STREAM.CPP PlayOggFile). Made: decoded to the CD's samples (44.1 kHz, two channels:
    // TempleMusic.DecodeMp3, NLayer), from just before its first note to its end -- a concert's: its audience's own applause after the last chord, some eight
    // seconds of it dying away, so none of ours -- and lays the room's murmur under it, as under our own waltz. But a recording has its
    // quiet passages (the opening's tremolo, the waltzes' introductions), so the talk follows the music: MurmurUnderRecording dB under
    // its RMS where it plays at its RMS, down to MurmurQuietest of that where it is quiet, as a room talks under loud music and hushes
    // under soft (eased over a second or two either way); two talks, one more to each side; its loop as long as the file divided evenly,
    // so nothing jumps where the file goes round. The whole brought down only as far as keeps it from clipping.
    // Its licence goes into the game folder beside it as it came, with a note of the credit and of what was changed (CreditFile), as the
    // licence asks.
    public const string Recording = "Classicals.de - Strauss II - An der schoenen blauen Donau.mp3";
    public const string Licence = "Music/Classicals.de - Licensing Information - CC BY 4.0 - TO - 2025.txt";
    private const string RecordingResource = "Music/" + RecordingFile;
    public static bool HasRecording => typeof(BallroomMusic).Assembly.GetManifestResourceInfo(RecordingResource) is not null;
    public const string CreditFile = "BALLROOM MUSIC - CREDIT.TXT";
    private const int CdRate = 44100;
    private const double MurmurUnderRecording = 24, MurmurQuietest = 0.3;

    public const string CreditText =
        "The ballroom's waltz\n" +
        "\n" +
        "Johann Strauss II: An der schoenen blauen Donau (The Blue Danube), Op. 314\n" +
        "Performed by: Das Orchester Tsumugi / Takashi Inoue\n" +
        "Source: https://imslp.org/wiki/Category:Das_Orchester_Tsumugi\n" +
        "Recording: Classicals.de -- www.classicals.de\n" +
        "Licence: Creative Commons Attribution 4.0 International (CC BY 4.0) -- https://creativecommons.org/licenses/by/4.0/\n" +
        "         Classicals.de's own licensing information is beside this file:\n" +
        "         \"Classicals.de - Licensing Information - CC BY 4.0 - TO - 2025.txt\"\n" +
        "\n" +
        "Changes made: decoded from the MP3; the silence before its first note left out; the quiet murmur of a ballroom's crowd (made\n" +
        "by the game's build, nobody's recording) laid under it; encoded again as Ogg Vorbis (BALLROOM.OGG) for the game's engine. It\n" +
        "plays round and round in the ballroom.\n" +
        "\n" +
        "Neither Classicals.de nor the performers endorse this game.\n";

    // The recording (the MP3 at `mp3Path`) with its room, as a WAV -- null when it couldn't be read; `note` says what was made, or why not
    public static byte[]? RecordingWav(string mp3Path, out string note)
    {
        byte[] cd;
        try { using var mp3 = File.OpenRead(mp3Path); cd = Temple.TempleMusic.DecodeMp3(mp3, Path.GetFileName(mp3Path)); }
        catch (Exception e) when (e is InvalidDataException or IOException or ArgumentException or IndexOutOfRangeException or NotSupportedException)
        { note = $"the recording couldn't be decoded: {e.Message}"; return null; }
        // (its k-th sample, the two channels' interleaved: little-endian 16-bit)
        short S(int k) => (short)(cd[2 * k] | (cd[2 * k + 1] << 8));
        var frames = cd.Length / 4;
        // (its loudness, every 50 ms: the two channels' mean)
        const int Win = CdRate / 20;
        var windows = frames / Win;
        if (windows < 40) { note = "the recording is too short"; return null; }
        var env = new double[windows];
        double total = 0;
        for (var w = 0; w < windows; w++)
        {
            double sum = 0;
            for (var i = w * Win; i < (w + 1) * Win; i++) { var m = (S(2 * i) + S(2 * i + 1)) / 65536.0; sum += m * m; }
            env[w] = Math.Sqrt(sum / Win);
            total += sum;
        }
        var whole = Math.Sqrt(total / ((double)windows * Win));
        // its first note: the first 50 ms over 40 dB under the whole's RMS; its last sound (the applause's): the last over 30 dB under it
        var first = Math.Max(0, Array.FindIndex(env, e => e > whole * 0.01));
        var last = Math.Max(first, Array.FindLastIndex(env, e => e > whole * Math.Pow(10, -30 / 20.0)));
        double musicSum = 0;
        for (var w = first; w <= last; w++) musicSum += env[w] * env[w];
        var rms = Math.Sqrt(musicSum / (last - first + 1));
        // (the talk's follow: the music's loudness eased over two seconds either way, against its RMS)
        var follow = new double[windows];
        for (var w = 0; w < windows; w++)
        {
            double sum = 0; var count = 0;
            for (var k = Math.Max(0, w - 40); k <= Math.Min(windows - 1, w + 40); k++) { sum += env[k] * env[k]; count++; }
            follow[w] = Math.Clamp(Math.Sqrt(sum / count) / rms, MurmurQuietest, 1);
        }
        // the file: from 50 ms before the first note to the recording's end
        var from = Math.Max(0, (first - 1) * Win);
        var length = frames - from;
        // the talk: two of it, its loop as long as the file divided evenly (at 22,050 a second, read here at twice that)
        var loops = Math.Max(1, (int)Math.Round(length / (double)CdRate / (Bar * Bars * Rounds)));
        var loopSeconds = length / (double)CdRate / loops;
        var talkA = CrowdSounds.Murmur(loopSeconds, MurmurVoices, 405, 3.0, MurmurDarkHz, loop: true);
        var talkB = CrowdSounds.Murmur(loopSeconds, MurmurVoices, 406, 3.0, MurmurDarkHz, loop: true);
        // (a sound at 22,050 a second read at the CD's frame j: between its two samples, round its end)
        static double At(double[] x, long j)
        {
            var p = j / 2.0;
            var i = (long)p;
            var f = p - i;
            return x[i % x.Length] * (1 - f) + x[(i + 1) % x.Length] * f;
        }
        var murmurLevel = rms * Math.Pow(10, -MurmurUnderRecording / 20);
        (double L, double R) Mix(int j)
        {
            var i = from + j;
            double l = S(2 * i) / 32768.0, r = S(2 * i + 1) / 32768.0;
            // (the talk's follow, between the two windows' middles)
            var wp = Math.Clamp(i / (double)Win - 0.5, 0, windows - 1);
            var w0 = (int)wp;
            var fw = wp - w0;
            var loud = follow[w0] * (1 - fw) + follow[Math.Min(windows - 1, w0 + 1)] * fw;
            double a = At(talkA, j), b = At(talkB, j);
            var talk = murmurLevel * loud;
            l += talk * (0.7 * a + 0.3 * b);
            r += talk * (0.3 * a + 0.7 * b);
            return (l, r);
        }
        var peak = 0.0;
        for (var j = 0; j < length; j++) { var (l, r) = Mix(j); peak = Math.Max(peak, Math.Max(Math.Abs(l), Math.Abs(r))); }
        var gain = peak > 0.99 ? 0.99 / peak : 1;
        var wav = new byte[44 + length * 4];
        var head = new BinaryWriter(new MemoryStream(wav));
        head.Write("RIFF"u8); head.Write(36 + length * 4); head.Write("WAVE"u8);
        head.Write("fmt "u8); head.Write(16); head.Write((short)1); head.Write((short)2); head.Write(CdRate); head.Write(CdRate * 4); head.Write((short)4); head.Write((short)16);
        head.Write("data"u8); head.Write(length * 4);
        var data = MemoryMarshal.Cast<byte, short>(wav.AsSpan(44));
        for (var j = 0; j < length; j++)
        {
            var (l, r) = Mix(j);
            data[2 * j] = (short)Math.Clamp(Math.Round(l * gain * 32767), -32768, 32767);
            data[2 * j + 1] = (short)Math.Clamp(Math.Round(r * gain * 32767), -32768, 32767);
        }
        note = $"{Path.GetFileName(mp3Path)}, {frames / (double)CdRate:0.0} s decoded: its first note at {first * 0.05:0.00} s, its last sound at " +
            $"{last * 0.05:0.00} s, RMS {20 * Math.Log10(rms):0.0} dBFS; the file {length / (double)CdRate:0.0} s from {from / (double)CdRate:0.00} s, " +
            $"the talk's loop {loopSeconds:0.0} s ({loops} round), gain {20 * Math.Log10(gain):0.00} dB";
        return wav;
    }

    // The waltz with its room, as the file has it; `roomAlone`: the room without the waltz, at the level it has under it (to listen to)
    public static double[] WithRoom(bool roomAlone = false)
    {
        var music = Music();
        var room = Room(music);
        if (roomAlone) return room;
        var mixed = new double[music.Length];
        for (var i = 0; i < mixed.Length; i++) mixed[i] = music[i] + room[i];
        // (the waltz's own peaks are under full by a quarter: the room fits over them; held, should it ever not)
        var peak = mixed.Max(Math.Abs);
        if (peak > 0.98) for (var i = 0; i < mixed.Length; i++) mixed[i] *= 0.98 / peak;
        return mixed;
    }

    // The ballroom's music into the game folder: the recording, its licence as it came and its credit beside it (our own waltz's file,
    // from a build before it, taken away) -- or, the program carrying no recording, our own waltz as before
    public static bool Install(string gameDirectory) => Install(gameDirectory, null);
    public static bool Install(string gameDirectory, List<string>? log)
    {
        var asm = typeof(BallroomMusic).Assembly;
        try
        {
            using var ogg = asm.GetManifestResourceStream(RecordingResource);
            if (ogg is null)
            {
                log?.Add($"The ballroom's waltz: our own -- the program carries no recording ({RecordingResource})");
                return Write(Path.Combine(gameDirectory, OwnFile), WithRoom());
            }
            using (var f = File.Create(Path.Combine(gameDirectory, RecordingFile))) ogg.CopyTo(f);
            using (var licence = asm.GetManifestResourceStream(Licence))
                if (licence is not null)
                {
                    using var f = File.Create(Path.Combine(gameDirectory, Path.GetFileName(Licence)));
                    licence.CopyTo(f);
                }
            File.WriteAllText(Path.Combine(gameDirectory, CreditFile), CreditText.Replace("\n", "\r\n"));
            var own = Path.Combine(gameDirectory, OwnFile);
            if (File.Exists(own)) File.Delete(own);
            log?.Add($"The ballroom's waltz: {RecordingFile}, Strauss II's Blue Danube (Classicals.de, CC BY 4.0) -- its licence and {CreditFile} beside it");
            return true;
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }
    public static bool Write(string path, double[] music)
    {
        try
        {
            var pcm = new byte[music.Length * 2];
            for (var i = 0; i < music.Length; i++)
            {
                var v = (short)Math.Round(Math.Clamp(music[i], -1, 1) * 32000);
                pcm[i * 2] = (byte)v;
                pcm[i * 2 + 1] = (byte)(v >> 8);
            }
            using var f = File.Create(path);
            using var w = new BinaryWriter(f);
            w.Write("RIFF"u8); w.Write(36 + pcm.Length); w.Write("WAVE"u8);
            w.Write("fmt "u8); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16);
            w.Write("data"u8); w.Write(pcm.Length); w.Write(pcm);
            return true;
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }

    // ---- the score: each bar's chord (its root and its tones) and the tune (a note's bar, beat, MIDI number, beats long; 0: a rest)
    private sealed record Chord(int Root, int[] Tones);
    private static readonly Chord D = new(38, new[] { 62, 66, 69 }), A7 = new(45, new[] { 61, 64, 67 }), G = new(43, new[] { 62, 67, 71 }),
        Gm = new(43, new[] { 62, 67, 70 }), Bm = new(47, new[] { 62, 66, 71 }), Fsm = new(42, new[] { 61, 66, 69 }), DoverA = new(45, new[] { 62, 66, 69 });
    private static readonly Chord[] Chords =
    {
        D, D, A7, A7, A7, A7, D, D,          // A: home, the dominant, home
        D, D, G, G, D, A7, D, D,             // A: to the subdominant and back
        Bm, Bm, Fsm, Fsm, G, G, A7, A7,      // B: the minor keys, the climb back
        D, D, G, Gm, DoverA, A7, D, D,       // A: its turn through G minor, home
    };
    private static readonly (int Bar, int Beat, int Note, int Beats)[] Tune =
    {
        (0, 0, 74, 2), (0, 2, 78, 1), (1, 0, 81, 3), (2, 0, 79, 2), (2, 2, 76, 1), (3, 0, 73, 3),
        (4, 0, 76, 2), (4, 2, 79, 1), (5, 0, 83, 2), (5, 2, 81, 1), (6, 0, 78, 3), (7, 0, 74, 2),
        (8, 0, 74, 2), (8, 2, 78, 1), (9, 0, 81, 2), (9, 2, 86, 1), (10, 0, 86, 2), (10, 2, 83, 1), (11, 0, 79, 3),
        (12, 0, 78, 2), (12, 2, 81, 1), (13, 0, 79, 2), (13, 2, 76, 1), (14, 0, 74, 3), (15, 0, 74, 2), (15, 2, 69, 1),
        (16, 0, 71, 1), (16, 1, 74, 1), (16, 2, 78, 1), (17, 0, 83, 3), (18, 0, 81, 2), (18, 2, 78, 1), (19, 0, 73, 3),
        (20, 0, 74, 1), (20, 1, 76, 1), (20, 2, 79, 1), (21, 0, 83, 2), (21, 2, 81, 1), (22, 0, 79, 2), (22, 2, 76, 1), (23, 0, 73, 2), (23, 2, 69, 1),
        (24, 0, 74, 2), (24, 2, 78, 1), (25, 0, 81, 3), (26, 0, 83, 2), (26, 2, 86, 1), (27, 0, 82, 2), (27, 2, 79, 1),
        (28, 0, 78, 2), (28, 2, 81, 1), (29, 0, 76, 2), (29, 2, 73, 1), (30, 0, 74, 3), (31, 0, 74, 1),
    };

    // ---- the voices: one cycle of each timbre, read at a note's pitch
    private const int TableSize = 4096;
    private static double[] Table(Func<int, double> harmonic, int count)
    {
        var t = new double[TableSize];
        for (var k = 1; k <= count; k++)
        {
            var a = harmonic(k);
            if (a == 0) continue;
            for (var i = 0; i < TableSize; i++) t[i] += a * Math.Sin(2 * Math.PI * k * i / TableSize);
        }
        var peak = t.Max(Math.Abs);
        for (var i = 0; i < TableSize; i++) t[i] /= peak;
        return t;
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
        var n = (int)(Rate * Bar * Bars * Rounds);
        var mix = new double[n];
        // (a sound into the mix from `at` seconds, `length` long, wrapped round to the start: its tail rings on across the seam)
        void Put(double at, double length, double level, Func<double, double> voice)
        {
            var i0 = (int)(at * Rate);
            var count = (int)(length * Rate);
            for (var k = 0; k < count; k++) mix[(i0 + k) % n] += level * voice(k / (double)Rate);
        }
        // the strings: a sawtooth's harmonics rolled off (the body's warmth), a bump round the fourth (the bow's bite)
        var strings = Table(k => 1.0 / k * Math.Exp(-0.16 * k) * (k == 4 || k == 5 ? 1.3 : 1), 18);
        // the flute: mostly its fundamental, a little of the next two
        var flute = Table(k => k switch { 1 => 1.0, 2 => 0.22, 3 => 0.09, 4 => 0.03, _ => 0 }, 4);
        // the horn: a brass tone's harmonics, strongest low down and falling off quickly (a horn's bell turned away, its sound mellow)
        var horn = Table(k => Math.Exp(-0.42 * (k - 1)) * (k == 2 || k == 3 ? 1.25 : 1), 10);
        var rng = new Random(1995);

        // A held string note: three voices a few cents apart (a section), vibrato coming in after the attack, a swell to the note's middle
        double String(double t, double hz, double length, double attack, double release, double vib)
        {
            var depth = 0.0045 * vib * Math.Min(1, Math.Max(0, (t - 0.12) / 0.25));
            var v = 0.0;
            foreach (var (cents, rate) in new[] { (-6.0, 5.3), (0.0, 5.7), (7.0, 6.1) })
            {
                var f = hz * Math.Pow(2, cents / 1200);
                var phase = f * t + f * depth * (1 - Math.Cos(2 * Math.PI * rate * t)) / (2 * Math.PI * rate);
                v += Read(strings, phase);
            }
            var env = Math.Min(1, t / attack) * Math.Min(1, Math.Max(0, (length - t) / release));
            return v / 3 * env * (0.85 + 0.15 * Math.Sin(Math.PI * Math.Min(1, t / length)));
        }
        // A plucked note (the bass's, the harp's): harmonics dying away, the high ones first
        double Pluck(double t, double hz, double decay, int harmonics, double bright)
        {
            var v = 0.0;
            for (var k = 1; k <= harmonics; k++)
                v += Math.Pow(bright, k - 1) / k * Math.Sin(2 * Math.PI * hz * k * t) * Math.Exp(-t * decay * (1 + 0.6 * (k - 1)));
            return v * Math.Min(1, t / 0.003);
        }
        // The flute: its tone, vibrato, a breath of noise at the start
        double Flute(double t, double hz, double length)
        {
            var depth = 0.004 * Math.Min(1, Math.Max(0, (t - 0.15) / 0.3));
            var phase = hz * t + hz * depth * (1 - Math.Cos(2 * Math.PI * 5.0 * t)) / (2 * Math.PI * 5.0);
            var breath = (rng.NextDouble() * 2 - 1) * 0.12 * Math.Exp(-t * 14);
            var env = Math.Min(1, t / 0.06) * Math.Min(1, Math.Max(0, (length - t) / 0.12));
            return (Read(flute, phase) + breath) * env;
        }

        // A held horn note: breathed in slowly, swelling to the bar's middle and easing off, a slight waver
        double Horn(double t, double hz, double length)
        {
            var phase = hz * t + hz * 0.0015 * (1 - Math.Cos(2 * Math.PI * 4.6 * t)) / (2 * Math.PI * 4.6);
            var env = Math.Min(1, t / 0.11) * Math.Min(1, Math.Max(0, (length - t) / 0.2));
            return Read(horn, phase) * env * (0.8 + 0.2 * Math.Sin(Math.PI * Math.Min(1, t / length)));
        }

        for (var round = 0; round < Rounds; round++)
        {
            var start = round * Bars * Bar;
            var swell = round == 0 ? 1.0 : 1.15;
            for (var b = 0; b < Bars; b++)
            {
                var at = start + b * Bar;
                var chord = Chords[b];
                // oom: the double bass plucked on the bar's first beat (its root, and an octave over it, softly)
                var root = Hz(chord.Root);
                Put(at, 1.6, 0.42, t => Pluck(t, root, 2.4, 5, 0.55) + 0.35 * Pluck(t, root * 2, 3.0, 3, 0.4));
                // pah-pah: the chord, short and light, on beats two and three (violas and second violins)
                foreach (var beat in new[] { 1, 2 })
                    foreach (var m in chord.Tones)
                    {
                        var hz = Hz(m);
                        Put(at + beat * Beat, Beat * 0.75, 0.085 * swell, t => String(t, hz, Beat * 0.75, 0.018, 0.12, 0.2));
                    }
                // the horns: the chord's third and fifth an octave down, held through the bar (the B section, and all of the second time round)
                if (round == 1 || b is >= 16 and < 24)
                    foreach (var m in chord.Tones.Skip(1))
                    {
                        var hz = Hz(m - 12);
                        Put(at, Bar * 0.96 + 0.2, 0.075 * swell, t => Horn(t, hz, Bar * 0.96));
                    }
                // the harp: a rising arpeggio under the B section's phrase ends and the last bar, in sixteenths across the bar
                if (b is 19 or 23 or 31 || (b == 7 && round == 1))
                {
                    var tones = chord.Tones.Concat(chord.Tones.Select(m => m + 12)).Concat(chord.Tones.Select(m => m + 24)).OrderBy(m => m).ToArray();
                    for (var s = 0; s < 12; s++)
                    {
                        var hz = Hz(tones[Math.Min(tones.Length - 1, s * tones.Length / 12)] - 12);
                        Put(at + s * Bar / 12, 1.8, 0.16, t => Pluck(t, hz, 1.6, 6, 0.6));
                    }
                }
            }
            // the tune: the first violins (and, the second time round, the flute an octave over them)
            foreach (var (bar, beat, note, beats) in Tune)
            {
                var hz = Hz(note);
                var at = start + bar * Bar + beat * Beat;
                var length = beats * Beat * 0.97;
                Put(at, length + 0.05, 0.34, t => String(t, hz, length, beats > 1 ? 0.07 : 0.035, 0.09, beats > 1 ? 1 : 0.5));
                if (round == 1) Put(at, length + 0.05, 0.13, t => Flute(t, hz * 2, length));
            }
        }

        // ---- the hall: a reverb over the loop twice (the second pass kept: its tail at the end has rung on into its start)
        int[] combs = { 557, 593, 641, 677 };
        int[] passes = { 277, 211 };
        var wet = new double[n];
        var buffers = combs.Select(c => new double[c]).ToArray();
        var lows = new double[combs.Length];
        var apBuffers = passes.Select(p => new double[p]).ToArray();
        var positions = new int[combs.Length];
        var apPositions = new int[passes.Length];
        for (var pass = 0; pass < 2; pass++)
            for (var i = 0; i < n; i++)
            {
                var input = mix[i] * 0.3;
                var sum = 0.0;
                for (var c = 0; c < combs.Length; c++)
                {
                    var buf = buffers[c];
                    var y = buf[positions[c]];
                    lows[c] = y * 0.7 + lows[c] * 0.3;
                    buf[positions[c]] = input + lows[c] * 0.8;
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
        for (var i = 0; i < n; i++) result[i] = mix[i] * 0.85 + wet[i] * 0.32;
        // (a gentle low pass over the whole -- the synthesis's edge off -- and the level brought to just under full)
        // (warmed on the loop's last second first, so its start carries on from its end: no click at the seam)
        var lp = 0.0;
        for (var i = n - Rate; i < n; i++) lp += (result[i] - lp) * 0.55;
        for (var i = 0; i < n; i++) { lp += (result[i] - lp) * 0.55; result[i] = lp; }
        var peak = result.Max(Math.Abs);
        for (var i = 0; i < n; i++) result[i] = Math.Tanh(result[i] / peak * 1.1) * 0.9;
        return result;
    }
}

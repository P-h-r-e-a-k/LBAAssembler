using System.Buffers.Binary;
using System.IO;
using System.Text;
using LBAAssembler.Terrain.Temple;

namespace LBAAssembler.Terrain;

// The race items' sounds (the user, 2026-10-19: a sound for each item as it comes into Twinsen's item box, and for some as they are used).
// The program carries them -- the repo's sounds\PickUp\<name>.mp3 and sounds\OnUse\<name>.mp3, embedded by LBAAssembler.csproj and LBRA's
// installer under RaceSounds/ (a glob: a file dropped into either folder is in the next build) -- and the race track's build writes each
// into the game folder as the engine plays it: RACESOUNDS\PICKUP_<NAME>.WAV and RACESOUNDS\USE_<NAME>.WAV (the name upper-cased), a 16-bit
// mono 44.1 kHz WAV (the engine's mixer runs at 44.1 kHz and plays a stereo sample's left channel only: LIB386/AIL/SDL/SAMPLE.CPP), its
// silence at either end trimmed and its level brought to the game's own sound effects' (Loud, Peak).
// A spoken one in another language is the same name with the language's code -- sounds\PickUp\gazogem_FR.mp3, _DE, _SP, _IT, _PO --
// written RACESOUNDS\PICKUP_GAZOGEM_FR.WAV: the engine plays it where the voices are in that language, else the plain one (RACEMOD.CPP
// RaceSoundsRead; the user, 2026-12-21: "The audio played when items are picked up is currently only in English").
//
// Which item plays which file is the engine's table (RACEMOD.CPP s_puSoundName), by those names: a file named there that isn't in the
// folder is silence, so a sound for an item that has none yet is a file of its name dropped into sounds\OnUse (gazogem, goldgazogem,
// yellowBall, greenBall, redBall, fireBall, fake, jetpack, ghost; penguin and oil are there) -- no code to change. (Without a file the
// magic balls play the game's own throw, SAMPLES.HQR's, which a file of theirs replaces; the super jet-pack hums the game's Proto-Pack
// sample as long as it lasts, a jetpack file played once beside it as it is used. The golden Gazogem without files of its own takes the
// Gazogem's.)
//
// A sound at the root of the repo's sounds\ folder (2026-10-20: sounds\firework.mp3, the race game's congratulations) is the race's own,
// not an item's: RACESOUNDS\<NAME>.WAV (FIREWORK.WAV), which the engine plays by that name (RACEMOD.CPP RaceMod_PlaySound). Its loudest
// 100 ms brought to Loud too, but its peaks held under Peak by a limiter rather than the whole sound kept under it (Limited): the fireworks
// are faint crackling between a few sharp bangs whose peaks stand 20 dB over their loudness, and kept under Peak as they were the whole
// sound came out at -43 dB, inaudible beside the music.
internal static class RaceSounds
{
    public const string Folder = "RACESOUNDS";
    public const string ResourcePrefix = "RaceSounds/";
    private const int Rate = 44100;
    // How loud each sound is: its loudest 100 ms brought to Loud (RMS, of full scale: -8 dB), its loudest sample no more than Peak (-1 dB).
    // The game's own effects, which the engine plays as they are, peak at full scale with their loudest 100 ms at -4 to -12 dB, -7.5 on
    // average (SAMPLES.HQR: the thunder 100 -9.7, the bonus 2 and 3 -7.0 and -6.7, the found object 6 -8.4, the magic ball's 8 -7.1:
    // ScriptRoundTrip racesounds levels); the race's sounds a little under them, with room for the car's engine and the music beside them.
    // (By the loudest 100 ms rather than the peak alone: a short click of a sound -- the oil's splat, the penguin's -- peaks well above its
    // loudness and would be quiet beside the rest.)
    public const double Loud = 0.398, Peak = 0.891;
    private const int LoudWindowMs = 100;
    // (quieter than this -- of full scale, about -50 dB -- counts as silence at the ends; a little is kept before the sound's start and
    // after its end, and its last few milliseconds faded out: no click where the cut is)
    private const double Silence = 0.003;
    private const int KeepBeforeMs = 5, KeepAfterMs = 30, FadeMs = 10;
    // (the limiter: a sample over Peak brought down to it, the gain falling LimitAheadMs before it and rising back over LimitReleaseMs)
    private const int LimitAheadMs = 2, LimitReleaseMs = 80;

    // The sounds the program carries: (kind, name, resource), kind "PICKUP" or "USE" -- or "" for one at the folder's root, the race's own
    // -- name as its file has it
    public static List<(string Kind, string Name, string Resource)> Carried()
    {
        var list = new List<(string, string, string)>();
        foreach (var res in typeof(RaceSounds).Assembly.GetManifestResourceNames().Where(r => r.StartsWith(ResourcePrefix, StringComparison.Ordinal)).Order(StringComparer.Ordinal))
        {
            var rel = res[ResourcePrefix.Length..].Replace('\\', '/');
            var slash = rel.IndexOf('/');
            if (slash < 0) { list.Add(("", Path.GetFileNameWithoutExtension(rel), res)); continue; }
            // (the count-down's words, sounds\countdown: the race's own as a root sound is -- COUNT_<voice>_<language>_<3|2|1|GO>.WAV,
            // RACEMOD.CPP count_voice=)
            // (and the boxing crowd's shouts, sounds\crowd: CROWD_<language>_<its number, from 1>.WAV -- RACEMOD.CPP BoxShout, s_boxShouts' order)
            if (rel[..slash].Equals("countdown", StringComparison.OrdinalIgnoreCase) || rel[..slash].Equals("crowd", StringComparison.OrdinalIgnoreCase))
            { list.Add(("", Path.GetFileNameWithoutExtension(rel[(slash + 1)..]), res)); continue; }
            var kind = rel[..slash].ToLowerInvariant() switch { "pickup" => "PICKUP", "onuse" => "USE", _ => null };
            if (kind is null) continue;
            list.Add((kind, Path.GetFileNameWithoutExtension(rel[(slash + 1)..]), res));
        }
        return list;
    }

    // The file a sound is written to, as the engine looks for it (relative to the game folder)
    public static string FileName(string kind, string name) => kind.Length == 0 ? $"{name.ToUpperInvariant()}.WAV" : $"{kind}_{name.ToUpperInvariant()}.WAV";

    // The sounds into the game folder (RACESOUNDS, made afresh: one the program no longer carries goes). Lines for the build's log.
    public static List<string> Install(string gameDirectory)
    {
        var log = new List<string>();
        var folder = Path.Combine(gameDirectory, Folder);
        if (Directory.Exists(folder)) foreach (var old in Directory.GetFiles(folder, "*.WAV")) File.Delete(old);
        var carried = Carried();
        Directory.CreateDirectory(folder);
        // (the boxing ring's bell, made here -- RACEMOD.CPP BoxFrame rings it as each round starts and ends)
        WriteWav(Path.Combine(folder, BellFile), Bell());
        log.Add($"The boxing ring's bell: {BellFile}, made");
        // (and its crowd's roar -- RACEMOD.CPP BoxCheer, at a knock-down and the bout's end)
        WriteWav(Path.Combine(folder, CheerFile), Cheer());
        log.Add($"The boxing crowd's cheer: {CheerFile}, made");
        // (and the town circuit's grandstand's, longer, with clapping -- RACEMOD.CPP DrawCrowd, as Twinsen's car goes by and at the finish)
        WriteWav(Path.Combine(folder, Citadel.CitadelSpectators.Sound), StandCheer());
        log.Add($"The grandstand's cheer: {Citadel.CitadelSpectators.Sound}, made");
        if (carried.Count == 0) return log;
        var made = new List<string>();
        foreach (var (kind, name, res) in carried)
        {
            try
            {
                var pcm = Read(res);
                if (pcm is null) { log.Add($"The race items' sounds: {res} isn't an MP3 or a WAV -- left out"); continue; }
                var (mono, note) = Prepare(pcm, limit: kind.Length == 0);
                if (mono.Length == 0) { log.Add($"The race items' sounds: {res} is silent -- left out"); continue; }
                WriteWav(Path.Combine(folder, FileName(kind, name)), mono);
                made.Add($"{FileName(kind, name)} ({mono.Length / 2 / (double)Rate:0.00} s{note})");
            }
            catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or IndexOutOfRangeException or ArgumentException)
            {
                log.Add($"The race items' sounds: {res}: {error.Message} -- left out");
            }
        }
        log.Add($"The race items' sounds: {made.Count} into {Folder}\\ -- {string.Join(", ", made)}");
        return log;
    }

    // A carried sound's samples, as TempleMusic reads audio (16-bit stereo 44.1 kHz), or null
    private static byte[]? Read(string resource)
    {
        using var s = typeof(RaceSounds).Assembly.GetManifestResourceStream(resource)!;
        var bytes = new MemoryStream();
        s.CopyTo(bytes);
        bytes.Position = 0;
        var head = bytes.GetBuffer();
        if (bytes.Length >= 12 && Encoding.ASCII.GetString(head, 0, 4) == "RIFF" && Encoding.ASCII.GetString(head, 8, 4) == "WAVE") return TempleMusic.ReadWav(bytes);
        if (resource.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase)) return TempleMusic.DecodeMp3(bytes, resource);
        return null;
    }

    // 16-bit stereo samples as the engine's: mono (the two channels' mean), the silence at the ends trimmed, brought to Loud (or Peak; with
    // `limit`, to Loud, its peaks held under Peak: Limited; `loud`: another loudness than Loud). A note for the log (how much it was raised
    // or lowered)
    public static (byte[] Mono, string Note) Prepare(byte[] stereo, bool limit = false, double loud = Loud)
    {
        var frames = stereo.Length / 4;
        var v = new double[frames];
        for (var i = 0; i < frames; i++)
            v[i] = (BinaryPrimitives.ReadInt16LittleEndian(stereo.AsSpan(i * 4)) + BinaryPrimitives.ReadInt16LittleEndian(stereo.AsSpan(i * 4 + 2))) / 65536.0;
        var peak = 0.0;
        foreach (var x in v) peak = Math.Max(peak, Math.Abs(x));
        if (peak <= 0) return (Array.Empty<byte>(), "");
        var floor = Math.Max(Silence, peak * 0.01);
        int first = 0, last = frames - 1;
        while (first < frames && Math.Abs(v[first]) < floor) first++;
        while (last > first && Math.Abs(v[last]) < floor) last--;
        if (first >= frames) return (Array.Empty<byte>(), "");
        first = Math.Max(0, first - KeepBeforeMs * Rate / 1000);
        last = Math.Min(frames - 1, last + KeepAfterMs * Rate / 1000);
        var count = last - first + 1;
        // (the loudest LoudWindowMs's RMS: its loudness as heard)
        var win = Math.Min(count, LoudWindowMs * Rate / 1000);
        double acc = 0, loudest = 0;
        for (var i = 0; i < count; i++)
        {
            acc += v[first + i] * v[first + i];
            if (i >= win) acc -= v[first + i - win] * v[first + i - win];
            if (i >= win - 1) loudest = Math.Max(loudest, acc / win);
        }
        loudest = Math.Sqrt(Math.Max(loudest, 0));
        var gain = limit && loudest > 0 ? loud / loudest : Math.Min(Peak / peak, loudest > 0 ? loud / loudest : double.MaxValue);
        var gains = limit ? Limited(v, first, count, gain) : null;
        var fade = Math.Min(count, FadeMs * Rate / 1000);
        var mono = new byte[count * 2];
        for (var i = 0; i < count; i++)
        {
            var g = (gains is null ? gain : gains[i]) * (i >= count - fade ? (count - i) / (double)fade : 1.0);
            BinaryPrimitives.WriteInt16LittleEndian(mono.AsSpan(i * 2), (short)Math.Clamp((int)Math.Round(v[first + i] * g * 32767), -32768, 32767));
        }
        var db = 20 * Math.Log10(gain);
        var held = gains is null ? "" : $", its peaks held by up to {-20 * Math.Log10(gains.Min() / gain):0.0} dB";
        return (mono, $", {(db >= 0 ? "+" : "")}{db:0.0} dB{held}");
    }

    // A peak limiter's gain for each of `count` samples of `v` from `first`: `gain`, or less where a sample times it would be over Peak --
    // falling to that LimitAheadMs before it (the least a sample over the next few needs), rising back to `gain` over LimitReleaseMs.
    private static double[] Limited(double[] v, int first, int count, double gain)
    {
        var need = new double[count];
        for (var i = 0; i < count; i++) need[i] = Math.Min(gain, Peak / Math.Max(Math.Abs(v[first + i]), 1e-9));
        var ahead = Math.Max(1, LimitAheadMs * Rate / 1000);
        var rise = 1 - Math.Exp(-1.0 / (Rate * LimitReleaseMs / 1000.0));
        var gains = new double[count];
        var now = gain;
        for (var i = 0; i < count; i++)
        {
            var least = need[i];
            for (var k = 1; k <= ahead && i + k < count; k++) least = Math.Min(least, need[i + k]);
            now = Math.Min(least, now + (gain - now) * rise);
            gains[i] = now;
        }
        return gains;
    }

    // The boxing ring's bell (the user, 2026-12-01: "a round timer; the bell"): one strike of a brass bell -- a struck bell's partials (the
    // hum, the prime, the tierce, the quint, the nominal and two over it, each its own ring time), a click of the hammer at the start --
    // 1.6 seconds, as loud as the race's sounds (Prepare's level, Loud)
    public const string BellFile = "BOXBELL.WAV";
    public static byte[] Bell()
    {
        const double F = 880, Seconds = 1.6;
        (double Ratio, double Level, double Ring)[] partials = { (0.5, 0.35, 1.1), (1, 1, 0.9), (1.19, 0.45, 0.6), (1.5, 0.3, 0.5), (2, 0.55, 0.45), (2.52, 0.25, 0.3), (3.01, 0.18, 0.22) };
        var n = (int)(Rate * Seconds);
        var v = new double[n];
        var rnd = new Random(1201);
        for (var i = 0; i < n; i++)
        {
            var t = i / (double)Rate;
            double s = 0;
            foreach (var (ratio, level, ring) in partials) s += level * Math.Exp(-t / ring * 2.2) * Math.Sin(2 * Math.PI * F * ratio * t + ratio);
            if (t < 0.006) s += (rnd.NextDouble() * 2 - 1) * (1 - t / 0.006) * 0.8;
            v[i] = s * Math.Min(1, t / 0.0015);
        }
        var rms = 0.0;
        for (var i = 0; i < Math.Min(n, Rate / 10); i++) rms += v[i] * v[i];
        rms = Math.Sqrt(rms / Math.Min(n, Rate / 10));
        var peak = v.Max(Math.Abs);
        var gain = Math.Min(Loud / Math.Max(rms, 1e-9), Peak / Math.Max(peak, 1e-9));
        var mono = new byte[n * 2];
        for (var i = 0; i < n; i++) BinaryPrimitives.WriteInt16LittleEndian(mono.AsSpan(i * 2), (short)Math.Clamp(Math.Round(v[i] * gain * 32767), -32767, 32767));
        return mono;
    }

    // The boxing crowd's cheer (the user, 2026-12-11: "Let's also add in some lines from the crowd during the boxing, shouting out various
    // things and cheering"): a crowd on its feet, 2.4 seconds -- forty voices, each a voice's buzz (its harmonics to 5 kHz) shaped by an
    // open vowel's formants ("yeah", "hey", "oh", "ah"), at its own pitch, rising as it shouts and falling away, starting in the first half
    // second; under them the room's roar, noise through a band round 1 kHz; as loud as the race's sounds
    public const string CheerFile = "BOXCHEER.WAV";
    public static byte[] Cheer() => BuildMemo.Run("cheer", () => Shouts(2.4, 40, 1211, 0.5, 0));
    // A stand full of people as a car goes by: some thirty voices coming in over a second and more, and `claps` hands clapping through it
    public static byte[] StandCheer() => BuildMemo.Run("cheer", () => Shouts(4.2, 34, 1228, 1.9, 26));
    // (`voices` shouts, each starting within `spread` seconds, over a roar, and so many people clapping)
    private static byte[] Shouts(double Seconds, int voices, int seed, double spread, int claps)
    {
        var n = (int)(Rate * Seconds);
        var v = new double[n];
        var rnd = new Random(seed);
        // (the vowels: their first three formants, Hz)
        (double F1, double F2, double F3)[] vowels = { (750, 1300, 2500), (550, 1850, 2550), (500, 900, 2400), (800, 1200, 2600) };
        static double Envelope(double t, double start, double length)
        {
            var u = t - start;
            if (u < 0 || u > length) return 0;
            return Math.Min(1, u / 0.07) * Math.Min(1, (length - u) / 0.35);
        }
        for (var voice = 0; voice < voices; voice++)
        {
            var (f1, f2, f3) = vowels[rnd.Next(vowels.Length)];
            var pitch = 130 + rnd.NextDouble() * 220;          // (men's and women's voices, shouting high)
            var start = rnd.NextDouble() * spread;
            var length = 1.1 + rnd.NextDouble() * 1.0;
            var level = 0.5 + rnd.NextDouble() * 0.5;
            var vibrato = 4 + rnd.NextDouble() * 3;
            var phase = new double[40];
            for (var k = 0; k < phase.Length; k++) phase[k] = rnd.NextDouble() * Math.PI * 2;
            var first = Math.Max(0, (int)(start * Rate));
            var last = Math.Min(n, (int)((start + length) * Rate));
            var angle = 0.0;
            for (var i = first; i < last; i++)
            {
                var t = i / (double)Rate;
                var u = (t - start) / length;
                // (the shout's pitch: up a fifth by a third of the way, then down past where it started)
                var f0 = pitch * (u < 0.3 ? 1 + 0.5 * u / 0.3 : 1.5 - 0.7 * (u - 0.3) / 0.7) * (1 + 0.015 * Math.Sin(2 * Math.PI * vibrato * t));
                angle += 2 * Math.PI * f0 / Rate;
                double sample = 0;
                for (var k = 1; k * f0 < 5000 && k <= phase.Length; k++)
                {
                    var f = k * f0;
                    var shape = 1 / (1 + Math.Pow((f - f1) / 90, 2)) + 0.6 / (1 + Math.Pow((f - f2) / 110, 2)) + 0.3 / (1 + Math.Pow((f - f3) / 160, 2));
                    sample += shape / k * Math.Sin(k * angle + phase[k - 1]);
                }
                v[i] += level * Envelope(t, start, length) * sample;
            }
        }
        // (the roar: white noise through a band-pass biquad round 1 kHz, Q 0.7, swelling with the voices)
        {
            double w0 = 2 * Math.PI * 1000 / Rate, alpha = Math.Sin(w0) / (2 * 0.7), a0 = 1 + alpha;
            double b0 = alpha / a0, b2 = -alpha / a0, a1 = -2 * Math.Cos(w0) / a0, a2 = (1 - alpha) / a0;
            double x1 = 0, x2 = 0, y1 = 0, y2 = 0;
            for (var i = 0; i < n; i++)
            {
                var t = i / (double)Rate;
                var x = rnd.NextDouble() * 2 - 1;
                var y = b0 * x + b2 * x2 - a1 * y1 - a2 * y2;
                x2 = x1; x1 = x; y2 = y1; y1 = y;
                v[i] += 2.2 * y * Math.Min(1, t / 0.25) * Math.Min(1, (Seconds - t) / 0.9);
            }
        }
        // (the clapping: each pair of hands at its own beat, four or five a second, a burst of noise a few milliseconds long through a
        // resonance of its own, 900 to 2,000 Hz; coming in and dying away one by one)
        for (var pair = 0; pair < claps; pair++)
        {
            double beat = 0.19 + rnd.NextDouble() * 0.08, from = 0.2 + rnd.NextDouble() * 1.0, to = Seconds - 0.1 - rnd.NextDouble() * 1.3, hz = 900 + rnd.NextDouble() * 1100, level = 1.2 + rnd.NextDouble() * 1.6;
            for (var at = from; at < to; at += beat * (0.92 + rnd.NextDouble() * 0.16))
            {
                double c = 2 * Math.Cos(2 * Math.PI * hz / Rate) * 0.985, r2 = 0.985 * 0.985, y1 = 0, y2 = 0;
                var first = (int)(at * Rate);
                for (var i = 0; i < Rate * 0.03 && first + i < n; i++)
                {
                    var y = (rnd.NextDouble() * 2 - 1) * Math.Exp(-i / (Rate * 0.0035)) + c * y1 - r2 * y2;
                    y2 = y1; y1 = y;
                    v[first + i] += level * 0.12 * y;
                }
            }
        }
        // (as loud as the race's sounds: the loudest 100 ms at Loud, the peak no more than Peak)
        var window = Rate / 10;
        var loudest = 0.0;
        for (var i = 0; i + window <= n; i += window / 2)
        {
            var e = 0.0;
            for (var j = i; j < i + window; j++) e += v[j] * v[j];
            loudest = Math.Max(loudest, Math.Sqrt(e / window));
        }
        var peak = v.Max(Math.Abs);
        var gain = Math.Min(Loud / Math.Max(loudest, 1e-9), Peak / Math.Max(peak, 1e-9));
        var mono = new byte[n * 2];
        for (var i = 0; i < n; i++)
        {
            var t = i / (double)Rate;
            var fade = Math.Min(1, (Seconds - t) / 0.01);
            BinaryPrimitives.WriteInt16LittleEndian(mono.AsSpan(i * 2), (short)Math.Clamp(Math.Round(v[i] * gain * fade * 32767), -32767, 32767));
        }
        return mono;
    }

    // A 16-bit mono 44.1 kHz WAV
    public static void WriteWav(string path, byte[] mono) => File.WriteAllBytes(path, Wav(mono));

    public static byte[] Wav(byte[] mono)
    {
        var f = new MemoryStream();
        var w = new BinaryWriter(f);
        w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + mono.Length); w.Write(Encoding.ASCII.GetBytes("WAVE"));
        w.Write(Encoding.ASCII.GetBytes("fmt ")); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16);
        w.Write(Encoding.ASCII.GetBytes("data")); w.Write(mono.Length); w.Write(mono);
        return f.ToArray();
    }

    // A sound of the repo's sounds\House\ folder (<name>.wav or .mp3, the name's case as it likes) as a SAMPLES.HQR entry: a 16-bit mono
    // 44.1 kHz WAV (the engine's mixer plays any rate, 8- or 16-bit), its silence trimmed, as loud as the race's sounds (Prepare) -- or
    // null where the program doesn't carry it. Not the race's: Carried passes over that folder, so it isn't written into RACESOUNDS\.
    // (2026-11-23, the user: "E:\dump\LBAAssembler\sounds\toiletFlush2.wav can we use this sound for the toilet flush sound in Twinsen's
    // house" -- CitadelBathSounds)
    // (`limit` false: a short sharp sound -- Zoe's slaps, CitadelSpanking -- brought up as loud as it goes with its peak under Peak, as the
    // race's own sounds are, rather than to HouseLoud with a limiter holding its peaks: the limiter would flatten the crack of a slap)
    public const double HouseLoud = 0.25;
    public static byte[]? HouseSound(string name, bool limit = true)
    {
        var res = typeof(RaceSounds).Assembly.GetManifestResourceNames().FirstOrDefault(r =>
            r.Replace('\\', '/') is var p && p.StartsWith(ResourcePrefix + "House/", StringComparison.OrdinalIgnoreCase)
            && Path.GetFileNameWithoutExtension(p).Equals(name, StringComparison.OrdinalIgnoreCase));
        if (res is null || Read(res) is not { } pcm) return null;
        // (to the middle of the game's own samples' loudness -- their loudest tenth of a second -12 dB at the median, 590 of them measured
        // -- its peaks held by the limiter: kept whole under Peak as the race's sounds are, the flush's first splash held the rest of it
        // down at -15.6 dB, among the game's quieter third. 2026-12-13)
        var (mono, _) = limit ? Prepare(pcm, limit: true, loud: HouseLoud) : Prepare(pcm);
        return mono.Length == 0 ? null : Wav(mono);
    }
}

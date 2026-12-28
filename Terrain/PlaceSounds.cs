using System.IO;

namespace LBAAssembler.Terrain;

// The new places' own sounds (the user, 2026-12-13: "Revisit all of the soundscapes, see which we can improve, or new sounds we can add"):
// looked over, the places the build makes had the header -- the ambient samples -- of the retail scene each was made in, and what happens
// in them made no sound at all. Made here, our own, as the bathroom's are (Citadel/CitadelBathSounds) and put at SAMPLES.HQR's end -- where
// one is already, that one; 8-bit mono WAV at 22,050 Hz, as the game's own:
//   - the bowling alley (scene 393): the ball's rumble down the boards, a pin going down -- a Franco in a helmet on a chain: the helmet's
//     clang, his thud, the chain's jingle -- and the chains' rattle as the lever hauls the pins up and sets them down. The engine plays them
//     where they happen (RACEMOD.CPP BowlLaneFrame, BOWLMAP.TXT's sounds line), for the alley's bowlers and for Twinsen's own game;
//   - the arcade (scene 401): its machines' attract sounds -- a run of blips, a volley of zaps and a boom, a little win's fanfare -- three
//     short samples in the scene's ambient slots: the game plays one now and then, each time from another side and at another pitch
//     (AMBIANCE.CPP GereAmbiance), so the room never says the same thing twice. Tunes of nobody's: runs up a five-note scale;
//   - the Francos' farm (scenes 399, 388, 389): a loop for each floor beside the mine's drips -- the hydroponics' water trickling under
//     the lamps' hum, the mechanical owls' clockwork, the milking parlour's pulsators over its vacuum pump.
// A loop's length is a whole number of its hum's cycles and of its rhythm's beats, its noise's end faded into its start: no seam. Each is
// short (the engine keeps 600,000 bytes of samples in memory, MAX_SAMPLES_MEM: the game's own ambient loops are 2 to 3 seconds).
internal static class PlaceSounds
{
    private const int Rate = 22050;

    public sealed record Bowling(int Roll, int Knock, int Chains);
    public sealed record Arcade(int Blips, int Zaps, int Fanfare);
    public sealed record Pool(int Cue, int Clack);
    public sealed record Club(int MurmurA, int MurmurB, int Glasses, int Hands);
    public sealed record Cloud(int Gates, int LiftDown);

    public static Bowling InstallBowling(string gameDirectory) => new(Put(gameDirectory, BowlRoll()), Put(gameDirectory, BowlKnock()), Put(gameDirectory, BowlChains()));
    public static Arcade InstallArcade(string gameDirectory) => new(Put(gameDirectory, ArcadeBlips()), Put(gameDirectory, ArcadeZaps()), Put(gameDirectory, ArcadeFanfare()));
    public static Pool InstallPool(string gameDirectory) => new(Put(gameDirectory, PoolCue()), Put(gameDirectory, PoolClack()));
    public static Club InstallClub(string gameDirectory) =>
        new(Put(gameDirectory, ClubMurmur(3901, 7)), Put(gameDirectory, ClubMurmur(3902, 5)), Put(gameDirectory, ClubGlasses()), Put(gameDirectory, ClubHands()));
    public static Cloud InstallCloud(string gameDirectory) => new(Put(gameDirectory, CloudGates()), Put(gameDirectory, CloudLiftDown()));
    public static int InstallShopBell(string gameDirectory) => Put(gameDirectory, ShopBell());
    public static int InstallHydroponics(string gameDirectory) => Put(gameDirectory, Hydroponics());
    public static int InstallClockwork(string gameDirectory) => Put(gameDirectory, Clockwork());
    public static int InstallParlour(string gameDirectory) => Put(gameDirectory, Parlour());
    // (Volcano Island's hot spring, HotSpring.HotSpringRoom: its pools and steam, a loop; the knock of each second of the fire spirit's
    // count; the gauge's notch)
    public static int InstallSpring(string gameDirectory) => Put(gameDirectory, Spring());
    public static int InstallSpringKnock(string gameDirectory) => Put(gameDirectory, SpringKnock());
    public static int InstallSpringNotch(string gameDirectory) => Put(gameDirectory, SpringNotch());

    // The sounds by name, for listening to them outside the game (ScriptRoundTrip placesounds <folder>)
    public static IEnumerable<(string Name, byte[] Wav)> All() => new (string, Func<byte[]>)[]
    {
        ("bowling_ball_roll", BowlRoll), ("bowling_pin_down", BowlKnock), ("bowling_chains_haul", BowlChains),
        ("pool_cue_on_the_white", PoolCue), ("pool_ball_on_ball", PoolClack),
        ("cycle_shop_door_bell", ShopBell),
        ("cloud_pearly_gates_glint", CloudGates), ("cloud_lift_down_harp", CloudLiftDown),
        ("stellas_patrons_murmur_a", () => ClubMurmur(3901, 7)), ("stellas_patrons_murmur_b", () => ClubMurmur(3902, 5)),
        ("stellas_glasses_at_the_bar", ClubGlasses), ("stellas_a_few_hands_clap", ClubHands),
        ("arcade_blips", ArcadeBlips), ("arcade_zaps", ArcadeZaps), ("arcade_fanfare", ArcadeFanfare),
        ("farm_hydroponics_loop", Hydroponics), ("farm_owls_clockwork_loop", Clockwork), ("farm_milking_parlour_loop", Parlour),
        ("hot_spring_pools_loop", Spring), ("hot_spring_count_knock", SpringKnock), ("hot_spring_gauge_notch", SpringNotch),
    }.Select(s => (s.Item1, s.Item2()));

    // ---- the pieces
    private static double Hz(double midi) => 440.0 * Math.Pow(2, (midi - 69) / 12.0);
    // (a two-pole resonator's run over a signal: a ringing band round hz; `wrap`: run twice, the second pass kept -- a loop's end rings on
    // into its start)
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
    // (a one-pole low pass at hz; `wrap` as Ring's)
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
    // (noise for a loop of n samples: its first `fade` samples faded in as the run past its end fades out -- by sine and cosine, the two
    // not alike: the loudness holds through the join)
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
    // (a square wave with no harmonic over 9 kHz: a naive one's fold back down as tones of no key at this rate)
    private static double Square(double t, double hz, double duty = 0.5)
    {
        var v = 0.0;
        for (var k = 1; k * hz < 9000; k++) v += Math.Sin(Math.PI * k * duty) / k * Math.Cos(2 * Math.PI * k * hz * t);
        return v * 4 / Math.PI * 0.5;
    }
    // (what a machine across the room sounds like: the top off, and the room's few echoes after it)
    private static double[] AcrossTheRoom(double[] dry, double tail)
    {
        var n = dry.Length + (int)(tail * Rate);
        var x = new double[n];
        Array.Copy(dry, x, dry.Length);
        x = Low(x, 3400);
        var y = (double[])x.Clone();
        foreach (var (ms, level) in new[] { (23.0, 0.34), (41.0, 0.27), (67.0, 0.2), (97.0, 0.15), (139.0, 0.1), (181.0, 0.07) })
        {
            var d = (int)(ms / 1000 * Rate);
            for (var i = d; i < n; i++) y[i] += level * x[i - d];
        }
        var fade = (int)(0.03 * Rate);
        for (var i = 0; i < fade; i++) y[n - 1 - i] *= i / (double)fade;
        return y;
    }

    // ---- the bowling alley
    // The ball's rumble down the boards, three and a half seconds (the engine stops it where the ball's run ends): the boards' low roar,
    // a band in the middle a small speaker still has, the roar turning over with the ball and ticking over the boards' joins; the ball's
    // landing at its start
    private static byte[] BowlRoll()
    {
        var n = (int)(3.5 * Rate);
        var noise = Noise(n, 393);
        double[] roar = Low(Low(noise, 150), 150), body = Ring(noise, 380, 1.6), wood = Ring(noise, 830, 2.5);
        var rng = new Random(3931);
        var ticks = new double[n];
        for (var at = 0.06; at < 3.4; at += 0.07 + rng.NextDouble() * 0.03)
            for (var k = 0; k < 40; k++) ticks[(int)(at * Rate) + k] += (rng.NextDouble() * 2 - 1) * Math.Exp(-k / 9.0) * (0.5 + rng.NextDouble() * 0.5);
        ticks = Ring(ticks, 640, 7);
        var s = new double[n];
        for (var i = 0; i < n; i++)
        {
            var t = i / (double)Rate;
            var turn = 1 + 0.3 * Math.Sin(2 * Math.PI * 4.6 * t) + 0.12 * Math.Sin(2 * Math.PI * 9.2 * t + 1);
            var run = Math.Min(1, t / 0.05) * (1 - 0.25 * t / 3.5) * Math.Min(1, (3.5 - t) / 0.3);
            var landing = 0.9 * Math.Sin(2 * Math.PI * (62 * t + 40 / 25.0 * (1 - Math.Exp(-25 * t)))) * Math.Exp(-14 * t);
            s[i] = (9 * roar[i] + 2.2 * body[i] + 1.3 * wood[i]) * turn * run + 5 * ticks[i] * run + landing;
        }
        return Wav8(s, 0.9);
    }
    // A pin going down -- a Franco in a helmet on a chain: the helmet's clang (a struck steel bowl's partials, each a pair a few hertz
    // apart), his thud on the deck, the chain's jingle after. Half a second; the engine plays one for each pin, each at its own pitch
    private static byte[] BowlKnock()
    {
        var n = (int)(0.6 * Rate);
        var rng = new Random(3932);
        var s = new double[n];
        (double Hz, double Level, double Decay)[] helmet = { (640, 1.0, 10), (1490, 0.7, 13), (2210, 0.5, 17), (3120, 0.35, 23), (4330, 0.2, 32) };
        var thud = Low(Noise(n, 3933), 260);
        for (var i = 0; i < n; i++)
        {
            var t = i / (double)Rate;
            var clang = 0.0;
            foreach (var (hz, level, decay) in helmet)
                clang += level * (Math.Sin(2 * Math.PI * hz * t) + 0.6 * Math.Sin(2 * Math.PI * (hz * 1.011 + 5) * t + 1)) * Math.Exp(-decay * t);
            var strike = t < 0.004 ? (rng.NextDouble() * 2 - 1) * (1 - t / 0.004) : 0;
            // (the thud a moment after the clang: he lands)
            var u = t - 0.07;
            var body = u > 0 ? 1.1 * Math.Sin(2 * Math.PI * (58 * u + 45 / 30.0 * (1 - Math.Exp(-30 * u)))) * Math.Exp(-13 * u) + 5 * thud[i] * Math.Exp(-28 * u) : 0;
            s[i] = 0.62 * clang * Math.Min(1, t / 0.0015) + 0.5 * strike + 0.55 * body;
        }
        // the chain: a few links knocking together
        foreach (var at in new[] { 0.11, 0.17, 0.26, 0.31, 0.4 })
        {
            double hz = 3600 + rng.NextDouble() * 2600, level = 0.1 + rng.NextDouble() * 0.12;
            for (var k = 0; k < (int)(0.05 * Rate); k++)
            {
                var t = k / (double)Rate;
                s[(int)(at * Rate) + k] += level * (Math.Sin(2 * Math.PI * hz * t) + 0.7 * Math.Sin(2 * Math.PI * hz * 1.47 * t)) * Math.Exp(-90 * t);
            }
        }
        for (var i = 0; i < 400; i++) s[n - 1 - i] *= i / 400.0;
        return Wav8(s, 0.9);
    }
    // The chains' haul, as long as the engine's (BowlLaneFrame: a second up, 0.6 held, a second down): the links rattling thick while
    // they run and thin while they hold, the winch's ratchet under them, the pins set down on the deck at its end
    private static byte[] BowlChains()
    {
        const double Length = 2.8;
        var n = (int)(Length * Rate);
        var rng = new Random(3934);
        var s = new double[n];
        static double Running(double t) => t < 1.0 ? 1 : t < 1.6 ? 0.15 : t < 2.6 ? 0.9 : 0;
        for (var at = 0.0; at < 2.62;)
        {
            var run = Running(at);
            double hz = 2400 + rng.NextDouble() * 4200, level = (0.12 + rng.NextDouble() * 0.3) * (0.5 + 0.5 * run), decay = 70 + rng.NextDouble() * 80;
            for (var k = 0; k < (int)(0.045 * Rate) && (int)(at * Rate) + k < n; k++)
            {
                var t = k / (double)Rate;
                s[(int)(at * Rate) + k] += level * (Math.Sin(2 * Math.PI * hz * t) + 0.6 * Math.Sin(2 * Math.PI * hz * 1.47 * t + 1) + 0.3 * (rng.NextDouble() * 2 - 1)) * Math.Exp(-decay * t);
            }
            at += (0.012 + rng.NextDouble() * 0.03) / Math.Max(0.12, run);
        }
        // the ratchet: a pawl's knock fourteen times a second while the chains run
        var pawl = new double[n];
        for (var at = 0.02; at < 2.6; at += 1 / 14.0)
            if (Running(at) > 0.5)
                for (var k = 0; k < 30; k++) pawl[(int)(at * Rate) + k] += (rng.NextDouble() * 2 - 1) * Math.Exp(-k / 6.0);
        double[] knock = Ring(pawl, 310, 5), wood = Ring(pawl, 920, 6);
        for (var i = 0; i < n; i++)
        {
            var t = i / (double)Rate;
            // (the pins set down: six pairs of boots on the deck, near enough together)
            var u = t - 2.58;
            var down = u > 0 ? 0.8 * Math.Sin(2 * Math.PI * (55 * u + 50 / 30.0 * (1 - Math.Exp(-30 * u)))) * Math.Exp(-16 * u) : 0;
            s[i] = (s[i] + 7 * knock[i] + 3 * wood[i] + down) * Math.Min(1, (Length - t) / 0.05);
        }
        return Wav8(s, 0.85);
    }

    // ---- the alley's pool table (the user, 2026-12-13: "Revisit all of the soundscapes, see which we can improve, or new sounds we can add" -- the table's shot played the
    // museum's button, sample 362, for both its knocks: a stand-in, 0.33 s of a switch's click, -24 dB at its loudest)
    // A knock: a few samples of noise -- the contact -- rung through what was struck (each band: its pitch, how long it rings, how much),
    // a low thump after it (the table's bed taking the knock), then the room
    private static double[] Knock(int seed, double contactMs, (double Hz, double Q, double Level)[] rings, double thumpHz, double thump)
    {
        var n = (int)(0.16 * Rate);
        var rng = new Random(seed);
        var hit = new double[n];
        var contact = (int)(contactMs / 1000 * Rate);
        for (var k = 0; k < contact; k++) hit[k] = (rng.NextDouble() * 2 - 1) * Math.Sin(Math.PI * (k + 0.5) / contact);
        var s = new double[n];
        foreach (var (hz, q, level) in rings)
        {
            var rung = Ring(hit, hz, q);
            var peak = rung.Max(Math.Abs);
            for (var i = 0; i < n; i++) s[i] += level * rung[i] / peak;
        }
        for (var i = 0; i < n; i++)
        {
            var t = i / (double)Rate;
            s[i] += thump * Math.Sin(2 * Math.PI * thumpHz * t) * Math.Exp(-55 * t) * Math.Min(1, t / 0.002);
        }
        // (its first spike held down against what rings after it -- the knock's body is what an 8-bit sample has room for: 6 dB more of
        // it under the same peak)
        var top = s.Max(Math.Abs);
        for (var i = 0; i < n; i++) s[i] = Math.Tanh(2.6 * s[i] / top);
        return s;
    }
    // (a knock's few echoes off the alley's near walls, short: the knock stays a knock)
    private static byte[] NearRoom(double[] dry, double loud)
    {
        var n = dry.Length + (int)(0.1 * Rate);
        var y = new double[n];
        Array.Copy(dry, y, dry.Length);
        foreach (var (ms, level) in new[] { (17.0, 0.2), (31.0, 0.14), (53.0, 0.09), (79.0, 0.05) })
        {
            var d = (int)(ms / 1000 * Rate);
            for (var i = dry.Length - 1; i >= 0; i--) y[i + d] += level * dry[i];
        }
        var fade = (int)(0.02 * Rate);
        for (var i = 0; i < fade; i++) y[n - 1 - i] *= i / (double)fade;
        return Wav8(y, loud);
    }
    // The cue's tip on the white: leather on a ball -- a soft, short tock, the cue's wood ringing a moment under it
    private static byte[] PoolCue() =>
        NearRoom(Knock(3935, 1.6, new[] { (1150.0, 3.0, 1.0), (2300.0, 4.0, 0.5), (640.0, 5.0, 0.45) }, 170, 0.2), 0.8);
    // Ball on ball: two hard balls -- a sharp, bright clack, over in a few thousandths of a second, the slate's thump under it
    private static byte[] PoolClack() =>
        NearRoom(Knock(3936, 0.5, new[] { (3900.0, 5.0, 1.0), (5700.0, 7.0, 0.7), (2500.0, 4.0, 0.45), (8200.0, 8.0, 0.3) }, 210, 0.08), 0.9);

    // ---- Stella Entities (scene 390, the club under the Emerald Moon's reactor; the user, 2026-12-13: "Revisit all of the
    // soundscapes" -- then "room ambience fitting the place"): a club with its patrons round the stage and a bar, and under its lounge music
    // nobody made a sound. Four short ones for the scene's ambient slots, played one at a time now and then, each time from another side
    // and at another pitch (AMBIANCE.CPP GereAmbiance) -- a loop of voices would be heard coming round, these never do:
    //   - the patrons talking, twice: a few voices' murmur (CrowdSounds: no words in it) swelling and dying away, dark, across the room;
    //   - glasses at the bar: a bottle set down, two glasses touched, one again;
    //   - a few pairs of hands clapping a dancer, briefly.
    private static byte[] ClubMurmur(int seed, int voices)
    {
        const double Length = 2.8;
        var talk = CrowdSounds.Murmur(Length, voices, seed, 0.5, 1500, loop: false);
        for (var i = 0; i < talk.Length; i++) talk[i] *= Math.Pow(Math.Sin(Math.PI * i / talk.Length), 0.8);
        return Wav8(AcrossTheRoom(talk, 0.25), 0.7);
    }
    private static byte[] ClubGlasses()
    {
        var n = (int)(1.1 * Rate);
        var s = new double[n];
        var rng = new Random(3903);
        // the bottle set down on the bar: a short low knock
        var knock = Ring(Noise(n, 3904).Select((v, i) => i < 60 ? v * Math.Exp(-i / 14.0) : 0).ToArray(), 420, 3);
        for (var i = 0; i < n; i++) s[i] += 9 * knock[i];
        // the glasses: each a glass's few partials, far apart, the high ones gone first
        foreach (var (at, hz, level) in new[] { (0.21, 2350.0, 1.0), (0.3, 2790.0, 0.8), (0.62, 2350.0, 0.45) })
        {
            var i0 = (int)(at * Rate);
            for (var i = i0; i < n; i++)
            {
                var t = (i - i0) / (double)Rate;
                var ping = Math.Sin(2 * Math.PI * hz * t) * Math.Exp(-11 * t) + 0.5 * Math.Sin(2 * Math.PI * hz * 2.32 * t + 1) * Math.Exp(-19 * t)
                         + 0.25 * Math.Sin(2 * Math.PI * hz * 3.86 * t + 2) * Math.Exp(-34 * t);
                var tick = t < 0.0007 ? (rng.NextDouble() * 2 - 1) * 0.6 : 0;
                s[i] += level * (ping * Math.Min(1, t / 0.0006) + tick);
            }
        }
        var fade = (int)(0.08 * Rate);
        for (var i = 0; i < fade; i++) s[n - 1 - i] *= i / (double)fade;
        return Wav8(s, 0.7);
    }
    private static byte[] ClubHands()
    {
        var hands = CrowdSounds.Applause(1.9, 6, 3905, 900, 2300, 0.3, 0.55);
        // (each clap's first spike held down against its body, as the pool table's knocks': a few hands are all spikes)
        var top = hands.Max(Math.Abs);
        return Wav8(AcrossTheRoom(hands.Select(v => Math.Tanh(2.2 * v / top)).ToArray(), 0.25), 0.75);
    }

    // ---- the cloud over the Elevator Platform (scene 406; the user, 2026-12-13: "Revisit all of the soundscapes, see which we can improve, or new sounds we can add" -- its
    // lift and its gates made no sound). Both play over the cloud's music (Heaven/HeavenMusic: F major with the lydian's B natural, its
    // chords F, G over F, D minor, B flat, G minor, C), at any moment of it -- so both are of the notes that sit in every one of those
    // chords without a semitone against any, and in the music's own tuning:
    //   - the gates: a glint as Twinsen walks through them -- a celesta's high bars struck a few at a time, no tune to it: C and G alone,
    //     up and down three octaves, each softer than the last;
    //   - the lift's way down: a harp's run down through C, D, G and A -- three octaves, a string every fourteenth of a second -- as the
    //     cab sinks into the cloud. (The game's own lift sound, sample 506, is a low clunk on 160 and 230 Hz: beside F, a semitone under
    //     it. It plays on the platform, where the ride up sets off -- not here.)
    private static byte[] CloudGates()
    {
        var n = (int)(1.9 * Rate);
        var s = new double[n];
        var rng = new Random(4061);
        int[] bars = { 84, 91, 96, 103, 108, 103, 96, 91, 96, 84 };   // C6, G6, C7, G7, C8 and back
        for (var k = 0; k < bars.Length; k++)
        {
            double at = k * 0.075 + rng.NextDouble() * 0.02, hz = Hz(bars[k]), level = (1 - k / 14.0) * (0.75 + rng.NextDouble() * 0.25);
            var i0 = (int)(at * Rate);
            for (var i = i0; i < n; i++)
            {
                var t = (i - i0) / (double)Rate;
                // (a struck bar: its note, and its own high partial -- left out where this rate can't hold it)
                var v = Math.Sin(2 * Math.PI * hz * t) * Math.Exp(-5.5 * t) + (hz * 2.76 < 9000 ? 0.3 * Math.Sin(2 * Math.PI * hz * 2.76 * t) * Math.Exp(-15 * t) : 0);
                s[i] += level * v * Math.Min(1, t / 0.0015);
            }
        }
        var fade = (int)(0.25 * Rate);
        for (var i = 0; i < fade; i++) s[n - 1 - i] *= i / (double)fade;
        return Wav8(s, 0.6);
    }
    private static byte[] CloudLiftDown()
    {
        var n = (int)(2.0 * Rate);
        var s = new double[n];
        int[] strings = { 93, 91, 86, 84, 81, 79, 74, 72, 69, 67, 62, 60 };   // A6 down to C4: A, G, D, C in each octave
        for (var k = 0; k < strings.Length; k++)
        {
            double at = k / 14.0, hz = Hz(strings[k]), level = 0.6 + 0.4 * k / (strings.Length - 1);
            var i0 = (int)(at * Rate);
            for (var i = i0; i < n; i++)
            {
                var t = (i - i0) / (double)Rate;
                // (a plucked string: its harmonics dying away, the high ones first)
                var v = 0.0;
                for (var h = 1; h <= 6 && h * hz < 9000; h++) v += Math.Pow(0.6, h - 1) / h * Math.Sin(2 * Math.PI * hz * h * t) * Math.Exp(-t * 2.2 * (1 + 0.6 * (h - 1)));
                s[i] += level * v * Math.Min(1, t / 0.003);
            }
        }
        var fade = (int)(0.3 * Rate);
        for (var i = 0; i < fade; i++) s[n - 1 - i] *= i / (double)fade;
        return Wav8(s, 0.7);
    }

    // ---- the cycle shop's door (scene 398; the user, 2026-12-13: "Revisit all of the soundscapes, see which we can improve, or new sounds we can add" -- "a door bell as
    // Twinsen comes in"): a small brass bell on a spring over the door, knocked by it -- it rings, and twice more, fainter, as the spring
    // settles. A bell's partials (the hum an octave under its note, the third and the fifth over it, the octave, two more above), each a
    // pair a few hertz apart -- a cast bell is never quite round: it shimmers -- the high ones dying first
    private static byte[] ShopBell()
    {
        const double Note = 1870;
        var n = (int)(1.5 * Rate);
        var s = new double[n];
        (double Ratio, double Level, double Decay)[] partials = { (0.5, 0.12, 3.5), (1, 1.0, 4.5), (1.2, 0.3, 6), (1.5, 0.18, 7), (2, 0.55, 8), (2.74, 0.28, 12), (3.76, 0.14, 18) };
        var rng = new Random(398);
        foreach (var (at, strength) in new[] { (0.0, 1.0), (0.12, 0.6), (0.29, 0.36), (0.5, 0.18) })
        {
            var i0 = (int)(at * Rate);
            for (var i = i0; i < n; i++)
            {
                var t = (i - i0) / (double)Rate;
                var v = 0.0;
                foreach (var (ratio, level, decay) in partials)
                    v += level * (Math.Sin(2 * Math.PI * Note * ratio * t) + 0.7 * Math.Sin(2 * Math.PI * (Note * ratio * 1.004 + 3) * t + 1)) * Math.Exp(-decay * t);
                // (the clapper's knock: a thousandth of a second of noise)
                var knock = t < 0.001 ? (rng.NextDouble() * 2 - 1) * 0.8 : 0;
                s[i] += strength * (v * Math.Min(1, t / 0.0008) + knock);
            }
        }
        var fade = (int)(0.1 * Rate);
        for (var i = 0; i < fade; i++) s[n - 1 - i] *= i / (double)fade;
        return Wav8(s, 0.8);
    }

    // ---- the arcade: three machines' attract sounds, each heard across the room
    private static readonly int[] FiveNotes = { 0, 2, 4, 7, 9 };   // (a five-note scale: any run of it is a tune of nobody's)
    private static double[] Notes(IReadOnlyList<(double At, double Length, double Midi, double Level)> notes, double total, Func<double, double, double> voice)
    {
        var s = new double[(int)(total * Rate)];
        foreach (var (at, length, midi, level) in notes)
        {
            var hz = Hz(midi);
            var i0 = (int)(at * Rate);
            for (var k = 0; k < (int)(length * Rate) && i0 + k < s.Length; k++)
            {
                var t = k / (double)Rate;
                s[i0 + k] += level * voice(t, hz) * Math.Min(1, t / 0.002) * Math.Min(1, (length - t) / 0.006);
            }
        }
        return s;
    }
    // A run of blips: a machine counting a score up -- twelve quick notes up and down the scale, a square wave's
    private static byte[] ArcadeBlips()
    {
        var rng = new Random(4011);
        var notes = new List<(double, double, double, double)>();
        var step = 2;
        for (var k = 0; k < 12; k++)
        {
            step = Math.Clamp(step + (k < 7 ? rng.Next(0, 3) : -rng.Next(0, 3)), 0, 9);
            notes.Add((k * 0.062, k == 11 ? 0.2 : 0.05, 69 + 12 * (step / 5) + FiveNotes[step % 5], 0.8));
        }
        return Wav8(AcrossTheRoom(Notes(notes, 0.95, (t, hz) => Square(t, hz) * Math.Exp(-5 * t)), 0.25), 0.8);
    }
    // A volley of zaps and a boom: four shots -- a tone falling fast -- then what they hit
    private static byte[] ArcadeZaps()
    {
        var n = (int)(1.25 * Rate);
        var s = new double[n];
        foreach (var at in new[] { 0.0, 0.17, 0.3, 0.52 })
        {
            double phase = 0;
            for (var k = 0; k < (int)(0.13 * Rate); k++)
            {
                var t = k / (double)Rate;
                var hz = 2100 * Math.Exp(-17 * t) + 240;
                phase += hz / Rate;
                // (a triangle's first harmonics: soft, and none over the rate's half)
                var v = Math.Sin(2 * Math.PI * phase) - Math.Sin(6 * Math.PI * phase) / 9 + (hz < 1500 ? Math.Sin(10 * Math.PI * phase) / 25 : 0);
                s[(int)(at * Rate) + k] += 0.75 * v * Math.Min(1, t / 0.002) * Math.Min(1, (0.13 - t) / 0.02);
            }
        }
        var boom = Low(Noise(n, 4012), 900);
        for (var i = (int)(0.7 * Rate); i < n; i++)
        {
            var t = i / (double)Rate - 0.7;
            // (the old machines' noise: held a few samples at a time, lower as it dies)
            var held = boom[i - i % (4 + (int)(t * 30))];
            s[i] += 3.2 * held * Math.Exp(-7 * t) * Math.Min(1, t / 0.004);
        }
        return Wav8(AcrossTheRoom(s, 0.25), 0.8);
    }
    // A little win's fanfare: up the scale twice and a trill at the top, a thin pulse wave's
    private static byte[] ArcadeFanfare()
    {
        var notes = new List<(double, double, double, double)>();
        var at = 0.0;
        foreach (var step in new[] { 0, 2, 3, 5, 2, 3, 5, 7 }) { notes.Add((at, 0.075, 74 + 12 * (step / 5) + FiveNotes[step % 5], 0.75)); at += 0.08; }
        for (var k = 0; k < 8; k++) { notes.Add((at, 0.045, 74 + 12 + (k % 2 == 0 ? FiveNotes[2] : FiveNotes[4]), 0.7 * (1 - k / 11.0))); at += 0.05; }
        return Wav8(AcrossTheRoom(Notes(notes, at + 0.05, (t, hz) => Square(t, hz, 0.25) * (0.7 + 0.3 * Math.Exp(-30 * t))), 0.25), 0.8);
    }

    // ---- the Francos' farm
    // The grow floor: water trickling through the beds' pipes -- a thin hiss, drops falling into it now and then, each a note rising as a
    // drop's does -- under the lamps' hum (100 Hz and its octave). 2.8 seconds: 280 of the hum's cycles
    private static byte[] Hydroponics()
    {
        var n = (int)(2.8 * Rate);
        var noise = LoopNoise(n, 3991, n / 5);
        double[] hiss = Ring(noise, 2600, 1.2, wrap: true), run = Ring(noise, 1100, 2, wrap: true);
        var s = new double[n];
        for (var i = 0; i < n; i++)
        {
            var t = i / (double)Rate;
            // (the trickle's loudness wandering: whole turns in the loop's length)
            var wander = 1 + 0.25 * Math.Sin(2 * Math.PI * 3 * t / 2.8) + 0.15 * Math.Sin(2 * Math.PI * 7 * t / 2.8 + 2);
            s[i] = (1.0 * hiss[i] + 0.8 * run[i]) * wander + 0.05 * Math.Sin(2 * Math.PI * 100 * t) + 0.03 * Math.Sin(2 * Math.PI * 200 * t + 1);
        }
        var rng = new Random(3992);
        for (var d = 0; d < 13; d++)
        {
            double at = rng.NextDouble() * 2.8, hz = 700 + rng.NextDouble() * 1300, level = 0.12 + rng.NextDouble() * 0.2;
            double phase = 0;
            for (var k = 0; k < (int)(0.06 * Rate); k++)
            {
                var t = k / (double)Rate;
                phase += hz * (1 + 9 * t) / Rate;
                s[((int)(at * Rate) + k) % n] += level * Math.Sin(2 * Math.PI * phase) * Math.Min(1, t / 0.002) * Math.Exp(-70 * t);
            }
        }
        return Wav8(s, 0.8);
    }
    // The hot spring: hot water bubbling up through three pools -- bubbles breaking, each a short note sliding up as it bursts, big slow
    // ones and small quick ones -- under the steam's soft hiss off the hottest, its loudness wandering, and the lava's low rumble
    // through the floor. 3.2 seconds, every wander a whole number of turns in it
    private static byte[] Spring()
    {
        const double Length = 3.2;
        var n = (int)(Length * Rate);
        var noise = LoopNoise(n, 4471, n / 5);
        double[] hiss = Ring(noise, 5200, 0.9, wrap: true), low = Ring(noise, 85, 3, wrap: true), wash = Ring(noise, 900, 1.1, wrap: true);
        var s = new double[n];
        for (var i = 0; i < n; i++)
        {
            var t = i / (double)Rate;
            var wander = 1 + 0.3 * Math.Sin(2 * Math.PI * 2 * t / Length) + 0.18 * Math.Sin(2 * Math.PI * 5 * t / Length + 1.3);
            s[i] = 0.55 * hiss[i] * wander + 2.2 * low[i] + 0.35 * wash[i];
        }
        var rng = new Random(4472);
        for (var b = 0; b < 46; b++)
        {
            var big = b % 4 == 0;
            double at = rng.NextDouble() * Length, hz = big ? 150 + rng.NextDouble() * 120 : 320 + rng.NextDouble() * 500, level = (big ? 0.5 : 0.22) * (0.6 + rng.NextDouble() * 0.6);
            var length = big ? 0.11 : 0.05;
            double phase = 0;
            for (var k = 0; k < (int)(length * Rate); k++)
            {
                var t = k / (double)Rate;
                // (a bubble's note rises as it breaks the surface)
                phase += hz * (1 + (big ? 5 : 8) * t) / Rate;
                s[((int)(at * Rate) + k) % n] += level * Math.Sin(2 * Math.PI * phase) * Math.Min(1, t / 0.004) * Math.Exp(-(big ? 28 : 60) * t);
            }
        }
        return Wav8(s, 0.8);
    }
    // The fire spirit's count: a wooden block knocked once -- two notes of the wood, short -- and a puff of steam after it
    private static byte[] SpringKnock()
    {
        var n = (int)(0.42 * Rate);
        var s = new double[n];
        var puff = Ring(Noise(n, 4481), 4300, 0.8);
        for (var i = 0; i < n; i++)
        {
            var t = i / (double)Rate;
            s[i] = (Math.Sin(2 * Math.PI * 830 * t) + 0.55 * Math.Sin(2 * Math.PI * 1370 * t + 0.4) + 0.2 * Math.Sin(2 * Math.PI * 2610 * t)) * Math.Min(1, t / 0.0015) * Math.Exp(-55 * t)
                 + 1.6 * puff[i] * Math.Min(1, t / 0.05) * Math.Exp(-11 * Math.Max(0, t - 0.05));
        }
        return Wav8(s, 0.7);
    }
    // The gauge's notch: a small stone bowl struck -- a clear note, its partials a bowl's, ringing off in a second
    private static byte[] SpringNotch()
    {
        const double Note = 1175;
        var n = (int)(1.1 * Rate);
        var s = new double[n];
        (double Ratio, double Level, double Decay)[] partials = { (1, 1.0, 4), (2.76, 0.4, 7), (5.4, 0.18, 12), (0.5, 0.1, 3) };
        for (var i = 0; i < n; i++)
        {
            var t = i / (double)Rate;
            foreach (var (ratio, level, decay) in partials)
                s[i] += level * Math.Sin(2 * Math.PI * Note * ratio * t) * Math.Exp(-decay * t) * Math.Min(1, t / 0.002);
            s[i] *= Math.Min(1, (1.1 - t) / 0.08);
        }
        return Wav8(s, 0.6);
    }
    // The owl floor: the mechanical owls' clockwork -- an escapement's tick and tock, five a second, a second one a little slower and
    // fainter beside it, the gears' whirr and the egg belt's low run under them. 2.4 seconds: twelve ticks, eleven of the other's
    private static byte[] Clockwork()
    {
        const double Length = 2.4;
        var n = (int)(Length * Rate);
        var rng = new Random(3881);
        double[] tick = new double[n], tock = new double[n];
        void Knock(double[] into, double at, double level)
        {
            for (var k = 0; k < 24; k++) into[((int)(at * Rate) + k) % n] += level * (rng.NextDouble() * 2 - 1) * Math.Exp(-k / 5.0);
        }
        for (var k = 0; k < 12; k++) Knock(k % 2 == 0 ? tick : tock, k * Length / 12, 1);
        for (var k = 0; k < 11; k++) Knock(k % 2 == 0 ? tock : tick, 0.05 + k * Length / 11, 0.45);
        double[] a = Ring(tick, 2500, 9, wrap: true), b = Ring(tock, 1750, 9, wrap: true);
        var belt = Low(LoopNoise(n, 3882, n / 5), 220, wrap: true);
        var s = new double[n];
        for (var i = 0; i < n; i++)
        {
            var t = i / (double)Rate;
            // (the gears: a whine and its octave, wavering five times a loop)
            var whirr = (Math.Sin(2 * Math.PI * 310 * t) + 0.5 * Math.Sin(2 * Math.PI * 620 * t + 1)) * (0.7 + 0.3 * Math.Sin(2 * Math.PI * 5 * t / Length));
            s[i] = 14 * a[i] + 12 * b[i] + 0.06 * whirr + 0.8 * belt[i];
        }
        return Wav8(s, 0.8);
    }
    // The ant floor: the milking parlour -- the pulsators' beat, once a second: the valve's click, the vacuum drawing (a hiss swelling),
    // the click back, the rest; a second cluster a third of a beat behind, fainter; the vacuum pump's drone under them (49 Hz and its
    // harmonics, a small speaker's share among them). Three seconds: three beats, 147 of the drone's cycles
    private static byte[] Parlour()
    {
        const double Length = 3.0;
        var n = (int)(Length * Rate);
        var noise = LoopNoise(n, 3891, n / 6);
        var hiss = Ring(noise, 1900, 1.5, wrap: true);
        var rng = new Random(3892);
        var clicks = new double[n];
        var draw = new double[n];
        foreach (var (offset, level) in new[] { (0.0, 1.0), (0.33, 0.55) })
            for (var beat = 0; beat < 3; beat++)
            {
                var at = beat + offset;
                foreach (var (click, strength) in new[] { (0.0, 1.0), (0.55, 0.7) })
                    for (var k = 0; k < 30; k++) clicks[((int)((at + click) * Rate) + k) % n] += level * strength * (rng.NextDouble() * 2 - 1) * Math.Exp(-k / 6.0);
                for (var k = 0; k < (int)(0.55 * Rate); k++)
                {
                    var u = k / (0.55 * Rate);
                    draw[((int)(at * Rate) + k) % n] += level * Math.Sin(Math.PI * Math.Pow(u, 0.6));
                }
            }
        double[] valve = Ring(clicks, 1250, 6, wrap: true), body = Ring(clicks, 420, 4, wrap: true);
        var s = new double[n];
        for (var i = 0; i < n; i++)
        {
            var t = i / (double)Rate;
            var drone = 0.0;
            for (var k = 1; k <= 8; k++) drone += Math.Sin(2 * Math.PI * 49 * k * t + k * k) / Math.Pow(k, 1.1);
            s[i] = 1.1 * hiss[i] * draw[i] + 6 * valve[i] + 7 * body[i] + 0.13 * drone * (1 + 0.1 * Math.Sin(2 * Math.PI * 2 * t / Length));
        }
        return Wav8(s, 0.8);
    }

    // ---- as the game's samples
    internal static byte[] Wav8(double[] s, double loud)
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
    internal static int Put(string gameDirectory, byte[] bytes)
    {
        var path = Path.Combine(gameDirectory, "SAMPLES.HQR");
        if (!File.Exists(path)) return -1;
        var count = HqrArchive.CountEntries(path);
        var samples = HqrArchive.Open(path);
        // (the retail archive has empty slots among its last: passed over; 128 back: the build's own sounds are thirty by now -- 2026-12-13, every such helper of the build's looks as far, where they looked 4 to 64 back: past its reach a sound built again into a built folder was appended again, and its number moved)
        for (var k = Math.Max(0, count - 128); k < count; k++)
            if (samples.IsValid(k) && samples.Read(k).AsSpan().SequenceEqual(bytes)) return k;
        HqrWriter.AppendToFile(path, bytes);
        return count;
    }
}

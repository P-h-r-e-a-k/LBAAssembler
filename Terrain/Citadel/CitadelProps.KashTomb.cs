using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Citadel;

// Kash's tomb in the White Leaf Desert's sea cave (scene 113, where the giant clam kept the Pearl -- RaceTrackStory.Desert, KashTomb): the
// user, 2026-11-18, "The place Twinsen currently discovers the helmet we need to redesign, let's redesign it as a tomb of a famous Twinsun
// racer Kash. Let's make this place sombre and respectful to the dead. Let's have a tomb with Kash's helmet placed on top that Twinsen can
// find". A stone tomb on a plinth, its lid a little wider, KASH in gilt letters along both long sides (the etching's 5 x 7 dots); his
// helmet lying on the lid (an actor of its own: gone once Twinsen has it); tall candlesticks either end, their flames lit.
// The body's own x along the tomb, z across it.
internal static partial class CitadelProps
{
    public const int KashTomb = 203, KashHelmet = 204, TombCandle = 205, RecordSlate = 207;
    // (1,750 long: 1,800 till it stood a quarter turn round along the cave's raised floor, 2,048 deep -- RaceTrackStory.Desert, KashTombBeta
    // -- then 1,600, and a little longer again, the user, 2026-11-20: "The tomb, let's make it slightly longer")
    public const float TombLong = 1750, TombDeep = 800, TombPlinth = 110, TombTop = 820, LidOver = 50, LidThick = 110;
    // (the gilt was 106 lit at 0.7: past its row's end on a face full in the light)
    private const int TombStone = 52, TombLidStone = 50, TombPlinthStone = 49, TombGilt = 104;
    private const float TombGiltLight = 0.75f;
    private const float KashDot = 40, KashFoot = 260;
    // (the helmet's place on the lid, at its foot -- +x -- past the name; how far in from the lid's head the name begins and how far it
    // stops short of the helmet)
    private const float KashHelmetAt = 720, KashNameHead = 70, KashNameShort = 230;
    private static readonly Dictionary<char, string[]> KashFont = new()
    {
        ['K'] = new[] { "#...#", "#..#.", "#.#..", "##...", "#.#..", "#..#.", "#...#" },
        ['A'] = new[] { ".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" },
        ['S'] = new[] { ".####", "#....", "#....", ".###.", "....#", "....#", "####." },
        ['H'] = new[] { "#...#", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" },
    };

    public static Body BuildKashTomb(byte[] header)
    {
        var m = new CarMesh("Kash's tomb", new[] { -1 }) { Limit = 1100 };
        Finish chest = new(TombStone, 0.8f), lid = new(TombLidStone, 0.85f), plinth = new(TombPlinthStone, 0.8f), mould = new(51, 0.85f), dark = new(TombPlinthStone, 0.6f);
        // The tomb in one moulded section run round it (Course), from the lid's top down to the floor: the lid's top with its edge cut,
        // the lid's edge, a cove and a fillet under it and the cornice back in to the chest; the chest's wall; a base moulding out to
        // the base course; the plinth in two steps, each with its arris cut. The lid's top at TombTop (the helmet lies on it), the
        // plinth's foot as wide and deep as it was (KashBox)
        {
            const float Cut = 45;
            float top = TombTop, lidLow = TombTop - LidThick;
            Course(m, TombLong / 2 + LidOver - Cut, TombDeep / 2 + LidOver - Cut, lid,
                (0, top, lid, false), (Cut, top - 42, lid, false), (Cut, lidLow + 34, lid, false),
                (Cut - 19, lidLow + 14, mould, true), (Cut - 19, lidLow, mould, true), (Cut - LidOver, lidLow - 22, mould, true),
                (Cut - LidOver, TombPlinth + 102, chest, false), (Cut - LidOver + 20, TombPlinth + 80, mould, false), (Cut - LidOver + 20, TombPlinth, mould, false),
                (Cut - LidOver + 38, TombPlinth, plinth, false), (Cut - LidOver + 50, TombPlinth - 12, plinth, false), (Cut - LidOver + 50, TombPlinth - 52, plinth, false),
                (Cut - LidOver + 68, TombPlinth - 52, plinth, false), (Cut - LidOver + 80, TombPlinth - 64, plinth, false), (Cut - LidOver + 80, 0, plinth, false));
        }
        // The chest's carved panels, each raised with its edge sloped: three along each long side -- a wheel carved in the middle one (Kash
        // was a racer: a tyre, its dished rim, the hub), a lozenge in each beside it -- and one at each end with a chequered flag's
        // squares let into it in two stones
        {
            float low = TombPlinth + 102, high = TombTop - LidThick - 22, mid = (low + high) / 2, hh = (high - low) / 2 - 45;
            const float Proud = 16, Slope = 14;
            void Side(Vector3 origin, Vector3 ax, Vector3 az, bool end) => Placed(m, origin, ax, Vector3.UnitY, az, () =>
            {
                if (end)
                {
                    float hw = TombDeep / 2 - 80;
                    ClubRaised(m, Vector3.Zero, hw, hh, Proud, Slope, chest);
                    float fw = 198, fh = 132, z = Proud + 1;
                    HotelKit.Tiles(m, new Finish(49, 0.8f), Vector3.UnitZ, new Vector3(-fw, -fh, z), new Vector3(fw, -fh, z), new Vector3(fw, fh, z), new Vector3(-fw, fh, z), 6, 4,
                        (i, j) => (i + j) % 2 == 0 ? 54 : 49);
                    return;
                }
                const float Gap = 50, Edge = 60;
                var wide = (TombLong - 2 * Edge - 2 * Gap) / 3;
                for (var k = -1; k <= 1; k++)
                {
                    var c = new Vector3(k * (wide + Gap), 0, 0);
                    ClubRaised(m, c, wide / 2, hh, Proud, Slope, chest);
                    if (k == 0)
                        HotelKit.Lathe(m, c + Vector3.UnitZ * Proud, Vector3.UnitZ, Vector3.UnitX, Vector3.UnitY,
                            new[] { (150f, 0f), (146f, 18f), (128f, 27f), (108f, 13f), (44f, 13f), (40f, 26f), (0f, 30f) }, 10, b => b < 3 ? lid : b == 3 ? dark : mould);
                    else
                    {
                        // (a lozenge: four facets up to a point)
                        Vector3 tip = c + Vector3.UnitZ * (Proud + 20);
                        var cs = new[] { c + new Vector3(105, 0, Proud), c + new Vector3(0, 140, Proud), c + new Vector3(-105, 0, Proud), c + new Vector3(0, -140, Proud) };
                        for (var q = 0; q < 4; q++)
                        {
                            var n = Vector3.Normalize(Vector3.Cross(cs[(q + 1) % 4] - cs[q], tip - cs[q]));
                            HotelKit.Face(m, mould, n, cs[q], cs[(q + 1) % 4], tip);
                        }
                    }
                }
            });
            Side(new Vector3(0, mid, TombDeep / 2), Vector3.UnitX, Vector3.UnitZ, false);
            Side(new Vector3(0, mid, -TombDeep / 2), -Vector3.UnitX, -Vector3.UnitZ, false);
            Side(new Vector3(TombLong / 2, mid, 0), -Vector3.UnitZ, Vector3.UnitX, true);
            Side(new Vector3(-TombLong / 2, mid, 0), Vector3.UnitZ, -Vector3.UnitX, true);
        }
        m.Light = TombGiltLight;
        // KASH in gilt on the lid's top (the user, 2026-11-19: "Let's put the name Kash on the top of the tomb instead of the side"), its
        // letters one above the other down the tomb (the user, 2026-11-20: "have the four letters of KASH the other way, with each letter on
        // top of the other equally spread down the tomb"): K nearest the head, H nearest the foot, evenly spaced over the lid from its head
        // to the helmet; each letter upright as the cave's camera sees the tomb, which stands a quarter turn round (RaceTrackStory.Desert's
        // KashTombBeta, 3072: the tomb's +x to the world's +z, its +z to the world's -x) -- a letter's top towards the head (-x), its
        // left-to-right across the tomb towards -z (the world's +x, down the screen to the right, as the name read before the turn)
        {
            const string text = "KASH";
            var top = TombTop + 3;
            float from = -(TombLong / 2 + LidOver) + KashNameHead, to = KashHelmetAt - KashNameShort;
            var pitch = (to - from) / text.Length;
            for (var c = 0; c < text.Length; c++)
            {
                var rows = KashFont[text[c]];
                var done = new bool[7, 5];
                var letterTop = from + (c + 0.5f) * pitch - 3.5f * KashDot;
                for (var r = 0; r < 7; r++)
                    for (var col = 0; col < 5; col++)
                    {
                        if (rows[r][col] != '#' || done[r, col]) continue;
                        var end2 = col;
                        while (end2 + 1 < 5 && rows[r][end2 + 1] == '#' && !done[r, end2 + 1]) end2++;
                        var bottom = r;
                        while (bottom + 1 < 7 && Enumerable.Range(col, end2 - col + 1).All(i => rows[bottom + 1][i] == '#' && !done[bottom + 1, i])) bottom++;
                        for (var rr = r; rr <= bottom; rr++) for (var i = col; i <= end2; i++) done[rr, i] = true;
                        // (row 0 -- the letter's top -- at the head's side, column 0 -- its left -- furthest towards +z)
                        float x0 = letterTop + r * KashDot, x1 = letterTop + (bottom + 1) * KashDot;
                        float z1 = 2.5f * KashDot - col * KashDot, z0 = 2.5f * KashDot - (end2 + 1) * KashDot;
                        m.Out(new[] { m.P(0, new(x0, top, z0)), m.P(0, new(x1, top, z0)), m.P(0, new(x1, top, z1)), m.P(0, new(x0, top, z1)) }, TombGilt, new Vector3((x0 + x1) / 2, top - 50, (z0 + z1) / 2));
                    }
            }
        }
        return m.ToBody(header);
    }

    // Kash's helmet, lying on the tomb's lid (the body round the tomb's own place: the helmet at its middle, on the lid)
    public const float KashHelmetSize = 190;
    public static Body BuildKashHelmet(byte[] header)
    {
        var m = new CarMesh("Kash's helmet, on his tomb", new[] { -1 });
        m.Light = 0.6f;
        CitadelOveralls.HelmetInto(m, new Vector3(KashHelmetAt, TombTop + KashHelmetSize * 0.5f, 0), KashHelmetSize);
        return m.ToBody(header);
    }

    // A slate of the speedrun records, on the cave's wall either side of the tomb (the user, 2026-11-19: "On the wall either side of the tomb
    // let's add a slate showing best times for runners from LBA1 ... The other side will be for LBA2"): a dark slate board in a wooden frame,
    // its face to +z, chalk rows on it -- its list shown on the screen when Twinsen reads it (RACEMOD.CPP plaque=). Hung on the wall: its
    // box under the floor (KashBox), walked by.
    public const float SlateWide = 520, SlateHigh = 400, SlateLow = 1050;
    private const int SlateStone = 3 * 16 + 1, SlateFrame = 1 * 16 + 5, SlateChalk = 3 * 16 + 11;
    public static Body BuildRecordSlate(byte[] header)
    {
        var m = new CarMesh("a slate of the speedrun records", new[] { -1 });
        const float Mid = SlateLow + SlateHigh / 2;
        Finish wood = new(SlateFrame, 0.85f), slate = new(SlateStone, 0.5f);
        // the frame: a wooden moulding round the slate -- a bead inside, a flat, a slope down to the wall -- the slate set back in it
        ClubFrame(m, new Vector3(0, Mid, 6), SlateWide / 2, SlateHigh / 2, new[] { (0f, 20f), (9f, 29f), (9f, 29f), (22f, 29f), (22f, 29f), (30f, 18f), (30f, 18f), (30f, 0f) }, wood, slate);
        // (the chalk: a title row with a line under it and the list's rows, a name and a time each -- chalk on slate, drawn as it is; each
        // name its own length)
        const float Chalk = 27;
        void Stroke(float x0, float x1, float y, float thick, int colour) =>
            HotelKit.Unlit(m, colour, Vector3.UnitZ, new Vector3(x0, y - thick / 2, Chalk), new Vector3(x1, y - thick / 2, Chalk), new Vector3(x1, y + thick / 2, Chalk), new Vector3(x0, y + thick / 2, Chalk));
        Stroke(-SlateWide * 0.3f, SlateWide * 0.3f, SlateLow + SlateHigh - 48, 16, SlateChalk);
        Stroke(-SlateWide * 0.36f, SlateWide * 0.36f, SlateLow + SlateHigh - 72, 4, SlateChalk - 3);
        for (var r = 0; r < 6; r++)
        {
            var y = SlateLow + SlateHigh - 108 - r * 44;
            Stroke(-SlateWide * 0.43f, -SlateWide * 0.37f, y, 10, SlateChalk - 2);
            Stroke(-SlateWide * 0.33f, -SlateWide * 0.33f + SlateWide * (0.3f + 0.16f * Scatter(r, 3, 207)), y, 10, SlateChalk);
            Stroke(SlateWide * 0.2f, SlateWide * 0.41f, y, 10, SlateChalk);
        }
        // a ledge under it, a stick of chalk and the cloth lying on it
        float ledge = SlateLow - 30 - 10;
        HotelKit.BevelBox(m, new Vector3(0, ledge - 11, 36), new Vector3(SlateWide * 0.8f, 22, 60), 6, wood);
        HotelKit.HardBox(m, new Vector3(-90, ledge + 6, 40), new Vector3(70, 12, 14), new Finish(SlateChalk - 4, 0.8f));
        HotelKit.Cushion(m, new Vector3(110, ledge + 9, 38), new Vector3(52, 10, 24), 2.6f, RedDeepF, 8, 3);
        return m.ToBody(header);
    }
    // (and the tomb's: the engine's box doesn't turn with an actor, and the box its body would make is the square of its mean size, 730
    // either way -- Twinsen walked 250 into its ends and was held 250 off its sides. Its plinth's, in the world's frame as it stands a
    // quarter turn round: 960 across x, 1,960 along z)
    private static short[]? KashBox(int generic) => generic switch
    {
        RecordSlate => new short[] { -300, -16, -20, 300, 0, 80 },
        KashTomb => new short[] { (short)-(TombDeep / 2 + 80), 0, (short)-(TombLong / 2 + 80), (short)(TombDeep / 2 + 80), (short)TombTop, (short)(TombLong / 2 + 80) },
        _ => null,
    };

    // A tall iron candlestick: a round stepped foot, a turned stem with its knops, a drip dish, a church candle -- its top guttered, a
    // run of wax down its side -- the wick and its flame
    public const float CandleStem = 900, CandleWax = 260;
    // (the iron was 33, the tans' row: a salmon candlestick; the wax 15, the palette's first row, no ramp -- half of it drew black)
    private const int CandleIron = 50, CandleWaxColour = 38;
    public static Body BuildTombCandle(byte[] header)
    {
        var m = new CarMesh("a candlestick by Kash's tomb", new[] { -1 });
        Finish iron = new(CandleIron, 0.85f), wax = new(CandleWaxColour, 0.9f);
        float dish = CandleStem + 30, waxTop = dish + CandleWax;
        HotelKit.Turned(m, Vector3.Zero, new[]
        {
            (150f, 0f), (150f, 16f), (132f, 34f), (132f, 34f), (86f, 44f), (44f, 72f), (26f, 110f),
            (26f, 178f), (50f, 204f), (26f, 232f), (22f, 520f), (48f, 552f), (22f, 584f), (24f, CandleStem - 50),
            (58f, CandleStem - 14), (112f, CandleStem + 8), (116f, dish), (116f, dish), (100f, dish - 8), (50f, dish - 8),
        }, 8, iron);
        // (the candle: its rim a little higher than the pool round the wick)
        HotelKit.Turned(m, new Vector3(0, dish - 8, 0), new[] { (52f, 0f), (50f, 30f), (50f, CandleWax + 8), (40f, CandleWax + 8), (28f, CandleWax), (0f, CandleWax) }, 8, wax);
        // (a run of wax down one side, and what has set in the dish)
        Tube(m, new[] { new Vector3(44, waxTop - 4, 22), new Vector3(49, waxTop - 60, 25), new Vector3(50, waxTop - 130, 26), new Vector3(49, waxTop - 168, 25) }, 9, wax, 4,
            radius: i => i == 3 ? 13 : 8 + i);
        HotelKit.Orb(m, new Vector3(60, dish - 6, 30), 20, wax, 5, 3, 0.5f);
        Tube(m, new[] { new Vector3(0, waxTop, 0), new Vector3(2, waxTop + 14, 0) }, 4, new Finish(48, 0.3f), 3, caps: false);
        // the flame (the candle's own: CitadelProps.Flames, on the wick)
        CandleFlame(m, new Vector3(0, CandleStem + 30 + CandleWax + 8, 0), 110, 52, new Vector3(4, 0, 0), 2, 0.4f);
        FitInto(m, x: (-150, 150), y: (0, 1306), z: (-143, 143));
        return m.ToBody(header);
    }
}

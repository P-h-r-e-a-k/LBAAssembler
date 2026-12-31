using System.Numerics;
using LbaBodyStudio;
using static LBAAssembler.Terrain.FrancoFarm.AntKit;

namespace LBAAssembler.Terrain.FrancoFarm;

// The ant floor's barn (the west of the room, FarmRoom.Ants.cs's plan), after a real freestall barn: the feed table along the west rock with
// the feed fence and its headlocks (the ants eat through them from the feed alley), the cubicles two rows head to head on their raised straw
// bed (steel loop dividers on a post between each two places, the ants lying in them), the alleys' scrapers parked at the cross channel with
// the muck they pushed, the barn's fence between the straw yard and the return lane (its footbath's kerbs), the ants' brush in the straw
// yard, the water trough at the crossover. Lamps on the fence posts and the dividers' posts; their pools of light FarmRoom.AntGlows.
// (Sorting: the engine sorts actors by their boxes alone. The feed fence is drawn into the background -- the ants eating at it stand in
// front of it. A divider is a body of its own, its box a thin slice along its line, so each ant lying between two is sorted between them;
// the barn's fence the same along x.)
internal static class AntBarn
{
    public const int FeedFenceNorth = 57, FeedFenceMiddle = 58, FeedFenceSouth = 59, DividerFirst = 60, DividerLast = 66, Scraper = 67,
        BarnFenceNorth = 68, BarnFenceSouth = 69, Brush = 70, CrossTrough = 71, ScraperChain = 202;

    // ---- the plan (the room's units)
    // the feed fence's line (the feed table's east edge) and its three bodies' middles along it (each FenceHalf either side)
    public const int FenceX = 8 * 512, FenceHalf = 2133;
    public static readonly int[] FenceZ = { 19 * 512 + FenceHalf, 19 * 512 + 3 * FenceHalf, 19 * 512 + 5 * FenceHalf };
    // the cubicles: their bed's middle line (the dividers' posts), the dividers' lines along it (a cubicle between each two)
    public const int CubicleX = 14 * 512, CubicleZ0 = 19 * 512, CubicleWidth = 1536, Cubicles = 6;
    // (the end dividers' posts kept on the bed, a little in from its ends)
    public static int DividerZ(int k) => CubicleZ0 + k * CubicleWidth + (k == 0 ? 60 : k == Cubicles ? -60 : 0);
    // where an ant lies in cubicle k of a row (the west row's heads east, the east row's west), her heading
    public static (int X, int Z, int Beta) LyingAt(bool east, int k) => east ? (CubicleX + 860, DividerZ(k) + CubicleWidth / 2, 3072) : (CubicleX - 860, DividerZ(k) + CubicleWidth / 2, 1024);
    // the dividers that carry lamps (a pair over the rows), the lamps' offset out from the posts' line
    public static bool DividerLamp(int k) => k % 2 == 1;
    public const int DividerLampOut = 640;
    // the alleys' middles (the feed alley, the back alley) and where their scrapers are parked (by the cross channel)
    public const int FeedAlleyX = 9 * 512 + 256, BackAlleyX = 18 * 512 + 256, ScraperZ = 18 * 512 + 330;
    // the barn's fence (along the straw yard's east edge): its two bodies' middles and half lengths; the gap between them (z 26-29) the way in
    public const int BarnFenceX = 25 * 512, BarnNorthZ = 18 * 512 + 2048, BarnNorthHalf = 2048, BarnSouthZ = 30 * 512 + 3840, BarnSouthHalf = 3840;
    // the footbath (cells z 21-22 of the return lane) and the brush (in the straw yard by the way in)
    public const int FootbathZ0 = 21 * 512, FootbathZ1 = 23 * 512;
    public static readonly (int X, int Z) BrushAt = (11900, 16600);
    // the trough's bed (cells x 12-15, z 41: raised a layer, water) -- its middle
    public static readonly (int X, int Z) TroughAt = (14 * 512, 41 * 512 + 256);
    // the barn's lamps (x, z): on the feed fence's middle posts, the lamp dividers, the barn fence's
    public static IEnumerable<(int X, int Z)> Lamps =>
        FenceZ.Select(z => (FenceX + 760, z))
            .Concat(Enumerable.Range(0, Cubicles + 1).Where(k => k > 0 && k < Cubicles && DividerLamp(k)).SelectMany(k => new[] { (CubicleX - DividerLampOut, DividerZ(k)), (CubicleX + DividerLampOut, DividerZ(k)) }))
            .Concat(new[] { (BarnFenceX + 720, BarnNorthZ), (BarnFenceX + 720, BarnSouthZ) });

    private static readonly Finish Silage = new(7 * 16 + 3, 1f), SilageDark = new(7 * 16 + 2, 1f), Bristle = new(4 * 16 + 3, 1f);

    public static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> Bodies =>
        new (int, string, Func<byte[], Body>)[]
        {
            (FeedFenceNorth, "the barn's feed fence, north", h => BuildFeedFence(h, 0)),
            (FeedFenceMiddle, "the barn's feed fence, middle", h => BuildFeedFence(h, 1)),
            (FeedFenceSouth, "the barn's feed fence, south", h => BuildFeedFence(h, 2)),
            (Scraper, "an alley scraper and its drive", BuildScraper),
            (ScraperChain, "an alley scraper's chain along its groove", BuildScraperChain),
            (BarnFenceNorth, "the barn's fence, north, and the footbath", h => BuildBarnFence(h, false)),
            (BarnFenceSouth, "the barn's fence, south", h => BuildBarnFence(h, true)),
            (Brush, "the ants' brush", BuildBrush),
            (CrossTrough, "the crossover's water trough", BuildTrough),
        }.Concat(Enumerable.Range(0, Cubicles + 1).Select(k => (DividerFirst + k, $"the cubicles' divider {k}", (Func<byte[], Body>)(h => BuildDivider(h, k)))));

    // (what is past the dividers' boxes is 52 over the floor at most, the footbath's edge 160: stepped on; the scraper's box to its drive and
    // the chain behind it, the brush's to its arm out west -- zvcheck had him 391 and 550 into them)
    public static short[]? Box(int generic) => generic switch
    {
        FeedFenceNorth or FeedFenceMiddle or FeedFenceSouth => new short[] { -700, 0, -FenceHalf, 80, 1400, FenceHalf },
        >= DividerFirst and <= DividerLast => new short[] { -1536, 0, -60, 1536, 1150, 60 },
        Scraper => new short[] { -768, 0, -320, 768, 640, 636 },
        ScraperChain => new short[] { -20, 0, 460, 20, 30, 13200 },
        BarnFenceNorth => new short[] { -50, 0, -BarnNorthHalf, 50, 1100, BarnNorthHalf },
        BarnFenceSouth => new short[] { -50, 0, -BarnSouthHalf, 50, 1100, BarnSouthHalf },
        Brush => new short[] { -814, 0, -260, 260, 2100, 260 },
        CrossTrough => new short[] { -1024, 0, -256, 1024, 430, 256 },
        _ => null,
    };

    // ================================================================================================================================
    // The feed fence (one of its three bodies, its middle the origin on the alley's floor; x = 0 the fence's line, the table west of it a
    // layer up): galvanised posts, the top and bottom rails, the headlocks between them -- a fixed upright and a yellow locking bar for each
    // place, a place every 609 -- the release lever along the top; on the table the feed -- a windrow of silage pushed up to the fence,
    // honeydew cakes on it; on the middle post a lamp on an arm out over the alley.
    private static Body BuildFeedFence(byte[] header, int seg)
    {
        var name = $"the barn's feed fence, {(seg == 0 ? "north" : seg == 1 ? "middle" : "south")}";
        var m = Mesh(name);
        const float H = FenceHalf, Top = 1250, Bottom = 430, Table = 256;
        // posts (the last body's end post too)
        var posts = new List<float> { -H + 60, -H / 3, H / 3 };
        if (seg == 2) posts.Add(H - 60);
        foreach (var pz in posts) Post(m, new Vector3(0, 0, pz), Top + 60, 40, Galv, 8);
        Pipe(m, 30, Galv, 8, 0, -1, new Vector3(0, Top, -H), new Vector3(0, Top, H));
        Pipe(m, 26, Galv, 8, 0, -1, new Vector3(0, Bottom, -H), new Vector3(0, Bottom, H));
        // the headlocks: a place every 609 (seven a body)
        for (var k = 0; k < 7; k++)
        {
            var zc = -H + 305 + k * 609;
            Pipe(m, 17, Galv, 6, 0, -1, new Vector3(0, Bottom, zc - 190), new Vector3(0, Top, zc - 190));
            Pipe(m, 18, Yellow, 6, 0, 6, new Vector3(0, Bottom + 20, zc + 150), new Vector3(0, Top - 30, zc + 240));
            // (the lock's pivot block on the bottom rail)
            Hard(m, new Vector3(0, Bottom + 34, zc + 150), new Vector3(66, 52, 70), 4, SteelDark);
        }
        // the release lever: a rod along over the top rail, its handle at the body's north end
        Pipe(m, 13, Yellow, 5, 0, 6, new Vector3(30, Top + 70, -H + 40), new Vector3(30, Top + 70, H - 40));
        Pipe(m, 16, RedPaint, 6, 40, 10, new Vector3(30, Top + 70, -H + 120), new Vector3(150, Top + 200, -H + 120), new Vector3(150, Top + 330, -H + 120));
        // the feed on the table: a windrow of silage pushed up to the fence, its lumps, honeydew cakes on it
        for (var k = 0; k < 3; k++)
        {
            var zc = -H + 711 + k * 1422;
            HotelKit.Cushion(m, new Vector3(-330, Table + 95, zc), new Vector3(250 - 20 * (k % 2), 110, 700), 2.2f, k == 1 ? SilageDark : Silage, 10, 4);
            Hard(m, new Vector3(-280 + 60 * k, Table + 215, zc - 220 + 90 * k), new Vector3(120, 50, 110), 4, Honey, HoneyDark);
        }
        // the table's kerb plate (steel, its lip catching the light)
        Bar(m, new Vector3(-30, Table + 40, -H), new Vector3(-30, Table + 40, H), Y, 60, 80, 12, SteelDark);
        // the lamp: the middle post carried up, an arm out east over the alley, the lamp hung from it
        Pipe(m, 30, Galv, 6, 0, 8, new Vector3(0, Top + 60, 0), new Vector3(0, 2700, 0));
        Bar(m, new Vector3(0, 2620, 0), new Vector3(820, 2620, 0), Y, 60, 80, 10, Galv);
        Pipe(m, 12, GalvDark, 5, 0, -1, new Vector3(0, 2380, 0), new Vector3(560, 2610, 0));
        HangingLamp(m, new Vector3(760, 2280, 0), 180, Enamel);
        // and on the north body a sign: "FEED"
        if (seg == 0) Sign(m, new Vector3(40, Top + 250, -H / 3 - 520), X, 560, 220, Enamel, "FEED", 32, 6 * 16 + 2, GreenPaint);
        return Done(m, header, name);
    }

    // ================================================================================================================================
    // A cubicles' divider (one of seven: k 0-6 north to south, its line the origin on the bed's top, x = 0 the bed's middle): the post on the
    // bed's middle line, a steel loop out over each row (the "comfort" shape: the top rail out from the post, down round the end, back low
    // to the post), the number plates of the cubicles south of it on the post, straw bedding tucked in them; every other one a lamp post --
    // carried up, a cross arm, a lamp over each row.
    private static Body BuildDivider(byte[] header, int k)
    {
        var name = $"the cubicles' divider {k}";
        var m = Mesh(name);
        Post(m, Vector3.Zero, 1160, 42, Galv, 8);
        foreach (var s in new[] { -1f, 1f })
        {
            Pipe(m, 24, Galv, 6, 140, -1, new Vector3(s * 36, 1060, 0), new Vector3(s * 980, 930, 0), new Vector3(s * 1300, 640, 0), new Vector3(s * 1160, 330, 0), new Vector3(s * 36, 360, 0));
            // (the loop's clamps on the post)
            Hard(m, new Vector3(s * 52, 1060, 0), new Vector3(60, 70, 80), 4, SteelDark);
            Hard(m, new Vector3(s * 52, 360, 0), new Vector3(60, 70, 80), 4, SteelDark);
            if (k < Cubicles)
            {
                // the number plate of the cubicle south of it, facing south (west row 1-6, east row 7-12)
                var number = (s < 0 ? k + 1 : Cubicles + k + 1).ToString();
                var c = new Vector3(s * 150, 820, 60);
                Hard(m, c, new Vector3(number.Length > 1 ? 220 : 170, 130, 16), 4, Enamel);
                Text(m, number, c + new Vector3(-TextWidth(number, 18) / 2, 45, 10), X, -Y, 18, Z, 12 * 16 + 2, 0.4f);
                // straw bedding tucked in the cubicle south of it: tufts along its tail end and up at its head
                // (heaps, not pads: each a rounded mound with a smaller one against it, lit round -- the user, 2026-12-11: "A lot of the
                // farm models look flat and need revisiting"; no higher than the 52 the pads were: stepped on)
                foreach (var (tx, tz, w) in new[] { (1220f, 420f, 220f), (1290f, 900f, 260f), (1180f, 1230f, 200f), (300f, 760f, 240f) })
                {
                    var dark = ((int)tx + (int)tz) % 3 == 0;
                    Mound(m, new Vector3(s * tx, 0, tz), w * 0.66f, w * 0.52f, 52, dark ? StrawDark : Straw, 7, tx * 0.013f);
                    Mound(m, new Vector3(s * tx + w * 0.42f, 0, tz + w * 0.3f), w * 0.36f, w * 0.3f, 38, dark ? Straw : StrawDark, 6, tz * 0.017f);
                }
            }
        }
        if (k > 0 && k < Cubicles && DividerLamp(k))
        {
            Pipe(m, 30, Galv, 6, 0, 8, new Vector3(0, 1160, 0), new Vector3(0, 2900, 0));
            Bar(m, new Vector3(-DividerLampOut - 120, 2820, 0), new Vector3(DividerLampOut + 120, 2820, 0), Y, 60, 80, 10, Galv);
            foreach (var s in new[] { -1f, 1f })
                HangingLamp(m, new Vector3(s * DividerLampOut, 2420, 0), 260, Enamel);
        }
        return Done(m, header, name);
    }

    // ================================================================================================================================
    // An alley's scraper, parked at the alley's north end by the cross channel (its middle the origin on the floor; north the channel): the
    // blade across the alley -- a steel plate on its rubber squeegee, its wings' ends turned forward, braced behind, its tow bar and guide
    // shoe -- the muck it pushed heaped before it, its chain back south along the alley's groove; its drive in the alley's east corner (the
    // gear motor, the chain's sprocket under its guard, the control box with its stop button and lights on a post).
    private static Body BuildScraper(byte[] header)
    {
        const string name = "an alley scraper and its drive";
        var m = Mesh(name);
        const float W = 640;
        // the blade
        Bar(m, new Vector3(-W, 150, 0), new Vector3(W, 150, 0), Y, 230, 46, 10, Galv);
        Bar(m, new Vector3(-W, 24, -6), new Vector3(W, 24, -6), Y, 46, 60, 8, Rubber);
        foreach (var s in new[] { -1f, 1f })
        {
            Bar(m, new Vector3(s * W, 150, 0), new Vector3(s * (W + 90), 150, -150), Y, 230, 40, 8, Yellow);
            // its braces back to the tow bar
            Bar(m, new Vector3(s * (W - 60), 200, 20), new Vector3(s * 90, 140, 320), Y, 50, 40, 6, GalvDark);
        }
        Bar(m, new Vector3(0, 120, 20), new Vector3(0, 90, 420), X, 80, 70, 10, GalvDark);
        Hard(m, new Vector3(0, 40, 380), new Vector3(140, 80, 160), 10, SteelDark);
        // the muck it pushed: a ridge along the blade's front, lumps on it
        HotelKit.Cushion(m, new Vector3(0, 70, -190), new Vector3(W + 20, 90, 150), 2.2f, Dung, 10, 4);
        foreach (var (x, z) in new[] { (-380f, -230f), (140f, -260f), (460f, -200f) })
            HotelKit.Cushion(m, new Vector3(x, 130, z), new Vector3(110, 60, 90), 2.2f, DungWet, 6, 3);
        // (its chain back along the alley is BuildScraperChain's)
        // the drive in the east corner: the gear motor on its plinth, the sprocket's guard, the control box on a post
        var d = new Vector3(W - 40, 0, -60);
        Hard(m, d + new Vector3(0, 60, 0), new Vector3(300, 120, 380), 14, Concrete);
        HardOn(m, d + new Vector3(0, 120, 0), new Vector3(240, 260, 260), 20, Housing, HousingDark);
        HotelKit.Lathe(m, d + new Vector3(0, 250, 130), Z, X, Y, new[] { (0f, 0f), (110f, 0f), (110f, 300f), (80f, 330f), (0f, 330f) }, 8, _ => BluePaint);
        HotelKit.Lathe(m, d + new Vector3(-130, 190, 0), -X, Z, Y, new[] { (0f, 0f), (150f, 0f), (150f, 60f), (0f, 60f) }, 8, _ => Yellow);
        Pipe(m, 12, SteelDark, 4, 0, -1, d + new Vector3(-150, 120, 0), new Vector3(60, 40, 300));
        var post = d + new Vector3(-60, 0, 320);
        Upright(m, post, 1000, 60, GalvDark);
        var box = post + new Vector3(0, 1000, 40);
        Hard(m, box, new Vector3(220, 280, 120), 16, Housing);
        HotelKit.Lathe(m, box + new Vector3(0, 40, 60), Z, X, Y, new[] { (0f, 0f), (46f, 0f), (46f, 30f), (34f, 44f), (0f, 48f) }, 8, _ => RedPaint);
        foreach (var (lx, c) in new[] { (-60f, LedGreen), (60f, GlowAmber) })
            Lit(m, c, Z, box + new Vector3(lx - 18, 84, 61), box + new Vector3(lx + 18, 84, 61), box + new Vector3(lx + 18, 112, 61), box + new Vector3(lx - 18, 112, 61));
        return Done(m, header, name);
    }

    // The scraper's chain back along the alley's groove, to its return wheel at the far end (the scraper's origin): painted into the
    // background, walked over. In the scraper's own body until 2026-12-31: the scraper's drawing then took in the whole alley and the
    // straw bed beside it, and the bricks the engine puts back over a thing's drawing -- those in front of the scraper's own place --
    // came over whoever stood on the bed's straw (the user: "We need to check the draw order in the ant farm", Twinsen in it to his waist)
    private static Body BuildScraperChain(byte[] header)
    {
        const string name = "an alley scraper's chain";
        var m = Mesh(name);
        Pipe(m, 14, SteelDark, 4, 0, -1, new Vector3(0, 40, 460), new Vector3(0, 14, 1200), new Vector3(0, 12, 13200));
        return Done(m, header, name);
    }

    // ================================================================================================================================
    // The barn's fence between the straw yard and the return lane (x = 0 its line, its middle the origin): posts, three rails, a lamp post
    // in its middle with an arm out over the lane. The north body: the footbath's kerbs across the lane and its sign. The south: its gate
    // swung open back along it at its north end (the way into the yard).
    private static Body BuildBarnFence(byte[] header, bool south)
    {
        var name = south ? "the barn's fence, south" : "the barn's fence, north, and the footbath";
        var m = Mesh(name);
        float h = south ? BarnSouthHalf : BarnNorthHalf;
        var step = south ? 1280f : 1024f;
        for (var z = -h + 40; z < h - 300; z += step) Post(m, new Vector3(0, 0, z), 1100, 38, Galv, 6);
        Post(m, new Vector3(0, 0, h - 40), 1100, 38, Galv, 6);
        foreach (var rh in new[] { 360f, 690f, 1010f }) Pipe(m, 24, Galv, 6, 0, -1, new Vector3(0, rh, -h + 30), new Vector3(0, rh, h - 30));
        // the lamp
        Pipe(m, 28, Galv, 6, 0, 8, new Vector3(0, 1100, 0), new Vector3(0, 2700, 0));
        Bar(m, new Vector3(-60, 2620, 0), new Vector3(800, 2620, 0), Y, 60, 80, 10, Galv);
        Pipe(m, 12, GalvDark, 5, 0, -1, new Vector3(0, 2380, 0), new Vector3(560, 2610, 0));
        HangingLamp(m, new Vector3(720, 2280, 0), 180, Enamel);
        if (!south)
        {
            // the footbath's kerbs across the lane (its water the floor's), their yellow noses; its sign on the fence
            foreach (var bz in new[] { FootbathZ0 - BarnNorthZ, FootbathZ1 - BarnNorthZ })
            {
                Bar(m, new Vector3(40, 50, bz), new Vector3(1530, 50, bz), Y, 150, 100, 18, Concrete);
                Bar(m, new Vector3(40, 104, bz), new Vector3(1530, 104, bz), Y, 60, 14, 0, Yellow);
            }
            Sign(m, new Vector3(36, 1300, (FootbathZ0 + FootbathZ1) / 2 - BarnNorthZ), X, 820, 200, Enamel, "FOOTBATH", 22, 10 * 16 + 2, BluePaint);
            // a boot brush by it
            Hard(m, new Vector3(260, 60, FootbathZ0 - BarnNorthZ - 260), new Vector3(300, 120, 160), 14, GreenPaint);
            Hard(m, new Vector3(260, 140, FootbathZ0 - BarnNorthZ - 260), new Vector3(240, 40, 110), 4, Bristle);
        }
        else
        {
            // the gate, swung open back along the fence at its north end (on the lane's side)
            var g0 = new Vector3(70, 0, -h + 60);
            Pipe(m, 20, Galv, 6, 60, 8, g0 + new Vector3(0, 140, 0), g0 + new Vector3(0, 1000, 0), g0 + new Vector3(0, 1000, 1400), g0 + new Vector3(0, 140, 1400), g0 + new Vector3(0, 140, 20));
            foreach (var rh in new[] { 430f, 720f }) Pipe(m, 15, Galv, 5, 0, -1, g0 + new Vector3(0, rh, 0), g0 + new Vector3(0, rh, 1400));
            Hard(m, g0 + new Vector3(0, 860, 1380), new Vector3(70, 90, 60), 10, RedPaint);
        }
        return Done(m, header, name);
    }

    // ================================================================================================================================
    // The ants' brush (its post the origin): a stout post, the swing arm out west at its head, the motor on the arm's end, the big round
    // brush hung under it -- its bristles in bands -- for the ants to scratch their backs on
    private static Body BuildBrush(byte[] header)
    {
        const string name = "the ants' brush";
        var m = Mesh(name);
        Post(m, Vector3.Zero, 2000, 60, Galv, 8);
        var arm = new Vector3(-560, 1900, 0);
        Bar(m, new Vector3(30, 1900, 0), arm, Y, 90, 110, 14, Yellow);
        Hard(m, new Vector3(0, 1900, 0), new Vector3(170, 160, 170), 20, SteelDark);
        HotelKit.Lathe(m, arm + new Vector3(0, -340, 0), Y, X, Z, new[] { (0f, 0f), (150f, 0f), (160f, 40f), (160f, 230f), (120f, 300f), (0f, 300f) }, 8, _ => Housing);
        // the brush: its core's caps, its bristles in bands (red, a dark band between)
        var b0 = arm + new Vector3(0, -1260, 0);
        HotelKit.Lathe(m, b0, Y, X, Z, new[] { (0f, -10f), (150f, -10f), (240f, 60f), (250f, 200f), (220f, 280f), (250f, 360f), (250f, 520f), (220f, 600f), (250f, 680f), (250f, 840f), (170f, 900f), (0f, 910f) }, 10,
            i => i is 3 or 7 ? RubberLight : Bristle);
        Pipe(m, 30, SteelDark, 6, 0, -1, b0 + Y * 900, b0 + Y * 930);
        return Done(m, header, name);
    }

    // ================================================================================================================================
    // The crossover's water trough (its bed's middle the origin on the main level; its water the floor's raised cells): the galvanised
    // rim round its top, the float valve's cover at its east end, the supply pipe up out of the floor, a ball float, the drain's handle
    private static Body BuildTrough(byte[] header)
    {
        const string name = "the crossover's water trough";
        var m = Mesh(name);
        const float Hx = 1000, Hz = 236, Top = 256;
        // (a capping of chamfered steel angle round the bed's top, mitre plates at its corners, cross stays over the water, in place of
        // one thin tube: the user, 2026-12-11: "A lot of the farm models look flat and need revisiting")
        Bar(m, new Vector3(-Hx - 20, Top + 24, Hz - 14), new Vector3(Hx + 20, Top + 24, Hz - 14), Z, 64, 48, 14, Galv);
        Bar(m, new Vector3(-Hx - 20, Top + 24, -Hz + 14), new Vector3(Hx + 20, Top + 24, -Hz + 14), Z, 64, 48, 14, Galv);
        Bar(m, new Vector3(Hx - 12, Top + 24, -Hz + 40), new Vector3(Hx - 12, Top + 24, Hz - 40), X, 64, 48, 14, Galv);
        Bar(m, new Vector3(-Hx + 12, Top + 24, -Hz + 40), new Vector3(-Hx + 12, Top + 24, Hz - 40), X, 64, 48, 14, Galv);
        foreach (var (sx, sz) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) })
        {
            HotelKit.BevelBox(m, new Vector3(sx * (Hx - 30), Top + 30, sz * (Hz - 30)), new Vector3(120, 68, 110), 14, SteelDark, Steel);
            Bolt(m, new Vector3(sx * (Hx - 30), Top + 64, sz * (Hz - 30)), Y, 16, SteelBright);
        }
        foreach (var sx in new[] { -520f, -40f })
            Bar(m, new Vector3(sx, Top + 30, -Hz + 40), new Vector3(sx, Top + 30, Hz - 40), X, 50, 30, 9, GalvDark);
        Lit(m, Glint, Y, new Vector3(-760, Top + 4, -60), new Vector3(-600, Top + 4, -120), new Vector3(-580, Top + 4, -80), new Vector3(-740, Top + 4, -20));
        HotelKit.BevelBox(m, new Vector3(Hx - 190, Top + 100, 0), new Vector3(260, 150, 2 * Hz - 90), 24, Galv, Steel);
        Bar(m, new Vector3(Hx - 330, Top + 150, -120), new Vector3(Hx - 330, Top + 150, 120), X, 20, 30, 8, SteelDark);
        Pipe(m, 18, Copper, 6, 50, -1, new Vector3(Hx + 60, 0, -120), new Vector3(Hx + 60, Top + 60, -120), new Vector3(Hx - 40, Top + 60, -120));
        HotelKit.Orb(m, new Vector3(Hx - 420, Top + 30, 40), 70, Orange, 8, 4);
        Pipe(m, 10, GalvDark, 4, 0, -1, new Vector3(Hx - 360, Top + 40, 30), new Vector3(Hx - 260, Top + 80, 0));
        Pipe(m, 14, RedPaint, 6, 30, 8, new Vector3(-Hx + 80, Top + 20, 0), new Vector3(-Hx + 80, Top + 160, 0), new Vector3(-Hx + 200, Top + 160, 0));
        return Done(m, header, name);
    }
}

using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Citadel;

// The cycle shop (CitadelCycleShop, scene 398; the user, 2026-11-20: "Let's change 'Citadel Island, Baggage claim building, 1st scene
// (room #7)' into a cycle sale and repair shop ... He should also offer bikes for sale that Twinsen will never be able to afford 1000, 2000,
// 5000"; and "Let's add the hoverboard as a used item left behind in a corner of the cycle shop").
// Redesigned 2026-11-21 evening, after looking at how high-end racing bike shops are fitted out (the user: "Let's redesign the cycle shop
// based on your new research ... Let's call the place 'Citadel Cycles' Let's not put the text in all capitals as this is ugly and hard to
// read"): few bikes, each shown like a piece in a gallery -- the champion's on a lit plinth under a lamp, the racing bike hung on the wall,
// the town bike on a floor stand, each with its price tag; the shop's racing past on the walls -- a penny-farthing, signed jerseys; the
// workshop on show, its tool wall and bench by the repair stand; a fitting bike on its trainer and a stand of saddles; a little coffee bar
// for the racers; and the shop's name over it all, white on black. Outside, over the baggage claim's old sign on its door, a banner.
//   - the bikes: Twinsen's and Zoe's bike's shape (BuildBike), upright now (AddBike), the racing ones with drop bars;
//   - the Hoverboard left behind, standing on its tail and leaning back against the wall behind it (its back, -z, to the wall), its deck
//     to the room: the item's own board (CitadelHoverboard.Faces), the same as Twinsen rides.
internal static partial class CitadelProps
{
    public const int ShopBikeTown = 211, ShopBikeRacing = 212, ShopBikeChampion = 213, LeaningBoard = 214;
    // (since the shop became a room of its own, CitadelCycleShop -- the user, 2026-11-21: "Let's just design an awesome cycle shop": its back
    // doorway through to the baggage claim, the repair stand a bike is clamped on, the wall of wheels for sale)
    public const int ShopDoorway = 215, RepairStand = 216, WheelWall = 217, ShopSign = 218;
    // (the redesign, 2026-11-21 evening)
    public const int PennyFarthing = 219, Tandem = 220, FitBike = 221, SaddleStand = 222, JerseyWall = 223, ToolWall = 224, CafeBar = 225,
                     ShopBanner = 226, ShowPlinth = 227, RepairBike = 228;
    // (the coffee bar remodelled, 2026-12-11: the cup of coffee served on it)
    public const int CoffeeCup = 229;
    private const int ShopGold = 106, ShopTeal = 150, ShopSteel = 56, ShopRubber = 48, ShopWood = 20, ShopWoodLight = 25, ShopDark = 49;
    private const int ShopRed = 66, ShopCream = 36, ShopWhite = 62, ShopYellow = 6 * 16 + 13, ShopBlue = 197;
    // (unlit, as drawn: the sign's and the banner's -- white on near black, a red rule; the price tags white)
    private const int InkWhite = 63, InkBlack = 49, InkRed = 70, TagWhite = 62;
    // (how far the board leans back from upright, and how far its foot stands out from the wall: its top against it)
    private const float BoardLean = 0.26f;
    // a bike's wheel's radius, its hubs either side of the bottom bracket, its seat's height (AddBike)
    public const float BikeWheel = 270, BikeBase = 520, BikeSeat = 760;
    // the racing bike's height on the wall (its wheels' foot), the plinth's top
    public const float HungLow = 560, PlinthTop = 220;

    internal static IEnumerable<(int, string, Func<byte[], Body>)> CycleShopBodies() => new (int, string, Func<byte[], Body>)[]
    {
        (ShopBikeTown, "the cycle shop's town bike, on its stand", BuildShopTownBike),
        (ShopBikeRacing, "the cycle shop's racing bike, hung on the wall", BuildShopHungBike),
        (ShopBikeChampion, "the cycle shop's champion's bike", BuildShopChampionBike),
        (LeaningBoard, "the Hoverboard, left behind in the cycle shop", BuildLeaningBoard),
        (ShopDoorway, "the cycle shop's back door, shut", BuildShopDoorway),
        (RepairStand, "the cycle shop's repair stand", BuildRepairStand),
        (WheelWall, "the cycle shop's wall of wheels", BuildWheelWall),
        (ShopSign, "the cycle shop's sign: Citadel Cycles", BuildShopSign),
        (PennyFarthing, "the cycle shop's penny-farthing", BuildPennyFarthing),
        (Tandem, "the cycle shop's tandem", BuildTandem),
        (FitBike, "the cycle shop's fitting bike, on its trainer", BuildFitBike),
        (SaddleStand, "the cycle shop's stand of saddles", BuildSaddleStand),
        (JerseyWall, "the cycle shop's signed jerseys", BuildJerseyWall),
        (ToolWall, "the cycle shop's tool wall and bench", BuildToolWall),
        (CafeBar, "the cycle shop's coffee bar", BuildCafeBar),
        (CoffeeCup, "the cycle shop's cup of coffee", BuildCoffeeCup),
        (ShopBanner, "Citadel Cycles' banner, over the baggage claim's sign", BuildShopBanner),
        (ShowPlinth, "the cycle shop's plinth", BuildShowPlinth),
        (RepairBike, "a racer's bike, in for repair", BuildRepairBike),
    };

    // The boxes of the shop's long and flat things: the engine's own for a body is a square round its origin, half its width and depth's mean
    // each way (FICHE.CPP InitBodyZV), and it sorts what it draws by the boxes -- the back door's was 600 square where the door is 1,060 wide
    // and flat on the wall, and Twinsen by its side was drawn before it (the user, 2026-12-27: "We need to fix the draw order of the door
    // frame in Citadel Cycles too"). What hangs on a wall over the floor's free space, nothing to walk into: a box in the wall behind it, so
    // that whoever is in the room is before it; what stands out from it: its own size, as it is turned in the shop.
    private static short[]? CycleShopBox(int generic, Body body) => generic switch
    {
        ShopDoorway => InWallBox(body, alongZ: true),
        ShopSign => InWallBox(body, alongZ: false),
        JerseyWall or CafeBar or ToolWall => OwnBox(body, false),
        WheelWall or Tandem or ShopBikeRacing => OwnBox(body, true),
        _ => null,
    };
    // a body's own box, its points' extent (`turned`: as an actor of beta 1024 has it, its +z towards +x)
    private static short[] OwnBox(Body body, bool turned)
    {
        var at = body.World().Select(v => turned ? new Vector3(v.Z, v.Y, -v.X) : v).ToArray();
        return new[] { at.Min(v => v.X), Math.Max(0, at.Min(v => v.Y)), at.Min(v => v.Z), at.Max(v => v.X), at.Max(v => v.Y), at.Max(v => v.Z) }.Select(k => (short)MathF.Round(k)).ToArray();
    }
    // the same moved into the wall it is on: a wall along z, the room towards +x, or along x, the room towards +z
    private static short[] InWallBox(Body body, bool alongZ)
    {
        var box = OwnBox(body, false);
        var k = alongZ ? 0 : 2;
        (box[k], box[k + 3]) = (-400, -200);
        return box;
    }

    // ---- the lettering: a pixel font of the letters the shop's name needs, capitals and small letters (rows 0-6 the letters', 7-8 a
    // descender's), each run of a row's pixels one quad
    private static readonly Dictionary<char, string[]> ShopGlyphs = new()
    {
        ['C'] = new[] { ".###.", "#...#", "#....", "#....", "#....", "#...#", ".###.", ".....", "....." },
        // (the plate under Dottie's photo: Dottie -- CoffeeHuntProps)
        ['D'] = new[] { "####.", "#...#", "#...#", "#...#", "#...#", "#...#", "####.", ".....", "....." },
        ['i'] = new[] { "#", ".", "#", "#", "#", "#", "#", ".", "." },
        ['t'] = new[] { ".#.", ".#.", "###", ".#.", ".#.", ".#.", "..#", "...", "..." },
        ['a'] = new[] { "....", "....", ".##.", "...#", ".###", "#..#", ".###", "....", "...." },
        ['d'] = new[] { "...#", "...#", ".###", "#..#", "#..#", "#..#", ".###", "....", "...." },
        ['e'] = new[] { "....", "....", ".##.", "#..#", "####", "#...", ".##.", "....", "...." },
        ['l'] = new[] { "#.", "#.", "#.", "#.", "#.", "#.", ".#", "..", ".." },
        ['y'] = new[] { "....", "....", "#..#", "#..#", "#..#", "#..#", ".###", "...#", ".##." },
        ['c'] = new[] { "....", "....", ".###", "#...", "#...", "#...", ".###", "....", "...." },
        ['s'] = new[] { "....", "....", ".###", "#...", ".##.", "...#", "###.", "....", "...." },
        // (the coffee bar's board: Coffee)
        ['o'] = new[] { "....", "....", ".##.", "#..#", "#..#", "#..#", ".##.", "....", "...." },
        ['f'] = new[] { ".##", "#..", "###", "#..", "#..", "#..", "#..", "...", "..." },
        [' '] = new[] { "..", "..", "..", "..", "..", "..", "..", "..", ".." },
    };
    public const int GlyphRows = 9;
    public const string ShopName = "Citadel Cycles";

    // the runs of a text's pixels: (row, first column, last column), and how many columns it is wide
    public static (List<(int Row, int C0, int C1)> Runs, int Columns) TextRuns(string text)
    {
        var runs = new List<(int, int, int)>();
        var x = 0;
        foreach (var ch in text)
        {
            var g = ShopGlyphs[ch];
            for (var r = 0; r < GlyphRows; r++)
                for (var c = 0; c < g[r].Length; c++)
                {
                    if (g[r][c] != '#' || (c > 0 && g[r][c - 1] == '#')) continue;
                    var end = c;
                    while (end + 1 < g[r].Length && g[r][end + 1] == '#') end++;
                    runs.Add((r, x + c, x + end));
                }
            x += g[0].Length + 1;
        }
        return (runs, x - 1);
    }

    // a text's quads: `place` takes (column, row) -- 0,0 the text's top left -- to the body's frame; facing `towards`, unlit
    internal static void TextQuads(CarMesh m, string text, Func<float, float, Vector3> place, int colour, Vector3 towards)
    {
        foreach (var (r, c0, c1) in TextRuns(text).Runs)
            m.In(new[] { m.P(0, place(c0, r)), m.P(0, place(c1 + 1, r)), m.P(0, place(c1 + 1, r + 1)), m.P(0, place(c0, r + 1)) }, colour, towards, unlit: true);
    }

    // a flat quad in a plane, unlit, facing `towards`
    private static void FlatQuad(CarMesh m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, int colour, Vector3 towards, bool unlit = true)
        => m.In(new[] { m.P(0, a), m.P(0, b), m.P(0, c), m.P(0, d) }, colour, towards, unlit);

    // The shop's sign: Citadel Cycles, white on a near-black board with a red rule round it, on the north wall's face (z 0), facing +z; its
    // foot at 0 (the actor's height puts it on the wall); its letters a pixel SignPixel square
    public const float SignPixel = 75, SignMargin = 1.4f;
    public static float SignWidth => (TextRuns(ShopName).Columns + 2 * SignMargin) * SignPixel;
    public static float SignHeight => (GlyphRows + 2 * SignMargin) * SignPixel;
    private static Body BuildShopSign(byte[] header)
    {
        var m = new CarMesh("the cycle shop's sign: Citadel Cycles", new[] { -1 });
        m.Rounded = true; m.Limit = 1100;
        m.Light = 1f;
        float w = SignWidth, h = SignHeight, rule = SignPixel * 0.45f;
        var front = new Vector3(0, h / 2, 1000);
        // the board: a box for its depth, its face unlit black, the red rule round its edge, the letters
        m.Box(0, new Vector3(0, h / 2, 20), new Vector3(w, h, 40), ShopDark);
        FlatQuad(m, new(-w / 2, 0, 42), new(w / 2, 0, 42), new(w / 2, h, 42), new(-w / 2, h, 42), InkBlack, front);
        foreach (var (x0, y0, x1, y1) in new[] { (-w / 2, h - rule, w / 2, h), (-w / 2, 0, w / 2, rule), (-w / 2, 0, -w / 2 + rule, h), (w / 2 - rule, 0, w / 2, h) })
            FlatQuad(m, new(x0, y0, 44), new(x1, y0, 44), new(x1, y1, 44), new(x0, y1, 44), InkRed, front);
        float left = -w / 2 + SignMargin * SignPixel, top = h - SignMargin * SignPixel;
        TextQuads(m, ShopName, (c, r) => new Vector3(left + c * SignPixel, top - r * SignPixel, 46), InkWhite, front);
        return m.ToBody(header);
    }

    // The banner outside: Citadel Cycles in red on a white cloth, two lines, put up on the door itself over the baggage claim's old sign
    // (CITADEL.OBL body 33's: 600 wide, 500 high) -- the shop has only just moved in. Facing +x (the building's front, its wall at x 0), its
    // middle at y BannerMiddle and z 0, just out from the old sign; its text read along -z (left to right as one faces the wall). (It was
    // slung crooked across the doorway, wider than the door, tied back to the wall past it -- as if the way in were barred: the user,
    // 2026-11-22, "When I said a "Citadel Cycles" banner across the door... I meant on the door its self, not one that would prevent people
    // from entering")
    public const float BannerPixel = 19, BannerOut = 60, BannerMiddle = 1150;
    private static readonly string[] BannerLines = { "Citadel", "Cycles" };
    private static Body BuildShopBanner(byte[] header)
    {
        var m = new CarMesh("Citadel Cycles' banner", new[] { -1 });
        m.Rounded = true; m.Limit = 1100;
        m.Light = 1f;
        var cols = BannerLines.Max(l => TextRuns(l).Columns);
        float w = (cols + 2f) * BannerPixel, h = (BannerLines.Length * GlyphRows + 2f) * BannerPixel;
        var front = new Vector3(2000, BannerMiddle, 0);
        // (u along the text from its left, v down from its top, both from the cloth's middle)
        Vector3 At(float u, float v, float x) => new(x, BannerMiddle - v, -u);
        FlatQuad(m, At(-w / 2, -h / 2, BannerOut), At(w / 2, -h / 2, BannerOut), At(w / 2, h / 2, BannerOut), At(-w / 2, h / 2, BannerOut), TagWhite, front);
        // a red hem along its top and bottom
        foreach (var v0 in new[] { -h / 2, h / 2 - BannerPixel * 0.5f })
            FlatQuad(m, At(-w / 2, v0, BannerOut + 2), At(w / 2, v0, BannerOut + 2), At(w / 2, v0 + BannerPixel * 0.5f, BannerOut + 2), At(-w / 2, v0 + BannerPixel * 0.5f, BannerOut + 2), InkRed, front);
        // each line in the middle of the cloth's width, a glyph's rows apart
        for (var line = 0; line < BannerLines.Length; line++)
        {
            float left = -TextRuns(BannerLines[line]).Columns * BannerPixel / 2, top = -h / 2 + BannerPixel * (1 + line * GlyphRows);
            TextQuads(m, BannerLines[line], (c, r) => At(left + c * BannerPixel, top + r * BannerPixel, BannerOut + 4), InkRed, front);
        }
        return m.ToBody(header);
    }

    // ---- the bikes: along z (its front +z), upright, its wheels on y = o.Y; the racing ones with drop bars and thinner tyres; a basket;
    // a price tag (its colour, -1 none) hung from the bars' right end
    private static void AddBike(CarMesh m, Vector3 o, int colour, bool racing, bool basket = false, int tag = -1)
    {
        const float R = BikeWheel, Base = BikeBase;
        int P(Vector3 v) => m.P(0, o + v);
        void Bar(Vector3 a, Vector3 b, float t, int c) => m.Strut(0, o + a, o + b, t, c);
        var tyre = racing ? 24f : 34f;
        foreach (var hz in new[] { -Base, Base })
        {
            // the tyre: one smooth ring round the hub, the spokes as lines
            ShopTyre(m, o + new Vector3(0, R, hz), R, tyre, 16);
            var hub = P(new Vector3(0, R, hz));
            for (var k = 0; k < 8; k++) m.Line(hub, P(new Vector3(0, R + (R - 20) * MathF.Sin(k * MathF.Tau / 8), hz + (R - 20) * MathF.Cos(k * MathF.Tau / 8))), ShopSteel);
        }
        Vector3 bracket = new(0, R + 10, -30), seat = new(0, BikeSeat, -170), head = new(0, 770, 400), headLow = new(0, 640, 420);
        Vector3 rear = new(0, R, -Base), front = new(0, R, Base);
        Bar(bracket, seat, 34, colour);
        Bar(seat, head, 32, colour);
        Bar(bracket, headLow, 36, colour);
        Bar(bracket, rear, 24, colour);
        Bar(seat, rear, 22, colour);
        Bar(headLow, front, 26, colour);
        Bar(head, headLow, 34, colour);
        // the saddle, the stem, the bars
        Bar(seat, seat + new Vector3(0, 70, 0), 22, ShopSteel);
        m.Box(0, o + new Vector3(0, 845, -175), new Vector3(110, 40, 230), ShopDark);
        Bar(head, head + new Vector3(0, 110, -30), 22, ShopSteel);
        if (racing)
        {
            Bar(new Vector3(-210, 880, 370), new Vector3(210, 880, 370), 22, ShopSteel);
            foreach (var s in new[] { -1, 1 })
            {
                Bar(new Vector3(s * 210, 880, 370), new Vector3(s * 210, 880, 450), 26, ShopDark);
                Bar(new Vector3(s * 210, 880, 450), new Vector3(s * 210, 790, 480), 26, ShopDark);
                Bar(new Vector3(s * 210, 790, 480), new Vector3(s * 210, 760, 410), 26, ShopDark);
            }
        }
        else
        {
            Bar(new Vector3(-230, 880, 370), new Vector3(230, 880, 370), 22, ShopSteel);
            foreach (var s in new[] { -1, 1 }) Bar(new Vector3(s * 230, 880, 370), new Vector3(s * 290, 880, 370), 30, ShopDark);
        }
        // the pedals
        Bar(new Vector3(-90, R - 60, -30), new Vector3(90, R + 80, -30), 20, ShopSteel);
        foreach (var (x, y) in new[] { (-100f, R - 60f), (100f, R + 80f) }) m.Box(0, o + new Vector3(x, y, -30), new Vector3(70, 18, 90), ShopDark);
        if (basket)
        {
            // a wicker basket on the front, over the wheel
            foreach (var (x, z) in new[] { (-140f, 470f), (140f, 470f), (-140f, 700f), (140f, 700f) }) Bar(new Vector3(x, 620, z), new Vector3(x, 820, z), 16, ShopWood);
            m.Box(0, o + new Vector3(0, 620, 585), new Vector3(300, 20, 250), ShopWood);
            Bar(new Vector3(-140, 820, 470), new Vector3(140, 820, 470), 16, ShopWood);
            Bar(new Vector3(-140, 820, 700), new Vector3(140, 820, 700), 16, ShopWood);
            Bar(new Vector3(-140, 820, 470), new Vector3(-140, 820, 700), 16, ShopWood);
            Bar(new Vector3(140, 820, 470), new Vector3(140, 820, 700), 16, ShopWood);
        }
        if (tag >= 0)
        {
            // the price tag: a card on a string from the bars, seen from both sides, a red line across it
            var end = racing ? new Vector3(210, 880, 410) : new Vector3(260, 880, 370);
            float tx = end.X + 30;
            m.Line(P(end), P(new Vector3(tx, 780, end.Z)), ShopWood);
            m.Flat(0, tag, o + new Vector3(tx, 640, end.Z - 50), o + new Vector3(tx, 640, end.Z + 50), o + new Vector3(tx, 780, end.Z + 50), o + new Vector3(tx, 780, end.Z - 50));
            m.Flat(0, InkRed, o + new Vector3(tx + 3, 700, end.Z - 40), o + new Vector3(tx + 3, 700, end.Z + 40), o + new Vector3(tx + 3, 715, end.Z + 40), o + new Vector3(tx + 3, 715, end.Z - 40));
        }
    }

    // the town bike (1,000 kashes) on a floor stand that holds its front wheel; its price tag
    private static Body BuildShopTownBike(byte[] header)
    {
        var m = new CarMesh("the cycle shop's town bike", new[] { -1 });
        m.Rounded = true; m.Limit = 1100;
        m.Light = 1f;
        AddBike(m, Vector3.Zero, Green, racing: false, basket: true, tag: TagWhite);
        m.Box(0, new Vector3(0, 15, BikeBase), new Vector3(200, 30, 420), ShopSteel);
        foreach (var s in new[] { -1, 1 })
            foreach (var dz in new[] { -170f, 170f })
                m.Strut(0, new Vector3(s * 55, 30, BikeBase + dz), new Vector3(s * 45, 230, BikeBase + dz * 0.6f), 22, ShopSteel);
        return m.ToBody(header);
    }

    // the racing bike (2,000 kashes) hung side on on the north wall: lifted HungLow, two hooks from the wall (local +x, the actor turned
    // 1024 so the bike runs along the wall) under its top tube; its price tag
    public const float HungOut = 280;
    private static Body BuildShopHungBike(byte[] header)
    {
        var m = new CarMesh("the cycle shop's racing bike, on the wall", new[] { -1 });
        m.Rounded = true; m.Limit = 1100;
        m.Light = 1f;
        AddBike(m, new Vector3(0, HungLow, 0), ShopGold, racing: true, tag: TagWhite);
        foreach (var z in new[] { -120f, 250f })
        {
            var y = HungLow + 770 - 30 - (z + 120) * 0.02f;
            m.Strut(0, new Vector3(HungOut, y + 60, z), new Vector3(0, y - 30, z), 26, ShopSteel);
            m.Strut(0, new Vector3(0, y - 30, z), new Vector3(-50, y + 20, z), 22, ShopSteel);
            m.Box(0, new Vector3(HungOut - 15, y + 60, z), new Vector3(30, 120, 80), ShopSteel);
        }
        return m.ToBody(header);
    }

    // the champion's bike (5,000 kashes), as raced at the Dome of the Slate: teal, drop bars, on a little stand under its back hub (it stands
    // on the plinth, ShowPlinth); its price tag
    private static Body BuildShopChampionBike(byte[] header)
    {
        var m = new CarMesh("the cycle shop's champion's bike", new[] { -1 });
        m.Rounded = true; m.Limit = 1100;
        m.Light = 1f;
        AddBike(m, Vector3.Zero, ShopTeal, racing: true, tag: TagWhite);
        foreach (var s in new[] { -1, 1 })
            m.Strut(0, new Vector3(s * 160, 0, -BikeBase - 60), new Vector3(s * 30, BikeWheel, -BikeBase), 20, ShopGold);
        return m.ToBody(header);
    }

    // a racer's bike in for repair (on the repair stand): red, drop bars, a red tag
    private static Body BuildRepairBike(byte[] header)
    {
        var m = new CarMesh("a racer's bike, in for repair", new[] { -1 });
        m.Rounded = true; m.Limit = 1100;
        m.Light = 1f;
        AddBike(m, Vector3.Zero, ShopRed, racing: true, tag: InkRed);
        return m.ToBody(header);
    }

    // the plinth the champion's bike stands on: a round dais, dark, a strip of light round its top edge
    private static Body BuildShowPlinth(byte[] header)
    {
        // (the quality sweep, 2026-12-09: it was a plain drum. Turned in one: a base course, a drum set back in the shadow, the top slab
        // standing out over it with the strip of light under its edge, the slab's edge and rounded nose; on the top a steel ring let in
        // round the bike's place. As wide and as high as it was: the bike stands on PlinthTop)
        var m = new CarMesh("the cycle shop's plinth", new[] { -1 }) { Limit = 1100 };
        const int N = 20;
        const float R = 720;
        Finish dark = new(ShopDark, 1f), shadow = new(ShopRubber, 0.5f), light = new(InkWhite, 0f), steel = new(54, 1f), top = new(ShopDark, 0.8f);
        HotelKit.Lathe(m, Vector3.Zero, Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ, new[]
        {
            (R, 0f), (R, 34f), (R, 34f), (R - 26, 42f), (R - 26, 42f), (R - 26, PlinthTop - 62), (R - 26, PlinthTop - 62), (R - 6, PlinthTop - 62),
            (R - 6, PlinthTop - 44), (R - 6, PlinthTop - 44), (R, PlinthTop - 40), (R, PlinthTop - 14), (R - 12, PlinthTop), (R - 12, PlinthTop),
            (R - 58, PlinthTop), (R - 76, PlinthTop), (0f, PlinthTop),
        }, N, k => k is >= 4 and <= 6 ? shadow : k is 7 or 8 ? light : k == 14 ? steel : k >= 13 ? top : dark);
        return m.ToBody(header);
    }

    // A tyre across y and z (its bike along z) round `hub`: a ring of radius r, its tube t thick, n segments round and five round its tube,
    // every point shared -- lit smoothly all round, as a tyre is (it was a ring of square bars, flat)
    private static void ShopTyre(CarMesh m, Vector3 hub, float r, float t, int n)
    {
        const int Round = 5;
        var g = new int[n, Round];
        m.Light = 1f;
        for (var k = 0; k < n; k++)
            for (var j = 0; j < Round; j++)
            {
                float a = k * MathF.Tau / n, b = j * MathF.Tau / Round;
                var radial = new Vector3(0, MathF.Sin(a), MathF.Cos(a));
                g[k, j] = m.P(0, hub + radial * (r + t / 2 * MathF.Cos(b)) + Vector3.UnitX * (t / 2 * MathF.Sin(b)));
            }
        for (var k = 0; k < n; k++)
            for (var j = 0; j < Round; j++)
            {
                int k1 = (k + 1) % n, j1 = (j + 1) % Round;
                float a = (k + 0.5f) * MathF.Tau / n;
                var ring = hub + new Vector3(0, MathF.Sin(a), MathF.Cos(a)) * r;
                m.Out(new[] { g[k, j], g[k1, j], g[k1, j1], g[k, j1] }, ShopRubber, ring);
            }
    }

    // a wheel across y and z (its bike along z) at `hub`: a tyre of n segments, `spokes` lines to the hub
    private static void ShopWheel(CarMesh m, Vector3 hub, float r, int n, float t, int spokes)
    {
        ShopTyre(m, hub, r, t, Math.Max(12, n));
        var h = m.P(0, hub);
        for (var k = 0; k < spokes; k++)
        {
            var a = k * MathF.Tau / spokes;
            m.Line(h, m.P(0, hub + new Vector3(0, (r - t / 2) * MathF.Sin(a), (r - t / 2) * MathF.Cos(a))), ShopSteel);
        }
    }

    // The penny-farthing: a great front wheel and a little one behind, a curved backbone between, the saddle high over the front wheel --
    // on a low wooden plinth, a brass plaque on each long side. Along z (its front +z); its foot at 0
    private static Body BuildPennyFarthing(byte[] header)
    {
        var m = new CarMesh("the cycle shop's penny-farthing", new[] { -1 });
        m.Rounded = true; m.Limit = 1100;
        m.Light = 1f;
        const float Lift = 110, Big = 640, Small = 170, BigZ = 300, SmallZ = -780;
        m.Box(0, new Vector3(0, Lift / 2, -220), new Vector3(560, Lift, 2050), ShopWood);
        foreach (var s in new[] { -1f, 1f })
            FlatQuad(m, new(s * 282, 25, -480), new(s * 282, 25, 40), new(s * 282, 85, 40), new(s * 282, 85, -480), ShopGold, new(s * 2000, 55, -220), unlit: false);
        ShopWheel(m, new Vector3(0, Lift + Big, BigZ), Big, 22, 44, 12);
        ShopWheel(m, new Vector3(0, Lift + Small, SmallZ), Small, 10, 34, 6);
        var head = new Vector3(0, Lift + 2 * Big + 50, BigZ - 20);
        Vector3[] spine =
        {
            head, new(0, Lift + 2 * Big + 10, BigZ - 230), new(0, Lift + 2 * Big - 130, BigZ - 520), new(0, Lift + Big + 110, BigZ - 800),
            new(0, Lift + Big - 230, BigZ - 1000), new(0, Lift + Small + 60, SmallZ + 30),
        };
        for (var k = 0; k + 1 < spine.Length; k++) m.Strut(0, spine[k], spine[k + 1], 44, ShopDark);
        foreach (var s in new[] { -1f, 1f })
        {
            m.Strut(0, head + new Vector3(s * 70, 0, 0), new Vector3(s * 70, Lift + Big, BigZ), 30, ShopDark);
            m.Strut(0, spine[^1] + new Vector3(s * 40, 0, 0), new Vector3(s * 40, Lift + Small, SmallZ), 20, ShopDark);
        }
        m.Box(0, new Vector3(0, Lift + 2 * Big + 80, BigZ - 250), new Vector3(150, 50, 260), ShopWood);
        m.Strut(0, head, head + new Vector3(0, 90, 30), 30, ShopSteel);
        m.Strut(0, new Vector3(-330, head.Y + 90, head.Z + 30), new Vector3(330, head.Y + 90, head.Z + 30), 26, ShopSteel);
        foreach (var s in new[] { -1f, 1f })
        {
            m.Strut(0, new Vector3(s * 330, head.Y + 90, head.Z + 30), new Vector3(s * 360, head.Y + 20, head.Z - 40), 34, ShopWood);
            // the cranks and pedals at the great wheel's hub
            m.Strut(0, new Vector3(s * 90, Lift + Big, BigZ), new Vector3(s * 90, Lift + Big - s * 150, BigZ + s * 60), 26, ShopSteel);
            m.Box(0, new Vector3(s * 140, Lift + Big - s * 150, BigZ + s * 60), new Vector3(90, 24, 110), ShopDark);
        }
        return m.ToBody(header);
    }

    // The tandem: a bike for two -- two saddles, two pairs of bars (the back one on the front seat's post), its wheels 2,000 apart. Red and
    // cream. Along z (its front +z); its foot at 0
    private static Body BuildTandem(byte[] header)
    {
        var m = new CarMesh("the cycle shop's tandem", new[] { -1 });
        m.Rounded = true; m.Limit = 1100;
        m.Light = 1f;
        const float R = BikeWheel, Front = 1000, Back = -1000;
        ShopWheel(m, new Vector3(0, R, Front), R, 14, 34, 8);
        ShopWheel(m, new Vector3(0, R, Back), R, 14, 34, 8);
        Vector3 frontBracket = new(0, R + 10, 250), backBracket = new(0, R + 10, -500);
        Vector3 captain = new(0, BikeSeat, 120), stoker = new(0, BikeSeat, -640), head = new(0, 770, Front - 120), headLow = new(0, 640, Front - 100);
        void Bar(Vector3 a, Vector3 b, float t, int c) => m.Strut(0, a, b, t, c);
        Bar(frontBracket, captain, 34, ShopRed);
        Bar(backBracket, stoker, 34, ShopRed);
        Bar(stoker, captain, 30, ShopCream);
        Bar(captain, head, 30, ShopCream);
        Bar(frontBracket, headLow, 34, ShopRed);
        Bar(backBracket, frontBracket, 34, ShopRed);
        Bar(backBracket, new Vector3(0, R, Back), 24, ShopRed);
        Bar(stoker, new Vector3(0, R, Back), 22, ShopRed);
        Bar(headLow, new Vector3(0, R, Front), 26, ShopRed);
        Bar(head, headLow, 34, ShopRed);
        foreach (var s in new[] { captain, stoker })
        {
            Bar(s, s + new Vector3(0, 70, 0), 22, ShopSteel);
            m.Box(0, s + new Vector3(0, 85, -5), new Vector3(110, 40, 230), ShopDark);
        }
        // the captain's bars on the stem; the stoker's on the captain's seat post
        Bar(head, head + new Vector3(0, 110, -30), 22, ShopSteel);
        Bar(new Vector3(-230, 880, Front - 150), new Vector3(230, 880, Front - 150), 22, ShopSteel);
        Bar(captain + new Vector3(0, 40, 0), new Vector3(0, 860, captain.Z - 140), 22, ShopSteel);
        Bar(new Vector3(-200, 860, captain.Z - 140), new Vector3(200, 860, captain.Z - 140), 22, ShopSteel);
        foreach (var s in new[] { -1, 1 })
        {
            Bar(new Vector3(s * 230, 880, Front - 150), new Vector3(s * 290, 880, Front - 150), 30, ShopDark);
            Bar(new Vector3(s * 200, 860, captain.Z - 140), new Vector3(s * 250, 860, captain.Z - 140), 30, ShopDark);
        }
        foreach (var b in new[] { frontBracket, backBracket })
        {
            Bar(b + new Vector3(-90, -70, 0), b + new Vector3(90, 70, 0), 20, ShopSteel);
            m.Box(0, b + new Vector3(-100, -70, 0), new Vector3(70, 18, 90), ShopDark);
            m.Box(0, b + new Vector3(100, 70, 0), new Vector3(70, 18, 90), ShopDark);
        }
        return m.ToBody(header);
    }

    // The fitting bike: a racing bike, steel grey, its back wheel held in a trainer on a roller, its front on a riser block. Along z; foot at 0
    private static Body BuildFitBike(byte[] header)
    {
        var m = new CarMesh("the cycle shop's fitting bike", new[] { -1 });
        m.Rounded = true; m.Limit = 1100;
        m.Light = 1f;
        const float Up = 70;
        AddBike(m, new Vector3(0, Up, 0), ShopSteel, racing: true);
        m.Box(0, new Vector3(0, Up / 2, -BikeBase), new Vector3(300, Up, 220), ShopDark);
        m.Box(0, new Vector3(0, Up / 2, BikeBase), new Vector3(280, Up, 400), ShopDark);
        foreach (var s in new[] { -1f, 1f })
            foreach (var dz in new[] { -260f, 260f })
                m.Strut(0, new Vector3(s * 300, 0, -BikeBase + dz), new Vector3(s * 60, Up + BikeWheel, -BikeBase), 26, ShopSteel);
        return m.ToBody(header);
    }

    // ---- the remodel (the user, 2026-11-30: "Parts of Citadel Cycles needs remodelling too, a lot of the models still look very flat"):
    // the props that were boxes and flat quads -- the saddle stand, the jerseys, the tool wall, the coffee bar, the back door, the repair
    // stand, the wall of wheels -- built as the hotel's furniture is (HotelKit): fielded panels and mitred frames whose slopes each catch
    // their own light, turned posts and round tubes lit smoothly, cloth and leather cushioned
    private static Finish ShopLit(int colour) => new(colour, 1f);
    private static Vector3 Unit(Vector3 v) => Vector3.Normalize(v);

    // a wall's frame: `O` on its face, `U` across it, up the world's y, `W` out of it into the room
    private readonly record struct WallAxes(Vector3 O, Vector3 U, Vector3 W)
    {
        public Vector3 At(float u, float y, float w) => O + U * u + Vector3.UnitY * y + W * w;
        public Vector3 Dir(float u, float y, float w) => U * u + Vector3.UnitY * y + W * w;
        // an upright box's size in the world from its (across, up, out) sizes
        public Vector3 Size(float u, float y, float w) => Vector3.Abs(U * u + Vector3.UnitY * y + W * w);
    }

    // a fielded panel on a wall: its face (u0..u1 by y0..y1, less the bevel) `depth` out from `w`, sloping down `bevel` wide to its edges
    // at `w` -- each slope lit as it faces (up, down, to either side), the face as the wall
    private static void FieldedPanel(CarMesh m, WallAxes a, float u0, float u1, float y0, float y1, float w, float depth, float bevel, Finish f)
    {
        float wf = w + depth, iu0 = u0 + bevel, iu1 = u1 - bevel, iy0 = y0 + bevel, iy1 = y1 - bevel;
        HotelKit.Face(m, f, a.W, a.At(iu0, iy0, wf), a.At(iu1, iy0, wf), a.At(iu1, iy1, wf), a.At(iu0, iy1, wf));
        HotelKit.Face(m, f, Unit(a.Dir(0, depth, bevel)), a.At(u0, y1, w), a.At(u1, y1, w), a.At(iu1, iy1, wf), a.At(iu0, iy1, wf));
        HotelKit.Face(m, f, Unit(a.Dir(0, -depth, bevel)), a.At(u0, y0, w), a.At(u1, y0, w), a.At(iu1, iy0, wf), a.At(iu0, iy0, wf));
        HotelKit.Face(m, f, Unit(a.Dir(-depth, 0, bevel)), a.At(u0, y0, w), a.At(u0, y1, w), a.At(iu0, iy1, wf), a.At(iu0, iy0, wf));
        HotelKit.Face(m, f, Unit(a.Dir(depth, 0, bevel)), a.At(u1, y0, w), a.At(u1, y1, w), a.At(iu1, iy1, wf), a.At(iu1, iy0, wf));
    }

    // a mitred frame on a wall round an opening u0..u1 by y0..y1: its mouldings `rim` wide and `depth` proud of `w`, their faces sloping in
    // to the opening, their outer sides, the opening's lip (a picture's frame; a door's architrave -- `bottom` false, none along the floor)
    private static void MitredFrame(CarMesh m, WallAxes a, float u0, float u1, float y0, float y1, float w, float rim, float depth, Finish f, bool bottom = true)
    {
        float U0 = u0 - rim, U1 = u1 + rim, Y0 = bottom ? y0 - rim : y0, Y1 = y1 + rim, wo = w + depth, wi = w + depth * 0.45f, d = wo - wi;
        HotelKit.Face(m, f, Unit(a.Dir(0, -d, rim)), a.At(U0, Y1, wo), a.At(U1, Y1, wo), a.At(u1, y1, wi), a.At(u0, y1, wi));
        HotelKit.Face(m, f, a.Dir(0, 1, 0), a.At(U0, Y1, w), a.At(U1, Y1, w), a.At(U1, Y1, wo), a.At(U0, Y1, wo));
        HotelKit.Face(m, f, a.Dir(0, -1, 0), a.At(u0, y1, w), a.At(u1, y1, w), a.At(u1, y1, wi), a.At(u0, y1, wi));
        foreach (var s in new[] { -1f, 1f })
        {
            float uo = s < 0 ? U0 : U1, ui = s < 0 ? u0 : u1;
            HotelKit.Face(m, f, Unit(a.Dir(-s * d, 0, rim)), a.At(uo, Y0, wo), a.At(uo, Y1, wo), a.At(ui, y1, wi), a.At(ui, y0, wi));
            HotelKit.Face(m, f, a.Dir(s, 0, 0), a.At(uo, Y0, w), a.At(uo, Y1, w), a.At(uo, Y1, wo), a.At(uo, Y0, wo));
            HotelKit.Face(m, f, a.Dir(-s, 0, 0), a.At(ui, y0, w), a.At(ui, y1, w), a.At(ui, y1, wi), a.At(ui, y0, wi));
        }
        if (!bottom) return;
        HotelKit.Face(m, f, Unit(a.Dir(0, d, rim)), a.At(U0, Y0, wo), a.At(U1, Y0, wo), a.At(u1, y0, wi), a.At(u0, y0, wi));
        HotelKit.Face(m, f, a.Dir(0, -1, 0), a.At(U0, Y0, w), a.At(U1, Y0, w), a.At(U1, Y0, wo), a.At(U0, Y0, wo));
        HotelKit.Face(m, f, a.Dir(0, 1, 0), a.At(u0, y0, w), a.At(u1, y0, w), a.At(u1, y0, wi), a.At(u0, y0, wi));
    }

    // a ring round `hub` in the plane of e1 and e2 (`axis` through it): radius r, its tube t thick, n segments round and `round` round its
    // tube, every point shared -- lit smoothly all round (a tyre, a wheel's rim)
    private static void Torus(CarMesh m, Vector3 hub, Vector3 e1, Vector3 e2, Vector3 axis, float r, float t, int n, int round, Finish f)
    {
        var g = new int[n, round];
        m.Light = f.Light;
        for (var k = 0; k < n; k++)
            for (var j = 0; j < round; j++)
            {
                float a = k * MathF.Tau / n, b = j * MathF.Tau / round;
                g[k, j] = m.P(0, hub + (e1 * MathF.Cos(a) + e2 * MathF.Sin(a)) * (r + t / 2 * MathF.Cos(b)) + axis * (t / 2 * MathF.Sin(b)));
            }
        for (var k = 0; k < n; k++)
            for (var j = 0; j < round; j++)
            {
                int k1 = (k + 1) % n, j1 = (j + 1) % round;
                float a = (k + 0.5f) * MathF.Tau / n;
                m.Out(new[] { g[k, j], g[k1, j], g[k1, j1], g[k, j1] }, f.Colour, hub + (e1 * MathF.Cos(a) + e2 * MathF.Sin(a)) * r);
            }
    }

    // A stand of saddles: a round foot, a turned post, arms out either side (along z) at three heights, a saddle on each -- leather turned
    // along its length, wide at its back by the post and narrowing to its nose, flatter than it is wide. Foot at 0
    private static Body BuildSaddleStand(byte[] header)
    {
        var m = new CarMesh("the cycle shop's stand of saddles", new[] { -1 });
        m.Rounded = true; m.Limit = 1100;
        m.Light = 1f;
        HotelKit.Turned(m, Vector3.Zero, new[] { (0f, 0f), (250f, 0f), (252f, 18f), (215f, 40f), (90f, 58f), (44f, 66f), (0f, 66f) }, 12, ShopLit(ShopDark));
        HotelKit.Turned(m, Vector3.Zero, new[] { (0f, 60f), (34f, 60f), (34f, 1490f), (46f, 1505f), (46f, 1545f), (30f, 1570f), (0f, 1575f) }, 8, ShopLit(ShopSteel));
        var colours = new[] { ShopDark, ShopRed, ShopWhite, ShopWood, ShopDark, ShopTeal };
        var k = 0;
        foreach (var y in new[] { 750f, 1050f, 1350f })
            foreach (var s in new[] { -1f, 1f })
            {
                var leather = ShopLit(colours[k++]);
                HotelKit.Rod(m, new Vector3(0, y, 0), new Vector3(0, y, s * 400), 14, ShopLit(ShopSteel));
                // (its back by the post, its nose out; a third as high as it is wide)
                HotelKit.Lathe(m, new Vector3(0, y + 40, s * 230), Vector3.UnitZ * s, Vector3.UnitX, Vector3.UnitY * 0.32f,
                    new[] { (0f, 0f), (52f, 0f), (74f, 18f), (78f, 55f), (62f, 115f), (36f, 175f), (26f, 230f), (14f, 255f), (0f, 260f) }, 8, _ => leather);
            }
        return m.ToBody(header);
    }

    // The signed jerseys: three framed racing jerseys in a row on the north wall's face (z 0), facing +z, a shelf with a cup under the
    // middle one -- each frame mitred, its mouldings sloping in to the cream mount, the jersey laid out in it (its body, its sleeves out from
    // the shoulders, the band across its chest, its collar: cloth, lit softly round its folds), signed. Foot at 0
    private static Body BuildJerseyWall(byte[] header)
    {
        var m = new CarMesh("the cycle shop's signed jerseys", new[] { -1 });
        m.Rounded = true; m.Limit = 1100;
        m.Light = 1f;
        const float W = 700, H = 820, Low = 1080, Gap = 780, Rim = 60;
        var wall = new WallAxes(Vector3.Zero, Vector3.UnitX, Vector3.UnitZ);
        var jerseys = new[] { (ShopYellow, ShopDark), (ShopRed, ShopWhite), (ShopBlue, ShopWhite) };
        for (var k = 0; k < 3; k++)
        {
            var cx = (k - 1) * Gap;
            float u0 = cx - W / 2 + Rim, u1 = cx + W / 2 - Rim, y0 = Low + Rim, y1 = Low + H - Rim;
            MitredFrame(m, wall, u0, u1, y0, y1, 0, Rim, 56, ShopLit(ShopWood));
            HotelKit.Face(m, ShopLit(ShopCream), Vector3.UnitZ, new(u0, y0, 8), new(u1, y0, 8), new(u1, y1, 8), new(u0, y1, 8));
            var (body, band) = jerseys[k];
            float jb = Low + 160, jt = Low + H - 190;
            HotelKit.Cushion(m, new Vector3(cx, (jb + jt) / 2, 24), new Vector3(135, (jt - jb) / 2, 14), 3.2f, ShopLit(body), 8, 4);
            foreach (var s in new[] { -1f, 1f })
                HotelKit.Cushion(m, new Vector3(cx + s * 190, jt - 85, 22), new Vector3(78, 58, 12), 3f, ShopLit(body), 8, 4);
            HotelKit.Cushion(m, new Vector3(cx, jt - 215, 26), new Vector3(137, 34, 15), 4f, ShopLit(band), 8, 4);
            HotelKit.Cushion(m, new Vector3(cx, jt - 4, 26), new Vector3(48, 16, 12), 3f, ShopLit(band), 8, 4);
            m.Line(m.P(0, new Vector3(cx - 110, jb + 90, 42)), m.P(0, new Vector3(cx - 20, jb + 150, 42)), InkBlack);
            m.Line(m.P(0, new Vector3(cx - 20, jb + 150, 42)), m.P(0, new Vector3(cx + 100, jb + 80, 42)), InkBlack);
        }
        // the shelf under the middle frame on two brackets, and its cup: turned gold on a dark plinth, two handles
        HotelKit.BevelBox(m, new Vector3(0, Low - 120, 110), new Vector3(760, 44, 220), 12, ShopLit(ShopWood));
        foreach (var x in new[] { -280f, 280f })
            HotelKit.Rod(m, new Vector3(x, Low - 300, 6), new Vector3(x, Low - 146, 190), 10, ShopLit(ShopSteel), 5);
        HotelKit.BevelBox(m, new Vector3(0, Low - 68, 110), new Vector3(150, 60, 150), 12, ShopLit(ShopDark));
        HotelKit.Turned(m, new Vector3(0, Low - 38, 110), new[] { (0f, 0f), (58f, 0f), (56f, 10f), (20f, 22f), (14f, 70f), (30f, 92f), (95f, 130f), (118f, 215f), (110f, 222f), (0f, 205f) }, 10, ShopLit(ShopGold));
        foreach (var s in new[] { -1f, 1f })
            HotelKit.Rod(m, new Vector3(s * 105, Low + 140, 110), new Vector3(s * 160, Low + 80, 110), 10, ShopLit(ShopGold), 5);
        return m.ToBody(header);
    }

    // The workshop's wall: a pegboard of tools on the west wall's face (x 0), facing +x -- fielded, in its frame; spanners, a hammer,
    // screwdrivers and a saw on it, each its own shape -- a workbench under it with a vice, its middle at z 0, foot at 0
    private static Body BuildToolWall(byte[] header)
    {
        var m = new CarMesh("the cycle shop's tool wall and bench", new[] { -1 });
        m.Rounded = true; m.Limit = 1100;
        m.Light = 1f;
        var wall = new WallAxes(Vector3.Zero, Vector3.UnitZ, Vector3.UnitX);
        const float Out = 26;
        FieldedPanel(m, wall, -820, 820, 960, 1800, 0, Out, 18, ShopLit(ShopWoodLight));
        MitredFrame(m, wall, -820, 820, 960, 1800, 0, 44, 40, ShopLit(ShopWood));
        // spanners in a row, longer to the right: steel bars on edge, a broad jaw at the top
        for (var k = 0; k < 5; k++)
        {
            var z = -700 + k * 85f;
            float y1 = 1730, y0 = y1 - 280 - k * 40;
            HotelKit.HardBox(m, wall.At(z, (y0 + y1) / 2 - 30, Out + 10), wall.Size(30, y1 - y0 - 60, 20), ShopLit(ShopSteel));
            HotelKit.HardBox(m, wall.At(z, y1 - 30, Out + 10), wall.Size(62, 60, 20), ShopLit(ShopSteel));
        }
        // a hammer: its wooden handle round, its steel head
        HotelKit.Rod(m, wall.At(-180, 1160, Out + 30), wall.At(-180, 1530, Out + 30), 20, ShopLit(ShopWood));
        HotelKit.BevelBox(m, wall.At(-180, 1560, Out + 30), wall.Size(190, 70, 56), 10, ShopLit(ShopSteel));
        // three screwdrivers hung tip down: steel shafts, red handles
        foreach (var z in new[] { 40f, 120f, 200f })
            HotelKit.Lathe(m, wall.At(z, 1240, Out + 28), Vector3.UnitY, wall.U, wall.W,
                new[] { (0f, 0f), (7f, 0f), (7f, 190f), (20f, 200f), (24f, 330f), (18f, 360f), (0f, 362f) }, 6, b => ShopLit(b < 2 ? ShopSteel : InkRed));
        // the saw: its blade a steel plate a little off the board, its handle
        HotelKit.Face(m, ShopLit(ShopSteel), Unit(wall.Dir(0.15f, 0, 1)), wall.At(330, 1180, Out + 14), wall.At(700, 1180, Out + 22), wall.At(700, 1310, Out + 22), wall.At(330, 1420, Out + 14));
        HotelKit.BevelBox(m, wall.At(290, 1330, Out + 22), wall.Size(90, 180, 40), 12, ShopLit(ShopWood));
        // the bench: a thick wooden top, round steel legs, a shelf under it, the vice at its end
        HotelKit.BevelBox(m, new Vector3(330, 860, 0), new Vector3(640, 70, 1800), 16, ShopLit(ShopWood));
        foreach (var (x, z) in new[] { (70f, -830f), (590f, -830f), (70f, 830f), (590f, 830f) })
            HotelKit.Rod(m, new Vector3(x, 0, z), new Vector3(x, 825, z), 26, ShopLit(ShopSteel));
        HotelKit.BevelBox(m, new Vector3(330, 260, 0), new Vector3(580, 34, 1700), 10, ShopLit(ShopWood));
        HotelKit.BevelBox(m, new Vector3(480, 960, 640), new Vector3(200, 130, 180), 18, ShopLit(ShopDark));
        HotelKit.BevelBox(m, new Vector3(480, 1050, 640), new Vector3(250, 50, 70), 10, ShopLit(ShopSteel));
        HotelKit.Rod(m, new Vector3(580, 950, 640), new Vector3(690, 950, 640), 14, ShopLit(ShopSteel), 5);
        HotelKit.Rod(m, new Vector3(690, 950, 560), new Vector3(690, 950, 720), 10, ShopLit(ShopSteel), 5);
        return m.ToBody(header);
    }

    // ---- the coffee bar, remodelled (the user, 2026-12-11: "The coffee bar in Citadel Cycles, it's impossible to tell what it's supposed
    // to be" -- it was the red counter with a plain steel box and three tiny cups: a sideboard). Its finishes: each colour's place in its
    // ramp and its light keep a lit face inside the ramp (colour % 16 + light * 9 <= 15)
    private static readonly Finish CafeChrome = new(3 * 16 + 5, 1f), CafeChina = new(3 * 16 + 10, 0.55f), CafeBlack = new(3 * 16, 0.5f),
                                   CafeCoffee = new(16 + 1, 0.5f), CafeCrema = new(16 + 9, 0.6f), CafeBean = new(16 + 4, 0.9f),
                                   CafeBrass = new(6 * 16 + 6, 1f), CafePastry = new(5 * 16 + 5, 0.9f), CafeSteam = new(3 * 16 + 11, 0.4f),
                                   CafeEnamel = new(4 * 16 + 5, 1f), CafeShade = new(3 * 16 + 7, 0.4f);
    private const int CafeGlass = 11 * 16 + 13;

    // A cup of coffee on its saucer, `k` times the served cup's size (a saucer 120 across, the cup's rim 67 up), its foot at `foot`, its
    // handle to `handle` (level, a unit), `n` sides: white china, turned -- the saucer's well and rim, the cup's foot, its belly, its lip
    // and its inside down to the coffee, dark brown inside a ring of lighter crema; the handle a tube bent round; over it, if asked, a
    // wisp of steam, three round lobes one over another. `fine`: every band of the profile (the served cup, the sign's); else the few
    // a small cup on the counter needs
    private static void AddCoffee(CarMesh m, Vector3 foot, float k, Vector3 handle, int n, bool fine, bool steam)
    {
        (float, float)[] S(params (float R, float Y)[] p) => p.Select(q => (q.R * k, q.Y * k)).ToArray();
        HotelKit.Turned(m, foot, fine ? S((0, 0), (24, 0), (56, 8), (60, 13), (56, 13), (26, 8)) : S((24, 0), (58, 9), (60, 13), (26, 8)), n, CafeChina);
        var cup = fine ? S((20, 7), (24, 10), (37, 32), (41, 62), (41, 67), (36, 67), (34, 58), (24, 58), (0, 58))
                       : S((20, 7), (38, 34), (41, 67), (35, 66), (24, 58), (0, 58));
        HotelKit.Lathe(m, foot, Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ, cup, n,
            b => b == cup.Length - 2 ? CafeCoffee : b == cup.Length - 3 ? CafeCrema : CafeChina, 0.5f);
        Vector3 H(float r, float y) => foot + (handle * r + Vector3.UnitY * y) * k;
        Tube(m, fine ? new[] { H(37, 58), H(52, 61), H(63, 52), H(64, 38), H(54, 27), H(34, 23) } : new[] { H(37, 56), H(60, 52), H(58, 30), H(34, 24) }, (fine ? 5 : 5.5f) * k, CafeChina, fine ? 5 : 3, caps: false);
        if (!steam) return;
        var side = Vector3.Cross(Vector3.UnitY, handle);
        HotelKit.Orb(m, foot + (side * 5 + Vector3.UnitY * 78) * k, 9 * k, CafeSteam, 6, fine && k < 2 ? 4 : 3, 1.2f);
        HotelKit.Orb(m, foot + (side * -7 + handle * 3 + Vector3.UnitY * 96) * k, 11 * k, CafeSteam, 6, fine && k < 2 ? 4 : 3, 1.15f);
        HotelKit.Orb(m, foot + (side * 4 + handle * -2 + Vector3.UnitY * 113) * k, 8 * k, CafeSteam, 6, fine && k < 2 ? 4 : 3, 1.2f);
    }

    // The cup of coffee Twinsen is served at the bar: on its saucer, steaming. Foot at 0, its middle at x 0, z 0, its handle to +x
    private static Body BuildCoffeeCup(byte[] header)
    {
        var m = new CarMesh("the cycle shop's cup of coffee", new[] { -1 });
        m.Rounded = true; m.Limit = 1100;
        m.Light = 1f;
        AddCoffee(m, Vector3.Zero, 1, Vector3.UnitX, 12, fine: true, steam: true);
        return m.ToBody(header);
    }

    // The coffee bar: a counter along x, red, a wooden top, the racers' coffee after training. Foot at 0, its middle at x 0, z 0. Its front,
    // -z, is the customers' (the foot rail); its back, +z, the side the room's camera looks at from the south-east and the side its things
    // face:
    //   - the espresso machine at its west end: chrome, a round-shouldered housing with red enamelled ends, its head overhanging the drip
    //     tray; two groups under the head, a portafilter locked in each, its black handle out to the barista, a cup under each; the
    //     pressure gauge between them; a steam knob and its wand at either end; a row of cups warming on its top inside a brass rail;
    //   - the grinder beside it: a dark turned body, its hopper a funnel full of brown beans under a black lid;
    //   - a cake stand under a glass dome, pastries in it; two coffees poured, on their saucers;
    //   - over it all, on two brass posts at the customers' edge, a blackboard: Coffee, chalked; and on the board's top the sign a
    //     passer-by reads from across the shop -- a giant cup of coffee on its saucer, steaming, on a brass foot.
    // The east end of the top (x 520 on) is left clear: where a coffee is served (CoffeeCup)
    private static Body BuildCafeBar(byte[] header)
    {
        var m = new CarMesh("the cycle shop's coffee bar", new[] { -1 });
        // (its polygons under 1,100; its points -- every flat face has its own, to be lit as it faces -- more: the engine's 2,000)
        m.Rounded = true; m.Limit = Body.RacingLimit;
        m.Light = 1f;
        const float Long = 1800, Deep = 560, Top = 1000, BodyDeep = Deep - 60;
        // the counter (its front -z, to the room): a dark plinth, the red body, a wooden top, a brass foot rail on brackets
        HotelKit.HardBox(m, new Vector3(0, 60, 20), new Vector3(Long - 160, 120, Deep - 120), ShopLit(ShopDark));
        HotelKit.BevelBox(m, new Vector3(0, 120 + (Top - 170) / 2, 0), new Vector3(Long - 100, Top - 170, BodyDeep), 30, ShopLit(ShopRed));
        var back = new WallAxes(new Vector3(0, 0, BodyDeep / 2), Vector3.UnitX, Vector3.UnitZ);
        const int Panels = 4;
        var panelW = (Long - 100) / Panels;
        for (var k = 0; k < Panels; k++)
        {
            var px = -(Long - 100) / 2 + panelW * (k + 0.5f);
            // (its back, the side the room's camera sees: cupboard doors, fielded the same, a brass knob on each)
            FieldedPanel(m, back, px - panelW / 2 + 50, px + panelW / 2 - 50, 210, Top - 150, 0, 26, 44, ShopLit(ShopRed));
            HotelKit.Orb(m, back.At(px + panelW / 2 - 110, Top - 260, 36), 20, CafeBrass, 5, 2);
        }
        HotelKit.BevelBox(m, new Vector3(0, Top - 25, 0), new Vector3(Long, 50, Deep), 14, ShopLit(ShopWood));
        HotelKit.Rod(m, new Vector3(-Long / 2 + 80, 210, -Deep / 2 - 130), new Vector3(Long / 2 - 80, 210, -Deep / 2 - 130), 22, CafeBrass, 5);
        foreach (var x in new[] { -Long / 2 + 120, Long / 2 - 120 })
            Tube(m, new[] { new Vector3(x, 210, -Deep / 2 - 130), new Vector3(x, 210, -Deep / 2 + 40) }, 14, CafeBrass, 4, caps: false);

        // ---- the espresso machine, its middle at x Mx, its front (the groups) to +z
        const float Mx = -450, MHalf = 300, Tray = Top + 60;
        // (its base, the drip tray out in front: dark, its top steel)
        HotelKit.BevelBox(m, new Vector3(Mx, Top + 30, 20), new Vector3(2 * MHalf + 20, 60, 480), 12, ShopLit(ShopDark), CafeChrome);
        // (its housing: one profile -- up its front, out under the head, the head's face, round its shoulders, the flat top the cups stand
        // on, down its back -- drawn along x, its points shared so the chrome is lit round; an end plate at either end, red enamel)
        (float Z, float Y)[] shape = { (30, Tray), (30, Tray + 190), (170, Tray + 208), (180, Tray + 285), (150, Tray + 340), (70, Tray + 370), (-110, Tray + 370), (-180, Tray + 340), (-215, Tray + 280), (-215, Tray) };
        const float MTop = Tray + 370;
        m.Light = CafeChrome.Light;
        var ends = new[] { Mx - MHalf, Mx + MHalf }.Select(x => shape.Select(q => m.P(0, new Vector3(x, q.Y, q.Z))).ToArray()).ToArray();
        for (var k = 0; k + 1 < shape.Length; k++)
        {
            var hs = new[] { ends[0][k], ends[1][k], ends[1][k + 1], ends[0][k + 1] };
            var mid = hs.Aggregate(Vector3.Zero, (t, h) => t + m.At(h)) / 4;
            m.In(hs, CafeChrome.Colour, mid + new Vector3(0, -(shape[k + 1].Z - shape[k].Z), shape[k + 1].Y - shape[k].Y) * 1000);
        }
        m.Light = CafeEnamel.Light;
        foreach (var s in new[] { -1f, 1f })
        {
            var plate = shape.Select(q => m.P(0, new Vector3(Mx + s * (MHalf + 4), q.Y, q.Z))).ToArray();
            for (var k = 0; k < shape.Length / 2 - 1; k++)
                m.In(new[] { plate[k], plate[k + 1], plate[^(k + 2)], plate[^(k + 1)] }, CafeEnamel.Colour, new Vector3(Mx + s * 5000, Tray + 200, 0));
        }
        foreach (var gx in new[] { Mx - 140, Mx + 140 })
        {
            // (a group under the head, the portafilter's basket locked in under it, dark; its handle out and a little down; a cup under it)
            HotelKit.Lathe(m, new Vector3(gx, Tray + 96, 100), Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ,
                new[] { (0f, 0f), (30f, 0f), (40f, 10f), (40f, 36f), (47f, 42f), (47f, 100f) }, 6, b => b < 3 ? CafeBlack : CafeChrome);
            Tube(m, new[] { new Vector3(gx, Tray + 116, 132), new Vector3(gx + 12, Tray + 104, 205), new Vector3(gx + 22, Tray + 90, 256) }, 15, CafeBlack, 5);
            HotelKit.Turned(m, new Vector3(gx, Tray, 100), new[] { (22f, 0f), (32f, 52f), (27f, 52f), (0f, 44f) }, 6, CafeChina);
        }
        // (the gauge on the head's face: a chrome bezel, a white dial, its needle)
        HotelKit.Lathe(m, new Vector3(Mx, Tray + 246, 172), Vector3.UnitZ, Vector3.UnitX, Vector3.UnitY,
            new[] { (52f, 0f), (52f, 14f), (40f, 16f), (0f, 16f) }, 8, b => b < 2 ? CafeBlack : CafeChina);
        m.Line(m.P(0, new Vector3(Mx, Tray + 246, 190)), m.P(0, new Vector3(Mx + 24, Tray + 272, 190)), InkRed);
        foreach (var s in new[] { -1f, 1f })
        {
            // (a steam knob at either end of the head, its wand down to the tray)
            HotelKit.Orb(m, new Vector3(Mx + s * 250, Tray + 250, 190), 28, CafeBlack, 6, 3);
            Tube(m, new[] { new Vector3(Mx + s * 250, Tray + 200, 150), new Vector3(Mx + s * 270, Tray + 120, 205), new Vector3(Mx + s * 285, Tray + 40, 228) }, 9, CafeChrome, 4);
        }
        // (the cups warming on its top, a row of them; a brass rail round them)
        for (var k = 0; k < 6; k++)
            HotelKit.Lathe(m, new Vector3(Mx - 215 + k * 86, MTop, -20), Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ,
                new[] { (24f, 0f), (37f, 56f), (30f, 56f), (0f, 44f) }, 6, b => b == 2 ? CafeShade : CafeChina);
        Tube(m, new[] { new Vector3(Mx - MHalf + 12, MTop + 22, -112), new Vector3(Mx - MHalf + 12, MTop + 22, 72), new Vector3(Mx + MHalf - 12, MTop + 22, 72), new Vector3(Mx + MHalf - 12, MTop + 22, -112) }, 7, CafeBrass, 4, caps: false);

        // ---- the grinder: a dark turned body on its foot, the hopper's funnel full of beans, its clear rim, its lid
        HotelKit.Lathe(m, new Vector3(20, Top, -90), Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ,
            new[] { (74f, 0f), (74f, 26f), (54f, 46f), (50f, 205f), (62f, 222f), (62f, 240f), (34f, 244f), (36f, 256f), (86f, 335f), (90f, 372f), (70f, 386f), (0f, 392f) }, 7,
            b => b < 7 ? CafeBlack : b < 9 ? CafeBean : CafeBlack);
        Tube(m, new[] { new Vector3(20, Top + 170, -50), new Vector3(20, Top + 140, 0), new Vector3(20, Top + 95, 12) }, 16, CafeChrome, 4);

        // ---- the cake stand: turned china, pastries on it, a glass dome over them, a brass knob on the dome
        var cake = new Vector3(300, Top, -90);
        HotelKit.Turned(m, cake, new[] { (62f, 0f), (20f, 14f), (16f, 52f), (112f, 64f), (114f, 72f), (0f, 72f) }, 8, CafeChina);
        HotelKit.Orb(m, cake + new Vector3(-40, 88, 20), 40, CafePastry, 5, 2, 0.5f);
        HotelKit.Orb(m, cake + new Vector3(42, 88, 10), 38, CafePastry, 5, 2, 0.5f);
        HotelKit.Orb(m, cake + new Vector3(0, 90, -45), 40, CafePastry, 5, 2, 0.55f);
        HotelKit.Orb(m, cake + new Vector3(0, 122, 0), 34, CafePastry, 5, 2, 0.5f);
        {
            const int N = 8;
            var rings = new[] { (104f, 72f), (98f, 122f), (66f, 160f), (0f, 174f) }.Select(q => q.Item1 == 0
                ? new[] { m.P(0, cake + Vector3.UnitY * q.Item2) }
                : Enumerable.Range(0, N).Select(j => m.P(0, cake + new Vector3(MathF.Cos(j * MathF.Tau / N) * q.Item1, q.Item2, MathF.Sin(j * MathF.Tau / N) * q.Item1))).ToArray()).ToArray();
            for (var k = 0; k + 1 < rings.Length; k++)
                for (var j = 0; j < N; j++)
                {
                    var hs = rings[k + 1].Length == 1 ? new[] { rings[k][j], rings[k][(j + 1) % N], rings[k + 1][0] }
                                                      : new[] { rings[k][j], rings[k][(j + 1) % N], rings[k + 1][(j + 1) % N], rings[k + 1][j] };
                    var mid = hs.Aggregate(Vector3.Zero, (t, h) => t + m.At(h)) / hs.Length;
                    var outward = mid - (cake + Vector3.UnitY * 72);
                    if (Vector3.Dot(Vector3.Cross(m.At(hs[1]) - m.At(hs[0]), m.At(hs[2]) - m.At(hs[0])), outward) < 0) Array.Reverse(hs);
                    m.Raw(hs, CafeGlass, CarMesh.SeeThrough);
                }
        }
        HotelKit.Orb(m, cake + new Vector3(0, 186, 0), 14, CafeBrass, 4, 2);

        // ---- two coffees poured, on their saucers, their handles to the barista's right
        AddCoffee(m, new Vector3(215, Top, 150), 1, Vector3.UnitX, 6, fine: false, steam: false);
        AddCoffee(m, new Vector3(390, Top, 150), 1, Vector3.UnitX, 6, fine: false, steam: false);

        // ---- the blackboard over the bar, on two brass posts at the customers' edge: a wooden frame, its face black, a red rule, Coffee
        // chalked across it (to +z: to the camera); on its top the giant cup, steaming
        const float BoardZ = -240, BoardLow = 1560, Pixel = 40, BoardHigh = BoardLow + 7 * Pixel + 100;
        foreach (var x in new[] { -Long / 2 + 30, Long / 2 - 30 })
            Tube(m, new[] { new Vector3(x, Top, BoardZ), new Vector3(x, BoardLow + 10, BoardZ) }, 20, CafeBrass, 6, caps: false);
        HotelKit.HardBox(m, new Vector3(0, (BoardLow + BoardHigh) / 2, BoardZ), new Vector3(Long, BoardHigh - BoardLow, 56), ShopLit(ShopWood), bottom: true);
        var toRoom = new Vector3(0, (BoardLow + BoardHigh) / 2, 5000);
        float bx = Long / 2 - 36, by0 = BoardLow + 30, by1 = BoardHigh - 36, bz = BoardZ + 28;
        FlatQuad(m, new(-bx, by0, bz + 2), new(bx, by0, bz + 2), new(bx, by1, bz + 2), new(-bx, by1, bz + 2), InkBlack, toRoom);
        const string Word = "Coffee";
        float left = -TextRuns(Word).Columns * Pixel / 2, top = (by0 + by1) / 2 + 3.5f * Pixel;
        // (the chalk's pixels share their corners: drawn as they are, unlit, they need no light of their own)
        var chalk = new Dictionary<(int, int), int>();
        int Dot(int c, int r) => chalk.TryGetValue((c, r), out var h) ? h : chalk[(c, r)] = m.P(0, new Vector3(left + c * Pixel, top - r * Pixel, bz + 6));
        foreach (var (r, c0, c1) in TextRuns(Word).Runs)
            m.In(new[] { Dot(c0, r), Dot(c1 + 1, r), Dot(c1 + 1, r + 1), Dot(c0, r + 1) }, InkWhite, toRoom, unlit: true);
        foreach (var s in new[] { -1f, 1f })
            FlatQuad(m, new(s * (-left + 70), (by0 + by1) / 2 - 8, bz + 6), new(s * (bx - 50), (by0 + by1) / 2 - 8, bz + 6),
                     new(s * (bx - 50), (by0 + by1) / 2 + 8, bz + 6), new(s * (-left + 70), (by0 + by1) / 2 + 8, bz + 6), InkRed, toRoom);
        HotelKit.Turned(m, new Vector3(0, BoardHigh, BoardZ), new[] { (60f, 0f), (22f, 30f), (22f, 70f) }, 6, CafeBrass);
        AddCoffee(m, new Vector3(0, BoardHigh + 70, BoardZ), 3.2f, Vector3.UnitX, 8, fine: true, steam: true);
        return m.ToBody(header);
    }

    // The back door: shut, in a wooden frame, on the west wall's face (x 0), facing +x into the shop, its middle at z 0 (as the club's back
    // rooms' doorway, WingDoorway) -- a door of dark wood, four fielded panels (two over two), a steel kick plate, a brass knob on its rose,
    // the architrave mitred round it. Locked: Action at it, "It's locked." (the user, 2026-11-22, "The cycle shop, let's add a door at the back
    // and have it locked. We may add something there later, but we definitely don't want it to lead into the original shop" -- it was an
    // open doorway through to the baggage claim's hall)
    private static Body BuildShopDoorway(byte[] header)
    {
        var m = new CarMesh("the cycle shop's back door", new[] { -1 });
        m.Rounded = true; m.Limit = 1100;
        m.Light = 1f;
        const float Half = 450, Top = 1800, Rim = 80, Leaf = 44;
        var wall = new WallAxes(Vector3.Zero, Vector3.UnitZ, Vector3.UnitX);
        HotelKit.BevelBox(m, wall.At(0, Top / 2, Leaf / 2), wall.Size(2 * Half, Top, Leaf), 8, ShopLit(ShopWood));
        foreach (var s in new[] { -1f, 1f })
        {
            float u0 = s < 0 ? -Half + 90 : 45, u1 = s < 0 ? -45 : Half - 90;
            FieldedPanel(m, wall, u0, u1, 330, 880, Leaf, 22, 46, ShopLit(ShopWood));
            FieldedPanel(m, wall, u0, u1, 1000, Top - 110, Leaf, 22, 46, ShopLit(ShopWood));
        }
        HotelKit.Face(m, ShopLit(ShopSteel), wall.W, wall.At(-Half + 50, 40, Leaf + 3), wall.At(Half - 50, 40, Leaf + 3), wall.At(Half - 50, 230, Leaf + 3), wall.At(-Half + 50, 230, Leaf + 3));
        HotelKit.Lathe(m, wall.At(Half - 110, 940, Leaf), wall.W, wall.U, Vector3.UnitY,
            new[] { (0f, 0f), (48f, 0f), (48f, 10f), (20f, 18f), (16f, 44f), (34f, 56f), (40f, 74f), (30f, 90f), (0f, 94f) }, 8, _ => ShopLit(ShopGold));
        MitredFrame(m, wall, -Half, Half, 0, Top, 0, Rim, 70, ShopLit(ShopWood), bottom: false);
        // (over it, STAFF ONLY's plank: lighter wood, fielded)
        FieldedPanel(m, wall, -300, 300, Top + 150, Top + 320, 0, 30, 22, ShopLit(ShopWoodLight));
        return m.ToBody(header);
    }

    // The repair stand: three legs splayed from a collar low on its post, rubber feet; the post's lower tube, its height clamp and red lever,
    // the slimmer upper tube; a tool tray out on a bracket; at its head the clamp -- its red body, two jaws, its knob (the bike itself a
    // RepairBike prop lifted onto it, its top tube in the jaws). Foot at 0
    public const int StandHigh = 950;
    private static Body BuildRepairStand(byte[] header)
    {
        var m = new CarMesh("the cycle shop's repair stand", new[] { -1 });
        m.Rounded = true; m.Limit = 1100;
        m.Light = 1f;
        for (var k = 0; k < 3; k++)
        {
            var a = MathF.PI / 2 + k * MathF.Tau / 3;
            var foot = new Vector3(430 * MathF.Cos(a), 24, 430 * MathF.Sin(a));
            HotelKit.Rod(m, new Vector3(0, 300, 0), foot, 20, ShopLit(ShopSteel));
            HotelKit.Orb(m, foot - new Vector3(0, 6, 0), 32, ShopLit(ShopRubber), 6, 3, 0.7f);
        }
        HotelKit.Turned(m, Vector3.Zero, new[] { (0f, 270f), (46f, 270f), (48f, 290f), (46f, 340f), (34f, 350f), (34f, 620f), (46f, 630f), (46f, 680f), (28f, 690f), (26f, StandHigh - 70f), (0f, StandHigh - 70f) }, 8, ShopLit(ShopSteel));
        HotelKit.Rod(m, new Vector3(46, 655, 0), new Vector3(70, 600, 90), 10, ShopLit(Red), 5);
        HotelKit.Rod(m, new Vector3(0, 560, 0), new Vector3(0, 560, -250), 12, ShopLit(ShopSteel), 5);
        HotelKit.Turned(m, new Vector3(0, 556, -330), new[] { (0f, 0f), (92f, 0f), (112f, 40f), (104f, 44f), (86f, 10f), (0f, 10f) }, 10, ShopLit(ShopDark));
        HotelKit.BevelBox(m, new Vector3(0, StandHigh - 30, 0), new Vector3(110, 100, 170), 22, ShopLit(Red));
        foreach (var s in new[] { -1f, 1f })
            HotelKit.BevelBox(m, new Vector3(s * 42, StandHigh + 40, 0), new Vector3(30, 70, 160), 8, ShopLit(ShopDark));
        HotelKit.Lathe(m, new Vector3(55, StandHigh - 30, 0), Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ,
            new[] { (0f, 0f), (14f, 0f), (14f, 40f), (38f, 46f), (42f, 70f), (30f, 84f), (0f, 86f) }, 8, _ => ShopLit(ShopDark));
        return m.ToBody(header);
    }

    // The wall of wheels: a slatwall on the north wall's face (z 0), facing +z -- a dark backing, slats across it, each a face and a
    // chamfered top, in a mitred frame -- four bike wheels hung on hooks in two rows (a round tyre, the steel rim inside it, a hub, its
    // spokes laced from both flanges), its foot at 0
    private static Body BuildWheelWall(byte[] header)
    {
        var m = new CarMesh("the cycle shop's wall of wheels", new[] { -1 });
        m.Rounded = true; m.Limit = 1100;
        m.Light = 1f;
        const float W = 1700, Low = 420, High = 1820, R = 260, HubOut = 90;
        var wall = new WallAxes(Vector3.Zero, Vector3.UnitX, Vector3.UnitZ);
        HotelKit.Face(m, ShopLit(ShopDark), Vector3.UnitZ, new(-W / 2, Low, 6), new(W / 2, Low, 6), new(W / 2, High, 6), new(-W / 2, High, 6));
        const int Slats = 7;
        var pitch = (High - Low) / Slats;
        for (var k = 0; k < Slats; k++)
        {
            float y0 = Low + k * pitch + 14, y1 = Low + (k + 1) * pitch - 14;
            HotelKit.Face(m, ShopLit(ShopWoodLight), Vector3.UnitZ, new(-W / 2, y0, 30), new(W / 2, y0, 30), new(W / 2, y1 - 10, 30), new(-W / 2, y1 - 10, 30));
            HotelKit.Face(m, ShopLit(ShopWoodLight), Unit(new Vector3(0, 1, 1)), new(-W / 2, y1 - 10, 30), new(W / 2, y1 - 10, 30), new(W / 2, y1, 20), new(-W / 2, y1, 20));
            HotelKit.Face(m, ShopLit(ShopWoodLight), Vector3.UnitY, new(-W / 2, y1, 6), new(W / 2, y1, 6), new(W / 2, y1, 20), new(-W / 2, y1, 20));
        }
        MitredFrame(m, wall, -W / 2, W / 2, Low, High, 0, 40, 46, ShopLit(ShopWood));
        foreach (var row in new[] { Low + 380f, Low + 1040f })
            foreach (var col in new[] { -W / 4, W / 4 })
            {
                var hub = new Vector3(col, row, HubOut);
                Torus(m, hub, Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ, R, 34, 14, 5, ShopLit(ShopRubber));
                Torus(m, hub, Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ, R - 26, 16, 14, 3, ShopLit(ShopSteel));
                HotelKit.Lathe(m, hub - Vector3.UnitZ * 50, Vector3.UnitZ, Vector3.UnitX, Vector3.UnitY,
                    new[] { (0f, 0f), (26f, 0f), (30f, 14f), (14f, 24f), (14f, 76f), (30f, 86f), (26f, 100f), (0f, 100f) }, 6, _ => ShopLit(ShopSteel));
                int near = m.P(0, hub - Vector3.UnitZ * 36), far = m.P(0, hub + Vector3.UnitZ * 36);
                for (var k = 0; k < 12; k++)
                {
                    var a = k * MathF.Tau / 12;
                    m.Line(k % 2 == 0 ? near : far, m.P(0, hub + new Vector3((R - 34) * MathF.Cos(a), (R - 34) * MathF.Sin(a), 0)), ShopSteel);
                }
                HotelKit.Rod(m, new Vector3(col, row + R - 30, 20), new Vector3(col, row + R - 10, HubOut + 40), 12, ShopLit(ShopSteel), 5);
            }
        return m.ToBody(header);
    }

    private static Body BuildLeaningBoard(byte[] header)
    {
        var m = new CarMesh("the Hoverboard, leaning on a wall", new[] { -1 });
        m.Rounded = true; m.Limit = 1100;
        m.Light = 1f;
        // (the board's frame -- x across, y its deck's way, z its nose -- stood on its tail: its nose up, its deck to +z; a turn, not a
        // mirror, as the inventory's model (CitadelHoverboard.Model); then leant back, its top to -z)
        var lean = Matrix4x4.CreateRotationX(-BoardLean);
        Vector3 Stood(Vector3 v) => Vector3.Transform(new Vector3(-v.X, v.Z, v.Y), lean);
        var faces = CitadelHoverboard.Faces(CitadelHoverboard.Plain);
        var all = faces.SelectMany(f => f.Corners).Select(Stood).ToList();
        // (its foot on the floor, its top's back at z 0 -- against the wall behind the actor's place)
        var shift = new Vector3(0, -all.Min(p => p.Y), -all.Min(p => p.Z));
        foreach (var (corners, colour, lit) in faces)
            m.Raw(corners.Select(c => m.P(0, Stood(c) + shift)).ToArray(), colour, unlit: !lit);
        return m.ToBody(header);
    }
}

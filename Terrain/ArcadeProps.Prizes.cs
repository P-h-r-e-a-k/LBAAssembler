using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// The secret arcade's prizes: bodies 150-199 of the arcade's own entity (ArcadeProps). Each modelled the hotel's way (HotelKit: hard faces
// with corners of their own, bevels, round things lit smoothly), its art geometry a hair proud of its faces, what glows drawn as it is
// (unlit); each to LBA Racing Adventure's engine's 1,100 points and polygons. The west wall's are modelled facing +z, then turned to face
// +x (PrizeFaceEast), their backs at x 0:
//   - the prize wall, in two halves side by side (PrizeWallNorth, z -1900..0; PrizeWallSouth, 0..1900): red lacquered shelving stepped back
//     as it rises, black shelves with gold lips, five tiers crammed with prizes -- plush Grobos, rabbibunnies, Dinoflies, Twinsen and Zoe
//     dolls, balls, magic balls, toy race cars, clover-leaf keyrings, boxed toys -- the tiers' ticket prices on their lips, a chaser of lamps
//     along the top, a giant plush on top;
//   - the glass prize counter (PrizeCounterBody), the ticket muncher (PrizeMuncher), the drinks machine (PrizeVending), the token changer
//     (PrizeTokens);
//   - on the floor, facing +z: the popcorn cart (PrizePopcorn), a bistro table (PrizeTable) and its tall chair (PrizeStool);
//   - over the lift, on the north wall: the ARCADE neon (PrizeNeon), its foot 2100 over the floor.
// (Only what the room's camera sees is modelled on the wall's pieces: it looks from the south-east, so of a west-wall piece its front, its
// top and its south side.)
internal static partial class ArcadeProps
{
    public const int PrizeFirst = 150, PrizeLast = 199;
    // (LBA Racing Adventure's engine draws up to 1,100 points and 1,100 polygons a body)
    private const int PrizeLimit = 1100;
    public const int PrizeWallNorth = 150, PrizeWallSouth = 151, PrizeCounterBody = 152, PrizeMuncher = 153, PrizeVending = 154, PrizeTokens = 155,
        PrizePopcorn = 156, PrizeTable = 157, PrizeStool = 158, PrizeNeon = 159;

    internal static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> PrizeBodies => new (int, string, Func<byte[], Body>)[]
    {
        (PrizeWallNorth, "the arcade's prize wall, its north half", h => BuildPrizeWall(h, true)),
        (PrizeWallSouth, "the arcade's prize wall, its south half", h => BuildPrizeWall(h, false)),
        (PrizeCounterBody, "the arcade's glass prize counter", BuildPrizeCounter),
        (PrizeMuncher, "the arcade's ticket muncher", BuildTicketMuncher),
        (PrizeVending, "the arcade's drinks machine", BuildDrinksMachine),
        (PrizeTokens, "the arcade's token changer", BuildTokenChanger),
        (PrizePopcorn, "the arcade's popcorn cart", BuildPopcornCart),
        (PrizeTable, "the arcade's bistro table", BuildBistroTable),
        (PrizeStool, "the arcade's tall chair", BuildBarChair),
        (PrizeNeon, "the arcade's ARCADE neon", BuildArcadeNeon),
    };

    // Each body's box (null: none of this file's), in the axes it stands in (the west wall's turned: x out from the wall, z along it)
    public static short[]? PrizeBox(int generic) => generic switch
    {
        PrizeWallNorth => new short[] { 0, 0, -1900, 500, 2400, 0 },
        PrizeWallSouth => new short[] { 0, 0, 0, 500, 2400, 1900 },
        PrizeCounterBody => new short[] { -250, 0, -1450, 250, 1270, 1450 },
        PrizeMuncher => new short[] { -300, 0, -300, 360, 1760, 300 },
        PrizeVending => new short[] { 0, 0, -450, 800, 1900, 450 },
        PrizeTokens => new short[] { 0, 0, -200, 400, 1500, 200 },
        PrizePopcorn => new short[] { -360, 0, -330, 360, 1930, 330 },
        PrizeTable => new short[] { -350, 0, -350, 350, 1000, 350 },
        PrizeStool => new short[] { -225, 0, -260, 225, 1100, 225 },
        // (high on the wall over the lift: a thin slab at its own height)
        PrizeNeon => new short[] { -(short)NeonHalf, (short)NeonFoot, 0, (short)NeonHalf, (short)NeonTop, 90 },
        _ => null,
    };

    // ---- the prize wall. Built facing +z (x along the wall, the north half from the seam at x 0 to x 1900, the south half from -1900 to the
    // seam), turned to face +x when done; the camera sees the -x side of each thing on it. Its tiers' tops (the last the top of the shelving);
    // the shelving's front, stepping back from the base cabinet's 440 to the top's 230
    private static readonly float[] WallTier = { 300, 680, 1000, 1310, 1600 };
    private static float WallDepth(float y) => 400 - 190 * Math.Clamp((y - 300) / 1300, 0, 1);
    private const float WallPanel = 40, WallTop = 1640;
    // (each tier's ticket's colour, its price band)
    private static readonly int[] WallTagCard = { 8 * 16 + 14, 10 * 16 + 14, 6 * 16 + 13, 15 * 16 + 3, 4 * 16 + 15 };

    private static readonly Finish WallRed = new(4 * 16 + 5, 0.9f), WallRedLit = new(4 * 16 + 6, 0.8f), WallShelf = new(12 * 16 + 4, 0.35f),
        WallGold = new(6 * 16 + 9, 0.55f), WallGoldDark = new(6 * 16 + 6, 0.7f), WallBack = new(12 * 16 + 2, 0.3f), WallPlinth = new(3 * 16 + 0, 0.3f);

    private static Body BuildPrizeWall(byte[] header, bool north)
    {
        var m = new CarMesh(north ? "the arcade's prize wall, north half" : "the arcade's prize wall, south half", new[] { -1 }) { Limit = PrizeLimit };
        // (x along the wall: from the half's left end to its right as the wall is faced; the seam at 0)
        float xa = north ? 0 : -1900, xb = north ? 1900 : 0;
        float inA = xa + WallPanel, inB = xb - WallPanel;

        // the back: a board the full height, near black
        HotelKit.Face(m, WallBack, Z, new Vector3(xa, 0, 20), new Vector3(xb, 0, 20), new Vector3(xb, WallTop, 20), new Vector3(xa, WallTop, 20));

        // the end panels, red, their fronts stepping back with the shelves, their front edges gold: of the north half's seam panel only its
        // front shows (the south half's is beside it)
        WallEndPanel(m, xa, xa + WallPanel, side: !north);
        WallEndPanel(m, xb - WallPanel, xb, side: true);
        // (and a divider up the middle, each half two bays: its front only, so it hides none of what is behind it)
        WallEndPanel(m, (xa + xb) / 2 - WallPanel / 2, (xa + xb) / 2 + WallPanel / 2, side: false);

        // the base cabinet under the first tier: its plinth set back, its red front, a gold-framed panel along it with its stars
        {
            float d = WallDepth(WallTier[0]);
            HotelKit.Face(m, WallPlinth, Z, new Vector3(inA, 0, d - 30), new Vector3(inB, 0, d - 30), new Vector3(inB, 60, d - 30), new Vector3(inA, 60, d - 30));
            HotelKit.Face(m, WallPlinth, Y, new Vector3(inA, 60, d - 30), new Vector3(inB, 60, d - 30), new Vector3(inB, 60, d), new Vector3(inA, 60, d));
            HotelKit.Face(m, WallRed, Z, new Vector3(inA, 60, d), new Vector3(inB, 60, d), new Vector3(inB, WallTier[0] - 40, d), new Vector3(inA, WallTier[0] - 40, d));
            var mid = (inA + inB) / 2;
            Citadel.CitadelProps.ClubFrame(m, new Vector3(mid, 160, d), (inB - inA) / 2 - 90, 58, new[] { (0f, 4f), (10f, 16f), (22f, 0f) }, WallGold);
            var art = PrizeFlat.Facing(m, d + 6);
            var stars = north ? new[] { 6 * 16 + 13, 10 * 16 + 14 } : new[] { 4 * 16 + 15, 6 * 16 + 13 };
            for (var k = 0; k < 2; k++) art.Star(stars[k], mid + (k == 0 ? -1 : 1) * (inB - inA) * 0.25f, 160, 50, 20, 5, 90, 1);
        }

        // the tiers: each shelf's top and its gold lip (a rounded nose: its top's slope, its front, its underside's slope)
        for (var t = 0; t < WallTier.Length; t++)
        {
            float y = WallTier[t], d = WallDepth(y);
            var lip = t == 4 ? 70f : 40f;
            HotelKit.Face(m, t == 4 ? WallRedLit : WallShelf, Y, new Vector3(inA, y, 20), new Vector3(inB, y, 20), new Vector3(inB, y, d - 12), new Vector3(inA, y, d - 12));
            if (t == 4)
            {
                HotelKit.Face(m, WallGold, new Vector3(0, 1, 1), new Vector3(inA, y, d - 12), new Vector3(inB, y, d - 12), new Vector3(inB, y - 12, d), new Vector3(inA, y - 12, d));
                HotelKit.Face(m, WallRed, Z, new Vector3(inA, y - 12, d), new Vector3(inB, y - 12, d), new Vector3(inB, y - lip, d), new Vector3(inA, y - lip, d));
                HotelKit.Face(m, WallGoldDark, new Vector3(0, -1, 1), new Vector3(inA, y - lip, d), new Vector3(inB, y - lip, d), new Vector3(inB, y - lip - 10, d - 12), new Vector3(inA, y - lip - 10, d - 12));
            }
            else
            {
                // (a rounded nose: its bands' points shared, so it is lit as a curve, bright over the top, darker under)
                var nose = t == 0 ? new (float Z, float Y)[] { (d - 12, y), (d, y - 12), (d, y - lip) } : new (float Z, float Y)[] { (d - 12, y), (d, y - 12), (d, y - lip), (d - 12, y - lip - 10) };
                var bands = new[] { (WallGold, new Vector3(0, 1, 1)), (WallGold, Z), (WallGoldDark, new Vector3(0, -1, 1)) };
                var rows = nose.Select((q, k) => { m.Light = bands[Math.Min(k, 2)].Item1.Light; return (A: m.P(0, new Vector3(inA, q.Y, q.Z)), B: m.P(0, new Vector3(inB, q.Y, q.Z))); }).ToArray();
                for (var k = 0; k + 1 < rows.Length; k++)
                    m.In(new[] { rows[k].A, rows[k].B, rows[k + 1].B, rows[k + 1].A }, bands[k].Item1.Colour, new Vector3((inA + inB) / 2, (nose[k].Y + nose[k + 1].Y) / 2, d) + bands[k].Item2 * 1000);
            }
            var art = PrizeFlat.Facing(m, d + 1);
            // (the top's lip a red fascia, a gold rule under it and a chaser of lamps along it, yellow and white in turn)
            if (t == 4)
            {
                art.Rect(6 * 16 + 11, inA, y - lip + 4, inB, y - lip + 12, 1);
                // (the north half's lamps on its PRIZES sign over the fascia instead)
                var lamps = north ? 0 : 6;
                for (var k = 0; k < lamps; k++)
                    art.Disc(k % 2 == 0 ? 15 * 16 + 5 : 15 * 16 + 8, inA + (inB - inA) * (k + 0.5f) / lamps, y - 34, 22, 6, 1);
            }
            // (each tier's ticket, its colour its price band, hanging from its lip)
            else PrizeTicket(art, inA + (inB - inA) * ((t % 2 == 0) == north ? 0.27f : 0.73f), y - 44, 190, 96, WallTagCard[t], 2);
        }

        WallPrizes(m, north, inA, inB);
        PrizeFaceEast(m);
        return m.ToBody(header);
    }

    // An end panel from x p0 to p1: its -x side (the side the camera sees) if asked, its front edge (up the base, then sloping back with the
    // tiers) gold between two chamfers, its top
    private static void WallEndPanel(CarMesh m, float p0, float p1, bool side)
    {
        float d0 = WallDepth(0) + 20, y1 = WallTier[0], d1 = WallDepth(WallTop) + 20, top = WallTop;
        if (side)
        {
            m.Light = WallRed.Light;
            var c = new[] { new Vector3(p0, 0, 0), new Vector3(p0, 0, d0 - 14), new Vector3(p0, y1, d0 - 14), new Vector3(p0, top - 14, d1 - 14), new Vector3(p0, top - 14, 0) }.Select(v => m.P(0, v)).ToArray();
            m.In(new[] { c[0], c[1], c[2], c[4] }, WallRed.Colour, new Vector3(p0 - 1000, y1 / 2, d0 / 2));
            m.In(new[] { c[2], c[3], c[4] }, WallRed.Colour, new Vector3(p0 - 1000, top / 2, d1 / 2));
        }
        float a = p0 + 12, b = p1 - 12;
        var slope = Vector3.Normalize(new Vector3(0, d0 - d1, top - y1));
        HotelKit.Face(m, WallGold, Z, new Vector3(a, 0, d0), new Vector3(b, 0, d0), new Vector3(b, y1, d0), new Vector3(a, y1, d0));
        HotelKit.Face(m, WallGold, slope, new Vector3(a, y1, d0), new Vector3(b, y1, d0), new Vector3(b, top, d1), new Vector3(a, top, d1));
        foreach (var (x, xi, s) in new[] { (p0, a, -1f), (p1, b, 1f) })
        {
            if (s > 0 && !side) continue;
            HotelKit.Face(m, WallRedLit, Vector3.Normalize(new Vector3(s, 0, 1)), new Vector3(x, 0, d0 - 14), new Vector3(xi, 0, d0), new Vector3(xi, y1, d0), new Vector3(x, y1, d0 - 14));
            HotelKit.Face(m, WallRedLit, Vector3.Normalize(new Vector3(s, 0, 0) + slope), new Vector3(x, y1, d0 - 14), new Vector3(xi, y1, d0), new Vector3(xi, top, d1), new Vector3(x, top - 14, d1 - 14));
        }
        HotelKit.Face(m, WallGoldDark, Y, new Vector3(p0, top, 0), new Vector3(p1, top, 0), new Vector3(p1, top, d1), new Vector3(p0, top, d1));
    }

    // ---- the glass prize counter: built facing +z (x along it, -1450..1450; z -250..250), turned to face +x. Its red lacquered base with
    // gold-framed panels, the glass case on it -- chrome posts and rails, the glass told by its tinted edges and a glint or two, so what is
    // inside reads -- prizes on its floor and on a riser at its back, and on its glass top the ticket-counting machine and the bell
    private static readonly Finish CounterRed = new(4 * 16 + 5, 0.9f), CounterVelvet = new(13 * 16 + 2, 0.5f), Chrome = new(3 * 16 + 6, 0.7f),
        ChromeDark = new(3 * 16 + 4, 0.7f), CounterGold = new(6 * 16 + 9, 0.55f), BellGold = new(6 * 16 + 8, 0.6f), CounterBlack = new(3 * 16 + 0, 0.4f);
    private const int GlassTint = 10 * 16 + 7, GlassGlint = 10 * 16 + 14;

    private static Body BuildPrizeCounter(byte[] header)
    {
        var m = new CarMesh("the arcade's prize counter", new[] { -1 }) { Limit = PrizeLimit };
        const float half = 1450, depth = 250, baseTop = 460, glassTop = 940, gx = 1440, gz = 230;
        const int seen = -1;
        // the plinth, set back; the base, its edges chamfered, its top the case's velvet floor
        HotelKit.Face(m, CounterBlack, Z, new Vector3(-half + 20, 0, depth - 20), new Vector3(half - 20, 0, depth - 20), new Vector3(half - 20, 60, depth - 20), new Vector3(-half + 20, 60, depth - 20));
        HotelKit.Face(m, CounterBlack, -X, new Vector3(-half + 20, 0, -depth + 20), new Vector3(-half + 20, 0, depth - 20), new Vector3(-half + 20, 60, depth - 20), new Vector3(-half + 20, 60, -depth + 20));
        PrizeBevel(m, new Vector3(0, (60 + baseTop) / 2, 0), new Vector3(2 * half, baseTop - 60, 2 * depth), 24, CounterRed, CounterVelvet, sides: seen);
        // (its front's three gold-framed panels, a bold picture on each: a star, a ticket, a star)
        var art = PrizeFlat.Facing(m, depth + 8);
        for (var k = -1; k <= 1; k++)
        {
            var cx = k * 2 * half / 3;
            Citadel.CitadelProps.ClubFrame(m, new Vector3(cx, 250, depth), half / 3 - 110, 120, new[] { (0f, 4f), (10f, 16f), (22f, 0f) }, CounterGold);
            if (k == 0) PrizeTicket(art, cx, 250, 300, 150, 15 * 16 + 3, 1);
            else art.Star(k < 0 ? 15 * 16 + 5 : 10 * 16 + 14, cx, 250, 95, 38, 5, 90, 1);
        }
        // (the -x end's panel)
        PrizePlace(m, new Vector3(-half, 0, 0), -X, () =>
            Citadel.CitadelProps.ClubFrame(m, new Vector3(0, 250, 0), depth - 90, 120, new[] { (0f, 4f), (10f, 16f), (22f, 0f) }, CounterGold));

        // the case's riser at the back, velvet; the prizes on the floor and on the riser
        PrizeBlock(m, new Vector3(0, (baseTop + 640) / 2, -130), new Vector3(2 * gx - 40, 640 - baseTop, 180), CounterVelvet, sides: seen);
        {
            float y = baseTop + 2, z = 110;
            PrizeLittle(m, new Vector3(-1180, y, z), 230, 0, PlushGrobo, PlushGroboPink);
            HotelKit.Turned(m, new Vector3(-880, y, z), new[] { (58f, 0f), (44f, 26f), (0f, 26f) }, 6, StandGold);
            PrizeBall(m, new Vector3(-880, y + 20, z), 84, MagicBall, 7);
            PrizeToyCar(m, new Vector3(-520, y, z + 20), 300, CarYellow, seen);
            PrizeBall(m, new Vector3(-160, y, z), 62, BallRed);
            PrizeBall(m, new Vector3(-40, y, z + 40), 52, BallBlue);
            PrizeLittle(m, new Vector3(220, y, z), 240, 1, PlushBunnyLemon, PlushPinkEar);
            PrizeLittleDoll(m, new Vector3(520, y, z), 230, false);
            PrizeLittleDoll(m, new Vector3(760, y, z), 230, true);
            PrizeLittle(m, new Vector3(1120, y, z), 240, 2, PlushDino, PlushDinoWing);
            y = 642; z = -130;
            PrizeCarton(m, new Vector3(-1050, y, z), new Vector3(260, 240, 140), CartonBlue, PrizeInk, 6 * 16 + 13, seen, CartonStar);
            PrizeKeyring(m, new Vector3(-650, y + 250, z + 30), 220, CloverGreen);
            PrizeCarton(m, new Vector3(-300, y, z), new Vector3(240, 220, 140), CartonRed, PrizeInk, 15 * 16 + 4, seen, CartonHeart);
            PrizeBall(m, new Vector3(30, y, z), 70, BallGreen, 7);
            PrizeCarton(m, new Vector3(380, y, z), new Vector3(260, 250, 140), CartonViolet, PrizeInk, 3 * 16 + 14, seen, CartonBall);
            PrizeLittle(m, new Vector3(800, y, z), 230, 1, PlushBunnyPink, null);
            PrizeCarton(m, new Vector3(1180, y, z), new Vector3(240, 230, 140), CartonGreen, PrizeInk, 6 * 16 + 13, seen, CartonGrobo);
        }

        // the case's frame: chrome posts at its corners and between its front's panes, rails along its top and its foot
        foreach (var (x, z) in new[] { (-gx, gz), (-gx / 3, gz), (gx / 3, gz), (gx, gz), (-gx, -gz) })
            PrizeBlock(m, new Vector3(x + (x < 0 ? 18 : -18), (baseTop + glassTop) / 2, z + (z > 0 ? -18 : 18)), new Vector3(36, glassTop - baseTop, 36), Chrome, sides: seen);
        HotelKit.Face(m, Chrome, Z, new Vector3(-gx, glassTop - 30, gz + 1), new Vector3(gx, glassTop - 30, gz + 1), new Vector3(gx, glassTop + 6, gz + 1), new Vector3(-gx, glassTop + 6, gz + 1));
        HotelKit.Face(m, Chrome, -X, new Vector3(-gx - 1, glassTop - 30, -gz), new Vector3(-gx - 1, glassTop - 30, gz), new Vector3(-gx - 1, glassTop + 6, gz), new Vector3(-gx - 1, glassTop + 6, -gz));
        HotelKit.Face(m, CounterGold, Z, new Vector3(-gx, baseTop, gz + 4), new Vector3(gx, baseTop, gz + 4), new Vector3(gx, baseTop + 26, gz + 4), new Vector3(-gx, baseTop + 26, gz + 4));
        // (the glass top's chrome rim: its four sides, the top's own tint inside them)
        var top = new PrizeFlat(m, (u, v, layer) => new Vector3(u, glassTop + 6 + layer * 1.5f, v), Y);
        top.Rect(55, -gx, gz - 30, gx, gz, 1);
        top.Rect(55, -gx, -gz, gx, -gz + 30, 1);
        top.Rect(55, -gx, -gz + 30, -gx + 30, gz - 30, 1);
        top.Rect(55, gx - 30, -gz + 30, gx, gz - 30, 1);
        // (the glass: a tinted band inside each pane's frame, a glint across it)
        var front = PrizeFlat.Facing(m, gz + 2);
        for (var k = 0; k < 3; k++)
        {
            float x0 = -gx + k * 2 * gx / 3 + 36, x1 = x0 + 2 * gx / 3 - 72;
            PrizeGlassEdge(front, x0, baseTop + 26, x1, glassTop - 30, 28);
            front.Poly(GlassGlint, 2, (x0 + 120, baseTop + 60), (x0 + 175, baseTop + 60), (x0 + 330, glassTop - 60), (x0 + 275, glassTop - 60));
        }
        PrizeGlassEdge(top, -gx + 30, -gz + 30, gx - 30, gz - 30, 28, 2);
        top.Poly(GlassGlint, 3, (-600, -gz + 60), (-520, -gz + 60), (-380, gz - 60), (-460, gz - 60));
        top.Poly(GlassGlint, 3, (500, -gz + 60), (540, -gz + 60), (680, gz - 60), (640, gz - 60));
        var end = new PrizeFlat(m, (u, v, layer) => new Vector3(-gx - 2 - layer * 1.5f, v, -u), -X);
        PrizeGlassEdge(end, -gz + 36, baseTop + 26, gz - 36, glassTop - 30, 28);

        // on the glass top: the ticket-counting machine (its body, its sloping display lit red, the slot on top with a ticket going in) and
        // the bell
        {
            var c = new Vector3(620, glassTop + 6, -20);
            PrizeBevel(m, c + new Vector3(0, 110, 0), new Vector3(340, 220, 280), 22, ChromeDark, Chrome, sides: seen);
            HotelKit.Face(m, CounterBlack, Vector3.Normalize(new Vector3(0, 1, 1.4f)), c + new Vector3(-140, 150, 142), c + new Vector3(140, 150, 142), c + new Vector3(140, 210, 100), c + new Vector3(-140, 210, 100));
            HotelKit.Unlit(m, 4 * 16 + 12, Vector3.Normalize(new Vector3(0, 1, 1.4f)), c + new Vector3(-110, 162, 136), c + new Vector3(110, 162, 136), c + new Vector3(110, 200, 110), c + new Vector3(-110, 200, 110));
            HotelKit.Face(m, CounterBlack, Y, c + new Vector3(-90, 221, -40), c + new Vector3(90, 221, -40), c + new Vector3(90, 221, -10), c + new Vector3(-90, 221, -10));
            PrizeBlock(m, c + new Vector3(0, 270, -25), new Vector3(150, 100, 8), TicketOrange, sides: seen);
            var b = new Vector3(-420, glassTop + 6, 40);
            HotelKit.Turned(m, b, new[] { (0f, 0f), (110f, 0f), (110f, 22f), (96f, 30f), (86f, 34f), (80f, 60f), (62f, 98f), (32f, 116f), (14f, 120f), (12f, 136f), (22f, 146f), (0f, 152f) }, 10, BellGold);
        }
        PrizeFaceEast(m);
        return m.ToBody(header);
    }
    private static readonly Finish TicketOrange = new(15 * 16 + 2, 0.3f);

    // a pane's glass: a tinted band `w` wide just inside its frame (u0..u1, v0..v1 on the flat)
    private static void PrizeGlassEdge(PrizeFlat a, float u0, float v0, float u1, float v1, float w, int layer = 1)
    {
        a.Rect(GlassTint, u0, v0, u1, v0 + w, layer);
        a.Rect(GlassTint, u0, v1 - w, u1, v1, layer);
        a.Rect(GlassTint, u0, v0 + w, u0 + w, v1 - w, layer);
        a.Rect(GlassTint, u1 - w, v0 + w, u1, v1 - w, layer);
    }

    // ---- the ticket muncher: built facing +z (x -300..300, z -300..300), turned to face +x. A green monster of a machine: its arched body
    // on a chrome plinth, a big face -- its eyes, its brows, its red lips round the ticket slot, its teeth, a ticket half eaten -- the lit
    // count under it, the receipt slot, a band of teeth round its foot, a lit header on its crown (a ticket and stars)
    private static readonly Finish MunchGreen = new(8 * 16 + 9, 0.6f), MunchLip = new(4 * 16 + 8, 0.7f), MunchEye = new(3 * 16 + 11, 0.45f), MunchBrow = new(3 * 16 + 1, 0.5f);

    private static Body BuildTicketMuncher(byte[] header)
    {
        var m = new CarMesh("the arcade's ticket muncher", new[] { -1 }) { Limit = PrizeLimit };
        const int seen = -1;
        const float w = 270, front = 280, foot = 130, shoulder = 1200;
        // the plinth; the body, arched, its front edge bevelled
        PrizeBevel(m, new Vector3(0, foot / 2, 0), new Vector3(600, foot, 600), 22, ChromeDark, Chrome, sides: seen);
        var outline = new List<Vector2> { new(-w, foot), new(w, foot) };
        outline.AddRange(PrizeArc(0, shoulder, w, 0, 180, 8));
        PrizeSlab(m, outline.ToArray(), -front, front, 34, MunchGreen, MunchGreen, null, i => i >= 2);
        var art = PrizeFlat.Facing(m, front + 1);
        // (the eyes, white balls with black pupils looking out; the brows over them, frowning in)
        foreach (var s in new[] { -1f, 1f })
        {
            var eye = new Vector3(s * 118, shoulder + 40, front + 30);
            HotelKit.Orb(m, eye, 92, MunchEye, 8, 4);
            HotelKit.Orb(m, eye + new Vector3(-s * 12, -10, 72), 40, PrizeTyre, 6, 3);
            HotelKit.Face(m, MunchBrow, Vector3.Normalize(new Vector3(0, 0.3f, 1)), eye + new Vector3(-s * 20, 120, 40), eye + new Vector3(s * 110, 150, 20),
                eye + new Vector3(s * 110, 190, 20), eye + new Vector3(-s * 20, 175, 40));
        }
        // (the mouth: its lips, the dark slot, the tongue, the teeth top and bottom, a ticket half eaten)
        const float my = 930, mw = 190, mh = 85;
        Citadel.CitadelProps.ClubFrame(m, new Vector3(0, my, front), mw, mh, new[] { (0f, 30f), (22f, 44f), (48f, 0f) }, MunchLip);
        art.Rect(PrizeInk, -mw, my - mh, mw, my + mh, 1);
        art.Rect(4 * 16 + 12, -mw + 40, my - mh, mw - 40, my - mh + 40, 2);
        var teeth = new PrizeFlat(m, (u, v, layer) => new Vector3(u, v, front + 30 + layer * 1.5f), Z);
        for (var k = 0; k < 5; k++)
        {
            float x0 = -mw + k * 2 * mw / 5, x1 = x0 + 2 * mw / 5;
            teeth.Poly(PrizeWhite, 1, (x0, my + mh), (x1, my + mh), ((x0 + x1) / 2, my + mh - 62));
            if (k is 1 or 3) continue;
            teeth.Poly(PrizeWhite, 1, (x0, my - mh), ((x0 + x1) / 2, my - mh + 56), (x1, my - mh));
        }
        PrizeBlock(m, new Vector3(40, my - 30, front + 70), new Vector3(170, 10, 150), TicketOrange, sides: seen);
        // (the count, lit: a black bezel, the tickets fed so far in big yellow digits)
        PrizeBevel(m, new Vector3(0, 660, front + 15), new Vector3(500, 260, 30), 12, MunchBrow, sides: seen);
        var led = PrizeFlat.Facing(m, front + 31);
        led.Write("250", 40, 0, 560, 15 * 16 + 5, 1, small: true);
        // (the receipt slot, its paper curling out)
        PrizeBevel(m, new Vector3(0, 420, front + 12), new Vector3(300, 80, 24), 8, Chrome, sides: seen);
        art.Rect(PrizeInk, -110, 410, 110, 432, 2);
        HotelKit.Face(m, new Finish(3 * 16 + 12, 0.3f), Vector3.Normalize(new Vector3(0, -0.4f, 1)), new Vector3(-80, 412, front + 26), new Vector3(80, 412, front + 26),
            new Vector3(80, 300, front + 70), new Vector3(-80, 300, front + 70));
        // (round its foot, a band of yellow teeth)
        for (var k = 0; k < 6; k++)
        {
            float x0 = -w + 34 + k * (2 * w - 68) / 6, x1 = x0 + (2 * w - 68) / 6;
            art.Poly(15 * 16 + 4, 1, (x0, foot + 40), (x1, foot + 40), ((x0 + x1) / 2, foot + 150));
        }
        // its side: the same teeth along its foot, a big ticket, two stars
        var side = new PrizeFlat(m, (u, v, layer) => new Vector3(-w - 1 - layer * 1.5f, v, u), -X);
        for (var k = 0; k < 7; k++)
        {
            float z0 = -front + 20 + k * (2 * front - 70) / 7, z1 = z0 + (2 * front - 70) / 7;
            side.Poly(15 * 16 + 4, 1, (z0, foot + 40), (z1, foot + 40), ((z0 + z1) / 2, foot + 150));
        }
        PrizeTicket(side, 0, 720, 380, 190, 15 * 16 + 2, 1);
        side.Star(15 * 16 + 5, 0, 720, 70, 28, 5, 90, 2);
        side.Star(10 * 16 + 14, -130, 1180, 80, 32, 5, 90, 1);
        side.Star(4 * 16 + 15, 140, 1320, 60, 24, 5, 90, 1);
        // the lit header on its crown: a rounded lightbox, its face yellow, a ticket on it between two stars
        float hy = shoulder + w - 40;
        PrizeSlab(m, PrizeRoundRect(-250, hy, 250, hy + 230, 50, 2), -60, 60, 16, Chrome, new Finish(15 * 16 + 5, 0), Chrome, i => true);
        var sign = PrizeFlat.Facing(m, 61);
        PrizeTicket(sign, 0, hy + 115, 250, 130, 15 * 16 + 2, 1);
        sign.Star(4 * 16 + 14, -175, hy + 115, 48, 20, 5, 90, 1);
        sign.Star(4 * 16 + 14, 175, hy + 115, 48, 20, 5, 90, 1);
        PrizeFaceEast(m);
        return m.ToBody(header);
    }

    // ---- the drinks machine: built facing +z (x -450..450, its back on the wall at z 0, its front at 800), turned to face +x. Its cabinet
    // in blue, the glass front lit from behind -- four shelves of bottles and cans -- its controls down the right (the price lit, the
    // selection buttons, the coin slot, the note reader, the coin return), the dispense flap below, and its brand lit across the top: SUN,
    // Twinsun's own fizz, its two suns
    private static readonly Finish VendBlue = new(12 * 16 + 5, 0.8f), VendBack = new(12 * 16 + 15, 0f), VendPanel = new(3 * 16 + 2, 0.6f),
        ColaRed = new(4 * 16 + 8, 0.6f), LemonYellow = new(6 * 16 + 10, 0.45f), LimeGreen = new(8 * 16 + 9, 0.6f), BerryBlue = new(12 * 16 + 9, 0.6f),
        OrangeSoda = new(5 * 16 + 9, 0.5f), CapWhite = new(3 * 16 + 11, 0.4f);

    private static Body BuildDrinksMachine(byte[] header)
    {
        var m = new CarMesh("the arcade's drinks machine", new[] { -1 }) { Limit = PrizeLimit };
        const int seen = -1;
        const float half = 450, deep = 800, niche = 690, win0 = 520, win1 = 1500, colX = 170, tall = 1900;
        // the cabinet: its body (its front, the back of the window, lit pale), the kick panel, the column of controls, the strip left of the
        // window, the header -- each standing out to the front, the window a lit niche between them
        HotelKit.Face(m, VendPanel, Z, new Vector3(-half + 20, 0, deep - 20), new Vector3(half - 20, 0, deep - 20), new Vector3(half - 20, 50, deep - 20), new Vector3(-half + 20, 50, deep - 20));
        PrizeBevel(m, new Vector3(0, (50 + tall) / 2, niche / 2), new Vector3(2 * half, tall - 50, niche), 30, VendBlue, front: VendBack, sides: seen);
        PrizeBevel(m, new Vector3(0, (50 + win0) / 2, deep / 2), new Vector3(2 * half, win0 - 50, deep), 26, VendBlue, sides: seen);
        PrizeBevel(m, new Vector3((colX + half) / 2, (win0 + win1) / 2, deep / 2), new Vector3(half - colX, win1 - win0, deep), 26, VendBlue, sides: seen);
        PrizeBlock(m, new Vector3(-half + 20, (win0 + win1) / 2, deep / 2), new Vector3(40, win1 - win0, deep), VendBlue, sides: seen);
        PrizeBevel(m, new Vector3(0, (win1 + tall) / 2, deep / 2), new Vector3(2 * half, tall - win1, deep), 30, VendBlue, sides: seen);
        // the shelves and what stands on them, a product a shelf
        var products = new[]
        {
            (Can: false, Body: ColaRed, Cap: CapWhite), (Can: true, Body: LemonYellow, Cap: CapWhite), (Can: false, Body: LimeGreen, Cap: ColaRed), (Can: true, Body: BerryBlue, Cap: CapWhite),
        };
        for (var r = 0; r < 4; r++)
        {
            var y = win0 + 20 + r * 245f;
            PrizeBlock(m, new Vector3((-half + 40 + colX) / 2, y - 8, (niche + deep) / 2), new Vector3(colX + half - 40, 16, deep - niche), Chrome, sides: seen);
            var (can, body, cap) = products[r];
            for (var k = 0; k < 4; k++)
            {
                var at = new Vector3(-half + 40 + 75 + k * 145, y, (niche + deep) / 2);
                // (one of each row in the next row's colour: a machine's columns aren't all alike)
                var f = k == 2 ? products[(r + 1) % 4].Body : body;
                if (can) HotelKit.Lathe(m, at, Y, X, Z, new[] { (0f, 0f), (44f, 0f), (48f, 18f), (48f, 150f), (38f, 170f), (0f, 170f) }, 6, b => b >= 4 ? cap : f);
                else HotelKit.Lathe(m, at, Y, X, Z, new[] { (0f, 0f), (46f, 0f), (48f, 140f), (22f, 190f), (22f, 210f), (0f, 212f) }, 6, b => b >= 3 ? cap : f);
            }
        }
        // (the glass: its tinted edges, two glints)
        var glass = PrizeFlat.Facing(m, deep + 1);
        PrizeGlassEdge(glass, -half + 40, win0, colX, win1, 26);
        glass.Poly(GlassGlint, 2, (-330, win0 + 60), (-270, win0 + 60), (-30, win1 - 60), (-90, win1 - 60));
        glass.Poly(GlassGlint, 2, (-200, win0 + 60), (-170, win0 + 60), (70, win1 - 60), (40, win1 - 60));
        // the controls, on the column's face
        var col = PrizeFlat.Facing(m, deep + 1);
        float cx = (colX + half) / 2;
        col.Rect(PrizeInk, cx - 110, win1 - 160, cx + 110, win1 - 70, 1);
        col.Rect(8 * 16 + 13, cx - 90, win1 - 135, cx + 90, win1 - 95, 2);
        col.Rect(VendPanel.Colour, cx - 115, win1 - 560, cx + 115, win1 - 200, 1);
        for (var r = 0; r < 4; r++)
            for (var c = 0; c < 2; c++)
                col.Rect(r == 1 && c == 0 ? 15 * 16 + 4 : 3 * 16 + 14, cx - 95 + c * 110, win1 - 250 - r * 82, cx - 15 + c * 110, win1 - 200 - r * 82 - 20, 2);
        PrizeBevel(m, new Vector3(cx, win0 + 300, deep + 12), new Vector3(200, 200, 24), 10, Chrome, sides: seen);
        col.Rect(PrizeInk, cx - 60, win0 + 335, cx + 60, win0 + 375, 3 + 16);
        col.Rect(8 * 16 + 13, cx - 50, win0 + 345, cx + 50, win0 + 365, 4 + 16);
        col.Rect(PrizeInk, cx - 18, win0 + 230, cx + 18, win0 + 300, 3 + 16);
        col.Disc(4 * 16 + 12, cx + 60, win0 + 250, 22, 6, 3 + 16);
        // the dispense flap: a dark opening in the kick panel, the flap sloping in, a chrome frame round it
        {
            float x0 = -330, x1 = 80, y0 = 150, y1 = 390;
            Citadel.CitadelProps.ClubFrame(m, new Vector3((x0 + x1) / 2, (y0 + y1) / 2, deep), (x1 - x0) / 2, (y1 - y0) / 2, new[] { (0f, 16f), (20f, 0f) }, Chrome);
            var flap = PrizeFlat.Facing(m, deep + 1);
            flap.Rect(PrizeInk, x0, y0, x1, y1, 1);
            HotelKit.Face(m, ChromeDark, Vector3.Normalize(new Vector3(0, 0.5f, 1)), new Vector3(x0 + 10, y0 + 10, deep + 8), new Vector3(x1 - 10, y0 + 10, deep + 8),
                new Vector3(x1 - 10, y1 - 30, deep - 40), new Vector3(x0 + 10, y1 - 30, deep - 40));
        }
        // the brand across the top: its panel lit red, SUN in yellow, Twinsun's two suns
        {
            var top = PrizeFlat.Facing(m, deep + 1);
            top.Rect(4 * 16 + 10, -half + 40, win1 + 50, half - 40, tall - 50, 1);
            top.Write("SUN", 40, -100, win1 + 60, 15 * 16 + 2, 2, grow: 10);
            top.Write("SUN", 40, -100, win1 + 60, 15 * 16 + 5, 3);
            top.Disc(15 * 16 + 5, 320, win1 + 220, 70, 8, 2);
            top.Disc(15 * 16 + 2, 290, win1 + 145, 52, 8, 3);
        }
        // its side (the camera's): the two suns big, a bottle, a wave of fizz
        {
            var side = new PrizeFlat(m, (u, v, layer) => new Vector3(-half - 1 - layer * 1.5f, v, u), -X);
            side.Poly(15 * 16 + 4, 1, (60, 200), (deep - 60, 200), (deep - 60, 520), (60, 380));
            side.Disc(15 * 16 + 5, 280, 1450, 190, 10, 1);
            side.Disc(15 * 16 + 2, 520, 1220, 130, 10, 2);
            side.Rect(4 * 16 + 11, 120, 620, 300, 1040, 1);
            side.Poly(4 * 16 + 11, 1, (120, 1040), (300, 1040), (240, 1180), (180, 1180));
            side.Rect(3 * 16 + 14, 175, 1180, 245, 1260, 1);
            side.Rect(3 * 16 + 14, 120, 780, 300, 880, 2);
        }
        PrizeFaceEast(m);
        return m.ToBody(header);
    }

    // ---- the token changer: built facing +z (x -200..200, its back on the wall at z 0), turned to face +x. A slim chrome body, its top
    // rounded, on a bevelled blue pedestal: its lit header (three gold tokens on blue), a big gold token in relief, the bill acceptor (its
    // slot lit green, a note going in), its button, the token cup with tokens in it
    private static readonly Finish TokenChrome = new(3 * 16 + 6, 0.6f), TokenBlue = new(12 * 16 + 4, 0.8f), TokenGold = new(6 * 16 + 6, 0.7f),
        TokenNote = new(8 * 16 + 10, 0.5f);

    private static Body BuildTokenChanger(byte[] header)
    {
        var m = new CarMesh("the arcade's token changer", new[] { -1 }) { Limit = PrizeLimit };
        const int seen = -1;
        const float half = 200, deep = 330, foot = 560, tall = 1500;
        // the pedestal: a foot plate, the post, a collar under the body
        PrizeBevel(m, new Vector3(0, 25, 190), new Vector3(380, 50, 380), 16, TokenChrome, sides: seen);
        PrizeBevel(m, new Vector3(0, (50 + foot - 40) / 2, 140), new Vector3(240, foot - 90, 280), 30, TokenBlue, sides: seen);
        PrizeBevel(m, new Vector3(0, foot - 20, 170), new Vector3(330, 40, 340), 14, TokenChrome, sides: seen);
        // the body: a slab, its top corners round, its front edge bevelled
        var outline = new List<Vector2> { new(-half + 40, foot), new(half - 40, foot), new(half, foot + 40) };
        outline.AddRange(PrizeArc(half - 150, tall - 150, 150, 0, 90, 4));
        outline.AddRange(PrizeArc(-half + 150, tall - 150, 150, 90, 180, 4));
        outline.Add(new(-half, foot + 40));
        PrizeSlab(m, outline.ToArray(), 0, deep, 30, TokenChrome, TokenChrome, null, i => i >= 3 && i <= 12);
        var art = PrizeFlat.Facing(m, deep + 1);
        // (its header, lit: a blue panel, three gold tokens on it)
        art.Rect(10 * 16 + 13, -half + 50, tall - 230, half - 50, tall - 70, 1);
        foreach (var (x, y) in new[] { (-75f, tall - 160), (0f, tall - 140), (75f, tall - 160) })
        {
            art.Disc(15 * 16 + 4, x, y, 48, 8, 2);
            art.Disc(15 * 16 + 3, x, y, 30, 8, 3);
        }
        // (the big token: a gold coin in relief, its rim raised, a star struck on it)
        var coin = new Vector3(0, tall - 420, deep);
        HotelKit.Lathe(m, coin, Z, X, Y, new[] { (112f, 0f), (112f, 22f), (98f, 34f), (84f, 26f), (0f, 26f) }, 12, k => TokenGold);
        art.Star(15 * 16 + 5, 0, tall - 420, 62, 26, 5, 90, 1 + 18);
        // (the bill acceptor: its bezel, its slot lit green, a note half in; its button)
        PrizeBevel(m, new Vector3(0, 900, deep + 25), new Vector3(240, 150, 50), 14, ChromeDark, sides: seen);
        var acc = PrizeFlat.Facing(m, deep + 51);
        acc.Rect(PrizeInk, -90, 905, 90, 945, 1);
        acc.Rect(8 * 16 + 13, -80, 915, 80, 935, 2);
        HotelKit.Face(m, TokenNote, Vector3.Normalize(new Vector3(0, 1, 0.3f)), new Vector3(-70, 930, deep + 52), new Vector3(70, 930, deep + 52), new Vector3(70, 950, deep + 150), new Vector3(-70, 950, deep + 150));
        art.Disc(10 * 16 + 14, 0, 790, 44, 8, 1);
        art.Disc(10 * 16 + 11, 0, 790, 30, 8, 2);
        // (the token cup: its dark mouth under a chrome hood, its tray, tokens in it)
        art.Rect(PrizeInk, -120, 630, 120, 730, 1);
        HotelKit.Face(m, Chrome, Vector3.Normalize(new Vector3(0, 1, 1.2f)), new Vector3(-140, 740, deep), new Vector3(140, 740, deep), new Vector3(140, 720, deep + 60), new Vector3(-140, 720, deep + 60));
        PrizeBevel(m, new Vector3(0, 620, deep + 50), new Vector3(280, 50, 100), 14, Chrome, sides: seen);
        foreach (var (x, z) in new[] { (-50f, deep + 50), (40f, deep + 70), (0f, deep + 30) })
            PrizeBlob(m, new Vector3(x, 652, z), new Vector3(34, 8, 34), TokenGold, 8, 2);
        // (its side: a blue stripe up it, tokens)
        var side = new PrizeFlat(m, (u, v, layer) => new Vector3(-half - 1 - layer * 1.5f, v, u), -X);
        side.Rect(12 * 16 + 9, 60, foot + 60, 140, tall - 200, 1);
        side.Disc(15 * 16 + 4, 230, tall - 350, 70, 8, 1);
        side.Disc(15 * 16 + 3, 230, tall - 350, 44, 8, 2);
        side.Disc(15 * 16 + 4, 230, foot + 260, 50, 8, 1);
        PrizeFaceEast(m);
        return m.ToBody(header);
    }

    // ---- the popcorn cart, facing +z: its red cart on two spoked wheels and two chrome legs, a picture of a popcorn bucket on its front;
    // the glass kettle box on it -- gold posts, its glass told by its edges, full of popcorn, the steel kettle hanging in it tipping more out
    // -- its lit header, and the striped canopy over it on four gold poles
    private static readonly Finish CartRed = new(4 * 16 + 5, 0.9f), CartGold = new(6 * 16 + 8, 0.6f), WheelRed = new(4 * 16 + 4, 0.9f), Spoke = new(3 * 16 + 11, 0.4f),
        Popcorn = new(2 * 16 + 12, 0.35f), PopcornYellow = new(6 * 16 + 12, 0.35f), Kettle = new(3 * 16 + 7, 0.6f), CanopyRed = new(4 * 16 + 7, 0.75f),
        CanopyWhite = new(3 * 16 + 11, 0.4f);

    private static Body BuildPopcornCart(byte[] header)
    {
        var m = new CarMesh("the arcade's popcorn cart", new[] { -1 }) { Limit = PrizeLimit };
        const float cw = 290, cd = 250, c0 = 330, c1 = 880, bx = 300, bz = 270, b0 = 900, b1 = 1460, pole = 1730, apex = 1890, rx = 360, rz = 330;
        // the cart: its body, its gold trim top, a gold-framed panel on its front with the bucket on it
        PrizeBevel(m, new Vector3(0, (c0 + c1) / 2, 0), new Vector3(2 * cw, c1 - c0, 2 * cd), 26, CartRed, CartGold);
        Citadel.CitadelProps.ClubFrame(m, new Vector3(0, (c0 + c1) / 2 - 10, cd), cw - 60, (c1 - c0) / 2 - 70, new[] { (0f, 4f), (10f, 14f), (22f, 0f) }, CartGold);
        var face = PrizeFlat.Facing(m, cd + 6);
        {
            float y0 = c0 + 90, y1 = c1 - 170;
            face.Poly(PrizeWhite, 1, (-110, y0), (110, y0), (150, y1), (-150, y1));
            foreach (var k in new[] { -1, 1 })
                face.Poly(4 * 16 + 10, 2, (k * 30 - 22, y0), (k * 30 + 22, y0), (k * 42 + 28, y1), (k * 42 - 28, y1));
            face.Poly(4 * 16 + 10, 2, (-110, y0), (-80, y0), (-110, y1), (-150, y1));
            face.Poly(4 * 16 + 10, 2, (80, y0), (110, y0), (150, y1), (110, y1));
            foreach (var (x, y, r) in new[] { (-105f, y1 + 30, 55f), (-30f, y1 + 60, 62f), (50f, y1 + 45, 58f), (115f, y1 + 25, 48f), (10f, y1 + 15, 50f) })
                face.Disc(x < 0 == y > y1 + 30 ? 2 * 16 + 14 : 6 * 16 + 13, x, y, r, 8, 3);
        }
        // its legs at the front, its wheels at the back either side (the far wheel its rim alone: its spokes never show)
        foreach (var s in new[] { -1f, 1f })
            HotelKit.Rod(m, new Vector3(s * (cw - 50), c0 + 10, cd - 60), new Vector3(s * (cw - 40), 0, cd - 30), 22, Chrome, 6);
        foreach (var s in new[] { -1f, 1f })
        {
            var hub = new Vector3(s * (cw + 40), 245, -cd + 90);
            HotelKit.Lathe(m, hub, s * X, Y, Z, new[] { (240f, -16f), (240f, 16f), (214f, 16f), (214f, -16f), (240f, -16f) }, 12, _ => WheelRed);
            if (s < 0) continue;
            PrizeBlob(m, hub, new Vector3(38, 62, 62), CartGold, 8, 3);
            for (var k = 0; k < 8; k++)
            {
                var a = k * MathF.Tau / 8;
                var d = new Vector3(0, MathF.Cos(a), MathF.Sin(a));
                var t = new Vector3(0, -MathF.Sin(a), MathF.Cos(a)) * 14;
                HotelKit.Face(m, Spoke, X, hub + d * 50 - t + X * 6, hub + d * 216 - t + X * 6, hub + d * 216 + t + X * 6, hub + d * 50 + t + X * 6);
            }
        }
        // the kettle box: its tray, its posts, its header lit yellow with kernels on it, its glass
        PrizeBevel(m, new Vector3(0, b0 - 10, 0), new Vector3(2 * bx, 40, 2 * bz), 12, CartGold);
        foreach (var (x, z) in new[] { (-bx, bz), (bx, bz), (bx, -bz), (-bx, -bz) })
            PrizeBlock(m, new Vector3(x - MathF.Sign(x) * 16, (b0 + b1) / 2, z - MathF.Sign(z) * 16), new Vector3(32, b1 - b0, 32), CartGold, sides: 1);
        PrizeBevel(m, new Vector3(0, b1 + 40, 0), new Vector3(2 * bx + 30, 90, 2 * bz + 30), 18, CartRed, CartGold);
        var head = PrizeFlat.Facing(m, bz + 16);
        head.Rect(15 * 16 + 5, -bx + 40, b1 + 12, bx - 40, b1 + 70, 1);
        for (var k = 0; k < 5; k++) head.Disc(k % 2 == 0 ? 4 * 16 + 10 : 2 * 16 + 14, -bx + 90 + k * (2 * bx - 180) / 4, b1 + 41, 22, 6, 2);
        var glass = PrizeFlat.Facing(m, bz + 1);
        PrizeGlassEdge(glass, -bx + 32, b0 + 10, bx - 32, b1 - 4, 24);
        glass.Poly(GlassGlint, 2, (-bx + 80, b0 + 60), (-bx + 130, b0 + 60), (-bx + 300, b1 - 60), (-bx + 250, b1 - 60));
        var sideGlass = new PrizeFlat(m, (u, v, layer) => new Vector3(bx + 1 + layer * 1.5f, v, -u), X);
        PrizeGlassEdge(sideGlass, -bz + 32, b0 + 10, bz - 32, b1 - 4, 24);
        // the popcorn: a heap filling the box's floor, lumps over it; the kettle hanging from the top, tipped, spilling
        HotelKit.Cushion(m, new Vector3(0, b0 + 40, 0), new Vector3(bx - 30, 150, bz - 30), 3, Popcorn, 10, 4);
        var lumps = new[] { (-200f, 150f, 120f), (-80f, 175f, 160f), (60f, 168f, 140f), (190f, 150f, 120f), (-160f, 160f, -40f), (130f, 165f, 0f), (0f, 190f, 40f),
            (-230f, 120f, 210f), (220f, 125f, 200f), (-40f, 140f, 220f), (90f, 140f, 220f), (30f, 300f, 60f), (-20f, 260f, 110f) };
        for (var k = 0; k < lumps.Length; k++)
        {
            var (x, y, z) = lumps[k];
            var from = m.Count;
            HotelKit.Orb(m, new Vector3(x, b0 + y, z), 44, k % 3 == 0 ? PopcornYellow : Popcorn, 5, 3);
            var seed = k;
            m.MoveFrom(from, v =>
            {
                var hsh = (uint)((int)v.X * 73856093) ^ (uint)((int)v.Y * 19349663) ^ (uint)((int)v.Z * 83492791) ^ (uint)(seed * 2654435761u);
                hsh = (hsh ^ (hsh >> 13)) * 1274126177u;
                float J(int sh) => (((hsh >> sh) & 255) / 255f - 0.5f) * 22;
                return v + new Vector3(J(0), J(8), J(16));
            });
        }
        HotelKit.Rod(m, new Vector3(0, b1, 0), new Vector3(30, b1 - 120, 20), 10, Chrome, 4);
        var tip = Quaternion.CreateFromAxisAngle(Z, -0.5f);
        var kettle = new Vector3(40, b1 - 230, 20);
        HotelKit.Lathe(m, kettle, Vector3.Transform(Y, tip), Vector3.Transform(X, tip), Z, new[] { (0f, 0f), (80f, 0f), (95f, 30f), (95f, 100f), (105f, 112f), (0f, 112f) }, 8, k => k == 4 ? Kettle : Kettle);
        // the canopy: four gold poles, its roof in red and white stripes, the scalloped valance round it, a gold finial
        foreach (var (x, z) in new[] { (-bx + 16, bz - 16), (bx - 16, bz - 16), (bx - 16, -bz + 16), (-bx + 16, -bz + 16) })
            HotelKit.Rod(m, new Vector3(x, b1 + 80, z), new Vector3(x, pole, z), 14, CartGold, 4);
        var corners = new[] { new Vector3(-rx, pole, rz), new Vector3(rx, pole, rz), new Vector3(rx, pole, -rz), new Vector3(-rx, pole, -rz) };
        var top = new Vector3(0, apex, 0);
        for (var e = 0; e < 4; e++)
        {
            Vector3 a = corners[e], b = corners[(e + 1) % 4];
            var nrm = Vector3.Normalize(Vector3.Cross(b - a, top - a));
            if (Vector3.Dot(nrm, (a + b) / 2) < 0) nrm = -nrm;
            const int stripes = 4;
            m.Light = CanopyRed.Light;
            var apexH = m.P(0, top);
            var edge = Enumerable.Range(0, stripes + 1).Select(k => m.P(0, Vector3.Lerp(a, b, (float)k / stripes))).ToArray();
            for (var k = 0; k < stripes; k++)
                m.In(new[] { edge[k], edge[k + 1], apexH }, k % 2 == 0 ? CanopyRed.Colour : CanopyWhite.Colour, (a + b + top) / 3 + nrm * 1000);
            // (the valance: a scallop under each stripe, in its colour)
            var flat = Vector3.Normalize(new Vector3(nrm.X, 0, nrm.Z));
            for (var k = 0; k < stripes; k++)
            {
                Vector3 p0 = Vector3.Lerp(a, b, (float)k / stripes), p1 = Vector3.Lerp(a, b, (float)(k + 1) / stripes), mid = (p0 + p1) / 2;
                var f = k % 2 == 0 ? CanopyRed : CanopyWhite;
                HotelKit.Face(m, f, flat, p0, p1, p1 - Y * 60, p0 - Y * 60);
                HotelKit.Face(m, f, flat, p0 - Y * 60, p1 - Y * 60, mid - Y * 115);
            }
        }
        HotelKit.Orb(m, top + Y * 40, 40, CartGold, 6, 3);
        return m.ToBody(header);
    }

    // ---- a bistro table, tall: its cast domed foot, its chrome column and collar, its round top -- red laminate, a black ring, its chrome
    // band round the edge -- a soda cup with its straw and a striped box of popcorn on it
    private static readonly Finish TableIron = new(3 * 16 + 1, 0.55f), TableTop = new(4 * 16 + 6, 0.6f), TableRing = new(3 * 16 + 0, 0.45f),
        CupRed = new(4 * 16 + 8, 0.6f), CupWhite = new(3 * 16 + 11, 0.4f), StrawYellow = new(6 * 16 + 9, 0.5f);

    private static Body BuildBistroTable(byte[] header)
    {
        var m = new CarMesh("the arcade's bistro table", new[] { -1 }) { Limit = PrizeLimit };
        const float top = 1000;
        var profile = new (float R, float Y)[]
        {
            (0, 0), (300, 0), (300, 18), (262, 40), (150, 66), (70, 84), (52, 96), (44, 110), (44, 860), (70, 880), (84, 905), (84, 925), (200, 940), (330, 950),
            (350, 962), (350, 988), (338, top), (300, top), (262, top), (236, top), (0, top),
        };
        Finish Band(int k) => k switch { < 7 => TableIron, < 14 => Chrome, < 16 => Chrome, 16 => Chrome, 17 => TableRing, 18 => TableTop, _ => TableTop };
        HotelKit.Lathe(m, Vector3.Zero, Y, X, Z, profile, 16, Band);
        // (the top's pink ring, inlaid)
        var inlay = new PrizeFlat(m, (u, v, layer) => new Vector3(u, top + 1 + layer, v), Y);
        for (var k = 0; k < 16; k++)
        {
            float a0 = MathF.Tau * k / 16, a1 = MathF.Tau * (k + 1) / 16;
            inlay.Poly(4 * 16 + 14, 1, (200 * MathF.Cos(a0), 200 * MathF.Sin(a0)), (240 * MathF.Cos(a0), 240 * MathF.Sin(a0)), (240 * MathF.Cos(a1), 240 * MathF.Sin(a1)), (200 * MathF.Cos(a1), 200 * MathF.Sin(a1)));
        }
        // the soda cup, its lid, its straw
        var cup = new Vector3(-110, top, 60);
        HotelKit.Lathe(m, cup, Y, X, Z, new[] { (0f, 0f), (46f, 0f), (54f, 70f), (60f, 150f), (66f, 158f), (66f, 170f), (0f, 174f) }, 8, k => k == 2 ? CupWhite : k >= 4 ? CupWhite : CupRed);
        HotelKit.Rod(m, cup + new Vector3(0, 150, 0), cup + new Vector3(30, 290, -20), 13, StrawYellow, 5);
        // the popcorn box: tapering out, red and white stripes, its popcorn heaped over the top
        PrizeBucket(m, new Vector3(120, top, -40), 64, 90, 170, 8, CupRed, CupWhite);
        foreach (var (x, y, z) in new[] { (95f, 205f, -60f), (150f, 210f, -30f), (110f, 230f, 0f), (135f, 190f, -95f), (120f, 250f, -40f) })
            HotelKit.Orb(m, new Vector3(x, top + y, z), 38, Popcorn, 5, 3);
        return m.ToBody(header);
    }

    // A tapering bucket at `at`, r0 at its foot to r1 at its rim, `h` tall, its n sides in two finishes by turns -- stripes (its sides' points
    // shared round it, lit as the round thing it is)
    private static void PrizeBucket(CarMesh m, Vector3 at, float r0, float r1, float h, int n, Finish a, Finish b)
    {
        m.Light = a.Light;
        var foot = Enumerable.Range(0, n).Select(k => m.P(0, at + new Vector3(r0 * MathF.Cos(MathF.Tau * k / n), 0, r0 * MathF.Sin(MathF.Tau * k / n)))).ToArray();
        var rim = Enumerable.Range(0, n).Select(k => m.P(0, at + new Vector3(r1 * MathF.Cos(MathF.Tau * k / n), h, r1 * MathF.Sin(MathF.Tau * k / n)))).ToArray();
        for (var k = 0; k < n; k++)
        {
            var mid = MathF.Tau * (k + 0.5f) / n;
            var outward = new Vector3(MathF.Cos(mid), (r0 - r1) / h, MathF.Sin(mid));
            m.In(new[] { foot[k], foot[(k + 1) % n], rim[(k + 1) % n], rim[k] }, (k % 2 == 0 ? a : b).Colour, at + new Vector3(0, h / 2, 0) + outward * 1000);
        }
    }

    // ---- the tall chair: a domed chrome foot, its column, the foot ring on three spokes, the round seat in red vinyl, a curved padded back
    // on two chrome struts
    private static readonly Finish StoolVinyl = new(4 * 16 + 6, 0.75f), StoolChrome = new(3 * 16 + 6, 0.7f);

    private static Body BuildBarChair(byte[] header)
    {
        var m = new CarMesh("the arcade's tall chair", new[] { -1 }) { Limit = PrizeLimit };
        HotelKit.Turned(m, Vector3.Zero, new[] { (0f, 0f), (210f, 0f), (210f, 14f), (176f, 34f), (80f, 58f), (40f, 70f), (34f, 80f), (34f, 690f), (70f, 706f), (150f, 718f), (160f, 730f), (0f, 732f) }, 12, StoolChrome);
        // (the foot ring: a round tube round the column, on its spokes)
        HotelKit.Lathe(m, new Vector3(0, 330, 0), Y, X, Z, new[] { (196f, -16f), (212f, 0f), (196f, 16f), (180f, 0f), (196f, -16f) }, 14, _ => StoolChrome);
        for (var k = 0; k < 3; k++)
        {
            var a = MathF.Tau * (k + 0.25f) / 3;
            HotelKit.Rod(m, new Vector3(30 * MathF.Cos(a), 330, 30 * MathF.Sin(a)), new Vector3(184 * MathF.Cos(a), 330, 184 * MathF.Sin(a)), 12, StoolChrome, 4);
        }
        // (the seat: a deep round cushion, piped)
        HotelKit.Cushion(m, new Vector3(0, 790, 0), new Vector3(222, 62, 222), 3, StoolVinyl, 14, 5);
        // (the back: two struts up from under the seat's back, the pad curved round the sitter)
        foreach (var s in new[] { -1f, 1f })
            HotelKit.Rod(m, new Vector3(s * 110, 730, -150), new Vector3(s * 130, 1000, -215), 16, StoolChrome, 5);
        var from = m.Count;
        HotelKit.Cushion(m, new Vector3(0, 990, -225), new Vector3(215, 105, 42), 3, StoolVinyl, 12, 5);
        m.MoveFrom(from, v => v + new Vector3(0, 0, 0.0016f * v.X * v.X));
        return m.ToBody(header);
    }

    // ---- the ARCADE neon over the lift, its back on the north wall (z 0), its foot 2100 over the floor: a black board in a bevelled chrome
    // frame, ARCADE in thick round pink tubes over their violet glow, a cyan swoosh under the word, cyan and yellow sparkles round it
    private const float NeonFoot = 2100, NeonTop = 3000, NeonHalf = 1200;
    private static readonly int[] NeonPink = { 4 * 16 + 13, 4 * 16 + 15, 4 * 16 + 15, 4 * 16 + 13 }, NeonCyan = { 10 * 16 + 13, 10 * 16 + 15, 10 * 16 + 15, 10 * 16 + 13 },
        NeonYellow = { 15 * 16 + 4, 15 * 16 + 5, 15 * 16 + 5, 15 * 16 + 4 };
    private const int NeonGlowPink = 1, NeonGlowCyan = 10 * 16 + 10, NeonGlowYellow = 15 * 16 + 2;

    private static Body BuildArcadeNeon(byte[] header)
    {
        var m = new CarMesh("the arcade's ARCADE neon", new[] { -1 }) { Limit = PrizeLimit };
        const float face = 50, edge = 60;
        float mid = (NeonFoot + NeonTop) / 2, hw = NeonHalf - edge, hh = (NeonTop - NeonFoot) / 2 - edge;
        // the board, black, and its frame: a chrome moulding round it, bevelled down to the wall
        HotelKit.Face(m, new Finish(3 * 16 + 0, 0.3f), Z, new Vector3(-hw, mid - hh, face), new Vector3(hw, mid - hh, face), new Vector3(hw, mid + hh, face), new Vector3(-hw, mid + hh, face));
        Citadel.CitadelProps.ClubFrame(m, new Vector3(0, mid, 0), hw, hh, new[] { (0f, face + 4), (14f, face + 26), (32f, face + 32), (48f, face + 20), (edge, 0f) }, Chrome);
        // the word: each letter its tubes, a letter cell 270 x 480
        const float W = 270, H = 480, gap = 62;
        float x0 = -(6 * W + 5 * gap) / 2, y0 = mid - H / 2 + 50;
        var letters = "ARCADE";
        for (var k = 0; k < letters.Length; k++)
            foreach (var (path, closed) in NeonLetter(letters[k], W, H))
                PrizeTube(m, path.Select(p => p + new Vector2(x0 + k * (W + gap), y0)).ToArray(), face + 2, 26, NeonPink, NeonGlowPink, 120, closed);
        // the swoosh under it, cyan, its tail up at the right
        var swoosh = PrizeArc(0, y0 + 1400, 1460, 247, 293, 10).ToArray();
        PrizeTube(m, swoosh, face + 2, 20, NeonCyan, NeonGlowCyan, 90);
        // the sparkles: four rays each, two crossing tubes
        foreach (var (x, y, r, cyan) in new[] { (-1060f, mid + 250, 95f, true), (1060f, mid - 220, 95f, true), (-1050f, mid - 250, 55f, false), (1040f, mid + 260, 60f, false) })
        {
            var cols = cyan ? NeonCyan : NeonYellow;
            var glow = cyan ? NeonGlowCyan : NeonGlowYellow;
            PrizeTube(m, new[] { new Vector2(x - r, y), new Vector2(x - r * 0.2f, y + r * 0.08f), new Vector2(x, y + r * 0.2f), new Vector2(x + r * 0.2f, y + r * 0.08f), new Vector2(x + r, y) }, face + 2, 16, cols, glow, 60);
            PrizeTube(m, new[] { new Vector2(x, y + r), new Vector2(x, y - r) }, face + 2 + 8, 16, cols, glow, 0);
        }
        return m.ToBody(header);
    }

    // A neon letter's tubes, in a cell w x h from its foot's left: each a path, and whether it closes on itself. Round where a sign maker
    // bends the glass
    private static IEnumerable<(Vector2[] Path, bool Closed)> NeonLetter(char c, float w, float h)
    {
        Vector2 P(float x, float y) => new(x, y);
        IEnumerable<Vector2> Arc(float cx, float cy, float r, float a0, float a1, int steps) => PrizeArc(cx, cy, r, a0, a1, steps);
        float r = w / 2;
        switch (c)
        {
            case 'A':
                yield return (new[] { P(0, 0) }.Concat(Arc(r, h - r, r, 180, 0, 8)).Append(P(w, 0)).ToArray(), false);
                yield return (new[] { P(0, h * 0.42f), P(w, h * 0.42f) }, false);
                break;
            case 'R':
            {
                var b = h * 0.26f;
                yield return (new[] { P(0, 0), P(0, h) }.Concat(Arc(w - b, h - b, b, 90, -90, 6)).Append(P(0, h - 2 * b)).ToArray(), false);
                yield return (new[] { P(w * 0.45f, h - 2 * b), P(w, 0) }, false);
                break;
            }
            case 'C':
                yield return (Arc(r, h - r, r, 25, 180, 6).Concat(Arc(r, r, r, 180, 335, 6)).ToArray(), false);
                break;
            case 'D':
            {
                var b = w * 0.5f;
                yield return (new[] { P(0, 0), P(0, h) }.Concat(Arc(w - b, h - b, b, 90, 0, 4)).Concat(Arc(w - b, b, b, 0, -90, 4)).ToArray(), true);
                break;
            }
            case 'E':
            {
                var b = 50f;
                yield return (new[] { P(w, h) }.Concat(Arc(b, h - b, b, 90, 180, 3)).Concat(Arc(b, b, b, 180, 270, 3)).Append(P(w, 0)).ToArray(), false);
                yield return (new[] { P(0, h / 2), P(w * 0.8f, h / 2) }, false);
                break;
            }
        }
    }

    // ---- what is on the shelves (x from inA to inB, a divider at the middle): few and chunky, bright, each a shape that reads at the game's
    // scale, each tier's prizes about as tall as the tier. A tier's back row stands against the back, its front row at the lip
    private static void WallPrizes(CarMesh m, bool north, float inA, float inB)
    {
        // (a place along the tier, 0 its left end, 1 its right: the north half's mirrored, so the two halves vary)
        float At(float f) => north ? inA + (inB - inA) * f : inB - (inB - inA) * f;
        const int seen = -1;
        // tier 1: one bay a big boxed toy and a race car, the other a big plush and two balls
        {
            float y = WallTier[0], d = WallDepth(y);
            PrizeCarton(m, new Vector3(At(0.15f), y, 125), new Vector3(330, 320, 190), north ? CartonRed : CartonBlue, PrizeInk, 6 * 16 + 13, seen, north ? CartonStar : CartonGrobo);
            PrizeToyCar(m, new Vector3(At(0.3f), y, d - 85), 380, north ? CarYellow : CarGreen, seen);
            if (north) PrizeGrobo(m, new Vector3(At(0.69f), y, d - 175), 335, PlushGrobo, PlushGroboPink);
            else PrizeBunny(m, new Vector3(At(0.69f), y, d - 165), 300, PlushBunnyPink);
            PrizeBall(m, new Vector3(At(0.88f), y, d - 120), 70, north ? BallRed : BallYellow, 7);
            PrizeBall(m, new Vector3(At(0.88f) + (north ? -1 : 1) * 40, y, d - 30), 50, north ? BallBlue : BallViolet);
        }
        // tier 2: little plush, a box
        {
            float y = WallTier[1], d = WallDepth(y);
            var row = north
                ? new (int Kind, Finish Fur, Finish? Extra, float H)[] { (1, PlushBunny, PlushPinkEar, 235), (2, PlushDino, PlushDinoWing, 255), (0, PlushGroboGrey, PlushGroboPink, 255) }
                : new (int Kind, Finish Fur, Finish? Extra, float H)[] { (2, PlushDinoBlue, PlushDinoWing, 255), (1, PlushBunnyLemon, PlushPinkEar, 235), (0, PlushLilac, PlushGroboPink, 255) };
            var at = new[] { 0.13f, 0.36f, 0.66f };
            for (var k = 0; k < row.Length; k++)
                PrizeLittle(m, new Vector3(At(at[k]), y, d - 125 + (k % 2) * 15), row[k].H, row[k].Kind, row[k].Fur, row[k].Extra);
            PrizeCarton(m, new Vector3(At(0.86f), y, 110), new Vector3(270, 250, 170), north ? CartonGreen : CartonOrange, PrizeInk, 4 * 16 + 14, seen, north ? CartonBall : CartonStar);
        }
        // tier 3: a bin of balls; two magic balls on their gold rings
        {
            float y = WallTier[2], d = WallDepth(y);
            float bx = At(0.25f);
            PrizeBevel(m, new Vector3(bx, y + 60, d - 115), new Vector3(450, 120, 210), 20, BinWood, sides: seen);
            var balls = new[] { BallRed, BallBlue, BallYellow, BallGreen, BallOrange, BallViolet };
            for (var k = 0; k < 4; k++)
                PrizeBall(m, new Vector3(bx + (k - 1.5f) * 102, y + 70 + (k % 2) * 22, d - 115 + (k % 2 == 0 ? 22 : -32)), 62, balls[(k + (north ? 0 : 3)) % balls.Length], 6);
            for (var k = 0; k < 2; k++)
            {
                var mx = At(0.64f + k * 0.22f);
                HotelKit.Turned(m, new Vector3(mx, y, d - 110), new[] { (62f, 0f), (44f, 26f), (0f, 26f) }, 6, StandGold);
                PrizeBall(m, new Vector3(mx, y + 20, d - 110), 92, MagicBall, 7);
            }
        }
        // tier 4: clover-leaf keyrings hanging from a gold peg rail; a little Twinsen and Zoe
        {
            float y = WallTier[3], d = WallDepth(y);
            float kx = At(0.25f), kz = d - 120, ky = y + 200;
            HotelKit.Rod(m, new Vector3(kx - 220, ky, kz - 20), new Vector3(kx + 220, ky, kz - 20), 15, StandGold, 4);
            PrizeKeyring(m, new Vector3(kx - 110, ky, kz), 185, north ? CloverGreen : CloverGold);
            PrizeKeyring(m, new Vector3(kx + 110, ky, kz), 185, north ? CloverGold : CloverGreen);
            PrizeLittleDoll(m, new Vector3(At(0.64f), y, d - 95), 205, !north);
            PrizeLittleDoll(m, new Vector3(At(0.86f), y, d - 115), 205, north);
        }
        // on top: north, the PRIZES sign and a big ball; south, the giant Grobo and a big box
        {
            float y = WallTier[4], d = WallDepth(y);
            if (north)
            {
                WallSign(m, (inA + inB) / 2 - 60, y);
                PrizeBall(m, new Vector3(At(0.95f), y, d - 110), 100, BallRed, 7);
            }
            else
            {
                PrizeGrobo(m, new Vector3(At(0.38f), y, d / 2 + 10), 730, PlushGrobo, PlushGroboPink);
                PrizeCarton(m, new Vector3(At(0.84f), y, 125), new Vector3(320, 380, 180), CartonBlue, PrizeInk, 15 * 16 + 5, seen, CartonStar);
            }
        }
    }

    // The PRIZES sign standing on top of the shelving at its back: a red board, its edge bevelled gold, the word in lit yellow over its orange
    // glow (40 units a font pixel: it reads at the game's scale), lamps round it
    private static void WallSign(CarMesh m, float cx, float foot)
    {
        const float px = 40, w = 35 * px + 180, h = 7 * px + 150, z0 = 20, z1 = 90;
        PrizeSlab(m, PrizeRoundRect(cx - w / 2, foot, cx + w / 2, foot + h, 60, 1), z0, z1, 22, WallRed, WallRed, WallGold, i => true);
        var art = PrizeFlat.Facing(m, z1 + 1);
        art.Rect(4 * 16 + 1, cx - w / 2 + 50, foot + 62, cx + w / 2 - 50, foot + h - 62, 1);
        art.Write("PRIZES", px, cx, foot + 75, 15 * 16 + 5, 2);
        for (var k = 0; k < 4; k++)
            foreach (var yy in new[] { foot + 32, foot + h - 32 })
                art.Disc(k % 2 == 0 ? 15 * 16 + 8 : 15 * 16 + 4, cx - w / 2 + 140 + (w - 280) * k / 3, yy, 22, 6, 1);
    }

    private static readonly Finish CartonRed = new(4 * 16 + 9, 0.6f), CartonBlue = new(12 * 16 + 7, 0.7f), CartonGreen = new(8 * 16 + 8, 0.7f),
        CartonViolet = new(13 * 16 + 7, 0.7f), CartonOrange = new(5 * 16 + 9, 0.5f), CarYellow = new(6 * 16 + 9, 0.6f), CarGreen = new(8 * 16 + 9, 0.6f),
        BallRed = new(4 * 16 + 8, 0.7f), BallBlue = new(12 * 16 + 9, 0.6f), BallYellow = new(6 * 16 + 10, 0.5f), BallGreen = new(8 * 16 + 9, 0.55f),
        BallOrange = new(5 * 16 + 9, 0.5f), BallViolet = new(1, 0.6f), MagicBall = new(6 * 16 + 11, 0.4f), StandGold = new(6 * 16 + 5, 0.8f),
        BinWood = new(16 + 7, 0.8f), PlushGroboGrey = new(3 * 16 + 8, 0.5f), PlushGroboPink = new(4 * 16 + 12, 0.3f),
        PlushPinkEar = new(4 * 16 + 13, 0.25f), CloverGreen = new(8 * 16 + 9, 0.6f), CloverGold = new(6 * 16 + 9, 0.6f);

    // what a carton's window shows, one bold shape: a star, a Grobo's head, a ball, a heart
    private static void CartonStar(PrizeFlat a, float x0, float y0, float x1, float y1) =>
        a.Star(15 * 16 + 5, (x0 + x1) / 2, (y0 + y1) / 2, MathF.Min(x1 - x0, y1 - y0) * 0.46f, MathF.Min(x1 - x0, y1 - y0) * 0.2f, 5, 90, 2);
    private static void CartonGrobo(PrizeFlat a, float x0, float y0, float x1, float y1)
    {
        float w = x1 - x0, h = y1 - y0, cx = (x0 + x1) / 2, cy = y0 + h * 0.5f;
        a.Disc(11 * 16 + 11, cx - w * 0.26f, cy + h * 0.08f, h * 0.24f, 6, 2);
        a.Disc(11 * 16 + 11, cx + w * 0.26f, cy + h * 0.08f, h * 0.24f, 6, 2);
        a.Disc(11 * 16 + 13, cx, cy, h * 0.3f, 8, 3);
    }
    private static void CartonBall(PrizeFlat a, float x0, float y0, float x1, float y1)
    {
        float w = x1 - x0, h = y1 - y0;
        a.Disc(15 * 16 + 4, (x0 + x1) / 2, y0 + h * 0.5f, MathF.Min(w, h) * 0.4f, 8, 2);
    }
    private static void CartonHeart(PrizeFlat a, float x0, float y0, float x1, float y1)
    {
        float h = y1 - y0, cx = (x0 + x1) / 2, r = h * 0.22f, cy = y0 + h * 0.58f;
        a.Disc(4 * 16 + 14, cx - r * 0.85f, cy, r, 8, 2);
        a.Disc(4 * 16 + 14, cx + r * 0.85f, cy, r, 8, 2);
        a.Poly(4 * 16 + 14, 2, (cx - r * 1.8f, cy - r * 0.3f), (cx + r * 1.8f, cy - r * 0.3f), (cx, y0 + h * 0.08f));
    }
}

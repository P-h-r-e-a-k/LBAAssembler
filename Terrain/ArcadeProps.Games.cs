using System.IO;
using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// The secret arcade's games: bodies 100-149 of the arcade's own entity (ArcadeProps) -- the rebuild's machines that aren't uprights
// (the user, 2026-12-04, of the first arcade: "unacceptably bad"; E:/dump/TEMP/dec04/arcade2/ARCADE_SPEC.md). Each modelled with its
// normals (bevels, chamfers, turned parts), its art in coloured polygons a hair proud of its faces, its lamps and displays unlit and
// bright; each up to 1,100 points (m.Limit). The kit: ArcadeProps.Games.Art.cs.
//   - 100-103 four pinball tables for the west wall, facing +x: TWINSUN TILT, CITADEL CASINO, HOLOMAP, DARK MONK -- each its own
//     cabinet colours and trim, side art, backbox shape and lit picture, playfield art and toys;
//   - 104 the air hockey table, 105-106 two GRAB-A-GROBO crane machines, 107-109 three SPHERO ROLL ball lanes (one design, three
//     colour schemes), 110 the BU BEAT dance machine, 111 the SWAT-A-MOSQUIBEE swat game, 112 WACK-A-WANNIE (the arcade's own game:
//     Action before it plays it, ARCGAMES/WACK.CPP) -- all facing +z.
// At the game's scale a unit is about 0.047 of a screen pixel: lettering only where its font's pixel can be 40 units or more (a short
// word on a wide header), pictures and logos of a few bold shapes, no detail under about 40 units that matters.
// (The palette's rows are ramps, dark to light, each 16 entries: a lit face's colour its base plus up to nine steps of light -- so a
// base at most six steps into its row at full light, more with less. Its brightest: violet 1, oranges 241-243, yellows 244-245, white 246.)
internal static partial class ArcadeProps
{
    public const int GameFirst = 100, GameLast = 149;
    public const int PinTwinsun = 100, PinCasino = 101, PinHolomap = 102, PinDarkMonk = 103, AirHockey = 104, CraneGrobo = 105, CraneBunny = 106,
        LaneSun = 107, LaneSea = 108, LaneJungle = 109, DanceBuBeat = 110, SwatMosquibee = 111, WackWannie = 112;

    internal static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> GameBodies => new (int, string, Func<byte[], Body>)[]
    {
        (PinTwinsun, "the TWINSUN TILT pinball", h => BuildPinball(h, GamePinTwinsun())),
        (PinCasino, "the CITADEL CASINO pinball", h => BuildPinball(h, GamePinCasino())),
        (PinHolomap, "the HOLOMAP pinball", h => BuildPinball(h, GamePinHolomap())),
        (PinDarkMonk, "the DARK MONK pinball", h => BuildPinball(h, GamePinDarkMonk())),
        (AirHockey, "the air hockey table", BuildAirHockey),
        (CraneGrobo, "the GRAB-A-GROBO crane (blue)", h => BuildCrane(h, GameCraneGrobo())),
        (CraneBunny, "the GRAB-A-GROBO crane (pink)", h => BuildCrane(h, GameCraneBunny())),
        (LaneSun, "the SPHERO ROLL lane (sun)", h => BuildLane(h, GameLaneSun())),
        (LaneSea, "the SPHERO ROLL lane (sea)", h => BuildLane(h, GameLaneSea())),
        (LaneJungle, "the SPHERO ROLL lane (jungle)", h => BuildLane(h, GameLaneJungle())),
        (DanceBuBeat, "the BU BEAT dance machine", BuildDance),
        (SwatMosquibee, "the SWAT-A-MOSQUIBEE game", BuildSwat),
        (WackWannie, "the WACK-A-WANNIE game", BuildWack),
    };

    // Each body's box (null: none of this file's), in its own axes as it stands at beta 0 -- all it reaches (the lanes' ticket
    // dispenser and its tickets stand 130 out of the front, the cranes' coin box and the swat game's cords a little)
    public static short[]? GameBox(int generic) => generic switch
    {
        >= PinTwinsun and <= PinDarkMonk => new short[] { 0, 0, -(short)PinHalf, (short)PinLong, 1920, (short)PinHalf },
        CraneGrobo or CraneBunny => new short[] { -(short)CraneHalf, 0, -(short)CraneHalf, (short)CraneHalf + 10, (short)CraneTall, (short)CraneHalf + 15 },
        LaneSun or LaneSea or LaneJungle => new short[] { -(short)LaneHalf - 5, 0, 0, (short)LaneHalf + 5, (short)LaneTall + 5, (short)LaneLong + 130 },
        DanceBuBeat => new short[] { -(short)DanceHalfX, 0, (short)DanceBack, (short)DanceHalfX, (short)DanceTall, (short)DanceFront },
        SwatMosquibee => new short[] { -(short)SwatHalf, 0, (short)SwatBack, (short)SwatHalf, (short)SwatTall + 126, (short)SwatFront + 55 },
        WackWannie => new short[] { -(short)WackSignHalf, 0, (short)WackBack, (short)WackSignHalf, (short)WackTop, (short)WackFront + 55 },
        AirHockey => new short[] { -(short)HockeyHalfX, 0, -(short)HockeyHalfZ, (short)HockeyHalfX, (short)HockeyTower + 80, (short)HockeyHalfZ + 5 },
        _ => null,
    };

    // ---- the finishes every machine shares (a base low in its ramp, the light's share)
    private static readonly Finish GameChrome = new(54, 1), GameChromeDark = new(51, 0.9f), GameBlack = new(48, 0.45f),
        GameWhitePlastic = new(56, 0.6f), GameSteel = new(52, 0.9f);
    private const int GameDark = 48, GameNearBlack = 49, GameWhite = 246;

    private static Finish GameDarker(Finish f, int by = 2) => new(Math.Max(f.Colour / 16 * 16, f.Colour - by), f.Light * 0.8f);

    // The body, or why not: its points over the engine's 1,100
    private static Body GameBody(CarMesh m, byte[] header, string name)
    {
        try { return m.ToBody(header); }
        catch (InvalidDataException e) { throw new InvalidDataException($"{name}: {m.Count} points -- {e.Message}"); }
    }

    // =====================================================================================================================================
    // The pinball tables (100-103). Modelled facing +z, the backbox's back on z 0 and the player at z 1700, then turned to face +x (the
    // west wall's): x 0 the wall, the playfield running east. The cabinet on four chrome legs with levellers, its sides in the theme's
    // enamel and art, broad side rails in the trim (chrome, gold, teal or copper), the lockdown bar, flipper buttons, the start button,
    // the coin door and the plunger at the front; the playfield seen from above under the glass -- its paint and lit inserts, flippers,
    // slingshots, lane guides, the shooter lane and the top arch, pop bumpers with lit caps, and each theme's toys; the backbox in each
    // theme's own shape, its lit picture (a bold picture of the theme: at the game's scale a title wouldn't read), its score display.
    private const float PinLong = 1700, PinHalf = 380, PinSide = 315, PinBack = 12, PinFront = 1610, PinBevel = 34, PinRecess = 60, PinRecessBack = 150,
        PinTopBack = 1090, PinTopFront = 960, PinFootBack = 700, PinFootFront = 640, PinBoxFront = 272, PinBoxFoot = 1075, PinBoxHalf = 320,
        PinInner = PinSide - PinBevel, PinLane = 228, PinMid = -30, PinPicture = 1300;
    private static float PinTop(float z) => PinTopBack + (PinTopFront - PinTopBack) * (z - PinBack) / (PinFront - PinBack);
    private static float PinFoot(float z) => PinFootBack + (PinFootFront - PinFootBack) * (z - PinBack) / (PinFront - PinBack);

    // A table's theme: its name, its cabinet's enamel, its rails' trim, its playfield and apron, its plastics and its flippers' rubbers,
    // its lamps (three colours) and its display's, the backbox's outline (x, y round anticlockwise from its foot's left) and its
    // picture's top, and its art -- the sides', the backbox's picture, the playfield's paint and inserts, and its toys
    private sealed record GamePinTheme(string Name, Finish Cabinet, Finish Trim, Finish Field, Finish Apron, Finish Plastic, Finish Rubber,
        int Lamp, int Lamp2, int Lamp3, int Display, Vector2[] Box, float Picture, Action<GamePin> Art);

    // What a theme's art draws on: the body, the cabinet's two sides (a along z, b up; Near the one the camera sees -- the player's left),
    // the backbox's face (a across, b up), the playfield (a across -- the player's right + -- and b up the table from its foot at the
    // apron), its length, and a part built square set on it at (a, b): x across, y up off it, z towards the player
    private sealed class GamePin(CarMesh m, GamePinTheme theme)
    {
        public readonly CarMesh M = m;
        public readonly GamePinTheme T = theme;
        public GamePlane Near, Far, Face, Field;
        public float Long;
        public void On(float a, float b, Action build) => GamePlace(M, Field.At(a, b), X, Field.N, -Field.U, build);
        // the side panels' art bounds at z: over the panel's foot, under its top (inside the bevels)
        public static float Low(float z) => PinFoot(z) + PinBevel + 6;
        public static float High(float z) => PinTop(z) - PinBevel - 6;
    }

    private static Body BuildPinball(byte[] header, GamePinTheme t)
    {
        var m = new CarMesh(t.Name, new[] { -1 }) { Limit = 1100 };
        var g = new GamePin(m, t);
        var dark = GameDarker(t.Cabinet);

        // the cabinet: its sides bevelled (the bevels along the top its side rails), its front and back; open on top (the playfield in it)
        var profile = new[] { new Vector2(PinBack, PinFootBack), new Vector2(PinFront, PinFootFront), new Vector2(PinFront, PinTopFront), new Vector2(PinBack, PinTopBack) };
        GameSlab(m, profile, -PinSide, PinSide, PinBevel, t.Cabinet, t.Trim, i => i switch { 1 => t.Cabinet, 3 => dark, _ => null });
        g.Near = new GamePlane(new Vector3(-PinSide - 1.5f, 0, 0), Z, Y, -X);
        g.Far = new GamePlane(new Vector3(PinSide + 1.5f, 0, 0), Z, Y, X);

        // the legs, a little in from the corners, on their levellers
        foreach (var z in new[] { PinBack + 50, PinFront - 50 })
            foreach (var s in new[] { -1f, 1f })
                GameLeg(m, new Vector3(s * (PinSide - 38), 0, z), PinFoot(z) + 4, 24, 34, GameChrome, GameChromeDark);

        // the playfield: from the front wall's inside up to the backbox, under the glass (deeper at the back, as a table's is)
        {
            const float zf = PinFront - 24;
            var o = new Vector3(0, PinTop(zf) - PinRecess, zf);
            var back = new Vector3(0, PinTop(PinBoxFront) - PinRecessBack, PinBoxFront);
            var u = Vector3.Normalize(back - o);
            g.Field = new GamePlane(o, X, u, Vector3.Normalize(Vector3.Cross(X, u)));
            g.Long = Vector3.Distance(back, o);
        }
        var f = g.Field;
        GameRect(m, f, t.Field, -PinInner, 0, PinInner, g.Long);
        // its walls inside the rails that the camera sees: the far side's, and the back's under the backbox
        HotelKit.Face(m, dark, -X, f.At(PinInner, 0), f.At(PinInner, g.Long), f.At(PinInner, g.Long) + Y * PinRecessBack, f.At(PinInner, 0) + Y * PinRecess);
        HotelKit.Face(m, dark, Z, f.At(-PinInner, g.Long), f.At(PinInner, g.Long), new Vector3(PinInner, PinBoxFoot + 4, PinBoxFront), new Vector3(-PinInner, PinBoxFoot + 4, PinBoxFront));

        // the lockdown bar across the front, chrome, and the flipper buttons in the sides
        HotelKit.Lathe(m, new Vector3(-PinSide - 6, PinTopFront + 14, PinFront - 30), X, Y * 0.5f, Z,
            new[] { (0f, 0f), (40f, 0f), (46f, 10f), (46f, 2 * PinSide + 2), (40f, 2 * PinSide + 12), (0f, 2 * PinSide + 12) }, 6, _ => GameChrome);
        foreach (var s in new[] { -1f, 1f })
            GameButton(m, new Vector3(s * PinSide, PinTop(1470) - 84, 1470), s * X, 20, GameChrome, new Finish(t.Rubber.Colour, 0.5f), 4);

        // the front: the coin door (a raised steel panel, its two coin slots lit, their return buttons), the start button, the plunger
        {
            var front = new GamePlane(new Vector3(0, 0, PinFront), X, Y, Z);
            Citadel.CitadelProps.ClubFrame(m, new Vector3(0, 786, PinFront), 110, 96, new[] { (0f, 12f), (16f, 0f) }, GameSteel, GameSteel);
            var door = front.Up(13);
            foreach (var s in new[] { -1f, 1f })
            {
                GameRect(m, door, 74, s * 50 - 22, 790, s * 50 + 22, 866);
                GameRect(m, door.Up(1.5f), GameDark, s * 50 - 5, 800, s * 50 + 5, 856);
            }
            GameRect(m, door, 60, -70, 708, 70, 730);
            GameButton(m, new Vector3(-215, PinTopFront - 76, PinFront), Z, 22, GameChrome, GameGlow(t.Lamp), 5);
            HotelKit.Lathe(m, new Vector3(215, PinTopFront - 76, PinFront), Z, X, Y,
                new[] { (40f, 0f), (40f, 8f), (12f, 10f), (11f, 50f), (30f, 62f), (22f, 84f), (0f, 90f) }, 5, k => k < 3 ? GameChrome : t.Rubber);
        }

        // the playfield's foot: the apron (its cards), the flippers, the in- and outlanes' guides, the slingshots (each its lamp), the
        // shooter lane, the top arch, the top lanes' lamps, a ball waiting in the shooter lane
        GamePrism(m, f, new (float, float)[] { (-PinInner, 0), (PinLane, 0), (PinLane, 84), (-PinInner, 84) }, 16, t.Apron, GameBlack);
        GameRect(m, f.Up(17.5f), 61, -250, 18, -140, 64);
        GameRect(m, f.Up(17.5f), 61, 80, 18, 190, 64);
        foreach (var s in new[] { -1f, 1f })
        {
            Vector2 pivot = new(PinMid + s * 124, 176), tip = new(PinMid + s * 22, 128);
            var d = Vector2.Normalize(tip - pivot);
            var n = new Vector2(-d.Y, d.X);
            var o = new[] { pivot - d * 14 + n * 20, tip + d * 10 + n * 11, tip + d * 10 - n * 11, pivot - d * 14 - n * 20 };
            GamePrism(m, f, o.Select(v => (v.X, v.Y)).ToArray(), 22, new Finish(60, 0.35f), t.Rubber, 2);
            GameRibbon(m, f, new (float, float)[] { (PinMid + s * 150, 194), (PinMid + s * 212, 262), (PinMid + s * 212, 410) }, 28, 12, GameWhitePlastic, true);
            // (the slingshot: a raised triangle, its rubber round it, its lit insert on top)
            var sl = new (float, float)[] { (PinMid + s * 190, 456), (PinMid + s * 190, 300), (PinMid + s * 112, 250) };
            GamePrism(m, f, sl, 36, t.Plastic, new Finish(58, 0.5f), 2);
            GameFlat(m, f.Up(39.5f), t.Lamp2, (PinMid + s * 178, 420), (PinMid + s * 178, 312), (PinMid + s * 130, 280));
        }
        GameBlade(m, f, PinLane, 0, PinLane, 1000, 32, 12, GameWhitePlastic);
        GameRibbon(m, f, GameRound(PinMid, 1058, 256, 256, 8, 0, 180), 36, 14, t.Trim);
        foreach (var a in new[] { -110f, -30f, 50f }) GameDisc(m, f.Up(1.5f), t.Lamp3, a, 1185, 22, 4, 1, 45);
        HotelKit.Orb(m, f.At(258, 120) + f.N * 18, 18, GameChrome, 6, 3);

        t.Art(g);
        // (turned to face +x: its +z the room's +x, its -x (the side the camera sees) the room's +z)
        m.MoveFrom(0, v => new Vector3(v.Z, v.Y, -v.X));
        return GameBody(m, header, t.Name);
    }

    // The backbox (its outline the theme's, built square and turned to stand along z: its face at PinBoxFront), the picture's frame, the
    // score display under it, lit, and the speakers either side; `picture` draws on its face, from PinPicture up to the theme's top
    private static void GamePinBackbox(GamePin g, Action<GamePlane> picture)
    {
        var m = g.M;
        var t = g.T;
        GamePlace(m, Vector3.Zero, -Z, Y, X, () => GameSlab(m, t.Box, -PinBoxFront, -PinBack, 28, t.Cabinet, t.Trim, i => i == 0 ? null : t.Cabinet, back: true));
        g.Face = new GamePlane(new Vector3(0, 0, PinBoxFront + 1.5f), X, Y, Z);
        var face = g.Face;
        // the picture, lit from behind, in its frame
        Citadel.CitadelProps.ClubFrame(m, new Vector3(0, (PinPicture + t.Picture) / 2, PinBoxFront), 256, (t.Picture - PinPicture) / 2, new[] { (0f, 10f), (30f, 0f) }, t.Trim);
        picture(face);
        // the score display: its glass in a bezel, lit in its colour, a darker band across it; the speakers' grilles either side
        Citadel.CitadelProps.ClubFrame(m, new Vector3(0, 1180, PinBoxFront), 160, 56, new[] { (0f, 2f), (24f, 12f) }, GameChromeDark, GameBlack);
        GameRect(m, face.Up(2), t.Display, -150, 1140, 150, 1222);
        GameRect(m, face.Up(3.5f), GameDarker(new Finish(t.Display, 1), 3).Colour, -150, 1172, 150, 1188);
        foreach (var s in new[] { -1f, 1f })
            GameDisc(m, face, GameNearBlack, s * 236, 1180, 46, 6, 1, 30);
    }

    // A pop bumper on the playfield at (a, b): its white skirt, its body's lamp ring glowing, its cap and its lit top
    private static void GamePopBumper(GamePin g, float a, float b, Finish cap, int lit)
    {
        var m = g.M;
        var ring = GameGlow(lit, 0.35f);
        g.On(a, b, () =>
        {
            HotelKit.Lathe(m, Vector3.Zero, Y, X, Z, new[] { (44f, 0f), (30f, 10f), (30f, 34f), (46f, 38f), (40f, 52f) }, 6,
                k => k < 1 ? GameWhitePlastic : k == 1 ? ring : cap, 0.5f);
            GameDisc(m, new GamePlane(new Vector3(0, 52.5f, 0), X, -Z, Y), lit, 0, 0, 40, 6, 1, 30);
        });
    }

    // A ball (chrome) on the playfield at (a, b)
    private static void GamePinBall(GamePin g, float a, float b) => HotelKit.Orb(g.M, g.Field.At(a, b) + g.Field.N * 19, 18, GameChrome, 6, 3);

    // An arrow insert pointing up the table at (a, b), `size` long, turned `deg` from straight up (anticlockwise)
    private static void GameArrow(GamePin g, float a, float b, float size, int colour, float deg = 0)
    {
        var r = deg * MathF.PI / 180;
        (float, float) P(float x, float y) => (a + x * MathF.Cos(r) - y * MathF.Sin(r), b + x * MathF.Sin(r) + y * MathF.Cos(r));
        GameFlat(g.M, g.Field.Up(3), colour, P(-size * 0.5f, 0), P(0, size * 0.4f), P(size * 0.5f, 0), P(0, size));
    }

    // A bank of drop targets on the playfield: `count` standing in a row from (a0, b0) to (a1, b1), each lit in `face`, a lamp before it
    private static void GameDropTargets(GamePin g, float a0, float b0, float a1, float b1, int count, Finish face, int lamp)
    {
        var d = Vector2.Normalize(new Vector2(a1 - a0, b1 - b0));
        var n = new Vector2(d.Y, -d.X);
        for (var k = 0; k < count; k++)
        {
            float t0 = (k + 0.1f) / count, t1 = (k + 0.9f) / count;
            Vector2 p = new(a0 + (a1 - a0) * t0, b0 + (b1 - b0) * t0), q = new(a0 + (a1 - a0) * t1, b0 + (b1 - b0) * t1);
            GameBlade(g.M, g.Field, p.X, p.Y, q.X, q.Y, 50, 14, face);
            var c = (p + q) / 2 + n * 44;
            GameDisc(g.M, g.Field.Up(3), lamp, c.X, c.Y, 20, 4);
        }
    }

    // ---- TWINSUN TILT: Twinsun's sky blue, chrome; the two suns rising over the sea; an arched backbox, Twinsen's house on its island
    private static GamePinTheme GamePinTwinsun() => new("the TWINSUN TILT pinball",
        new Finish(197, 0.9f), GameChrome, new Finish(196, 0.75f), new Finish(194, 0.8f), new Finish(102, 0.6f), new Finish(70, 0.7f),
        245, 242, 174, 242,
        new[] { new Vector2(-PinBoxHalf, PinBoxFoot), new Vector2(PinBoxHalf, PinBoxFoot) }.Concat(GameRound(0, 1690, PinBoxHalf, 190, 6, 0, 180).Select(p => new Vector2(p.A, p.B))).ToArray(),
        1760, g =>
        {
            var m = g.M;
            // the sides: the sea along the foot, its wave crest, the two suns rising out of it with their rays, an island, stars
            foreach (var (p, full) in new[] { (g.Near, true) })
            {
                GamePaint(m, p, new Finish(193, 0.9f), (50, GamePin.Low(50)), (1580, GamePin.Low(1580)), (1580, 770), (50, 830));
                GamePaint(m, p.Up(1.5f), new Finish(37, 0.9f), (50, 830), (1580, 770), (1580, 740), (50, 800));
                if (!full) continue;
                GameBand(m, p, 104, 540, 812, 0, 100, 0, 180, 6, null, 1, 0.7f);
                GameBand(m, p, 86, 860, 800, 0, 70, 0, 180, 5, null, 1, 0.8f);
                for (var k = 0; k < 6; k++)
                {
                    var r = (15 + k * 30) * MathF.PI / 180;
                    float c = MathF.Cos(r), s = MathF.Sin(r);
                    GamePaint(m, p, new Finish(103, 0.7f), (540 + 118 * c - 18 * s, 812 + 118 * s + 18 * c), (540 + 118 * c + 18 * s, 812 + 118 * s - 18 * c), (540 + 175 * c, 812 + 175 * s));
                }
                GamePaint(m, p.Up(3), new Finish(132, 0.8f), (1120, 790), (1440, 776), (1360, 836), (1230, 860));
                GameStar(m, p, 245, 250, 930, 46);
                GameStar(m, p, 175, 1260, 910, 40);
            }
            // the backbox: the sky with its rays, the sea, the two suns, the island with Twinsen's house -- white walls, a red roof
            GamePinBackbox(g, face =>
            {
                GameRect(m, face, 204, -256, 1300, 256, 1760);
                GameBand(m, face.Up(1.5f), 206, -100, 1440, 0, 300, 0, 135, 6, k => k % 2 == 0 ? 206 : -1, 1.05f);
                GameRect(m, face.Up(3), 199, -256, 1300, 256, 1440);
                GameRect(m, face.Up(4.5f), 206, -256, 1388, 256, 1410);
                GameStar(m, face.Up(4.5f), 244, -100, 1600, 130, 10, 0.68f);
                GameDisc(m, face.Up(6), 245, -100, 1600, 80, 10);
                GameDisc(m, face.Up(4.5f), 242, 150, 1640, 54, 8);
                GameFlat(m, face.Up(4.5f), 139, (20, 1440), (256, 1440), (220, 1500), (70, 1512));
                GameRect(m, face.Up(6), 62, 100, 1490, 186, 1546);
                GameFlat(m, face.Up(6), 73, (88, 1546), (198, 1546), (143, 1590));
                GameRect(m, face.Up(7.5f), 202, 130, 1490, 156, 1526);
            });
            // the playfield: the sea along its foot, a sun in its middle -- a ring of lamps round it -- the shots' arrows
            var f = g.Field;
            GamePaint(m, f.Up(1.5f), new Finish(161, 0.75f), (-PinInner, 96), (PinLane, 96), (PinLane, 460), (-PinInner, 560));
            GameDisc(m, f.Up(1.5f), new Finish(103, 0.6f), PinMid, 720, 130, 10);
            GameDisc(m, f.Up(3), 244, PinMid, 720, 64, 8);
            GameBand(m, f.Up(3), 242, PinMid, 720, 84, 112, 0, 360, 8, k => k % 2 == 0 ? 242 : -1);
            GameDisc(m, f.Up(3), 245, PinMid, 300, 30, 8);
            GameArrow(g, -170, 480, 110, 245, 12);
            GameArrow(g, 112, 470, 110, 242, -12);
            GameArrow(g, PinMid, 890, 70, 174);
            // the toys: three pop bumpers under the top lanes, the ramp on the right up to the top, a ball in play
            GamePopBumper(g, -120, 960, new Finish(102, 0.6f), 245);
            GamePopBumper(g, 60, 960, new Finish(102, 0.6f), 245);
            GamePopBumper(g, -30, 1080, new Finish(86, 0.6f), 242);
            GameRamp(m, f, new (float, float, float)[] { (130, 540, 0), (160, 690, 40), (182, 850, 80), (186, 1000, 104), (126, 1110, 112) }, 70, 28, new Finish(172, 0.25f), new Finish(171, 0.35f));
            GamePinBall(g, -60, 620);
        });

    // ---- CITADEL CASINO: red enamel and gold; green baize; a roulette wheel; the backbox stepped like a casino's front, its chasing lamps
    private static GamePinTheme GamePinCasino() => new("the CITADEL CASINO pinball",
        new Finish(67, 0.9f), new Finish(100, 1), new Finish(130, 0.85f), new Finish(65, 0.8f), new Finish(69, 0.7f), new Finish(100, 0.8f),
        244, 74, 246, 242,
        new[] { new Vector2(-PinBoxHalf, PinBoxFoot), new(PinBoxHalf, PinBoxFoot), new(PinBoxHalf, 1770), new(170, 1770), new(170, 1880), new(-170, 1880), new(-170, 1770), new(-PinBoxHalf, 1770) },
        1690, g =>
        {
            var m = g.M;
            // the sides: gold bands slanting up to the front; a diamond and a heart in red on cream; glints
            foreach (var (p, full) in new[] { (g.Near, true) })
            {
                foreach (var z in new[] { 110f, 300f })
                    GamePaint(m, p, new Finish(101, 0.8f), (z, GamePin.Low(z)), (z + 70, GamePin.Low(z + 70)), (z + 270, GamePin.High(z + 270)), (z + 200, GamePin.High(z + 200)));
                if (!full) continue;
                GameDisc(m, p, new Finish(37, 0.8f), 880, 830, 124, 8, 1, 22.5f);
                GamePaint(m, p.Up(1.5f), new Finish(69, 0.7f), (880, 726), (956, 830), (880, 934), (804, 830));
                GameDisc(m, p, new Finish(37, 0.8f), 1250, 815, 114, 8, 1, 22.5f);
                GameDisc(m, p.Up(1.5f), new Finish(69, 0.7f), 1218, 842, 38, 6);
                GameDisc(m, p.Up(1.5f), new Finish(69, 0.7f), 1282, 842, 38, 6);
                GamePaint(m, p.Up(1.5f), new Finish(69, 0.7f), (1184, 830), (1316, 830), (1250, 730));
                foreach (var z in new[] { 610f, 1470f }) GameDisc(m, p, 244, z, 860, 40, 4, 0.6f);
            }
            // the backbox: a roulette wheel on red, rays fanning behind it, a card either side
            GamePinBackbox(g, face =>
            {
                GameRect(m, face, 68, -256, 1300, 256, 1690);
                GameBand(m, face.Up(1.5f), 70, 0, 1490, 0, 330, 0, 180, 9, k => k % 2 == 0 ? 70 : -1);
                GameDisc(m, face.Up(3), 105, 0, 1500, 176, 12);
                GameBand(m, face.Up(4.5f), 72, 0, 1500, 62, 150, 0, 360, 10, k => k == 0 ? 137 : k % 2 == 0 ? 72 : GameDark);
                GameDisc(m, face.Up(6), 107, 0, 1500, 52, 8);
                GameStar(m, face.Up(7.5f), 110, 0, 1500, 50, 4, 0.3f);
                foreach (var s in new[] { -1f, 1f })
                {
                    GameFlat(m, face.Up(3), 62, (s * 196 - 44, 1560), (s * 196 + 44, 1576), (s * 196 + 36, 1680), (s * 196 - 52, 1664));
                    GameStar(m, face.Up(4.5f), s < 0 ? 72 : GameDark, s * 194, 1620, 34, 4, 0.42f);
                }
            });
            var crown = new GamePlane(new Vector3(0, 0, PinBoxFront + 1.5f), X, Y, Z);
            foreach (var (x, y, c) in new[] { (-250f, 1716f, 245), (-100f, 1826f, 241), (0f, 1826f, 245), (100f, 1826f, 241), (250f, 1716f, 245) })
                GameDisc(m, crown, c, x, y, 18, 4, 1, 45);
            // the playfield: the baize, gold arcs over the flippers, the roulette disc in its middle, banks of drop targets (chips), arrows
            var f = g.Field;
            GameBand(m, f.Up(1.5f), 104, PinMid, 300, 196, 226, 0, 180, 6);
            g.On(PinMid, 720, () =>
            {
                HotelKit.Lathe(m, Vector3.Zero, Y, X, Z, new[] { (120f, 0f), (120f, 12f), (108f, 18f) }, 10, _ => new Finish(100, 0.8f));
                var top = new GamePlane(new Vector3(0, 18.5f, 0), X, -Z, Y);
                GameBand(m, top, 72, 0, 0, 44, 108, 0, 360, 10, k => k == 0 ? 137 : k % 2 == 0 ? 72 : GameNearBlack);
                GameDisc(m, top.Up(1.5f), 107, 0, 0, 44, 8);
            });
            GameDropTargets(g, -250, 560, -196, 760, 3, new Finish(68, 0.7f), 244);
            GameDropTargets(g, 150, 720, 190, 580, 2, new Finish(52, 0.8f), 246);
            GameArrow(g, PinMid, 880, 80, 244);
            GameDisc(m, f.Up(3), 244, PinMid, 300, 30, 8);
            GamePopBumper(g, -115, 990, new Finish(68, 0.7f), 244);
            GamePopBumper(g, 55, 990, new Finish(68, 0.7f), 244);
            GamePinBall(g, -60, 480);
        });

    // ---- HOLOMAP: dark slate, teal rails, cyan glowing; the holomap's globe; the backbox's shoulders cut, a holo dome over it
    private static GamePinTheme GamePinHolomap() => new("the HOLOMAP pinball",
        new Finish(178, 0.9f), new Finish(166, 0.9f), new Finish(192, 0.6f), new Finish(177, 0.8f), new Finish(170, 0.5f), new Finish(165, 0.8f),
        175, 159, 75, 174,
        new[] { new Vector2(-PinBoxHalf, PinBoxFoot), new(PinBoxHalf, PinBoxFoot), new(PinBoxHalf, 1700), new(200, 1820), new(-200, 1820), new(-PinBoxHalf, 1700) },
        1680, g =>
        {
            var m = g.M;
            // the sides: a glowing grid, a planet with an orbit round it, its markers
            foreach (var (p, full) in new[] { (g.Near, true) })
            {
                for (var z = 160f; z < 1560; z += 280)
                    GameRect(m, p, 170, z, GamePin.Low(z) + 6, z + 24, GamePin.High(z) - 6);
                GameRect(m, p, 170, 60, 800, 1560, 824);
                if (!full) continue;
                GameDisc(m, p.Up(1.5f), new Finish(196, 0.7f), 760, 856, 124, 10);
                GameFlat(m, p.Up(3), 139, (700, 890), (800, 920), (830, 860), (760, 810));
                GameBand(m, p.Up(4.5f), 159, 760, 856, 190, 220, 160, 380, 7, null, 0.32f);
                GameDisc(m, p.Up(4.5f), 74, 1000, 910, 30, 4, 0.7f);
                GameDisc(m, p.Up(4.5f), 245, 1200, 850, 28, 4, 0.7f);
            }
            // the backbox: the night, the holomap's globe -- its lands, its rim and a meridian glowing, its markers -- an orbit round it
            GamePinBackbox(g, face =>
            {
                GameRect(m, face, GameDark, -256, 1300, 256, 1680);
                foreach (var (x, y) in new[] { (-215f, 1640f), (-180f, 1350f), (205f, 1630f), (225f, 1380f), (-235f, 1520f) })
                    GameDisc(m, face.Up(1.5f), GameWhite, x, y, 16, 4, 0.7f);
                GameDisc(m, face.Up(1.5f), 196, 0, 1490, 160, 12);
                GameBand(m, face.Up(3), 172, 0, 1490, 136, 160, 0, 360, 12);
                GameFlat(m, face.Up(3), 140, (-110, 1540), (-30, 1610), (30, 1550), (-40, 1450), (-120, 1470));
                GameFlat(m, face.Up(3), 140, (40, 1430), (120, 1460), (110, 1380), (50, 1360));
                GameStar(m, face.Up(6), 245, -60, 1530, 30, 4, 0.4f);
                GameStar(m, face.Up(6), 74, 80, 1420, 28, 4, 0.4f);
                GameBand(m, face.Up(6), 159, 0, 1490, 210, 244, 160, 380, 9, null, 0.3f);
            });
            // the holo dome over the backbox: a ring, a glowing dome
            HotelKit.Turned(m, new Vector3(0, 1818, (PinBack + PinBoxFront) / 2), new[] { (116f, 0f), (116f, 16f) }, 8, new Finish(166, 0.9f));
            HotelKit.Lathe(m, new Vector3(0, 1834, (PinBack + PinBoxFront) / 2), Y, X, Z, new[] { (92f, 0f), (84f, 36f), (58f, 66f), (0f, 82f) }, 8, _ => new Finish(170, 0.4f));
            // the playfield: glowing bands, the globe on its stand ringed in light, the wire ramp, markers
            var f = g.Field;
            GameBand(m, f.Up(1.5f), 172, PinMid, 760, 130, 160, 0, 360, 10);
            GameDisc(m, f.Up(3), 175, PinMid, 300, 30, 8);
            g.On(PinMid, 760, () =>
            {
                HotelKit.Turned(m, Vector3.Zero, new[] { (44f, 0f), (44f, 8f), (12f, 40f) }, 6, GameChrome);
                HotelKit.Orb(m, new Vector3(0, 100, 0), 62, new Finish(197, 0.8f), 8, 4);
                HotelKit.Lathe(m, new Vector3(0, 90, 0), Y, X, Z, new[] { (66f, 0f), (66f, 14f) }, 8, _ => new Finish(166, 0.6f));
            });
            GameRamp(m, f, new (float, float, float)[] { (150, 520, 0), (172, 700, 50), (186, 880, 90), (172, 1020, 110), (80, 1110, 116) }, 56, 14, new Finish(53, 0.9f), GameChrome);
            GameArrow(g, 150, 420, 100, 159);
            GameArrow(g, -180, 470, 100, 175, 10);
            foreach (var (a, b, c) in new[] { (-200f, 650f, 75), (-196f, 860f, 245), (-80f, 540f, 159), (30f, 540f, 159) })
                GameDisc(m, f.Up(3), c, a, b, 28, 4, 0.7f);
            GamePopBumper(g, -130, 1050, new Finish(194, 0.7f), 175);
            GamePopBumper(g, 50, 1050, new Finish(194, 0.7f), 159);
            GamePinBall(g, -120, 600);
        });

    // ---- DARK MONK: violet-black and copper; flames; the hooded monk before a full moon, his eyes lit; a pointed backbox; his statue
    private static GamePinTheme GamePinDarkMonk() => new("the DARK MONK pinball",
        new Finish(209, 0.8f), new Finish(84, 0.9f), new Finish(208, 0.7f), new Finish(81, 0.8f), new Finish(85, 0.6f), new Finish(82, 0.8f),
        1, 242, 143, 242,
        new[] { new Vector2(-PinBoxHalf, PinBoxFoot), new(PinBoxHalf, PinBoxFoot), new(PinBoxHalf, 1650), new(276, 1780), new(160, 1872), new(0, 1915),
            new(-160, 1872), new(-276, 1780), new(-PinBoxHalf, 1650) },
        1690, g =>
        {
            var m = g.M;
            // the sides: violet flames licking up from the foot, their hearts orange; a pair of eyes in the dark; the moon
            foreach (var (p, full) in new[] { (g.Near, true) })
            {
                for (var k = 0; k < 7; k++)
                {
                    var z = 90 + k * 210;
                    var tall = 160 + (k * 37 % 5) * 30;
                    GamePaint(m, p, new Finish(212, 0.9f), (z, GamePin.Low(z)), (z + 170, GamePin.Low(z + 170)), (z + 120, GamePin.Low(z) + tall * 0.6f), (z + 40, GamePin.Low(z) + tall));
                    if (full) GameFlat(m, p.Up(1.5f), 242, (z + 34, GamePin.Low(z)), (z + 130, GamePin.Low(z + 130)), (z + 56, GamePin.Low(z) + tall * 0.55f));
                }
                if (!full) continue;
                foreach (var z in new[] { 1000f, 1120f })
                    GameFlat(m, p, 143, (z - 44, 900), (z + 44, 912), (z + 28, 936), (z - 38, 930));
                GameDisc(m, p, new Finish(232, 0.6f), 420, 930, 62, 8);
            }
            // the backbox: the night, the full moon, the monk's hooded shape black against it, his eyes, the flames beneath
            GamePinBackbox(g, face =>
            {
                GameRect(m, face, 213, -256, 1300, 256, 1690);
                GameDisc(m, face.Up(1.5f), 238, 0, 1560, 128, 12);
                GameDisc(m, face.Up(3), 235, 60, 1610, 28, 6);
                GameFlat(m, face.Up(4.5f), GameDark, (-170, 1360), (170, 1360), (120, 1490), (-120, 1490));
                GameFlat(m, face.Up(4.5f), GameDark, (-120, 1490), (120, 1490), (70, 1640), (0, 1680), (-70, 1640));
                GameFlat(m, face.Up(6), 210, (-54, 1550), (54, 1550), (40, 1606), (0, 1630), (-40, 1606));
                foreach (var s in new[] { -1f, 1f }) GameFlat(m, face.Up(7.5f), 245, (s * 32 - 18, 1574), (s * 32 + 18, 1574), (s * 32 + s * 14, 1596), (s * 32 - s * 8, 1592));
                for (var k = 0; k < 6; k++)
                {
                    var x = -214 + k * 86;
                    GameFlat(m, face.Up(6), k % 2 == 0 ? 241 : 243, (x - 46, 1300), (x + 46, 1300), (x + 8, 1380 + (k % 3) * 30));
                }
            });
            // the playfield: a ring of runes round the statue, flames up from the slingshots, the shots' arrows, the monk's statue
            var f = g.Field;
            GameBand(m, f.Up(1.5f), 1, PinMid, 760, 140, 170, 0, 360, 12, k => k % 3 == 2 ? -1 : 1);
            GameStar(m, f.Up(1.5f), 1, PinMid, 760, 124, 6, 0.55f);
            GameDisc(m, f.Up(3), new Finish(208, 0.6f), PinMid, 760, 62, 6);
            foreach (var s in new[] { -1f, 1f })
                for (var k = 0; k < 2; k++)
                    GameFlat(m, f.Up(1.5f), k == 1 ? 243 : 241, (PinMid + s * (80 + k * 60) - 30, 480 + k * 20), (PinMid + s * (80 + k * 60) + 30, 480 + k * 20), (PinMid + s * (70 + k * 60), 600 + k * 30));
            GameArrow(g, -180, 520, 100, 242, 14);
            GameArrow(g, 120, 520, 100, 143, -14);
            GameDisc(m, f.Up(3), 1, PinMid, 300, 30, 8);
            g.On(PinMid, 760, () =>
            {
                HotelKit.Turned(m, Vector3.Zero, new[] { (50f, 0f), (50f, 10f), (38f, 14f), (34f, 60f), (24f, 96f), (30f, 104f), (26f, 124f), (11f, 136f), (0f, 140f) }, 6, new Finish(209, 0.7f));
                foreach (var s in new[] { -1f, 1f }) GameFlat(m, new GamePlane(new Vector3(0, 0, 27), X, Y, Z), 143, (s * 10 - 6, 108), (s * 10 + 6, 108), (s * 10 + 6, 116), (s * 10 - 6, 116));
            });
            GameDropTargets(g, -255, 630, -204, 870, 3, new Finish(212, 0.8f), 1);
            GameRamp(m, f, new (float, float, float)[] { (140, 560, 0), (168, 720, 40), (186, 880, 80), (168, 1020, 104), (90, 1120, 112) }, 70, 28, new Finish(212, 0.35f), new Finish(213, 0.4f));
            GamePopBumper(g, -120, 1060, new Finish(82, 0.7f), 242);
            GamePopBumper(g, 40, 1060, new Finish(82, 0.7f), 1);
            GamePinBall(g, 20, 520);
        });

    // =====================================================================================================================================
    // The air hockey table (104), facing +z, its middle over the origin: a deep navy body on four heavy legs and their stretchers, its
    // skirt sloping in to the foot with the players' colours on it -- red and blue halves, a lightning bolt between -- a chrome band under
    // the rails with a cyan strip lit along it; the top: the ice-blue playing surface dotted with its air holes, the red centre line and
    // circle, the blue lines and goal creases, the rails round it, a goal slot in each end; the puck and two mallets on it; at each end a
    // score tower, its head lit with that player's score (a digit as big as the game's pixels allow) and a beacon on top.
    private const float HockeyHalfX = 1050, HockeyHalfZ = 550, HockeyBody = 840, HockeyDeck = 740, HockeyIce = 760, HockeyRail = 795, HockeyTower = 1400;

    private static Body BuildAirHockey(byte[] header)
    {
        const string name = "the air hockey table";
        var m = new CarMesh(name, new[] { -1 }) { Limit = 1100 };
        Finish body = new(194, 0.8f), leg = new(50, 0.8f), rail = new(193, 0.85f), ice = new(204, 0.4f);
        // the body: its skirt sloping in to its foot, the band under the deck; its ends bevelled
        var profile = new[] { new Vector2(-470, 210), new Vector2(470, 210), new Vector2(550, 620), new Vector2(550, HockeyDeck), new Vector2(-550, HockeyDeck), new Vector2(-550, 620) };
        GameSlab(m, profile, -HockeyBody, HockeyBody, 30, body, GameChrome, i => i switch { 1 or 5 => body, 2 or 4 => GameChrome, _ => null });
        // the cyan strip lit along the band, front and back (the back's for the views round)
        GameRect(m, new GamePlane(new Vector3(0, 0, 551.5f), X, Y, Z), 174, -HockeyBody + 30, 664, HockeyBody - 30, 696);
        // the skirt's art: the red half and the blue, the bolt between, a puck flying
        {
            var u = Vector3.Normalize(new Vector3(0, 410, 80));
            var p = new GamePlane(new Vector3(0, 210, 470) + Vector3.Normalize(Vector3.Cross(X, u)) * 1.5f, X, u, Vector3.Normalize(Vector3.Cross(X, u)));
            var top = 418f;
            GamePaint(m, p, new Finish(69, 0.8f), (-790, 30), (-140, 30), (-60, top - 30), (-790, top - 30));
            GamePaint(m, p, new Finish(197, 0.8f), (140, 30), (790, 30), (790, top - 30), (60, top - 30));
            GameFlat(m, p.Up(1.5f), 244, (-100, 30), (80, 214), (-20, 194));
            GameFlat(m, p.Up(1.5f), 244, (-80, 186), (20, 206), (100, 390));
            GameDisc(m, p.Up(1.5f), new Finish(52, 0.8f), -470, 210, 90, 8, 0.8f);
            GameDisc(m, p.Up(3), new Finish(70, 0.6f), -470, 216, 60, 8, 0.8f);
            foreach (var y in new[] { 150f, 220f, 290f }) GamePaint(m, p.Up(1.5f), new Finish(37, 0.8f), (-340, y - 12), (-200, y - 12), (-200, y + 12), (-340, y + 12));
            GameStar(m, p.Up(1.5f), 245, 470, 210, 90, 5, 0.42f);
        }
        // the legs, heavy, and the stretchers between them
        foreach (var x in new[] { -720f, 720f })
            foreach (var z in new[] { -360f, 360f })
                GameLeg(m, new Vector3(x, 0, z), 214, 44, 56, leg, GameChromeDark);
        foreach (var z in new[] { -360f, 360f })
            GameBeam(m, new Vector3(-690, 110, z), new Vector3(690, 110, z), 44, 56, GameChromeDark);

        // the top: the playing surface (its air holes, its lines), the rails, the goals
        var deck = new GamePlane(new Vector3(0, HockeyIce, 0), X, -Z, Y);
        GameRect(m, deck, ice, -HockeyBody + 20, -480, HockeyBody - 20, 480);
        var lines = deck.Up(1.5f);
        foreach (var (row, zz) in new[] { (0, -345f), (1, -115f), (0, 115f), (1, 345f) })
            for (var k = 0; k < 9; k++)
            {
                var x = -720 + k * 180 + row * 90;
                if (MathF.Abs(x) < 60 || x > 760) continue;
                GameDisc(m, lines, 202, x, zz, 15, 4);
            }
        GameRect(m, lines, 72, -22, -470, 22, 470);
        GameBand(m, lines, 72, 0, 0, 150, 184, 0, 360, 12);
        GameDisc(m, lines.Up(1.5f), 72, 0, 0, 40, 6);
        foreach (var s in new[] { -1f, 1f })
        {
            GameRect(m, lines, 201, s * 440 - 20, -470, s * 440 + 20, 470);
            GameBand(m, lines, 201, s * (HockeyBody - 20), 0, 200, 236, s < 0 ? -90 : 90, s < 0 ? 90 : 270, 8);
            GameRect(m, lines, GameDark, s * (HockeyBody - 20) - 22, -170, s * (HockeyBody - 20) + 22, 170);
        }
        // the rails: along each side, and each end in two either side of its goal slot (the slot dark between)
        foreach (var z in new[] { -505f, 505f })
            HotelKit.HardBox(m, new Vector3(0, (HockeyDeck + HockeyRail) / 2, z), new Vector3(2 * HockeyBody, HockeyRail - HockeyDeck, 70), rail);
        foreach (var s in new[] { -1f, 1f })
        {
            foreach (var z in new[] { -305f, 305f })
                HotelKit.HardBox(m, new Vector3(s * (HockeyBody - 25), (HockeyDeck + HockeyRail) / 2, z), new Vector3(50, HockeyRail - HockeyDeck, 270), rail);
            HotelKit.Face(m, GameBlack, -s * X, new Vector3(s * (HockeyBody - 1), HockeyIce, -170), new Vector3(s * (HockeyBody - 1), HockeyIce, 170), new Vector3(s * (HockeyBody - 1), HockeyRail - 10, 170), new Vector3(s * (HockeyBody - 1), HockeyRail - 10, -170));
        }
        // the puck, the mallets (red and blue)
        HotelKit.Lathe(m, new Vector3(220, HockeyIce, 110), Y, X, Z, new[] { (42f, 0f), (42f, 14f), (34f, 18f), (0f, 18f) }, 8, _ => new Finish(48, 0.6f));
        foreach (var (x, z, f) in new[] { (-560f, -140f, new Finish(69, 0.75f)), (590f, 190f, new Finish(197, 0.8f)) })
            HotelKit.Lathe(m, new Vector3(x, HockeyIce, z), Y, X, Z, new[] { (60f, 0f), (60f, 18f), (40f, 26f), (17f, 32f), (15f, 66f), (28f, 78f), (21f, 94f), (0f, 98f) }, 6, k => k < 2 ? f : k < 4 ? GameWhitePlastic : f);

        // the score towers: a column at each end, its head lit with the player's score (red 3, blue 5) to the front and to the table, a
        // beacon on top in the player's colour
        foreach (var (s, digit, lit) in new[] { (-1f, "3", 74), (1f, "5", 175) })
        {
            const float cx = 920;
            HotelKit.HardBox(m, new Vector3(s * cx, 540, 0), new Vector3(130, 1080, 240), body);
            var head = new Vector3(s * 910, (1060 + HockeyTower) / 2, 0);
            HotelKit.BevelBox(m, head, new Vector3(280, HockeyTower - 1060, 400), 24, rail);
            // (each face: its black glass, the digit on it)
            var front = new GamePlane(new Vector3(s * 910, 0, 201.5f), X, Y, Z);
            GameRect(m, front, GameNearBlack, -122, 1092, 122, 1376);
            GameText(m, front.Up(1.5f), digit, 40, 0, 1094, lit);
            var inner = new GamePlane(new Vector3(s * (910 - 141.5f), 0, 0), s < 0 ? -Z : Z, Y, -s * X);
            GameRect(m, inner, GameNearBlack, -160, 1092, 160, 1376);
            GameText(m, inner.Up(1.5f), digit, 40, 0, 1094, lit);
            HotelKit.Lathe(m, new Vector3(s * 910, HockeyTower, 0), Y, X, Z, new[] { (60f, 0f), (52f, 34f), (28f, 58f), (0f, 66f) }, 6, _ => GameGlow(lit, 0.3f));
        }
        return GameBody(m, header, name);
    }

    // =====================================================================================================================================
    // The GRAB-A-GROBO crane machines (105, 106), facing +z, 900 x 900, 2,100 tall, their middle over the origin. The base: its kick
    // panel with the prize door (lit round its frame) and the coin door, the control panel jutting out under the glass with the joystick
    // and the drop button; the glass box: chrome posts at its corners, its back and left walls inside painted (the camera sees them through
    // the front and right panes), a glare across each pane; inside, the prize chute in the front-left corner (perspex walls round a dark
    // hole) and the pile of plush prizes -- Grobos, rabbibunnies, Dinoflies, balls -- heaped on a mound; the gantry under the header, its
    // trolley, the cable and the three-pronged claw; the header lit, a bold face of the machine's prize on it (no title: at the game's scale
    // it wouldn't read), chasing lamps round it. The two differ in their colours, their header's face and their prizes.
    private const float CraneHalf = 450, CraneFront = 330, CraneShelf = 920, CraneGlassTop = 1820, CraneTall = 2100;

    // A crane's look: its body's enamel and trim, the header's ground and lamps, the inside walls' paint, its header's picture, its prizes
    private sealed record GameCraneLook(string Name, Finish Body, Finish Trim, int Header, int Lamp, int Lamp2, Finish Inside, Finish Mound,
        Action<CarMesh, GamePlane> Face, Action<CarMesh, Func<float, float, Vector3>> Prizes);

    private static Body BuildCrane(byte[] header, GameCraneLook c)
    {
        var m = new CarMesh(c.Name, new[] { -1 }) { Limit = 1100 };
        // the base: kick panel, the control panel's underside, lip and slope, the top the glass box stands on
        var profile = new[] { new Vector2(-CraneHalf, 0), new Vector2(CraneFront, 0), new Vector2(CraneFront, 780), new Vector2(CraneHalf, 830),
            new Vector2(CraneHalf, 880), new Vector2(CraneFront, CraneShelf), new Vector2(-CraneHalf, CraneShelf) };
        GameSlab(m, profile, -CraneHalf, CraneHalf, 30, c.Body, c.Trim, i => i switch { 0 => null, 2 => GameDarker(c.Body), 4 => GameBlack, 5 => c.Inside, _ => c.Body });
        var front = new GamePlane(new Vector3(0, 0, CraneFront + 1.5f), X, Y, Z);
        var right = new GamePlane(new Vector3(CraneHalf + 1.5f, 0, 0), -Z, Y, X);
        // the kick panel: a bold band across it, the prize door (its frame lit, its flap dark), the coin door (its slot lit)
        GamePaint(m, front, c.Trim, (-CraneHalf + 30, 560), (CraneHalf - 30, 560), (CraneHalf - 30, 640), (-CraneHalf + 30, 640));
        GamePaint(m, right, c.Trim, (-CraneHalf + 30, 560), (CraneFront - 30, 560), (CraneFront - 30, 640), (-CraneHalf + 30, 640));
        GameStar(m, right, c.Lamp, -60, 330, 150, 5, 0.45f);
        GameRect(m, front, c.Lamp, -360, 150, -90, 470);
        Citadel.CitadelProps.ClubFrame(m, new Vector3(-225, 310, CraneFront), 112, 136, new[] { (0f, 6f), (20f, 14f), (30f, 3f) }, GameChrome, GameBlack);
        HotelKit.Face(m, GameSteel, new Vector3(0, -0.3f, 1), new Vector3(-320, 200, CraneFront + 8), new Vector3(-130, 200, CraneFront + 8), new Vector3(-130, 260, CraneFront + 26), new Vector3(-320, 260, CraneFront + 26));
        HotelKit.HardBox(m, new Vector3(220, 330, CraneFront + 10), new Vector3(180, 260, 20), GameSteel);
        GameRect(m, front.Up(20), 74, 190, 360, 250, 420);
        GameRect(m, front.Up(21.5f), GameDark, 214, 368, 226, 412);
        GameRect(m, front.Up(20), GameNearBlack, 170, 240, 270, 280);
        // the control panel: the joystick (its ball red), the drop button lit
        {
            Vector2 a = new(CraneHalf, 880), b = new(CraneFront, CraneShelf);
            var up = Vector3.Normalize(new Vector3(0, b.X - a.X, -(b.Y - a.Y)));
            if (up.Y < 0) up = -up;
            Vector3 Panel(float x, float t) => new(x, a.Y + (b.Y - a.Y) * t, a.X + (b.X - a.X) * t);
            HotelKit.Lathe(m, Panel(-120, 0.5f), up, X, Vector3.Cross(up, X), new[] { (40f, 0f), (40f, 8f), (12f, 12f), (11f, 120f) }, 6, k => k < 2 ? GameBlack : GameChromeDark);
            HotelKit.Orb(m, Panel(-120, 0.5f) + up * 150, 34, new Finish(69, 0.8f), 6, 3);
            GameButton(m, Panel(130, 0.5f), up, 34, GameChrome, GameGlow(c.Lamp2), 6);
        }

        // the glass box: its posts, a rail across the foot of the front pane, its back and left walls inside painted
        foreach (var x in new[] { -CraneHalf + 30, CraneHalf - 30 })
            foreach (var z in new[] { -CraneHalf + 30, CraneFront - 30 })
                HotelKit.HardBox(m, new Vector3(x, (CraneShelf + CraneGlassTop) / 2, z), new Vector3(60, CraneGlassTop - CraneShelf, 60), GameChrome);
        HotelKit.HardBox(m, new Vector3(0, CraneShelf + 25, CraneFront - 30), new Vector3(2 * CraneHalf - 120, 50, 50), GameChrome);
        HotelKit.HardBox(m, new Vector3(CraneHalf - 30, CraneShelf + 25, (CraneFront - CraneHalf) / 2), new Vector3(50, 50, CraneFront + CraneHalf - 120), GameChrome);
        HotelKit.Face(m, c.Inside, Z, new Vector3(-CraneHalf + 30, CraneShelf, -CraneHalf + 20), new Vector3(CraneHalf - 30, CraneShelf, -CraneHalf + 20), new Vector3(CraneHalf - 30, CraneGlassTop, -CraneHalf + 20), new Vector3(-CraneHalf + 30, CraneGlassTop, -CraneHalf + 20));
        HotelKit.Face(m, c.Inside, X, new Vector3(-CraneHalf + 20, CraneShelf, -CraneHalf + 30), new Vector3(-CraneHalf + 20, CraneShelf, CraneFront - 30), new Vector3(-CraneHalf + 20, CraneGlassTop, CraneFront - 30), new Vector3(-CraneHalf + 20, CraneGlassTop, -CraneHalf + 30));
        {
            var back = new GamePlane(new Vector3(0, 0, -CraneHalf + 21.5f), X, Y, Z);
            var left = new GamePlane(new Vector3(-CraneHalf + 21.5f, 0, 0), Z, Y, X);
            GameStar(m, back, c.Lamp, 60, 1560, 190, 6, 0.5f);
            GameStar(m, left, c.Lamp2, -40, 1580, 150, 6, 0.5f);
        }

        // the prize chute: perspex walls round a dark hole in the front-left corner
        GameRect(m, new GamePlane(new Vector3(0, CraneShelf + 1.5f, 0), X, -Z, Y), GameDark, -CraneHalf + 30, -CraneFront + 30, -190, -90);
        var shelf = new GamePlane(new Vector3(0, CraneShelf, 0), X, -Z, Y);
        GameBlade(m, shelf, -CraneHalf + 40, -90, -190, -90, 240, 14, new Finish(172, 0.3f), GameChrome);
        GameBlade(m, shelf, -190, -90, -190, -CraneFront + 40, 240, 14, new Finish(172, 0.3f), GameChrome);

        // the pile: a mound, the prizes on it
        var pile = new Vector3(90, CraneShelf, -90);
        var mound = new (float R, float Y)[] { (340, 0), (270, 60), (150, 110), (0, 130) };
        HotelKit.Lathe(m, pile, Y, X, Z, mound, 8, _ => c.Mound);
        // (a place on the mound: x and z off its middle, how high up it is there)
        Vector3 On(float x, float z)
        {
            var r = MathF.Sqrt(x * x + z * z);
            var h = 0f;
            for (var k = 0; k + 1 < mound.Length; k++)
                if (r <= mound[k].R && r >= mound[k + 1].R) h = mound[k].Y + (mound[k + 1].Y - mound[k].Y) * (mound[k].R - r) / (mound[k].R - mound[k + 1].R);
            if (r < mound[^1].R + 1) h = mound[^1].Y;
            return pile + new Vector3(x, h - 10, z);
        }
        c.Prizes(m, On);

        // the gantry under the header: its rail across, the trolley, the cable, the claw (a hub, three prongs bent in)
        GameBeam(m, new Vector3(-CraneHalf + 60, 1745, -40), new Vector3(CraneHalf - 60, 1745, -40), 34, 30, GameChrome);
        HotelKit.HardBox(m, new Vector3(40, 1715, -40), new Vector3(110, 50, 110), new Finish(c.Lamp2 >= 240 ? 51 : c.Trim.Colour, 0.8f));
        GameBeam(m, new Vector3(40, 1690, -40), new Vector3(40, 1520, -40), 12, 12, GameChromeDark);
        var hub = new Vector3(40, 1450, -40);
        HotelKit.Turned(m, hub, new[] { (34f, 0f), (44f, 24f), (30f, 62f), (12f, 72f), (0f, 74f) }, 6, GameChrome);
        foreach (var deg in new[] { 90f, 210f, 330f })
        {
            var d = new Vector3(MathF.Cos(deg * MathF.PI / 180), 0, MathF.Sin(deg * MathF.PI / 180));
            Vector3 p0 = hub + d * 36 + Y * 10, p1 = hub + d * 110 - Y * 70, p2 = hub + d * 66 - Y * 140;
            HotelKit.Rod(m, p0, p1, 16, GameChrome, 3);
            HotelKit.Rod(m, p1, p2, 16, GameChrome, 3);
        }

        // the header: a box over the glass, its lit face (the machine's picture), lamps chasing round it
        HotelKit.BevelBox(m, new Vector3(0, (CraneGlassTop + CraneTall) / 2, (CraneFront + 30 - CraneHalf) / 2), new Vector3(2 * CraneHalf, CraneTall - CraneGlassTop, CraneFront + 30 + CraneHalf), 30, c.Body);
        var face = new GamePlane(new Vector3(0, 0, CraneFront + 31.5f), X, Y, Z);
        GameRect(m, face, c.Header, -CraneHalf + 40, CraneGlassTop + 30, CraneHalf - 40, CraneTall - 40);
        c.Face(m, face.Up(1.5f));
        for (var k = 0; k < 5; k++)
        {
            var x = -340 + k * 170;
            GameDisc(m, face.Up(1.5f), k % 2 == 0 ? c.Lamp : 246, x, CraneTall - 60, 16, 4, 1, 45);
            GameDisc(m, face.Up(1.5f), k % 2 == 1 ? c.Lamp : 246, x, CraneGlassTop + 50, 16, 4, 1, 45);
        }
        // (its right side lit too, a star on it)
        var side = new GamePlane(new Vector3(CraneHalf + 1.5f, 0, 0), -Z, Y, X);
        GameRect(m, side, c.Header, -CraneFront - 10, CraneGlassTop + 30, CraneHalf - 40, CraneTall - 40);
        GameStar(m, side.Up(1.5f), c.Lamp, 60, (CraneGlassTop + CraneTall) / 2 - 5, 100, 5, 0.45f);
        return GameBody(m, header, c.Name);
    }

    // The plush prizes, each standing at `at` (its foot) turned to face `deg` round from +z: a Grobo (a round body, its head with big ears
    // and its trunk), a rabbibunny (its long ears up), a Dinofly (its wings out), a ball
    private static void GamePlushGrobo(CarMesh m, Vector3 at, float deg, Finish skin, Finish ear) => GamePlush(m, at, deg, () =>
    {
        HotelKit.Orb(m, new Vector3(0, 62, 0), 62, skin, 6, 3);
        HotelKit.Orb(m, new Vector3(0, 158, 6), 52, skin, 6, 3);
        foreach (var s in new[] { -1f, 1f }) GameDisc(m, new GamePlane(new Vector3(0, 0, 4), X, Y, Z), ear, s * 62, 170, 40, 6, 1.1f);
        HotelKit.Rod(m, new Vector3(0, 150, 50), new Vector3(0, 100, 76), 15, skin, 4);
    });
    private static void GamePlushBunny(CarMesh m, Vector3 at, float deg, Finish fur, int inner) => GamePlush(m, at, deg, () =>
    {
        HotelKit.Orb(m, new Vector3(0, 58, 0), 58, fur, 6, 3);
        HotelKit.Orb(m, new Vector3(0, 146, 6), 46, fur, 6, 3);
        foreach (var s in new[] { -1f, 1f })
        {
            HotelKit.Orb(m, new Vector3(s * 24, 230, 0), 22, fur, 4, 3, 2.6f);
            GameFlat(m, new GamePlane(new Vector3(s * 24, 0, 21), X, Y, Z), inner, (-8, 190), (8, 190), (6, 270), (-6, 270));
        }
    });
    private static void GamePlushDinofly(CarMesh m, Vector3 at, float deg, Finish skin, Finish wing) => GamePlush(m, at, deg, () =>
    {
        HotelKit.Orb(m, new Vector3(0, 52, 0), 56, skin, 6, 3, 0.9f);
        HotelKit.Orb(m, new Vector3(0, 118, 40), 38, skin, 6, 3);
        foreach (var s in new[] { -1f, 1f })
            GamePaint(m, new GamePlane(new Vector3(0, 84, 0), X, -Z, Y), wing, (s * 40, 30), (s * 170, -10), (s * 120, -60), (s * 40, -40));
    });
    private static void GamePlush(CarMesh m, Vector3 at, float deg, Action build)
    {
        const float size = 1.4f;
        var r = deg * MathF.PI / 180;
        var z = new Vector3(MathF.Sin(r), 0, MathF.Cos(r));
        GamePlace(m, at, Vector3.Cross(Y, z) * size, Y * size, z * size, build);
    }

    private static GameCraneLook GameCraneGrobo() => new("the GRAB-A-GROBO crane (blue)", new Finish(195, 0.9f), new Finish(102, 0.9f), 108, 245, 242,
        new Finish(193, 0.8f), new Finish(212, 0.6f),
        (m, p) =>
        {
            // a Grobo's face: blue-grey, its big ears, its trunk curling, its eyes
            foreach (var s in new[] { -1f, 1f }) GameDisc(m, p, 199, s * 120, 1975, 74, 8, 1.1f);
            GameDisc(m, p.Up(1.5f), 202, 0, 1960, 92, 10);
            GameRect(m, p.Up(3), 202, -24, 1830, 24, 1900);
            GameFlat(m, p.Up(3), 202, (-24, 1830), (60, 1842), (60, 1868), (24, 1870));
            foreach (var s in new[] { -1f, 1f }) GameDisc(m, p.Up(3), GameWhite, s * 40, 1985, 22, 6);
            foreach (var s in new[] { -1f, 1f }) GameDisc(m, p.Up(4.5f), GameDark, s * 40, 1982, 11, 4);
            foreach (var s in new[] { -1f, 1f }) GameStar(m, p, 241, s * 300, 1960, 64, 5, 0.45f);
        },
        (m, on) =>
        {
            GamePlushGrobo(m, on(-40, -60), 10, new Finish(199, 0.7f), new Finish(196, 0.7f));
            GamePlushGrobo(m, on(210, -230), -30, new Finish(105, 0.6f), new Finish(102, 0.6f));
            GamePlushBunny(m, on(180, 120), -20, new Finish(58, 0.55f), 78);
            GamePlushDinofly(m, on(-120, 170), 30, new Finish(134, 0.8f), new Finish(137, 0.6f));
            foreach (var (x, z, f) in new[] { (100f, 30f, new Finish(70, 0.7f)), (-180f, -230f, new Finish(103, 0.6f)), (300f, 0f, new Finish(166, 0.7f)), (20f, -280f, new Finish(70, 0.7f)), (-230f, 30f, new Finish(166, 0.7f)) })
                HotelKit.Orb(m, on(x, z) + Y * 64, 66, f, 6, 3);
        });

    private static GameCraneLook GameCraneBunny() => new("the GRAB-A-GROBO crane (pink)", new Finish(74, 0.5f), new Finish(57, 0.6f), 79, 1, 175,
        new Finish(210, 0.8f), new Finish(166, 0.6f),
        (m, p) =>
        {
            // a rabbibunny's face: white, its long ears up (pink inside), its pink nose, its eyes
            foreach (var s in new[] { -1f, 1f })
            {
                GameFlat(m, p, 63, (s * 50 - 34, 1990), (s * 50 + 34, 1990), (s * 66 + 24, 2050), (s * 66 - 24, 2050));
                GameFlat(m, p.Up(1.5f), 78, (s * 50 - 16, 1996), (s * 50 + 16, 1996), (s * 64 + 10, 2042), (s * 64 - 10, 2042));
            }
            GameDisc(m, p.Up(3), 63, 0, 1925, 88, 10, 0.9f);
            foreach (var s in new[] { -1f, 1f }) GameDisc(m, p.Up(4.5f), GameDark, s * 36, 1945, 15, 6);
            GameDisc(m, p.Up(4.5f), 76, 0, 1905, 20, 6);
            foreach (var s in new[] { -1f, 1f }) GameStar(m, p, 175, s * 290, 1955, 66, 4, 0.4f);
        },
        (m, on) =>
        {
            GamePlushBunny(m, on(-30, -40), 0, new Finish(58, 0.55f), 78);
            GamePlushBunny(m, on(220, -200), -35, new Finish(37, 0.8f), 76);
            GamePlushGrobo(m, on(170, 140), -25, new Finish(103, 0.6f), new Finish(100, 0.6f));
            GamePlushDinofly(m, on(-140, 160), 40, new Finish(86, 0.7f), new Finish(83, 0.7f));
            foreach (var (x, z, f) in new[] { (110f, 30f, new Finish(197, 0.8f)), (-190f, -220f, new Finish(134, 0.8f)), (310f, 10f, new Finish(56, 0.6f)), (30f, -290f, new Finish(197, 0.8f)), (-240f, 40f, new Finish(209, 0.8f)) })
                HotelKit.Orb(m, on(x, z) + Y * 64, 66, f, 6, 3);
        });

    // =====================================================================================================================================
    // The SPHERO ROLL ball lanes (107-109): one design in three colour schemes, facing +z, x -320..320, z 0 (the target board's back, on
    // the wall) to 4000 (the player's end), on the floor. The lane cabinet: its sides bevelled, speed stripes and the game's ball along
    // them, the lane rising towards the target in polished wood with stripes down its edges, the kicker hump at its end, the ball return
    // gutter down its right side (two balls rolling back in it), the tray at the front with its nine balls, the coin door and the ticket
    // dispenser (a strip of tickets hanging from it) on the front; rails on posts along the lane's upper half each side; the target
    // cabinet: the target sloping up at the lane's end -- its rings 10 to 50 one inside the next, each its own lit colour, the outer ring's
    // lip raised, a dark hole in the middle and the two 100 holes at the top corners -- the back board over it with the score (two digits,
    // as big as the game's pixels need) and chasing lamps along its top, the ball sign on the cabinet's side.
    private const float LaneHalf = 320, LaneLong = 4000, LaneTall = 2280, LaneTarget = 1100;
    private static float LaneTop(float z) => 880 + (1260 - 880) * (LaneLong - z) / (LaneLong - 1000);

    // (Side: the side's art -- two stripes and three balls -- drawn as they are: the side faces east, out of the light, where paint would be
    // its darkest)
    private sealed record GameLaneLook(string Name, Finish Body, Finish Trim, Finish Stripe, int Lamp, int Lamp2, int Board, Finish[] Balls, int[] Side);

    private static Body BuildLane(byte[] header, GameLaneLook c)
    {
        var m = new CarMesh(c.Name, new[] { -1 }) { Limit = 1100 };
        var dark = GameDarker(c.Body);
        // the lane cabinet, open on top, and the target cabinet behind it (open over the target; its back board and top closed)
        GameSlab(m, new[] { new Vector2(1000, 0), new Vector2(LaneLong, 0), new Vector2(LaneLong, LaneTop(LaneLong)), new Vector2(1000, LaneTop(1000)) },
            -LaneHalf, LaneHalf, 30, c.Body, c.Trim, i => i == 1 ? c.Body : null);
        GameSlab(m, new[] { new Vector2(0, 0), new Vector2(LaneTarget, 0), new Vector2(LaneTarget, 1300), new Vector2(450, 1900), new Vector2(450, LaneTall), new Vector2(0, LaneTall) },
            -LaneHalf, LaneHalf, 30, c.Body, c.Trim, i => i is 3 or 4 ? c.Body : null);
        var side = new GamePlane(new Vector3(LaneHalf + 1.5f, 0, 0), Z, Y, X);
        // (the kick plinth dark along the foot; the speed stripes along the side; the ball sign on the target cabinet's side)
        GameRect(m, side, GameBlack, 30, 0, LaneLong - 30, 90);
        GameFlat(m, side, c.Side[0], (1300, 380), (3900, 300), (3900, 420), (1300, 520));
        GameFlat(m, side, c.Side[1], (1700, 600), (3900, 540), (3900, 620), (1700, 700));
        GameDisc(m, side.Up(1.5f), c.Lamp, 3420, 560, 150, 10);
        GameBand(m, side.Up(3), c.Lamp2, 3420, 560, 100, 126, 200, 340, 4);
        GameDisc(m, side.Up(3), 246, 3380, 610, 40, 6);
        GameDisc(m, side, c.Lamp, 560, 1450, 230, 12);
        GameBand(m, side.Up(1.5f), c.Lamp2, 560, 1450, 160, 196, 200, 340, 5);
        GameDisc(m, side.Up(1.5f), 246, 500, 1530, 56, 6);
        foreach (var (y, l) in new[] { (1340f, 180f), (1450f, 250f), (1560f, 180f) })
            GameRect(m, side, c.Lamp2, 820, y - 22, 820 + l, y + 22);
        // (lamps along the target cabinet's sloping edge, balls rolling along the lane cabinet's side)
        for (var k = 0; k < 5; k++)
        {
            var t = (k + 0.5f) / 5;
            GameDisc(m, side, k % 2 == 0 ? c.Lamp : 246, LaneTarget - 40 - (LaneTarget - 490) * t, 1260 + 560 * t, 26, 4);
        }
        foreach (var (z, k) in new[] { (1500f, 2), (2150f, 3), (2800f, 4) })
        {
            GameDisc(m, side, c.Side[k], z, LaneTop(z) - 230, 110, 8);
            GameDisc(m, side.Up(1.5f), 246, z - 34, LaneTop(z) - 196, 30, 6);
        }
        // the inner walls the camera sees over the lane and the target: the west side's
        HotelKit.Face(m, dark, X, new Vector3(-LaneHalf + 30, 700, LaneLong - 300), new Vector3(-LaneHalf + 30, 700, 1000), new Vector3(-LaneHalf + 30, LaneTop(1000), 1000), new Vector3(-LaneHalf + 30, LaneTop(LaneLong - 300), LaneLong - 300));
        HotelKit.Face(m, dark, X, new Vector3(-LaneHalf + 30, 1000, LaneTarget), new Vector3(-LaneHalf + 30, 1000, 470), new Vector3(-LaneHalf + 30, 1880, 470), new Vector3(-LaneHalf + 30, 1300, LaneTarget));

        // the lane: polished wood rising to the target, stripes down its edges; the kicker hump at its end
        var laneU = Vector3.Normalize(new Vector3(0, 220, -2450));
        var lane = new GamePlane(new Vector3(0, 780, 3700), X, laneU, Vector3.Normalize(Vector3.Cross(X, laneU)));
        var laneLong = Vector3.Distance(new Vector3(0, 780, 3700), new Vector3(0, 1000, 1250));
        GameRect(m, lane, new Finish(101, 0.75f), -290, 0, 180, laneLong);
        GameRect(m, lane.Up(1.5f), c.Stripe, -270, 0, -230, laneLong);
        GameRect(m, lane.Up(1.5f), c.Stripe, 120, 0, 160, laneLong);
        {
            var hump = new[] { (1250f, 1000f), (1185f, 1006f), (1130f, 1030f), (1095f, 1068f) };
            m.Light = 0.75f;
            var rows = hump.Select(p => (m.P(0, new Vector3(-290, p.Item2, p.Item1)), m.P(0, new Vector3(180, p.Item2, p.Item1)))).ToArray();
            for (var k = 0; k + 1 < rows.Length; k++)
                m.In(new[] { rows[k].Item1, rows[k].Item2, rows[k + 1].Item2, rows[k + 1].Item1 }, 101, new Vector3(0, 3000, 3000));
        }
        // the gutter down the right: its floor falling to the tray, the wall between it and the lane, two balls rolling back
        var gutterU = Vector3.Normalize(new Vector3(0, 160, -2450));
        var gutter = new GamePlane(new Vector3(0, 720, 3700), X, gutterU, Vector3.Normalize(Vector3.Cross(X, gutterU)));
        GameRect(m, gutter, GameBlack, 196, 0, 290, laneLong);
        GameBlade(m, lane, 188, 0, 188, laneLong, 40, 16, c.Trim);
        foreach (var (b, f) in new[] { (900f, c.Balls[0]), (1700f, c.Balls[1]) }) HotelKit.Orb(m, gutter.At(243, b) + gutter.N * 44, 44, f, 6, 3);

        // the tray at the front, its nine balls
        GameRect(m, new GamePlane(new Vector3(0, 750, 0), X, -Z, Y), GameBlack, -290, -3960, 290, -3700);
        for (var k = 0; k < 9; k++)
            HotelKit.Orb(m, new Vector3(-190 + (k % 3) * 150 + (k / 3 % 2) * 40, 750 + 46, 3760 + (k / 3) * 80), 46, c.Balls[k % c.Balls.Length], 6, 3);

        // the front: a band, the coin door and its lit slot, the ticket dispenser with its lamp and a strip of tickets hanging out
        var front = new GamePlane(new Vector3(0, 0, LaneLong + 1.5f), X, Y, Z);
        GameRect(m, front, c.Stripe, -LaneHalf + 30, 640, LaneHalf - 30, 720);
        Citadel.CitadelProps.ClubFrame(m, new Vector3(-150, 400, LaneLong), 80, 110, new[] { (0f, 10f), (14f, 0f) }, GameSteel, GameSteel);
        GameRect(m, front.Up(10), 74, -175, 420, -125, 490);
        GameRect(m, front.Up(11.5f), GameDark, -154, 430, -146, 480);
        HotelKit.BevelBox(m, new Vector3(150, 420, LaneLong + 40), new Vector3(170, 220, 80), 12, GameChromeDark);
        GameRect(m, front.Up(79), 242, 100, 440, 200, 460);
        GameDisc(m, front.Up(79), c.Lamp, 150, 500, 26, 6);
        HotelKit.Face(m, new Finish(108, 0.3f), Z, new Vector3(110, 300, LaneLong + 84), new Vector3(190, 300, LaneLong + 84), new Vector3(190, 445, LaneLong + 82), new Vector3(110, 445, LaneLong + 82));
        HotelKit.Face(m, new Finish(108, 0.3f), new Vector3(0, -1, 1), new Vector3(110, 300, LaneLong + 84), new Vector3(190, 300, LaneLong + 84), new Vector3(190, 240, LaneLong + 130), new Vector3(110, 240, LaneLong + 130));

        // the rails along the lane's upper half: three posts each side, a rail along their tops and one half way
        foreach (var x in new[] { -LaneHalf + 15, LaneHalf - 15 })
        {
            var posts = new[] { 1200f, 1900f, 2600f };
            foreach (var z in posts) HotelKit.Rod(m, new Vector3(x, LaneTop(z) - 10, z), new Vector3(x, LaneTop(z) + 560, z), 16, GameChrome, 4);
            HotelKit.Rod(m, new Vector3(x, LaneTop(1200) + 560, 1120), new Vector3(x, LaneTop(2600) + 560, 2660), 14, GameChrome, 4);
            HotelKit.Rod(m, new Vector3(x, LaneTop(1200) + 280, 1200), new Vector3(x, LaneTop(2600) + 280, 2600), 12, GameChrome, 4);
        }

        // the target: its slope, the rings one inside the next (each a lamp), the outer ring's lip, the hole; the 100 holes at the corners
        var tU = Vector3.Normalize(new Vector3(0, 720, -610));
        var target = new GamePlane(new Vector3(0, 1060, 1080), X, tU, Vector3.Normalize(Vector3.Cross(X, tU)));
        GameRect(m, target, new Finish(c.Board, 0.5f), -290, 0, 290, 940);
        const float rb = 360;
        foreach (var (r, colour, n, k) in new[] { (262f, 74, 12, 1), (200f, 244, 10, 2), (140f, 142, 10, 3), (88f, 175, 8, 4) })
            GameDisc(m, target.Up(1.5f * k), colour, 0, rb, r, n);
        GameDisc(m, target.Up(7.5f), GameDark, 0, rb, 46, 8);
        HotelKit.Lathe(m, target.At(0, rb), target.N, X, Vector3.Cross(target.N, X), new[] { (274f, 0f), (274f, 50f), (256f, 56f) }, 12, _ => c.Trim);
        foreach (var s in new[] { -1f, 1f })
        {
            GameDisc(m, target.Up(1.5f), 246, s * 200, 790, 70, 8);
            GameDisc(m, target.Up(3), GameDark, s * 200, 790, 44, 6);
        }
        // the back board: the score in big digits on black glass, lamps chasing along its top
        Citadel.CitadelProps.ClubFrame(m, new Vector3(0, 2080, 450), 250, 150, new[] { (0f, 4f), (24f, 14f), (34f, 0f) }, GameChromeDark, GameBlack);
        var board = new GamePlane(new Vector3(0, 0, 455.5f), X, Y, Z);
        GameText(m, board, "80", 40, 0, 1940, c.Lamp);
        for (var k = 0; k < 6; k++) GameDisc(m, new GamePlane(new Vector3(0, LaneTall + 1.5f, 0), X, -Z, Y), k % 2 == 0 ? c.Lamp : 246, -250 + k * 100, -225, 24, 4);
        return GameBody(m, header, c.Name);
    }

    private static GameLaneLook GameLaneSun() => new("the SPHERO ROLL lane (sun)", new Finish(69, 0.8f), new Finish(100, 1), new Finish(103, 0.8f),
        244, 242, 66, new[] { new Finish(103, 0.6f), new Finish(70, 0.7f), new Finish(86, 0.7f) }, new[] { 105, 88, 107, 243, 90 });
    private static GameLaneLook GameLaneSea() => new("the SPHERO ROLL lane (sea)", new Finish(195, 0.9f), GameChrome, new Finish(164, 0.8f),
        175, 159, 194, new[] { new Finish(166, 0.7f), new Finish(199, 0.8f), new Finish(56, 0.6f) }, new[] { 171, 60, 173, 204, 158 });
    private static GameLaneLook GameLaneJungle() => new("the SPHERO ROLL lane (jungle)", new Finish(131, 0.9f), new Finish(102, 0.9f), new Finish(134, 0.8f),
        143, 245, 129, new[] { new Finish(134, 0.8f), new Finish(103, 0.6f), new Finish(117, 0.8f) }, new[] { 139, 106, 141, 244, 125 });

    // =====================================================================================================================================
    // The BU BEAT dance machine (110), facing +z, 1,800 wide and 2,000 deep, its middle over the origin. At the back the screen console
    // (its screen sloping back, arrows rising up it to the targets at its top), a tall speaker either side (woofer and tweeter, a violet
    // ring glowing round the woofer, a light bar down the side), the marquee over all three -- BU BEAT across it in letters as big as the
    // game's pixels need, lamps chasing along its foot; at the front the stage, steel, a cyan strip lit along its edge, the two players'
    // panels on it -- each its four arrows lit pink and blue -- and the safety bar behind each player.
    private const float DanceHalfX = 900, DanceBack = -1000, DanceFront = 1000, DanceTall = 2340;

    // An arrow on a plane: its head and its stem, at (a, b), `size` long, pointing `deg` (0 along +a, 90 along +b)
    private static void GameArrowOn(CarMesh m, GamePlane p, int colour, float a, float b, float size, float deg)
    {
        var r = deg * MathF.PI / 180;
        (float, float) P(float along, float across) => (a + along * MathF.Cos(r) - across * MathF.Sin(r), b + along * MathF.Sin(r) + across * MathF.Cos(r));
        GameFlat(m, p, colour, P(size * 0.5f, 0), P(0, size * 0.5f), P(0, -size * 0.5f));
        GameFlat(m, p, colour, P(0, -size * 0.2f), P(0, size * 0.2f), P(-size * 0.5f, size * 0.2f), P(-size * 0.5f, -size * 0.2f));
    }

    private static Body BuildDance(byte[] header)
    {
        const string name = "the BU BEAT dance machine";
        var m = new CarMesh(name, new[] { -1 }) { Limit = 1100 };
        Finish body = new(209, 0.8f), speaker = new(48, 0.5f), steel = new(52, 0.9f);
        const int glow = 1, pink = 77, blue = 204;

        // the stage: steel, its edges lit cyan, the two players' panels -- arrows lit, the middle dark -- and their safety bars
        HotelKit.BevelBox(m, new Vector3(0, 75, 300), new Vector3(2 * DanceHalfX - 40, 150, 1400), 22, steel);
        GameRect(m, new GamePlane(new Vector3(0, 0, DanceFront + 1.5f), X, Y, Z), 174, -DanceHalfX + 50, 50, DanceHalfX - 50, 90);
        GameRect(m, new GamePlane(new Vector3(DanceHalfX - 18.5f, 0, 0), -Z, Y, X), 174, -950, 50, 350, 90);
        var top = new GamePlane(new Vector3(0, 151.5f, 0), X, -Z, Y);
        foreach (var cx in new[] { -440f, 440f })
        {
            const float pitch = 250, half = 112;
            GameRect(m, top, GameNearBlack, cx - half, -300 - half, cx + half, -300 + half);
            foreach (var (i, j, deg, colour) in new[] { (0, 1, 90f, blue), (0, -1, 270f, blue), (-1, 0, 180f, pink), (1, 0, 0f, pink) })
            {
                float a = cx + i * pitch, b = -300 + j * pitch;
                GameRect(m, top, colour, a - half, b - half, a + half, b + half);
                GameArrowOn(m, top.Up(1.5f), GameWhite, a, b, 170, deg);
            }
            // (the bar behind the player: two posts, the bar across, its arms reaching forward)
            foreach (var s in new[] { -1f, 1f }) HotelKit.Rod(m, new Vector3(cx + s * 380, 140, 800), new Vector3(cx + s * 380, 1060, 800), 24, GameChrome, 4);
            HotelKit.Rod(m, new Vector3(cx - 400, 1040, 800), new Vector3(cx + 400, 1040, 800), 24, GameChrome, 4);
            foreach (var s in new[] { -1f, 1f }) HotelKit.Rod(m, new Vector3(cx + s * 380, 1040, 820), new Vector3(cx + s * 380, 1040, 460), 22, GameChrome, 4);
        }

        // the screen console: its kick panel, its screen sloping back, its top under the marquee
        var profile = new[] { new Vector2(DanceBack, 0), new Vector2(-450, 0), new Vector2(-450, 950), new Vector2(-580, 1800), new Vector2(-580, 1990), new Vector2(DanceBack, 1990) };
        GameSlab(m, profile, -420, 420, 30, body, new Finish(212, 0.9f), i => i switch { 0 => null, 2 => GameBlack, 5 => GameDarker(body), _ => body });
        {
            var kick = new GamePlane(new Vector3(0, 0, -448.5f), X, Y, Z);
            GameFlat(m, kick, glow, (-300, 600), (300, 600), (0, 860));
            GameFlat(m, kick, pink, (-300, 520), (300, 520), (0, 300));
            var u = Vector3.Normalize(new Vector3(0, 850, -130));
            var n = Vector3.Normalize(Vector3.Cross(X, u));
            var screen = new GamePlane(new Vector3(0, 950, -450) + n * 1.5f, X, u, n);
            GameRect(m, screen, 195, -350, 60, 350, 800);
            // (the targets along its top, the arrows rising to them)
            foreach (var (a, deg) in new[] { (-255f, 180f), (-85f, 270f), (85f, 90f), (255f, 0f) })
                GameArrowOn(m, screen.Up(1.5f), 56, a, 700, 130, deg);
            foreach (var (a, b, deg, colour) in new[] { (-255f, 520f, 180f, pink), (-85f, 330f, 270f, blue), (85f, 450f, 90f, blue), (255f, 200f, 0f, pink), (-255f, 160f, 180f, 245) })
                GameArrowOn(m, screen.Up(1.5f), colour, a, b, 130, deg);
        }

        // the speakers: a cabinet each side, its woofer and tweeter, the violet ring round the woofer, a light bar down its side
        foreach (var s in new[] { -1f, 1f })
        {
            const float sz = -560;
            HotelKit.BevelBox(m, new Vector3(s * 650, 990, -780), new Vector3(440, 1980, 440), 30, speaker);
            var c = new Vector3(s * 650, 640, sz);
            GameBand(m, new GamePlane(new Vector3(0, 0, sz + 1.5f), X, Y, Z), glow, c.X, c.Y, 172, 200, 0, 360, 8);
            HotelKit.Lathe(m, c, Z, X, Y, new[] { (172f, 0f), (172f, 18f), (140f, 24f), (66f, 10f), (40f, 34f), (0f, 44f) }, 8, k => k < 2 ? GameChrome : k < 3 ? GameChromeDark : speaker);
            HotelKit.Lathe(m, new Vector3(s * 650, 1360, sz), Z, X, Y, new[] { (74f, 0f), (74f, 14f), (34f, 22f), (0f, 30f) }, 6, k => k < 2 ? GameChrome : GameChromeDark);
            GameRect(m, new GamePlane(new Vector3(s * 871.5f, 0, -780), s > 0 ? -Z : Z, Y, s * X), glow, -60, 160, 60, 1820);
        }

        // the marquee over all: violet lit, BU BEAT across it, lamps chasing along its foot
        HotelKit.BevelBox(m, new Vector3(0, (1990 + DanceTall) / 2, -800), new Vector3(2 * DanceHalfX, DanceTall - 1990, 400), 30, body);
        var face = new GamePlane(new Vector3(0, 0, -598.5f), X, Y, Z);
        GameRect(m, face, glow, -DanceHalfX + 40, 2010, DanceHalfX - 40, DanceTall - 30);
        GameText(m, face.Up(1.5f), "BU BEAT", 40, 0, 2030, 245);
        for (var k = 0; k < 9; k++) GameDisc(m, face.Up(1.5f), k % 2 == 0 ? 245 : 175, -800 + k * 200, 2010, 22, 4);
        var mside = new GamePlane(new Vector3(DanceHalfX + 1.5f, 0, -800), -Z, Y, X);
        GameRect(m, mside, glow, -170, 2020, 170, DanceTall - 40);
        GameStar(m, mside.Up(1.5f), 245, 0, (2020 + DanceTall) / 2 - 10, 130, 5, 0.45f);
        return GameBody(m, header, name);
    }

    // =====================================================================================================================================
    // SWAT-A-MOSQUIBEE (111), facing +z, 1,200 wide and 1,000 deep: a bee-yellow cabinet, black bands round it, its deck sloping up to the
    // back -- navy, five holes in it ringed in steel, two Mosquibees up out of theirs (striped bodies, golden heads, red eyes, antennae),
    // three more ducked, only their crowns and eyes peeking -- a padded bumper along the deck's front, the two padded mallets lying on the
    // deck's corners on their cords; behind, the tower: its score in red on black glass, the lit yellow header with SWAT across it in black,
    // an orange beacon on top; down the side a big Mosquibee flying at a burst.
    private const float SwatHalf = 600, SwatBack = -500, SwatFront = 500, SwatDeckFront = 800, SwatDeckBack = 1000, SwatTower = -160, SwatTall = 1720;

    private static Body BuildSwat(byte[] header)
    {
        const string name = "the SWAT-A-MOSQUIBEE game";
        var m = new CarMesh(name, new[] { -1 }) { Limit = 1100 };
        Finish body = new(103, 0.6f), stripe = new(48, 0.5f), gold = new(105, 0.6f), eye = new(70, 0.5f), pad = new(67, 0.7f);

        var profile = new[] { new Vector2(SwatBack, 0), new Vector2(SwatFront, 0), new Vector2(SwatFront, SwatDeckFront), new Vector2(SwatTower, SwatDeckBack), new Vector2(SwatTower, SwatTall), new Vector2(SwatBack, SwatTall) };
        GameSlab(m, profile, -SwatHalf, SwatHalf, 30, body, new Finish(105, 0.6f), i => i switch { 0 => null, 2 => new Finish(195, 0.9f), 5 => GameDarker(body), _ => body });

        // the front: black bands, the coin door between them, the bumper along the deck's edge
        var front = new GamePlane(new Vector3(0, 0, SwatFront + 1.5f), X, Y, Z);
        GameRect(m, front, GameDark, -SwatHalf + 30, 0, SwatHalf - 30, 90);
        GameRect(m, front, GameDark, -SwatHalf + 30, 560, SwatHalf - 30, 650);
        Citadel.CitadelProps.ClubFrame(m, new Vector3(0, 330, SwatFront), 110, 130, new[] { (0f, 8f), (18f, 0f) }, GameSteel, GameBlack);
        foreach (var a in new[] { -40f, 40f }) GameRect(m, front.Up(10), 243, a - 12, 370, a + 12, 430);
        HotelKit.Rod(m, new Vector3(-SwatHalf + 20, SwatDeckFront + 6, SwatFront + 4), new Vector3(SwatHalf - 20, SwatDeckFront + 6, SwatFront + 4), 34, GameBlack, 4);

        // the deck: (a across, b up the slope from its front edge)
        var u = Vector3.Normalize(new Vector3(0, SwatDeckBack - SwatDeckFront, SwatTower - SwatFront));
        var deck = new GamePlane(new Vector3(0, SwatDeckFront, SwatFront), X, u, Vector3.Normalize(Vector3.Cross(X, u)));
        var holes = new[] { (-330f, 500f, true), (0f, 500f, false), (330f, 500f, false), (-165f, 210f, false), (165f, 210f, true) };
        foreach (var (a, b, up) in holes)
        {
            GameBand(m, deck.Up(1.5f), 52, a, b, 128, 165, 0, 360, 8, light: 0.9f);
            GameDisc(m, deck.Up(1.5f), GameNearBlack, a, b, 128, 8);
            var p = deck.At(a, b);
            if (up)
            {
                // (up: its striped body, its head, its eyes, its antennae, its proboscis)
                HotelKit.Lathe(m, p - Y * 40, Y, X, Z, new[] { (0f, 0f), (82f, 0f), (82f, 50f), (82f, 100f), (82f, 150f), (60f, 175f) }, 8, k => k % 2 == 1 ? stripe : gold);
                var h = p + Y * 230;
                const float r = 108;
                HotelKit.Orb(m, h, r, gold, 8, 4);
                foreach (var s in new[] { -1f, 1f })
                {
                    HotelKit.Orb(m, h + new Vector3(s * 0.48f * r, 0.18f * r, 0.66f * r), 50, eye, 6, 3);
                    HotelKit.Rod(m, h + new Vector3(s * 0.3f * r, 0.85f * r, 0), h + new Vector3(s * 0.95f * r, 2f * r, -0.15f * r), 15, stripe, 3);
                    HotelKit.Orb(m, h + new Vector3(s * 0.95f * r, 2f * r, -0.15f * r), 30, stripe, 5, 2);
                }
                HotelKit.Rod(m, h + new Vector3(0, -0.25f * r, 0.85f * r), h + new Vector3(0, -0.8f * r, 1.6f * r), 18, stripe, 3);
            }
            else
            {
                // (ducked: the crown and the eyes over the rim)
                HotelKit.Turned(m, p - Y * 40, new[] { (100f, 0f), (100f, 50f), (78f, 88f), (40f, 106f), (0f, 110f) }, 8, gold);
                foreach (var s in new[] { -1f, 1f })
                    HotelKit.Orb(m, p + new Vector3(s * 46, 30, 88), 44, eye, 5, 2);
            }
        }

        // the mallets: padded heads across, handles down the slope, cords over the edge to grommets on the front
        foreach (var s in new[] { -1f, 1f })
        {
            var c = deck.At(s * 470, 270) + deck.N * 70;
            HotelKit.Lathe(m, c - X * 95, X, Y, Z, new[] { (0f, 0f), (56f, 0f), (70f, 22f), (70f, 168f), (56f, 190f), (0f, 190f) }, 6, k => k is 0 or 4 ? GameBlack : pad);
            var butt = deck.At(s * 470, 10) + deck.N * 40;
            HotelKit.Rod(m, c, butt, 24, GameBlack, 4);
            var over = new Vector3(s * 470, SwatDeckFront - 40, SwatFront + 40);
            var grommet = new Vector3(s * 450, 610, SwatFront + 2);
            HotelKit.Rod(m, butt, over, 13, GameBlack, 3);
            HotelKit.Rod(m, over, grommet, 13, GameBlack, 3);
            GameDisc(m, front.Up(1.5f), GameChrome, s * 450, 610, 34, 6);
        }

        // the tower: the score on black glass, the header lit yellow, SWAT in black across it, the beacon on top
        var face = new GamePlane(new Vector3(0, 0, SwatTower + 1.5f), X, Y, Z);
        GameRect(m, face, GameNearBlack, -320, SwatDeckBack + 30, 320, 1340);
        GameText(m, face.Up(1.5f), "25", 40, 0, SwatDeckBack + 45, 74);
        GameRect(m, face, 244, -SwatHalf + 30, 1370, SwatHalf - 30, SwatTall - 12);
        GameText(m, face.Up(1.5f), "SWAT", 40, 0, 1395, GameDark);
        HotelKit.Turned(m, new Vector3(0, SwatTall, (SwatTower + SwatBack) / 2), new[] { (70f, 0f), (70f, 20f), (58f, 30f), (58f, 90f), (30f, 120f), (0f, 126f) }, 6, GameGlow(243));

        // the side: a black plinth band, a Mosquibee flying -- its wings, its striped abdomen and stinger, its thorax, head and eye -- at a
        // yellow burst by the tower (unlit, as the side faces the light's back)
        var side = new GamePlane(new Vector3(SwatHalf + 1.5f, 0, 0), -Z, Y, X);
        GameRect(m, side, GameDark, -SwatFront + 30, 30, -SwatBack - 30, 100);
        (float, float)[] Oval(float a, float b, float ra, float rb, float deg, int n)
        {
            var t = deg * MathF.PI / 180;
            return Enumerable.Range(0, n).Select(k =>
            {
                var w = MathF.Tau * k / n;
                float x = ra * MathF.Cos(w), y = rb * MathF.Sin(w);
                return (a + x * MathF.Cos(t) - y * MathF.Sin(t), b + x * MathF.Sin(t) + y * MathF.Cos(t));
            }).ToArray();
        }
        GameFlat(m, side, 190, Oval(-60, 700, 190, 80, 70, 8));
        GameFlat(m, side, 189, Oval(60, 680, 170, 70, 40, 8));
        {
            const float a0 = 120, b0 = 430, ra = 230, rb = 135;
            (float, float) Edge(float t, float s) => (a0 + t * ra, b0 + s * rb * MathF.Sqrt(MathF.Max(0, 1 - t * t)));
            var cuts = new[] { -1f, -0.55f, -0.2f, 0.15f, 0.48f, 0.78f, 1f };
            for (var k = 0; k + 1 < cuts.Length; k++)
            {
                float t0 = cuts[k], t1 = cuts[k + 1], tm = (t0 + t1) / 2;
                GameFlat(m, side, k % 2 == 1 ? GameDark : 108, Edge(t0, -1), Edge(tm, -1), Edge(t1, -1), Edge(t1, 1), Edge(tm, 1), Edge(t0, 1));
            }
            GameFlat(m, side, GameDark, (a0 + ra - 10, b0 + 40), (a0 + ra + 120, b0 - 10), (a0 + ra - 10, b0 - 40));
        }
        GameDisc(m, side, GameDark, -180, 470, 105, 8);
        GameDisc(m, side, 108, -330, 520, 95, 8);
        GameDisc(m, side, 72, -360, 545, 52, 6);
        GameStar(m, side, 245, 330, 1330, 170, 6, 0.5f);
        GameStar(m, side.Up(1.5f), 74, 330, 1330, 80, 6, 0.5f);
        return GameBody(m, header, name);
    }
}

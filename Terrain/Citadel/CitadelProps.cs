using System.Buffers.Binary;
using System.IO;
using System.Linq;
using System.Numerics;
using LBAAssembler.Scenes;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Citadel;

// Chapter 2's props on Citadel Island, made as 3D bodies (the user, 2026-11-06): the old tyre Bob fished out of the harbour for Luc's barrel
// car ("model a round rubber tyre" -- it was a sprite of a wheel that didn't look like one), the customer's umbrella on its hook by the
// Tavern's door ("there's no umbrella there"), and the tin of fishing bait on Mr. Bazoo's counter. Each is a body of the game's static
// prop entity, Prop (entity 17: one body of a single bone, the shop's holomap's, and its animation 0 -- these are single-bone bodies
// too), under a generic number of its own; an actor of that entity with that body shows it (RaceTrackStory.Chapters.cs places them).
internal static partial class CitadelProps
{
    public const int Prop = 17, Tyre = 1, Umbrella = 2, Hook = 3, Bait = 4, Bottle = 5, Plate = 6, Flame = 7, Flame2 = 8, Page = 9, Stool = 10;
    // (the palette's ramps: 48 the greys from black, 56 a steel grey, 18 rust brown, 20 wood, 66 red, 130 green, 76 pink)
    private const int Rubber = 48, Steel = 56, Rust = 18, Wood = 20, Red = 66, Green = 130, Worm = 76, Glass = 164, Cream = 36, FlameOuter = 242, FlameCore = 245, Paper = 44, Ink = 48;
    // (the shop's holomap's body, BODY.HQR 30: its header for the new bodies')
    private const int HeaderBody = 30;

    // The old tyre, lying flat: a round rubber tube (outer radius 240, 160 high) round a rusty steel rim with its hub
    public static Body BuildTyre(byte[] header)
    {
        var m = new CarMesh("the old tyre", new[] { -1 });
        const int Around = 16, Section = 8;
        const float Middle = 180, Across = 62, High = 80;
        m.Light = 0.45f;
        var rings = new int[Around][];
        for (var i = 0; i < Around; i++)
        {
            var a = i * MathF.Tau / Around;
            var (s, c) = (MathF.Sin(a), MathF.Cos(a));
            rings[i] = Enumerable.Range(0, Section).Select(k =>
            {
                var t = k * MathF.Tau / Section;
                var r = Middle + Across * MathF.Cos(t);
                return m.P(0, new Vector3(r * s, High + (High - 4) * MathF.Sin(t), r * c));
            }).ToArray();
        }
        for (var i = 0; i < Around; i++)
        {
            var a = (i + 0.5f) * MathF.Tau / Around;
            var tube = new Vector3(Middle * MathF.Sin(a), High, Middle * MathF.Cos(a));
            var n = (i + 1) % Around;
            for (var k = 0; k < Section; k++)
                m.Out(new[] { rings[i][k], rings[i][(k + 1) % Section], rings[n][(k + 1) % Section], rings[n][k] }, Rubber, tube);
        }
        // the rim: a rusty dish across the hole, a steel hub in its middle
        m.Light = 0.6f;
        var rim = m.Loop(0, new Vector3(0, High + 10, 0), new Vector3(Middle - Across + 8, 0, 0), new Vector3(0, 0, Middle - Across + 8), 12);
        var hub = m.Loop(0, new Vector3(0, High + 30, 0), new Vector3(40, 0, 0), new Vector3(0, 0, 40), 6);
        for (var k = 0; k < 12; k++) m.Both(new[] { rim[k], rim[(k + 1) % 12], m.P(0, new Vector3(0, High + 22, 0)) }, Rust);
        m.Cap(hub, m.P(0, new Vector3(0, High + 50, 0)), Steel, new Vector3(0, High, 0));
        return m.ToBody(header);
    }

    // The hook on the wall (the wall in the y-z plane, at x 0): an oak back plate, raised, its edge sloping to the wall; a brass rosette
    // and a steel peg out of it along +x, turned up at its end, a ball on the elbow and on the tip
    public static Body BuildHook(byte[] header)
    {
        var m = new CarMesh("the umbrella's hook", new[] { -1 });
        FacingX(m, Vector3.Zero, () =>
        {
            ClubRaised(m, Vector3.Zero, 55, 80, 16, 14, OakF, OakWarmF);
            HotelKit.Lathe(m, new Vector3(0, 30, 16), Vector3.UnitZ, Vector3.UnitX, Vector3.UnitY, new[] { (32f, 0f), (32f, 5f), (22f, 11f), (0f, 13f) }, 8, _ => BrassF);
            Tube(m, new[] { new Vector3(0, 30, 24), new Vector3(0, 30, 96), new Vector3(0, 34, 107), new Vector3(0, 44, 110), new Vector3(0, 62, 110) }, 11, SteelF, 6);
            HotelKit.Orb(m, new Vector3(0, 67, 110), 13, BrassF, 6, 4);
            // (the plate's two screws)
            foreach (var y in new[] { -52f, 62f }) HotelKit.Orb(m, new Vector3(0, y, 16), 8, BrassF, 5, 2, 0.5f);
        });
        FitInto(m, x: (0, 123));
        return m.ToBody(header);
    }

    // The customer's umbrella, closed, hanging by its crook from the hook's peg (its origin: the peg's end, at the hook's own origin): the
    // crook over the peg (in the y-z plane, the peg through it), the shaft down, the furled red canopy round it, a steel tip
    public static Body BuildUmbrella(byte[] header)
    {
        var m = new CarMesh("the customer's umbrella", new[] { -1 });
        m.Light = 0.6f;
        // (the crook: a half round over the peg, x 90 -- the peg's end -- from the shaft's top at z +45 to its tip at z -45)
        const float X = 90, Peg = 30;
        var crook = Enumerable.Range(0, 7).Select(k =>
        {
            var a = k * MathF.PI / 6;
            return new Vector3(X, Peg + 45 * MathF.Sin(a), 45 * MathF.Cos(a));
        }).ToArray();
        for (var k = 0; k + 1 < crook.Length; k++) m.Strut(0, crook[k], crook[k + 1], 22, Wood);
        m.Strut(0, crook[^1], crook[^1] - new Vector3(0, 50, 0), 22, Wood);
        var top = new Vector3(X, Peg - 120, 45);
        m.Strut(0, crook[0], top, 22, Wood);
        // the canopy: eight folds round the shaft from under the handle to the tip, fuller a third of the way down
        m.Light = 0.5f;
        var levels = new (float Y, float R)[] { (top.Y, 18), (top.Y - 60, 52), (top.Y - 230, 64), (top.Y - 520, 30) };
        var rings = levels.Select(l => Enumerable.Range(0, 8).Select(k =>
        {
            var a = k * MathF.Tau / 8;
            var r = l.R * (k % 2 == 0 ? 1f : 0.72f);
            return m.P(0, new Vector3(X + r * MathF.Sin(a), l.Y, 45 + r * MathF.Cos(a)));
        }).ToArray()).ToArray();
        for (var j = 0; j + 1 < rings.Length; j++) m.Skin(rings[j], rings[j + 1], _ => Red, new Vector3(X, (levels[j].Y + levels[j + 1].Y) / 2, 45));
        m.Cap(rings[0], m.P(0, top + new Vector3(0, 10, 0)), Red, new Vector3(X, top.Y - 30, 45));
        var tip = m.P(0, new Vector3(X, levels[^1].Y - 90, 45));
        m.Cap(rings[^1], tip, Steel, new Vector3(X, levels[^1].Y + 30, 45));
        return m.ToBody(header);
    }

    // The tin of fishing bait: a steel tin, a rolled bead round its foot and its rim, a green label round it with a cream band; open, dark
    // earth in it and a few pink worms, one over the rim. `height` its height as a
    // part of the counter's tin's (the inventory's is squatter: the user, 2026-11-08, "Its inventory model is too tall")
    public static Body BuildBait(byte[] header) => BuildBait(header, 1);
    public static Body BuildBait(byte[] header, float height)
    {
        var m = new CarMesh("the tin of bait", new[] { -1 });
        float H(float y) => y * height;
        Finish label = new(130, 0.85f), band = new(38, 0.8f), inside = new(49, 0.5f), earth = new(16, 0.7f);
        var tin = new (float R, float Y)[]
        {
            (0, 0), (88, 0), (95, H(5)), (95, H(13)), (91, H(18)), (91, H(34)), (91, H(34)), (91, H(58)), (91, H(58)), (91, H(92)), (91, H(92)),
            (91, H(116)), (91, H(116)), (91, H(132)), (95, H(137)), (95, H(145)), (90, H(150)), (84, H(150)), (84, H(150)), (82, H(126)), (0, H(124)),
        };
        HotelKit.Lathe(m, Vector3.Zero, Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ, tin, 12,
            k => k is 6 or 10 ? label : k == 8 ? band : k == 18 ? inside : k == 19 ? earth : SteelF);
        // the worms: two curled on the earth, one hanging out over the rim
        Tube(m, new[] { new Vector3(-52, H(128), 18), new Vector3(-30, H(134), 34), new Vector3(-4, H(132), 28), new Vector3(8, H(136), 6), new Vector3(-10, H(132), -12) }, 8, PinkF, 5);
        Tube(m, new[] { new Vector3(18, H(130), -40), new Vector3(40, H(136), -24), new Vector3(52, H(132), 2), new Vector3(36, H(130), 22) }, 7, PinkF, 5);
        Tube(m, new[] { new Vector3(30, H(130), 44), new Vector3(50, H(142), 58), new Vector3(62, H(152), 68), new Vector3(72, H(144), 78), new Vector3(74, H(118), 80) }, 7, PinkF, 5);
        FitInto(m, x: (-95, 95), z: (-91, 91));
        return m.ToBody(header);
    }

    // A bottle for the Tralu's bar's round tables (the user, 2026-11-07: the items on the barrels were "more off the top of a barrel than
    // on it" -- one-cell blocks of the grid, each in a corner cell of a barrel two cells across; these stand anywhere on it): a teal
    // glass body, round shoulders, a neck and a cork
    public static Body BuildBottle(byte[] header)
    {
        var m = new CarMesh("a bottle", new[] { -1 });
        m.Light = 0.7f;
        var levels = new (float Y, float R)[] { (0, 62), (170, 66), (215, 46), (240, 24), (300, 22) };
        var rings = levels.Select(l => m.Loop(0, new Vector3(0, l.Y, 0), new Vector3(l.R, 0, 0), new Vector3(0, 0, l.R), 10)).ToArray();
        for (var j = 0; j + 1 < rings.Length; j++) m.Skin(rings[j], rings[j + 1], _ => Glass, new Vector3(0, (levels[j].Y + levels[j + 1].Y) / 2, 0));
        var cork = m.Loop(0, new Vector3(0, 335, 0), new Vector3(20, 0, 0), new Vector3(0, 0, 20), 10);
        m.Skin(rings[^1], cork, _ => Wood, new Vector3(0, 318, 0));
        m.Cap(cork, m.P(0, new Vector3(0, 340, 0)), Wood, new Vector3(0, 300, 0));
        return m.ToBody(header);
    }

    // A plate for the same: a cream dish turned round -- a foot ring under it, its side curving up to a rolled edge, a broad rim with a
    // blue band painted round it, the well sloping down inside to its flat middle
    public static Body BuildPlate(byte[] header)
    {
        var m = new CarMesh("a plate", new[] { -1 });
        Finish glaze = new(38, 0.9f), paint = new(196, 0.8f), well = new(39, 0.8f);
        var dish = new (float R, float Y)[]
        {
            (0, 0), (62, 0), (70, 3), (76, 10), (118, 21), (138, 26), (140, 30), (134, 31), (128, 30), (128, 30), (112, 27), (112, 27),
            (104, 25), (80, 13), (62, 9), (0, 8),
        };
        HotelKit.Lathe(m, Vector3.Zero, Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ, dish, 14, k => k == 9 ? paint : k >= 13 ? well : glaze);
        FitInto(m, x: (-140, 140), y: (0, 30), z: (-140, 140));
        return m.ToBody(header);
    }

    // (the candle's flame and the fires: CitadelProps.Flames)

    // One of the Dean's exam pages lying on the Desert's road (the user, 2026-11-08: the pages were unseen places on the road): a sheet of
    // paper as the wind left it -- two corners curled up, a ripple across it -- its top and its underside each with points of their own
    // (a sheet of two faces on the same points is lit as no face at all: flat); on it a heading, lines of writing that follow its curl,
    // the Dean's red mark in its corner
    public static Body BuildPage(byte[] header)
    {
        var m = new CarMesh("an exam page", new[] { -1 });
        const float W = 230, D = 300;
        const int Nu = 6, Nv = 8;
        // (the sheet's height over the road at (s, t), each 0 to 1 across and along it: the curled corners, the ripple)
        float High(float s, float t)
        {
            float near = MathF.Max(0, 1 - MathF.Sqrt(s * s + t * t) / 0.55f), far = MathF.Max(0, 1 - MathF.Sqrt((1 - s) * (1 - s) + (1 - t) * (1 - t)) / 0.5f);
            return 6 + 40 * near * near + 26 * far * far + 3 * (1 + MathF.Sin(t * 9 + s * 4));
        }
        Vector3 At(float s, float t, float over = 0) => new(-W + 2 * W * s, High(s, t) + over, -D + 2 * D * t);
        foreach (var (over, finish, up) in new[] { (0f, LinenF, true), (-1.5f, new Finish(38, 0.6f), false) })
        {
            m.Light = finish.Light;
            var g = new int[Nu + 1, Nv + 1];
            for (var i = 0; i <= Nu; i++)
                for (var j = 0; j <= Nv; j++)
                    g[i, j] = m.P(0, At((float)i / Nu, (float)j / Nv, over));
            for (var i = 0; i < Nu; i++)
                for (var j = 0; j < Nv; j++)
                {
                    var hs = new[] { g[i, j], g[i + 1, j], g[i + 1, j + 1], g[i, j + 1] };
                    var mid = hs.Aggregate(Vector3.Zero, (a, h) => a + m.At(h)) / 4;
                    m.In(hs, finish.Colour, mid + (up ? Vector3.UnitY : -Vector3.UnitY) * 1000);
                }
        }
        // (the writing: a stroke in short lengths along the sheet, a hair over it)
        void Stroke(float s0, float s1, float t, float thick, Finish f)
        {
            const int Lengths = 4;
            m.Light = f.Light;
            var a = Enumerable.Range(0, Lengths + 1).Select(k => m.P(0, At(s0 + (s1 - s0) * k / Lengths, t, 2))).ToArray();
            var b = Enumerable.Range(0, Lengths + 1).Select(k => m.P(0, At(s0 + (s1 - s0) * k / Lengths, t + thick, 2))).ToArray();
            for (var k = 0; k < Lengths; k++) m.Up(new[] { a[k], a[k + 1], b[k + 1], b[k] }, f.Colour);
        }
        Stroke(0.22f, 0.78f, 0.1f, 0.035f, InkF);
        for (var r = 0; r < 7; r++) Stroke(0.1f, 0.9f - (r % 3) * 0.12f, 0.24f + r * 0.085f, 0.022f, InkF);
        // (the mark: a red ring's four sides, bottom right)
        Finish red = new(68, 0.6f);
        Stroke(0.66f, 0.86f, 0.84f, 0.02f, red); Stroke(0.66f, 0.86f, 0.93f, 0.02f, red);
        Stroke(0.66f, 0.69f, 0.86f, 0.07f, red); Stroke(0.83f, 0.86f, 0.86f, 0.07f, red);
        FitInto(m, y: (6, 46));
        return m.ToBody(header);
    }

    // A stool for the secret chamber (Zoe sits on it: CitadelSpanking.StoolTop high): four turned legs splayed a little, a bead and a
    // ball foot on each, stretchers between them; a bevelled oak seat and on it a red leather cushion, its top the seat's height
    public static Body BuildStool(byte[] header)
    {
        var m = new CarMesh("a stool", new[] { -1 });
        const float Top = CitadelSpanking.StoolTop, Half = 150, Pad = 36, Board = 30;
        float under = Top - Pad - Board;
        // the legs: from under the seat's corners out to the footprint's
        foreach (var (sx, sz) in new[] { (1, 1), (1, -1), (-1, 1), (-1, -1) })
        {
            Vector3 head = new(sx * (Half - 46), under, sz * (Half - 46)), foot = new(sx * (Half - 22), 2, sz * (Half - 22));
            var length = (head - foot).Length();
            TurnedAlong(m, foot, head - foot, new[]
            {
                (0f, 0f), (14f, 0f), (19f, 10f), (19f, 22f), (12f, 34f), (13f, length * 0.3f), (20f, length * 0.36f), (13f, length * 0.42f),
                (16f, length * 0.7f), (22f, length * 0.86f), (22f, length),
            }, 6, _ => OakF);
        }
        // the stretchers: a rod between each pair of legs, a third of the way up
        float sy = under * 0.36f, sr = Half - 22 - (Half - 46 - (Half - 22)) * -0.36f - 2;
        foreach (var (a, b) in new[] { (new Vector3(-1, 0, -1), new Vector3(1, 0, -1)), (new Vector3(1, 0, -1), new Vector3(1, 0, 1)), (new Vector3(1, 0, 1), new Vector3(-1, 0, 1)), (new Vector3(-1, 0, 1), new Vector3(-1, 0, -1)) })
            HotelKit.Rod(m, new Vector3(a.X * sr, sy, a.Z * sr), new Vector3(b.X * sr, sy, b.Z * sr), 9, OakWarmF, 5);
        // the seat's board, its edge chamfered; the cushion over it
        HotelKit.BevelBox(m, new Vector3(0, under + Board / 2, 0), new Vector3(2 * Half, Board, 2 * Half), 10, OakWarmF);
        HotelKit.Cushion(m, new Vector3(0, Top - Pad / 2 - 2, 0), new Vector3(Half - 14, Pad / 2 + 2, Half - 14), 4, new Finish(66, 0.85f), 16, 6);
        FitInto(m, x: (-150, 150), y: (0, 293), z: (-150, 150));
        return m.ToBody(header);
    }

    // Into the game folder: the four bodies at the end of BODY.HQR, each Prop's generic body of its number in RESS.HQR's entity table -- once:
    // where the entity already has that body and it is this, it stays. Lines for the build's log.
    public static List<string> Install(string gameDirectory)
    {
        var bodyPath = Path.Combine(gameDirectory, "BODY.HQR");
        var ressPath = Path.Combine(gameDirectory, "RESS.HQR");
        var bodies = HqrArchive.Open(bodyPath);
        var header = Body.Read(bodies.Read(HeaderBody), 2, allowStatic: true).Header;
        var entity = Lba2EntityTable.Load(gameDirectory)?.Entities.FirstOrDefault(e => e.Id == Prop);
        if (entity is null || !entity.Bodies.Any(b => b.Generic == 0 && b.Body == HeaderBody))
            return new() { $"WARNING: the chapter 2 props: entity {Prop} isn't the game's static prop (BODY.HQR {HeaderBody}) -- not made" };
        var table = HqrArchive.Open(ressPath).Read(44);
        var made = new List<string>();
        foreach (var (generic, name, build) in new (int, string, Func<byte[], Body>)[]
                 { (Tyre, "the old tyre", BuildTyre), (Umbrella, "the umbrella", BuildUmbrella), (Hook, "its hook", BuildHook), (Bait, "the tin of bait", BuildBait), (Bottle, "a bottle", BuildBottle), (Plate, "a plate", BuildPlate), (Flame, "a candle's flame", BuildFlame), (Flame2, "its flicker", BuildFlame2), (Page, "an exam page", BuildPage), (Stool, "a stool", BuildStool),
                   (Seal, "the Sendell seal", BuildSeal), (TapestryRed, "a red tapestry", BuildTapestryRed), (TapestryBlue, "a blue tapestry", BuildTapestryBlue),
                   (Picture, "a picture", BuildPicture), (Rack, "a stand of paddles and whips", BuildRack), (Chair, "a chair", BuildChair), (Shower, "the house's shower", BuildShower), (BathSink, "the house's bathroom sink", BuildBathSink), (Toilet, "the house's toilet", BuildToilet), (CornerBath, "the house's corner bath", BuildCornerBath), (TowelRail, "the house's towel rail", BuildTowelRail), (ToiletRoll, "the house's toilet roll holder", BuildToiletRoll), (BathMat, "the house's bath mat", BuildBathMat), (KitchenRange, "the house's range", BuildKitchenRange), (KitchenRangeLit, "the house's range, its oven lit", BuildKitchenRangeLit), (Dresser, "the house's dresser", BuildDresser), (KitchenChair, "the house's kitchen chair", BuildKitchenChair), (KitchenChairWest, "the house's kitchen chair, facing west", BuildKitchenChair), (BathWindow, "the house's bathroom window, ajar", BuildBathWindow), (BathWaterLow, "the house's corner bath, filling", BuildCornerBathLow), (BathWaterMid, "the house's corner bath, half full", BuildCornerBathMid), (BathWaterFull, "the house's corner bath, full", BuildCornerBathFull), (ShowerDoor, "the house's shower door", BuildShowerDoor), (ToiletFlushing, "the house's toilet, flushing", BuildToiletFlushing), (BathSinkRunning, "the house's sink, running", BuildBathSinkRunning), (ShowerRunning, "the house's shower, running", BuildShowerRunning), (HangingHelmet, "Twinsen's helmet on its stand", BuildHangingHelmet), (Fire, "a fire", BuildFire), (Fire2, "a fire, flickering", BuildFire2), (FireBig, "a big fire", BuildFireBig), (FireBig2, "a big fire", BuildFireBig2), (TissueBin, "a waste paper bin, overflowing", BuildTissueBin), (BoothDrape, "a booth's drawn curtain", BuildBoothDrape), (BoothBody0, "a booth's bench, the hall's first", BuildClubBooth), (BoothBody0 + 1, "a booth's bench, the hall's second", BuildClubBooth), (BoothBody0 + 2, "a booth's bench, the hall's third", BuildClubBooth), (BoothBody0 + 3, "a booth's bench, the hall's fourth", BuildClubBooth), (BoothBody0 + 4, "a booth's bench, the hall's fifth", BuildClubBooth), (TraluEtching, "the Tralu caves' carved darts sums, line 1", h => BuildTraluEtching(h, 0)), (TraluEtching + 1, "the Tralu caves' carved darts sums, line 2", h => BuildTraluEtching(h, 1)), (TraluEtching + 2, "the Tralu caves' carved darts sums, line 3", h => BuildTraluEtching(h, 2)), (DressingTable, "Stella Entities' dressing table", BuildDressingTable), (CostumeRail, "the costume rail", BuildCostumeRail), (FoldingScreen, "the folding screen", BuildFoldingScreen), (Lockers, "the lockers", BuildLockers),
                   (MopFrames[0], "the museum's mop and bucket, standing", h => BuildMop(h, 0)), (MopFrames[1], "the museum's mop and bucket, tipping", h => BuildMop(h, 1)), (MopFrames[2], "the museum's mop and bucket, falling", h => BuildMop(h, 2)), (MopFrames[3], "the museum's mop and bucket, nearly down", h => BuildMop(h, 3)), (MopFrames[4], "the museum's mop, on the button", h => BuildMop(h, 4)),
                   (Boulder, "a boulder", BuildBoulder), (Boulder2, "a smaller boulder", BuildBoulder2), (BikeTwinsen, "Twinsen's bike", BuildBikeTwinsen), (BikeZoe, "Zoe's bike", BuildBikeZoe), (JollyRoger, "a Jolly Roger", BuildJollyRoger), (SmallBoulder, "a small boulder", BuildSmallBoulder), (LiftPlatform, "the lift", BuildLiftPlatform), (QuayLift, "the harbour's sewer lift", BuildQuayLift), (HouseLiftPlatform, "the house's lift", BuildHouseLiftPlatform), (MoonLiftPlatform, "the moon's lift", BuildMoonLiftPlatform), (ClubWall, "Stella Entities' wall", BuildClubWall), (ClubCurb, "Stella Entities' curb", BuildClubCurb), (ClubStage, "Stella Entities' stage", BuildClubStage), (ClubColumn, "the moon's reactor column", BuildClubColumn), (ClubPole, "a dancer's pole", BuildClubPole), (ClubCounter, "Stella Entities' bar", h => BuildClubCounter(h, CounterAt[0].Angle)), (ClubCounter2, "Stella Entities' bar", h => BuildClubCounter(h, CounterAt[1].Angle)), (ClubCounter3, "Stella Entities' bar", h => BuildClubCounter(h, CounterAt[2].Angle)), (ClubShelf, "Stella Entities' bottles", BuildClubShelf), (ClubTable, "Rick's card table", BuildClubTable), (ClubBarStool, "a bar stool", BuildClubBarStool), (ClubFront, "Stella Entities' name and doors", BuildClubFront), (ClubBoard, "Stella Entities' name's board", BuildClubBoard), (ClubSteps, "Stella Entities' steps", BuildClubSteps), (ClubBooth, "a booth's bench", BuildClubBooth), (ChangeMachine, "the change machine", BuildChangeMachine), (WannieGloveProp, "the Wannie's glove", BuildWannieGlove), (CarLift, "a car lift", BuildCarLift), (CarLiftDown, "a car lift, lowered", BuildCarLiftDown), (ClubStar, "a twinkling star", BuildClubStar), (ClubRail, "Stella Entities' stage rail", BuildClubRail), (WingDoorway, "the back rooms' doorway", BuildWingDoorway), (KashTomb, "Kash's tomb", BuildKashTomb), (KashHelmet, "Kash's helmet, on his tomb", BuildKashHelmet), (TombCandle, "a candlestick by Kash's tomb", BuildTombCandle), (RecordSlate, "a slate of the speedrun records by Kash's tomb", BuildRecordSlate), (CarFerry, "the car ferry", BuildCarFerry), (CarFerryTall, "the car ferry, at the Desert's quay", BuildCarFerryTall), (GiantTaxi, "the giant taxi", h => BuildGiantTaxi(h, gameDirectory)), (ClubStarDim, "a twinkling star, dim", BuildClubStarDim), (Dartboard, "the Tavern's dartboard", BuildDartboard), (DartScoreBoard, "the Tavern's darts blackboard", BuildDartScoreBoard), (DartOche, "the Tavern's oche", BuildDartOche), (ChainLink, "a chain's link", BuildChainLink), (PinHelmet, "a pin's helmet", BuildPinHelmet), (SpheroBall, "a Sphero, curled up", h => BuildSpheroBall(h, gameDirectory)), (SpheroRed, "a red Sphero, curled up", h => BuildSpheroBall(h, gameDirectory, 4)), (SpheroBlue, "a blue Sphero, curled up", h => BuildSpheroBall(h, gameDirectory, 12)), (SpheroGreen, "a green Sphero, curled up", h => BuildSpheroBall(h, gameDirectory, 8)), (SpheroGold, "a gold Sphero, curled up", h => BuildSpheroBall(h, gameDirectory, 6)), (PokerTable, "the poker table", BuildPokerTable), (BarFront, "the alley's bar, its front", BuildBarFront), (BarWest, "the alley's bar, its west arm", BuildBarWest), (BarEast, "the alley's bar, its east arm", BuildBarEast), (BarShelf, "the alley's bottles", BuildBarShelf), (PoolTable, "the alley's pool table", BuildPoolTable), (PoolCue, "a cue", BuildPoolCue), (PoolCueLaid, "the pool player's cue", BuildPoolCueLaid), (PoolWhite, "the pool table's white ball", h => BuildPoolBall(h, 3 * 16 + 14)), (PoolRed, "a pool ball in play", h => BuildPoolBall(h, 4 * 16 + 7)), (NeonPin, "the alley's neon pin", BuildNeonPin), (NeonBar, "the neon BAR", BuildNeonBar), (HangingLamp, "a hanging lamp", BuildHangingLamp), (LaneLamps, "the lamps over the lanes", BuildLaneLamps), (BowlSlot, "the alley's fruit machine", BuildBowlSlot), (Scoreboard, "a lane's scoreboard", BuildScoreboard), (Keg, "a keg", BuildKeg), (Crate, "a crate", BuildCrate), (BallReturn, "a ball return", BuildBallReturn), (LeverUp, "the giant lever", BuildLeverUp), (LeverDown, "the giant lever, pulled", BuildLeverDown), (PoolWater, "the hotel pool's water", BuildPoolWater), (DivingBoard, "the diving board", BuildDivingBoard), (PoolLadder, "the hotel pool's ladder", BuildPoolLadder), (BoardStep, "the diving board's step", BuildBoardStep), (RailScope, "the lighthouse's telescope", BuildRailScope), (Footprints, "the thief's painted footprints", BuildFootprints), (LiftRailBack, "the lift's rail", BuildLiftRailBack), (LiftRailLeft, "the lift's rail", BuildLiftRailLeft), (LiftRailRight, "the lift's rail", BuildLiftRailRight),
                   (CurtainLeft, "a curtain", BuildCurtainLeft), (CurtainRight, "a curtain", BuildCurtainRight) }
                 .Concat(PictureBodies())
                 .Concat(StopBodies())
                 .Concat(OfficeBodies())
                 .Concat(FoldedBodies())
                 .Concat(CycleShopBodies())
                 .Concat(Enumerable.Range(0, BayeuxParts).Select(k => (Bayeux + k, $"the Bayeux hanging's part {k + 1}", (Func<byte[], Body>)(h => BuildBayeux(h, k))))))
        {
            var body = build(header);
            var bytes = body.Write();
            var count = HqrArchive.CountEntries(bodyPath);
            var have = entity.Bodies.Where(b => b.Generic == generic).Select(b => (int?)b.Body).FirstOrDefault();
            int index;
            if (have is { } h && h < count && HqrArchive.Open(bodyPath).Read(h).AsSpan().SequenceEqual(bytes)) index = h;
            else
            {
                File.WriteAllBytes(bodyPath, HqrWriter.AppendEntry(File.ReadAllBytes(bodyPath), HqrWriter.StoredEntry(bytes)));
                index = count;
            }
            table = (BoxOf(generic) ?? CycleShopBox(generic, body)) is { } box ? WithBodyBox(table, Prop, generic, index, box) : RaceTrackBaldinoCar.WithBody(table, Prop, generic, index);
            made.Add($"{name} BODY.HQR {index} (body {generic})");
        }
        File.WriteAllBytes(ressPath, HqrWriter.ReplaceEntry(File.ReadAllBytes(ressPath), 44, HqrWriter.StoredEntry(table)));
        return new() { $"chapter 2's props, entity {Prop}'s bodies: {string.Join(", ", made)}" };
    }

    // A feature's props on an entity of their own (the user, 2026-11-24: "let's start with more entities"): entity 17's body numbers are
    // all but used up, and builds of different islands gave it bodies under numbers of their own -- the Imperial Hotel's 229-244 overwrote
    // the velodrome's. A new entity at the entity table's end, like entity 17 -- or the one this build gave the feature already, known by its
    // first body's bytes -- its bodies under the feature's own numbers, each with its box if it has one. Its number (-1: not made) and a line
    // for the build's log. The feature's actors take that entity (SceneActorModel.Entity).
    // (`lookOnly`: the entity this build gave the feature, if it has one -- nothing made: -1 without)
    public static (int Entity, string Log) InstallOwn(string gameDirectory, string what, IEnumerable<(int Generic, string Name, Func<byte[], Body> Build, short[]? Box)> bodies, bool lookOnly = false)
    {
        var bodyPath = Path.Combine(gameDirectory, "BODY.HQR");
        var ressPath = Path.Combine(gameDirectory, "RESS.HQR");
        if (!File.Exists(bodyPath) || !File.Exists(ressPath)) return (-1, $"WARNING: {what}: no BODY.HQR or RESS.HQR -- not made");
        var header = Body.Read(HqrArchive.Open(bodyPath).Read(HeaderBody), 2, allowStatic: true).Header;
        var table = HqrArchive.Open(ressPath).Read(44);
        var entities = Lba2EntityTable.Parse(table).Entities;
        if (entities.All(e => e.Id != Prop)) return (-1, $"WARNING: {what}: no prop entity {Prop} to make its entity like -- not made");
        // (each feature's bodies built once a run: asked for again -- by the scenes that place them, before or after the feature's own
        // install -- only the entity table is looked at)
        if (!ownBuilt.TryGetValue(what, out var built))
        {
            var all = bodies.ToList();
            // (two bodies under one number: the first one's box for both -- the barley field's gate had the number of its doorway's north stop,
            // and nobody got out of the field: the full playthrough, 2026-12-24)
            if (all.GroupBy(b => b.Generic).FirstOrDefault(g => g.Count() > 1) is { } twice)
                throw new InvalidOperationException($"{what}: body number {twice.Key} twice: {string.Join(", ", twice.Select(b => b.Name))}");
            ownBuilt[what] = built = all.Select(b => (b.Generic, b.Name, Bytes: b.Build(header).Write(), b.Box)).ToList();
        }
        if (built.Count == 0) return (-1, $"{what}: no bodies");
        var archive = HqrArchive.Open(bodyPath);
        var count = HqrArchive.CountEntries(bodyPath);
        bool Same(int index, byte[] bytes) => index >= 0 && index < count && archive.Read(index).AsSpan().SequenceEqual(bytes);
        var entity = -1;
        foreach (var e in entities.Where(e => e.Id > Prop))
            if (e.Bodies.FirstOrDefault(b => b.Generic == built[0].Generic) is { } first && Same(first.Body, built[0].Bytes)) { entity = e.Id; break; }
        var made = entity < 0;
        if (lookOnly) return (entity, made ? $"{what}: not in this build" : $"{what}: entity {entity}");
        if (made) (table, entity) = RaceTrackCharacterCars.WithEntityLike(table, Prop);
        var have = Lba2EntityTable.Parse(table).Entities.First(e => e.Id == entity).Bodies.GroupBy(b => b.Generic).ToDictionary(g => g.Key, g => g.First().Body);
        var bodyFile = File.ReadAllBytes(bodyPath);
        int next = count, added = 0;
        // (the new bodies appended together after the loop: one at a time, each copied the whole of BODY.HQR)
        var appended = new List<byte[]>();
        foreach (var (generic, _, bytes, box) in built)
        {
            int index;
            if (have.TryGetValue(generic, out var h) && Same(h, bytes)) index = h;
            else { appended.Add(HqrWriter.StoredEntry(bytes)); index = next++; added++; }
            table = box is { } b ? WithBodyBox(table, entity, generic, index, b) : RaceTrackBaldinoCar.WithBody(table, entity, generic, index);
        }
        if (added > 0) File.WriteAllBytes(bodyPath, HqrWriter.AppendEntries(bodyFile, appended));
        HqrWriter.ReplaceInFile(ressPath, 44, table);
        return (entity, $"{what}: entity {entity} ({(made ? "new" : "this build's already")}), its bodies {string.Join(", ", built.Select(b => b.Generic))}" +
                        $" -- {added} new in BODY.HQR");
    }
    private static readonly Dictionary<string, List<(int Generic, string Name, byte[] Bytes, short[]? Box)>> ownBuilt = new();

    // A scene's actors of entity 17 whose body is one of a feature's onto its own entity (InstallOwn): the props placed with
    // CitadelProps.Actor, the prop entity's, before the feature had an entity of its own. How many moved.
    public static int OwnActors(SceneModel model, int entity, IReadOnlyCollection<int> generics)
    {
        if (entity < 0) return 0;
        var moved = 0;
        foreach (var a in model.Actors)
            if (a.Entity == Prop && generics.Contains(a.Body & 0xFF)) { a.Entity = entity; moved++; }
        return moved;
    }

    // The props whose box isn't the one their body's extent makes: the lift's platform (not its rails), the rugs' tiles (CitadelProps.Rugs)
    private static short[]? BoxOf(int generic) =>
        StopBox(generic) ?? LiftBox(generic) ?? RugTileBox(generic) ?? BeastTileBox(generic) ??BathMatBox(generic) ?? ClubBox(generic) ?? PoolBox(generic) ?? BarBox(generic) ?? MopBox(generic) ?? DressingBox(generic) ?? FerryBox(generic) ?? GiantTaxiBox(generic) ?? KashBox(generic) ?? HotelProps.Box(generic) ?? (generic == MonkStatuette.Generic ? MonkStatuette.Box : null);

    // An entity's body record with its own box (the engine's ZV: F_BODY, the generic, the record's size, the body's number, "has
    // actions", F_ZV and the box's six values) in place of the one the body's own extent makes -- the chamber's lift: its rail and chains
    // over it, its box only the platform, so Twinsen stands on it, not in it, pushed off
    internal static byte[] WithBodyBox(byte[] table, int entity, int generic, int bodyIndex, short[] box)
    {
        table = RaceTrackBaldinoCar.WithBody(table, entity, generic, bodyIndex);
        var start = BinaryPrimitives.ReadInt32LittleEndian(table.AsSpan(entity * 4));
        var end = BinaryPrimitives.ReadInt32LittleEndian(table.AsSpan((entity + 1) * 4));
        for (var p = start; p < end && table[p] != 255; p += table[p] == 3 ? 3 + table[p + 3] : 2 + table[p + 2])
        {
            if (table[p] != 1 || table[p + 1] != generic) continue;
            var record = new byte[19];
            record[0] = 1; record[1] = (byte)generic; record[2] = 17; record[3] = (byte)bodyIndex; record[4] = (byte)(bodyIndex >> 8);
            record[5] = 1; record[6] = 14;
            for (var k = 0; k < 6; k++) BinaryPrimitives.WriteInt16LittleEndian(record.AsSpan(7 + k * 2), box[k]);
            return Lba2EntityTable.Splice(table, entity, p, 2 + table[p + 2], record);
        }
        return table;
    }

    // A prop of these in a scene at (x, y, z) (scene units) turned `beta`: no collisions with anyone, no shadow (as the shop's holomap on its
    // counter), no scripts of its own yet; `settles`: it falls onto whatever is under it (the bricks' and the ground's: CHECK_BRICK_COL |
    // OBJ_FALLABLE) -- placed a little above where it lies, as the island's ground under the harbour's quay isn't the quay's paving
    public static SceneActorModel Actor(int generic, int x, int y, int z, int beta = 0, bool settles = false)
    {
        var a = SceneOps.BlankActor(SceneGame.Lba2, x, y, z, Prop);
        // (a scene's actor keeps its body's number in a signed byte: the props past 127 stored as the engine reads them back, 128-255)
        a.Body = generic > 127 ? (sbyte)generic : generic; a.Beta = beta; a.Flags = settles ? 0x1802u : 0x1000u; a.Armor = 51; a.LifePoints = -1; a.CoulObj = RaceTrackStory.DefaultVoice;
        return a;
    }
}

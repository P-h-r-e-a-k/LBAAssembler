using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.DottieCave;

// Dottie's caves' own bodies (the coffee flask hunt's last stops: the islet across from the Hacienda, scene 73, and its two caves, 183 and
// 184 -- DottieCaves places them; RaceTrackStory.DottieIslet the islet's), on an entity of their own (CitadelProps.InstallOwn). Each stands on
// the floor at its origin, its front towards +z; a wall piece's back on z 0. Modelled with faces of their own corners where they are hard and
// shared corners where they are round (HotelKit), so the game's light shows their edges and their curves:
//   - Wedge: the red-painted wedge holding the islet's rock fall up -- a timber wedge, its paint worn at the edges, a rope loop at its butt;
//   - ValveMild / ValveMedium / ValveStrong: a standpipe of Dottie's valve wall -- an iron pipe up from a flange in the floor, a gate valve's
//     body, its stem, an elbow back into the rock; a brass tag on its front with one, two or three coffee beans, a band of the brew's colour
//     round its pipe (cream, roast, near black);
//   - Wheel: a valve's handwheel, red, four spokes and a crank knob on its rim (so its turning shows), level on top of its stem;
//   - Boiler: Dottie's percolator -- a copper boiler on iron legs, a glass knob on its dome, a pressure gauge, the three valves' pipes out
//     of the rock into its side, a fat pipe up and over towards the grate's works, a tap with a tin cup on a hook;
//   - NoteBoard: the painted note on the valve wall -- a weathered board in a bevelled frame, lines of her writing, a steaming cup;
//   - Grate: the iron grate across the camp's doorway -- bars, cross bands, spikes at its foot, hung on its west post (GrateOpen: the
//     same swung open);
//   - DoorFrame: the doorway's timber frame and Dottie's sign over it ("PIT STOP", a cup between chequered flags);
//   - Lantern: a hurricane lantern hung from a crook on a post, its glass glowing;
//   - Crates: two coffee crates, one on the other, stencilled; Barrel: a cooper's barrel, its hoops;
//   - SpireTall / SpireLow: clusters of sandstone stalagmites;
//   - (the camp's, DottieCaveProps.Camp.cs) Chest shut, half open and open; MapTable; CampChair; Gramophone; Stove; Cot; Bunting;
//     Poster; Cans (jerry cans and a spare tyre).
internal static partial class DottieCaveProps
{
    private const string What = "Dottie's caves (the coffee flask hunt)";
    public const int Wedge = 1, ValveMild = 2, ValveMedium = 3, ValveStrong = 4, Wheel = 5, Boiler = 6, NoteBoard = 7, Grate = 8, DoorFrame = 9,
        Lantern = 10, Crates = 11, Barrel = 12, SpireTall = 13, SpireLow = 14, GrateOpen = 15,
        ChestClosed = 20, ChestHalf = 21, ChestOpen = 22, MapTable = 23, CampChair = 24, Gramophone = 25, Stove = 26, Cot = 27, Bunting = 28,
        Poster = 29, Cans = 30;
    // (where a handwheel sits over its stand's origin; how tall and how wide the grate is)
    public const int WheelY = 960, GrateHigh = 2150, GrateWide = 1110;
    private const int BodyMax = 1900;

    private static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;
    private static Vector3 V(float x, float y, float z) => new(x, y, z);

    // (the interiors' palette, RESS 42: 1 browns, 2 tans to cream, 3 greys, 4 reds, 5 rust to orange, 6 olive-golds, 7 olives, 8 greens,
    // 11 grey-blues, 12 blues, 14 warm greys; a finish's light runs its colour up to light x 9 steps of its ramp)
    private static readonly Finish Wood = new(1 * 16 + 6, 0.9f), WoodDark = new(1 * 16 + 3, 0.8f), WoodPale = new(2 * 16 + 4, 0.9f),
        Iron = new(3 * 16 + 2, 0.6f), IronPale = new(3 * 16 + 5, 0.7f), Red = new(4 * 16 + 4, 0.8f), RedDark = new(4 * 16 + 2, 0.8f),
        Copper = new(5 * 16 + 5, 0.9f), CopperDark = new(5 * 16 + 3, 0.8f), Brass = new(6 * 16 + 6, 0.9f), BrassDark = new(6 * 16 + 4, 0.8f),
        SandDark = new(14 * 16 + 4, 0.9f), Stone = new(14 * 16 + 5, 0.9f), StoneDark = new(14 * 16 + 3, 0.8f),
        Rope = new(6 * 16 + 5, 0.7f), Paper = new(2 * 16 + 8, 0.6f), Canvas = new(7 * 16 + 5, 0.9f), CanvasDark = new(7 * 16 + 3, 0.8f),
        Tin = new(8 * 16 + 4, 0.8f), TinDark = new(8 * 16 + 2, 0.8f), Cream = new(2 * 16 + 7, 0.7f), Roast = new(5 * 16 + 4, 0.8f),
        Black = new(3 * 16 + 0, 0.4f), Blanket = new(4 * 16 + 3, 0.8f), Enamel = new(12 * 16 + 5, 0.8f), Glass = new(11 * 16 + 9, 0.6f);
    private const int Glow = 15 * 16 + 4, GlowHot = 15 * 16 + 5, GlowWarm = 6 * 16 + 14, Ink = 1 * 16 + 1, Bean = 1 * 16 + 4, PaintRed = 4 * 16 + 8,
        PaintWhite = 3 * 16 + 14, PaintBlack = 3 * 16 + 1;

    internal static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> AllBodies =>
        new (int, string, Func<byte[], Body>)[]
        {
            (Wedge, "the red-painted wedge in the islet's rock fall", BuildWedge),
            (ValveMild, "Dottie's valve stand, Mild", h => BuildValve(h, 1)),
            (ValveMedium, "Dottie's valve stand, Medium", h => BuildValve(h, 2)),
            (ValveStrong, "Dottie's valve stand, Strong", h => BuildValve(h, 3)),
            (Wheel, "a valve's handwheel", BuildWheel),
            (Boiler, "Dottie's percolator boiler", BuildBoiler),
            (NoteBoard, "Dottie's painted note on the valve wall", BuildNoteBoard),
            (Grate, "the iron grate to Dottie's camp", BuildGrate),
            (GrateOpen, "the iron grate to Dottie's camp, open", BuildGrate),
            (DoorFrame, "the camp doorway's frame and Dottie's sign", BuildDoorFrame),
            (Lantern, "a hurricane lantern on its post", BuildLantern),
            (Crates, "two coffee crates", BuildCrates),
            (Barrel, "a barrel", BuildBarrel),
            (SpireTall, "sandstone stalagmites", h => BuildSpires(h, 1)),
            (SpireLow, "sandstone stalagmites, low", h => BuildSpires(h, 2)),
            (ChestClosed, "Dottie's tin chest, shut", h => BuildChest(h, 0)),
            (ChestHalf, "Dottie's tin chest, opening", h => BuildChest(h, 1)),
            (ChestOpen, "Dottie's tin chest, open and empty", h => BuildChest(h, 2)),
            (MapTable, "Dottie's map table", BuildMapTable),
            (CampChair, "Dottie's camp chair", BuildCampChair),
            (Gramophone, "Dottie's gramophone on its crate", BuildGramophone),
            (Stove, "Dottie's camp stove and coffee pot", BuildStove),
            (Cot, "Dottie's camp bed", BuildCot),
            (Bunting, "rally pennants", BuildBunting),
            (Poster, "a rally poster", BuildPoster),
            (Cans, "jerry cans and a spare tyre", BuildCans),
        }.Select(b => (b.Item1, b.Item2, (Func<byte[], Body>)(h => { try { return b.Item3(h); } catch (Exception e) { throw new System.IO.InvalidDataException($"{b.Item2}: {e.Message}"); } })));

    private static IEnumerable<(int, string, Func<byte[], Body>, short[]?)> Own => AllBodies.Select(b => (b.Generic, b.Name, b.Build, Box(b.Generic)));
    public static List<string> Install(string gameDirectory) => new() { Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own).Log };
    public static int Entity(string gameDirectory) => Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own).Entity;

    // The boxes they stand in (the engine never turns a box with its actor: square ones for what is placed turned)
    public static short[]? Box(int generic) => generic switch
    {
        Wedge => new short[] { -170, 0, -320, 170, 240, 300 },
        ValveMild or ValveMedium or ValveStrong => new short[] { -200, 0, -300, 200, 1000, 200 },
        Wheel => new short[] { -60, -40, -60, 60, 140, 60 },
        Boiler => new short[] { -460, 0, -420, 460, 1700, 420 },
        NoteBoard => new short[] { -480, 1050, 0, 480, 1750, 60 },
        Grate => new short[] { 0, 0, -70, GrateWide, GrateHigh, 70 },
        GrateOpen => new short[] { -70, 0, 0, 70, GrateHigh, GrateWide },
        DoorFrame => new short[] { -720, 0, 0, -540, 2500, 160 },        // (its west post: its east post and the opening stay clear)
        Lantern => new short[] { -140, 0, -140, 140, 1700, 140 },
        Crates => new short[] { -380, 0, -360, 380, 900, 360 },
        Barrel => new short[] { -250, 0, -250, 250, 640, 250 },
        SpireTall => new short[] { -340, 0, -340, 340, 1500, 340 },
        SpireLow => new short[] { -300, 0, -300, 300, 700, 300 },
        ChestClosed or ChestHalf or ChestOpen => new short[] { -470, 0, -300, 470, 560, 300 },
        MapTable => new short[] { -720, 0, -440, 720, 760, 440 },
        CampChair => new short[] { -290, 0, -290, 290, 900, 290 },
        Gramophone => new short[] { -300, 0, -300, 300, 1100, 300 },
        Stove => new short[] { -340, 0, -300, 340, 900, 300 },
        Cot => new short[] { -1000, 0, -380, 1000, 480, 380 },
        Bunting => new short[] { -1100, 1400, 0, 1100, 1900, 40 },
        Poster => new short[] { -420, 1000, 0, 420, 1900, 50 },
        Cans => new short[] { -520, 0, -300, 520, 620, 300 },
        _ => null,
    };

    private static CarMesh Mesh(string name) => new(name, new[] { -1 }) { Limit = BodyMax };

    // a disc standing (or lying) facing `n` (u its across, v its up), lit or in its colour as it is
    private static void Plate(CarMesh m, Vector3 c, Vector3 n, Vector3 u, Vector3 v, float r, int sides, Finish? f, int unlit = 0, float squash = 1)
    {
        for (var k = 0; k < sides; k++)
        {
            float a0 = k * MathF.Tau / sides, a1 = (k + 1) * MathF.Tau / sides;
            Vector3 p0 = c + (u * MathF.Cos(a0) + v * squash * MathF.Sin(a0)) * r, p1 = c + (u * MathF.Cos(a1) + v * squash * MathF.Sin(a1)) * r;
            if (f is { } finish) HotelKit.Face(m, finish, n, c, p0, p1); else HotelKit.Unlit(m, unlit, n, c, p0, p1);
        }
    }
    // a flat strip of paint on a face (a line of writing, a stripe): from a to b, `w` wide, facing n, `lift` off the face
    private static void Stroke(CarMesh m, int colour, Vector3 n, Vector3 a, Vector3 b, float w, float lift = 3)
    {
        var d = Vector3.Normalize(b - a);
        var s = Vector3.Normalize(Vector3.Cross(n, d)) * (w / 2);
        HotelKit.Unlit(m, colour, n, a - s + n * lift, b - s + n * lift, b + s + n * lift, a + s + n * lift);
    }
    // a coffee bean, painted on a face: an oval of `r`, its crease down the middle
    private static void BeanAt(CarMesh m, Vector3 c, Vector3 n, Vector3 u, Vector3 v, float r)
    {
        Plate(m, c + n * 3, n, u * 0.7f, v, r, 8, null, Bean);
        Stroke(m, Ink, n, c - v * (r * 0.8f), c + v * (r * 0.8f), r * 0.18f, 5);
    }

    // ---- the wedge: lying on the ground, its butt towards -z (out of the rocks, at whoever comes), its point into them (+z)
    private static Body BuildWedge(byte[] header)
    {
        var m = Mesh("the red-painted wedge");
        // its sloping top and its sides: the top falls from 230 at the butt to 30 at the point, the underside flat on the ground
        float w = 150, butt = -280, tip = 280, hb = 230, ht = 30;
        var top = Vector3.Normalize(V(0, 1, (hb - ht) / (tip - butt)));
        HotelKit.Face(m, Red, top, V(-w, hb, butt), V(w, hb, butt), V(w * 0.8f, ht, tip), V(-w * 0.8f, ht, tip));
        foreach (var s in new[] { -1f, 1f })
            HotelKit.Face(m, RedDark, X * s, V(s * w, 0, butt), V(s * w, hb, butt), V(s * w * 0.8f, ht, tip), V(s * w * 0.8f, 0, tip));
        // the butt: bare timber, hammered -- its end grain darker inside a rim
        HotelKit.Face(m, Wood, -Z, V(-w, 0, butt), V(w, 0, butt), V(w, hb, butt), V(-w, hb, butt));
        HotelKit.Face(m, WoodDark, -Z, V(-w + 30, 30, butt - 3), V(w - 30, 30, butt - 3), V(w - 30, hb - 30, butt - 3), V(-w + 30, hb - 30, butt - 3));
        HotelKit.Face(m, Red, Z, V(-w * 0.8f, 0, tip), V(w * 0.8f, 0, tip), V(w * 0.8f, ht, tip), V(-w * 0.8f, ht, tip));
        // (the paint worn off its top's edges: bare wood along them) and a white band painted across it
        foreach (var s in new[] { -1f, 1f })
            Stroke(m, 1 * 16 + 9, top, V(s * (w - 14), hb - (hb - ht) * 10 / (tip - butt), butt + 10), V(s * (w * 0.8f - 12), ht + (hb - ht) * 20 / (tip - butt), tip - 20), 18);
        Stroke(m, PaintWhite, top, V(-w + 20, hb - (hb - ht) * 80 / (tip - butt), butt + 80), V(w - 20, hb - (hb - ht) * 80 / (tip - butt), butt + 80), 46);
        // the rope through its butt: a knot and a loop hanging out at whoever pulls it
        HotelKit.Orb(m, V(0, 150, butt - 40), 40, Rope, 6, 3);
        for (var k = 0; k < 8; k++)
        {
            float a0 = k * MathF.PI / 7, a1 = (k + 1) * MathF.PI / 7;
            HotelKit.Rod(m, V(100 * MathF.Cos(a0), 150 - 100 * MathF.Sin(a0), butt - 40 - 60 * MathF.Sin(a0)), V(100 * MathF.Cos(a1), 150 - 100 * MathF.Sin(a1), butt - 40 - 60 * MathF.Sin(a1)), 16, Rope, 5);
        }
        return m.ToBody(header);
    }

    // ---- a valve stand: its pipe up from the floor to the valve, its stem (the wheel on top: Wheel, WheelY up), an elbow back into the rock
    // (-z); its tag: `beans` coffee beans on brass, its band the brew's colour
    private static Body BuildValve(byte[] header, int beans)
    {
        var m = Mesh("a valve stand");
        var band = beans == 1 ? Cream : beans == 2 ? Roast : new Finish(1 * 16 + 1, 0.6f);
        // the floor flange and its bolts
        HotelKit.Turned(m, V(0, 0, 0), new (float, float)[] { (150, 0), (150, 40), (90, 60), (70, 80) }, 10, Iron);
        for (var k = 0; k < 6; k++) HotelKit.Orb(m, V(120 * MathF.Cos(k * MathF.Tau / 6), 46, 120 * MathF.Sin(k * MathF.Tau / 6)), 16, IronPale, 4, 2);
        // the pipe up, the brew's band round it
        HotelKit.Turned(m, V(0, 80, 0), new (float, float)[] { (60, 0), (60, 300), (66, 300), (66, 380), (60, 380), (60, 520) }, 10, Iron);
        HotelKit.Turned(m, V(0, 300, 0), new (float, float)[] { (68, 0), (68, 80) }, 10, band);
        // the gate valve's body: a flanged drum, its bonnet, the stem up to the wheel
        HotelKit.Turned(m, V(0, 600, 0), new (float, float)[] { (90, 0), (110, 10), (110, 50), (130, 60), (130, 160), (110, 170), (110, 200), (80, 210), (60, 260), (36, 280), (0, 284) }, 10, IronPale);
        HotelKit.Rod(m, V(0, 870, 0), V(0, WheelY + 20, 0), 22, IronPale, 6);
        // the elbow back into the rock (its flange against the wall at z -300)
        HotelKit.Rod(m, V(0, 680, 0), V(0, 680, -260), 54, Iron, 8);
        HotelKit.Lathe(m, V(0, 680, -300), Z, X, Y, new (float, float)[] { (110, 0), (110, 40), (0, 40) }, 10, _ => IronPale);
        // the tag on its front: a brass plate, the beans painted on it
        var c = V(0, 430, 76);
        HotelKit.BevelBox(m, c, V(170, 140, 16), 6, Brass, BrassDark);
        for (var k = 0; k < beans; k++)
            BeanAt(m, c + V((k - (beans - 1) / 2f) * 48, 0, 9), Z, X, Y, 24);
        return m.ToBody(header);
    }

    // ---- a handwheel, level: its rim, four spokes, a hub, a crank knob up off its rim at +x (so a quarter turn shows)
    private static Body BuildWheel(byte[] header)
    {
        var m = Mesh("a valve's handwheel");
        const float R = 230;
        HotelKit.Lathe(m, V(0, 0, 0), Y, X, Z, new (float, float)[] { (R - 28, -18), (R - 10, -24), (R + 6, -12), (R + 6, 12), (R - 10, 24), (R - 28, 18), (R - 28, -18) }, 16, _ => Red);
        for (var k = 0; k < 4; k++)
        {
            var a = k * MathF.Tau / 4 + MathF.PI / 4;
            HotelKit.Rod(m, V(40 * MathF.Cos(a), 0, 40 * MathF.Sin(a)), V((R - 24) * MathF.Cos(a), 0, (R - 24) * MathF.Sin(a)), 16, RedDark, 5);
        }
        HotelKit.Turned(m, V(0, -30, 0), new (float, float)[] { (0, 0), (40, 0), (54, 14), (54, 46), (40, 60), (0, 64) }, 8, IronPale);
        // the crank knob: a short post on the rim and a turned grip, brass
        HotelKit.Rod(m, V(R - 8, 14, 0), V(R - 8, 60, 0), 14, Iron, 5);
        HotelKit.Turned(m, V(R - 8, 60, 0), new (float, float)[] { (22, 0), (30, 20), (30, 70), (22, 90), (0, 96) }, 6, Brass);
        return m.ToBody(header);
    }

    // ---- the boiler: Dottie's percolator, its back towards -z (the rock)
    private static Body BuildBoiler(byte[] header)
    {
        var m = Mesh("Dottie's percolator boiler");
        // three iron legs, splayed, on pads
        for (var k = 0; k < 3; k++)
        {
            var a = k * MathF.Tau / 3 + MathF.PI / 2;
            HotelKit.Rod(m, V(300 * MathF.Cos(a), 280, 300 * MathF.Sin(a)), V(380 * MathF.Cos(a), 0, 380 * MathF.Sin(a)), 30, Iron, 5);
            HotelKit.Turned(m, V(380 * MathF.Cos(a), 0, 380 * MathF.Sin(a)), new (float, float)[] { (60, 0), (60, 20), (30, 34), (0, 36) }, 6, Iron);
        }
        // the copper drum: brass bands round its seams, a rounded foot and shoulder, the dome
        HotelKit.Turned(m, V(0, 250, 0), new (float, float)[] { (0, 0), (250, 0), (330, 40), (360, 120), (360, 1050), (340, 1130), (280, 1190), (190, 1250), (110, 1280), (60, 1290) }, 14, Copper);
        foreach (var y in new[] { 420f, 760f, 1090f })
            HotelKit.Turned(m, V(0, 250 + y - 20, 0), new (float, float)[] { (364, 0), (370, 10), (370, 30), (364, 40) }, 14, Brass);
        // the glass knob on top, its coffee in it, a brass collar
        HotelKit.Turned(m, V(0, 1535, 0), new (float, float)[] { (60, 0), (80, 20), (80, 40), (60, 50) }, 8, Brass);
        HotelKit.Orb(m, V(0, 1640, 0), 90, Glass, 8, 4, 1.1f);
        HotelKit.Orb(m, V(0, 1610, 0), 58, Roast, 6, 3, 0.8f);
        HotelKit.Turned(m, V(0, 1735, 0), new (float, float)[] { (30, 0), (14, 30), (0, 34) }, 6, Brass);
        // the pressure gauge on its front: a brass case, a pale face, the needle, a red mark
        var gn = Vector3.Normalize(V(0.37f, 0, 0.93f));
        var gu = Vector3.Normalize(V(0.93f, 0, -0.37f));
        var g = gn * 352 + Y * 1050;
        HotelKit.Lathe(m, g - gn * 20, gn, gu, Y, new (float, float)[] { (110, 0), (120, 15), (120, 50), (100, 60) }, 12, _ => Brass);
        Plate(m, g + gn * 42, gn, gu, Y, 102, 12, null, 2 * 16 + 13);
        Stroke(m, PaintBlack, gn, g + gn * 44, g + gn * 44 + (gu * 0.6f + Y * 0.8f) * 75, 10);
        Stroke(m, PaintRed, gn, g + gn * 44 + (gu * 0.8f - Y * 0.1f) * 70, g + gn * 44 + (gu * 0.9f - Y * 0.4f) * 84, 14);
        // the three valves' pipes in from the left (-x), at their heights, each into a flange on the drum
        foreach (var (y, z) in new[] { (480f, -150f), (620f, 0f), (760f, 150f) })
        {
            HotelKit.Rod(m, V(-600, y, z), V(-340, y, z), 44, Iron, 8);
            HotelKit.Lathe(m, V(-372, y, z), X, Z, Y, new (float, float)[] { (80, 0), (80, 30) }, 8, _ => IronPale);
            HotelKit.Orb(m, V(-600, y, z), 50, IronPale, 8, 3);
            HotelKit.Rod(m, V(-600, y, z), V(-600, y, -520), 44, Iron, 8);
        }
        // the fat pipe up from the dome and over to the right (+x), towards the grate's works, lagged where it rises
        HotelKit.Rod(m, V(120, 1200, -150), V(120, 1900, -150), 64, Copper, 8);
        HotelKit.Orb(m, V(120, 1900, -150), 66, CopperDark, 8, 3);
        HotelKit.Rod(m, V(120, 1900, -150), V(760, 1900, -150), 64, Copper, 8);
        HotelKit.Turned(m, V(120, 1400, -150), new (float, float)[] { (72, 0), (72, 160) }, 8, Canvas);
        // the tap at its foot, a tin cup hung on a hook beside it, a drip tray
        HotelKit.Rod(m, V(-120, 420, 330), V(-120, 420, 450), 26, Brass, 6);
        HotelKit.Rod(m, V(-120, 420, 450), V(-120, 360, 470), 22, Brass, 6);
        HotelKit.Turned(m, V(-120, 450, 440), new (float, float)[] { (14, 0), (14, 30), (40, 40), (40, 54), (0, 56) }, 6, Red);
        HotelKit.Rod(m, V(110, 620, 350), V(110, 620, 410), 10, Iron, 4);
        HotelKit.Lathe(m, V(110, 470, 430), Y, X, Z, new (float, float)[] { (0, 0), (50, 0), (56, 130), (50, 140) }, 8, _ => IronPale);
        HotelKit.BevelBox(m, V(-120, 30, 470), V(260, 30, 160), 8, Iron, IronPale);
        return m.ToBody(header);
    }

    // ---- the painted note: a board on the rock, its back on z 0, 1,080 to 1,720 up -- her writing in rows, the cup steaming in its corner
    private static Body BuildNoteBoard(byte[] header)
    {
        var m = Mesh("Dottie's painted note");
        const float y0 = 1080, y1 = 1720, x0 = -460, x1 = 460;
        // the frame: four bevelled rails, a pale board inside; two pegs it hangs from
        HotelKit.BevelBox(m, V(0, y1 - 30, 30), V(x1 - x0, 60, 50), 12, WoodDark, Wood);
        HotelKit.BevelBox(m, V(0, y0 + 30, 30), V(x1 - x0, 60, 50), 12, WoodDark, Wood);
        HotelKit.BevelBox(m, V(x0 + 30, (y0 + y1) / 2, 30), V(60, y1 - y0 - 120, 50), 12, WoodDark, Wood);
        HotelKit.BevelBox(m, V(x1 - 30, (y0 + y1) / 2, 30), V(60, y1 - y0 - 120, 50), 12, WoodDark, Wood);
        HotelKit.Face(m, WoodPale, Z, V(x0 + 60, y0 + 60, 18), V(x1 - 60, y0 + 60, 18), V(x1 - 60, y1 - 60, 18), V(x0 + 60, y1 - 60, 18));
        foreach (var s in new[] { -1f, 1f }) HotelKit.Turned(m, V(s * 300, y1 + 6, 16), new (float, float)[] { (18, 0), (18, 40), (26, 46), (0, 60) }, 6, Iron);
        // the heading in red (STAGE 16), as a row of bold strokes; then her lines in dark brown, a word at a time, the last short
        var rng = new Random(16);
        float x = x0 + 100;
        for (var k = 0; k < 5; k++) { var w = 30 + rng.Next(30); Stroke(m, PaintRed, Z, V(x, y1 - 130, 18), V(x + w, y1 - 130, 18), 26); x += w + 22; }
        for (var row = 0; row < 4; row++)
        {
            x = x0 + 100;
            var end = row == 3 ? 40 : x1 - 230;
            while (x < end)
            {
                var w = 26 + rng.Next(60);
                if (x + w > end) break;
                float yr = y1 - 210 - row * 80;
                Stroke(m, Ink, Z, V(x, yr + rng.Next(6), 18), V(x + w, yr + rng.Next(6), 18), 12);
                x += w + 18;
            }
        }
        // the cup in its corner: a cup's side, its handle, three wisps of steam
        var c = V(x1 - 140, y0 + 190, 20);
        HotelKit.Unlit(m, PaintWhite, Z, c + V(-60, -60, 0), c + V(60, -60, 0), c + V(70, 50, 0), c + V(-70, 50, 0));
        HotelKit.Unlit(m, Roast.Colour + 2, Z, c + V(-62, 36, 1), c + V(62, 36, 1), c + V(70, 50, 1), c + V(-70, 50, 1));
        Stroke(m, PaintWhite, Z, c + V(70, 20, 0), c + V(100, -10, 0), 14);
        Stroke(m, PaintWhite, Z, c + V(100, -10, 0), c + V(64, -40, 0), 14);
        foreach (var dx in new[] { -30f, 0f, 30f })
        {
            Stroke(m, 3 * 16 + 10, Z, c + V(dx, 70, 0), c + V(dx + 16, 110, 0), 10);
            Stroke(m, 3 * 16 + 10, Z, c + V(dx + 16, 110, 0), c + V(dx, 150, 0), 10);
        }
        // and her mark under the lines: a big D
        var d = V(x0 + 140, y0 + 130, 20);
        Stroke(m, PaintRed, Z, d + V(0, -40, 0), d + V(0, 50, 0), 16);
        for (var k = 0; k < 5; k++)
        {
            float a0 = -MathF.PI / 2 + k * MathF.PI / 5, a1 = a0 + MathF.PI / 5;
            Stroke(m, PaintRed, Z, d + V(45 * MathF.Cos(a0), 45 * MathF.Sin(a0) + 5, 0), d + V(45 * MathF.Cos(a1), 45 * MathF.Sin(a1) + 5, 0), 14);
        }
        return m.ToBody(header);
    }

    // ---- the grate: 1,080 across (the doorway's two cells and a little), its plane on z 0; nine round bars, four flat bands, spikes
    // (its hinge at its origin, its west end: GrateWide along +x -- turned to 3072 it stands open, along +z; GrateOpen is the same with the
    // box it has open, the engine never turning a box)
    private static Body BuildGrate(byte[] header)
    {
        var m = Mesh("the iron grate");
        for (var k = 0; k < 9; k++)
        {
            var x = 80 + k * 120f;
            HotelKit.Rod(m, V(x, 60, 0), V(x, GrateHigh - 40, 0), 22, Iron, 6);
            HotelKit.Lathe(m, V(x, 0, 0), Y, X, Z, new (float, float)[] { (0, 0), (26, 60) }, 6, _ => IronPale);
        }
        foreach (var y in new[] { 260f, 900f, 1500f, GrateHigh - 60 })
            HotelKit.BevelBox(m, V(GrateWide / 2f + 10, y, 0), V(GrateWide - 20, 70, 46), 10, Iron, IronPale);
        // (rivets where bars cross the bands, on the front; the hinge's post and its knuckles)
        foreach (var y in new[] { 260f, 900f, 1500f })
            for (var k = 0; k < 9; k += 2) HotelKit.Orb(m, V(80 + k * 120, y - 14, 26), 14, IronPale, 4, 2);
        HotelKit.Rod(m, V(14, 0, 0), V(14, GrateHigh, 0), 30, Iron, 6);
        foreach (var y in new[] { 330f, GrateHigh - 330 })
            HotelKit.Turned(m, V(14, y - 70, 0), new (float, float)[] { (0, 0), (40, 10), (44, 40), (44, 100), (40, 130), (0, 140) }, 6, IronPale);
        return m.ToBody(header);
    }

    // ---- the doorway's frame: two timber posts either side of the 1,024 opening, a lintel at 2,300, braces; Dottie's sign over it
    private static Body BuildDoorFrame(byte[] header)
    {
        var m = Mesh("the camp doorway's frame");
        foreach (var s in new[] { -1f, 1f })
        {
            HotelKit.BevelBox(m, V(s * 630, 1150, 80), V(150, 2300, 150), 24, Wood, WoodDark);
            HotelKit.BevelBox(m, V(s * 630, 50, 80), V(200, 100, 200), 20, StoneDark, Stone);
            HotelKit.Rod(m, V(s * 600, 1900, 110), V(s * 420, 2240, 110), 30, WoodDark, 6);
        }
        HotelKit.BevelBox(m, V(0, 2340, 80), V(1500, 160, 170), 24, Wood, WoodDark);
        // the sign: a board over the lintel, cream in a red border, PIT STOP in red, a cup, two chequered flags
        var c = V(0, 2620, 120);
        HotelKit.BevelBox(m, c - Z * 20, V(1100, 330, 40), 10, Red, RedDark);
        HotelKit.Face(m, Cream, Z, c + V(-500, -125, 2), c + V(500, -125, 2), c + V(500, 125, 2), c + V(-500, 125, 2));
        float x = -300;
        foreach (var ch in "PIT STOP")
        {
            if (ch != ' ') Letter(m, ch, c + V(x, 0, 4), 50);
            x += ch == ' ' ? 40 : 76;
        }
        var cup = c + V(0, -88, 4);
        HotelKit.Unlit(m, Roast.Colour, Z, cup + V(-24, -24, 0), cup + V(24, -24, 0), cup + V(30, 14, 0), cup + V(-30, 14, 0));
        foreach (var s in new[] { -1f, 1f })
        {
            var f = c + V(s * 420, 10, 4);
            for (var i = 0; i < 3; i++)
                for (var j = 0; j < 3; j++)
                {
                    var o = f + V(i * 28 - 42, j * 28 - 42, 0);
                    HotelKit.Unlit(m, (i + j) % 2 == 0 ? PaintBlack : PaintWhite, Z, o, o + V(28, 0, 0), o + V(28, 28, 0), o + V(0, 28, 0));
                }
            Stroke(m, WoodDark.Colour, Z, f + V(-46, -48, 0), f + V(-46, -110, 0), 10);
        }
        return m.ToBody(header);
    }
    // a block letter in red strokes, `h` its half height
    private static void Letter(CarMesh m, char ch, Vector3 c, float h)
    {
        void L(float ax, float ay, float bx, float by) => Stroke(m, PaintRed, Z, c + V(ax * h, ay * h, 0), c + V(bx * h, by * h, 0), h * 0.3f);
        switch (ch)
        {
            case 'P': L(-0.5f, -1, -0.5f, 1); L(-0.5f, 1, 0.45f, 1); L(0.45f, 1, 0.5f, 0); L(0.5f, 0, -0.5f, 0); break;
            case 'I': L(0, -1, 0, 1); break;
            case 'T': L(-0.6f, 1, 0.6f, 1); L(0, 1, 0, -1); break;
            case 'S': L(0.5f, 1, -0.5f, 1); L(-0.5f, 1, -0.5f, 0); L(-0.5f, 0, 0.5f, 0); L(0.5f, 0, 0.5f, -1); L(0.5f, -1, -0.5f, -1); break;
            case 'O': L(-0.5f, -1, -0.5f, 1); L(-0.5f, 1, 0.5f, 1); L(0.5f, 1, 0.5f, -1); L(0.5f, -1, -0.5f, -1); break;
        }
    }

    // ---- a hurricane lantern hung from a crook on a timber post
    private static Body BuildLantern(byte[] header)
    {
        var m = Mesh("a hurricane lantern on its post");
        HotelKit.BevelBox(m, V(0, 40, 0), V(260, 80, 260), 20, StoneDark, Stone);
        HotelKit.BevelBox(m, V(0, 830, 0), V(90, 1580, 90), 14, Wood, WoodDark);
        // the crook: an iron arm out to +z and its hook
        HotelKit.Rod(m, V(0, 1560, 0), V(0, 1560, 260), 14, Iron, 5);
        HotelKit.Rod(m, V(0, 1560, 260), V(0, 1500, 260), 10, Iron, 4);
        // the lantern: its bail, its cap, its glass glowing, its guards, its tank
        var c = V(0, 1300, 260);
        HotelKit.Rod(m, c + V(-70, 120, 0), c + V(0, 200, 0), 8, Iron, 4);
        HotelKit.Rod(m, c + V(70, 120, 0), c + V(0, 200, 0), 8, Iron, 4);
        HotelKit.Turned(m, c + V(0, 96, 0), new (float, float)[] { (80, 0), (50, 50), (24, 70), (0, 74) }, 8, Red);
        for (var k = 0; k < 8; k++)
        {
            float a0 = k * MathF.Tau / 8, a1 = (k + 1) * MathF.Tau / 8;
            Vector3 p0 = V(62 * MathF.Cos(a0), 0, 62 * MathF.Sin(a0)), p1 = V(62 * MathF.Cos(a1), 0, 62 * MathF.Sin(a1));
            var n = Vector3.Normalize(p0 + p1);
            HotelKit.Unlit(m, k % 2 == 0 ? GlowWarm : Glow, n, c + p0 - Y * 70, c + p1 - Y * 70, c + p1 * 0.8f + Y * 96, c + p0 * 0.8f + Y * 96);
        }
        HotelKit.Unlit(m, GlowHot, Z, c + V(-16, -30, 64), c + V(16, -30, 64), c + V(0, 30, 64));
        for (var k = 0; k < 4; k++)
        {
            var a = k * MathF.Tau / 4 + 0.4f;
            HotelKit.Rod(m, c + V(74 * MathF.Cos(a), -76, 74 * MathF.Sin(a)), c + V(60 * MathF.Cos(a), 96, 60 * MathF.Sin(a)), 7, Red, 4);
        }
        HotelKit.Turned(m, c - Y * 150, new (float, float)[] { (0, 0), (90, 0), (96, 40), (84, 80), (60, 84), (0, 86) }, 8, Red);
        return m.ToBody(header);
    }

    // a crate of planks: its sides in boards, battens on its front's edges, a stencil on its front
    private static void Crate(CarMesh m, Vector3 c, Vector3 size, bool stencil)
    {
        HotelKit.BevelBox(m, c, size, 14, Wood, WoodPale);
        var h = size / 2;
        for (var k = 1; k < 4; k++)
        {
            var y = c.Y - h.Y + size.Y * k / 4;
            Stroke(m, WoodDark.Colour, Z, V(c.X - h.X + 10, y, c.Z + h.Z), V(c.X + h.X - 10, y, c.Z + h.Z), 6, 1);
            Stroke(m, WoodDark.Colour, X, V(c.X + h.X, y, c.Z + h.Z - 10), V(c.X + h.X, y, c.Z - h.Z + 10), 6, 1);
        }
        foreach (var s in new[] { -1f, 1f })
            HotelKit.HardBox(m, V(c.X + s * (h.X - 24), c.Y - 7, c.Z + h.Z + 8), V(44, size.Y - 24, 16), WoodDark);
        if (!stencil) return;
        // a stencilled word in black, and a bean under it
        var f = V(c.X - h.X * 0.5f, c.Y + 40, c.Z + h.Z + 2);
        for (var k = 0; k < 6; k++) Stroke(m, PaintBlack, Z, f + V(k * size.X * 0.09f, -24, 0), f + V(k * size.X * 0.09f + size.X * 0.05f, 24, 0), 14);
        BeanAt(m, V(c.X, c.Y - h.Y * 0.45f, c.Z + h.Z), Z, X, Y, 34);
    }
    private static Body BuildCrates(byte[] header)
    {
        var m = Mesh("two coffee crates");
        Crate(m, V(0, 230, 0), V(700, 460, 640), true);
        Crate(m, V(-40, 460 + 200, 20), V(540, 400, 500), false);
        // a coil of rope on top
        HotelKit.Lathe(m, V(-40, 860, 20), Y, X, Z, new (float, float)[] { (70, 0), (150, 0), (160, 30), (150, 60), (70, 60), (60, 30), (70, 0) }, 12, k => k % 2 == 0 ? Rope : new Finish(6 * 16 + 3, 0.7f));
        return m.ToBody(header);
    }

    private static Body BuildBarrel(byte[] header)
    {
        var m = Mesh("a barrel");
        HotelKit.Turned(m, V(0, 0, 0), new (float, float)[] { (0, 0), (190, 0), (215, 120), (235, 300), (215, 480), (190, 600), (160, 610), (0, 610) }, 12, Wood);
        foreach (var y in new[] { 70f, 200f, 400f, 530f })
        {
            var r = y < 300 ? 190 + (y / 300) * 45 : 235 - ((y - 300) / 300) * 45;
            HotelKit.Turned(m, V(0, y - 16, 0), new (float, float)[] { (r + 4, 0), (r + 8, 10), (r + 8, 24), (r + 4, 32) }, 12, Iron);
        }
        HotelKit.Orb(m, V(0, 300, 236), 24, WoodDark, 6, 3);
        return m.ToBody(header);
    }

    // ---- stalagmites of sandstone: a cluster of cones in bands, `kind` 1 tall, 2 low
    private static Body BuildSpires(byte[] header, int kind)
    {
        var m = Mesh("sandstone stalagmites");
        var spires = kind == 1
            ? new (float X, float Z, float R, float H)[] { (0, 0, 220, 1450), (220, 120, 140, 900), (-190, 140, 120, 700), (110, -200, 100, 520), (-120, -160, 90, 360) }
            : new (float X, float Z, float R, float H)[] { (0, 0, 200, 680), (210, 90, 120, 420), (-180, 110, 110, 300), (60, -190, 90, 240) };
        foreach (var (x, z, r, h) in spires)
        {
            var prof = new (float, float)[] { (r * 1.15f, 0), (r, h * 0.12f), (r * 0.85f, h * 0.3f), (r * 0.7f, h * 0.5f), (r * 0.45f, h * 0.72f), (r * 0.22f, h * 0.9f), (0, h) };
            HotelKit.Lathe(m, V(x, 0, z), Y, X, Z, prof, 7, k => k % 2 == 0 ? Stone : SandDark, x * 0.01f);
        }
        return m.ToBody(header);
    }
}

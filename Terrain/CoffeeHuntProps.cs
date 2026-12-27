using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// Dottie's coffee flask hunt's own bodies (RaceTrackStory.CoffeeHunt; the user's plan of 2026-12-20, "Let's start please" 12-21), on an
// entity of the hunt's own (CitadelProps.InstallOwn). Each stands on the floor at its origin, its front towards +z (an actor's beta 0 looks
// along +z):
//   - Dottie's photo, framed on Citadel Cycles' north wall: a print of her in her rally overalls, her flask raised, her car behind her;
//   - a milk churn by Rosa's fence;
//   - the Hacienda's men's bath's lockers, a row of four numbered 5 to 8, number 7 with a coffee cup painted on its door; and the same row
//     with number 7 open (a folded towel inside -- the note gone with Twinsen).
internal static class CoffeeHuntProps
{
    private const string What = "Dottie's coffee flask hunt";
    public const int Photo = 1, Churn = 2, Lockers = 3, LockersOpen = 4;
    // the lockers: how many, each one's width, height and depth, and which is number 7 (the first is number 5)
    public const int LockerCount = 4, LockerSeven = 2, FirstNumber = 5;
    public const float LockerW = 300, LockerH = 1300, LockerD = 380;
    // the photo's frame on the wall: its width and height, its moulding's width, how high its foot hangs
    public const float PhotoW = 1160, PhotoH = 1160, PhotoRim = 100, PhotoLow = 900;
    // (its box in the wall behind it: whoever walks before it is drawn after it -- CitadelProps.InWallBox)
    private static readonly short[] PhotoBox = { (short)(-PhotoW / 2), (short)PhotoLow, -400, (short)(PhotoW / 2), (short)(PhotoLow + PhotoH), -200 };

    private const int WalnutDark = 1 * 16 + 2, Brass = 6 * 16 + 6, Gilt = 6 * 16 + 5, Overalls = 12 * 16 + 4, SkinTone = 2 * 16 + 8, HelmetWhite = 3 * 16 + 11, Steel = 3 * 16 + 7, CarRed = 4 * 16 + 5, Tin = 3 * 16 + 6,
        LockerPaint = 9 * 16 + 5, LockerFrame = 9 * 16 + 2, Vent = 3 * 16 + 1, CupWhite = 3 * 16 + 12, Inside = 1 * 16 + 1, Towel = 3 * 16 + 13;

    // (the lockers' row turned a quarter, facing the room from the west wall: the engine never turns a box with its actor, so the box is
    // the row's as placed -- along z, its depth along x; square enough either way it is not)
    private static readonly short[] LockerBox = { (short)(-LockerD / 2), 0, (short)(-LockerCount * LockerW / 2), (short)(LockerD / 2), (short)LockerH, (short)(LockerCount * LockerW / 2) };

    private static IEnumerable<(int, string, Func<byte[], Body>, short[]?)> Own => new (int, string, Func<byte[], Body>, short[]?)[]
    {
        (Photo, "Dottie's photo in its frame", BuildPhoto, PhotoBox),
        (Churn, "a milk churn", BuildChurn, null),
        (Lockers, "the bath's lockers", h => BuildLockers(h, false), LockerBox),
        (LockersOpen, "the bath's lockers, number 7 open", h => BuildLockers(h, true), LockerBox),
    };
    internal static (int, string, Func<byte[], Body>) PhotoBody => (Photo, "Dottie's photo", BuildPhoto);   // (for a look at it: ScriptRoundTrip's cyclepreview)
    public static List<string> Install(string gameDirectory) => new() { Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own).Log };
    public static int Entity(string gameDirectory) => Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own).Entity;

    private static readonly Vector3 Front = Vector3.UnitZ;

    // Dottie's photo, framed on Citadel Cycles' north wall (its face z 0, facing +z; the floor at 0): a gilt moulding round a colour print --
    // blue sky, the Citadel's hills, a dirt road; her red rally car behind her, a number on its door; Dottie from the waist up in blue
    // overalls, a yellow scarf, a white helmet with its goggles up, smiling, her flask held high, its red cup on it -- and under it a brass
    // plate with her name; a brass picture lamp over it. She and her car stand out of the print a little, rounded, so that they are lit as
    // the game's own things are. (The engine draws a body's polygons farthest corner first: each thing stands before what it is drawn over.)
    // (It was a frame 300 wide on the coffee bar, 14 pixels of the screen among the cups, and Twinsen before it: the user, 2026-12-27: "there's
    // no photo of her".)
    private static Body BuildPhoto(byte[] header)
    {
        var m = new CarMesh("Dottie's photo", new[] { -1 });
        m.Rounded = true; m.Light = 1f; m.Limit = Body.RacingLimit;
        const float hw = PhotoW / 2 - PhotoRim, hh = PhotoH / 2 - PhotoRim, Mid = PhotoLow + PhotoH / 2;
        Vector3 At(float u, float v, float w) => new(u, Mid + v, w);
        void Quad(int colour, float u0, float v0, float u1, float v1, float w) =>
            HotelKit.Unlit(m, colour, Front, At(u0, v0, w), At(u1, v0, w), At(u1, v1, w), At(u0, v1, w));
        // (a polygon has four corners at most: more are cut into a fan of them)
        void Poly(int colour, float w, params (float U, float V)[] at)
        {
            for (var k = 1; k + 1 < at.Length; k += 2)
                HotelKit.Unlit(m, colour, Front, new[] { at[0], at[k], at[k + 1], at[Math.Min(k + 2, at.Length - 1)] }.Distinct().Select(p => At(p.U, p.V, w)).ToArray());
        }
        // (a small mark on a rounded thing: in pieces no bigger than what it lies on, or the engine draws some of that over it)
        void Mark(int colour, float u0, float v0, float u1, float v1, float w, float slant = 0, float piece = 16)
        {
            int nu = (int)MathF.Ceiling(MathF.Abs(u1 - u0) / piece), nv = (int)MathF.Ceiling(MathF.Abs(v1 - v0) / piece);
            for (var i = 0; i < nu; i++)
                for (var j = 0; j < nv; j++)
                {
                    float a = u0 + (u1 - u0) * i / nu, b = u0 + (u1 - u0) * (i + 1) / nu, y0 = (float)j / nv, y1 = (float)(j + 1) / nv, v = v1 - v0;
                    HotelKit.Unlit(m, colour, Front, At(a + slant * y0, v0 + v * y0, w), At(b + slant * y0, v0 + v * y0, w), At(b + slant * y1, v0 + v * y1, w), At(a + slant * y1, v0 + v * y1, w));
                }
        }
        void Round(int colour, float light, float u, float v, float w, float ru, float rv, float rw, float power = 2.3f, int nu = 12, int nv = 6) =>
            HotelKit.Cushion(m, At(u, v, w), new Vector3(ru, rv, rw), power, new Finish(colour, light), nu, nv);
        // the frame: gilt, its moulding down from its edge to a bead at the print
        Citadel.CitadelProps.ClubFrame(m, new Vector3(0, Mid, 0), hw, hh,
            new[] { (0f, 10f), (0f, 34f), (14f, 40f), (26f, 30f), (44f, 44f), (70f, 70f), (84f, 66f), (PhotoRim, 40f), (PhotoRim, 0f) }, new Finish(Gilt, 1f));
        // the print: the sky in three, the hills, the road
        const float Ground = -90;
        Quad(12 * 16 + 11, -hw, 260, hw, hh, 8);
        Quad(12 * 16 + 12, -hw, 90, hw, 260, 8);
        Quad(12 * 16 + 14, -hw, Ground, hw, 90, 8);
        Quad(1 * 16 + 13, -hw, -hh, hw, Ground, 8);
        Poly(8 * 16 + 8, 11, (-hw, Ground), (-90, Ground), (-200, 60), (-330, 105), (-hw, 60));
        Poly(8 * 16 + 6, 13, (-170, Ground), (hw, Ground), (hw, 70), (330, 120), (150, 40));
        // the car behind her, its nose to the left: the cabin and its window, the body, the wheels, a headlight, the door's number
        Round(CarRed, 0.9f, -200, 18, 15, 180, 92, 9, 3.2f);
        Round(10 * 16 + 9, 0.4f, -275, 34, 25, 52, 40, 4, 3f, 10, 4);
        Round(10 * 16 + 9, 0.4f, -145, 34, 25, 52, 40, 4, 3f, 10, 4);
        Round(CarRed, 1f, -200, -78, 20, 262, 84, 13, 3.4f, 14);
        foreach (var u in new[] { -350f, -92f })
        {
            Round(3 * 16 + 1, 0.6f, u, -158, 28, 66, 66, 10, 2.1f, 12, 4);
            Round(3 * 16 + 9, 0.6f, u, -158, 38, 28, 28, 4, 2.1f, 8, 4);
        }
        Round(6 * 16 + 13, 0.3f, -432, -60, 32, 22, 28, 6, 2.1f, 8, 4);
        Round(3 * 16 + 13, 0.2f, -222, -76, 33, 52, 52, 4, 2.1f, 12, 4);
        Mark(4 * 16 + 3, -246, -54, -200, -40, 40);
        Mark(4 * 16 + 3, -236, -114, -220, -54, 40, slant: 20);
        // Dottie, cut off by the frame's foot, all of her in a relief a third as deep as she'd be: her left arm down, its hand on her hip; her
        // body in blue overalls -- the belt a band of it -- a zip, a badge, a name on her breast
        const float Du = 140, Deep = 0.6f;   // (her middle; how deep the relief)
        var overalls = new Finish(Overalls, 1f);
        Vector3 Her(float u, float v, float w) => At(Du + u, v, w * Deep);
        void Lump(int colour, float light, float u, float v, float w, float ru, float rv, float rw, float power = 2.3f, int nu = 12, int nv = 6) =>
            Round(colour, light, Du + u, v, w * Deep, ru, rv, rw * Deep, power, nu, nv);
        void Dab(int colour, float u0, float v0, float u1, float v1, float w) => Quad(colour, Du + u0, v0, Du + u1, v1, w * Deep);
        void Limb(Vector3 a, Vector3 b, float r)
        {
            var axis = Vector3.Normalize(b - a);
            var side = Vector3.Normalize(Vector3.Cross(axis, Front));
            var len = (b - a).Length();
            HotelKit.Lathe(m, a, axis, side, Front * 0.4f, new[] { (0f, -r * 0.6f), (r * 0.8f, -r * 0.3f), (r, r * 0.4f), (r * 0.92f, len - r * 0.4f), (r * 0.7f, len + r * 0.2f), (0f, len + r * 0.4f) }, 8, _ => overalls);
        }
        Limb(Her(-120, -85, 50), Her(-205, -250, 56), 46);
        Limb(Her(-205, -250, 56), Her(-140, -365, 66), 40);
        HotelKit.Lathe(m, At(Du, -hh + 2, 22), Vector3.UnitY, Vector3.UnitX, Front * 0.36f,
            new[] { (152f, 0f), (146f, 78f), (150f, 78f), (150f, 122f), (142f, 122f), (150f, 250f), (160f, 340f), (146f, 400f), (104f, 446f), (50f, 470f), (0f, 474f) }, 12,
            k => k is 1 or 2 or 3 ? new Finish(1 * 16 + 4, 0.8f) : overalls);
        Dab(3 * 16 + 9, -5, -335, 5, -90, 136);
        Mark(6 * 16 + 11, Du - 26, -404, Du + 26, -354, 86, piece: 26);
        Lump(6 * 16 + 12, 0.4f, 76, -160, 122, 27, 27, 9, 2.1f, 8, 4);
        Mark(3 * 16 + 14, Du - 108, -180, Du - 46, -140, 84, piece: 22);
        // (her right arm up, the flask in her hand: silver, the red cup on it)
        Limb(Her(122, -80, 70), Her(240, 60, 84), 46);
        Limb(Her(240, 60, 84), Her(214, 215, 100), 40);
        void Flask(float v, float light, int colour, params (float, float)[] profile) => HotelKit.Lathe(m, Her(210, v, 112), Vector3.UnitY, Vector3.UnitX, Front * 0.55f, profile, 8, _ => new Finish(colour, light));
        Flask(222, 0.9f, Steel, (0f, 0f), (44f, 0f), (48f, 12f), (48f, 165f), (34f, 186f), (0f, 188f));
        Flask(404, 1f, CarRed, (0f, 0f), (38f, 0f), (42f, 8f), (34f, 62f), (0f, 64f));
        Lump(SkinTone, 0.5f, 212, 250, 150, 56, 38, 34, 2.2f, 10, 5);
        // (her hair behind her face, down to her collar; her neck, the scarf, the face, the helmet with its goggles pushed up)
        Lump(1 * 16 + 6, 1f, 0, 58, 74, 138, 142, 34, 2.6f, 12, 5);
        Lump(SkinTone, 0.5f, 0, -30, 96, 46, 62, 26, 2.4f, 10, 4);
        Lump(6 * 16 + 9, 0.6f, 0, -66, 112, 96, 38, 34, 2.6f, 12, 4);
        Lump(SkinTone, 0.5f, 0, 88, 114, 92, 116, 42, 2.3f, 14, 7);
        foreach (var s in new[] { -1f, 1f })
        {
            Mark(3 * 16 + 15, Du + s * 36 - 21, 86, Du + s * 36 + 21, 116, 98);
            Mark(1 * 16 + 1, Du + s * 36 - 9, 88, Du + s * 36 + 9, 114, 102);
            Mark(1 * 16 + 4, Du + s * 36 - 24, 125, Du + s * 36 + 24, 132, 98);
        }
        Lump(SkinTone, 0.6f, 0, 66, 156, 13, 20, 13, 2.1f, 6, 4);
        // (her smile: red lips round white teeth, in strips across)
        foreach (var (colour, half, top, deep, w) in new[] { (4 * 16 + 4, 46f, 42f, 28f, 98f), (3 * 16 + 15, 34f, 38f, 15f, 102f) })
            for (var k = 0; k < 6; k++)
            {
                float a = -half + half * k / 3, b = a + half / 3, da = deep * MathF.Sin(MathF.PI * k / 6), db = deep * MathF.Sin(MathF.PI * (k + 1) / 6);
                HotelKit.Unlit(m, colour, Front, new[] { At(Du + a, top - da, w), At(Du + b, top - db, w), At(Du + b, top, w), At(Du + a, top, w) }.Distinct().ToArray());
            }
        Lump(HelmetWhite, 0.4f, 0, 186, 116, 122, 84, 52, 2.4f, 14, 6);
        Dab(1 * 16 + 2, -112, 162, 112, 182, 166);
        foreach (var s in new[] { -1f, 1f })
        {
            Lump(1 * 16 + 3, 0.7f, s * 46, 174, 170, 44, 34, 11, 2.6f, 10, 4);
            Lump(10 * 16 + 9, 0.5f, s * 46, 174, 182, 32, 23, 9, 2.3f, 10, 4);
        }
        // the brass plate under it, her name on it; the picture lamp over the frame: its shade out from the wall on two arms
        HotelKit.BevelBox(m, new Vector3(0, PlateMid, 9), new Vector3(740, 230, 18), 8, new Finish(Brass, 1f));
        const float Pixel = 24;
        var left = -Citadel.CitadelProps.TextRuns(PlateName).Columns * Pixel / 2;
        Citadel.CitadelProps.TextQuads(m, PlateName, (c, r) => new Vector3(left + c * Pixel, PlateMid + 3.5f * Pixel - r * Pixel, 21), 1 * 16 + 1, new Vector3(0, PlateMid, 5000));
        foreach (var u in new[] { -90f, 90f })
            HotelKit.Rod(m, new Vector3(u, PhotoLow + PhotoH + 40, 0), new Vector3(u, PhotoLow + PhotoH + 95, 150), 9, new Finish(Brass, 1f), 6);
        HotelKit.Rod(m, new Vector3(-210, PhotoLow + PhotoH + 90, 160), new Vector3(210, PhotoLow + PhotoH + 90, 160), 34, new Finish(Brass, 1f), 10);
        return m.ToBody(header);
    }
    private const string PlateName = "Dottie";
    private const float PlateMid = PhotoLow - 150;

    // The milk churn: turned tin, a band round its middle, its neck and collar, the lid and its knob, a handle each side on its shoulder
    private static Body BuildChurn(byte[] header)
    {
        var m = new CarMesh("a milk churn", new[] { -1 });
        m.Rounded = true; m.Light = 1f;
        (float R, float Y)[] profile =
        {
            (0, 0), (150, 0), (168, 18), (172, 60), (176, 330), (182, 345), (182, 375), (176, 390), (172, 440), (150, 520), (104, 600),
            (92, 650), (112, 668), (116, 712), (102, 728), (76, 750), (40, 770), (0, 776),
        };
        HotelKit.Turned(m, Vector3.Zero, profile, 14, new Finish(Tin, 1f));
        HotelKit.Orb(m, new Vector3(0, 790, 0), 26, new Finish(Brass, 1f), 8, 4);
        foreach (var s in new[] { -1f, 1f })
        {
            var a = new Vector3(s * 150, 500, 0);
            var b = new Vector3(s * 220, 545, 0);
            var c = new Vector3(s * 206, 612, 0);
            var d = new Vector3(s * 112, 604, 0);
            HotelKit.Rod(m, a, b, 12, new Finish(Steel, 1f), 6);
            HotelKit.Rod(m, b, c, 12, new Finish(Steel, 1f), 6);
            HotelKit.Rod(m, c, d, 12, new Finish(Steel, 1f), 6);
        }
        return m.ToBody(header);
    }

    // The bath's lockers: four in a row along x, numbered 5 to 8 left to right as their fronts face the room (+z); each a painted carcass, its
    // door with three vent slots, a brass plate with its number in seven bars, a handle. Number 7's door has a white coffee cup painted on
    // it. `seven` open: its door swung out on its left hinge, the locker's inside dark, a folded towel on its shelf.
    // (each box's faces have points of their own, and a body has 550 at most: plain boxes, the dividers only their fronts -- the row stands
    // against a wall, its back and its top's far edge never seen)
    private static Body BuildLockers(byte[] header, bool seven)
    {
        var m = new CarMesh(seven ? "the bath's lockers, number 7 open" : "the bath's lockers", new[] { -1 });
        m.Rounded = true; m.Light = 1f;
        const float W = LockerW, H = LockerH, D = LockerD, Plinth = 60, DoorT = 16, Strip = 24;
        var paint = new Finish(LockerPaint, 1f);
        var frame = new Finish(LockerFrame, 1f);
        float left = -LockerCount * W / 2, front = D / 2;
        // (the carcass: the plinth, the top, the two ends; between the lockers the dividers' front edges)
        HotelKit.HardBox(m, new Vector3(0, Plinth / 2, 0), new Vector3(LockerCount * W, Plinth, D - 30), new Finish(LockerFrame, 0.7f));
        HotelKit.HardBox(m, new Vector3(0, H - 25, 0), new Vector3(LockerCount * W + 20, 50, D + 20), frame);
        foreach (var s in new[] { -1f, 1f })
            HotelKit.HardBox(m, new Vector3(s * (LockerCount * W / 2 - Strip / 2), (H - 50 + Plinth) / 2, 0), new Vector3(Strip, H - 50 - Plinth, D), frame);
        for (var k = 1; k < LockerCount; k++)
        {
            float x = left + k * W;
            HotelKit.Face(m, frame, Front, new Vector3(x - Strip / 2, Plinth, front), new Vector3(x + Strip / 2, Plinth, front), new Vector3(x + Strip / 2, H - 50, front), new Vector3(x - Strip / 2, H - 50, front));
        }
        for (var k = 0; k < LockerCount; k++)
        {
            float cx = left + k * W + W / 2, dw = W - Strip - 6, dh = H - 50 - Plinth - 12, dy = Plinth + 6 + dh / 2;
            if (seven && k == LockerSeven)
            {
                // (inside: the back dark, a shelf, the towel folded on it; the door out on its hinge at the locker's left, its face to -x)
                HotelKit.Face(m, new Finish(Inside, 0.4f), Front, new Vector3(cx - dw / 2, dy - dh / 2, -D / 2 + 20), new Vector3(cx + dw / 2, dy - dh / 2, -D / 2 + 20), new Vector3(cx + dw / 2, dy + dh / 2, -D / 2 + 20), new Vector3(cx - dw / 2, dy + dh / 2, -D / 2 + 20));
                HotelKit.HardBox(m, new Vector3(cx, Plinth + dh * 0.55f, 0), new Vector3(dw, 14, D - 40), new Finish(LockerFrame, 0.6f));
                HotelKit.HardBox(m, new Vector3(cx, Plinth + dh * 0.55f + 7 + 40, -10), new Vector3(dw - 60, 80, D - 120), new Finish(Towel, 0.9f));
                float hinge = cx - W / 2 + Strip;
                HotelKit.HardBox(m, new Vector3(hinge - DoorT / 2, dy, front + dw / 2), new Vector3(DoorT, dh, dw), paint);
                Door(m, new Vector3(hinge - DoorT, dy, front + dw / 2), -Vector3.UnitX, Vector3.UnitZ, dw, dh, k);
                continue;
            }
            HotelKit.HardBox(m, new Vector3(cx, dy, front + DoorT / 2), new Vector3(dw, dh, DoorT), paint);
            Door(m, new Vector3(cx, dy, front + DoorT), Front, Vector3.UnitX, dw, dh, k);
        }
        return m.ToBody(header);
    }

    // A locker door's face, its middle at `c`, facing `n`, `u` across it (to the door's right as one faces it): three vent slots near its
    // top, the brass plate with the number, the handle; number 7's coffee cup with its steam
    private static void Door(CarMesh m, Vector3 c, Vector3 n, Vector3 u, float w, float h, int k)
    {
        var up = Vector3.UnitY;
        Vector3 At(float x, float y, float lift) => c + u * x + up * y + n * lift;
        void Quad(int colour, float light, float x0, float y0, float x1, float y1, float lift) =>
            HotelKit.Face(m, new Finish(colour, light), n, At(x0, y0, lift), At(x1, y0, lift), At(x1, y1, lift), At(x0, y1, lift));
        for (var s = 0; s < 3; s++)
        {
            float y = h / 2 - 90 - s * 46;
            Quad(Vent, 0.3f, -w / 2 + 50, y - 10, w / 2 - 50, y + 10, 1);
        }
        // (the plate and its number: seven bars -- a top, b top right, c bottom right, d bottom, e bottom left, f top left, g middle)
        float py = h / 2 - 290;
        Quad(Brass, 1f, -45, py - 55, 45, py + 55, 3);
        var segments = (FirstNumber + k) switch
        {
            5 => "afgcd",
            6 => "afgedc",
            7 => "abc",
            _ => "abcdefg",
        };
        const float Sw = 40, Sh = 36, T = 7;
        foreach (var s in segments)
        {
            var (x0, y0, x1, y1) = s switch
            {
                'a' => (-Sw / 2, Sh - T / 2, Sw / 2, Sh + T / 2),
                'g' => (-Sw / 2, -T / 2, Sw / 2, T / 2),
                'd' => (-Sw / 2, -Sh - T / 2, Sw / 2, -Sh + T / 2),
                'b' => (Sw / 2 - T / 2, 0, Sw / 2 + T / 2, Sh),
                'c' => (Sw / 2 - T / 2, -Sh, Sw / 2 + T / 2, 0),
                'e' => (-Sw / 2 - T / 2, -Sh, -Sw / 2 + T / 2, 0),
                _ => (-Sw / 2 - T / 2, 0, -Sw / 2 + T / 2, Sh),
            };
            Quad(WalnutDark, 0.4f, x0, py + y0, x1, py + y1, 5);
        }
        // (the handle: a brass bar standing off the door at its right)
        HotelKit.HardBox(m, At(w / 2 - 50, 0, 14), new Vector3(Math.Abs(u.X) * 14 + Math.Abs(n.X) * 20, 140, Math.Abs(u.Z) * 14 + Math.Abs(n.Z) * 20), new Finish(Brass, 1f));
        if (k != LockerSeven) return;
        // (the cup: its bowl, its foot, its handle, the saucer, two wisps of steam)
        float cy = -150;
        HotelKit.Face(m, new Finish(CupWhite, 0.9f), n, At(-55, cy + 50, 3), At(55, cy + 50, 3), At(40, cy - 40, 3), At(-40, cy - 40, 3));
        Quad(CupWhite, 0.9f, -75, cy - 56, 75, cy - 42, 3);
        Quad(CupWhite, 0.9f, 55, cy + 24, 80, cy + 34, 3);
        Quad(CupWhite, 0.9f, 72, cy - 10, 82, cy + 34, 3);
        Quad(CupWhite, 0.9f, 48, cy - 14, 82, cy - 4, 3);
        HotelKit.Face(m, new Finish(CupWhite, 0.6f), n, At(-20, cy + 66, 3), At(-8, cy + 66, 3), At(2, cy + 130, 3), At(-10, cy + 130, 3));
        HotelKit.Face(m, new Finish(CupWhite, 0.6f), n, At(14, cy + 66, 3), At(26, cy + 66, 3), At(18, cy + 120, 3), At(6, cy + 120, 3));
    }

    // ---- the inventory's things (OBJFIX.HQR; RaceTrackStory.CoffeeHunt sizes and installs them): each lying flat, face up

    // Dottie's pace-note book: a red leather cover over cream pages, a black elastic strap round it, a coffee ring on the cover, a label
    internal static Body BuildBook(byte[] header)
    {
        var m = new CarMesh("Dottie's pace-note book", new[] { -1 });
        m.Rounded = true; m.Light = 0.8f;
        const float W = 700, L = 1000, T = 120;
        HotelKit.BevelBox(m, new Vector3(0, T / 2, 0), new Vector3(W - 30, T - 24, L - 30), 6, new Finish(2 * 16 + 12, 0.6f));
        HotelKit.BevelBox(m, new Vector3(0, 6, 0), new Vector3(W, 12, L), 3, new Finish(4 * 16 + 3, 0.9f));
        HotelKit.BevelBox(m, new Vector3(0, T - 6, 0), new Vector3(W, 12, L), 3, new Finish(4 * 16 + 3, 0.9f));
        HotelKit.BevelBox(m, new Vector3(-W / 2 + 10, T / 2, 0), new Vector3(20, T, L), 4, new Finish(4 * 16 + 2, 0.9f));
        // (the strap round the cover, near its right edge)
        HotelKit.HardBox(m, new Vector3(W / 2 - 110, T + 3, 0), new Vector3(40, 6, L + 4), new Finish(3 * 16 + 1, 0.4f));
        // (the label: cream, its lines of writing; and the coffee ring, a band of twenty quads)
        var top = T + 1;
        HotelKit.Face(m, new Finish(2 * 16 + 13, 0.7f), Vector3.UnitY, new Vector3(-220, top, -380), new Vector3(120, top, -380), new Vector3(120, top, -180), new Vector3(-220, top, -180));
        for (var l = 0; l < 3; l++)
        {
            float lz = -340 + l * 55;
            HotelKit.Face(m, new Finish(3 * 16 + 2, 0.3f), Vector3.UnitY, new Vector3(-190, top + 2, lz), new Vector3(60 - l * 40, top + 2, lz), new Vector3(60 - l * 40, top + 2, lz + 14), new Vector3(-190, top + 2, lz + 14));
        }
        const int N = 20;
        var ring = new Vector3(-40, top + 1, 220);
        for (var i = 0; i < N; i++)
        {
            float a0 = i * MathF.Tau / N, a1 = (i + 1) * MathF.Tau / N, r0 = 170, r1 = 205 + 10 * MathF.Sin(i * 1.7f);
            HotelKit.Face(m, new Finish(1 * 16 + 4, 0.5f), Vector3.UnitY,
                ring + new Vector3(r0 * MathF.Cos(a0), 0, r0 * MathF.Sin(a0)), ring + new Vector3(r0 * MathF.Cos(a1), 0, r0 * MathF.Sin(a1)),
                ring + new Vector3(r1 * MathF.Cos(a1), 0, r1 * MathF.Sin(a1)), ring + new Vector3(r1 * MathF.Cos(a0), 0, r1 * MathF.Sin(a0)));
        }
        return m.ToBody(header);
    }

    // Dottie's flask lying on its side along x: a steel vacuum flask, a red cup for its lid at one end, a brass band, a carrying strap's loop
    internal static Body BuildFlask(byte[] header)
    {
        var m = new CarMesh("Dottie's flask", new[] { -1 });
        m.Rounded = true; m.Light = 1f;
        const float R = 150;
        // (along x from 0: the steel body's profile, then the lid; the axis at the flask's middle height)
        var origin = new Vector3(-450, R + 10, 0);
        (float R, float Y)[] body = { (0, 0), (R - 20, 0), (R, 20), (R, 640), (R - 30, 680), (R - 60, 700), (0, 700) };
        HotelKit.Lathe(m, origin, Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ, body, 14, _ => new Finish(Steel, 1f));
        (float R, float Y)[] cup = { (0, 690), (R + 14, 690), (R + 20, 710), (R + 20, 880), (R + 6, 900), (0, 900) };
        HotelKit.Lathe(m, origin, Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ, cup, 14, _ => new Finish(CarRed, 1f));
        (float R, float Y)[] band = { (R - 1, 300), (R + 12, 306), (R + 12, 360), (R - 1, 366) };
        HotelKit.Lathe(m, origin, Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ, band, 14, _ => new Finish(Brass, 1f));
        // (the strap's loop over the top, by the bottom end)
        HotelKit.Rod(m, origin + new Vector3(90, R, -60), origin + new Vector3(90, R + 70, 0), 14, new Finish(1 * 16 + 3, 0.6f), 5);
        HotelKit.Rod(m, origin + new Vector3(90, R + 70, 0), origin + new Vector3(90, R, 60), 14, new Finish(1 * 16 + 3, 0.6f), 5);
        return m.ToBody(header);
    }
}

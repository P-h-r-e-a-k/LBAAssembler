using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// Dottie's coffee flask hunt's own bodies (RaceTrackStory.CoffeeHunt; the user's plan of 2026-12-20, "Let's start please" 12-21), on an
// entity of the hunt's own (CitadelProps.InstallOwn). Each stands on the floor at its origin, its front towards +z (an actor's beta 0 looks
// along +z):
//   - Dottie's photo in its frame, standing on Citadel Cycles' coffee bar: a sepia print of her in her rally overalls, her flask raised, her
//     car behind her;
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
    // the photo's frame, standing on the counter: its width and height
    public const float PhotoW = 300, PhotoH = 380;

    private const int Walnut = 1 * 16 + 5, WalnutDark = 1 * 16 + 2, Brass = 6 * 16 + 6, Sepia = 1 * 16 + 11, SepiaDark = 1 * 16 + 7,
        Overalls = 12 * 16 + 6, Skin = 2 * 16 + 9, Helmet = 3 * 16 + 13, Steel = 3 * 16 + 7, CarRed = 4 * 16 + 5, Tin = 3 * 16 + 6,
        LockerPaint = 9 * 16 + 5, LockerFrame = 9 * 16 + 2, Vent = 3 * 16 + 1, CupWhite = 3 * 16 + 12, Inside = 1 * 16 + 1, Towel = 3 * 16 + 13;

    // (the lockers' row turned a quarter, facing the room from the west wall: the engine never turns a box with its actor, so the box is
    // the row's as placed -- along z, its depth along x; square enough either way it is not)
    private static readonly short[] LockerBox = { (short)(-LockerD / 2), 0, (short)(-LockerCount * LockerW / 2), (short)(LockerD / 2), (short)LockerH, (short)(LockerCount * LockerW / 2) };

    private static IEnumerable<(int, string, Func<byte[], Body>, short[]?)> Own => new (int, string, Func<byte[], Body>, short[]?)[]
    {
        (Photo, "Dottie's photo in its frame", BuildPhoto, null),
        (Churn, "a milk churn", BuildChurn, null),
        (Lockers, "the bath's lockers", h => BuildLockers(h, false), LockerBox),
        (LockersOpen, "the bath's lockers, number 7 open", h => BuildLockers(h, true), LockerBox),
    };
    public static List<string> Install(string gameDirectory) => new() { Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own).Log };
    public static int Entity(string gameDirectory) => Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own).Entity;

    private static readonly Vector3 Front = Vector3.UnitZ;

    // Dottie's photo: a walnut frame on a strut, a brass plate on its foot; in it the sepia print -- the sky lighter over the ground, her red
    // rally car behind her, Dottie in blue overalls and a white helmet, her arm up with the silver flask
    private static Body BuildPhoto(byte[] header)
    {
        var m = new CarMesh("Dottie's photo", new[] { -1 });
        m.Rounded = true; m.Light = 1f;
        const float W = PhotoW, H = PhotoH, D = 30, Rim = 36, Bev = 7;
        var wood = new Finish(Walnut, 1f);
        HotelKit.BevelBox(m, new Vector3(0, H - Rim / 2, 0), new Vector3(W, Rim, D), Bev, wood);
        HotelKit.BevelBox(m, new Vector3(0, Rim / 2, 0), new Vector3(W, Rim, D), Bev, wood);
        HotelKit.BevelBox(m, new Vector3(-W / 2 + Rim / 2, H / 2, 0), new Vector3(Rim, H - 2 * Rim, D), Bev, wood);
        HotelKit.BevelBox(m, new Vector3(W / 2 - Rim / 2, H / 2, 0), new Vector3(Rim, H - 2 * Rim, D), Bev, wood);
        // (the back board, the strut behind it down to the counter, the brass plate on the frame's foot)
        HotelKit.HardBox(m, new Vector3(0, H / 2, -D / 2 + 4), new Vector3(W - 8, H - 8, 8), new Finish(WalnutDark, 0.8f));
        HotelKit.Rod(m, new Vector3(0, H * 0.62f, -D / 2), new Vector3(0, 0, -150), 9, wood, 6);
        HotelKit.BevelBox(m, new Vector3(0, Rim / 2, D / 2 + 3), new Vector3(110, 18, 6), 2, new Finish(Brass, 1f));
        // the print: its plane just behind the frame's face; each piece of the picture a little nearer than what it lies on
        float x0 = -W / 2 + Rim, x1 = W / 2 - Rim, y0 = Rim, y1 = H - Rim, z = D / 2 - 10;
        void Quad(int colour, float light, float ax, float ay, float bx, float by, float lift) =>
            HotelKit.Face(m, new Finish(colour, light), Front, new Vector3(ax, ay, z + lift), new Vector3(bx, ay, z + lift), new Vector3(bx, by, z + lift), new Vector3(ax, by, z + lift));
        void Poly(int colour, float light, float lift, params (float X, float Y)[] at) =>
            HotelKit.Face(m, new Finish(colour, light), Front, at.Select(p => new Vector3(p.X, p.Y, z + lift)).ToArray());
        float ground = y0 + (y1 - y0) * 0.34f;
        Quad(Sepia, 0.6f, x0, ground, x1, y1, 0);
        Quad(SepiaDark, 0.6f, x0, y0, x1, ground, 0);
        // (her car: its body, its cabin, two wheels)
        Quad(CarRed, 0.7f, x0 + 10, ground - 6, x0 + 120, ground + 40, 2);
        Poly(CarRed, 0.7f, 2, (x0 + 30, ground + 40), (x0 + 100, ground + 40), (x0 + 84, ground + 72), (x0 + 44, ground + 72));
        foreach (var wx in new[] { x0 + 32, x0 + 98 }) Quad(Inside, 0.4f, wx - 12, ground - 16, wx + 12, ground + 6, 4);
        // (Dottie: legs, body, arms -- one raised with the flask -- head and helmet)
        float cx = 30;
        Quad(Overalls, 0.8f, cx - 26, ground - 40, cx - 6, ground + 50, 4);
        Quad(Overalls, 0.8f, cx + 6, ground - 40, cx + 26, ground + 50, 4);
        Quad(Overalls, 0.8f, cx - 32, ground + 40, cx + 32, ground + 140, 5);
        Quad(Overalls, 0.8f, cx - 50, ground + 70, cx - 32, ground + 132, 5);
        Poly(Overalls, 0.8f, 5, (cx + 32, ground + 128), (cx + 32, ground + 106), (cx + 70, ground + 160), (cx + 56, ground + 172));
        Quad(Steel, 1f, cx + 58, ground + 166, cx + 78, ground + 214, 6);
        Quad(Skin, 0.8f, cx - 18, ground + 140, cx + 18, ground + 184, 6);
        Poly(Helmet, 1f, 7, (cx - 22, ground + 172), (cx + 22, ground + 172), (cx + 18, ground + 196), (cx - 18, ground + 196));
        Poly(Helmet, 1f, 7, (cx - 18, ground + 196), (cx + 18, ground + 196), (cx, ground + 202));
        return m.ToBody(header);
    }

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

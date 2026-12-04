using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// Island CX's secret arcade's own bodies (the user, 2026-12-03: a hidden video arcade on Island CX, underground, reached by a lift --
// ArcadeRoom builds the room). Each stands on the floor at its origin, its front towards +z (an actor's beta 0 looks along +z); a wall
// piece's back on z 0. On an entity of the arcade's own (CitadelProps.InstallOwn). Here the lift's doors (LiftShut, LiftOpen: 229-230):
// CX's riveted steel -- the jambs in the yellow and black chevrons of CX's own doors, the header over them with the lift's lamp (amber
// shut, green open), its arrows, the leaves ribbed, a band of chevrons along their foot, the sill; open, the leaves slid into the jambs.
// The room's walls and the machines are the families' (ArcadeProps.Walls/Cabinets/Games/Prizes.cs). The first arcade's bodies -- the car's
// back wall, Encounter's first cabinet and its marquee, the first neon sign, the change machine (231-235) -- went with the rebuild
// (2026-12-04): the room's own car, the cabinets family's Encounter, the prizes' neon and token changer took their places.
internal static partial class ArcadeProps
{
    public const int LiftShut = 229, LiftOpen = 230;

    // the lift's opening (half its width), its leaves' top, the jambs' outer edge, the doorway's height under its lintel
    public const float DoorHalf = 420, DoorTop = 1860, JambOuter = 640, Tall = 2048;

    // (the palette's ramps, lit: a face's light takes it up to nine steps along its ramp -- each base low enough to stay in it)
    private static readonly Finish Steel = new(3 * 16 + 5, 0.9f), SteelDark = new(3 * 16 + 2, 0.7f), Rib = new(3 * 16 + 4, 0.9f),
        HazardYellow = new(6 * 16 + 6, 0.9f), HazardBlack = new(3 * 16 + 0, 0.35f), Brass = new(6 * 16 + 5, 1), Stick = new(3 * 16 + 1, 0.6f);
    // (drawn as they are: the lamps, the strip light, the call button)
    private const int LampAmber = 6 * 16 + 14, LampGreen = 7 * 16 + 13, LampOff = 3 * 16 + 3, StripLight = 3 * 16 + 15, ButtonRed = 4 * 16 + 12;

    private const string What = "Island CX's arcade";
    internal static readonly (int Generic, string Name, Func<byte[], Body> Build)[] Bodies =
    {
        (LiftShut, "the arcade's lift, its doors shut", h => BuildLift(h, false)),
        (LiftOpen, "the arcade's lift, its doors open", h => BuildLift(h, true)),
    };
    // Every body of the arcade's: the room's own above, then the machines' families, each in a file of its own and a range of numbers of its
    // own -- ArcadeProps.Walls.cs (WallFirst-), ArcadeProps.Cabinets.cs (CabinetFirst-), ArcadeProps.Games.cs (GameFirst-), ArcadeProps.Prizes.cs (PrizeFirst-). (Properties,
    // not fields: a partial class's static fields across files start in no set order.)
    internal static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> AllBodies => Bodies.Concat(WallBodies).Concat(CabinetBodies).Concat(GameBodies).Concat(PrizeBodies);
    private static IEnumerable<(int, string, Func<byte[], Body>, short[]?)> Own => AllBodies.Select(b => (b.Generic, b.Name, b.Build, Box(b.Generic)));
    public static List<string> Install(string gameDirectory) => new() { Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own).Log };
    public static int Entity(string gameDirectory) => Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own).Entity;

    // The boxes they stand in, in the room's own axes as ArcadeRoom places them (all at beta 0: the engine never turns a box with its actor)
    public static short[]? Box(int generic) => generic switch
    {
        // (shut, a slab across the doorway's face: nobody walks into the car -- and Twinsen in the car as they shut on him isn't in it: a box
        // back over the whole car pushed him out through its far end, off the way up's zone; open, nothing -- Twinsen walks in and out under
        // the script, down the doorway's middle; the engine takes a body's own box as it changes, OBJECT.CPP InitBody. Its point is up under
        // the lintel, over his head: on the floor it stood on his line and stopped him in the doorway, walking on the spot)
        LiftShut => new short[] { -(short)JambOuter, 0, -40, (short)JambOuter, (short)Tall, 70 },
        LiftOpen => new short[] { -1, (short)(Tall - 2), -1, 1, (short)Tall, 1 },
        _ => WallBox(generic) ?? CabinetBox(generic) ?? GameBox(generic) ?? PrizeBox(generic),
    };

    private static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;

    // ---- the lift's doors: the face of the doorway in the wall at z 0, the car behind it (z < 0)
    private static Body BuildLift(byte[] header, bool open)
    {
        var m = new CarMesh(open ? "the arcade lift, open" : "the arcade lift, shut", new[] { -1 });
        const float jambMid = (DoorHalf + JambOuter) / 2, jambWide = JambOuter - DoorHalf, relief = 60;
        // the jambs and the header: CX's steel standing proud of the wall, bevelled
        foreach (var s in new[] { -1f, 1f })
            HotelKit.BevelBox(m, new Vector3(s * jambMid, DoorTop / 2, relief / 2), new Vector3(jambWide, DoorTop, relief), 18, Steel);
        HotelKit.BevelBox(m, new Vector3(0, (DoorTop + Tall) / 2, relief / 2), new Vector3(2 * JambOuter, Tall - DoorTop, relief), 18, Steel);
        // the jambs' chevrons, CX's yellow and black, slanting down towards the doorway
        foreach (var s in new[] { -1f, 1f })
            Chevrons(m, s * (DoorHalf + 22), s * (JambOuter - 22), 60, DoorTop - 60, relief + 4);
        // rivets down the jambs' outer edges and along the header
        for (var y = 200f; y < DoorTop - 100; y += 260)
            foreach (var s in new[] { -1f, 1f }) m.Ball(0, new Vector3(s * (JambOuter - 10), y, relief - 6), 9, 3 * 16 + 9);
        for (var x = -JambOuter + 90; x <= JambOuter - 90; x += 150) m.Ball(0, new Vector3(x, Tall - 26, relief + 2), 9, 3 * 16 + 9);
        // the lamp over the doors, amber while they're shut, green open; an arrow each side of it (up lit as he leaves, down as he comes)
        var lamp = new Vector3(0, (DoorTop + Tall) / 2, relief + 30);
        HotelKit.Lathe(m, lamp - new Vector3(0, 0, 30), Z, X, Y, new[] { (60f, 0f), (60f, 14f), (46f, 14f) }, 8, _ => SteelDark);
        m.Ball(0, lamp, 40, open ? LampGreen : LampAmber);
        foreach (var s in new[] { -1f, 1f })
        {
            var c = new Vector3(s * 200, lamp.Y, relief + 6);
            HotelKit.Unlit(m, open ? LampGreen : LampOff, Z, c + new Vector3(-36, -s * 26, 0), c + new Vector3(36, -s * 26, 0), c + new Vector3(0, s * 30, 0));
        }
        // the call button, right of the doors on the wall: a steel plate, its button
        var call = new Vector3(JambOuter + 150, 1150, 0);
        HotelKit.HardBox(m, call + new Vector3(0, 0, 14), new Vector3(130, 240, 28), SteelDark);
        m.Ball(0, call + new Vector3(0, 30, 34), 22, open ? LampGreen : ButtonRed);
        m.Ball(0, call + new Vector3(0, -50, 30), 10, 3 * 16 + 9);
        // the sill
        HotelKit.HardBox(m, new Vector3(0, 8, 20), new Vector3(2 * DoorHalf, 16, 40), SteelDark);
        if (!open)
        {
            // the leaves, meeting in the middle, set back in the jambs: ribbed, a seam between them, chevrons along their foot
            foreach (var s in new[] { -1f, 1f })
            {
                HotelKit.HardBox(m, new Vector3(s * DoorHalf / 2, DoorTop / 2, 12), new Vector3(DoorHalf - 4, DoorTop, 24), Steel);
                // (each rib its front and its top and underside: the three faces seen, the points kept for the rest)
                foreach (var y in new[] { 620f, 1040f, 1460f })
                {
                    float x0 = s * 45, x1 = s * (DoorHalf - 45), y0 = y - 25, y1 = y + 25;
                    HotelKit.Face(m, Rib, Z, new Vector3(x0, y0, 36), new Vector3(x1, y0, 36), new Vector3(x1, y1, 36), new Vector3(x0, y1, 36));
                    HotelKit.Face(m, Rib, Y, new Vector3(x0, y1, 24), new Vector3(x1, y1, 24), new Vector3(x1, y1, 36), new Vector3(x0, y1, 36));
                    HotelKit.Face(m, SteelDark, -Y, new Vector3(x0, y0, 24), new Vector3(x1, y0, 24), new Vector3(x1, y0, 36), new Vector3(x0, y0, 36));
                }
                Chevrons(m, s * 10, s * (DoorHalf - 10), 40, 400, 27, 80, 70);
            }
            HotelKit.Unlit(m, 3 * 16 + 0, Z, new Vector3(-5, 0, 26), new Vector3(5, 0, 26), new Vector3(5, DoorTop, 26), new Vector3(-5, DoorTop, 26));
        }
        else
        {
            // (the leaves slid into the jambs: their edges just showing)
            foreach (var s in new[] { -1f, 1f })
                HotelKit.HardBox(m, new Vector3(s * (DoorHalf - 25), DoorTop / 2, 12), new Vector3(50, DoorTop, 24), Steel);
        }
        return m.ToBody(header);
    }

    // Slanting bands from x0 to x1, y0 to y1, on the plane z, facing +z, yellow and black in turn -- the
    // bands wholly inside, a black margin where they would be cut
    private static void Chevrons(CarMesh m, float x0, float x1, float y0, float y1, float z, float band = 150, float slant = 120)
    {
        HotelKit.Face(m, HazardBlack, Z, new Vector3(x0, y0, z - 1), new Vector3(x1, y0, z - 1), new Vector3(x1, y1, z - 1), new Vector3(x0, y1, z - 1));
        var k = 0;
        for (var b = y0 + 20; b + band + slant <= y1 - 20; b += band, k++)
        {
            if (k % 2 == 1) continue;
            // (falling towards x0 -- the doorway's side)
            HotelKit.Face(m, HazardYellow, Z, new Vector3(x0, b, z), new Vector3(x1, b + slant, z), new Vector3(x1, b + slant + band, z), new Vector3(x0, b + band, z));
        }
    }

    // (ARCADE.CPP's glyphs, a row a byte, its five pixels the low bits, the left one first)
    private static byte[]? Glyph(char c)
    {
        if (c >= 'a' && c <= 'z') c = (char)(c - 'a' + 'A');
        if (c >= 'A' && c <= 'Z') return Letters[c - 'A'];
        if (c >= '0' && c <= '9') return Digits[c - '0'];
        return c switch { ':' => new byte[] { 0x00, 0x0C, 0x0C, 0x00, 0x0C, 0x0C, 0x00 }, '-' => new byte[] { 0x00, 0x00, 0x00, 0x1F, 0x00, 0x00, 0x00 }, _ => null };
    }
    private static readonly byte[][] Letters =
    {
        new byte[] { 0x0E, 0x11, 0x11, 0x1F, 0x11, 0x11, 0x11 }, new byte[] { 0x1E, 0x11, 0x11, 0x1E, 0x11, 0x11, 0x1E }, new byte[] { 0x0E, 0x11, 0x10, 0x10, 0x10, 0x11, 0x0E },
        new byte[] { 0x1E, 0x11, 0x11, 0x11, 0x11, 0x11, 0x1E }, new byte[] { 0x1F, 0x10, 0x10, 0x1E, 0x10, 0x10, 0x1F }, new byte[] { 0x1F, 0x10, 0x10, 0x1E, 0x10, 0x10, 0x10 },
        new byte[] { 0x0E, 0x11, 0x10, 0x17, 0x11, 0x11, 0x0F }, new byte[] { 0x11, 0x11, 0x11, 0x1F, 0x11, 0x11, 0x11 }, new byte[] { 0x0E, 0x04, 0x04, 0x04, 0x04, 0x04, 0x0E },
        new byte[] { 0x07, 0x02, 0x02, 0x02, 0x02, 0x12, 0x0C }, new byte[] { 0x11, 0x12, 0x14, 0x18, 0x14, 0x12, 0x11 }, new byte[] { 0x10, 0x10, 0x10, 0x10, 0x10, 0x10, 0x1F },
        new byte[] { 0x11, 0x1B, 0x15, 0x15, 0x11, 0x11, 0x11 }, new byte[] { 0x11, 0x11, 0x19, 0x15, 0x13, 0x11, 0x11 }, new byte[] { 0x0E, 0x11, 0x11, 0x11, 0x11, 0x11, 0x0E },
        new byte[] { 0x1E, 0x11, 0x11, 0x1E, 0x10, 0x10, 0x10 }, new byte[] { 0x0E, 0x11, 0x11, 0x11, 0x15, 0x12, 0x0D }, new byte[] { 0x1E, 0x11, 0x11, 0x1E, 0x14, 0x12, 0x11 },
        new byte[] { 0x0F, 0x10, 0x10, 0x0E, 0x01, 0x01, 0x1E }, new byte[] { 0x1F, 0x04, 0x04, 0x04, 0x04, 0x04, 0x04 }, new byte[] { 0x11, 0x11, 0x11, 0x11, 0x11, 0x11, 0x0E },
        new byte[] { 0x11, 0x11, 0x11, 0x11, 0x11, 0x0A, 0x04 }, new byte[] { 0x11, 0x11, 0x11, 0x15, 0x15, 0x15, 0x0A }, new byte[] { 0x11, 0x11, 0x0A, 0x04, 0x0A, 0x11, 0x11 },
        new byte[] { 0x11, 0x11, 0x11, 0x0A, 0x04, 0x04, 0x04 }, new byte[] { 0x1F, 0x01, 0x02, 0x04, 0x08, 0x10, 0x1F },
    };
    private static readonly byte[][] Digits =
    {
        new byte[] { 0x0E, 0x11, 0x13, 0x15, 0x19, 0x11, 0x0E }, new byte[] { 0x04, 0x0C, 0x04, 0x04, 0x04, 0x04, 0x0E }, new byte[] { 0x0E, 0x11, 0x01, 0x02, 0x04, 0x08, 0x1F },
        new byte[] { 0x1F, 0x02, 0x04, 0x02, 0x01, 0x11, 0x0E }, new byte[] { 0x02, 0x06, 0x0A, 0x12, 0x1F, 0x02, 0x02 }, new byte[] { 0x1F, 0x10, 0x1E, 0x01, 0x01, 0x11, 0x0E },
        new byte[] { 0x06, 0x08, 0x10, 0x1E, 0x11, 0x11, 0x0E }, new byte[] { 0x1F, 0x01, 0x02, 0x04, 0x08, 0x08, 0x08 }, new byte[] { 0x0E, 0x11, 0x11, 0x0E, 0x11, 0x11, 0x0E },
        new byte[] { 0x0E, 0x11, 0x11, 0x0F, 0x01, 0x02, 0x0C },
    };

    // where two lines meet: n1 . p = d1 and n2 . p = d2
    private static Vector2 Meet(Vector2 n1, float d1, Vector2 n2, float d2)
    {
        var det = n1.X * n2.Y - n1.Y * n2.X;
        return new Vector2((d1 * n2.Y - n1.Y * d2) / det, (n1.X * d2 - d1 * n2.X) / det);
    }

    // A simple polygon cut into triangles (ear clipping), as indices into it
    private static List<(int, int, int)> EarClip(Vector2[] poly)
    {
        var idx = Enumerable.Range(0, poly.Length).ToList();
        var area = 0f;
        for (var i = 0; i < poly.Length; i++) { var a = poly[i]; var b = poly[(i + 1) % poly.Length]; area += a.X * b.Y - b.X * a.Y; }
        var ccw = area > 0;
        static float Cross(Vector2 o, Vector2 a, Vector2 b) => (a.X - o.X) * (b.Y - o.Y) - (a.Y - o.Y) * (b.X - o.X);
        var tris = new List<(int, int, int)>();
        var guard = 0;
        while (idx.Count > 3 && guard++ < 1000)
        {
            for (var k = 0; k < idx.Count; k++)
            {
                int ia = idx[(k + idx.Count - 1) % idx.Count], ib = idx[k], ic = idx[(k + 1) % idx.Count];
                var turn = Cross(poly[ia], poly[ib], poly[ic]);
                if (ccw ? turn <= 0 : turn >= 0) continue;
                var inside = false;
                foreach (var ip in idx)
                {
                    if (ip == ia || ip == ib || ip == ic) continue;
                    float d1 = Cross(poly[ia], poly[ib], poly[ip]), d2 = Cross(poly[ib], poly[ic], poly[ip]), d3 = Cross(poly[ic], poly[ia], poly[ip]);
                    if (ccw ? d1 >= 0 && d2 >= 0 && d3 >= 0 : d1 <= 0 && d2 <= 0 && d3 <= 0) { inside = true; break; }
                }
                if (inside) continue;
                tris.Add((ia, ib, ic));
                idx.RemoveAt(k);
                break;
            }
        }
        if (idx.Count == 3) tris.Add((idx[0], idx[1], idx[2]));
        return tris;
    }
}

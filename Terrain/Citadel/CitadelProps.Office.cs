using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Citadel;

// Stella Entities' office (scene 392) dressed anew (the user, 2026-11-16/17: "we need to refresh the decor to give it a new look. Let's put a
// large animal skin rug on the floor. It doesn't even need to be an animal that exists. Let's move the desk from being straight in front of
// Twinsen when he enters the room to being by the left side wall ... and put a large bed into the room, with some black silk sheets perhaps
// with a moon and stars on them"):
//   - OfficeDesk: a writing desk in dark wood, a green leather top, a pedestal of drawers at each end with brass knobs, a brass lamp with a
//     white globe at its left end, papers and an inkpot -- its front +z, its length along x (stood against the west wall, turned to face
//     the room);
//   - MoonBed: a big bed, its head -z against a wall -- a tall wooden headboard with a gold crescent moon on it, a black silk cover hanging
//     down its sides, printed with gold crescent moons and pale stars, turned back under two black silk pillows;
//   - the beast's hide (BeastFirst on, tiles of a picture as the chamber's rugs are, CitadelProps.Rugs): a creature that never was -- a
//     purple hide with lilac bands, four splayed legs with white claws, a tufted tail, a horned head with yellow eyes, its head +x.
internal static partial class CitadelProps
{
    public const int OfficeDesk = 185, MoonBed = 186, BeastFirst = 189, BeastMost = 10, BeastStitch = 52;
    public const float DeskHalf = 750, DeskDepth = 320, DeskTop = 740;
    public const float BedHalf = 800, BedLength = 1100, BedTop = 540;
    private const int DeskWood = 1 * 16 + 4, DeskWoodDark = 1 * 16 + 2, DeskLeather = 8 * 16 + 3, DeskBrass = 6 * 16 + 9, DeskGlobe = 3 * 16 + 15, DeskPaper = 3 * 16 + 14,
        SilkBlack = 13 * 16 + 0, SilkShade = 3 * 16 + 0, SilkSheen = 13 * 16 + 2, HeadVelvet = 13 * 16 + 3, HeadButton = 13 * 16 + 1, MoonGold = 6 * 16 + 12, StarPale = 6 * 16 + 15, BedWood = 1 * 16 + 2;

    // (both remodelled 2026-12-03, the club's total revisit -- E:/dump/TEMP/dec03/club/CLUB_REMODEL_SPEC.md: the same footprints and
    // heights, modelled the Imperial Hotel's way, HotelKit)
    private static readonly Finish OfficeWoodF = new(18, 1f), OfficeWoodTopF = new(19, 1f), OfficeWarmF = new(20, 1f), OfficeLeatherF = new(130, 0.85f),
        SilkF = new(208, 0.75f), SilkSheenF = new(209, 1f), HeadVelvetF = new(210, 0.9f);

    public static Body BuildOfficeDesk(byte[] header)
    {
        var m = new CarMesh("the office's desk", new[] { -1 }) { Limit = 1100 };
        const float W = DeskHalf, D = DeskDepth, Top = DeskTop, Slab = 50, PedW = 380;
        // the top, bevelled, a green leather pad let into it in a thin brass edge
        HotelKit.BevelBox(m, new Vector3(0, Top - Slab / 2, 0), new Vector3(2 * W, Slab, 2 * D), 16, OfficeWoodF, OfficeWoodTopF);
        HotelKit.BevelBox(m, new Vector3(0, Top + 3, 0), new Vector3(2 * W - 160, 6, 2 * D - 120), 3, ClubBrassF, OfficeLeatherF);
        // a pedestal at each end: its sides, a dark plinth, three raised drawer fronts filling its front, a brass knob on each
        foreach (var sx in new[] { -1f, 1f })
        {
            var cx = sx * (W - PedW / 2 - 20);
            foreach (var side in new[] { -1f, 1f })
                HotelKit.HardBox(m, new Vector3(cx + side * (PedW / 2 - 15), (Top - Slab + 60) / 2, 0), new Vector3(30, Top - Slab - 60, 2 * D - 40), OfficeWoodF);
            HotelKit.HardBox(m, new Vector3(cx, 30, -10), new Vector3(PedW - 10, 60, 2 * D - 60), new Finish(16, 0.6f));
            var each = (Top - Slab - 60) / 3;
            for (var k = 0; k < 3; k++)
            {
                var y = 60 + each * (k + 0.5f);
                ClubRaised(m, new Vector3(cx, y, D - 20), PedW / 2 - 30, each / 2 - 3, 16, 16, OfficeWarmF);
                HotelKit.Orb(m, new Vector3(cx, y, D + 14), 18, ClubBrassF, 6, 3);
            }
        }
        // between them: an apron with a drawer under the top, a raised panel at the back of the knee hole
        const float Knee = W - PedW - 20 - 30;
        HotelKit.HardBox(m, new Vector3(0, Top - Slab - 55, -10), new Vector3(2 * Knee + 30, 110, 2 * D - 60), OfficeWoodF);
        ClubRaised(m, new Vector3(0, Top - Slab - 55, D - 40), Knee - 20, 48, 12, 12, OfficeWarmF);
        HotelKit.Orb(m, new Vector3(0, Top - Slab - 55, D - 8), 16, ClubBrassF, 6, 3);
        ClubRaised(m, new Vector3(0, (Top - Slab - 110 + 80) / 2, -D + 60), Knee - 10, (Top - Slab - 110 - 80) / 2, 12, 22, OfficeWoodF);
        // the lamp at its left end, at the back: a turned brass foot and stem, the white glass globe banded green (the hall's lamps')
        var lamp = new Vector3(-W + 200, Top + 6, -D + 130);
        HotelKit.Turned(m, lamp, new[] { (0f, 0f), (84f, 0f), (86f, 12f), (62f, 26f), (20f, 40f), (16f, 56f), (0f, 56f) }, 8, ClubBrassF);
        HotelKit.Rod(m, lamp + new Vector3(0, 50, 0), lamp + new Vector3(0, 250, 0), 14, ClubBrassF);
        HotelKit.Lathe(m, lamp + new Vector3(0, 246, 0), Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ,
            new[] { (0f, 0f), (26f, 0f), (58f, 24f), (64f, 40f), (94f, 78f), (106f, 136f), (98f, 192f), (68f, 232f), (28f, 248f), (0f, 254f) }, 8,
            k => k < 3 ? ClubBrassF : k == 4 ? ClubGlassBandF : ClubGlassF);
        // papers on the pad, an inkpot and its quill
        HotelKit.Unlit(m, DeskPaper, Vector3.UnitY, new Vector3(-120, Top + 9, -110), new Vector3(150, Top + 9, -140), new Vector3(190, Top + 9, 100), new Vector3(-80, Top + 9, 130));
        HotelKit.Unlit(m, DeskPaper - 2, Vector3.UnitY, new Vector3(-170, Top + 12, -40), new Vector3(60, Top + 12, -100), new Vector3(120, Top + 12, 70), new Vector3(-110, Top + 12, 130));
        var ink = new Vector3(W - 250, Top + 6, -D + 120);
        HotelKit.Turned(m, ink, new[] { (0f, 0f), (40f, 0f), (46f, 10f), (46f, 50f), (30f, 70f), (16f, 74f), (16f, 88f), (0f, 88f) }, 6, new Finish(48, 0.6f));
        HotelKit.Rod(m, ink + new Vector3(0, 60, 0), ink + new Vector3(-60, 300, -60), 9, new Finish(41, 0.7f), 4);
        return m.ToBody(header);
    }

    public static Body BuildMoonBed(byte[] header)
    {
        var m = new CarMesh("the office's bed", new[] { -1 }) { Limit = 1100 };
        // (the silk hangs only a little over the bed's wooden sides: hanging to the floor it read as a grey side to a brown bed -- the user,
        // 2026-11-17, "the side of the bed is grey but the rest of it is brown, let's make it all brown")
        const float W = BedHalf, L = BedLength, Top = BedTop, Hang = 80;
        // four turned posts, tall at the head
        foreach (var sx in new[] { -1f, 1f })
            foreach (var sz in new[] { -1f, 1f })
                HotelKit.Post(m, new Vector3(sx * (W - 40), 0, sz * (L - 40)), sz < 0 ? 1240 : 600, 24, sz < 0 ? 2 : 1, OfficeWoodF);
        // (each side board only its outer face, a chamfer and its top edge, in pieces along it: as a box, the left board's inner face was
        // drawn over the cover, a brown triangle across it; nothing inside the bed shows)
        const int BoardPieces = 4;
        foreach (var sx in new[] { -1f, 1f })
            for (var j = 0; j < BoardPieces; j++)
            {
                float z0 = -L + 70 + (2 * L - 140) * j / BoardPieces, z1 = -L + 70 + (2 * L - 140) * (j + 1) / BoardPieces, xo = sx * (W - 7), xc = sx * (W - 25), xi = sx * (W - 53);
                HotelKit.Face(m, OfficeWoodF, new Vector3(sx, 0, 0), new Vector3(xo, 150, z0), new Vector3(xo, 150, z1), new Vector3(xo, Top - 68, z1), new Vector3(xo, Top - 68, z0));
                HotelKit.Face(m, OfficeWoodF, new Vector3(sx, 1, 0), new Vector3(xo, Top - 68, z0), new Vector3(xo, Top - 68, z1), new Vector3(xc, Top - 50, z1), new Vector3(xc, Top - 50, z0));
                HotelKit.Face(m, OfficeWarmF, Vector3.UnitY, new Vector3(xc, Top - 50, z0), new Vector3(xc, Top - 50, z1), new Vector3(xi, Top - 50, z1), new Vector3(xi, Top - 50, z0));
            }
        // the footboard: a raised panel between the foot posts, its back plain, a rounded rail along its top
        ClubRaised(m, new Vector3(0, 400, L - 30), W - 70, 170, 16, 26, OfficeWoodF, OfficeWarmF);
        HotelKit.Face(m, OfficeWoodF, -Vector3.UnitZ, new Vector3(-W + 70, 230, L - 32), new Vector3(W - 70, 230, L - 32), new Vector3(W - 70, 570, L - 32), new Vector3(-W + 70, 570, L - 32));
        HotelKit.Rod(m, new Vector3(-W + 40, 590, L - 30), new Vector3(W - 40, 590, L - 30), 30, OfficeWoodF);
        // the headboard upholstered (the user, 2026-11-17: "Let's make the headboard uppolstered"): a plum velvet pad deep-buttoned in
        // diamonds, between a rounded wooden rail over it and one under it -- the gold crescent moon on the top rail
        const float PadLow = Top - 20, PadHigh = 1170, PadFront = -L + 30 + 34;
        HotelKit.Cushion(m, new Vector3(0, (PadLow + PadHigh) / 2, -L + 30), new Vector3(W - 50, (PadHigh - PadLow) / 2, 34), 8, HeadVelvetF, 16, 5);
        HotelKit.Rod(m, new Vector3(-W + 40, PadHigh + 30, -L + 30), new Vector3(W - 40, PadHigh + 30, -L + 30), 42, OfficeWoodF);
        HotelKit.Rod(m, new Vector3(-W + 40, PadLow - 24, -L + 30), new Vector3(W - 40, PadLow - 24, -L + 30), 30, OfficeWoodF);
        var buttons = new List<(float X, float Y)>();
        for (var row = 0; row < 3; row++)
            for (var x = -W + 160 + (row % 2) * 140f; x <= W - 150; x += 280)
                buttons.Add((x, PadLow + 130 + row * 190));
        foreach (var (x, y) in buttons)
        {
            m.Sphere(m.P(0, new Vector3(x, y, PadFront + 6)), 16, HeadButton);
            // (the creases to the buttons diagonally above it: the diamonds)
            foreach (var (ox, oy) in buttons.Where(o => MathF.Abs(o.Y - y - 190) < 1 && MathF.Abs(MathF.Abs(o.X - x) - 140) < 1))
                m.Rod(0, new Vector3(x, y, PadFront + 3), new Vector3(ox, oy, PadFront + 3), HeadButton);
        }
        Crescent(m, new Vector3(0, PadHigh + 30, -L + 30 + 46), 32, false, MoonGold);
        // the cover: black silk over the mattress, hanging a little over its sides in soft folds
        HotelKit.Face(m, SilkF, Vector3.UnitY, new Vector3(-W + 40, Top, -L + 60), new Vector3(W - 40, Top, -L + 60), new Vector3(W - 40, Top, L - 60), new Vector3(-W + 40, Top, L - 60));
        HotelKit.Drape(m, new Vector3(-W + 40, Top, L - 60), new Vector3(-W + 40, Top, -L + 60), Hang, 6, 16, -Vector3.UnitX, SilkF);
        HotelKit.Drape(m, new Vector3(W - 40, Top, -L + 60), new Vector3(W - 40, Top, L - 60), Hang, 6, 16, Vector3.UnitX, SilkF);
        // turned back at the head -- the sheet's band and its rolled fold -- and the two pillows on it
        HotelKit.Face(m, SilkSheenF, Vector3.UnitY, new Vector3(-W + 40, Top + 4, -L + 470), new Vector3(W - 40, Top + 4, -L + 470), new Vector3(W - 40, Top + 4, -L + 620), new Vector3(-W + 40, Top + 4, -L + 620));
        HotelKit.Rod(m, new Vector3(-W + 44, Top + 22, -L + 630), new Vector3(W - 44, Top + 22, -L + 630), 28, SilkSheenF);
        foreach (var sx in new[] { -1f, 1f })
            HotelKit.Cushion(m, new Vector3(sx * (W / 2 - 10), Top + 64, -L + 270), new Vector3(W / 2 - 90, 60, 170), 3, new Finish(208, 0.95f), 10, 4);
        // the print: gold crescent moons and pale stars over the cover's top
        foreach (var (x, z, r) in new[] { (-420f, 0f, 120f), (300f, 300f, 140f), (-150f, 640f, 110f), (460f, 820f, 100f) })
            Crescent(m, new Vector3(x, Top + 5, z), r, true, MoonGold);
        foreach (var (x, z) in new[] { (-560f, 330f), (60f, 60f), (560f, -60f), (160f, 520f), (-470f, 850f), (-60f, 920f), (600f, 520f), (-260f, -150f), (330f, 860f) })
            Star(m, new Vector3(x, Top + 6, z), 55, StarPale);
        return m.ToBody(header);
    }

    // a crescent moon, a strip of quads round half a circle thickest at its middle (its points shared along it): lying flat (on y) or
    // standing facing +z
    private static void Crescent(CarMesh m, Vector3 at, float r, bool flat, int colour)
    {
        const int N = 7;
        Vector3 On(float a, float k) { var p = new Vector3(MathF.Cos(a) * r * k, 0, MathF.Sin(a) * r * k); return flat ? at + p : at + new Vector3(p.X, -p.Z, 0); }
        var outer = new int[N + 1];
        var inner = new int[N + 1];
        for (var i = 0; i <= N; i++)
        {
            var t = i / (float)N;
            var a = MathF.PI / 2 + t * MathF.PI;
            outer[i] = m.P(0, On(a, 1));
            inner[i] = m.P(0, On(a, 1 - 0.6f * MathF.Sin(t * MathF.PI)));
        }
        for (var i = 0; i < N; i++)
        {
            var q = new[] { outer[i], outer[i + 1], inner[i + 1], inner[i] };
            if (flat) m.Up(q, colour, unlit: true);
            else m.In(q, colour, at + new Vector3(0, 0, 400), unlit: true);
        }
    }

    // a four-pointed star lying flat: two thin diamonds across each other
    private static void Star(CarMesh m, Vector3 at, float r, int colour)
    {
        m.Up(new[] { m.P(0, at + new Vector3(-r, 0, 0)), m.P(0, at + new Vector3(0, 0, -r * 0.3f)), m.P(0, at + new Vector3(r, 0, 0)), m.P(0, at + new Vector3(0, 0, r * 0.3f)) }, colour, unlit: true);
        m.Up(new[] { m.P(0, at + new Vector3(0, 1, -r)), m.P(0, at + new Vector3(r * 0.3f, 1, 0)), m.P(0, at + new Vector3(0, 1, r)), m.P(0, at + new Vector3(-r * 0.3f, 1, 0)) }, colour, unlit: true);
    }

    // The beast's hide, a picture made from its shape: its body an oval, four splayed legs ending in clawed paws, a long tufted tail, a horned
    // head to the right with yellow eyes -- purple, banded lilac, its edge darker
    private static readonly Dictionary<char, int> BeastColours = new()
    {
        ['p'] = 13 * 16 + 3, ['P'] = 13 * 16 + 7, ['l'] = 13 * 16 + 12,['w'] = 3 * 16 + 15, ['y'] = 6 * 16 + 12, ['k'] = 3 * 16 + 0, ['h'] = 6 * 16 + 14, ['r'] = 4 * 16 + 3,
    };
    public static readonly string[] BeastRows = BeastPicture(48, 32);
    private static string[] BeastPicture(int width, int height)
    {
        float Seg(float u, float v, float ax, float az, float bx, float bz)
        {
            float dx = bx - ax, dz = bz - az, t = Math.Clamp(((u - ax) * dx + (v - az) * dz) / (dx * dx + dz * dz), 0, 1);
            float ex = u - (ax + t * dx), ez = v - (az + t * dz);
            return MathF.Sqrt(ex * ex + ez * ez);
        }
        char Fill(float u, float v)
        {
            // the eyes and the nose, the claws first
            foreach (var s in new[] { -1f, 1f })
            {
                if ((u - 16.5f) * (u - 16.5f) + (v - s * 2.2f) * (v - s * 2.2f) < 1.1f) return 'y';
                if ((u - 21.6f) * (u - 21.6f) + (v - s * 0.9f) * (v - s * 0.9f) < 0.5f) return 'k';
                // horns: back from the head's top, curving out
                if (Seg(u, v, 15, s * 4.2f, 12.5f, s * 8.6f) < 1.0f || Seg(u, v, 12.5f, s * 8.6f, 10.2f, s * 9.6f) < 0.7f) return 'h';
                foreach (var (ax, az, bx, bz) in new[] { (6f, 6f, 10.5f, 12.5f), (-9f, 6f, -13.5f, 12.5f) })
                {
                    // a paw's claws: three points past its end
                    float dx = bx - ax, dz = s * (bz - az), n = MathF.Sqrt(dx * dx + dz * dz);
                    var (fx, fz) = (dx / n, dz / n);
                    for (var k = -1; k <= 1; k++)
                    {
                        float cx = bx + fx * 2.9f + -fz * k * 1.3f, cz = s * bz + fz * 2.9f + fx * k * 1.3f;
                        if ((u - cx) * (u - cx) + (v - cz) * (v - cz) < 0.45f) return 'w';
                    }
                }
            }
            if ((u - 20.5f) * (u - 20.5f) / 4f + v * v / 1.2f < 0.35f && u > 21.2f) return 'r';
            return '\0';
        }
        bool Inside(float u, float v)
        {
            if ((u + 2) * (u + 2) / (13.5f * 13.5f) + v * v / (8.5f * 8.5f) < 1) return true;                       // the body
            if ((u - 15) * (u - 15) + v * v < 5.2f * 5.2f) return true;                                                // the head
            if ((u - 19.5f) * (u - 19.5f) / (2.8f * 2.8f) + v * v / (3f * 3f) < 1) return true;                       // the snout
            foreach (var s in new[] { -1f, 1f })
            {
                if (Seg(u, v, 6, s * 6, 10.5f, s * 12.5f) < 2.3f || (u - 10.5f) * (u - 10.5f) + (v - s * 12.5f) * (v - s * 12.5f) < 2.6f * 2.6f) return true;
                if (Seg(u, v, -9, s * 6, -13.5f, s * 12.5f) < 2.3f || (u + 13.5f) * (u + 13.5f) + (v - s * 12.5f) * (v - s * 12.5f) < 2.6f * 2.6f) return true;
            }
            if (Seg(u, v, -15, 0, -19.5f, 1.8f) < 1.3f || Seg(u, v, -19.5f, 1.8f, -22.5f, 0.6f) < 1.1f) return true;   // the tail
            return false;
        }
        var rows = new char[height][];
        for (var r = 0; r < height; r++)
        {
            rows[r] = new char[width];
            for (var c = 0; c < width; c++)
            {
                float u = c - width / 2f + 0.5f, v = r - height / 2f + 0.5f;
                var mark = Fill(u, v);
                if (mark != '\0') { rows[r][c] = mark; continue; }
                if (!Inside(u, v)) { rows[r][c] = ' '; continue; }
                var edge = !Inside(u + 1, v) || !Inside(u - 1, v) || !Inside(u, v + 1) || !Inside(u, v - 1);
                if (edge) { rows[r][c] = 'p'; continue; }
                // (the tail's tuft lilac; bands across the back, curving forward from the spine)
                if (u < -21) { rows[r][c] = 'l'; continue; }
                var band = (u + 0.45f * MathF.Abs(v) + 40) % 5f;
                rows[r][c] = band < 1.3f && u < 12 ? 'l' : 'P';
            }
        }
        return rows.Select(r => new string(r)).ToArray();
    }
    public static readonly List<(int C0, int C1, int R0, int R1)> BeastTiles = PictureTiles(BeastRows, 8, BeastColours);
    private static Body BuildBeastTile(byte[] header, (int C0, int C1, int R0, int R1) t)
    {
        var m = new CarMesh("the beast's hide", new[] { -1 });
        Stitched(m, t.C0, t.C1, t.R0, t.R1, (c, r) => BeastRows[r][c], Corners(m, (c, r) => new Vector3((c - t.C0) * BeastStitch, 0, (r - t.R0) * BeastStitch)),
                 BeastColours, new Vector3(0, -100, 0), Grow);
        return m.ToBody(header);
    }
    private static short[]? BeastTileBox(int generic)
    {
        if (generic < BeastFirst || generic >= BeastFirst + Math.Min(BeastMost, BeastTiles.Count)) return null;
        var k = BeastTiles[generic - BeastFirst];
        return new short[] { 0, -16, 0, (short)((k.C1 - k.C0) * BeastStitch), 0, (short)((k.R1 - k.R0) * BeastStitch) };
    }
    public static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> OfficeBodies() =>
        new (int, string, Func<byte[], Body>)[] { (OfficeDesk, "the office's desk", BuildOfficeDesk), (MoonBed, "the office's bed", BuildMoonBed) }
        .Concat(BeastTiles.Take(BeastMost).Select((t, k) => (BeastFirst + k, $"the beast's hide, tile {k + 1}", (Func<byte[], Body>)(h => BuildBeastTile(h, t)))));
}

using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// Island CX's secret arcade's own bodies (the user, 2026-12-03: a hidden video arcade on Island CX, underground, reached by a lift --
// ArcadeRoom builds the room). Each stands on the floor at its origin, its front towards +z (an actor's beta 0 looks along +z); a wall
// piece's back on z 0. On an entity of the arcade's own (CitadelProps.InstallOwn), generics 229-:
//   - the lift's doors in the hall's back wall (LiftShut, LiftOpen): CX's riveted steel -- the jambs in the yellow and black chevrons of
//     CX's own doors, the header over them with the lift's lamp (amber shut, green open), its arrows, the leaves ribbed, a band of
//     chevrons along their foot, the sill; open, the leaves slid into the jambs, their edges showing;
//   - the lift car's back wall (CarBack), at the far end of the doorway the car is: ribbed steel panels, a brass handrail on standoffs,
//     the floor buttons, a strip light under the ceiling;
//   - Encounter HD's cabinet (EncounterCabinet: Mickael "Dbug" Pointier's Oric game, ported with his permission -- SOURCES/ENCOUNTER):
//     an upright in the classic profile -- its side panels bevelled, the bevels its yellow T-moulding, the kick panel and its coin door,
//     the control panel's lip and slope with the stick and two buttons, the screen sloped back in its black bezel showing the game's
//     look (a location's picture over its text), the marquee overhanging; its marquee's lettering a body of its own (EncounterMarquee,
//     "ENCOUNTER HD" and "BY DBUG": the cabinet's points and the letters' together pass the engine's 550), placed with it.
internal static class ArcadeProps
{
    public const int LiftShut = 229, LiftOpen = 230, CarBack = 231, EncounterCabinet = 232, EncounterMarquee = 233;

    // the lift's opening (half its width), its leaves' top, the jambs' outer edge, the doorway's height under its lintel (ArcadeRoom: the
    // gap in the back wall is 1024 wide, its lintel the wall's cap 2048 over the floor), how deep the car (the doorway) is behind the face
    public const float DoorHalf = 420, DoorTop = 1860, JambOuter = 640, Tall = 2048, CarDeep = 1024;
    // the cabinet: half its width, its back and its front's furthest (the control panel's lip), its height
    public const float CabHalf = 350, CabBack = -420, CabFront = 440, CabTall = 1900;

    // (the palette's ramps, lit: a face's light takes it up to nine steps along its ramp -- each base low enough to stay in it)
    private static readonly Finish Steel = new(3 * 16 + 5, 0.9f), SteelDark = new(3 * 16 + 2, 0.7f), Rib = new(3 * 16 + 4, 0.9f),
        HazardYellow = new(6 * 16 + 6, 0.9f), HazardBlack = new(3 * 16 + 0, 0.35f), Brass = new(6 * 16 + 5, 1),
        CabinetBlue = new(12 * 16 + 3, 0.8f), CabinetBlueDark = new(12 * 16 + 1, 0.6f), Moulding = new(6 * 16 + 7, 1),
        PanelBlack = new(3 * 16 + 1, 0.5f), CoinSteel = new(3 * 16 + 4, 0.8f), Stick = new(3 * 16 + 1, 0.6f), StickBall = new(4 * 16 + 5, 1);
    // (drawn as they are: the lamps, the screen's picture, the marquee's glow and letters, the coin slots)
    private const int LampAmber = 6 * 16 + 14, LampGreen = 7 * 16 + 13, LampOff = 3 * 16 + 3, StripLight = 3 * 16 + 15, ButtonRed = 4 * 16 + 12,
        ButtonYellow = 6 * 16 + 14, ScreenBlack = 3 * 16 + 0, SkyBlue = 12 * 16 + 10, HillGreen = 7 * 16 + 7, RoofRed = 4 * 16 + 9, WallWhite = 3 * 16 + 13,
        TextWhite = 3 * 16 + 14, TextYellow = 6 * 16 + 13, MarqueeBlack = 3 * 16 + 0, MarqueeYellow = 6 * 16 + 15, MarqueeCyan = 10 * 16 + 14,
        MarqueeRed = 4 * 16 + 13, CoinRed = 4 * 16 + 12;

    private const string What = "Island CX's arcade";
    internal static readonly (int Generic, string Name, Func<byte[], Body> Build)[] Bodies =
    {
        (LiftShut, "the arcade's lift, its doors shut", h => BuildLift(h, false)),
        (LiftOpen, "the arcade's lift, its doors open", h => BuildLift(h, true)),
        (CarBack, "the arcade lift car's back wall", BuildCarBack),
        (EncounterCabinet, "Encounter HD's cabinet", BuildCabinet),
        (EncounterMarquee, "Encounter HD's marquee lettering", BuildMarquee),
    };
    private static IEnumerable<(int, string, Func<byte[], Body>, short[]?)> Own => Bodies.Select(b => (b.Generic, b.Name, b.Build, Box(b.Generic)));
    public static List<string> Install(string gameDirectory) => new() { Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own).Log };
    public static int Entity(string gameDirectory) => Citadel.CitadelProps.InstallOwn(gameDirectory, What, Own).Entity;

    // The boxes they stand in, in the room's own axes as ArcadeRoom places them (all at beta 0: the engine never turns a box with its actor)
    public static short[]? Box(int generic) => generic switch
    {
        // (shut, a slab across the doorway's face: nobody walks into the car -- and Twinsen in the car as they shut on him isn't in it: a box
        // back over the whole car pushed him out through its far end, off the way up's zone; open, nothing -- Twinsen walks in and out under
        // the script; the engine takes a body's own box as it changes, OBJECT.CPP InitBody)
        LiftShut => new short[] { -(short)JambOuter, 0, -40, (short)JambOuter, (short)Tall, 70 },
        LiftOpen => new short[] { -1, 0, -1, 1, 1, 1 },
        CarBack => new short[] { -512, 0, 0, 512, (short)Tall, 90 },
        EncounterCabinet => new short[] { -(short)CabHalf, 0, (short)CabBack, (short)CabHalf, (short)CabTall, (short)CabFront },
        EncounterMarquee => new short[] { -1, 0, -1, 1, 1, 1 },
        _ => null,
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

    // ---- the car's back wall, at the far end of the doorway, facing the doors
    private static Body BuildCarBack(byte[] header)
    {
        var m = new CarMesh("the arcade lift car's back wall", new[] { -1 });
        HotelKit.HardBox(m, new Vector3(0, Tall / 2, 20), new Vector3(1024, Tall, 40), Steel);
        // ribbed panels
        foreach (var x in new[] { -340f, 0f, 340f })
            HotelKit.BevelBox(m, new Vector3(x, Tall / 2 - 40, 48), new Vector3(36, Tall - 200, 16), 6, Rib);
        // the handrail on its standoffs
        HotelKit.Lathe(m, new Vector3(-440, 900, 100), X, Y, Z, new[] { (0f, 0f), (20f, 0f), (20f, 880f), (0f, 880f) }, 6, _ => Brass);
        foreach (var x in new[] { -400f, 400f })
            HotelKit.Lathe(m, new Vector3(x, 900, 40), Z, X, Y, new[] { (14f, 0f), (14f, 60f) }, 6, _ => Brass);
        // the floor buttons: a plate, up (lit) and down
        HotelKit.BevelBox(m, new Vector3(250, 1250, 50), new Vector3(140, 300, 20), 8, SteelDark);
        m.Ball(0, new Vector3(250, 1310, 64), 20, LampAmber);
        m.Ball(0, new Vector3(250, 1210, 64), 20, 3 * 16 + 8);
        // the strip light under the ceiling
        HotelKit.HardBox(m, new Vector3(0, Tall - 60, 60), new Vector3(900, 60, 40), SteelDark);
        HotelKit.Unlit(m, StripLight, -Y, new Vector3(-420, Tall - 91, 44), new Vector3(420, Tall - 91, 44), new Vector3(420, Tall - 91, 76), new Vector3(-420, Tall - 91, 76));
        HotelKit.Unlit(m, StripLight, Z, new Vector3(-420, Tall - 88, 81), new Vector3(420, Tall - 88, 81), new Vector3(420, Tall - 62, 81), new Vector3(-420, Tall - 62, 81));
        return m.ToBody(header);
    }

    // ---- Encounter HD's cabinet. Its side profile (z forward, y up), round from the back's foot: the kick panel, the control panel's
    // overhang, its lip and slope, the screen sloping back, under the marquee's overhang, the marquee, the top, the back
    private static readonly Vector2[] Profile =
    {
        new(CabBack, 0), new(300, 0), new(300, 820), new(CabFront, 900), new(CabFront, 950), new(250, 1060), new(130, 1560), new(230, 1600),
        new(230, CabTall), new(CabBack, CabTall),
    };
    private const int KickEdge = 1, UnderPanelEdge = 2, LipEdge = 3, PanelEdge = 4, ScreenEdge = 5, UnderMarqueeEdge = 6, MarqueeEdge = 7, TopEdge = 8, BackEdge = 9;
    private const float Bevel = 26;

    private static Body BuildCabinet(byte[] header)
    {
        var m = new CarMesh("Encounter HD's cabinet", new[] { -1 });
        int n = Profile.Length;
        // (each edge's outward normal in the profile's plane, z and y)
        var normals = Enumerable.Range(0, n).Select(i => { var d = Profile[(i + 1) % n] - Profile[i]; return Vector2.Normalize(new Vector2(d.Y, -d.X)); }).ToArray();
        // the side panels: their faces inset by the bevel (the profile's edges each moved in, met with the next's), the bevels round
        // them -- the T-moulding
        var inset = new Vector2[n];
        for (var i = 0; i < n; i++)
        {
            int p = (i + n - 1) % n;
            inset[i] = Meet(normals[p], Vector2.Dot(normals[p], Profile[i]) - Bevel, normals[i], Vector2.Dot(normals[i], Profile[i]) - Bevel);
        }
        float side = CabHalf, inner = CabHalf - Bevel;
        static Vector3 V(float x, Vector2 zy) => new(x, zy.Y, zy.X);
        foreach (var s in new[] { -1f, 1f })
        {
            foreach (var (a, b, c) in EarClip(inset))
                HotelKit.Face(m, CabinetBlue, s * X, V(s * side, inset[a]), V(s * side, inset[b]), V(s * side, inset[c]));
            for (var i = 0; i < n; i++)
            {
                if (i == 0) continue;   // (the foot: on the floor)
                var j = (i + 1) % n;
                var nrm = new Vector3(s, normals[i].Y, normals[i].X);
                HotelKit.Face(m, Moulding, nrm, V(s * side, inset[i]), V(s * side, inset[j]), V(s * inner, Profile[j]), V(s * inner, Profile[i]));
            }
        }
        // the faces between the side panels, edge by edge
        for (var i = 1; i < n; i++)
        {
            var j = (i + 1) % n;
            var f = i switch
            {
                KickEdge or TopEdge => CabinetBlue,
                BackEdge or UnderPanelEdge or UnderMarqueeEdge => CabinetBlueDark,
                _ => PanelBlack,
            };
            var nrm = new Vector3(0, normals[i].Y, normals[i].X);
            if (i == MarqueeEdge)
                HotelKit.Unlit(m, MarqueeBlack, nrm, V(-inner, Profile[i]), V(inner, Profile[i]), V(inner, Profile[j]), V(-inner, Profile[j]));
            else
                HotelKit.Face(m, f, nrm, V(-inner, Profile[i]), V(inner, Profile[i]), V(inner, Profile[j]), V(-inner, Profile[j]));
        }
        // the marquee's glow: a cyan rule over the lettering and a red one under it
        {
            var a = Profile[MarqueeEdge];
            var zz = a.X + 3;
            foreach (var (y, colour) in new[] { (CabTall - 46f, MarqueeCyan), (1640f, MarqueeRed) })
                HotelKit.Unlit(m, colour, Z, new Vector3(-inner + 20, y, zz), new Vector3(inner - 20, y, zz), new Vector3(inner - 20, y + 14, zz), new Vector3(-inner + 20, y + 14, zz));
        }
        // the coin door on the kick panel: its plate, two slots lit red, the reject buttons
        HotelKit.BevelBox(m, new Vector3(0, 470, 306), new Vector3(250, 300, 12), 5, CoinSteel);
        foreach (var s in new[] { -1f, 1f })
        {
            var c = new Vector3(s * 60, 540, 313);
            HotelKit.Unlit(m, CoinRed, Z, c + new Vector3(-22, -40, 0), c + new Vector3(22, -40, 0), c + new Vector3(22, 40, 0), c + new Vector3(-22, 40, 0));
            HotelKit.Unlit(m, 3 * 16 + 0, Z, c + new Vector3(-4, -30, 1), c + new Vector3(4, -30, 1), c + new Vector3(4, 30, 1), c + new Vector3(-4, 30, 1));
            m.Ball(0, new Vector3(s * 60, 420, 316), 12, 3 * 16 + 10);
        }
        // the control panel's slope: the stick (its ball red) and two buttons
        {
            Vector2 a = Profile[PanelEdge], b = Profile[ScreenEdge];
            Vector3 On(float x, float t, float up) { var zy = Vector2.Lerp(a, b, t) + normals[PanelEdge] * up; return V(x, zy); }
            var axis = new Vector3(0, normals[PanelEdge].Y, normals[PanelEdge].X);
            var u = Vector3.Normalize(Vector3.Cross(axis, X)); var w = X;
            HotelKit.Lathe(m, On(-150, 0.45f, 0), axis, w, u, new[] { (46f, 0f), (46f, 10f), (12f, 10f), (12f, 150f), (0f, 150f) }, 8, k => k < 2 ? PanelBlack : Stick);
            HotelKit.Orb(m, On(-150, 0.45f, 170), 42, StickBall, 8, 4);
            m.Ball(0, On(60, 0.5f, 16), 26, ButtonRed);
            m.Ball(0, On(170, 0.42f, 16), 26, ButtonYellow);
        }
        // the screen, sloped back in its bezel: the game's look -- a location's picture (sky, hills, a cottage) over its text lines
        {
            Vector2 a = Profile[ScreenEdge], b = Profile[ScreenEdge + 1];
            var nrm = new Vector3(0, normals[ScreenEdge].Y, normals[ScreenEdge].X);
            Vector3 On(float x, float t) { var zy = Vector2.Lerp(a, b, t) + normals[ScreenEdge] * 3; return V(x, zy); }
            void Rect(int colour, float xa, float xb, float ta, float tb) => HotelKit.Unlit(m, colour, nrm, On(xa, ta), On(xb, ta), On(xb, tb), On(xa, tb));
            const float sx = 250;
            Rect(ScreenBlack, -sx, sx, 0.06f, 0.94f);
            Vector3 Up(Vector3 p) => p + nrm * 2;
            void Top(int colour, float xa, float xb, float ta, float tb) => HotelKit.Unlit(m, colour, nrm, Up(On(xa, ta)), Up(On(xb, ta)), Up(On(xb, tb)), Up(On(xa, tb)));
            // (its picture over the top half and a little; its text under it)
            Top(SkyBlue, -sx + 20, sx - 20, 0.42f, 0.90f);
            Top(HillGreen, -sx + 20, sx - 20, 0.42f, 0.58f);
            Top(WallWhite, -60, 90, 0.56f, 0.70f);
            HotelKit.Unlit(m, RoofRed, nrm, Up(Up(On(-80, 0.70f))), Up(Up(On(110, 0.70f))), Up(Up(On(15, 0.80f))));
            foreach (var (t, w, colour) in new[] { (0.34f, 380f, TextYellow), (0.26f, 300f, TextWhite), (0.18f, 340f, TextWhite), (0.10f, 160f, TextWhite) })
                Top(colour, -sx + 30, -sx + 30 + w, t, t + 0.035f);
        }
        return m.ToBody(header);
    }

    // ---- the marquee's lettering, in the arcade's own 5 x 7 pixel font (ARCADE.CPP's PixGlyph -- the bezel round the game says the same)
    private static Body BuildMarquee(byte[] header)
    {
        var m = new CarMesh("Encounter HD's marquee lettering", new[] { -1 });
        var z = Profile[MarqueeEdge].X + 4;
        Lettering(m, "ENCOUNTER HD", 8, 1752, z, MarqueeYellow);
        Lettering(m, "BY DBUG", 5, 1672, z, 3 * 16 + 14);
        return m.ToBody(header);
    }

    // A line of text centred on x 0, its foot at y, each pixel `px` square on the plane z facing +z, in runs: a glyph's pixels joined
    // into rectangles (a row's run, grown down while the next rows have the same) -- so few points
    private static void Lettering(CarMesh m, string text, float px, float y, float z, int colour)
    {
        var width = text.Length * 6 - 1;
        var left = -width * px / 2;
        for (var k = 0; k < text.Length; k++)
        {
            if (Glyph(text[k]) is not { } g) continue;
            var used = new bool[7, 5];
            for (var r = 0; r < 7; r++)
                for (var c = 0; c < 5; c++)
                {
                    if (used[r, c] || (g[r] >> (4 - c) & 1) == 0) continue;
                    var c1 = c;
                    while (c1 + 1 < 5 && !used[r, c1 + 1] && (g[r] >> (4 - (c1 + 1)) & 1) == 1) c1++;
                    var r1 = r;
                    bool Row(int rr) { for (var cc = c; cc <= c1; cc++) if (used[rr, cc] || (g[rr] >> (4 - cc) & 1) == 0) return false; return true; }
                    while (r1 + 1 < 7 && Row(r1 + 1)) r1++;
                    for (var rr = r; rr <= r1; rr++) for (var cc = c; cc <= c1; cc++) used[rr, cc] = true;
                    float x0 = left + (k * 6 + c) * px, x1 = left + (k * 6 + c1 + 1) * px, yTop = y + (7 - r) * px, yBot = y + (7 - r1 - 1) * px;
                    HotelKit.Unlit(m, colour, Z, new Vector3(x0, yBot, z), new Vector3(x1, yBot, z), new Vector3(x1, yTop, z), new Vector3(x0, yTop, z));
                }
        }
    }

    // (ARCADE.CPP's glyphs, a row a byte, its five pixels the low bits, the left one first)
    private static byte[]? Glyph(char c) => c switch
    {
        'B' => new byte[] { 0x1E, 0x11, 0x11, 0x1E, 0x11, 0x11, 0x1E },
        'C' => new byte[] { 0x0E, 0x11, 0x10, 0x10, 0x10, 0x11, 0x0E },
        'D' => new byte[] { 0x1E, 0x11, 0x11, 0x11, 0x11, 0x11, 0x1E },
        'E' => new byte[] { 0x1F, 0x10, 0x10, 0x1E, 0x10, 0x10, 0x1F },
        'G' => new byte[] { 0x0E, 0x11, 0x10, 0x17, 0x11, 0x11, 0x0F },
        'H' => new byte[] { 0x11, 0x11, 0x11, 0x1F, 0x11, 0x11, 0x11 },
        'N' => new byte[] { 0x11, 0x11, 0x19, 0x15, 0x13, 0x11, 0x11 },
        'O' => new byte[] { 0x0E, 0x11, 0x11, 0x11, 0x11, 0x11, 0x0E },
        'R' => new byte[] { 0x1E, 0x11, 0x11, 0x1E, 0x14, 0x12, 0x11 },
        'T' => new byte[] { 0x1F, 0x04, 0x04, 0x04, 0x04, 0x04, 0x04 },
        'U' => new byte[] { 0x11, 0x11, 0x11, 0x11, 0x11, 0x11, 0x0E },
        'Y' => new byte[] { 0x11, 0x11, 0x11, 0x0A, 0x04, 0x04, 0x04 },
        _ => null,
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

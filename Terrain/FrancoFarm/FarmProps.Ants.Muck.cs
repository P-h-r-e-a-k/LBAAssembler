using System.Numerics;
using LbaBodyStudio;
using static LBAAssembler.Terrain.FrancoFarm.AntKit;

namespace LBAAssembler.Terrain.FrancoFarm;

// The ant floor's muck (the north-west, FarmRoom.Ants.cs's plan): the scrapers push the alleys' muck into the cross channel (sunk a layer:
// the floor's), the channel runs into the reception pit (sunk two) against the manure lift's boot; an auger lifts it out of the pit and
// spouts it into the boot's loading hopper (FarmRoom.LiftLoading, the lift agent's) -- so the muck is seen going all the way from the ants
// to the lift that carries it up to the grow floor. The pit fenced (yellow rails, a danger board), a lamp over it; the muck yard's heap on
// its raised bed with a fork in it, shovels against the rock, a barrow of muck, the hose reel and its hose, the pressure washer, a lamp; and
// at the stairs' landing the byre's notice board and its boot dip.
internal static class AntMuck
{
    public const int MuckPit = 72, MuckHeap = 73, LandingBoard = 74, ChannelRails = 79, MuckReel = 200, MuckHose = 201;

    // ---- the plan (the room's units): the pit's middle (cells x 14-15, z 12-15; its floor two layers down), the heap's (cells x 18-20,
    // z 10-11, a layer up), the notice board's (cell x 52, z 12: east of the landing)
    public static readonly (int X, int Z) PitAt = (15 * 512, 14 * 512), HeapAt = (19 * 512 + 256, 11 * 512), BoardAt = (27100, 6400);
    // the cross channel (cells x 7-24, z 16-17, sunk a layer): its middle
    public static readonly (int X, int Z) ChannelAt = (8192, 17 * 512);
    public const int ChannelHalfX = 4608, ChannelHalfZ = 512;
    // where the auger's spout pours (the room's units; its mouth's height over the main level): over the lift's loading hopper
    public static readonly (int X, int Y, int Z) SpoutMouth = (PitAt.X - 500, 700, PitAt.Z + 60);
    // the lamps (x, z): over the pit, over the heap, the board's
    public static IEnumerable<(int X, int Z)> Lamps => new[] { (PitAt.X, PitAt.Z - 700), (HeapAt.X + 300, HeapAt.Z - 160), (BoardAt.X, BoardAt.Z + 300) };

    private static readonly Finish Slurry = new(1 * 16 + 4, 1f), Disinfect = new(9 * 16 + 4, 1f), Ink = new(3 * 16 + 1, 0.5f);

    public static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> Bodies => new (int, string, Func<byte[], Body>)[]
    {
        (MuckPit, "the muck's reception pit: its rails and the auger up to the lift's hopper", BuildPit),
        (MuckHeap, "the muck yard: the heap, its fork and board, the barrow and the lamp", BuildHeap),
        (MuckReel, "the muck yard's hose reel on the rock and the shovel against it", BuildReel),
        (MuckHose, "the muck yard's hose across the yard and its lance", BuildHose),
        (LandingBoard, "the byre's notice board and boot dip", BuildBoard),
        (ChannelRails, "the cross channel's rails", BuildChannelRails),
    };

    // (the pit's box from its floor over the whole pit: nobody walks or falls into it; the heap's over its bed and the barrow (the hose reel
    // west of it a stop, FarmProps.Stops.cs); the board's over its boot dip too -- zvcheck had him wading 670 into it)
    public static short[]? Box(int generic) => generic switch
    {
        MuckPit => new short[] { -512, 0, -1024, 512, 1800, 1024 },
        MuckHeap => new short[] { -800, -256, -512, 1600, 1000, 1100 },
        // (west of the heap, bodies of their own: drawn in the heap's box they came after Twinsen wherever he stood south-west of it -- the
        // user, 2026-12-11: "Some of the object draw order in the Farm is wrong causing Twinsen to appear behind objects instead of in front
        // of them"; the reel and the shovel against the rock in the box the reel's stop had (StopMuckTools), the hose flat on the yard, walked
        // over and drawn before him (SORT.CPP SortFloorFirst: a walk-over's box no more than 64 high))
        MuckReel => new short[] { -2034, -256, -512, -880, 1000, -185 },
        MuckHose => new short[] { -1720, -256, -190, -600, -200, 1100 },
        LandingBoard => new short[] { -564, 0, -90, 450, 1800, 764 },
        // (the channel's from its floor over the whole channel: walked along the cross walk or out of the yard, Twinsen stops at its rails
        // rather than dropping a layer into it, where he could not walk out)
        ChannelRails => new short[] { -ChannelHalfX, 0, -ChannelHalfZ, ChannelHalfX, 900, ChannelHalfZ },
        _ => null,
    };

    // ================================================================================================================================
    // The reception pit (the origin its floor's middle, two layers under the main level: the main level at y 512; the hopper west of it,
    // the channel pouring in over its south lip): the rails round its north and east edges (yellow posts, two rails, the hazard toe
    // board), a danger board on them; the muck in it, heaped where the channel pours in, its wet sheen; the channel's steel lip; the
    // auger -- its intake in the muck, its tube up west to its head, the motor and gearbox, the spout down into the hopper -- on its
    // A-frame; a lamp on the corner post over it.
    private static Body BuildPit(byte[] header)
    {
        const string name = "the muck's reception pit";
        var m = Mesh(name);
        const float Main = 512;
        // the rails
        var corner = new Vector3(540, Main, -1052);
        foreach (var p in new[] { new Vector3(-470, Main, -1052), new Vector3(40, Main, -1052), corner, new Vector3(540, Main, -380), new Vector3(540, Main, 320), new Vector3(540, Main, 990) })
            Post(m, p, 1040, 34, Yellow, 6);
        foreach (var rh in new[] { 500f, 980f })
            Pipe(m, 24, Galv, 6, 70, 8, new Vector3(-500, Main + rh, -1052), new Vector3(540, Main + rh, -1052), new Vector3(540, Main + rh, 1010));
        for (var k = 0; k < 6; k++)
        {
            // the toe board in hazard stripes, yellow and black
            var f = k % 2 == 0 ? Yellow : Rubber;
            if (k < 2) Bar(m, new Vector3(-500 + k * 520, Main + 70, -1040), new Vector3(-500 + (k + 1) * 520, Main + 70, -1040), Y, 140, 24, 0, f);
            else Bar(m, new Vector3(528, Main + 70, -1040 + (k - 2) * 512), new Vector3(528, Main + 70, -1040 + (k - 1) * 512), Y, 140, 24, 0, f);
        }
        Sign(m, new Vector3(566, Main + 760, -30), X, 620, 200, Yellow, "DANGER", 24, 3 * 16 + 1, RedPaint);
        // the muck: heaped at the south where the channel pours over its lip, lumps, the wet sheen
        HotelKit.Cushion(m, new Vector3(0, 70, 720), new Vector3(470, 150, 300), 2.2f, DungWet, 10, 4);
        foreach (var (x, z, r) in new[] { (-260f, 200f, 150f), (230f, -320f, 120f), (-120f, -700f, 170f), (300f, 420f, 110f) })
            HotelKit.Cushion(m, new Vector3(x, r * 0.35f, z), new Vector3(r, r * 0.45f, r * 0.8f), 2.2f, Dung, 6, 3);
        Face(m, Slurry, Y, new Vector3(-420, 4, -900), new Vector3(150, 4, -960), new Vector3(300, 4, -150), new Vector3(-380, 4, 80));
        Lit(m, Glint, Y, new Vector3(-200, 6, -640), new Vector3(-20, 6, -680), new Vector3(10, 6, -600), new Vector3(-170, 6, -560));
        Bar(m, new Vector3(-512, 220, 1024), new Vector3(512, 220, 1024), Y, 80, 30, 0, SteelDark);
        // the auger: the intake's flared hood in the muck, the tube up to the head (flanges along it), the head's gearbox and motor, the spout
        var foot = new Vector3(220, 60, 300);
        var head = new Vector3(-330, Main + 940, 60);
        var axis = Vector3.Normalize(head - foot);
        var side = Vector3.Normalize(Vector3.Cross(axis, Y));
        var up = Vector3.Cross(side, axis);
        HotelKit.Lathe(m, foot - axis * 60, axis, side, up, new[] { (230f, 0f), (220f, 40f), (112f, 210f), (112f, 240f) }, 8, _ => Galv);
        Pipe(m, 108, Galv, 8, 0, -1, foot + axis * 230, head);
        foreach (var t in new[] { 0.32f, 0.62f, 0.9f })
            HotelKit.Lathe(m, Vector3.Lerp(foot, head, t), axis, side, up, new[] { (0f, -16f), (140f, -16f), (140f, 16f), (0f, 16f) }, 8, _ => GalvDark);
        // (the screw's flights showing in the intake)
        for (var k = 0; k < 4; k++)
        {
            var a = k * MathF.PI / 2;
            var p = foot + axis * (40 + k * 45) + (side * MathF.Cos(a) + up * MathF.Sin(a)) * 150;
            Bar(m, foot + axis * (40 + k * 45), p, axis, 34, 20, 0, Steel);
        }
        HardOn(m, head + axis * 40 - Y * 160, new Vector3(320, 300, 300), 24, Housing, HousingDark);
        HotelKit.Lathe(m, head + axis * 60 + Y * 160, axis, side, up, new[] { (0f, 0f), (120f, 0f), (120f, 330f), (90f, 360f), (0f, 360f) }, 8, _ => BluePaint);
        var mouth = new Vector3(SpoutMouth.X - PitAt.X, Main + SpoutMouth.Y, SpoutMouth.Z - PitAt.Z);
        Pipe(m, 96, Galv, 8, 90, 0, head - axis * 20, head + new Vector3(-80, -60, 0), mouth + Y * 180, mouth);
        HotelKit.Lathe(m, mouth, -Y, X, Z, new[] { (100f, 0f), (150f, 120f), (156f, 150f) }, 8, _ => GalvDark);
        // its A-frame on the pit's floor
        var mid = Vector3.Lerp(foot, head, 0.5f) - up * 110;
        foreach (var lz in new[] { -260f, 420f })
            Bar(m, new Vector3(mid.X + 30, 0, lz), mid, X, 70, 70, 12, GalvDark);
        Bar(m, new Vector3(mid.X + 30, 300, -200), new Vector3(mid.X + 30, 300, 360), Y, 50, 50, 8, GalvDark);
        // the lamp on the corner post, its arm out over the pit
        Pipe(m, 26, Galv, 6, 0, 8, corner + Y * 1040, corner + Y * 2500);
        Bar(m, corner + new Vector3(60, 2440, 0), new Vector3(-80, Main + 2440, -1052), Y, 60, 80, 10, Galv);
        Pipe(m, 10, GalvDark, 5, 0, -1, new Vector3(0, Main + 2440, -1052), new Vector3(0, Main + 2440, -700));
        HangingLamp(m, new Vector3(0, Main + 2080, -700), 300, Enamel);
        return Done(m, header, name);
    }

    // ================================================================================================================================
    // The muck yard (the origin the heap's bed's middle, a layer up: the yard's floor at y -256; north the rock): the heap -- mounds of muck
    // dark and wet, straw in it -- a fork stuck in it, a shovel leaning on the rock, a board painted MUCK HEAP; a barrow loaded with muck in
    // the yard by it; the hose reel on the rock, its hose down across the yard towards the pit, its lance; a lamp
    // on a bracket off the rock.
    private static Body BuildHeap(byte[] header)
    {
        const string name = "the muck yard";
        var m = Mesh(name);
        const float Yard = -256;
        // the heap
        HotelKit.Cushion(m, new Vector3(0, 250, 20), new Vector3(680, 430, 420), 2.2f, Dung, 12, 5);
        HotelKit.Cushion(m, new Vector3(-360, 300, 150), new Vector3(360, 280, 300), 2.2f, DungWet, 8, 4);
        HotelKit.Cushion(m, new Vector3(430, 140, -60), new Vector3(330, 170, 300), 2.2f, Dung, 8, 4);
        foreach (var (x, y, z) in new[] { (-200f, 640f, 60f), (160f, 580f, 210f), (380f, 330f, 120f), (-520f, 420f, 300f) })
            Hard(m, new Vector3(x, y, z), new Vector3(130, 24, 70), 4, StrawDark);
        Shovel(m, new Vector3(120, 420, 80), new Vector3(300, 1480, 280), Galv, Timber, fork: true);
        Sign(m, new Vector3(-180, 1250, -496), Z, 760, 200, Board, "MUCK HEAP", 20, 1 * 16 + 1, TimberDark);
        // the barrow in the yard: its tray (a tub, its rim rolled), the muck in it, the wheel at its east end, the handles and legs
        var b = new Vector3(1180, Yard, 720);
        HardOn(m, b + new Vector3(-40, 330, 0), new Vector3(560, 220, 460), 30, GreenPaint);
        Pipe(m, 18, GreenPaint, 6, 40, -1, b + new Vector3(-340, 560, -250), b + new Vector3(260, 560, -250), b + new Vector3(260, 560, 250), b + new Vector3(-340, 560, 250), b + new Vector3(-340, 560, -230));
        HotelKit.Cushion(m, b + new Vector3(-40, 590, 0), new Vector3(260, 110, 200), 2.2f, DungWet, 8, 4);
        Wheel(m, b + new Vector3(420, 160, 0), Z, 160, 90, Rubber, SteelDark);
        foreach (var s in new[] { -1f, 1f })
        {
            Pipe(m, 16, GalvDark, 6, 40, 10, b + new Vector3(420, 160, s * 70), b + new Vector3(100, 360, s * 190), b + new Vector3(-750, 600, s * 230));
            Hard(m, b + new Vector3(-700, 600, s * 230), new Vector3(140, 40, 40), 4, RubberLight);
            Bar(m, b + new Vector3(-280, 330, s * 190), b + new Vector3(-300, 0, s * 200), Z, 30, 30, 0, GalvDark);
        }
        // the lamp on its bracket off the rock
        Bar(m, new Vector3(300, 2300, -512), new Vector3(300, 2300, -120), Y, 60, 80, 10, GalvDark);
        HangingLamp(m, new Vector3(300, 1980, -160), 140, Enamel);
        return Done(m, header, name);
    }

    // The hose reel on the rock west of the heap (the heap's origin), its hose down to the yard, and the shovel against the rock by it.
    private static readonly Vector3 ReelAt = new(-1700, 700, -400), HoseFoot = new(-1680, -256 + 22, -150);
    private static Body BuildReel(byte[] header)
    {
        const string name = "the muck yard's hose reel";
        var m = Mesh(name);
        const float Yard = -256;
        Shovel(m, new Vector3(-960, Yard, -330), new Vector3(-930, 980, -490), Steel, Timber);
        var reel = ReelAt;
        Hard(m, reel + new Vector3(0, 0, -90), new Vector3(220, 420, 30), 6, SteelDark);
        HotelKit.Lathe(m, reel + new Vector3(0, 0, -70), Z, X, Y, new[] { (0f, 0f), (330f, 0f), (330f, 24f), (230f, 40f), (230f, 180f), (330f, 196f), (330f, 220f), (0f, 220f) }, 10,
            i => i == 3 ? Hose : RedPaint);
        Pipe(m, 22, Hose, 6, 150, 0, reel + new Vector3(0, -200, 90), HoseFoot);
        return Done(m, header, name);
    }

    // The hose across the yard from the reel's foot towards the pit, its lance and nozzle: flat on the yard (the heap's origin), walked over.
    private static Body BuildHose(byte[] header)
    {
        const string name = "the muck yard's hose";
        var m = Mesh(name);
        const float Yard = -256;
        Pipe(m, 22, Hose, 6, 150, 0, HoseFoot, new Vector3(-1500, Yard + 22, 500), new Vector3(-1250, Yard + 22, 900), new Vector3(-980, Yard + 22, 1000));
        Pipe(m, 14, SteelDark, 5, 0, 6, new Vector3(-980, Yard + 26, 1000), new Vector3(-640, Yard + 40, 1060));
        Hard(m, new Vector3(-1000, Yard + 40, 1000), new Vector3(90, 60, 60), 4, Yellow);
        return Done(m, header, name);
    }

    // ================================================================================================================================
    // The byre's notice board at the stairs' landing (its middle the origin; it faces south): two timber legs, a framed board under a little
    // roof, painted: ANT BYRE, DIP BOOTS, SHUT GATES; a caged lamp on its head; the boot dip's tray before it, its disinfectant, a brush
    private static Body BuildBoard(byte[] header)
    {
        const string name = "the byre's notice board";
        var m = Mesh(name);
        foreach (var s in new[] { -1f, 1f }) Upright(m, new Vector3(s * 380, 0, 0), 1760, 90, TimberDark);
        // (the board before the legs, set in a frame of four chamfered timbers standing proud of it; a pitched roof over it -- two
        // slopes to a ridge, its fascia and its gable; cross feet under the legs: the user, 2026-12-11: "A lot of the farm models look
        // flat and need revisiting")
        HotelKit.HardBox(m, new Vector3(0, 1360, 62), new Vector3(880, 640, 30), Board);
        foreach (var sy in new[] { -1f, 1f })
            Bar(m, new Vector3(-476, 1360 + sy * 320, 76), new Vector3(476, 1360 + sy * 320, 76), Z, 62, 56, 15, TimberDark);
        foreach (var sx in new[] { -1f, 1f })
        {
            Bar(m, new Vector3(sx * 448, 1012, 76), new Vector3(sx * 448, 1708, 76), X, 56, 62, 15, TimberDark);
            Bar(m, new Vector3(sx * 380, 26, -80), new Vector3(sx * 380, 26, 150), X, 120, 52, 14, TimberDark);
        }
        // its roof
        {
            const float Ridge = 1930, Eave = 1790, Rz = 10, Front = 200, Back = -150, Hw = 540, T = 34;
            Vector3 R(float x, float y, float z) => new(x, y, z);
            Face(m, RedPaint, new Vector3(0, 1, 0.74f), R(-Hw, Ridge, Rz), R(Hw, Ridge, Rz), R(Hw, Eave, Front), R(-Hw, Eave, Front));
            Face(m, RedDark, new Vector3(0, 1, -0.74f), R(-Hw, Ridge, Rz), R(Hw, Ridge, Rz), R(Hw, Eave + 10, Back), R(-Hw, Eave + 10, Back));
            Face(m, RedDark, Z, R(-Hw, Eave, Front), R(Hw, Eave, Front), R(Hw, Eave - T, Front), R(-Hw, Eave - T, Front));
            Face(m, new Finish(4 * 16 + 2, 0.8f), X, R(Hw, Ridge, Rz), R(Hw, Eave, Front), R(Hw, Eave - T, Front), R(Hw, Ridge - T, Rz));
            Face(m, new Finish(4 * 16 + 2, 0.8f), X, R(Hw, Ridge, Rz), R(Hw, Ridge - T, Rz), R(Hw, Eave + 10 - T, Back), R(Hw, Eave + 10, Back));
            Pipe(m, 17, RedDark, 5, 0, 6, R(-Hw - 10, Ridge + 4, Rz), R(Hw + 10, Ridge + 4, Rz));
        }
        Text(m, "ANT BYRE", new Vector3(-TextWidth("ANT BYRE", 26) / 2, 1630, 79), X, -Y, 26, Z, 4 * 16 + 3, 0.6f);
        Text(m, "DIP BOOTS", new Vector3(-TextWidth("DIP BOOTS", 18) / 2, 1440, 79), X, -Y, 18, Z, 1 * 16 + 1, 0.4f);
        Text(m, "SHUT GATES", new Vector3(-TextWidth("SHUT GATES", 18) / 2, 1290, 79), X, -Y, 18, Z, 1 * 16 + 1, 0.4f);
        // the caged lamp on the ridge
        Hard(m, new Vector3(0, 1960, 10), new Vector3(140, 50, 100), 6, SteelDark);
        GlowOrb(m, new Vector3(0, 2050, 10), 50, Glow, GlowWarm);
        foreach (var a in new[] { 0f, 1.57f, 3.14f, 4.71f })
            Pipe(m, 6, SteelDark, 4, 0, -1, new Vector3(MathF.Cos(a) * 64, 1990, 10 + MathF.Sin(a) * 64), new Vector3(MathF.Cos(a) * 64, 2120, 10 + MathF.Sin(a) * 64));
        // the boot dip before it: a rubber tray, hollow, its rim and its walls down to the disinfectant; the scrubbing brush beside it,
        // its bristles and its handle
        var d = new Vector3(-200, 0, 520);
        Basin(m, d + new Vector3(-360, 0, -240), d + new Vector3(360, 96, 240), 44, 46, 14, Rubber, new Finish(3 * 16 + 0, 0.8f), Disinfect, RubberLight);
        Hard(m, d + new Vector3(500, 60, 0), new Vector3(220, 120, 140), 12, GreenPaint);
        for (var k = 0; k < 3; k++)
            HotelKit.HardBox(m, d + new Vector3(430 + k * 70, 138, 0), new Vector3(44, 40, 104), Ink);
        Pipe(m, 13, Timber, 5, 30, 6, d + new Vector3(500, 120, -50), d + new Vector3(500, 200, -110), d + new Vector3(500, 560, -150));
        return Done(m, header, name);
    }

    // ================================================================================================================================
    // The cross channel's rails (the origin the channel's middle on its floor, a layer under the main level: the main level at y 256):
    // yellow posts and two galvanised rails along its south edge (the alleys' and the yard's side: the scrapers push their muck in under
    // them), along its north edge east of the pit, and across its ends; the channel's lip plates along both edges, and a grating's frame
    // where it runs into the pit
    private static Body BuildChannelRails(byte[] header)
    {
        const string name = "the cross channel's rails";
        var m = Mesh(name);
        const float Main = 256, Hx = ChannelHalfX, Hz = ChannelHalfZ;
        const float NorthFrom = 0;          // (x: the pit's east edge -- west of it the pit and the lift's corner)
        for (var x = -Hx + 40; x < Hx - 200; x += 1536) Post(m, new Vector3(x, Main, Hz + 30), 960, 32, Yellow, 6);
        Post(m, new Vector3(Hx - 40, Main, Hz + 30), 960, 32, Yellow, 6);
        for (var x = NorthFrom + 40; x < Hx - 200; x += 1536) Post(m, new Vector3(x, Main, -Hz - 30), 960, 32, Yellow, 6);
        Post(m, new Vector3(Hx - 40, Main, -Hz - 30), 960, 32, Yellow, 6);
        Post(m, new Vector3(-Hx - 30, Main, 0), 960, 32, Yellow, 6);
        foreach (var rh in new[] { 470f, 900f })
        {
            Pipe(m, 22, Galv, 6, 40, -1, new Vector3(-Hx - 30, Main + rh, -Hz + 60), new Vector3(-Hx - 30, Main + rh, Hz + 30), new Vector3(Hx - 30, Main + rh, Hz + 30),
                new Vector3(Hx - 30, Main + rh, -Hz - 30), new Vector3(NorthFrom, Main + rh, -Hz - 30));
        }
        // the lip plates (steel angle on the channel's edges)
        Bar(m, new Vector3(-Hx, Main - 20, Hz - 12), new Vector3(Hx, Main - 20, Hz - 12), Y, 40, 24, 0, SteelDark);
        Bar(m, new Vector3(NorthFrom, Main - 20, -Hz + 12), new Vector3(Hx, Main - 20, -Hz + 12), Y, 40, 24, 0, SteelDark);
        // the muck along its floor: low wet ridges, a lump here and there
        foreach (var (x, w) in new[] { (-3000f, 700f), (-600f, 900f), (1900f, 800f), (3900f, 500f) })
            HotelKit.Cushion(m, new Vector3(x, 20, 60), new Vector3(w, 60, 300), 2.2f, x < 0 ? DungWet : Dung, 8, 3);
        // the grating's frame where it pours into the pit
        Bar(m, new Vector3(-1024, 6, -Hz + 30), new Vector3(0, 6, -Hz + 30), Y, 60, 12, 0, GalvDark);
        for (var k = 0; k < 5; k++)
            Bar(m, new Vector3(-980 + k * 230, 8, -Hz + 30), new Vector3(-980 + k * 230, 8, -Hz + 260), X, 24, 10, 0, GalvDark);
        return Done(m, header, name);
    }
}

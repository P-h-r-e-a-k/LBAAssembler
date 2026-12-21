using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Citadel;

// The fittings of Twinsen's new bathroom and kitchen (CitadelHouseRooms; the user, 2026-11-16: "a bathroom area, with toilet, sink, shower,
// and a large corner bath" and "a kitchen area" -- LBA1's house as the inspiration, its kitchen's long counter of cupboards with the sink and
// the hob and a tall glass-fronted cabinet at the end, its bath on a rug; the look the LBA2 house's: its brown woods, brass, teal): each built
// round its own place on the floor, its back to -z (a wall) unless it says otherwise. The rooms' cells: floor x 5-14, z 1-8; the north wall's
// face at z 512, the west wall's at x 2,560.
// Round 2 (the user, 2026-11-16 afternoon: "The shower, sink and toilet all look terrible and need improving", "The bathmat in the bathroom is
// too small and can't be walked on", "Let's add taps to the bath so using action on the taps causes the bath to fill with water. We also need
// to improve the bath, it's gold on two sides and not the third", "A table and two chairs... chairs would typically be either side of the
// table and useable"):
//   - the colours kept low enough in their ramps that the light's steps never run them into the next ramp (the porcelain and chrome were the
//     grey ramp's top, 3 * 16 + 14: lit, they ran into the reds -- the sink and toilet came out dark red);
//   - the shower, sink and toilet rounded (rings skinned, the bowls hollow), slimmer chrome;
//   - the corner bath one brass rim all round (the north strip, the curve, the east strip), its basin porcelain, brass taps at its west end;
//     filled by stages, bodies of its own (BathWaterLow/Mid/Full: the same bath, its water at three heights) the taps' Action swaps in;
//   - the bath mat bigger, and walked over: its box under the floor (BathMatBox, as the rugs' tiles);
//   - the kitchen's chairs (KitchenChair): the bedroom's chair a seat's height taller, for Twinsen's sitting (CitadelSpanking.TwinsenSit,
//     made at the Tralu's bench), set either side of the table facing it.
// Round 3 (the user, 2026-11-16 evening): "The bathmat is still too small let's have a large mat taking up most of the centre of the
// bathroom. Let's also add a pedestal mat around the toilet. The colouring of the toilet seat looks like it's supposed to be brown but has
// some white patches"; "This point blocks Twinsen from walking forwards, is the bath in the way even though it visibly isn't";
// "The shower still looks not great either, on one corner it doesn't look like the glass goes up to the wall. Let's change it so that
// there's a hinged door to the shower that's slightly ajar ... a door that swings when Twinsen connects to it"; "The shelf and lamp that
// we've added on the wall stop Twinsen from walking ... Twinsen is also kept a block away from being able to walk to the sink":
//   - every fitting a box of its own (HouseRoomBox): the engine gives a body with none a square round its place, half the width plus
//     the depth over four (FICHE.CPP InitBodyZV) -- the counter's reached 600 past its front, the bath's 1,000 past its curve; the wall's
//     shelf, towel rail and the mats' boxes under the floor (walked by, walked over);
//   - the shower in its corner against both walls (its glass to the wall), its door its own (ShowerDoor: hinged at the west wall, ajar;
//     it swings open as Twinsen comes up to it and back as he goes -- CitadelHouseRooms);
//   - the bath mat over most of the floor's middle; a pedestal mat round the toilet's foot;
//   - the toilet's seat over the bowl's rim, no porcelain under it (the rim's top, sorted over the seat, came through it white).
// Round 4 (the user, 2026-11-18, a picture with two squares coloured): "can we get the sink moved to the square I've coloured green, and the
// toilet slid one square over to the red please ... change the colour of the taps on the bath, perhaps the same brown as the sides of the bath":
//   - the sink on the west wall south of the shower (cell 5,4), facing the room; the towel rail along that wall toward the front, clear of
//     its mirror; the toilet a cell west along the north wall (cell 9); the bath's taps in the side's dark wood.
internal static partial class CitadelProps
{
    public const int Shower = 140, BathSink = 141, Toilet = 142, CornerBath = 143, TowelRail = 144, BathMat = 145, ToiletRoll = 206;
    // (146, 149 and 150 were the kitchen's counter, table and plate shelf: the kitchen's own now, after the game's opening film -- HouseKitchen;
    // 146 the kitchen's east chair since, KitchenChairWest)
    public const int KitchenRange = 147, Dresser = 148;
    // (the range with its oven lit: Action before it turns it on and off -- CitadelHouseRooms; the user, 2026-12-21, from a friend's play:
    // "We should perhaps have the oven work too, just an orange glow inside if Twinsen turns it on")
    public const int KitchenRangeLit = 231;
    // (the kitchen's chairs: one body, two numbers -- the engine never turns a box with its actor, so the chair facing east (KitchenChair)
    // and the one facing west (KitchenChairWest) each have their own box, the seat's, BathMatBox)
    public const int KitchenChairWest = 146;
    // (the bathroom's window, the one the house shows outside -- BuildBathWindow; 149 free since the old plate shelf)
    public const int BathWindow = 149;
    public const int KitchenChair = 151, BathWaterLow = 152, BathWaterMid = 153, BathWaterFull = 154, ShowerDoor = 155;
    // (the fittings at work -- the user, 2026-11-20, "make all the bathroom assets work": the toilet flushing, the sink's tap and the shower
    // running -- swapped in by the room's scripts, CitadelHouseRooms)
    public const int ToiletFlushing = 208, BathSinkRunning = 209, ShowerRunning = 210;
    // (the shower's falling water: the pale blues, kept off their ramp's top -- lit, it would run into the next)
    private const int HrShowerWater = 11 * 16 + 9;
    // (each colour this far or more from its ramp's top: the light runs a colour up to 0.8 x 9 steps)
    private const int HrPorcelain = 3 * 16 + 8, HrPorcelainShade = 3 * 16 + 5, HrChrome = 3 * 16 + 7, HrWood = 1 * 16 + 5, HrWoodDark = 1 * 16 + 3,
        HrWoodLight = 1 * 16 + 8, HrBrass = 6 * 16 + 8, HrTeal = 10 * 16 + 6, HrTealDark = 10 * 16 + 3, HrTile = 3 * 16 + 7, HrIron = 3 * 16 + 2,
        HrCopper = 5 * 16 + 7, HrWater = 10 * 16 + 7, HrMirror = 11 * 16 + 8, HrHot = 4 * 16 + 8, HrCold = 11 * 16 + 6;
    private const int HrNorthFace = 512, HrWestFace = 2560;
    // the kitchen chairs' seat (its top over the floor): Twinsen's sitting drops his hips TwinsenSitDrop -- made for the Tralu's 512 bench
    public const int KitchenSeatTop = 500;
    // the bath's corner (its place's offset: the room's north-east corner), its sizes, its taps (from its place)
    public static readonly Vector3 BathCorner = new(760, 0, -760);
    private const float BathOuter = 1450, BathInner = 1250, BathStrip = 200, BathRim = 520, BathBottom = 140;
    private const int BathFloorHalf = 1000;
    // (the rim's stops: on the rim's middle round the curve, from where the room's solid cells at the bath's ends stop -- 25 to 65 degrees
    // from the west wall's line -- each RimStopHalf round, the next 10 degrees on; their tops low enough to be jumped over, high enough not
    // to be stepped onto from the floor (the engine steps a walker onto a top less than a brick, 256, over his feet: OBJECT.CPP CheckObjCol)
    public const int RimStopHalf = 160, RimStopTop = 270;
    public static IEnumerable<(int X, int Z)> BathRimStops()
    {
        var at = BathroomFittings.First(f => f.Generic == CornerBath);
        for (var deg = 25; deg <= 65; deg += 10)
        {
            var t = deg * MathF.PI / 180;
            yield return (at.X + (int)(BathCorner.X - (BathInner + BathOuter) / 2 * MathF.Cos(t)), at.Z + (int)(BathCorner.Z + (BathInner + BathOuter) / 2 * MathF.Sin(t)));
        }
    }
    public static readonly Vector3 BathTaps = new(-340, 520, -660);
    // the shower's half width (its tray from its place), its door's width, its glass's height; the door's hinge (at the west wall, the
    // front's glass line) and its turns: the closed door's facing, ajar (a little open) and swung open (ShowerSwing more), its turning speed
    private const float ShowerHalf = 480, ShowerTray = 70, ShowerHigh = 1900;
    public const float ShowerDoorWide = 300;
    public const int ShowerX = HrWestFace + (int)ShowerHalf, ShowerZ = HrNorthFace + (int)ShowerHalf;
    public const int ShowerHingeX = HrWestFace + 8, ShowerHingeZ = ShowerZ + (int)ShowerHalf - 8;
    public const int ShowerDoorShut = 0, ShowerDoorAjar = 4096 - 200, ShowerDoorOpen = 4096 - 900, ShowerDoorTurn = 400;

    // (generic, x, z, facing) of each room's fittings
    public static readonly (int Generic, int X, int Z, int Beta)[] BathroomFittings =
    {
        (Shower, ShowerX, ShowerZ, 0),                       // the north-west corner, against both walls: cells 5-6, 1-2
        (ShowerDoor, ShowerHingeX, ShowerHingeZ, ShowerDoorAjar),  // its door, hinged at the west wall, ajar
        (BathSink, HrWestFace + 230, 4 * 512 + 256, 1024),     // against the west wall south of the shower, cell 5,4, facing the room (+x)
        (Toilet, 9 * 512 + 256, HrNorthFace + 310, 0),         // against the north wall, cell 9
        (CornerBath, 13 * 512 + 256, 2 * 512 + 256, 0),       // the north-east corner: cells 12-14, 1-3
        // (the towel rail on the north wall right of the toilet, between it and the bath, and a toilet roll holder left of it -- the user,
        // 2026-11-19: "let's move the towel rail to the right of the toilet, from the wall by the sink as we look at it, and let's add a
        // toilet roll holder on the left side of the toilet": right as the game shows the room is +x, toward the bath)
        (TowelRail, 9 * 512 + 256 + 800, HrNorthFace + 30, 0),
        (ToiletRoll, 9 * 512 + 256 - 520, HrNorthFace + 12, 0),
        (BathMat, 5120, 2800, 0),                             // most of the floor's middle
        // (the window: on the north wall between the shower and the toilet, as the house has it outside -- the user, 2026-12-20; BuildBathWindow)
        (BathWindow, BathWindowX, HrNorthFace + 2, 0),
    };
    // the kitchen's chairs either side of its table (its middle 5,888 / 3,072 -- HouseKitchen's), facing it: each one's place behind its seat (ChairAhead)
    public static readonly (int Generic, int X, int Z, int Beta, int SeatX)[] KitchenChairs =
    {
        (KitchenChair, 5888 - 800 - ChairAhead, 3072, 1024, 5888 - 800),
        (KitchenChairWest, 5888 + 800 + ChairAhead, 3072, 3072, 5888 + 800),
    };
    public static readonly (int Generic, int X, int Z, int Beta)[] KitchenFittings =
    {
        // (the counters along the west and north walls -- cells 5-10 -- and the table: HouseKitchen)
        (KitchenRange, 11 * 512 + 512, HrNorthFace + 330, 0),          // cells 11-12: the range, its hob, a kettle and a pan
        (Dresser, 14 * 512, HrNorthFace + 260, 0),              // cells 13-14: the tall glass-fronted dresser
        (KitchenChairs[0].Generic, KitchenChairs[0].X, KitchenChairs[0].Z, KitchenChairs[0].Beta),
        (KitchenChairs[1].Generic, KitchenChairs[1].X, KitchenChairs[1].Z, KitchenChairs[1].Beta),
    };
    // the bath mat's size; each fitting's box (x0, y0, z0, x1, y1, z1 from its place): its own footprint, as high as it stands -- the mats,
    // the wall's shelf and towel rail and the shower's door under the floor (walked over, walked by, swung through)
    private const int MatHalfX = 1600, MatHalfZ = 900;
    private static short[]? BathMatBox(int generic) => generic switch
    {
        BathMat => new short[] { -MatHalfX, -16, -MatHalfZ, MatHalfX, 0, MatHalfZ },
        // (the shower: its tray, stepped onto -- the actor a carrier, CitadelHouseRooms -- its glass stops beside it, StopBox; the whole
        // cubicle was its box, so he couldn't go in: the user, 2026-12-21, from a friend's play: "he can't enter the shower")
        Shower or ShowerRunning => new short[] { -(short)ShowerHalf, 0, -(short)ShowerHalf, (short)ShowerHalf, (short)ShowerTray, (short)ShowerHalf },
        ShowerDoor => new short[] { 0, -16, -40, (short)ShowerDoorWide, 0, 40 },
        // (the sink faces +x off the west wall: the engine doesn't turn a box with its actor, so its depth is along x, its width along z)
        BathSink or BathSinkRunning => new short[] { -230, 0, -310, 250, 1000, 310 },
        Toilet or ToiletFlushing => new short[] { -250, 0, -320, 250, 950, 340 },
        // (the corner bath: a box square to the walls short of its curve -- 45 degrees round it the curve is 1,025 from the corner, the box's
        // corner 1,090; its two ends along the walls past the box are solid cells of the room's grid, CitadelHouseRooms)
        // Its box is the bath's bottom -- the actor a carrier, so he stands in it, CitadelHouseRooms -- inside its rim's stops (StopBathRim,
        // jumped over); it was the whole bath, rim high, so he couldn't get in (the user, 2026-12-21, from a friend's play: "he can't jump
        // into the bath"). 1,000 square from the corner: its far corner under the rim's stops, so it isn't stepped onto from outside.)
        CornerBath or BathWaterLow or BathWaterMid or BathWaterFull => new short[] { (short)(BathCorner.X - BathFloorHalf), 0, (short)BathCorner.Z, (short)BathCorner.X, (short)BathBottom, (short)(BathCorner.Z + BathFloorHalf) },
        TowelRail => new short[] { -400, -16, -40, 400, 0, 140 },
        ToiletRoll => new short[] { -90, -16, -20, 90, 0, 170 },
        KitchenRange or KitchenRangeLit => new short[] { -480, 0, -320, 480, 1100, 330 },
        // (the window high on the wall: walked by under it, its box under the floor as the towel rail's)
        BathWindow => new short[] { -440, -16, 0, 440, 0, 220 },
        Dresser => new short[] { -500, 0, -230, 500, 2200, 240 },
        // (the kitchen's chairs: the seat, its top the seat's -- Twinsen is put on it and the chair carries him (CitadelHouseRooms: OBJ_CARRIER;
        // on any other actor's top he's pushed off, onto the floor); the back's posts and boards stand over its back edge, so walking into
        // them he meets the seat's box first. Its middle ChairAhead in front of the chair's place: +x facing east, -x facing west)
        KitchenChair => new short[] { (short)(ChairAhead - 204), 0, -204, (short)(ChairAhead + 204), (short)KitchenSeatTop, 204 },
        KitchenChairWest => new short[] { (short)(-ChairAhead - 204), 0, -204, (short)(-ChairAhead + 204), (short)KitchenSeatTop, 204 },
        _ => null,
    };

    // a cylinder's sides (n facets) between two heights, a top fan if asked
    private static void Cylinder(CarMesh m, Vector3 at, float r, float y0, float y1, int n, int colour, int top = -1)
    {
        var low = m.Loop(0, at + new Vector3(0, y0, 0), new Vector3(r, 0, 0), new Vector3(0, 0, r), n);
        var high = m.Loop(0, at + new Vector3(0, y1, 0), new Vector3(r, 0, 0), new Vector3(0, 0, r), n);
        m.Skin(low, high, _ => colour, at + new Vector3(0, (y0 + y1) / 2, 0));
        if (top >= 0) { var hub = m.P(0, at + new Vector3(0, y1, 0)); for (var k = 0; k < n; k++) m.Up(new[] { hub, high[k], high[(k + 1) % n] }, top); }
    }
    // an ellipse's ring at a height (rx along x, rz along z)
    private static int[] Ellipse(CarMesh m, Vector3 at, float y, float rx, float rz, int n) => m.Loop(0, at + new Vector3(0, y, 0), new Vector3(rx, 0, 0), new Vector3(0, 0, rz), n);
    // the faces between two rings, each turned toward the axis (a bowl's inside)
    private static void Inside(CarMesh m, int[] a, int[] b, int colour, Vector3 axis)
    {
        for (var k = 0; k < a.Length; k++)
        {
            var q = new[] { a[k], a[(k + 1) % a.Length], b[(k + 1) % b.Length], b[k] };
            var c = (m.At(a[k]) + m.At(b[k])) / 2;
            m.In(q, colour, new Vector3(axis.X, c.Y, axis.Z));
        }
    }
    // a flat ring's top between an outer and an inner ring
    private static void RingTop(CarMesh m, int[] outer, int[] inner, int colour)
    {
        for (var k = 0; k < outer.Length; k++) m.Up(new[] { outer[k], outer[(k + 1) % outer.Length], inner[(k + 1) % inner.Length], inner[k] }, colour);
    }
    private static void Fan(CarMesh m, Vector3 hub, int[] ring, int colour)
    {
        var h = m.P(0, hub);
        for (var k = 0; k < ring.Length; k++) m.Up(new[] { h, ring[k], ring[(k + 1) % ring.Length] }, colour);
    }

    // The shower: a white tray with its recess and drain, frameless glass on its open sides in a slim chrome frame (its door's gap at the
    // front's west end: ShowerDoor), a slim riser in the corner up to an arm and a round rain head, the mixer on the back wall, a corner
    // shelf. Against both walls (its place ShowerX, ShowerZ): the east glass from the north wall's face
    public static Body BuildShower(byte[] header) => ShowerBody(header, "the shower", false);
    // (running: streams of water from the rain head down to the tray, see-through, and the tray wet under them)
    public static Body BuildShowerRunning(byte[] header) => ShowerBody(header, "the shower, running", true);
    private static Body ShowerBody(byte[] header, string name, bool running)
    {
        var m = new CarMesh(name, new[] { -1 });
        m.Light = 0.8f;
        const float H = ShowerHalf, Tray = ShowerTray, High = ShowerHigh;
        m.Box(0, new Vector3(0, Tray / 2, 0), new Vector3(2 * H, Tray, 2 * H), HrPorcelain, top: HrPorcelain);
        m.Box(0, new Vector3(0, Tray + 1, 0), new Vector3(2 * H - 110, 2, 2 * H - 110), HrPorcelainShade, top: HrPorcelainShade);
        Cylinder(m, new Vector3(0, 0, 0), 38, Tray, Tray + 4, 10, HrChrome, HrIron);
        // (the glass: the front (+z) from the door's gap, the east side (+x) whole, wall to front)
        const float Door = -H + 8 + ShowerDoorWide;
        m.Pane(0, HrTeal + 8, new Vector3(Door, Tray, H - 8), new Vector3(H - 8, Tray, H - 8), new Vector3(H - 8, High, H - 8), new Vector3(Door, High, H - 8));
        m.Pane(0, HrTeal + 8, new Vector3(H - 8, Tray, -H), new Vector3(H - 8, Tray, H - 8), new Vector3(H - 8, High, H - 8), new Vector3(H - 8, High, -H));
        foreach (var (a, b) in new[] { (new Vector3(Door, Tray, H - 8), new Vector3(Door, High, H - 8)), (new Vector3(H - 8, Tray, H - 8), new Vector3(H - 8, High, H - 8)),
                                       (new Vector3(Door, High, H - 8), new Vector3(H - 8, High, H - 8)), (new Vector3(H - 8, High, H - 8), new Vector3(H - 8, High, -H)) })
            m.Strut(0, a, b, 14, HrChrome);
        // (the riser up the corner, its arm, the rain head)
        var riser = new Vector3(-H + 70, 0, -H + 70);
        Cylinder(m, riser, 15, 950, 2000, 8, HrChrome);
        m.Strut(0, riser + new Vector3(0, 1990, 0), riser + new Vector3(230, 1990, 230), 16, HrChrome);
        Cylinder(m, riser + new Vector3(250, 0, 250), 130, 1950, 1975, 14, HrChrome, HrChrome);
        // (the mixer on the back wall: its plate, its lever)
        m.Box(0, new Vector3(-H + 330, 1150, -H + 8), new Vector3(170, 170, 14), HrChrome);
        Cylinder(m, new Vector3(-H + 330, 0, -H + 30), 30, 1120, 1180, 8, HrChrome, HrChrome);
        m.Strut(0, new Vector3(-H + 330, 1180, -H + 40), new Vector3(-H + 400, 1220, -H + 70), 14, HrChrome);
        m.Ball(0, new Vector3(-H + 290, 1225, -H + 20), 10, HrHot);
        m.Ball(0, new Vector3(-H + 370, 1225, -H + 20), 10, HrCold);
        // (the corner shelf and a bottle on it)
        m.Up(new[] { m.P(0, new Vector3(-H + 8, 1350, -H + 8)), m.P(0, new Vector3(-H + 8, 1350, -H + 200)), m.P(0, new Vector3(-H + 200, 1350, -H + 8)) }, HrChrome);
        Cylinder(m, new Vector3(-H + 60, 0, -H + 60), 22, 1352, 1460, 6, HrTeal, HrTealDark);
        if (running)
        {
            // (from under the rain head -- its middle the riser's arm's end -- streaks spreading a little as they fall to the tray, thin bars
            // of a pale blue: see-through, through the teal glass they took its colour and were lost; the tray wet where they land)
            var head = riser + new Vector3(250, 0, 250);
            const int Streaks = 9;
            for (var k = 0; k < Streaks; k++)
            {
                var a = k * MathF.Tau / Streaks;
                var top = head + new Vector3(80 * MathF.Cos(a), 1945, 80 * MathF.Sin(a));
                var foot = head + new Vector3(150 * MathF.Cos(a), Tray + 4, 150 * MathF.Sin(a));
                m.Strut(0, top, foot, 9, HrShowerWater);
            }
            var wet = Ellipse(m, head, Tray + 3, 210, 210, 12);
            Fan(m, head + new Vector3(0, Tray + 3, 0), wet, HrWater);
        }
        return m.ToBody(header);
    }

    // The shower's door: a glass pane in a slim chrome frame, from its hinge (its place) along +x, ShowerDoorWide; a chrome handle near its
    // free end, both sides. Turned about its hinge (ShowerDoorAjar, ShowerDoorOpen)
    // (2026-12-09: the frame round chrome tube, two hinge barrels on its hinge side, a D handle each side of the glass, a dark rubber
    // seal along its foot, two pale streaks of light across the glass)
    public static Body BuildShowerDoor(byte[] header)
    {
        var m = new CarMesh("the shower's door", new[] { -1 });
        m.Light = 0.8f;
        const float W = ShowerDoorWide, Low = ShowerTray, High = ShowerHigh;
        m.Pane(0, HrTeal + 8, new Vector3(0, Low, 0), new Vector3(W, Low, 0), new Vector3(W, High, 0), new Vector3(0, High, 0));
        foreach (var z in new[] { -1f, 1f })
        {
            // (the streaks: see-through, paler -- on each side, a hair off the glass)
            m.Light = 0.8f;
            foreach (var (x0, x1) in new[] { (60f, 110f), (130f, 150f) })
            {
                var hs = new[] { m.P(0, new Vector3(x0, Low + 300, z)), m.P(0, new Vector3(x1, Low + 300, z)), m.P(0, new Vector3(x1 + 110, High - 250, z)), m.P(0, new Vector3(x0 + 110, High - 250, z)) };
                m.Raw(z > 0 ? hs : hs.Reverse().ToArray(), HrTeal + 9, CarMesh.SeeThrough);
            }
        }
        Tube(m, new[] { new Vector3(0, Low, 0), new Vector3(0, High, 0), new Vector3(W, High, 0), new Vector3(W, Low, 0) }, 8, ChromeF, 6, loop: true);
        foreach (var y in new[] { Low + 260, High - 260 })
            HotelKit.Turned(m, new Vector3(0, y - 60, 0), new[] { (0f, 0f), (13f, 0f), (15f, 8f), (15f, 112f), (13f, 120f), (0f, 120f) }, 6, SteelF);
        foreach (var z in new[] { -1f, 1f })
            Tube(m, new[] { new Vector3(W - 44, 1250, z * 4), new Vector3(W - 44, 1250, z * 30), new Vector3(W - 44, 1220, z * 36), new Vector3(W - 44, 1030, z * 36), new Vector3(W - 44, 1000, z * 30), new Vector3(W - 44, 1000, z * 4) },
                7, ChromeF, 5, caps: false);
        HotelKit.HardBox(m, new Vector3(W / 2, Low - 2, 0), new Vector3(W - 10, 12, 12), new Finish(48, 0.5f));
        return m.ToBody(header);
    }

    // The sink: an oval basin, rounded, hollowed into a bowl, on a slim tapering pedestal; a chrome mixer at its back, its spout over the bowl;
    // over it on the wall a mirror in a brass frame, a little glass shelf under it, a mug and a toothbrush
    public static Body BuildBathSink(byte[] header) => BathSinkBody(header, "the bathroom's sink", false);
    // (running: a stream from the spout's end down into the bowl, and the bowl's water)
    public static Body BuildBathSinkRunning(byte[] header) => BathSinkBody(header, "the bathroom's sink, running", true);
    private static Body BathSinkBody(byte[] header, string name, bool running)
    {
        var m = new CarMesh(name, new[] { -1 });
        m.Light = 0.8f;
        const int N = 14;
        var o = Vector3.Zero;
        // (the pedestal, its foot a little wider)
        var foot = Ellipse(m, o, 0, 150, 125, N);
        var waist = Ellipse(m, o, 520, 95, 80, N);
        var neck = Ellipse(m, o, 620, 150, 115, N);
        m.Skin(foot, waist, _ => HrPorcelain, o + new Vector3(0, 260, 0));
        m.Skin(waist, neck, _ => HrPorcelain, o + new Vector3(0, 570, 0));
        // (the basin: its belly, its rim, its bowl)
        var belly = Ellipse(m, o, 700, 300, 215, N);
        var lip = Ellipse(m, o, 790, 310, 225, N);
        m.Skin(neck, belly, _ => HrPorcelain, o + new Vector3(0, 660, 0));
        m.Skin(belly, lip, _ => HrPorcelain, o + new Vector3(0, 745, 0));
        var rimIn = Ellipse(m, o + new Vector3(0, 0, 25), 790, 245, 165, N);
        RingTop(m, lip, rimIn, HrPorcelain);
        var bowl = Ellipse(m, o + new Vector3(0, 0, 30), 700, 150, 100, N);
        Inside(m, rimIn, bowl, HrPorcelainShade, o + new Vector3(0, 0, 25));
        Fan(m, o + new Vector3(0, 695, 30), bowl, HrPorcelainShade);
        Cylinder(m, o + new Vector3(0, 0, 30), 20, 696, 699, 8, HrChrome, HrIron);
        // (the mixer: its pillar at the back of the rim, the spout reaching over the bowl, the lever)
        Cylinder(m, o + new Vector3(0, 0, -170), 28, 790, 930, 10, HrChrome, HrChrome);
        m.Strut(0, o + new Vector3(0, 915, -165), o + new Vector3(0, 935, -60), 18, HrChrome);
        m.Strut(0, o + new Vector3(0, 935, -60), o + new Vector3(0, 890, -20), 16, HrChrome);
        m.Strut(0, o + new Vector3(0, 935, -175), o + new Vector3(0, 990, -210), 12, HrChrome);
        // (the mirror on the wall's face, its brass frame; the glass shelf under it; a mug, a toothbrush)
        const float Wall = -225;
        m.Box(0, new Vector3(0, 1400, Wall + 12), new Vector3(560, 600, 24), HrBrass);
        m.Box(0, new Vector3(0, 1400, Wall + 26), new Vector3(480, 520, 6), HrMirror, top: HrMirror);
        m.Box(0, new Vector3(0, 1060, Wall + 55), new Vector3(500, 14, 100), HrTeal + 4, top: HrTeal + 4);
        Cylinder(m, new Vector3(-160, 0, Wall + 55), 32, 1067, 1170, 8, HrTeal, HrTealDark);
        m.Strut(0, new Vector3(-150, 1100, Wall + 50), new Vector3(-130, 1230, Wall + 62), 8, HrHot);
        if (running)
        {
            // (the stream: from the spout's end straight down into the bowl -- two crossed see-through panes -- and water in the bowl)
            var spout = o + new Vector3(0, 884, -20);
            var bottom = o + new Vector3(0, 712, -20);
            foreach (var side in new[] { new Vector3(11, 0, 0), new Vector3(0, 0, 11) })
                m.Pane(0, HrWater + 3, spout - side, spout + side, bottom + side, bottom - side);
            var pool = Ellipse(m, o + new Vector3(0, 0, 30), 712, 120, 82, N);
            Fan(m, o + new Vector3(0, 712, 30), pool, HrWater);
        }
        return m.ToBody(header);
    }

    // The toilet: a rounded bowl on its pedestal, hollow, the water in it; a wooden seat on the rim and its lid up against the cistern; the
    // cistern against the wall, its lid, the chrome flush button; the pipe between them
    public static Body BuildToilet(byte[] header) => ToiletBody(header, "the toilet", false);
    // (flushing: the bowl's water low and churning -- a swirl of light and dark round it -- the lid as it was)
    public static Body BuildToiletFlushing(byte[] header) => ToiletBody(header, "the toilet, flushing", true);
    private static Body ToiletBody(byte[] header, string name, bool flushing)
    {
        var m = new CarMesh(name, new[] { -1 });
        m.Light = 0.8f;
        const int N = 14;
        var o = new Vector3(0, 0, 70);
        var foot = Ellipse(m, o + new Vector3(0, 0, -30), 0, 150, 185, N);
        var waist = Ellipse(m, o + new Vector3(0, 0, -10), 230, 125, 160, N);
        var belly = Ellipse(m, o, 340, 205, 255, N);
        var lip = Ellipse(m, o, 400, 210, 262, N);
        m.Skin(foot, waist, _ => HrPorcelain, o + new Vector3(0, 115, -20));
        m.Skin(waist, belly, _ => HrPorcelain, o + new Vector3(0, 285, -5));
        m.Skin(belly, lip, _ => HrPorcelain, o + new Vector3(0, 370, 0));
        var rimIn = Ellipse(m, o + new Vector3(0, 0, 10), 400, 145, 190, N);
        // (no porcelain top on the rim: the seat covers it -- sorted over the seat, it came through it in white patches)
        var deep = Ellipse(m, o + new Vector3(0, 0, -10), 300, 85, 110, N);
        Inside(m, rimIn, deep, HrPorcelainShade, o + new Vector3(0, 0, 10));
        if (!flushing) Fan(m, o + new Vector3(0, 300, -10), deep, HrWater);
        else
        {
            // (the water drawn down: a funnel from the bowl's deep ring to a low middle, its segments light and dark in turn -- the swirl)
            var hub = m.P(0, o + new Vector3(0, 240, -10));
            for (var k = 0; k < N; k++) m.Up(new[] { hub, deep[k], deep[(k + 1) % N] }, k % 2 == 0 ? HrWater : HrWater + 3);
        }
        // (the seat: a wooden ring a little over the rim, its edge; the lid up, a flat oval against the cistern)
        var seatOut = Ellipse(m, o, 420, 215, 266, N);
        var seatIn = Ellipse(m, o + new Vector3(0, 0, 10), 420, 140, 185, N);
        var seatEdge = Ellipse(m, o, 402, 215, 266, N);
        RingTop(m, seatOut, seatIn, HrWood);
        m.Skin(seatEdge, seatOut, _ => HrWoodDark, o + new Vector3(0, 410, 0));
        var lid = m.Loop(0, new Vector3(0, 640, -175), new Vector3(205, 0, 0), new Vector3(0, 230, -25), N);
        var lidHub = m.P(0, new Vector3(0, 640, -175));
        for (var k = 0; k < N; k++) m.Both(new[] { lidHub, lid[k], lid[(k + 1) % N] }, HrWood);
        // (the cistern, its lid, the button; the pipe down to the bowl)
        m.Box(0, new Vector3(0, 640, -235), new Vector3(470, 460, 150), HrPorcelain, top: HrPorcelain);
        m.Box(0, new Vector3(0, 880, -235), new Vector3(490, 30, 170), HrPorcelain, top: HrPorcelainShade);
        Cylinder(m, new Vector3(0, 0, -235), 40, 895, 905, 10, HrChrome, HrChrome);
        m.Strut(0, new Vector3(0, 420, -200), new Vector3(0, 340, -110), 40, HrPorcelain);
        // (the pedestal mat: a rounded rug round the foot, its cut-out the foot's, open at the back to the wall -- a darker border)
        const int M = 20;
        var matAt = o + new Vector3(0, 0, 60);
        var border = Ellipse(m, matAt, 6, 420, 380, M);
        var fill = Ellipse(m, matAt, 9, 385, 345, M);
        var cut = Ellipse(m, o + new Vector3(0, 0, -30), 9, 180, 215, M);
        var cutLow = Ellipse(m, o + new Vector3(0, 0, -30), 6, 180, 215, M);
        for (var k = 0; k < M; k++)
        {
            // (the back's segments left out: the ones whose outer points lie behind the foot's middle, toward the wall)
            if (m.At(border[k]).Z < o.Z - 60 || m.At(border[(k + 1) % M]).Z < o.Z - 60) continue;
            m.Up(new[] { border[k], border[(k + 1) % M], fill[(k + 1) % M], fill[k] }, HrTealDark);
            m.Up(new[] { fill[k], fill[(k + 1) % M], cut[(k + 1) % M], cut[k] }, HrTeal);
            m.Out(new[] { cutLow[k], cutLow[(k + 1) % M], cut[(k + 1) % M], cut[k] }, HrTealDark, o + new Vector3(0, 8, -30));
        }
        return m.ToBody(header);
    }

    // The corner bath: big, its back two sides against the walls, its front a quarter round about the corner (BathCorner) in the house's wood;
    // a brass rim all round its top -- the north strip, the curve, the east strip -- its basin porcelain, inset BathStrip from both walls;
    // brass taps at its west end, their spout over the basin. `water`: how high it stands (0 empty), BuildCornerBathWater's three
    private static Body CornerBathBody(byte[] header, string name, float water)
    {
        var m = new CarMesh(name, new[] { -1 });
        m.Light = 0.8f;
        const int N = 16;
        var c = BathCorner;
        Vector3 Arc(float r, float y, float a) => c + new Vector3(-r * MathF.Cos(a), y, r * MathF.Sin(a));
        float a0 = MathF.Asin(BathStrip / BathInner), a1 = MathF.PI / 2 - a0;
        // the outline: outer -- the corner, its west end W on the north wall, the curve, its south end E on the east wall; inner -- the
        // basin's corner c', A0 on the north strip's edge, its curve, A1 on the east strip's edge
        var inset = c + new Vector3(-BathStrip, 0, BathStrip);
        Vector3 Inner(float y, int k) => Arc(BathInner, y, a0 + (a1 - a0) * k / N);
        Vector3 Outer(float y, int k) => Arc(BathOuter, y, MathF.PI / 2 * k / N);
        // (the front: the curve's panel, wood, a darker plinth)
        for (var k = 0; k < N; k++)
        {
            m.Out(new[] { m.P(0, Outer(60, k)), m.P(0, Outer(60, k + 1)), m.P(0, Outer(BathRim, k + 1)), m.P(0, Outer(BathRim, k)) }, HrWood, c + new Vector3(0, BathRim / 2, 0));
            m.Out(new[] { m.P(0, Outer(0, k)), m.P(0, Outer(0, k + 1)), m.P(0, Outer(60, k + 1)), m.P(0, Outer(60, k)) }, HrWoodDark, c + new Vector3(0, 30, 0));
        }
        // (its east side, seen over the room's low east edge: a darker wood -- facing the room's light, HrWood ran up its ramp into grey, the
        // user's "it has some grey on the edge", 2026-11-16 -- and the plinth along its foot as the front's)
        // (in short pieces along it: as one long panel from the room's corner to the front, the engine's sort of the body's faces gave it a
        // depth halfway to the back, the basin's floor near the front was drawn over its front half -- the grey triangle, the user's
        // 2026-11-16 and 2026-11-17 pictures: "This grey triangle on the bath in Twinsen's house still needs correcting")
        const int SidePieces = 6;
        Vector3 Side(float y, int j) => c + new Vector3(0, y, BathOuter * j / SidePieces);
        for (var j = 0; j < SidePieces; j++)
        {
            m.Out(new[] { m.P(0, Side(60, j)), m.P(0, Side(60, j + 1)), m.P(0, Side(BathRim, j + 1)), m.P(0, Side(BathRim, j)) }, HrWoodDark, c + new Vector3(-400, BathRim / 2, BathOuter * (j + 0.5f) / SidePieces));
            m.Out(new[] { m.P(0, Side(0, j)), m.P(0, Side(0, j + 1)), m.P(0, Side(60, j + 1)), m.P(0, Side(60, j)) }, HrWoodDark - 1, c + new Vector3(-400, 30, BathOuter * (j + 0.5f) / SidePieces));
        }
        // (the rim: the north strip, the curve's band, the east strip -- one brass top. The two straight strips in short pieces, as the side's
        // panels: each one long piece from the corner to its end, the engine's sort gave it the depth of its middle, and the basin's floor
        // by its far end -- nearer than that -- was drawn over it: the east strip ate away to a wedge pointing into the basin, the user,
        // 2026-11-17, "The gold around the edge of the bath still isn't correct")
        const int StripPieces = 6;
        void Strip(Vector3 outerEnd, Vector3 innerEnd)
        {
            var o = Enumerable.Range(0, StripPieces + 1).Select(j => m.P(0, c + (outerEnd - c) * j / StripPieces + new Vector3(0, BathRim, 0))).ToArray();
            var i = Enumerable.Range(0, StripPieces + 1).Select(j => m.P(0, inset + (innerEnd - inset) * j / StripPieces + new Vector3(0, BathRim, 0))).ToArray();
            for (var j = 0; j < StripPieces; j++)
                m.Up(new[] { o[j], o[j + 1], i[j + 1], i[j] }, HrBrass);
        }
        Strip(Outer(0, 0), Inner(0, 0));
        for (var k = 0; k < N; k++)
            m.Up(new[] { m.P(0, Outer(BathRim, k)), m.P(0, Outer(BathRim, k + 1)), m.P(0, Inner(BathRim, k + 1)), m.P(0, Inner(BathRim, k)) }, HrBrass);
        Strip(Outer(0, N), Inner(0, N));
        // (the basin: its walls inward, porcelain; its floor -- the straight walls in short pieces too)
        var middle = c + new Vector3(-700, 0, 700);
        void Wall(Vector3 a, Vector3 b) => m.In(new[] { m.P(0, a + new Vector3(0, BathRim, 0)), m.P(0, b + new Vector3(0, BathRim, 0)), m.P(0, b + new Vector3(0, BathBottom, 0)), m.P(0, a + new Vector3(0, BathBottom, 0)) },
            HrPorcelain, new Vector3(middle.X, (BathRim + BathBottom) / 2, middle.Z));
        void Walls(Vector3 a, Vector3 b) { for (var j = 0; j < StripPieces / 2; j++) Wall(a + (b - a) * j / (StripPieces / 2), a + (b - a) * (j + 1) / (StripPieces / 2)); }
        Walls(inset, Inner(0, 0));
        for (var k = 0; k < N; k++) Wall(Inner(0, k), Inner(0, k + 1));
        Walls(Inner(0, N), inset);
        // (in rings from the basin's corner out to its curve, short pieces: as one fan of long triangles from the corner, the engine's sort
        // of the body's faces put one over the wooden front at the bath's south end -- a grey triangle across it, the user's 2026-11-16 and
        // 2026-11-17 pictures, "This grey triangle on the bath in Twinsen's house still needs correcting")
        void Surface(float y, int colour)
        {
            const int Rings = 3;
            var corner = inset + new Vector3(0, y, 0);
            var hub = m.P(0, corner);
            // (each ring's points made once and shared: the body's points are few -- the engine's limit)
            var at = new int[Rings + 1, N + 1];
            for (var ring = 1; ring <= Rings; ring++)
                for (var k = 0; k <= N; k++) at[ring, k] = m.P(0, corner + (Inner(y, k) - corner) * ring / Rings);
            for (var k = 0; k < N; k++)
            {
                m.Up(new[] { hub, at[1, k], at[1, k + 1] }, colour);
                for (var ring = 1; ring < Rings; ring++)
                    m.Up(new[] { at[ring, k], at[ring + 1, k], at[ring + 1, k + 1], at[ring, k + 1] }, colour);
            }
        }
        Surface(BathBottom, HrPorcelainShade);
        if (water > 0) Surface(water, HrWater);
        // (the taps at the west end: the mixer's pillar, its spout over the basin, the hot and the cold -- in the bath side's dark wood, set
        // off against the brass rim: the user, 2026-11-18, "perhaps the same brown as the sides of the bath to contrast against the gold")
        var t = BathTaps;
        const int Tap = HrWoodDark;
        Cylinder(m, new Vector3(t.X, 0, t.Z), 45, BathRim, BathRim + 100, 10, Tap, Tap);
        m.Strut(0, t + new Vector3(0, 90, 0), t + new Vector3(0, 150, 120), 26, Tap);
        m.Strut(0, t + new Vector3(0, 150, 120), t + new Vector3(0, 110, 210), 22, Tap);
        foreach (var (dx, dot) in new[] { (-110f, HrHot), (110f, HrCold) })
        {
            Cylinder(m, new Vector3(t.X + dx, 0, t.Z), 22, BathRim, BathRim + 70, 8, Tap, Tap);
            m.Strut(0, t + new Vector3(dx - 40, 80, 0), t + new Vector3(dx + 40, 80, 0), 16, Tap);
            m.Ball(0, t + new Vector3(dx, 92, 0), 12, dot);
        }
        return m.ToBody(header);
    }
    public static Body BuildCornerBath(byte[] header) => CornerBathBody(header, "the corner bath", 0);
    public static Body BuildCornerBathLow(byte[] header) => CornerBathBody(header, "the corner bath, filling", BathBottom + 120);
    public static Body BuildCornerBathMid(byte[] header) => CornerBathBody(header, "the corner bath, half full", BathBottom + 230);
    public static Body BuildCornerBathFull(byte[] header) => CornerBathBody(header, "the corner bath, full", BathRim - 70);

    // The towel rail: two brass brackets off the wall (-z), the bar, a folded towel over it in the house's teal
    // (2026-12-09: each bracket a brass rosette on the wall and a turned arm out to the bar, the bar a round rod with a ball on each
    // end; the towel hung over it in one soft fold -- over the bar's round, down behind and further down in front, its hem waving a
    // little, two darker bands woven across near the hem, a fringe along it)
    public static Body BuildTowelRail(byte[] header)
    {
        var m = new CarMesh("the towel rail", new[] { -1 });
        foreach (var x in new[] { -350f, 350f })
        {
            HotelKit.Lathe(m, new Vector3(x, 1100, -20), Vector3.UnitZ, Vector3.UnitX, Vector3.UnitY, new[]
            {
                (36f, 0f), (36f, 6f), (24f, 14f), (11f, 22f), (11f, 84f), (16f, 92f), (16f, 124f), (0f, 128f),
            }, 7, _ => BrassF);
        }
        HotelKit.Rod(m, new Vector3(-374, 1100, 90), new Vector3(374, 1100, 90), 11, BrassF, 6);
        // the towel: its section -- (z off the wall, height) -- from its back hem up over the bar and down to its front hem
        (float Z, float Y)[] section = { (70, 760), (72, 900), (74, 1040), (78, 1104), (90, 1116), (103, 1104), (108, 1000), (110, 880), (111, 800), (112, 770), (112, 720), (113, 690), (113, 664) };
        Finish towel = new(HrTeal - 3, 0.9f), band = new(HrTealDark - 2, 0.8f), fringe = new(HrTeal - 1, 0.9f);
        const int Across = 8;
        var rows = new int[section.Length][];
        for (var k = 0; k < section.Length; k++)
        {
            m.Light = towel.Light;
            rows[k] = Enumerable.Range(0, Across + 1).Select(i =>
            {
                var x = -260 + 520f * i / Across;
                // (the cloth's wave: none over the bar, more towards each hem)
                var sway = (k < 3 ? (3 - k) / 3f : k > 5 ? (k - 5) / 7f : 0) * 7 * MathF.Sin(i * 1.7f + (k < 4 ? 2 : 0));
                return m.P(0, new Vector3(x, section[k].Y, section[k].Z + (k < 4 ? -sway : sway)));
            }).ToArray();
        }
        for (var k = 0; k + 1 < section.Length; k++)
            for (var i = 0; i < Across; i++)
            {
                var hs = new[] { rows[k][i], rows[k][i + 1], rows[k + 1][i + 1], rows[k + 1][i] };
                var mid = hs.Aggregate(Vector3.Zero, (a, h) => a + m.At(h)) / 4;
                // (the back fall faces the wall, the top up, the front fall out)
                var facing = k < 3 ? new Vector3(0, 0, -1000) : k < 5 ? new Vector3(0, 1000, k == 3 ? -400 : 400) : new Vector3(0, 0, 1000);
                m.In(hs, k is 8 or 10 ? band.Colour : k == 11 ? fringe.Colour : towel.Colour, mid + facing);
            }
        return m.ToBody(header);
    }

    // The toilet roll holder: a brass plate on the wall (-z) at the seat's height and over, two brass arms out from it, a white roll between
    // them across the wall (walked by: under the floor's box, BathMatBox)
    // (2026-12-09: the plate raised, its edge sloping to the wall; the holder one brass rod bent out from it, across through the roll
    // and back; the roll round, its paper's edges turned in to the card tube's hole, a sheet hanging from it down the front)
    public static Body BuildToiletRoll(byte[] header)
    {
        var m = new CarMesh("the toilet roll holder", new[] { -1 });
        const float Y = 720, Out = 100;
        ClubRaised(m, new Vector3(0, Y, 0), 90, 45, 12, 10, BrassF, GiltF);
        Tube(m, new[] { new Vector3(-80, Y, 10), new Vector3(-80, Y, Out - 14), new Vector3(-72, Y, Out), new Vector3(72, Y, Out), new Vector3(80, Y, Out - 14), new Vector3(80, Y, 10) }, 5, BrassF, 5, caps: false);
        TurnedAlong(m, new Vector3(-64, Y, Out), Vector3.UnitX, new[] { (9f, 6f), (24f, 0f), (29f, 4f), (29f, 124f), (24f, 128f), (9f, 122f) }, 10, k => k is 0 or 4 ? new Finish(52, 0.8f) : WhiteF);
        // (the hanging sheet: down the front of the roll, a tear's line across it)
        HotelKit.Tiles(m, WhiteF, Vector3.UnitZ, new Vector3(-62, Y - 45, Out + 29), new Vector3(62, Y - 45, Out + 29), new Vector3(62, Y, Out + 29), new Vector3(-62, Y, Out + 29), 1, 2, (_, j) => j == 0 ? WhiteF.Colour - 1 : WhiteF.Colour);
        return m.ToBody(header);
    }

    // The bath mat: a wide teal rug with a darker border and two stripes, flat on the floor (walked over: BathMatBox)
    // (2026-12-09: a woven mat -- a rolled hem round it, sloping up from the floor and down again to the field; the field woven in a
    // lattice of diamonds in two teals, a darker band inside the hem; a fringe of tassels along each short end)
    public static Body BuildBathMat(byte[] header)
    {
        var m = new CarMesh("the bath mat", new[] { -1 });
        const float X = MatHalfX, Z = MatHalfZ, Hem = 70, Fringe = 60, High = 13, Field = 8;
        Finish teal = new(HrTeal, 0.75f), dark = new(HrTealDark, 0.75f), hem = new(HrTealDark - 1, 0.75f), tassel = new(HrTeal + 1, 0.75f);
        float x0 = -X + Fringe, x1 = X - Fringe;
        // the hem: round the mat, up from the floor to its crown and down to the field
        (float In, float Y)[] roll = { (0, 0), (Hem * 0.35f, High), (Hem * 0.7f, High), (Hem, Field) };
        var corners = new[] { new Vector2(x0, -Z), new Vector2(x1, -Z), new Vector2(x1, Z), new Vector2(x0, Z) };
        var inward = new[] { new Vector2(1, 1), new Vector2(-1, 1), new Vector2(-1, -1), new Vector2(1, -1) };
        for (var s = 0; s < 4; s++)
        {
            int a = s, b = (s + 1) % 4;
            Vector3 At(int c, int k) => new(corners[c].X + inward[c].X * roll[k].In, roll[k].Y, corners[c].Y + inward[c].Y * roll[k].In);
            var outward = -(inward[a] + inward[b]) / 2;
            for (var k = 0; k + 1 < roll.Length; k++)
            {
                float rise = roll[k + 1].Y - roll[k].Y, run = roll[k + 1].In - roll[k].In;
                HotelKit.Face(m, hem, new Vector3(outward.X * rise, run, outward.Y * rise), At(a, k), At(b, k), At(b, k + 1), At(a, k + 1));
            }
        }
        // the field: a lattice of diamonds, a darker band round it
        const int Nu = 20, Nv = 11;
        HotelKit.Tiles(m, teal, Vector3.UnitY, new Vector3(x0 + Hem, Field, -Z + Hem), new Vector3(x1 - Hem, Field, -Z + Hem), new Vector3(x1 - Hem, Field, Z - Hem), new Vector3(x0 + Hem, Field, Z - Hem), Nu, Nv,
            (i, j) => i == 0 || j == 0 || i == Nu - 1 || j == Nv - 1 ? dark.Colour : (i + j) % 4 == 0 || (i - j + 40) % 4 == 0 ? dark.Colour : (i + j) % 2 == 0 ? teal.Colour + 1 : teal.Colour);
        // the fringe: tassels flat on the floor off each short end
        const int Tassels = 16;
        foreach (var sx in new[] { -1, 1 })
            for (var k = 0; k < Tassels; k++)
            {
                float z0 = -Z + 2 * Z * k / Tassels + 8, z1 = -Z + 2 * Z * (k + 1) / Tassels - 8, xa = sx * (X - Fringe), xb = sx * X;
                HotelKit.Face(m, tassel, new Vector3(sx * 0.2f, 1, 0), new Vector3(xa, 5, z0), new Vector3(xa, 5, z1), new Vector3(xb, 1, (z0 + z1) / 2 + 14), new Vector3(xb, 1, (z0 + z1) / 2 - 14));
            }
        return m.ToBody(header);
    }

    // The range: a black iron cooker on its plinth, bevelled all round, under a hob plate a little proud of it; its oven door and its
    // firebox door raised panels with brass handles, the firebox's vents, an ash drawer, a gauge on the oven; the brass rail along its
    // front; the hob's rings turned; a copper pan with its lid and a chrome kettle on them; its round flue up the wall (the user, 2026-12-20:
    // "very flat texturing, we need to make sure things are to a good standard the same as the retail game" -- it was plain boxes)
    private static readonly Finish RgIron = new(3 * 16 + 1, 0.8f), RgIronDark = new(3 * 16 + 0, 0.5f), RgIronLight = new(3 * 16 + 3, 0.8f),
        RgRing = new(3 * 16 + 2, 0.9f), RgBrass = new(6 * 16 + 4, 0.9f), RgCopper = new(5 * 16 + 4, 0.9f), RgChrome = new(3 * 16 + 5, 0.9f),
        RgPorcelain = new(3 * 16 + 8, 0.6f), RgWood = new(1 * 16 + 3, 0.8f), RgGlass = new(3 * 16 + 0, 0.3f);
    public static Body BuildKitchenRange(byte[] header) => BuildKitchenRange(header, false);
    public static Body BuildKitchenRangeLit(byte[] header) => BuildKitchenRange(header, true);
    private static Body BuildKitchenRange(byte[] header, bool lit)
    {
        var m = new CarMesh(lit ? "the range, its oven lit" : "the range", new[] { -1 }) { Limit = Body.RacingLimit };
        const float W = 480, D = 320, High = 860, Front = D - 10;
        Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;
        HotelKit.HardBox(m, new Vector3(0, 40, 0), new Vector3(2 * W - 60, 80, 2 * D - 60), RgIronDark);
        HotelKit.BevelBox(m, new Vector3(0, 440, 0), new Vector3(2 * W, 720, 2 * D - 20), 18, RgIron);
        HotelKit.BevelBox(m, new Vector3(0, High - 30, 0), new Vector3(2 * W + 40, 60, 2 * D + 20), 14, RgIron, RgIronDark);
        // (the oven door, its handle on two posts, its gauge; the firebox door, its vents and its knob; the ash drawer under it)
        HotelKit.RaisedPanel(m, new Vector3(-200, 430, Front + 1), X, Y, Z, 210, 230, 40, 24, 12, RgIron, RgIronLight);
        HotelKit.Rod(m, new Vector3(-330, 610, Front + 50), new Vector3(-70, 610, Front + 50), 11, RgBrass, 6);
        foreach (var x in new[] { -320f, -80f }) HotelKit.Rod(m, new Vector3(x, 610, Front + 2), new Vector3(x, 610, Front + 50), 7, RgBrass, 4);
        HotelKit.Lathe(m, new Vector3(-200, 520, Front + 13), Z, X, Y, new[] { (0f, 0f), (40f, 0f), (40f, 10f), (32f, 12f), (0f, 12f) }, 10, k => k < 3 ? RgBrass : RgPorcelain);
        // (the oven door's window, on its panel's field under the gauge: dark glass, or lit -- the fire's orange, its middle yellow, drawn
        // as they are, unlit)
        Vector3 Pane(float x, float y, float z) => new(x, y, Front + z);
        if (lit)
        {
            HotelKit.Unlit(m, 15 * 16 + 2, Z, Pane(-320, 300, 15), Pane(-80, 300, 15), Pane(-80, 470, 15), Pane(-320, 470, 15));
            HotelKit.Unlit(m, 15 * 16 + 5, Z, Pane(-270, 330, 16), Pane(-130, 330, 16), Pane(-130, 420, 16), Pane(-270, 420, 16));
        }
        else
            HotelKit.Face(m, RgGlass, Z, Pane(-320, 300, 15), Pane(-80, 300, 15), Pane(-80, 470, 15), Pane(-320, 470, 15));
        HotelKit.RaisedPanel(m, new Vector3(230, 500, Front + 1), X, Y, Z, 160, 160, 34, 18, 10, RgIron, RgIronLight);
        foreach (var k in Enumerable.Range(0, 4))
            HotelKit.Face(m, RgIronDark, Z, new Vector3(150, 440 + k * 36, Front + 12), new Vector3(310, 440 + k * 36, Front + 12), new Vector3(310, 452 + k * 36, Front + 12), new Vector3(150, 452 + k * 36, Front + 12));
        HotelKit.Orb(m, new Vector3(230, 610, Front + 30), 22, RgBrass, 6, 3);
        HotelKit.BevelBox(m, new Vector3(230, 220, Front + 8), new Vector3(320, 130, 24), 6, RgIron, RgIronLight);
        HotelKit.Rod(m, new Vector3(190, 220, Front + 30), new Vector3(270, 220, Front + 30), 9, RgBrass, 4);
        // (the brass rail along the front, on a bracket at each end)
        HotelKit.Rod(m, new Vector3(-W + 20, 770, Front + 70), new Vector3(W - 20, 770, Front + 70), 12, RgBrass, 6);
        foreach (var x in new[] { -W + 40, W - 40 }) HotelKit.Rod(m, new Vector3(x, 770, Front + 4), new Vector3(x, 770, Front + 70), 8, RgBrass, 4);
        // (the hob's four rings)
        foreach (var (x, z, r) in new[] { (-230f, -120f, 120f), (230f, -120f, 120f), (-230f, 150f, 140f), (230f, 150f, 110f) })
            HotelKit.Turned(m, new Vector3(x, High, z), new[] { (0f, 0f), (r, 0f), (r, 10f), (r - 14, 18f), (r * 0.45f, 18f), (r * 0.4f, 12f), (0f, 12f) }, 12, RgRing);
        // (the copper pan, its lid and its long handle; the chrome kettle, its spout, its handle over its top)
        var pan = new Vector3(-230, High + 18, 150);
        HotelKit.Turned(m, pan, new[] { (0f, 0f), (118f, 0f), (130f, 12f), (134f, 120f), (144f, 128f), (138f, 136f), (126f, 136f), (112f, 150f), (50f, 168f), (24f, 172f), (26f, 192f), (0f, 196f) }, 12, RgCopper);
        HotelKit.Rod(m, pan + new Vector3(-130, 100, 0), pan + new Vector3(-390, 120, 0), 16, RgWood, 6);
        var kettle = new Vector3(230, High + 18, -120);
        HotelKit.Turned(m, kettle, new[] { (0f, 0f), (108f, 0f), (122f, 20f), (126f, 80f), (116f, 150f), (82f, 196f), (44f, 210f), (32f, 222f), (36f, 232f), (0f, 238f) }, 12, RgChrome);
        HotelKit.Rod(m, kettle + new Vector3(-100, 60, 0), kettle + new Vector3(-200, 170, 0), 18, RgChrome, 6);
        HotelKit.Rod(m, kettle + new Vector3(-200, 170, 0), kettle + new Vector3(-226, 196, 0), 11, RgChrome, 6);
        var arc = Enumerable.Range(0, 5).Select(k => kettle + new Vector3(0, 190 + 120 * MathF.Sin(MathF.PI * k / 4), -95 * MathF.Cos(MathF.PI * k / 4))).ToArray();
        for (var k = 0; k < 4; k++) HotelKit.Rod(m, arc[k], arc[k + 1], 9, RgIronDark, 5);
        // (the flue: a round enamelled pipe up from the hob's back, a collar where it leaves the range, a brass band, its damper; at FlueTop
        // it bends back through a quarter round into the wall behind the range (its face RangeWall from the range's place: HrNorthFace),
        // a collar round it on the wall -- it went straight up past the room's ceiling (the user, 2026-12-20: "The flu from the cooker looks
        // like it should vent thorugh the wall, instead it just goes up past the ceiling"))
        // (its foot clear of the back rings and the kettle: 251 from each ring's middle)
        const float FlueZ = -D + 100, FlueR = 88, FlueTop = 1680, RangeWall = -330, Bend = FlueZ - RangeWall - 10;
        HotelKit.Lathe(m, new Vector3(0, High, FlueZ), Y, X, Z, new[] { (0f, 0f), (110f, 0f), (110f, 36f), (98f, 56f), (FlueR, 66f), (FlueR, 420f), (100f, 428f), (100f, 460f),
            (FlueR, 468f), (FlueR, FlueTop - High), (0f, FlueTop - High) }, 12, k => k is 6 or 7 ? RgBrass : RgIron);
        FlueElbow(m, new Vector3(0, FlueTop, FlueZ - Bend), Bend, FlueR, RgIron);
        HotelKit.Lathe(m, new Vector3(0, FlueTop + Bend, RangeWall + 2), Z, X, Y, new[] { (0f, 0f), (150f, 0f), (150f, 10f), (FlueR + 16, 24f), (0f, 24f) }, 12, _ => RgIron);
        HotelKit.Rod(m, new Vector3(0, High + 300, FlueZ + 80), new Vector3(0, High + 300, FlueZ + 160), 10, RgBrass, 4);
        HotelKit.Orb(m, new Vector3(0, High + 300, FlueZ + 166), 18, RgBrass, 6, 3);
        return m.ToBody(header);
    }

    // A pipe's quarter round from going up (+y) to going back (-z): its bend's middle `c` (the pipe's centre line `bend` from it, starting at
    // c + (0, 0, bend) and ending at c + (0, bend, 0)), the pipe `radius` round; rings of 12 points, each facing out from the centre line
    private static void FlueElbow(CarMesh m, Vector3 c, float bend, float radius, Finish f)
    {
        const int Steps = 5, Round = 12;
        Vector3 Line(int i) { var t = MathF.PI / 2 * i / Steps; return c + new Vector3(0, bend * MathF.Sin(t), bend * MathF.Cos(t)); }
        var rings = new int[Steps + 1][];
        m.Light = f.Light;
        for (var i = 0; i <= Steps; i++)
        {
            var t = MathF.PI / 2 * i / Steps;
            var outward = new Vector3(0, MathF.Sin(t), MathF.Cos(t));
            rings[i] = Enumerable.Range(0, Round).Select(k =>
            {
                var a = k * MathF.Tau / Round;
                return m.P(0, Line(i) + radius * (MathF.Cos(a) * Vector3.UnitX + MathF.Sin(a) * outward));
            }).ToArray();
        }
        for (var i = 0; i < Steps; i++)
        {
            var mid = (Line(i) + Line(i + 1)) / 2;
            for (var k = 0; k < Round; k++)
                m.Out(new[] { rings[i][k], rings[i][(k + 1) % Round], rings[i + 1][(k + 1) % Round], rings[i + 1][k] }, f.Colour, mid);
        }
    }

    // The dresser: the house's wood, on a plinth -- below, a bevelled cupboard of two raised-panel doors with brass knobs under an overhanging
    // top; above, open shelves between two bevelled sides against a back of boards, a cornice over them, and on the shelves the house's plates
    // leant against a rail, blue-rimmed, a row of jugs and bowls on the lowest (it was plain boxes behind a pane of glass)
    private static readonly Finish DrWood = new(1 * 16 + 4, 0.85f), DrWoodDark = new(1 * 16 + 2, 0.8f), DrWoodLight = new(1 * 16 + 5, 0.85f),
        DrPlate = new(3 * 16 + 8, 0.6f), DrRim = new(12 * 16 + 4, 0.7f), DrJug = new(12 * 16 + 3, 0.8f), DrBowl = new(5 * 16 + 4, 0.8f);
    public static Body BuildDresser(byte[] header)
    {
        var m = new CarMesh("the dresser", new[] { -1 }) { Limit = Body.RacingLimit };
        const float W = 480, D = 230, Top = 870, Crown = 2160, Back = -D + 15;
        Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;
        HotelKit.HardBox(m, new Vector3(0, 40, 0), new Vector3(2 * W - 40, 80, 2 * D - 30), DrWoodDark);
        HotelKit.BevelBox(m, new Vector3(0, 80 + (Top - 110) / 2, -5), new Vector3(2 * W, Top - 110, 2 * D - 10), 14, DrWood);
        foreach (var side in new[] { -1f, 1f })
        {
            HotelKit.RaisedPanel(m, new Vector3(side * 236, 80 + (Top - 110) / 2, D - 9), X, Y, Z, 216, 330, 50, 28, 12, DrWoodDark, DrWood);
            HotelKit.Orb(m, new Vector3(side * 60, 560, D + 18), 20, RgBrass, 6, 3);
        }
        HotelKit.BevelBox(m, new Vector3(0, Top - 15, 10), new Vector3(2 * W + 40, 50, 2 * D + 30), 12, DrWoodLight);
        // (the shelves' back: upright boards, each a shade of its own)
        const int Boards = 8;
        for (var k = 0; k < Boards; k++)
        {
            float x0 = -W + 40 + (2 * W - 80) * k / Boards, x1 = -W + 40 + (2 * W - 80) * (k + 1) / Boards;
            var f = new Finish(1 * 16 + 2 + k % 2, 0.6f);
            HotelKit.Face(m, f, Z, new Vector3(x0 + 3, Top + 10, Back), new Vector3(x1 - 3, Top + 10, Back), new Vector3(x1 - 3, Crown - 40, Back), new Vector3(x0 + 3, Crown - 40, Back));
        }
        foreach (var side in new[] { -1f, 1f })
            HotelKit.BevelBox(m, new Vector3(side * (W - 22), (Top + Crown) / 2, Back + 120), new Vector3(44, Crown - Top, 240), 8, DrWood);
        HotelKit.BevelBox(m, new Vector3(0, Crown, Back + 130), new Vector3(2 * W, 70, 270), 14, DrWood);
        HotelKit.BevelBox(m, new Vector3(0, Crown + 55, Back + 140), new Vector3(2 * W + 50, 40, 300), 10, DrWoodLight);
        // (the shelves, a rail over each to lean the plates on -- each shelf and each rail in pieces a plate or so long: a body's polygons are
        // drawn by their middles, and one long bar's middle sorted behind the plates nearer the camera than it, so it showed at its left end
        // and then stopped (the user, 2026-12-20: "it looks like there's a wooden bar that's supposed to go across the front, it starts and
        // just randomly ends"))
        // (a shelf's piece bevelled, a rail's a plain rod: the dresser's points are near the most a body may have)
        const int ShelfPieces = 3, RailPieces = 4;
        foreach (var y in new[] { 1200f, 1520f, 1840f })
        {
            for (var k = 0; k < ShelfPieces; k++)
            {
                float x0 = -W + 40 + (2 * W - 80) * k / ShelfPieces, x1 = -W + 40 + (2 * W - 80) * (k + 1) / ShelfPieces;
                HotelKit.BevelBox(m, new Vector3((x0 + x1) / 2, y, Back + 115), new Vector3(x1 - x0, 30, 220), 6, DrWoodLight);
            }
            for (var k = 0; k < RailPieces; k++)
            {
                float x0 = -W + 44 + (2 * W - 88) * k / RailPieces, x1 = -W + 44 + (2 * W - 88) * (k + 1) / RailPieces;
                HotelKit.Rod(m, new Vector3(x0, y + 80, Back + 200), new Vector3(x1, y + 80, Back + 200), 8, DrWood, 4);
            }
        }
        // (the plates: leant back against the back, three on each of the two upper shelves, clear of the sides -- four came through the right
        // one, their rims drawn on it; the jugs and bowls on the lowest)
        var lean = Vector3.Normalize(new Vector3(0, 0.35f, 1));
        var up = Vector3.Normalize(Vector3.Cross(lean, X));
        foreach (var y in new[] { 1520f, 1840f })
            for (var k = 0; k < 3; k++)
            {
                var centre = new Vector3(-270 + 270 * k, y + 15 + 104, Back + 60);
                HotelKit.Lathe(m, centre, lean, X, up, new[] { (0f, 0f), (62f, 2f), (88f, 11f), (102f, 18f), (98f, 22f), (84f, 16f), (0f, 9f) }, 10, b => b is 2 or 3 ? DrRim : DrPlate);
            }
        // (a stack of two bowls, the jugs and bowls round in 8: the pieces of the shelves and rails took the points a third bowl had)
        foreach (var (x, kind) in new[] { (-320f, 0), (-120f, 1), (110f, 0), (320f, 1) })
            if (kind == 0)
                HotelKit.Turned(m, new Vector3(x, 1215, Back + 110), new[] { (0f, 0f), (60f, 0f), (72f, 30f), (70f, 120f), (56f, 180f), (60f, 200f), (66f, 212f), (0f, 204f) }, 8, DrJug);
            else
                foreach (var h in new[] { 0f, 40f })
                    HotelKit.Turned(m, new Vector3(x, 1215 + h, Back + 110), new[] { (0f, 0f), (50f, 0f), (96f, 30f), (110f, 40f), (100f, 40f), (0f, 12f) }, 8, DrBowl);
        return m.ToBody(header);
    }

    // The island winner's trophy (the inventory's: RaceTrackStory.Errands, TrophyModel): a gold cup on a stem, two handles, on a dark wooden
    // plinth with a gold plate on its front
    public static Body BuildTrophy(byte[] header)
    {
        var m = new CarMesh("the island winner's trophy", new[] { -1 });
        m.Light = 0.8f;
        const int N = 12;
        m.Box(0, new Vector3(0, 90, 0), new Vector3(420, 180, 420), HrWoodDark, top: HrWood);
        m.Box(0, new Vector3(0, 95, 213), new Vector3(240, 80, 6), HrBrass);
        Cylinder(m, Vector3.Zero, 120, 180, 230, N, HrBrass, HrBrass);
        Cylinder(m, Vector3.Zero, 45, 230, 520, N, HrBrass);
        var foot = Ellipse(m, Vector3.Zero, 520, 70, 70, N);
        var belly = Ellipse(m, Vector3.Zero, 700, 230, 230, N);
        var lip = Ellipse(m, Vector3.Zero, 860, 260, 260, N);
        m.Skin(foot, belly, _ => HrBrass, new Vector3(0, 610, 0));
        m.Skin(belly, lip, _ => HrBrass, new Vector3(0, 780, 0));
        var inner = Ellipse(m, Vector3.Zero, 850, 230, 230, N);
        RingTop(m, lip, inner, HrBrass);
        Inside(m, inner, Ellipse(m, Vector3.Zero, 720, 150, 150, N), HrBrass - 3, Vector3.Zero);
        foreach (var side in new[] { -1f, 1f })
        {
            m.Strut(0, new Vector3(side * 250, 820, 0), new Vector3(side * 360, 790, 0), 26, HrBrass);
            m.Strut(0, new Vector3(side * 360, 790, 0), new Vector3(side * 330, 640, 0), 26, HrBrass);
            m.Strut(0, new Vector3(side * 330, 640, 0), new Vector3(side * 215, 620, 0), 26, HrBrass);
        }
        return m.ToBody(header);
    }

    // Twinsen's racing helmet left on a stand in the moon's airlocks, where the game hung the empty space suit (the user, 2026-11-16: "We
    // should show Twinsen's helmet left in the airlocks instead of the spacesuit" -- RaceTrackStory.Emerald, MoonAirlocks): a round steel
    // foot, a pole, the helmet on its top at a head's height (his own: CitadelOveralls.HelmetInto, a head's size)
    public const int HangingHelmet = 156;
    private const float HelmetStandTop = 650, HelmetOnStand = 170;   // (its top under the closet's lintel: at 1000 the helmet hid behind it)
    public static Body BuildHangingHelmet(byte[] header)
    {
        var m = new CarMesh("Twinsen's helmet on its stand", new[] { -1 });
        m.Light = 0.6f;
        Cylinder(m, Vector3.Zero, 170, 0, 40, 12, HrChrome, HrChrome);
        Cylinder(m, Vector3.Zero, 26, 40, HelmetStandTop, 8, HrChrome);
        CitadelOveralls.HelmetInto(m, new Vector3(0, HelmetStandTop + HelmetOnStand * 0.5f, 0), HelmetOnStand);
        return m.ToBody(header);
    }

    // The kitchen's chair, the opening film's (the user, 2026-12-20: "The brief was to remodel the kitchen to match the video so if the chairs
    // are different then yes remodel them too" -- it was the bedroom's teal-cushioned ladder-back, BuildChair): a chunky country chair in a
    // dark red-brown wood, square legs, a seat of three boards, two square posts up from its back corners with flat bevelled tops and two
    // broad boards across between them, the grain streaked down each; its seat's top KitchenSeatTop over the floor (Twinsen sits on it),
    // its seat's middle ChairAhead in front of its place, as the bedroom's. Its seat built as that one's -- in pieces, its legs a hair proud
    // of its corners -- so no leg shows through it (ChairBody). Its wood the film's, (85, 32, 12) in its light and (69, 24, 12) in its shade:
    // the red-orange ramp's third and fourth shades, lit
    private static readonly Finish KcWood = new(5 * 16 + 2, 0.45f), KcTop = new(5 * 16 + 3, 0.42f), KcDark = new(5 * 16 + 1, 0.3f), KcGrain = new(5 * 16 + 1, 0.22f);
    public static Body BuildKitchenChair(byte[] header)
    {
        var m = new CarMesh("the kitchen's chair", new[] { -1 }) { Limit = Body.RacingLimit };
        const float Half = 200, Seat = 56, Apron = 70, Leg = 52, Post = 60, Proud = 3, Z = ChairAhead;
        float Top = KitchenSeatTop, SeatUnder = Top - Seat, FrameLow = SeatUnder - Apron;
        // (the seat: its top in pieces, three boards across, each a shade; round its edge the seat's thickness over the apron's)
        const int Across = 6, Deep = 4;
        var levels = new[] { FrameLow, SeatUnder, Top };
        var nodes = new Dictionary<(int, int, int), int>();
        int G(int i, int j, int level)
        {
            if (!nodes.TryGetValue((i, j, level), out var h))
            {
                m.Light = level == 0 ? KcDark.Light : KcWood.Light;
                nodes[(i, j, level)] = h = m.P(0, new Vector3(-Half + 2 * Half * i / Across, levels[level], Z - Half + 2 * Half * j / Deep));
            }
            return h;
        }
        var middle = new Vector3(0, (FrameLow + Top) / 2, Z);
        for (var i = 0; i < Across; i++)
            for (var j = 0; j < Deep; j++)
                m.Up(new[] { G(i, j, 2), G(i + 1, j, 2), G(i + 1, j + 1, 2), G(i, j + 1, 2) }, KcTop.Colour + (i / 2 == 1 ? 1 : 0));
        var edge = new List<(int, int)>();
        for (var k = 0; k < Across; k++) edge.Add((k, 0));
        for (var k = 0; k < Deep; k++) edge.Add((Across, k));
        for (var k = Across; k > 0; k--) edge.Add((k, Deep));
        for (var k = Deep; k > 0; k--) edge.Add((0, k));
        for (var k = 0; k < edge.Count; k++)
        {
            var (ai, aj) = edge[k];
            var (bi, bj) = edge[(k + 1) % edge.Count];
            m.Out(new[] { G(ai, aj, 0), G(bi, bj, 0), G(bi, bj, 1), G(ai, aj, 1) }, KcDark.Colour, middle);
            m.Out(new[] { G(ai, aj, 1), G(bi, bj, 1), G(bi, bj, 2), G(ai, aj, 2) }, KcWood.Colour, middle);
        }
        // (the legs, bevelled, from the floor up under the seat; the stretchers low between them)
        float LegX = Half - Leg / 2 + Proud, LegZ = Half - Leg / 2 + Proud;
        foreach (var sx in new[] { -1, 1 })
            foreach (var sz in new[] { -1, 1 })
                HotelKit.BevelBox(m, new Vector3(sx * LegX, FrameLow / 2, Z + sz * LegZ), new Vector3(Leg, FrameLow, Leg), 7, KcWood);
        foreach (var s in new[] { -1, 1 })
            HotelKit.BevelBox(m, new Vector3(s * (Half - Leg / 2), 110, Z), new Vector3(26, 30, 2 * Half - Leg), 5, KcDark);
        HotelKit.BevelBox(m, new Vector3(0, 130, Z + Half - Leg / 2), new Vector3(2 * Half - Leg, 30, 26), 5, KcDark);
        // (the back: its two posts, upright, flat-topped; the two broad boards between them, a streak or two of grain down each face)
        const float PostHigh = 640;
        var zb = Z - Half + Post / 2;
        foreach (var s in new[] { -1, 1 })
            HotelKit.BevelBox(m, new Vector3(s * (Half - Post / 2), Top + PostHigh / 2, zb), new Vector3(Post, PostHigh, Post), 9, KcWood);
        const float BoardHigh = 160, BoardThick = 28;
        var boardWide = 2 * Half - 2 * Post + 10;
        foreach (var (y, k) in new[] { (Top + 250f, 0), (Top + 490f, 1) })
        {
            HotelKit.BevelBox(m, new Vector3(0, y, zb), new Vector3(boardWide, BoardHigh, BoardThick), 7, KcWood);
            foreach (var face in new[] { -1f, 1f })
                foreach (var (t, slope) in new[] { (0.28f + 0.1f * k, 0.12f), (0.62f - 0.08f * k, -0.1f) })
                {
                    float gy = y - BoardHigh / 2 + BoardHigh * t, gz = zb + face * (BoardThick / 2 + 1);
                    HotelKit.Face(m, KcGrain, new Vector3(0, 0, face), new Vector3(-boardWide / 2 + 30, gy - 3, gz), new Vector3(boardWide / 2 - 40, gy - 3 + BoardHigh * slope, gz),
                                  new Vector3(boardWide / 2 - 40, gy + 3 + BoardHigh * slope, gz), new Vector3(-boardWide / 2 + 30, gy + 3, gz));
                }
        }
        return m.ToBody(header);
    }

    // The bathroom's window (the user, 2026-12-20: "When we added in the bathroom we removed a window that still exists on the outside of the
    // house, let's add the window into the bathroom, I think it'll sit between the shower and the toilet. Let's have the window slightly
    // ajar"): the house's own from outside -- a teal frame, four panes a side -- on the north wall between the shower (to x 3,520) and the
    // toilet (from 4,614). Its left casement shut; its right one swung BathWindowAjar into the room on its hinge at the frame's right, the
    // day outside in the gap (the sky, the hedge's top); a white sill under it, a rubber duck on the sill. All of it in front of the wall's
    // face, none in the wall (the room's bricks would be drawn over it). Its place the wall's face; the room +z.
    public const int BathWindowX = 3990;
    private const float BwWide = 640, BwHigh = 820, BwSill = 1000, BwCasing = 70, BwSash = 44, BwBar = 18, BwAjar = 30;
    private static readonly Finish BwFrame = new(10 * 16 + 4, 0.5f), BwFrameDark = new(10 * 16 + 2, 0.45f), BwGlass = new(11 * 16 + 9, 0.3f),
        BwSillF = new(3 * 16 + 7, 0.6f), BwBrass = new(6 * 16 + 8, 0.7f), BwDuck = new(6 * 16 + 9, 0.6f), BwBeak = new(5 * 16 + 9, 0.6f);
    private const int BwSky = 12 * 16 + 12, BwHedge = 7 * 16 + 5, BwShade = 10 * 16 + 1;
    public static Body BuildBathWindow(byte[] header)
    {
        var m = new CarMesh("the bathroom's window", new[] { -1 }) { Limit = Body.RacingLimit };
        const float W = BwWide, H = BwHigh, Y0 = BwSill, C = BwCasing;
        float x0 = -W / 2, x1 = W / 2, y1 = Y0 + H;
        // a box along u (half hu), v (hv), n (hn) round c -- its six sides each a hard face (the open casement's, turned)
        void Slab(Vector3 c, Vector3 u, Vector3 v, Vector3 n, float hu, float hv, float hn, Finish f)
        {
            Vector3 P(float a, float b, float d) => c + u * (a * hu) + v * (b * hv) + n * (d * hn);
            HotelKit.Face(m, f, n, P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1));
            HotelKit.Face(m, f, -n, P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1));
            HotelKit.Face(m, f, u, P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1));
            HotelKit.Face(m, f, -u, P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1));
            HotelKit.Face(m, f, v, P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1));
            HotelKit.Face(m, f, -v, P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1));
        }
        // (the gap behind the frame: the day -- the sky, and the hedge's top along its foot -- drawn as it is, unlit; the shut half's glass
        // over it)
        HotelKit.Unlit(m, BwSky, Vector3.UnitZ, new Vector3(x0, Y0 + 150, 2), new Vector3(x1, Y0 + 150, 2), new Vector3(x1, y1, 2), new Vector3(x0, y1, 2));
        HotelKit.Unlit(m, BwHedge, Vector3.UnitZ, new Vector3(x0, Y0, 2), new Vector3(x1, Y0, 2), new Vector3(x1, Y0 + 150, 2), new Vector3(x0, Y0 + 150, 2));
        // (the reveal's shadow along the gap's top and left, where the frame stands off the wall)
        HotelKit.Unlit(m, BwShade, Vector3.UnitZ, new Vector3(x0, y1 - 26, 3), new Vector3(x1, y1 - 26, 3), new Vector3(x1, y1, 3), new Vector3(x0, y1, 3));
        // the casing round it, mitred square: the stiles to the head's top, the head across
        HotelKit.BevelBox(m, new Vector3(x0 - C / 2, (Y0 + y1 + C) / 2, 25), new Vector3(C, H + C, 50), 9, BwFrame);
        HotelKit.BevelBox(m, new Vector3(x1 + C / 2, (Y0 + y1 + C) / 2, 25), new Vector3(C, H + C, 50), 9, BwFrame);
        HotelKit.BevelBox(m, new Vector3(0, y1 + C / 2, 25), new Vector3(W, C, 50), 9, BwFrame);
        // the sill, white, deeper and wider than the casing, a moulded lip under it
        HotelKit.BevelBox(m, new Vector3(0, Y0 - 24, 62), new Vector3(W + 2 * C + 80, 48, 124), 10, BwSillF);
        HotelKit.BevelBox(m, new Vector3(0, Y0 - 66, 30), new Vector3(W + 2 * C + 20, 36, 60), 8, BwSillF);
        // a casement: its frame's four rails, the glazing bars' cross, four panes -- along u from its hinge side (u0) to its meeting side,
        // up v, out n; the panes set back in its frame
        void Casement(Vector3 hinge, Vector3 along, float wide)
        {
            var up = Vector3.UnitY;
            var n = Vector3.Normalize(Vector3.Cross(along, up));
            if (n.Z < 0) n = -n;
            Vector3 At(float s, float y, float d) => hinge + along * s + up * (y - Y0) + n * d;
            const float S = BwSash, B = BwBar, D = 34;
            // (the rails: hinge stile, meeting stile, bottom and top rails)
            Slab(At(S / 2, Y0 + H / 2, D / 2), along, up, n, S / 2, H / 2, D / 2, BwFrame);
            Slab(At(wide - S / 2, Y0 + H / 2, D / 2), along, up, n, S / 2, H / 2, D / 2, BwFrame);
            Slab(At(wide / 2, Y0 + S / 2 + 6, D / 2), along, up, n, wide / 2 - S, S / 2 + 6, D / 2, BwFrame);
            Slab(At(wide / 2, y1 - S / 2, D / 2), along, up, n, wide / 2 - S, S / 2, D / 2, BwFrame);
            // (the glazing bars, thinner, the cross through the panes' middle)
            Slab(At(wide / 2, Y0 + H / 2, D / 2 - 4), along, up, n, B / 2, H / 2 - S, D / 2 - 6, BwFrameDark);
            Slab(At(wide / 2, Y0 + H / 2, D / 2 - 4), along, up, n, wide / 2 - S, B / 2, D / 2 - 6, BwFrameDark);
            // (the panes, a hair inside the frame's middle, both faces: the open one is seen from its back)
            float a0 = S, a1 = wide - S, b0 = Y0 + S + 12, b1 = y1 - S;
            foreach (var face in new[] { 1f, -1f })
                HotelKit.Face(m, BwGlass, n * face, At(a0, b0, D / 2 + face), At(a1, b0, D / 2 + face), At(a1, b1, D / 2 + face), At(a0, b1, D / 2 + face));
            // (its handle on the meeting stile, brass)
            Slab(At(wide - S / 2, Y0 + H / 2 - 40, D + 14), along, up, n, 8, 34, 14, BwBrass);
        }
        // (the left one shut: hinged at the frame's left, along +x; the right one hinged at the frame's right, swung BwAjar degrees in)
        Casement(new Vector3(x0, Y0, 6), Vector3.UnitX, W / 2);
        var ajar = BwAjar * MathF.PI / 180;
        Casement(new Vector3(x1, Y0, 6), new Vector3(-MathF.Cos(ajar), 0, MathF.Sin(ajar)), W / 2);
        // a rubber duck on the sill, left of the middle, looking into the room
        var duck = new Vector3(-170, Y0 + 2, 70);
        HotelKit.Orb(m, duck + new Vector3(0, 48, 0), 52, BwDuck, 8, 4, 0.8f);
        HotelKit.Orb(m, duck + new Vector3(-30, 52, 26), 30, BwDuck, 6, 3, 0.7f);
        HotelKit.Orb(m, duck + new Vector3(28, 112, 14), 32, BwDuck, 8, 4);
        HotelKit.BevelBox(m, duck + new Vector3(28, 108, 50), new Vector3(30, 12, 26), 4, BwBeak);
        return m.ToBody(header);
    }
}

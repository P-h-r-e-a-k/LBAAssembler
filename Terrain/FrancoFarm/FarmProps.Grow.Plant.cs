using System.Numerics;
using LbaBodyStudio;
using static LBAAssembler.Terrain.FrancoFarm.FarmRoom;

namespace LBAAssembler.Terrain.FrancoFarm;

// The fertiliser plant at the manure lift's head (FarmRoom.Grow.cs says where; the user, 2026-12-08: the lift "carries the manure from the
// animals back up to the top room where it's used to help fertilise the hydroponics"). What a real manure-to-nutrient line has, in the order
// the muck goes: a receiving hopper with a grizzly grate and a rotary valve, an inclined screw conveyor, an in-vessel composting drum turning
// on trunnion rollers (riding tyres, a girth gear and its chain drive, inspection hatches, an exhaust duct to the biofilter), a bucket
// elevator, a belt conveyor in a truss gallery, aerated compost-tea brewers (cone-bottomed tanks, a regenerative blower, air lines to the
// cones, a stirrer, the compost in a mesh basket), bag filters, A and B stock tanks with peristaltic dosing pumps and an EC/pH controller, a
// nutrient reservoir, duty and standby supply pumps with a pressure vessel and a UV steriliser, the manifold's valves and gauges, the main.
// Each body stands where it's placed at beta 0, its faces the camera never sees left out (GrowDone).
internal static partial class FarmProps
{
    public const int GrowHopper = 95, GrowDrum = 96, GrowElevator = 97, GrowBrewers = 98, GrowFilters = 99, GrowDosing = 100, GrowReservoir = 101, GrowSupply = 102, GrowBrewDeck = 103, GrowGallery = 226, GrowGalleryPost = 227;

    private static IEnumerable<(int Generic, string Name, Func<byte[], Body> Build)> GrowPlantBodies => new (int, string, Func<byte[], Body>)[]
    {
        (GrowHopper, "the fertiliser plant's receiving hopper under the lift's chute, its grate, rotary valve and the screw conveyor up to the drum", BuildGrowHopper),
        (GrowDrum, "the fertiliser plant's composting drum on its rollers, its drive, hoods and exhaust duct", BuildGrowDrum),
        (GrowElevator, "the fertiliser plant's bucket elevator", BuildGrowElevator),
        (GrowGallery, "the fertiliser plant's conveyor gallery from the bucket elevator to the brewers", BuildGrowGallery),
        (GrowGalleryPost, "the conveyor gallery's post on the brewers' deck", BuildGrowGalleryPost),
        (GrowBrewers, "the fertiliser plant's compost-tea brewers on their deck, the blower and air lines", BuildGrowBrewers),
        (GrowBrewDeck, "the fertiliser plant's brewers' deck: the regenerative blower and its air lines, the molasses, the railing and steps", BuildGrowBrewDeck),
        (GrowFilters, "the fertiliser plant's bag filters, screen filter and transfer pump", BuildGrowFilters),
        (GrowDosing, "the fertiliser plant's dosing station: stock tanks A and B, the acid, the pumps and the EC/pH controller", BuildGrowDosing),
        (GrowReservoir, "the fertiliser plant's nutrient reservoir: ribbed tank, ladder, level gauge", BuildGrowReservoir),
        (GrowSupply, "the fertiliser plant's supply pumps, pressure vessel, UV steriliser, manifold and the main's riser", BuildGrowSupply),
    };

    // (the drum's box to the last of it south -- zvcheck had him 275 into it)
    private static short[]? GrowPlantBox(int generic) => generic switch
    {
        GrowHopper => new short[] { -480, 0, -1150, 520, 1900, 470 },
        GrowDrum => new short[] { -1300, 0, 100, 1240, 1700, 1816 },
        // (the elevator from its foot on the drum's plinth; the gallery high over the walk, Twinsen walks under it -- one box overhead for
        // both drew the elevator over him where he stood east of it: the user, 2026-12-11, "Some of the object draw order in the Farm is
        // wrong causing Twinsen to appear behind objects instead of in front of them")
        GrowElevator => new short[] { -330, 256, -330, 330, 2900, 330 },
        GrowGallery => new short[] { -330, 1300, 330, 330, 2900, (short)(GrowGalleryEnd - GrowElevatorZ + 250) },
        GrowGalleryPost => new short[] { -130, 256, (short)(GalleryPostZ - 130), 130, GrowGalleryY - 100, (short)(GalleryPostZ + 130) },
        GrowBrewers => new short[] { -1270, 0, -1010, 1270, 1700, 1010 },
        GrowBrewDeck => new short[] { -1270, 0, -1010, 1270, 1100, 1010 },
        GrowFilters => new short[] { -500, 0, -900, 500, 1200, 800 },
        GrowDosing => new short[] { -500, 0, -900, 500, 1700, 800 },
        GrowReservoir => new short[] { -1200, 0, -1200, 1200, 2000, 1250 },
        GrowSupply => new short[] { -1300, 0, -600, 1450, 1200, 380 },
        _ => null,
    };

    // =====================================================================================================================================
    // The receiving hopper (its middle under the chute, FarmRoom.GrowHopperX/Z): four legs braced on the camera's sides, the rim's angle
    // frame, the four sloping sheets with their stiffeners, a splash plate up its east side (the chute throws east), the grizzly grate over
    // the muck heaped in it, a hazard band; under the throat the rotary valve and its motor, and the screw conveyor climbing from it to the
    // drum's inlet hood (its flanged sections, its drive at the top, the spout down into the hood); spilt muck at its feet.
    private static Body BuildGrowHopper(byte[] header)
    {
        const string name = "the receiving hopper";
        var m = GrowMesh(name);
        const float L = 380, rim = 1250, R = 450, throat = 140, neck = 560;
        foreach (var (x, z) in new[] { (-L, -L), (L, -L), (L, L), (-L, L) })
            GrowPost(m, new Vector3(x, 0, z), rim - 40, 90, GrowGalv);
        // the braces: a cross on the south face and the east face
        GrowBeam(m, new Vector3(-L, 120, L), new Vector3(L, 800, L), CropZ, 50, 50, 8, GrowGalv);
        GrowBeam(m, new Vector3(L, 120, L), new Vector3(-L, 800, L), CropZ, 50, 50, 8, GrowGalv);
        GrowBeam(m, new Vector3(L, 120, -L), new Vector3(L, 800, L), CropX, 50, 50, 8, GrowGalv);
        GrowAlongX(m, -L, L, 120, L, 60, 60, GrowGalv);
        GrowAlongZ(m, -L, L, 120, L, 60, 60, GrowGalv);
        CropMark(m, "legs");
        // the sloping sheets (each its own plane: the south and east ones lit apart), the rim frame round their top
        Vector3 Top(float x, float z) => new(x, rim, z);
        Vector3 Bot(float x, float z) => new(x, neck, z);
        HotelKit.Face(m, GrowYellow, new Vector3(0, 0.6f, 1), Bot(-throat, throat), Bot(throat, throat), Top(R, R), Top(-R, R));
        HotelKit.Face(m, GrowYellow, new Vector3(1, 0.6f, 0), Bot(throat, -throat), Bot(throat, throat), Top(R, R), Top(R, -R));
        // (the inside faces seen over the rim: the north and west sheets' upper faces)
        HotelKit.Face(m, new Finish(6 * 16 + 2, 1f), new Vector3(0, 0.6f, 1), Bot(-throat, -throat), Bot(throat, -throat), Top(R - 20, -R + 20), Top(-R + 20, -R + 20));
        HotelKit.Face(m, new Finish(6 * 16 + 2, 1f), new Vector3(1, 0.6f, 0), Bot(-throat, -throat), Bot(-throat, throat), Top(-R + 20, R - 20), Top(-R + 20, -R + 20));
        GrowAlongX(m, -R - 40, R + 40, rim, R, 70, 70, GrowGalv);
        GrowAlongZ(m, -R - 40, R + 40, rim, R, 70, 70, GrowGalv);
        GrowAlongX(m, -R - 40, R + 40, rim, -R, 70, 70, GrowGalv);
        GrowAlongZ(m, -R - 40, R + 40, rim, -R, 70, 70, GrowGalv);
        // stiffeners down the south and east sheets
        foreach (var s in new[] { -0.45f, 0.45f })
        {
            GrowBeam(m, Bot(s * throat * 2, throat) + new Vector3(0, 0, 18), Top(s * R * 1.1f, R) + new Vector3(0, -40, 18), CropX, 36, 36, 6, GrowYellow);
            GrowBeam(m, Bot(throat, s * throat * 2) + new Vector3(18, 0, 0), Top(R, s * R * 1.1f) + new Vector3(18, -40, 0), CropZ, 36, 36, 6, GrowYellow);
        }
        GrowStripes(m, new Vector3(0, rim - 8, R + 37), CropZ, CropX, 2 * R, 40, 9);
        CropMark(m, "sheets");
        // the muck heaped in it over the rim where the chute drops it (west), lumps rolled east on the grate
        GrowBlob(m, new Vector3(-80, rim - 60, 0), 400, 950, i => CropRand(951, i) < 0.3f ? GrowManureWet.Colour : GrowManure.Colour + (int)(CropRand(952, i) * 2.5f), 0.55f, 1f, 8, 4, 0.22f);
        foreach (var (x, z, r) in new[] { (180f, 200f, 110f), (250f, -150f, 90f), (60f, 330f, 80f) })
            GrowBlob(m, new Vector3(x, rim + 50, z), r, 953 + (int)x, i => GrowManure.Colour + (i % 3 == 0 ? 2 : 0), 0.6f, 1f, 5, 3);
        // the grizzly grate: bars along x
        for (var k = 0; k < 5; k++) GrowAlongX(m, -R + 10, R - 10, rim + 30, -R + 90 + k * (2 * R - 180) / 4f, 30, 40, GrowSteelDark);
        CropMark(m, "grate+muck");
        // the throat, the rotary valve (a drum across x), its motor
        GrowBox(m, new Vector3(0, neck - 50, 0), new Vector3(2 * throat + 20, 100, 2 * throat + 20), 10, GrowYellow);
        GrowCylinder(m, new Vector3(-170, 360, 0), new Vector3(170, 360, 0), 150, GrowSteelDark, 8, GrowGalv);
        GrowMotor(m, new Vector3(390, 360, 0), new Vector3(-1, 0, 0), 85, 200, GrowMachine);
        CropMark(m, "valve");
        // the screw conveyor: from under the valve up to over the drum's inlet hood (its spout down into the hood's top)
        var foot = new Vector3(0, 230, -60);
        var head = new Vector3(GrowDrumWest - 90 - GrowHopperX, GrowDrumAxisY + 650, GrowDrumAxisZ - GrowHopperZ + 120);
        var dir = Vector3.Normalize(head - foot);
        GrowCylinder(m, foot - dir * 120, head + dir * 60, 130, GrowMachine, 8, GrowMachineDark);
        var len = Vector3.Distance(foot, head);
        for (var k = 1; k <= 3; k++) GrowFlange(m, foot + dir * len * k / 4f, dir, 130, GrowMachineDark, 8);
        // its drive at the head: a gearbox and motor in line
        GrowBox(m, head + dir * 160, new Vector3(260, 260, 260), 30, GrowMachineDark);
        GrowMotor(m, head + dir * 520 + CropY * 20, -dir, 95, 260, GrowMachine);
        // the spout down into the hood
        GrowCylinder(m, head - CropY * 60, head - CropY * 360, 95, GrowMachineDark, 6);
        // the prop under it
        var mid = foot + dir * len * 0.45f;
        GrowPost(m, new Vector3(mid.X, 0, mid.Z), mid.Y - 120, 70, GrowGalv);
        CropMark(m, "screw");
        // spilt muck at the hopper's feet
        foreach (var (x, z, r) in new[] { (300f, 520f, 120f), (-200f, 540f, 90f), (520f, 200f, 100f) })
            GrowBlob(m, new Vector3(x, 20, z), r, 960 + (int)z, i => GrowManure.Colour + (i % 4 == 0 ? 2 : 0), 0.35f, 0.9f, 6, 3);
        return GrowDone(m, header, name);
    }

    // =====================================================================================================================================
    // The composting drum on its plinth (origin: the plinth's top at its middle, on the north wall: z 0 the wall): the drum along x in red
    // oxide, its seams, two riding tyres on their trunnion rollers and stands, the girth gear, its chain guard and gear motor, two bolted
    // inspection hatches, a thermometer; the inlet hood at its west end (the screw's spout drops into it) with the exhaust duct up the rock
    // to the biofilter; the outlet hood at its east end over the elevator's boot; the control box with its lamps on a post.
    private static Body BuildGrowDrum(byte[] header)
    {
        const string name = "the composting drum";
        var m = GrowMesh(name);
        float w = GrowDrumWest - GrowDrumX, e = GrowDrumEast - GrowDrumX, z = GrowDrumAxisZ - NorthFace, y = GrowDrumAxisY - 256, R = GrowDrumR;
        float len = e - w, tyreA = w + 330, tyreB = e - 330, gear = w + len * 0.45f;
        // the drum: shell, seams, tyres, the girth gear (its teeth a ring of facets)
        var profile = new List<(float, float)> { (R * 0.96f, 0f), (R, 20f) };
        void Band(float at, float rr, float half) { profile.Add((R, at - half - 10)); profile.Add((rr, at - half)); profile.Add((rr, at + half)); profile.Add((R, at + half + 10)); }
        Band(tyreA - w, R + 55, 70);
        Band(gear - w, R + 70, 45);
        Band(tyreB - w, R + 55, 70);
        profile.Add((R, len - 20)); profile.Add((R * 0.96f, len));
        var ord = profile.Select(p => p).OrderBy(p => p.Item2).ToArray();
        GrowLathe(m, new Vector3(w, y, z), CropX, ord, 14, k =>
        {
            var at = (ord[Math.Min(k, ord.Length - 1)].Item2 + ord[Math.Min(k + 1, ord.Length - 1)].Item2) / 2;
            if (MathF.Abs(at - (gear - w)) <= 50) return GrowGalv;
            if (MathF.Abs(at - (tyreA - w)) <= 75 || MathF.Abs(at - (tyreB - w)) <= 75) return GrowSteelDark;
            return GrowOxide;
        });
        CropMark(m, "drum");
        // the hatches: bolted plates on the drum's south-up face, a thermometer dial between
        foreach (var hx in new[] { w + len * 0.25f, w + len * 0.72f })
        {
            var n = Vector3.Normalize(new Vector3(0, 0.6f, 1));
            GrowPanel(m, new Vector3(hx, y, z) + n * (R + 2), n, CropX, 300, 220, 22, GrowOxideDark);
            foreach (var s in new[] { -1f, 1f }) GrowBox(m, new Vector3(hx + s * 120, y, z) + n * (R + 30), new Vector3(30, 40, 40), 6, GrowGalv);
        }
        GrowGauge(m, new Vector3(w + len * 0.5f, y + R * 0.75f, z + R * 0.75f), new Vector3(0, 0.7f, 1), 45);
        CropMark(m, "hatches");
        // the trunnion stands: a base under each tyre, its two rollers along x
        foreach (var tx in new[] { tyreA, tyreB })
        {
            GrowBoxOn(m, new Vector3(tx, 0, z), new Vector3(360, 190, 1000), 24, GrowMachineDark);
            foreach (var s in new[] { -1f, 1f })
            {
                var rc = new Vector3(tx, y - (R + 55 + 100) * 0.82f, z + s * (R + 55 + 100) * 0.57f);
                GrowBox(m, new Vector3(tx, (rc.Y + 190) / 2, rc.Z), new Vector3(220, rc.Y - 190, 120), 0, GrowMachine);
                GrowCylinder(m, rc - CropX * 90, rc + CropX * 90, 100, GrowSteelDark, 8, GrowGalv);
            }
        }
        CropMark(m, "stands");
        // the drive: the gear motor on its base south of the gear, the chain guard rising to the gear
        var motor = new Vector3(gear, 0, z + R + 330);
        GrowBoxOn(m, motor, new Vector3(520, 140, 300), 18, GrowMachineDark);
        GrowBox(m, motor + new Vector3(-80, 280, 0), new Vector3(260, 280, 240), 28, GrowMachine);
        GrowMotor(m, motor + new Vector3(330, 280, 0), new Vector3(-1, 0, 0), 110, 300, GrowMachine);
        var guardFoot = motor + new Vector3(-80, 300, -60);
        var guardTop = new Vector3(gear, y - R * 0.55f, z + R * 0.8f);
        GrowBeam(m, guardFoot, guardTop, CropX, 200, 140, 30, GrowYellow);
        CropMark(m, "drive");
        // the inlet hood at the west end, the exhaust duct from its top up the rock, bending into it
        var hoodW = new Vector3(w - 85, 0, z);
        GrowBoxOn(m, hoodW + new Vector3(0, 0, 0), new Vector3(170, y + R + 200, 2 * R + 160), 50, GrowMachine, GrowMachineDark);
        // (the end frames were plain slabs -- the user, 2026-12-11: "A lot of the farm models look flat and need revisiting": each
        // stands on a bolted foot flange under a capping plate, the outlet's face in a moulded frame, bolted at its corners)
        GrowBoxOn(m, hoodW, new Vector3(230, 56, 2 * R + 220), 14, GrowMachineDark, GrowMachine);
        GrowBoxOn(m, hoodW + CropY * (y + R + 200), new Vector3(214, 40, 2 * R + 204), 12, GrowMachineDark, GrowMachine);
        var duct = new[] { new Vector3(w - 85, y + R + 200, z - 200), new Vector3(w - 85, y + R + 700, z - 200), new Vector3(w - 85, y + R + 1050, z - 420), new Vector3(w - 85, y + R + 1250, 40) };
        GrowPipe(m, duct, 120, GrowGalv, 8);
        foreach (var p in duct[..2]) GrowFlange(m, p + CropY * 40, CropY, 120, GrowSteelDark, 8);
        GrowPanel(m, new Vector3(w - 85, y + R + 520, z - 70), CropZ, CropX, 220, 120, 10, GrowWhite);
        CropMark(m, "inlet hood");
        // the outlet hood at the east end: a box down to the plinth, its chute out east to the elevator's boot
        GrowBoxOn(m, new Vector3(e + 95, 0, z), new Vector3(190, y + R + 120, 2 * R + 140), 50, GrowMachine, GrowMachineDark);
        GrowBoxOn(m, new Vector3(e + 95, 0, z), new Vector3(250, 56, 2 * R + 200), 14, GrowMachineDark, GrowMachine);
        GrowBoxOn(m, new Vector3(e + 95, y + R + 120, z), new Vector3(234, 40, 2 * R + 184), 12, GrowMachineDark, GrowMachine);
        GrowFrame(m, new Vector3(e + 191, (y + R + 120 + 56) / 2, z), CropX, CropZ, 2 * R + 40, y + R + 120 - 56 - 100, 30, 64, GrowMachine);
        foreach (var (sz, sy) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) })
            AntKit.Bolt(m, new Vector3(e + 221, (y + R + 120 + 56) / 2 + sy * ((y + R + 120 - 56 - 100) / 2 - 32), z + sz * (R + 20 - 32)), CropX, 20, GrowGalv);
        GrowPanel(m, new Vector3(e + 191, y - 150, z + 60), CropX, CropZ, 560, 520, 18, GrowMachineDark);
        GrowBox(m, new Vector3(e + 215, y - 150, z + 270), new Vector3(30, 120, 40), 4, GrowGalv);
        GrowBeam(m, new Vector3(e + 190, 380, z + 120), new Vector3(GrowElevatorX - GrowDrumX - 170, 250, GrowElevatorZ - NorthFace), CropY, 180, 160, 26, GrowMachine);
        CropMark(m, "outlet hood");
        // the control box on a post at the west end's south corner: its door, two lamps (running, fault), a stop button
        var post = new Vector3(w + 120, 0, z + R + 420);
        GrowPost(m, post, 1300, 70, GrowGalv);
        GrowBox(m, post + new Vector3(0, 1150, 60), new Vector3(320, 380, 140), 22, GrowWhite);
        GrowLit(m, GrowGlowGreen, post + new Vector3(-80, 1260, 132), CropZ, CropX, 50, 50);
        GrowLit(m, GrowGlowRed - 1, post + new Vector3(0, 1260, 132), CropZ, CropX, 50, 50);
        GrowLathe(m, post + new Vector3(90, 1150, 130), CropZ, new[] { (0f, 0f), (40f, 0f), (40f, 20f), (32f, 40f), (0f, 44f) }, 8, GrowRed);
        GrowLit(m, GrowScreenDark, post + new Vector3(-20, 1080, 132), CropZ, CropX, 200, 60);
        return GrowDone(m, header, name);
    }

    // =====================================================================================================================================
    // The bucket elevator at the drum's east end (its foot on the plinth) and the conveyor gallery south from its head over the walk to the
    // brewers: the boot, the two trunks with their bolted inspection doors, the head and its drive, the head's spout into the gallery; the
    // gallery a box truss carrying the belt (its idlers, the compost riding it), a hand-rail, the tail and head pulleys, its post on the deck
    // and the downspout into the east brewer's hatch.
    private static Body BuildGrowElevator(byte[] header)
    {
        const string name = "the bucket elevator";
        var m = GrowMesh(name);
        const float foot = 256, top = GrowGalleryY + 250;
        // the boot
        GrowBoxOn(m, new Vector3(0, foot, 0), new Vector3(420, 420, 600), 36, GrowMachine);
        // the trunks
        foreach (var s in new[] { -1f, 1f })
        {
            GrowBoxOn(m, new Vector3(0, foot + 400, s * 140), new Vector3(240, top - foot - 600, 200), 26, GrowMachine);
            for (var k = 0; k < 2; k++) GrowPanel(m, new Vector3(0, foot + 900 + k * 700, s * 140) + CropX * 121, CropX, CropZ, 150, 260, 12, GrowMachineDark);
        }
        GrowPanel(m, new Vector3(0, foot + 900, 240), CropZ, CropX, 180, 300, 12, GrowMachineDark);
        // the head: a box, its top a half drum across x
        GrowBoxOn(m, new Vector3(0, top - 200, 0), new Vector3(300, 260, 640), 30, GrowMachine);
        GrowLathe(m, new Vector3(-150, top + 60, 0), CropX, new[] { (0f, 0f), (300f, 0f), (320f, 15f), (320f, 285f), (300f, 300f), (0f, 300f) }, 10, GrowMachine);
        GrowMotor(m, new Vector3(380, top - 80, 0), new Vector3(-1, 0, 0), 100, 230, GrowYellow);
        GrowStripes(m, new Vector3(0, foot + 430, 301), CropZ, CropX, 400, 50, 7);
        return GrowDone(m, header, name);
    }

    // The gallery's post down to the brewers' deck (the elevator's origin), boxed from the deck up: in the gallery's box overhead it was drawn
    // over Twinsen where he stood east of the deck.
    private const int GalleryPostZ = GrowGalleryEnd - GrowElevatorZ - 220;
    private static Body BuildGrowGalleryPost(byte[] header)
    {
        const string name = "the gallery's post";
        var m = GrowMesh(name);
        const float foot = 256;
        GrowPost(m, new Vector3(0, foot, GalleryPostZ), GrowGalleryY - 160, 110, GrowGalv);
        GrowBoxOn(m, new Vector3(0, foot, GalleryPostZ), new Vector3(260, 30, 260), 8, GrowGalv);
        return GrowDone(m, header, name);
    }

    // The conveyor gallery (the elevator's origin): from the elevator's head south over the walk to the brewers, its post down to their deck.
    private static Body BuildGrowGallery(byte[] header)
    {
        const string name = "the conveyor gallery";
        var m = GrowMesh(name);
        const float foot = 256;
        // the gallery: from the head south to over the brewer, the belt in it
        var a = new Vector3(0, GrowGalleryY, 330);
        var b = new Vector3(0, GrowGalleryY, GrowGalleryEnd - GrowElevatorZ);
        GrowTruss(m, a, b, CropX, 520, 320, 700, 40, GrowGalv, false);
        // the belt: its top run in the trough (two sloping wings and the bed), the compost on it in lumps
        var y0 = GrowGalleryY + 175;
        HotelKit.Face(m, GrowRubber, CropY, new Vector3(-110, y0, a.Z), new Vector3(110, y0, a.Z), new Vector3(110, y0, b.Z), new Vector3(-110, y0, b.Z));
        HotelKit.Face(m, GrowBlack, new Vector3(-1, 1, 0), new Vector3(110, y0, a.Z), new Vector3(200, y0 + 70, a.Z), new Vector3(200, y0 + 70, b.Z), new Vector3(110, y0, b.Z));
        GrowAlongZ(m, a.Z, b.Z, y0 + 60, 225, 40, 90, GrowGalv);
        for (var k = 0; k < 7; k++)
        {
            var zz = a.Z + 200 + k * (b.Z - a.Z - 400) / 6f;
            GrowBlob(m, new Vector3(-20 + (k % 2) * 40, y0 + 40, zz), 95 + (k % 3) * 15, 970 + k, i => GrowCompost.Colour + (i % 3 == 0 ? -1 : i % 3), 0.45f, 0.95f, 6, 3);
        }
        // the idlers under the belt's return, the head pulley
        for (var k = 0; k < 4; k++) GrowCylinder(m, new Vector3(-180, GrowGalleryY - 120, a.Z + 300 + k * (b.Z - a.Z - 600) / 3f), new Vector3(180, GrowGalleryY - 120, a.Z + 300 + k * (b.Z - a.Z - 600) / 3f), 40, GrowSteelDark, 6);
        GrowCylinder(m, new Vector3(-200, y0 - 60, b.Z), new Vector3(200, y0 - 60, b.Z), 110, GrowSteelDark, 8, GrowGalv);
        GrowMotor(m, new Vector3(430, y0 - 60, b.Z), new Vector3(-1, 0, 0), 90, 210, GrowYellow);
        CropMark(m, "gallery");
        // the downspout into the brewer (its post down to the deck: GrowGalleryPost)
        var spout = new Vector3(GrowBrewerBX - GrowElevatorX, 256 + 1720, GrowBrewerZ - GrowElevatorZ);
        GrowBeam(m, b + new Vector3(0, -20, 120), spout + CropY * 60, CropX, 200, 170, 30, GrowMachine);
        GrowCylinder(m, spout + CropY * 80, spout - CropY * 60, 110, GrowMachineDark, 8);
        return GrowDone(m, header, name);
    }

    // =====================================================================================================================================
    // The brewers on their deck (origin: the deck's top at its middle): two cone-bottomed tanks on legs -- the cone, the shell, the domed lid
    // with its manway (open on the east one: the compost's mesh basket hanging in it under the downspout), a stirrer's gear motor, a sight
    // glass of brown tea, a thermometer -- their outlet valves into the tea line west to the filters; the regenerative blower and its filter,
    // the air header to each cone with its valve; a drum of molasses; the deck's railing along its south and east edges, the steps up.
    private static Body BuildGrowBrewers(byte[] header)
    {
        const string name = "the tea brewers";
        var m = GrowMesh(name);
        const float hx = 1280, hz = 1024, r = 400, legs = 430, coneTop = 760, shell = 1430;
        var tanks = new[] { new Vector3(GrowBrewerAX - GrowDeckX, 0, GrowBrewerZ - GrowDeckZ), new Vector3(GrowBrewerBX - GrowDeckX, 0, GrowBrewerZ - GrowDeckZ) };
        for (var t = 0; t < 2; t++)
        {
            var c = tanks[t];
            foreach (var a in new[] { 0.6f, 2.2f, 3.8f, 5.4f })
            {
                var lf = c + new Vector3(MathF.Cos(a) * (r - 40), 0, MathF.Sin(a) * (r - 40));
                CropTube(m, lf, lf + CropY * (coneTop + 40), 26, 26, GrowStainlessDark, 6);
                GrowLathe(m, lf, CropY, new[] { (50f, 0f), (50f, 20f), (26f, 40f) }, 6, GrowStainlessDark);
            }
            // cone, shell (a hoop at its foot and its top), the domed lid
            GrowLathe(m, c + CropY * legs, CropY, new[] { (0f, -40f), (70f, -40f), (70f, 0f), (r, coneTop - legs), (r + 18, coneTop - legs + 10), (r + 18, coneTop - legs + 50), (r, coneTop - legs + 60),
                (r, shell - legs - 60), (r + 18, shell - legs - 50), (r + 18, shell - legs), (r * 0.82f, shell - legs + r * 0.16f), (r * 0.45f, shell - legs + r * 0.24f), (0f, shell - legs + r * 0.26f) }, 12,
                k => k is 4 or 5 or 8 or 9 ? GrowStainlessDark : GrowStainless);
            var lid = c + CropY * (shell + r * 0.2f);
            // the manway: a collar; the east tank's open with the basket in it, the west one's lid shut
            GrowLathe(m, lid + new Vector3(-90, -20, 90), CropY, new[] { (130f, 0f), (130f, 70f), (110f, 80f) }, 10, GrowStainlessDark);
            if (t == 0) GrowLathe(m, lid + new Vector3(-90, 60, 90), CropY, new[] { (140f, 0f), (140f, 20f), (60f, 40f), (0f, 44f) }, 10, GrowStainless);
            else
            {
                // the mesh basket: its rim and its sides banded dark and light (the mesh), the compost in it
                GrowLathe(m, lid + new Vector3(-90, -40, 90), CropY, new[] { (100f, 0f), (100f, 30f), (104f, 60f), (100f, 90f), (104f, 120f), (118f, 130f), (118f, 150f) }, 8,
                    k => k % 2 == 0 ? GrowStraw : GrowSteelDark);
                GrowBlob(m, lid + new Vector3(-90, 100, 90), 85, 980, i => GrowCompost.Colour + (i % 2), 0.4f, 0.95f, 6, 3);
            }
            // the stirrer's gear motor on the lid
            GrowBox(m, lid + new Vector3(120, 60, -60), new Vector3(150, 120, 150), 20, GrowMachine);
            GrowMotor(m, lid + new Vector3(120, 400, -60), -CropY, 70, 260, GrowMachine);
            // the sight glass: brown tea in a glass strip down its south side, its two valves
            var sg = c + new Vector3(r * 0.5f, 0, r * 0.86f);
            GrowLit(m, 5 * 16 + 3, sg + CropY * ((coneTop + shell) / 2), new Vector3(0.5f, 0, 0.86f), new Vector3(-0.86f, 0, 0.5f), 40, shell - coneTop - 200);
            GrowLit(m, 5 * 16 + 6, sg + CropY * (shell - 200), new Vector3(0.5f, 0, 0.86f), new Vector3(-0.86f, 0, 0.5f), 40, 60);
            GrowGauge(m, c + new Vector3(-r * 0.3f, coneTop + 300, r * 0.95f) + CropZ * 30, CropZ, 45);
            GrowPanel(m, c + new Vector3(r * 0.95f, coneTop + 400, -0.2f * r) + CropX * 20, CropX, CropZ, 200, 120, 10, GrowWhite, new Finish(t == 0 ? 12 * 16 + 5 : 8 * 16 + 5, 1f));
            // the outlet valve under the cone, down into the tea line
            GrowValve(m, c + CropY * (legs - 110), CropY, CropZ, 32, GrowRed, false);
            GrowPipe(m, new[] { c + CropY * (legs - 180), c + new Vector3(0, GrowTeaPipeY, 0) }, 40, GrowGrey, 6);
            CropMark(m, $"brewer {t}");
        }
        // the tea line west along the deck's north half to its west edge (on into the filters)
        GrowPipe(m, new[] { tanks[1] + new Vector3(0, GrowTeaPipeY, 0), new Vector3(-hx - 10, GrowTeaPipeY, tanks[1].Z) }, 45, GrowGrey, 6, true);
        return GrowDone(m, header, name);
    }

    // The brewers' deck's kit (the same origin as the brewers): the blower, its air header to the cones, the molasses, the railing, the steps
    private static Body BuildGrowBrewDeck(byte[] header)
    {
        const string name = "the brewers' deck";
        var m = GrowMesh(name);
        const float hx = 1280, hz = 1024, r = 400;
        var tanks = new[] { new Vector3(GrowBrewerAX - GrowDeckX, 0, GrowBrewerZ - GrowDeckZ), new Vector3(GrowBrewerBX - GrowDeckX, 0, GrowBrewerZ - GrowDeckZ) };
        // the blower on its base in the south-west, its intake filter, the air header to both cones
        var bl = new Vector3(-800, 0, 640);
        GrowBoxOn(m, bl, new Vector3(520, 90, 420), 14, GrowMachineDark);
        GrowLathe(m, bl + new Vector3(-60, 90, 0), CropZ, new[] { (0f, -150f), (260f, -150f), (280f, -110f), (280f, 60f), (250f, 90f), (0f, 90f) }, 12, GrowMachine);
        GrowMotor(m, bl + new Vector3(-60, 290, 380), -CropZ, 120, 260, GrowMachine);
        GrowCylinder(m, bl + new Vector3(220, 300, 0), bl + new Vector3(220, 560, 0), 110, GrowBlack, 8);
        var air = new[] { bl + new Vector3(-60, 560, -100), bl + new Vector3(-60, 900, -100), new Vector3(tanks[0].X - 40, 900, bl.Z - 100), new Vector3(tanks[1].X + 200, 900, bl.Z - 100) };
        GrowPipe(m, air, 30, GrowGalv, 6);
        foreach (var c in tanks)
        {
            GrowPipe(m, new[] { new Vector3(c.X + 120, 900, bl.Z - 100), new Vector3(c.X + 120, 600, bl.Z - 100), new Vector3(c.X + 120, 560, c.Z + r * 0.35f) }, 22, GrowGalv, 6);
            GrowValve(m, new Vector3(c.X + 120, 760, bl.Z - 100), CropY, CropZ, 22, GrowBlue, false);
        }
        CropMark(m, "blower");
        // the molasses drum in the north-west corner
        var drum = new Vector3(-hx + 300, 0, -hz + 300);
        GrowTank(m, drum, 230, 620, new Finish(1 * 16 + 1, 1f), GrowBlack, 155, 10, 0.08f);
        GrowLit(m, GrowGlowYellow - 1, drum + new Vector3(160, 350, 160), new Vector3(1, 0, 1), new Vector3(1, 0, -1), 200, 130);
        // the railing along the south and east edges (a gap at the steps), the steps
        GrowRailing(m, new[] { new Vector3(-hx + 520, 0, hz - 40), new Vector3(0, 0, hz - 40), new Vector3(hx - 40, 0, hz - 40), new Vector3(hx - 40, 0, 0), new Vector3(hx - 40, 0, -hz + 40) }, 1000, GrowYellow, true, GrowYellow);
        for (var k = 0; k < 2; k++) GrowBoxOn(m, new Vector3(-hx + 260, -256 + k * 128, hz + 120 + (1 - k) * 160), new Vector3(420, 128, 160 + (1 - k) * 160), 10, GrowGalv);
        // (steps, not two blocks: a yellow nosing along each tread's edge, a steel string down each side -- nothing standing up past
        // the deck's box for him to walk into)
        for (var k = 0; k < 2; k++)
            GrowBeam(m, new Vector3(-hx + 50, -128 + k * 128 + 6, hz + 440 - k * 240 - 14), new Vector3(-hx + 470, -128 + k * 128 + 6, hz + 440 - k * 240 - 14), CropZ, 34, 26, 8, GrowYellow);
        foreach (var sx in new[] { -hx + 36, -hx + 484 })
            GrowBeam(m, new Vector3(sx, -30, hz + 30), new Vector3(sx, -236, hz + 430), CropX, 28, 130, 6, GrowMachineDark);
        return GrowDone(m, header, name);
    }

    // =====================================================================================================================================
    // The filters on the bund (origin its middle, cells x 14-15): the tea line in from the deck, two bag filter housings in series (stainless
    // pots on three legs, their lids clamped by three knobs, a gauge at each), a screen filter lying across with its flush valve, the transfer
    // pump on its plinth, the filtered line west into the dosing station.
    private static Body BuildGrowFilters(byte[] header)
    {
        const string name = "the filters";
        var m = GrowMesh(name);
        const float py = GrowTeaPipeY;
        var line = new List<Vector3> { new(GrowDeckX - 1280 - GrowFilterX + 10, py, GrowBrewerZ - GrowBundZ) };
        var pots = new[] { new Vector3(250, 0, -300), new Vector3(-200, 0, -300) };
        line.Add(new Vector3(pots[0].X + 280, py, line[0].Z));
        line.Add(new Vector3(pots[0].X + 280, 420, pots[0].Z));
        GrowPipe(m, line.ToArray(), 45, GrowGrey, 6);
        foreach (var (p, k) in pots.Select((p, k) => (p, k)))
        {
            foreach (var a in new[] { 0.5f, 2.6f, 4.7f }) { var lf = p + new Vector3(MathF.Cos(a) * 150, 0, MathF.Sin(a) * 150); CropTube(m, lf, lf + CropY * 300, 18, 18, GrowStainlessDark, 6); }
            GrowLathe(m, p + CropY * 260, CropY, new[] { (0f, 0f), (120f, 10f), (170f, 70f), (170f, 640f), (195f, 650f), (195f, 700f), (150f, 740f), (60f, 780f), (0f, 790f) }, 10, i => i is 4 or 5 ? GrowStainlessDark : GrowStainless);
            foreach (var a in new[] { 0.4f, 2.5f, 4.6f }) GrowLathe(m, p + new Vector3(MathF.Cos(a) * 205, 960, MathF.Sin(a) * 205), CropY, new[] { (0f, 0f), (28f, 0f), (28f, 60f), (40f, 70f), (0f, 90f) }, 6, GrowBlack);
            GrowGauge(m, p + new Vector3(0, 1080, 30), new Vector3(0.3f, 0.2f, 1), 50);
            GrowPipe(m, new[] { p + new Vector3(0, 980, 0), p + new Vector3(0, 1060, 0) }, 14, GrowBrass, 6);
            // in on the east side high, out on the west side low
            GrowPipe(m, new[] { p + new Vector3(280, 820, 0), p + new Vector3(170, 820, 0) }, 40, GrowGrey, 6, true);
            GrowPipe(m, new[] { p + new Vector3(-170, 420, 0), p + new Vector3(-230, 420, 0) }, 40, GrowGrey, 6, k == 1);
            CropMark(m, $"pot {k}");
        }
        GrowPipe(m, new[] { line[^1], pots[0] + new Vector3(280, 820, 0) }, 40, GrowGrey, 6);
        GrowPipe(m, new[] { pots[0] + new Vector3(-230, 420, 0), pots[1] + new Vector3(280, 420, 0), pots[1] + new Vector3(280, 820, 0) }, 40, GrowGrey, 6);
        // the screen filter across the south, the pump on its plinth before it
        var pump = new Vector3(150, 0, 420);
        GrowBoxOn(m, pump, new Vector3(560, 120, 300), 16, GrowConcrete);
        GrowMotor(m, pump + new Vector3(260, 280, 0), new Vector3(-1, 0, 0), 110, 300, GrowBlue);
        GrowLathe(m, pump + new Vector3(-130, 280, -90), CropZ, new[] { (0f, 0f), (150f, 0f), (170f, 30f), (170f, 150f), (60f, 180f), (0f, 180f) }, 10, GrowBlueDeep);
        GrowPipe(m, new[] { pots[1] + new Vector3(-230, 420, 0), pots[1] + new Vector3(-320, 420, 0), new Vector3(pots[1].X - 320, 280, pump.Z - 90), pump + new Vector3(-130, 280, -90) }, 40, GrowGrey, 6);
        var screen = new Vector3(-380, 0, 420);
        GrowCylinder(m, screen + new Vector3(-250, 560, 0), screen + new Vector3(250, 560, 0), 130, GrowBlue, 10, GrowBlueDeep);
        foreach (var s in new[] { -1f, 1f }) GrowBoxOn(m, screen + new Vector3(s * 160, 0, 0), new Vector3(60, 440, 200), 10, GrowGalv);
        GrowPipe(m, new[] { pump + new Vector3(-130, 460, -90), new Vector3(pump.X - 130, 560, screen.Z), screen + new Vector3(250, 560, 0) }, 40, GrowGrey, 6);
        GrowValve(m, screen + new Vector3(0, 400, 0), CropY, CropZ, 26, GrowRed, false);
        GrowGauge(m, screen + new Vector3(-150, 720, 60), new Vector3(0.2f, 0.4f, 1), 45);
        // out west into the dosing station's mixing line
        GrowPipe(m, new[] { screen + new Vector3(-250, 560, 0), new Vector3(-GrowFilterX + GrowDosingX + 480, 560, screen.Z) }, 40, GrowGrey, 6, true);
        return GrowDone(m, header, name);
    }

    // =====================================================================================================================================
    // The dosing station on the bund (origin its middle, cells x 12-13): the A and B stock tanks (white, a blue lid and label A, a red lid
    // and label B), the acid (pH down) in a yellow tank, all on a bund tray; the dosing board on its frame at the back -- three peristaltic
    // pumps (their clear heads, the rotors' rollers), the EC/pH controller (two lit readouts, its lamps and keys), a junction box, the conduit
    // up -- the suction tubes from the tanks to the pumps and their delivery into the injection manifold; the mixing line from the filters
    // through the injection tees and the static mixer, then west to the reservoir.
    private static Body BuildGrowDosing(byte[] header)
    {
        const string name = "the dosing station";
        var m = GrowMesh(name);
        // the bund tray
        GrowBoxOn(m, new Vector3(-60, 0, 140), new Vector3(940, 90, 860), 14, GrowBlack);
        // A, B, acid
        var tanks = new[] { (At: new Vector3(-240, 90, 160), R: 210f, H: 900f, Lid: GrowBlue, Label: 12 * 16 + 4), (At: new Vector3(220, 90, 160), R: 210f, H: 900f, Lid: GrowRed, Label: 4 * 16 + 4),
            (At: new Vector3(-420, 90, 470), R: 130f, H: 520f, Lid: GrowBlack, Label: 6 * 16 + 6) };
        foreach (var (at, r, h, lid, label) in tanks)
        {
            GrowLathe(m, at, CropY, new[] { (r * 0.96f, 0f), (r, 20f), (r, h - 40), (r * 0.9f, h), (r * 0.5f, h + 20), (r * 0.5f, h + 70), (r * 0.55f, h + 80), (0f, h + 90) }, 10,
                k => k >= 4 ? lid : (label == 6 * 16 + 6 ? GrowYellow : GrowWhite));
            var n = Vector3.Normalize(new Vector3(0.45f, 0, 1));
            GrowLit(m, label, at + CropY * (h * 0.55f) + n * (r + 1), n, new Vector3(1, 0, -0.45f), r * 1.0f, r * 0.9f);
        }
        // the letters on the labels: A (two legs, a bar), B (its stem, its two bowls)
        {
            var n = Vector3.Normalize(new Vector3(0.45f, 0, 1));
            var u = Vector3.Normalize(new Vector3(1, 0, -0.45f));
            var ca = tanks[0].At + CropY * (tanks[0].H * 0.55f) + n * 213;
            Vector3 PA(float a, float b) => ca + u * a + CropY * b + n * 2;
            CropGlow(m, GrowGlowWhite, n, PA(-70, -70), PA(-40, -70), PA(10, 75), PA(-15, 75));
            CropGlow(m, GrowGlowWhite, n, PA(40, -70), PA(70, -70), PA(15, 75), PA(-10, 75));
            CropGlow(m, GrowGlowWhite, n, PA(-40, -15), PA(40, -15), PA(35, 10), PA(-35, 10));
            var cb = tanks[1].At + CropY * (tanks[1].H * 0.55f) + n * 213;
            Vector3 PB(float a, float b) => cb + u * a + CropY * b + n * 2;
            CropGlow(m, GrowGlowWhite, n, PB(-55, -70), PB(-25, -70), PB(-25, 75), PB(-55, 75));
            foreach (var (b0, b1, w) in new[] { (45f, 75f, 40f), (-5f, 20f, 55f), (-70f, -40f, 55f) }) CropGlow(m, GrowGlowWhite, n, PB(-25, b0), PB(w, b0), PB(w, b1), PB(-25, b1));
            CropGlow(m, GrowGlowWhite, n, PB(35, 20), PB(55, 20), PB(55, 45), PB(35, 45));
            CropGlow(m, GrowGlowWhite, n, PB(50, -40), PB(70, -40), PB(70, -5), PB(50, -5));
        }
        CropMark(m, "tanks");
        // the board's frame and the board, facing south
        foreach (var x in new[] { -420f, 360f }) GrowPost(m, new Vector3(x, 0, -560), 1750, 70, GrowGalv);
        GrowBox(m, new Vector3(-30, 1250, -560), new Vector3(860, 820, 50), 12, GrowWhite);
        // three peristaltic pumps: a body, the clear round head (its rim, two roller bulges), a lamp
        for (var k = 0; k < 3; k++)
        {
            var p = new Vector3(-330 + k * 170, 1450, -520);
            GrowBox(m, p, new Vector3(140, 160, 80), 14, k == 0 ? GrowBlue : k == 1 ? GrowRed : GrowYellow);
            GrowLathe(m, p + new Vector3(0, 0, 40), CropZ, new[] { (0f, 0f), (58f, 0f), (62f, 10f), (58f, 26f), (0f, 30f) }, 8, GrowStainless);
            CropOrb(m, p + new Vector3(-22, 10, 74), 16, GrowGalv, 5, 2);
            CropOrb(m, p + new Vector3(22, -10, 74), 16, GrowGalv, 5, 2);
            GrowLit(m, GrowGlowGreen, p + new Vector3(50, 60, 41), CropZ, CropX, 22, 18);
            // its suction tube from its tank, its delivery down to the manifold
            var tank = tanks[k == 2 ? 2 : k].At;
            CropTube(m, new[] { p + new Vector3(-40, -60, 30), p + new Vector3(-60, -400, 150), tank + new Vector3(0, tanks[k == 2 ? 2 : k].H + 60, 0) }, 9, 9, GrowRubber, 4);
            CropTube(m, new[] { p + new Vector3(40, -60, 30), p + new Vector3(60, -500, 60), new Vector3(p.X + 60, 640, -380) }, 9, 9, new Finish(10 * 16 + 4, 0.8f), 4);
        }
        CropMark(m, "pumps");
        // the controller: its case, two readouts (EC green, pH amber) with their digits' bars, three lamps, the keys
        var ctl = new Vector3(240, 1300, -500);
        GrowBox(m, ctl, new Vector3(260, 400, 100), 20, GrowGrey);
        foreach (var (yy, colour) in new[] { (110f, GrowGlowGreen), (10f, GrowGlowAmber) })
        {
            GrowLit(m, GrowScreenDark, ctl + new Vector3(-20, yy, 51), CropZ, CropX, 180, 70);
            for (var d = 0; d < 3; d++) GrowLit(m, colour, ctl + new Vector3(-80 + d * 55, yy, 53), CropZ, CropX, 30, 44);
        }
        for (var k = 0; k < 3; k++) CropOrb(m, ctl + new Vector3(-80 + k * 60, -80, 60), 14, new Finish(k == 0 ? GrowGlowGreen : k == 1 ? GrowGlowAmber : GrowGlowRed, 0), 5, 2);
        for (var k = 0; k < 4; k++) GrowBox(m, ctl + new Vector3(-90 + k * 60, -150, 60), new Vector3(40, 30, 24), 6, GrowBlack);
        GrowBox(m, new Vector3(-300, 1000, -500), new Vector3(200, 160, 90), 16, GrowGrey);
        CropTube(m, new Vector3(-300, 1080, -490), new Vector3(-300, 2600, -490), 30, 30, GrowGrey, 6);
        CropMark(m, "controller");
        // the mixing line: in from the filters (east), the injection tees, the static mixer, west towards the reservoir
        const float ly = 560, lz = -380;
        GrowPipe(m, new[] { new Vector3(480, ly, 420), new Vector3(480, ly, lz), new Vector3(-600, ly, lz) }, 45, GrowGrey, 6);
        for (var k = 0; k < 3; k++) GrowLathe(m, new Vector3(-270 + k * 170, ly, lz), CropY, new[] { (0f, 0f), (55f, 0f), (55f, 30f), (22f, 40f), (22f, 90f), (0f, 90f) }, 6, GrowGalv);
        GrowCylinder(m, new Vector3(-470, ly, lz), new Vector3(-600, ly, lz), 60, GrowBlue, 8);
        GrowGauge(m, new Vector3(380, ly + 120, lz + 20), new Vector3(0.2f, 0.2f, 1), 45);
        GrowPipe(m, new[] { new Vector3(-600, ly, lz), new Vector3(-600 - (GrowDosingX - GrowTankX - GrowTankR - 1300), ly + 900, lz) }, 45, GrowGrey, 6, true);
        return GrowDone(m, header, name);
    }

    // =====================================================================================================================================
    // The nutrient reservoir on its pad (origin the pad's top at its middle): a ribbed blue tank with a low cone roof, its manway and vent, a
    // caged ladder up its south-east side, the level gauge (a clear tube, the solution's level glowing, the scale's ticks), the inlet from
    // the dosing station over its east side, the outlet at its foot south to the pumps, a float switch box, its sign.
    private static Body BuildGrowReservoir(byte[] header)
    {
        const string name = "the nutrient reservoir";
        var m = GrowMesh(name);
        const float r = GrowTankR, h = 1500;
        GrowTank(m, Vector3.Zero, r, h, GrowBlue, GrowBlueDeep, 300, 16, 0.22f);
        // the roof's manway, its vent mushroom
        var roof = CropY * (h + r * 0.1f);
        GrowLathe(m, roof + new Vector3(250, 0, 200), CropY, new[] { (220f, -30f), (220f, 90f), (240f, 100f), (240f, 130f), (0f, 140f) }, 10, k => k >= 2 ? GrowGalv : GrowBlueDeep);
        GrowLathe(m, roof + new Vector3(-300, 0, -150), CropY, new[] { (60f, 0f), (60f, 220f), (140f, 240f), (130f, 280f), (0f, 300f) }, 8, GrowGalv);
        CropMark(m, "tank");
        // the caged ladder at the south-east: two rails, rungs, three hoops over it
        var n = Vector3.Normalize(new Vector3(1, 0, 1));
        var u = Vector3.Normalize(new Vector3(1, 0, -1));
        var foot = n * (r + 130);
        foreach (var s in new[] { -1f, 1f }) CropTube(m, foot + u * s * 190, foot + u * s * 190 + CropY * (h + 400), 22, 22, GrowGalv, 6);
        for (var k = 1; k <= 8; k++) CropTube(m, foot - u * 190 + CropY * k * 190, foot + u * 190 + CropY * k * 190, 14, 14, GrowGalv, 4);
        for (var k = 0; k < 3; k++)
        {
            var yy = h - 600 + k * 450f;
            var hoop = Enumerable.Range(0, 7).Select(j => { var a = MathF.PI * j / 6; return foot + CropY * yy + u * MathF.Cos(a) * 230 + n * MathF.Sin(a) * 320; }).ToArray();
            CropTube(m, hoop, 14, 14, GrowGalv, 4);
        }
        foreach (var s in new[] { -1f, 1f }) CropTube(m, new[] { foot + u * s * 230 + CropY * (h - 600), foot + u * s * 230 + n * 320 + CropY * (h - 300), foot + u * s * 230 + n * 320 + CropY * (h + 300) }, 12, 12, GrowGalv, 4);
        CropMark(m, "ladder");
        // the level gauge on the south face: a clear tube on two brackets, the level lit, the scale
        var gn = Vector3.Normalize(new Vector3(-0.35f, 0, 1));
        var gu = Vector3.Normalize(new Vector3(1, 0, 0.35f));
        var g = gn * (r + 70);
        CropTube(m, g + CropY * 120, g + CropY * (h - 80), 26, 26, GrowWhite, 6);
        foreach (var yy in new[] { 120f, h - 80 }) GrowBeam(m, gn * (r - 10) + CropY * yy, g + CropY * yy, gu, 50, 40, 8, GrowGalv);
        GrowLit(m, GrowGlowCyan, g + gn * 27 + CropY * 560, gn, gu, 26, 860);
        for (var k = 0; k < 6; k++) GrowLit(m, GrowInk, gn * (r + 4) + gu * 60 + CropY * (250 + k * 200), gn, gu, 60, 14);
        // its sign, its float switch box
        GrowPanel(m, Vector3.Normalize(new Vector3(0.5f, 0, 1)) * (r + 4) + CropY * 1050 - gu * 330, Vector3.Normalize(new Vector3(0.5f, 0, 1)), new Vector3(1, 0, -0.5f), 440, 200, 12, GrowWhite, new Finish(8 * 16 + 4, 1f));
        GrowBox(m, new Vector3(r * 0.97f, h - 100, -r * 0.2f) + CropX * 60, new Vector3(110, 160, 160), 14, GrowGrey);
        CropMark(m, "gauge");
        // the inlet over the east side from the dosing station, its elbow down through the roof
        var inlet = new Vector3(r * 0.55f, h + r * 0.1f, r * 0.3f);
        GrowPipe(m, new[] { new Vector3(r + 300, h - 700 + 900 - 900 + 1460 - 760, -260), new Vector3(r + 300, h + 200, -260), inlet + new Vector3(0, 200, -540), inlet + CropY * 200, inlet - CropY * 20 }, 45, GrowGrey, 6);
        // the outlet at its foot, out south past the pad's edge with its valve (on into the pumps)
        var outlet = new Vector3(-200, 200, r);
        GrowPipe(m, new[] { outlet - CropZ * 30, outlet + CropZ * 260, new Vector3(-200, 200, 1260) }, 60, GrowBlue, 8, true);
        GrowValve(m, outlet + CropZ * 140, CropZ, CropY, 40, GrowRed);
        return GrowDone(m, header, name);
    }

    // =====================================================================================================================================
    // The supply pumps south of the reservoir (origin the skid's middle on the floor): the skid, the suction header from the reservoir's
    // outlet, two pumps (duty and standby: motor, coupling guard, volute) with a valve and a gauge on each delivery, the pressure vessel, the
    // UV steriliser on its brackets (its lamp's window glowing violet, its control box), the delivery manifold and the main's riser up to the
    // bridge, a gauge and a valve on it; its control panel.
    private static Body BuildGrowSupply(byte[] header)
    {
        const string name = "the supply pumps";
        var m = GrowMesh(name);
        // the skid
        GrowBoxOn(m, new Vector3(-100, 0, 0), new Vector3(2200, 110, 760), 14, GrowMachineDark, GrowGalv);
        // the suction header along the skid's north side from the reservoir's outlet
        var suction = new Vector3(-200, 200, GrowTankZ + GrowTankR + 260 + 256 - GrowSkidZ);
        GrowPipe(m, new[] { new Vector3(-200, 200 + 256, suction.Z - 80), new Vector3(-200, 220, -250), new Vector3(-900, 220, -250), new Vector3(500, 220, -250) }, 60, GrowBlue, 8);
        // the pumps
        foreach (var px in new[] { -700f, 100f })
        {
            GrowBoxOn(m, new Vector3(px, 110, 60), new Vector3(620, 80, 340), 12, GrowGalv);
            GrowMotor(m, new Vector3(px + 330, 360, 60), new Vector3(-1, 0, 0), 140, 340, GrowBlue);
            GrowBox(m, new Vector3(px - 90, 360, 60), new Vector3(120, 180, 200), 0, GrowYellow);
            GrowLathe(m, new Vector3(px - 230, 360, -30), CropZ, new[] { (0f, -10f), (170f, -10f), (190f, 20f), (190f, 120f), (60f, 170f), (0f, 170f) }, 9, GrowBlueDeep);
            GrowPipe(m, new[] { new Vector3(px - 230, 220, -250), new Vector3(px - 230, 360, -200) }, 50, GrowBlue, 6);
            GrowPipe(m, new[] { new Vector3(px - 230, 540, 60), new Vector3(px - 230, 780, 60), new Vector3(px - 230, 780, 280) }, 50, GrowBlue, 6);
            GrowValve(m, new Vector3(px - 230, 700, 60), CropY, CropZ, 34, GrowRed);
            GrowGauge(m, new Vector3(px - 150, 820, 60), new Vector3(0.3f, 0.3f, 1), 42);
        }
        CropMark(m, "pumps");
        // the delivery manifold along the south side east to the riser; the riser up to the main
        var riserX = GrowRiserX - GrowSkidX;
        var mainZ = GrowMainZ - GrowSkidZ;
        GrowPipe(m, new[] { new Vector3(-930, 780, 280), new Vector3(riserX, 780, 280), new Vector3(riserX, 780, mainZ), new Vector3(riserX, GrowMainY - 100, mainZ) }, 60, GrowBlue, 8, true);
        GrowFlange(m, new Vector3(riserX, 1500, mainZ), CropY, 60, GrowBlueDeep, 8);
        GrowValve(m, new Vector3(riserX, 1150, mainZ), CropY, CropZ, 40, GrowRed);
        GrowGauge(m, new Vector3(riserX + 30, 1380, mainZ + 80), new Vector3(0.4f, 0.3f, 1), 55);
        // the pressure vessel at the east end
        var pv = new Vector3(820, 110, 60);
        foreach (var a in new[] { 0.8f, 3.0f, 5.0f }) CropTube(m, pv + new Vector3(MathF.Cos(a) * 180, 0, MathF.Sin(a) * 180), pv + new Vector3(MathF.Cos(a) * 180, 250, MathF.Sin(a) * 180), 18, 18, GrowGalv, 6);
        GrowLathe(m, pv + CropY * 200, CropY, new[] { (0f, 0f), (160f, 30f), (240f, 120f), (250f, 220f), (250f, 760f), (240f, 860f), (160f, 950f), (0f, 980f) }, 12, GrowBlue);
        GrowPipe(m, new[] { pv + new Vector3(-200, 170, 220), new Vector3(pv.X - 200, 780, 280) }, 36, GrowBlue, 6);
        CropMark(m, "vessel");
        // the UV steriliser on brackets over the suction header, its window, its control box
        var uv = new Vector3(-500, 1000, -180);
        foreach (var s in new[] { -1f, 1f }) GrowBoxOn(m, uv + new Vector3(s * 320, -1000 + 110, 0), new Vector3(70, 780, 160), 10, GrowGalv);
        GrowCylinder(m, uv - CropX * 480, uv + CropX * 480, 120, GrowStainless, 10, GrowStainlessDark);
        GrowLit(m, GrowGlowViolet, uv + new Vector3(0, 40, 121), Vector3.Normalize(new Vector3(0, 0.35f, 1)), CropX, 500, 40);
        GrowPipe(m, new[] { uv + new Vector3(-420, -110, 0), new Vector3(uv.X - 420, 220, -250) }, 34, GrowBlue, 6);
        GrowBox(m, uv + new Vector3(300, 260, 0), new Vector3(240, 220, 120), 18, GrowWhite);
        GrowLit(m, GrowGlowViolet, uv + new Vector3(250, 290, 61), CropZ, CropX, 40, 30);
        GrowLit(m, GrowGlowGreen, uv + new Vector3(330, 290, 61), CropZ, CropX, 40, 30);
        // the control panel on its stand at the west end
        var cp = new Vector3(-1100, 0, 200);
        GrowPost(m, cp, 1200, 70, GrowGalv);
        GrowBox(m, cp + new Vector3(0, 1100, 70), new Vector3(360, 420, 130), 22, GrowGrey);
        GrowLit(m, GrowScreenDark, cp + new Vector3(0, 1180, 136), CropZ, CropX, 220, 90);
        GrowLit(m, GrowGlowGreen, cp + new Vector3(-60, 1180, 138), CropZ, CropX, 70, 40);
        GrowLit(m, GrowGlowGreen - 2, cp + new Vector3(40, 1180, 138), CropZ, CropX, 70, 40);
        for (var k = 0; k < 2; k++) GrowLathe(m, cp + new Vector3(-80 + k * 160, 1000, 135), CropZ, new[] { (0f, 0f), (36f, 0f), (36f, 18f), (0f, 30f) }, 8, k == 0 ? new Finish(8 * 16 + 4, 1f) : GrowRed);
        return GrowDone(m, header, name);
    }
}

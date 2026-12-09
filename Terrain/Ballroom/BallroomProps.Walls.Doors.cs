using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Ballroom;

// The walls' two great pieces (BallroomProps.Walls.cs places them):
//   - the doorcase round the doors' gap in the north wall (its origin the gap's middle on the wall's face): a moulded architrave round the
//     opening, two rose marble columns on walnut pedestals with gilded Corinthian capitals, the entablature across them, a broken segmental
//     pediment with a gilt cartouche in its break; the doors' leaves swung back into the gap against its jambs, and the passage
//     beyond as far as it's seen through the gap -- its crimson floor, its dim walnut wall and the lamp glowing on it;
//   - the bandstand's curtain on the west wall behind the orchestra (its origin the bandstand's middle): crimson velvet in deep rounded
//     folds from a long gilt pelmet down to the bandstand, a valance of six swags along its top, a tail at each end, and on the curtain
//     over the conductor's line the ballroom's emblem: a gilt lyre in a laurel wreath.
internal static partial class BallroomProps
{
    // (the doors' gap: half its width, its height -- BallroomRoom.DoorLintel layers)
    private const float DoorHalf = 512, DoorHigh = BallroomRoom.DoorLintel * 256;
    // (the columns' middles out from the opening's middle, their radius; the entablature's foot)
    private const float DoorColX = 930, DoorColR = 140, DoorEntablature = 2620;
    private static readonly Finish RoseMarble = new(5 * 16 + 4, 1f), PassageFloor = new(4 * 16 + 1, 0.55f), PassageWall = new(1 * 16 + 2, 0.6f),
        PassagePanel = new(1 * 16 + 3, 0.55f);

    // the doorcase's frame: the architrave round the opening, its plinths, the two columns on their pedestals, the doors' leaves
    private static void DoorcaseColumns(CarMesh m)
    {
        // the architrave round the opening: up its right, across, down its left (out: away from the opening)
        Sweep(m, new[] { new Vector3(DoorHalf, 0, 0), new Vector3(DoorHalf, DoorHigh, 0), new Vector3(-DoorHalf, DoorHigh, 0), new Vector3(-DoorHalf, 0, 0) }, Z,
            new (float O, float H)[] { (210, 0), (210, 44), (210, 44), (186, 64), (160, 66), (140, 94), (100, 110), (62, 116), (30, 104), (14, 112), (0, 112), (0, 112), (0, 0) },
            k => k is 5 or 6 ? GiltPale : k is 7 or 8 ? Gilt : k < 4 ? Ivory : GiltDeep);
        // a plinth block at each foot of it
        foreach (var s in new[] { -1f, 1f }) HotelKit.BevelBox(m, new Vector3(s * (DoorHalf + 105), 150, 64), new Vector3(230, 300, 128), 14, Walnut);

        // the columns: walnut pedestals, a raised panel on each; the base, the rose marble shaft swelling a little, the gilded capital
        const float ColX = DoorColX, ColZ = 210, ColR = DoorColR, Pedestal = 700, ShaftFoot = 840, CapFoot = 2330, Entablature = DoorEntablature;
        foreach (var s in new[] { -1f, 1f })
        {
            var c = new Vector3(s * ColX, 0, ColZ);
            HotelKit.BevelBox(m, c + Y * (Pedestal / 2), new Vector3(2 * ColR + 160, Pedestal, 2 * ColR + 160), 18, Walnut);
            Citadel.CitadelProps.ClubFrame(m, c + new Vector3(0, Pedestal / 2 + 10, ColR + 81), ColR - 10, Pedestal / 2 - 130, new (float, float)[] { (0, 16), (20, 0) }, Cherry, Cherry);
            HotelKit.Turned(m, c + Y * Pedestal, new[] { (0f, 0f), (ColR + 60, 0f), (ColR + 60, 30f), (ColR + 30, 66f), (ColR + 20, 100f), (ColR, ShaftFoot - Pedestal) }, 8, GiltDeep);
            HotelKit.Turned(m, c + Y * ShaftFoot, new[] { (ColR, 0f), (ColR, 500f), (ColR * 0.9f, CapFoot - ShaftFoot - 30), (ColR * 0.96f, CapFoot - ShaftFoot) }, 8, RoseMarble);
            // the capital: an astragal, the bell flaring, two rows of leaves round its front, the volutes, the abacus
            HotelKit.Turned(m, c + Y * CapFoot, new[] { (ColR * 0.96f, 0f), (ColR + 12, 16f), (ColR * 0.96f, 32f), (ColR * 0.98f, 60f), (ColR * 1.25f, 230f), (ColR * 1.4f, 250f), (0f, 250f) }, 8, Gilt);
            foreach (var (a, up, h) in new[] { (-900, 40f, 160f), (0, 40f, 160f), (900, 40f, 160f), (450, 110f, 150f) })
                Placed(m, c + Y * (CapFoot + up), a, () => Acanthus(m, new Vector3(0, 0, ColR * 0.98f), 110, h, a == 0 ? GiltPale : Gilt));
            foreach (var v in new[] { -1f, 1f }) HotelKit.Orb(m, c + new Vector3(v * ColR * 1.15f, CapFoot + 214, ColR * 0.8f), 44, Gilt, 6, 3);
            HotelKit.BevelBox(m, c + Y * (CapFoot + 270), new Vector3(2 * ColR + 150, Entablature - CapFoot - 250, 2 * ColR + 150), 10, GiltDeep);
        }
        // the doors' leaves, swung back into the gap against its jambs; only the west one's face is seen from the room (the east one hides
        // behind its jamb), and only up to the lintel's line through the gap: the camera looks down 0.8 for each 1 in, so whatever's
        // deeper in the gap shows less high (a backdrop isn't masked by the bricks, so the leaf's drawn just as far as it's seen)
        WestLeaf(m);
    }

    // the doorcase's top: the entablature over the columns, its garland, the broken pediment and its cartouche; the passage seen through
    // the gap
    private static void DoorcaseUpper(CarMesh m)
    {
        const float ColX = DoorColX, ColR = DoorColR, Entablature = DoorEntablature;
        // the entablature across the columns: a fascia'd architrave, a frieze, the cornice overhanging it (O up the wall, H out)
        var ent = new (float O, float H)[]
        {
            (430, 0), (430, 560), (430, 560), (410, 580), (386, 566), (386, 566), (386, 470), (360, 456), (330, 440), (330, 440), (110, 440), (110, 440),
            (100, 456), (80, 456), (66, 440), (66, 440), (0, 440), (0, 440), (0, 0),
        };
        Rail(m, -ColX - ColR - 140, ColX + ColR + 140, Entablature, 0, ent, k => k < 3 ? Ivory : k < 9 ? Gilt : k < 11 ? Ivory : k < 16 ? Gilt : IvoryShade);
        // (a gilt garland swagged along the frieze, a rosette at each end of it)
        var frieze = Entablature + 200;
        foreach (var s in new[] { -1f, 1f })
        {
            Tube(m, Curve(new[] { new Vector3(s * 820, frieze + 30, 446), new Vector3(s * 560, frieze - 80, 452), new Vector3(s * 300, frieze + 20, 446), new Vector3(s * 130, frieze - 40, 452) }, 2), i => 24 - i * 1.2f, 4, Gilt);
            Rosette(m, new Vector3(s * ColX, frieze, 442), Z, 56, GiltPale);
        }

        // the pediment: two arcs of cornice rising from its ends to the break in its middle, the cartouche there
        var foot = Entablature + 430;
        const float Half = 1200, Rise = 520;
        foreach (var s in new[] { -1f, 1f })
        {
            // (out is up: each half walked from its end inwards on the right, outwards on the left -- the way -x either side)
            var arc = Enumerable.Range(0, 5).Select(k =>
            {
                var t = s > 0 ? k / 4f : 1 - k / 4f;
                var xx = s * (Half - (Half - 340) * t);
                return new Vector3(xx, foot + 40 + Rise * MathF.Sin(t * MathF.PI * 0.45f), 0);
            }).ToArray();
            var pc = new (float O, float H)[] { (150, 0), (150, 420), (150, 420), (128, 440), (104, 426), (104, 426), (80, 380), (40, 364), (0, 364), (0, 364), (0, 0) };
            Sweep(m, arc, Z, pc, k => k < 2 ? Ivory : k < 5 ? Gilt : k < 8 ? GiltDeep : IvoryShade);
            var inner = s > 0 ? arc[^1] : arc[0];
            SweepEnd(m, inner, Y, Z, new Vector3(-s, 0, 0), pc, Gilt);
            // (the tympanum under the arc: ivory, fanned down to the cornice's top)
            m.Light = Ivory.Light;
            var hub = m.P(0, new Vector3(s * (Half + 340) / 2, foot + 20, 300));
            var rim = arc.Select(p => m.P(0, new Vector3(p.X, p.Y, 300))).ToArray();
            for (var k = 0; k + 1 < rim.Length; k++) m.In(new[] { hub, rim[k], rim[k + 1] }, IvoryShade.Colour, m.At(hub) + Z * 1000);
        }
        // the cartouche in the break: a gilt oval shield on a plinth, scrolls either side, a plume of leaves over it
        var car = new Vector3(0, foot + 380, 250);
        HotelKit.BevelBox(m, new Vector3(0, foot + 60, 250), new Vector3(420, 120, 300), 16, GiltDeep);
        HotelKit.Lathe(m, car, Z, X * 0.78f, Y * 1.05f, new[] { (210f, 0f), (210f, 40f), (176f, 80f), (100f, 110f), (0f, 118f) }, 10, k => k == 1 ? GiltPale : Gilt);
        HotelKit.Lathe(m, car + Z * 108, Z, X * 0.55f, Y * 0.75f, new[] { (150f, 0f), (110f, 20f), (0f, 28f) }, 8, _ => Velvet);
        foreach (var s in new[] { -1f, 1f })
            Tube(m, Curve(new[] { car + new Vector3(s * 150, -200, 40), car + new Vector3(s * 300, -120, 60), car + new Vector3(s * 290, 60, 60), car + new Vector3(s * 200, 40, 70) }, 2), i => 34 - i * 3f, 4, Gilt);
        foreach (var (dx, tilt) in new[] { (-60f, -1f), (0f, 0f), (60f, 1f) })
            Tube(m, Curve(new[] { car + new Vector3(dx * 0.5f, 200, 40), car + new Vector3(dx + tilt * 40, 330, 50), car + new Vector3(dx + tilt * 120, 420, 40) }, 2), i => 30 - i * 5f, 4, GiltPale);

        // the passage beyond the gap (the wall's 512 deep, the void past it), drawn only as far as it's seen through the gap: a ray from
        // the camera comes in going 1 west and 0.8 down for each 1 north, so past the wall's back it meets the passage's floor in a
        // triangle west of the gap's middle and the passage's west wall from 512 to 1024 north of the wall's back, under a line falling
        // from the lintel's sight (2304 - 0.8 deep); its floor crimson in the dark, its wall dim walnut, a lamp on it glowing warm
        const float Back = -512, Far = -1024;
        float Sight(float z) => DoorHigh + 0.8f * z;
        HotelKit.Face(m, PassageFloor, Y, new(-DoorHalf, 2, Back), new(0, 2, Back), new(-DoorHalf, 2, Far));
        HotelKit.Face(m, PassageWall, X, new(-DoorHalf, 0, Back), new(-DoorHalf, Sight(Back), Back), new(-DoorHalf, Sight(Far), Far), new(-DoorHalf, 0, Far));
        // (a dark skirting along its foot)
        HotelKit.Face(m, PassagePanel, X, new(-DoorHalf + 4, 0, Back), new(-DoorHalf + 4, 180, Back), new(-DoorHalf + 4, 180, Far + 2), new(-DoorHalf + 4, 0, Far + 2));
        // (the lamp's glow on the wall round it: rings of warmer brown, brightest at the lamp)
        var lamp = new Vector3(-DoorHalf, 1080, -680);
        foreach (var (r, colour, off) in new[] { (160f, 1 * 16 + 4, 3f), (110f, 1 * 16 + 6, 5f), (60f, 1 * 16 + 8, 7f) })
        {
            var ring = Enumerable.Range(0, 8).Select(k => lamp + new Vector3(off, MathF.Sin(k * MathF.Tau / 8) * r * 1.2f, MathF.Cos(k * MathF.Tau / 8) * r)).ToArray();
            for (var k = 0; k < 8; k += 2) HotelKit.Unlit(m, colour, X, lamp + X * off, ring[k], ring[k + 1], ring[(k + 2) % 8]);
        }
        // (the lamp: a bracket out of the wall, a brass cup, a glass chimney round its flame, drawn as it shines)
        Tube(m, new[] { lamp + new Vector3(8, -70, 0), lamp + new Vector3(110, -50, 0), lamp + new Vector3(170, 30, 0) }, 14, 4, Gilt);
        HotelKit.Turned(m, lamp + new Vector3(178, 30, 0), new[] { (0f, 0f), (46f, 0f), (64f, 36f), (38f, 64f), (0f, 64f) }, 6, Gilt);
        HotelKit.Lathe(m, lamp + new Vector3(178, 64, 0), Y, X, Z, new[] { (50f, 0f), (76f, 74f), (60f, 180f), (36f, 236f), (0f, 238f) }, 6,
            k => new Finish(k == 1 ? FlameYellow : FlameAmber, 0f));
    }

    // the west leaf against the west jamb, hinged by the room (its face east, towards the gap): a walnut slab whose top follows the
    // lintel's sight line in the gap, its edge to the room bevelled, three raised panels with cherry fields, a gilt knob
    private static void WestLeaf(CarMesh m)
    {
        const float Face = -DoorHalf + 64, Back = -DoorHalf + 6, Near = -20, Deep = -490;
        float Top(float z) => DoorHigh - 16 + 0.8f * z;
        HotelKit.Face(m, Walnut, X, new(Face, 0, Near - 14), new(Face, Top(Near - 14), Near - 14), new(Face, Top(Deep), Deep), new(Face, 0, Deep));
        // (its edge to the room: a bevel from the face round to the edge, the edge itself)
        HotelKit.Face(m, WalnutDeep, Vector3.Normalize(X + Z), new(Face, 0, Near - 14), new(Face - 14, 0, Near), new(Face - 14, Top(Near), Near), new(Face, Top(Near - 14), Near - 14));
        HotelKit.Face(m, Walnut, Z, new(Face - 14, 0, Near), new(Back, 0, Near), new(Back, Top(Near), Near), new(Face - 14, Top(Near), Near));
        // (a gilt bead down the edge's corner)
        HotelKit.Face(m, Gilt, Vector3.Normalize(X + Z), new(Face - 2, 0, Near - 10), new(Face - 10, 0, Near - 2), new(Face - 10, Top(Near) - 2, Near - 2), new(Face - 2, Top(Near - 10) - 2, Near - 10));
        foreach (var (py, ph) in new[] { (320f, 260f), (1030f, 420f), (1700f, 260f) })
            Placed(m, new Vector3(Face, 0, (Near + Deep) / 2), 1024, () =>
                Citadel.CitadelProps.ClubFrame(m, new Vector3(0, py, 0), 150, ph / 2, new (float, float)[] { (0, 18), (24, 0) }, Cherry, Cherry));
        Bead(m, new Vector3(Face + 30, 1150, Deep + 70), 30, Gilt, sparkle: true);
    }

    // ---- the bandstand's curtain on the west wall, from `a` to `b` along it (its own x), the bandstand's top BandRise layers up
    private static void BandCurtainBody(CarMesh m, float a, float b)
    {
        float lo = BallroomRoom.BandRise * 256, mid = (a + b) / 2;
        Rail(m, a - 40, b + 40, PelmetY, 0, Pelmet, Gilt);
        HotelKit.Drape(m, new Vector3(a, PelmetY - 20, 70), new Vector3(b, PelmetY - 20, 70), PelmetY - 20 - lo, 22, 120, Z, Velvet, new[] { 1f, 1f }, 0, 4);
        Swags(m, new Vector3(a + 20, PelmetY + 10, 150), new Vector3(b - 20, PelmetY + 10, 150), 560, 6, 130, Z, VelvetDeep, Gilt);
        foreach (var s in new[] { -1f, 1f })
        {
            var end = s < 0 ? a : b;
            Tail(m, new Vector3(end - s * 10, PelmetY + 20, 160), new Vector3(end - s * 420, PelmetY + 20, 160), 1500, 2, 80, Z, Velvet);
            Tassel(m, new Vector3(end - s * 10, PelmetY - 1480, 190), 260, 52, Gilt, 5);
        }

        // the lyre in its wreath, over the conductor's line: the wreath a gilt ring, the lyre's two horns curving up and out, the yoke
        // across their tips, its sound box at their foot, its strings drawn as they glint
        var c = new Vector3(mid, 2120, 250);
        HotelKit.Lathe(m, c, Z, X, Y, new[] { (560f, 0f), (600f, 40f), (560f, 80f), (520f, 40f), (560f, 0f) }, 12, k => k == 1 ? GiltPale : Gilt);
        // (laurel leaves round the ring: pairs of small leaves at a slant, every 36 degrees, each leaf a little raised triangle)
        for (var k = 0; k < 10; k++)
        {
            var t = (k + 0.5f) * MathF.Tau / 10;
            var at = c + new Vector3(MathF.Cos(t) * 580, MathF.Sin(t) * 580, 70);
            var along = new Vector3(-MathF.Sin(t), MathF.Cos(t), 0);
            var outward = new Vector3(MathF.Cos(t), MathF.Sin(t), 0);
            foreach (var side in new[] { -1f, 1f })
                HotelKit.Face(m, side > 0 ? GiltPale : Gilt, Vector3.Normalize(Z + outward * side * 0.5f), at, at + along * 110 + outward * side * 90 + Z * 24, at + along * 40 + outward * side * 30 + Z * 44);
        }
        foreach (var s in new[] { -1f, 1f })
            Tube(m, Curve(new[] { c + new Vector3(s * 60, -330, 30), c + new Vector3(s * 260, -220, 50), c + new Vector3(s * 220, 80, 60), c + new Vector3(s * 280, 280, 50), c + new Vector3(s * 380, 330, 40) }, 2),
                i => 40 - i * 3f, 5, Gilt);
        HotelKit.Rod(m, c + new Vector3(-300, 250, 60), c + new Vector3(300, 250, 60), 28, GiltPale);
        HotelKit.Lathe(m, c + new Vector3(0, -340, 30), Z, X * 1.3f, Y * 0.6f, new[] { (130f, 0f), (130f, 40f), (90f, 80f), (0f, 90f) }, 8, _ => Gilt);
        for (var k = -2; k <= 2; k++)
            HotelKit.Unlit(m, k % 2 == 0 ? Glint : 6 * 16 + 9, Z, c + new Vector3(k * 46 - 5, -290, 64), c + new Vector3(k * 46 + 5, -290, 64), c + new Vector3(k * 46 + 5, 236, 64), c + new Vector3(k * 46 - 5, 236, 64));
    }
}

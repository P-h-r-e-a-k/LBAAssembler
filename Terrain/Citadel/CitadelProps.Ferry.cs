using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Citadel;

// The car ferry between Citadel Island and the White Leaf Desert (the user, 2026-11-18: "We need to redesign the ferry between Citadel
// and Desert Island into one that Twinsen can drive onto and off again"): in the game's hovercraft's place -- its actor still the one its
// tracks move (RACEMOD.CPP car_ferry=: the hovercraft hidden, this body kept where it is) -- a red hull, an open deck at the quays'
// height, a ramp out along each long side (the quays meet it side on), rails at the ends and a wheelhouse over the bow. The body's own z
// along the ferry, x across it; its origin at the waterline, as the hovercraft's.
internal static partial class CitadelProps
{
    public const int CarFerry = 195, CarFerryTall = 196;
    // (the deck's top over the waterline -- Citadel's pier's own height, 746: 6 under it the pier's side was a wall to the car coming off, 4 over it a step the car on could not take -- its half width and half length; the wheelhouse's end; the ramps'
    // reach past the hull, down to the quays' edge)
    // (the Desert's quay stands 1,360 up, its ferry docked at the waterline (0): the same ferry with a deeper hull, CarFerryTall, its deck that much higher)
    public const int FerryDeckTall = 1360;
    // (... and docked a wider gap from its quay: the ramp on its quay's side, +x, that much longer -- the car fell in at the 700 one's end)
    public const int FerryRampTall = 2100;
    // (a little bigger since 2026-11-21 -- 1,300 and 2,400 across and along before, the wheelhouse from 1,300 -- and its ramps longer, 2,600
    // along it from 1,800, the quay's gangway laid twice as wide: the user, 2026-11-20, "perhaps making the boat a little bigger also")
    public const int FerryDeck = 746, FerryHalfWide = 1450, FerryHalfLong = 2700, FerryHouseFrom = 1450, FerryRamp = 700;
    private const int FerryRampLong = 2600, FerryRampAt = -500;
    // (Citadel's ferry's ramps under the pier's planks, as wide as they are: the planks -- CITADEL.OBL's decor 55, CITABAU.OBL's 85, the game's
    // set and ours beside it to the west, RaceTrackIsland's CopyDecors -- lie x 6,685-8,730 to z 20,987, the ferry berthed with its middle at
    // x 9,040, z 23,168, turned a quarter (its own z along world x): its ramp was 1,300 either side of x 8,540, 555 short of the planks'
    // west end and 1,110 past their east one -- the user, 2026-12-01, "the ferry grey access flap doesn't line up with the brown dock fully"
    // (Citabau's quay; Citadel's the same). Its pier side's ramp reaching the planks' end, 31 further.)
    private const int CitadelRampAt = 7707 - 9040, CitadelRampLong = 8730 - 6685, CitadelRampReach = 23168 - FerryHalfWide - 20987;
    // (the rails and the wheelhouse light greys, 54 and 55 -- the greys' row, 48-63, of Citadel's palette (RESS.HQR 27), with room for the
    // light's steps: 14 and 15, the palette's first row, aren't a ramp -- lit, Software drew the wheelhouse pink and OpenGL purple; at 48
    // both drew it black, 2026-11-19)
    private const int FerryHull = 4 * 16 + 9, FerryHullDark = 4 * 16 + 12, FerryDeckColour = 52, FerryRail = 54, FerryHouse = 55, FerryGlass = 158, FerryRampColour = 50;

    // (no box: the car drives onto its deck -- the deck is the car's floor, RACEMOD.CPP car_ferry= -- not into an actor's box)
    public static short[]? FerryBox(int generic) => generic is CarFerry or CarFerryTall ? new short[] { -1, 0, -1, 1, 1, 1 } : null;

    public static Body BuildCarFerry(byte[] header) => FerryBody(header, "the car ferry", FerryDeck, CitadelRampReach, CitadelRampAt, CitadelRampLong);
    public static Body BuildCarFerryTall(byte[] header) => FerryBody(header, "the car ferry, at the Desert's quay", FerryDeckTall, FerryRampTall);
    private static Body FerryBody(byte[] header, string name, int FerryDeck, int rampPlus, int rampAt = FerryRampAt, int rampLong = FerryRampLong)
    {
        // (its bones: the hull, and each long side's ramp in two halves hinged along the side -- the inner half from the deck's edge, the outer
        // from the inner's end: FerryRampBones)
        var m = new CarMesh(name, new[] { -1, 0, 1, 0, 3 });
        m.Light = 0.8f;
        // the hull: from under the water (-260) up to the deck plate's underside (FerryDeck - 30, the plate below), its sides closed all
        // the way up -- it stopped 245 short of the plate, a slot under the deck's edge that showed its dark top as a face missing from
        // low angles (the user, 2026-11-28: "One of the ferry faces in OpenGL isn't drawn from certain angles")
        float hullLow = -260, hullTop = FerryDeck - 30;
        m.Box(0, new Vector3(0, (hullLow + hullTop) / 2f, 0), new Vector3(2 * FerryHalfWide, hullTop - hullLow, 2 * FerryHalfLong), FerryHull);
        m.Box(0, new Vector3(0, -60, 0), new Vector3(2 * FerryHalfWide - 120, 120, 2 * FerryHalfLong - 120), FerryHullDark);
        // the deck plate, its edges a band of the hull's darker red
        m.Box(0, new Vector3(0, FerryDeck - 15, 0), new Vector3(2 * FerryHalfWide - 40, 30, 2 * FerryHalfLong - 40), FerryDeckColour);
        // the ramps: a plate out from each long side at the deck's height, the quays' edge under its far end -- in two halves, each on its
        // own bone hinged along the side (the user, 2026-12-01: "make them hinged sides that RAISE before the ferry departs ... and LOWER only
        // the side near the dock at each quay"): the engine turns them (RACEMOD.CPP car_ferry='s ramp side), the inner half up on the deck's
        // edge, the outer folded back down outside it -- a bulwark half the ramp's reach high. As built, both lie flat
        foreach (var side in new[] { 1, -1 })
        {
            var ramp = side > 0 ? rampPlus : FerryRamp;
            int inner = side > 0 ? 1 : 3, outer = inner + 1;
            float y = FerryDeck - 20, half = ramp / 2f;
            m.Pivot(inner, m.P(0, new Vector3(side * FerryHalfWide, y, rampAt)));
            m.Box(inner, new Vector3(side * (FerryHalfWide + half / 2f), y, rampAt), new Vector3(half, 30, rampLong), FerryRampColour);
            m.Pivot(outer, m.P(inner, new Vector3(side * (FerryHalfWide + half), y, rampAt)));
            m.Box(outer, new Vector3(side * (FerryHalfWide + half * 1.5f), y, rampAt), new Vector3(half, 30, rampLong), FerryRampColour);
        }
        // the stern's rail (the car driven on across the deck, not off its end)
        m.Box(0, new Vector3(0, FerryDeck + 160, -FerryHalfLong + 40), new Vector3(2 * FerryHalfWide - 80, 40, 40), FerryRail);
        foreach (var x in new[] { -FerryHalfWide + 60, 0, FerryHalfWide - 60 })
            m.Box(0, new Vector3(x, FerryDeck + 80, -FerryHalfLong + 40), new Vector3(40, 160, 40), FerryRail);
        // the wheelhouse over the bow: walls, windows all round, a flat roof
        float h0 = FerryDeck, h1 = FerryDeck + 900, zc = (FerryHouseFrom + FerryHalfLong) / 2f, zl = FerryHalfLong - FerryHouseFrom;
        // (its four walls -- no top: the dark red cap over them, below, is its roof; a top under it the painter's sort now and then drew
        // over the cap)
        {
            float hx = FerryHalfWide - 150, z0 = zc - zl / 2f, z1 = zc + zl / 2f;
            int C(float x, float y, float z) => m.P(0, new Vector3(x, y, z));
            var middle = new Vector3(0, (h0 + h1) / 2, zc);
            m.Out(new[] { C(-hx, h0, z0), C(hx, h0, z0), C(hx, h1, z0), C(-hx, h1, z0) }, FerryHouse, middle);
            m.Out(new[] { C(-hx, h0, z1), C(hx, h0, z1), C(hx, h1, z1), C(-hx, h1, z1) }, FerryHouse, middle);
            m.Out(new[] { C(-hx, h0, z0), C(-hx, h0, z1), C(-hx, h1, z1), C(-hx, h1, z0) }, FerryHouse, middle);
            m.Out(new[] { C(hx, h0, z0), C(hx, h0, z1), C(hx, h1, z1), C(hx, h1, z0) }, FerryHouse, middle);
        }
        m.Box(0, new Vector3(0, h0 + 620, FerryHouseFrom - 2), new Vector3(2 * FerryHalfWide - 500, 220, 6), FerryGlass);
        foreach (var side in new[] { 1, -1 })
            m.Box(0, new Vector3(side * (FerryHalfWide - 150 + 2), h0 + 620, zc), new Vector3(6, 220, zl - 200), FerryGlass);
        m.Box(0, new Vector3(0, h1 + 30, zc), new Vector3(2 * FerryHalfWide - 200, 60, zl + 100), FerryHullDark);
        return m.ToBody(header);
    }
}

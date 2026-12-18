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
    // (... and its ramps lying on top of the quay: the quay is ground, at the deck's height, and the ramps' tops 5 under it -- as Citadel's
    // lie under its pier's planks -- had more than half the let-down one, the part over the quay, hidden under the ground by the depth
    // test, its yellow lip all that showed (the user, 2026-12-18: "The ferry off ramp doesn't fully display correctly on desert island,
    // this could be a drawing issue, or it could be too low in the ground"). Their tops 16 over the deck: the car's floor there is the
    // deck's box, the deck's height, whatever the plate's)
    private const int FerryRampLiftTall = 21;
    // (the quay's side's two halves -- the ramp that lies on the quay -- each in pieces along the ramp: the engine's depth runs straight
    // across a polygon on the screen, and on a plate 2,600 long in one piece that put its middle a hundred or more behind where it was --
    // under the quay's ground, its ends all that showed, even lifted over it. The outer half, on the quay, in 8; the inner, over the gap
    // to the quay but for its end, in 3. No more: the body holds 1,100 points, and has 1,051 without them -- every half in 13 had 1,231)
    private const int FerryRampPiecesOuter = 8, FerryRampPiecesInner = 3;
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
    // (the quality sweep, 2026-12-09: each colour with room in its row for the light's steps -- colour % 16 + light * 9 <= 15. The hull's
    // red was 73 and its roof's 76, lit at 0.8: their brightest faces ran out of the reds' row into the next row's first, dark browns;
    // the windows' 158 likewise, the dark band the bow's windows were. The reds from 69 now, the roof 66, the glass 150; the yellow of
    // the deck's lines and the ramps' lips from the golds' row, 96-111)
    private const int FerryHull = 4 * 16 + 5, FerryBoot = 4 * 16 + 1, FerryRoof = 4 * 16 + 2, FerryStripe = 55, FerryDeckColour = 52, FerryRail = 54, FerryHouse = 55,
        FerryGlass = 150, FerryRampColour = 50, FerryYellow = 103;

    // (no box: the car drives onto its deck -- the deck is the car's floor, RACEMOD.CPP car_ferry= -- not into an actor's box)
    public static short[]? FerryBox(int generic) => generic is CarFerry or CarFerryTall ? new short[] { -1, 0, -1, 1, 1, 1 } : null;

    public static Body BuildCarFerry(byte[] header) => FerryBody(header, "the car ferry", FerryDeck, CitadelRampReach, CitadelRampAt, CitadelRampLong);
    public static Body BuildCarFerryTall(byte[] header) => FerryBody(header, "the car ferry, at the Desert's quay", FerryDeckTall, FerryRampTall, rampLift: FerryRampLiftTall);
    private static Body FerryBody(byte[] header, string name, int FerryDeck, int rampPlus, int rampAt = FerryRampAt, int rampLong = FerryRampLong, int rampLift = 0)
    {
        // (its bones: the hull, and each long side's ramp in two halves hinged along the side -- the inner half from the deck's edge, the outer
        // from the inner's end: FerryRampBones)
        var m = new CarMesh(name, new[] { -1, 0, 1, 0, 3 }) { Limit = 1100 };
        float W = FerryHalfWide, L = FerryHalfLong, deck = FerryDeck;
        var up = Vector3.UnitY;

        // The hull: from under the water (-260) up to the deck, its sides closed all the way up (a slot under the deck's edge showed its
        // dark top as a face missing from low angles: the user, 2026-11-28, "One of the ferry faces in OpenGL isn't drawn from certain
        // angles"). Its corners cut, its sides drawn in a little to the waterline and further under it; in bands up it -- the dark
        // boot-top at the water, the red plating plate by plate, a white stripe, the red sheer strake -- each side its own points, lit as
        // the bent sheet it is
        const float Corner = 90;
        (float Y, float In)[] rows = { (-260, 190), (70, 50), (deck - 270, 0), (deck - 190, 0), (deck, 0) };
        Vector3 Hull(int corner, float inset, float y)
        {
            float w = W - inset, l = L - inset;
            return corner switch
            {
                0 => new Vector3(w, y, -(l - Corner)),
                1 => new Vector3(w, y, l - Corner),
                2 => new Vector3(w - Corner, y, l),
                3 => new Vector3(-(w - Corner), y, l),
                4 => new Vector3(-w, y, l - Corner),
                5 => new Vector3(-w, y, -(l - Corner)),
                6 => new Vector3(-(w - Corner), y, -l),
                _ => new Vector3(w - Corner, y, -l),
            };
        }
        for (var side = 0; side < 8; side++)
        {
            int from = side, to = (side + 1) % 8;
            var plates = side % 2 == 1 ? 1 : side % 4 == 0 ? 5 : 3;
            var along = Hull(to, 0, 0) - Hull(from, 0, 0);
            var outward = Vector3.Normalize(new Vector3(along.Z, 0, -along.X));
            if (Vector3.Dot(outward, (Hull(from, 0, 0) + Hull(to, 0, 0)) / 2) < 0) outward = -outward;
            FerryGrid(m, 0, 0.6f, outward, plates, rows.Length - 1,
                (i, j) => Vector3.Lerp(Hull(from, rows[j].In, rows[j].Y), Hull(to, rows[j].In, rows[j].Y), (float)i / plates),
                (i, j) => j == 0 ? FerryBoot : j == 2 ? FerryStripe : (i + j / 3 + side / 2) % 2 == 0 ? FerryHull : FerryHull + 1);
        }

        // The deck: the hull's top a red margin round it, the steel deck inside it in plates -- the car's bay marked out on it in yellow
        // lines -- all in one plane, at the deck's height exactly (the car's floor)
        {
            m.Light = 0.7f;
            const float Margin = 60;
            var outer = Enumerable.Range(0, 8).Select(k => m.P(0, Hull(k, 0, deck))).ToArray();
            var inner = new[] { m.P(0, new Vector3(W - Margin, deck, -(L - Margin))), m.P(0, new Vector3(W - Margin, deck, L - Margin)),
                m.P(0, new Vector3(-(W - Margin), deck, L - Margin)), m.P(0, new Vector3(-(W - Margin), deck, -(L - Margin))) };
            for (var k = 0; k < 4; k++)
            {
                m.Up(new[] { outer[2 * k], outer[2 * k + 1], inner[(k + 1) % 4], inner[k] }, FerryHull + 2);
                m.Up(new[] { outer[2 * k + 1], outer[(2 * k + 2) % 8], inner[(k + 1) % 4] }, FerryHull + 2);
            }
            float[] xs = { -(W - Margin), -900, -850, 850, 900, W - Margin };
            float[] zs = { -(L - Margin), -2230, -2180, -1100, -30, 1040, 1090, FerryHouseFrom, L - Margin };
            FerryGrid(m, 0, 0.8f, up, xs.Length - 1, zs.Length - 1, (i, j) => new Vector3(xs[i], deck, zs[j]), (i, j) =>
            {
                bool lineX = i is 1 or 3, lineZ = j is 1 or 5, inX = i is >= 1 and <= 3, inZ = j is >= 1 and <= 5;
                if ((lineX && inZ) || (lineZ && inX)) return FerryYellow;
                return j == 7 || (i == 2 && j == 3) ? FerryDeckColour - 1 : FerryDeckColour;
            });
        }

        // The ramps: a plate out from each long side at the deck's height, the quays' edge under its far end -- in two halves, each on its
        // own bone hinged along the side (the user, 2026-12-01: "make them hinged sides that RAISE before the ferry departs ... and LOWER only
        // the side near the dock at each quay"): the engine turns them (RACEMOD.CPP car_ferry='s ramp side), the inner half up on the deck's
        // edge, the outer folded back down outside it -- a bulwark half the ramp's reach high. As built, both lie flat. Each half a plate
        // of its own faces, its top in treads -- strips of two greys -- the outer half's last strip the yellow of a ramp's lip
        void RampHalf(int bone, float xa, float xb, float y, bool lip, int pieces)
        {
            float z0 = rampAt - rampLong / 2f, z1 = rampAt + rampLong / 2f, top = y + 15, low = y - 15, s = MathF.Sign(xb - xa);
            const int Strips = 4;
            FerryGrid(m, bone, 0.8f, up, Strips, pieces, (i, j) => new Vector3(xa + (xb - xa) * i / Strips, top, z0 + (z1 - z0) * j / pieces),
                (i, _) => lip && i == Strips - 1 ? FerryYellow : i % 2 == 0 ? FerryRampColour : FerryRampColour - 1);
            void Side(Vector3 normal, params Vector3[] corners)
            {
                m.Light = 0.8f;
                var hs = corners.Select(c => m.P(bone, c)).ToArray();
                m.In(hs, FerryRampColour - 1, corners.Aggregate(Vector3.Zero, (a, c) => a + c) / corners.Length + normal * 1000);
            }
            Side(-up, new Vector3(xa, low, z0), new Vector3(xb, low, z0), new Vector3(xb, low, z1), new Vector3(xa, low, z1));
            Side(-Vector3.UnitZ, new Vector3(xa, low, z0), new Vector3(xb, low, z0), new Vector3(xb, top, z0), new Vector3(xa, top, z0));
            Side(Vector3.UnitZ, new Vector3(xa, low, z1), new Vector3(xb, low, z1), new Vector3(xb, top, z1), new Vector3(xa, top, z1));
            Side(Vector3.UnitX * s, new Vector3(xb, low, z0), new Vector3(xb, low, z1), new Vector3(xb, top, z1), new Vector3(xb, top, z0));
            Side(Vector3.UnitX * -s, new Vector3(xa, low, z0), new Vector3(xa, low, z1), new Vector3(xa, top, z1), new Vector3(xa, top, z0));
        }
        foreach (var side in new[] { 1, -1 })
        {
            var ramp = side > 0 ? rampPlus : FerryRamp;
            int inner = side > 0 ? 1 : 3, outer = inner + 1;
            float y = FerryDeck - 20 + rampLift, half = ramp / 2f;
            m.Pivot(inner, m.P(0, new Vector3(side * FerryHalfWide, y, rampAt)));
            var quay = side > 0 && rampLift > 0;
            RampHalf(inner, side * W, side * (W + half), y, false, quay ? FerryRampPiecesInner : 1);
            m.Pivot(outer, m.P(inner, new Vector3(side * (FerryHalfWide + half), y, rampAt)));
            RampHalf(outer, side * (W + half), side * (W + 2 * half), y, true, quay ? FerryRampPiecesOuter : 1);
        }

        // The rails: stanchions with a top rail and a rail half way up between them -- each run between two stanchions its own, short --
        // across the stern (the car is driven on across the deck, not off its end) and along each side wherever the ramp isn't
        Finish rail = new(FerryRail, 0.8f);
        const float RailHigh = 330;
        void Stanchion(float x, float z) => Tube(m, new[] { new Vector3(x, deck, z), new Vector3(x, deck + RailHigh + 14, z) }, 27, rail, 4);
        void Run(Vector3 a, Vector3 b, bool mid)
        {
            Tube(m, new[] { a + up * RailHigh, b + up * RailHigh }, 22, rail, 3, caps: false);
            if (mid) Tube(m, new[] { a + up * RailHigh * 0.5f, b + up * RailHigh * 0.5f }, 16, rail, 3, caps: false);
        }
        {
            float z = -(L - 50), x0 = -(W - 50);
            for (var k = 0; k < 4; k++) Stanchion(x0 + (W - 50) * 2 * k / 3f, z);
            for (var k = 0; k < 3; k++) Run(new Vector3(x0 + (W - 50) * 2 * k / 3f, deck, z), new Vector3(x0 + (W - 50) * 2 * (k + 1) / 3f, deck, z), true);
        }
        foreach (var side in new[] { 1, -1 })
            foreach (var (from, to, ownFirst) in new[] { (-(L - 50), rampAt - rampLong / 2f - 60, false), (rampAt + rampLong / 2f + 60, FerryHouseFrom - 30f, true) })
            {
                if (to - from < 300) continue;
                var posts = to - from > 1200 ? 3 : 2;
                float x = side * (W - 50);
                // (the stern's corner stanchion is the stern rail's)
                for (var k = ownFirst ? 0 : 1; k < posts; k++) Stanchion(x, from + (to - from) * k / (posts - 1));
                for (var k = 0; k + 1 < posts; k++)
                    Run(new Vector3(x, deck, from + (to - from) * k / (posts - 1)), new Vector3(x, deck, from + (to - from) * (k + 1) / (posts - 1)), false);
            }

        // The mooring bollards: a pair at the stern, a pair before the wheelhouse, clear of the car's floor
        Finish iron = new(49, 0.8f);
        foreach (var (x, z) in new[] { (1150f, -(L - 130)), (-1150f, -(L - 130)), (1225f, FerryHouseFrom - 62f), (-1225f, FerryHouseFrom - 62f) })
            HotelKit.Turned(m, new Vector3(x, deck, z), new[] { (54f, 0f), (40f, 100f), (68f, 126f), (60f, 152f), (0f, 160f) }, 5, iron);

        // The wheelhouse over the bow: its walls in panels -- a row of windows round it between its mullions, no pane lying over a wall
        // (the painter's sort) -- a door in its after wall, a lifebelt either side of the door, a roof with eaves; on the roof the
        // funnel, the mast with its lights and the radar's scanner
        float h0 = deck, h1 = deck + 900, zc = (FerryHouseFrom + L) / 2f, zl = L - FerryHouseFrom, hx = W - 150;
        float[] levels = { h0, h0 + 420, h0 + 760, h1 };
        const float End = 150, Mullion = 70;
        float doorHalf = 0;
        void Wall(Vector3 a, Vector3 b, Vector3 outward, int panes, bool door)
        {
            var length = (b - a).Length();
            var pane = (length - 2 * End - (panes - 1) * Mullion) / panes;
            var at = new List<float> { 0 };
            for (var k = 0; k < panes; k++) { at.Add(End + k * (pane + Mullion)); at.Add(End + k * (pane + Mullion) + pane); }
            at.Add(length);
            if (door) doorHalf = pane / 2;
            // (no walls' tops: the cap over them is the roof; a top under it the painter's sort now and then drew over the cap)
            FerryGrid(m, 0, 0.8f, outward, at.Count - 1, levels.Length - 1, (i, j) => Vector3.Lerp(a, b, at[i] / length) + up * (levels[j] - h0), (i, j) =>
                door && i == panes && j < 2 ? -1 : j == 1 && i % 2 == 1 ? FerryGlass : j == 2 ? FerryHouse - 1 : FerryHouse);
        }
        Wall(new Vector3(-hx, h0, FerryHouseFrom), new Vector3(hx, h0, FerryHouseFrom), -Vector3.UnitZ, 5, true);
        Wall(new Vector3(-hx, h0, L), new Vector3(hx, h0, L), Vector3.UnitZ, 5, false);
        Wall(new Vector3(hx, h0, FerryHouseFrom), new Vector3(hx, h0, L), Vector3.UnitX, 3, false);
        Wall(new Vector3(-hx, h0, FerryHouseFrom), new Vector3(-hx, h0, L), -Vector3.UnitX, 3, false);
        // (the door: a panel standing a little out of its opening, a round window in it)
        {
            Finish door = new(FerryHull - 1, 0.6f), brass = new(102, 0.8f);
            float top = h0 + 760, z = FerryHouseFrom;
            HotelKit.HardBox(m, new Vector3(0, (h0 + top) / 2, z - 4), new Vector3(2 * doorHalf, top - h0, 40), door);
            var eye = new Vector3(0, h0 + 520, z - 24);
            HotelKit.Lathe(m, eye, -Vector3.UnitZ, Vector3.UnitX, up, new[] { (96f, 0f), (96f, 14f), (72f, 14f), (72f, 4f), (0f, 4f) }, 6,
                k => k < 3 ? brass : new Finish(FerryGlass, 0.8f));
        }
        foreach (var side in new[] { 1, -1 })
            Lifebelt(m, new Vector3(side * (2 * doorHalf + Mullion), h0 + 215, FerryHouseFrom), -Vector3.UnitZ, 138, 40);
        // (the roof: a cap with its edges cut, a hand over the walls all round; its underside under the eaves)
        Finish roof = new(FerryRoof, 0.7f), roofTop = new(FerryRoof + 1, 0.7f);
        float eaves = 100, roofHigh = 70, roofY = h1 + roofHigh;
        HotelKit.BevelBox(m, new Vector3(0, h1 + roofHigh / 2, zc), new Vector3(2 * (hx + eaves), roofHigh, zl + 2 * eaves), 30, roof, roofTop);
        HotelKit.Face(m, new Finish(FerryRoof, 0.3f), -up, new Vector3(-(hx + eaves), h1, zc - zl / 2 - eaves), new Vector3(hx + eaves, h1, zc - zl / 2 - eaves),
            new Vector3(hx + eaves, h1, zc + zl / 2 + eaves), new Vector3(-(hx + eaves), h1, zc + zl / 2 + eaves));
        // (the funnel, raked aft: a collar, the hull's red, a white band, a black top, dark inside)
        {
            Finish red = new(FerryHull, 0.65f), white = new(56, 0.65f), black = new(48, 0.65f), soot = new(48, 0.2f);
            TurnedAlong(m, new Vector3(0, roofY, FerryHouseFrom + 420), new Vector3(0, 1, -0.13f),
                new[] { (262f, 0f), (262f, 44f), (222f, 44f), (208f, 500f), (208f, 600f), (208f, 700f), (150f, 700f), (150f, 560f) }, 8,
                k => k < 3 ? red : k == 3 ? white : k == 6 ? soot : black);
        }
        // (the mast: a tapered pole, a yard across it with the port's red light and the starboard's green at its ends -- the bow is +z, so
        // port is +x --, a white light at its head)
        {
            Finish pole = new(FerryRail, 0.8f);
            var foot = new Vector3(0, roofY, L - 330);
            Tube(m, new[] { foot, foot + up * 820 }, 34, pole, 5, radius: i => i == 0 ? 36 : 20);
            Tube(m, new[] { foot + new Vector3(-330, 560, 0), foot + new Vector3(330, 560, 0) }, 15, pole, 3, caps: false);
            HotelKit.Orb(m, foot + new Vector3(330, 560, 0), 42, new Finish(249, 0), 4, 2);
            HotelKit.Orb(m, foot + new Vector3(-330, 560, 0), 42, new Finish(247, 0), 4, 2);
            HotelKit.Orb(m, foot + up * 850, 40, new Finish(255, 0), 4, 2);
            // (the radar: a scanner bar on its pedestal)
            var radar = new Vector3(-560, roofY, L - 420);
            Tube(m, new[] { radar, radar + up * 150 }, 38, pole, 4, caps: false);
            HotelKit.HardBox(m, radar + up * 180, new Vector3(440, 60, 96), new Finish(FerryHouse, 0.8f), bottom: true);
        }
        return m.ToBody(header);
    }

    // A grid of quads, (nu, nv) of them, its points `at(i, j)` shared between them: one plane -- or a sheet bent a little -- lit as one, each
    // quad in its own colour (under 0: left open), facing `normal`; on `bone`
    private static void FerryGrid(CarMesh m, int bone, float light, Vector3 normal, int nu, int nv, Func<int, int, Vector3> at, Func<int, int, int> colour)
    {
        m.Light = light;
        var g = new int[nu + 1, nv + 1];
        for (var i = 0; i <= nu; i++)
            for (var j = 0; j <= nv; j++) g[i, j] = m.P(bone, at(i, j));
        for (var i = 0; i < nu; i++)
            for (var j = 0; j < nv; j++)
            {
                var c = colour(i, j);
                if (c < 0) continue;
                var hs = new[] { g[i, j], g[i + 1, j], g[i + 1, j + 1], g[i, j + 1] };
                var mid = hs.Aggregate(Vector3.Zero, (s, h) => s + m.At(h)) / 4;
                m.In(hs, c, mid + normal * 1000);
            }
    }

    // A lifebelt hung on a wall: a ring of radius R round `c` on the wall, `t` its thickness, standing `outward` from it; its quarters
    // red and white in turn, each its own points
    private static void Lifebelt(CarMesh m, Vector3 c, Vector3 outward, float R, float t)
    {
        var across = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, outward));
        Finish red = new(FerryHull + 1, 0.6f), white = new(56, 0.7f);
        Vector3 Dir(float a) => across * MathF.Cos(a) + Vector3.UnitY * MathF.Sin(a);
        for (var q = 0; q < 4; q++)
        {
            var f = q % 2 == 0 ? red : white;
            m.Light = f.Light;
            var rings = Enumerable.Range(0, 3).Select(s =>
            {
                var d = Dir((q * 2 + s + 0.5f) * MathF.Tau / 8);
                return new[] { m.P(0, c + d * (R - t) + outward * 6), m.P(0, c + d * R + outward * (t * 1.5f)), m.P(0, c + d * (R + t) + outward * 6) };
            }).ToArray();
            for (var s = 0; s < 2; s++)
            {
                var inside = c + Dir((q * 2 + s + 1f) * MathF.Tau / 8) * R;
                m.Out(new[] { rings[s][0], rings[s][1], rings[s + 1][1], rings[s + 1][0] }, f.Colour, inside);
                m.Out(new[] { rings[s][1], rings[s][2], rings[s + 1][2], rings[s + 1][1] }, f.Colour, inside);
            }
        }
    }
}

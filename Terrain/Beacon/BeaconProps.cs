using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Beacon;

// Beacon Head's things (the user, 2026-12-17: the lighthouse headland, the flight school and the inventor's clock tower, the Hall of
// Queens' way in), placed by the build as the island's own decors (RaceTrackIsland.MoreDecors), each a body of the build's own modelled
// in the cube's own axes (x east, y up, z south) and placed unturned:
//   - the Glow-worm Light on the west arm's point: a hexagonal stone plinth, a tapering tower banded honey and black as a mosquibee is,
//     its door to the south, a gallery with a railing, a lantern of six glass panes and in it the glow-worms that are its light -- a
//     cluster of them round a bright heart -- a red dome over it, and a few more of them crawling about outside;
//   - the flight school's launch off the east crag: a plank deck out over the crag's inner slope towards the cove, railed along its
//     sides, its end open, chevrons on its edge, struts under it into the slope, a starting arch at its root and a windsock beside it;
//   - the landing deck on the meadow: a hexagon of honey wicker, a target of hexagonal rings on it, a glow-worm lamp at each corner;
//   - the five hoops over the cove (BeaconDesign.Hoops), each turned square to the way through it, striped, glow-worms round it, on a
//     mast out of the sea with a float at its foot (on the beach a stone);
//   - the clock tower on the south-west hill (Old Tock's): a stone shaft, a cream clock stage with a clock to the north and the east,
//     a red pyramid roof, brass gears on its east face, its door to the north;
//   - the Hall of Queens' doorway in the east arm's cliff at the beach: two hexagonal pillars in a dim purple stone, a lintel with a
//     queen's crown on it, darkness between them, pale lanterns and cobwebs.
// Their boxes (what Twinsen walks on and into) only round what he should meet: a hoop's is a little one at its mast's foot, so nothing
// stops a flight through it.
internal static class BeaconProps
{
    private static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;

    // The island of the Mosquibees' palette (RESS entry 34): honey (6), near black (3), the cream stone (2), the warm grey stone (14), the
    // dim purple-grey stone (11), red (4), the brown of wood (6, low), brass (6, high), iron (3)
    private static readonly Finish Honey = new(6 * 16 + 4, 1), Stripe = new(3 * 16 + 0, 0.35f), Cream = new(2 * 16 + 4, 1), Stone = new(14 * 16 + 3, 1),
        StoneDark = new(14 * 16 + 1, 0.8f), Purple = new(11 * 16 + 2, 0.85f), PurpleDark = new(11 * 16 + 0, 0.7f), Red = new(4 * 16 + 3, 1),
        Wood = new(6 * 16 + 0, 0.6f), WoodLight = new(6 * 16 + 2, 0.8f), Brass = new(6 * 16 + 6, 1), Iron = new(3 * 16 + 1, 0.6f),
        White = new(2 * 16 + 9, 0.6f), Ink = new(3 * 16 + 0, 0.2f);
    // glowing things, drawn as they are: the glow-worms' green, their hearts' jade, the hall's pale mauve; the glass
    private const int Glow = 10, GlowPale = 8 * 16 + 15, GlowHeart = 9 * 16 + 15, Ghost = 13 * 16 + 14, Glass = 10 * 16 + 12, Dark = 0;

    public static void Place(IslandFile island, RaceTrackOptions o, RaceTrackReport report)
    {
        if (island.CubeAt(BeaconDesign.CubeX, BeaconDesign.CubeZ) is not { } cube || o.NewBodyBase < 0)
        {
            report.Notes.Add("Beacon Head's things left out: no cube (7, 7) or no new bodies' base");
            return;
        }
        var made = new List<string>();
        int Add(string what, CarMesh m)
        {
            Body body;
            byte[] bytes;
            try { body = m.ToBody(new byte[96]); body.Static = true; bytes = body.Write(); }
            catch (InvalidOperationException e) { throw new InvalidOperationException($"Beacon Head's {what}: {e.Message}", e); }
            report.NewBodies.Add(bytes);
            made.Add($"{what} ({body.Vertices.Count} points, {body.Faces.Count} polygons)");
            return o.NewBodyBase + report.NewBodies.Count - 1;
        }
        void Put(int body, double x, double y, double z, double halfX, double halfZ, double yMin, double yMax)
        {
            var d = IslandDecors.Blank(body, (int)Math.Round(x), (int)Math.Round(y), (int)Math.Round(z), 0);
            d.XMin = (int)Math.Round(x - halfX); d.XMax = (int)Math.Round(x + halfX); d.ZMin = (int)Math.Round(z - halfZ); d.ZMax = (int)Math.Round(z + halfZ);
            d.YMin = (int)Math.Round(yMin); d.YMax = (int)Math.Round(yMax);
            cube.Decors.Add(d);
        }
        double G(double x, double z) => BeaconDesign.GroundAt(x, z);

        // the Glow-worm Light: its plinth's top a little over the highest ground round it, its foot under the lowest
        var lh = BeaconDesign.Lighthouse;
        var lhY = BeaconDesign.HighestIn(lh.X - 700, lh.Y - 700, lh.X + 700, lh.Y + 700) - 80;
        Put(Add("the Glow-worm Light", Lighthouse()), lh.X, lhY, lh.Y, 1050, 1050, lhY - 300, lhY + 6650);

        // the launch: its root on the crag, its tip out over the slope
        var top = BeaconDesign.LaunchTop;
        float rootX = BeaconDesign.LaunchRootX * 512, tipX = BeaconDesign.LaunchTipX * 512, lz = BeaconDesign.LaunchZ * 512;
        Put(Add("the flight school's launch", Launch(rootX - tipX, dx => (float)(G(rootX + dx, lz) - top), dx => (float)(G(rootX + dx, lz + 1100) - top))),
            rootX, top, lz, 0, 0, 0, 0);
        // (its box: the deck, walked on -- from its tip to past its root, down into the crag)
        cube.Decors[^1].XMin = (int)(tipX); cube.Decors[^1].XMax = (int)(rootX + 400); cube.Decors[^1].ZMin = (int)(lz - BeaconDesign.LaunchHalf);
        cube.Decors[^1].ZMax = (int)(lz + BeaconDesign.LaunchHalf); cube.Decors[^1].YMin = top - 600; cube.Decors[^1].YMax = top;

        // the landing deck
        var deck = BeaconDesign.Deck;
        var deckTop = BeaconDesign.DeckTop;
        Put(Add("the landing deck", LandingDeck((float)(Lowest(deck, BeaconDesign.DeckRadius) - deckTop - 80))), deck.X, deckTop, deck.Y,
            1100, 1100, deckTop - 500, deckTop);

        // the hoops: each on its mast out of the sea (or the beach)
        for (var k = 0; k < BeaconDesign.Hoops.Length; k++)
        {
            var at = BeaconDesign.HoopAt(k);
            var foot = Math.Max(0, G(at.X, at.Y));
            var way = BeaconDesign.HoopWay(k);
            Put(Add($"hoop {k + 1}", Hoop((float)(BeaconDesign.Hoops[k].Y - foot), way, foot <= 1)), at.X, foot, at.Y, 70, 70, foot - 50, foot + 120);
        }

        // the clock tower: its plinth down to the lowest ground round it
        var ct = BeaconDesign.ClockTower;
        var ctY = BeaconDesign.HighestIn(ct.X - 1100, ct.Y - 1100, ct.X + 1100, ct.Y + 1100) - 60;
        Put(Add("the clock tower", ClockTower((float)(Lowest(ct, 1100) - ctY - 120))), ct.X, ctY, ct.Y, 1100, 1100, ctY - 400, ctY + 7300);

        // the Hall of Queens' doorway: its threshold on the beach, in the corner of the cliff and the slope, looking south-west; its box
        // behind the recess, its corner 300 back from the opening's line (a box is never turned: one with its corner at the opening had
        // him stop 560 out of the door, short of its zone -- found in the engine), and a speck in each pillar for its own box, the two
        // between them funnelling him to the middle of the threshold, the door's zone there (HallOfQueens.BeaconZone)
        var hd = BeaconDesign.HallDoor;
        var threshold = BeaconDesign.HallDoorAt(300);
        var hdY = G(threshold.X, threshold.Y);
        Put(Add("the Hall of Queens' doorway", HallDoorway()), hd.X, hdY, hd.Y, 0, 0, 0, 0);
        cube.Decors[^1].XMin = (int)(hd.X + 212); cube.Decors[^1].XMax = (int)(hd.X + 900); cube.Decors[^1].ZMin = (int)(hd.Y - 900);
        cube.Decors[^1].ZMax = (int)(hd.Y - 212); cube.Decors[^1].YMin = (int)hdY - 200; cube.Decors[^1].YMax = (int)hdY + 3300;
        var speck = Add("the Hall of Queens' doorway's pillar stop", Speck());
        foreach (var side in new[] { -1f, 1f })
        {
            // (a pillar at the doorway's own z = +-640: turned, south-east and north-west of its middle)
            var p = hd + side * 640 * new Vector2(0.70710678f, 0.70710678f);
            Put(speck, p.X, hdY + 1200, p.Y, 250, 250, hdY - 200, hdY + 2700);
        }

        report.Notes.Add($"Beacon Head (cube ({BeaconDesign.CubeX}, {BeaconDesign.CubeZ}) of MOSQUIBE.ILE): {string.Join(", ", made)}; the launch's top {top}, the landing deck's {deckTop}");
    }

    // the lowest ground within `half` of a point
    private static double Lowest(Vector2 at, float half)
    {
        var least = double.MaxValue;
        for (var z = at.Y - half; z <= at.Y + half + 1; z += 128)
            for (var x = at.X - half; x <= at.X + half + 1; x += 128)
                least = Math.Min(least, BeaconDesign.GroundAt(x, z));
        return least;
    }

    private static CarMesh Mesh(string name) => new(name, new[] { -1 }) { Limit = Body.RacingLimit };

    // A turned shape in bands, each band its own finish and its own rings of points, so the colours change sharply between bands while
    // each band is lit smoothly round: `bands` from one end to the other, each (radius, height) to (radius, height) along `axis`
    private static void Banded(CarMesh m, Vector3 origin, Vector3 axis, Vector3 u, Vector3 v, (float R0, float Y0, float R1, float Y1, Finish F)[] bands, int n, float phase = 0)
    {
        var profile = bands.SelectMany(b => new[] { (b.R0, b.Y0), (b.R1, b.Y1) }).ToArray();
        HotelKit.Lathe(m, origin, axis, u, v, profile, n, k => bands[Math.Min(k / 2, bands.Length - 1)].F, phase);
    }

    // an arch's outline (its foot's middle at the origin, `w` wide, its sides `h` high, a half circle over them), anticlockwise
    private static Vector2[] Arch(float w, float h, int segments = 8)
    {
        var r = w / 2;
        var points = new List<Vector2> { new(-r, 0), new(r, 0) };
        for (var i = 0; i <= segments; i++)
        {
            var a = MathF.PI * i / segments;
            points.Add(new Vector2(r * MathF.Cos(a), h + r * MathF.Sin(a)));
        }
        return points.ToArray();
    }

    // ---- the Glow-worm Light: its foot's middle at the origin, its door to the south (+z)
    private static CarMesh Lighthouse()
    {
        var m = Mesh("the Glow-worm Light");
        // the plinth: a hexagon of grey stone, a flat side to the south
        Banded(m, Vector3.Zero, Y, X, Z, new[] { (1100f, -300f, 1100f, 230f, StoneDark), (1100f, 230f, 1020f, 330f, Stone), (1020f, 330f, 0f, 330f, Stone) }, 6);
        // the tower: six bands, honey and black, tapering
        const float y0 = 330, y1 = 5000, r0 = 820, r1 = 560;
        var tower = Enumerable.Range(0, 6).Select(i =>
        {
            float a = y0 + (y1 - y0) * i / 6, b = y0 + (y1 - y0) * (i + 1) / 6;
            float ra = r0 + (r1 - r0) * i / 6, rb = r0 + (r1 - r0) * (i + 1) / 6;
            return (ra, a, rb, b, i % 2 == 0 ? Honey : Stripe);
        }).ToArray();
        Banded(m, Vector3.Zero, Y, X, Z, tower, 14);
        // the door: a stone frame and a wooden door, arched, on the south
        ModelKit.Plate(m, Arch(680, 980), new Vector3(0, 330, 770), X, Y, 0, 30, 8, StoneDark, StoneDark, smooth: false, back: false);
        ModelKit.Plate(m, Arch(520, 900), new Vector3(0, 330, 770), X, Y, 30, 60, 10, Wood, Wood, smooth: false, back: false);
        // its windows: slits up the south side
        foreach (var wy in new[] { 2300f, 3700f })
        {
            var r = r0 + (r1 - r0) * (wy - y0) / (y1 - y0) + 6;
            HotelKit.Unlit(m, Dark, Z, new Vector3(-60, wy, r), new Vector3(60, wy, r), new Vector3(60, wy + 380, r - 20), new Vector3(-60, wy + 380, r - 20));
        }
        // the gallery: a corbelled ring out round the tower's top, its deck, a railing of iron round it
        Banded(m, Vector3.Zero, Y, X, Z, new[] { (540f, 4700f, 960f, 4940f, StoneDark), (960f, 4940f, 960f, 5020f, Stone), (960f, 5020f, 0f, 5020f, Stone) }, 14);
        // (round rods, their points shared: a post's are 18, a rail is one tube right round)
        const int Posts = 12;
        Vector3 Round(float r, int k, float y) { var a = MathF.Tau * k / Posts; return new Vector3(r * MathF.Cos(a), y, r * MathF.Sin(a)); }
        for (var k = 0; k < Posts; k++) HotelKit.Rod(m, Round(920, k, 5020), Round(920, k, 5440), 20, Iron, 4);
        foreach (var (y, r) in new[] { (5440f, 22f), (5230f, 14f) })
            ModelKit.Tube(m, Enumerable.Range(0, Posts * 2 + 1).Select(k => new Vector3(920 * MathF.Cos(MathF.PI * k / Posts), y, 920 * MathF.Sin(MathF.PI * k / Posts))).ToList(), _ => r, 4, _ => Iron, false, false);
        // the lantern: a honey sill, six panes of glass between iron mullions, an iron ring over them
        Banded(m, Vector3.Zero, Y, X, Z, new[] { (580f, 5020f, 580f, 5240f, Honey), (580f, 5240f, 540f, 5240f, Honey) }, 6);
        for (var k = 0; k < 6; k++)
        {
            float a = MathF.Tau * k / 6, b = MathF.Tau * (k + 1) / 6;
            Vector3 P(float ang, float y) => new(540 * MathF.Cos(ang), y, 540 * MathF.Sin(ang));
            m.Pane(0, Glass, P(a, 5240), P(b, 5240), P(b, 5960), P(a, 5960));
            ModelKit.Beam(m, P(a, 5240), P(a, 5960), X, 46, 46, 6, Iron);
        }
        Banded(m, Vector3.Zero, Y, X, Z, new[] { (600f, 5960f, 600f, 6040f, Iron) }, 6);
        // the glow-worms inside: a bright heart, a cluster round it
        m.Ball(0, new Vector3(0, 5600, 0), 170, GlowHeart);
        for (var k = 0; k < 14; k++)
        {
            var a = k * 2.399963f;
            var yk = 1 - 2 * (k + 0.5f) / 14;
            var rk = MathF.Sqrt(1 - yk * yk);
            m.Ball(0, new Vector3(250 * rk * MathF.Cos(a), 5600 + 250 * yk, 250 * rk * MathF.Sin(a)), 40 + (k % 3) * 8, k % 2 == 0 ? Glow : GlowPale);
        }
        // the dome, red, a brass finial
        Banded(m, Vector3.Zero, Y, X, Z, new[] { (640f, 6040f, 600f, 6120f, Red), (600f, 6120f, 520f, 6300f, Red), (520f, 6300f, 380f, 6480f, Red), (380f, 6480f, 200f, 6600f, Red), (200f, 6600f, 0f, 6650f, Red) }, 14);
        HotelKit.Orb(m, new Vector3(0, 6720, 0), 70, Brass, 8, 4);
        HotelKit.Rod(m, new Vector3(0, 6780, 0), new Vector3(0, 6960, 0), 14, Brass, 4);
        // a few more glow-worms about outside, on the dome and the railing
        foreach (var (a, y, r) in new[] { (0.4f, 6200f, 590f), (1.9f, 6380f, 470f), (3.6f, 6150f, 600f), (5.1f, 6450f, 420f), (2.7f, 5450f, 925f), (4.4f, 5450f, 925f) })
            m.Ball(0, new Vector3(r * MathF.Cos(a), y, r * MathF.Sin(a)), 26, Glow);
        return m;
    }

    // ---- the launch: its root's top's middle at the origin, the deck out to -x `length`; `ground(dx)` the ground under the deck's middle
    // line and `groundBeside(dx)` beside it (south) as heights from the deck's top
    private static CarMesh Launch(float length, Func<float, float> ground, Func<float, float> groundBeside)
    {
        var m = Mesh("the flight school's launch");
        const float Half = BeaconDesign.LaunchHalf, Thick = 140, Root = 400;
        float x0 = -length, x1 = Root;
        // the planks: across the deck, light and dark in turn; under them the deck's sides and its underside
        var planks = (int)MathF.Round((x1 - x0) / 160);
        HotelKit.Tiles(m, WoodLight, Y, new Vector3(x0, 0, -Half), new Vector3(x1, 0, -Half), new Vector3(x1, 0, Half), new Vector3(x0, 0, Half), planks, 1,
            (i, _) => i % 2 == 0 ? 6 * 16 + 2 : 6 * 16 + 1);
        HotelKit.Face(m, Wood, Z, new Vector3(x0, -Thick, Half), new Vector3(x1, -Thick, Half), new Vector3(x1, 0, Half), new Vector3(x0, 0, Half));
        HotelKit.Face(m, Wood, -Z, new Vector3(x0, -Thick, -Half), new Vector3(x1, -Thick, -Half), new Vector3(x1, 0, -Half), new Vector3(x0, 0, -Half));
        HotelKit.Face(m, Wood, -Y, new Vector3(x0, -Thick, -Half), new Vector3(x1, -Thick, -Half), new Vector3(x1, -Thick, Half), new Vector3(x0, -Thick, Half));
        // its open end: chevrons, honey and black, on the edge he runs off
        const int Chevrons = 8;
        for (var k = 0; k < Chevrons; k++)
        {
            float za = -Half + 2 * Half * k / Chevrons, zb = -Half + 2 * Half * (k + 1) / Chevrons;
            HotelKit.Face(m, k % 2 == 0 ? Honey : Stripe, -X, new Vector3(x0, -Thick, za), new Vector3(x0, -Thick, zb), new Vector3(x0, 0, zb), new Vector3(x0, 0, za));
        }
        // the railings along its sides: black posts, a honey rail
        foreach (var side in new[] { -1f, 1f })
        {
            var z = side * (Half - 30);
            var posts = 5;
            for (var k = 0; k <= posts; k++)
            {
                var x = x0 + 60 + (x1 - 120 - x0) * k / posts;
                ModelKit.Beam(m, new Vector3(x, 0, z), new Vector3(x, 720, z), X, 50, 50, 8, Stripe);
            }
            ModelKit.Beam(m, new Vector3(x0 + 30, 740, z), new Vector3(x1 - 30, 740, z), Y, 60, 70, 12, Honey);
            ModelKit.Beam(m, new Vector3(x0 + 60, 380, z), new Vector3(x1 - 90, 380, z), Y, 34, 40, 6, Honey);
        }
        // the struts under its outer half, from under the deck down into the slope, and two legs under its tip
        foreach (var side in new[] { -1f, 1f })
        {
            var z = side * (Half - 90);
            float xs = x0 + 150, xf = x0 + length * 0.55f;
            ModelKit.Beam(m, new Vector3(xs, -Thick, z), new Vector3(xf, ground(xf) - 260, z), Y, 90, 90, 14, Wood);
            ModelKit.Beam(m, new Vector3(xs, -Thick, z), new Vector3(xs, ground(xs) - 260, z), X, 100, 100, 14, Wood);
        }
        // the starting arch at its root, beside the deck's ends: black posts, a crossbar of honey and black
        foreach (var side in new[] { -1f, 1f })
            ModelKit.Beam(m, new Vector3(250, Math.Min(ground(250), 0) - 200, side * 720), new Vector3(250, 2650, side * 720), X, 150, 150, 20, Stripe);
        const int Bars = 8;
        for (var k = 0; k < Bars; k++)
        {
            float za = -800 + 1600f * k / Bars, zb = -800 + 1600f * (k + 1) / Bars;
            ModelKit.Beam(m, new Vector3(250, 2560, za), new Vector3(250, 2560, zb), Y, 220, 170, k == 0 || k == Bars - 1 ? 20 : 0, k % 2 == 0 ? Honey : Stripe);
        }
        // the windsock: a mast to the south of the root, the sock blowing out west from its top, red and white
        var foot = new Vector3(600, groundBeside(600) - 100, 1100);
        var mastTop = new Vector3(600, 3300, 1100);
        HotelKit.Rod(m, foot, mastTop, 36, Iron, 6);
        HotelKit.Orb(m, mastTop + Y * 40, 50, Brass, 6, 3);
        var sections = Enumerable.Range(0, 6).Select(i =>
        {
            var t = i / 5f;
            var c = mastTop + new Vector3(-80 - 900 * t, -40 - 160 * t * t, 0);
            var r = 190 - 90 * t;
            return Enumerable.Range(0, 8).Select(j => { var a = MathF.Tau * j / 8; return c + new Vector3(0, r * MathF.Sin(a), r * MathF.Cos(a)); }).ToArray();
        }).ToList();
        ModelKit.Loft(m, sections, true, (i, _) => i % 2 == 0 ? Red : White, i => (sections[i][0] + sections[i][4] + sections[i + 1][0] + sections[i + 1][4]) / 4);
        return m;
    }

    // ---- the landing deck: its top's middle at the origin; `drop` how far its sides go down (to under the lowest ground round it)
    private static CarMesh LandingDeck(float drop)
    {
        var m = Mesh("the landing deck");
        const float R = BeaconDesign.DeckRadius;
        // a hexagon: its sides wicker brown, a bevel, and on its top a target of hexagonal rings -- honey, black, honey, red, a cream heart
        Banded(m, Vector3.Zero, Y, X, Z, new[]
        {
            (R, drop, R, -40f, Wood), (R, -40f, R - 50, 0f, Honey), (R - 50, 0f, 1000f, 0f, Honey), (1000f, 0f, 760f, 0f, Stripe),
            (760f, 0f, 520f, 0f, Honey), (520f, 0f, 280f, 0f, Red), (280f, 0f, 0f, 0f, Cream),
        }, 6);
        // the woven sides: dark strands across each side
        for (var k = 0; k < 6; k++)
        {
            float a = MathF.Tau * k / 6, b = MathF.Tau * (k + 1) / 6;
            var n = Vector3.Normalize(new Vector3(MathF.Cos((a + b) / 2), 0, MathF.Sin((a + b) / 2)));
            var pa = new Vector3(R * MathF.Cos(a), 0, R * MathF.Sin(a)) + n * 4;
            var pb = new Vector3(R * MathF.Cos(b), 0, R * MathF.Sin(b)) + n * 4;
            foreach (var y in new[] { -110f, -230f })
                HotelKit.Face(m, Wood with { Light = 0.4f }, n, pa + Y * y, pb + Y * y, pb + Y * (y + 36), pa + Y * (y + 36));
        }
        // a glow-worm lamp at each corner
        for (var k = 0; k < 6; k++)
        {
            var a = MathF.Tau * k / 6;
            var at = new Vector3((R + 40) * MathF.Cos(a), 0, (R + 40) * MathF.Sin(a));
            ModelKit.Beam(m, at + Y * (drop + 100), at + Y * 260, X, 60, 60, 8, Stripe);
            m.Ball(0, at + Y * 310, 56, Glow);
        }
        return m;
    }

    // ---- a hoop: its mast's foot at the origin (on the sea or the beach), the hoop's middle `height` over it, square to `way`
    private static CarMesh Hoop(float height, Vector2 way, bool sea)
    {
        var m = Mesh("a hoop of the flight school's course");
        const float R = BeaconDesign.HoopRadius;
        var across = Vector3.Normalize(new Vector3(-way.Y, 0, way.X));
        var c = new Vector3(0, height, 0);
        // the ring: striped honey and black, its points shared round it
        const int Around = 24;
        var path = Enumerable.Range(0, Around + 1).Select(i => { var a = MathF.Tau * i / Around; return c + across * (R * MathF.Cos(a)) + Y * (R * MathF.Sin(a)); }).ToList();
        ModelKit.Tube(m, path, _ => 55, 6, i => (i / 3) % 2 == 0 ? Honey : Stripe, false, false);
        // glow-worms round its inside
        for (var k = 0; k < 8; k++)
        {
            var a = MathF.Tau * (k + 0.5f) / 8;
            m.Ball(0, c + across * ((R - 70) * MathF.Cos(a)) + Y * ((R - 70) * MathF.Sin(a)), 34, Glow);
        }
        // the mast up to its foot, and a float (on the beach a stone) under it
        ModelKit.Beam(m, new Vector3(0, sea ? 0 : -60, 0), c - Y * (R + 30), across, 90, 90, 14, Wood);
        if (sea) HotelKit.Orb(m, new Vector3(0, 30, 0), 200, Red, 10, 4, 0.55f);
        else HotelKit.BevelBox(m, new Vector3(0, 40, 0), new Vector3(340, 200, 340), 30, StoneDark);
        return m;
    }

    // ---- the clock tower: its shaft's foot's middle at the origin, its door to the north (-z); `low` how far its plinth goes down
    private static CarMesh ClockTower(float low)
    {
        var m = Mesh("Old Tock's clock tower");
        HotelKit.BevelBox(m, new Vector3(0, (low + 200) / 2, 0), new Vector3(2200, 200 - low, 2200), 40, StoneDark);
        HotelKit.BevelBox(m, new Vector3(0, 200 + 2800, 0), new Vector3(1800, 5600, 1800), 50, Stone);
        foreach (var y in new[] { 2200f, 4300f })
            HotelKit.HardBox(m, new Vector3(0, y, 0), new Vector3(1860, 120, 1860), StoneDark);
        // the clock stage, cream, a cornice over it, the red pyramid roof, a brass finial
        HotelKit.BevelBox(m, new Vector3(0, 6500, 0), new Vector3(2000, 1400, 2000), 60, Cream);
        HotelKit.BevelBox(m, new Vector3(0, 7260, 0), new Vector3(2300, 120, 2300), 30, StoneDark);
        var apex = new Vector3(0, 9700, 0);
        foreach (var (a, b, n) in new[] { (new Vector3(-1100, 7320, -1100), new Vector3(1100, 7320, -1100), -Z), (new Vector3(1100, 7320, -1100), new Vector3(1100, 7320, 1100), X),
            (new Vector3(1100, 7320, 1100), new Vector3(-1100, 7320, 1100), Z), (new Vector3(-1100, 7320, 1100), new Vector3(-1100, 7320, -1100), -X) })
            HotelKit.Face(m, Red, Vector3.Normalize(n * 2.4f + Y), a, b, apex);
        HotelKit.Orb(m, apex + Y * 80, 90, Brass, 8, 4);
        HotelKit.Rod(m, apex + Y * 160, apex + Y * 420, 16, Brass, 4);
        // the clocks: the north's and the east's, at ten past ten
        Clock(m, new Vector3(0, 6500, -1000), -Z, -X);
        Clock(m, new Vector3(1000, 6500, 0), X, -Z);
        // the door on the north: a stone frame, an arched wooden door, brass studs
        ModelKit.Plate(m, Arch(900, 1350), new Vector3(0, 200, -900), -X, Y, 0, 40, 10, StoneDark, StoneDark, smooth: false, back: false);
        ModelKit.Plate(m, Arch(720, 1250), new Vector3(0, 200, -900), -X, Y, 40, 70, 10, Wood, Wood, smooth: false, back: false);
        foreach (var (sx, sy) in new[] { (-200f, 500f), (200f, 500f), (-200f, 1100f), (200f, 1100f) })
            HotelKit.Orb(m, new Vector3(sx, 200 + sy, -974), 22, Brass, 6, 3);
        // windows: slits on the north and the east, one on the west and the south
        foreach (var y in new[] { 3000f, 5000f })
        {
            HotelKit.Unlit(m, Dark, -Z, new Vector3(-80, y, -902), new Vector3(80, y, -902), new Vector3(80, y + 520, -902), new Vector3(-80, y + 520, -902));
            HotelKit.Unlit(m, Dark, X, new Vector3(902, y, -80), new Vector3(902, y, 80), new Vector3(902, y + 520, 80), new Vector3(902, y + 520, -80));
        }
        HotelKit.Unlit(m, Dark, -X, new Vector3(-902, 4000, -80), new Vector3(-902, 4000, 80), new Vector3(-902, 4520, 80), new Vector3(-902, 4520, -80));
        HotelKit.Unlit(m, Dark, Z, new Vector3(-80, 4000, 902), new Vector3(80, 4000, 902), new Vector3(80, 4520, 902), new Vector3(-80, 4520, 902));
        // the gears on the east face: a great brass wheel and a smaller iron one meshed with it, an axle cap on each
        Gear(m, new Vector3(900, 3250, 230), 430, 12, Brass);
        Gear(m, new Vector3(900, 3880, -390), 280, 8, Iron);
        return m;
    }

    // a clock face at `centre` looking along `normal`, `right` the viewer's right: a cream face in a brass rim, twelve marks, its hands
    private static void Clock(CarMesh m, Vector3 centre, Vector3 normal, Vector3 right)
    {
        Banded(m, centre, normal, right, Y, new[] { (0f, 40f, 560f, 40f, White), (560f, 40f, 620f, 80f, Brass), (620f, 80f, 660f, 40f, Brass), (660f, 40f, 660f, 0f, Brass) }, 16);
        Vector3 At(float r, float clockAngle, float lift) => centre + normal * lift + (Y * MathF.Cos(clockAngle) + right * MathF.Sin(clockAngle)) * r;
        for (var k = 0; k < 12; k++)
        {
            var a = MathF.Tau * k / 12;
            var w = k % 3 == 0 ? 0.05f : 0.025f;
            HotelKit.Face(m, Ink, normal, At(470, a - w, 44), At(470, a + w, 44), At(545, a + w, 44), At(545, a - w, 44));
        }
        // ten past ten: the hour hand towards ten, the minute hand towards two
        void Hand(float clockAngle, float length, float width, float lift)
        {
            var dir = Y * MathF.Cos(clockAngle) + right * MathF.Sin(clockAngle);
            var side = Vector3.Cross(normal, dir) * (width / 2);
            var c0 = centre + normal * lift;
            HotelKit.Face(m, Ink, normal, c0 - dir * 60 - side, c0 - dir * 60 + side, c0 + dir * length + side * 0.4f, c0 + dir * length - side * 0.4f);
        }
        Hand(MathF.Tau * 10 / 12 + MathF.Tau / 12 * 10 / 60, 320, 60, 48);
        Hand(MathF.Tau * 2 / 12, 470, 40, 52);
        HotelKit.Orb(m, centre + normal * 60, 36, Brass, 6, 3);
    }

    // a gear wheel on an east-facing wall at `centre`: `teeth` teeth round its rim, out from the wall 60
    private static void Gear(CarMesh m, Vector3 centre, float r, int teeth, Finish f)
    {
        var outline = new List<Vector2>();
        for (var k = 0; k < teeth; k++)
        {
            float step = MathF.Tau / teeth, a = k * step;
            foreach (var (t, rr) in new[] { (0f, r * 0.86f), (0.18f, r * 0.86f), (0.28f, r), (0.62f, r), (0.72f, r * 0.86f) })
            {
                var ang = a + t * step;
                outline.Add(new Vector2(rr * MathF.Cos(ang), rr * MathF.Sin(ang)));
            }
        }
        // (seen from the east, x out of the wall: u = -z, v = y, so u x v = x)
        ModelKit.Plate(m, outline, centre, -Z, Y, 0, 60, 10, f, f with { Light = f.Light * 0.8f }, smooth: false, back: false);
        HotelKit.Orb(m, centre + X * 80, r * 0.22f, Iron, 8, 3, 0.6f);
    }

    // A speck of a body, drawn nowhere it is seen (in a pillar's middle): a box of its own for the engine
    private static CarMesh Speck()
    {
        var m = Mesh("a pillar's stop");
        HotelKit.BevelBox(m, new Vector3(0, 0, 0), new Vector3(40, 40, 40), 4, PurpleDark);
        return m;
    }

    // ---- the Hall of Queens' doorway: its threshold's middle at the origin, made looking west (-x) out of the cliff, then turned to look
    // south-west (BeaconDesign.HallDoorWay): -x to (-1, 1)/sqrt 2, +x into the cliff north-east, its pillars south-east and north-west
    private static CarMesh HallDoorway()
    {
        var m = Mesh("the Hall of Queens' doorway");
        // the pillars: hexagonal, a base and a capital of the darker stone
        foreach (var side in new[] { -1f, 1f })
        {
            var at = new Vector3(0, 0, side * 640);
            Banded(m, at, Y, X, Z, new[] { (300f, -150f, 300f, 160f, PurpleDark), (300f, 160f, 230f, 220f, PurpleDark), (230f, 220f, 200f, 2480f, Purple),
                (200f, 2480f, 320f, 2640f, PurpleDark), (320f, 2640f, 320f, 2660f, PurpleDark) }, 6);
        }
        // the lintel over them, a queen's crown of brass on its face
        HotelKit.BevelBox(m, new Vector3(80, 2850, 0), new Vector3(600, 400, 2000), 30, PurpleDark);
        var crown = new[] { new Vector2(-320, 0), new Vector2(320, 0), new Vector2(320, 200), new Vector2(220, 330), new Vector2(130, 200), new Vector2(0, 380),
            new Vector2(-130, 200), new Vector2(-220, 330), new Vector2(-320, 200) };
        // (facing west: u = z, v = y, u x v = -x)
        ModelKit.Plate(m, crown, new Vector3(-222, 2660, 0), Z, Y, 0, 36, 8, Brass, Brass with { Light = 0.8f }, smooth: false, back: false);
        foreach (var zc in new[] { -220f, 0f, 220f })
            m.Ball(0, new Vector3(-262, 2660 + (zc == 0 ? 380 : 330), zc), 30, Ghost);
        // the dark between them: its back far in, its sides and its ceiling dim
        HotelKit.Unlit(m, Dark, -X, new Vector3(320, -100, -420), new Vector3(320, -100, 420), new Vector3(320, 2600, 420), new Vector3(320, 2600, -420));
        HotelKit.Face(m, PurpleDark with { Light = 0.3f }, Z, new Vector3(-80, -100, -420), new Vector3(320, -100, -420), new Vector3(320, 2600, -420), new Vector3(-80, 2600, -420));
        HotelKit.Face(m, PurpleDark with { Light = 0.3f }, -Z, new Vector3(-80, -100, 420), new Vector3(320, -100, 420), new Vector3(320, 2600, 420), new Vector3(-80, 2600, 420));
        HotelKit.Face(m, PurpleDark with { Light = 0.2f }, -Y, new Vector3(-80, 2600, -420), new Vector3(320, 2600, -420), new Vector3(320, 2600, 420), new Vector3(-80, 2600, 420));
        // the threshold, a step of the dark stone
        HotelKit.BevelBox(m, new Vector3(-120, 20, 0), new Vector3(520, 80, 1100), 16, PurpleDark);
        // the lanterns: a bracket out of each pillar, a pale light in a cage
        foreach (var side in new[] { -1f, 1f })
        {
            var at = new Vector3(-320, 2050, side * 640);
            ModelKit.Beam(m, new Vector3(-180, 2050, side * 640), at, Y, 30, 30, 0, Iron);
            m.Ball(0, at - Y * 90, 80, Ghost);
            ModelKit.Beam(m, at - Y * 10, at - Y * 190, X, 16, 16, 0, Iron);
        }
        // cobwebs in the doorway's top corners: a fan of threads
        foreach (var side in new[] { -1f, 1f })
        {
            var corner = m.P(0, new Vector3(-60, 2600, side * 410));
            for (var k = 0; k < 6; k++)
            {
                var t = (k + 0.5f) / 6;
                var end = new Vector3(-60, 2600 - 420 * t, side * (410 - 420 * (1 - t)));
                m.Line(corner, m.P(0, end), 2 * 16 + 12);
            }
            for (var ring = 1; ring <= 2; ring++)
            {
                var rr = 140f * ring;
                var pts = Enumerable.Range(0, 7).Select(k => { var t = k / 6f; return m.P(0, new Vector3(-60, 2600 - rr * t, side * (410 - rr * (1 - t)))); }).ToArray();
                for (var k = 0; k + 1 < pts.Length; k++) m.Line(pts[k], pts[k + 1], 2 * 16 + 12);
            }
        }
        const float r = 0.70710678f;
        m.MoveFrom(0, v => new Vector3(r * (v.X + v.Z), v.Y, r * (v.Z - v.X)));
        return m;
    }
}

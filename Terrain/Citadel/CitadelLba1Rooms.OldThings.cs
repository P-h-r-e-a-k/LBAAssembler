using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain.Citadel;

// The secret chamber's lower room as a store of old things (the user, 2026-11-09: "The lower area, let's fill it with some random clutter
// such as Twinsen and Zoe's bikes, an old snowboard (we can copy the one from LBA1), and a few other old items from LBA1"): the snowboard
// he rode down the Hamalayi slopes and the space guitar leant against the wall, and Twinsen's catamaran (the user, 2026-11-09: "Let's
// create a copy of Twinsen's boat from LBA1 to store down here, that'd be quite big and make a little sense") -- not the protopack or the
// holomap, which LBA2 has too, nor the meca-penguin or Gawley's horn; the pirate flag a Jolly Roger of the build's own
// (CitadelProps.JollyRoger). Each the mushroom's entity's body OldThingFirst on, as the seal's parts are.
//
// They were LBA1's own models at life size -- its inventory's snowboard and guitar (INVOBJ.HQR 13 and 18, drawn there a few pixels
// across: 60 and 42 polygons) and its catamaran (BODY.HQR 49: 68 polygons, its sails two flat sheets, its beams and mast hairlines).
// Since the quality sweep (2026-12-09) they are modelled here after them, each to LBA1's own outline, measures and colours: the guitar
// with a body of some depth, bevelled round, its pick-ups, bridge, knobs, frets, tuning pegs and strings; the snowboard with its nose
// and tail turned up, its steel edge and two bindings with their highbacks and straps; the catamaran with hulls of a proper section,
// decks and hatches, its beams, its pod under a glass canopy, a mast and boom, sails cut in panels with some belly, rudders and rigging.
internal static partial class CitadelLba1Rooms
{
    // (from 50: 47 is the Tralu bar's tankard's -- TraluBarRoom.TankardGeneric -- which stood in for the meca-penguin, "a pint of beer")
    public const int OldThingFirst = 50;
    public const int Catamaran = OldThingFirst + 2;
    // how far a thing leant on the wall behind it (z 0) stands out from it at its foot, for each unit of its height
    private const float Lean = 0.18f;

    private static List<(int Generic, string Name, Body Body)> OldThingBodies(byte[] header) => new()
    {
        (OldThingFirst, "LBA1's snowboard", Snowboard(header)),
        (OldThingFirst + 1, "LBA1's space guitar", Guitar(header)),
        (Catamaran, "Twinsen's catamaran", CatamaranBody(header)),
    };

    // ---- the space guitar: 950 long, leant on the wall at its back, its face out (+z) ---------------------------------------------------
    private static readonly Finish Lacquer = new(5 * 16 + 3, 0.8f), LacquerEdge = new(5 * 16 + 2, 0.8f), Rosewood = new(1 * 16 + 2, 0.6f), Pearl = new(3 * 16 + 9, 0.6f),
        Chrome = new(3 * 16 + 6, 1f), Gilt = new(6 * 16 + 7, 0.8f), PickUp = new(3 * 16 + 1, 0.6f), StringSteel = new(3 * 16 + 9, 0.6f);

    internal static Body Guitar(byte[] header)
    {
        var m = new CarMesh("LBA1's space guitar", new[] { -1 });
        const float Front = 46, Long = 950;
        // (built lying flat: x across, y along it from its foot, z its thickness from its back -- then leant)
        // the body: LBA1's outline -- the lower bout, the waist, the two horns (the left the longer) -- its edges rounded off front and back
        var body = new Vector2[]
        {
            new(-85, 13), new(-30, 2), new(35, 0), new(95, 16), new(138, 46), new(147, 84), new(130, 128), new(110, 161), new(92, 205), new(85, 249),
            new(96, 292), new(122, 335), new(84, 322), new(50, 300), new(23, 296), new(-22, 304), new(-36, 336), new(-64, 386), new(-97, 422),
            new(-126, 402), new(-135, 372), new(-116, 304), new(-97, 249), new(-118, 190), new(-147, 112), new(-134, 58),
        };
        ModelKit.Plate(m, body, Vector3.Zero, X, Y, 0, Front, 9, Lacquer, LacquerEdge, smooth: true, back: true, backBevel: true, backFace: LacquerEdge);
        // the scratch plate under the strings, the two pick-ups on it, the bridge and its saddle, two knobs
        var plate = new Vector2[] { new(-34, 66), new(52, 58), new(98, 104), new(84, 196), new(40, 268), new(-18, 262), new(-38, 160) };
        ModelKit.Plate(m, plate, Vector3.Zero, X, Y, Front, Front + 4, 0, Pearl, Pearl, smooth: false, back: false);
        foreach (var y in new[] { 232f, 168f })
        {
            HotelKit.Cushion(m, new Vector3(4, y, Front + 9), new Vector3(42, 13, 7), 4, PickUp, 8, 4);
            // (its six pole pieces, a bright line across it)
            HotelKit.Face(m, Chrome, Z, new Vector3(-28, y - 2.5f, Front + 16.5f), new Vector3(36, y - 2.5f, Front + 16.5f), new Vector3(36, y + 2.5f, Front + 16.5f), new Vector3(-28, y + 2.5f, Front + 16.5f));
        }
        HotelKit.Cushion(m, new Vector3(4, 110, Front + 8), new Vector3(46, 15, 7), 5, Gilt, 8, 4);
        HotelKit.Rod(m, new Vector3(-36, 116, Front + 16), new Vector3(44, 116, Front + 16), 4.5f, Chrome, 5);
        foreach (var (kx, ky) in new[] { (74f, 76f), (92f, 118f) })
            HotelKit.Lathe(m, new Vector3(kx, ky, Front + 4), Z, X, Y, new[] { (12f, 0f), (12f, 9f), (9f, 13f), (0f, 13f) }, 6, band => band >= 2 ? Chrome : PickUp);
        // the neck: its back round, the fingerboard flat on its front with its frets and its pearl dots, the nut at its head
        const float NeckFoot = 290, NeckHead = 784, Board = 54;
        float Half(float y) => 23 - 5 * (y - NeckFoot) / (NeckHead - NeckFoot);
        Vector3[] Back(float y) { var h = Half(y); return new[] { new Vector3(-h, y, 46), new Vector3(-h * 0.86f, y, 31), new Vector3(0, y, 23), new Vector3(h * 0.86f, y, 31), new Vector3(h, y, 46) }; }
        ModelKit.Loft(m, new[] { Back(NeckFoot), Back(NeckHead) }, false, (_, _) => Lacquer, _ => new Vector3(0, 500, 60));
        foreach (var s in new[] { -1f, 1f })
            HotelKit.Face(m, Rosewood, X * s, new Vector3(s * Half(NeckFoot), NeckFoot, 46), new Vector3(s * Half(NeckHead), NeckHead, 46), new Vector3(s * Half(NeckHead), NeckHead, Board), new Vector3(s * Half(NeckFoot), NeckFoot, Board));
        HotelKit.Face(m, Rosewood, Z, new Vector3(-Half(NeckFoot), NeckFoot, Board), new Vector3(Half(NeckFoot), NeckFoot, Board), new Vector3(Half(NeckHead), NeckHead, Board), new Vector3(-Half(NeckHead), NeckHead, Board));
        HotelKit.Face(m, Rosewood, -Y, new Vector3(-Half(NeckFoot), NeckFoot, Front), new Vector3(Half(NeckFoot), NeckFoot, Front), new Vector3(Half(NeckFoot), NeckFoot, Board), new Vector3(-Half(NeckFoot), NeckFoot, Board));
        // (the frets where a string of this length wants them: each a twelfth root of two nearer the bridge)
        const float Bridge = 116, Scale = NeckHead - Bridge;
        for (var fret = 1; fret <= 16; fret++)
        {
            var y = Bridge + Scale / MathF.Pow(2, fret / 12f);
            if (y < NeckFoot + 6) break;
            var h = Half(y);
            HotelKit.Face(m, Chrome, Z, new Vector3(-h, y - 2, Board + 1.5f), new Vector3(h, y - 2, Board + 1.5f), new Vector3(h, y + 2, Board + 1.5f), new Vector3(-h, y + 2, Board + 1.5f));
            if (fret is 3 or 5 or 7 or 9 or 12)
            {
                var d = (y + Bridge + Scale / MathF.Pow(2, (fret - 1) / 12f)) / 2;
                HotelKit.Face(m, Pearl, Z, new Vector3(-5, d - 5, Board + 1), new Vector3(5, d - 5, Board + 1), new Vector3(5, d + 5, Board + 1), new Vector3(-5, d + 5, Board + 1));
            }
        }
        HotelKit.HardBox(m, new Vector3(0, NeckHead + 3, Board), new Vector3(2 * Half(NeckHead), 7, 9), Pearl, bottom: false);
        // the head: LBA1's pointed paddle, its six pegs' posts down its face, their keys off its left edge
        var head = new Vector2[] { new(-19, 780), new(19, 780), new(36, 822), new(62, 908), new(50, 936), new(23, 950), new(-14, 914), new(-59, 839), new(-48, 810) };
        ModelKit.Plate(m, head, Vector3.Zero, X, Y, 22, 48, 6, Lacquer, LacquerEdge, smooth: true, back: true, backBevel: true, backFace: LacquerEdge);
        var posts = Enumerable.Range(0, 6).Select(k => new Vector3(-8 + k * 7.5f, 812 + k * 21f, 48)).ToArray();
        for (var k = 0; k < 6; k++)
        {
            HotelKit.Lathe(m, posts[k], Z, X, Y, new[] { (5.5f, 0f), (5.5f, 9f), (0f, 10f) }, 4, _ => Chrome);
            // (its key: a stem out past the head's edge, a flat thumb piece on it)
            var edge = new Vector3(-50 + k * 9.5f, 806 + k * 24.5f, 34);
            var outward = Vector3.Normalize(new Vector3(-0.83f, 0.55f, 0));
            HotelKit.Rod(m, edge + outward * -4, edge + outward * 14, 3, Chrome, 4);
            HotelKit.Cushion(m, edge + outward * 22, new Vector3(9, 9, 4), 3, Chrome, 6, 3);
        }
        // the strings: from the bridge over the nut to their posts
        for (var k = 0; k < 6; k++)
        {
            float x0 = -30 + k * 13.5f, x1 = (k - 2.5f) * 5.6f;
            Vector3 a = new(x0, Bridge, Front + 20.5f), b = new(x1, NeckHead + 3, Board + 5.5f);
            const float T = 1.3f;
            HotelKit.Face(m, StringSteel, Z, a - X * T, a + X * T, b + X * T, b - X * T);
            var c = posts[k] + Z * 7;
            HotelKit.Face(m, StringSteel, Z, b - X * T, b + X * T, c + X * T, c - X * T);
        }
        // leant: its head back against the wall, its foot out from it
        m.MoveFrom(0, p => new Vector3(p.X, p.Y, 4 + p.Z + (Long - p.Y) * Lean));
        return Fixed(m, header);
    }

    // ---- the snowboard: 1,400 long, stood on its tail against the wall, its deck out (+z) -----------------------------------------------
    private static readonly Finish Deck = new(5 * 16 + 3, 0.8f), DeckBand = new(2 * 16 + 9, 0.5f), DeckDark = new(4 * 16 + 3, 0.8f), BoardBase = new(6 * 16 + 9, 0.6f),
        BoardEdge = new(7 * 16 + 6, 0.8f), Binding = new(12 * 16 + 4, 0.9f), BindingDark = new(12 * 16 + 2, 0.9f), Buckle = new(3 * 16 + 6, 1f);

    internal static Body Snowboard(byte[] header)
    {
        var m = new CarMesh("LBA1's snowboard", new[] { -1 });
        const float Long = 1400, Wide = 240, Kick = 62, Thick = 9;
        // (built lying flat: x across, y along it from its tail, z up out of its deck -- then stood up)
        // its stations along it: rounded at the tail and the nose, waisted between, both ends turned up
        float[] ts = { 0.004f, 0.022f, 0.055f, 0.1f, 0.16f, 0.27f, 0.4f, 0.5f, 0.6f, 0.73f, 0.84f, 0.9f, 0.945f, 0.978f, 0.996f };
        float HalfAt(float t)
        {
            var end = MathF.Min(t, 1 - t) / 0.15f;
            var round = end >= 1 ? 1 : MathF.Sqrt(1 - (1 - end) * (1 - end));
            return Wide * round * (1 - 0.09f * MathF.Sin(MathF.PI * t));
        }
        float Rise(float t) { var d = (MathF.Abs(t - 0.5f) - 0.33f) / 0.17f; return d <= 0 ? 0 : Kick * d * d; }
        // across it: the deck (five points, a little crowned), the steel edge each side, the base (three points)
        Vector3[] DeckAt(float t) { float h = HalfAt(t), z = Rise(t), y = t * Long; return new[] { new Vector3(-h + 5, y, z + Thick), new Vector3(-h * 0.55f, y, z + Thick + 4), new Vector3(0, y, z + Thick + 5), new Vector3(h * 0.55f, y, z + Thick + 4), new Vector3(h - 5, y, z + Thick) }; }
        Vector3[] BaseAt(float t) { float h = HalfAt(t), z = Rise(t), y = t * Long; return new[] { new Vector3(h - 6, y, z - Thick), new Vector3(0, y, z - Thick - 2), new Vector3(-h + 6, y, z - Thick) }; }
        // (the deck's paint: LBA1's red, a pale band across it behind the nose and before the tail, a darker stripe down its middle)
        Finish DeckPaint(int i, int k) => i is 3 or 10 ? DeckBand : k is 1 or 2 ? DeckDark : Deck;
        ModelKit.Loft(m, ts.Select(DeckAt).ToArray(), false, DeckPaint, towards: i => new Vector3(0, (ts[i] + ts[i + 1]) / 2 * Long, 5000));
        ModelKit.Loft(m, ts.Select(BaseAt).ToArray(), false, (_, _) => BoardBase, towards: i => new Vector3(0, (ts[i] + ts[i + 1]) / 2 * Long, -5000));
        foreach (var s in new[] { -1f, 1f })
        {
            Vector3[] EdgeAt(float t) { float h = HalfAt(t), z = Rise(t), y = t * Long; return new[] { new Vector3(s * (h - 5), y, z + Thick), new Vector3(s * h, y, z), new Vector3(s * (h - 6), y, z - Thick) }; }
            ModelKit.Loft(m, ts.Select(EdgeAt).ToArray(), false, (_, _) => BoardEdge, towards: i => new Vector3(s * 5000, (ts[i] + ts[i + 1]) / 2 * Long, 0));
        }
        // (the tail's and the nose's tips closed)
        foreach (var (t, way) in new[] { (ts[0], -1f), (ts[^1], 1f) })
        {
            var ring = DeckAt(t).Concat(BaseAt(t)).ToArray();
            ModelKit.Lid(m, ring, Y * way, BoardEdge);
        }
        // the two bindings (LBA1's blue): a base plate, a highback curved round the heel (the board's left), two straps arched over the
        // boot from side to side, a buckle on each
        foreach (var at in new[] { 0.36f * Long, 0.64f * Long })
        {
            var deck = Thick + 5;
            HotelKit.Lathe(m, new Vector3(0, at, deck), Z, X, Y, new[] { (112f, 0f), (112f, 9f), (100f, 14f), (0f, 14f) }, 10, band => band == 2 ? BindingDark : Binding);
            // the highback: an arc round the heel, rising and leaning back a little; seen from both sides
            var arc = Enumerable.Range(0, 5).Select(k => MathF.PI * (0.62f + 0.19f * k)).ToArray();
            Vector3[] HighAt(float lift, float r, float lean) => arc.Select(a => new Vector3(r * MathF.Cos(a) - lean, at + r * 0.95f * MathF.Sin(a), deck + 14 + lift)).ToArray();
            var outer = new[] { HighAt(0, 104, 0), HighAt(80, 104, 8), HighAt(150, 96, 22), HighAt(178, 78, 30) };
            ModelKit.Loft(m, outer, false, (_, _) => Binding, towards: _ => new Vector3(-5000, at, 0));
            var inner = new[] { HighAt(0, 96, 0), HighAt(80, 96, 8), HighAt(150, 88, 22), HighAt(178, 72, 30) };
            ModelKit.Loft(m, inner, false, (_, _) => BindingDark, towards: _ => new Vector3(5000, at, 0));
            // the straps: one over the ankle, one over the toes
            foreach (var (sx, span, high) in new[] { (-10f, 92f, 118f), (64f, 84f, 74f) })
            {
                var path = Enumerable.Range(0, 7).Select(k =>
                {
                    var a = MathF.PI * k / 6;
                    return new Vector3(sx, at - span * MathF.Cos(a), deck + 12 + high * MathF.Sin(a));
                }).ToArray();
                ModelKit.Tube(m, path, _ => 1, 4, _ => BindingDark, capA: false, capB: false, first: X, across: _ => (17, 5));
                HotelKit.Cushion(m, new Vector3(sx, at + span * 0.62f, deck + 12 + high * 0.8f), new Vector3(14, 12, 9), 3, Buckle, 6, 3);
            }
        }
        // stood up on its tail: its nose back against the wall, its deck out
        m.MoveFrom(0, p => new Vector3(p.X, p.Y, 30 - Kick + Thick + p.Z + (Long - p.Y) * Lean));
        return Fixed(m, header);
    }

    // ---- Twinsen's catamaran: 2,844 long, its bows +z, standing on its keels --------------------------------------------------------------
    private static readonly Finish Hull = new(6 * 16 + 3, 0.9f), HullBottom = new(1 * 16 + 4, 0.9f), BoatDeck = new(6 * 16 + 5, 0.8f), Spar = new(6 * 16 + 4, 0.9f),
        BeamWood = new(1 * 16 + 5, 0.9f), Canvas = new(2 * 16 + 7, 0.85f), CanvasSeam = new(2 * 16 + 5, 0.9f), Canopy = new(12 * 16 + 4, 1f), CanopyFrame = new(12 * 16 + 1, 0.8f),
        Wire = new(3 * 16 + 5, 0.9f), DeckHatch = new(1 * 16 + 3, 0.8f), Pennant = new(4 * 16 + 5, 0.9f);

    internal static Body CatamaranBody(byte[] header)
    {
        var m = new CarMesh("Twinsen's catamaran", new[] { -1 });
        const float HullX = 923, DeckY = 307;
        // the hulls: LBA1's lines -- widest at half their height, the decks narrower over that, the bows raked up to a point, the sterns
        // drawn in to a small transom. Each station: where along, the keel's height, the half breadth and height of the widest part,
        // the deck's half breadth and height
        (float Z, float Keel, float Wide, float WideY, float Deck, float DeckY)[] stations =
        {
            (-1330, 96, 46, 128, 44, 196), (-1250, 30, 150, 134, 112, 262), (-1000, 8, 250, 150, 146, 294), (-730, 0, 300, 154, 153, DeckY),
            (-200, 0, 290, 154, 136, DeckY), (300, 0, 262, 154, 106, DeckY), (654, 0, 225, 156, 77, 310), (950, 6, 162, 176, 56, 326),
            (1192, 40, 88, 216, 34, 350), (1340, 150, 38, 282, 16, 372), (1416, 348, 6, 366, 5, 382),
        };
        foreach (var side in new[] { -1f, 1f })
        {
            var x0 = side * HullX;
            Vector3[] Skin(int i)
            {
                var s = stations[i];
                var bilgeY = s.Keel + (s.WideY - s.Keel) * 0.42f;
                return new[]
                {
                    new Vector3(x0 - s.Deck, s.DeckY, s.Z), new Vector3(x0 - s.Wide, s.WideY, s.Z), new Vector3(x0 - s.Wide * 0.62f, bilgeY, s.Z), new Vector3(x0, s.Keel, s.Z),
                    new Vector3(x0 + s.Wide * 0.62f, bilgeY, s.Z), new Vector3(x0 + s.Wide, s.WideY, s.Z), new Vector3(x0 + s.Deck, s.DeckY, s.Z),
                };
            }
            Vector3[] DeckOf(int i) { var s = stations[i]; return new[] { new Vector3(x0 - s.Deck, s.DeckY, s.Z), new Vector3(x0, s.DeckY + s.Deck * 0.12f, s.Z), new Vector3(x0 + s.Deck, s.DeckY, s.Z) }; }
            var range = Enumerable.Range(0, stations.Length).ToArray();
            // (the bottom, under the widest part, a darker wood than the topsides)
            ModelKit.Loft(m, range.Select(Skin).ToArray(), false, (_, k) => k is 0 or 5 ? Hull : HullBottom,
                inside: i => new Vector3(x0, (stations[i].WideY + stations[i + 1].WideY) / 2 + 30, (stations[i].Z + stations[i + 1].Z) / 2));
            ModelKit.Loft(m, range.Select(DeckOf).ToArray(), false, (_, _) => BoatDeck, towards: i => new Vector3(x0, 5000, (stations[i].Z + stations[i + 1].Z) / 2));
            ModelKit.Lid(m, Skin(0), -Z, Hull);
            // a hatch on the deck, a low coaming round it
            HotelKit.BevelBox(m, new Vector3(x0, DeckY + 22, -360), new Vector3(170, 26, 250), 9, DeckHatch, BoatDeck);
            // the rudder under the transom, its stock up through a pintle, its tiller forward over the deck
            ModelKit.Beam(m, new Vector3(x0, 34, -1376), new Vector3(x0, 250, -1364), -Z, 88, 20, 7, BeamWood);
            ModelKit.Tube(m, new[] { new Vector3(x0, 244, -1362), new Vector3(x0, 286, -1300), new Vector3(x0, 340, -1130) }, 11, 5, Spar);
        }
        // the two beams across, lashed down on the decks; the tillers' bar
        foreach (var z in new[] { -730f, 577f })
            ModelKit.Tube(m, new[] { new Vector3(-HullX - 60, DeckY + 34, z), new Vector3(HullX + 60, DeckY + 34, z) }, 34, 6, BeamWood);
        ModelKit.Tube(m, new[] { new Vector3(-HullX, 340, -1134), new Vector3(HullX, 340, -1134) }, 10, 4, Spar);
        // the pod slung between them: LBA1's, its stern drawn in, its nose a point under the mast beam; each station: where along, its
        // half breadth, its bottom's, side's and top's heights
        (float Z, float Half, float Bottom, float SideY, float Top)[] pod =
        {
            (-1038, 78, 330, 383, 404), (-808, 200, 262, 383, 456), (-654, 300, 231, 383, 462), (-422, 262, 231, 383, 462), (-40, 184, 236, 383, 444),
            (300, 86, 262, 383, 420), (492, 8, 366, 383, 396),
        };
        Vector3[] PodAt(int i)
        {
            var s = pod[i];
            return new[]
            {
                new Vector3(-s.Half * 0.5f, s.Bottom, s.Z), new Vector3(s.Half * 0.5f, s.Bottom, s.Z), new Vector3(s.Half, s.SideY, s.Z), new Vector3(s.Half * 0.74f, s.Top, s.Z),
                new Vector3(0, s.Top + 8, s.Z), new Vector3(-s.Half * 0.74f, s.Top, s.Z), new Vector3(-s.Half, s.SideY, s.Z),
            };
        }
        ModelKit.Loft(m, Enumerable.Range(0, pod.Length).Select(PodAt).ToArray(), true, (_, k) => k is 6 or 0 or 1 ? HullBottom : k is 3 or 4 ? BoatDeck : Hull);
        ModelKit.Lid(m, PodAt(0), -Z, Hull);
        // its canopy: blue glass in a dome over the cockpit, a frame's hoop over its middle
        (float Z, float Half, float High)[] glass = { (-838, 60, 14), (-760, 168, 104), (-640, 214, 150), (-470, 190, 132), (-300, 110, 78), (-196, 30, 12) };
        Vector3[] GlassAt(int i)
        {
            var (z, half, high) = glass[i];
            return Enumerable.Range(0, 7).Select(k => { var a = MathF.PI * k / 6; return new Vector3(-half * MathF.Cos(a), 458 + high * MathF.Sin(a), z); }).ToArray();
        }
        ModelKit.Loft(m, Enumerable.Range(0, glass.Length).Select(GlassAt).ToArray(), false, (_, _) => Canopy, towards: i => new Vector3(0, 5000, (glass[i].Z + glass[i + 1].Z) / 2));
        ModelKit.Tube(m, Enumerable.Range(0, 7).Select(k => { var a = MathF.PI * k / 6; return new Vector3(-222 * MathF.Cos(a), 456 + 158 * MathF.Sin(a), -640); }).ToArray(), 11, 4, CanopyFrame, false, false);
        // the mast on the forward beam, tapering; the boom aft from it
        const float MastZ = 577, MastTop = 3110, BoomY = 600;
        var mast = new[] { new Vector3(0, DeckY + 40, MastZ), new Vector3(0, 1300, MastZ), new Vector3(0, 2300, MastZ), new Vector3(0, MastTop, MastZ) };
        ModelKit.Tube(m, mast, i => new[] { 34f, 30f, 24f, 15f }[i], 6, _ => Spar);
        ModelKit.Tube(m, new[] { new Vector3(0, BoomY, MastZ - 20), new Vector3(0, BoomY - 6, -470) }, 17, 5, Spar);
        // the sails, LBA1's shapes, cut in panels across (every other one a shade darker) and bellied a little to starboard; each has two
        // skins, one seen from each side
        void Sail(Func<float, float, Vector3> at, int rows, int columns)
        {
            foreach (var side in new[] { 1f, -1f })
            {
                var sections = Enumerable.Range(0, rows + 1).Select(r => Enumerable.Range(0, columns + 1).Select(c => at((float)r / rows, (float)c / columns) + X * side * 1.5f).ToArray()).ToArray();
                ModelKit.Loft(m, sections, false, (r, _) => r % 2 == 0 ? Canvas : CanvasSeam, towards: r => at((r + 0.5f) / rows, 0.5f) + X * side * 5000);
            }
        }
        // the mainsail: its luff up the mast, its foot along the boom, its head cut square (LBA1's four corners)
        Vector3 tack = new(0, BoomY + 14, MastZ - 40), clew = new(0, BoomY + 8, -424), head = new(0, 3076, MastZ - 40), peak = new(0, 2767, 192);
        Sail((u, v) => Vector3.Lerp(Vector3.Lerp(tack, head, u), Vector3.Lerp(clew, peak, u), v) + X * (150 * MathF.Sin(MathF.PI * v) * MathF.Sin(MathF.PI * (0.12f + 0.8f * u))), 7, 3);
        // the jib: its luff down the forestay to the bows' bridle, its leech by the mast
        Vector3 jibHead = new(0, 2740, MastZ + 60), jibTack = new(0, 470, 1400), jibClew = new(0, 470, MastZ + 90);
        Sail((u, v) => Vector3.Lerp(Vector3.Lerp(jibTack, jibHead, u * 0.97f), Vector3.Lerp(jibClew, jibHead, u * 0.97f), v) + X * (110 * MathF.Sin(MathF.PI * v) * MathF.Sin(MathF.PI * (0.1f + 0.85f * u))), 5, 2);
        // the rigging: the forestay and its bridle to the bows, a shroud to each hull, the mainsheet from the boom's end to the after beam
        var hounds = new Vector3(0, 2790, MastZ);
        var bridle = new Vector3(0, 452, 1416);
        void Stay(Vector3 a, Vector3 b) => ModelKit.Tube(m, new[] { a, b }, 6, 3, Wire, false, false);
        Stay(hounds + Z * 20, bridle);
        foreach (var side in new[] { -1f, 1f })
        {
            Stay(bridle, new Vector3(side * HullX, 384, 1400));
            Stay(hounds, new Vector3(side * (HullX + 60), DeckY + 30, 300));
        }
        Stay(new Vector3(0, BoomY - 20, -440), new Vector3(0, DeckY + 60, -730));
        // a red pennant at the masthead
        foreach (var side in new[] { 1f, -1f })
            HotelKit.Face(m, Pennant, X * side, new Vector3(0, MastTop + 6, MastZ - 6), new Vector3(0, MastTop - 90, MastZ - 6), new Vector3(0, MastTop - 42, MastZ - 230));
        return Fixed(m, header);
    }
}
